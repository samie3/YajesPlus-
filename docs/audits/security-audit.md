# Security audit

Read-only review of the source plus static IL inspection of the shipped WPPHelper.dll. Statuses: DONE / IN PROGRESS / NOT DONE only.

## Top findings

1. **CRITICAL - JS injection into WhatsApp Web via WPPHelper.** The vendor builds JavaScript by concatenating message, button, title and footer text into template literals and single-quoted strings without escaping. Payload `${alert(document.domain)}` executes in the authenticated WhatsApp session. `[NAME]` substitution brings contact names from imported Excel/CSV to the same sink; AI replies reach it unescaped too. `ProjectCommon` strips only backticks. Sinks: RunSingle.cs:1079,1100; RunGroup.cs:630-644; Inbox.cs:968; Broadcast.cs:2367; WarmUp.cs:766.
2. **CRITICAL - Unauthenticated HTTP update and driver downloads.** The app checks `http://shivjagar.in/update.zip` on every main-form load and extracts it with no signature or hash check (WaSenderForm.cs:1115-1182). Drivers are fetched over HTTP or from a personal GitHub repo without integrity checks (GeneralSettings.cs:368-551).
3. **HIGH - Plaintext credentials readable by every local user.** AI/voice keys in `ai-reply.json`, proxy passwords in SQLite and the license token are plaintext. ProgramData ACL grants `BUILTIN\Users ReadAndExecute` (verified). WhatsApp profiles are under the same tree.
4. **MEDIUM - WebView/bridge trust boundaries not enforced.** WebShell forwards every web message without checking `e.Source` and does not guard frame navigation; MainUC has no navigation allowlist and the inbox hook parses messages from any page loaded there; Browser.UrlCheck is a no-op.
5. **MEDIUM - Incomplete escaping in Browser.start** (only `'` is escaped; a backslash payload breaks out).

## Requirement status
| Area | Status | Basis |
|---|---|---|
| JavaScript injection | NOT DONE | Proven unescaped concatenation in the vendor helper; only two safe patterns found (CheckLinks, Inbox media ids) |
| Credential storage | NOT DONE | Plaintext keys, proxy passwords, license token; world-readable ACL; no DPAPI/AES anywhere |
| Path handling | IN PROGRESS | Zip-slip fixed; attachment names sanitized; bridge still accepts page-supplied paths |
| Bridge trust | IN PROGRESS | Top-level allowlist and DevTools-off exist; origin checks and per-view restrictions do not |
| Outbound network | IN PROGRESS | No cert-validation bypass found; HTTP update/driver hosts; http fallback for AI URL; TLS 1.0/1.1 enabled |
| Logging of secrets | IN PROGRESS | Keys masked in state and redacted in errors; logs are plaintext; binary behavior unverified |
| Driver downloads | NOT DONE | No hash/signature verification |

## Recommended fixes (priority order)
1. Remove or harden the HTTP auto-update (signature/hash, HTTPS, or disable).
2. Escape all text passed into the vendor JS sinks for their exact context (backslash, backtick, `${`, quotes, newlines) or stop using the unsafe helpers.
3. Encrypt AI keys and proxy passwords with DPAPI (current user); tighten ACLs on the data folders.
4. Validate `e.Source` in the bridge, allowlist navigation per WebView, restrict the inbox hook to the WhatsApp origin.
5. Fix `Browser.start` escaping; add hash checks to driver provisioning; force HTTPS for AI base URLs; stop enabling TLS 1.0/1.1.
