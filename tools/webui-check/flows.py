#!/usr/bin/env python3
"""1.0.26 end-to-end flows of the Web UI against the mocked bridge (runs in CI after ux-check.py).

Usage: python tools/webui-check/flows.py [--chrome] [--lang=ar,en]
Each flow clicks through a real screen the way a user does and checks what the page sent to the app (the mock records
it) and what it shows. Fails (exit 1) on any failed step, page error or console error. Flows:
  smart-list      Contacts > Smart list: the dialog opens, counts matching contacts live, saves the rule.
  restore         Contacts footer: removed contacts are counted and Restore brings them back.
  picker          Campaign audience > Pick contacts: 2000 contacts, only the rows on screen are drawn, Select all /
                  Deselect all / count, Cancel discards, the footer (Cancel / Done) stays inside the window.
  maps-auto       Leads > New search: "Keep it up to date" shows the list field and saves autoAdd + daily.
  modal-fit       Every dialog opened above fits a 1280x720 window (no clipping, footer visible).
  keyboard        Tab reaches the side bar and the focused control shows a focus ring; Esc closes a dialog.
  icons           The vendored Lucide set is loaded (no CDN) and used for the side bar icons.
"""
import asyncio, json, os, pathlib, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
CHROME = "--chrome" in sys.argv
LANGS = ["ar", "en"]
for a in sys.argv[1:]:
    if a.startswith("--lang="): LANGS = a[7:].split(",")

results = []


def numbers(text):
    import re
    digits = str(text).translate(str.maketrans("٠١٢٣٤٥٦٧٨٩", "0123456789")).replace(",", "").replace("٬", "")
    return [int(x) for x in re.findall(r"\d+", digits)]


def check(lang, flow, name, ok, detail=""):
    results.append((lang, flow, name, bool(ok), detail))


async def modal_fits(page):
    return await page.evaluate("""() => {
      const m = document.querySelector('#modal-layer .modal');
      if (!m) return { open: false };
      const r = m.getBoundingClientRect();
      const a = m.querySelector('.modal-actions');
      const ar = a ? a.getBoundingClientRect() : null;
      return { open: true, top: r.top, bottom: r.bottom, left: r.left, right: r.right, h: innerHeight, w: innerWidth,
               actionsVisible: !!ar && ar.bottom <= innerHeight + 1 && ar.top >= 0 && ar.height > 0 };
    }""")


def fits(info):
    return info.get("open") and info["top"] >= -1 and info["bottom"] <= info["h"] + 1 and info["left"] >= -1 and info["right"] <= info["w"] + 1 and info["actionsVisible"]


async def close_modal(page):
    await page.evaluate("document.querySelectorAll('#modal-layer [data-modal-close]').forEach(b=>b.click())")
    await page.wait_for_timeout(200)


