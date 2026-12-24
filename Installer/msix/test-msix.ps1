param(
    [Parameter(Mandatory = $true)][string]$Msix,          # YajesPlus-<version>-testsigned.msix (make-msix.ps1 -TestSign)
    [Parameter(Mandatory = $true)][string]$Cer,           # YajesPlus-msix-test.cer (its throwaway certificate)
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$IdentityName,
    [Parameter(Mandatory = $true)][string]$EngineZip,     # tools\gosom\out\YajesPlus-MapsEngine-*.zip (maps-engine.json beside it)
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'msix-test')
)
# The Microsoft Store package on a clean Windows runner, the way a Store install runs:
#   trust the throwaway test certificate, Add-AppxPackage, start the app through its execution alias from System32
#   (like the Windows sign-in entry), reach the first real screen, the process runs from WindowsApps with package
#   identity, startup-status.txt is in the real %LocalAppData%\YajesPlus (write virtualization off), nothing is written
#   to the install folder, the packaged app downloads the Google Maps engine into the real %LocalAppData%, then
#   Remove-AppxPackage removes the app and keeps the user's data (same as the MSI uninstall).
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$Msix = (Resolve-Path $Msix).Path; $Cer = (Resolve-Path $Cer).Path; $EngineZip = (Resolve-Path $EngineZip).Path
$results = New-Object System.Collections.ArrayList
$failures = New-Object System.Collections.ArrayList
function Check([string]$test, [bool]$ok, [string]$detail = '') {
    [void]$results.Add([pscustomobject]@{ Test = $test; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $test  $detail" } else { [void]$failures.Add($test); Write-Host "::error::$test $detail" }
}
function Stop-App {
    Get-Process YajesPlus, WaSender, ScheduleChecker -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'msedgewebview2.exe' -and $_.CommandLine -like '*YajesPlus*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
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
    } catch { Write-Host "Screenshot not available: $($_.Exception.Message)" }
}

$localRoot = Join-Path $env:LOCALAPPDATA 'YajesPlus'
$statusFile = Join-Path $localRoot 'startup-status.txt'
$crashLog = Join-Path $localRoot 'yajesplus_crash.log'
$alias = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\YajesPlus.exe'

Stop-App
Get-AppxPackage -Name $IdentityName -ErrorAction SilentlyContinue | Remove-AppxPackage -ErrorAction SilentlyContinue

# 1. Install like a sideloaded Store package: trust the throwaway certificate, then Add-AppxPackage.
$appModel = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
if (-not (Test-Path $appModel)) { New-Item -Path $appModel -Force | Out-Null }
Set-ItemProperty -Path $appModel -Name AllowAllTrustedApps -Value 1 -Type DWord
Import-Certificate -FilePath $Cer -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople' | Out-Null
$watch = [Diagnostics.Stopwatch]::StartNew()
try { Add-AppxPackage -Path $Msix -ForceApplicationShutdown; $installError = '' } catch { $installError = $_.Exception.Message }
$watch.Stop()
$pkg = Get-AppxPackage -Name $IdentityName
Check 'MSIX: Add-AppxPackage installs the package' ($null -ne $pkg) ("{0:N1} s {1}" -f $watch.Elapsed.TotalSeconds, $installError)
if (-not $pkg) {
    Get-AppPackageLog -ActivityID (Get-AppxLastError -ErrorAction SilentlyContinue) -ErrorAction SilentlyContinue | Select-Object -First 30 | Format-List | Out-Host
    throw "MSIX install failed: $installError"
}
Check 'MSIX: installed version' ($pkg.Version -eq "$Version.0") $pkg.Version
Check 'MSIX: x86, full trust desktop app' ($pkg.Architecture -eq 'X86' -and $pkg.SignatureKind -ne 'None') "$($pkg.Architecture) $($pkg.SignatureKind)"
$installDir = $pkg.InstallLocation
Write-Host "Installed at $installDir ($($pkg.PackageFullName))"
Check 'MSIX: YajesPlus.exe and the WebUI are in the package' ((Test-Path "$installDir\YajesPlus.exe") -and (Test-Path "$installDir\WebUI\index.html") -and (Test-Path "$installDir\resources.pri")) $installDir
Check 'MSIX: execution alias YajesPlus.exe exists' (Test-Path $alias) $alias
$engineShipped = @(Get-ChildItem $installDir -Recurse -File -Include google-maps-scraper.exe, chromedriver.exe, node.exe -ErrorAction SilentlyContinue)
Check 'MSIX: no Google Maps engine or ChromeDriver inside the package (downloaded on first use)' ($engineShipped.Count -eq 0) "$($engineShipped.Count) files"
$before = @{}
Get-ChildItem $installDir -Recurse -File | ForEach-Object { $before[$_.FullName] = $_.LastWriteTimeUtc.Ticks }

# 2. First start through the alias from System32 (the Windows sign-in entry and the daily Maps task use the alias).
Remove-Item $crashLog -Force -ErrorAction SilentlyContinue
$since = Get-Date
Start-Process $alias -WorkingDirectory "$env:SystemRoot\System32" | Out-Null
$state = 'none'; $text = ''
$limit = (Get-Date).AddSeconds(120)
do {
    Start-Sleep -Milliseconds 500
    if ((Test-Path $statusFile) -and (Get-Item $statusFile).LastWriteTime -ge $since.AddSeconds(-1)) {
        $text = Get-Content $statusFile -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
        foreach ($s in 'activation-ready', 'workspace-ready', 'startup-timeout') { if ($text -and $text.Contains($s)) { $state = $s } }
    }
} while ($state -eq 'none' -and (Get-Date) -lt $limit)
$seconds = [math]::Round(((Get-Date) - $since).TotalSeconds, 1)
Start-Sleep -Seconds 2
Save-Screen 'msix-app-started.png'
Write-Host "startup-status.txt:`n$text"
Check 'MSIX: first start reaches the activation screen' ($state -eq 'activation-ready' -or $state -eq 'workspace-ready') "$state in $seconds s"
Check 'MSIX: the app knows it runs from the Store package (self-update off)' ($text -and $text.Contains("package: $IdentityName")) (($text -split "`r?`n" | Where-Object { $_ -like '*package:*' }) -join ' ')
$proc = Get-Process YajesPlus -ErrorAction SilentlyContinue | Where-Object { $_.Path } | Select-Object -First 1
Check 'MSIX: YajesPlus.exe runs from the package folder' ($proc -and $proc.Path.StartsWith($installDir, [StringComparison]::OrdinalIgnoreCase)) $(if ($proc) { $proc.Path } else { 'not running' })
Check 'MSIX: data in the real %LocalAppData%\YajesPlus (no private virtual copy)' ((Test-Path (Join-Path $localRoot 'Data\SysFiles\db.db')) -and (Test-Path $statusFile)) $localRoot
$virtual = Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalCache\Local\YajesPlus"
Check 'MSIX: nothing redirected into the package private folder' (-not (Test-Path $virtual)) $virtual
$crashed = Test-Path $crashLog
if ($crashed) { Write-Host (Get-Content $crashLog -Raw) }
Check 'MSIX: no crash log' (-not $crashed)
Stop-App
$changed = @(Get-ChildItem $installDir -Recurse -File | Where-Object { -not $before.ContainsKey($_.FullName) -or $before[$_.FullName] -ne $_.LastWriteTimeUtc.Ticks })
Check 'MSIX: nothing written to the install folder' ($changed.Count -eq 0) (($changed | Select-Object -First 5 | ForEach-Object { $_.FullName }) -join ', ')

# 3. The packaged app downloads the Google Maps engine into the real %LocalAppData%\YajesPlus\maps-engine (from a local
#    copy of the release download, so the test does not depend on a published release).
$engine = Get-Content (Join-Path (Split-Path $EngineZip) 'maps-engine.json') -Raw | ConvertFrom-Json
$engineDir = Join-Path $localRoot "maps-engine\$($engine.id)"
Remove-Item (Join-Path $localRoot 'maps-engine') -Recurse -Force -ErrorAction SilentlyContinue
$feed = Join-Path $WorkDir 'feed'
New-Item -ItemType Directory -Force -Path $feed | Out-Null
Copy-Item $EngineZip $feed -Force
$port = 8766
$server = Start-Process python -ArgumentList @('-m', 'http.server', $port, '--bind', '127.0.0.1', '--directory', "`"$feed`"") -WindowStyle Hidden -PassThru
Start-Sleep -Seconds 2
$json = Join-Path $WorkDir 'msix-engine-install.json'
$env:YAJES_MAPS_ENGINE_URL = "http://127.0.0.1:$port/$($engine.asset)"
try { $p = Start-Process $alias -ArgumentList @('--maps-engine-install', "`"$json`"") -WorkingDirectory "$env:SystemRoot\System32" -PassThru }
finally { Remove-Item Env:\YAJES_MAPS_ENGINE_URL }
$done = $p.WaitForExit(300000)
if (-not $done) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
# The alias may hand off to the packaged process; wait for that one too.
$limit = (Get-Date).AddSeconds(300)
while (-not (Test-Path $json) -and (Get-Date) -lt $limit) { Start-Sleep -Seconds 1 }
Start-Sleep -Seconds 1
if (-not $server.HasExited) { Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue }
$install = if (Test-Path $json) { Get-Content $json -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{ ok = $false; error = 'no result file' } }
Check 'MSIX: the packaged app installs the Google Maps engine' ($install.ok -eq $true) "$($install.source) $($install.error)"
Check 'MSIX: the engine is in the real %LocalAppData%\YajesPlus\maps-engine' ((Test-Path (Join-Path $engineDir 'engine.ok')) -and (Test-Path (Join-Path $engineDir 'google-maps-scraper.exe'))) $engineDir
Check 'MSIX: the engine is not inside the package folder' (@(Get-ChildItem $installDir -Recurse -File -Filter google-maps-scraper.exe -ErrorAction SilentlyContinue).Count -eq 0)

# 4. Remove-AppxPackage removes the app; the user's data stays (same as the MSI uninstall).
Stop-App
try { Remove-AppxPackage -Package $pkg.PackageFullName; $removeError = '' } catch { $removeError = $_.Exception.Message }
Check 'MSIX: Remove-AppxPackage removes the app' ($null -eq (Get-AppxPackage -Name $IdentityName)) $removeError
Check 'MSIX: uninstall keeps the user data' (Test-Path (Join-Path $localRoot 'Data\SysFiles\db.db'))
Check 'MSIX: uninstall removes the alias' (-not (Test-Path $alias))
Get-ChildItem 'Cert:\LocalMachine\TrustedPeople' | Where-Object { $_.FriendlyName -eq 'Yajes Plus MSIX test (throwaway)' } | Remove-Item -Force -ErrorAction SilentlyContinue

$md = New-Object Text.StringBuilder
[void]$md.AppendLine("### Microsoft Store package (MSIX) install test`n")
[void]$md.AppendLine('| Test | Result | Detail |'); [void]$md.AppendLine('|---|---|---|')
foreach ($r in $results) { [void]$md.AppendLine("| $($r.Test) | $($r.Result) | $(($r.Detail -replace '\|', '/')) |") }
[IO.File]::WriteAllText((Join-Path $WorkDir 'msix-results.md'), $md.ToString(), (New-Object Text.UTF8Encoding($false)))
if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $md.ToString() -Encoding UTF8 }
if ($failures.Count) { Write-Host "MSIX test failures: $($failures -join '; ')"; exit 1 }
Write-Host 'MSIX tests passed'
exit 0
