#!/usr/bin/env python3
"""1.0.28 Web UI speed check with the mocked bridge (runs in CI; nothing here ships with the app).

Usage: python tools/webui-check/perf.py [out_dir] [--runs=5] [--lang=ar,en] [--budget=tools/webui-check/perf-budget.json]
                                        [--cpu=4] [--routes] [--coverage] [--chrome]

Cold start (fresh browser context per run, 1366x768, Arabic and English):
  fcp_ms       first contentful paint (the boot screen)
  ready_ms     the workspace is drawn: #content has no .boot-screen and <body data-screen> is set
  bytes        every file the page loaded until ready + 1 s settle (sizes read from disk, by type js/css/font/img)
  files        how many files that was
  longtasks    long tasks (> 50 ms) until ready + settle: count, total and longest
  dom_nodes    elements in the document once settled
Every number is the median of --runs starts (default 5).
--routes      also opens every route once after start: time until the page is drawn, extra bytes loaded, long tasks;
              and replays 10 full state pushes on the busiest pages (JSON size, time to apply and re-render).
--coverage    share of each startup JS / CSS file that actually ran / matched (first run).
--cpu=N       CPU slowdown through the DevTools protocol (4 is roughly a low-end office PC); reported, never budgeted.
--budget=F    fail (exit 1) when a median passes its limit in F (the limits are generous on purpose: CI runners vary).
Writes <out_dir>/perf.json and <out_dir>/perf.md (a table for the job summary)."""
import asyncio, json, os, pathlib, statistics, sys, time, urllib.parse
sys.stdout.reconfigure(encoding="utf-8")
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI_DIR = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI"))
WEBUI = os.path.join(WEBUI_DIR, "index.html")
args = [a for a in sys.argv[1:] if not a.startswith("--")]
OUT = args[0] if args else "webui-perf"
OPT = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else "1") for a in sys.argv[1:] if a.startswith("--")}
RUNS = int(OPT.get("runs", "5"))
LANGS = OPT.get("lang", "ar,en").split(",")
CPU = float(OPT.get("cpu", "0") or 0)
VIEWPORT = {"width": 1366, "height": 768}
ROUTES = ["home", "campaigns", "quick-send", "broadcast", "schedules", "templates", "contacts", "groups", "leads", "accounts",
          "warm-up", "group-warm-up", "settings", "safety", "auto-reply", "ai-reply", "tools", "number-checker", "active-members",
          "saved-numbers", "campaign-run", "activity", "composer", "add-members", "chat-export", "check-links", "create-groups",
          "google-sync", "group-finder", "group-joiner", "group-links", "poll-results", "save-contacts", "social-finder", "web-contacts"]

# Runs before any page script: long-task observer and a "workspace drawn" stamp.
PROBE_INIT = r"""
window.__perf = { longtasks: [], ready: 0, drawn: {} };
try { new PerformanceObserver(function (l) { l.getEntries().forEach(function (e) { window.__perf.longtasks.push([Math.round(e.startTime), Math.round(e.duration)]); }); }).observe({ type: 'longtask', buffered: true }); } catch (e) {}
(function watch() {
  function check() {
    var c = document.getElementById('content');
    if (!window.__perf.ready && c && document.body && document.body.getAttribute('data-screen') && !c.querySelector('.boot-screen')) {
      window.__perf.ready = performance.now();
    }
    var r = document.body && document.body.getAttribute('data-page-route');
    if (r && c && !c.querySelector('.boot-screen, .page-loading') && !window.__perf.drawn[r]) window.__perf.drawn[r] = performance.now();
  }
  new MutationObserver(check).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-screen', 'data-page-route'] });
})();
"""


def prefs(lang):
    return ("window.__MOCK_LANG=%s;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%s}));"
            "localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}"
            % (json.dumps(lang), json.dumps(lang)))


def kind(path):
    ext = os.path.splitext(path)[1].lower()
    return {".js": "js", ".css": "css", ".ttf": "font", ".woff": "font", ".woff2": "font", ".png": "img", ".svg": "img",
            ".jpg": "img", ".html": "html"}.get(ext, "other")


def local_size(url):
    if not url.startswith("file:"):
        return None
    p = urllib.parse.unquote(urllib.parse.urlparse(url).path)
    if os.name == "nt" and p.startswith("/"):
        p = p[1:]
    try:
        return os.path.getsize(p), os.path.relpath(p, WEBUI_DIR).replace("\\", "/")
    except OSError:
        return None


