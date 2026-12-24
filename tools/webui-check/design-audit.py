#!/usr/bin/env python3
"""1.0.28 design audit of the Web UI with the mocked bridge (not shipped). Screenshots + measured design problems.

Usage: python tools/webui-check/design-audit.py <out_dir> [--lang=ar,en] [--vp=1366x768,1920x1080] [--dark] [--no-shots] [--chrome]

For every page (each route once, aliases skipped) and activate.html, in Arabic (RTL) and English at each viewport:
  screenshot          <out_dir>/<lang>-<w>x<h>-<route>.png (the window as the user sees it; the content area scrolls)
  overflow            anything wider than the window / content area / top bar
  clipped             text cut off by its own box (overflow hidden, no ellipsis) or by an ellipsis (reported apart)
  contrast            text below WCAG AA (4.5:1, 3:1 for large text) against its effective background
  rawKeys, mojibake   i18n keys or garbled Arabic on screen
  smallTargets        buttons / links / inputs smaller than 24x24 px (WCAG 2.2 target size)
  unnamed             buttons with no text, aria-label or title (icon-only with no name)
  fonts, fontSizes, buttonStyles   what is on the page, to spot inconsistent type and button hierarchy
--dark also runs the five main sections in dark mode (1366x768); --dark-only runs just those.
Writes <out_dir>/design-<langs>-<viewports>.json and prints a summary; always exits 0 (it is a report, ux-check.py is the gate)."""
import asyncio, json, os, pathlib, re, sys
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI_DIR = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI"))
args = [a for a in sys.argv[1:] if not a.startswith("--")]
OUT = args[0] if args else "webui-design"
OPT = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else "1") for a in sys.argv[1:] if a.startswith("--")}
LANGS = OPT.get("lang", "ar,en").split(",")
VIEWPORTS = [tuple(int(x) for x in v.split("x")) for v in OPT.get("vp", "1366x768,1920x1080").split(",")]
SHOTS = "no-shots" not in OPT
# Every page once. Aliases that land on another page (groups -> contacts, composer -> campaigns, activity -> settings,
# overview/send/audience/automation/control -> sections) are left out.
ROUTES = ["home", "campaigns", "quick-send", "broadcast", "schedules", "templates", "campaign-run", "contacts", "leads", "saved-numbers",
          "accounts", "warm-up", "group-warm-up", "settings", "safety", "auto-reply", "ai-reply", "tools", "number-checker",
          "active-members", "add-members", "chat-export", "check-links", "create-groups", "google-sync", "group-finder", "group-joiner",
          "group-links", "poll-results", "save-contacts", "social-finder", "web-contacts"]
MAIN = ["home", "campaigns", "contacts", "accounts", "settings"]
MOJIBAKE = re.compile(r"Ã[\u0080-\u00bf]|[ØÙ][\u0080-\u00bf\u0152-\u02dc\u2013-\u203a]|â€|ï»¿|\uFFFD")

