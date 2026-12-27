#!/usr/bin/env python3
"""UI 2.0 check with the mocked bridge (not shipped): screenshots of every main route in Arabic and English, light and
dark, at 1366x768 and 1920x1080, plus the measurements the UI 2.0 brief asks for.

Usage: python tools/webui-check/ux2-check.py <out_dir> [--lang=ar,en] [--vp=1366x768,1920x1080] [--themes=light,dark]
       [--routes=home,send,...] [--no-shots] [--strict]

Per view it records: page errors, horizontal overflow, page-level vertical scroll of the content area (Home and Send must
fit 1366x768 with no scroll), text below WCAG AA contrast (design-audit.py's probe), text cut by its box, raw i18n keys
and mojibake. --strict exits 1 on any error, overflow, contrast failure, raw key, or a scrolling Home / Send at 1366x768."""
import asyncio, json, os, pathlib, re, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
src = open(os.path.join(HERE, "design-audit.py"), encoding="utf-8").read()
PROBE = re.search(r'PROBE = r"""(.*?)"""', src, re.S).group(1)
MOJIBAKE = re.compile(r"Ã[\u0080-\u00bf]|[ØÙ][\u0080-\u00bf\u0152-\u02dc\u2013-\u203a]|â€|ï»¿|\uFFFD")

args = [a for a in sys.argv[1:] if not a.startswith("--")]
OUT = args[0] if args else "webui-ux2"
OPT = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else "1") for a in sys.argv[1:] if a.startswith("--")}
LANGS = OPT.get("lang", "ar,en").split(",")
VIEWPORTS = [tuple(int(x) for x in v.split("x")) for v in OPT.get("vp", "1366x768,1920x1080").split(",")]
THEMES = OPT.get("themes", "light,dark").split(",")
ROUTES = OPT.get("routes", "home,send,campaigns,schedules,templates,contacts,leads,accounts,settings,auto-reply,tools").split(",")
NO_SCROLL = {"home", "send", "campaigns"}


def prefs(lang, dark):
    p = {"language": lang}
    if dark:
        p["theme"] = "dark"
    return ("window.__MOCK_LANG=%s;window.__noMissed=true;try{localStorage.setItem('yajes.prefs.v1',%s);localStorage.setItem('yajes.onboarding.v1','skipped');"
            "localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(json.dumps(p))))


async def run_set(browser, lang, w, h, theme, report):
    dark = theme == "dark"
    ctx = await browser.new_context(viewport={"width": w, "height": h})
    await ctx.add_init_script(prefs(lang, dark))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    await page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
    await page.wait_for_timeout(1400)
    tag = f"{lang}-{w}x{h}-{theme}"
    for r in ROUTES:
        errors.clear()
        await page.evaluate("location.hash=%s" % json.dumps(r))
        await page.wait_for_timeout(900)
        await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click()); (document.getElementById('content')||{}).scrollTop = 0")
        await page.wait_for_timeout(200)
        info = await page.evaluate(PROBE)
        text = info.pop("text")
        info["mojibake"] = sorted(set(MOJIBAKE.findall(text)))
        info["errors"] = list(errors)
        sc = info.get("contentScroll") or [0, 0]
        info["scrolls"] = bool(sc[0] > sc[1] + 2)
        info["docScroll"] = await page.evaluate("document.documentElement.scrollHeight > innerHeight + 1")
        # Small boxes that became scroll boxes (on Windows they draw a scroll bar with up / down arrows next to a label).
        info["miniScroll"] = await page.evaluate("""() => Array.from(document.querySelectorAll('body *')).filter((el) => {
          const cs = getComputedStyle(el); if (!/(auto|scroll)/.test(cs.overflowY + cs.overflowX)) return false;
          const r = el.getBoundingClientRect(); if (!r.width || r.height > 60) return false;
          return el.scrollHeight > el.clientHeight + 1 || el.scrollWidth > el.clientWidth + 1;
        }).slice(0, 5).map((el) => el.tagName.toLowerCase() + '.' + String(el.className).split(' ').slice(0, 2).join('.') + ' ' + (el.textContent || '').trim().slice(0, 20))""")
        for k in ("fonts", "fontSizes", "buttonStyles"):
            info.pop(k, None)
        if "no-shots" not in OPT:
            await page.screenshot(path=os.path.join(OUT, f"{tag}-{r}.png"))
        report[f"{tag}-{r}"] = info
    await ctx.close()


async def main():
    os.makedirs(OUT, exist_ok=True)
    report = {}
    async with async_playwright() as p:
        browser = await p.chromium.launch(args=["--no-sandbox"])
        for lang in LANGS:
            for (w, h) in VIEWPORTS:
                for theme in THEMES:
                    await run_set(browser, lang, w, h, theme, report)
        await browser.close()
    json.dump(report, open(os.path.join(OUT, "ux2-report.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    tot = lambda k: sum(len(v.get(k) or []) for v in report.values())
    print("views", len(report), "| contrast", tot("contrast"), "| clipped", tot("clipped"), "| ellipsis", tot("ellipsis"), "| overflow", tot("overflow"),
          "| raw keys", tot("rawKeys"), "| mojibake", tot("mojibake"), "| errors", tot("errors"), "| small targets", tot("smallTargets"))
    bad = 0
    for k, v in report.items():
        route = k.split("-", 3)[-1]
        if route in NO_SCROLL and "1366x768" in k and v["scrolls"]:
            print("SCROLL", k, v["contentScroll"]); bad += 1
        if v["docScroll"] or v["docOver"] or v["contentOver"]:
            print("WINDOW", k, "docScroll" if v["docScroll"] else "", "docOver" if v["docOver"] else "", "contentOver" if v["contentOver"] else ""); bad += 1
        for e in v["errors"]:
            print("ERROR", k, e[:200]); bad += 1
        for c in v["contrast"][:4]:
            print("CONTRAST", k, c["ratio"], c["el"][-70:], repr(c["text"][:30])); bad += 1
        for o in v["overflow"][:3]:
            print("OVERFLOW", k, o[-90:]); bad += 1
        for m in v.get("miniScroll") or []:
            print("MINISCROLL", k, m); bad += 1
        if v["rawKeys"]:
            print("RAWKEY", k, v["rawKeys"][:5]); bad += 1
    print("scroll:", {k: v["contentScroll"] for k, v in report.items() if k.split("-", 3)[-1] in NO_SCROLL})
    return 1 if ("strict" in OPT and bad) else 0

sys.exit(asyncio.run(main()))
