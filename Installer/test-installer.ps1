param(
    [Parameter(Mandatory = $true)][string]$Msi,
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$PreviousMsiUrl = '',
    # More older releases (separated by ';') that must upgrade cleanly to this one (quick silent check at the end).
    [string]$ExtraPreviousMsiUrls = '',
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'installer-test'),
    # The packed Google Maps engine (tools\gosom\pack-engine.py): the zip and maps-engine.json next to it.
    [Parameter(Mandatory = $true)][string]$EngineZip
)
# Real install tests on a clean Windows runner (writes results.md and screenshots to $WorkDir):
#   previous release install, upgrade with the old app open (basic UI, auto-start after install), same version blocked
#   (exact MSI and a rebuild), downgrade blocked, first start from System32 reaching the activation screen, the startup
#   timeout message, ScheduleChecker and the WaSender.exe launcher, uninstall with the app open, fresh install with
#   auto-start, uninstall with the app closed. Every msiexec run has a hard timeout so a hang fails fast with its log.
#   Google Maps engine (not in the MSI, downloaded on first use): installed size under 199 MB with no engine files, an
#   upgrade from 1.0.8 keeps its engine and uses it without downloading, a damaged download is rejected, an interrupted
#   download resumes, a real Google Maps search runs from the downloaded engine, and uninstall removes the engine.
#   Data folder (1.0.22): the user's data moves from %ProgramData%\YajesPlus to %LOCALAPPDATA%\YajesPlus\Data by a COPY on
#   the first start (not while a campaign is unfinished), the old folder stays as it was, the send queue is the same file,
#   the vendor code (ScheduleChecker) follows, uninstall keeps the data, a fresh install writes nothing to %ProgramData%.
$ErrorActionPreference = 'Stop'
$upgradeCode = '{6F1C3B2A-8D4E-4B7A-9C21-5E0F7A3D2B11}'
New-Item -ItemType Directory -Force -Path $WorkDir | Out-Null
$Msi = (Resolve-Path $Msi).Path
$failures = New-Object System.Collections.ArrayList
$script:timings = New-Object System.Collections.ArrayList
$script:results = New-Object System.Collections.ArrayList
$uninstallLimit = 20
$EngineZip = (Resolve-Path $EngineZip).Path
$engine = Get-Content (Join-Path (Split-Path $EngineZip) 'maps-engine.json') -Raw | ConvertFrom-Json
if ($engine.asset -ne (Split-Path $EngineZip -Leaf)) { throw "maps-engine.json describes $($engine.asset), not $(Split-Path $EngineZip -Leaf)." }
$engineRoot = Join-Path $env:LOCALAPPDATA 'YajesPlus\maps-engine'
$engineDir = Join-Path $engineRoot $engine.id
$sizeLimitMB = 199

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Yajes Plus'
$exe = Join-Path $installDir 'YajesPlus.exe'
$statusFile = Join-Path $env:LOCALAPPDATA 'YajesPlus\startup-status.txt'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
# Some runner images have no HKCU Run key until something writes to it; the uninstall checks below write to it.
if (-not (Test-Path $runKey)) { New-Item -Path $runKey -Force | Out-Null }
$runValue = 'RUnONStartUpScheduleChecker'
$desktopLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Yajes Plus.lnk'
# Data folder (1.0.22): per Windows user. Up to 1.0.21 it was %ProgramData%\YajesPlus (+ %ProgramData%\WaAutoreplyRules.json).
$localRoot = Join-Path $env:LOCALAPPDATA 'YajesPlus'
$newData = Join-Path $localRoot 'Data'
$newMarker = Join-Path $newData 'yajes-data.txt'
$legacyData = Join-Path $env:ProgramData 'YajesPlus'
$legacyRules = Join-Path $env:ProgramData 'WaAutoreplyRules.json'
$bootstrap = Join-Path $env:LOCALAPPDATA 'WASender\datafolder.txt'
$queueDb = Join-Path $localRoot 'send-queue.db'
$migrationLog = Join-Path $localRoot 'logs\data-migration.log'
$startLnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Yajes Plus.lnk'

function Fail([string]$message) { [void]$failures.Add($message); Write-Host "::error::$message" }

function Check([string]$test, [bool]$ok, [string]$detail = '') {
    [void]$script:results.Add([pscustomobject]@{ Test = $test; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $test  $detail" } else { Fail "$test $detail" }
}

function Read-Log([string]$log) {
    if (-not (Test-Path $log)) { return '' }
    $bytes = [IO.File]::ReadAllBytes($log)
    if ($bytes.Length -gt 1 -and ($bytes[1] -eq 0 -or ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE))) { return [Text.Encoding]::Unicode.GetString($bytes) }
    return [Text.Encoding]::Default.GetString($bytes)
}

function LogHas([string]$log, [string]$text) { return (Read-Log $log).Contains($text) }

function Msi-Count([string]$path, [string]$table) {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, @($path, 0))
    $view = $db.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $db, @("SELECT * FROM ``$table``"))
    [void]$view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null)
    $n = 0
    while ($view.GetType().InvokeMember('Fetch', 'InvokeMethod', $null, $view, $null)) { $n++ }
    [void]$view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($view); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($db)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    return $n
}

