# Tool windows UX notes: Groups Joiner and Connected WhatsApp accounts

Scope: `HelloWhats\GroupsJoiner.cs` (there is no `GroupsJoiner.Designer.cs`; the designer code is inside `InitializeComponent`), `HelloWhats\ManageAccounts.cs`, and the new file `HelloWhats\UI\ToolStyle.cs`.
No handler bodies, business logic, data bindings or control names were changed. `dotnet build` was NOT run (the lead builds).

## Files

| File | Change |
|---|---|
| `HelloWhats\UI\ToolStyle.cs` (new) | Shared look: navy `#1A237E` (the default MaterialSkin primary of the header; a custom `theme_config.json` changes the header but not these constants), muted grey, Segoe UI title 11 bold, body 9.5, bold 9.5, and `PaintOutlinedButton` for grid buttons. SDK-style csproj, so it is compiled without csproj edits. |
| `HelloWhats\GroupsJoiner.cs` | `using HelloWhats.UI;` added. 4 fields added (`lblStep1Title`, `lblStep3Title`, `lblStep4Title`, `lblLinksLoaded`). `InitLanguage` trimmed (see below). `InitializeComponent` layout, fonts, anchors and texts changed. |
| `HelloWhats\ManageAccounts.cs` | `using HelloWhats.UI;` added. `loadData` button labels and `initLanguage` header/menu texts changed. New `dataGridView1_CellPainting` handler (subscribed in designer). Designer layout, fonts, and button type changed. |

## GroupsJoiner: form

| Item | Old | New |
|---|---|---|
| Client size | 1370 x 764 | 1000 x 560 (fits a 1024x600 screen with the taskbar) |
| MinimumSize | none | 960 x 560 (new) |
| progressBar1 (top, under header) | Location 0,84; Size 1370x16 | Location 0,64; Size 1000x6 (Anchor Top/Left/Right unchanged, still hidden by default) |

## GroupsJoiner: cards (step layout, left column = step 1; right column = steps 2, 3, 4, then Log)

| Control | Old location / size | New location / size | Anchor |
|---|---|---|---|
| materialCard4 (step 1, group links) | 17,122 / 391x625 | 16,78 / 330x466 | Top/Bottom/Left (unchanged) |
| materialCard3 (step 2, pacing) | 433,122 / 919x130 | 362,78 / 622x112 | Top/Left/Right (unchanged) |
| materialCard1 (step 3, connect) | 433,270 / 914x130 | 362,200 / 622x92 | Top/Left/Right (unchanged) |
| materialCard2 (step 4, start) | 433,415 / 914x102 | 362,302 / 622x92 | Top/Left/Right (unchanged) |
| materialCard5 (Log) | 433,535 / 914x212 | 362,404 / 622x140 | Top/Bottom/Left/Right (unchanged) |

## GroupsJoiner: step 1 (group links)

| Control | Old | New |
|---|---|---|
| lblStep1Title (new) | none | "1  Import group links", Segoe UI 11 bold, navy, at 14,10, 290x24 |
| pictureBox4 (big "1" circle) | 17,7 85x78 visible | hidden (Visible=false). The number is now in the title. Not deleted. |
| materialButton1 (import) | 157,14 217x36; text "Upload excel" (designer) / "Import contacts (Excel)" (runtime) | 14,42 302x40; text "Import from Excel"; Contained navy, white text; Segoe UI 9.5 bold; Anchor Top/Left/Right |
| gridTargetsGroup | 20,89 355x476; BackgroundColor ButtonFace (grey) | 14,92 302x330; BackgroundColor white; Font Segoe UI 9.5; AutoSizeColumnsMode Fill (the "Group Link" column fills the width; designer Width 250 removed) |
| lblCount (count) | 20,578; default font | 14,432; Segoe UI 9.5 bold; Anchor Bottom/Left (unchanged) |
| lblLinksLoaded (new) | none | "links loaded" at 44,434; Segoe UI 9.5, muted; Anchor Bottom/Left |

## GroupsJoiner: step 2 (pacing)

