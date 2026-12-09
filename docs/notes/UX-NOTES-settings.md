# Settings and Accounts UX notes

Scope: Settings (GeneralSettings), per-account proxy (AccountSettings), and Add account (AddAccount).
No handler, file path, URL, license code, or save logic was changed. `dotnet build` was not run (lead builds).

## Files changed

| File | Change |
|---|---|
| `HelloWhats\UI\SettingsStyle.cs` (new) | Shared look: navy primary button (`#1F3A5F`, white text), outlined and secondary buttons, section heading and helper-note labels, 16 px edge margin constant. |
| `HelloWhats\GeneralSettings.cs` | Tabs renamed and regrouped into 4 plain-language tabs with section headings. One bottom action bar (Save navy, Cancel). Designer layout rewritten; `using HelloWhats.UI;` added. Removed the three per-tab Save buttons and their handlers. Added `btnCancel_Click` (closes the form). |
| `HelloWhats\AccountSettings.cs` | Single-tab layout removed; fields on the form with heading, note, plain labels, Test connection, navy Save, Cancel. Handler `materialButton1_Click` renamed to `btnSave_Click` (same logic). Added `btnCancel_Click`. |
| `HelloWhats\AddAccount.cs` | Layout rewritten: heading, phone-scan explanation, plain name hint, navy "Add account", Cancel. Handler `materialButton1_Click` renamed to `btnAdd_Click` (same logic). Added `btnCancel_Click`. |

## GeneralSettings: controls and text

Tabs (order: Browser, Sending, Google Maps, Advanced)

| Control | Old text | New text |
|---|---|---|
| tabPage1 | General | Browser |
| tabPage2 | Message Sending | Sending |
| tabPage3 | Google Map Extractor | Google Maps |
| tabPage4 (new) | - | Advanced (holds the former General maintenance card) |

Browser tab

| Control | Old text | New text |
|---|---|---|
| Heading (new) | - | Browser |
| Note (new) | - | Choose how the bot opens WhatsApp Web. |
| materialLabel1 | Browser | Browser to use |
| txtChromePath (hint) | Chrome Path | Chrome folder (optional) |
| Note (new) | - | Only fill this in if Chrome is installed in a custom folder. |
| materialButton10 | Update Chrome Driver | Update Chrome driver |
| Note (new) | - | Use this if the browser fails to open. It downloads the driver that matches your Chrome. |
| btnSave (card "Save" removed, now bottom bar) | Save | Save (navy, bottom bar) |

Sending tab

| Control | Old text | New text |
|---|---|---|
| Heading (new) | - | Sending |
| Note (new) | - | Options applied to every message you send. |
| materialCheckbox3 | Filter Numbers Before Sending Messages | Skip numbers that are not on WhatsApp (checked first) |
| materialCheckbox2 | Ignore link preview while sending message | Turn off link previews in messages |
| Heading (new) | - | Blocked numbers |
| materialButton2 | Block List | Open block list |
| Note (new) | - | Numbers on the block list will not receive messages. |
| materialButton1 (tab Save) | Save | removed (bottom bar Save) |

Google Maps tab

| Control | Old text | New text |
|---|---|---|
| Heading (new) | - | Google Maps extractor |
| Note (new) | - | Settings for collecting business data from Google Maps. |
| materialLabel3 | Google Map UI | Google Maps layout |
| Note (new) | - | Keep the default layout unless the extractor stops finding data. |
| materialLabel2 | Page Scroll Delay | Wait between scrolls (seconds) |
| materialMaskedTextBox1 (hint) | Seconds | Seconds (unchanged) |
| materialButton11 (tab Save) | Save | removed (bottom bar Save) |

Advanced tab

