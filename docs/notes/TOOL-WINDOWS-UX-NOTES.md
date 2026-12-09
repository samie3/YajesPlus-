# Tool windows UX notes: Groups Joiner, Get Group Member, Group Finder, Bulk Group Generator

Scope: `HelloWhats\GroupsJoiner.cs`, `HelloWhats\GetGroupMember.cs`, `HelloWhats\GroupFinder.cs`, `HelloWhats\GroupGenerator.cs`, `HelloWhats\UI\ToolStyle.cs` (extended), `HelloWhats\UI\ToolStatus.cs` (new).
Not built (`dotnet build` was NOT run, per the brief). Not rendered. The layout was checked with static scripts (see "Verification"). The lead needs to build and check the four windows visually.

## Files

| File | Change |
|---|---|
| `HelloWhats\UI\ToolStyle.cs` | Added `StyleGrid(DataGridView)`. Existing members (`Navy`, `Muted`, `TitleFont`, `BodyFont`, `BoldFont`, `PaintOutlinedButton`) are unchanged and still used by `ManageAccounts.cs`. |
| `HelloWhats\UI\ToolStatus.cs` (new) | `StyleConnection(Label, InitStatusEnum)` and `StyleRun(Label, CampaignStatusEnum)`. They set the colour (and, for connection, the text) after `AutomationCommon` has run. |
| `HelloWhats\GroupsJoiner.cs` | Designer rewritten (same layout idea). Cards and buttons use `Theme`/`ToolStyle`. Picture boxes 2, 3, 4 deleted. `De` renamed `lblStep2Title`. Status hooks added. One `InitLanguage` line removed. |
| `HelloWhats\GetGroupMember.cs` | Designer rewritten (two step cards). Picture boxes 1, 2 deleted. `InitLanguage` trimmed to Text, Connect button, Status. Status hook added. |
| `HelloWhats\GroupFinder.cs` | Designer rewritten (three step cards). `label2` ("Note") deleted. `initLanguages` trimmed. Progress bar shown only while a search runs. |
| `HelloWhats\GroupGenerator.cs` | Designer rewritten (three step cards plus Log). Picture boxes 2, 3, 4 deleted. `materialCard2` merged into `materialCard1`. `materialLabel1` renamed `lblStep1Title`, `De` renamed `lblStep2Title`. `InitLanguage` trimmed. Status hooks added. |

Not touched: `Theme.cs`, `SettingsStyle.cs`, `WaSenderForm.cs`, `GeneralSettings.cs`, `Browser*.cs`, `MainUC.cs`, `Utils.cs`, and any license/activation/IP file. No handler body changed. Each form keeps its `+=` wiring (verified by count and by method name).

## Shared look (all four)

- Step card: `Theme.CreateCard` (white, 1 px `Theme.Border`). Navy title (`ToolStyle.TitleFont`, 11 bold). One muted line (`ToolStyle.BodyFont`, `ToolStyle.Muted`) on the same row as the title, or under it in the narrow left card.
- Buttons: plain `Button`, 36 px high, Segoe UI Semibold 9.5 (`Theme.ButtonFont`), sentence case. Primary = `Theme.StylePrimary` (navy fill). Secondary = `Theme.StyleSecondary` (outlined navy). Stop = `Theme.StyleDanger` (red outline).
- Status: `ToolStatus.StyleConnection`: Connected = green (`Theme.Success`), Not connected = amber (`Theme.Warning`), Unable/Stopped = red (`Theme.Danger`), Initialising = grey. `ToolStatus.StyleRun`: Running and Completed = green, Paused = amber, Stopped/Error = red, others grey. The text "Connected" and "Not connected" is hard-coded English (see Localisation).
- Grids: `ToolStyle.StyleGrid`: white background, `Theme.Border` grid lines, 30 px fixed header with bold navy text on `Theme.NavySoft`, 26 px rows.
- All four: `AutoScaleMode = None`, explicit `ClientSize`, `Padding = 3, 64, 3, 2` (below the MaterialForm header, which is 64 px). `ProgressBar` at 0, 64 (1000 x 6), hidden by default.
- Tab order follows the reading order. The read-only tick boxes are not tab stops.

## GroupsJoiner

ClientSize **1000 x 560** (unchanged). MinimumSize **960 x 560** (unchanged).

Card positions (before, after). Coordinates are on the form, not inside the card.

