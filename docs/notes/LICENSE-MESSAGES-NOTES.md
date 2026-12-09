# Yajes Plus - activation messages and flow: change notes

Scope: only the five files assigned to this change. Nothing was built or run (per instruction). Each C# edit was checked by reading the surrounding code, types, usings and braces. Line numbers are the current ones, after the edits.

## Decision logic (unchanged)

- Valid = `LicenseGate.IsValid(reply)`. The key `LicencaValida` must hold the boolean `true`.
- The only code that sets `FrmSplash.CompletadoSucc = true` is still the existing valid-license paths: the ActivateOnline valid branch and the FrmSplash license-file check.
- Closing the activation dialog without a valid license (X, Esc, or while a request is running) leaves `CompletadoSucc` false. `Program.cs:32` then shows "Activation cancelled" and the app exits, as before.
- No license key was added, generated or hardcoded. No MethodoInfo call, server URL or product id was touched.

## Outcome after the change

| Outcome | Dialog | Text on the form | Result |
|---|---|---|---|
| Valid key | Closes with OK | none | Main window opens |
| Server down or empty reply | Stays open; Confirm enabled again | "The license server is not responding. Please try again later or contact support." | Not valid; app stays closed until the user closes the dialog |
| Key rejected or any other not-valid reply | Stays open; Confirm enabled again | "This license key is not valid. Check the key and try again." | Not valid; same as above |
| User closes the dialog | Closes | none | "Activation cancelled" and exit (same as before) |

## HelloWhats\LicenseControl.cs

| Line | Method | Old behavior | New behavior |
|---|---|---|---|
| 13 | field `LastError` | did not exist | `public static string LastError = "";` |
| 68 | `CheckLicense` | no reset | `LastError = "";` at the start of every call |
| 83-86 | `CheckLicense` | empty response body was not checked | If the raw body is empty or whitespace: `LastError = "server_no_reply";`. The return value is unchanged (`MakeFalse("false1")`). |
| 111 | `CheckLicense` catch | `return MakeFalse("false3");` | `LastError = "server_unreachable";` added before the same return |

The return values at lines 103, 106 and 112 are unchanged. No other method changed (`CheckLicenseFile`, `CreateRequest`, `CheckActivationServer`, `GetHWID`, `MakeResult`, `MakeFalse`).

Note: the outage you saw (curl error 52, connection closed with no response) reaches .NET as a WebException. It takes the catch path and reports `server_unreachable`. `server_no_reply` covers an HTTP 200 with an empty body.

## HelloWhats\ActivateOnline.cs

| Line | Method / area | Old behavior | New behavior |
|---|---|---|---|
| 30 | const | none | `private const string ConfirmText = "Confirm";` |
| 32 | field | none | `private bool busy;` |
| 60 | field | none | `private Label lblStatus;` |
| 78-82 | `SetLanguage` | Strings.ActivateAppName, ProvideYourActivationKeyHere, PasteInFirstBox (blank at runtime, the key is missing from all language files), Confirm, Clear | English literals: "Activate", "Enter your license key:", "Paste the whole key into the first box.", ConfirmText, "Clear" |
| 142-169 | `materialButton1_Click_1` (Confirm click) | Button disabled and set to "...", then await CheckLicense. Valid: `CompletadoSucc = true`. Exceptions swallowed. Then ALWAYS `DialogResult = OK`, so every failure closed the dialog and the app exited with "Activation cancelled". No guard beyond `Enabled = false`. | Starts with `if (busy) return;`. Same request. Valid: `CompletadoSucc = true; DialogResult = OK; return;` (same as before). Exception: `reply = null`, then the failure path. Failure: `busy = false;` then `ShowActivationError(LicenseControl.LastError)`. The dialog is NOT closed. |
| 171-180 | `ShowActivationError` (new) | none | `server_unreachable` or `server_no_reply` shows the server message. Anything else shows the invalid-key message. Shows `lblStatus`, restores the Confirm text, re-enables the button. |
| 215 | `InitializeComponent` | none | creates `lblStatus` |
| 230 | designer | "Confirmar" | "Confirm" |
| 267 | designer | "Chave De Licença" | "Enter your license key:" |
| 281 | designer | none | `materialCard1.Controls.Add(lblStatus)` |
| 304 | designer | "Limpar" | "Clear" |
| 314 | designer | "Cole na primeira caixa" | "Paste the whole key into the first box." |
| 352-359 | designer | none | `lblStatus`: AutoSize; text colour #B00020 (176,0,32); location (17,226); MaximumSize width 340 (keeps it clear of the Clear button at x=371); TabIndex 25; Text ""; Visible false |
| 369 | designer `Text` | "Ativação Online" | "Activate" |

Unchanged in this file: the `LicenseGate.IsValid` call and its valid path, `Lcontrol`, `Verify`, the public `reply` field, `materialButton1_Click` (Clear), `TextBox_TextChanged`, the key-box logic, `Dispose`.

## HelloWhats\Activate.cs (legacy form; nothing constructs it, so it has no runtime effect today)