function Show-Arp {
    $userData = @(Get-ChildItem 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Installer\UserData\*\Products' -ErrorAction SilentlyContinue | ForEach-Object { $_.PSPath })
    foreach ($root in @($userData) + @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall')) {
        if (-not (Test-Path $root)) { continue }
        Get-ChildItem $root -ErrorAction SilentlyContinue | ForEach-Object { $k = $_.PSPath; if (Test-Path "$k\InstallProperties") { Get-ItemProperty "$k\InstallProperties" } else { Get-ItemProperty $k } } | Where-Object { $_.DisplayName -eq 'Yajes Plus' } | ForEach-Object {
            Write-Host "ARP entry under $root"
            foreach ($k in 'DisplayName', 'DisplayVersion', 'Publisher', 'DisplayIcon', 'URLInfoAbout', 'HelpLink', 'URLUpdateInfo', 'Contact', 'Comments', 'EstimatedSize', 'NoRepair', 'NoModify') { Write-Host ("  {0,-15} {1}" -f $k, $_.$k) }
            $script:arp = $_
        }
    }
}

# Runs msiexec without -Wait (which would also wait for anything msiexec starts, like the goodbye browser or the app)
# and with a hard timeout, so a hang fails in minutes with the tail of its log instead of hanging the job.
function Invoke-Msi([string]$what, [string]$path, [string]$name, [string]$ui = '/qn', [int]$timeoutSec = 180, [string[]]$extra = @()) {
    $log = Join-Path $WorkDir "$name.log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process msiexec.exe -ArgumentList (@($what, "`"$path`"", $ui, '/norestart', '/l*v', "`"$log`"") + $extra) -PassThru
    $done = $p.WaitForExit($timeoutSec * 1000)
    $watch.Stop()
    $code = if ($done) { $p.ExitCode } else { -1 }
    if (-not $done) {
        Fail "msiexec $what $name did not finish within $timeoutSec s."
        (Read-Log $log) -split "`r?`n" | Select-Object -Last 40 | ForEach-Object { Write-Host "    $_" }
        Get-Process msiexec -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 3
    }
    Write-Host ("msiexec {0} {1} {2} -> exit {3} in {4:N1} s" -f $what, (Split-Path $path -Leaf), $ui, $code, $watch.Elapsed.TotalSeconds)
    [void]$script:timings.Add([pscustomobject]@{ Step = $name; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Exit = $code; UI = $ui })
    if ($code -ne 0 -and (Test-Path $log)) {
        (Read-Log $log) -split "`r?`n" | Where-Object { $_ -match 'LaunchCondition|already installed|newer version|Return value 3|Error \d+|held in use' } | Select-Object -First 15 | ForEach-Object { Write-Host "    $_" }
    }
    return [pscustomobject]@{ Code = $code; Log = $log; Seconds = $watch.Elapsed.TotalSeconds }
}

function Get-Installed {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $codes = @($installer.GetType().InvokeMember('RelatedProducts', 'GetProperty', $null, $installer, @($upgradeCode)))
    $list = @()
    foreach ($code in $codes) {
        if (-not $code) { continue }
        $ver = $installer.GetType().InvokeMember('ProductInfo', 'GetProperty', $null, $installer, @($code, 'VersionString'))
        $list += [pscustomobject]@{ ProductCode = $code; Version = $ver }
    }
    return , $list
}

function Show-Installed([string]$label) {
    $items = Get-Installed
    Write-Host ("Installed after {0}: {1}" -f $label, (($items | ForEach-Object { "$($_.Version) $($_.ProductCode)" }) -join '; '))
    return , $items
}

# Every process running from the install folder (the app, ScheduleChecker, WaSender, chromedriver) or from the
# downloaded Google Maps engine (google-maps-scraper, node, chrome-headless-shell).
function Get-InstallProcs {
    $prefixes = @(($installDir.TrimEnd('\') + '\'), ($engineRoot.TrimEnd('\') + '\'))
    return , @(Get-CimInstance Win32_Process | Where-Object { $path = $_.ExecutablePath; $path -and @($prefixes | Where-Object { $path.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0 })
}

function Stop-InstallProcs {
    Get-Process YajesPlus, ScheduleChecker, WaSender -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    (Get-InstallProcs) | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
}

# Waits for YajesPlus.exe from the install folder started after $since; returns the process or $null.
function Wait-AppStarted([datetime]$since, [int]$timeoutSec = 30) {
    $limit = (Get-Date).AddSeconds($timeoutSec)
    do {
        $p = Get-Process YajesPlus -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -ge $since.AddSeconds(-1) -and $_.Path -and $_.Path.StartsWith($installDir, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
        if ($p) { return $p }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $limit)
    return $null
}

# Waits until startup-status.txt reaches a final line; returns [pscustomobject]@{ State; Seconds; Text }.
function Wait-StartupStatus([datetime]$since, [int]$timeoutSec = 90) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $limit = (Get-Date).AddSeconds($timeoutSec)
    $text = ''
    do {
        if ((Test-Path $statusFile) -and (Get-Item $statusFile).LastWriteTime -ge $since.AddSeconds(-1)) {
            $text = Get-Content $statusFile -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
            foreach ($state in 'activation-ready', 'workspace-ready', 'startup-timeout') {
                if ($text -and $text.Contains($state)) { return [pscustomobject]@{ State = $state; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Text = $text } }
            }
        }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $limit)
    return [pscustomobject]@{ State = 'none'; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1); Text = $text }
}

function Save-Screen([string]$name) {
    try {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing
        $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
        $bmp.Save((Join-Path $WorkDir $name), [System.Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose(); $bmp.Dispose()
        Write-Host "Screenshot: $name"
    } catch { Write-Host "Screenshot not available: $($_.Exception.Message)" }
}

# Local download server for the engine (supports Range, logs each request), like the release download it stands in for.
$serverScript = @'
import http.server, os, sys
root, log = sys.argv[2], sys.argv[3]
class Handler(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        path = os.path.join(root, os.path.basename(self.path))
        rng = self.headers.get("Range") or ""
        with open(log, "a") as out:
            out.write("GET %s range=%s\n" % (self.path, rng))
        if not os.path.isfile(path):
            self.send_error(404)
            return
        size = os.path.getsize(path)
        start = int(rng[6:].split("-")[0]) if rng.startswith("bytes=") else 0
        self.send_response(206 if start else 200)
        self.send_header("Content-Length", str(size - start))
        if start:
            self.send_header("Content-Range", "bytes %d-%d/%d" % (start, size - 1, size))
        self.end_headers()
        with open(path, "rb") as data:
            data.seek(start)
            while True:
                block = data.read(1 << 20)
                if not block:
                    break
                self.wfile.write(block)
    def log_message(self, *args):
        pass
http.server.ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
'@
$serverPy = Join-Path $WorkDir 'engine-server.py'
[IO.File]::WriteAllText($serverPy, $serverScript)
$serverLog = Join-Path $WorkDir 'engine-server.log'
$serverPort = 8765
$serverRoot = Join-Path $WorkDir 'engine-feed'
New-Item -ItemType Directory -Force -Path $serverRoot | Out-Null
$script:server = $null
function Start-EngineServer {
    if ($script:server -and -not $script:server.HasExited) { return }
    $script:server = Start-Process python -ArgumentList @("`"$serverPy`"", $serverPort, "`"$serverRoot`"", "`"$serverLog`"") -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 2
}
function Stop-EngineServer { if ($script:server -and -not $script:server.HasExited) { Stop-Process -Id $script:server.Id -Force } }

# YajesPlus.exe --maps-engine-install (what the app does on first Maps use, without the UI). Returns the result JSON
# with Exit and Seconds added.
function Invoke-EngineInstall([string]$name, [string]$url, [int]$timeoutSec = 300) {
    $json = Join-Path $WorkDir "$name.json"
    Remove-Item $json -Force -ErrorAction SilentlyContinue
    $env:YAJES_MAPS_ENGINE_URL = $url
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try { $p = Start-Process $exe -ArgumentList @('--maps-engine-install', "`"$json`"") -WorkingDirectory "$env:SystemRoot\System32" -PassThru }
    finally { Remove-Item Env:\YAJES_MAPS_ENGINE_URL }
    $done = $p.WaitForExit($timeoutSec * 1000)
    $watch.Stop()
    if (-not $done) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
    $result = if (Test-Path $json) { Get-Content $json -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{ ok = $false; source = ''; error = 'no result file' } }
    $result | Add-Member -NotePropertyName Exit -NotePropertyValue $(if ($done) { $p.ExitCode } else { -1 }) -Force
    $result | Add-Member -NotePropertyName Seconds -NotePropertyValue ([math]::Round($watch.Elapsed.TotalSeconds, 1)) -Force
    [void]$script:timings.Add([pscustomobject]@{ Step = $name; Seconds = $result.Seconds; Exit = $result.Exit; UI = 'cli' })
    Write-Host ("{0}: exit {1}, ok {2}, source {3}, {4} s {5}" -f $name, $result.Exit, $result.ok, $result.source, $result.Seconds, $result.error)
    return $result
}

function Save-MapsLog([string]$name) {
    Get-ChildItem $env:ProgramData, (Join-Path $env:LOCALAPPDATA 'YajesPlus') -Recurse -Filter 'maps-engine.log' -ErrorAction SilentlyContinue | Select-Object -First 1 | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $WorkDir $name) -Force
        Get-Content $_.FullName -Tail 25 | ForEach-Object { Write-Host "    $_" }
    }
}