| Control | Old | New |
|---|---|---|
| De (title) | 137,14 102x18, MS Sans Serif 14px; text "Delay Settings" (runtime "Pause between messages") | 14,10 560x24, Segoe UI 11 bold, navy; text "2  Pause between messages" |
| materialCheckbox1 (row 1 tick, read-only) | 132,41 35x37 (AutoSize) | 14,42 26x26 (AutoSize off). Still Checked and ReadOnly. |
| materialLabel3 (row 1 first word) | 176,53 38x18; "Wait" (runtime Strings.Wait) | 48,46 44x18; "Pause"; Segoe 9.5 |
| txtdelayAfterMessagesFrom (value 10) | 243,48 | 96,44 (size 44x22 unchanged) |
| materialLabel4 ("to") | 296,48 21x18 | 148,46 20x18; Segoe 9.5 |
| txtdelayAfterMessagesTo (value 20) | 340,48 | 172,44 |
| materialLabel5 (row 1 middle) | 392,50 141x18; "seconds after every " (runtime Strings.secondsafterevery) | 224,46 130x18; "seconds after every"; Segoe 9.5 |
| txtdelayAfterMessages (value 10, every N groups) | 581,48 | 358,44 |
| materialLabel6 (row 1 end) | 635,50 82x18; "Group Join" (runtime Strings.GroupJoin) | 410,46 80x18; "groups"; Segoe 9.5 |
| materialCheckbox2 (row 2 tick, read-only) | 132,82 35x37 | 14,76 26x26 (AutoSize off) |
| materialLabel9 (row 2 first word) | 176,94 38x18; "Wait" | 48,80 44x18; "Wait" (Strings.Wait); Segoe 9.5 |
| txtdelayAfterEveryMessageFrom (value 4) | 243,89 | 96,78 |
| materialLabel8 ("to") | 296,89 21x18 | 148,80 20x18; Segoe 9.5 |
| txtdelayAfterEveryMessageTo (value 8) | 340,89 | 172,78 |
| materialLabel7 (row 2 end) | 392,92 228x18; "seconds before every Group Join" (runtime Strings.secondsbeforeeveryGroupJoin) | 224,80 200x18; "seconds between each group"; Segoe 9.5 |
| pictureBox2 (big "2" circle) | 21,17 85x78 visible | hidden (Visible=false) |

## GroupsJoiner: step 3 (connect WhatsApp)

| Control | Old | New |
|---|---|---|
| lblStep3Title (new) | none | "3  Connect WhatsApp (scan QR code)", Segoe UI 11 bold, navy, at 14,10, 290x24 |
| pictureBox3 (big "3" circle) | 21,33 85x78 visible | hidden (Visible=false) |
| lblInitStatus (status value, set in code) | 783,57; Anchor Top/Right; MS Sans Serif 7.8 bold | 360,14; Anchor Top/Left; Segoe UI 9.5 bold |
| label5 ("Status" caption) | 720,57; Anchor Top/Right | 314,14; Anchor Top/Left; Segoe 9.5, muted |
| materialLabel2 (instruction) | 148,33; MS Sans Serif 14px; "Initiate WhatsApp && Scane QR Code from yourr mobile" (runtime Strings: "Connect WhatsApp && scan the QR code with your phone") | 228,53; Segoe 9.5; "Connect WhatsApp && scan the QR code with your phone" |
| btnInitWA (connect button) | 148,66 323x36; "Click to Initiate" (runtime "Click to connect"); Contained navy | 14,42 200x40; "Click to connect"; Segoe UI 9.5 bold; Contained navy, white text |

## GroupsJoiner: step 4 (start, pause, stop)

| Control | Old | New |
|---|---|---|
| lblStep4Title (new) | none | "4  Start", Segoe UI 11 bold, navy, at 14,10, 290x24 |
| btnSTart (Start; runtime "Start campaign") | 21,30 180x36 | 14,42 170x40; Segoe UI 9.5 bold; Contained navy |
| materialButton2 (Pause) | 227,30 180x36; Contained; "PAUSE" | 194,42 130x40; Outlined (navy outline and text); "Pause" (runtime Strings.Pause); Segoe UI 9.5 bold |
| materialButton3 (Stop) | 439,30 180x36; Contained; "STOP" | 334,42 130x40; Outlined; "Stop" (runtime Strings.Stop); Segoe UI 9.5 bold |
| lblRunStatus (status value) | 783,18; Anchor Top/Right; MS Sans Serif 7.8 bold | 360,14; Anchor Top/Left; Segoe UI 9.5 bold |
| label7 ("Status" caption) | 720,18; Anchor Top/Right | 314,14; Anchor Top/Left; Segoe 9.5, muted |
| lblPersentage ("x% Completed", set in code) | 734,60; Anchor Top/Right | 482,53; Anchor Top/Left; Segoe 9.5 |

## GroupsJoiner: Log

| Control | Old | New |
|---|---|---|
| label8 ("Log") | 17,14 32x17; default font | 14,10 200x24; AutoSize off; Segoe UI 11 bold, navy |
| gridStatus | 21,48 863x150; grey background | 14,42 594x88; white background; Segoe 9.5; AutoSizeColumnsMode Fill; column "No" fixed at 56 px; the other two columns fill (fixed 300 px widths removed) |
| Column headers (InitLanguage) | [0] "No" was overwritten with "ChatName"; [1] group column was overwritten with "Status" | [0] "No" (designer, unchanged); [1] "Group Link" (Strings.GroupLink); [2] "Status" (Strings.Status). Fixes the shifted header bug. |

