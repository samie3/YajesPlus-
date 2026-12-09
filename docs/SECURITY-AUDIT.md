# Security and Dependency Audit: Yajes Plus

- Scope: `HelloWhats\*.cs`, `HelloWhats.*\*.cs`, `Security\*.cs`, `HelloWhats.csproj`, `app.config`, `lib\*.dll`, `languages\*.json`
- Method: read-only static review of source. No source files were edited. No network requests were made and no bypass was attempted. Nothing was built or run.
- Limits: `lib\*.dll` files were inspected by file version and by string extraction only (no decompiler). Logic inside `ProjectCommon.dll`, `KeySecurity.dll`, `SystemTask.Tacked.dll` (`MethodoInfo`), `WPPHelper.dll`, `WAPIHelper`, `Config`, and `SqLiteBaseRepository` could not be verified. Items that depend on them are marked **UNVERIFIED**.
- Audit date: 2026-12-03

---

## 1. Summary (top risks, highest severity first)

| # | Sev | Risk | Where |
|---|-----|------|-------|
| 1 | **Critical** | Code and files are downloaded over plain **HTTP** from `shivjagar.in` and written into the app folder with no hash or signature check. Browser-driver executables are also fetched over HTTP and then run. Any network attacker on the path can deliver arbitrary code. | `WaSenderForm.cs:1159-1177`, `GeneralSettings.cs:338`, `GeneralSettings.cs:409`, `GeneralSettings.cs:521` |
| 2 | **High** | Hardcoded master value `"masterkey"` accepted as a valid activation code. The `Activate` form is not instantiated in current source, but the code is compiled into the binary. | `Activate.cs:106` |
| 3 | **High** | The startup license gate does not enforce anything. The splash marks the app as licensed before any check, and the license helper always returns a result containing the success key. Closing or failing the activation dialog still starts the app. | `FrmSplash.cs:22`, `FrmSplash.cs:26-45`, `LicenseControl.cs:155-158`, `ActivateOnline.cs:143-147`, `Program.cs:26` |
| 4 | **High** | License server calls go over **plain HTTP**. They carry a hardcoded API key and the license key or token in cleartext, and the response is trusted without signature checking. | `LicenseControl.cs:20-21`, `LicenseConstants.cs:13`, `LicenseConstants.cs:52`, `ComputerDataControl.cs:85` |
| 5 | **High** | Infrastructure is owned by third parties. Update, driver, license, and blocklist endpoints point at `shivjagar.in`, `dablioweb.com`, and a personal GitHub account (`bracketsApps007/NewRepo`). These are the original vendor's hosts, not controlled by the Yajes Plus rebrand. | Section 3 table |
| 6 | **Medium** | The license server URL can be overridden by a base64 file (`System.Log.dll`) in the app folder. Anyone who can write there can redirect license checks to a server they control. | `LicenseConstants.cs:43-50` |
| 7 | **Medium** | Zip-slip check uses a prefix match with no trailing separator, so a sibling folder such as `...\WAPI2\` passes. Extracted files are overwritten unconditionally. | `WaSenderForm.cs:1166-1177`, `GeneralSettings.cs:344-354` |
| 8 | **Medium** | Update code reads every extracted file as text and writes it back with an extra newline. This corrupts binary files (`.dll`, `.exe`, `.png`) in the manual update path. | `GeneralSettings.cs:355-358` |
| 9 | **Medium** | Update failures are swallowed, and the local update version is recorded as applied even when extraction failed. | `WaSenderForm.cs:1183-1188` |
| 10 | **Medium** | Proxy credentials and the license token are stored in plain text. | `AccountSettings.cs:121-125,155,163`; `LicenseControl.cs:88-90` |
| 11 | **Low-Med** | Local file `chatTemplate.csv` is run as JavaScript inside the logged-in WhatsApp Web session. | `ProjectCommon.cs:31-35,68` |
| 12 | **Low** | TLS 1.0 and 1.1 are enabled process-wide. SSL 3 is set and then overwritten. | `LicenseControl.cs:41,68,112`; `HTTPScraper.cs:59,89-90,125` |
| 13 | **Low** | Search term concatenated into JavaScript. A quote in the term breaks the script. | `Browser.cs:274` |
| 14 | **Low** | License JSON body built by string concatenation (not escaped). | `LicenseControl.cs:42,69` |
| 15 | **Unverified** | Dependencies are old or of unknown provenance (see Section 5). SQL construction in `SqLiteBaseRepository` cannot be checked because it lives in `lib\ProjectCommon.dll`. | `lib\` |

No certificate-validation bypass was found. No BinaryFormatter, TypeNameHandling, or raw SQL string building was found in the source. No writes to Program Files were found in the source.

---

## 2. Endpoints

Classification: (a) license/activation, (b) auto-update or driver download, (c) scraping of third-party sites, (d) WhatsApp Web, (e) other.

### 2a. License and activation (a)

| Endpoint | Protocol | File:line | Notes |
|---|---|---|---|
| `{base}/api/verify_license` (POST) | **HTTP** if base is the default | `LicenseControl.cs:43` | Base from `LicenseConstants.cs:27-37`. Default `http://controle.dablioweb.com/` at `LicenseConstants.cs:52`. Base can be overridden by `System.Log.dll` (base64 URL). |
| `{base}/api/activate_license` (POST) | **HTTP** if base is the default | `LicenseControl.cs:70` | Sends license key and `client_name`. Response token written to disk at `LicenseControl.cs:88-90`. |
| `http://ip.dablioweb.com/` (GET) | **HTTP** | `ComputerDataControl.cs:85` | Called on every license request (`LicenseControl.cs:22`). Result used only for the `LB-IP` header. |
| `LB-URL: http://<hwid>.hwid` header | n/a (header) | `LicenseControl.cs:21` | Sends a machine fingerprint in every request. |
| `http://shivjagar.in/blocklist.json?v=` | **HTTP** | Inside `lib\KeySecurity.dll` (string). Called from legacy `Activate.cs:98`. | **UNVERIFIED** call path. The string exists in the DLL. |
| `https://api.envato.com/v3/market/author/sale?code=` | HTTPS | Inside `lib\KeySecurity.dll` (string). Called from legacy `Activate.cs:98`. | Envato purchase-code check. **UNVERIFIED**. |
| `CheckActivationServer(url)` HEAD | per arg | `LicenseControl.cs:108-126` | Defined but not called anywhere in source. |