| Line | Method | Old | New |
|---|---|---|---|
| 61 | `init` | Strings.ActivateAppName + app name + Strings.SoftwareVersion | "Activate " + app name + " " + Strings.SoftwareVersion |
| 62 | `init` | Strings.YourActivationCodeis ("Your Activation Code is ...") | "Your activation code:" |
| 63 | `init` | Strings.ProvideYourActivationKeyHere ("Provide Your Activation Key Here ...") | "Paste your activation key below:" |
| 64 | `init` | Strings.ActivateNow | "Activate Now" |
| 65 | `init` | Strings.Copy | "Copy" |
| 66 | `init` | Strings.Paste | "Paste" |
| 76 | `init` | Strings.Exit | "Exit" |
| 93 | `btnActivate_Click` | "Activation key is not in valid format." | "The activation key is not in a valid format." |
| 101 | `btnActivate_Click` (purchase code) | Strings.InvalidPurchaseCode + ". " + Strings.DiffrentPurchaseCode, shown as "Invalid Purchase Code. Diffrent Purchase Code" (typo) | "This activation key belongs to a different purchase code." |
| 110 | `btnActivate_Click` (expired) | Strings.InvalidActivationKey | "This activation key has expired." |
| 114 | `btnActivate_Click` (success) | Strings.ActivationSuccessfull, shown as "Activation Successfull" (typo) | "Activation successful." |
| 123 | `btnActivate_Click` (mismatch) | Strings.InvalidActivationKey | "Invalid activation key." |
| 101, 110, 114, 123 | snackbar action | Strings.OK | "OK" |
| 260 | `InitializeComponent` (designer) | "Provide Your Activation Key Here ..." | "Paste your activation key below:" |
| 292 | `InitializeComponent` (designer) | "Your Activation Code is..." | "Your activation code:" |

Logic unchanged: the Base64 check, VerifyActivationCode, the purchase code comparison, the expiry check, the activation code comparison, the branch structure, `Activate_FormClosed`, and Exit.

## HelloWhats.Forms\FrmSplash.cs: no change

Checked. `CompletadoSucc = true` is set only inside `if (licenseTask.Wait(...) && LicenseGate.IsValid(licenseTask.Result))` (lines 26-30). The activation dialog runs at lines 37-39, and nothing sets the flag after it. The exit path is unchanged.

## HelloWhats\LicenseGate.cs: no change

Checked. `IsValid(IDictionary<object, object> result)` (lines 10-17): null is false, and the value must be a `bool` that is `true`. `IsExpired` (lines 19-22): `endDate < now`. Neither was weakened.

## Known issues outside my files (not changed)

1. `languages\English.json`, `Portuguese.json`, `Spanish.json`: the key `PasteInFirstBox` is missing from all three. The old activation screen showed a blank hint because of it. ActivateOnline no longer uses it.
2. `languages\English.json`: `ActivationSuccessfull` = "Activation Successfull" and `DiffrentPurchaseCode` = "Diffrent Purchase Code" are typos. Activate.cs no longer uses them. Fix them in the JSON for hygiene.
3. `HelloWhats\Strings.cs:1343`: `SoftwareVersion = "5.0.7"`, but `HelloWhats.csproj:17` says `<Version>1.0.0</Version>`. The mismatch shows in the Activate.cs title, which is dead code today.
4. `HelloWhats\Activate.cs:74`: fallback activation code `C4E8-DA5B-1FD4-128D-6CAB-1BA1-55CC-EB5D`, shown when `FingerPrint.Value()` throws. It is not a license key, but it is a fixed value in source and part of the activation comparison. Left unchanged. Decide whether to keep it.
5. Dead code: `Activate.cs` (never constructed), `HelloWhats.Classes\TimedLicenseValidator.cs` (never referenced), and `ModernLicenseDialog.cs` (used only by TimedLicenseValidator). `docs\SECURITY-AUDIT.md` already recommends removing them.
6. `HelloWhats\ComputerDataControl.cs:80-98`, `GetMyIP`, uses WebClient with no timeout. It runs inside CheckLicense before the license POST. If ip.dablioweb.com hangs, the "..." state can last up to the ~100 s default. It catches exceptions, so it cannot change the outcome. Suggested fix: HttpWebRequest with an explicit Timeout.
7. `HelloWhats\Program.cs:32` shows "Activation cancelled" without a reason. Optional wording change.
8. Correction to the facts in the brief: CheckLicense's catch returns `MakeFalse("false3")` (key "false3"), not `MakeResult("00.00.00.03","error")`. That result comes from CheckLicenseFile's catch, which is the splash path. The decision is the same (not valid).

## Edge cases

- An HTTP 4xx or 5xx from the server is a WebException, so it reports `server_unreachable` ("not responding"). A 4xx would be more accurate as "not valid", but this follows the spec.
- An exception while parsing a "true" reply (for example, `parts[3]` without a ':') is also reported as `server_unreachable`. This is rare, and the decision is unchanged.
- Closing the dialog while a request runs: the reply is not shown. The app still exits with "Activation cancelled" (fail-closed).

## Localization trade-off

The two activation screens now use English text instead of `languages\*.json` keys. Reason: some JSON values have typos, and one key is missing. Non-English UI languages no longer change these two screens. To restore translations, fix the JSON files and switch the labels back to `Strings.*` keys.

## Verification

- Not built and not run, per instruction. The lead should run `dotnet build HelloWhats.csproj`.
- Manual checks to run:
  1. No license: enter a random key. Expect the red message and an enabled Confirm button, with the dialog still open.
  2. Server down (the current outage): expect the "not responding" message.
  3. Close the dialog: expect "Activation cancelled" and the app to exit.
  4. Valid key: expect the main window to open.
