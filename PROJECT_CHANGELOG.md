# Yajes Plus - Changelog (decisions and changes)

Chronological, newest first. Superseded instructions are kept, never deleted.

## 1.0.3 line (current)

- **Brand icon**: the owner asked for the original blue Yajes icon; restored at 16-256 px as classic bitmap ICO frames (verified in .NET Framework), embedded in the WebUI logo/favicon and the legacy form resources. Earlier thin green Y superseded.
- **Single instance**: named mutex; a second launch focuses the first window. Fixes the WebView2 `0x8007139F` error.
- **No technical errors in UI**: WebShell fallback shows a friendly message only; details go to the log.
- **Per-account WebView2 isolation**: `WEBVIEW2_USER_DATA_FOLDER` overrides per-environment folders (documented Microsoft behavior). MainUC clears it while creating its environment; verified separate browser processes per account and a real new QR for a new account.
- **Contact load freeze fixed**: batched grid appends, suppressed per-row refreshes, and a throttled phone-settings cache. 100 s -> 2.6 s for 36,756 contacts.
- **Inbox latency**: direct `Store.Msg` dispatch, fast async unread fetch replacing the vendor 20 s sleep. Poll measured 568 ms.
- **AI Reply simplified**: one API key field; provider, server and latest model detected automatically; advanced fields collapsed. `ai-reply.detect` added; auto model resolved and cached at generate time.
- **Recent chats**: extraction rewritten (group detection by `@g.us`, LID resolution via the linked phone contact or skipped), persisted to `whatsapp-recent.json` (385 survived a restart).
- **Favorites in the sidebar** now open the tool through `open-tool` (previously navigated by id and fell back to home).
- **Sidebar collapse** button no longer hides itself when collapsed.
- **Duplicated connection badge** removed from every account row.
- **Jargon removed**: accounts "sessions" -> accounts/connections, raw ids removed from member/warm-up lists, group table simplified.
- **Exports**: saved-number CSV/vCard/Google CSV write to `Documents\Yajes Plus\Exports` instead of blocking native save dialogs.
- **File pickers**: 38 dialog sites start in Downloads/Desktop/Documents.
- **Packaging**: debug symbols and dead HelpDocs removed (693 components), temp/test workspace purged.
- **Logo/icon resx rewrite** requires Windows PowerShell 5.1; PowerShell 7 cannot deserialize resx icon objects (BinaryFormatter removed).

## Earlier decisions (kept)

- Self-registering bridge command registry and WebUI page registry.
- All legacy tools hosted as WebView pages; legacy WinForms classes kept only as backends.
- AI Reply uses OpenAI-compatible HTTP plus Anthropic-specific handling; no Docker/Node sidecar.
- Data folder migrated from WaSender_original to `C:\ProgramData\YajesPlus` at startup.
- Contacts sync uses the WhatsApp Store (`Store.Chat`, `FMARK`) because bundled helpers miss LID chat ids.
- Number validation uses `WPPHelper.getChatSync` with retry; `validateNumberThreeInt` is unreliable for some numbers.
- Saved numbers merged per number with in/out counts and a persistent label.
- 1.0.2 was the last public release before 1.0.3; 1.0.3 is the current build.
