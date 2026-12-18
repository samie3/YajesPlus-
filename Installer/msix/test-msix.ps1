<#
.SYNOPSIS
Smoke test of the test-signed MSIX on a clean Windows runner: trust the test certificate, install the package,
start the app the way Start does, check it reaches its first screen, check where it wrote, then uninstall.
Writes results.md, the app's startup-status.txt, a screenshot and a list of written files to -WorkDir.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Msix,
    [Parameter(Mandatory = $true)][string]$Cer,
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'msix-test')
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$failures = New-Object System.Collections.ArrayList
$results = New-Object System.Collections.ArrayList
function Check([string]$test, [bool]$ok, [string]$detail = '') {
    [void]$results.Add([pscustomobject]@{ Test = $test; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $test  $detail" } else { [void]$failures.Add($test); Write-Host "::error::$test $detail" }
}
function Note([string]$test, [string]$detail) {
    [void]$results.Add([pscustomobject]@{ Test = $test; Result = 'INFO'; Detail = $detail }); Write-Host "INFO  $test  $detail"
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
function Stop-App {
    foreach ($name in 'YajesPlus', 'ScheduleChecker', 'WaSender') {
        Get-Process $name -ErrorAction SilentlyContinue | ForEach-Object { & taskkill.exe /F /T /PID $_.Id 2>&1 | Out-Null }
    }
    Start-Sleep -Seconds 2
}
# Files changed since $since under a folder (best effort; locked or denied folders are skipped).
function Get-Written([string]$root, [datetime]$since, [string[]]$skip = @()) {
    if (-not (Test-Path $root)) { return @() }
    Get-ChildItem $root -Recurse -File -Force -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -ge $since -or $_.CreationTime -ge $since } |
        Where-Object { $f = $_.FullName; -not ($skip | Where-Object { $f.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }) } |
        ForEach-Object { $_.FullName }
}

$Msix = (Resolve-Path $Msix).Path
$local = $env:LOCALAPPDATA
$realData = Join-Path $local 'YajesPlus'
$hadRealData = Test-Path $realData

# 1. Trust the throwaway test certificate (machine TrustedPeople) and install.
Import-Certificate -FilePath $Cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
$since = (Get-Date).AddSeconds(-2)
$watch = [Diagnostics.Stopwatch]::StartNew()
try { Add-AppxPackage -Path $Msix -ForceApplicationShutdown; $installed = $true }
catch { $installed = $false; Write-Host $_.Exception.Message; Get-AppxLog -All -ErrorAction SilentlyContinue | Select-Object -First 40 | Format-List | Out-String | Write-Host }
$pkg = Get-AppxPackage | Where-Object { $_.InstallLocation -and (Test-Path (Join-Path $_.InstallLocation 'YajesPlus.exe')) } | Select-Object -First 1
Check 'Install test-signed MSIX (Add-AppxPackage)' ($installed -and $pkg) $(if ($pkg) { "$($pkg.PackageFullName) in $([math]::Round($watch.Elapsed.TotalSeconds,1)) s" } else { 'not installed' })
if (-not $pkg) { $results | Format-Table -AutoSize | Out-String | Write-Host; exit 1 }
$pfn = $pkg.PackageFamilyName
$installDir = $pkg.InstallLocation
$pkgData = Join-Path $local "Packages\$pfn"
$pkgLocal = Join-Path $pkgData 'LocalCache\Local\YajesPlus'
$statusFile = Join-Path $pkgLocal 'startup-status.txt'
Note 'Package' "$pfn, signature $($pkg.SignatureKind), install folder $installDir"
$installFiles = (Get-ChildItem $installDir -Recurse -File -Force | Measure-Object).Count
$alias = Join-Path $local 'Microsoft\WindowsApps\YajesPlus.exe'
Check 'Execution alias YajesPlus.exe registered' (Test-Path $alias) $alias
$sizeMB = [math]::Round(((Get-ChildItem $installDir -Recurse -File -Force | Measure-Object Length -Sum).Sum) / 1MB, 1)
Note 'Installed size' "$sizeMB MiB, $installFiles files"

# 2. Start it the way the Start menu does (package identity), from System32 like a shortcut would.
$since = Get-Date
$app = $null
try { $app = Get-StartApps | Where-Object { $_.AppID -like "$pfn!*" } | Select-Object -First 1 } catch { }
Note 'Start menu entry' $(if ($app) { "$($app.Name) ($($app.AppID))" } else { 'Get-StartApps not available or no entry' })
Start-Process explorer.exe -ArgumentList "shell:AppsFolder\$pfn!YajesPlus" -WorkingDirectory "$env:SystemRoot\System32"
$state = 'none'; $text = ''
$limit = (Get-Date).AddSeconds(120)
do {
    Start-Sleep -Milliseconds 500
    foreach ($candidate in $statusFile, (Join-Path $realData 'startup-status.txt')) {
        if ((Test-Path $candidate) -and (Get-Item $candidate).LastWriteTime -ge $since.AddSeconds(-1)) {
            $text = Get-Content $candidate -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
            foreach ($s in 'activation-ready', 'workspace-ready', 'startup-timeout') { if ($text -and $text.Contains($s)) { $state = $s } }
        }
    }
} while ($state -eq 'none' -and (Get-Date) -lt $limit)
Start-Sleep -Seconds 3
Save-Screen 'msix-app-started.png'
if ($text) { [IO.File]::WriteAllText((Join-Path $WorkDir 'startup-status.txt'), $text) }
Write-Host "startup-status.txt:`n$text"
$proc = Get-Process YajesPlus -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($installDir, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
Check 'App process runs from the package' ([bool]$proc) $(if ($proc) { $proc.Path } else { 'no YajesPlus.exe from the install folder' })
Check 'App reaches its first screen (activation or workspace)' ($state -eq 'activation-ready' -or $state -eq 'workspace-ready') $state
Check 'Startup status written to the per-package LocalAppData folder' (Test-Path $statusFile) $statusFile
$crash = Join-Path $pkgLocal 'yajesplus_crash.log'
if (Test-Path $crash) { Write-Host (Get-Content $crash -Raw) }
Check 'No crash log' (-not (Test-Path $crash))

# 3. Where did it write? Nothing in the install folder (read-only) or in the real %LOCALAPPDATA%\YajesPlus;
#    per-user data lands in %LOCALAPPDATA%\Packages\<family>. ProgramData\YajesPlus is the vendor ProjectCommon.dll's
#    data root (accounts db, chrome profiles); listed for review.
Stop-App
$installNow = (Get-ChildItem $installDir -Recurse -File -Force | Measure-Object).Count
Check 'Install folder unchanged' ($installNow -eq $installFiles) "$installFiles -> $installNow files"
$realWritten = @(Get-Written $realData $since)
Check 'Nothing written to the real %LOCALAPPDATA%\YajesPlus' (($realWritten.Count -eq 0) -or $hadRealData) "$($realWritten.Count) files"
$pkgWritten = @(Get-Written $pkgData $since)
Check 'Per-user data written under %LOCALAPPDATA%\Packages\<family>' ($pkgWritten.Count -gt 0) "$($pkgWritten.Count) files"
$elsewhere = @()
$elsewhere += Get-Written $local $since @($pkgData, (Join-Path $local 'Temp'), (Join-Path $local 'Microsoft'), (Join-Path $local 'Packages'), (Join-Path $local 'ConnectedDevicesPlatform'))
$elsewhere += Get-Written $env:APPDATA $since @((Join-Path $env:APPDATA 'Microsoft'))
$elsewhere += Get-Written ([Environment]::GetFolderPath('MyDocuments')) $since
$programData = @(Get-Written $env:ProgramData $since @((Join-Path $env:ProgramData 'Microsoft'), (Join-Path $env:ProgramData 'Package Cache')))
$ours = @($elsewhere | Where-Object { $_ -match 'Yajes|WASender|WaSender' })
Check 'No app files outside per-package LocalAppData (user profile)' ($ours.Count -eq 0) $(($ours | Select-Object -First 10) -join '; ')
$oursPd = @($programData | Where-Object { $_ -match 'Yajes|WASender|WaSender|WaAutoreply' })
Note 'ProgramData writes (vendor ProjectCommon.dll data root)' $(if ($oursPd.Count) { "$($oursPd.Count) files, e.g. " + (($oursPd | Select-Object -First 5) -join '; ') } else { 'none' })
@("# Package data (%LOCALAPPDATA%\Packages\$pfn)") + $pkgWritten + @('', '# ProgramData') + $oursPd + @('', '# Other user-profile files matching Yajes/WASender') + $ours |
    Set-Content (Join-Path $WorkDir 'written-files.txt') -Encoding UTF8
$hkcuRun = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue
Note 'Real HKCU Run entry from ScheduleChecker' $(if ($hkcuRun -and $hkcuRun.PSObject.Properties['RUnONStartUpScheduleChecker']) { 'present (not virtualized)' } else { 'absent (virtualized; the manifest StartupTask replaces it)' })

# 4. Uninstall: the package and its per-user data must go.
$watch = [Diagnostics.Stopwatch]::StartNew()
Remove-AppxPackage -Package $pkg.PackageFullName
Start-Sleep -Seconds 3
$gone = -not (Get-AppxPackage | Where-Object { $_.PackageFullName -eq $pkg.PackageFullName })
Check 'Uninstall (Remove-AppxPackage)' $gone "$([math]::Round($watch.Elapsed.TotalSeconds,1)) s"
Check 'Per-user package data removed' (-not (Test-Path $pkgLocal)) $pkgLocal
Check 'Execution alias removed' (-not (Test-Path $alias))

$lines = @('| Test | Result | Detail |', '|---|---|---|') + ($results | ForEach-Object { "| $($_.Test) | $($_.Result) | $(($_.Detail -replace '\|', '/')) |" })
$lines | Set-Content (Join-Path $WorkDir 'results.md') -Encoding UTF8
if ($env:GITHUB_STEP_SUMMARY) { (@('## MSIX smoke test') + $lines) | Add-Content $env:GITHUB_STEP_SUMMARY -Encoding UTF8 }
if ($failures.Count) { Write-Host "$($failures.Count) check(s) failed: $($failures -join '; ')"; exit 1 }
Write-Host 'MSIX smoke test passed.'
