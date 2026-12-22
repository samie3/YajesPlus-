/* Guided tours ("Guide" / "شرح", both languages): spotlight + pointer + short auto-advancing captions. Skip with Esc, the Skip button or a click outside. */
(function () {
  "use strict";
  var Y = window.YAJES = window.YAJES || {};
  var SEEN = "yajes.tour.seen.v1";
  // route -> steps; a step is "selector|fallback" (first visible match) or "" for a centred caption.
  // Every page and tool has a short guide (2 to 6 steps; English and Arabic texts in i18n-shell.js).
  // Step 1 of a tool guide is a centred summary (""), so a guide never shows fewer than 2 steps.
  var TOURS = {
    home: ["#connection-card", '.nav-item[data-route="contacts"]', '.nav-item[data-route="quick-send"]', ".ytour-btn"],
    accounts: [".health-strip", '.health-strip [data-action="connect"]|.health-strip [data-action="open-browser"]', '.page-header [data-action="add-account"]|.empty-state [data-action="add-account"]', ".section-heading"],
    contacts: ['.page-header [data-action="import-contacts"]|.empty-state [data-action="import-contacts"]', '[data-action="paste-contacts"]', '.toolbar [data-action="whatsapp-sync"]', ".panel-tabs", ".table-wrap"],
    composer: [".variant-bar", "#composer-text", ".token-row", "#template-select", '.page-header [data-route="campaigns"]'],
    campaigns: [".panel-tabs", ".card:has(.steps)", "#launch-panel", ".pace-card", ".card:has([data-action=stop-campaign])"],
    leads: ['.page-header [data-leads-action="new"]', "#leads-stats", ".leads-schedule", '[data-leads-action="to-contacts"]', '[data-leads-action="export"]'],
    // UX 2.0: Settings opens on the Control center; its Workspace card stands in for the profile card of General.
    settings: ["#screen-tabs .x21-seg|.settings-nav", '.card:has(#profile-name)|.cc-card:has([data-settings-tab="general"])', ".segmented:has([data-language])", ".lang-switch"],
    // Settings › Integrations (Google card); picked instead of "settings" while that tab is open.
    integrations: ['#screen-tabs [data-settings-tab="integrations"]|.settings-nav [data-settings-tab="integrations"]', '.google-card [data-action="google-connect"]', ".google-card .g-features", ".google-card .g-foot"],
    tools: ["#tool-search", ".tool-categories", ".x21-tool-grid .tool-row|.tools20-group .tool-row|.tools20-results .tool-row|.tool-grid .tool-card", ".x21-tool .favorite-button|.tool-row .favorite-button|.tool-grid .favorite-button"],
    "contact-csv": ["", '[data-action="contact-csv-upload"]|[data-action="contact-csv-paste"]', '[data-action="contact-csv-generate"]', '[data-action="contact-csv-export"]'],
    "group-members": ["", '[data-action="group-members-load"]', '[data-action="group-members-extract"]', '[data-action="group-members-save"]'],
    "active-members": ["", '[data-action="active-members-groups"]|#am-group-list', '[data-action="active-members-extract"]', '[data-action="active-members-export"]'],
    "add-members": ["", "#add-members-group|#add-members-groups", "#add-members-numbers|#add-members-import", "#add-members-start"],
    "ai-reply": ["", "#ai-provider", "#ai-prompt|#ai-prompt-select", "#ai-chat-card", '[data-action="ai-save"]'],
    "auto-reply": ["", '.page-header [data-action="auto-reply-add"]|.empty-state [data-action="auto-reply-add"]', ".ar-toggle-grid", "#ar-engine-toggle|#ar-toggle-all"],
    broadcast: ["", '[data-action="broadcast-new"]', "#bc-list", '[data-action="broadcast-limits"]'],
    "chat-export": ["", '[data-action="chat-export-chats"]|[data-action="chat-export-open"]', "#ce-results|.table-wrap", '[data-action="chat-export-export"]'],
    "check-links": ["", '#check-links-input|[data-action="check-links-paste"]', '[data-action="check-links-start"]', '#check-links-results|[data-action="check-links-export"]'],
    "create-groups": ["", "#cg-page .field-grid", "#cg-preview", '[data-action="create-groups-start"]'],
    "google-sync": ["", '[data-action="google-sync-pull"]', '[data-action="google-sync-import"]|#gs-paste', '[data-action="google-sync-push"]'],
    "group-finder": ["", "#gf-keywords", '[data-action="group-finder-search"]', "#gf-results"],
    "group-joiner": ["", '#gj-paste|[data-action="group-joiner-add"]', "#gj-links-table|#gj-links-count", "#gj-start"],
    "group-links": ["", "#gl-query", "#gl-cities|#gl-language", "#gl-search", "#gl-results"],
    "group-warm-up": ["", ".wu-steps", '[data-action="gwarmup-connect"]', '[data-action="gwarmup-next"]|[data-action="gwarmup-start"]'],
    "number-checker": ["", '[data-action="number-checker-import"]|[data-action="number-checker-paste"]', "#nc-start", '#nc-results|[data-action="number-checker-export-available"]'],
    "poll-results": ["", '[data-action="poll-results-scan"]', ".poll-list", '[data-action="poll-results-save"]'],
    safety: ["", "#safety-daily-cap", "#safety-cooldown-enabled|#safety-cooldown-days", "#safety-rows"],
    "save-contacts": ["", '[data-action="save-contacts-extract"]', "#sv-results|.table-wrap", '[data-action="save-contacts-export"]'],
    "saved-numbers": ["", "#sn-stats", "#sn-search|#sn-direction", '[data-action="saved-numbers-export"]'],
    schedules: ["", "#sch-stats", "#sch-content", '[data-action="schedules-refresh"]'],
    "social-finder": ["", '[data-sf-field="keywords"]', ".sf-site", '[data-action="social-finder-start"]', '[data-action="social-finder-export"]'],
    templates: ["", "#tpl-chips|#tpl-search", "#tpl-grid", '[data-action="templates-new"]'],
    "warm-up": ["", ".wu-steps", '[data-action="warmup-connect"]', '[data-action="warmup-next"]|[data-action="warmup-start"]'],
    "web-contacts": ["", "#wc-urls|#wc-paste", "#wc-depth", '[data-action="web-contacts-start"]']
  };
  function tourKey(route) {
    if (route === "settings" && document.querySelector('.settings-nav [data-settings-tab="integrations"].active, #screen-tabs [data-settings-tab="integrations"].active')) return "integrations";
    return route;
  }
  var CSS = ".ytour-btn{gap:6px}.ytour-btn svg{width:14px;height:14px}" +
    "#ytour{position:fixed;inset:0;z-index:300;cursor:pointer}" +
    "#ytour .yt-hole{position:fixed;border-radius:12px;box-shadow:0 0 0 2px var(--brand),0 0 0 9999px rgba(16,24,40,.58);transition:all .3s var(--ease);pointer-events:none}" +
    "#ytour .yt-ptr{position:fixed;left:0;top:0;width:26px;height:26px;transition:transform .45s var(--ease);pointer-events:none;filter:drop-shadow(0 3px 6px rgba(0,0,0,.35))}" +
    "#ytour .yt-ptr i{position:absolute;left:-9px;top:-9px;width:18px;height:18px;border-radius:50%;background:var(--brand);opacity:0}" +
    "#ytour .yt-ptr.tap i{animation:yttap .7s ease-out}" +
    "@keyframes yttap{0%{transform:scale(.3);opacity:.7}100%{transform:scale(2.4);opacity:0}}" +
    "#ytour .yt-cap{position:fixed;width:min(320px,calc(100vw - 24px));padding:14px 16px 12px;border-radius:14px;background:var(--surface);color:var(--ink);box-shadow:var(--shadow-lg);border:1px solid var(--line);cursor:default;font-family:inherit;transition:top .3s var(--ease),left .3s var(--ease),opacity .2s}html[dir=rtl] #ytour .yt-cap{font-family:var(--font-ar)}" +
    "#ytour .yt-bars{display:flex;gap:4px;margin-bottom:10px}" +
    "#ytour .yt-bars span{flex:1;height:3px;border-radius:2px;background:var(--line);overflow:hidden}" +
    "#ytour .yt-bars b{display:block;height:100%;width:0;background:var(--brand)}" +
    "#ytour .yt-bars .done b{width:100%}#ytour .yt-bars .on b{animation:ytfill var(--d) linear forwards}" +
    "#ytour.paused .yt-bars .on b{animation-play-state:paused}" +
    "@keyframes ytfill{to{width:100%}}" +
    "#ytour .yt-txt{margin:0 0 10px;font-size:14px;line-height:1.6;font-weight:600}" +
    "#ytour .yt-row{display:flex;align-items:center;gap:6px}#ytour .yt-row .n{flex:1;color:var(--muted);font-size:12px}" +
    "#ytour .yt-row button{display:grid;place-items:center;width:30px;height:30px;border:1px solid var(--line);border-radius:8px;background:var(--surface-soft);color:var(--ink-soft);cursor:pointer;padding:0}" +
    "#ytour .yt-row button:hover{border-color:var(--brand);color:var(--brand)}#ytour .yt-row .go{width:auto;padding:0 12px;background:var(--brand);border-color:var(--brand);color:var(--on-brand);font:inherit;font-size:12.5px}" +
    "#ytour .yt-row .skip{width:auto;padding:0 10px;border-color:transparent;background:transparent;color:var(--muted);font:inherit;font-size:12.5px}#ytour .yt-row svg{width:15px;height:15px}html[dir=rtl] #ytour .flip{transform:scaleX(-1)}";
  var SVG = function (d) { return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + d + "</svg>"; };
  var I = { play: SVG('<path d="M8 5l11 7-11 7z" fill="currentColor"/>'), pause: SVG('<path d="M9 5v14M15 5v14"/>'), next: SVG('<path d="M9 6l6 6-6 6"/>'), back: SVG('<path d="M15 6l-6 6 6 6"/>'), close: SVG('<path d="M6 6l12 12M18 6L6 18"/>'), help: SVG('<circle cx="12" cy="12" r="9"/><path d="M9.6 9.2a2.5 2.5 0 0 1 4.8.9c0 1.7-2.4 2.2-2.4 3.7"/><path d="M12 17h.01"/>') };
  var cur = null; // {route, list, i, el, paused, timer, left, started, raf}
  var styled = false;
  function t(k) { return Y.ui ? Y.ui.t(k) : k; }
  function style() { if (styled) return; styled = true; var s = document.createElement("style"); s.textContent = CSS; document.head.appendChild(s); }
  function find(sel) {
    if (!sel) return null;
    var parts = sel.split("|");
    for (var p = 0; p < parts.length; p++) {
      var all; try { all = document.querySelectorAll(parts[p]); } catch (_) { continue; }
      for (var j = 0; j < all.length; j++) { var r = all[j].getBoundingClientRect(); if (r.width > 0 && r.height > 0) return all[j]; }
    }
    return null;
  }

  function start(route) {
    var steps = TOURS[route]; if (!steps) return;
    stop(); style();
    var list = [];
    steps.forEach(function (sel, n) { if (!sel || find(sel)) list.push({ sel: sel, key: "tour." + route + "." + (n + 1) }); });
    if (!list.length) return;
    // A guide always has at least two steps: the last one shows where to replay it.
    if (list.length < 2 && find(".ytour-btn")) list.push({ sel: ".ytour-btn", key: "tour.generic.again" });
    var root = document.createElement("div");
    root.id = "ytour"; root.setAttribute("role", "dialog"); root.setAttribute("aria-label", t("tour.ui.title"));
    root.innerHTML = '<div class="yt-hole"></div><div class="yt-ptr">' + '<i></i><svg viewBox="0 0 24 24" width="26" height="26"><path d="M4 2l16 9.5-7 1.6 4 7.4-3 1.6-4-7.5L4 19z" fill="#fff" stroke="#101828" stroke-width="1.4" stroke-linejoin="round"/></svg></div>' +
      '<div class="yt-cap" aria-live="polite"><div class="yt-bars">' + list.map(function () { return "<span><b></b></span>"; }).join("") + '</div><p class="yt-txt"></p>' +
      '<div class="yt-row"><span class="n"></span><button data-yt="close" class="skip">' + t("tour.ui.skip") + '</button><button data-yt="back" class="flip" aria-label="' + t("tour.ui.back") + '">' + I.back + '</button><button data-yt="toggle"></button><button data-yt="next" class="flip" aria-label="' + t("tour.ui.next") + '">' + I.next + "</button></div></div>";
    document.body.appendChild(root);
    var ptr = root.querySelector(".yt-ptr");
    ptr.style.transform = "translate(" + (innerWidth / 2) + "px," + (innerHeight / 2) + "px)";
    cur = { route: route, lang: Y.ui && Y.ui.state ? Y.ui.state().language : "", list: list, i: -1, root: root, paused: false };
    root.addEventListener("click", onClick);
    document.addEventListener("keydown", onKey, true);
    loop();
    go(0);
  }

  function stop() {
    if (!cur) return;
    clearTimeout(cur.timer); cancelAnimationFrame(cur.raf);
    document.removeEventListener("keydown", onKey, true);
    if (cur.root.parentNode) cur.root.parentNode.removeChild(cur.root);
    cur = null;
  }

  function go(i) {
    if (!cur) return;
    var dir = i < cur.i ? -1 : 1, step, el;
    for (; ; i += dir) { // skip steps whose target is gone
      if (i < 0) { i = 0; dir = 1; }
      if (i >= cur.list.length) { stop(); return; }
      step = cur.list[i]; el = find(step.sel);
      if (!step.sel || el) break;
    }
    cur.i = i; cur.el = el;
    var root = cur.root, text = t(step.key);
    root.querySelector(".yt-txt").textContent = text;
    root.querySelector(".n").textContent = t("tour.ui.count").replace("{n}", i + 1).replace("{total}", cur.list.length);
    var bars = root.querySelectorAll(".yt-bars span");
    var dur = Math.max(2600, Math.min(5200, 1400 + text.length * 45));
    for (var b = 0; b < bars.length; b++) {
      bars[b].className = b < i ? "done" : "";
      var fill = bars[b].firstChild; fill.style.animation = "none"; void fill.offsetWidth; fill.style.animation = "";
    }
    bars[i].className = "on"; root.style.setProperty("--d", dur + "ms");
    var nextBtn = root.querySelector('[data-yt="next"]');
    if (i === cur.list.length - 1) { nextBtn.className = "go"; nextBtn.textContent = t("tour.ui.done"); }
    else { nextBtn.className = "flip"; nextBtn.innerHTML = I.next; }
    if (el) {
      var r = el.getBoundingClientRect();
      if (r.top < 64 || r.bottom > innerHeight - 8) el.scrollIntoView({ block: "center" });
    }
    var ptr = root.querySelector(".yt-ptr");
    ptr.style.opacity = el ? "1" : "0";
    ptr.classList.remove("tap");
    clearTimeout(cur.tap);
    cur.tap = setTimeout(function () { if (cur && cur.el === el && el) ptr.classList.add("tap"); }, 450);
    cur.left = dur; setPaused(cur.paused);
  }

  function arm() {
    clearTimeout(cur.timer);
    cur.started = Date.now();
    cur.timer = setTimeout(function () { if (cur) go(cur.i + 1); }, cur.left);
  }
  function setPaused(p) {
    if (!cur) return;
    if (p && !cur.paused) { clearTimeout(cur.timer); cur.left = Math.max(300, cur.left - (Date.now() - cur.started)); }
    cur.paused = p;
    if (!p) arm();
    cur.root.classList.toggle("paused", p);
    var btn = cur.root.querySelector('[data-yt="toggle"]');
    btn.innerHTML = p ? I.play : I.pause;
    btn.setAttribute("aria-label", t(p ? "tour.ui.play" : "tour.ui.pause"));
  }

  // Keep spotlight, pointer and caption on the target while the page scrolls, re-renders or resizes.
  function loop() {
    if (!cur) return;
    var root = cur.root, hole = root.querySelector(".yt-hole"), cap = root.querySelector(".yt-cap"), ptr = root.querySelector(".yt-ptr");
    var step = cur.list[cur.i], el = cur.el;
    if (el && !el.isConnected && step) el = cur.el = find(step.sel);
    var vw = innerWidth, vh = innerHeight, cw = cap.offsetWidth, ch = cap.offsetHeight, x, y;
    if (el) {
      var r = el.getBoundingClientRect(), pad = 6;
      var top = Math.max(4, r.top - pad), left = Math.max(4, r.left - pad);
      var w = Math.min(vw - 4, r.right + pad) - left, h = Math.min(vh - 4, r.bottom + pad) - top;
      set(hole, top, left, w, h);
      var px = r.left + r.width / 2, py = r.height < 60 ? r.top + r.height * 0.75 : r.top + Math.min(r.height / 2, vh / 2);
      px = Math.max(8, Math.min(vw - 30, px)); py = Math.max(8, Math.min(vh - 30, py));
      var tf = "translate(" + Math.round(px) + "px," + Math.round(py) + "px)";
      if (ptr.style.transform !== tf) ptr.style.transform = tf;
      x = r.left + r.width / 2 - cw / 2;
      if (top + h + 12 + ch < vh - 8) y = top + h + 12;
      else if (top - 12 - ch > 8) y = top - 12 - ch;
      else y = vh - ch - 16;
    } else {
      set(hole, vh / 2, vw / 2, 0, 0);
      x = (vw - cw) / 2; y = (vh - ch) / 2;
    }
    x = Math.max(12, Math.min(vw - cw - 12, x)); y = Math.max(12, Math.min(vh - ch - 12, y));
    cap.style.left = Math.round(x) + "px"; cap.style.top = Math.round(y) + "px";
    cur.raf = requestAnimationFrame(loop);
  }
  function set(n, top, left, w, h) {
    var s = n.style, v = [top, left, w, h].map(function (q) { return Math.round(q) + "px"; });
    if (s.top !== v[0]) s.top = v[0]; if (s.left !== v[1]) s.left = v[1];
    if (s.width !== v[2]) s.width = v[2]; if (s.height !== v[3]) s.height = v[3];
  }

  function onClick(e) {
    var b = e.target.closest("[data-yt]");
    e.stopPropagation();
    if (!b) { if (!e.target.closest(".yt-cap")) stop(); return; }
    var a = b.getAttribute("data-yt");
    if (a === "close") stop();
    else if (a === "toggle") setPaused(!cur.paused);
    else if (a === "next") go(cur.i + 1);
    else if (a === "back") go(cur.i - 1);
  }
  function onKey(e) {
    if (!cur) return;
    var rtl = document.dir === "rtl", k = e.key;
    if (k === "Escape") stop();
    else if (k === " " || k === "Spacebar") setPaused(!cur.paused);
    else if (k === (rtl ? "ArrowLeft" : "ArrowRight")) go(cur.i + 1);
    else if (k === (rtl ? "ArrowRight" : "ArrowLeft")) go(cur.i - 1);
    else return;
    e.preventDefault(); e.stopPropagation();
  }

  // Called by app.js after every render.
  function onRender(route, lang) {
    var key = tourKey(route);
    if (cur && (key !== cur.route || lang !== cur.lang)) stop();
    var host = document.querySelector("#content .page-header .header-actions");
    if (!TOURS[key] || !host) return;
    if (!host.querySelector(".ytour-btn")) {
      style();
      var btn = document.createElement("button");
      // 1.0.16: a "?" icon; the word (Guide / شرح) stays for screen readers and as the tooltip.
      btn.type = "button"; btn.className = "button ghost ytour-btn"; btn.title = t("tour.ui.title");
      btn.setAttribute("aria-label", t("tour.ui.title"));
      btn.innerHTML = I.help + '<span class="ux-label">' + t("tour.ui.button") + "</span>";
      btn.addEventListener("click", function (e) { e.stopPropagation(); start(tourKey(route)); });
      host.insertBefore(btn, host.firstChild);
    }
    if (route === "home" && !cur) {
      var seen = true; try { seen = !!localStorage.getItem(SEEN); } catch (_) { }
      if (!seen) {
        // Waits for the first-run welcome (or any dialog) to close: the tour is only marked seen when it starts.
        setTimeout(function () {
          var open = document.querySelector(".modal-layer.open, .command-palette.open");
          if (!cur && !open && location.hash.replace(/^#/, "") in { "": 1, home: 1 }) {
            try { localStorage.setItem(SEEN, "1"); } catch (_) { }
            start("home");
          }
        }, 600);
      }
    }
  }

  // The first render can happen before this script loads; catch up with it.
  if (Y.ui && Y.ui.state) onRender((location.hash || "").replace(/^#/, "") || "home", Y.ui.state().language);

  Y.tour = { onRender: onRender, start: start, stop: stop, tours: TOURS,
    now: function () { return cur && { route: cur.route, i: cur.i, n: cur.list.length, sel: cur.list[cur.i].sel, key: cur.list[cur.i].key, paused: cur.paused }; } };
})();
