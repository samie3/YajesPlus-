# Maps power tools (Yajes Plus 1.1.0)

Open **Leads → Power tools**. Everything runs on this PC with the bundled Google Maps engine (gosom/google-maps-scraper);
no Google Places API, no paid service.

## Duplicates and phone numbers
- After every Google Maps run, phone numbers are saved in international E.164 format (`+9665xxxxxxxx`). Local numbers
  (`05…`, `5…`, `011…`, `9200…`, `800…`, spaces, dashes, `00966…`, `966…`, Arabic-Indic digits) use the default
  country code from Settings (966 unless changed). The number as Google Maps showed it is kept and shown as a tooltip and
  in the export.
- The same place found again (same Google Place ID, same CID / Maps link, or — when the option is on — the same phone
  number) is merged into one lead. The merged lead keeps every known value: missing fields are filled from the duplicate,
  the newest value wins a conflict, emails are combined, the highest review count (and its rating) is kept.
- Unified `9200…` and toll-free `800…` numbers are shared by branches, so they never merge leads.
- Each run reports "x duplicates merged"; **Clean duplicates** applies the same clean-up to data you already have.
- A run that returns no phone, website or emails for a known place (for example with email search off) no longer clears
  the values saved earlier.

## Enrichment and email check
- Optional per search (Settings on the search card) or on demand (**Enrich leads now**).
- Visits the business website (home page, plus one contact page when the home page shows no email) and saves Instagram,
  Facebook, X, LinkedIn, TikTok and Snapchat profiles and any emails found. Share buttons and post links are ignored.
- Every email is checked by syntax and by a DNS MX lookup of its domain (cached for 7 days). No SMTP connection is made
  and nothing is sent. Badges: Valid (has MX), No mail server, Invalid (bad syntax or no such domain), Not verified (DNS
  did not answer), Not checked.
- The engine's own website email search (`-email`) stays in the search form (Advanced → find emails).

## Whole-city grid
- Google Maps shows about 120 places per search. With **Cover the whole area** on, the job's searches run once per map
  tile (`-geo lat,lng -zoom z`), so dense areas return far more places.
- City presets (Riyadh, Jeddah, Makkah, Madinah, Dammam, Al Khobar, Taif, Buraidah, Tabuk, Abha, Khamis Mushait, Hail,
  Al Ahsa, Jubail, Yanbu, Jazan, Najran) fill the centre, radius and tile size; any centre can be typed in. The radius and
  tile size decide the number of tiles (limit 600); zoom is automatic from the tile size unless chosen.
- Progress is shown per tile. Pause, a failure or closing the app keeps finished tiles; Resume continues with the rest,
  and a half-done tile resumes from its own results file. Places found in several tiles are stored once.
- Changing the area starts the tiles again; **Start tiles over** does the same by hand.

## Export with filters
- Filter by search text, minimum rating, minimum reviews, has phone / website / email, verified email only, has social
  profile, and categories. The preview shows the matching leads with their email badges and profiles.
- Export the filtered leads as CSV, Excel (.xlsx, with header filters) or a new Google Sheet (Connect Google needed).
  The columns are the usual lead columns plus: phone as on Google Maps, email status and the six social profiles.

## Data
Stored in `maps.db` next to the Google Maps tables, in the maps team's own tables: `mapsplus_settings`,
`mapsplus_place_extra`, `mapsplus_key_alias`, `mapsplus_job_options`, `mapsplus_grid_tiles`, `mapsplus_dns_cache`.
The existing `jobs`, `places`, `runs` and `settings` tables keep their schema.

## Tests
`tools/mapsplus-tests` checks the pure rules (phones, duplicate grouping and merging, website parsing, email syntax, grid,
export filters): `dotnet run --project tools/mapsplus-tests/MapsPlus.Tests.csproj -c Release`. CI runs it on every build.