# A real Google Maps search with the engine the app prepared, the way MapsEngine.Run starts it, on an empty profile
# so nothing cached on the runner can help. Returns the number of places found.
function Invoke-EngineSearch($installResult) {
    $work = Join-Path $WorkDir 'maps-search'
    $profileDir = Join-Path $work 'home'
    New-Item -ItemType Directory -Force -Path $work, "$profileDir\AppData\Local" | Out-Null
    Set-Content -Path "$work\queries.txt" -Value 'coffee in Riyadh' -Encoding UTF8
    $saved = @{ USERPROFILE = $env:USERPROFILE; LOCALAPPDATA = $env:LOCALAPPDATA }
    $env:PLAYWRIGHT_BROWSERS_PATH = $installResult.browsers
    $env:PLAYWRIGHT_DRIVER_PATH = $installResult.driver
    $env:SCRAPEMATE_SKIP_PLAYWRIGHT_BROWSER_INSTALL = '1'
    $env:USERPROFILE = $profileDir
    $env:LOCALAPPDATA = "$profileDir\AppData\Local"
    try {
        $arguments = "-input `"$work\queries.txt`" -results `"$work\results.json`" -json -depth 1 -lang en -c 1 -exit-on-inactivity 3m"
        $process = Start-Process -FilePath $installResult.executable -ArgumentList $arguments -WorkingDirectory $work -RedirectStandardOutput "$work\out.log" -RedirectStandardError "$work\err.log" -NoNewWindow -PassThru
        if (-not $process.WaitForExit(600000)) { Stop-Process -Id $process.Id -Force; Write-Host 'Search timed out after 10 minutes.' }
    }
    finally {
        $env:USERPROFILE = $saved.USERPROFILE; $env:LOCALAPPDATA = $saved.LOCALAPPDATA
        Remove-Item Env:\PLAYWRIGHT_BROWSERS_PATH, Env:\PLAYWRIGHT_DRIVER_PATH, Env:\SCRAPEMATE_SKIP_PLAYWRIGHT_BROWSER_INSTALL -ErrorAction SilentlyContinue
    }
    Get-Content "$work\out.log", "$work\err.log" -ErrorAction SilentlyContinue | Select-Object -Last 15 | ForEach-Object { Write-Host "    $_" }
    if (Test-Path "$profileDir\AppData\Local\ms-playwright-go") { Fail 'The Playwright driver was downloaded at run time.' }
    $rows = if (Test-Path "$work\results.json") { @(Get-Content "$work\results.json" | Where-Object { $_.Trim() }).Count } else { 0 }
    Copy-Item "$work\results.json" (Join-Path $WorkDir 'maps-search-results.json') -ErrorAction SilentlyContinue
    return $rows
}

# The folder ProjectCommon.dll uses: datafolder.txt holds a full path (1.0.22) or a folder name in %ProgramData% (before).
function Get-DataRoot {
    $value = if (Test-Path $bootstrap) { (Get-Content $bootstrap -Raw -Encoding UTF8).Trim() } else { '' }
    if (-not $value) { return (Join-Path $env:ProgramData 'WaSender_original') }
    if ([IO.Path]::IsPathRooted($value)) { return $value }
    return (Join-Path $env:ProgramData $value)
}

function Read-Marker([string]$key) {
    if (-not (Test-Path $newMarker)) { return '' }
    $line = Get-Content $newMarker -Encoding UTF8 | Where-Object { $_ -like "$key=*" } | Select-Object -First 1
    if ($line) { return $line.Substring($key.Length + 1) }
    return ''
}

function File-Hash([string]$path) { if (Test-Path -LiteralPath $path) { return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash } return 'missing' }

# Files a 1.0.21 user has in %ProgramData%\YajesPlus (a linked WhatsApp account's session in its WebView2 profile, a
# settings-like file) plus a browser cache file that is not copied.
$seedFiles = @(
    'SysFiles\installer-test-seed.json',
    'installer-test-blocklist.txt',
    'Profiles\installer-test-account\EBWebView\Local State',
    'Profiles\installer-test-account\EBWebView\Default\Network\Cookies',
    'Profiles\installer-test-account\EBWebView\Default\Local Storage\leveldb\000003.log',
    'Profiles\installer-test-account\EBWebView\Default\IndexedDB\https_web.whatsapp.com_0.indexeddb.leveldb\000005.ldb'
)
$seedCache = 'Profiles\installer-test-account\EBWebView\Default\Cache\Cache_Data\data_1'
function Seed-LegacyData {
    $i = 0
    foreach ($rel in @($seedFiles) + @($seedCache)) {
        $path = Join-Path $legacyData $rel
        New-Item -ItemType Directory -Force -Path (Split-Path $path) | Out-Null
        $bytes = New-Object byte[] (32768 + 4096 * $i); (New-Object Random (22 + $i)).NextBytes($bytes); $i++
        [IO.File]::WriteAllBytes($path, $bytes)
    }
    if (-not (Test-Path $legacyRules)) { [IO.File]::WriteAllText($legacyRules, '[]') }
    New-Item -ItemType Directory -Force -Path (Split-Path $bootstrap) | Out-Null
    [IO.File]::WriteAllText($bootstrap, 'YajesPlus')
}

# A campaign in the sending queue (what a crash in the middle of a campaign leaves): one recipient sent, one pending.
# Columns are named: since 1.0.30 the free trial opens the workspace on the runner, which adds the 1.0.23 columns
# (campaigns.paused, items.account) to the queue before this script runs again.
$queueScript = @'
import sqlite3, sys
db, state = sys.argv[1], sys.argv[2]
c = sqlite3.connect(db)
c.executescript("""
CREATE TABLE IF NOT EXISTS campaigns (id TEXT PRIMARY KEY, kind TEXT NOT NULL, name TEXT NOT NULL DEFAULT '', state TEXT NOT NULL, model TEXT NOT NULL DEFAULT '', total INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL, updated_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS items (campaign_id TEXT NOT NULL, idx INTEGER NOT NULL, target TEXT NOT NULL, name TEXT NOT NULL DEFAULT '', state TEXT NOT NULL, attempts INTEGER NOT NULL DEFAULT 0, reason TEXT NOT NULL DEFAULT '', texts TEXT NOT NULL DEFAULT '', updated_at TEXT NOT NULL, sent_at TEXT, PRIMARY KEY (campaign_id, idx));
""")
if state == "read":
    row = c.execute("SELECT state, (SELECT COUNT(*) FROM items WHERE campaign_id = 'installer-test-seed'), (SELECT COUNT(*) FROM items WHERE campaign_id = 'installer-test-seed' AND state = 'sent') FROM campaigns WHERE id = 'installer-test-seed'").fetchone()
    print("%s %d %d" % row if row else "none 0 0")
