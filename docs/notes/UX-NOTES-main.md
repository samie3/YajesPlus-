# Yajes Plus: main-screen UX notes

Scope: `HelloWhats\WaSenderForm.cs` and `HelloWhats\UI\CampaignStepper.cs`. No business logic or existing event handler bodies were changed. `dotnet build` was NOT run (the lead builds). Visual check at 1016x759 and 1400x900 is still pending.

## Files and methods changed

### HelloWhats\UI\CampaignStepper.cs
- New property `Summary` (string). Setting it invalidates the control.
- New field `summaryFont` (Segoe UI 8.5), disposed in `Dispose`.
- `OnPaint`: draws `Summary` under the "Review" step (x = 2*slot+44, y = centre+13), muted colour, ellipsis trimming. Nothing is drawn when `Summary` is empty.

### HelloWhats\WaSenderForm.cs
- New fields: `mainView`, `contactsStepper`, `groupsStepper`, `lblContactsEmpty`, `lblCampaignTitle`, `lblCampaignIntro`, `lblMsgCount`, `lblMsgHint`, `lblMsgCountGroup`, `lblMsgHintGroup`.
- `tabMain_SelectedIndexChanged`: on tab 0 the nav highlight follows `mainView` ("contacts" or "message") instead of always "message".
- `ApplyModernLayout`: campaign page setup now calls the new `ApplyCampaignPageLayout` signature, then `CreateMainScreenHelpers`, tab page `SizeChanged` hooks, and the initial layout calls.
- `ApplyCampaignPageLayout`: signature changed to `(TabPage, MaterialCard send, MaterialButton clear, MaterialButton start, Color)` and it now returns the `CampaignStepper`. It no longer positions the contact/message cards (the new layout methods do that). Button styling is unchanged (Clear outlined; Start contained, navy, high emphasis).
- `NavigateTo`: "contacts" and "message" now call `ShowMainView` (separate Contacts and Message views on tab 0). Other cases unchanged.
- `initLanguage`: calls `ApplyMainScreenCopy()` just before the `Strings.EnableButtons` block, so the new labels win over language strings.
- New methods:
  - `CreateMainScreenHelpers`: heading and count fonts, creates note labels, subscribes to grid row add/remove, message text changes and tab changes to call `RefreshMainScreens`.
  - `CreateNoteLabel` (static).
  - `ApplyMainScreenCopy`: overrides the visible English labels (see below).
  - `RefreshMainScreens`: contact/group counts, empty-state visibility, character counts, stepper summaries.
  - `ActiveMessageLength` (static), `CountText` (static).
  - `ShowMainView`: sets `mainView`, selects tab 0, relays out.
  - `LayoutContactsMessagePage`: contacts view (contacts card full width; message and send hidden) or message view (message card above the send card, full width).
  - `LayoutCampaignsPage`: title and intro row; groups card (left, 240–300 px); message card (right, fills the rest); send card (bottom).
  - `LayoutCardContents` (static): heading, count, Upload Excel, Download sample, grid, empty-state note.
  - `LayoutMessageHeader` (static): character count and "+" hint on the message card header.

## User-visible text changes

| Where | Before | After |
|---|---|---|
| Contacts card heading | Target | Contacts |
| Contacts count | bare number (e.g. 12) | "12 contacts loaded" (singular: "1 contact loaded") |
| Contacts empty state (new) | none | "No contacts yet. Click Upload Excel to add phone numbers from a spreadsheet." |
| Upload button (contacts and groups) | Upload excel / Strings | Upload Excel |
| Sample button (contacts and groups) | Download Sample Excel / Strings | Download sample Excel |
| Message card heading (both) | Messages | Message |
| Character count (new) | none | "N characters" (card header) |
| Message hint (new) | none | "Click + to insert built-in variables, such as the contact's name." (hidden when the card is too narrow, under about 626 px) |
| Campaigns page title (new) | none (header label was hidden; tab was "Group Sender") | Campaigns |
| Campaigns intro (new) | none | "Send one message to each WhatsApp group in the list. Keep this window open until it finishes." |
| Groups card heading | Target | Groups |
| Groups count | bare number | "N groups loaded" |
| Pacing title (both) | Delay Settings | Pacing (protects your account) |
| Pacing row 1 (both) | Wait ... seconds before every message | Wait ... seconds between each message |
| Pacing row 2 label (both) | Wait | Pause (reads: Pause X to Y seconds after every N messages) |
| Start buttons (both) | Start Campaign / Strings | Start Campaign (navy, white text, the only contained action on the card) |
| Attachment group boxes (groupBox1–10) | Attachments | Optional extras: attachments |
| Poll group boxes (groupBox11–20) | Polls | Optional extras: polls |
| Stepper "Review" summary (new) | none | "N contacts, message length Y" (Campaigns: "N groups, message length Y") |

## Layout (16 px margins, navy primary)
- Tab 0 uses the stepper at the top (16 px inset). Contacts view: the contacts card fills the area. Message view: the message card fills the area above the send card (16 px gap, 16 px margins).
- Campaigns: the title sits at y=70 and the intro at y=100. The cards start at y=130. The groups card is 240–300 px wide. The message card fills the remaining width. The send card spans the full width at the bottom.
- At 1016 px the Campaigns message card is about 500 px wide. Its tab labels switch to numbers (existing behaviour) and the hint is hidden.
- Still to check visually at 1016x759 and 1400x900: pacing rows, the message attachments box, and button text clipping.

## Known gaps and assumptions
- Not built, not run, not visually verified.
- "Optional extras" is shown as a prefix on the existing group box titles. The controls were not moved into one new container, because that would have meant reworking every message tab.
- The new English labels are hard-coded in `ApplyMainScreenCopy`. They are not in `languages\*.json`, so non-English languages will show English for these labels. Other agents own the language files; they can add keys if needed.
- The character count and summary depend on `MaterialMultiLineTextBox2.TextChanged` firing on typing. This is assumed from MaterialSkin and not verified.
- The Contacts and Message nav items now show different views of the same tab. The Start Campaign button and the pacing settings are only on the Message view (and on Campaigns, where they are the groups send card).
