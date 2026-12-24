#!/usr/bin/env python3
"""1.0.28 design pass: one screenshot per route with the mocked bridge (not shipped).
Usage: python3 tools/webui-check/design-shots.py <out_dir> [ar|en] [WxH] [routes...]
Env: DESIGN_THEME=dark, DESIGN_MANY=<n> (long picker lists, design-mock.js), DESIGN_DELAY=<ms> (see loading states), DESIGN_WAIT=<ms>.
Also reports, per route, horizontal overflow and elements whose text contrast is below WCAG AA (4.5:1, 3:1 for large text)."""
import asyncio, json, os, re, sys
from playwright.async_api import async_playwright
HERE = os.path.dirname(os.path.abspath(__file__))
WEBUI = os.path.normpath(os.path.join(HERE, "..", "..", "YajesPlus", "WebUI", "index.html"))
OUT = sys.argv[1]; LANG = sys.argv[2] if len(sys.argv) > 2 else "ar"
THEME = "dark-" if os.environ.get("DESIGN_THEME") == "dark" else ""
W, H = map(int, (sys.argv[3] if len(sys.argv) > 3 else "1366x768").split("x"))
src = open(os.path.join(HERE, "check.py"), encoding="utf-8").read()
ROUTES = sys.argv[4:] or eval(re.search(r'ROUTES = sys\.argv\[2:\] or (\[.*?\])\n', src, re.S).group(1))
CONTRAST_JS = r"""() => {
  function rgb(s){ var m=s.match(/[\d.]+/g); return m? m.map(Number):[0,0,0,0]; }
  function lum(c){ var a=c.slice(0,3).map(function(v){v/=255;return v<=0.03928?v/12.92:Math.pow((v+0.055)/1.055,2.4)}); return 0.2126*a[0]+0.7152*a[1]+0.0722*a[2]; }
  function bg(el){ var layers=[]; while(el){ var c=rgb(getComputedStyle(el).backgroundColor); if(c.length<4)c[3]=1; if(c[3]>0){layers.push(c); if(c[3]>=1)break;} el=el.parentElement; }
    var out=[255,255,255]; for(var i=layers.length-1;i>=0;i--){var l=layers[i];out=[0,1,2].map(function(k){return l[k]*l[3]+out[k]*(1-l[3])});} return out; }
  var bad=[], seen={};
  document.querySelectorAll('body *').forEach(function(el){
    if(!el.offsetParent && getComputedStyle(el).position!=='fixed') return;
    var t=''; el.childNodes.forEach(function(n){ if(n.nodeType===3) t+=n.textContent.trim(); }); if(!t) return;
    var cs=getComputedStyle(el); if(cs.visibility==='hidden'||+cs.opacity<0.99) return;
    var r=el.getBoundingClientRect(); if(r.width<2||r.height<2) return;
    if(el.closest('[disabled],.is-disabled,[aria-disabled=true]')) return;
    var fg=rgb(cs.color); var b=bg(el); var a=fg[3]==null?1:fg[3]; var f=[0,1,2].map(function(k){return fg[k]*a+b[k]*(1-a)});
    var L1=lum(f),L2=lum(b); var ratio=(Math.max(L1,L2)+0.05)/(Math.min(L1,L2)+0.05);
    var size=parseFloat(cs.fontSize), w=+cs.fontWeight; var large=size>=24||(size>=18.66&&w>=700);
    if(ratio < (large?3:4.5)){ var cls=(el.className&&el.className.baseVal===undefined?el.className:'').toString().split(' ')[0]; var k=el.tagName+'.'+cls+'|'+cs.color;
      if(!seen[k]){ seen[k]=1; bad.push({sel:el.tagName.toLowerCase()+(cls?'.'+cls:''), text:t.slice(0,30), ratio:Math.round(ratio*100)/100, color:cs.color, bg:'rgb('+b.map(Math.round).join(',')+')'}); } }
  });
  return bad;
}"""
async def main():
    os.makedirs(OUT, exist_ok=True)
    report = {}
    async with async_playwright() as p:
        b = await p.chromium.launch(args=["--no-sandbox"])
        ctx = await b.new_context(viewport={"width": W, "height": H})
        await ctx.add_init_script("window.__noMissed=true;window.__MOCK_LANG=%r;try{localStorage.setItem('yajes.prefs.v1',JSON.stringify({language:%r,profileName:'عبدالسميع',theme:%r}));localStorage.setItem('yajes.onboarding.v1','skipped');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}" % (LANG, LANG, os.environ.get("DESIGN_THEME", "light")))
        await ctx.add_init_script(path=os.path.join(HERE, "mock-bridge.js"))
        if os.environ.get("DESIGN_MANY") or os.environ.get("DESIGN_DELAY"):
            await ctx.add_init_script("window.__DESIGN_MANY=%d;window.__DESIGN_DELAY=%d;" % (int(os.environ.get("DESIGN_MANY") or 0), int(os.environ.get("DESIGN_DELAY") or 0)))
            await ctx.add_init_script(path=os.path.join(HERE, "design-mock.js"))
        page = await ctx.new_page()
        errs = []
        page.on("pageerror", lambda e: errs.append(str(e)))
        await page.goto("file://" + WEBUI + "#home"); await page.wait_for_timeout(1500)
        for r in ROUTES:
            errs.clear()
            await page.evaluate("location.hash=%r" % r); await page.wait_for_timeout(int(os.environ.get("DESIGN_WAIT") or 900))
            await page.screenshot(path=os.path.join(OUT, f"{LANG}-{W}-{THEME}{r}.png"))
            ov = await page.evaluate("document.documentElement.scrollWidth > innerWidth + 1")
            report[r] = {"errors": list(errs), "overflowX": ov, "lowContrast": await page.evaluate(CONTRAST_JS)}
        await b.close()
    json.dump(report, open(os.path.join(OUT, f"report-{LANG}-{W}{THEME}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for r, v in report.items():
        if v["errors"] or v["overflowX"] or v["lowContrast"]:
            print(r, "errors=%d" % len(v["errors"]), "overflow" if v["overflowX"] else "", "lowContrast=%d" % len(v["lowContrast"]))
asyncio.run(main())