async def flows(browser, lang):
    ctx = await browser.new_context(viewport={"width": 1280, "height": 720})
    await ctx.add_init_script("window.__noMissed=true;window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    page.set_default_timeout(5000)
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    await page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
    await page.wait_for_timeout(1500)

    # ---- icons ----------------------------------------------------------------------------------------------------
    info = await page.evaluate("""() => ({ lucide: !!window.YAJES_LUCIDE && Object.keys(window.YAJES_LUCIDE).length,
      home: (document.querySelector('.sidebar .nav-item[data-route="home"] svg') || {}).innerHTML || '',
      cdn: Array.from(document.scripts).concat(Array.from(document.querySelectorAll('link[rel=stylesheet]'))).map(e => e.src || e.href).filter(u => /^https?:/.test(u)) })""")
    check(lang, "icons", "Lucide subset loaded", info["lucide"] and info["lucide"] >= 60, str(info["lucide"]))
    check(lang, "icons", "side bar uses the Lucide house icon", "M15 21v-8a1 1 0 0 0-1-1h-4" in info["home"], info["home"][:80])
    check(lang, "icons", "no script or style from the internet", not info["cdn"], ", ".join(info["cdn"][:3]))

    # ---- smart list -----------------------------------------------------------------------------------------------
    await page.evaluate("location.hash='contacts'")
    await page.wait_for_timeout(1800)
    button = await page.query_selector("[data-cg-smart]")
    check(lang, "smart-list", "Contacts shows the Smart list button", button is not None)
    if button:
        await button.click()
        await page.wait_for_timeout(700)
        check(lang, "smart-list", "dialog fits the window", fits(await modal_fits(page)), json.dumps(await modal_fits(page)))
        count = await page.inner_text("#sl-count") if await page.query_selector("#sl-count") else ""
        check(lang, "smart-list", "an empty rule asks for a condition (no request sent)", count.strip() != "" and await page.evaluate("!window.__rulePreview"), count)
        await page.select_option("#sl-city", "جدة")
        await page.wait_for_timeout(700)
        count = await page.inner_text("#sl-count")
        check(lang, "smart-list", "the count follows the conditions", "600" in count or "٦٠٠" in count, count)
        await page.fill("#sl-name", "عملاء جدة")
        await page.click("#modal-layer .modal-actions .button.primary")
        await page.wait_for_timeout(600)
        saved = await page.evaluate("window.__ruleSaved || null")
        check(lang, "smart-list", "Save sends the rule", bool(saved) and saved.get("rule", {}).get("city") == "جدة" and saved.get("name") == "عملاء جدة", json.dumps(saved, ensure_ascii=False))
        check(lang, "smart-list", "the dialog closes after saving", not (await modal_fits(page)).get("open"))

    # ---- restore removed contacts ---------------------------------------------------------------------------------
    restore = await page.query_selector("[data-cg-restore]")
    check(lang, "restore", "the footer counts removed contacts and offers Restore", restore is not None)
    if restore:
        await restore.click()
        await page.wait_for_timeout(900)
        toast = await page.evaluate("Array.from(document.querySelectorAll('.toast')).map(t=>t.innerText).join(' | ')")
        check(lang, "restore", "Restore says how many came back", "40" in toast or "٤٠" in toast, toast)
        check(lang, "restore", "the Restore link is gone afterwards", await page.query_selector("[data-cg-restore]") is None)

    # ---- contact picker --------------------------------------------------------------------------------------------
    await page.evaluate("location.hash='quick-send'")
    await page.wait_for_timeout(1500)
    pick = await page.query_selector('[data-ap] [data-ap-action="pick"]')
    if not pick:
        await page.evaluate("location.hash='campaigns'")
        await page.wait_for_timeout(1500)
        pick = await page.query_selector('[data-ap] [data-ap-action="pick"]')
    check(lang, "picker", "the audience has Pick contacts", pick is not None)
    if pick:
        await pick.click()
        await page.wait_for_timeout(700)
        fit = await modal_fits(page)
        check(lang, "modal-fit", "contact picker fits 1280x720 with its footer visible", fits(fit), json.dumps(fit))
        drawn = await page.evaluate("document.querySelectorAll('#ap-list .ap-pick-row').length")
        check(lang, "picker", "2000 contacts: only the rows on screen are drawn", 0 < drawn < 200, str(drawn))
        await page.evaluate("document.getElementById('ap-list').scrollTop = 30000")
        await page.wait_for_timeout(250)
        later = await page.evaluate("Array.from(document.querySelectorAll('#ap-list .ap-pick-row small')).map(e=>e.textContent)")
        check(lang, "picker", "scrolling draws the rows further down", bool(later) and later[0] != "966510000000", later[:1])
        await page.click('[data-ap-pick="all"]')
        await page.wait_for_timeout(200)
        picked = await page.inner_text("#ap-picked")
        nums = numbers(picked)
        check(lang, "picker", "Select all picks every contact (n of n)", len(nums) == 2 and nums[0] == nums[1] and nums[0] > 0, picked)
        checked = await page.evaluate("Array.from(document.querySelectorAll('#ap-list input[type=checkbox]')).every(i=>i.checked)")
        check(lang, "picker", "drawn rows show as picked", checked)
        await page.click('[data-ap-pick="clear"]')
        await page.wait_for_timeout(200)
        picked = await page.inner_text("#ap-picked")
        nums = numbers(picked)
        check(lang, "picker", "Deselect all clears the count", len(nums) == 2 and nums[0] == 0, picked)
        await page.fill("#ap-search", "أحمد العتيبي 8")
        await page.wait_for_timeout(250)
        shown = await page.evaluate("document.querySelectorAll('#ap-list .ap-pick-row').length")
        check(lang, "picker", "search narrows the list", 0 < shown < 200, str(shown))
        await page.click('[data-ap-pick="all"]')
        await page.click("#modal-layer .modal-actions .button:not(.primary)")
        await page.wait_for_timeout(300)
        summary = await page.evaluate("(document.querySelector('[data-ap] [data-ap-action=pick]')||{}).innerText||''")
        check(lang, "picker", "Cancel discards the picks", not any(ch.isdigit() for ch in summary.replace("٠", "0")), summary)

    # ---- Maps: add new leads automatically --------------------------------------------------------------------------
    await page.evaluate("location.hash='leads'")
    await page.wait_for_timeout(1500)
    chip = await page.query_selector(".la-chip")
    check(lang, "maps-auto", "a saved search with auto-add shows its chip", chip is not None)
    edit = await page.query_selector('[data-leads-action="edit"][data-job="j1"]')
    check(lang, "maps-auto", "the saved search can be edited", edit is not None)
    if edit:
        await edit.click()
        await page.wait_for_timeout(700)
        fit = await modal_fits(page)
        check(lang, "modal-fit", "saved-search dialog fits 1280x720", fits(fit), json.dumps(fit))
        on = await page.is_checked("#leads-job-auto")
        check(lang, "maps-auto", "the switch shows it is on", on)
        visible = await page.is_visible("#leads-job-auto-list")
        check(lang, "maps-auto", "the list field shows while it is on", visible)
        await page.click("#leads-job-auto")
        await page.wait_for_timeout(100)
        check(lang, "maps-auto", "the list field hides when it is off", not await page.is_visible("#leads-job-auto-list"))
        await page.click("#leads-job-auto")
        await page.fill("#leads-job-auto-list", "عيادات مكة")
        await page.click("#modal-layer .modal-actions .button.primary")
        await page.wait_for_timeout(600)
        saved = await page.evaluate("window.__mapsSaved || null")
        check(lang, "maps-auto", "Save sends autoAdd, the list and the daily refresh", bool(saved) and saved.get("autoAdd") is True and saved.get("daily") is True and saved.get("autoList") == "عيادات مكة", json.dumps(saved, ensure_ascii=False))

    # ---- keyboard -------------------------------------------------------------------------------------------------
    await page.evaluate("location.hash='home'")
    await page.reload()
    await page.wait_for_timeout(1500)
    await page.keyboard.press("Tab")
    first = await page.evaluate("(() => { const e = document.activeElement; return { cls: e.className || '', tag: e.tagName, text: (e.innerText||'').trim().slice(0,40) }; })()")
    check(lang, "keyboard", "the first Tab goes to Skip to content", "skip-link" in str(first["cls"]), json.dumps(first, ensure_ascii=False))
    for _ in range(3):
        await page.keyboard.press("Tab")
    ring = await page.evaluate("(() => { const e = document.activeElement; const cs = getComputedStyle(e); return { tag: e.tagName, outline: cs.outlineStyle + ' ' + cs.outlineWidth, shadow: cs.boxShadow }; })()")
    check(lang, "keyboard", "the focused control shows a focus ring", ring["outline"].split()[0] != "none" or ring["shadow"] != "none", json.dumps(ring))
    await page.evaluate("location.hash='contacts'")
    await page.wait_for_timeout(900)
    smart = await page.query_selector("[data-cg-smart]")
    if smart:
        await smart.click()
        await page.wait_for_timeout(500)
        await page.keyboard.press("Escape")
        await page.wait_for_timeout(300)
        check(lang, "keyboard", "Esc closes a dialog", not (await modal_fits(page)).get("open"))
    unlabeled = await page.evaluate("""() => Array.from(document.querySelectorAll('#content button, #content input:not([type=hidden]), #content select')).filter(e => {
        if (e.offsetParent === null) return false;
        const name = (e.getAttribute('aria-label') || e.getAttribute('title') || (e.innerText || '').trim() || e.getAttribute('placeholder') || '');
        const lab = e.id && document.querySelector('label[for="' + e.id + '"]');
        return !name && !lab && !e.closest('label');
      }).map(e => e.outerHTML.slice(0, 90))""")
    check(lang, "keyboard", "every visible control on Contacts has a name for screen readers", not unlabeled, "; ".join(unlabeled[:3]))

    check(lang, "errors", "no page or console errors", not errors, "; ".join(errors[:3]))
    await ctx.close()


async def run_accounts(browser, lang):
    """1.0.28: the run page shows per-number pending (still to send) next to sent / delivered / failed."""
    ctx = await browser.new_context(viewport={"width": 1280, "height": 720})
    await ctx.add_init_script("window.__noMissed=true;window.__MOCK_RUN=true;window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    await page.goto(pathlib.Path(WEBUI).as_uri() + "#campaign-run")
    await page.wait_for_timeout(1800)
    chips = await page.eval_on_selector_all(".p0-acc-pending", "els => els.map(e => e.innerText)")
    check(lang, "run-accounts", "each number shows how many are still to send", len(chips) == 2 and 12 in numbers(chips[0]) and 15 in numbers(chips[1]), json.dumps(chips, ensure_ascii=False))
    check(lang, "run-accounts", "no raw i18n key in the pending chip", not any("acc.pending" in c for c in chips), json.dumps(chips, ensure_ascii=False))
    check(lang, "run-accounts", "no page errors", not errors, "; ".join(errors[:3]))
    await ctx.close()


async def run():
    async with async_playwright() as p:
        launch = dict(args=["--no-sandbox"])
        if CHROME:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in LANGS:
            await flows(browser, lang)
            await run_accounts(browser, lang)
        await browser.close()
    failed = [r for r in results if not r[3]]
    for lang, flow, name, ok, detail in results:
        print(("ok    " if ok else "FAIL  ") + lang + " " + flow + ": " + name + ("" if ok or not detail else " -> " + detail))
    print("FLOWS: %d checks, %d failed" % (len(results), len(failed)))
    return 1 if failed else 0

sys.exit(asyncio.run(run()))
