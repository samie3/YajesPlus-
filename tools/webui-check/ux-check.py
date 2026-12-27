#!/usr/bin/env python3
"""1.0.25 Web UI check with the mocked bridge, in Arabic and English at 1280x720 and 1920x1080 (runs in CI).

Usage: python tools/webui-check/ux-check.py <out_dir> [--chrome] [--no-shots]
  --chrome    use the installed Google Chrome (CI on windows-latest) instead of Playwright's own Chromium.
Fails (exit 1) on: a page error or console error, a raw i18n key on screen (any key of the app's own dictionaries),
mojibake, horizontal overflow (page, content area or top bar), a side bar that is not the five sections, a section tab
that does not open its route, or a tool merged into a section that no longer opens."""
import asyncio, json, os, pathlib, re, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
args = [a for a in sys.argv[1:] if not a.startswith("--")]
OUT = args[0] if args else "webui-ux-check"
CHROME = "--chrome" in sys.argv
SHOTS = "--no-shots" not in sys.argv
VIEWPORTS = [(1280, 720), (1920, 1080)]
LANGS = ["ar", "en"]
for a in sys.argv[1:]:
    if a.startswith("--lang="): LANGS = a[7:].split(",")
    if a.startswith("--vp="): VIEWPORTS = [tuple(int(x) for x in v.split("x")) for v in a[5:].split(",")]
MAIN_NAV = ["home", "campaigns", "contacts", "accounts", "settings"]
ADVANCED_NAV = ["auto-reply", "tools"]
ROUTES = ["home", "campaigns", "quick-send", "broadcast", "schedules", "templates", "contacts", "groups", "leads", "accounts", "warm-up",
          "group-warm-up", "settings", "safety", "auto-reply", "ai-reply", "tools", "number-checker", "active-members", "saved-numbers",
          "campaign-run", "activity", "overview", "send", "audience", "automation", "control", "composer"]
MOJIBAKE = re.compile(r"Ã[\u0080-\u00bf]|[ØÙ][\u0080-\u00bf\u0152-\u02dc\u2013-\u203a]|â€|ï»¿|\uFFFD")
DIRECTIONAL = re.compile(r"[\u200e\u200f]")

PROBE = r"""() => {
  const dicts = (window.YAJES && window.YAJES.i18n) || {};
  const keys = new Set();
  ['en', 'ar'].forEach((l) => Object.keys(dicts[l] || {}).forEach((k) => { if (/\./.test(k)) keys.add(k); }));
  const text = document.body.innerText;
  const raw = [];
  const tokens = text.match(/[A-Za-z][A-Za-z0-9_-]*(?:\.[A-Za-z0-9_-]+)+/g) || [];
  tokens.forEach((tk) => { if (keys.has(tk) && raw.indexOf(tk) < 0) raw.push(tk); });
  const attrs = [];
  document.querySelectorAll('[title],[aria-label],[data-tip],[placeholder]').forEach((el) => {
    ['title', 'aria-label', 'data-tip', 'placeholder'].forEach((a) => { const v = el.getAttribute(a); if (v && keys.has(v.trim()) && attrs.indexOf(v) < 0) attrs.push(v); });
  });
  const over = [];
  const W = innerWidth;
  document.querySelectorAll('#content *, .topbar *, .sidebar *').forEach((el) => {
    const r = el.getBoundingClientRect();
    if (!r.width || el.closest('[hidden], .vlist, .cp-vlist, .x21-tabs .panel-tabs, .table-wrap, .modal-layer, .leaflet-container')) return;
    if (getComputedStyle(el).position === 'fixed') return;
    for (let x = el, i = 0; x && i < 8; x = x.parentElement, i++) { const cs = getComputedStyle(x); if (/^rect\(0/.test(cs.clip) || x.classList.contains('sr-only')) return; }
    if (r.right > W + 1 || r.left < -1) over.push((typeof el.className === 'string' && el.className ? el.className : el.tagName).slice(0, 50));
  });
  const content = document.getElementById('content');
  const topbar = document.querySelector('.topbar');
  const tabs = document.querySelector('#screen-tabs .panel-tabs');
  const nav = Array.from(document.querySelectorAll('.sidebar .nav > .nav-group:first-child > .nav-item')).map((b) => b.getAttribute('data-route'));
  return {
    hash: location.hash, dir: document.documentElement.dir, screen: document.body.getAttribute('data-screen'), text: text,
    rawKeys: raw.concat(attrs), over: over.slice(0, 6),
    docOver: document.documentElement.scrollWidth > W + 1,
    contentOver: content ? content.scrollWidth > content.clientWidth + 1 : false,
    topbarOver: topbar ? topbar.scrollWidth > topbar.clientWidth + 1 : false,
    tabsClipped: tabs ? tabs.getBoundingClientRect().right > W + 1 || tabs.getBoundingClientRect().left < -1 : false,
    winScroll: document.scrollingElement.scrollHeight > innerHeight + 1,
    nav: nav, active: ((document.querySelector('.sidebar .nav-item.active') || {}).getAttribute || (() => null)).call(document.querySelector('.sidebar .nav-item.active'), 'data-route'),
    tabRoutes: Array.from(document.querySelectorAll('#screen-tabs [data-route]')).map((b) => b.getAttribute('data-route'))
  };
}"""


