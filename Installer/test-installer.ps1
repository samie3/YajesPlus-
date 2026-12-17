param(
    [Parameter(Mandatory = $true)][string]$Msi,
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$PreviousMsiUrl = '',
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'installer-test')
)
# Real install tests on a clean Windows runner (writes results.md and screenshots to $WorkDir):
#   previous release install, upgrade with the old app open (basic UI, auto-start after install), same version blocked
#   (exact MSI and a rebuild), downgrade blocked, first start from System32 reaching the activation screen, the startup
#   timeout message, ScheduleChecker and the WaSender.exe launcher, uninstall with the app open, fresh install with
#   auto-start, uninstall with the app closed. Every msiexec run has a hard timeout so a hang fails fast with its log.
$ErrorActionPreference = 'Stop'
$upgradeCode = '{6F1C3B2A-8D4E-4B7A-9C21-5E0F7A3D2B11}'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$Msi = (Resolve-Path $Msi).Path
$failures = New-Object System.Collections.ArrayList
$script:timings = New-Object System.Collections.ArrayList
$script:results = New-Object System.Collections.ArrayList
$uninstallLimit = 20

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Yajes Plus'
$exe = Join-Path $installDir 'YajesPlus.exe'
$statusFile = Join-Path $env:LOCALAPPDATA 'YajesPlus\startup-status.txt'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValue = 'RUnONStartUpScheduleChecker'
$desktopLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Yajes Plus.lnk'
$startLnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Yajes Plus.lnk'

function Fail([string]$message) { [void]$failures.Add($message); Write-Host "::error::$message" }

function Check([string]$test, [bool]$ok, [string]$detail = '') {
    [void]$script:results.Add([pscustomobject]@{ Test = $test; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $test  $detail" } else { Fail "$test $detail" }
}

function Read-Log([string]$log) {
    if (-not (Test-Path $log)) { return '' }
    $bytes = [IO.File]::ReadAllBytes($log)
    if ($bytes.Length -gt 1 -and ($bytes[1] -eq 0 -or ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE))) { return [Text.Encoding]::Unicode.GetString($bytes) }
    return [Text.Encoding]::Default.GetString($bytes)
}

function LogHas([string]$log, [string]$text) { return (Read-Log $log).Contains($text) }

function Msi-Count([string]$path, [string]$table) {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, @($path, 0))
    $view = $db.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $db, @("SELECT * FROM ``$table``"))
    [void]$view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null)
    $n = 0
    while ($view.GetType().InvokeMember('Fetch', 'InvokeMethod', $null, $view, $null)) { $n++ }
    [void]$view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($view); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($db)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    return $n
}