else:
    now = "2026-12-23T10:00:00.000"
    c.execute("INSERT OR REPLACE INTO campaigns (id, kind, name, state, model, total, created_at, updated_at) VALUES ('installer-test-seed', 'contacts', 'Installer test', ?, '{}', 2, ?, ?)", (state, now, now))
    c.execute("INSERT OR REPLACE INTO items (campaign_id, idx, target, name, state, attempts, reason, texts, updated_at, sent_at) VALUES ('installer-test-seed', 0, '966500000001', 'A', 'sent', 1, 'Success', 'Hi', ?, ?)", (now, now))
    c.execute("INSERT OR REPLACE INTO items (campaign_id, idx, target, name, state, attempts, reason, texts, updated_at, sent_at) VALUES ('installer-test-seed', 1, '966500000002', 'B', 'pending', 0, '', '', ?, NULL)", (now,))
    c.commit()
c.close()
'@
$queuePy = Join-Path $WorkDir 'queue.py'
[IO.File]::WriteAllText($queuePy, $queueScript)
function Queue([string]$state) {
    New-Item -ItemType Directory -Force -Path $localRoot | Out-Null
    $out = & python $queuePy $queueDb $state
    return "$out".Trim()
}

function Test-RunEntry { return [bool](Get-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue) }

