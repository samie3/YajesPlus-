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
  <Package Name="Yajes Plus" Manufacturer="Yajes Plus" Version="__VERSION__" UpgradeCode="__UPGRADE__" Scope="perUser" InstallerVersion="500" Compressed="yes" Codepage="1256">
    <!--
      Upgrades are authored by hand (instead of MajorUpgrade) so the same version can be detected too:
        - older version installed  -> YAJES_OLDER_FOUND, removed after InstallValidate, then this one installs (in-place upgrade)
        - same version installed   -> YAJES_SAME_VERSION_FOUND, launch condition stops with a clear message, nothing changes
        - newer version installed  -> YAJES_NEWER_FOUND, launch condition stops with a clear message, nothing changes
      FindRelatedProducts only runs on first-time installs, and running this exact MSI again opens maintenance mode
      (Installed is set), which the second same-version condition catches while still allowing uninstall and upgrades.
    -->
    <Upgrade Code="__UPGRADE__">
      <UpgradeVersion Minimum="__VERSION__" IncludeMinimum="no" OnlyDetect="yes" Property="YAJES_NEWER_FOUND" />
      <UpgradeVersion Minimum="__VERSION__" Maximum="__VERSION__" IncludeMinimum="yes" IncludeMaximum="yes" OnlyDetect="yes" Property="YAJES_SAME_VERSION_FOUND" />
      <UpgradeVersion Maximum="__VERSION__" IncludeMaximum="no" MigrateFeatures="yes" Property="YAJES_OLDER_FOUND" />
    </Upgrade>
    <Launch Condition="NOT YAJES_NEWER_FOUND" Message="A newer version of Yajes Plus is already installed on this PC. Nothing was changed.&#13;&#10;&#13;&#10;توجد نسخة أحدث من يجيس بلس مثبتة بالفعل على هذا الجهاز. لم يتم تغيير أي شيء." />
    <Launch Condition="Installed OR NOT YAJES_SAME_VERSION_FOUND" Message="__SAMEVERSION__" />
    <Launch Condition="NOT Installed OR REMOVE OR UPGRADINGPRODUCTCODE" Message="__SAMEVERSION__" />
    <InstallExecuteSequence>
      <RemoveExistingProducts After="InstallValidate" />
    </InstallExecuteSequence>
    <Property Id="ARPNOREPAIR" Value="1" />
    <Property Id="ARPNOMODIFY" Value="1" />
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
$sameVersion = 'Yajes Plus ' + $Version + ' is already installed on this PC. Nothing was changed.&#13;&#10;&#13;&#10;يجيس بلس ' + $Version + ' مثبت بالفعل على هذا الجهاز. لم يتم تغيير أي شيء.'
$xml = $xml.Replace('__SAMEVERSION__', $sameVersion).Replace('__UPGRADE__', $upgradeCode).Replace('__VERSION__', $Version).Replace('__ICON__', $icon).Replace('__TREE__', $tree.TrimEnd()).Replace('__REFS__', $refs)
[IO.File]::WriteAllText($out, $xml, (New-Object Text.UTF8Encoding($false)))
Write-Output ('wrote ' + $out + ' components=' + $script:comps.Count)
