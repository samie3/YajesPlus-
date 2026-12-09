param([string]$OutDir = 'C:\Users\2ww\AppData\Local\Temp\opencode\rebrand\tools-current')
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -TypeDefinition @"
using System;using System.Text;using System.Collections.Generic;using System.Runtime.InteropServices;
public class TW {
  public delegate bool E(IntPtr h,IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(E f,IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
  public static List<IntPtr> L(uint pid){var r=new List<IntPtr>();EnumWindows(delegate(IntPtr h,IntPtr l){uint p;GetWindowThreadProcessId(h,out p);if(p==pid&&IsWindowVisible(h))r.Add(h);return true;},IntPtr.Zero);return r;}
}
"@
New-Item -ItemType Directory -Force $OutDir | Out-Null
Get-ChildItem $OutDir -Filter *.png -ErrorAction SilentlyContinue | Remove-Item -Force
$p = Get-Process YajesPlus -ErrorAction Stop | Select-Object -First 1
$root = [Windows.Automation.AutomationElement]::RootElement
$cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $p.Id)
function Main {
  $root.FindAll([Windows.Automation.TreeScope]::Children, $cond) |
    Where-Object { $_.Current.BoundingRectangle.Width -ge 800 } |
    Select-Object -First 1
}
function FindEl([string]$name) {
  $m = Main
  $m.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) |
    Where-Object { $_.Current.Name -like ('*' + $name + '*') -and $_.Current.BoundingRectangle.Width -gt 0 } |
    Select-Object -First 1
}
function ClickEl($element) {
  if ($element -eq $null) { return $false }
  try { $element.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); return $true } catch { return $false }
}
function DialogHandles {
  $m = Main
  $mh = [IntPtr]$m.Current.NativeWindowHandle
  [TW]::L([uint32]$p.Id) | Where-Object { $_ -ne $mh }
}
function CloseDialogs {
  foreach ($h in (DialogHandles)) { [TW]::PostMessage($h, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
  Start-Sleep -Milliseconds 800
}
$tools = @(
  'Get Group Members','Active Group Members','Save My Contacts','Chat List Export','Poll Results',
  'Group Joiner','Find Group Links on the Web','Group Finder','Create Groups in Bulk','Add Members in Bulk','Check Group Links',
  'Auto Reply Bot','Number Checker','Account Warm-up','Group Warm-up','Scheduled Sends',
  'Google Maps Leads','Auto Google Maps','Website Contact Finder','Social Media Finder','Google Contacts File'
)
$lines = New-Object System.Collections.ArrayList
$toolsNav = FindEl 'Tools'
if (-not (ClickEl $toolsNav)) { 'Tools nav not found'; exit 1 }
Start-Sleep -Seconds 1
$mapsTools = @('Google Maps Leads', 'Auto Google Maps')
$ok = 0
foreach ($title in $tools) {
  $card = FindEl $title
  if ($card -eq $null) { $lines.Add("MISSING $title") | Out-Null; continue }
  [void](ClickEl $card)
  Start-Sleep -Seconds 3
  if ($mapsTools -contains $title) {
    $leadsMarker = FindEl 'Daily refresh'
    if ($leadsMarker -eq $null) { $leadsMarker = FindEl 'التحديث اليومي' }
    if ($leadsMarker -eq $null) {
      $lines.Add("NO LEADS PAGE $title") | Out-Null
      CloseDialogs
      continue
    }
    $ok++
    $lines.Add("OK (in-frame leads) $title") | Out-Null
    [void](ClickEl (FindEl 'Tools'))
    Start-Sleep -Seconds 1
    continue
  }
  $back = FindEl 'Back to tools'
  if ($back -eq $null) {
    $lines.Add("NO EMBED $title") | Out-Null
    CloseDialogs
    continue
  }
  $ok++
  $lines.Add("OK $title") | Out-Null
  [void](ClickEl $back)
  Start-Sleep -Seconds 1
  CloseDialogs
}
$lines.Add("SUMMARY opened=$ok total=$($tools.Count)") | Out-Null
$lines | ForEach-Object { $_ }


