# Yajes Plus - User Guide

Yajes Plus is a Windows workspace for WhatsApp: manage contacts, compose and schedule messages, import recipients, run broadcasts safely, and let AI answer customers. Everything runs inside one window.

---

## 1. First start

1. Open **Yajes Plus** from the Start menu or desktop shortcut.
2. Use the **EN / ع** switch in the top bar to change language at any time. Arabic is right-to-left; phone numbers always stay left-to-right.
   To change the app colour, open **Settings > Appearance** and click a swatch under **Theme colour**. It applies at once and is remembered.
3. Connect WhatsApp:
   - Go to **Accounts** (left sidebar) and press **Open WhatsApp browser**, or use the browser button on the Overview.
   - A QR code appears inside the app.
   - On your phone: WhatsApp -> **Settings** -> **Linked devices** -> **Link a device** -> scan the QR.
4. The status turns **Connected** and remains connected while the app runs.

Tip: keep your phone online the first time. After linking, the account stays logged in on this PC.

Keyboard tip: while a dialog is open, Tab stays inside it. Esc closes it, and focus returns to where you were.

---

## 1a. Send a message to many numbers (the fast way)

Open **Send** in the sidebar (or **Send a message** in the welcome window). Everything is on this one page:

1. **Numbers** - paste your list into the box. If you copied numbers before opening the page, the box is already filled ("Filled from your clipboard"). Any layout works: one number per line or many per line, copied from Excel, WhatsApp or any text, with or without names (`0501234567 Ahmed`). Arabic digits work, repeats are removed, and local numbers get your country code (shown under the box). The count updates as you type. **Import file** reads an Excel, CSV, text, vCard or JSON file straight into the box. These numbers are only used for this send; they are not added to your contacts. To send to your saved contacts or a list instead, leave the box empty and choose under **Your contacts and lists**.
2. **Message** - write the text (a name next to a number fills `[NAME]`), pick a template or attach a photo, video, document or audio file.
3. **Send to N** - or press **Ctrl+Enter**. One review shows who gets it, who is skipped and why, and how long it takes; press **Start sending**.

If WhatsApp is not linked yet, the QR code appears; scan it and you come back to the Send page by itself. Progress shows at the top of the same page (sent, failed, skipped, left, who is being sent to now) with **Pause**, **Resume** and **Stop**. When it ends:
- **Send again to the ones not sent** puts the failed and never-reached numbers back in the box and opens the review; press **Start sending**. Numbers that already got the message, are not on WhatsApp, are in your block list or were interrupted mid-send are never sent again.
- **Full results** opens the per-number results.
- **New message** clears the page for the next send.

Safe defaults are already set and written next to **More options** (your main account, Careful pace, send now, skip numbers already sent in the last 14 days). Open **More options** only to change the account(s), pace, schedule a time or repeat, name the campaign, turn safe mode on, or rotate extra versions from the full editor. **Test to me** sends the message to your own WhatsApp first.

For more control (groups, several message versions, buttons, polls) use **Compose** and **Campaigns** below.

---

## 2. Accounts (one or more WhatsApp numbers)

Open **Accounts** in the sidebar.

- **Add account** - name it (for example "Sales 1"). A new browser opens with a fresh QR code for that account. Each account has its own browser profile, so accounts never share a login.
- **Proxy** (optional) - per-account proxy server, port, username and password, for a different IP per account.
- **Open** - show that account's WhatsApp window.
- **Star** - make an account the default.
- **Delete** - removes the account and its local browser data (the default account cannot be deleted).

Accounts you have opened stay connected in the background while you work in other pages.

---

## 3. Overview

The home page shows how many contacts are loaded, whether WhatsApp is connected, and shortcuts to import, compose or connect.

---

## 4. Contacts

Open **Contacts**.

