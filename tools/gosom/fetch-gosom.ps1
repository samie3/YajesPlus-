<#
.SYNOPSIS
Builds the Google Maps engine payload (google-maps-scraper, Playwright driver, Chrome headless shell).

.DESCRIPTION
Downloads the pinned gosom/google-maps-scraper Windows release, verifies its SHA-256,
installs the Playwright driver into .\payload\ms-playwright-go and the headless Chromium shell
into .\payload\ms-playwright, and writes the license notices. The full (headed) Chromium build is
removed because the app always runs the scraper headless. tools\gosom\pack-engine.py then packs the
payload into the zip that Yajes Plus downloads once, on first Google Maps use (it is not in the installer).
The notices text and file layout must stay byte-identical while the pinned versions do not change: an upgrade
from 1.0.8 keeps that version's engine only when every file matches the packed file list.
#>
[CmdletBinding()]
param(
    [string]$PayloadFolder = (Join-Path $PSScriptRoot 'payload')
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$Version = '1.30.1'
$AssetName = "google_maps_scraper-$Version-windows-amd64.exe"
$AssetSha256 = '6d99f69cb8d38a35cba7addd5b791fd16585d938ffb8f4fe44c1ec79feb3e773'
$AssetUrl = "https://github.com/gosom/google-maps-scraper/releases/download/v$Version/$AssetName"
$ExePath = Join-Path $PayloadFolder 'google-maps-scraper.exe'
$BrowsersPath = Join-Path $PayloadFolder 'ms-playwright'
$DriverPath = Join-Path $PayloadFolder 'ms-playwright-go'
$RequiredComponents = @(
    'ms-playwright\chromium_headless_shell-1248\chrome-headless-shell-win64\chrome-headless-shell.exe',
    'ms-playwright\ffmpeg-1013\ffmpeg-win64.exe',
    'ms-playwright\winldd-1007\PrintDeps.exe',
    'ms-playwright-go\node.exe',
    'ms-playwright-go\package\cli.js'
)

function Test-BrowserPayload {
    foreach ($component in $RequiredComponents) {
        if (-not (Test-Path -LiteralPath (Join-Path $PayloadFolder $component))) {
            return $false
        }
    }
    return $true
}

New-Item -ItemType Directory -Force -Path $PayloadFolder | Out-Null

if ((Test-Path -LiteralPath $ExePath) -and ((Get-FileHash -LiteralPath $ExePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $AssetSha256)) {
    Remove-Item -LiteralPath $ExePath -Force
}

if (-not (Test-Path -LiteralPath $ExePath)) {
    $download = Join-Path ([IO.Path]::GetTempPath()) $AssetName
    Invoke-WebRequest -Uri $AssetUrl -OutFile $download -UseBasicParsing
    $hash = (Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($hash -ne $AssetSha256) {
        Remove-Item -LiteralPath $download -Force
        throw "SHA-256 mismatch for $AssetName. Expected $AssetSha256, got $hash."
    }
    Move-Item -LiteralPath $download -Destination $ExePath -Force
}

if (-not (Test-BrowserPayload)) {
    $env:PLAYWRIGHT_BROWSERS_PATH = $BrowsersPath
    $env:PLAYWRIGHT_DRIVER_PATH = $DriverPath
    $env:PLAYWRIGHT_INSTALL_ONLY = '1'
    try {
        & $ExePath
        if ($LASTEXITCODE -ne 0) {
            throw "Browser installation exited with code $LASTEXITCODE."
        }
    }
    finally {
        Remove-Item Env:PLAYWRIGHT_INSTALL_ONLY -ErrorAction SilentlyContinue
        Remove-Item Env:PLAYWRIGHT_DRIVER_PATH -ErrorAction SilentlyContinue
        Remove-Item Env:PLAYWRIGHT_BROWSERS_PATH -ErrorAction SilentlyContinue
    }
}

# The scraper always launches headless, which uses chromium_headless_shell.
Get-ChildItem -LiteralPath $BrowsersPath -Directory -Filter 'chromium-*' | Remove-Item -Recurse -Force

# Keep the shipped payload lean. Chromium falls back to en-US when a UI locale pack is missing,
# so only the English and Arabic packs are kept. The Playwright driver only needs its runtime
# (cli.js, lib\*.js, package.json); the trace viewer, recorder UI, TypeScript types and helper
# scripts are development tools that the scraper never loads.
Get-ChildItem -LiteralPath $BrowsersPath -Directory -Filter 'chromium_headless_shell-*' | ForEach-Object {
    Get-ChildItem -LiteralPath $_.FullName -Recurse -File -Filter '*.pak' |
        Where-Object { $_.Directory.Name -eq 'locales' -and $_.Name -notmatch '^(en-US|ar)(_[A-Z]+)?\.pak$' } |
        Remove-Item -Force
}
$driverPackage = Join-Path $DriverPath 'package'
foreach ($unused in @('lib\vite', 'lib\tools\skills', 'types', 'bin')) {
    $target = Join-Path $driverPackage $unused
    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
}
Get-ChildItem -LiteralPath $driverPackage -File -Filter '*.md' -ErrorAction SilentlyContinue | Remove-Item -Force

if (-not (Test-BrowserPayload)) {
    throw 'The browser payload is incomplete after installation.'
}

$mitLicense = @'
MIT License

Copyright (c) 2023 Georgios Komninos

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
'@
Set-Content -LiteralPath (Join-Path $PayloadFolder 'LICENSE-google-maps-scraper.txt') -Value $mitLicense -Encoding UTF8

$notices = @"
Yajes Plus bundles the following open-source components.

1. google-maps-scraper $Version (gosom/google-maps-scraper)
   Source: https://github.com/gosom/google-maps-scraper/releases/tag/v$Version
   SHA-256 (windows-amd64): $AssetSha256
   License: MIT. The full license text is in LICENSE-google-maps-scraper.txt.

2. Playwright driver in .\ms-playwright-go (Node.js runtime and the Playwright package)
   and browser components in .\ms-playwright (Chrome headless shell, FFmpeg and winldd),
   downloaded from the official Playwright CDN at build time. Each component's own license
   files are kept inside its folder where upstream provides them.
"@
Set-Content -LiteralPath (Join-Path $PayloadFolder 'THIRD-PARTY-NOTICES.txt') -Value $notices -Encoding UTF8

$sizeMiB = [math]::Round(((Get-ChildItem -LiteralPath $PayloadFolder -Recurse -File | Measure-Object -Property Length -Sum).Sum) / 1MB, 1)
Write-Host "gosom payload ready: $PayloadFolder ($sizeMiB MiB)"
