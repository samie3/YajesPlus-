"""1.0.35 layout check of the Web UI with the mocked bridge (runs in CI after ux-check.py).

Usage: python tools/webui-check/layout-check.py [--chrome] [--lang=ar,en] [--vp=1366x768,1920x1080] [--themes=light,dark]
       [--routes=home,campaigns,...]

The 1.0.35 audit found four things the other checks did not measure; each one is a check here, on every main route in
Arabic and English, light and dark, at 1366x768 and 1920x1080. Fails (exit 1) on:
  tiny-icon    an icon inside a visible button drawn smaller than 12 px (the "Quick guide" button next to the page
               tips was squeezed to a 10 px dot by the page bar's button padding)
  cut-cell     a table cell whose text is cut by the cell with no ellipsis (Map leads "تمت مراسلتهم" showed as
               "تمت مراسلتهد" in a 104 px status column)
  ltr-cut      Arabic: text that starts with Latin letters or digits (time zones, phone numbers, ids) cut by an
               ellipsis inside a right-to-left box, so its START is hidden ("…0 Dublin, Edinburgh" instead of "UTC+00:00 …")
  cut-select   a drop-down whose chosen entry is wider than the box (the account picker on Contacts showed
               "le1 (+966500000001)" for "Profile1 (+966500000001) · Connected")
Also fails on page errors and console errors.
"""
import asyncio, json, os, pathlib, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
OPT = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else "1") for a in sys.argv[1:] if a.startswith("--")}
LANGS = OPT.get("lang", "ar,en").split(",")
VIEWPORTS = [tuple(int(x) for x in v.split("x")) for v in OPT.get("vp", "1366x768,1920x1080").split(",")]
THEMES = OPT.get("themes", "light,dark").split(",")
ROUTES = OPT.get("routes", "home,campaigns,schedules,templates,campaign-run,contacts,leads,saved-numbers,accounts,settings,auto-reply,tools,campaigns@assisted,campaigns@cloud,campaigns@cloud-run,campaigns@assisted-run,settings@integrations").split(",")
# 1.0.36: "route@variant" opens a route in a given state of the Send screen's way to send (send-methods.js) or a Settings
# tab: @assisted / @cloud = that way chosen, @cloud-run / @assisted-run = a send of that way in progress,
# @integrations = Settings > Connections (the Cloud API card).
VARIANTS = {
    "assisted": "localStorage.setItem('yajes.sendmethod.v1','assisted');window.__MOCK_SM_SESSION='';",
    "cloud": "localStorage.setItem('yajes.sendmethod.v1','cloud');window.__MOCK_SM_SESSION='';",
    "cloud-run": "localStorage.setItem('yajes.sendmethod.v1','cloud');window.__MOCK_SM_SESSION='cloud';",
    "assisted-run": "localStorage.setItem('yajes.sendmethod.v1','assisted');window.__MOCK_SM_SESSION='assisted';",
    "integrations": "",
}

PROBE = r"""() => {
  const out = { tinyIcon: [], cutCell: [], ltrCut: [], cutSelect: [] };
  const visible = (el) => { const r = el.getBoundingClientRect(); if (r.width < 1 || r.height < 1) return false;
    if (r.bottom < 0 || r.top > innerHeight || r.right < 0 || r.left > innerWidth) return false;
    const cs = getComputedStyle(el); return cs.visibility !== 'hidden' && cs.display !== 'none' && +cs.opacity !== 0; };
  const name = (el) => el.tagName.toLowerCase() + (el.id ? '#' + el.id : '') + (el.className && typeof el.className === 'string' ? '.' + el.className.trim().split(/\s+/).slice(0, 2).join('.') : '');
  const path = (el) => { const p = []; for (let e = el; e && e !== document.body && p.length < 3; e = e.parentElement) p.unshift(name(e)); return p.join(' > '); };
  const modal = document.querySelector('#modal-layer');
  const skip = (el) => modal && modal.contains(el) && !modal.children.length;
  document.querySelectorAll('button svg, .button svg, [role=button] svg').forEach((svg) => {
    const host = svg.closest('button, .button, [role=button]');
    if (!host || !visible(host) || !visible(svg) || skip(host)) return;
    const r = svg.getBoundingClientRect();
    if (r.width < 12 || r.height < 12) out.tinyIcon.push({ el: path(host), w: Math.round(r.width), h: Math.round(r.height), tip: host.getAttribute('aria-label') || host.title || '' });
  });
  document.querySelectorAll('td, th').forEach((cell) => {
    if (!visible(cell)) return;
    const cs = getComputedStyle(cell);
    const text = (cell.innerText || '').trim();
    if (!text || cs.overflowX === 'visible') return;
    if (cell.scrollWidth > cell.clientWidth + 2) {
      // An ellipsis only shortens plain inline text: a box inside the cell (inline-flex badge, inline-block) is cut
      // without one, so the cell counts as ellipsized only when every child box that sticks out has its own ellipsis.
      const box = cell.getBoundingClientRect();
      const sticking = [...cell.querySelectorAll('*')].filter((e) => { const r = e.getBoundingClientRect(); return r.width && (r.left < box.left - 1 || r.right > box.right + 1); });
      const ell = sticking.length
        ? sticking.every((e) => { const c = getComputedStyle(e); return c.display === 'inline' ? cs.textOverflow === 'ellipsis' : (c.textOverflow === 'ellipsis' && c.overflowX !== 'visible'); })
        : cs.textOverflow === 'ellipsis';
      const scrolls = /(auto|scroll)/.test(cs.overflowX);
      if (!ell && !scrolls) out.cutCell.push({ el: path(cell), text: text.slice(0, 40), need: cell.scrollWidth, have: cell.clientWidth });
    }
  });
  if (document.documentElement.dir === 'rtl') {
    document.querySelectorAll('body *').forEach((el) => {
      if (!visible(el) || el.children.length > 1) return;
      const cs = getComputedStyle(el);
      if (cs.textOverflow !== 'ellipsis' || el.scrollWidth <= el.clientWidth + 1) return;
      const text = (el.textContent || '').trim();
      if (!/^[A-Za-z0-9+(]/.test(text)) return;
      if (cs.direction === 'rtl' && cs.unicodeBidi !== 'plaintext') out.ltrCut.push({ el: path(el), text: text.slice(0, 40) });
    });
  }
  const canvas = document.createElement('canvas').getContext('2d');
  document.querySelectorAll('select').forEach((sel) => {
    if (!visible(sel) || sel.selectedIndex < 0) return;
    const cs = getComputedStyle(sel);
    canvas.font = cs.fontWeight + ' ' + cs.fontSize + ' ' + cs.fontFamily;
    const text = sel.options[sel.selectedIndex].text;
    const need = canvas.measureText(text).width;
    const have = sel.clientWidth - parseFloat(cs.paddingLeft) - parseFloat(cs.paddingRight);
    if (need > have + 1) out.cutSelect.push({ el: path(sel), text: text.slice(0, 50), need: Math.round(need), have: Math.round(have) });
  });
  return out;
}"""


