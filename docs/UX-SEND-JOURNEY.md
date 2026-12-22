# Bulk WhatsApp send: user journey, before and after (1.0.20)

The common case measured here: **paste or import a list of numbers, write one message, send it**, then see the result and resend to the ones that failed. A "click" is a mouse click or the one key press that replaces it (Ctrl+V in an empty box, Ctrl+Enter). Typing the message itself is not counted; clicking into the message box is.

## Before: 1.0.19

### Screens on the way

| # | Screen | What the user has to do |
|---|---|---|
| 1 | Overview + first-run Welcome dialog (5 steps) | Close it (Skip) or follow the 5 steps (Connect, Import, Template, Test, Campaign) |
| 2 | Send page (sidebar "Send" or Overview "Quick send") | Two columns: To / Message on the left, WhatsApp, Pace, When, More options, Send on the right |
| 3 | Paste numbers dialog | Opens from "Paste numbers"; filled from the clipboard; "Add N numbers" adds them **to the contacts** |
| 4 | (back on Send) audience picker | The audience is the remembered choice ("All contacts" by default), not the pasted numbers. With older contacts in the list, the paste is sent to everyone unless the user picks the new numbers by hand (Pick contacts dialog, search, tick, Done) |
| 5 | Review before sending (dialog) | Start sending |
| 6 | WhatsApp view (QR code), only when not linked yet | Scan with the phone |
| 7 | Campaign run page (the app leaves the Send page) | Progress, Pause, Stop |
| 8 | Results page | Per-number outcome; to resend to the failed ones there is no button: Export (CSV/Excel), copy the failed numbers, paste them again |

### Click count, common case

| Step | Fresh install, numbers on the clipboard | Returning user (contacts already in the app) |
|---|---|---|
| Close the Welcome dialog | 1 | 0 |
| Open Send | 1 | 1 |
| Paste numbers (dialog opens filled) | 1 | 1 |
| Add N numbers | 1 | 1 |
| Choose only the pasted numbers (Pick contacts, select, Done) | 0 | 3 or more |
| Click into the message box | 1 | 1 |
| Send to N | 1 | 1 |
| Start sending (review) | 1 | 1 |
| **Total to start** | **7** | **9 or more** |
| See the totals | 0 (on the run page, away from Send) | 0 |
| See the per-number results | 1 (Open results) | 1 |
| Resend to the failed ones | 6 or more (Export, format, Save, then paste dialog, Add, pick, Send, Start) | same |

Screens visited for the common case: 6 to 8 (Overview, Welcome, Send, Paste dialog, Review, WhatsApp QR, Run page, Results).
Pasted numbers were always written into the contacts, so a one-off list grew the contact list every time.

## After: 1.0.20

### One screen

The Send page is one column with three numbered cards and nothing required outside them:

1. **Numbers**: a box you paste or type into. It fills itself from the clipboard when the clipboard holds two or more phone numbers ("Filled from your clipboard · Clear"). Any layout works (one or many per line, commas, Excel columns, names next to numbers, Arabic digits); local numbers get the country code from Settings (shown under the box: "Local numbers get +966"). The count, repeats and invalid numbers update while you type. **Import file** reads Excel / CSV / text / vCard / JSON straight into the box (no wizard). The numbers in the box are the audience; they are **not** added to the contacts. With the box empty, the saved contacts / lists picker is used instead (shown open under the box).
2. **Message**: text, template, variables, attachments, as before.
3. **Send**: one big "Send to N" button (Ctrl+Enter from either box), "Test to me", and a one-line WhatsApp status ("WhatsApp connects when you press Send"). **More options** is folded, with the defaults written on its summary line (account, Careful pace, Send now, skips numbers already sent). Inside: account(s), pace, schedule, campaign name, skip numbers already sent, safe mode, rotate versions, Safety Center, full editor.

One confirmation: the existing review (who gets it, who is skipped and why, time, account, preview) with "Start sending".

After Start the app stays on the Send page (WhatsApp's QR view is shown only when it needs a scan, and the app comes back to the Send page by itself). A progress card appears at the top of the page: progress bar, sent / failed / skipped / left / delivered, who is being sent to now or the time left, Pause / Resume / Stop (and "Skip the check and send" while numbers are checked). When it ends the same card shows the result with **Send again to the ones not sent** (failed and never-reached numbers go back into the box and the review opens by itself; sent numbers, "not on WhatsApp", block list and interrupted sends are never resent), **Full results** (the run page) and **New message**. The box is emptied when a send starts, so a second click cannot send the same list twice.

The first-run Welcome dialog's main button is now **Send a message** (straight to the Send page); the 5-step guided setup is still listed in the dialog.

### Click count, common case

| Step | Fresh install, numbers on the clipboard | Returning user |
|---|---|---|
| Welcome: Send a message / sidebar Send | 1 | 1 |
| Numbers (already in the box from the clipboard; otherwise click the box + Ctrl+V) | 0 (2 without clipboard) | 0 (2) |
| Click into the message box | 1 | 1 |
| Send to N (or Ctrl+Enter) | 1 | 1 |
| Start sending (review) | 1 | 1 |
| **Total to start** | **4** (6 without the clipboard) | **4** (6) |
| See the totals | 0 (on the Send page) | 0 |
| See the per-number results | 1 (Full results) | 1 |
| Resend to the failed ones | 2 (Send again, Start sending) | 2 |

Import a file instead of pasting: Import file + the Windows file dialog (pick, Open) = 3 clicks, then the same 3 (message box, Send, Start).

Screens for the common case: 2 (Send page, Review dialog), plus the WhatsApp QR view only when WhatsApp is not linked yet.

### Summary

| | 1.0.19 | 1.0.20 |
|---|---|---|
| Clicks to start, fresh install | 7 | 4 |
| Clicks to start, returning user with contacts | 9+ | 4 |
| Screens / dialogs | 6 to 8 | 2 (+ QR when needed) |
| Where progress and totals show | separate run page | the Send page itself |
| Clicks to resend to the failed ones | 6+ and a file round trip | 2 |
| Required fields outside "numbers + message" | 0, but audience had to be checked by hand | 0 |

## What changed in the code

- `WebUI/pages/quick-send.js`: rewritten Send page (numbers box, Import file, defaults line, More options, progress card, retry).
- `WebUI/i18n-send20.js`, `WebUI/send20.css`: strings (English + Arabic) and styles; both linked in `index.html`.
- `WebUI/app.js`: `campaign-run` messages are also sent as the `yajes:campaign-run` window event; new `send` icon; the Welcome dialog's primary button opens the Send page.
- `WebUI/pages/campaign-run.js`: no "campaign finished" toast while the Send page is open (the card says it).
- `YajesForm.Audience.cs`: `recipients.text` (the box) is parsed with `ContactTextParser` (country code, names) and used as the audience without touching the contacts or the remembered choice.
- `YajesForm.Numbers.cs`: `numbers.file` reads any import file into the box's text.
- `YajesForm.Campaign.cs` / `YajesForm.CampaignRun.cs`: `stay: "quick-send"` keeps the run's progress on the Send page (also after the QR scan); `campaign-run.not-sent` lists the failed and never-reached recipients of the current run.
- Sending engine (`RunSingle`, `SendQueue`, safety guard, review) unchanged.