- **Sync from WhatsApp** - pulls a fresh copy of your WhatsApp contacts into the list.
- **Recent chats** - people and groups you talked to recently. Press **Add** to copy one into your contact list.
- **Groups** - your joined groups with a sendable on/off marker.
- **Paste import** - paste lines such as `+966500000000` or `+966500000000,Ahmed`. One entry per line; names are optional. Duplicates are removed automatically.
- **Import Excel / file** - load a spreadsheet or CSV.
- **Edit / delete** - use the pencil and trash icons on each row.
- **Export** - save the current list to a file.

When WhatsApp is connected, opening Contacts or Groups loads that list automatically if it is empty - no click needed. Use the sync buttons when you want a fresh copy.

Saudi numbers: with the country code set to `966`, typing `05xxxxxxxx` becomes `+9665xxxxxxxx` automatically. You can turn this off in **Settings**.

---

## 5. Composer

Open **Compose** to write a message with WhatsApp formatting:

- **Bold**, *italic*, ~~strikethrough~~ and `monospace` with the toolbar or shortcuts.
- Emoji picker.
- **Read more** - long messages are clamped in the preview; "Read more" expands the same message in place.
- A live preview shows exactly how the message will look.
- **Send** - sends the message to the numbers in your list (with per-number validation).

---

## 6. Campaigns and Broadcast Studio

Open **Campaigns** (or the Broadcast Studio tool) to send the same message to many people or groups.

1. **Create campaign** and give it a name.
2. Choose the **kind**: numbers, groups, or a status image.
3. **Recipients**:
   - Paste numbers (one per line) or pick from your contacts.
   - For groups, paste group links or group references, or choose from your group list.
4. **Message**:
   - Write the text. Insert variables with the toolbar: `[NAME]`, `[PHONE]`, `[DATE]`, `[TIME]`, `[DAY]`, `[RANDOM]`, or alternatives like `[Hello|Hi|Salam]`.
   - Attach images, PDFs or audio if needed.
   - Start from a template if you like (**Message templates**).
5. **Pacing and safety**:
   - Random delay between messages, pause after N messages.
   - Daily cap and the **Safety Center** pause switch.
   - **Validate numbers** - checks each number on WhatsApp and skips invalid ones (recommended).
6. **Schedule**: send now, once at a time, daily, or weekly.
7. **Start** the campaign. The Launch dialog and the live progress window open inside the main window. Watch the progress and log; you can pause or stop at any time.

The campaign keeps running while you use other pages.

### Delivery reports

Open **Reports** in the sidebar to see what happened to every message of a campaign run (Campaigns page, schedules and Broadcast Studio):

- **Totals and rates**: sent, delivered, read, replied, failed and skipped. Delivered, read and replied are shown as a share of the messages sent; failed and skipped as a share of all recipients.
- **Over time**: a small chart of sends, ticks and replies per hour (per day for longer runs).
- **Recipients**: one row per number or group with its status, the times each step was seen, the first reply and the reason for a failure or skip. Search by number, name, reason or reply, and filter by status (click a total to filter by it).
- **Retry failed** creates a Broadcast Studio campaign for the failed recipients and starts it. Your daily cap, delays and the Safety Center still apply. Runs from the Campaigns page are resent as text only.
- **Export CSV** saves the report; **Google Sheets** (shown when Connect Google is on) creates a sheet with the same rows.
- **Overview** shows the last campaign's results and the totals for the last 7 days.

Ticks and replies are read from WhatsApp Web on this PC, so the app must be open with WhatsApp connected. See [Delivery reports: how tracking works](delivery-reports.md) for the limits.

---

## 7. Auto Reply and Inbox

Open the Auto Reply tool.

- **Enable** auto replies.
- **Rules**: exact, contains, starts with, ends with, or a fallback. Each rule has its reply text.
- **AI fallback**: if no rule matches, the AI model writes the reply.
- **Limits**: per-number cooldown (default 14 days), quiet hours, maximum replies per hour.
- **Voice reply**: answer with an MP3 voice note (needs the voice settings).
- **Start / Stop** and **Poll now** control the auto-reply service.

Incoming and outgoing numbers are saved automatically in **Saved numbers**. Group senders are saved with a label built from the group name.