def prefs(lang, dark):
    p = {"language": lang}
    if dark:
        p["theme"] = "dark"
    return ("window.__MOCK_LANG=%s;window.__noMissed=true;try{localStorage.setItem('yajes.prefs.v1',%s);localStorage.setItem('yajes.onboarding.v1','skipped');"
            "localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(json.dumps(p))))


async def run_set(browser, lang, w, h, theme, problems):
    ctx = await browser.new_context(viewport={"width": w, "height": h})
    await ctx.add_init_script(prefs(lang, theme == "dark"))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    await page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
    await page.wait_for_timeout(1300)
    variant_page = None
    for r in ROUTES:
        errors.clear()
        route, _, variant = r.partition("@")
        if variant:
            # A fresh page per variant: the way to send is read once when the page loads.
            if variant_page:
                await variant_page.close()
            variant_page = await ctx.new_page()
            variant_page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
            variant_page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
            await variant_page.add_init_script(VARIANTS.get(variant, ""))
            await variant_page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
            await variant_page.wait_for_timeout(1300)
            if variant == "integrations":
                await variant_page.evaluate("location.hash='settings'")
                await variant_page.wait_for_timeout(500)
                await variant_page.evaluate("(document.querySelector('[data-settings-tab=integrations]')||{click(){}}).click()")
            else:
                await variant_page.evaluate("location.hash=%s" % json.dumps(route))
            await variant_page.wait_for_timeout(1100)
            await variant_page.evaluate("(document.getElementById('content')||{}).scrollTop = 0")
            await variant_page.wait_for_timeout(150)
            info = await variant_page.evaluate(PROBE)
        else:
            await page.evaluate("location.hash=%s" % json.dumps(r))
            await page.wait_for_timeout(800)
            await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click()); (document.getElementById('content')||{}).scrollTop = 0")
            await page.wait_for_timeout(150)
            info = await page.evaluate(PROBE)
        tag = f"{lang}-{w}x{h}-{theme}-{r}"
        for kind, rows in (("TINY-ICON", info["tinyIcon"]), ("CUT-CELL", info["cutCell"]), ("LTR-CUT", info["ltrCut"]), ("CUT-SELECT", info["cutSelect"])):
            seen = set()
            for row in rows:
                key = row["el"]
                if key in seen:
                    continue
                seen.add(key)
                problems.append(f"{kind} {tag} {json.dumps(row, ensure_ascii=False)}")
        for e in errors:
            problems.append(f"ERROR {tag} {e[:200]}")
    if variant_page:
        await variant_page.close()
    await ctx.close()


async def main():
    problems = []
    async with async_playwright() as p:
        launch = {"args": ["--no-sandbox"]}
        if "chrome" in OPT:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in LANGS:
            for (w, h) in VIEWPORTS:
                for theme in THEMES:
                    await run_set(browser, lang, w, h, theme, problems)
        await browser.close()
    for line in problems:
        print(line)
    views = len(LANGS) * len(VIEWPORTS) * len(THEMES) * len(ROUTES)
    print(f"layout-check: {views} views, {len(problems)} problems")
    return 1 if problems else 0

sys.exit(asyncio.run(main()))