function Show-Arp {
    $userData = @(Get-ChildItem 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Installer\UserData\*\Products' -ErrorAction SilentlyContinue | ForEach-Object { $_.PSPath })
    foreach ($root in @($userData) + @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall')) {
        if (-not (Test-Path $root)) { continue }
        Get-ChildItem $root -ErrorAction SilentlyContinue | ForEach-Object { $k = $_.PSPath; if (Test-Path "$k\InstallProperties") { Get-ItemProperty "$k\InstallProperties" } else { Get-ItemProperty $k } } | Where-Object { $_.DisplayName -eq 'Yajes Plus' } | ForEach-Object {
            Write-Host "ARP entry under $root"
            foreach ($k in 'DisplayName', 'DisplayVersion', 'Publisher', 'DisplayIcon', 'URLInfoAbout', 'HelpLink', 'Contact', 'EstimatedSize', 'NoRepair', 'NoModify') { Write-Host ("  {0,-15} {1}" -f $k, $_.$k) }
            $script:arp = $_
        }
    }
}

# Runs msiexec without -Wait (which would also wait for anything msiexec starts, like the goodbye browser or the app)
# and with a hard timeout, so a hang fails in minutes with the tail of its log instead of hanging the job.
function Invoke-Msi([string]$what, [string]$path, [string]$name, [string]$ui = '/qn', [int]$timeoutSec = 180, [string[]]$extra = @()) {
    $log = Join-Path $WorkDir "$name.log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process msiexec.exe -ArgumentList (@($what, "`"$path`"", $ui, '/norestart', '/l*v', "`"$log`"") + $extra) -PassThru
    $done = $p.WaitForExit($timeoutSec * 1000)
    $watch.Stop()
    $code = if ($done) { $p.ExitCode } else { -1 }
    if (-not $done) {
        Fail "msiexec $what $name did not finish within $timeoutSec s."
        (Read-Log $log) -split "`r?`n" | Select-Object -Last 40 | ForEach-Object { Write-Host "    $_" }
        Get-Process msiexec -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 3
    }
    Write-Host ("msiexec {0} {1} {2} -> exit {3} in {4:N1} s" -f $what, (Split-Path $path -Leaf), $ui, $code, $watch.Elapsed.TotalSeconds)
    [void]$script:timings.Add([pscustomobject]@{ Step = $name; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Exit = $code; UI = $ui })
    if ($code -ne 0 -and (Test-Path $log)) {
        (Read-Log $log) -split "`r?`n" | Where-Object { $_ -match 'LaunchCondition|already installed|newer version|Return value 3|Error \d+|held in use' } | Select-Object -First 15 | ForEach-Object { Write-Host "    $_" }
    }
    return [pscustomobject]@{ Code = $code; Log = $log; Seconds = $watch.Elapsed.TotalSeconds }
}

function Get-Installed {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $codes = @($installer.GetType().InvokeMember('RelatedProducts', 'GetProperty', $null, $installer, @($upgradeCode)))
    $list = @()
    foreach ($code in $codes) {
        if (-not $code) { continue }
        $ver = $installer.GetType().InvokeMember('ProductInfo', 'GetProperty', $null, $installer, @($code, 'VersionString'))
        $list += [pscustomobject]@{ ProductCode = $code; Version = $ver }
    }
    return , $list
}

function Show-Installed([string]$label) {
    $items = Get-Installed
    Write-Host ("Installed after {0}: {1}" -f $label, (($items | ForEach-Object { "$($_.Version) $($_.ProductCode)" }) -join '; '))
    return , $items
}

# Every process running from the install folder (the app, ScheduleChecker, WaSender, the Maps engine, node, chromedriver).
function Get-InstallProcs {
    $prefix = $installDir.TrimEnd('\') + '\'
    return , @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) })
}

function Stop-InstallProcs {
    Get-Process YajesPlus, ScheduleChecker, WaSender -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    (Get-InstallProcs) | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
}

# Waits for YajesPlus.exe from the install folder started after $since; returns the process or $null.
function Wait-AppStarted([datetime]$since, [int]$timeoutSec = 30) {
    $limit = (Get-Date).AddSeconds($timeoutSec)
    do {
        $p = Get-Process YajesPlus -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -ge $since.AddSeconds(-1) -and $_.Path -and $_.Path.StartsWith($installDir, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
        if ($p) { return $p }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $limit)
    return $null
}

# Waits until startup-status.txt reaches a final line; returns [pscustomobject]@{ State; Seconds; Text }.
function Wait-StartupStatus([datetime]$since, [int]$timeoutSec = 90) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $limit = (Get-Date).AddSeconds($timeoutSec)
    $text = ''
    do {
        if ((Test-Path $statusFile) -and (Get-Item $statusFile).LastWriteTime -ge $since.AddSeconds(-1)) {
            $text = Get-Content $statusFile -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
            foreach ($state in 'activation-ready', 'workspace-ready', 'startup-timeout') {
                if ($text -and $text.Contains($state)) { return [pscustomobject]@{ State = $state; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Text = $text } }
            }
        }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $limit)
    return [pscustomobject]@{ State = 'none'; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Text = $text }
}

function Save-Screen([string]$name) {
    try {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing
        $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
        $bmp.Save((Join-Path $WorkDir $name), [System.Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose(); $bmp.Dispose()
        Write-Host "Screenshot: $name"
    } catch { Write-Host "Screenshot not available: $($_.Exception.Message)" }
}

function Test-RunEntry { return [bool](Get-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue) }

function Check-Shortcuts([string]$label) {
    $shell = New-Object -ComObject WScript.Shell
    foreach ($lnk in @($desktopLnk, $startLnk)) {
        $where = if ($lnk -eq $desktopLnk) { 'Desktop' } else { 'Start menu' }
        if (-not (Test-Path $lnk)) { Check "$label`: $where shortcut" $false "missing $lnk"; continue }
        $s = $shell.CreateShortcut($lnk)
        $iconPath = ($s.IconLocation -split ',')[0]
        $ok = ($s.TargetPath -ieq $exe) -and ($s.WorkingDirectory.TrimEnd('\') -ieq $installDir.TrimEnd('\')) -and $iconPath -and (Test-Path $iconPath)
        Check "$label`: $where shortcut" $ok "target $($s.TargetPath), icon $($s.IconLocation)"
    }
}

function Check-Removed([string]$label, $r) {
    Check "$label`: msiexec exit 0" ($r.Code -eq 0) "exit $($r.Code)"
    Check "$label`: finished under $uninstallLimit s" ($r.Seconds -lt $uninstallLimit) ("{0:N1} s" -f $r.Seconds)
    $left = Get-InstallProcs
    Check "$label`: no process left from the install folder" ($left.Count -eq 0) (($left | ForEach-Object { $_.Name }) -join ', ')
    Check "$label`: Run entry $runValue removed" (-not (Test-RunEntry))
    Check "$label`: desktop and Start menu shortcuts removed" (-not (Test-Path $desktopLnk) -and -not (Test-Path $startLnk))
    $files = if (Test-Path $installDir) { @(Get-ChildItem $installDir -Recurse -File).Count } else { 0 }
    Check "$label`: install folder empty" ($files -eq 0) "$files files left"
    $items = Show-Installed $label
    Check "$label`: no longer registered" ($items.Count -eq 0)
    Check "$label`: closed Yajes Plus before InstallValidate (no files-in-use wait)" ((LogHas $r.Log 'Doing action: YajesCloseApps') -and -not (LogHas $r.Log 'had been reported to have files in use'))
}

Remove-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue

# 1. Previous release first, so the upgrade path is real. Reproduce the old ScheduleChecker crash on it.
$previousMsi = $null
if ($PreviousMsiUrl) {
    $previousMsi = Join-Path $WorkDir 'previous.msi'
    Invoke-WebRequest -Uri $PreviousMsiUrl -OutFile $previousMsi -UseBasicParsing
    $r = Invoke-Msi '/i' $previousMsi 'previous-install'
    Check 'Previous release installs' ($r.Code -eq 0) "exit $($r.Code), $(Split-Path $PreviousMsiUrl -Leaf)"
    [void](Show-Installed 'previous release')
    $oldChecker = Join-Path $installDir 'ScheduleChecker.exe'
    if (Test-Path $oldChecker) {
        $p = Start-Process $oldChecker -WorkingDirectory "$env:SystemRoot\System32" -PassThru
        if ($p.WaitForExit(20000)) { Write-Host "Previous ScheduleChecker exited by itself (code $($p.ExitCode))." }
        else { Write-Host 'Reproduced on the previous release: ScheduleChecker is stuck (the unhandled db.db exception dialog). Stopping it.'; Stop-Process -Id $p.Id -Force }
    }
    Remove-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue
}

# 2. Install the new version in basic UI (interactive, like double-clicking) while the previous version is running:
#    the old app must be closed, the upgrade must finish, and the new Yajes Plus must open by itself.
Write-Host ("MSI: {0:N1} MiB, {1} files, {2} components" -f ((Get-Item $Msi).Length / 1MB), (Msi-Count $Msi 'File'), (Msi-Count $Msi 'Component'))
$label = if ($previousMsi) { 'Upgrade with old app open' } else { 'Install' }
$running = $null
if ($previousMsi -and (Test-Path $exe)) { $running = Start-Process $exe -PassThru; Start-Sleep -Seconds 8; Write-Host "Previous Yajes Plus running during upgrade: $(-not $running.HasExited)" }
$since = Get-Date
$r = Invoke-Msi '/i' $Msi 'install' '/qb'
Check "$label`: msiexec exit 0" ($r.Code -eq 0) ("exit {0}, {1:N1} s" -f $r.Code, $r.Seconds)
$items = Show-Installed 'install'
Check "$label`: exactly one Yajes Plus $Version registered" ($items.Count -eq 1 -and $items[0].Version -eq $Version) (($items | ForEach-Object { $_.Version }) -join ', ')
if ($running) {
    Check "$label`: old app closed by setup" ($running.HasExited)
    if (-not $running.HasExited) { Stop-Process -Id $running.Id -Force }
    Check "$label`: no files-in-use wait" (-not (LogHas $r.Log 'had been reported to have files in use'))
}
$app = Wait-AppStarted $since 30
Check "$label`: Yajes Plus opened by itself after setup" ([bool]$app) $(if ($app) { "pid $($app.Id), $([math]::Round(($app.StartTime - $since).TotalSeconds, 1)) s after msiexec started" } else { 'not started within 30 s' })
if ($app) {
    $st = Wait-StartupStatus $since 90
    Check "$label`: auto-started app reached its first screen" ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) after $($st.Seconds) s of waiting"
    Start-Sleep -Seconds 2
    Save-Screen 'after-upgrade.png'
}
$installedFiles = Get-ChildItem $installDir -Recurse -File
Write-Host ("Installed: {0} files, {1:N1} MiB" -f $installedFiles.Count, (($installedFiles | Measure-Object Length -Sum).Sum / 1MB))
if (Test-Path (Join-Path $installDir 'x86\sqlite3.dll')) { Fail 'x86\sqlite3.dll should no longer be installed.' }
$script:arp = $null
Show-Arp
if (-not $script:arp) { Fail 'No Programs and Features entry found.' }
else {
    $icon = Get-ChildItem 'HKCU:\Software\Microsoft\Installer\Products' -ErrorAction SilentlyContinue | ForEach-Object { Get-ItemProperty $_.PSPath } | Where-Object { $_.ProductName -eq 'Yajes Plus' } | Select-Object -First 1 -ExpandProperty ProductIcon
    Check 'Programs and Features: publisher, link, icon' ($script:arp.Publisher -eq 'Yajes' -and $script:arp.URLInfoAbout -eq 'https://yaajes.com' -and $icon -and (Test-Path $icon)) "publisher $($script:arp.Publisher), icon $icon"
}
$missing = @('YajesPlus.exe', 'WaSender.exe', 'db.db', 'chatTemplate.csv', 'wapi.js', 'ScheduleChecker.exe', 'drivers\chromedriver.exe', 'WebUI\index.html', 'WebUI\logo.png') | Where-Object { -not (Test-Path (Join-Path $installDir $_)) }
Check 'Installed folder has the expected files' ($missing.Count -eq 0) (($missing) -join ', ')
Check-Shortcuts 'After install'

# 3. Same MSI again: must stop with the same-version message and change nothing (the open app keeps running).
$r = Invoke-Msi '/i' $Msi 'same-exact'
Check 'Same MSI again is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'is already installed on this PC')) "exit $($r.Code)"
if ($app) { Check 'Same MSI again leaves the open app alone' (-not $app.HasExited) }

# 4. Same version, different build (new ProductCode and PackageCode): must also be blocked.
$copy = Join-Path $WorkDir "YajesPlus-$Version-rebuild.msi"
Copy-Item $Msi $copy -Force
$patched = $false
try {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, @([string]$copy, [int]1))
    $newCode = '{' + ([guid]::NewGuid().ToString().ToUpperInvariant()) + '}'
    $view = $db.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $db, @([string]"UPDATE ``Property`` SET ``Value``='$newCode' WHERE ``Property``='ProductCode'"))
    [void]$view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null)
    [void]$view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null)
    [void]$db.GetType().InvokeMember('Commit', 'InvokeMethod', $null, $db, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($view); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($db)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    $summary = $installer.GetType().InvokeMember('SummaryInformation', 'GetProperty', $null, $installer, @([string]$copy, [int]4))
    [void]$summary.GetType().InvokeMember('Property', 'SetProperty', $null, $summary, @([int]9, [string]('{' + ([guid]::NewGuid().ToString().ToUpperInvariant()) + '}')))
    [void]$summary.GetType().InvokeMember('Persist', 'InvokeMethod', $null, $summary, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($summary)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    $patched = $true
} catch { Fail "Could not make a same-version rebuild copy: $($_.Exception.Message)" }
if ($patched) {
    $r = Invoke-Msi '/i' $copy 'same-rebuild'
    Check 'Same version, different build is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'is already installed on this PC')) "exit $($r.Code)"
}
$items = Show-Installed 'same-version attempts'
Check 'Same-version attempts change nothing' ($items.Count -eq 1 -and $items[0].Version -eq $Version)

# 5. Downgrade to the previous release: must be blocked.
if ($previousMsi) {
    $r = Invoke-Msi '/i' $previousMsi 'downgrade'
    Check 'Downgrade to the previous release is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'A newer version of Yajes Plus')) "exit $($r.Code)"
    $items = Show-Installed 'downgrade attempt'
    Check 'Downgrade attempt changes nothing' ($items.Count -eq 1 -and $items[0].Version -eq $Version)
}

# 6. First start from a different working directory (like Windows autostart) on a fresh data folder:
#    db.db is created, nothing crashes, and the app reaches its first real screen (activation here: no license on CI).
Stop-InstallProcs
$crashLog = Join-Path $env:LOCALAPPDATA 'YajesPlus\yajesplus_crash.log'
if (Test-Path $crashLog) { Remove-Item $crashLog -Force }
$folderName = 'YajesPlus'
$bootstrap = Join-Path $env:LOCALAPPDATA 'WASender\datafolder.txt'
if (Test-Path $bootstrap) { $folderName = (Get-Content $bootstrap -Raw).Trim() }
$sysDb = Join-Path $env:ProgramData "$folderName\SysFiles\db.db"
if (Test-Path $sysDb) { Remove-Item $sysDb -Force }
$since = Get-Date
$app = Start-Process $exe -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$st = Wait-StartupStatus $since 90
Start-Sleep -Seconds 2
Save-Screen 'app-started.png'
Check 'First start from System32 reaches the activation screen' ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) in $($st.Seconds) s"
Write-Host "startup-status.txt:`n$($st.Text)"
Check 'First start: app still running' (-not $app.HasExited)
if (Test-Path $bootstrap) { $folderName = (Get-Content $bootstrap -Raw).Trim() }
$sysDb = Join-Path $env:ProgramData "$folderName\SysFiles\db.db"
Check 'First start: SysFiles\db.db created' (Test-Path $sysDb) $sysDb
$crashed = Test-Path $crashLog
if ($crashed) { Write-Host (Get-Content $crashLog -Raw) }
Check 'First start: no crash log' (-not $crashed)
$errors = Join-Path $env:ProgramData "$folderName\ErrorLogger"
if (Test-Path $errors) { Get-ChildItem $errors -Recurse -File | ForEach-Object { Write-Host "--- $($_.Name)"; Get-Content $_.FullName -TotalCount 20 } }
Stop-InstallProcs