### 2b. Auto-update and binary downloads (b)

| Endpoint | Protocol | File:line | Payload | Integrity check |
|---|---|---|---|---|
| `https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/internalupdateversion.txt` | HTTPS | `WaSenderForm.cs:1142-1144` | Version number | None (version only) |
| `http://shivjagar.in/update.zip` | **HTTP** | `WaSenderForm.cs:1159-1160` | ZIP extracted into app folder | **None** |
| `http://shivjagar.in/newupdate/update.zip` | **HTTP** | `GeneralSettings.cs:338` | ZIP extracted into app folder (manual button) | **None** |
| `https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/productv.txt` | HTTPS | `WaSenderForm.cs:1259-1261` | Version string (base64) for UI notice only | None |
| `http://shivjagar.in/edgedriver/{major}.exe` | **HTTP** | `GeneralSettings.cs:409` | `msedgedriver.exe` | **None** |
| `https://github.com/.../ms{major}.exe` | HTTPS | `GeneralSettings.cs:443` | Edge driver | **None** |
| `https://github.com/.../{major}.exe` | HTTPS | `GeneralSettings.cs:478-480` | `chromedriver.exe` | **None** |
| `https://github.com/.../{num}.exe` (num = user input, parsed as int) | HTTPS | `GeneralSettings.cs:486-494` | `chromedriver.exe` | **None** |
| `http://shivjagar.in/driver/{major}.exe` (fallback) | **HTTP** | `GeneralSettings.cs:520-521` | `chromedriver.exe` | **None** |

