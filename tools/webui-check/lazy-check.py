#!/usr/bin/env python3
"""1.0.28 lazy page scripts: the workspace starts without pages/leads.js, leads-import.js and pages/campaign-run.js, and
nothing is lost because of it. Usage: python tools/webui-check/lazy-check.py [--chrome]
Checks (Arabic + English): the three files are not loaded at start, and are read in the background once idle; Maps and campaign-run progress that arrives before
they load is handed to them once in (in order); #leads, #campaign-run and #campaign-results open from a cold start;
a burst of state pushes redraws the page once and listsSame keeps the lists; the Contacts chips still get the Maps
leads count; the long Contacts list draws the rows on screen at any scroll
position and redraws in blocks (not every frame); search fields answer after typing; no page or console errors."""
import asyncio, json, os, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
CHROME = "--chrome" in sys.argv
LAZY = ["pages/leads.js", "leads-import.js", "pages/campaign-run.js"]
results = []

def check(name, ok, detail=""):
    results.append(ok)
    print(("ok    " if ok else "FAIL  ") + name + ("" if ok else "  -> " + str(detail)[:200]))

# Captures the app's host-message listener so the check can send Maps / campaign-run progress like the app does.
HOOK = """(function () { var wv = window.chrome && window.chrome.webview; if (!wv) return; var add = wv.addEventListener; window.__hostFns = [];
  wv.addEventListener = function (n, f) { if (n === 'message') window.__hostFns.push(f); return add.apply(this, arguments); };
  window.__host = function (m) { window.__hostFns.forEach(function (f) { f({ data: m }); }); }; })();"""

