#!/usr/bin/env python3
"""1.0.27 Web UI check of the Saved numbers table (Automation > Saved numbers), with the mocked bridge, Arabic and
English at 1280x720 (runs in CI after ux-check.py).

The owner's PC showed WhatsApp linked ids as phone numbers (+136322379415602 ...), real numbers in the label column,
"[in]" / "-in" labels, a name repeated by WhatsApp and a date on two lines. With the data 1.0.27 serves after cleaning
the 1.0.26 file (mock-bridge.js "inbox.saved"), this fails (exit 1) when:
  * a number cell shows a linked id's digits or "lid:" (it must say "unknown number"),
  * a label cell holds a phone number, "[in]", "[out]" or ends with "-in" / "-out",
  * a "Last seen" cell wraps to a second line, or the table is wider than the screen,
  * "Add to contacts" is enabled on an unknown-number row.
Usage: python tools/webui-check/saved-numbers-check.py <out_dir> [--chrome]"""
import asyncio, json, os, pathlib, re, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
args = [a for a in sys.argv[1:] if not a.startswith("--")]
OUT = args[0] if args else "saved-numbers-check"
CHROME = "--chrome" in sys.argv
LIDS = ["62547659120775", "252793252249852", "22853638463708"]

PROBE = r"""() => {
  const rows = Array.from(document.querySelectorAll('.saved-numbers-page table tbody tr'));
  return {
    width: innerWidth,
    tableRight: (document.querySelector('.saved-numbers-page table') || document.body).getBoundingClientRect().right,
    rows: rows.map((tr) => {
      const td = tr.querySelectorAll('td');
      const when = td[5];
      const style = when ? getComputedStyle(when) : null;
      const lineHeight = style ? parseFloat(style.lineHeight) || parseFloat(style.fontSize) * 1.5 : 0;
      const range = document.createRange();
      if (when) range.selectNodeContents(when);
      const lines = when ? range.getClientRects().length : 0;
      const textHeight = when ? range.getBoundingClientRect().height : 0;
      const add = tr.querySelector('[data-action="saved-numbers-add"]');
      return { number: td[0] ? td[0].innerText.trim() : '', label: td[1] ? td[1].innerText.trim() : '', when: when ? when.innerText.trim() : '',
        whenHeight: textHeight, lineHeight: lineHeight, unknown: tr.classList.contains('sn-row-unknown'), addDisabled: !!(add && add.disabled) };
    })
  };
}"""

async def main():
    os.makedirs(OUT, exist_ok=True)
    problems = []
    async with async_playwright() as p:
        launch = dict(args=["--no-sandbox"])
        if CHROME:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in ["ar", "en"]:
            ctx = await browser.new_context(viewport={"width": 1280, "height": 720}, locale="ar-SA" if lang == "ar" else "en-US")
            await ctx.add_init_script("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
            await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
            page = await ctx.new_page()
            errors = []
            page.on("pageerror", lambda e: errors.append(str(e)))
            await page.goto(pathlib.Path(WEBUI).as_uri() + "#saved-numbers")
            await page.wait_for_timeout(2500)
            data = await page.evaluate(PROBE)
            await page.screenshot(path=os.path.join(OUT, "saved-numbers-%s.png" % lang), full_page=False)
            rows = data["rows"]
            if len(rows) < 7:
                problems.append("%s: expected 7 rows, found %d" % (lang, len(rows)))
            for r in rows:
                digits = re.sub(r"\D", "", r["number"])
                if any(l in digits for l in LIDS) or "lid:" in r["number"]:
                    problems.append("%s: a linked id is shown as a number: %r" % (lang, r["number"]))
                if r["unknown"]:
                    want = "رقم غير معروف" if lang == "ar" else "Unknown number"
                    if want not in r["number"]:
                        problems.append("%s: unknown row does not say %r: %r" % (lang, want, r["number"]))
                    if not r["addDisabled"]:
                        problems.append("%s: Add to contacts is enabled on an unknown-number row" % lang)
                label = r["label"]
                if re.fullmatch(r"[\s+()\-.\d\u2066-\u2069\u200e\u200f]{6,}", label or "x"):
                    problems.append("%s: label is a phone number: %r" % (lang, label))
                if re.search(r"(^|\s)\[(in|out)\](\s|$)|-(in|out)$", label):
                    problems.append("%s: label has a direction marker: %r" % (lang, label))
                if r["lineHeight"] and r["whenHeight"] > r["lineHeight"] * 1.5:
                    problems.append("%s: 'Last seen' wraps (%s px for a %s px line): %r" % (lang, round(r["whenHeight"]), round(r["lineHeight"]), r["when"]))
            if data["tableRight"] > data["width"] + 1:
                problems.append("%s: table wider than the screen (%s > %s)" % (lang, round(data["tableRight"]), data["width"]))
            for e in errors:
                problems.append("%s: page error: %s" % (lang, e))
            print("%s rows:" % lang)
            for r in rows:
                print("  %s | %s | %s" % (r["number"], r["label"], r["when"]))
            await ctx.close()
        await browser.close()
    with open(os.path.join(OUT, "saved-numbers-check.json"), "w", encoding="utf-8") as f:
        json.dump({"problems": problems}, f, ensure_ascii=False, indent=1)
    if problems:
        print("Saved numbers check FAILED:")
        for x in problems:
            print("  - " + x)
        sys.exit(1)
    print("Saved numbers check passed (Arabic + English).")

asyncio.run(main())