### 2c. Scraping of third-party sites (c)

| Host | Protocol | File:line |
|---|---|---|
| `groupsor.link`, `groupsor.in` | HTTPS | `GroupFinder.cs:216, 268` (RestSharp), `342` onward (WebClient) |
| `linkdegrupo.com.br`, `centraldelinkswhats.com.br`, `linkdegrupo.com` | HTTPS | `GroupFinder.cs:320, 383, 446` |
| `www.igrupos.com` | HTTPS | `GroupFinder.cs:515, 532, 541` |
| `www.google.com` search and Maps | HTTPS | `AutoGMapForm.cs:149`; `GMapExtractor.cs:298, 836`; `OldClassic.cs:268, 340`; `NewUI.cs:146-147, 156`; `Browser.cs:242, 378`; `SocialMediaExtractor.cs:317, 344` |
| `ntp.msn.com` (browser home) | HTTPS | `Browser.cs:43` |
| User-supplied URLs fetched with `http://` prefix | **HTTP** | `EmailMiner.cs:49`; `EmailExtractor.cs:77, 152` |
| User-supplied addresses (`MainLink`) | either | `WebScrapper.cs:225, 362` |
| Image URLs scraped from pages, downloaded to disk | either | `GMapExtractor.cs:575-587` |

### 2d. WhatsApp Web (d)

| Endpoint | Protocol | File:line |
|---|---|---|
| `https://web.whatsapp.com/` (WebView2 navigate) | HTTPS | `MainUC.cs:66` |
| `https://web.whatsapp.com/` (WebClient connectivity test, with proxy) | HTTPS | `AccountSettings.cs:117-128` |
| `https://web.whatsapp.com` (Selenium) | HTTPS | `Utils.cs:237` |
| `https://chat.whatsapp.com/invite/` (strings built and filtered; not fetched by these lines) | HTTPS | `GroupFinder.cs:237, 289`; `Browser.cs:404` |

### 2e. Other (e)

| Endpoint | Protocol | File:line | Notes |
|---|---|---|---|
| `https://developer.microsoft.com/.../webview2/consumer/` | HTTPS | `MainUC.cs:53, 93` | Help link inside MessageBox only |
| `https://i.imgur.com/...`, `https://i.ibb.co/...` | HTTPS | `InfoWindow.cs:59-60` | Images in HTML help |
| `https://t.me/`, `https://tiktok.com/`, `https://youtube.com/` | HTTPS | `SocialMediaExtractor.cs:389-391` | Strings only |

---

## 3. Unsafe patterns (file:line)

