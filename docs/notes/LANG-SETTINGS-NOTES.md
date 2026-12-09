# Language and Settings notes (Yajes Plus)

Scope: `languages\` folder, language code in `HelloWhats\Strings.cs`, the top-bar language dropdown in `HelloWhats\WaSenderForm.cs`, and the Language row in `HelloWhats\GeneralSettings.cs`.
No other `.cs` file was edited. `dotnet build` was not run (the lead builds).

## Result

- Languages are English and Arabic only.
- The language is chosen in Settings, on a new first tab "General". The top bar no longer has a language dropdown.
- A language change takes effect after restart (same as before).

## Files changed

| File | Change |
|---|---|
| `languages\Arabic.json` | New. Byte-for-byte copy of `C:\Program Files (x86)\Yajes\Yajes\languages\Arabic.json` (SHA-256 `78A78F2144A8184C2752944060D5E0F9C47A43CA4CA3B7675B7FCBED17D97D3C`). |
| `languages\English.json` | Unchanged. |
| `languages-archive\Portuguese.json` | Moved from `languages\`. Not edited, not deleted. |
| `languages-archive\Spanish.json` | Moved from `languages\`. Not edited, not deleted. |
| `HelloWhats\Strings.cs` | Language map, RTL check, and loader (see below). |
| `HelloWhats\WaSenderForm.cs` | Top-bar dropdown removed, language read from settings (see below). |
| `HelloWhats\GeneralSettings.cs` | Language row, new General tab, load and save of `selectedLanguage` (see below). |

### Strings.cs

- Line 27: removed `Allow_Users_to_Change_Language`. It only controlled the top-bar dropdown.
- Lines 1345-1352, `getLanguage`: only `Arabic => "Arabic"`. Default is now `_ => "English"` (was `_ => "Portuguese"` plus 24 other languages).
- Lines 1354-1357, new `NormalizeLanguage(string)`: returns `"Arabic"` for `"Arabic"`, otherwise `"English"`.
- Lines 1359-1367, `IsRTL`: only `"Arabic" => true`. Hebrew and Urdu removed.
- Lines 1438-1439, `LoadLanguageJson`: the name is normalized before the file is opened. A saved `Portuguese` or `Spanish` now starts in English instead of crashing. Keys are not renamed.

### WaSenderForm.cs

- Designer: removed the `comboBox1` field, its creation, its property block with the `SelectedIndexChanged` hook, and its `Controls.Add`. The original lines were 383, 5165, 7669-7676, and 7840.
- Constructor, line 647: removed the `Allow_Users_to_Change_Language` check that hid `comboBox1`.
- `init()`, lines 1902-1913: removed `SetLanguagesDropdown()` and `comboBox1.SelectedText = ...`. `Strings.ApplyRTL(this)` is kept.
- Removed `SetLanguagesDropdown()`. It listed `languages\*.json` into the top-bar combo.
- `getSelectedLanguage()`, line 1952: `Strings.selectedLanguage` is set through `Strings.NormalizeLanguage(...)`.
- Removed `comboBox1_SelectedIndexChanged`. The language is now saved from Settings.
- `checkForInternalUpdate()`, line 1216: added `generalSettingsModel = Config.GetSettings() ?? generalSettingsModel;` just before the update writes the model. Without it, a background update could write back an older model and revert a language saved from Settings during the download. Nothing else in the update logic changed.

### GeneralSettings.cs

- Fields, lines 95-101: `tabPage5`, `materialCard5`, `materialLabel4`, `materialComboBox3`.
- `getData()`, lines 162-167: the new combo is filled with exactly two items, "English" and "Arabic".
- `getData()`, line 204: the combo shows `Strings.NormalizeLanguage(generalSettingsModel.selectedLanguage)`.
- `saveSettings()`, lines 239-244: stores the combo value in `generalSettingsModel.selectedLanguage`. Shows `Strings.LanguageIsSet` ("Please restart") when the language differs from the running one, otherwise `Strings.SettingsSavedSuccessfully`. The rest of the save is unchanged.
- Designer: new first tab "General" (`tabPage5`, added first to `materialTabControl1`, lines 695 and 709-716). Its card (lines 749-795) holds a heading "General", a note "Choose the language for the app.", the label "Language", the combo (24,108, width 556), and a note "Restart the app after you change the language." Layout follows the Browser tab.
- Designer creation, suspend, and resume lines: 643, 648, 664-665, 676, 681, 1160, 1168-1169.

## What the user will see

- Top bar: the language dropdown is gone.
- Settings: first tab "General" shows "Language" with a combo containing English and Arabic. The Browser, Sending, Google Maps, and Advanced tabs are unchanged.
- Save after a language change: "Language Is Set. Please Restart the Software". Save without a change: "Settings saved successfully".
- After restart with Arabic: the main window loads `Arabic.json` and switches to right-to-left, as the app already did for RTL. The Settings window and other windows stay left-to-right with their existing English text.
- An install that saved Portuguese or Spanish starts in English and does not crash.

## Validation

- `ConvertFrom-Json` (UTF-8):
  - `languages\English.json`: PARSE OK, 630 entries, CRLF, no BOM.
  - `languages\Arabic.json`: PARSE OK, 630 entries, same key set as English (0 missing, 0 extra), CRLF, no BOM. Valid UTF-8 with no replacement characters. Arabic text confirmed (`Save` = حفظ).
  - `languages-archive\Portuguese.json`: PARSE OK, 627 entries, unchanged.
  - `languages-archive\Spanish.json`: PARSE OK, 627 entries, unchanged.
- The three `.cs` files: braces and parentheses balanced, CRLF line endings only.
- Search: no remaining references to `comboBox1` in WaSenderForm, `SetLanguagesDropdown`, `Allow_Users_to_Change_Language`, or Hebrew/Urdu in `HelloWhats`.

## Not done, or for the lead

1. `HelloWhats.Model\LanguagesEnum.cs` still has 26 members. It is outside my allowed files. Nothing else uses those members. Trimming it to `Arabic` and `English` is safe, because Strings.cs uses only `LanguagesEnum.Arabic` and `LanguagesEnum.English`.
2. `languages\Arabic.json` has `AppName` = `WA Sender` (old brand). No code reads that key, so it is never shown. Left as copied. Change it to `Yajes Plus` if you want the file fully rebranded.
3. The packages still include Portuguese and Spanish: `D:\autos\bot\rebrand\Installer\YajesPlus-1.0.0.msi` and `D:\autos\bot\rebrand\Release\YajesPlus-1.0.0.zip` (binary files). Rebuild them so they ship only `English.json` and `Arabic.json`.
4. `bin\Release\net48\languages\` still has stale `Portuguese.json` and `Spanish.json` from earlier builds. They are unused. Not deleted (outside scope).
5. `Arabic.json` must ship with the app. If it is missing and the user chose Arabic, startup throws, because the loader has no file fallback (same as before for any missing language file).
6. `LANG-NOTES.md` is outdated: it says Portuguese and Spanish are present. `UX-NOTES-settings.md` lists four Settings tabs; there are now five.
7. Only the main window switches to right-to-left, as before (only `WaSenderForm.init` calls `Strings.ApplyRTL`). Other windows keep their hard-coded English text.
8. Restart is still required after a language change (existing behavior).
