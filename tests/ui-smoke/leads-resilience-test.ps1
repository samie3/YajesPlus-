param(
    [string]$ExePath = 'D:\autos\bot\rebrand\Out\YajesPlus\YajesPlus.exe',
    [int]$Port = 9333
)

$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$step = Join-Path $PSScriptRoot 'leads-resilience.mjs'
$jobName = 'Resilience test ' + (Get-Date -Format 'HHmmss')
$failures = 0

$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=$Port"

function Start-App {
    Start-Process -FilePath $ExePath | Out-Null
    Start-Sleep -Seconds 16
}

function Stop-App {
    Get-Process YajesPlus -ErrorAction SilentlyContinue | ForEach-Object {
        taskkill /PID $_.Id /T /F 2>&1 | Out-Null
    }
    Start-Sleep -Seconds 3
}

function Invoke-Step([string]$Mode) {
    node $step $Port $Mode $jobName
    if ($LASTEXITCODE -ne 0) {
        $script:failures++
    }
}

Stop-App
Start-App
Invoke-Step 'create'
Invoke-Step 'start'
Start-Sleep -Seconds 12
Write-Host 'Killing the app mid-run to simulate an interruption...'
Stop-App
Start-App
Invoke-Step 'check-paused'
Invoke-Step 'resume'
Stop-App
Start-App
Invoke-Step 'check-persist'
Invoke-Step 'invalid'
Stop-App

Write-Host "RESILIENCE SUMMARY failures=$failures job=$jobName"
exit $failures
