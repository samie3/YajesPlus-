param(
    # Build output (bin\Release\net48), after the "Verify build output" step removed .pdb/.xml files.
    [Parameter(Mandatory = $true)][string]$Src,
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$OutDir = '.',
    # Partner Center > Apps and games > Yajes Plus > Product management > Product identity:
    #   Package/Identity/Name, Package/Identity/Publisher, Package/Properties/PublisherDisplayName.
    # The defaults only make a package for local and CI install tests; the Store rejects them.
    [string]$IdentityName = 'YajesPlus.LocalTest',
    [string]$Publisher = 'CN=YajesPlusLocalTest',
    [string]$PublisherDisplayName = 'Yajes (local test build)',
    # Also writes YajesPlus-<version>-testsigned.msix signed with a throwaway self-signed certificate (subject = Publisher)
    # and its public part YajesPlus-msix-test.cer, for Add-AppxPackage on a test PC / the CI runner. Never for users.
    [switch]$TestSign,
    # Microsoft Store edition (docs/MICROSOFT-STORE.md "Store edition"): -Manifest Package.store.appxmanifest
    # -Strings Strings-store -FileName YajesPlus-Store. The defaults make the full app's package exactly as before.
    [string]$Manifest = 'Package.appxmanifest',
    [string]$Strings = 'Strings',
    [string]$FileName = 'YajesPlus'
)
# Makes the Microsoft Store package of the app that the MSI installs:
#   YajesPlus-<version>.msix        unsigned (the Store signs it after certification)
#   YajesPlus-<version>.msixupload  what Partner Center / msstore publish takes (a zip holding the .msix)
# The layout is the build output as it is, plus AppxManifest.xml, Assets\ (logos made from app.ico by
# tools\msix\make-logos.py) and resources.pri (English and Arabic display name from Strings\<language>\Resources.resw).
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Src = (Resolve-Path $Src).Path
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must be major.minor.build (got $Version)." }
$packageVersion = "$Version.0"   # the Store requires the fourth part to be 0
if ($Publisher -notmatch '^CN=') { throw "Publisher must be the full 'CN=...' value from Partner Center (got $Publisher)." }
if ($IdentityName -notmatch '^[A-Za-z0-9.\-]{3,50}$') { throw "Identity name may only hold letters, digits, '.' and '-' (got $IdentityName)." }

# Windows SDK tools (preinstalled on GitHub windows runners): newest version that has all three.
$kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
$sdk = Get-ChildItem $kits -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^10\.' } | Sort-Object { [version]$_.Name } -Descending |
    ForEach-Object { Join-Path $_.FullName 'x64' } | Where-Object { (Test-Path "$_\makeappx.exe") -and (Test-Path "$_\makepri.exe") -and (Test-Path "$_\signtool.exe") } | Select-Object -First 1
if (-not $sdk) { throw "No Windows SDK with makeappx.exe, makepri.exe and signtool.exe under $kits." }
Write-Host "Windows SDK tools: $sdk"
$makeappx = Join-Path $sdk 'makeappx.exe'; $makepri = Join-Path $sdk 'makepri.exe'; $signtool = Join-Path $sdk 'signtool.exe'

