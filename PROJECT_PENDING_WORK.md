# Yajes Plus - Pending Work

Every item is IN PROGRESS (partial/unverified) or NOT DONE in PROJECT_MASTER_CHECKLIST.md.
Priority is separate from status: P0 critical, P1 high, P2 normal, P3 minor.

## P0 - Critical (blocks a dependable product)

| ID | Item | Status | What remains |
|---|---|---|---|
| R02 / R04 | Legacy detached windows and MessageBox flows | IN PROGRESS | Send still opens the legacy `SingleLauncher`/`GroupLauncher` "Launch" dialog. Replace with an in-frame launch flow fed by the new engine. |
| R38 / R23 | Auto-reply latency end to end | IN PROGRESS | Direct store-event dispatch is implemented and the poll is 568 ms. Verify with a real incoming message and measure reply time. |
| R34 | Unified inbox across accounts | IN PROGRESS | Keep-alive registry and per-account hooks exist. Needs routing verification with a second logged-in WhatsApp account. |
| R50 | Security review and hardening | IN PROGRESS | Complete the audit (JS injection, credential storage, bridge trust) and fix critical findings. |

## P1 - High

| ID | Item | Status | What remains |
|---|---|---|---|
| R06 | Any screen/DPI | IN PROGRESS | Test 125/150/175/200% scaling. |
| R12 | Number validation | IN PROGRESS | Vendor helper blocks the UI briefly and cannot be moved off-thread (A/B proven). Document and bound it. |
| R16 | Google Contacts sync | IN PROGRESS | Direct People API sync needs the owner's OAuth client id. |
| R18 | AI providers | IN PROGRESS | Live-test the Anthropic path with a real key. |
| R20 / R21 | Voice understanding and mp3 replies | IN PROGRESS | Live-test inbound voice download, transcription and audio send. |
| R22 | AI understands PDFs, images, location | NOT DONE | Implement a multimodal/PDF pipeline. |
| R27 / R28 | Saved numbers and group labels | IN PROGRESS | Verify group-derived labels live and LID-only chats. |
| R33 | Per-account fingerprint | IN PROGRESS | Stable per-account user-agent token added and applied on each WhatsApp view; live verification pending |
| R36 | Auto-sync on page open | IN PROGRESS | Trigger a fresh WhatsApp sync when Contacts opens while connected. |
| R41 | Native buttons | IN PROGRESS | Verify rendering inside WhatsApp Web. |
| R51 | Remove obsolete code | IN PROGRESS | Retire legacy forms only where proven unused. |
| R53 | Six verification rounds | IN PROGRESS | Independent final audit round. |
| N07 | Profile/accounts click behavior | IN PROGRESS | Live-verify avatar -> profile and dot -> accounts. |
| N09 / N10 | Leads table and search modal | IN PROGRESS | Visual verification of the new layout. |
| N14 | File dialog start folder | IN PROGRESS | Live-verify a dialog opens in Downloads. |
| N17 | Parallel sub-agents | IN PROGRESS | Provider limits sometimes fail every launched agent. |

## P2 - Normal

| ID | Item | Status | What remains |
|---|---|---|---|
| R13 | Jobs run while navigating | IN PROGRESS | Navigation test. |
| R15 | History on/off | IN PROGRESS | Keep-history switch wired into Settings > Reports (schedules.savesettings); live round-trip pending |
| R17 | Rotation caps | IN PROGRESS | Audit account rotation limits. |
| R26 | Recurring broadcast lists | IN PROGRESS | Live recurring send. |
| R30 | Save to phone/Google/WhatsApp | IN PROGRESS | Google sync depends on R16. |
| R45 | Data folder naming | IN PROGRESS | Vendor bootstrap file cannot be renamed. |
| R49 | Final screenshots | IN PROGRESS | Regenerate from 1.0.3. |
| R56 / R57 / R58 | Tool live flows and dorking anti-block | IN PROGRESS | Live runs per tool. |
| R61 | Sounds | IN PROGRESS | Verify notification sounds. |
| N08 | Activity/Reports in Settings | IN PROGRESS | Exercise export and report actions. |
| N18 / N19 | Premium UI and merged screens | IN PROGRESS | Continuous polish. |

## Added by the audit round (2026-12-10)