function Check-Shortcuts([string]$label) {
    $shell = New-Object -ComObject WScript.Shell
    foreach ($lnk in @($desktopLnk, $startLnk)) {
        $where = if ($lnk -eq $desktopLnk) { 'Desktop' } else { 'Start menu' }
        if (-not (Test-Path $lnk)) { Check "$label`: $where shortcut" $false "missing $lnk"; continue }
        $s = $shell.CreateShortcut($lnk)
        $iconPath = ($s.IconLocation -split ',')[0]
        $ok = ($s.TargetPath -ieq $exe) -and ($s.WorkingDirectory.TrimEnd('\') -ieq $installDir.TrimEnd('\')) -and $iconPath -and (Test-Path $iconPath)
        Check "$label`: $where shortcut" $ok "target $($s.TargetPath), icon $($s.IconLocation)"
    }
}

function Check-Removed([string]$label, $r) {
    Check "$label`: msiexec exit 0" ($r.Code -eq 0) "exit $($r.Code)"
    Check "$label`: finished under $uninstallLimit s" ($r.Seconds -lt $uninstallLimit) ("{0:N1} s" -f $r.Seconds)
    $left = Get-InstallProcs
    Check "$label`: no process left from the install folder" ($left.Count -eq 0) (($left | ForEach-Object { $_.Name }) -join ', ')
    Check "$label`: Run entry $runValue removed" (-not (Test-RunEntry))
    Check "$label`: desktop and Start menu shortcuts removed" (-not (Test-Path $desktopLnk) -and -not (Test-Path $startLnk))
    $files = if (Test-Path $installDir) { @(Get-ChildItem $installDir -Recurse -File).Count } else { 0 }
    Check "$label`: install folder empty" ($files -eq 0) "$files files left"
    $items = Show-Installed $label
    Check "$label`: no longer registered" ($items.Count -eq 0)
    Check "$label`: closed Yajes Plus before InstallValidate (no files-in-use wait)" ((LogHas $r.Log 'Doing action: YajesCloseApps') -and -not (LogHas $r.Log 'had been reported to have files in use'))
    $engineLeft = if (Test-Path $engineRoot) { @(Get-ChildItem $engineRoot -Recurse -File -ErrorAction SilentlyContinue) } else { @() }
    Check "$label`: Google Maps engine removed" (-not (Test-Path $engineRoot)) $(if (Test-Path $engineRoot) { "left: $engineRoot, $($engineLeft.Count) files: " + (($engineLeft | Select-Object -First 5 | ForEach-Object { $_.FullName.Substring($engineRoot.Length + 1) }) -join ', ') } else { '' })
}

Remove-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue
if (Test-Path $engineRoot) { Remove-Item $engineRoot -Recurse -Force }

# 1. Previous release first, so the upgrade path is real. Reproduce the old ScheduleChecker crash on it.
$previousMsi = $null
if ($PreviousMsiUrl) {
    $previousMsi = Join-Path $WorkDir 'previous.msi'
    Invoke-WebRequest -Uri $PreviousMsiUrl -OutFile $previousMsi -UseBasicParsing
    $r = Invoke-Msi '/i' $previousMsi 'previous-install'
    Check 'Previous release installs' ($r.Code -eq 0) "exit $($r.Code), $(Split-Path $PreviousMsiUrl -Leaf)"
    $previousEngine = Test-Path (Join-Path $installDir 'gosom\google-maps-scraper.exe')
    $previousFiles = Get-ChildItem $installDir -Recurse -File
    Write-Host ("Previous release installed: {0} files, {1:N1} MiB, bundled Google Maps engine: {2}" -f $previousFiles.Count, (($previousFiles | Measure-Object Length -Sum).Sum / 1MB), $previousEngine)
    [void](Show-Installed 'previous release')
    $oldChecker = Join-Path $installDir 'ScheduleChecker.exe'
    if (Test-Path $oldChecker) {
        $p = Start-Process $oldChecker -WorkingDirectory "$env:SystemRoot\System32" -PassThru
        if ($p.WaitForExit(20000)) { Write-Host "Previous ScheduleChecker exited by itself (code $($p.ExitCode))." }
        else { Write-Host 'Reproduced on the previous release: ScheduleChecker is stuck (the unhandled db.db exception dialog). Stopping it.'; Stop-Process -Id $p.Id -Force }
    }
    Remove-ItemProperty -Path $runKey -Name $runValue -ErrorAction SilentlyContinue
    # User data as the previous release keeps it, and a campaign that was not finished (so the first start must wait).
    Seed-LegacyData
    [void](Queue 'active')
    $seedHashes = @{}
    foreach ($rel in @($seedFiles) + @($seedCache)) { $seedHashes[$rel] = File-Hash (Join-Path $legacyData $rel) }
    $seedRulesHash = File-Hash $legacyRules
    if (Test-Path $newData) { Fail "$newData exists before the upgrade." }
}

# 2. Install the new version in basic UI (interactive, like double-clicking) while the previous version is running:
#    the old app must be closed, the upgrade must finish, and the new Yajes Plus must open by itself.
Write-Host ("MSI: {0:N1} MiB, {1} files, {2} components" -f ((Get-Item $Msi).Length / 1MB), (Msi-Count $Msi 'File'), (Msi-Count $Msi 'Component'))
$label = if ($previousMsi) { 'Upgrade with old app open' } else { 'Install' }
$running = $null
if ($previousMsi -and (Test-Path $exe)) { $running = Start-Process $exe -PassThru; Start-Sleep -Seconds 8; Write-Host "Previous Yajes Plus running during upgrade: $(-not $running.HasExited)" }
$since = Get-Date
$r = Invoke-Msi '/i' $Msi 'install' '/qb'
Check "$label`: msiexec exit 0" ($r.Code -eq 0) ("exit {0}, {1:N1} s" -f $r.Code, $r.Seconds)
$items = Show-Installed 'install'
Check "$label`: exactly one Yajes Plus $Version registered" ($items.Count -eq 1 -and $items[0].Version -eq $Version) (($items | ForEach-Object { $_.Version }) -join ', ')
if ($running) {
    Check "$label`: old app closed by setup" ($running.HasExited)
    if (-not $running.HasExited) { Stop-Process -Id $running.Id -Force }
    Check "$label`: no files-in-use wait" (-not (LogHas $r.Log 'had been reported to have files in use'))
}
$app = Wait-AppStarted $since 30
Check "$label`: Yajes Plus opened by itself after setup" ([bool]$app) $(if ($app) { "pid $($app.Id), $([math]::Round(($app.StartTime - $since).TotalSeconds, 1)) s after msiexec started" } else { 'not started within 30 s' })
if ($app) {
    $st = Wait-StartupStatus $since 90
    Check "$label`: auto-started app reached its first screen" ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) after $($st.Seconds) s of waiting"
    Start-Sleep -Seconds 2
    Save-Screen 'after-upgrade.png'
}
if ($previousMsi) {
    $log = if (Test-Path $migrationLog) { Get-Content $migrationLog -Raw -Encoding UTF8 } else { '' }
    Check 'Upgrade: data copy waits while a campaign is unfinished (old folder still used)' ((-not (Test-Path $newMarker)) -and ((Get-DataRoot) -ieq $legacyData) -and $log.Contains('campaign is not finished')) ("data folder $(Get-DataRoot); log: " + (($log -split "`r?`n" | Where-Object { $_ } | Select-Object -Last 1) -join ''))

    # 2b. The campaign is discarded; the next start copies %ProgramData%\YajesPlus to %LOCALAPPDATA%\YajesPlus\Data.
    Stop-InstallProcs
    [void](Queue 'discarded')
    $crashLog0 = Join-Path $localRoot 'yajesplus_crash.log'
    if (Test-Path $crashLog0) { Remove-Item $crashLog0 -Force }
    $since = Get-Date
    $app = Start-Process $exe -WorkingDirectory "$env:SystemRoot\System32" -PassThru
    $st = Wait-StartupStatus $since 120
    Check 'Upgrade: Yajes Plus starts after copying the data' ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) in $($st.Seconds) s"
    Check 'Upgrade: data copied to %LOCALAPPDATA%\YajesPlus\Data (marker: migrated from %ProgramData%\YajesPlus)' ((Read-Marker 'state') -eq 'migrated' -and (Read-Marker 'source') -ieq $legacyData) ("state $(Read-Marker 'state'), source $(Read-Marker 'source'), files $(Read-Marker 'files')")
    Check 'Upgrade: the app and the vendor code now use the new folder (datafolder.txt)' ((Get-DataRoot) -ieq $newData) (Get-DataRoot)
    $different = @($seedFiles | Where-Object { (File-Hash (Join-Path $newData $_)) -ne $seedHashes[$_] })
    Check 'Upgrade: WhatsApp session files and settings copied byte for byte' ($different.Count -eq 0) (($different) -join ', ')
    # Browser cache folders DataMigration skips on purpose (Chromium rebuilds them). Since 1.0.30 the free trial opens the
    # workspace on the runner before the copy, so WebView2 profiles in the old folder also hold Code Cache / Crashpad.
    $oldFiles = @(Get-ChildItem $legacyData -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(Cache|Code Cache|GPUCache|GrShaderCache|ShaderCache|Dawn[^\\]*Cache|GraphiteDawnCache|Crashpad)\\' })
    $notCopied = @($oldFiles | Where-Object { -not (Test-Path -LiteralPath (Join-Path $newData $_.FullName.Substring($legacyData.Length + 1))) })
    Check 'Upgrade: every file of the old folder is in the new one (except browser caches)' ($notCopied.Count -eq 0) ("{0} files, missing: {1}" -f $oldFiles.Count, (($notCopied | Select-Object -First 5 | ForEach-Object { $_.FullName }) -join ', '))
    Check 'Upgrade: browser cache not copied' (-not (Test-Path -LiteralPath (Join-Path $newData $seedCache)))
    Check 'Upgrade: auto-reply rules copied into Data' ((File-Hash (Join-Path $newData 'WaAutoreplyRules.json')) -eq $seedRulesHash)
    $changed = @(@($seedFiles) + @($seedCache) | Where-Object { (File-Hash (Join-Path $legacyData $_)) -ne $seedHashes[$_] })
    Check 'Upgrade: old %ProgramData%\YajesPlus kept unchanged as a backup' ($changed.Count -eq 0 -and (File-Hash $legacyRules) -eq $seedRulesHash) (($changed) -join ', ')
    $queueRow = Queue 'read'
    Check 'Upgrade: the sending queue is the same file with the same campaign (no second queue)' ($queueRow -eq 'discarded 2 1' -and -not (Test-Path (Join-Path $newData 'send-queue.db'))) "queue: $queueRow"
    Check 'Upgrade: no unfinished copy left' (-not (Get-ChildItem $localRoot -Directory -Filter 'Data.migrating-*' -ErrorAction SilentlyContinue))
    Check 'Upgrade: SysFiles\db.db in the new folder' (Test-Path (Join-Path $newData 'SysFiles\db.db'))
    $crashed = Test-Path $crashLog0
    if ($crashed) { Write-Host (Get-Content $crashLog0 -Raw) }
    Check 'Upgrade: no crash log after the copy' (-not $crashed)
    if (Test-Path $migrationLog) { Write-Host "data-migration.log:"; Get-Content $migrationLog -Encoding UTF8 | ForEach-Object { Write-Host "    $_" }; Copy-Item $migrationLog (Join-Path $WorkDir 'data-migration.log') -Force }
    Stop-InstallProcs
}
$installedFiles = Get-ChildItem $installDir -Recurse -File
$installedBytes = ($installedFiles | Measure-Object Length -Sum).Sum
Write-Host ("Installed: {0} files, {1:N1} MiB" -f $installedFiles.Count, ($installedBytes / 1MB))
Check "Installed size under $sizeLimitMB MB" ($installedBytes -lt $sizeLimitMB * 1000000) ("{0:N1} MB ({1:N1} MiB), {2} files; MSI {3:N1} MiB" -f ($installedBytes / 1000000), ($installedBytes / 1MB), $installedFiles.Count, ((Get-Item $Msi).Length / 1MB))
$shipped = @($installedFiles | Where-Object { @('google-maps-scraper.exe', 'node.exe', 'chrome-headless-shell.exe', 'chromedriver.exe') -contains $_.Name.ToLowerInvariant() -or $_.FullName -like '*\gosom\*' })
Check 'Google Maps engine and chromedriver are not in the installer' ($shipped.Count -eq 0) (($shipped | ForEach-Object { $_.FullName.Substring($installDir.Length + 1) }) -join ', ')
if ($previousMsi -and $previousEngine) {
    Check 'Upgrade from the previous release kept its Google Maps engine' ((Test-Path (Join-Path $engineDir 'google-maps-scraper.exe')) -and -not (Test-Path (Join-Path $installDir 'gosom'))) $engineDir
    $e = Invoke-EngineInstall 'engine-adopt' "http://127.0.0.1:9/unreachable/$($engine.asset)" 180
    Check 'Upgrade: the kept engine is verified and used without downloading' ($e.Exit -eq 0 -and $e.ok -and $e.source -eq 'adopted') ("exit {0}, source {1}, {2} s {3}" -f $e.Exit, $e.source, $e.Seconds, $e.error)
    Check 'Upgrade: unused files of the kept engine removed' (-not (Get-ChildItem (Join-Path $engineDir 'ms-playwright') -Directory -Filter 'ffmpeg-*' -ErrorAction SilentlyContinue)) ''
    if (-not $e.ok) { Save-MapsLog 'maps-engine-adopt.log' }
}
if (Test-Path (Join-Path $installDir 'x86\sqlite3.dll')) { Fail 'x86\sqlite3.dll should no longer be installed.' }
$script:arp = $null
Show-Arp
if (-not $script:arp) { Fail 'No Programs and Features entry found.' }
else {
    $icon = Get-ChildItem 'HKCU:\Software\Microsoft\Installer\Products' -ErrorAction SilentlyContinue | ForEach-Object { Get-ItemProperty $_.PSPath } | Where-Object { $_.ProductName -eq 'Yajes Plus' } | Select-Object -First 1 -ExpandProperty ProductIcon
    Check 'Programs and Features: publisher, link, icon' ($script:arp.Publisher -eq 'Yajes' -and $script:arp.URLInfoAbout -eq 'https://yaajes.com' -and $icon -and (Test-Path $icon)) "publisher $($script:arp.Publisher), icon $icon"
    Check 'Programs and Features: help, update and support links, description' ($script:arp.HelpLink -eq 'https://plus.yaajes.com/' -and $script:arp.URLUpdateInfo -eq 'https://github.com/samie3/YajesPlus-/releases' -and $script:arp.Contact -eq 'help@yaajes.com' -and $script:arp.Comments) "help $($script:arp.HelpLink), updates $($script:arp.URLUpdateInfo)"
}
$missing = @('YajesPlus.exe', 'WaSender.exe', 'db.db', 'chatTemplate.csv', 'wapi.js', 'wa\wppconnect-wa.js', 'wa\wa-bridge.js', 'wa\wa-probe.js', 'ScheduleChecker.exe', 'x86\SQLite.Interop.dll', 'WebUI\index.html', 'WebUI\logo.png') | Where-Object { -not (Test-Path (Join-Path $installDir $_)) }
Check 'Installed folder has the expected files' ($missing.Count -eq 0) (($missing) -join ', ')
Check-Shortcuts 'After install'

# 3. Same MSI again: must stop with the same-version message and change nothing (the open app keeps running).
# Step 2b (upgrade) stops the app it started, so open Yajes Plus again for this check.
if ($app -and $app.HasExited) {
    $since = Get-Date
    $app = Start-Process $exe -WorkingDirectory "$env:SystemRoot\System32" -PassThru
    [void](Wait-StartupStatus $since 90)
}
$r = Invoke-Msi '/i' $Msi 'same-exact'
Check 'Same MSI again is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'is already installed on this PC')) "exit $($r.Code)"
if ($app) { Check 'Same MSI again leaves the open app alone' (-not $app.HasExited) }

# 4. Same version, different build (new ProductCode and PackageCode): must also be blocked.
$copy = Join-Path $WorkDir "YajesPlus-$Version-rebuild.msi"
Copy-Item $Msi $copy -Force
$patched = $false
try {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $installer, @([string]$copy, [int]1))
    $newCode = '{' + ([guid]::NewGuid().ToString().ToUpperInvariant()) + '}'
    $view = $db.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $db, @([string]"UPDATE ``Property`` SET ``Value``='$newCode' WHERE ``Property``='ProductCode'"))
    [void]$view.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $view, $null)
    [void]$view.GetType().InvokeMember('Close', 'InvokeMethod', $null, $view, $null)
    [void]$db.GetType().InvokeMember('Commit', 'InvokeMethod', $null, $db, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($view); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($db)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    $summary = $installer.GetType().InvokeMember('SummaryInformation', 'GetProperty', $null, $installer, @([string]$copy, [int]4))
    [void]$summary.GetType().InvokeMember('Property', 'SetProperty', $null, $summary, @([int]9, [string]('{' + ([guid]::NewGuid().ToString().ToUpperInvariant()) + '}')))
    [void]$summary.GetType().InvokeMember('Persist', 'InvokeMethod', $null, $summary, $null)
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($summary)
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    $patched = $true
} catch { Fail "Could not make a same-version rebuild copy: $($_.Exception.Message)" }
if ($patched) {
    $r = Invoke-Msi '/i' $copy 'same-rebuild'
    Check 'Same version, different build is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'is already installed on this PC')) "exit $($r.Code)"
}
$items = Show-Installed 'same-version attempts'
Check 'Same-version attempts change nothing' ($items.Count -eq 1 -and $items[0].Version -eq $Version)

