# Delivery reports: how tracking works

Yajes Plus 1.1.0 records every campaign and broadcast message and follows it in WhatsApp Web. It uses only the sending engine that is already in the app (WhatsApp Web inside WebView2). It does not use the WhatsApp Cloud API or any paid service.

## What is recorded

| Status | Where it comes from |
|---|---|
| **Sent** | The engine's own result for the message (`SendMessageSync` / `SendAttachmentsync` returned true, or `SendStatusEnum.Success` on the Campaigns page). |
| **Failed** | The engine returned false or threw an error, WhatsApp was logged out, a group only lets admins send, or WhatsApp Web later marked the message with an error (ack -1). The reason is kept. |
| **Skipped** | The number was not on WhatsApp, was on the block list, or was held back by safe mode, the send cooldown or the Safety Center. The reason is kept. |
| **Delivered** | WhatsApp Web shows two grey ticks (ack 2) for the message. |
| **Read** | WhatsApp Web shows two blue ticks (ack 3 or more). |
| **Replied** | The first incoming message in that chat within 72 hours after the send. In groups only a reply that quotes the campaign message counts. A reply also marks the message as delivered. |
| **Unknown** | WhatsApp Web never showed the sent message after 6 lookups and 30 minutes, so its ticks cannot be read. |

## How ticks are read

- The send functions in `WPPHelper.dll` return only true or false, not a message id. After a send, the app looks in the chat (through `Store.Chat` / `Store.Msg`, with `WPP.chat.getMessages` as a fallback) for its own message sent within 5 minutes before to 2 minutes after the recorded time, takes the closest one, and remembers its id for later lookups.
- Lookups run every minute while a message is under an hour old, then every 5, 15 and 60 minutes, in batches of 40, across every WhatsApp account window that is open. Tracking stops once a message is read and replied, or after 7 days.
- **Delivered** and **Read** times are when the app first saw the ticks, not WhatsApp's exact receipt time. They can be up to one check interval late.
- **Check now** on the Reports page runs a lookup straight away.

## Known limits

- The app has to be open with WhatsApp connected. Nothing is checked while it is closed; checks resume when it opens (within the 7-day window).
- Ticks can only be read from an account whose WhatsApp Web is open in the app. A message sent from an account that is not open stays **Sent** and becomes **Unknown**.
- When the recipient has read receipts off, WhatsApp never shows blue ticks, so the message stays **Delivered**.
- For groups, ticks mean "delivered to / read by every member", as in WhatsApp.
- Status posts (Broadcast Studio "Status") are not part of reports: they have no recipients.
- If WhatsApp Web clears old messages from memory and cannot load them again, a message can become **Unknown** even though it was delivered.
- Campaigns-page runs keep their first message text for **Retry failed**; attachments, buttons and polls are not resent. Broadcast Studio retries reuse the original campaign's text and attachment while that campaign exists.

## Data

Reports live in the app database (`%ProgramData%\YajesPlus\SysFiles\db.db`) in tables named `rpt_runs`, `rpt_messages` and `rpt_schema`, created by `YajesPlus/Reports/ReportsStore.cs`. Nothing leaves the PC except a Google Sheets export you start yourself. **Delete report** on the Reports page removes one run's rows.
