# Bug audit

Read-only audit of the owner's reported bugs against the current code. Statuses: DONE / IN PROGRESS / NOT DONE only.

| # | Bug | Status | Evidence / remains |
|---|---|---|---|
| 1 | App freezes while syncing many contacts | DONE | WhatsAppSync.cs: batched 500-row appends, grid hidden, refresh suspended; PhoneRules caches settings (2 s recheck). Mean 100 s -> 2.6 s for 36,756 rows. Vendor getMyContacts still briefly blocks. |
| 2 | Auto-reply takes a long time | IN PROGRESS | Direct Store.Msg dispatch (InboxHook.cs) and a 5 s fallback poll; vendor 20 s sleep gone, poll 568 ms. Real incoming-message timing still unverified. |
| 3 | Add account reopens the connected account | DONE | MainUC uses a per-account profile and clears WEBVIEW2_USER_DATA_FOLDER around CreateAsync; WebBridge creates a new GUID session. Live QR scan needs the owner. |
| 4 | Saved numbers duplicate in/out rows | DONE | SavedNumbers.cs merges by normalized number and sums in/out counts. |
| 5 | Recent chats shows 0 | DONE | Extraction, persistence (whatsapp-recent.json), load and UI push verified. LID-only chats without a linked phone are skipped. |
| 6 | Old WaSender branding/logo | DONE | Assembly metadata, WebUI, Strings.AppIcon and app.ico all Yajes; no visible WaSender literals in .cs. Vendor bootstrap path remains (R03). |
| 7 | Raw HRESULT errors shown | IN PROGRESS | Single instance + friendly WebShell fallback fixed. Still leaks: MainUC.cs:157-166 (Utils.showError with ex.Message) and WebBridge.cs:109-130 replies ex.Message for unexpected exceptions. |
| 8 | Sidebar cannot be expanded | DONE | Button stays visible when collapsed; toggling verified live. At <=1000 px the rail is forced and the button is hidden by the responsive rule. |
| 9 | Favorites open home | DONE | Favorites render data-action=open-tool; live verified. |
| 10 | Activity shows raw keys | DONE | Label map plus camelCase humanization. A pre-1.0.3 persisted unknown kind can still show raw in the text column. |
| 11 | File pickers start in the app folder | IN PROGRESS | DialogHelper sets Downloads -> Desktop -> Documents and 38 sites use it, but legacy code still calls shared dialogs directly (ContactGrabber, WebScrapper, GMapExtractor, GroupMemberAdder, NewUI and others). |
| 12 | Read-more appended a URL line | DONE | Preview clamps and expands in place; no "Read more:" string remains. docs\USER-GUIDE.md still describes the old behavior (stale doc). |
| 13 | Native buttons not in the preview | IN PROGRESS | Preview renders saved buttons, but composerButtons is in-memory only and is not restored from persisted state after a restart; rendering inside WhatsApp Web unverified. |
| 14 | Repeated connection badge on account rows | DONE | Single health card; rows show only their own default badge. |
| 15 | Duplicate installs of the same version | IN PROGRESS | Duplicates were removed and the installed copy matches. But the WiX source has no fixed ProductCode and no AllowSameVersionUpgrades, so a rebuilt same-version MSI can still install side by side. |

## Summary
- 15 audited: 10 DONE, 5 IN PROGRESS, 0 NOT DONE.
- Could not fully verify: live WhatsApp QR/reply behavior and same-version MSI duplication.
