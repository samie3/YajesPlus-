param(
    [string]$Src = (Join-Path $PSScriptRoot '..\bin\Release\net48'),
    [string]$Out = (Join-Path $PSScriptRoot 'YajesPlus.wxs'),
    [string]$Icon = (Join-Path $PSScriptRoot '..\app.ico'),
    [Parameter(Mandatory = $true)][string]$Version
)
$ErrorActionPreference = 'Stop'
$src = $Src
$out = $Out
$icon = $Icon
if ($Version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') { throw "Version must look like 1.2.3, got '$Version'." }
$upgradeCode = '6F1C3B2A-8D4E-4B7A-9C21-5E0F7A3D2B11'

$script:idx = 0
$script:comps = New-Object System.Collections.ArrayList
function New-Id([string]$prefix) { $script:idx++; return ($prefix + $script:idx) }

function Write-Dir([string]$path, [string]$indent) {
    $sb = New-Object System.Text.StringBuilder
    foreach ($f in (Get-ChildItem -LiteralPath $path -File)) {
        $cid = New-Id 'cmp'
        $fid = New-Id 'fil'
        [void]$script:comps.Add($cid)
        [void]$sb.Append($indent + '<Component Id="' + $cid + '" Guid="*">' + "`n")
        [void]$sb.Append($indent + '  <File Id="' + $fid + '" Source="' + $f.FullName + '" KeyPath="yes" />' + "`n")
        [void]$sb.Append($indent + '</Component>' + "`n")
    }
    foreach ($d in (Get-ChildItem -LiteralPath $path -Directory)) {
        $did = New-Id 'dir'
        $name = [System.Security.SecurityElement]::Escape($d.Name)
        [void]$sb.Append($indent + '<Directory Id="' + $did + '" Name="' + $name + '">' + "`n")
        [void]$sb.Append((Write-Dir $d.FullName ($indent + '  ')))
        [void]$sb.Append($indent + '</Directory>' + "`n")
    }
    return $sb.ToString()
}

$tree = Write-Dir $src '        '
$refs = ($script:comps | ForEach-Object { '      <ComponentRef Id="' + $_ + '" />' }) -join "`n"

$xml = @'
<?xml version="1.0" encoding="UTF-8"?>
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
  <Package Name="Yajes Plus" Manufacturer="Yajes Plus" Version="__VERSION__" UpgradeCode="__UPGRADE__" Scope="perUser" InstallerVersion="500" Compressed="yes">
    <MajorUpgrade DowngradeErrorMessage="A newer version of Yajes Plus is already installed." />
    <MediaTemplate EmbedCab="yes" CompressionLevel="high" MaximumUncompressedMediaSize="2048" />
    <Icon Id="AppIcon" SourceFile="__ICON__" />
    <StandardDirectory Id="LocalAppDataFolder">
      <Directory Id="ProgramsFolder" Name="Programs">
        <Directory Id="INSTALLFOLDER" Name="Yajes Plus">
__TREE__
        </Directory>
      </Directory>
    </StandardDirectory>
    <StandardDirectory Id="ProgramMenuFolder">
      <Component Id="cmpStartMenu" Guid="*">
        <Shortcut Id="shStartMenu" Name="Yajes Plus" Target="[INSTALLFOLDER]YajesPlus.exe" WorkingDirectory="INSTALLFOLDER" Icon="AppIcon" />
        <RegistryValue Root="HKCU" Key="Software\YajesPlus" Name="StartMenuInstalled" Type="integer" Value="1" KeyPath="yes" />
      </Component>
    </StandardDirectory>
    <StandardDirectory Id="DesktopFolder">
      <Component Id="cmpDesktop" Guid="*">
        <Shortcut Id="shDesktop" Name="Yajes Plus" Target="[INSTALLFOLDER]YajesPlus.exe" WorkingDirectory="INSTALLFOLDER" Icon="AppIcon" />
        <RegistryValue Root="HKCU" Key="Software\YajesPlus" Name="DesktopInstalled" Type="integer" Value="1" KeyPath="yes" />
      </Component>
    </StandardDirectory>
    <Feature Id="Main" Title="Yajes Plus" Level="1">
__REFS__
      <ComponentRef Id="cmpStartMenu" />
      <ComponentRef Id="cmpDesktop" />
    </Feature>
  </Package>
</Wix>
'@
$xml = $xml.Replace('__UPGRADE__', $upgradeCode).Replace('__VERSION__', $Version).Replace('__ICON__', $icon).Replace('__TREE__', $tree.TrimEnd()).Replace('__REFS__', $refs)
[IO.File]::WriteAllText($out, $xml, (New-Object Text.UTF8Encoding($false)))
Write-Output ('wrote ' + $out + ' components=' + $script:comps.Count)
