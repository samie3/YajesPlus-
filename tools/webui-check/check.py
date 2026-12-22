#!/usr/bin/env python3
"""Headless check of the Web UI with a mocked bridge (not shipped, not run in CI).
Usage: python3 tools/webui-check/check.py <out_dir> [routes...]
Loads every route in Arabic and English at 1280x1024, records page errors, missing keys (raw i18n keys on screen),
horizontal overflow and the route each old id lands on; screenshots each route."""
import asyncio, json, os, re, sys
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/webui-check"
ROUTES = sys.argv[2:] or ["home", "quick-send", "campaigns", "composer", "campaign-run", "contacts", "groups", "leads", "auto-reply", "ai-reply",
    "tools", "settings", "accounts", "activity", "overview", "send", "audience", "automation", "control",
    "active-members", "add-members", "broadcast", "chat-export", "check-links", "create-groups", "google-sync", "group-finder", "group-joiner",
    "group-links", "group-warm-up", "number-checker", "poll-results", "safety", "save-contacts", "saved-numbers", "schedules", "social-finder",
    "templates", "warm-up", "web-contacts", "contact-csv", "group-members"]
KEY_RE = re.compile(r"\b(?:x21|ov20|cc|qs|send20|nav|home|settings|aud|maps20|tools|ux20|ux19|autoReply|launch|composer|campaigns|run|leads|rpt|crm|mapsPlus)\.[A-Za-z0-9_.]+\b")

async def main():
    os.makedirs(OUT, exist_ok=True)
    report = {}
    async with async_playwright() as p:
        browser = await p.chromium.launch(args=["--no-sandbox"])
        for lang in ("ar", "en"):
            ctx = await browser.new_context(viewport={"width": 1280, "height": 1024})
            await ctx.add_init_script("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
            await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
            page = await ctx.new_page()
            errors = []
            page.on("pageerror", lambda e: errors.append(str(e)))
            page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
            await page.goto("file://" + WEBUI + "#home")
            await page.wait_for_timeout(1500)
            await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click())")
            for r in ROUTES:
                errors.clear()
                await page.evaluate("location.hash=%s" % json.dumps(r))
                await page.wait_for_timeout(900)
                await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click())")
                info = await page.evaluate("""() => {
                  const c = document.getElementById('content');
                  const text = document.body.innerText;
                  const over = [];
                  document.querySelectorAll('#content *').forEach(el => { const r = el.getBoundingClientRect(); if (r.width && (r.right > innerWidth + 1 || r.left < -1) && getComputedStyle(el).position !== 'fixed' && !el.closest('.vlist, .cp-vlist, [hidden]')) over.push((el.className && el.className.baseVal === undefined ? el.className : el.tagName).toString().slice(0,60)); });
                  return { hash: location.hash, dir: document.documentElement.dir, screen: document.body.getAttribute('data-screen'), title: (document.getElementById('page-crumb')||{}).textContent,
                    text: text, scrollH: c ? c.scrollHeight : 0, docOver: document.documentElement.scrollWidth > innerWidth, over: over.slice(0, 8),
                    nav: Array.from(document.querySelectorAll('.nav .nav-item')).length, active: (document.querySelector('.nav-item.active')||{}).textContent };
                }""")
                keys = sorted(set(k for k in KEY_RE.findall(info.pop("text")) if not k.endswith(".js")))
                name = f"{lang}-{r}"
                await page.screenshot(path=os.path.join(OUT, name + ".png"))
                report[name] = dict(info, errors=list(errors), rawKeys=keys)
            await ctx.close()
        await browser.close()
    with open(os.path.join(OUT, "report.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)
    bad = {k: v for k, v in report.items() if v["errors"] or v["rawKeys"] or v["docOver"]}
    for k, v in report.items():
        print(f"{k:28} -> {v['hash']:18} screen={v['screen']:10} nav={v['nav']} title={v['title']!r} err={len(v['errors'])} keys={v['rawKeys'][:3]} over={v['docOver']} {v['over'][:3]}")
    print("PROBLEMS:", len(bad))
    for k, v in bad.items():
        print(" ", k, v["errors"][:3], v["rawKeys"][:5])

asyncio.run(main())
