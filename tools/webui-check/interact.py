#!/usr/bin/env python3
"""Clicks through the 1.0.21 behaviours with the mocked bridge: sidebar rail, Ctrl+V into the numbers box, Clean,
the reply test box, the inline rule row, settings tabs in the top bar, language switch. Prints PASS / FAIL lines."""
import asyncio, json, os, sys
from playwright.async_api import async_playwright
HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/webui-check"
results = []
def check(name, ok, detail=""):
    results.append(ok); print(("PASS " if ok else "FAIL ") + name + (" :: " + str(detail) if detail else ""))

async def main():
    os.makedirs(OUT, exist_ok=True)
    async with async_playwright() as p:
        b = await p.chromium.launch(args=["--no-sandbox"])
        ctx = await b.new_context(viewport={"width": 1280, "height": 1024})
        await ctx.add_init_script("window.__MOCK_LANG='ar';try{localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}")
        await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
        page = await ctx.new_page()
        errors = []
        page.on("pageerror", lambda e: errors.append(str(e)))
        await page.goto("file://" + WEBUI + "#home"); await page.wait_for_timeout(1200)
        check("Arabic by default (dir=rtl, lang=ar)", await page.evaluate("document.documentElement.dir==='rtl'&&document.documentElement.lang==='ar'"))
        check("exactly 6 side bar destinations", await page.evaluate("document.querySelectorAll('.nav .nav-item').length") == 6)
        w = await page.evaluate("document.getElementById('sidebar').getBoundingClientRect().width")
        check("side bar 192px", abs(w - 192) < 2, w)
        await page.click(".sidebar-collapse"); await page.wait_for_timeout(400)
        w2 = await page.evaluate("document.getElementById('sidebar').getBoundingClientRect().width")
        saved = await page.evaluate("JSON.parse(localStorage.getItem('yajes.prefs.v1')).sidebarCollapsed")
        check("rail 56px and remembered", abs(w2 - 56) < 2 and saved is True, (w2, saved))
        await page.screenshot(path=os.path.join(OUT, "ar-rail.png"))
        await page.reload(); await page.wait_for_timeout(1000)
        w3 = await page.evaluate("document.getElementById('sidebar').getBoundingClientRect().width")
        check("rail kept after reload", abs(w3 - 56) < 2, w3)
        await page.click(".sidebar-collapse"); await page.wait_for_timeout(300)
        # Send: Ctrl+V outside a field fills the box
        await page.evaluate("window.__clip='0501234567 أحمد\\n0501234567 أحمد\\nسارة 0559876543'; location.hash='send'"); await page.wait_for_timeout(900)
        check("#send opens quick send", await page.evaluate("location.hash") == "#quick-send")
        await page.click("#qs-to .qs-card-head"); await page.keyboard.press("Control+v"); await page.wait_for_timeout(800)
        box = await page.evaluate("document.getElementById('qs-numbers').value")
        check("Ctrl+V on the page fills the numbers box (once)", box.count("0559876543") == 1, repr(box))
        await page.click('[data-action="qs-clean"]'); await page.wait_for_timeout(700)
        box2 = await page.evaluate("document.getElementById('qs-numbers').value")
        check("Clean rewrites the box (no repeated line)", box2.count("0501234567") + box2.count("501234567") <= 1 or box2.count("\n") < box.count("\n"), box2)
        bubble = await page.evaluate("document.getElementById('qs-wa-bubble').innerText")
        check("live preview fills the name", "أحمد" in bubble or "سارة" in bubble, bubble[:60])
        await page.click('.x21-when [data-value="later"]'); await page.wait_for_timeout(300)
        check("Later opens the date field", await page.evaluate("!!document.getElementById('qs-at') && document.getElementById('qs-advanced').open"))
        await page.screenshot(path=os.path.join(OUT, "ar-send-filled.png"))
        # Scheduled campaign tab
        await page.click('#screen-tabs [data-route="campaigns"]'); await page.wait_for_timeout(700)
        check("campaign tab shows editor + launch panel", await page.evaluate("!!document.getElementById('composer-text') && !!document.getElementById('launch-panel')"))
        # Automation sandbox + inline rule
        await page.evaluate("location.hash='automation'"); await page.wait_for_timeout(900)
        await page.fill("#x21-sb-text", "كم السعر؟"); await page.keyboard.press("Enter"); await page.wait_for_timeout(600)
        out = await page.evaluate("document.getElementById('x21-sb-result').innerText")
        check("test box runs the rules", "99" in out, out[:60])
        await page.fill("#ar-inline #ar-sender", "الدوام"); await page.fill("#ar-inline #ar-message", "من 9 صباحاً حتى 11 مساءً")
        await page.click("#ar-inline button[type=submit]"); await page.wait_for_timeout(700)
        saved = await page.evaluate("window.__saved")
        check("inline rule uses auto-reply.save", saved and saved.get("sender") == "الدوام" and saved.get("type") == "Contains", saved)
        await page.fill("#ar-inline #ar-sender", ""); await page.fill("#ar-inline #ar-message", "x"); await page.click("#ar-inline button[type=submit]"); await page.wait_for_timeout(300)
        check("inline rule keeps the keyword check", await page.evaluate("document.querySelector('#ar-inline #ar-sender').classList.contains('invalid')"))
        await page.screenshot(path=os.path.join(OUT, "ar-automation-test.png"))
        # Settings tabs in the top bar
        await page.evaluate("location.hash='accounts'"); await page.wait_for_timeout(700)
        await page.click('#screen-tabs [data-settings-tab="sending"]'); await page.wait_for_timeout(600)
        check("top bar settings tab opens Settings > Sending", await page.evaluate("location.hash==='#settings' && !!document.getElementById('adv-skip-sent')"))
        # Language switch keeps working (dir ltr)
        await page.click('.lang-switch [data-lang="en"]'); await page.wait_for_timeout(700)
        check("English switches to ltr", await page.evaluate("document.documentElement.dir") == "ltr")
        check("no page errors", not errors, errors[:3])
        await b.close()
    print("ALL PASS" if all(results) else "SOME FAILED")
asyncio.run(main())
