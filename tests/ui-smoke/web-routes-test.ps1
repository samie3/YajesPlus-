param([string]$OutDir = 'C:\Users\2ww\AppData\Local\Temp\opencode\rebrand\final-shots')
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -TypeDefinition @"
using System;using System.Runtime.InteropServices;
public class FQ {
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int z,uint f);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
  public struct RECT { public int L,T,R,B; }
}
"@
New-Item -ItemType Directory -Force $OutDir | Out-Null
Get-ChildItem $OutDir -Filter *.png -ErrorAction SilentlyContinue | Remove-Item -Force
$p = Get-Process YajesPlus -ErrorAction Stop | Select-Object -First 1
$root = [Windows.Automation.AutomationElement]::RootElement
function MainWin { $c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty,$p.Id); $root.FindAll([Windows.Automation.TreeScope]::Children,$c)|Where-Object{$_.Current.BoundingRectangle.Width -ge 800}|Select-Object -First 1 }
function AllEl { (MainWin).FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition) }
function ByName($name) { AllEl | Where-Object { $_.Current.Name -eq $name -and $_.Current.BoundingRectangle.Width -gt 0 } | Select-Object -First 1 }
function ClickEl($el) { if($el -eq $null){return $false}; try { $el.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); return $true } catch { return $false } }
function NavButtons {
  $main = AllEl | Where-Object { $_.Current.Name -eq 'Main' -and $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Group' } | Select-Object -First 1
  if($main -eq $null){ return @() }
  @($main.FindAll([Windows.Automation.TreeScope]::Children,[Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' -and $_.Current.BoundingRectangle.Height -gt 25 } | Sort-Object { $_.Current.BoundingRectangle.Y })
}
function ActivateCapture([string]$name, [int]$width = 1280, [int]$height = 800) {
  $w = MainWin
  $h = [IntPtr]$w.Current.NativeWindowHandle
  [FQ]::SetWindowPos($h,[IntPtr](-1),0,0,$width,$height,0x0041) | Out-Null
  [FQ]::SetForegroundWindow($h) | Out-Null
  [FQ]::BringWindowToTop($h) | Out-Null
  Start-Sleep -Milliseconds 700
  $r = New-Object FQ+RECT
  [FQ]::GetWindowRect($h,[ref]$r) | Out-Null
  $bmp = New-Object Drawing.Bitmap ($r.R-$r.L),($r.B-$r.T)
  $g = [Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($r.L,$r.T,0,0,$bmp.Size)
  $bmp.Save((Join-Path $OutDir ($name + '.png')))
  $g.Dispose(); $bmp.Dispose()
  [FQ]::SetWindowPos($h,[IntPtr](-2),0,0,$width,$height,0x0040) | Out-Null
}
function EnsureEnglish {
  $en = AllEl | Where-Object { $_.Current.Name -eq 'EN' -and $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' } | Select-Object -First 1
  if($en -eq $null){ return $false }
  [void](ClickEl $en)
  Start-Sleep -Seconds 3
  return $true
}
function SwitchToArabic {
  $group = AllEl | Where-Object { $_.Current.Name -eq 'Language' -and $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Group' } | Select-Object -First 1
  if($group -eq $null){ return $false }
  $buttons = @($group.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' })
  $ar = $buttons | Where-Object { $_.Current.Name -ne 'EN' } | Select-Object -First 1
  if($ar -eq $null){ return $false }
  [void](ClickEl $ar)
  Start-Sleep -Seconds 5
  return $true
}
$englishNames = @('Overview','Compose','Contacts','Campaigns','Leads','Tools','Accounts','Activity','Settings')
$lines = New-Object System.Collections.ArrayList
[void](EnsureEnglish)
Start-Sleep -Seconds 1
$nav = NavButtons
$lines.Add('english nav buttons=' + $nav.Count) | Out-Null
for($i=0;$i -lt 9;$i++){
  [void](ClickEl $nav[$i])
  Start-Sleep -Milliseconds 900
  $crumb = (ByName $englishNames[$i]).Current.Name
  ActivateCapture ('en-' + $englishNames[$i])
  $lines.Add('EN ' + $englishNames[$i] + ' clicked=' + ($crumb -ne $null)) | Out-Null
}
# Arabic
if(SwitchToArabic){
  Start-Sleep -Seconds 5
  $arNames = @('ar-01-overview','ar-02-compose','ar-03-contacts','ar-04-campaigns','ar-05-leads','ar-06-tools','ar-07-accounts','ar-08-activity','ar-09-settings')
  $nav = NavButtons
  $lines.Add('arabic nav buttons=' + $nav.Count) | Out-Null
  for($i=0;$i -lt 9;$i++){
    [void](ClickEl $nav[$i])
    Start-Sleep -Milliseconds 900
    ActivateCapture $arNames[$i]
    $lines.Add('AR route ' + ($i+1)) | Out-Null
  }
}
# Back to English and resolution checks
[void](EnsureEnglish)
Start-Sleep -Seconds 1
foreach($res in @(@(1366,768,'1366'),@(1920,1040,'1920'))){
  $nav = NavButtons
  foreach($pair in @(@(0,'overview'),@(5,'tools'),@(8,'settings'))){
    [void](ClickEl $nav[$pair[0]])
    Start-Sleep -Milliseconds 600
    ActivateCapture ('en-' + $res[2] + '-' + $pair[1]) $res[0] $res[1]
  }
}
$lines | ForEach-Object { $_ }


