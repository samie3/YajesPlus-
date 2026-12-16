# Feature availability map

Checked against the actual Yajes Plus 1.0.6 product (source + verified live behavior from the previous verified baseline), not against claims.
Legend: ✅ available · ◐ partial or unverified · ❌ not available.
Counts: 172 items - **53 available, 50 partial, 69 not available**.

## 1. Accounts and sessions
1.1 ✅ Multiple accounts, each with its own isolated WebView2 profile (verified: separate browser processes and data folders).
1.2 ◐ QR login works. 8-character pairing-code login ❌. The browser login is visible in-frame.
1.3 ◐ Embedded in-frame WhatsApp browser. WhatsApp coexistence/signup flows are not implemented.
1.4 ◐ Per-account proxy (server/port/user/password) exists; the scheme is not selectable (SOCKS not exposed). Auto-reconnect/connection repair exists. Sessions persist across restarts. A stable per-account user-agent token is applied to each WhatsApp view.
1.5 ◐ Connection health card, live state and a disconnect alert toast. Ban detection not available.
1.6 ❌ Change sender display name/avatar from the app.

## 2. Contacts and lists
2.1 ◐ Excel, CSV, TXT and paste import. vCard import ❌ (vCard export ✅). Google Sheets via CSV.
2.2 ◐ Paste parsing handles number/name; CSV columns are not auto-detected.
2.3 ✅ Country code auto-add, E.164-style normalization, dedupe and invalid-row report (verified).
2.4 ❌ Unlimited custom fields, named contact groups, bulk add/remove.
2.5 ◐ Blacklist exists; exclusion list from file and balance-style filters ❌.
2.6 ◐ Blacklist ✅; unsubscribed list ❌.

## 3. Message builder
3.1 ◐ `[NAME] [PHONE] [DATE] [TIME] [DAY] [RANDOM]` and spintax `[a|b]` ✅. Arbitrary Excel column variables ❌. `{{KEY: a|b}}` key markers ❌ (legacy KeyMarker code only).
3.2 ✅ Five message variants rotated across contacts.
3.3 ❌ AI variations of the same message.
3.4 ✅ Bold, italic, strikethrough, monospace, emoji. Quote formatting ❌.
3.5 ◐ Preview clamps long text with an in-place "Read more". No spoiler break in the sent message.
3.6 ✅ Live WhatsApp-style bubble preview.
3.7 ◐ Multiple message variants with delays; explicit multi-part sequences ❌.
3.8 ◐ Link previews can be enabled from Settings -> Advanced; the composer bubble does not render a fetched preview.
3.9 ✅ Template library with categories and 30 starter templates.

## 4. Message types
4.1 ✅ Text, image, video, audio, document/PDF, captions.
4.2 ◐ Audio file sending exists; a real PTT voice note is unverified.
4.3 ◐ Sticker and video-note paths exist in legacy attachment code; unverified.
4.4 ✅ Location and contact card (legacy attachment paths).
4.5 ◐ Poll results tool ✅; poll creation only in legacy code.
4.6 ◐ Interactive buttons ✅. List menus and CTA buttons ❌/unverified.
4.7 ❌ WhatsApp catalog product cards.

## 5. Bulk campaign engine
5.1 ✅ Send to numbers without saving them.
5.2 ◐ Contacts, groups and group members. Labels, channels and broadcast lists ❌.
5.3 ✅ Schedule once/daily/weekly by date and time. Countdown before Send Now ◐.
5.4 ✅ Pause, resume, stop, resume from cursor, skip already sent.
5.5 ❌ Auto-restore the last campaign's message and media.
5.6 ✅ Statuses: idle, running, paused, done, error (mapped to your draft/scheduled/running/paused/completed/failed).
5.7 ◐ Log shows failures and reasons; automatic retry of failed sends ❌.
5.8 ✅ The WhatsApp WebView is hidden when parked; headless-style operation. Campaign launch and progress open in-frame.

## 6. Anti-ban suite
6.1 ✅ Random min-max delay, batch size and rest.
6.2 ◐ Vendor has composing/typing support; typing-speed slider ❌.
6.3 ◐ Daily cap ✅; quiet hours in the inbox ✅; auto-pause/resume for broadcasts ❌.
6.4 ◐ Multiple accounts supported; explicit round-robin/random rotation unverified.
6.5 ◐ Warm-up tool exists; numbers chatting with each other, view/reply simulation and day-by-day ramp-up unverified.
6.6 ❌ AI redrafter and spam-score check.
6.7 ❌ STOP keyword auto-unsubscribe.
6.8 ◐ Friendly-number mode exists in legacy code.
6.9 ❌ Auto-dismiss popups, chat-open timeout.
6.10 ❌ Ban-risk dashboard.

## 7. Number filter and validator
7.1 ✅ Batch checks with pauses.
7.2 ◐ Business flag exists in the data model; detection reliability unverified.
7.3 ❌ Profile-photo detection.
7.4 ✅ Failed checks show "Could not verify - retry", never a false "not on WhatsApp".
7.5 ◐ Total/valid/invalid/unknown counters; business vs regular counters not separate.
7.6 ◐ Number generator exists; start number and step options not verified.
7.7 ✅ Export and push to contacts/groups.

## 8. Extractors and grabbers
8.1 ◐ Group members ✅; admin flags ❌.
8.2 ◐ Chat list grabber exists; archived flag/type detail unverified.
8.3 ❌ WhatsApp Business labels extractor.
8.4 ◐ Saved contacts ✅; About text ❌.
8.5 ✅ Group details and invite links.
8.6 ✅ Grab group links from web pages.
8.7 ◐ Excel/CSV/vCard export and into-the-sender; JSON export ❌.