class Loads:
    def __init__(self):
        self.files = {}

    def on(self, req):
        s = local_size(req.url)
        if s:
            self.files[s[1]] = s[0]

    def summary(self, since=None):
        keys = [k for k in self.files if since is None or k not in since]
        by = {}
        for k in keys:
            by[kind(k)] = by.get(kind(k), 0) + self.files[k]
        return {"bytes": sum(self.files[k] for k in keys), "files": len(keys), "by_type": by, "list": sorted(keys)}


async def new_page(browser, lang, loads):
    ctx = await browser.new_context(viewport=VIEWPORT)
    await ctx.add_init_script(prefs(lang))
    await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
    await ctx.add_init_script(PROBE_INIT)
    page = await ctx.new_page()
    errors = []
    page.on("pageerror", lambda e: errors.append(str(e)))
    page.on("request", loads.on)
    if CPU > 1:
        cdp = await ctx.new_cdp_session(page)
        await cdp.send("Emulation.setCPUThrottlingRate", {"rate": CPU})
    return ctx, page, errors


async def start_coverage(ctx, page):
    cdp = await ctx.new_cdp_session(page)
    sheets = {}
    cdp.on("CSS.styleSheetAdded", lambda e: sheets.__setitem__(e["header"]["styleSheetId"], e["header"].get("sourceURL", "")))
    await cdp.send("Profiler.enable")
    await cdp.send("Profiler.startPreciseCoverage", {"callCount": False, "detailed": True})
    await cdp.send("DOM.enable"); await cdp.send("CSS.enable"); await cdp.send("CSS.startRuleUsageTracking")
    return cdp, sheets


async def take_coverage(cdp, sheets):
    """Share of each startup JS / CSS file that ran (JS blocks) or matched (CSS rules) by the time the workspace settled."""
    out = {}
    js = await cdp.send("Profiler.takePreciseCoverage")
    for sc in js["result"]:
        s = local_size(sc["url"])
        if not s or not s[1].endswith(".js"):
            continue
        size = s[0]
        used = bytearray(size)
        for fn in sc["functions"]:
            for rg in fn["ranges"]:
                v = 1 if rg["count"] > 0 else 0
                a, b = max(0, rg["startOffset"]), min(size, rg["endOffset"])
                used[a:b] = bytes([v]) * (b - a)
        out[s[1]] = {"size": size, "used": sum(used)}
    css = await cdp.send("CSS.stopRuleUsageTracking")
    per = {}
    for r in css["ruleUsage"]:
        per.setdefault(r["styleSheetId"], []).append(r)
    for sid, rules in per.items():
        s = local_size(sheets.get(sid, ""))
        if not s:
            continue
        out[s[1]] = {"size": s[0], "used": sum(r["endOffset"] - r["startOffset"] for r in rules if r["used"]),
                     "rules": len(rules), "rules_used": sum(1 for r in rules if r["used"])}
    return out


async def cold_start(browser, lang, coverage=False):
    loads = Loads()
    ctx, page, errors = await new_page(browser, lang, loads)
    cov = await start_coverage(ctx, page) if coverage else None
    await page.goto(pathlib.Path(WEBUI).as_uri() + "#home")
    await page.wait_for_function("window.__perf && window.__perf.ready > 0", timeout=30000)
    await page.wait_for_timeout(1000)
    m = await page.evaluate("""() => {
      const p = performance.getEntriesByType('paint').find(e => e.name === 'first-contentful-paint');
      const n = performance.getEntriesByType('navigation')[0] || {};
      return { fcp: p ? p.startTime : 0, ready: window.__perf.ready, dcl: n.domContentLoadedEventEnd || 0,
               longtasks: window.__perf.longtasks.filter(t => t[0] <= window.__perf.ready + 1000), dom: document.getElementsByTagName('*').length,
               heap: (performance.memory && performance.memory.usedJSHeapSize) || 0 };
    }""")
    lt = m["longtasks"]
    res = {"fcp_ms": round(m["fcp"]), "dcl_ms": round(m["dcl"]), "ready_ms": round(m["ready"]),
           "longtask_count": len(lt), "longtask_total_ms": sum(d for _, d in lt), "longtask_max_ms": max([d for _, d in lt] or [0]),
           "dom_nodes": m["dom"], "heap_mb": round(m["heap"] / 1048576, 1), "errors": errors[:5]}
    res.update({k: v for k, v in loads.summary().items()})
    if cov:
        res["coverage"] = await take_coverage(*cov)
    return ctx, page, loads, res


