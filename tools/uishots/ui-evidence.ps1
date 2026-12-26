param(
    [Parameter(Mandatory = $true)][string]$Msi,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$UiShots,
    [string]$OutDir = (Join-Path $env:RUNNER_TEMP 'ui-evidence'),
    [double]$ColdStartLimit = 3.0,
    # The activation page was ready after about 2.5 s up to 1.0.11 ("yajes.local" waited on a network name lookup) and
    # after about 0.5 s since 1.0.13 ("yajes.localhost"). Fail when it creeps back.
    [double]$ActivationLimit = 1.5
)
# Real-window evidence on a clean Windows runner (CI only; nothing here ships):
#   1. Installs the MSI silently and starts the REAL YajesPlus.exe three times (first start after install, then two
#      more): time to the first painted window, time to the activation screen, memory, and a screenshot of every
#      top-level window (splash, activation) in English and Arabic; the startup-timeout screen too.
#   2. Copies the installed files to a separate folder and runs UiShots.exe "forms" there (CI has no license key) to
#      capture the workspace pages and every window a user can reach from them, in English and Arabic.
#   3. Uninstalls. Writes timings.md (also to the job summary) and fails when the first window takes longer than
#      $ColdStartLimit seconds.
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Yajes Plus'
$exe = Join-Path $installDir 'YajesPlus.exe'
$statusFile = Join-Path $env:LOCALAPPDATA 'YajesPlus\startup-status.txt'
$traceFile = Join-Path $env:TEMP 'yajes-startup.log'
$failures = New-Object System.Collections.ArrayList
$rows = New-Object System.Collections.ArrayList

function Stop-App {
    Get-Process YajesPlus, ScheduleChecker, WaSender, UiShots -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'msedgewebview2.exe' -and $_.CommandLine -like '*YajesPlus*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
}

function Status-Ms([string]$state) {
    if (-not (Test-Path $statusFile)) { return -1 }
    $line = Get-Content $statusFile -Encoding UTF8 | Where-Object { $_ -like "*$state*" } | Select-Object -First 1
    if ($line -match '\+(\d+)ms') { return [int]$Matches[1] }
    return -1
}

# Starts the real exe, watches its windows for $seconds, returns the measured numbers.
function Run-Real([string]$name, [int]$seconds = 14, [hashtable]$envs = @{}) {
    Stop-App
    Remove-Item $traceFile -Force -ErrorAction SilentlyContinue
    $env:YAJES_TRACE = '1'
    foreach ($k in $envs.Keys) { Set-Item "Env:\$k" $envs[$k] }
    try { $p = Start-Process $exe -WorkingDirectory $installDir -PassThru }
    finally { Remove-Item Env:\YAJES_TRACE -ErrorAction SilentlyContinue; foreach ($k in $envs.Keys) { Remove-Item "Env:\$k" -ErrorAction SilentlyContinue } }
    & $UiShots watch $p.Id $OutDir $name $seconds | ForEach-Object { Write-Host "  $_" }
    $json = Join-Path $OutDir "$name-windows.json"
    $w = if (Test-Path $json) { Get-Content $json -Raw | ConvertFrom-Json } else { $null }
    if (Test-Path $traceFile) { Copy-Item $traceFile (Join-Path $OutDir "$name-trace.log") -Force }
    if (Test-Path $statusFile) { Copy-Item $statusFile (Join-Path $OutDir "$name-startup-status.txt") -Force }
    $row = [pscustomobject]@{
        Run = $name
        FirstWindowS = if ($w) { [math]::Round($w.firstWindowMs / 1000.0, 2) } else { -1 }
        ActivationReadyS = [math]::Round((Status-Ms 'activation-ready') / 1000.0, 2)
        WorkingSetMB = if ($w) { $w.workingSetMB } else { 0 }
        PrivateMB = if ($w) { $w.privateMB } else { 0 }
        WebView2MB = if ($w) { $w.webview2PrivateMB } else { 0 }
        Windows = if ($w) { ($w.windows | ForEach-Object { "$($_.title) [$($_.class)] $($_.firstSeenMs) ms" }) -join '; ' } else { '' }
    }
    [void]$rows.Add($row)
    Write-Host ("{0}: first window {1} s, activation screen {2} s, app {3} MB working set, WebView2 {4} MB" -f $name, $row.FirstWindowS, $row.ActivationReadyS, $row.WorkingSetMB, $row.WebView2MB)
    Stop-App
    return $row
}