| ID | Item | Status | Priority | Source |
|---|---|---|---|---|
| A01 | Safety bypass: RunGroup and WarmUp never consult SendGuard; RunSingle/Inbox never check the daily cap | NOT DONE | P0 | backend-audit #5 |
| A02 | Global account state: one active-browser pointer and shared Inbox/Saved/Safety/Broadcast/AI stores across accounts | IN PROGRESS | P0 | backend-audit #14 |
| A03 | No WebView2 crash recovery (`ProcessFailed`) and no timeout around vendor send calls | IN PROGRESS | P1 | backend-audit #13 - ProcessFailed recovery added to WebShell and the WhatsApp view (reload on render crash, recreate on browser exit); vendor send timeouts still open |
| A04 | Remaining UI-thread blocking: RunSingle timer sleeps, per-row Excel insert with per-row refresh, legacy `.Result`/`.Wait` | IN PROGRESS | P1 | backend-audit #12 |
| A05 | AI API keys stored in plaintext in `ai-reply.json` | DONE | P1 | backend-audit #10 - fixed with DPAPI (dpapi: prefix, legacy plaintext still loads); verified across an app restart |
| A06 | Non-atomic writes for settings/AI/broadcast config | DONE | P2 | backend-audit #11 - Utils.WriteAllTextAtomic (temp + File.Replace) applied to language/advanced settings, AI config, auto-reply rules, broadcast store and schedule settings |
| A07 | Duplicate services and provably dead legacy code still shipped | IN PROGRESS | P2 | backend-audit #15-16 - inventory done (docs\DEAD-CODE-INVENTORY.md): PROVEN DEAD CampaignStepper, GroupGenerator, TimedLicenseValidator, Activate, AllSchedules, ContactGrabber, GetPollResults, GrabGroupLinks, GroupFinder, GroupLinkVerify, SocialMediaExtractor; ~17 more LIKELY DEAD transitively. Removal intentionally deferred: needs a full build + regression round per file batch |
| A08 | Docs stale: `docs\USER-GUIDE.md` still describes the old read-more behavior; `AGENTS.md` mentions the old data folder | DONE | P3 | bug-audit #12, backend-audit #11 - both docs corrected |
| A09 | Home stat buttons navigate to nonexistent routes `#compose` / `#server` | NOT DONE | P2 | frontend-audit M4 |
| A10 | Dark theme missing | NOT DONE | P1 | frontend-audit H1 |
| A11 | Accessibility: modal/palette focus trap and restore, nested button in tool card, contrast | IN PROGRESS | P2 | frontend-audit M3 - modal and palette now trap Tab and restore focus; dark theme contrast verified AA by the theme agent; nested button still open |
| A12 | Arabic cursive broken by letter-spacing/uppercase | NOT DONE | P2 | frontend-audit M5 |
| A13 | Remaining raw group ids and raw backend exception text in UI | DONE | P1 | frontend-audit H2/M1 - final audit round: 31 legacy dialog sites now show friendly EN/AR text (detail only in the log), MapsBridge job errors localized, WebShell external links allowlisted; MainUC path confirmed already fixed |

## P3 - Minor / external


| ID | Item | Status | What remains |
|---|---|---|---|
| R24 | Status upload | NOT DONE | External: the WhatsApp Web build exposes no status API. |
| R54 | AI telephony | NOT DONE | External: owner's telephony provider and number. |






## Follow-ups from the final audit round (2026-12-11)

Fixed this round (verified by build + regression): saved-numbers P1 data loss (corrupt file now backed up, never overwritten), GroupLauncher empty-account guard, GeneralSettings parse guard, AccountSettings stale-session guard, ProjectCommon UI-thread sleep, ChooseGroup UI-thread sleep, ToastHost first-toast layout, MapsBridge run leak and raw error, pacing parse crash, browser Document.Body null and double subscription, Contacts CSV path allowlist, GroupMembers raw error, AutomationCommon non-throwing report + HTML encoding + base-directory CSS, WebShell external-link allowlist, proxy password DPAPI at all read/write sites.

Still open (small):
| Item | Status | Note |
|---|---|---|
| RunSingle.cs campaign-completion Thread.Sleep(2000) | NOT DONE | 2 s UI block at the end of a campaign; low risk, left untouched deliberately |
| GetPollResults / NumberFilter audit findings | NOT DONE | Both classes are in the dead-code inventory; fixing dead code has no user value |
| Test harness: leads-resilience tautology, browser-lifecycle send() has no timeout | NOT DONE | Test-only; does not affect the product |
