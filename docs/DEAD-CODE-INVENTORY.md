# Dead code inventory (2026-12-11)

Read-only analysis of D:\autos\bot\rebrand\YajesPlus. A class is PROVEN DEAD only when the type has zero
references outside its own file(s), after checking `new X`, `typeof(X)`, `X.Instance`, field/constructor
parameters, OpenToolSwitch cases, ToolsHub catalog ids, WebBridge commands and MainWindow navigation.

## PROVEN DEAD (safe removal candidates, verify per batch)

| Class | File |
|---|---|
| CampaignStepper | HelloWhats\UI\CampaignStepper.cs |
| GroupGenerator | HelloWhats\GroupGenerator.cs |
| TimedLicenseValidator | HelloWhats.Classes\TimedLicenseValidator.cs |
| Activate | HelloWhats\Activate.cs |
| AllSchedules | HelloWhats\AllSchedules.cs |
| ContactGrabber | HelloWhats\ContactGrabber.cs |
| GetPollResults | HelloWhats\GetPollResults.cs |
| GrabGroupLinks | HelloWhats\GrabGroupLinks.cs |
| GroupFinder | HelloWhats\GroupFinder.cs |
| GroupLinkVerify | HelloWhats\GroupLinkVerify.cs |
| SocialMediaExtractor | HelloWhats\SocialMediaExtractor.cs |

## LIKELY DEAD (reachable only from other dead code)

NumberFilter, GmExtractorForm, NewUI, OldClassic, InputDialog, GMapExtractor, GetGroupMember,
GrabGroupActiveMembers, GroupMemberAdder, GrabChatList, SelectLabel, GoogleCSVGenerator,
GenerateRandomNames, Browser, GroupsJoiner, WebScrapper, BusinessExtractor, GenerateNumbers,
ModernLicenseDialog, LicenseValidationEventArgs.

## Correction (2026-12-12)`n`nA removal attempt proved that GetGroupMember, GroupMemberAdder, GrabGroupActiveMembers and NumberFilter are`nSTILL USED (ChooseGroup.cs, CountryCodeInput.cs and PasteNumber.cs reference them). They were restored.`nThe remaining LIKELY DEAD entries above were removed successfully and the project builds without them.`n`n## Transitive non-form helpers

NVModel, BalloonToolTip, ResultHolder, WebItemModel, GMapGlobal are reachable only from the dead cluster.

## Notes

- 18 orphaned .resx files belong to dead classes only.
- Duplicate services: TimedLicenseValidator vs LicenseGate (live), ModernLicenseDialog vs ActivateOnline
  (live), Browser vs BrowserForm/WaSenderBrowser (live), Alert (fallback) vs ToastHost (primary),
  Logger vs Utils.LogError (two live logging paths).
- NOT dead despite zero name references: LinqHelpers (Chunk extension is called by live code).
- STILL USED (confirmed live): FrmSplash, Alert, BrowserForm, MainUC, WaSenderBrowser, Warmer, WebShell,
  ToolsHub, ToolHost, DashboardPanel, ActivityBar, ToastHost, NavRail.

Removal procedure: delete one batch, remove its csproj Compile/EmbeddedResource entries, build, run the
UI regression and the tool-pages test, keep the batch only if everything stays green.