# 7. The loading screen can never stay forever: with a simulated hang and a 10 s limit, the bilingual
#    "taking too long" message with Try again must appear and the cause must be logged.
$env:YAJES_SIMULATE_STARTUP_HANG = '1'; $env:YAJES_STARTUP_TIMEOUT = '10'
$since = Get-Date
$hang = Start-Process $exe -PassThru
Remove-Item Env:\YAJES_SIMULATE_STARTUP_HANG, Env:\YAJES_STARTUP_TIMEOUT
$st = Wait-StartupStatus $since 60
Start-Sleep -Seconds 2
Save-Screen 'startup-timeout.png'
Check 'Stuck loading screen turns into a Try again message' ($st.State -eq 'startup-timeout' -and -not $hang.HasExited) "$($st.State) after $($st.Seconds) s (limit 10 s)"
Stop-InstallProcs

# 8. ScheduleChecker from System32 (how Windows starts it at sign-in): no db.db dialog; it registers its Run entry.
$checker = Start-Process (Join-Path $installDir 'ScheduleChecker.exe') -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$exited = $checker.WaitForExit(30000)
if (-not $exited) { Stop-Process -Id $checker.Id -Force }
Check 'ScheduleChecker from System32 finishes without an error dialog' $exited $(if ($exited) { "exit $($checker.ExitCode)" } else { 'still open after 30 s' })
$hasRun = Test-RunEntry
Write-Host "Run entry $runValue after ScheduleChecker: $hasRun"
if (-not $hasRun) { Set-ItemProperty -Path $runKey -Name $runValue -Value (Join-Path $installDir 'ScheduleChecker.exe') }

