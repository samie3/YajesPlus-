param(
    [string]$Repo = (Split-Path $PSScriptRoot -Parent),
    [string]$Release = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'Release'),
    [string]$Installed = "$env:LOCALAPPDATA\Programs\Yajes Plus",
    [string]$Version = '1.0.6'
)

$script:fail = 0
function Check([string]$name, $ok) {
    if ($ok) { "  PASS  $name" } else { "  FAIL  $name"; $script:fail++ }
}

$v = [regex]::Escape($Version)
$msiPath = Join-Path $Release "YajesPlus-$Version.msi"
$zipPath = Join-Path $Release "YajesPlus-$Version.zip"
$stagePath = Join-Path $Release "v$Version"

$csproj = Get-Content (Join-Path $Repo 'YajesPlus.csproj') -Raw
Check "csproj Version $Version / FileVersion $Version.0" (($csproj -match "<Version>$v</Version>") -and ($csproj -match "<FileVersion>$v\.0</FileVersion>") -and ($csproj -match "<InformationalVersion>$v</InformationalVersion>"))
$ai = Get-Content (Join-Path $Repo 'Properties\AssemblyInfo.cs') -Raw
Check "AssemblyInfo $Version.0" (($ai -match "AssemblyVersion\(""$v\.0""\)") -and ($ai -match "AssemblyFileVersion\(""$v\.0""\)"))
Check "installer Version $Version.0" ((Get-Content (Join-Path $Repo 'Installer\make-wxs.ps1') -Raw) -match "Version=""$v\.0""")
Check 'WebUI index.html version label' ((Get-Content (Join-Path $Repo 'YajesPlus\WebUI\index.html') -Raw) -match "v$v")
$installedIdx = Join-Path $Installed 'WebUI\index.html'
if (Test-Path $installedIdx) { Check 'installed index.html version label' ((Get-Content $installedIdx -Raw) -match "v$v") } else { Check 'installed index.html exists' $false }

$current = 'YajesPlus.csproj','Properties\AssemblyInfo.cs','Installer\make-wxs.ps1','YajesPlus\WebUI\index.html','.github\workflows\build-msi.yml','.gitlab-ci.yml','docs\START-HERE.md','AGENTS.md','docs\FEATURE-AVAILABILITY.md'
$stale = @()
foreach ($f in $current) {
    $m = Select-String -Path (Join-Path $Repo $f) -Pattern '1\.0\.\d+' -ErrorAction SilentlyContinue
    foreach ($hit in $m) {
        if ($hit.Line -match 'nuget install|dotnet-version|release/1\.0\.') { continue }
        foreach ($found in [regex]::Matches($hit.Line, '1\.0\.\d+')) {
            if (-not $found.Value.StartsWith($Version)) { $stale += "${f}:$($hit.LineNumber):$($found.Value)" }
        }
    }
}
Check "no stale version numbers in current-facing files" ($stale.Count -eq 0)
if ($stale.Count -gt 0) { "        stale: $($stale -join ', ')" }

$old = & git -C $Repo grep --no-index -l -E 'HelloWhats|WaSenderForm|WaSenderBrowser' -- . ':!bin' ':!obj' ':!packages' ':!tools/release-audit.ps1' 2>$null
Check 'no old product names in text' (-not $old)
if ($old) { "        found: $($old -join ', ')" }

$paths = & git -C $Repo grep --no-index -n -E 'D:\\autos|C:\\Users\\' -- '*.cs' '*.ps1' '*.md' '*.yml' '*.json' '*.html' '*.js' '*.css' '*.csproj' '*.txt' '*.xml' 2>$null
$paths = $paths | Where-Object { $_ -notmatch '^(obj|bin|packages)[\\/]' }
Check 'no local absolute paths in text files' (-not $paths)
if ($paths) { "        found: $($paths -join ' | ')" }

foreach ($js in 'activate.js','app.js','i18n.js') {
    & node --check (Join-Path $Repo "YajesPlus\WebUI\$js") 2>&1 | Out-Null
    Check "$js syntax" ($LASTEXITCODE -eq 0)
}

$manifestPath = Join-Path $stagePath 'update.json'
$sumsPath = Join-Path $stagePath 'SHA256SUMS.txt'
if (Test-Path $manifestPath) {
    & node -e "JSON.parse(require('fs').readFileSync(process.argv[1],'utf8'))" $manifestPath 2>&1 | Out-Null
    Check 'update.json valid JSON' ($LASTEXITCODE -eq 0)
} else { Check 'update.json exists' $false }

Check 'MSI exists' (Test-Path $msiPath)
Check 'ZIP exists' (Test-Path $zipPath)
if ((Test-Path $msiPath) -and (Test-Path $zipPath)) {
    $msiHash = (Get-FileHash $msiPath -Algorithm SHA256).Hash
    $zipHash = (Get-FileHash $zipPath -Algorithm SHA256).Hash
    if (Test-Path $manifestPath) {
        $update = Get-Content $manifestPath -Raw | ConvertFrom-Json
        Check "update.json version $Version" ($update.version -eq $Version)
        Check 'update.json sha256 matches MSI' ($update.sha256 -eq $msiHash.ToLowerInvariant())
        Check "update.json url points to v$Version MSI" ($update.url -match "releases/download/v$v/YajesPlus-$v\.msi$")
    }
    if (Test-Path $sumsPath) {
        $sums = Get-Content $sumsPath -Raw
        Check 'SHA256SUMS matches MSI' ($sums -match [regex]::Escape($msiHash))
        Check 'SHA256SUMS matches ZIP' ($sums -match [regex]::Escape($zipHash))
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $entries = $zip.Entries | ForEach-Object { $_.FullName -replace '\\','/' }
        Check 'ZIP has WebUI/activate.html' ($entries -contains 'WebUI/activate.html')
        Check 'ZIP has WebUI/activate.css' ($entries -contains 'WebUI/activate.css')
        Check 'ZIP has WebUI/activate.js' ($entries -contains 'WebUI/activate.js')
        $entry = $zip.Entries | Where-Object { ($_.FullName -replace '\\','/') -eq 'WebUI/index.html' } | Select-Object -First 1
        if ($entry) {
            $reader = New-Object System.IO.StreamReader($entry.Open())
            $zipIdx = $reader.ReadToEnd()
            $reader.Close()
            Check 'ZIP WebUI index.html version label' ($zipIdx -match "v$v")
        } else { Check 'ZIP has WebUI/index.html' $false }
    } finally { $zip.Dispose() }
}

$installedExe = Join-Path $Installed 'YajesPlus.exe'
$builtExe = Join-Path $Repo 'bin\Release\net48\YajesPlus.exe'
if (Test-Path $installedExe) {
    Check "installed exe FileVersion $Version.0" ((Get-Item $installedExe).VersionInfo.FileVersion -eq "$Version.0")
    if (Test-Path $builtExe) {
        Check 'installed exe matches build output' ((Get-FileHash $installedExe -Algorithm SHA256).Hash -eq (Get-FileHash $builtExe -Algorithm SHA256).Hash)
    }
} else { Check 'installed exe exists' $false }
if (Test-Path $builtExe) { Check "built exe FileVersion $Version.0" ((Get-Item $builtExe).VersionInfo.FileVersion -eq "$Version.0") }

"RESULT: $(if ($script:fail -eq 0) { 'ALL CHECKS PASSED' } else { "$script:fail CHECK(S) FAILED" })"
exit $script:fail
