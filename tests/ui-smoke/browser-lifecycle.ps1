param([int]$Port = 9333)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$tempRoot = Join-Path $env:TEMP 'yajes-ui-tests'
New-Item -ItemType Directory -Force $tempRoot | Out-Null
$marker = Join-Path $tempRoot 'browser-back.marker'
$log = Join-Path $tempRoot 'browser-lifecycle.log'
$err = Join-Path $tempRoot 'browser-lifecycle.err'
foreach ($path in @($marker, $log, $err)) { if (Test-Path $path) { Remove-Item $path -Force } }

# Start the app first with:
#   $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=9333"
#   Start-Process <path>\YajesPlus.exe

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class ToolBackClicker {
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
'@
$rootElement = [System.Windows.Automation.AutomationElement]::RootElement

function Get-MainWindow([int]$processId) {
    $condition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)),
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Yajes Plus'))
    )
    return $rootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
}

function Invoke-BackButton([int]$processId) {
    $window = Get-MainWindow $processId
    if ($window -eq $null) { return 'no-main-window' }
    $all = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    for ($i = 0; $i -lt $all.Count; $i++) {
        $element = $all.Item($i)
        if ($element.Current.ClassName -notlike 'WindowsForms10.BUTTON*') { continue }
        $rect = $element.Current.BoundingRectangle
        if ($element.Current.Name.Length -eq 1 -and $rect.Width -ge 25 -and $rect.Width -le 70 -and $rect.Height -ge 25 -and $rect.Height -le 70 -and $rect.Y -lt 300) {
            [ToolBackClicker]::SendMessage([IntPtr]$element.Current.NativeWindowHandle, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
            return 'back-invoked'
        }
    }
    return 'no-back-button'
}

$app = Get-Process YajesPlus -ErrorAction SilentlyContinue | Sort-Object StartTime -Descending | Select-Object -First 1
if ($app -eq $null) { throw 'YajesPlus is not running. Start it with WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS set.' }
$processId = $app.Id
'pid=' + $processId

$p = Start-Process node -ArgumentList @((Join-Path $root 'browser-lifecycle.mjs'), "$Port", $marker, $tempRoot) -PassThru -RedirectStandardOutput $log -RedirectStandardError $err -WindowStyle Hidden
$ready = $false
for ($i = 0; $i -lt 400; $i++) {
    Start-Sleep -Milliseconds 500
    if (Test-Path $marker) { $ready = $true; break }
    if ($p.HasExited) { break }
}
'ready=' + $ready

if ($ready) {
    Start-Sleep -Milliseconds 1200
    'first-back=' + (Invoke-BackButton $processId)
}

$p.WaitForExit(300000) | Out-Null
$p.Refresh()
$exitCode = $p.ExitCode
'cleanup-back=' + (Invoke-BackButton $processId)
'--- OUT ---'
Get-Content $log -ErrorAction SilentlyContinue | ForEach-Object { $_.ToString() }
'--- ERR ---'
Get-Content $err -ErrorAction SilentlyContinue | ForEach-Object { $_.ToString() }

if ($null -eq $exitCode) {
    $text = Get-Content $log -Raw -ErrorAction SilentlyContinue
    if ($text -match 'SUMMARY 6/6 passed') { $exitCode = 0 } else { $exitCode = 1 }
}
'exit=' + $exitCode
if ($exitCode -ne 0) { exit 1 }