| Pattern | Location | Assessment |
|---|---|---|
| **Hardcoded API key** `DCE5D227FFC195E5CF57` | `LicenseConstants.cs:13`; sent in header at `LicenseControl.cs:20` | High. Shared secret in every binary. Sent over HTTP when the default base URL is used. |
| **Hardcoded master activation value** `"masterkey"` | `Activate.cs:106` | High. Accepted when the decoded activation code equals `masterkey` and `EndDate` is in the future. `Activate` has no instantiation in source (`Program.cs` uses `FrmSplash` → `ActivateOnline`), so it is dead code today, but it is compiled and easy to re-enable. Remove. |
| **Fail-open license gate** | `FrmSplash.cs:22` (`CompletadoSucc = true` before any check), `FrmSplash.cs:45` (set again unconditionally after dialog), `ActivateOnline.cs:143-147`, `Program.cs:26` | High (licensing). A success key is always present in the result (`LicenseControl.cs:155-158`), so the startup check returns early unless the 2-second wait times out. See Section 4. |
| **Periodic re-validation never runs** | `TimedLicenseValidator.cs:9-251`; `Instance` is never referenced | Dead code. Even if wired, it uses the same always-success `CheckLicenseFile`. |
| Per-form `CheckForActivation` only probes DLLs | e.g. `WebScrapper.cs:183-200`; `WaSenderForm.cs:1862-1864` (empty) | Gate is informational only. |
| **Zip-slip check present but weak** | `WaSenderForm.cs:1166-1170`; `GeneralSettings.cs:344-348` | `Path.GetFullPath(...)` checked with `StartsWith(fullName)` and no trailing `\`. `C:\X\WAPI2\evil.dll` passes for base `C:\X\WAPI`. Fix with `fullName + Path.DirectorySeparatorChar`. |
| Extracted files overwritten unconditionally | `WaSenderForm.cs:1177`; `GeneralSettings.cs:354` | `overwrite: true` with no hash verification. |
| **Binary corruption on extraction** | `GeneralSettings.cs:355-358` | Every extracted file is read with `File.ReadAllText` and written back with an added newline. Breaks `.dll`, `.exe`, and `.png`. Functional bug. |
| Update errors swallowed; version recorded anyway | `WaSenderForm.cs:1183-1188` | Failed extraction still writes the new internal version. |
| `Process.Start` with a fixed path | `TimedLicenseValidator.cs:187-188` (`Application.ExecutablePath`); `WaSenderForm.cs:718-721`; `WaSenderForm.cs:4237-4243` (`ScheduleChecker.exe`) | Low. No untrusted input in the path or arguments. |
| `Process.Start` on a generated temp `.html` file | `AllSchedules.cs:154-159`; `RunSingle.cs:1811-1817`; `RunGroup.cs:853-859` | Low. The path is a GUID under the temp folder. Contents are scraped or results HTML. |
| `Process.Start("explorer.exe", path)` | `AutoGMapForm.cs:86` | Low. Argument is not quoted; the path comes from the app's own export folder. |
| **Search term concatenated into JavaScript** | `Browser.cs:274` (`value='" + searchQuery + "'`) | Low. A `'` in the term breaks the script. Escape with `JsonSerializer` or `System.Web.HttpUtility.JavaScriptStringEncode`. |
| **Local file run as JavaScript** | `ProjectCommon.cs:31-35` (reads `chatTemplate.csv` from app folder), `ProjectCommon.cs:68` (`ExecuteAsyncScript(wppconnect + fmark)`) | Low-Med. Writing this file gives script execution in the logged-in WhatsApp Web session. Acceptable only if the folder is not user-writable. Fix by passing the content as a JSON string argument. |
| **License JSON built by concatenation** | `LicenseControl.cs:42` and `:69` (`licenseKey`, `clientName`) | Low. Values are not escaped. Use `JsonConvert.SerializeObject`. |
| License server override from file | `LicenseConstants.cs:43-50` (`System.Log.dll`, base64) | Medium. Anyone who can write to the app folder can redirect license checks. |
| License token stored in plain text | `LicenseControl.cs:88-90` (`%LocalAppData%\WASenderOriginalLic\WASenderOriginalLic.lic`, `LicenseConstants.cs:15-21`) | Medium. Token is portable between machines. Protect with DPAPI (`ProtectedData`). |
| Proxy password stored and reused | `AccountSettings.cs:121-125` (`WebProxy` with credentials), `:155` (read), `:163` (`setProxyDetails` into SQLite), `WaSenderBrowser.cs:105-179` | Medium. Storage format in `SqLiteBaseRepository` is **UNVERIFIED**. Assume plain text until shown otherwise. |
| **Global TLS policy weakened** | `LicenseControl.cs:41,68,112`; `HTTPScraper.cs:59,90,125`; `HTTPScraper.cs:89` sets `Ssl3` then overwrites it | Low. Enables TLS 1.0/1.1 process-wide. Use `Tls12` only. The `Ssl3` line is dead and should be removed. |
| Fingerprint fallback constant | `Security\FingerPrint.cs:20` (`C4E8-DA5B-...`) | Low. Machines whose WMI query fails all share the same fingerprint. |
| Fingerprint uses MD5 | `Security\FingerPrint.cs:27` (`MD5CryptoServiceProvider`) | Low. Fine for identification; not a security boundary. |
| HWID and public IP sent to vendor on every license check | `LicenseControl.cs:21-22`, `ComputerDataControl.cs:43-65,85` | Disclosure item. Document it for customers. |
| **SQL built by concatenation** | No raw SQL in `HelloWhats\*.cs`. Only LINQ found. `SqLiteBaseRepository` is in `lib\ProjectCommon.dll` | **UNVERIFIED**. Review the DLL source before shipping. |
| Deserialization | `JsonConvert.DeserializeObject<T>` throughout (e.g. `GeneralSettings.cs:156`, `WaAutoReplyForm.cs:513-524`, `Browser.cs:189`). No `TypeNameHandling`, no `BinaryFormatter`. | Acceptable. Data from WebView2 `postMessage` is deserialized into fixed models. |
| Writes to Program Files | None found in source. Writes go to temp, `%LocalAppData%`, and `Application.StartupPath` (`WaSenderForm.cs:712`, `Program.cs:11-13`) | Acceptable. `Config.WAPIFolderFolder()` and `Config.GetChromeDriverFolder()` are in an external DLL, so their location is **UNVERIFIED**. |
| Certificate validation | No `ServerCertificateValidationCallback`, `RemoteCertificateValidationCallback`, or `CertificatePolicy` found | Good. |
| Code signing | `HelloWhats.csproj` has no signing configuration. | Gap. Binaries and updates are unsigned. |