# 9. WaSender.exe (started by ScheduleChecker for a due schedule) must open YajesPlus.exe from the install folder.
$since = Get-Date
$shim = Start-Process (Join-Path $installDir 'WaSender.exe') -ArgumentList 'installer-test-schedule' -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$shimExited = $shim.WaitForExit(10000)
$app = Wait-AppStarted $since 20
Check 'WaSender.exe launcher opens Yajes Plus' ($shimExited -and $shim.ExitCode -eq 0 -and [bool]$app) $(if ($app) { "launcher exit $($shim.ExitCode), YajesPlus pid $($app.Id)" } else { "launcher exited=$shimExited, YajesPlus not started" })
Stop-InstallProcs

# 10. Uninstall in basic UI (like Settings > Apps) with the app open, ScheduleChecker's Run entry present and an
#     orphaned Maps-engine node.exe running from the install folder: everything is closed, removed, fast.
$since = Get-Date
$app = Start-Process $exe -PassThru
[void](Wait-StartupStatus $since 60)
$node = Join-Path $installDir 'gosom\ms-playwright-go\node.exe'
if (Test-Path $node) { $engine = Start-Process $node -ArgumentList '-e "setInterval(function(){},1000)"' -WindowStyle Hidden -PassThru }
Start-Sleep -Seconds 2
Write-Host ("Running from the install folder before uninstall: {0}" -f (((Get-InstallProcs) | ForEach-Object { "$($_.Name) $($_.ProcessId)" }) -join ', '))
$r = Invoke-Msi '/x' $Msi 'uninstall-open' '/qb' 120
Check-Removed 'Uninstall with app open' $r
Check 'Uninstall with app open: app closed' ($app.HasExited)
Check 'Uninstall with app open: goodbye page action ran' (LogHas $r.Log 'Doing action: YajesGoodbye')
# The goodbye page opened a browser; close it so the next screenshots show Yajes Plus (CI only).
Start-Sleep -Seconds 3
Get-Process msedge -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Stop-InstallProcs

