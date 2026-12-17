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
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs" xmlns:util="http://wixtoolset.org/schemas/v4/wxs/util">
  <Package Name="Yajes Plus" Manufacturer="Yajes" Version="__VERSION__" UpgradeCode="__UPGRADE__" Scope="perUser" InstallerVersion="500" Compressed="yes" Codepage="1256">
    <!--
      Upgrades are authored by hand (instead of MajorUpgrade) so the same version can be detected too:
        - older version installed  -> YAJES_OLDER_FOUND, removed after InstallValidate, then this one installs (in-place upgrade)
        - same version installed   -> YAJES_SAME_VERSION_FOUND, launch condition stops with a clear message, nothing changes
        - newer version installed  -> YAJES_NEWER_FOUND, launch condition stops with a clear message, nothing changes
      FindRelatedProducts only runs on first-time installs, and running this exact MSI again opens maintenance mode
      (Installed is set), which the second same-version condition catches while still allowing uninstall and upgrades.
    -->
    <Upgrade Id="__UPGRADE__">
      <UpgradeVersion Minimum="__VERSION__" IncludeMinimum="no" OnlyDetect="yes" Property="YAJES_NEWER_FOUND" />
      <UpgradeVersion Minimum="__VERSION__" Maximum="__VERSION__" IncludeMinimum="yes" IncludeMaximum="yes" OnlyDetect="yes" Property="YAJES_SAME_VERSION_FOUND" />
      <UpgradeVersion Maximum="__VERSION__" IncludeMaximum="no" MigrateFeatures="yes" Property="YAJES_OLDER_FOUND" />
    </Upgrade>
    <Launch Condition="NOT YAJES_NEWER_FOUND" Message="A newer version of Yajes Plus is already installed on this PC. Nothing was changed.&#13;&#10;&#13;&#10;توجد نسخة أحدث من ياجس بلس مثبتة بالفعل على هذا الجهاز. لم يتم تغيير أي شيء." />
    <Launch Condition="Installed OR NOT YAJES_SAME_VERSION_FOUND" Message="__SAMEVERSION__" />
    <Launch Condition="NOT Installed OR REMOVE OR UPGRADINGPRODUCTCODE" Message="__SAMEVERSION__" />

    <!--
      Close Yajes Plus before Windows Installer checks for files in use (InstallValidate). The built-in check runs in
      every UI level and, in basic UI (/qb, Settings > Apps), it waits on a "files in use" prompt while the app is open.
      Closing first means there is nothing left to wait for:
        1. taskkill /F /T for our own executables (the /T tree also ends WebView2, chromedriver, Chrome and the Maps
           engine started by the app). Exit code 128 (nothing running) is ignored.
        2. A hidden PowerShell pass ends anything still running from the install folder (orphaned Maps engine:
           google-maps-scraper.exe, node.exe, chrome-headless-shell.exe, chromedriver.exe), matched by path.
      Both are immediate, quiet (no console window), bounded, and Return="ignore", so they can never fail or stall setup.
      They run for a real uninstall in every UI level and for an upgrade from an older version.
    -->
    <SetProperty Action="SetYajesCloseCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]taskkill.exe&quot; /F /T /IM YajesPlus.exe /IM ScheduleChecker.exe /IM WaSender.exe /IM google-maps-scraper.exe" Before="YajesCloseApps" Sequence="execute" />
    <CustomAction Id="YajesCloseApps" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />
    <SetProperty Action="SetYajesCloseLeftoversCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]WindowsPowerShell\v1.0\powershell.exe&quot; -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand __CLOSESCRIPT__" Before="YajesCloseLeftovers" Sequence="execute" />
    <CustomAction Id="YajesCloseLeftovers" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />
    <!-- ScheduleChecker adds itself to HKCU\...\Run as RUnONStartUpScheduleChecker; remove it on a real uninstall. -->
    <SetProperty Action="SetYajesRemoveRunCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]reg.exe&quot; delete &quot;HKCU\Software\Microsoft\Windows\CurrentVersion\Run&quot; /v RUnONStartUpScheduleChecker /f" Before="YajesRemoveRunEntry" Sequence="execute" />
    <CustomAction Id="YajesRemoveRunEntry" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />

    <!-- After a real uninstall (not an upgrade, not a silent /qn uninstall), open a short goodbye page in the browser.
         Fire and forget: asynchronous, after InstallFinalize, result ignored, so it can never slow or fail the uninstall. -->
    <StandardDirectory Id="SystemFolder" />
    <CustomAction Id="YajesGoodbye" Directory="SystemFolder" ExeCommand="&quot;[SystemFolder]rundll32.exe&quot; url.dll,FileProtocolHandler https://samie3.github.io/YajesPlus-/goodbye.html?v=__VERSION__" Execute="immediate" Impersonate="yes" Return="asyncNoWait" />
    <!-- After an interactive install or upgrade, open Yajes Plus. Started through explorer.exe so it runs as the signed-in
         user at normal (not elevated) integrity with the normal environment; asyncNoWait so setup never waits on it.
         Silent installs (/qn) and YAJES_NO_LAUNCH=1 skip it. -->
    <CustomAction Id="YajesLaunchApp" Directory="INSTALLFOLDER" ExeCommand="&quot;[WindowsFolder]explorer.exe&quot; &quot;[INSTALLFOLDER]YajesPlus.exe&quot;" Execute="immediate" Impersonate="yes" Return="asyncNoWait" />

    <InstallExecuteSequence>
      <Custom Action="YajesCloseApps" Before="InstallValidate" Condition="(REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE) OR YAJES_OLDER_FOUND" />
      <Custom Action="YajesCloseLeftovers" After="YajesCloseApps" Condition="(REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE) OR YAJES_OLDER_FOUND" />
      <Custom Action="YajesRemoveRunEntry" After="YajesCloseLeftovers" Condition="REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE" />
      <RemoveExistingProducts After="InstallValidate" />
      <Custom Action="YajesGoodbye" After="InstallFinalize" Condition="REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE AND UILevel &gt; 2 AND NOT YAJES_NO_GOODBYE" />
      <Custom Action="YajesLaunchApp" After="YajesGoodbye" Condition="NOT REMOVE AND UILevel &gt; 2 AND NOT YAJES_NO_LAUNCH" />
    </InstallExecuteSequence>

    <!-- Programs and Features -->
    <Property Id="ARPPRODUCTICON" Value="AppIcon" />
    <Property Id="ARPURLINFOABOUT" Value="https://yaajes.com" />
    <Property Id="ARPHELPLINK" Value="https://yaajes.com" />
    <Property Id="ARPCONTACT" Value="i3bdsami@gmail.com" />
    <Property Id="ARPNOREPAIR" Value="1" />
    <Property Id="ARPNOMODIFY" Value="1" />

    <!-- Speed and no prompts: skip system restore and extra costing, never ask to restart. The Restart Manager is off
         (its prompt would wait in basic UI); running copies are closed before InstallValidate instead (see above). -->
    <Property Id="MSIFASTINSTALL" Value="7" />
    <Property Id="MSIRESTARTMANAGERCONTROL" Value="Disable" />
    <Property Id="REBOOT" Value="ReallySuppress" />
    <UI>
      <ProgressText Action="YajesCloseApps" Message="Closing Yajes Plus if it is open / إغلاق ياجس بلس إن كان مفتوحًا" />
      <ProgressText Action="RemoveExistingProducts" Message="Removing the previous version / إزالة النسخة السابقة" />
      <ProgressText Action="InstallFiles" Message="Copying Yajes Plus files / نسخ ملفات ياجس بلس" Template="[1]" />
      <ProgressText Action="RemoveFiles" Message="Removing Yajes Plus files / إزالة ملفات ياجس بلس" Template="[1]" />
    </UI>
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
$closeScript = @'
$ErrorActionPreference = 'SilentlyContinue'
$names = @('yajesplus.exe', 'schedulechecker.exe', 'wasender.exe', 'google-maps-scraper.exe')
for ($i = 0; $i -lt 3; $i++) {
    $procs = @(Get-CimInstance Win32_Process -OperationTimeoutSec 5 | Where-Object { ($_.ExecutablePath -like '*\Programs\Yajes Plus\*') -or ($names -contains $_.Name.ToLowerInvariant()) })
    if ($procs.Count -eq 0) { break }
    foreach ($p in $procs) { Write-Output ('Closing ' + $p.Name + ' ' + $p.ProcessId); Stop-Process -Id $p.ProcessId -Force }
    Start-Sleep -Milliseconds 400
}
exit 0
'@
$closeEncoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($closeScript))
$sameVersion = 'Yajes Plus ' + $Version + ' is already installed on this PC. Nothing was changed.&#13;&#10;&#13;&#10;ياجس بلس ' + $Version + ' مثبت بالفعل على هذا الجهاز. لم يتم تغيير أي شيء.'
$xml = $xml.Replace('__SAMEVERSION__', $sameVersion).Replace('__UPGRADE__', $upgradeCode).Replace('__VERSION__', $Version).Replace('__CLOSESCRIPT__', $closeEncoded).Replace('__ICON__', $icon).Replace('__TREE__', $tree.TrimEnd()).Replace('__REFS__', $refs)
[IO.File]::WriteAllText($out, $xml, (New-Object Text.UTF8Encoding($false)))
Write-Output ('wrote ' + $out + ' components=' + $script:comps.Count)