async def route_pass(page, loads):
    out = {}
    await page.evaluate("location.hash='settings'"); await page.wait_for_timeout(500)
    for r in ROUTES:
        before = dict(loads.files)
        lt0 = await page.evaluate("window.__perf.longtasks.length")
        d = await page.evaluate("""([r, lt0]) => new Promise((resolve) => {
          // Time from the route change to the first frame painted with the page drawn (or 10 s).
          const t0 = performance.now();
          location.hash = r;
          const done = () => resolve({ drawn: performance.now() - t0, final: document.body.getAttribute('data-page-route'),
            lt: window.__perf.longtasks.slice(lt0), dom: document.getElementsByTagName('*').length });
          const tick = () => {
            const c = document.getElementById('content');
            const fr = document.body.getAttribute('data-page-route');
            if (performance.now() - t0 > 10000) return resolve({ drawn: null, final: fr, lt: [], dom: 0 });
            if (fr && c && !c.querySelector('.boot-screen, .page-loading') && c.children.length) return requestAnimationFrame(() => setTimeout(done, 0));
            requestAnimationFrame(tick);
          };
          requestAnimationFrame(tick);
        })""", [r, lt0])
        await page.wait_for_timeout(400)
        d["lt"] = (await page.evaluate("window.__perf.longtasks.slice(%d)" % lt0))
        extra = loads.summary(since=before)
        out[r] = {"final": d["final"], "drawn_ms": round(d["drawn"]) if d["drawn"] is not None else None,
                  "extra_bytes": extra["bytes"], "extra_files": extra["list"], "longtask_count": len(d["lt"]),
                  "longtask_total_ms": sum(x[1] for x in d["lt"]), "longtask_max_ms": max([x[1] for x in d["lt"]] or [0]), "dom_nodes": d["dom"]}
        await page.evaluate("document.querySelectorAll('#modal-layer .modal-close,[data-modal-close]').forEach(b=>b.click())")
    return out


STATE_ROUTES = ["home", "campaigns", "contacts", "leads", "quick-send", "settings"]


async def state_pass(page):
    """Cost of one full state push from the app (JSON parse + applyState + re-render) on the busiest pages."""
    out = {}
    for r in STATE_ROUTES:
        await page.evaluate("location.hash=%s" % json.dumps(r)); await page.wait_for_timeout(700)
        d = await page.evaluate("""() => new Promise((resolve) => {
          const times = []; let size = 0;
          const one = (i) => {
            if (i >= 10) { times.sort((a, b) => a - b); return resolve({ size, median: times[5], max: times[9] }); }
            const t0 = performance.now(); size = window.__mockPushState(); const t1 = performance.now();
            requestAnimationFrame(() => setTimeout(() => { times.push(t1 - t0); one(i + 1); }, 0));
          };
          one(0);
        })""")
        out[r] = {"state_json_bytes": d["size"], "push_ms_median": round(d["median"], 1), "push_ms_max": round(d["max"], 1)}
    return out


def median(rows, key):
    return round(statistics.median([r[key] for r in rows]))