| Card | Before | After |
|---|---|---|
| Step 1 links (`materialCard4`) | 16,78 330x466 | 16,80 330x464 |
| Step 2 pacing (`materialCard3`) | 362,78 622x112 | 362,80 622x112 |
| Step 3 connect (`materialCard1`) | 362,200 622x92 | 362,204 622x92 |
| Step 4 start (`materialCard2`) | 362,302 622x92 | 362,308 622x92 |
| Log (`materialCard5`) | 362,404 622x140 | 362,412 622x132 |

Controls (card-relative positions, before → after):

| Control | Before | After |
|---|---|---|
| `lblStep1Title` "1  Import group links" (text unchanged) | 14,10 290x24 | 16,12 298x22, navy title font |
| `lblStep1Note` (new) "Paste links or import an Excel file." | — | 16,36 298x20, muted |
| `materialButton1` "Import from Excel" (text unchanged) | 14,42 302x40, MaterialButton | 16,64 298x36, primary (plain Button) |
| `gridTargetsGroup` | 14,92 302x330 | 16,112 298x304 (StyleGrid) |
| `lblCount` (count) | 14,432, default font | 16,426 40x22, bold, right-aligned |
| `lblLinksLoaded` "links loaded" | 44,434 | 60,426 150x22, muted |
| `lblStep2Title` (was `De`) "2  Pause between messages" (text unchanged) | 14,10 560x24 | 16,12 206x22 |
| `lblStep2Note` (new) "Random pauses keep your account safe." | — | 230,12 336x22, muted |
| `materialCheckbox1` (read-only tick) | 14,42 | 16,46 26x26, not a tab stop |
| `materialLabel3` "Pause" | 48,46 | 48,48 44x22 |
| `txtdelayAfterMessagesFrom` (10) | 96,44 | 96,48 |
| `materialLabel4` "to" | 148,46 | 148,48 |
| `txtdelayAfterMessagesTo` (20) | 172,44 | 172,48 |
| `materialLabel5` "seconds after every" | 224,46 130x18 | 224,48 130x22 |
| `txtdelayAfterMessages` (10) | 358,44 | 358,48 |
| `materialLabel6` "groups" | 410,46 | 410,48 80x22 |
| `materialCheckbox2` (read-only tick) | 14,76 | 16,76 26x26, not a tab stop |
| `materialLabel9` "Wait" | 48,80 | 48,78 44x22 |
| `txtdelayAfterEveryMessageFrom` (4) | 96,78 | 96,78 |
| `materialLabel8` "to" | 148,80 | 148,78 |
| `txtdelayAfterEveryMessageTo` (8) | 172,78 | 172,78 |
| `materialLabel7` "seconds between each group" | 224,80 200x18 | 224,78 200x22 |
| `lblStep3Title` "3  Connect WhatsApp (scan QR code)" (text unchanged) | 14,10 290x24 | 16,12 270x22 |
| `materialLabel2` (muted line) "Connect WhatsApp && scan the QR code with your phone" → "Scan the QR code with your phone." | 228,53 369x18, black | 298,12 268x22, muted |
| `label5` "Status" | 314,14 | 204,44 48x36, muted |
| `lblInitStatus` (value) | 360,14, "Not Initialised" | 256,44 106x36, bold, coloured by `ToolStatus` |
| `btnInitWA` "Click to connect" (text unchanged) | 14,42 200x40, MaterialButton | 16,44 170x36, primary |
| `lblStep4Title` "4  Start" (text unchanged) | 14,10 290x24 | 16,12 72x22 |
| `lblStep4Note` (new) "Press Start. You can pause or stop at any time." | — | 92,12 340x22, muted |
| `btnSTart` (runtime text "Start campaign", from `Strings.Start`) | 14,42 170x40 | 16,44 150x36, primary |
| `materialButton2` "Pause" (runtime `Strings.Pause`) | 194,42 130x40, outlined | 178,44 110x36, secondary |
| `materialButton3` "Stop" (runtime `Strings.Stop`) | 334,42 130x40, outlined navy | 300,44 110x36, danger (red outline) |
| `label7` "Status" | 314,14 | 426,44 46x36, muted |
| `lblRunStatus` (value) | 360,14, "Not Initialised" | 474,44 92x36, bold, coloured by `ToolStatus` |
| `lblPersentage` ("x% Completed") | 482,53 | 444,12 122x22, right-aligned |
| `label8` "Log" (text unchanged) | 14,10 200x24 | 16,12 200x22, navy title font |
| `gridStatus` | 14,42 594x88 | 16,42 590x78 (StyleGrid). Headers: "No", "Group Link", "Status" |
| `pictureBox2`, `pictureBox3`, `pictureBox4` (hidden step numbers) | hidden | deleted (the numbers are in the titles) |