## 9. Google Maps lead finder
9.1 ✅ Name, category, phone, address, website, rating (review count/map link depend on the source record).
9.2 ✅ Emails from the business websites (option).
9.3 ◐ Query per line; the UI is EN/AR, not 6 languages.
9.4 ✅ Multiple queries/cities per job; the engine handles scrolling past the result cap.
9.5 ✅ Dedupe and skip behavior in the engine; CSV results; phones can be sent to contacts.

## 10. Group tools
- ✅ Keyword group search (Group finder).
- ✅ Bulk join from invite links.
- ✅ Bulk add members, bulk create groups.
- ◐ Group blast and scheduled group posts (groups broadcast + schedules; moderation of each post unverified).
- ❌ Welcome and farewell messages.
- ❌ Moderation (anti-link, kick, promote/demote).

## 11. Scheduler and sequences
- ✅ One-time and recurring schedules (once/daily/weekly; minute-to-yearly granularity ❌).
- ◐ Calendar planner UI.
- ❌ Drip/follow-up sequences.
- ❌ Auto-cancel when the contact replies.
- ❌ Status (story) scheduling - blocked: no status API in this WhatsApp Web build.
- ❌ Auto-view/react to statuses.
- ❌ Birthday/reminders and Google Calendar sync.

## 12. Auto-reply and chatbot
- ✅ Keyword rules exact/starts/contains/ends and any-message fallback. Regex ❌.
- ◐ Away/business-hours via quiet hours; dedicated welcome flow ❌.
- ❌ Missed-call auto-reply.
- ❌ Numbered menu bot.
- ❌ Visual flow builder, AI flow generation, WhatsApp Forms (Flows).
- ❌ Human handoff and skills-based routing.

## 13. AI agent
- ✅ OpenAI, Claude, DeepSeek, Groq, OpenRouter, Gemini (via its OpenAI-compatible endpoint, key detected by the `AIza` prefix) and any OpenAI-compatible endpoint.
- ✅ Local models via Ollama/LM Studio/llama.cpp.
- ◐ System prompt, temperature, token caps. Cost caps ❌.
- ❌ Knowledge base with RAG.
- ❌ Multimodal image reading (voice transcription ✅, voice replies ✅).
- ◐ Per-chat memory (short recent context in the inbox).
- ❌ Order-aware replies and reply sorting.

## 14. Inbox and live chat
- ✅ Embedded WhatsApp Web.
- ◐ One browser per account kept alive, one visible at a time; unified routing across accounts unverified (needs a second account).
- ❌ Smart tabs, snooze, archive.
- ❌ In-app reactions, voice notes, forwarding.
- ❌ Share a live chat by link.
- ✅ Replies arrive on your phone (linked-device semantics).

## 15. CRM and team
- ◐ Labels on saved numbers.
- ❌ Kanban pipeline, deals, lead score, hot leads.
- ❌ Unreplied-chat digest.
- ❌ Team agents, roles, assignment, departments, agent scopes.
- ❌ Tickets.
- ❌ Response-time leaderboard.

## 16. AI helpers
- ◐ Reply suggestions by tone (through the playground prompt).
- ❌ Chat summaries.
- ❌ Two-way translation.
- ✅ Voice-note transcription.
- ◐ Grammar/rephrase and campaign writing via prompts, without dedicated buttons.

## 17. Reports and analytics
- ◐ Sent/failed/skipped per message; delivered/read/replied not available.
- ✅ Per-campaign stats. ◐ Per-number stats and success rate.
- ❌ Daily activity chart.
- ✅ Autosave with a keep-history switch (Settings > Reports) and CSV export (Excel/TXT not).
- ✅ Timestamped activity log.

## 18. Integrations and API
❌ Local REST API, webhooks, API keys, Google Sheets live sync, n8n/Zapier/Make, Shopify/WooCommerce, catalog sync, HubSpot/Zoho/Salesforce/Pipedrive, MCP server, Telegram bot.

## 19. Omnichannel add-ons
❌ Email campaigns, Telegram/Instagram/Messenger/SMS inbox, AI voice calling flows, WhatsApp link/QR generator.

## 20. Privacy and WhatsApp Web extras
❌ Blur chats/names/photos, PIN lock, hide online/typing/read receipts, see deleted messages.
◐ Chat data export (chat list to Excel); HTML/PDF backup ❌.
◐ Click-to-chat any number (the browser can open a chat; no dedicated tool).

## 21. Vendor and reseller layer
- ◐ License system exists (offline key files). HWID binding unverified.
- ◐ Expiry/lifetime keys: the license model supports expiry; not verified end to end.
- ❌ Key generator/reseller tools (not in this repository).
- ◐ Trial/plan feature flags: unverified.
- ◐ Rebrand kit: app name, logo, icon and language files are configurable; not a complete kit.
- ◐ Two UI languages (EN/AR with RTL) ✅; light/dark ✅ (dark theme); 12 color themes ❌.
- ✅ In-app update check and install (HTTPS manifest, SHA-256 verified, asks before installing); crash log ✅, crash reports ❌.
- ❌ Installer in English and Arabic (English only).

## 22. Maintenance and quality
- ✅ Fix frozen browser: automatic crash recovery plus connection repair; browser drivers ship with the app. Safe browser cleaner ❌.
- ✅ Uninstall keeps user data.
- ❌ Code-signed exe.
- ❌ Encrypted local database, 2FA app login.
- ❌ Consent records and unsubscribe page.
- ❌ Engine options (the app drives WhatsApp Web directly rather than whatsapp-web.js/Baileys/WPPConnect/wa-js).