# 5. Downgrade to the previous release: must be blocked.
if ($previousMsi) {
    $r = Invoke-Msi '/i' $previousMsi 'downgrade'
    Check 'Downgrade to the previous release is blocked' ($r.Code -ne 0 -and (LogHas $r.Log 'A newer version of Yajes Plus')) "exit $($r.Code)"
    $items = Show-Installed 'downgrade attempt'
    Check 'Downgrade attempt changes nothing' ($items.Count -eq 1 -and $items[0].Version -eq $Version)
}

# 6. First start from a different working directory (like Windows autostart) on a fresh data folder:
#    db.db is created, nothing crashes, and the app reaches its first real screen (activation here: no license on CI).
Stop-InstallProcs
$crashLog = Join-Path $env:LOCALAPPDATA 'YajesPlus\yajesplus_crash.log'
if (Test-Path $crashLog) { Remove-Item $crashLog -Force }
$sysDb = Join-Path (Get-DataRoot) 'SysFiles\db.db'
if (Test-Path $sysDb) { Remove-Item $sysDb -Force }
# A profile without the HKCU Run key (new accounts, some images): the app must create it, or ScheduleChecker cannot add
# itself to startup. The key is only removed here when it holds nothing.
$runKeyRemoved = $false
$runKeyItem = Get-Item -Path $runKey -ErrorAction SilentlyContinue
if ($runKeyItem -and $runKeyItem.ValueCount -eq 0 -and $runKeyItem.SubKeyCount -eq 0) { Remove-Item -Path $runKey -Force; $runKeyRemoved = $true }
$since = Get-Date
$app = Start-Process $exe -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$st = Wait-StartupStatus $since 90
Start-Sleep -Seconds 2
Save-Screen 'app-started.png'
Check 'First start from System32 reaches the activation screen' ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) in $($st.Seconds) s"
Write-Host "startup-status.txt:`n$($st.Text)"
Check 'First start: app still running' (-not $app.HasExited)
# Schedules are checked inside the app; the old ScheduleChecker.exe (an old-style window) must never be started.
$legacyChecker = @(Get-Process ScheduleChecker -ErrorAction SilentlyContinue)
Check 'First start: the old ScheduleChecker window is not started' ($legacyChecker.Count -eq 0) "ScheduleChecker processes: $($legacyChecker.Count)"
if ($runKeyRemoved) { Check 'First start: creates the HKCU Run key when Windows has none' (Test-Path $runKey) }
if (-not (Test-Path $runKey)) { New-Item -Path $runKey -Force | Out-Null }
$sysDb = Join-Path (Get-DataRoot) 'SysFiles\db.db'
Check 'First start: SysFiles\db.db created' (Test-Path $sysDb) $sysDb
$crashed = Test-Path $crashLog
if ($crashed) { Write-Host (Get-Content $crashLog -Raw) }
Check 'First start: no crash log' (-not $crashed)
$errors = Join-Path (Get-DataRoot) 'ErrorLogger'
if (Test-Path $errors) { Get-ChildItem $errors -Recurse -File | ForEach-Object { Write-Host "--- $($_.Name)"; Get-Content $_.FullName -TotalCount 20 } }
Stop-InstallProcs

