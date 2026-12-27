#!/usr/bin/env python3
"""Microsoft Store edition language tables (docs/MICROSOFT-STORE.md, "Store edition").

The Store package ships Installer/store/languages/*.json instead of languages/*.json (YajesPlus.csproj). Each Store
table is the full table trimmed to what the Store build can show:
  - only keys that are a field of YajesPlus/Strings.cs compiled into the Store edition (Strings fills its fields from
    the table by name; no other code reads it), and
  - no entry whose key or text names WhatsApp Web automation or bulk / unlimited sending wording (TERMS below).
Values are copied unchanged. The MSI keeps languages/*.json exactly as it is.

  python tools/store/gen-store-languages.py           write the Store tables
  python tools/store/gen-store-languages.py --check   exit 1 when the committed tables are not what this writes (CI)
"""
import json, os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "languages")
OUT = os.path.join(ROOT, "Installer", "store", "languages")
TERMS = re.compile(r"web\.whatsapp|wa-js|wppconnect|\bWPP|whats\s*app\s*web|واتساب ويب|واتس اب ويب|unofficial|غير رسمي|"
                   r"\bQR|maps\.google|bulk|spam|unlimited|غير محدود|\bmass\b|blast", re.IGNORECASE)


def store_fields():
    """Names of the Strings fields compiled into the Store edition (fields inside #if !STORE_EDITION are left out)."""
    names, skip = [], []
    for line in open(os.path.join(ROOT, "YajesPlus", "Strings.cs"), encoding="utf-8-sig"):
        s = line.strip()
        if s.startswith("#if"):
            skip.append("!STORE_EDITION" in s)
            continue
        if s.startswith("#else"):
            skip[-1] = not skip[-1]
            continue
        if s.startswith("#endif"):
            skip.pop()
            continue
        if any(skip):
            continue
        m = re.match(r"public static (?:readonly )?string (\w+)\s*=", s)
        if m:
            names.append(m.group(1))
    return set(names)


def build(name, fields):
    with open(os.path.join(SRC, name), encoding="utf-8-sig") as fh:
        table = json.load(fh)
    keep = [e for e in table if isinstance(e, dict) and str(e.get("name", "")).strip() in fields
            and not TERMS.search(str(e.get("name", ""))) and not TERMS.search(str(e.get("value", "")))]
    return json.dumps(keep, ensure_ascii=False, indent=4) + "\n"


def main():
    check = "--check" in sys.argv[1:]
    fields = store_fields()
    bad = []
    for name in sorted(f for f in os.listdir(SRC) if f.endswith(".json")):
        text = build(name, fields)
        path = os.path.join(OUT, name)
        if check:
            current = open(path, encoding="utf-8-sig").read().replace("\r\n", "\n") if os.path.exists(path) else None
            if current != text:
                bad.append(name)
        else:
            os.makedirs(OUT, exist_ok=True)
            with open(path, "w", encoding="utf-8", newline="\n") as fh:
                fh.write(text)
            print("wrote %s (%d entries)" % (os.path.relpath(path, ROOT), len(json.loads(text))))
    if bad:
        print("Store language tables are out of date (run python tools/store/gen-store-languages.py): " + ", ".join(bad))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
