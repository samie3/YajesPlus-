# Frontend / UI-UX audit

Static inspection of index.html, app.js, i18n.js, styles.css and pages\*.js. Statuses: DONE / IN PROGRESS / NOT DONE only.

## Inventory
- 11 core pages + 23 tool modules = 34 addressable routes; 27 tools in the catalog.
- i18n: 666 base keys per language, 23 local dictionaries, 2278 merged keys; EN/AR parity exact (0 missing, 0 extra).

## Requirement status
| Requirement | Status | Evidence / gap |
|---|---|---|
| Premium modern UI | DONE | Design tokens, consistent components across 34 routes |
| Collapsible sidebar | DONE | Toggle persisted; verified live |
| Command palette | DONE | Ctrl+K opens/closes; Enter runs the first result |
| In-frame dialogs | DONE | Modal layer; no native confirm/alert/prompt |
| EN/AR instant switch | DONE | Full dictionary parity, RTL/LTR |
| Responsive layouts | DONE | Breakpoints at 1180/1000/720 |
| Accessibility | IN PROGRESS | No focus trap/restore in modals and palette; nested button in tool card; low-contrast subtle text; mobile sidebar still tabbable |
| Light/dark themes | NOT DONE | Light theme only - no dark palette, toggle or media query |
| No technical jargon | IN PROGRESS | Raw group ids in schedules and save-contacts, group-id fallbacks, raw backend exception text |
| Every button has a handler | DONE | 49/49 static actions and every page action map resolve |
| No broken pages | IN PROGRESS | All 34 routes render; Home has buttons for routes `#compose` and `#server` that do not exist; unknown hashes fall back to Home while the breadcrumb stays wrong |
| Consistent typography/spacing | IN PROGRESS | 161 inline styles, 20 injected style blocks, letter-spacing applied to Arabic |

## Findings
### High
- H1 Dark theme entirely absent (styles.css:23-58; no toggle in Settings).
- H2 Raw internal/group ids rendered as user text (schedules.js:239; save-contacts.js:506 "Reference" column; group-id fallbacks in app.js, active-members, add-members, warm-up, group-warm-up).

### Medium
- M1 Raw backend exception text forwarded (WaSenderForm.WebBridge.cs:112,130) and shown in Maps, number-checker, web-contacts, saved-numbers, schedules, add-members.
- M2 Hardcoded English aria-labels/tooltips that never switch to Arabic.
- M3 Accessibility gaps (focus management, nested button, contrast, keyboard navigation in the palette).
- M4 Invalid navigation targets and unvalidated routes.
- M5 Arabic cursive joining broken by letter-spacing/uppercase.
- M6 RTL arrow mirroring rule targets a class the icon helper never emits.

### Low
- Tools copy says 21 utilities while there are 27.
- Duplicate `settings.openFolder` key.
- Phone numbers in some tables lack `dir=ltr`.
- Deep link to a tool route is rejected on first load.
- Palette misses leads, ai-reply, contact-csv, group-members.
- 16 dead CSS selectors and 4 dead JS functions.
- English copy bug: "of {done} of {total} steps complete".
- Destructive confirm styled as primary/green.
- `formatPhone` re-appends JID suffixes.
- Arabic-Indic digits in safety.js while the app forces Latin digits.
- Table wrapper clips instead of scrolling.
- "Reset preferences" does not reset the sidebar state.

## Summary
- 12 requirements: 7 DONE, 4 IN PROGRESS, 1 NOT DONE.