---

## 4. Update-flow risks

### 4.1 Flow

1. On every main-form load, `WaSenderForm.cs:1112` calls `checkForInternalUpdate()` (method at `WaSenderForm.cs:1134`).
2. It fetches a version number over HTTPS from GitHub (`WaSenderForm.cs:1142-1144`).
3. If the remote number is higher than the local `internalUpdateVersion`, it downloads `http://shivjagar.in/update.zip` (`WaSenderForm.cs:1159-1160`).
4. It extracts the ZIP into `Config.WAPIFolderFolder()` (`WaSenderForm.cs:1157, 1161-1179`), overwriting existing files.
5. Regardless of whether extraction succeeded, it writes the new version to the settings file (`WaSenderForm.cs:1186-1195`).
6. Separately, `ChromeDriverUpdate()` and `EdgeDriverUpdate()` download `.exe` drivers (`GeneralSettings.cs:390-539`), and Selenium runs them.

### 4.2 Risks

| Risk | Sev | Detail |
|---|---|---|
| Unauthenticated HTTP update channel | **Critical** | `update.zip` comes from `http://shivjagar.in`. An on-path attacker can replace it. The contents are written into the app folder and overwrite existing files. Injected files can alter the JavaScript the app runs inside WhatsApp Web sessions. Which file types the app loads from that folder is **UNVERIFIED**. |
| Driver executables over HTTP | **Critical** | `http://shivjagar.in/driver/{major}.exe` (`GeneralSettings.cs:521`) and `http://shivjagar.in/edgedriver/...` (`GeneralSettings.cs:409`) are downloaded and then executed by Selenium. No hash check. Direct code execution in the user's session. |
| No hash or signature on any payload | High | No SHA-256 or Authenticode check exists anywhere in source. The only SHA1 is for the HWID (`LicenseControl.cs:142-153`). |
| Version and payload not bound | High | The version number is fetched from GitHub, but the ZIP is fetched from a different host with no link to that version. |
| Third-party host ownership | High | Update, driver, and version endpoints live on `shivjagar.in` and a personal GitHub account (`bracketsApps007`). The vendor controls what all customers receive. |
| Zip-slip prefix bypass | Medium | See Section 3. Requires a malicious archive, which is easy to deliver over HTTP. |
| Partial or corrupted updates | Medium | Binary corruption (`GeneralSettings.cs:357-358`) and recorded-on-failure version (`WaSenderForm.cs:1183-1188`). |
| Update version gate is one-way | Low | `internalUpdateVersion` only increases. There is no rollback or pinning. |
| Driver versions chosen by major Chrome version only | Low | Mismatched minor versions can break automation. Not a security risk. |
| `Blink()` update notice | Low | `WaSenderForm.cs:1251-1281` only shows a red blinking label. It downloads nothing. Gated by `Strings.Blink_Version_Number_after_new_Version_available`. The loop never exits. |