async def main():
    os.makedirs(OUT, exist_ok=True)
    report = {"viewport": VIEWPORT, "runs": RUNS, "cpu_slowdown": CPU or 1, "when": time.strftime("%Y-%m-%d %H:%M:%S"), "langs": {}}
    async with async_playwright() as p:
        launch = {"args": ["--no-sandbox"]}
        if "chrome" in OPT:
            launch["channel"] = "chrome"
        browser = await p.chromium.launch(**launch)
        for lang in LANGS:
            rows = []
            routes = None
            state = None
            for i in range(RUNS):
                ctx, page, loads, res = await cold_start(browser, lang, coverage=('coverage' in OPT and i == 0))
                rows.append(res)
                if "routes" in OPT and i == RUNS - 1:
                    routes = await route_pass(page, loads)
                    state = await state_pass(page)
                await ctx.close()
            med = {k: median(rows, k) for k in ("fcp_ms", "dcl_ms", "ready_ms", "bytes", "files", "longtask_count", "longtask_total_ms", "longtask_max_ms", "dom_nodes")}
            med["by_type"] = rows[-1]["by_type"]
            report["langs"][lang] = {"median": med, "runs": [{k: v for k, v in r.items() if k not in ("list", "coverage")} for r in rows],
                                     "coverage": rows[0].get("coverage"),
                                     "startup_files": rows[-1]["list"], "routes": routes, "state_push": state}
        await browser.close()

    lines = ["| Lang | FCP ms | Ready ms | Files | Bytes (KB) | JS KB | CSS KB | Font KB | Long tasks | Long-task ms (max) | DOM |", "|---|---|---|---|---|---|---|---|---|---|---|"]
    for lang, d in report["langs"].items():
        m = d["median"]; bt = m["by_type"]
        lines.append(f"| {lang} | {m['fcp_ms']} | {m['ready_ms']} | {m['files']} | {m['bytes']//1024} | {bt.get('js',0)//1024} | {bt.get('css',0)//1024} | {bt.get('font',0)//1024} | {m['longtask_count']} | {m['longtask_total_ms']} ({m['longtask_max_ms']}) | {m['dom_nodes']} |")
    for lang, d in report["langs"].items():
        cv = d.get("coverage")
        if not cv:
            continue
        tot = sum(v["size"] for v in cv.values()); used = sum(v["used"] for v in cv.values())
        lines += ["", f"Startup coverage ({lang}): {used//1024} KB of {tot//1024} KB JS+CSS used by the time the first screen settled ({round(100*used/max(tot,1))}%).",
                  "", "| File | KB | Used % |", "|---|---|---|"]
        for f, v in sorted(cv.items(), key=lambda kv: -(kv[1]["size"] - kv[1]["used"]))[:15]:
            lines.append(f"| {f} | {v['size']//1024} | {round(100*v['used']/max(v['size'],1))} |")
    if any(d.get("state_push") for d in report["langs"].values()):
        lines += ["", "| State push on | Lang | State JSON KB | Sync ms (median) | Max ms |", "|---|---|---|---|---|"]
        for lang, d in report["langs"].items():
            for r, v in (d.get("state_push") or {}).items():
                lines.append(f"| {r} | {lang} | {v['state_json_bytes']//1024} | {v['push_ms_median']} | {v['push_ms_max']} |")
    if any(d["routes"] for d in report["langs"].values()):
        lines += ["", "| Route | Lang | Drawn ms | Extra KB | Long-task ms (max) | DOM |", "|---|---|---|---|---|---|"]
        for lang, d in report["langs"].items():
            for r, v in (d["routes"] or {}).items():
                lines.append(f"| {r} | {lang} | {v['drawn_ms']} | {v['extra_bytes']//1024} | {v['longtask_total_ms']} ({v['longtask_max_ms']}) | {v['dom_nodes']} |")

    problems = []
    for lang, d in report["langs"].items():
        for r in d["runs"]:
            for e in r["errors"]:
                problems.append(f"{lang}: page error during start: {e}")
    if "budget" in OPT:
        budget = json.load(open(OPT["budget"], encoding="utf-8"))
        for lang, d in report["langs"].items():
            m = d["median"]
            for key, limit in budget.get("startup", {}).items():
                if key.startswith("_"):
                    continue
                val = m["by_type"].get(key[:-6], 0) if key.endswith("_bytes") and key != "bytes" else m.get(key)
                if val is not None and val > limit:
                    problems.append(f"{lang}: startup {key} = {val} is over the budget {limit} ({OPT['budget']})")
            for r, v in (d["routes"] or {}).items():
                lim = budget.get("route", {})
                if v["drawn_ms"] is not None and v["drawn_ms"] > lim.get("drawn_ms", 1e9):
                    problems.append(f"{lang}: route {r} drawn in {v['drawn_ms']} ms, over {lim['drawn_ms']}")
                if v["extra_bytes"] > lim.get("extra_bytes", 1e12):
                    problems.append(f"{lang}: route {r} loaded {v['extra_bytes']} extra bytes, over {lim['extra_bytes']}")
        lines += ["", "Budget: `%s`" % OPT["budget"]]
    lines += [""] + ["PROBLEM " + x for x in problems] + ["PROBLEMS: %d" % len(problems)]
    report["problems"] = problems
    json.dump(report, open(os.path.join(OUT, "perf.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "perf.md"), "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("\n".join(lines))
    return 1 if problems else 0

sys.exit(asyncio.run(main()))