$work = Join-Path ([IO.Path]::GetTempPath()) ('yajes-msix-' + [Guid]::NewGuid().ToString('N'))
$layout = Join-Path $work 'layout'
$priRoot = Join-Path $work 'pri'
New-Item -ItemType Directory -Force -Path $layout, $priRoot | Out-Null
try {
    Copy-Item (Join-Path $Src '*') $layout -Recurse -Force
    foreach ($reserved in 'AppxManifest.xml', 'resources.pri', 'Assets') {
        if (Test-Path (Join-Path $Src $reserved)) { throw "The build output already has $reserved; it would clash with the package files." }
    }
    Copy-Item (Join-Path $here 'Assets') $layout -Recurse -Force
    Copy-Item (Join-Path $here 'Assets') $priRoot -Recurse -Force
    Copy-Item (Join-Path $here $Strings) (Join-Path $priRoot 'Strings') -Recurse -Force

    $manifest = Get-Content (Join-Path $here $Manifest) -Raw -Encoding UTF8
    $esc = { param($v) [Security.SecurityElement]::Escape($v) }
    $manifest = $manifest.Replace('$IDENTITY_NAME$', (& $esc $IdentityName)).Replace('$PUBLISHER$', (& $esc $Publisher)).Replace('$PUBLISHER_DISPLAY_NAME$', (& $esc $PublisherDisplayName)).Replace('$VERSION$', $packageVersion)
    if ($manifest -match '\$[A-Z_]+\$') { throw "Unfilled token in the manifest: $($Matches[0])" }
    [xml]$check = $manifest   # well-formed
    $manifestPath = Join-Path $layout 'AppxManifest.xml'
    [IO.File]::WriteAllText($manifestPath, $manifest, (New-Object Text.UTF8Encoding($false)))
    Write-Host "Identity $IdentityName $packageVersion x86, publisher $Publisher ($PublisherDisplayName)"

    # resources.pri: English (default) and Arabic display name and description, plus the scaled/target-size logos.
    $priConfig = Join-Path $work 'priconfig.xml'
    & $makepri createconfig /cf $priConfig /dq 'en-US_ar-SA' /pv 10.0.0 /o | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "makepri createconfig failed ($LASTEXITCODE)" }
    [xml]$cfg = Get-Content $priConfig -Raw
    $packaging = $cfg.SelectSingleNode('//packaging')
    if ($packaging) { [void]$packaging.ParentNode.RemoveChild($packaging) }   # one resources.pri, no split language packs
    $cfg.Save($priConfig)
    & $makepri new /pr $priRoot /cf $priConfig /mn $manifestPath /of (Join-Path $layout 'resources.pri') /o | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "makepri new failed ($LASTEXITCODE)" }
    $dump = Join-Path $work 'resources.pri.xml'
    & $makepri dump /if (Join-Path $layout 'resources.pri') /of $dump /dt detailed /o | Out-Null
    $dumpText = [IO.File]::ReadAllText($dump)   # detects the UTF-8 / UTF-16 BOM
    foreach ($needed in 'AppDisplayName', 'Yajes Plus', ([string][char]0x064A + [char]0x0627 + [char]0x062C + [char]0x0633)) {
        if (-not $dumpText.Contains($needed)) { throw "resources.pri has no '$needed'." }
    }
    Write-Host 'resources.pri: English and Arabic display names present'

    $msix = Join-Path $OutDir "$FileName-$Version.msix"
    & $makeappx pack /d $layout /p $msix /o | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed ($LASTEXITCODE)" }

    $upload = Join-Path $OutDir "$FileName-$Version.msixupload"
    Remove-Item $upload -Force -ErrorAction SilentlyContinue
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open($upload, 'Create')
    try { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $msix, (Split-Path $msix -Leaf), 'Optimal') } finally { $zip.Dispose() }

    if ($TestSign) {
        $signed = Join-Path $OutDir "$FileName-$Version-testsigned.msix"
        Copy-Item $msix $signed -Force
        $cert = New-SelfSignedCertificate -Type Custom -Subject $Publisher -KeyUsage DigitalSignature -FriendlyName 'Yajes Plus MSIX test (throwaway)' `
            -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddDays(2) `
            -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
        $pfxPassword = [Guid]::NewGuid().ToString('N')
        $pfx = Join-Path $work 'test.pfx'
        Export-PfxCertificate -Cert $cert -FilePath $pfx -Password (ConvertTo-SecureString $pfxPassword -AsPlainText -Force) | Out-Null
        Export-Certificate -Cert $cert -FilePath (Join-Path $OutDir 'YajesPlus-msix-test.cer') | Out-Null
        & $signtool sign /fd SHA256 /f $pfx /p $pfxPassword $signed | Out-Host
        $code = $LASTEXITCODE
        Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)" -Force -ErrorAction SilentlyContinue
        if ($code -ne 0) { throw "signtool failed ($code)" }
        Write-Host "Test-signed copy: $(Split-Path $signed -Leaf) (throwaway certificate $($cert.Thumbprint), valid 2 days)"
    }

    Get-ChildItem $OutDir -Filter "$FileName-$Version*.msix*" | ForEach-Object { Write-Host ("{0}: {1:N1} MiB" -f $_.Name, ($_.Length / 1MB)) }
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
