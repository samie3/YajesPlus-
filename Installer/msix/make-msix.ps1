<#
.SYNOPSIS
Packs the built app (bin\Release\net48) into a Microsoft Store MSIX with the Windows SDK (makepri + makeappx).

.DESCRIPTION
Writes to -OutDir:
  YajesPlus-<version>-x86-store.msix     UNSIGNED, for upload to Partner Center (the Store signs it).
  YajesPlus-<version>-x86-test.msix      Signed with -TestPfx (when given), for local install tests only.
  layout\                                The package layout (AppxManifest.xml, resources.pri, app files, Assets).
The identity values must be the ones Partner Center shows under Product management > Product identity.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Src,
    [Parameter(Mandatory = $true)][string]$OutDir,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$IdentityName,
    [Parameter(Mandatory = $true)][string]$Publisher,
    [Parameter(Mandatory = $true)][string]$PublisherDisplayName,
    [string]$DisplayName = 'Yajes Plus',
    [string]$TestPfx = '',
    [string]$TestPfxPassword = ''
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot

function Find-SdkTool([string]$name) {
    $roots = @("${env:ProgramFiles(x86)}\Windows Kits\10\bin", "$env:ProgramFiles\Windows Kits\10\bin")
    foreach ($root in $roots) {
        if (-not (Test-Path $root)) { continue }
        $hit = Get-ChildItem $root -Directory -Filter '10.*' | Sort-Object { [version]$_.Name } -Descending |
            ForEach-Object { Join-Path $_.FullName "x64\$name" } | Where-Object { Test-Path $_ } | Select-Object -First 1
        if ($hit) { return $hit }
    }
    throw "$name was not found in the Windows 10/11 SDK."
}

# Store rules: 4-part version, last part 0; identity name 3-50 chars of letters, digits, '.' and '-'; publisher a DN.
$parts = $Version.Split('.')
while ($parts.Count -lt 3) { $parts += '0' }
$packageVersion = '{0}.{1}.{2}.0' -f $parts[0], $parts[1], $parts[2]
if ($IdentityName -notmatch '^[A-Za-z0-9.\-]{3,50}$') { throw "MSIX identity name '$IdentityName' is not valid (3-50 letters, digits, '.', '-')." }
if ($Publisher -notmatch '^CN=') { throw "MSIX publisher '$Publisher' must be a distinguished name starting with CN=." }

$makeappx = Find-SdkTool 'makeappx.exe'
$makepri = Find-SdkTool 'makepri.exe'
$signtool = Find-SdkTool 'signtool.exe'
Write-Host "makeappx: $makeappx"

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path
$layout = Join-Path $OutDir 'layout'
$priStage = Join-Path $OutDir 'pri'
Remove-Item $layout, $priStage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $layout, $priStage | Out-Null

# 1. App files. Nothing in the package is ever written at run time (the install folder is read-only).
Copy-Item (Join-Path $Src '*') $layout -Recurse -Force
Get-ChildItem $layout -Recurse -File -Include *.pdb | Remove-Item -Force
Copy-Item (Join-Path $here 'Assets') (Join-Path $layout 'Assets') -Recurse -Force

# 2. Manifest from the template.
function Esc([string]$s) { return [Security.SecurityElement]::Escape($s) }
$manifest = Get-Content (Join-Path $here 'Package.appxmanifest') -Raw -Encoding UTF8
$manifest = $manifest.Replace('$IDENTITY_NAME$', (Esc $IdentityName)).Replace('$PUBLISHER$', (Esc $Publisher)).
    Replace('$PUBLISHER_DISPLAY_NAME$', (Esc $PublisherDisplayName)).Replace('$DISPLAY_NAME$', (Esc $DisplayName)).
    Replace('$VERSION$', $packageVersion)
if ($manifest -match '\$[A-Z_]+\$') { throw "Unfilled token in the manifest: $($Matches[0])" }
$null = [xml]$manifest
$utf8 = New-Object Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $layout 'AppxManifest.xml'), $manifest, $utf8)
[IO.File]::WriteAllText((Join-Path $priStage 'AppxManifest.xml'), $manifest, $utf8)

# 3. resources.pri, so Windows picks the right scale/targetsize logo. Indexed from Assets only, not the app files.
Copy-Item (Join-Path $here 'Assets') (Join-Path $priStage 'Assets') -Recurse -Force
Push-Location $priStage
try {
    & $makepri createconfig /cf priconfig.xml /dq en-US_ar-SA /pv 10.0.0 /o | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "makepri createconfig failed ($LASTEXITCODE)" }
    # One resources.pri with every scale (no split resource packs: this is a single .msix, not a bundle).
    [xml]$pri = Get-Content priconfig.xml
    foreach ($node in @($pri.SelectNodes('//packaging'))) { [void]$node.ParentNode.RemoveChild($node) }
    $pri.Save((Join-Path $priStage 'priconfig.xml'))
    & $makepri new /pr . /cf priconfig.xml /mn AppxManifest.xml /of resources.pri /o | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "makepri new failed ($LASTEXITCODE)" }
} finally { Pop-Location }
Copy-Item (Join-Path $priStage 'resources.pri') (Join-Path $layout 'resources.pri') -Force

# 4. Pack (makeappx validates the manifest against the schema).
$storeMsix = Join-Path $OutDir "YajesPlus-$Version-x86-store.msix"
& $makeappx pack /d $layout /p $storeMsix /o | Out-Host
if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed ($LASTEXITCODE)" }
Write-Host ("Store package: {0} ({1:N1} MiB, unsigned)" -f $storeMsix, ((Get-Item $storeMsix).Length / 1MB))

# 5. Optional test-signed copy (the certificate subject must equal the manifest Publisher).
if ($TestPfx) {
    $testMsix = Join-Path $OutDir "YajesPlus-$Version-x86-test.msix"
    Copy-Item $storeMsix $testMsix -Force
    & $signtool sign /fd SHA256 /f $TestPfx /p $TestPfxPassword $testMsix | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "signtool sign failed ($LASTEXITCODE)" }
    Write-Host ("Test package: {0} ({1:N1} MiB, test-signed)" -f $testMsix, ((Get-Item $testMsix).Length / 1MB))
}
"PACKAGE_VERSION=$packageVersion" | Out-File -FilePath (Join-Path $OutDir 'package.env') -Encoding ascii