| Control | Old text | New text |
|---|---|---|
| Heading (new) | - | Account |
| Note (new) | - | Use these only when an account gets stuck. |
| materialButton5 | clear sessions | Close all WhatsApp browser windows |
| Note (new) | - | Closes open browser windows. Saved accounts stay, but you may need to scan the QR code again. |
| Heading (new) | - | Cleanup |
| materialButton3 | Clear Profile Cache | Clear browser profile files |
| materialButton4 | Clear BOT Cache | Clear app cache files |
| Note (new) | - | Deleting profile files may mean scanning the QR code again. |
| Heading (new) | - | Updates |
| materialButton7 | About (moved from form level into this tab) | About (unchanged text, Outlined) |
| materialButton6 | Check for Internal Update (still hidden, unchanged) | Check for internal update (hidden, unchanged) |

Bottom action bar (form level)

| Control | Old | New |
|---|---|---|
| btnSave | Save (contained, inside Browser card) | Save, navy primary, 116x36, right-anchored, 16 px from right and bottom |
| btnCancel (new) | - | Cancel, secondary (white, navy border), 16 px gap from Save |

Form size is now 668x600. Tab area is 16 px from the edges, bottom bar ends 16 px above the bottom edge, so nothing is clipped at 1016x759.

## AccountSettings (per-account proxy)

| Control | Old text | New text |
|---|---|---|
| Window title | Account Settings - {name} | Proxy settings - {name} |
| Tab "Proxy" | Proxy | removed (fields now sit on the form under a heading) |
| Heading (new) | - | Proxy for this account |
| Note (new) | - | Optional. Turn this on only if your provider gave you proxy details. Leave it off for a normal connection. |
| materialCheckbox1 | Apply this proxy to selected account | Use this proxy for this account |
| materialTextBox21 (hint) | Proxy Server * | Proxy address (required) |
| materialTextBox22 (hint) | Port * | Port (required) |
| materialTextBox23 (hint) | User Name | User name (optional) |
| materialTextBox24 (hint) | Password | Password (optional) |
| materialButton2 | Test Connection | Test connection (outlined, bottom left) |
| materialButton1 (now btnSave) | Save | Save (navy primary, bottom bar) |
| btnCancel (new) | - | Cancel (secondary) |

## AddAccount (Add account dialog)

| Control | Old text | New text |
|---|---|---|
| Heading (new) | - | Add a WhatsApp account |
| Note (new) | - | Give the account a name you will recognise. After you click Add account, WhatsApp Web opens. Scan the QR code with WhatsApp on your phone (Settings > Linked devices > Link a device). |
| materialTextBox21 (hint) | Account Name | Account name (for example: Sales 1) |
| materialButton1 (now btnAdd) | Add | Add account (navy primary) |
| btnCancel (new) | - | Cancel (secondary) |

Window title (`Strings.AddNewAccount`) is unchanged.

## Not done in this pass, and why

1. **Connected WhatsApp accounts list (Accounts screen) is NOT changed.** That screen is `HelloWhats\ManageAccounts.cs`, outside my allowed files. Proposed changes for its owner:
   - Heading "Connected WhatsApp accounts", with a Status column showing "Connected" or "Not connected".
   - Button `materialButton1`: "Add New Account" (Text type) becomes "Add account" (navy primary, see `SettingsStyle.PrimaryButton`).
   - Explanation label `label1`: "Note : Right Click to any account to sent it as primary" becomes "Right-click an account to make it your main account. Each new account needs a phone scan (QR code)."
   - Column headers: "SesionName" → "Account name", "IsDefault" → "Main", "Settings" → "Proxy", "Load" → "Open".
   - Context menu item "Mark as Default Account" → "Make main account".
2. **Language files.** `languages\*.json` were not edited. The new labels are hard-coded English (existing labels that were not changed still use `Strings.*`). Spanish and Portuguese users will see English on these changed labels until the keys are added to the JSON files.
3. **Save behaviour.** Settings now save through one Save button, which runs the same `saveSettings()` as before. Previously each tab had its own Save, which all ran the same method.
4. **Not built.** `dotnet build` was not run. The lead should build and look at the Settings, AccountSettings, and AddAccount windows at 1016x759.