Other changes:
- `InitLanguage`: removed `materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourrmobile`. The step 3 line is now the designer text.
- `ChangeInitStatus` and `ChangeCampStatus`: one line each added after the `AutomationCommon` call (`ToolStatus.StyleConnection` / `ToolStatus.StyleRun`). No state logic changed.
- Button style change: the buttons were MaterialButton (uppercase, Roboto). They are now plain Buttons (sentence case, Segoe UI Semibold). Stop changed from a navy outline to a red outline, per the design rule.

## GetGroupMember (window title "Get Group Member", from `Strings.GetGroupMember`)

ClientSize **800 x 560** (was 1058 x 785). MinimumSize **760 x 560** (new).

| Control | Before | After |
|---|---|---|
| Step 1 card (`materialCard2`) | 17,87 1024x130 | 16,80 768x92 |
| Step 2 card (`materialCard3`) | 17,234 1024x190 | 16,188 768x92 |
| `lblStep1Title` (new) "1  Connect WhatsApp" | — | 16,12 170x22 (in card 1) |
| `materialLabel2` (muted) "Initiate WhatsApp && Scane QR Code from yourr mobile" (runtime: "Initiate WhatsApp && Scane QR Code from your mobile") → "Open WhatsApp on your phone, go to Linked devices and scan the QR code" | 148,33 | 194,12 518x22, muted |
| `btnInitWA` "Click to Initiate" (runtime "Click to connect", text kept from `Strings.ClicktoInitiate`) | 148,67 247x36 | 16,44 170x36, primary |
| `label5` "Status" | 831,56 (card-relative, top right) | 206,44 48x36, muted |
| `lblInitStatus` "Not Initialised" → "Not connected" / "Connected" | 894,56, MS Sans Serif 7.8 | 258,44 114x36, bold, coloured by `ToolStatus` |
| `pictureBox1`, `pictureBox2` (big step images) | visible | deleted |
| `lblStep2Title` (new) "2  Get members" | — | 16,12 170x22 (in card 2) |
| `materialLabel1` (muted) "Open any Group chat && Click button bellow" (runtime: "...below") → "Open a group chat in WhatsApp Web, then press the button below" | 148,29 | 194,12 518x22, muted |
| `materialButton1` "Get Group Members" (runtime "Get Group Member") → "Get group members" | 148,58 424x36, MaterialButton | 16,44 200x36, primary |
| `materialButton2` "Get Community Members" → "Get community members" | 148,122 424x36, MaterialButton | 228,44 220x36, secondary (outlined) |
| `lblFootNote` (new, see below) | — | 16,512 768x22 (form level), muted |

Other changes:
- `InitLanguage` now sets only the window Text (`Strings.GetGroupMember`), the Connect button (`Strings.ClicktoInitiate`), and the "Status" caption. The instruction texts and button texts come from the designer.
- `ChangeInitStatus`: one line added (`ToolStatus.StyleConnection`).
- New footnote, "The members are saved to an Excel file. You choose where to save it." This is new text. It fills the lower part of an 800 x 560 window. Delete it if it is not wanted. It matches `ReturnBack`, which shows the save dialog.

## GroupFinder (window title "Group Finder", from `Strings.GroupFinder`)

ClientSize **1000 x 560** (was 784 x 772). MinimumSize **960 x 560** (new).

Positions are on the form (card positions) and card-relative (children). Before values are the designer's card-relative values.

