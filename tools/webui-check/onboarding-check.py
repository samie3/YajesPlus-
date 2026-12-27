#!/usr/bin/env python3
"""1.0.33 first-run check with the mocked bridge (not shipped): Home's step strip (Activate, Link WhatsApp, Add contacts,
First send) follows the real state, no welcome window opens, and a QR link on WhatsApp accounts goes straight to Home's
next step.

Usage: python tools/webui-check/onboarding-check.py [--lang=ar,en]"""
import asyncio, json, os, pathlib, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = pathlib.Path(os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))).as_uri()
LANGS = next((a[7:].split(",") for a in sys.argv[1:] if a.startswith("--lang=")), ["ar", "en"])
failed = 0


def check(ok, label):
    global failed
    print(("ok    " if ok else "FAIL  ") + label)
    if not ok:
        failed += 1


async def open_page(browser, lang, fresh, route="home", extra=""):
    ctx = await browser.new_context(viewport={"width": 1366, "height": 768})
    await ctx.add_init_script("window.__MOCK_LANG=%s;window.__noMissed=true;%s%stry{localStorage.setItem('yajes.prefs.v1',%s);}catch(e){}"
                              % (json.dumps(lang), "window.__MOCK_FRESH=%s;" % json.dumps(fresh) if fresh else "", extra, json.dumps(json.dumps({"language": lang}))))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append(str(e)))
    await page.goto(WEBUI + "#" + route)
    await page.wait_for_timeout(1800)
    return ctx, page, errors


STRIP = """() => { const s = document.querySelector('.ui2-hero.onboard'); if (!s) return null;
  return { steps: [...s.querySelectorAll('.ui2-steps li')].map(li => li.className || 'todo'),
           current: [...s.querySelectorAll('.ui2-steps li')].findIndex(li => li.getAttribute('aria-current') === 'step'),
           primary: s.querySelectorAll('.button.primary').length,
           action: (s.querySelector('.button.primary') || {}).outerHTML || '' }; }"""


async def main():
    async with async_playwright() as p:
        browser = await p.chromium.launch()
        for lang in LANGS:
            for fresh, cur, attr in (("link", 1, 'data-action="connect"'), ("contacts", 2, 'data-action="import-contacts"')):
                ctx, page, errors = await open_page(browser, lang, fresh)
                strip = await page.evaluate(STRIP)
                check(strip is not None, f"{lang} {fresh}: strip shown on Home")
                if strip:
                    check(strip["current"] == cur, f"{lang} {fresh}: current step is {cur + 1} ({strip['steps']})")
                    check(strip["steps"][0] == "soft", f"{lang} {fresh}: Activate passed while the trial runs")
                    check(strip["primary"] == 1 and attr in strip["action"], f"{lang} {fresh}: one primary button that does the step")
                check(not await page.evaluate("!!document.querySelector('#modal-layer.open')"), f"{lang} {fresh}: no welcome window")
                check(not await page.evaluate("!!document.querySelector('.ytour, .yt-hole')"), f"{lang} {fresh}: no automatic tour")
                check(not errors, f"{lang} {fresh}: no page errors {errors[:1]}")
                await ctx.close()
            # Nothing sent yet: the strip waits on the first send.
            ctx, page, errors = await open_page(browser, lang, "send")
            strip = await page.evaluate(STRIP)
            check(strip is not None and strip["current"] == 3 and 'data-route="campaigns"' in strip["action"], f"{lang} send: First send is the step")
            await ctx.close()
            # A workspace that already sent: no strip, and it stays gone.
            ctx, page, errors = await open_page(browser, lang, "")
            check(await page.evaluate(STRIP) is None, f"{lang} done: no strip once every step is done")
            check(await page.evaluate("localStorage.getItem('yajes.firstsend.v1') === '1'"), f"{lang} done: first send remembered")
            # With a key the strip is finished for good (during the trial it comes back with Activate when the trial ends).
            await page.evaluate("(() => { const s = window.YAJES.ui.state(); s.trial = Object.assign({}, s.trial, { activated: true }); window.YAJES.ui.render(); })()")
            await page.wait_for_timeout(300)
            check(await page.evaluate("localStorage.getItem('yajes.onboard.done.v1') === '1'"), f"{lang} activated: finished for good")
            await ctx.close()
            # Trial ended without a key: Activate comes first.
            ctx, page, errors = await open_page(browser, lang, "contacts")
            await page.evaluate("(() => { const s = window.YAJES.ui.state(); s.trial = { active: false, ended: true, activated: false, days: 3, daysLeft: 0, hoursLeft: 0 }; window.YAJES.ui.render(); })()")
            await page.wait_for_timeout(300)
            strip = await page.evaluate(STRIP)
            check(strip is not None and strip["current"] == 0 and 'license-activate' in strip["action"], f"{lang} trial ended: Activate is the step")
            await ctx.close()
            # QR scanned on WhatsApp accounts: Home with the next step, and a toast.
            ctx, page, errors = await open_page(browser, lang, "link", route="accounts")
            await page.evaluate("window.__MOCK_ACC_STATUS='connected'; window.YAJES.accounts.reload();")
            await page.wait_for_timeout(1200)
            check(await page.evaluate("location.hash") == "#home", f"{lang} QR linked on Accounts: moved to Home")
            strip = await page.evaluate(STRIP)
            check(strip is not None and strip["current"] == 2, f"{lang} QR linked: Add contacts is the step")
            check(await page.evaluate("document.querySelectorAll('.toast.success').length") >= 1, f"{lang} QR linked: success toast")
            check(not errors, f"{lang} QR: no page errors {errors[:1]}")
            await ctx.close()
        await browser.close()
    print(f"ONBOARDING: {failed} failed")
    sys.exit(1 if failed else 0)

asyncio.run(main())