async def run():
    os.makedirs(OUT, exist_ok=True)
    report, problems = {}, []
    async with async_playwright() as p:
        launch = dict(args=["--no-sandbox"])
        if CHROME:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in LANGS:
            for (w, h) in VIEWPORTS:
                ctx = await browser.new_context(viewport={"width": w, "height": h})
                await ctx.add_init_script("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');localStorage.setItem('yajes.favorites.v1',JSON.stringify(['GroupFinder','PollReport']));localStorage.setItem('yajes.recent.v1',JSON.stringify(['GrabChatList']));}catch(e){}" % (json.dumps(lang), json.dumps(lang)))
                await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
                page = await ctx.new_page()
                errors = []
                page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
                page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
                await page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
                await page.wait_for_timeout(1500)
                for r in ROUTES:
                    errors.clear()
                    await page.evaluate("location.hash=%s" % json.dumps(r))
                    await page.wait_for_timeout(700)
                    await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click())")
                    info = await page.evaluate(PROBE)
                    text = info.pop("text")
                    name = f"{lang}-{w}x{h}-{r}"
                    bad = []
                    if errors: bad.append("errors: " + "; ".join(errors[:3]))
                    if info["rawKeys"]: bad.append("raw keys: " + ", ".join(info["rawKeys"][:5]))
                    moj = MOJIBAKE.findall(text)
                    if moj: bad.append("mojibake: " + "".join(moj[:5]))
                    if info["docOver"] or info["contentOver"] or info["topbarOver"] or info["tabsClipped"] or info["over"]:
                        bad.append("overflow: doc=%s content=%s topbar=%s tabs=%s %s" % (info["docOver"], info["contentOver"], info["topbarOver"], info["tabsClipped"], info["over"][:4]))
                    if info["winScroll"]: bad.append("the window scrolls (should be the content area only)")
                    if info["nav"] != MAIN_NAV: bad.append("side bar is %s" % info["nav"])
                    if info["dir"] != ("rtl" if lang == "ar" else "ltr"): bad.append("dir=" + info["dir"])
                    if SHOTS and r in ("home", "campaigns", "contacts", "accounts", "settings", "tools", "broadcast"):
                        await page.screenshot(path=os.path.join(OUT, name + ".png"))
                    report[name] = dict(info, problems=bad)
                    for b in bad: problems.append(f"{name}: {b}")
                # Every section tab opens its route (and stays in its section).
                for sec in ("campaigns", "accounts", "auto-reply", "settings"):
                    await page.evaluate("location.hash=%s" % json.dumps(sec)); await page.wait_for_timeout(500)
                    info = await page.evaluate(PROBE)
                    for tr in info["tabRoutes"]:
                        await page.click('#screen-tabs [data-route="%s"]' % tr); await page.wait_for_timeout(500)
                        got = await page.evaluate("location.hash")
                        if got != "#" + tr: problems.append(f"{lang}-{w}x{h}: tab {tr} on {sec} opened {got}")
                # Advanced folds open; favourites are in the side bar and reorder with Alt+Down.
                await page.evaluate("location.hash='home'"); await page.wait_for_timeout(500)
                # UI 2.0: Advanced is open until the user folds it; it folds and opens again.
                if await page.is_hidden('#nav-advanced-items .nav-item[data-route="tools"]'): problems.append(f"{lang}-{w}x{h}: Advanced is not open by default")
                await page.click("#nav-advanced-toggle"); await page.wait_for_timeout(200)
                if not await page.is_hidden('#nav-advanced-items .nav-item[data-route="tools"]'): problems.append(f"{lang}-{w}x{h}: Advanced does not fold")
                await page.click("#nav-advanced-toggle"); await page.wait_for_timeout(200)
                if await page.is_hidden('#nav-advanced-items .nav-item[data-route="tools"]'): problems.append(f"{lang}-{w}x{h}: Advanced does not open")
                favs = await page.evaluate("Array.from(document.querySelectorAll('#nav-favorites-items .nav-fav')).map(e=>e.getAttribute('data-fav-id'))")
                if favs != ["GroupFinder", "PollReport"]: problems.append(f"{lang}-{w}x{h}: favourites {favs}")
                await page.focus('#nav-favorites-items .nav-fav[data-fav-id="GroupFinder"] .nav-item'); await page.keyboard.press("Alt+ArrowDown"); await page.wait_for_timeout(200)
                favs = await page.evaluate("JSON.parse(localStorage.getItem('yajes.favorites.v1'))")
                if favs != ["PollReport", "GroupFinder"]: problems.append(f"{lang}-{w}x{h}: reorder saved {favs}")
                await page.evaluate("localStorage.setItem('yajes.favorites.v1',JSON.stringify(['GroupFinder','PollReport']))")
                # Tools merged into a section still open, as that section.
                for tool, want in (("BroadcastStudio", "send"), ("SafetyCenter", "settings"), ("WhatsAppWarmer", "whatsapp"), ("AIReply", "automation")):
                    await page.evaluate("location.hash='tools'"); await page.wait_for_timeout(400)
                    await page.click('.ux25-moved [data-tool-id="%s"]' % tool); await page.wait_for_timeout(700)
                    screen = await page.evaluate("document.body.getAttribute('data-screen')")
                    if screen != want: problems.append(f"{lang}-{w}x{h}: moved tool {tool} opened screen {screen}")
                await ctx.close()
        await browser.close()
    with open(os.path.join(OUT, "report.json"), "w", encoding="utf-8") as f:
        json.dump({"report": report, "problems": problems}, f, ensure_ascii=False, indent=1)
    print("checked %d views (%s, %s)" % (len(report), "ar+en", ", ".join("%dx%d" % v for v in VIEWPORTS)))
    for line in problems: print("PROBLEM", line)
    print("PROBLEMS:", len(problems))
    return 1 if problems else 0

sys.exit(asyncio.run(run()))
