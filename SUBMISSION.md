# Yajes Plus 1.0.3 - Final Submission

Submitted: 2026-12-12
Source: git release/1.0.0 @ 7afe1ad (D:\autos\bot\rebrand\YajesPlus)

## Artifacts

| Artifact | Path | Size | SHA-256 |
|---|---|---|---|
| Installer | Release\YajesPlus-1.0.3.msi | 154,578,944 B | 8BA0C9F9B416B9737370E009850B295862DE88615C479632A05C28C1204B7878 |
| Portable | Release\YajesPlus-1.0.3.zip | 180,677,909 B | 66200508691DC8664769D1472A017D80BB760BDEE82E6A9B83D5613D472D4D09 |

Installed on the build PC and verified byte-identical to the shipped build (version 1.0.3.0).

## Verification

- UI regression: 32/32
- Tool pages: 28/28
- EN/AR dictionary parity: 688/688
- Build: 0 errors (101 warnings, down from a 172 baseline)
- Live checks: dark theme persistence, profile menu (open/Esc/focus), Arabic On/Off pill rendering,
  Contacts auto-sync (105 groups), saved native buttons restore after reload, in-frame Launch and
  campaign windows, DPAPI key + proxy password protection, updater check/download/hash rejection,
  installer byte-identity after each release.

## Documentation

- docs\USER-GUIDE.md - end-user guide (EN/AR quick start)
- docs\screenshots\ - current screens and before/after pairs
- docs\FEATURE-AVAILABILITY.md - 172-item availability map
- docs\DEAD-CODE-INVENTORY.md - removal inventory
- PROJECT-STATUS.md - the full ledger (checklist, pending work, verification, changelog, audit log)
- docs\AUDIT-SUMMARY.md - the five independent audits (frontend, backend, security, bugs, QA)

## Known limits (external, never faked)

- Auto-update goes live once a release repository (GitHub/GitLab URL + token) is configured;
  CI workflows and the in-app updater are built and committed.
- Status/story upload, AI telephony, Google People OAuth and multi-account inbox routing need
  external accounts or APIs; code signing needs a certificate.
- Auto-reply timing, voice notes and native buttons inside WhatsApp Web need a live connected
  account with real messages.
