param([string]$Path, [int]$TimeoutSeconds = 15)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public class FD {
  public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, UIntPtr e);
  public static void Click(int x, int y) { SetCursorPos(x, y); System.Threading.Thread.Sleep(120); mouse_event(0x2,0,0,0,UIntPtr.Zero); mouse_event(0x4,0,0,0,UIntPtr.Zero); }
  public static List<IntPtr> Windows(uint pid) {
    List<IntPtr> list = new List<IntPtr>();
    EnumWindows(delegate(IntPtr h, IntPtr l) { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) list.Add(h); return true; }, IntPtr.Zero);
    return list;
  }
}
'@
$app = Get-Process YajesPlus -ErrorAction Stop | Select-Object -First 1
$root = [Windows.Automation.AutomationElement]::RootElement
$found = $false
for ($i = 0; $i -lt $TimeoutSeconds * 2 -and -not $found; $i++) {
  foreach ($h in [FD]::Windows([uint32]$app.Id)) {
    try {
      $win = [Windows.Automation.AutomationElement]::FromHandle($h)
      $edits = $win.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object {
        $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Edit' -and $_.Current.Name -match 'File name|اسم الملف'
      }
      $edit = $edits | Select-Object -First 1
      if ($edit -ne $null) {
        $bb = $edit.Current.BoundingRectangle
        [FD]::SetForegroundWindow($h) | Out-Null
        Start-Sleep -Milliseconds 250
        [FD]::Click([int]($bb.X + $bb.Width / 2), [int]($bb.Y + $bb.Height / 2))
        Start-Sleep -Milliseconds 250
        [System.Windows.Forms.SendKeys]::SendWait('^a')
        Start-Sleep -Milliseconds 150
        [System.Windows.Forms.SendKeys]::SendWait($Path + '{ENTER}')
        $found = $true
        break
      }
    } catch { }
  }
  if (-not $found) { Start-Sleep -Milliseconds 500 }
}
if (-not $found) { Write-Output 'dialog not found'; exit 1 }
Write-Output 'dialog accepted'
