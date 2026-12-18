# Microsoft Store (MSIX) package

`.github/workflows/store-msix.yml` builds the app and packs it with the Windows SDK (`makepri`, `makeappx`):

| Artifact | What it is |
|---|---|
| `yajes-plus-<ver>-store-msix-UNSIGNED-upload-to-partner-center` | `YajesPlus-<ver>-x86-store.msix`, **unsigned**. Upload this in Partner Center; Microsoft signs it, so Store installs show no SmartScreen warning. |
| `yajes-plus-<ver>-msix-TEST-SIGNED-local-install-only` | The same package signed with a throwaway self-signed certificate (`YajesPlus-TEST-ONLY.cer`), for installing on a test PC only. Never distribute it. |
| `msix-smoke-test-and-wack-report` | Results of the install/start/uninstall test and the Windows App Certification Kit report. |

## Before the first Store submission

In Partner Center open the app > **Product management > Product identity** and copy these into the repository
variables (GitHub > Settings > Secrets and variables > Actions > **Variables**), then re-run the workflow:

| Partner Center field | Repository variable |
|---|---|
| Package/Identity/Name | `MSIX_IDENTITY_NAME` |
| Package/Identity/Publisher (`CN=...`) | `MSIX_PUBLISHER` |
| Package/Properties/PublisherDisplayName | `MSIX_PUBLISHER_DISPLAY_NAME` |
| The reserved app name (optional, default `Yajes Plus`) | `MSIX_DISPLAY_NAME` |

Until they are set the package carries `PLACEHOLDER` values; it installs for testing but Partner Center rejects it.

## Installing the test-signed package on a PC

Run PowerShell as administrator in the folder with the two files:

```powershell
Import-Certificate -FilePath .\YajesPlus-TEST-ONLY.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
Add-AppxPackage .\YajesPlus-<ver>-x86-test.msix
```

## How the packaged app differs

- The install folder is read-only. Per-user data (`startup-status.txt`, crash log, WebView2 profiles, the Google Maps
  engine, theme) lives in `%LOCALAPPDATA%\Packages\<family name>\LocalCache\Local\YajesPlus` and is removed on uninstall.
- Accounts, schedules and Chrome profiles stay in `%ProgramData%\YajesPlus` (the vendor `ProjectCommon.dll`).
- Updates come from the Store; the built-in updater is off.
- The daily Google Maps task starts the app through the `YajesPlus.exe` execution alias.
- Starting the schedule checker at sign-in is a manifest StartupTask, off until the user turns it on in
  Settings > Apps > Startup.

Logos: `python Installer/msix/make-assets.py` re-renders `Assets/` from `docs/brand/*.svg`.
