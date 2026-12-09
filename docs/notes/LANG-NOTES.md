# Language file notes (YajesPlus)

Scope: `languages\*.json` only. No `.cs` files edited, `dotnet build` not run.
Keys were not renamed. Only values changed. Files stay UTF-8 without BOM with CRLF line endings.

## Files present

`languages\` contains only `English.json`, `Portuguese.json` and `Spanish.json`.
There are no Arabic, Bengali or Hindi files in this folder, so nothing was done for them.

## English.json

`AppName` is `Yajes Plus` (unchanged). No value contains `WA Sender`, `WaSender`, `HelloWhats` or `Growsoft`.
The old brand names remain only inside key names (`WABulkSender`, `ImportInWaSender`, `WaSendertendstosubmit...`, `ImportNumberinSender`). Those keys are referenced from `Strings.cs`, so they were left as they are.

| Key | Old value | New value |
|---|---|---|
| DownloadSample | Download Sample Excel | Download sample file (Excel) |
| UploadSampleExcel | Upload Excel | Import contacts (Excel) |
| ContectSender | Contact Sender | Send to contacts |
| GroupSender | Group Sender | Send to groups |
| WABulkSender | WA Bulk Sender | Bulk Sender |
| SelectExcel | Select Excel | Choose Excel file |
| PleaseselectExcelfilesformatonly | Please select Excel files ( .xls ) format only | Please choose an Excel file (.xls) only |
| DelaySettings | Delay Settings | Pause between messages |
| Delaybetween | Delay between | Pause between |
| PleaseenteryourDelaysettings | Please enter your Delay settings | Please enter your pause settings |
| StartCampaign | Start Campaign | Start campaign |
| Start | Start | Start campaign (see caution below) |
| RowNo | Row No | Row number |
| ImportentNotes | Importent Notes | Important notes |
| ClearWhatsAppchathistoryafter5001000150020000... | 2) Clear WhatsApp chat history after 500/1000/1500/20000 messages as per your phone configuration | 2) Clear WhatsApp chat history after 500/1000/1500/2000 messages, depending on your phone |
| WaSendertendstosubmitmessages... | 3) Software tends to submit messages to your phone, is not responsible for delivery of the message | 3) The app sends messages to your phone. It cannot guarantee that every message is delivered |
| InitiateWhatsAppScaneQRCodefromyourrmobile | Initiate WhatsApp && Scan QR Code from your mobile | Connect WhatsApp && scan the QR code with your phone |
| ClicktoInitiate | Click to Initiate | Click to connect |
| delayAfterMessagesShouldNotbeEmpty | Delay After Messages Should Not be empty | Pause after messages should not be empty |
| delayAfterMessagesFromShouldNotbeEmpty | Delay After Messages From  Should Not be empty | Pause after messages (from) should not be empty |
| delayAfterMessagesTOShouldNotbeEmpty | Delay After Messages To Should Not be empty | Pause after messages (to) should not be empty |
| delayAfterEveryMessageFromShouldNotbeEmpty | Delay After Every Message From Should Not be empty | Pause after every message (from) should not be empty |
| delayAfterEveryMessageToShouldNotbeEmpty | Delay AfterEvery Message To Should Not be empty | Pause after every message (to) should not be empty |
| delayAfterMessages_ShouldGraterthenoero | Delay After Messages Should Grater then 0 | Pause after messages should be greater than 0 |
| delayAfterMessagesFrom_ShouldGraterthenoero | Delay After Messages From  Should Grater then 0 | Pause after messages (from) should be greater than 0 |
| delayAfterMessagesTo_ShouldGraterthenoero | Delay After Messages To Should Grater then 0 | Pause after messages (to) should be greater than 0 |
| delayAfterEveryMessageFrom_ShouldGraterthenoero | Delay After Every Message From Should Grater then 0 | Pause after every message (from) should be greater than 0 |
| delayAfterEveryMessageTo_ShouldGraterthenoero | Delay After Every Message To Should Grater then 0 | Pause after every message (to) should be greater than 0 |
| thetoamountismustbegraterthenstartingamount | the 'to' amount is must be grater then starting amount | the 'to' amount must be greater than the starting amount |
| DelayInSecondsAfterEachPage (key has a trailing space in the file) | Delay (In Seconds - After Each Page) | Pause (in seconds, after each page) |
| DontCheckNumberStatusBeforeSendingMessage | Don't Check Number Status Before Sending Message | Skip checking number status before sending |
| CheckforInternalUpdate | Check for Internal Update | Check for updates |
| clearsessions | clear sessions | Clear saved sessions |
| DeActivateLicence | De-Activate Licence | Deactivate licence |
| ImportNumberinSender | Import Number in Sender | Import numbers |
| UserName | UserName | Username |
| Latitute | Latitute | Latitude |

Caution on `Start`: the value `Start` is shared by many screens. The `.cs` files set many buttons to the literal text `"Start"` directly, so this key may not drive those buttons. If `Strings.Start` is used on a non-campaign screen (for example the auto-responder bot or a grabber), change it back to `Start`. This follows the brief's example, but it was not verified against the UI.

## Portuguese.json and Spanish.json

Only the keys whose English meaning changed were updated. Keys whose translation was still accurate were left alone (for example DownloadSample, GroupSender, WABulkSender, RowNo, ImportentNotes, DeActivateLicence, UserName, Latitute, DontCheckNumberStatusBeforeSendingMessage, thetoamount...).

Portuguese: 25 keys updated. Spanish: 25 keys updated, plus one addition (see below).
Keys updated in both: UploadSampleExcel, SelectExcel, DelaySettings, Delaybetween, PleaseenteryourDelaysettings, StartCampaign, Start, ClearWhatsAppchathistory..., WaSendertendstosubmit..., InitiateWhatsAppScaneQRCode..., ClicktoInitiate, the 10 delayAfter... validation keys, DelayInSecondsAfterEachPage, CheckforInternalUpdate, clearsessions, ImportNumberinSender.
Portuguese only: ContectSender (now "Enviar para contatos"). In Portuguese, StartCampaign already read "Iniciar campanha", so the script did not change it.

Spanish only added: `LanguageIsSet` ("El idioma está configurado. Por favor, reinicie el software"). This key was missing from the Spanish file before, so the key sets did not match.

Translation note: all PT and ES values were written by me, not reviewed by a native speaker. Check them before release.

## Validation (ConvertFrom-Json, UTF-8)

| File | Result | Entries | Notes |
|---|---|---|---|
| English.json | PARSE OK | 630 | CRLF, no BOM |
| Portuguese.json | PARSE OK | 627 | CRLF, no BOM |
| Spanish.json | PARSE OK | 627 | CRLF, no BOM. Added `LanguageIsSet` (see above). Key set now equals English. |

No parse errors were found.

## Open items for the owner

1. `Portuguese.json` has `AppName` = `Zapenvia 1.0`, and `Spanish.json` has `AppName` = `BotBulkWhats 1.1`. Both are other product names. They were not changed because the brief covered English only. Set them to `Yajes Plus` if the other languages should show the new name.
2. Duplicate keys exist in English (630 entries, 622 unique). `StartGrabbing` appears 4 times, for example. This was there before and was left alone.
3. The key `DelayInSecondsAfterEachPage ` has a trailing space in the file. This was there before and was left alone. The app must match it exactly.
4. The English `Start` change (see caution above) needs a UI check.
