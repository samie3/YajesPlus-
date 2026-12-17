param(
    [Parameter(Mandatory = $true)][string]$Msi,
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$PreviousMsiUrl = '',
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'installer-test')
)
# Real install tests on a clean Windows runner:
#   upgrade from the previous release, same version blocked (exact MSI and a rebuild), downgrade blocked,
#   then start the installed app and ScheduleChecker from System32 (a different working directory) and
#   check that SysFiles\db.db exists and nothing crashed.
$ErrorActionPreference = 'Stop'
$upgradeCode = '{6F1C3B2A-8D4E-4B7A-9C21-5E0F7A3D2B11}'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$Msi = (Resolve-Path $Msi).Path
$failures = New-Object System.Collections.ArrayList
$script:timings = New-Object System.Collections.ArrayList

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

function Fail([string]$message) { [void]$failures.Add($message); Write-Host "::error::$message" }

function Invoke-Msi([string]$what, [string]$path, [string]$name, [string]$ui = '/qn') {
    $log = Join-Path $WorkDir "$name.log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process msiexec.exe -ArgumentList @($what, "`"$path`"", $ui, '/norestart', '/l*v', "`"$log`"") -Wait -PassThru
    $watch.Stop()
    Write-Host ("msiexec {0} {1} {2} -> exit {3} in {4:N1} s" -f $what, (Split-Path $path -Leaf), $ui, $p.ExitCode, $watch.Elapsed.TotalSeconds)
    [void]$script:timings.Add(("{0,-14} {1,6:N1} s  exit {2}" -f $name, $watch.Elapsed.TotalSeconds, $p.ExitCode))
    if ($p.ExitCode -ne 0 -and (Test-Path $log)) {
        $bytes = [IO.File]::ReadAllBytes($log)
        $text = if ($bytes.Length -gt 1 -and $bytes[1] -eq 0) { [Text.Encoding]::Unicode.GetString($bytes) } else { [Text.Encoding]::Default.GetString($bytes) }
        $text -split "`r?`n" | Where-Object { $_ -match 'LaunchCondition|already installed|newer version|Return value 3|Error \d+' } | Select-Object -First 15 | ForEach-Object { Write-Host "    $_" }
    }
    return [pscustomobject]@{ Code = $p.ExitCode; Log = $log }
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

function LogHas([string]$log, [string]$text) {
    if (-not (Test-Path $log)) { return $false }
    $bytes = [IO.File]::ReadAllBytes($log)
    $content = if ($bytes.Length -gt 1 -and ($bytes[1] -eq 0 -or ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE))) { [Text.Encoding]::Unicode.GetString($bytes) } else { [Text.Encoding]::Default.GetString($bytes) }
    return $content.Contains($text)
}

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Yajes Plus'
$exe = Join-Path $installDir 'YajesPlus.exe'

# 1. Previous release first, so the upgrade path is real. Reproduce the old ScheduleChecker crash on it.
$previousMsi = $null
if ($PreviousMsiUrl) {
    $previousMsi = Join-Path $WorkDir 'previous.msi'
    Invoke-WebRequest -Uri $PreviousMsiUrl -OutFile $previousMsi -UseBasicParsing
    $r = Invoke-Msi '/i' $previousMsi 'previous-install'
    if ($r.Code -ne 0) { Fail "Previous release did not install (exit $($r.Code))." }
    [void](Show-Installed 'previous release')
    $oldChecker = Join-Path $installDir 'ScheduleChecker.exe'
    if (Test-Path $oldChecker) {
        $sys = Join-Path $env:ProgramData 'YajesPlus\SysFiles\db.db'
        $sysOld = Join-Path $env:ProgramData 'WaSender_original\SysFiles\db.db'
        Write-Host "Before 1.0.8: db.db in ProgramData: $((Test-Path $sys) -or (Test-Path $sysOld))"
        $p = Start-Process $oldChecker -WorkingDirectory "$env:SystemRoot\System32" -PassThru
        $exited = $p.WaitForExit(20000)
        if ($exited) { Write-Host "Previous ScheduleChecker exited by itself (code $($p.ExitCode))." }
        else { Write-Host 'Reproduced on the previous release: ScheduleChecker is stuck (the unhandled db.db exception dialog). Stopping it.'; Stop-Process -Id $p.Id -Force }
    }
}

# 2. Install the new version (upgrade in place) while the previous version is running.
Write-Host ("MSI: {0:N1} MiB, {1} files, {2} components" -f ((Get-Item $Msi).Length / 1MB), (Msi-Count $Msi 'File'), (Msi-Count $Msi 'Component'))
$running = $null
if ($previousMsi -and (Test-Path $exe)) { $running = Start-Process $exe -PassThru; Start-Sleep -Seconds 8; Write-Host "Previous Yajes Plus running during upgrade: $(-not $running.HasExited)" }
$r = Invoke-Msi '/i' $Msi 'install'
if ($r.Code -ne 0) { Fail "New MSI did not install (exit $($r.Code))." }
$items = Show-Installed 'install'
if ($items.Count -ne 1 -or $items[0].Version -ne $Version) { Fail "Expected exactly one Yajes Plus $Version after install, found: $(($items | ForEach-Object { $_.Version }) -join ', ')" }
if ($r.Code -eq 3010) { Fail 'Install asked for a restart.' }
if ($running -and -not $running.HasExited) { Fail 'The running copy was not closed by the upgrade.'; Stop-Process -Id $running.Id -Force }
$installedFiles = Get-ChildItem $installDir -Recurse -File
Write-Host ("Installed: {0} files, {1:N1} MiB" -f $installedFiles.Count, (($installedFiles | Measure-Object Length -Sum).Sum / 1MB))
if (Test-Path (Join-Path $installDir 'x86\sqlite3.dll')) { Fail 'x86\sqlite3.dll should no longer be installed.' }
$script:arp = $null
Show-Arp
if (-not $script:arp) { Fail 'No Programs and Features entry found.' }
else {
    if ($script:arp.Publisher -ne 'Yajes') { Fail "Publisher is '$($script:arp.Publisher)', expected 'Yajes'." }
    $icon = Get-ChildItem 'HKCU:\Software\Microsoft\Installer\Products' -ErrorAction SilentlyContinue | ForEach-Object { Get-ItemProperty $_.PSPath } | Where-Object { $_.ProductName -eq 'Yajes Plus' } | Select-Object -First 1 -ExpandProperty ProductIcon
    Write-Host "Programs and Features icon (ProductIcon): $icon"
    if (-not $icon -or -not (Test-Path $icon)) { Fail 'Programs and Features has no product icon.' }
    if ($script:arp.URLInfoAbout -ne 'https://yaajes.com') { Fail 'URLInfoAbout is not https://yaajes.com.' }
}
foreach ($f in @('YajesPlus.exe', 'db.db', 'chatTemplate.csv', 'wapi.js', 'ScheduleChecker.exe', 'drivers\chromedriver.exe', 'WebUI\index.html', 'WebUI\logo.png')) {
    if (-not (Test-Path (Join-Path $installDir $f))) { Fail "Installed folder is missing $f" }
}

# 3. Same MSI again: must stop with the same-version message and change nothing.
$r = Invoke-Msi '/i' $Msi 'same-exact'
if ($r.Code -eq 0) { Fail 'Running the same MSI again succeeded; it should have been blocked.' }
if (-not (LogHas $r.Log "is already installed on this PC")) { Fail 'Same MSI again: the already-installed message is not in the log.' } else { Write-Host 'Same MSI again: blocked with the already-installed message.' }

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
    Write-Host "Rebuild copy has ProductCode $newCode and a new PackageCode."
} catch { Fail "Could not make a same-version rebuild copy: $($_.Exception.Message)" }
if ($patched) {
$r = Invoke-Msi '/i' $copy 'same-rebuild'
if ($r.Code -eq 0) { Fail 'A rebuild of the same version installed; it should have been blocked.' }
if (-not (LogHas $r.Log "is already installed on this PC")) { Fail 'Same version rebuild: the already-installed message is not in the log.' } else { Write-Host 'Same version rebuild: blocked with the already-installed message.' }
}
$items = Show-Installed 'same-version attempts'
if ($items.Count -ne 1 -or $items[0].Version -ne $Version) { Fail 'Same-version attempts changed what is installed.' }

# 5. Downgrade to the previous release: must be blocked.
if ($previousMsi) {
    $r = Invoke-Msi '/i' $previousMsi 'downgrade'
    if ($r.Code -eq 0) { Fail 'Downgrade to the previous release succeeded; it should have been blocked.' }
    elseif (-not ((LogHas $r.Log 'newer version of Yajes Plus is already installed') -or (LogHas $r.Log 'A newer version of Yajes Plus'))) { Fail 'Downgrade: the newer-version message is not in the log.' }
    else { Write-Host 'Downgrade: blocked with the newer-version message.' }
    $items = Show-Installed 'downgrade attempt'
    if ($items.Count -ne 1 -or $items[0].Version -ne $Version) { Fail 'Downgrade attempt changed what is installed.' }
}

# 6. Start the installed app from a different working directory (like Windows autostart) on a fresh data folder.
$data = Join-Path $env:ProgramData 'YajesPlus'
$sysDb = Join-Path $data 'SysFiles\db.db'
if (Test-Path $sysDb) { Remove-Item $sysDb -Force }
$crashLog = Join-Path $env:LOCALAPPDATA 'YajesPlus\yajesplus_crash.log'
if (Test-Path $crashLog) { Remove-Item $crashLog -Force }
$app = Start-Process $exe -WorkingDirectory "$env:SystemRoot\System32" -PassThru
Start-Sleep -Seconds 25
try {
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $bmp.Save((Join-Path $WorkDir 'app-started.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
} catch { Write-Host "Screenshot not available: $($_.Exception.Message)" }
if ($app.HasExited) { Fail "YajesPlus.exe exited early (code $($app.ExitCode))." } else { Write-Host 'YajesPlus.exe is running.' }
$folderName = 'YajesPlus'
$bootstrap = Join-Path $env:LOCALAPPDATA 'WASender\datafolder.txt'
if (Test-Path $bootstrap) { $folderName = (Get-Content $bootstrap -Raw).Trim() }
$sysDb = Join-Path $env:ProgramData "$folderName\SysFiles\db.db"
if (-not (Test-Path $sysDb)) { Fail "SysFiles\db.db was not created at $sysDb." } else { Write-Host "Created $sysDb ($((Get-Item $sysDb).Length) bytes)." }
if (Test-Path $crashLog) { Write-Host (Get-Content $crashLog -Raw); Fail 'The app wrote a crash log.' }
$errors = Join-Path $env:ProgramData "$folderName\ErrorLogger"
if (Test-Path $errors) { Get-ChildItem $errors -Recurse -File | ForEach-Object { Write-Host "--- $($_.Name)"; Get-Content $_.FullName -TotalCount 20 } }

# 7. ScheduleChecker from System32 (how Windows starts it at sign-in): must not hit the db.db dialog.
$checker = Start-Process (Join-Path $installDir 'ScheduleChecker.exe') -WorkingDirectory "$env:SystemRoot\System32" -PassThru
if ($checker.WaitForExit(30000)) { Write-Host "ScheduleChecker finished by itself (exit $($checker.ExitCode)), no schedules pending." }
else { Stop-Process -Id $checker.Id -Force; Fail 'ScheduleChecker did not finish within 30 s (likely an error dialog).' }
Get-Process YajesPlus, ScheduleChecker -ErrorAction SilentlyContinue | Stop-Process -Force

# 8. Uninstall (basic UI, like Settings > Apps) while the app is open: it must close the app, finish, and open the goodbye page.
$running = Start-Process $exe -PassThru
Start-Sleep -Seconds 8
$browsersBefore = @(Get-Process msedge, chrome, firefox -ErrorAction SilentlyContinue).Count
$r = Invoke-Msi '/x' $Msi 'uninstall' '/qb'
if ($r.Code -ne 0) { Fail "Uninstall failed (exit $($r.Code))." }
if (-not $running.HasExited) { Fail 'Uninstall did not close the running app.'; Stop-Process -Id $running.Id -Force }
if (LogHas $r.Log 'Doing action: YajesGoodbye') { Write-Host 'Goodbye page action ran after removal.' } else { Fail 'Goodbye page action did not run on uninstall.' }
Start-Sleep -Seconds 6
Write-Host ("Browser processes before/after uninstall: {0} / {1}" -f $browsersBefore, @(Get-Process msedge, chrome, firefox -ErrorAction SilentlyContinue).Count)
if (Test-Path $installDir) { $left = @(Get-ChildItem $installDir -Recurse -File); if ($left.Count) { Fail "Uninstall left $($left.Count) files in $installDir" } }
$items = Show-Installed 'uninstall'
if ($items.Count -ne 0) { Fail 'Yajes Plus is still registered after uninstall.' }

Write-Host 'Timings:'; $script:timings | ForEach-Object { Write-Host "  $_" }
if ($failures.Count) { throw ("Installer tests failed:`n" + ($failures -join "`n")) }
Write-Host 'All installer tests passed.'