### 4.3 Overall update risk: **Critical** until HTTP is removed and signing is added.

---

## 5. Dependencies

### 5a. `lib\*.dll` (file version from `FileVersionInfo`)

| DLL | Version | Concern |
|---|---|---|
| `ProjectCommon.dll` | 1.0.0.0 | **Unknown provenance.** Contains `SqLiteBaseRepository`. Source not available. |
| `Models.dll` | 1.0.0.0 | **Unknown provenance.** |
| `KeySecurity.dll` | 1.0.0.0 | **Unknown provenance.** Contains `shivjagar.in/blocklist.json` and Envato URLs (Section 2a). |
| `SystemTask.Tacked.dll` | 1.0.0.0 | **Unknown provenance.** Contains `MethodoInfo`, used for the license response (`LicenseControl.cs:96,157,162`). |
| `WPPHelper.dll` | 1.0.0.0 | **Unknown provenance.** Used for WhatsApp Web injection. |
| `WebDriver.dll` | 4.0.0.0 (product 4.40.0) | Selenium. Keep current; it drives chromedriver. |
| `Microsoft.Web.WebView2.WinForms.dll`, `...Core.dll` | 1.0.3650.58 | **UNVERIFIED** whether this is the current SDK release. Verify on NuGet. |
| `System.Data.SQLite.dll`, `SQLite.Interop.dll` | 1.0.119.0 | Verify against current release notes. |
| `x86\sqlite3.dll`, `x64\sqlite3.dll` | 3.13.0 | **Likely outdated.** SQLite 3.13 is from 2016. Older SQLite builds have known memory-safety issues. **UNVERIFIED** against the exact CVEs. Upgrade. |
| `RestSharp.dll` | 105.2.3 | Older release. Code uses the legacy `IRestResponse` API (`GroupFinder.cs:222`). **UNVERIFIED** CVE status. |
| `EPPlus.dll` | 5.8.4.0 | **License check needed.** EPPlus licensing changed across major versions. Confirm the license allows commercial distribution. |
| `HtmlAgilityPack.dll` | 1.12.4 | **UNVERIFIED** CVE status. Used to parse scraped HTML. |
| `FluentValidation.dll` | 8.6.3 | Old (2019-era). **UNVERIFIED** CVE status. |
| `MaterialSkin.dll` | 2.3.1.0 | UI library, old. Low security risk. |
| `MaterialSkin2Framework.dll` | 1.0.0 | UI library, old. Low security risk. |
| `AeroWizard.dll` | 2.3.1.0 | UI library, old. Low security risk. |
| `TradeWright.TabControlExtra.dll` | 2.0.1.0 | UI library, old. Low security risk. |
| `Newtonsoft.Json.dll` | 13.0.4.30916 | Current 13.x line. OK. |
| `System.Text.Json.dll` | 10.0.2 | Current. OK. |
| `System.Text.Encodings.Web.dll` | 10.0.2 | Current. OK. |
| `System.IO.Pipelines.dll` | 10.0.2 | Current. OK. |
| `Microsoft.Bcl.AsyncInterfaces.dll` | 10.0.2 | Current. OK. |
| `System.Memory.dll` | 4.6.3 | OK. |
| `System.Runtime.CompilerServices.Unsafe.dll` | 6.1.2 | OK. |
| `System.Threading.Tasks.Extensions.dll` | 4.6.3 | OK. |
| `System.Buffers.dll`, `System.Numerics.Vectors.dll` | 4.6.1 | OK. |
| `System.ValueTuple.dll` | 4.6.26515.06 | OK. |
| `Microsoft.IO.RecyclableMemoryStream.dll` | 1.4.1 | OK. |

### 5b. PackageReference (`HelloWhats.csproj:76-78`)