---

## 8. AI Reply (one key, everything automatic)

Open **AI Reply**.

1. Paste your **API key** and press **Save**. That is all:
   - The provider is detected from the key (OpenAI, Anthropic, OpenRouter, Groq, DeepSeek...).
   - The server address is filled automatically.
   - The newest chat model is chosen automatically.
2. Turn on **Enable AI replies** if you want the AI to answer customers in Auto Reply.
3. **Assistant instructions** - describe the tone and rules ("Reply in polite Saudi Arabic, short answers, never invent prices").
4. **Prompt library** - load a ready instruction set (sales, support, delivery, Friday greeting...) or save your own.
5. **Playground** - test replies before going live; you can also attach an audio file, transcribe it, or turn the last reply into a voice note.

Local models (Ollama, LM Studio, llama.cpp): open **Advanced (local models and custom servers)** and set the server and model manually.

---

## 9. Saved numbers

Open **Saved numbers**.

- Every incoming and outgoing number is stored once, with incoming/outgoing counts.
- Search, filter by direction, edit a short **label** (for example `[in-client1]`).
- **Export CSV**, **Save to phone** (vCard) or **Google CSV** - files are written to `Documents\Yajes Plus\Exports` and the exact path is shown.
- **Add to contacts** copies a saved number into your Contacts list.

---

## 10. Safety Center

Open the **Safety Center** tool.

- **Pause all sending** - one switch stops broadcasts and replies.
- **Cooldown ledger** - numbers that were contacted recently are blocked for the cooldown period.
- **Daily cap** - maximum messages per day.
- **Recent sends** and a CSV export for review.

Use small daily volumes, real conversations and warm-up first. Automation cannot protect an account from spam reports.

---

## 11. Message templates

Open **Message templates**: 30 ready templates in English and Arabic (Friday blessing, weekend offer, Eid, National Day...), plus your own saved templates. Copy one to the composer or use it directly.

---

## 12. Google Contacts Sync

Open **Google Contacts Sync**.

- **Pull from WhatsApp** - reads your WhatsApp contacts (automatic when the page opens and no cache exists).
- **Import or paste** a Google Contacts CSV.
- **Export** a Google-compatible CSV or vCard.
- **Push to contacts** - adds the staged rows to your contact list.

For a direct link to your Google account, use **Connect Google** below; CSV import/export still works without it.

### Connect Google (beta)

Open **Settings > Integrations** and press **Connect Google**. Your browser opens Google's sign-in page; pick your account and allow the boxes. Back in Yajes Plus the card shows **Connected**.

- **Contacts > Google** - save your list to Google Contacts (numbers already in Google are skipped, new ones get the label "Yajes Plus"), import your Google contacts, or export the list to Google Sheets.
- **Leads > Google** - save the leads shown to Google Contacts or export them to Google Sheets.
- **Clock button** on a contact or lead - adds a follow-up reminder to Google Calendar.
- **Broadcast Studio** - turn on **Add to Google Calendar** in a campaign's schedule to put its date on your calendar.
- **Settings > Activity** - the sheet button next to a campaign exports its report to Google Sheets.

While Google is still reviewing Yajes Plus, only invited accounts can connect, and Google ends the connection after 7 days. The card then shows **Reconnect Google**. Press **Disconnect** to remove access. See the [privacy policy](privacy.html).

---

## 13. Tools

The **Tools** page holds every utility in one place:

- **Collect**: Save my contacts, Chat list export, Get group members, Active group members, Poll results, Google Maps leads, Website contact finder, Social media finder.
- **Groups**: Group finder, Group links, Group joiner, Create groups, Add members, Check links, Warm-up.
- **Automate**: Broadcast Studio, Auto Reply, AI Reply, Saved numbers, Safety Center, Message templates, Google Contacts Sync, Number checker, Scheduled sends.

Use the search box to find a tool, and the star to keep it in favorites.

---

## 14. Settings

Open **Settings** for language, country code and auto-prefix, appearance, reports and the data folder. The data folder button opens where your settings, cache and exports live.

