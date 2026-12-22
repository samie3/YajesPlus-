#!/usr/bin/env python3
"""The six 1.0.21 screens in Arabic (or English) at 1280x1024 with the mocked bridge. Usage: shots.py <out_dir> [ar|en]"""
import asyncio, os, sys
from playwright.async_api import async_playwright
HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
OUT = sys.argv[1]; LANG = sys.argv[2] if len(sys.argv) > 2 else "ar"
SHOTS = [("1-overview", "home", None), ("2-send", "quick-send", "clip"), ("3-audience", "contacts", None), ("3b-audience-maps", "leads", None),
         ("4-automation", "auto-reply", "sandbox"), ("5-tools", "tools", None), ("6-accounts-settings", "settings", None)]
async def main():
    os.makedirs(OUT, exist_ok=True)
    async with async_playwright() as p:
        b = await p.chromium.launch(args=["--no-sandbox"])
        ctx = await b.new_context(viewport={"width": 1280, "height": 1024})
        await ctx.add_init_script("window.__MOCK_LANG=%r;window.__clip='0501234567 أحمد\\nسارة 0559876543\\n0543219876 خالد';try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%r,profileName:'عبدالسميع'}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (LANG, LANG))
        await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
        page = await ctx.new_page()
        await page.goto("file://" + WEBUI + "#home"); await page.wait_for_timeout(1500)
        for name, route, extra in SHOTS:
            await page.evaluate("location.hash=%r" % route); await page.wait_for_timeout(1300)
            if extra == "sandbox":
                await page.fill("#x21-sb-text", "هل التوصيل متاح لجدة؟ التوصيل"); await page.keyboard.press("Enter"); await page.wait_for_timeout(500)
            await page.screenshot(path=os.path.join(OUT, f"{LANG}-{name}.png"))
        await b.close()
asyncio.run(main())