## GroupsJoiner: InitLanguage (text overrides)

Removed (the designer now holds the English texts): `materialButton1.Text = Strings.UploadSampleExcel`, `De.Text = Strings.DelaySettings`, `materialLabel3.Text = Strings.Wait`, `materialLabel5.Text = Strings.secondsafterevery`, `materialLabel6.Text = Strings.GroupJoin`, `materialLabel7.Text = Strings.secondsbeforeeveryGroupJoin`, `gridStatus.Columns[0].HeaderText = Strings.ChatName`.
Kept: all other lines (Text, materialLabel9/4/8/2, label5/7, btnInitWA, btnSTart, materialButton2/3, gridTargetsGroup header, label8). Changed: the two gridStatus header lines (see Log).

## ManageAccounts

| Control | Old | New |
|---|---|---|
| materialButton1 ("Add account") | 566,36 240x36; Type Text (sat on the navy header) | 627,80 170x40; Type Contained (navy, white text); Segoe UI 9.5 bold; Anchor Top/Right (unchanged) |
| materialCard1 (grid card) | 17,98 779x388 | 16,132 781x348; Anchor unchanged |
| dataGridView1 | 751x360; RowTemplate 24; GridColor ControlDarkDark; default font | 753x320; RowTemplate 40; GridColor (225,225,225); Segoe UI 9.5; CellPainting added |
| Settings / Delete / Load columns (2, 3, 4) | default button look; Column2 (Delete) background Silver | Outlined navy buttons drawn by `ToolStyle.PaintOutlinedButton` (white fill, 1 px navy border, navy text). Click handlers unchanged. |
| Column headers | "Account Name" (Strings.AccountName); "IsDefault"; "Setting(s)"; "Delete"; "Load" (English value is "Load ??" in English.json) | "Account name"; "Default"; "Settings"; "Delete"; "Load" |
| Cell texts (loadData) | Strings.Setting, Strings.Delete, Strings.Load | "Settings", "Delete", "Load" (fixes "Load ??") |
| label1 (note at bottom) | 17,504; default font; default colour | 16,502; Segoe UI 9.5; muted (96,96,96); text unchanged |
| contextMenuStrip1 item | "Set as Primary Account" (Strings.SetasDefaultAccount) | "Set as default account" (matches the "Default" column and the note) |
| base.MinimumSize | none | 640 x 460 (new). ClientSize 813 x 538 unchanged. |

## Verification done (not a full app run)

- Rendered the real MaterialSkin 2.3.1 controls and the icon resources from `bin\Release\net48\YajesPlus.exe` in Windows PowerShell (GDI `DrawToBitmap`). Checked the buttons and the layouts at 1000x560, 960x560 and 1400x900 (anchors), and the ManageAccounts layout at 813x538.
- Clipping cause for "IMPORT CONTACTS": "Import contacts (Excel)" in a 217 px MaterialButton wraps to two lines (uppercase), so the top line clips. At 302 px it fits on one line. Verified.
- STOP at 36 px looked fine in the render. It now uses 40 px height and Segoe UI 9.5 bold. The 48 px icon is scaled by MaterialButton, so it does not overflow.
- API names checked by reflection: `DataGridViewColumn.AutoSizeMode` (DataGridViewAutoSizeColumnMode.None), `DataGridView.AutoSizeColumnsMode` (Fill), `TextRenderer.DrawText(IDeviceContext, string, Font, Rectangle, Color, TextFormatFlags)`, `DataGridViewCellPaintingEventArgs.PaintBackground(Rectangle, bool)`, `MaterialButton` `Type` / `HighEmphasis` / `UseAccentColor` / `Icon` / `Font`.
- Every changed C# region was re-read for braces, semicolons and usings.

## Known gaps and for the lead

1. Not built. Please build and check GroupsJoiner and ManageAccounts at 1024x600 and 1400x900.
2. Localisation: the new texts are hard-coded English (step titles, "Import from Excel", pacing labels, "links loaded", ManageAccounts headers, buttons and the context menu item). `languages\*.json` were not edited, so other languages show English for these labels.
3. `languages\English.json` value for "Load" is "Load ??". This window no longer uses it. Other windows may still show it. The owner of the language files should fix it.
4. The three big step circles (pictureBox2/3/4) are hidden, not deleted. The numbers are now in the titles. Delete them if you prefer.
5. The "Status" value labels are left-anchored and auto-sized, so long status texts (e.g. "Error Click on Start button again") extend to the right. At 960 px the longest one may touch the card edge.
6. The MaterialButton `Image` properties on Start, Pause and Stop are ignored by MaterialButton's painting (checked in the render). They were left as they were.
7. Global instructions ask for `AGENTS.md` to be updated. I did not edit it, because my file list was limited to the files above.