- **Appearance** - **Dark theme** On/Off, plus reduced motion and a compact layout.
- **Reports** - the **Keep campaign history** switch decides whether a report is saved for each completed schedule and broadcast. Turning it off stops new reports; existing reports stay until you remove them.
- **About** - the **Updates** card shows your version. Press **Check for updates**; when a newer version is available, press **Install update**. Yajes Plus verifies the download and asks before installing, then closes, installs and reopens. It also checks by itself shortly after start. If this copy has no update address, it shows "Updates are not configured for this build."

---

## 15. Where files go

- Exports: `Documents\Yajes Plus\Exports`
- App data (settings, caches, saved numbers): `C:\ProgramData\YajesPlus`
- Logs for troubleshooting: inside the app data folder

---

## 16. Quick start checklist

1. Open **Send**, paste or import your numbers.
2. Write the message (or pick a template); press **Test to me** to see it on your own WhatsApp.
3. Press **Send to N**, check the review, press **Start sending** (scan the QR the first time).
4. Watch the progress on the same page; use **Send again to the ones not sent** if some failed.
5. For bigger campaigns: sync contacts, save lists, and use **Campaigns** with a small list first.
6. Keep the Careful pace for new numbers.
7. Turn on Auto Reply / AI Reply for customers.
8. Check the Safety Center daily cap.
9. Check **Settings > About** for updates and pick your theme in **Settings > Appearance**.

---

## 17. Troubleshooting

- **QR does not connect**: phone online? Latest WhatsApp? Re-open the WhatsApp browser and retry.
- **"Not connected"**: Accounts -> Open the default account, wait for the chat list, then retry.
- **A number is skipped**: it is not on WhatsApp or is in cooldown. Check the campaign log.
- **Slow first load**: the contact cache is importing; it finishes in a few seconds on later starts.
- **AI key rejected**: check the key in AI Reply; the provider is detected from the key prefix.
- **"Updates are not configured"**: this build has no update address; install the latest setup from where you downloaded Yajes Plus.
- **Update check fails**: check your internet connection and try again.
- **Text looks wrong in a file**: exports are UTF-8; open them with Excel's "Data from text" or Google Sheets.

---

## 18. Arabic quick start (بداية سريعة)

**أسرع طريقة للإرسال الجماعي:** افتح **إرسال** من القائمة الجانبية، والصق الأرقام في المربع (أو **استيراد ملف**)، واكتب الرسالة، ثم اضغط **إرسال إلى N** (أو Ctrl+Enter) و**ابدأ الإرسال** في المراجعة. يظهر التقدم في الصفحة نفسها مع إيقاف مؤقت وإيقاف، وعند الانتهاء يعيد زر **أعد الإرسال لمن لم تصلهم** الأرقام التي فشلت فقط. الإعدادات الآمنة جاهزة تحت **خيارات أكثر**.

1. افتح التطبيق وبدّل اللغة من زر **ع** في الأعلى.
2. اذهب إلى **الحسابات** واضغط **فتح متصفح واتساب** ثم امسح رمز QR من جوالك (الإعدادات -> الأجهزة المرتبطة).
3. من **جهات الاتصال** ستتم المزامنة من واتساب تلقائيًا عند الاتصال (أو اضغط **مزامنة من واتساب** لتحديث القائمة).
4. الصق أرقام المستلمين أو استوردها.
5. اكتب رسالتك في **الإنشاء** أو استخدم قالبًا جاهزًا.
6. جرّب الإرسال على رقمك أولًا، ثم أنشئ حملة صغيرة بتأخير 5-10 ثوانٍ.
7. فعّل **الرد التلقائي** أو **الرد الذكي** لخدمة العملاء.
8. راقب **مركز الأمان** والحد اليومي.
9. من **الإعدادات** > **حول** تحقق من التحديثات، ومن **المظهر** فعّل الوضع الداكن.

ملف الدليل الكامل: `docs\USER-GUIDE.md`

