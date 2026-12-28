param(
    [Parameter(Mandatory = $true)][string]$Msix,          # YajesPlus-Store-<version>-testsigned.msix (make-msix.ps1 -TestSign)
    [Parameter(Mandatory = $true)][string]$Cer,           # YajesPlus-msix-test.cer (its throwaway certificate)
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$IdentityName,
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'store-msix-test')
)
# The Microsoft Store EDITION package on a clean Windows runner (docs/MICROSOFT-STORE.md "Store edition"):
#   install it like a Store install, start it through its alias, and check what certification looks at:
#   - it opens without an activation key (3-day trial), in Arabic, right to left, on the Store page (store.html);
#   - nothing executable is downloaded: no Google Maps engine, no ChromeDriver, and the Maps command line is refused;
#   - no WhatsApp Web automation is shipped or reachable: no injected page scripts in the package, no WhatsApp Web
#     profile created, no browser driver process;
#   - its data is package-private (LocalState), nothing is written to the install folder or the real %LocalAppData%;
#   - Remove-AppxPackage removes it with its data.
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$Msix = (Resolve-Path $Msix).Path; $Cer = (Resolve-Path $Cer).Path
$results = New-Object System.Collections.ArrayList
$failures = New-Object System.Collections.ArrayList
function Check([string]$test, [bool]$ok, [string]$detail = '') {
    [void]$results.Add([pscustomobject]@{ Test = $test; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $test  $detail" } else { [void]$failures.Add($test); Write-Host "::error::$test $detail" }
}
function Stop-App {
    Get-Process YajesPlus, chromedriver, google-maps-scraper -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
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

$alias = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\YajesPlus.exe'
$realRoot = Join-Path $env:LOCALAPPDATA 'YajesPlus'
Stop-App
Get-AppxPackage -Name $IdentityName -ErrorAction SilentlyContinue | Remove-AppxPackage -ErrorAction SilentlyContinue
$realBefore = Test-Path $realRoot

# 1. Install like a sideloaded Store package.
$appModel = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
if (-not (Test-Path $appModel)) { New-Item -Path $appModel -Force | Out-Null }
Set-ItemProperty -Path $appModel -Name AllowAllTrustedApps -Value 1 -Type DWord
Import-Certificate -FilePath $Cer -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople' | Out-Null
try { Add-AppxPackage -Path $Msix -ForceApplicationShutdown; $installError = '' } catch { $installError = $_.Exception.Message }
$pkg = Get-AppxPackage -Name $IdentityName
Check 'Store edition: Add-AppxPackage installs the package' ($null -ne $pkg) $installError
if (-not $pkg) {
    Get-AppPackageLog -ActivityID (Get-AppxLastError -ErrorAction SilentlyContinue) -ErrorAction SilentlyContinue | Select-Object -First 30 | Format-List | Out-Host
    throw "Store edition install failed: $installError"
}
Check 'Store edition: installed version' ($pkg.Version -eq "$Version.0") $pkg.Version
$installDir = $pkg.InstallLocation
$localState = Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState\YajesPlus"
$statusFile = Join-Path $localState 'startup-status.txt'
$crashLog = Join-Path $localState 'yajesplus_crash.log'
Write-Host "Installed at $installDir ($($pkg.PackageFullName)); data $localState"
Check 'Store edition: YajesPlus.exe, the Store page and resources.pri are in the package' ((Test-Path "$installDir\YajesPlus.exe") -and (Test-Path "$installDir\WebUI\store.html") -and (Test-Path "$installDir\WebUI\store.js") -and (Test-Path "$installDir\resources.pri")) $installDir
$manifestText = Get-Content (Join-Path $installDir 'AppxManifest.xml') -Raw
Check 'Store edition: manifest without unvirtualizedResources / write virtualization switches' (($manifestText -notmatch 'unvirtualizedResources') -and ($manifestText -notmatch 'WriteVirtualization'))
$caps = @([regex]::Matches($manifestText, 'Capability Name="([^"]+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
Check 'Store edition: capabilities are internetClient and runFullTrust only' (($caps -join ',') -eq 'internetClient,runFullTrust') ($caps -join ',')
$automation = @(Get-ChildItem $installDir -Recurse -File -Include wppconnect-wa.js, wa-bridge.js, wa-probe.js, wapi.js, chatTemplate.csv, ScheduleChecker.exe, WaSender.exe, chromedriver.exe, google-maps-scraper.exe, node.exe -ErrorAction SilentlyContinue)
Check 'Store edition: no WhatsApp Web page scripts, schedule helper, browser driver or Maps engine in the package' ($automation.Count -eq 0) (($automation | ForEach-Object { $_.Name }) -join ', ')
# 1.0.31: no WhatsApp Web automation code at all: no vendor WPPHelper.dll, no wa-js resource, none of the full workspace's
# screens, and no file (other than the app's own YajesPlus.exe and its legacy language tables) that names WhatsApp Web
# or its page script. YajesPlus.exe itself must not carry the wa-js bundle (Properties/WaJs.resx is MSI-only).
$vendor = @(Get-ChildItem $installDir -Recurse -File -Include WPPHelper.dll, *WaJs*.resources -ErrorAction SilentlyContinue)
Check 'Store edition: no vendor WhatsApp Web helper (WPPHelper.dll) in the package' ($vendor.Count -eq 0) (($vendor | ForEach-Object { $_.Name }) -join ', ')
$fullUi = @('WebUI\index.html', 'WebUI\app.js', 'WebUI\shell.js', 'WebUI\i18n.js', 'WebUI\p0.js', 'WebUI\pages', 'WebUI\vendor') | Where-Object { Test-Path (Join-Path $installDir $_) }
Check 'Store edition: none of the full workspace screens (index.html, pages, vendor) in the package' (@($fullUi).Count -eq 0) (@($fullUi) -join ', ')
$fonts = @('Cairo-Regular.woff2', 'Cairo-SemiBold.woff2', 'Cairo-Bold.woff2') | Where-Object { -not (Test-Path (Join-Path $installDir "WebUI\fonts\$_")) }
Check 'Store edition: the Arabic font is where store.css loads it (WebUI\fonts)' (@($fonts).Count -eq 0) (@($fonts) -join ', ')
$langCount = @(Get-ChildItem (Join-Path $installDir 'languages') -Filter *.json -ErrorAction SilentlyContinue | ForEach-Object { (Get-Content $_.FullName -Raw -Encoding UTF8 | ConvertFrom-Json).Count })
Check 'Store edition: ships the trimmed Store language tables (Arabic + English, fewer keys than the full app)' ($langCount.Count -eq 2 -and ($langCount | Where-Object { $_ -lt 1 -or $_ -ge 600 }).Count -eq 0) ($langCount -join ', ')
$latin = [Text.Encoding]::GetEncoding(28591); $utf16 = [Text.Encoding]::Unicode; $utf8 = New-Object Text.UTF8Encoding($false)
# 1.0.34: the app's own files (YajesPlus.exe, its language tables, the Store page, resources.pri, the manifest) carry
# none of the words below, not even in code the Store edition never runs: no WhatsApp Web / wa-js / WPP names or
# addresses, no "scan the QR code", no bulk / unlimited / spam / blast wording. Third-party libraries are only checked
# for WhatsApp Web automation (their compiled bytes hold random "QR" pairs and HtmlAgilityPack's own "unlimited");
# AppxSignature.p7x and AppxBlockMap.xml are signatures and base64 hashes.
$storeWords = '(?i)web\.whatsapp|wa-js|wppconnect|whats\s*app\s*web|\u0648\u0627\u062a\u0633\u0627\u0628 \u0648\u064a\u0628|scan the QR|QR code|\u0631\u0645\u0632 QR|unlimited|\u063a\u064a\u0631 \u0645\u062d\u062f\u0648\u062f|bulk|unofficial|maps\.google|spam|blast|\bmass\b'
$storeWordsCase = '\bWPP|\bQR\b'
$automationText = '(?i)web\.whatsapp|wa-js|wppconnect|WPPHelper|whatsapp\s*web'
$thirdParty = @('AeroWizard.dll', 'EPPlus.dll', 'FluentValidation.dll', 'HtmlAgilityPack.dll', 'MaterialSkin.dll', 'Microsoft.Bcl.AsyncInterfaces.dll', 'Microsoft.IO.RecyclableMemoryStream.dll', 'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'Models.dll', 'Newtonsoft.Json.dll', 'ProjectCommon.dll', 'System.Buffers.dll', 'System.Data.SQLite.dll', 'System.IO.Pipelines.dll', 'System.Memory.dll', 'System.Numerics.Vectors.dll', 'System.Resources.Extensions.dll', 'System.Runtime.CompilerServices.Unsafe.dll', 'System.Text.Encodings.Web.dll', 'System.Text.Json.dll', 'System.Threading.Tasks.Extensions.dll', 'System.ValueTuple.dll', 'SystemTask.Tacked.dll', 'TradeWright.TabControlExtra.dll', 'WebDriver.dll', 'WebView2Loader.dll', 'SQLite.Interop.dll')
$textHits = New-Object System.Collections.ArrayList
foreach ($file in Get-ChildItem $installDir -Recurse -File) {
    $rel = $file.FullName.Substring($installDir.Length).TrimStart('\')
    if ($rel -eq 'AppxSignature.p7x' -or $rel -eq 'AppxBlockMap.xml' -or $file.Extension -in @('.png', '.ttf', '.woff2', '.ico', '.xlsx')) { continue }
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $text = $latin.GetString($bytes) + "`n" + $utf8.GetString($bytes) + "`n" + $utf16.GetString($bytes) + "`n" + $(if ($bytes.Length -gt 1) { $utf16.GetString($bytes, 1, $bytes.Length - 1) } else { '' })
    if ($thirdParty -contains $file.Name) {
        if ($text -match $automationText) { [void]$textHits.Add("$rel ($($Matches[0]))") }
    } elseif ($text -match $storeWords) { [void]$textHits.Add("$rel ($($Matches[0]))") }
    elseif ($text -cmatch $storeWordsCase) { [void]$textHits.Add("$rel ($($Matches[0]))") }
}
Check 'Store edition: no file in the package names WhatsApp Web automation, QR sign-in or bulk / unlimited sending (YajesPlus.exe and languages included)' ($textHits.Count -eq 0) ($textHits -join ', ')
$before = @{}
Get-ChildItem $installDir -Recurse -File | ForEach-Object { $before[$_.FullName] = $_.LastWriteTimeUtc.Ticks }

# 2. First start through the alias: no activation screen, the Store page answers in Arabic.
Remove-Item $crashLog -Force -ErrorAction SilentlyContinue
$since = Get-Date
Start-Process $alias -WorkingDirectory "$env:SystemRoot\System32" | Out-Null
$text = ''
$limit = (Get-Date).AddSeconds(150)
do {
    Start-Sleep -Milliseconds 500
    if (Test-Path $statusFile) { $text = Get-Content $statusFile -Raw -Encoding UTF8 -ErrorAction SilentlyContinue }
} while (-not ($text -and $text.Contains('store-ui:')) -and -not ($text -and ($text.Contains('startup-timeout') -or $text.Contains('activation-ready'))) -and (Get-Date) -lt $limit)
$seconds = [math]::Round(((Get-Date) - $since).TotalSeconds, 1)
Start-Sleep -Seconds 20   # let anything that would start in the background start (it must not)
Save-Screen 'store-edition-started.png'
Write-Host "startup-status.txt:`n$text"
Check 'Store edition: opens without an activation key (no activation screen)' ($text -and $text.Contains('workspace-ready') -and -not $text.Contains('activation-ready') -and -not $text.Contains('not activated')) "$seconds s"
Check 'Store edition: built as the Store edition' ($text -and $text.Contains('edition: store'))
Check 'Store edition: runs with package identity' ($text -and $text.Contains("package: $IdentityName"))
Check 'Store edition: the Store page answered in Arabic, right to left' ($text -and $text.Contains('store-ui: lang=ar dir=rtl')) (($text -split "`r?`n" | Where-Object { $_ -like '*store-ui*' }) -join ' ')
$proc = Get-Process YajesPlus -ErrorAction SilentlyContinue | Where-Object { $_.Path } | Select-Object -First 1
Check 'Store edition: YajesPlus.exe runs from the package folder' ($proc -and $proc.Path.StartsWith($installDir, [StringComparison]::OrdinalIgnoreCase)) $(if ($proc) { $proc.Path } else { 'not running' })
$drivers = @(Get-Process chromedriver, google-maps-scraper, node -ErrorAction SilentlyContinue)
Check 'Store edition: no browser driver or Maps engine process' ($drivers.Count -eq 0) (($drivers | ForEach-Object { $_.ProcessName }) -join ', ')
$webviews = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'msedgewebview2.exe' -and $_.CommandLine -like '*YajesPlus*' -and $_.CommandLine -like '*Profiles*' })
Check 'Store edition: no WhatsApp Web account browser was started' ($webviews.Count -eq 0) "$($webviews.Count)"
Check 'Store edition: data is package-private (LocalState)' (Test-Path (Join-Path $localState 'Data\SysFiles\db.db')) $localState
Check 'Store edition: nothing written to the real %LocalAppData%\YajesPlus' ($realBefore -or -not (Test-Path $realRoot)) $realRoot
$profiles = @(Get-ChildItem (Join-Path $localState 'Data\Profiles') -Recurse -Directory -Filter EBWebView -ErrorAction SilentlyContinue)
Check 'Store edition: no WhatsApp Web session profile created' ($profiles.Count -eq 0) "$($profiles.Count)"
$downloaded = @(Get-ChildItem (Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)") -Recurse -File -Include chromedriver.exe, google-maps-scraper.exe, *.MapsEngine*.zip -ErrorAction SilentlyContinue)
Check 'Store edition: no driver or engine downloaded' ($downloaded.Count -eq 0 -and -not (Test-Path (Join-Path $localState 'maps-engine'))) (($downloaded | ForEach-Object { $_.FullName }) -join ', ')
$crashed = Test-Path $crashLog
if ($crashed) { Write-Host (Get-Content $crashLog -Raw) }
Check 'Store edition: no crash log' (-not $crashed)
Stop-App
$changed = @(Get-ChildItem $installDir -Recurse -File | Where-Object { -not $before.ContainsKey($_.FullName) -or $before[$_.FullName] -ne $_.LastWriteTimeUtc.Ticks })
Check 'Store edition: nothing written to the install folder' ($changed.Count -eq 0) (($changed | Select-Object -First 5 | ForEach-Object { $_.FullName }) -join ', ')

# 3. The Maps engine command line is refused (no download, no engine).
$json = Join-Path $WorkDir 'store-engine-install.json'
Remove-Item $json -Force -ErrorAction SilentlyContinue
$p = Start-Process $alias -ArgumentList @('--maps-engine-install', "`"$json`"") -WorkingDirectory "$env:SystemRoot\System32" -PassThru
[void]$p.WaitForExit(60000)
$wait = (Get-Date).AddSeconds(60)
while (-not (Test-Path $json) -and (Get-Date) -lt $wait) { Start-Sleep -Seconds 1 }
$answer = if (Test-Path $json) { Get-Content $json -Raw -Encoding UTF8 | ConvertFrom-Json } else { $null }
Check 'Store edition: the Maps engine install command is refused' ($answer -and $answer.ok -eq $false -and $answer.edition -eq 'store') $(if ($answer) { $answer.error } else { 'no result file' })
Check 'Store edition: still no Maps engine after the refused command' (-not (Test-Path (Join-Path $localState 'maps-engine')))
Stop-App

# 4. Remove-AppxPackage removes the app and its package-private data.
try { Remove-AppxPackage -Package $pkg.PackageFullName; $removeError = '' } catch { $removeError = $_.Exception.Message }
Check 'Store edition: Remove-AppxPackage removes the app' ($null -eq (Get-AppxPackage -Name $IdentityName)) $removeError
Start-Sleep -Seconds 3
Check 'Store edition: uninstall removes its data (package-private)' (-not (Test-Path $localState)) $localState
Get-ChildItem 'Cert:\LocalMachine\TrustedPeople' | Where-Object { $_.FriendlyName -eq 'Yajes Plus MSIX test (throwaway)' } | Remove-Item -Force -ErrorAction SilentlyContinue

$md = New-Object Text.StringBuilder
[void]$md.AppendLine("### Microsoft Store edition package install test`n")
[void]$md.AppendLine('| Test | Result | Detail |'); [void]$md.AppendLine('|---|---|---|')
foreach ($r in $results) { [void]$md.AppendLine("| $($r.Test) | $($r.Result) | $(($r.Detail -replace '\|', '/')) |") }
[IO.File]::WriteAllText((Join-Path $WorkDir 'store-msix-results.md'), $md.ToString(), (New-Object Text.UTF8Encoding($false)))
if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $md.ToString() -Encoding UTF8 }
if ($failures.Count) { Write-Host "Store edition test failures: $($failures -join '; ')"; exit 1 }
Write-Host 'Store edition package tests passed'
exit 0
