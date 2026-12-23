#!/usr/bin/env python3
"""1.0.24 audit pass over the Web UI with the mocked bridge (not shipped). Usage: python3 tools/webui-check/audit.py [out.json] [ar|en] [plain|xss]
For every route in Arabic and English: page errors, console errors, unhandled promise rejections, raw i18n keys on
screen (any dotted lowercase key), mojibake (UTF-8 read as cp1252/1256), and HTML injection: with window.__MOCK_XSS the
mock answers names / titles with an <img onerror> payload; any route that runs it renders data without escaping."""
import asyncio, json, os, re, sys
from playwright.async_api import async_playwright
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
src = open(os.path.join(HERE, "check.py"), encoding="utf-8").read()
ROUTES = eval(re.search(r'ROUTES = sys\.argv\[2:\] or (\[.*?\])\n', src, re.S).group(1))
KEY = re.compile(r"(?<![\w./@:-])([a-z][a-zA-Z0-9]*(?:\.[a-zA-Z][a-zA-Z0-9_-]*){1,4})(?![\w/@-]|\.[a-z])")
NOT_KEY = re.compile(r"\.(com|net|org|sa|io|js|json|csv|xlsx|xls|vcf|txt|db|exe|msi|png|jpg|html|me|us|ly|gl|app|co)$|^(www|wa|api|maps|plus|e\.g|i\.e)\.")
MOJI = re.compile(r"[ØÙÃâ][\u0080-\u00ff\u2018-\u203a]|Ã©|â€|ï»¿|\ufffd")
async def run(lang, xss, browser, report):
    ctx = await browser.new_context(viewport={"width": 1280, "height": 1024})
    await ctx.add_init_script("window.__MOCK_LANG=%s;window.__MOCK_XSS=%s;window.addEventListener('unhandledrejection',function(e){console.error('UNHANDLED '+(e.reason&&e.reason.message||e.reason))});try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), "true" if xss else "false", json.dumps(lang)))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    await page.goto("file://" + WEBUI + "#home")
    await page.wait_for_timeout(1500)
    for r in ROUTES:
        errors.clear()
        await page.evaluate("location.hash=%s" % json.dumps(r))
        await page.wait_for_timeout(500)
        text = await page.evaluate("document.body.innerText")
        keys = sorted(set(k for k in KEY.findall(text) if not NOT_KEY.search(k) and re.search(r"[a-z]\.[a-z]", k)))
        moji = sorted(set(m.group(0) for m in MOJI.finditer(text)))
        rec = report.setdefault(f"{lang}-{r}", {"errors": [], "rawKeys": [], "mojibake": [], "xss": False})
        if xss:
            rec["xss"] = bool(await page.evaluate("(window.__xss||[]).indexOf(location.hash)>=0"))
        else:
            rec["errors"] = list(errors); rec["rawKeys"] = keys; rec["mojibake"] = moji
    await ctx.close()
async def main():
    report = {}
    async with async_playwright() as p:
        browser = await p.chromium.launch(args=["--no-sandbox"])
        for lang in (sys.argv[2:3] or ["ar", "en"]):
            for xss in ([sys.argv[3] == "xss"] if len(sys.argv) > 3 else [False, True]):
                await run(lang, xss, browser, report)
        await browser.close()
    out = sys.argv[1] if len(sys.argv) > 1 else "/tmp/webui-audit.json"
    json.dump(report, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    bad = {k: v for k, v in report.items() if v["errors"] or v["rawKeys"] or v["mojibake"] or v["xss"]}
    for k, v in bad.items(): print(k, json.dumps(v, ensure_ascii=False)[:400])
    print("ROUTES", len(report), "WITH FINDINGS", len(bad))
asyncio.run(main())