PROBE = r"""() => {
  const W = innerWidth, H = innerHeight;
  const vis = (el) => { const r = el.getBoundingClientRect(); if (!r.width || !r.height) return false; const cs = getComputedStyle(el); return cs.visibility !== 'hidden' && cs.display !== 'none' && +cs.opacity !== 0 && !el.closest('[hidden], [aria-hidden="true"]'); };
  const sel = (el) => { let s = el.tagName.toLowerCase(); if (el.id) s += '#' + el.id; const c = typeof el.className === 'string' ? el.className.trim().split(/\s+/).filter(Boolean).slice(0, 3) : []; if (c.length) s += '.' + c.join('.'); return s; };
  const path = (el) => { const parts = []; for (let x = el, i = 0; x && x !== document.body && i < 3; x = x.parentElement, i++) parts.unshift(sel(x)); return parts.join(' > '); };
  const rgba = (s) => { const m = s.match(/rgba?\(([^)]+)\)/); if (!m) return null; const p = m[1].split(/[ ,/]+/).filter(Boolean).map(Number); return [p[0], p[1], p[2], p.length > 3 ? p[3] : 1]; };
  const lum = (c) => { const f = (v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }; return 0.2126 * f(c[0]) + 0.7152 * f(c[1]) + 0.0722 * f(c[2]); };
  const blend = (top, bot) => { const a = top[3]; return [top[0] * a + bot[0] * (1 - a), top[1] * a + bot[1] * (1 - a), top[2] * a + bot[2] * (1 - a), 1]; };
  // Effective background: stack the ancestors' background colours; give up (null) on a gradient / image under the text.
  const bgOf = (el) => {
    const layers = [];
    for (let x = el; x; x = x.parentElement) {
      const cs = getComputedStyle(x);
      if (cs.backgroundImage && cs.backgroundImage !== 'none' && !/^url\(/.test(cs.backgroundImage)) return null;
      const c = rgba(cs.backgroundColor);
      if (c && c[3] > 0) { layers.push(c); if (c[3] >= 1) break; }
    }
    let out = [255, 255, 255, 1];
    for (let i = layers.length - 1; i >= 0; i--) out = blend(layers[i], out);
    return out;
  };
  const srOnly = (el) => { for (let x = el, i = 0; x && i < 8; x = x.parentElement, i++) { const cs = getComputedStyle(x); if (/^rect\(0/.test(cs.clip) || x.classList.contains('sr-only') || (cs.position === 'absolute' && x.getBoundingClientRect().width <= 1)) return true; } return false; };
  const contrast = [], clipped = [], ellipsis = [], small = [], unnamed = [], fonts = {}, sizes = {}, buttons = {};
  const seen = new Set();
  document.querySelectorAll('body *').forEach((el) => {
    if (['SCRIPT', 'STYLE', 'svg', 'path', 'NOSCRIPT', 'OPTION'].includes(el.tagName) || el.closest('svg')) return;
    const own = Array.from(el.childNodes).filter((n) => n.nodeType === 3 && n.textContent.trim()).map((n) => n.textContent.trim()).join(' ');
    const isField = el.matches('input:not([type=checkbox]):not([type=radio]):not([type=hidden]), textarea, select');
    if (!own && !isField && !el.matches('button, a, [role=button], [role=tab]')) return;
    if (!vis(el) || srOnly(el)) return;
    const r = el.getBoundingClientRect();
    if (r.bottom < 0 || r.top > H || r.right < 0 || r.left > W) return;
    const cs = getComputedStyle(el);
    if (own) {
      const fam = cs.fontFamily.split(',')[0].replace(/["']/g, '').trim(); fonts[fam] = (fonts[fam] || 0) + 1;
      const fs = cs.fontSize + '/' + cs.fontWeight; sizes[fs] = (sizes[fs] || 0) + 1;
      const fg = rgba(cs.color); const bg = bgOf(el);
      if (fg && bg) {
        const c = blend(fg, bg); const L1 = lum(c), L2 = lum(bg);
        const ratio = (Math.max(L1, L2) + 0.05) / (Math.min(L1, L2) + 0.05);
        const px = parseFloat(cs.fontSize), bold = +cs.fontWeight >= 700;
        const need = (px >= 24 || (bold && px >= 18.66)) ? 3 : 4.5;
        const disabled = el.closest('[disabled], .disabled, [aria-disabled="true"]');
        if (ratio < need && !disabled) { const k = path(el) + cs.color + cs.backgroundColor; if (!seen.has(k)) { seen.add(k); contrast.push({ el: path(el), text: own.slice(0, 40), ratio: Math.round(ratio * 100) / 100, need, color: cs.color, bg: 'rgb(' + bg.slice(0, 3).map(Math.round).join(',') + ')', size: cs.fontSize }); } }
      }
      const hidesX = /hidden|clip/.test(cs.overflowX) || /hidden|clip/.test(cs.overflow);
      if (hidesX && el.scrollWidth > el.clientWidth + 1 && el.clientWidth > 0) (cs.textOverflow === 'ellipsis' ? ellipsis : clipped).push({ el: path(el), text: own.slice(0, 40), box: el.clientWidth, needs: el.scrollWidth });
      else if (/hidden|clip/.test(cs.overflowY) && el.scrollHeight > el.clientHeight + 2 && el.clientHeight > 0 && !/-webkit-box/.test(cs.display)) clipped.push({ el: path(el), text: own.slice(0, 40), boxH: el.clientHeight, needsH: el.scrollHeight });
    }
    if (el.matches('button, a[href], [role=button], [role=tab], input:not([type=hidden]), select, textarea') && !el.matches('.sr-only, .skip-link')) {
      if ((r.width < 24 || r.height < 24) && !(el.tagName === 'A' && own && getComputedStyle(el.parentElement).display !== 'flex')) small.push({ el: path(el), w: Math.round(r.width), h: Math.round(r.height), text: (own || el.getAttribute('aria-label') || '').slice(0, 30) });
      if (el.matches('button, [role=button]') && !el.textContent.trim() && !el.getAttribute('aria-label') && !el.getAttribute('title') && !el.getAttribute('aria-labelledby')) unnamed.push(path(el));
    }
    if (el.matches('button, .button, [role=button]') && own) {
      const k = [Math.round(r.height) + 'px', cs.fontSize, cs.fontWeight, cs.borderRadius, cs.paddingInlineStart].join(' ');
      buttons[k] = (buttons[k] || 0) + 1;
    }
  });
  const over = [];
  document.querySelectorAll('#content *, .topbar *, .sidebar *').forEach((el) => {
    const r = el.getBoundingClientRect();
    if (!r.width || el.closest('[hidden], .vlist, .cp-vlist, .x21-tabs .panel-tabs, .table-wrap, .modal-layer, .leaflet-container')) return;
    if (getComputedStyle(el).position === 'fixed' || srOnly(el)) return;
    if (r.right > W + 1 || r.left < -1) over.push(path(el));
  });
  const dicts = (window.YAJES && window.YAJES.i18n) || {};
  const keys = new Set(); ['en', 'ar'].forEach((l) => Object.keys(dicts[l] || {}).forEach((k) => { if (/\./.test(k)) keys.add(k); }));
  const raw = ((document.body.innerText.match(/[A-Za-z][A-Za-z0-9_-]*(?:\.[A-Za-z0-9_-]+)+/g)) || []).filter((t) => keys.has(t));
  const c = document.getElementById('content');
  return { route: document.body.getAttribute('data-page-route'), screen: document.body.getAttribute('data-screen'), dir: document.documentElement.dir,
    contrast, clipped, ellipsis: ellipsis.slice(0, 20), smallTargets: small, unnamed, fonts, fontSizes: sizes, buttonStyles: buttons,
    overflow: over.slice(0, 10), docOver: document.documentElement.scrollWidth > W + 1, contentOver: c ? c.scrollWidth > c.clientWidth + 1 : false,
    rawKeys: Array.from(new Set(raw)), text: document.body.innerText, contentScroll: c ? [c.scrollHeight, c.clientHeight] : null };
}"""


