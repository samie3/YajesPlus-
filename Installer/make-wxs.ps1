param(
    [string]$Src = (Join-Path $PSScriptRoot '..\bin\Release\net48'),
    [string]$Out = (Join-Path $PSScriptRoot 'YajesPlus.wxs'),
    [string]$Icon = (Join-Path $PSScriptRoot '..\app.ico'),
    [Parameter(Mandatory = $true)][string]$Version,
    # Google Maps engine id (tools\gosom\out\maps-engine.json "id"): an upgrade from 1.0.8 moves its bundled engine
    # (the gosom folder) to %LOCALAPPDATA%\YajesPlus\maps-engine\<id>, where 1.0.9 and later keep the downloaded engine.
    [Parameter(Mandatory = $true)][string]$EngineId
)
$ErrorActionPreference = 'Stop'
# Page opened after a real uninstall: read from YajesPlus\AppLinks.cs, the one place every app link is named.
$linksFile = Join-Path $PSScriptRoot '..\YajesPlus\AppLinks.cs'
$linksText = Get-Content -LiteralPath $linksFile -Raw -Encoding UTF8
$GoodbyeUrl = if ($linksText -match 'const string Goodbye = "(https://[^"]+)"') { $Matches[1] } else { throw "No Goodbye URL in $linksFile." }
# Programs and Features links (the same places the app opens): product site and support mail from AppLinks.cs.
$SiteUrl = if ($linksText -match 'const string Site = "(https://[^"]+)"') { $Matches[1] } else { throw "No Site URL in $linksFile." }
$SupportEmail = if ($linksText -match 'const string SupportEmail = "([^"]+@[^"]+)"') { $Matches[1] } else { throw "No SupportEmail in $linksFile." }
$ProductUrl = 'https://plus.yaajes.com/'
$ReleasesUrl = 'https://github.com/samie3/YajesPlus-/releases'
$src = $Src
$out = $Out
$icon = $Icon
if ($Version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') { throw "Version must look like 1.2.3, got '$Version'." }
if ($EngineId -notmatch '^[0-9A-Za-z._-]+$') { throw "EngineId must be a folder name like 1.30.1-1248, got '$EngineId'." }
if (Test-Path -LiteralPath (Join-Path $src 'gosom')) { throw 'The Google Maps engine (gosom) must not be in the installer; it is downloaded on first use.' }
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
    <!-- What Windows shows in the file's Properties > Details: "Yajes Plus" by Yajes, so the download is recognisable
         even without a code-signing certificate. -->
    <SummaryInformation Description="Yajes Plus __VERSION__ installer (WhatsApp sender for Windows)" Keywords="Yajes Plus, WhatsApp, Installer" />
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
        2. A hidden PowerShell pass ends anything still running from the install folder or from the Google Maps engine
           folder (%LOCALAPPDATA%\YajesPlus\maps-engine: google-maps-scraper.exe, node.exe, chrome-headless-shell.exe),
           matched by path. On an upgrade from 1.0.8 it then moves the engine that version bundled (the gosom folder)
           to maps-engine\<id>, before the old version is removed, so the new version uses it without downloading it.
      Both are immediate, quiet (no console window), bounded, and Return="ignore", so they can never fail or stall setup.
      They run for a real uninstall in every UI level and for an upgrade from an older version.
      A real uninstall also removes the downloaded engine (YajesRemoveMapsEngine, after InstallFinalize).
    -->
    <SetProperty Action="SetYajesCloseCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]taskkill.exe&quot; /F /T /IM YajesPlus.exe /IM ScheduleChecker.exe /IM WaSender.exe /IM google-maps-scraper.exe" Before="YajesCloseApps" Sequence="execute" />
    <CustomAction Id="YajesCloseApps" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />
    <SetProperty Action="SetYajesCloseLeftoversCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]WindowsPowerShell\v1.0\powershell.exe&quot; -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand __CLOSESCRIPT__" Before="YajesCloseLeftovers" Sequence="execute" />
    <CustomAction Id="YajesCloseLeftovers" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />
    <!-- ScheduleChecker adds itself to HKCU\...\Run as RUnONStartUpScheduleChecker; remove it on a real uninstall. -->
    <SetProperty Action="SetYajesRemoveRunCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]reg.exe&quot; delete &quot;HKCU\Software\Microsoft\Windows\CurrentVersion\Run&quot; /v RUnONStartUpScheduleChecker /f" Before="YajesRemoveRunEntry" Sequence="execute" />
    <CustomAction Id="YajesRemoveRunEntry" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />
    <!-- The Google Maps engine downloaded on first use lives outside the install folder; remove it on a real uninstall.
         A hidden PowerShell pass first ends anything still running from it (google-maps-scraper, node, Chrome headless
         shell, also when only their command line points into it), then deletes the folder, retrying for a few seconds
         while Windows releases files of processes that just ended. Bounded and Return="ignore", like the close step. -->
    <SetProperty Action="SetYajesRemoveMapsEngineCmd" Id="WixQuietExecCmdLine" Value="&quot;[SystemFolder]WindowsPowerShell\v1.0\powershell.exe&quot; -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand __REMOVEENGINESCRIPT__" Before="YajesRemoveMapsEngine" Sequence="execute" />
    <CustomAction Id="YajesRemoveMapsEngine" BinaryRef="Wix4UtilCA_X86" DllEntry="WixQuietExec" Execute="immediate" Return="ignore" />

    <!-- After a real uninstall (not an upgrade, not a silent /qn uninstall), open a short goodbye page in the browser.
         Fire and forget: asynchronous, after InstallFinalize, result ignored, so it can never slow or fail the uninstall. -->
    <StandardDirectory Id="SystemFolder" />
    <CustomAction Id="YajesGoodbye" Directory="SystemFolder" ExeCommand="&quot;[SystemFolder]rundll32.exe&quot; url.dll,FileProtocolHandler __GOODBYE__?v=__VERSION__" Execute="immediate" Impersonate="yes" Return="asyncNoWait" />
    <!-- After an interactive install or upgrade, open Yajes Plus. Started through explorer.exe so it runs as the signed-in
         user at normal (not elevated) integrity with the normal environment; asyncNoWait so setup never waits on it.
         Silent installs (/qn) and YAJES_NO_LAUNCH=1 skip it. -->
    <CustomAction Id="YajesLaunchApp" Directory="INSTALLFOLDER" ExeCommand="&quot;[WindowsFolder]explorer.exe&quot; &quot;[INSTALLFOLDER]YajesPlus.exe&quot;" Execute="immediate" Impersonate="yes" Return="asyncNoWait" />

    <InstallExecuteSequence>
      <Custom Action="YajesCloseApps" Before="InstallValidate" Condition="(REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE) OR YAJES_OLDER_FOUND" />
      <Custom Action="YajesCloseLeftovers" After="YajesCloseApps" Condition="(REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE) OR YAJES_OLDER_FOUND" />
      <Custom Action="YajesRemoveRunEntry" After="YajesCloseLeftovers" Condition="REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE" />
      <RemoveExistingProducts After="InstallValidate" />
      <Custom Action="YajesRemoveMapsEngine" After="InstallFinalize" Condition="REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE" />
      <Custom Action="YajesGoodbye" After="YajesRemoveMapsEngine" Condition="REMOVE~=&quot;ALL&quot; AND NOT UPGRADINGPRODUCTCODE AND UILevel &gt; 2 AND NOT YAJES_NO_GOODBYE" />
      <Custom Action="YajesLaunchApp" After="YajesGoodbye" Condition="NOT REMOVE AND UILevel &gt; 2 AND NOT YAJES_NO_LAUNCH" />
    </InstallExecuteSequence>

    <!-- Programs and Features: icon, publisher (Manufacturer), version, and the links under "Support information". -->
    <Property Id="ARPPRODUCTICON" Value="AppIcon" />
    <Property Id="ARPURLINFOABOUT" Value="__SITE__" />
    <Property Id="ARPHELPLINK" Value="__PRODUCTURL__" />
    <Property Id="ARPURLUPDATEINFO" Value="__RELEASES__" />
    <Property Id="ARPCONTACT" Value="__SUPPORT__" />
    <Property Id="ARPCOMMENTS" Value="WhatsApp sender for Windows. Your data stays on this PC, per Windows user. / مرسل واتساب لويندوز. بياناتك تبقى على هذا الجهاز." />
    <Property Id="ARPNOREPAIR" Value="1" />
    <Property Id="ARPNOMODIFY" Value="1" />

    <!-- Speed and no prompts: skip system restore and extra costing, never ask to restart. The Restart Manager is off
         (its prompt would wait in basic UI); running copies are closed before InstallValidate instead (see above). -->
    <Property Id="MSIFASTINSTALL" Value="7" />
    <Property Id="MSIRESTARTMANAGERCONTROL" Value="Disable" />
    <Property Id="REBOOT" Value="ReallySuppress" />
    <UI>
      <ProgressText Action="YajesCloseApps" Message="Closing Yajes Plus if it is open / إغلاق ياجس بلس إن كان مفتوحًا" />
      <ProgressText Action="YajesRemoveMapsEngine" Message="Removing Google Maps search / إزالة بحث Google Maps" />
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
$engineRoot = Join-Path $env:LOCALAPPDATA 'YajesPlus\maps-engine'
for ($i = 0; $i -lt 3; $i++) {
    $procs = @(Get-CimInstance Win32_Process -OperationTimeoutSec 5 | Where-Object { ($_.ExecutablePath -like '*\Programs\Yajes Plus\*') -or ($_.ExecutablePath -like ($engineRoot + '\*')) -or ($names -contains $_.Name.ToLowerInvariant()) })
    if ($procs.Count -eq 0) { break }
    foreach ($p in $procs) { Write-Output ('Closing ' + $p.Name + ' ' + $p.ProcessId); Stop-Process -Id $p.ProcessId -Force }
    Start-Sleep -Milliseconds 400
}
$bundled = Join-Path $env:LOCALAPPDATA 'Programs\Yajes Plus\gosom'
$kept = Join-Path $engineRoot '__ENGINEID__'
if ((Test-Path -LiteralPath (Join-Path $bundled 'google-maps-scraper.exe')) -and -not (Test-Path -LiteralPath $kept)) {
    New-Item -ItemType Directory -Force -Path $engineRoot | Out-Null
    for ($i = 0; $i -lt 10; $i++) {
        try { Move-Item -LiteralPath $bundled -Destination $kept -ErrorAction Stop; Write-Output ('Kept the Google Maps engine in ' + $kept); break }
        catch { Write-Output ('Engine move retry: ' + $_.Exception.Message); Start-Sleep -Milliseconds 500 }
    }
}
exit 0
'@
$closeScript = $closeScript.Replace('__ENGINEID__', $EngineId)
$removeEngineScript = @'
$ErrorActionPreference = 'SilentlyContinue'
# 1.0.22: an unfinished copy of the user's data (Data.migrating-*, left only when the PC stopped in the middle of the
# one-time copy from %ProgramData%) is never used, so it goes. The user's data itself (%LOCALAPPDATA%\YajesPlus\Data,
# the old %ProgramData%\YajesPlus kept as a backup, send-queue.db, WhatsApp sessions) is kept, as before.
Get-ChildItem -LiteralPath (Join-Path $env:LOCALAPPDATA 'YajesPlus') -Directory -Filter 'Data.migrating-*' | ForEach-Object {
    & "$env:SystemRoot\System32\cmd.exe" /d /c rd /s /q $_.FullName 2>$null
    Write-Output ('Removed unfinished copy ' + $_.FullName)
}
$root = Join-Path $env:LOCALAPPDATA 'YajesPlus\maps-engine'
if (-not (Test-Path -LiteralPath $root)) { exit 0 }
$prefix = $root.TrimEnd('\') + '\'
$names = @('google-maps-scraper.exe', 'node.exe', 'chrome-headless-shell.exe', 'chrome.exe', 'chrome_crashpad_handler.exe')
$deadline = (Get-Date).AddSeconds(12)
do {
    $procs = @(Get-CimInstance Win32_Process -OperationTimeoutSec 5 | Where-Object {
        ($_.ExecutablePath -and $_.ExecutablePath.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) -or
        ($_.CommandLine -and ($names -contains $_.Name.ToLowerInvariant()) -and $_.CommandLine.IndexOf($root, [StringComparison]::OrdinalIgnoreCase) -ge 0) })
    foreach ($p in $procs) { Write-Output ('Closing ' + $p.Name + ' ' + $p.ProcessId); Stop-Process -Id $p.ProcessId -Force }
    if ($procs.Count) { Start-Sleep -Milliseconds 300 }
    & "$env:SystemRoot\System32\cmd.exe" /d /c rd /s /q $root 2>$null
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
    # Paths deeper than 260 characters (Chrome headless shell, Playwright) need the long-path form.
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath ('\\?\' + $root) -Recurse -Force }
    if (-not (Test-Path -LiteralPath $root)) { Write-Output ('Removed ' + $root); exit 0 }
    Write-Output 'Google Maps engine folder still in use, retrying'
    Start-Sleep -Milliseconds 500
} while ((Get-Date) -lt $deadline)
Write-Output ('Could not remove ' + $root)
exit 0
'@
$removeEngineEncoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($removeEngineScript))
$closeEncoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($closeScript))
$sameVersion = 'Yajes Plus ' + $Version + ' is already installed on this PC. Nothing was changed.&#13;&#10;&#13;&#10;ياجس بلس ' + $Version + ' مثبت بالفعل على هذا الجهاز. لم يتم تغيير أي شيء.'
$xml = $xml.Replace('__SAMEVERSION__', $sameVersion).Replace('__UPGRADE__', $upgradeCode).Replace('__GOODBYE__', $GoodbyeUrl).Replace('__SITE__', $SiteUrl).Replace('__PRODUCTURL__', $ProductUrl).Replace('__RELEASES__', $ReleasesUrl).Replace('__SUPPORT__', $SupportEmail).Replace('__VERSION__', $Version).Replace('__CLOSESCRIPT__', $closeEncoded).Replace('__REMOVEENGINESCRIPT__', $removeEngineEncoded).Replace('__ICON__', $icon).Replace('__TREE__', $tree.TrimEnd()).Replace('__REFS__', $refs)
[IO.File]::WriteAllText($out, $xml, (New-Object Text.UTF8Encoding($false)))
Write-Output ('wrote ' + $out + ' components=' + $script:comps.Count)