| Package | Version | Concern |
|---|---|---|
| `System.Resources.Extensions` | 8.0.0 | No known issue to flag. **UNVERIFIED**. |
| `System.Text.Json` | 10.0.0 | Current major. OK. |
| `System.Memory` | 4.6.3 | OK. |

Note: `app.config` binding-redirects `System.Text.Json` to 10.0.0.0 and `Microsoft.Bcl.AsyncInterfaces` to 10.0.0.2. These match the DLLs present.

### 5c. Target and tooling

- Target: `net48` (`HelloWhats.csproj:7`). .NET Framework 4.8 is supported on Windows but gets no new features. Consider this for long-term maintenance.
- No Authenticode signing configured. No SourceLink or deterministic-build setting found.

---

## 6. Recommended fixes (ranked by effort)

### Low effort (hours)

1. **Remove the `"masterkey"` branch and delete `Activate.cs`** (`Activate.cs:106`). Also remove the `KeySecurity` reference if no other code uses it. Ship blocker.
2. **Remove HTTP driver fallbacks.** Delete `GeneralSettings.cs:520-521` and change `GeneralSettings.cs:409` to HTTPS. If `shivjagar.in` does not serve HTTPS, stop using it. Ship blocker.
3. **Switch the update URLs to HTTPS** (`WaSenderForm.cs:1159`, `GeneralSettings.cs:338`). This is only a partial fix; see item 7.
4. **Fix the zip-slip check.** Use `fullName + Path.DirectorySeparatorChar` for the prefix comparison, reject entries that resolve to links, and fail the whole update if any entry fails (`WaSenderForm.cs:1166-1170`, `GeneralSettings.cs:344-348`).
5. **Remove the newline rewrite** (`GeneralSettings.cs:355-358`). It corrupts binaries.
6. **Only record the update version on success** (`WaSenderForm.cs:1186-1188`). Surface errors instead of swallowing them.
7. **Set TLS to `Tls12` only.** Remove `Tls` and `Tls11` at `LicenseControl.cs:41,68,112` and `HTTPScraper.cs:59,90,125`. Delete the dead `Ssl3` line at `HTTPScraper.cs:89`.
8. **Escape the search term** in `Browser.cs:274`.
9. **Serialize the license JSON body** with `JsonConvert.SerializeObject` (`LicenseControl.cs:42,69`).
10. **Pass `chatTemplate.csv` content as a JSON string argument** to `ExecuteAsyncScript` (`ProjectCommon.cs:31-68`) instead of concatenating it as code.
11. **Remove the `System.Log.dll` URL override** (`LicenseConstants.cs:43-50`), or verify its signature before use.

### Medium effort (days)

12. **Signed update manifest.** Publish a JSON manifest with version, SHA-256, and size for every payload. Verify the hash before extraction. Download to a temp path, verify, then swap atomically. Ship only over HTTPS.
13. **Driver hash verification.** Pin or verify the expected SHA-256 for each chromedriver and msedgedriver build before executing it.
14. **Authenticode-sign** `YajesPlus.exe`, all first-party DLLs, and update ZIPs. Verify the signature before loading an update.
15. **Fix the license gate to fail closed.** Use a dedicated response type with a real success flag. Do not reuse the always-present `LicencaValida` key. Treat network failure with an explicit, time-limited offline policy. Remove the unconditional `CompletadoSucc = true` at `FrmSplash.cs:22` and `:45`. Decide the product policy first.
16. **Sign license responses** (for example Ed25519) and verify them locally, so a network attacker cannot forge `true`.
17. **Move license traffic to HTTPS** and move the API key to server-side rotation. Assume the current key is public because it is in every binary.
18. **Protect local secrets with DPAPI** (`ProtectedData`): the license token (`LicenseControl.cs:88-90`) and proxy passwords (`AccountSettings.cs:163`, storage **UNVERIFIED**).
19. **Remove dead code:** `TimedLicenseValidator.cs`, `CheckActivationServer` (`LicenseControl.cs:108-126`), and the unused legacy `Activate` form.
20. **Upgrade dependencies:** SQLite (`sqlite3.dll` 3.13.0), WebView2 SDK, RestSharp, HtmlAgilityPack, FluentValidation. Verify each against its release notes before upgrading (per project rule: do not upgrade without checking compatibility).

