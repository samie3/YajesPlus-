param(
  [string]$ExePath = 'D:\autos\bot\rebrand\Out\YajesPlus\YajesPlus.exe',
  [int]$StartupSeconds = 20,
  [int]$BrowserSeconds = 15
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$start = Get-Date
Get-Process YajesPlus -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 2
$app = Start-Process $ExePath -PassThru
Start-Sleep -Seconds $StartupSeconds
if ($app.HasExited) { throw 'Yajes Plus exited during startup.' }

$root = [Windows.Automation.AutomationElement]::RootElement
$cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id)
$main = $null
for ($i = 0; $i -lt 30 -and $main -eq $null; $i++) {
  $main = $root.FindAll([Windows.Automation.TreeScope]::Children, $cond) |
    Where-Object { $_.Current.BoundingRectangle.Width -ge 800 } |
    Select-Object -First 1
  if ($main -eq $null) { Start-Sleep -Seconds 1 }
}
if ($main -eq $null) { throw 'Main window not found.' }

function Find-El([string]$name) {
  $currentMain = $root.FindAll([Windows.Automation.TreeScope]::Children, $cond) |
    Where-Object { $_.Current.BoundingRectangle.Width -ge 800 } |
    Select-Object -First 1
  $currentMain.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition) |
    Where-Object { $_.Current.Name -eq $name -and $_.Current.BoundingRectangle.Width -gt 0 } |
    Select-Object -First 1
}
function Invoke-El($element) {
  if ($element -eq $null) { return $false }
  try {
    $element.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    return $true
  } catch {
    return $false
  }
}

$homeEl = Find-El 'Overview'
$accounts = Find-El 'Accounts'
$open = $null

if (-not (Invoke-El $accounts)) { throw 'Accounts navigation not found.' }
for ($i = 0; $i -lt 15 -and $open -eq $null; $i++) {
  Start-Sleep -Seconds 1
  $open = Find-El 'Open WhatsApp browser'
}
if (-not (Invoke-El $open)) { throw 'Open WhatsApp browser button not found.' }
Start-Sleep -Seconds $BrowserSeconds

$latestError = Get-ChildItem 'C:\ProgramData\WaSender_original' -Filter 'MainUC.Init_*.json' -ErrorAction SilentlyContinue |
  Sort-Object LastWriteTime -Descending |
  Select-Object -First 1
$mainUcError = $latestError -ne $null -and $latestError.LastWriteTime -ge $start
$whatsApp = Find-El 'WhatsApp'
$back = Find-El 'Back to tools'
$crashLog = Join-Path $env:LOCALAPPDATA 'YajesPlus\yajesplus_crash.log'

Write-Output ('home=' + ($homeEl -ne $null))
Write-Output ('whatsapp=' + ($whatsApp -ne $null))
Write-Output ('back=' + ($back -ne $null))
Write-Output ('mainucError=' + $mainUcError)
Write-Output ('crashLog=' + (Test-Path $crashLog))
Get-Process YajesPlus -ErrorAction SilentlyContinue | Stop-Process -Force

if (-not ($whatsApp -ne $null) -or $mainUcError -or (Test-Path $crashLog)) { exit 1 }
exit 0


