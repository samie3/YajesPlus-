# Yajes Plus 1.0.24: deep audit

Branch `hark/1.0.24-audit` (stacked on `hark/1.0.23-p0`, PR #33). Audited tree: `5b5f4c5`.
Every finding says how it was found, its severity, and whether it is fixed (with the commit) or open.
Severity: **High** = security or data loss / a crash on a real PC; **Medium** = wrong data, a dead or misleading control,
a compliance risk; **Low** = hygiene, no user-visible effect today.

## How it was checked

| Area | Method | Result |
|---|---|---|
| Compiler warnings | `dotnet build YajesPlus.csproj -c Release` (Linux, `EnableWindowsTargeting`), unique warnings | 4 NuGet audit (NU1903, 2 advisories), 51 C# (CS0649 34, CS0414 8, CS0169 5, CS0219 2, CS1998 2) |
| Web UI console errors, unhandled promise rejections | `tools/webui-check/audit.py` (new): 42 routes x Arabic + English, headless Chromium, mocked bridge; `pageerror`, `console.error`, an `unhandledrejection` listener | 0 on all 84 route loads |
| Raw i18n keys on screen | same run, any dotted lowercase key in `innerText` (not only the old prefix list) | 0 |
| Mojibake | same run (UTF-8 read as cp1252 / cp1256, U+FFFD) and a grep of every source / language / doc file | 0 |
| HTML injection in the Web UI | same run with `__MOCK_XSS`: every name / title / category / address / label the bridge answers carries `<img src=x onerror=...>` | 0 routes ran it; the payload shows as text everywhere (escaped) |
| Dead buttons | `tools/tests/bridge-commands` extended: every `data-action` (299) has a handler, every tour target exists, plus the existing every-bridge-command-has-a-handler check | 0 dead (1 built at run time, matched by prefix) |
| Unhandled promises (static) | scan of all 368 `bridge.send` calls for chains without a rejection handler | 26 without one in place; all reviewed, each is returned to / awaited by a caller that catches (no live leak found) |
| Broken links in docs | 22 Markdown files: relative links resolved on disk; 12 external links fetched | 0 broken |
| SQL built by string concatenation | grep of every `SQLiteCommand` / `CommandText` | 0 with user data; the only concatenation is a constant `WHERE` clause (`MapsStore.SearchClause`) and a constant optional filter (`SendQueue`), values are parameters |
| Secrets in plain text | grep for keys / tokens / passwords; where tokens are stored | Google tokens, AI key and account settings are DPAPI-protected (CurrentUser); Google client id / secret come from CI secrets at build time |
| Script injection into WhatsApp Web | grep of `ExecuteScriptAsync` / `ExecString` with concatenation | numbers are digits only (`MapsDigits`), group codes go through `CheckLinksJsString`, keys are internal |

## Findings

| # | Severity | Finding | Status |
|---|---|---|---|
| A1 | **High** | `System.Text.Json` 10.0.0 has two high-severity advisories (GHSA-jhxf-6qff-p2jg / CVE-2026-128145 and GHSA-mr7c-36pq-2g89 / CVE-2026-136570, .NET denial of service; fixed in 10.0.16). NU1903 on every build. | **Fixed** (deps commit): package 10.0.16; `System.ValueTuple` 4.6.2 (required by it). |
| A2 | **High** | A plain package bump would have crashed on a real PC: `lib\` carries hand-copied `Microsoft.Bcl.AsyncInterfaces` / `System.Text.Encodings.Web` / `System.IO.Pipelines` 10.0.0.2 that the build copies over the package output, while `System.Text.Json` 10.0.0.16 needs 10.0.0.16 of each (FileLoadException at the first JSON call). `app.config` also redirected `System.Text.Json` to 10.0.0.0 while 10.0.0.2 shipped. | **Fixed** (deps commit): the `lib\` copies replaced with the 10.0.16 net462 files from the official nuget.org packages; redirects in `app.config` and `ScheduleChecker.exe.config` set to 10.0.0.16; new CI check "binding redirects match the shipped assemblies" fails the build on any mismatch. |
| A3 | **Medium** | Maps -> contacts dedups on raw digits (`MapsDigits`): `0501234567`, `+966 50 123 4567` and `966501234567` are three different contacts. | **Fixed** (P1 store commit): `ContactStore` keys on E.164 (`PhoneNormalizer.Normalize`, the app's existing normalizer), tested in CI (`tools/tests/contact-store`). |
| A4 | **Medium** | Maps -> contacts silently skips a lead whose number is already a contact with another name (no preview, no conflict choice); the result only counts added / landlines. | **Fixed** (P1 store + pipeline commits): preview with new / already there / conflict, a choice per conflict, full counts. |
| A5 | **Medium** | Pages that need Google (Contacts sync, Sheets export) answer a missing token / scope with a generic error toast; the user can't act on it there. | **Fixed** (P1 pipeline commit): the bridge answers `needsGoogle` (not configured / not connected / missing permission) and the page shows an inline Reconnect / Grant permission card. |
| A6 | **Medium** (compliance) | The Maps lead engine is the local `gosom/google-maps-scraper`, which reads the public Google Maps web pages. Google's Maps terms do not allow scraping Maps content; this is the existing design (no API key), not new in 1.0.24. | **Open, owner decision.** 1.0.24 adds no new scraping (same engine, same depth / pacing, no parallel runs); a compliant alternative is the Places API (paid, key needed, its own caching limits). Flagged for the owner. |
| A7 | Low | No global `unhandledrejection` handler in the Web UI: a rejected bridge call nobody caught would leave a button looking dead. None found at run time (A-checks above). | **Fixed** (audit commit): app.js logs it and shows its error message. |
| A8 | Low | 51 C# warnings, all in decompiled vendor WinForms code: unused / never-assigned fields (CS0649, CS0414, CS0169), unused locals (CS0219 in `EmailExtractor.cs`), `async` without `await` (CS1998 in `Warmer.cs`, `WaAutoReplyForm.cs`). No behaviour today. | Open (low; touching vendor forms has no user benefit and risks the designer files). |
| A9 | Low | `LicenseConstants.myServerApiKey` (vendor license server key) is in source. It is a client key that every copy of a desktop app carries (any key shipped in an exe is readable), not a secret; the server must not trust it alone. | Open (informational). |
| A10 | Low | Legacy WinForms button previews build HTML from the user's own button text without escaping (`ButtonHolder.cs`, `YajesForm.cs` 2355/2368/3512, `AddMessage.cs`). Only the user's own text, shown to the same user. | **Fixed in 1.0.26**: previews go through `HtmlPreview` (HTML-encoded). |

**Counts:** High 2 (2 fixed), Medium 4 (3 fixed, 1 open: owner decision on the Maps engine), Low 4 (1 fixed, 3 open).

## Re-running the checks

```
pip install playwright && python3 -m playwright install --with-deps chromium
python3 tools/webui-check/audit.py /tmp/audit.json ar plain   # also: en plain, ar xss, en xss
node tools/tests/bridge-commands/bridge-commands.test.js
```

The Web UI audit uses a mocked bridge: it proves rendering, escaping and wiring, not the app's answers on a real PC.


## 1.0.26: why the LicenseBox key is still in the source

The LicenseBox API key used for activation is compiled into the app. Moving it out of the source alone does not make it secret: every copy of the app already shipped (and the public git history) contains the current key, so anyone can still read it. The only real fix is to **rotate the key on the LicenseBox server** (create a new key, ship it only through a CI secret, then revoke the old one), and that needs the owner's LicenseBox admin access. Until the owner rotates it, the key stays where it is so activation keeps working; nothing in 1.0.26 shows it in the UI, logs or reports. The licence file on the PC is now protected with DPAPI (CurrentUser) and written atomically (1.0.26, section 13).