Get-Process YajesPlus -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
$log = Join-Path $OutDir 'install.log'
$p = Start-Process msiexec.exe -ArgumentList @('/i', "`"$((Resolve-Path $Msi).Path)`"", '/qn', '/norestart', 'YAJES_NO_LAUNCH=1', '/l*v', "`"$log`"") -PassThru
if (-not $p.WaitForExit(240000)) { throw 'msiexec did not finish' }
if ($p.ExitCode -ne 0) { throw "msiexec exit $($p.ExitCode)" }
$fv = (Get-Item $exe).VersionInfo
Write-Host ("File properties: ProductName '{0}', CompanyName '{1}', FileDescription '{2}', ProductVersion '{3}'" -f $fv.ProductName, $fv.CompanyName, $fv.FileDescription, $fv.ProductVersion)
[IO.File]::WriteAllText((Join-Path $OutDir 'file-properties.txt'), ("ProductName={0}`nCompanyName={1}`nFileDescription={2}`nProductVersion={3}`nFileVersion={4}`n" -f $fv.ProductName, $fv.CompanyName, $fv.FileDescription, $fv.ProductVersion, $fv.FileVersion))

# UiShots runs from a copy of the install folder (it loads the app's assemblies from next to itself).
$copy = Join-Path $env:RUNNER_TEMP 'yajes-ui-copy'
if (Test-Path $copy) { Remove-Item $copy -Recurse -Force }
Copy-Item $installDir $copy -Recurse
Copy-Item $UiShots $copy -Force
Copy-Item (Join-Path $installDir 'YajesPlus.exe.config') (Join-Path $copy 'UiShots.exe.config') -Force
$UiShots = Join-Path $copy 'UiShots.exe'

# 1.0.30: free 3-day trial. While it runs the workspace opens without a key; then the trial is ended on this runner so
# the activation screen timings, screenshots and the gate below measure the state after the trial, as before.
$tr = Start-Process $UiShots -ArgumentList @('trial', "`"$OutDir`"") -WorkingDirectory $copy -PassThru -Wait -RedirectStandardOutput (Join-Path $OutDir "trial.out.txt") -RedirectStandardError (Join-Path $OutDir "trial.err.txt")
$trialJson = Join-Path $OutDir 'trial.json'
$trial = if (Test-Path $trialJson) { Get-Content $trialJson -Raw | ConvertFrom-Json } else { $null }
Write-Host "Free trial: $(if ($trial) { Get-Content $trialJson -Raw } else { 'no result: ' + (Get-Content (Join-Path $OutDir 'trial.out.txt') -Raw -ErrorAction SilentlyContinue) })"
if (-not $trial -or -not $trial.passed) { [void]$failures.Add("free trial check failed: $(if ($trial) { Get-Content $trialJson -Raw } else { 'no trial.json' })") }
if ($env:GITHUB_STEP_SUMMARY -and $trial) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value "`n### Free 3-day trial`n`nbefore: ``$($trial.stateBefore)``, $($trial.daysLeftBefore) days left, workspace allowed: $($trial.workspaceAllowedDuringTrial); after ending it: ``$($trial.stateAfter)``, workspace allowed: $($trial.workspaceAllowedAfterTrial)`n" -Encoding UTF8 }

# Fresh data: no settings yet, the default (English) interface.
& $UiShots setlang English | Out-Host
$cold = Run-Real 'real-1-en-first-start'
$warm = Run-Real 'real-2-en'
$third = Run-Real 'real-3-en'
& $UiShots setlang Arabic | Out-Host
[void](Run-Real 'real-4-ar')
& $UiShots setlang English | Out-Host
[void](Run-Real 'real-5-startup-timeout' 22 @{ YAJES_SIMULATE_STARTUP_HANG = '1'; YAJES_STARTUP_TIMEOUT = '8' })

# Activation gate: the main window opened without an activation must show the activation screen and close unseen.
Stop-App
& $UiShots setlang English | Out-Host
$g = Start-Process $UiShots -ArgumentList @('gate', "`"$OutDir`"") -WorkingDirectory $copy -PassThru -RedirectStandardOutput (Join-Path $OutDir "gate.out.txt") -RedirectStandardError (Join-Path $OutDir "gate.err.txt")
if (-not $g.WaitForExit(90000)) { Stop-Process -Id $g.Id -Force; [void]$failures.Add('activation gate: did not finish in 90 s') }
$gateJson = Join-Path $OutDir 'gate.json'
$gate = if (Test-Path $gateJson) { Get-Content $gateJson -Raw | ConvertFrom-Json } else { $null }
Write-Host "Activation gate: $(if ($gate) { Get-Content $gateJson -Raw } else { 'no result' })"
if (-not $gate -or -not $gate.passed) { [void]$failures.Add("activation gate failed: $(if ($gate) { Get-Content $gateJson -Raw } else { 'no gate.json' })") }

# 1.0.17 live check: hidden WhatsApp view against the real web.whatsapp.com (signed out). wa-js and the bridge must load by
# themselves on the QR page. A warning only: the runner may not reach WhatsApp, and WhatsApp can change its page.
Stop-App
$wl = Start-Process $UiShots -ArgumentList @('walive', "`"$OutDir`"") -WorkingDirectory $copy -PassThru -RedirectStandardOutput (Join-Path $OutDir "walive.out.txt") -RedirectStandardError (Join-Path $OutDir "walive.err.txt")
if (-not $wl.WaitForExit(180000)) { Stop-Process -Id $wl.Id -Force }
$wlJson = Join-Path $OutDir 'walive.json'
if (Test-Path $wlJson) {
    $wlText = Get-Content $wlJson -Raw
    Write-Host "WhatsApp live check: $wlText"
    $wlr = $wlText | ConvertFrom-Json
    if ($wlr.verdict -ne 'passed') { Write-Host "::warning::WhatsApp live check: $($wlr.verdict) (see ui-evidence/walive.json)" }
    if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value "`n### WhatsApp live check (hidden view, signed out)`n`n``$($wlr.verdict)``, QR after $($wlr.qrSeconds) s, wa-js ready after $($wlr.readySeconds) s`n" -Encoding UTF8 }
} else { Write-Host "::warning::WhatsApp live check wrote no result" }

# In-process run of the main window from the copy of the install folder.
$copyShots = $UiShots
foreach ($lang in 'en', 'ar') {
    Stop-App
    & $copyShots setlang $(if ($lang -eq 'ar') { 'Arabic' } else { 'English' }) | Out-Host
    Remove-Item $traceFile -Force -ErrorAction SilentlyContinue
    $env:YAJES_TRACE = '1'
    $f = Start-Process $copyShots -ArgumentList @('forms', "`"$OutDir`"", $lang) -WorkingDirectory $copy -PassThru -RedirectStandardOutput (Join-Path $OutDir "forms-$lang.out.txt") -RedirectStandardError (Join-Path $OutDir "forms-$lang.err.txt")
    Remove-Item Env:\YAJES_TRACE
    if (-not $f.WaitForExit(240000)) { Write-Host "forms $lang did not finish in 240 s"; Stop-Process -Id $f.Id -Force }
    if (Test-Path $traceFile) { Copy-Item $traceFile (Join-Path $OutDir "forms-$lang-trace.log") -Force }
    $tj = Join-Path $OutDir "forms-$lang-timings.json"
    if (Test-Path $tj) { Write-Host "forms $lang timings: $(Get-Content $tj -Raw)" } else { [void]$failures.Add("forms $lang wrote no timings") }
}
# 1.0.27 freeze test: the owner's data (empty Contacts list, 20,000 cached WhatsApp contacts, 600 recent chats, 300 Maps
# leads with a daily auto-add search, 20,000 people in the contacts store, saved numbers with WhatsApp LIDs), then
# Contacts and the other audience pages, while the main window is asked every 50 ms whether it still answers.
# Windows shows "not responding" after 5 s; the build fails when the window did not answer for 3 s or more.
Stop-App
& $copyShots setlang Arabic | Out-Host
$fz = Start-Process $copyShots -ArgumentList @('freeze', "`"$OutDir`"", '20000') -WorkingDirectory $copy -PassThru -RedirectStandardOutput (Join-Path $OutDir "freeze.out.txt") -RedirectStandardError (Join-Path $OutDir "freeze.err.txt")
if (-not $fz.WaitForExit(260000)) { Write-Host "freeze test did not finish in 260 s"; Stop-Process -Id $fz.Id -Force }
$fzJson = Join-Path $OutDir 'freeze.json'
if (Test-Path $fzJson) {
    $fzText = Get-Content $fzJson -Raw
    Write-Host "Freeze test: $fzText"
    $fzr = $fzText | ConvertFrom-Json
    if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value "`n### Freeze test (owner's data, Contacts and audience pages)`n`nlongest time the window did not answer: $($fzr.maxStallMs) ms on ``$($fzr.maxStallPage)``; longest tracked work: $($fzr.longestTrackedMs) ms ``$($fzr.longestTracked)``; contacts in the list after the cache load: $($fzr.contactsInList)`n" -Encoding UTF8 }
    if ($fzr.how -ne 'done') { [void]$failures.Add("freeze test: did not finish ($($fzr.how))") }
    if ([int]$fzr.maxStallMs -ge 3000) { [void]$failures.Add("freeze test: the window did not answer for $($fzr.maxStallMs) ms on $($fzr.maxStallPage) (limit 3000 ms); see ui-evidence/freeze.log") }
} else { [void]$failures.Add('freeze test wrote no freeze.json') }
Get-Content (Join-Path $OutDir 'freeze.log') -ErrorAction SilentlyContinue | Select-Object -Last 120 | ForEach-Object { Write-Host "  $_" }

Stop-App
Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($copy, [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }

$p = Start-Process msiexec.exe -ArgumentList @('/x', "`"$((Resolve-Path $Msi).Path)`"", '/qn', '/norestart') -PassThru
[void]$p.WaitForExit(180000)

$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine("# Real window evidence, Yajes Plus $Version`n")
[void]$md.AppendLine('| Run | First window (s) | Activation screen (s) | App working set (MB) | App private (MB) | WebView2 private (MB) |')
[void]$md.AppendLine('|---|---|---|---|---|---|')
$rows | ForEach-Object { [void]$md.AppendLine("| $($_.Run) | $($_.FirstWindowS) | $($_.ActivationReadyS) | $($_.WorkingSetMB) | $($_.PrivateMB) | $($_.WebView2MB) |") }
foreach ($lang in 'en', 'ar') {
    $tj = Join-Path $OutDir "forms-$lang-timings.json"
    if (Test-Path $tj) { [void]$md.AppendLine("`nMain window ($lang, in-process from a copy of the install folder): ``$(Get-Content $tj -Raw)``") }
}
[void]$md.AppendLine("`nScreenshots: $(@(Get-ChildItem $OutDir -Filter *.png).Count)")
[IO.File]::WriteAllText((Join-Path $OutDir 'timings.md'), $md.ToString())
Write-Host $md.ToString()
if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $md.ToString() -Encoding UTF8 }

# Activation time: the middle of the three starts must be under the limit (a regression such as the old ".local" lookup
# slows every start), and no single start may take more than twice the limit. One slow start on a busy shared runner
# (seen once at 1.53 s next to 0.57 s and 0.62 s) is noise, not a regression.
foreach ($r in @($cold, $warm, $third)) {
    if ($r.FirstWindowS -lt 0 -or $r.FirstWindowS -gt $ColdStartLimit) { [void]$failures.Add("$($r.Run): first window after $($r.FirstWindowS) s (limit $ColdStartLimit s)") }
    if ($r.ActivationReadyS -lt 0) { [void]$failures.Add("$($r.Run): the activation screen did not report ready") }
    elseif ($r.ActivationReadyS -gt 2 * $ActivationLimit) { [void]$failures.Add("$($r.Run): activation screen ready after $($r.ActivationReadyS) s (limit for one start $(2 * $ActivationLimit) s)") }
}
$activation = @(@($cold, $warm, $third) | Where-Object { $_.ActivationReadyS -ge 0 } | ForEach-Object { [double]$_.ActivationReadyS } | Sort-Object)
if ($activation.Count -eq 3 -and $activation[1] -gt $ActivationLimit) { [void]$failures.Add("activation screen ready after $($activation[1]) s in the middle of three starts (limit $ActivationLimit s)") }
if ($failures.Count) { throw ("UI evidence failed:`n" + ($failures -join "`n")) }
Write-Host 'UI evidence collected.'
