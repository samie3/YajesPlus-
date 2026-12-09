# Settings and Accounts dialogs: UX pass notes

Scope: GeneralSettings, AccountSettings, AddAccount, ManageAccounts (WinForms, net48) and `HelloWhats\UI\SettingsStyle.cs`.
Restyle and re-layout only. No handler names or logic, saved-setting keys, file paths, URLs, data bindings, constructor signatures or public methods were changed. No language keys were added or changed.
Originals before this pass: `C:\Users\2ww\AppData\Local\Temp\opencode\settings-ux\backup\` (the four dialog files).

## 1. Files changed

| File | What changed |
|---|---|
| `HelloWhats\UI\SettingsStyle.cs` | Rewritten as helpers on `Theme` (see section 7). No new file was added. |
| `HelloWhats\GeneralSettings.cs` | Fields, `initLanguages`, one line in `getData`, one line in `visibleScrollSettings`, `InitializeComponent` rewritten. |
| `HelloWhats\AccountSettings.cs` | Fields, `initLanguages`, three `ForeColor` lines in `testConnection`, `InitializeComponent` rewritten. |
| `HelloWhats\AddAccount.cs` | Fields, `initLanguages`, `InitializeComponent` rewritten. |
| `HelloWhats\ManageAccounts.cs` | Fields, `initLanguage`, `InitializeComponent` rewritten. |
| `UX-SETTINGS-NOTES.md` | This file. |

Not touched: `UI\Theme.cs`, `UI\ToolStyle.cs`, `WaSenderForm.cs`, `Browser*.cs`, `LicenseControl.cs`, `LicenseConstants.cs`, `ActivateOnline.cs`, `FrmSplash.cs`, `LicenseGate.cs`, `ComputerDataControl.cs`, `languages\*.json`.

## 2. Shared layout rules (all four dialogs)

- Heading: `Theme.HeadingFont`, navy. One muted sentence under it: `Theme.BodyFont`, `Theme.InkMuted`.
- Cards: `Theme.CreateCard` (white, `Theme.Border`), 16 px inner padding, 16 px between cards.
- Field labels sit above their control (`Theme.BodyBoldFont`, `Theme.Ink`). Help text sits under the control (`Theme.SmallFont`, `Theme.InkMuted`).
- Buttons: `Theme.StylePrimary` / `StyleSecondary` / `StyleDanger` on plain `System.Windows.Forms.Button`.
- Bottom bar: white footer, 1 px top border, 64 px tall. Primary (Save / Add account) on the right, Cancel (secondary) to its left.
- `AutoScaleMode = None` on all four dialogs. The old `AutoScaleDimensions` (6x13 and 8x16) did not match the runtime Segoe UI 9 form font, so WinForms would have rescaled the controls.
- MaterialForm header is 64 px (status strip 24 + action bar 40). Content starts at y=64. GeneralSettings had `Padding(2, 52, 2, 2)`, which I removed (it would have run under the header).
- Canvas (`Theme.Canvas`) background panel at y=64 behind the content in AccountSettings, AddAccount and ManageAccounts. GeneralSettings uses Canvas tab pages.

## 3. GeneralSettings (760 x 580, was 668 x 600)

Window title: "General Settings" (`Strings.GeneralSettings`) -> "Settings".

Tabs: `MaterialTabControl` + `MaterialTabSelector` -> `System.Windows.Forms.TabControl`, owner-drawn by `SettingsStyle.StyleTabs` (152 x 44 tabs; selected = navy bold text + 3 px navy underline). `materialTabSelector1` removed. Order unchanged: General, Browser, Sending, Google Maps, Advanced.

| Tab | Heading (new) | Sentence (unchanged) | Cards and controls |
|---|---|---|---|
| General | General | Choose the language for the app. | Card: label "Language", combo (English, Arabic; same binding), help "Restart the app to apply the new language." |
| Browser | Browser | Choose how the bot opens WhatsApp Web. | Card: label "Browser to use" + combo (`materialComboBox1`); label "Chrome folder (optional)" + textbox (`txtChromePath`) + help "Only fill this in if Chrome is installed in a custom folder."  Card: "Update Chrome driver" button + help "Use this if the browser fails to open. It downloads the driver that matches your Chrome." |
| Sending | Sending | Options applied to every message you send. | Card: checkbox "Skip numbers that are not on WhatsApp (checked first)", checkbox "Turn off link previews in messages" (no help text added, to avoid inventing behaviour).  Card: title "Blocked numbers", button "Open block list", help "Numbers on the block list will not receive messages." |
| Google Maps | Google Maps extractor | Settings for collecting business data from Google Maps. | Card: label "Google Maps layout" + combo + "More info" button + help "Keep the default layout unless the extractor stops finding data."  Card (only shown for NEW UI, as before): label "Wait between scrolls (seconds)" + textbox + "More info" + help "Time to wait before the next scroll, so new results can load." |
| Advanced | Advanced | Use these only when an account gets stuck. | Card: "Close all WhatsApp browser windows" + help (unchanged text).  Card: "Clear browser profile files" and "Clear app cache files" (danger outline) + help "Deleting profile files may mean scanning the QR code again."  Card: "About Licence".  "Check for internal update" stays hidden and disabled, as before. |

Bottom bar: "Save" (primary, right, `btnSave_Click` unchanged). "Cancel" (secondary, left of Save, `btnCancel_Click` unchanged). Old layout was Save (left) then Cancel (right); the order is now reversed.

Control type changes (names kept; handlers unchanged):
- `materialCard1`–`materialCard5`: `MaterialCard` -> `Panel` (white card). New cards: `cardBrowserDriver`, `cardBlockList`, `cardMapsScroll`, `cardClearFiles`, `cardAbout`.
- `materialLabel1`–`materialLabel4`: `MaterialLabel` -> `Label`. New: `lblChromeFolder`.
- `materialComboBox1`, `materialComboBox2`, `materialComboBox3`: `MaterialComboBox` -> `ComboBox` (DropDownList, 28 px). DataSource, `SelectedValue` and `SelectedIndexChanged` unchanged.
- `txtChromePath`, `materialMaskedTextBox1`: `MaterialMaskedTextBox` -> `TextBox` (`Text` unchanged). The Hint on `txtChromePath` became `lblChromeFolder`.
- `materialCheckbox2`, `materialCheckbox3`: `MaterialCheckbox` -> `CheckBox`.
- `materialButton2`–`materialButton10`: `MaterialButton` -> `Button`. `materialButton8` and `materialButton9` ("?") -> "More info" (`SettingsStyle.HelpButton`). `materialButton3` and `materialButton4` -> danger style. `materialButton6` still hidden and disabled.
- `btnSave`, `btnCancel`: moved into the footer panel.

Methods changed:
- `initLanguages`: `Text = "Settings"`. `txtChromePath.Hint` replaced by `lblChromeFolder.Text = "Chrome folder (optional)"`. Other lines unchanged.
- `getData`: browser option text "Built In Browser" -> "Built-in browser" (key "2" unchanged).
- `visibleScrollSettings`: added `cardMapsScroll.Visible = isVisible;` (the card now hides as a unit; the three child toggles are kept).
- `InitializeComponent`: rewritten (layout, tabs, footer, wiring). Every original handler is still wired to the same method.
- Unchanged: `saveSettings`, `getData` logic, `init`, all click handlers, `ProductDeActivated`, `EdgeDriverUpdate`, `ChromeDriverUpdate`, constructors.

## 4. AccountSettings (600 x 500)

Window title: "Proxy settings - {account}" (unchanged). Designer default "AccountSettings" -> "Proxy settings" (overwritten at runtime).

Content:
- Heading: "Proxy for this account" (unchanged text, now a heading).
- Sentence: "Optional. Turn this on only if your provider gave you proxy details. Leave it off for a normal connection." -> "Only needed if this account must go through a proxy server. Leave empty otherwise."
- Checkbox "Use this proxy for this account" (text unchanged; still saved as `Proxy_Enabled`).
- Labels above fields: "Proxy address", "Port" (two columns), "Username (optional)", "Password (optional)" (two columns).
- Password is now masked (`UseSystemPasswordChar = true`). It was not masked before.
- "Test connection" (secondary). Status label beside it: muted while testing, green on OK, red on error. Text unchanged.
- Save (primary, right), Cancel (secondary, left).

Control type changes: `materialTextBox21`–`materialTextBox24`: `MaterialTextBox2` -> `TextBox`. `materialCheckbox1`: `MaterialCheckbox` -> `CheckBox`. `materialButton2`, `btnSave`, `btnCancel`: `Button`. `label1`: `Label` (`SettingsStyle.Note`).

Methods changed:
- `initLanguages`: removed the four `Hint` assignments (labels are now static). Other lines unchanged.
- `testConnection`: added `label1.ForeColor` = `Theme.InkMuted` (start), `Theme.Success` (OK), `Theme.Danger` (error). No logic change.
- `InitializeComponent`: rewritten.

## 5. AddAccount (600 x 334)

Window title: "Add New Account" (`Strings.AddNewAccount`) -> "Add account".

Content:
- Heading (new): "Add account". Was "Add a WhatsApp account".
- Sentence: "Give the account a name you will recognise. After you click Add account, WhatsApp Web opens. Scan the QR code with WhatsApp on your phone (Settings > Linked devices > Link a device)." -> "Name this account so you can find it later. Next you will scan one QR code with your phone."
- Label above the field: "Account name (for example: Sales 1)" (was the hint text). `MaxLength = 20` kept.
- Buttons: "Add account" (primary, right; `btnAdd_Click` unchanged) and "Cancel" (secondary, left; `Strings.Cancel`, unchanged handler).

Control type changes: `materialTextBox21`: `MaterialTextBox2` -> `TextBox`. `btnAdd`, `btnCancel`: `Button`.

Methods changed: `initLanguages` (hint removed; `Text = "Add account"`), `InitializeComponent` (rewritten).

## 6. ManageAccounts (760 x 540, was 813 x 538; MinimumSize 640 x 460 unchanged)

Window title: "Connected WhatsApp accounts" (unchanged).

Header:
- Heading (new label `lblTitle`): "Connected WhatsApp accounts".
- Sentence (`label1`): "Right-click an account to make it the default. Each new account needs one phone scan (QR code)." -> "Each account needs one phone scan. Right-click an account to make it the default."
- "Add account" button: `MaterialButton` (contained, icon) -> plain `Button`, primary, 170 x 36, top right, no wrapping. Text unchanged. The add icon was dropped.

Grid card:
- `materialCard1`: `MaterialCard` -> white `Panel` card at (24, 168), 712 x 348, anchored on all sides. `dataGridView1` is docked inside with 16 px padding.
- Grid styling: header bold on white with muted text; rows white with `Theme.NavySoft` selection; grid lines `Theme.Border`; row header hidden; `Theme.BodyFont`.
- The Settings / Delete / Load outlined buttons still use `ToolStyle.PaintOutlinedButton` (navy outline), unchanged.

Column headers and context menu:
- Headers: "SesionName" (designer only; runtime already "Account name") -> "Account name". "IsDefault" (designer only) -> "Default". Column 2 header "" (designer) -> "Delete". "Settings" and "Load" unchanged.
- Context menu: "Mark as Default Account" (designer only; runtime already set) -> "Set as default account".

Methods changed: `initLanguage` (also sets `lblTitle` and `label1`), `InitializeComponent` (rewritten). Click, mouse, row and paint handlers are unchanged.

## 7. SettingsStyle.cs (helpers)

Removed: `Navy`, `NavyHover`, `NavyPressed`, `Muted` constants; `OutlinedButton` (returned MaterialButton). Callers in the four dialogs were all updated.

Kept (same signatures): `Heading(text, x, y, width)`, `Note(text, x, y, width, height)`, `PrimaryButton(text, x, y, width)`, `SecondaryButton(text, x, y, width)`, `HelpButton(x, y)`.

Added: `HeaderHeight`, `FooterHeight`, `CardTitle`, `FieldLabel`, `Help`, `Input`, `DropList`, `CheckOption`, `DangerButton`, `CreatePage`, `CreateFooter`, `StyleTabs` (with private `DrawTab`).

## 8. Not finished / for the lead

1. **Not built or run.** This machine has only the .NET runtime (no SDK or Roslyn compiler); the .NET Framework `csc` is C# 5 and cannot parse these files. I re-read every changed block, checked brace balance (matched in all four files), confirmed every `Theme` and `SettingsStyle` member used exists, confirmed no MaterialSkin control types remain in the four dialogs, and confirmed every handler is still wired.
2. **Title bar colour is probably not navy.** The MaterialForm header is drawn from MaterialSkin's global colour scheme. `WaSenderForm.cs` (around line 771) sets `Utils.SetColorScheme(..., ColorSchemeenum.Green)`, so these dialogs will likely keep a green title bar. Changing that scheme is outside my allowed files.
3. **Single-line text box text centring.** Inputs are 28 px tall with `AutoSize = false`. Check that the text is vertically centred. If it is top-aligned, the fix is in `SettingsStyle.Input` only.
4. **Owner-drawn tabs.** Check the selected underline, the font weight and the 152 px tab width at 760 px.
5. **"Load" column and button** are kept as specified. "Load" is vague for a non-technical user. "Open" would be clearer; that is a one-word change in `initLanguage`, the designer, and `loadData`.
6. **Save, Cancel and About Licence still use `Strings.*`.** In English they read "Save", "Cancel" and "About Licence". In Arabic mode they stay localised, as before. To force English everywhere, replace the `Strings.Save`, `Strings.Cancel` and `Strings.AboutLicence` lines in `initLanguages` (GeneralSettings, AccountSettings, AddAccount) with literals.
7. **Arabic / RTL.** The dialogs are still left-to-right, as before.
8. **Fit check.** The positions are computed, not measured. Please check nothing clips at 760 x 580 (GeneralSettings), 600 x 500 (AccountSettings), 600 x 334 (AddAccount), and 760 x 540 and the 640 x 460 minimum (ManageAccounts).
9. **Google Maps scroll card.** It hides as a whole when the classic UI is selected. Before, only its three controls were hidden.
10. **Sending checkboxes have no help text.** I did not invent behaviour descriptions for them.