| Control | Before | After |
|---|---|---|
| `progressBar1` | 0,80 784x12, always visible | 0,64 1000x6, hidden. `startProgressBar` shows it and `stopProgressbar` hides it |
| Step 1 search card (`materialCard1`) | 17,98 750x162 | 16,80 968x92 |
| `lblStep1Title` (new) "1  Search keyword" | — | 16,12 147x22 |
| `label4` (muted, runtime `Strings.ItisrecommendedtotrygenerickeywordsinEnglishsuchas`, text unchanged) | 20,742 (form level) | 163,12 789x22 |
| `lblKeyword` (new) "Keyword" | — | 16,44 56x36 |
| `materialTextBox21` (was MaterialTextBox2 with hint "Group Subject") | 17,22 716x48 | TextBox 76,50 628x24 (caption "Keyword" replaces the hint) |
| `materialButton1` "Start" (runtime "Start campaign") → "Search" (runtime `Strings.Search`) | 17,98 356x36, MaterialButton | 716,44 120x36, primary |
| `materialButton2` "Stop" | 398,98 335x36, MaterialButton | 844,44 108x36, danger |
| Step 2 results card (`materialCard2`) | 17,289 750x337 | 16,188 968x248 |
| `lblStep2Title` (new) "2  Results" | — | 16,12 88x22 |
| `label3` (muted, runtime `Strings.Thissoftwaredoesnothaveitsowngroupdatabase`, text unchanged) | 20,717 (form level) | 104,12 848x22 |
| `dataGridView1` columns "Group Name" (`Strings.GroupName`) and "Link" (`Strings.GroupLink`) → "Group name" and "Link" | 17,17 716x303, default headers | 16,44 936x162, StyleGrid, columns fill 35% / 65% |
| `label1` (count "0") | 17,651 (form level) | 16,214 40x22, bold, right-aligned |
| `lblFoundCaption` (new) "groups found" | — | 60,214 160x22, muted |
| Step 3 card (`materialCard3`, new card) | — | 16,452 968x92 |
| `lblStep3Title` (new) "3  Save or join" | — | 16,12 118x22 |
| `lblStep3Note` (new) "Save the list to an Excel file, or send it to Groups Joiner to join the groups." | — | 134,12 818x22, muted |
| `materialButton4` "Export" → "Save to Excel" | 151,645 304x36 (form level), MaterialButton | 16,44 150x36, secondary |
| `materialButton3` "Import In Group Joiner" → "Send to Groups Joiner" | 463,645 304x36 (form level), MaterialButton | 178,44 190x36, secondary |
| `label2` "Note" | 20,697 | deleted (the two notes are shown in cards 1 and 2) |
| `label4` / `label3` text | Strings (unchanged) | Strings (unchanged) |

Other changes:
- `initLanguages`: removed the Hint/HelperText lines (TextBox has no hint), the header and button overrides, and the `label2` line. Kept Text, `materialButton2` ("Stop"), `label3`, `label4`. `materialButton1` now uses `Strings.Search`.
- `startProgressBar` / `stopProgressbar`: one `Show()` / `Hide()` line added.
- Columns: "Members" and "Status" from the brief are NOT added (see "Not done").

## GroupGenerator (window title "Bulk Group Generator", from `Strings.BulkGroupGenerator`)

ClientSize **1000 x 560** (was 1096 x 713). MinimumSize **960 x 560** (new). Base class `MyMaterialPopOp` is unchanged (Escape still closes the window).