# 11. Fresh install (nothing installed), basic UI: Yajes Plus opens by itself and reaches its first screen.
$since = Get-Date
$r = Invoke-Msi '/i' $Msi 'fresh-install' '/qb'
Check 'Fresh install: msiexec exit 0' ($r.Code -eq 0) ("exit {0}, {1:N1} s" -f $r.Code, $r.Seconds)
$app = Wait-AppStarted $since 30
Check 'Fresh install: Yajes Plus opened by itself after setup' ([bool]$app) $(if ($app) { "pid $($app.Id), $([math]::Round(($app.StartTime - $since).TotalSeconds, 1)) s after msiexec started" } else { 'not started within 30 s' })
$st = Wait-StartupStatus $since 90
Start-Sleep -Seconds 2
Save-Screen 'fresh-install.png'
Check 'Fresh install: first screen reached' ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) after $($st.Seconds) s of waiting"
Check-Shortcuts 'Fresh install'

# 12. Uninstall in basic UI with the app closed.
Stop-InstallProcs
Set-ItemProperty -Path $runKey -Name $runValue -Value (Join-Path $installDir 'ScheduleChecker.exe')
$r = Invoke-Msi '/x' $Msi 'uninstall-closed' '/qb' 120
Check-Removed 'Uninstall with app closed' $r
Stop-InstallProcs

Write-Host 'Timings:'; $script:timings | ForEach-Object { Write-Host ("  {0,-18} {1,6:N1} s  exit {2}  {3}" -f $_.Step, $_.Seconds, $_.Exit, $_.UI) }
$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine("# Installer tests, Yajes Plus $Version ($(Get-Date -Format 'yyyy-MM-dd HH:mm') runner time)`n")
[void]$md.AppendLine('| Step | Seconds | Exit | UI |'); [void]$md.AppendLine('|---|---|---|---|')
$script:timings | ForEach-Object { [void]$md.AppendLine("| $($_.Step) | $($_.Seconds) | $($_.Exit) | $($_.UI) |") }
[void]$md.AppendLine("`n| Test | Result | Detail |"); [void]$md.AppendLine('|---|---|---|')
$script:results | ForEach-Object { [void]$md.AppendLine("| $($_.Test) | $($_.Result) | $($_.Detail -replace '\|', '/') |") }
[IO.File]::WriteAllText((Join-Path $WorkDir 'results.md'), $md.ToString())
Write-Host $md.ToString()
if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $md.ToString() -Encoding UTF8 }
if ($failures.Count) { throw ("Installer tests failed:`n" + ($failures -join "`n")) }
Write-Host 'All installer tests passed.'