# 7. The loading screen can never stay forever: with a simulated hang and a 10 s limit, the bilingual
#    "taking too long" message with Try again must appear and the cause must be logged.
$env:YAJES_SIMULATE_STARTUP_HANG = '1'; $env:YAJES_STARTUP_TIMEOUT = '10'
$since = Get-Date
$hang = Start-Process $exe -PassThru
Remove-Item Env:\YAJES_SIMULATE_STARTUP_HANG, Env:\YAJES_STARTUP_TIMEOUT
$st = Wait-StartupStatus $since 60
Start-Sleep -Seconds 2
Save-Screen 'startup-timeout.png'
Check 'Stuck loading screen turns into a Try again message' ($st.State -eq 'startup-timeout' -and -not $hang.HasExited) "$($st.State) after $($st.Seconds) s (limit 10 s)"
Stop-InstallProcs

# 8. ScheduleChecker from System32 (how Windows starts it at sign-in): no db.db dialog; it registers its Run entry.
$checker = Start-Process (Join-Path $installDir 'ScheduleChecker.exe') -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$exited = $checker.WaitForExit(30000)
if (-not $exited) { Stop-Process -Id $checker.Id -Force }
Check 'ScheduleChecker from System32 finishes without an error dialog' $exited $(if ($exited) { "exit $($checker.ExitCode)" } else { 'still open after 30 s' })
$hasRun = Test-RunEntry
Check 'ScheduleChecker adds itself to Windows startup (HKCU Run)' $hasRun "$runValue present: $hasRun"
if (-not $hasRun) { Set-ItemProperty -Path $runKey -Name $runValue -Value (Join-Path $installDir 'ScheduleChecker.exe') }
Check 'ScheduleChecker (vendor code) uses the per-user data folder' (((Get-DataRoot) -ieq $newData) -and (Test-Path (Join-Path $newData 'SCParams.txt'))) ("data folder " + (Get-DataRoot))

# 9. WaSender.exe (started by ScheduleChecker for a due schedule) must open YajesPlus.exe from the install folder.
$since = Get-Date
$shim = Start-Process (Join-Path $installDir 'WaSender.exe') -ArgumentList 'installer-test-schedule' -WorkingDirectory "$env:SystemRoot\System32" -PassThru
$shimExited = $shim.WaitForExit(10000)
$app = Wait-AppStarted $since 20
Check 'WaSender.exe launcher opens Yajes Plus' ($shimExited -and $shim.ExitCode -eq 0 -and [bool]$app) $(if ($app) { "launcher exit $($shim.ExitCode), YajesPlus pid $($app.Id)" } else { "launcher exited=$shimExited, YajesPlus not started" })
Stop-InstallProcs

# 10. Uninstall in basic UI (like Settings > Apps) with the app open, ScheduleChecker's Run entry present and an
#     orphaned Maps-engine node.exe running from the install folder: everything is closed, removed, fast.
$since = Get-Date
$app = Start-Process $exe -PassThru
[void](Wait-StartupStatus $since 60)
$node = Join-Path $engineDir 'ms-playwright-go\node.exe'
if (Test-Path $node) { [void](Start-Process $node -ArgumentList '-e "setInterval(function(){},1000)"' -WindowStyle Hidden -PassThru) }
Start-Sleep -Seconds 2
Write-Host ("Running from the install folder before uninstall: {0}" -f (((Get-InstallProcs) | ForEach-Object { "$($_.Name) $($_.ProcessId)" }) -join ', '))
$leftCopy = Join-Path $localRoot 'Data.migrating-installertest'
New-Item -ItemType Directory -Force -Path $leftCopy | Out-Null; Set-Content (Join-Path $leftCopy 'half.txt') 'half'
$hadLegacy = Test-Path $legacyData
$r = Invoke-Msi '/x' $Msi 'uninstall-open' '/qb' 120
Check-Removed 'Uninstall with app open' $r
Check 'Uninstall keeps the user data (Data, send queue)' ((Test-Path $newMarker) -and (Test-Path (Join-Path $newData 'SysFiles\db.db')) -and (Test-Path $queueDb))
if ($hadLegacy) { Check 'Uninstall keeps the old %ProgramData%\YajesPlus backup' (Test-Path $legacyData) }
Check 'Uninstall removes an unfinished data copy (Data.migrating-*)' (-not (Test-Path $leftCopy))
Check 'Uninstall with app open: app closed' ($app.HasExited)
Check 'Uninstall with app open: goodbye page action ran' (LogHas $r.Log 'Doing action: YajesGoodbye')
# The goodbye page opened a browser; close it so the next screenshots show Yajes Plus (CI only).
Start-Sleep -Seconds 3
Get-Process msedge -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Stop-InstallProcs

# 11. Fresh install (nothing installed, no data from before), basic UI: Yajes Plus opens by itself and reaches its first
#     screen; its data folder is created per user and nothing is written to %ProgramData%.
$stamp = Get-Date -Format 'HHmmss'
foreach ($old in @($newData, $legacyData, (Join-Path $env:ProgramData 'WaSender_original'), $legacyRules, $bootstrap)) {
    if (-not (Test-Path $old)) { continue }
    try { Rename-Item -LiteralPath $old -NewName ((Split-Path $old -Leaf) + '.installer-test-' + $stamp) -ErrorAction Stop }
    catch { Fail "Could not set $old aside for the fresh install: $($_.Exception.Message)" }
}
$since = Get-Date
$r = Invoke-Msi '/i' $Msi 'fresh-install' '/qb'
Check 'Fresh install: msiexec exit 0' ($r.Code -eq 0) ("exit {0}, {1:N1} s" -f $r.Code, $r.Seconds)
$app = Wait-AppStarted $since 30
Check 'Fresh install: Yajes Plus opened by itself after setup' ([bool]$app) $(if ($app) { "pid $($app.Id), $([math]::Round(($app.StartTime - $since).TotalSeconds, 1)) s after msiexec started" } else { 'not started within 30 s' })
$st = Wait-StartupStatus $since 90
Start-Sleep -Seconds 2
Save-Screen 'fresh-install.png'
Check 'Fresh install: first screen reached' ($st.State -eq 'activation-ready' -or $st.State -eq 'workspace-ready') "$($st.State) after $($st.Seconds) s of waiting"
Check 'Fresh install: data folder is per user (%LOCALAPPDATA%\YajesPlus\Data, new)' ((Read-Marker 'state') -eq 'fresh' -and (Get-DataRoot) -ieq $newData -and (Test-Path (Join-Path $newData 'SysFiles\db.db'))) ("state $(Read-Marker 'state'), data folder $(Get-DataRoot)")
$programDataLeft = @($legacyData, (Join-Path $env:ProgramData 'WaSender_original'), $legacyRules) | Where-Object { Test-Path $_ }
Check 'Fresh install: nothing written to %ProgramData%' ($programDataLeft.Count -eq 0) (($programDataLeft) -join ', ')
Check-Shortcuts 'Fresh install'