| Control | Before | After |
|---|---|---|
| Step 1 card (`materialCard4`, was "Group Name Settings") | 13,92 293x595 | 16,80 330x464 |
| `lblStep1Title` (was `materialLabel1`, "Group Name Settings") → "1  Group names and numbers" | 93,33 (card-relative) | 16,12 298x22 |
| `lblStep1Note` (new) "Name = text before + number + text after." | — | 16,36 298x20, muted |
| Caption `lblNamePrefix` (new) "Text before the number" | — | 16,72 298x18 |
| `materialTextBox21` (was hint "Group Name Prefix") | 13,90 267x48 | 16,92 298x24 TextBox |
| Caption `lblNumberStep` (new) "Number step (1 gives 1, 2, 3, ...)" | — | 16,138 298x18 |
| `materialTextBox22` (was hint "Increment", text "1") | 13,154 267x48 | 16,158 298x24 TextBox |
| Caption `lblNameSuffix` (new) "Text after the number (optional)" | — | 16,204 298x18 |
| `materialTextBox23` (was hint "Group Name Suffix") | 13,220 267x48 | 16,224 298x24 TextBox |
| Caption `lblNumberToAdd` (new) "Number to add to each group" | — | 16,270 298x18 |
| `materialTextBox24` (was hint "Default Number Add") | 13,285 267x48 | 16,290 298x24 TextBox |
| Caption `lblGroupTotal` (new) "How many groups to create" | — | 16,336 298x18 |
| `materialTextBox25` (was hint "Generate Total  Groups", text "10") | 13,349 267x48 | 16,356 298x24 TextBox |
| `materialButton1` "Validate" → "Check fields" | 13,426 267x29, MaterialButton | 16,408 140x36, secondary |
| `pictureBox4` (big "1" image) | visible | deleted |
| Step 2 card (`materialCard3`, was "Delay Settings") | 326,92 758x106 | 362,80 622x112 |
| `lblStep2Title` (was `De`, "Delay Settings" → runtime "Pause between messages") → "2  Settings" | 103,11 (card-relative, Roboto 14) | 16,12 94x22 |
| `lblStep2Note` (new) "Waits keep your account safe while groups are created." | — | 110,12 456x22, muted |
| `materialCheckbox1` (read-only tick, row 1) | 99,33 35x37 | 16,46 26x26, not a tab stop |
| `materialLabel3` "Wait" (runtime) → "Pause" | 132,43 | 48,48 44x22 |
| `txtdelayAfterMessagesFrom` (10) | 182,39 34x20 | 96,48 44x22 |
| `materialLabel4` "to" | 222,39 | 148,48 20x22 |
| `txtdelayAfterMessagesTo` (20) | 255,39 | 172,48 44x22 |
| `materialLabel5` "seconds after every " (runtime) → "seconds after every" | 294,41 | 224,48 130x22 |
| `txtdelayAfterMessages` (10) | 436,39 34x20 | 358,48 44x22 |
| `materialLabel6` "Group Create" (runtime) → "groups" | 476,41 | 410,48 80x22 |
| `materialCheckbox2` (read-only tick, row 2) | 99,67 35x37 | 16,76 26x26, not a tab stop |
| `materialLabel9` "Wait" (text unchanged) | 132,76 | 48,78 44x22 |
| `txtdelayAfterEveryMessageFrom` (1) | 182,72 34x20 | 96,78 44x22 |
| `materialLabel8` "to" | 222,72 | 148,78 20x22 |
| `txtdelayAfterEveryMessageTo` (10) | 255,72 34x20 | 172,78 44x22 |
| `materialLabel7` "seconds before every Group Create" (runtime) → "seconds between each group" | 294,75 | 224,78 200x22 |
| Step 3 card (`materialCard1`, now holds connect + create; `materialCard2` removed) | 326,220 758x106 (connect) and 326,348 758x60 (start) | 362,204 622x136 |
| `lblStep3Title` (new) "3  Create" | — | 16,12 82x22 |
| `lblStep3Note` (new) "Connect WhatsApp first, then press Create groups." | — | 98,12 468x22, muted |
| `btnInitWA` "Click to Initiate" (runtime "Click to connect") | 111,54 242x29, MaterialButton | 16,44 170x36, secondary |
| `label5` "Status" | 613,46 (card-relative) | 204,44 48x36, muted |
| `lblInitStatus` "Not Initialised" → "Not connected" / "Connected" | 660,46 | 256,44 106x36, bold, coloured by `ToolStatus` |
| `materialLabel2` "Initiate WhatsApp && Scane QR Code from yourr mobile" | 111,27 | deleted (replaced by `lblStep3Note`) |
| `pictureBox3` (big "3" image) | visible | deleted |
| `btnSTart` "Start" (runtime "Start campaign") → "Create groups" | 106,16 247x29, MaterialButton | 16,88 170x36, primary |
| `label7` "Status" | 613,15 | 204,88 48x36, muted |
| `lblRunStatus` "Not Initialised" → "Not Started" | 660,15 | 256,88 106x36, bold, coloured by `ToolStatus` |
| `lblPersentage` ("x% Completed") | 619,43 | 376,96 150x22 |
| Log card (`materialCard5`) | 326,430 754x251 | 362,352 622x192 |
| `label8` "Log" (text unchanged) | 21,11 | 16,12 200x22, navy title font |
| `gridStatus` | 16,37 720x201 | 16,42 590x138 (StyleGrid). Headers: "#", "Group name" (was `Strings.GroupName`, "ChatName" in the designer), "Status" |

Other changes:
- `InitLanguage` now sets: Text, `materialLabel9` ("Wait", unchanged), `btnInitWA` (`Strings.ClicktoInitiate`), grid header 2 (`Strings.Status`), `label5`/`label7` ("Status"), `label8` ("Log"). Removed the hint lines (TextBox has no hint) and the overrides for `De`, `materialLabel1/2/3/5/6/7`, `materialButton1`, `btnSTart`, and grid header 1.
- `ChangeInitStatus` and `ChangeCampStatus`: one line each added (`ToolStatus.StyleConnection` / `ToolStatus.StyleRun`).
- `materialTextBox21` to `25` are now plain TextBox (same names, `.Text` unchanged). `SetFocusIfEmpty(TextBox)` and all existing reads still compile against them.

