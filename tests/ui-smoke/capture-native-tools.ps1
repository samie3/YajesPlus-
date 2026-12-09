param([string]$OutDir = 'D:\autos\bot\rebrand\Release\screenshots-1.0.1')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class NativeCapture {
  public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  public static List<IntPtr> TopLevel(uint pid) {
    var list = new List<IntPtr>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid) list.Add(h); return true; }, IntPtr.Zero);
    return list;
  }
}
'@
New-Item -ItemType Directory -Force $OutDir | Out-Null
$processId = (Get-Process YajesPlus | Sort-Object StartTime -Descending | Select-Object -First 1).Id
$root = [System.Windows.Automation.AutomationElement]::RootElement
$cond = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)),
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Yajes Plus'))
)
function MainWindow { $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $cond) }
function FindEl([string]$name) {
  $m = MainWindow
  if ($m -eq $null) { return $null }
  $m.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
    Where-Object { $_.Current.Name -like ('*' + $name + '*') -and $_.Current.BoundingRectangle.Width -gt 0 } |
    Select-Object -First 1
}
function ClickEl($element) {
  if ($element -eq $null) { return $false }
  try { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); return $true } catch { return $false }
}
function ClickNativeBack {
  $m = MainWindow
  if ($m -eq $null) { return $false }
  $all = $m.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
  for ($i = 0; $i -lt $all.Count; $i++) {
    $e = $all.Item($i)
    if ($e.Current.ClassName -notlike 'WindowsForms10.BUTTON*') { continue }
    $r = $e.Current.BoundingRectangle
    if ($e.Current.Name.Length -le 1 -and $r.Width -ge 36 -and $r.Width -le 46 -and $r.Height -ge 32 -and $r.Height -le 42 -and $r.Y -lt 200) {
      [NativeCapture]::SendMessage([IntPtr]$e.Current.NativeWindowHandle, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
      return $true
    }
  }
  return $false
}
function CloseDialogs {
  $m = MainWindow
  $mh = [IntPtr]$m.Current.NativeWindowHandle
  foreach ($h in ([NativeCapture]::TopLevel([uint32]$processId) | Where-Object { $_ -ne $mh })) {
    [NativeCapture]::PostMessage($h, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
  }
  Start-Sleep -Milliseconds 500
}
function Capture([string]$name) {
  $m = MainWindow
  $hwnd = [IntPtr]$m.Current.NativeWindowHandle
  [NativeCapture]::ShowWindow($hwnd, 9) | Out-Null
  [NativeCapture]::SetForegroundWindow($hwnd) | Out-Null
  Start-Sleep -Milliseconds 650
  $r = $m.Current.BoundingRectangle
  $bmp = New-Object System.Drawing.Bitmap ([int]$r.Width), ([int]$r.Height)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $bmp.Size)
  $path = Join-Path $OutDir $name
  $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose()
  $bmp.Dispose()
  'SHOT ' + $path
}

$tools = @(
  'Active Group Members',
  'Save My Contacts',
  'Chat List Export',
  'Poll Results',
  'Group Joiner',
  'Find Group Links on the Web',
  'Group Finder',
  'Create Groups in Bulk',
  'Add Members in Bulk',
  'Check Group Links',
  'Auto Reply Bot',
  'Number Checker',
  'Account Warm-up',
  'Group Warm-up',
  'Scheduled Sends',
  'Website Contact Finder',
  'Social Media Finder'
)

$toolsNav = FindEl 'Tools'
[void](ClickEl $toolsNav)
Start-Sleep -Seconds 1
foreach ($name in $tools) {
  $card = FindEl $name
  if ($card -eq $null) { 'MISSING ' + $name; continue }
  [void](ClickEl $card)
  Start-Sleep -Seconds 3
  $slug = ($name.ToLower() -replace '[^a-z0-9]+', '-').Trim('-')
  Capture ('native-' + $slug + '.png')
  [void](ClickNativeBack)
  Start-Sleep -Milliseconds 1200
  CloseDialogs
}

# WhatsApp browser layout
& node 'C:\Users\2ww\AppData\Local\Temp\opencode\open-whatsapp.mjs' 9333 | Out-Null
Start-Sleep -Seconds 5
Capture 'native-whatsapp-browser.png'
[void](ClickNativeBack)
Start-Sleep -Seconds 1
CloseDialogs
'DONE'