# 11b. Google Maps on a fresh install: nothing is there until first use; then the one-time download is checked against
#      the SHA-256 compiled into the app (a damaged file is rejected), continues an interrupted download, unpacks, and
#      runs a real search.
Check 'Fresh install: no Google Maps engine before first use' (-not (Test-Path $engineDir))
Start-EngineServer
$fake = Join-Path $serverRoot 'damaged.zip'
$stream = [IO.File]::Create($fake); $stream.SetLength([int64]$engine.size); $stream.Close()
$e = Invoke-EngineInstall 'engine-damaged' "http://127.0.0.1:$serverPort/damaged.zip"
Check 'Engine download: a damaged file is rejected and nothing is installed' ($e.Exit -ne 0 -and -not $e.ok -and -not (Test-Path $engineDir) -and -not (Test-Path (Join-Path $engineRoot "$($engine.asset).part"))) ("exit {0}: {1}" -f $e.Exit, $e.error)
Remove-Item $fake -Force
Copy-Item $EngineZip $serverRoot -Force
$part = Join-Path $engineRoot "$($engine.asset).part"
$half = [int64]([math]::Floor($engine.size * 0.4))
New-Item -ItemType Directory -Force -Path $engineRoot | Out-Null
$in = [IO.File]::OpenRead($EngineZip); $out = [IO.File]::Create($part)
$buffer = New-Object byte[] (1MB); $left = $half
while ($left -gt 0) { $n = $in.Read($buffer, 0, [int][math]::Min($buffer.Length, $left)); $out.Write($buffer, 0, $n); $left -= $n }
$in.Close(); $out.Close()
$e = Invoke-EngineInstall 'engine-download' "http://127.0.0.1:$serverPort/$($engine.asset)"
$resumed = (Get-Content $serverLog -ErrorAction SilentlyContinue) -match ("range=bytes=$half-")
Check 'Engine download: verified, unpacked and ready' ($e.Exit -eq 0 -and $e.ok -and $e.source -eq 'downloaded' -and (Test-Path (Join-Path $engineDir 'engine.ok'))) ("exit {0}, {1} s {2}" -f $e.Exit, $e.Seconds, $e.error)
Check 'Engine download: an interrupted download continues where it stopped' ([bool]$resumed) "resumed at byte $half"
$engineBytes = (Get-ChildItem $engineDir -Recurse -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
Write-Host ("Google Maps engine on disk: {0:N1} MiB (expected {1:N1} MiB + marker)" -f ($engineBytes / 1MB), ($engine.installedSize / 1MB))
Check 'Engine download: no partial file left' (-not (Test-Path $part))
$e = Invoke-EngineInstall 'engine-ready' "http://127.0.0.1:9/unreachable/$($engine.asset)" 60
Check 'Engine download: second use needs no download' ($e.Exit -eq 0 -and $e.ok -and $e.source -eq 'ready') ("source {0}, {1} s" -f $e.source, $e.Seconds)
if (-not $e.ok) { Save-MapsLog 'maps-engine-download.log' }
Stop-EngineServer
$rows = if ($e.ok) { Invoke-EngineSearch $e } else { 0 }
Check 'Engine download: a real Google Maps search finds places' ($rows -ge 1) "$rows places for 'coffee in Riyadh'"

# 12. Uninstall in basic UI with the app closed (the downloaded engine must go too).
Stop-InstallProcs
Check 'Before uninstall: the downloaded engine is present' (Test-Path (Join-Path $engineDir 'google-maps-scraper.exe'))
Set-ItemProperty -Path $runKey -Name $runValue -Value (Join-Path $installDir 'ScheduleChecker.exe')
$r = Invoke-Msi '/x' $Msi 'uninstall-closed' '/qb' 120
Check-Removed 'Uninstall with app closed' $r
Stop-InstallProcs

# 13. Older releases upgrade cleanly to this one (silent install of the old one, then this MSI over it, then uninstall).
$n = 0
foreach ($url in @($ExtraPreviousMsiUrls -split ';' | Where-Object { $_ })) {
    $n++
    $name = Split-Path $url -Leaf
    $old = Join-Path $WorkDir "extra-previous-$n.msi"
    try { Invoke-WebRequest -Uri $url -OutFile $old -UseBasicParsing } catch { Fail "Could not download $url"; continue }
    $r = Invoke-Msi '/i' $old "extra-$n-old"
    Check "Upgrade from $name`: old release installs" ($r.Code -eq 0) "exit $($r.Code)"
    $r = Invoke-Msi '/i' $Msi "extra-$n-upgrade" '/qn' 180 @('YAJES_NO_LAUNCH=1')
    $items = Show-Installed "upgrade from $name"
    Check "Upgrade from $name`: upgrades to $Version (one version registered)" ($r.Code -eq 0 -and $items.Count -eq 1 -and $items[0].Version -eq $Version) ("exit {0}; registered: {1}" -f $r.Code, (($items | ForEach-Object { $_.Version }) -join ', '))
    Stop-InstallProcs
    $r = Invoke-Msi '/x' $Msi "extra-$n-uninstall" '/qn' 120
    $items = Show-Installed "uninstall after $name"
    Check "Upgrade from $name`: uninstalls cleanly afterwards" ($r.Code -eq 0 -and $items.Count -eq 0) "exit $($r.Code)"
    Stop-InstallProcs
}

Write-Host 'Timings:'; $script:timings | ForEach-Object { Write-Host ("  {0,-18} {1,6:N1} s  exit {2}  {3}" -f $_.Step, $_.Seconds, $_.Exit, $_.UI) }
$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine("# Installer tests, Yajes Plus $Version ($(Get-Date -Format 'yyyy-MM-dd HH:mm') runner time)`n")
[void]$md.AppendLine('| Step | Seconds | Exit | UI |'); [void]$md.AppendLine('|---|---|---|---|')
$script:timings | ForEach-Object { [void]$md.AppendLine("| $($_.Step) | $($_.Seconds) | $($_.Exit) | $($_.UI) |") }
[void]$md.AppendLine("`n| Test | Result | Detail |"); [void]$md.AppendLine('|---|---|---|')
$script:results | ForEach-Object { [void]$md.AppendLine("| $($_.Test) | $($_.Result) | $($_.Detail -replace '\|', '/') |") }
[IO.File]::WriteAllText((Join-Path $WorkDir 'results.md'), $md.ToString())
Write-Host $md.ToString()
if ($env:GITHUB_STEP_SUMMARY) { Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $md.ToString() -Encoding UTF8 }
if ($failures.Count) { throw ("Installer tests failed:`n" + ($failures -join "`n")) }
Write-Host 'All installer tests passed.'