## Not done, and why (for the lead)

1. **GroupGenerator: Pause and Stop buttons are NOT added.** The brief asks for them, but this form has no pause or stop logic. `worker_DoWork` has no cancellation check, and nothing sets `CampaignStatusEnum.Paused`. Adding the buttons would be a functional change, which was out of scope. Either add the logic (worker checks a flag between groups), or drop the buttons from the brief. A button with no effect is worse than no button.
2. **GroupGenerator: "Import from Excel" is NOT added.** The brief's step 1 mentions it, but this form has never had an Excel import. The step 1 card has the five fields only.
3. **GroupFinder: "Members" and "Status" columns are NOT added.** The scrapers only return the group name and link (`dataGridView1` gets two cells per row). Adding the columns now would leave them empty. Add them when a source returns a member count.
4. **Localisation.** The new English labels are hard-coded (see the tables). Portuguese and Spanish users will see English on these labels. Strings-based labels still in use: Status, Log, Click to connect, Search, Stop, Pause, Wait, window titles, "Start campaign", "Group Link" (GroupsJoiner), and the two GroupFinder note lines (`label3`, `label4`). Language files were not edited (not in scope).
5. **"Connected" / "Not connected" / "Not Started"** are set in code (`ToolStatus`), so they are English-only.
6. **GroupGenerator "Number to add to each group"** (`materialTextBox24`, passed as `DefaultNumberAdd` to `WAPIHelper/WPPHelper.CreateGroup`). The helper is in an external assembly, so the exact meaning could not be checked here. The label keeps the original meaning ("Default Number Add") without saying it is a phone number. Please check it.
7. **GroupGenerator "Number step (1 gives 1, 2, 3, ...)"** describes the existing behaviour: `num2` starts at the increment and adds it for each group.
8. **GetGroupMember footnote** is new text. Delete it if not wanted.
9. **GroupsJoiner button style changed** from MaterialButton to plain Button (see its section). The look is still navy-filled and outlined, but the text is no longer uppercase. This is a visible change to the reference window, so please look at it.
10. **Status value labels use AutoEllipsis.** If a status is wider than its box, it ends in "..." instead of being cut off. None of the normal states (Connected, Not connected, Not Started, Running, Completed, Paused, Stopped) are wider than their boxes at 1000 px or at the minimum width.
11. **Not built, not rendered, not visually verified.** Please build, then check each window at its ClientSize and at MinimumSize.
12. Project root has no `AGENTS.md`. None was created.

## Verification (static, no build)

- Scripts are in `C:\Users\2ww\AppData\Local\Temp\opencode\tool-ux\` (not in the project): `check-layout.ps1` (bounds inside parent, sibling overlaps, text widths for every label and button measured with GDI at Segoe UI, 96 DPI, and a minimum-width simulation using the Anchor flags), `check-names.ps1` (designer fields declared, every `+=` handler method exists, no duplicate wiring), and `splice.ps1` / `tabs.ps1` / `minwidth.ps1` (the edits).
- `check-layout.ps1` was tested against a synthetic file with a planted out-of-bounds control, an overlap, a clipped label, a button that is too narrow, and a minimum-width overflow. It reported each one. `check-names.ps1` was run on the four forms (no missing field or handler).
- Final results: GroupsJoiner, GetGroupMember, GroupFinder and GroupGenerator all report no outside-parent controls, no overlaps, no clipped text at 1000 px (or 800 px for GetGroupMember), and no overflow at MinimumSize.
- Braces and parentheses balance in all four files and in both helpers. Every designer statement is terminated.
- Line-by-line comparison against the originals (copies in `C:\Users\2ww\AppData\Local\Temp\opencode\tool-ux-backup\`), with the designer method and field declarations excluded: the only differences are the intended ones (status hooks, removed Strings overrides, `using HelloWhats.UI;`, `Show`/`Hide` in GroupFinder). No handler body changed.
- The four forms keep CRLF line endings, UTF-8 without BOM, ASCII-only content, and the original final-newline state. `ToolStyle.cs` keeps its LF line endings. `ToolStatus.cs` is new and uses LF to match it.