def prefs(lang, dark=False):
    p = {"language": lang}
    if dark:
        p["theme"] = "dark"
    return ("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',%s);localStorage.setItem('yajes.onboarding.v1','skipped');"
            "localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (json.dumps(lang), json.dumps(json.dumps(p))))


async def run_set(browser, lang, w, h, routes, report, dark=False):
    ctx = await browser.new_context(viewport={"width": w, "height": h})
    await ctx.add_init_script(prefs(lang, dark))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" and "Failed to load resource" not in m.text else None)
    await page.goto(pathlib.Path(os.path.join(WEBUI_DIR, "index.html")).as_uri() + "#home")
    await page.wait_for_timeout(1500)
    tag = f"{lang}-{w}x{h}" + ("-dark" if dark else "")
    for r in routes:
        errors.clear()
        await page.evaluate("location.hash=%s" % json.dumps(r))
        await page.wait_for_timeout(900)
        await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click()); (document.getElementById('content')||{}).scrollTop = 0")
        await page.wait_for_timeout(150)
        info = await page.evaluate(PROBE)
        text = info.pop("text")
        info["mojibake"] = sorted(set(MOJIBAKE.findall(text)))
        info["errors"] = list(errors)
        if SHOTS:
            await page.screenshot(path=os.path.join(OUT, f"{tag}-{r}.png"))
        report[f"{tag}-{r}"] = info
    await ctx.close()


async def activate(browser, lang, w, h, report):
    ctx = await browser.new_context(viewport={"width": w, "height": h})
    await ctx.add_init_script(prefs(lang))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
    await page.goto(pathlib.Path(os.path.join(WEBUI_DIR, "activate.html")).as_uri() + ("?lang=" + lang))
    await page.wait_for_timeout(1200)
    info = await page.evaluate(PROBE)
    info.pop("text")
    info["errors"] = errors
    tag = f"{lang}-{w}x{h}"
    if SHOTS:
        await page.screenshot(path=os.path.join(OUT, f"{tag}-activate.png"))
    report[f"{tag}-activate"] = info
    await ctx.close()


async def main():
    os.makedirs(OUT, exist_ok=True)
    report = {}
    async with async_playwright() as p:
        launch = {"args": ["--no-sandbox"]}
        if "chrome" in OPT:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in LANGS:
            for (w, h) in ([] if "dark-only" in OPT else VIEWPORTS):
                await run_set(browser, lang, w, h, ROUTES, report)
                await activate(browser, lang, w, h, report)
            if "dark" in OPT or "dark-only" in OPT:
                await run_set(browser, lang, 1366, 768, MAIN, report, dark=True)
        await browser.close()
    name = "design-%s-%s%s.json" % ("_".join(LANGS), "_".join("%dx%d" % v for v in VIEWPORTS) if "dark-only" not in OPT else "dark", "-dark" if "dark" in OPT else "")
    json.dump(report, open(os.path.join(OUT, name), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    tot = lambda k: sum(len(v.get(k) or []) for v in report.values())
    print("views", len(report), "| contrast", tot("contrast"), "| clipped", tot("clipped"), "| ellipsis", tot("ellipsis"), "| small targets", tot("smallTargets"),
          "| unnamed buttons", tot("unnamed"), "| overflow", tot("overflow"), "| raw keys", tot("rawKeys"), "| mojibake", tot("mojibake"), "| errors", tot("errors"))
    for k, v in report.items():
        if v.get("route") and k.split("-", 2)[-1].replace("dark-", "") not in (v["route"], "activate"):
            print("note:", k, "landed on", v["route"])
    return 0

sys.exit(asyncio.run(main()))