async def context(browser, lang, start, wait=1500):
    ctx = await browser.new_context(viewport={"width": 1280, "height": 800})
    await ctx.add_init_script("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    await ctx.add_init_script(HOOK)
    page = await ctx.new_page()
    errors, loaded = [], []
    page.on("pageerror", lambda e: errors.append(str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    page.on("request", lambda r: loaded.append(r.url.split("/WebUI/")[-1].split("?")[0]))
    await page.goto("file://" + WEBUI + "#" + start)
    await page.wait_for_timeout(wait)
    return ctx, page, errors, loaded

async def run(browser, lang):
    p = lang + " "
    # 1) Cold start on Home: the three files are not loaded.
    ctx, page, errors, loaded = await context(browser, lang, "home")
    for f in LAZY: check(p + "start: " + f + " is not loaded at start", f not in loaded, loaded)
    # 2) Progress that arrives before the page script is kept and handed over, in order, once it is in.
    await page.evaluate("""() => {
      window.__seen = [];
      window.__host({ type: 'campaign-run', run: { active: true, id: 'r1', state: 'sending', name: 'A', sent: 1, total: 3 }, rows: [], rowBase: 0 });
      window.__host({ type: 'campaign-run', run: { active: true, id: 'r1', state: 'sending', name: 'A', sent: 2, total: 3 }, rows: [], rowBase: 0 });
      window.__host({ type: 'maps', kind: 'engine', phase: 'downloading', percent: 10 });
      // Wrap the handlers the moment they register, to see what they receive.
      const ev = window.YAJES.events = window.YAJES.events || {};
      ['campaignRun', 'maps'].forEach((k) => { let fn = ev[k]; Object.defineProperty(ev, k, { configurable: true, get: () => fn && ((m) => { window.__seen.push(k + ':' + ((m.run && m.run.sent) || m.phase)); return fn(m); }), set: (v) => { fn = v; } }); });
    }""")
    await page.wait_for_timeout(1500)
    seen = await page.evaluate("window.__seen")
    check(p + "events: campaign-run progress sent before its script loaded reaches it in order", seen[:2] == ["campaignRun:1", "campaignRun:2"] or ["campaignRun:1", "campaignRun:2"] == [x for x in seen if x.startswith("campaignRun")], seen)
    check(p + "events: Maps progress sent before leads.js loaded reaches it", "maps:downloading" in seen, seen)
    check(p + "events: the scripts were loaded for it", "pages/campaign-run.js" in loaded and "pages/leads.js" in loaded, loaded)
    check(p + "events: no page or console errors", not errors, errors)
    # 2a) State pushes: a burst redraws the page once; listsSame keeps the contacts the page already has.
    res = await page.evaluate("""async () => {
      const s = JSON.parse(JSON.stringify(window.YAJES.ui.state()));
      const page = () => document.querySelector('#content .page');
      let redraws = 0; const mo = new MutationObserver((rs) => rs.forEach((r) => r.addedNodes.forEach((n) => { if (n.nodeType === 1 && n.classList.contains('page')) redraws++; })));
      mo.observe(document.getElementById('content'), { childList: true });
      for (let i = 0; i < 10; i++) window.__host({ type: 'state', state: s });
      await new Promise((r) => setTimeout(r, 300));
      mo.disconnect();
      const before = window.YAJES.ui.state().contacts.length;
      const lite = Object.assign({}, s, { contacts: null, groups: null, recentChats: null, listsSame: true });
      window.__host({ type: 'state', state: lite });
      await new Promise((r) => setTimeout(r, 200));
      const kept = window.YAJES.ui.state().contacts.length;
      window.__host({ type: 'state', state: Object.assign({}, s, { contacts: s.contacts.slice(0, 5), counts: { contacts: 5, groups: s.counts.groups } }) });
      await new Promise((r) => setTimeout(r, 200));
      const changed = window.YAJES.ui.state().contacts.length;
      window.__host({ type: 'state', state: s });
      await new Promise((r) => setTimeout(r, 200));
      return { redraws, before, kept, changed, page: !!page() };
    }""")
    check(p + "state: 10 pushes in a row redraw the page once", res["redraws"] == 1 and res["page"], res)
    check(p + "state: a push with listsSame keeps the contacts the page has", res["before"] == 2000 and res["kept"] == 2000, res)
    check(p + "state: a push with new lists replaces them", res["changed"] == 5, res)
    await ctx.close()
    # 2b) Left idle after start, Leads and the campaign run are read in the background (instant to open later).
    ctx, page, errors, loaded = await context(browser, lang, "home", 7000)
    check(p + "idle: leads.js and campaign-run.js are read in the background after start", "pages/leads.js" in loaded and "pages/campaign-run.js" in loaded, loaded[-6:])
    check(p + "idle: no page or console errors", not errors, errors)
    await ctx.close()
    # 3) Each lazy route opens from a cold start (deep link) and draws its page.
    for route, sel in (("leads", "#content .page"), ("campaign-run", "#content .page"), ("campaign-results", "#content .page")):
        ctx, page, errors, loaded = await context(browser, lang, route, 2500)
        info = await page.evaluate("() => ({ r: document.body.getAttribute('data-page-route'), page: !!document.querySelector(%s), boot: !!document.querySelector('#content .boot-screen') })" % json.dumps(sel))
        check(p + "cold open #" + route + " draws the page", info["r"] == route and info["page"] and not info["boot"], info)
        check(p + "cold open #" + route + ": no page or console errors", not errors, errors)
        await ctx.close()
    # 4) Contacts: the Maps leads count reaches the Audience chips (leads.js is loaded for it).
    ctx, page, errors, loaded = await context(browser, lang, "contacts", 2500)
    stat = await page.evaluate("() => window.YAJES.leadsStats && window.YAJES.leadsStats.places")
    check(p + "contacts: Maps leads count is published for the chips", stat == 215, stat)
    # 5) Searches answer after typing (debounced, not dropped).
    # Long list (rows drawn in blocks): whatever the scroll position, the rows on screen are drawn.
    cover = await page.evaluate("""async () => {
      const sc = document.getElementById('cg-scroll'); const bad = []; let redraws = 0;
      const body = document.getElementById('cg-body'); new MutationObserver(() => redraws++).observe(body, { childList: true });
      for (const top of [0, 37, 400, 1234, 5000, 20000, 50000, 71000, 300]) {
        sc.scrollTop = top; await new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
        const view = sc.getBoundingClientRect(); const head = sc.querySelector('thead').getBoundingClientRect().height;
        const rows = Array.from(body.querySelectorAll('tr[data-cg-row]')).map((tr) => tr.getBoundingClientRect());
        if (!rows.length || rows[0].top > view.top + head + 1 || rows[rows.length - 1].bottom < Math.min(view.bottom, view.top + sc.scrollHeight - sc.scrollTop) - 1) bad.push(top);
      }
      redraws = 0; sc.scrollTop = 0; await new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
      redraws = 0;
      for (let i = 1; i <= 10; i++) { sc.scrollTop = i * 20; await new Promise((r) => requestAnimationFrame(r)); }
      return { bad, redraws };
    }""")
    check(p + "contacts: the rows on screen are drawn at every scroll position", not cover["bad"], cover)
    check(p + "contacts: a short scroll (200 px) redraws the rows at most once", cover["redraws"] <= 1, cover)
    bar = await page.query_selector("form[data-x21-maps]")
    check(p + "contacts: the one-line Google Maps search shows", bar is not None)
    tall = await page.evaluate("() => document.getElementById('cg-scroll').scrollHeight")
    await page.fill("#contacts-search", "أحمد")
    await page.wait_for_timeout(600)
    rows = await page.evaluate("() => [document.querySelectorAll('#cg-body tr[data-cg-row]').length, document.getElementById('cg-scroll').scrollHeight]")
    check(p + "contacts: search narrows the rows after typing (2000 -> 250 matches)", rows[0] > 0 and rows[1] < tall / 4, (tall, rows))
    check(p + "contacts: no page or console errors", not errors, errors)
    await ctx.close()
    # The Maps one-line search from a cold start: opens Leads (loading it) and hands the words over.
    ctx, page, errors, loaded = await context(browser, lang, "contacts", 2000)
    if await page.query_selector("form[data-x21-maps]"):
        await page.fill("form[data-x21-maps] input[name=what]", "مطاعم")
        await page.fill("form[data-x21-maps] input[name=where]", "الرياض")
        await page.evaluate("window.__mockLog.length = 0")
        await page.evaluate("document.querySelector('form[data-x21-maps]').requestSubmit()")
        await page.wait_for_timeout(1500)
        info = await page.evaluate("() => ({ route: document.body.getAttribute('data-page-route'), saved: JSON.stringify(window.__mapsSaved || null), log: window.__mockLog.slice() })")
        check(p + "maps bar: opens Leads and starts the search with the words typed", info["route"] == "leads" and "مطاعم" in info["saved"] and "maps-start" in info["log"], info)
    else:
        check(p + "maps bar: shows on a cold start", False, "no form[data-x21-maps]")
    check(p + "maps bar: no page or console errors", not errors, errors)
    await ctx.close()
    ctx, page, errors, loaded = await context(browser, lang, "auto-reply", 2500)
    if await page.query_selector("#ar-search"):
        before = await page.evaluate("() => document.getElementById('ar-content').innerText")
        await page.fill("#ar-search", "zzzzqqq")
        await page.wait_for_timeout(600)
        after = await page.evaluate("() => document.getElementById('ar-content').innerText")
        await page.fill("#ar-search", "")
        await page.wait_for_timeout(600)
        back = await page.evaluate("() => document.getElementById('ar-content').innerText")
        check(p + "auto-reply: search filters the rules after typing and clearing brings them back", before != after and back == before, (len(before), len(after), len(back)))
    else:
        check(p + "auto-reply: search field is there", False, "no #ar-search")
    check(p + "auto-reply: no page or console errors", not errors, errors)
    await ctx.close()


async def main():
    async with async_playwright() as pw:
        browser = await pw.chromium.launch(args=["--no-sandbox"], channel="chrome" if CHROME else None)
        for lang in ("ar", "en"): await run(browser, lang)
        await browser.close()
    failed = results.count(False)
    print(f"LAZY: {len(results)} checks, {failed} failed")
    sys.exit(1 if failed else 0)

asyncio.run(main())