### High effort (weeks or organizational)

21. **Move all infrastructure under your control.** `shivjagar.in`, `controle.dablioweb.com`, `ip.dablioweb.com`, and `github.com/bracketsApps007/NewRepo` must be replaced with hosts the Yajes Plus team owns. This is required before a rebrand ships.
22. **Audit or replace the unknown-provenance DLLs:** `ProjectCommon.dll`, `Models.dll`, `KeySecurity.dll`, `SystemTask.Tacked.dll`, `WPPHelper.dll`. Obtain source or rebuild the functionality. Confirm the SQL in `SqLiteBaseRepository` is parameterized.
23. **Confirm EPPlus license terms** for commercial distribution.

---

## 7. Ship-readiness

### Must be fixed before shipping to customers

- Item 1 (critical): `"masterkey"` branch (`Activate.cs:106`). Remove the file.
- Item 2 (critical): HTTP driver fallbacks (`GeneralSettings.cs:409, 521`).
- Item 3 (critical): HTTP update channel (`WaSenderForm.cs:1159`, `GeneralSettings.cs:338`). Fix with item 12 (signed, hashed manifest) before shipping. HTTPS alone is not enough if payloads are unverified.
- Item 4 (zip-slip fix) and item 5 (binary corruption fix). These are correctness and safety bugs.
- Item 15 (fail-closed license gate). Shipping without it means the license has no effect, which is a business risk. Decide the policy before release.
- Item 17 (license traffic over HTTPS, API key rotation). Customer license data and the key are sent in cleartext today.
- Item 21 (infrastructure ownership). Confirm who controls `shivjagar.in`, `dablioweb.com`, and the GitHub repo. Do not ship while they belong to the original vendor.

### Acceptable to ship with a note in the release documentation

- User-directed scraping of Google, MSN, and third-party group-link sites (Section 2c). These are user-chosen targets. Reliability is the main concern, not security.
- User-supplied URLs fetched over `http://` (`EmailMiner.cs:49`, `EmailExtractor.cs:77,152`). The user chooses the target, but document it.
- Local-file JavaScript injection (`ProjectCommon.cs:31-68`), if the app folder is not writable by standard users. Fix with item 10 when convenient.
- `Process.Start` of generated temp HTML (`AllSchedules.cs:159`, `RunSingle.cs:1817`, `RunGroup.cs:859`).
- `Process.Start("explorer.exe", path)` (`AutoGMapForm.cs:86`).
- Fingerprint fallback constant and MD5 use (`FingerPrint.cs:20, 27`). Identification only.
- Deserialization of WebView2 messages into fixed models.
- Old UI libraries (MaterialSkin, AeroWizard, TabControlExtra) with no known security issue. Track them.
- Disclosure that HWID and public IP are sent on each license check. Put this in the privacy notice.

### Uncertain items to verify before final sign-off

- Contents and location of `Config.WAPIFolderFolder()` and whether it can be under Program Files (external DLL).
- Whether `MethodoInfo.IPEndPointer` can throw. This determines whether the license gate fails open for every case or only some (`LicenseControl.cs:155-158`, `FrmSplash.cs:26-31`).
- Storage format of proxy passwords and whether SQL in `SqLiteBaseRepository` is parameterized (`lib\ProjectCommon.dll`).
- Whether `Activate` or `KeySecurity` paths are reachable at runtime (`Activate.cs` has no instantiation in source).
- CVE status of RestSharp 105.2.3, HtmlAgilityPack 1.12.4, FluentValidation 8.6.3, and the WebView2 SDK version.
- The file version of `sqlite3.dll` may not match the real SQLite library version. Confirm by running `select sqlite_version()` against the DLL.
