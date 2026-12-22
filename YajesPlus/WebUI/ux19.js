(function () {
  "use strict";

  // 1.0.19: "Send a test to me", the review before a campaign starts, and "/" saved replies in message boxes.
  // Used by the composer and Campaigns (app.js), Quick send (pages/quick-send.js) and Broadcast (pages/broadcast.js) through YAJES.ux19.
  // Ideas from Listmonk/Mautic ("send test", pre-launch summary) and Chatwoot (canned responses); no code taken.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  function lang() { return ui.state().language === "ar" ? "ar" : "en"; }

  // ----- Send a test to me -----

  var testBusy = false;

  // request: { audience, variant, recipients? }; before: optional function returning a promise (save unsaved text first).
  // command: the bridge command, "testsend.send" unless given (Broadcast uses "broadcast.test-send").
  function sendTest(request, button, before, command) {
    if (testBusy) return Promise.resolve(null);
    testBusy = true;
    if (button) { button.disabled = true; button.setAttribute("aria-busy", "true"); }
    ui.toast(t("ux19.testSending"), "info");
    var ready = typeof before === "function" ? Promise.resolve().then(before).catch(function () {}) : Promise.resolve();
    return ready.then(function () {
      return ui.bridge.send(command || "testsend.send", request || {}, 6 * 60 * 1000);
    }).then(function (data) {
      var to = (data && data.to) || "";
      ui.toast(data && data.sample ? t("ux19.testSentAs", { to: to, name: data.sample }) : t("ux19.testSent", { to: to }), "success");
      if (data && data.skippedParts) ui.toast(t("ux19.testSkipped", { count: num(data.skippedParts) }), "warning");
      gsTouched();
      return data;
    }).catch(function (error) {
      ui.toast((error && error.message) || t("toast.error"), "error");
      return null;
    }).then(function (data) {
      testBusy = false;
      if (button && button.isConnected) { button.disabled = false; button.removeAttribute("aria-busy"); }
      return data;
    });
  }

  function testButton(action, className) {
    var label = t("ux19.test");
    return '<button type="button" class="' + (className || "button secondary") + '" data-action="' + action + '" title="' + esc(label) + '">' + icon("message") + esc(label) + "</button>";
  }

  // The getting-started checklist on Home reads this again after a test or a template.
  var gsListeners = [];
  function gsTouched() {
    if (typeof ui.refreshGetStarted === "function") ui.refreshGetStarted();
    gsListeners.forEach(function (fn) { try { fn(); } catch (error) { /* ignore */ } });
  }

  // ----- Review before Start -----

  function duration(seconds) {
    var s = Math.max(0, Math.round(Number(seconds) || 0));
    if (s < 60) return t("ux19.review.lessMin");
    var minutes = Math.round(s / 60);
    if (minutes < 60) return t("ux19.review.min", { n: num(minutes) });
    return t("ux19.review.hours", { h: num(Math.floor(minutes / 60)), m: num(minutes % 60) });
  }

  function paceLabel(preset) {
    return t("pace." + (preset === "safe" ? "careful" : (preset || "normal")));
  }

  function previewHtml(preview) {
    if (!preview) return "";
    var files = Array.isArray(preview.files) ? preview.files : [];
    var chips = files.map(function (file) {
      var kind = file.kind === "document" ? "file" : (file.kind || "file");
      return '<span class="rv-file">' + icon(kind) + '<span dir="auto">' + esc(file.name || "") + "</span></span>";
    }).join("") + (preview.polls ? '<span class="rv-file">' + icon("poll") + "<span>" + esc(t("ux19.review.polls", { count: num(preview.polls) })) + "</span></span>" : "");
    return '<div class="rv-preview"><div class="rv-label">' + esc(preview.to ? t("ux19.review.previewFor", { name: "\u2068" + preview.to + "\u2069" }) : t("ux19.review.preview")) + "</div>" +
      (chips ? '<div class="rv-files">' + chips + "</div>" : "") +
      (preview.text ? '<div class="rv-bubble" dir="auto">' + esc(preview.text) + "</div>" : "") + "</div>";
  }

  function reviewHtml(data, later, at) {
    var skipped = data.skipped || {};
    var reasons = [
      ["optedOut", skipped.optedOut], ["duplicate", skipped.duplicate], ["invalid", skipped.invalid], ["recent", skipped.recent]
    ].filter(function (item) { return Number(item[1]) > 0; });
    var skippedTotal = reasons.reduce(function (sum, item) { return sum + Number(item[1]); }, 0);
    var start = later && at ? new Date(at) : new Date();
    var finish = new Date(start.getTime() + Number(data.estimateSeconds || 0) * 1000);
    var finishText = ui.formatDate ? ui.formatDate(finish, later ? "dateTime" : "auto") : finish.toLocaleString();
    var accounts = Array.isArray(data.accounts) && data.accounts.length ? data.accounts.join(", ") : t("ux19.review.noAccount");
    var pace = data.pace || {};
    return '<div class="rv">' +
      (data.paused ? '<div class="notice warning">' + icon("pause") + "<span>" + esc(t("ux19.review.paused")) + "</span></div>" : "") +
      (!data.sendable ? '<div class="notice warning">' + icon("alert") + "<span>" + esc(t("ux19.review.nobody")) + "</span></div>" : "") +
      (Array.isArray(data.notes) ? data.notes.map(function (note) { return '<div class="notice">' + icon("info") + "<span>" + esc(note) + "</span></div>"; }).join("") : "") +
      '<div class="rv-stats">' +
        '<div class="rv-stat"><strong>' + esc(num(data.total || 0)) + "</strong><small>" + esc(t("ux19.review.recipients")) + "</small></div>" +
        '<div class="rv-stat ok"><strong>' + esc(num(data.sendable || 0)) + "</strong><small>" + esc(t("ux19.review.willGet")) + "</small></div>" +
        '<div class="rv-stat' + (skippedTotal ? " warn" : "") + '"><strong>' + esc(num(skippedTotal)) + "</strong><small>" + esc(t("ux19.review.skipped")) + "</small></div>" +
      "</div>" +
      (reasons.length ? '<ul class="rv-reasons">' + reasons.map(function (item) {
        return "<li><span>" + esc(t("ux19.review." + item[0])) + "</span><strong>" + esc(num(item[1])) + "</strong></li>";
      }).join("") + "</ul>" : "") +
      '<dl class="rv-facts">' +
        "<div><dt>" + esc(t("ux19.review.time")) + "</dt><dd>" + esc(duration(data.estimateSeconds)) + (data.sendable ? ' <small class="muted">· ' + esc(t("ux19.review.finish", { time: finishText })) + "</small>" : "") + "</dd></div>" +
        "<div><dt>" + esc(t("ux19.review.pace")) + "</dt><dd>" + esc(paceLabel(pace.preset)) + "</dd></div>" +
        "<div><dt>" + esc(t("ux19.review.account")) + '</dt><dd><bdi>' + esc(accounts) + "</bdi></dd></div>" +
        (data.perRecipient > 1 ? "<div><dt>" + esc(t("ux19.review.messages")) + "</dt><dd>" + esc(num(data.perRecipient)) + "</dd></div>" : "") +
      "</dl>" +
      previewHtml(data.preview) +
    "</div>";
  }

  // payload: what campaign.start gets. options: { later, at, onStart(payload), command }.
  // command: the bridge command that prepares the review, "review.campaign" unless given (Broadcast: "broadcast.review").
  function review(payload, options) {
    var opts = options || {};
    var later = !!opts.later;
    var ready = false;
    var canStart = true;
    var body = ui.showModal(t("ux19.review.title"), "", [
      { label: t("ux19.review.back") },
      { label: t(later ? "ux19.review.schedule" : "ux19.review.start"), kind: "primary", onClick: function () {
        if (!ready || !canStart) return false;
        if (typeof opts.onStart === "function") opts.onStart(payload);
      } }
    ], { wide: true });
    if (!body) return;
    var modal = body.closest(".modal");
    if (modal) modal.classList.add("rv-modal");
    var primary = modal ? modal.querySelector(".modal-actions .button.primary") : null;
    if (primary) primary.disabled = true;
    body.innerHTML = '<div class="rv-loading">' + esc(t("ux19.review.loading")) + "</div>";
    ui.bridge.send(opts.command || "review.campaign", payload, 60000).then(function (data) {
      if (!body.isConnected) return;
      ready = true;
      canStart = !!(data && data.sendable);
      body.innerHTML = reviewHtml(data || {}, later, opts.at);
      if (primary) primary.disabled = !canStart;
      if (primary && canStart) primary.focus();
    }).catch(function (error) {
      if (!body.isConnected) return;
      // The review is a help, never a wall: Start stays available when it cannot be prepared.
      ready = true;
      canStart = true;
      body.innerHTML = '<div class="notice warning">' + icon("alert") + "<span>" + esc(t("ux19.review.failed")) + (error && error.message ? " " + esc(error.message) : "") + "</span></div>";
      if (primary) primary.disabled = false;
    });
  }

  // ----- "/" saved replies -----

  var SLASH_IDS = ["composer-text", "qs-text", "ar-message", "bc-f-message", "lmap-chat-text"];
  var library = { rows: [], at: 0, loading: false };
  var pop = { el: null, box: null, start: -1, query: "", items: [], index: 0 };

  function slashBox(element) {
    return !!element && element.tagName === "TEXTAREA" && !element.readOnly && !element.disabled &&
      (SLASH_IDS.indexOf(element.id) >= 0 || element.hasAttribute("data-slash"));
  }

  function loadLibrary() {
    if (library.loading || Date.now() - library.at < 20000 || !ui.bridge) return;
    library.loading = true;
    ui.bridge.send("templates.state", {}, 20000).then(function (data) {
      var mine = (data && Array.isArray(data.customs) ? data.customs : []).map(function (item) { return { item: item, mine: true }; });
      var built = (data && Array.isArray(data.builtins) ? data.builtins : []).map(function (item) { return { item: item, mine: false }; });
      library.rows = mine.concat(built).filter(function (row) { return row.item && row.item.text; }).map(function (row) {
        return { id: "lib:" + row.item.id, name: String(row.item.name || ""), text: String(row.item.text || ""), lang: row.item.lang === "ar" ? "ar" : (row.item.lang === "en" ? "en" : ""), mine: row.mine };
      });
      library.at = Date.now();
      library.loading = false;
      if (pop.box) paint();
    }).catch(function () { library.loading = false; });
  }

  function allTemplates() {
    var local = typeof ui.templates === "function" ? ui.templates() : [];
    var mine = (Array.isArray(local) ? local : []).filter(function (item) { return item && item.text; }).map(function (item) {
      return { id: "local:" + item.id, name: String(item.name || ""), text: String(item.text), mine: true };
    });
    var current = lang();
    var lib = library.rows.filter(function (row) { return row.mine || !row.lang || row.lang === current; });
    return mine.concat(lib.filter(function (row) { return row.mine; }), lib.filter(function (row) { return !row.mine; }));
  }

  function fold(value) {
    return String(value || "").toLowerCase().replace(/[\u064B-\u065F\u0640]/g, "").replace(/[أإآ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه");
  }

  function matches(query) {
    var q = fold(query).trim();
    var list = allTemplates();
    if (!q) return list.slice(0, 40);
    var byName = list.filter(function (item) { return fold(item.name).indexOf(q) >= 0; });
    var byText = list.filter(function (item) { return byName.indexOf(item) < 0 && fold(item.text).indexOf(q) >= 0; });
    return byName.concat(byText).slice(0, 40);
  }

  // Where the caret is inside a textarea, in viewport pixels (mirror element with the same text and style).
  function caretPoint(box, position) {
    var style = window.getComputedStyle(box);
    var mirror = document.createElement("div");
    ["boxSizing", "width", "fontFamily", "fontSize", "fontWeight", "lineHeight", "letterSpacing", "paddingTop", "paddingRight", "paddingBottom", "paddingLeft", "borderTopWidth", "borderRightWidth", "borderBottomWidth", "borderLeftWidth", "textAlign", "direction", "tabSize", "wordSpacing"].forEach(function (name) {
      mirror.style[name] = style[name];
    });
    mirror.style.position = "fixed";
    mirror.style.visibility = "hidden";
    mirror.style.whiteSpace = "pre-wrap";
    mirror.style.overflowWrap = "break-word";
    mirror.style.top = "0";
    mirror.style.left = "-9999px";
    mirror.textContent = box.value.slice(0, position);
    var mark = document.createElement("span");
    mark.textContent = "\u200b";
    mirror.appendChild(mark);
    document.body.appendChild(mirror);
    var rect = box.getBoundingClientRect();
    var line = parseFloat(style.lineHeight) || (parseFloat(style.fontSize) || 14) * 1.4;
    var point = {
      x: rect.left + mark.offsetLeft - box.scrollLeft,
      y: rect.top + mark.offsetTop - box.scrollTop + line,
      rect: rect
    };
    document.body.removeChild(mirror);
    point.y = Math.min(Math.max(point.y, rect.top + line), rect.bottom);
    return point;
  }

  function closePop() {
    if (pop.el) pop.el.remove();
    pop.el = null;
    pop.box = null;
    pop.start = -1;
    pop.items = [];
  }

  function place() {
    if (!pop.el || !pop.box) return;
    var point = caretPoint(pop.box, pop.box.selectionStart || 0);
    var width = Math.min(340, window.innerWidth - 16);
    var height = pop.el.offsetHeight || 260;
    var rtl = (document.documentElement.getAttribute("dir") || "") === "rtl";
    var left = rtl ? point.x - width : point.x;
    left = Math.max(8, Math.min(left, window.innerWidth - width - 8));
    var top = point.y + 4;
    if (top + height > window.innerHeight - 8) top = Math.max(8, point.y - height - 24);
    pop.el.style.width = width + "px";
    pop.el.style.left = left + "px";
    pop.el.style.top = top + "px";
  }

  function paint() {
    if (!pop.box) return;
    pop.items = matches(pop.query);
    if (pop.index >= pop.items.length) pop.index = Math.max(0, pop.items.length - 1);
    if (!pop.el) {
      pop.el = document.createElement("div");
      pop.el.className = "slash-pop";
      pop.el.setAttribute("role", "listbox");
      pop.el.addEventListener("mousedown", function (event) { event.preventDefault(); });
      pop.el.addEventListener("click", function (event) {
        var option = event.target.closest("[data-slash-index]");
        if (option) { choose(Number(option.getAttribute("data-slash-index"))); return; }
        if (event.target.closest("[data-slash-manage]")) { closePop(); ui.navigate("templates"); }
      });
      document.body.appendChild(pop.el);
    }
    pop.el.setAttribute("aria-label", t("ux19.slash.title"));
    var empty = !allTemplates().length;
    var group = "";
    var rows = pop.items.map(function (item, index) {
      var head = "";
      var name = item.mine ? "mine" : "library";
      if (name !== group) {
        group = name;
        head = '<div class="slash-group">' + esc(t("ux19.slash." + name)) + "</div>";
      }
      return head + '<div class="slash-item' + (index === pop.index ? " active" : "") + '" role="option" aria-selected="' + (index === pop.index) + '" data-slash-index="' + index + '">' +
        '<strong dir="auto">' + esc(item.name || "") + '</strong><small dir="auto">' + esc(item.text.replace(/\s+/g, " ").slice(0, 90)) + "</small></div>";
    }).join("");
    pop.el.innerHTML = '<div class="slash-head"><span>' + icon("template") + esc(t("ux19.slash.title")) + (pop.query ? ' <code dir="auto">/' + esc(pop.query) + "</code>" : "") + '</span><button type="button" class="text-link" data-slash-manage>' + esc(t("ux19.slash.manage")) + "</button></div>" +
      '<div class="slash-list">' + (rows || '<div class="slash-empty">' + esc(t(empty ? "ux19.slash.none" : "ux19.slash.empty")) + "</div>") + "</div>" +
      '<div class="slash-hint">' + esc(t("ux19.slash.hint")) + "</div>";
    var active = pop.el.querySelector(".slash-item.active");
    if (active && active.scrollIntoView) active.scrollIntoView({ block: "nearest" });
    place();
  }

  function choose(index) {
    var item = pop.items[index];
    var box = pop.box;
    if (!item || !box) { closePop(); return; }
    var caret = box.selectionStart || 0;
    var start = pop.start;
    closePop();
    var before = box.value.slice(0, start);
    var after = box.value.slice(caret);
    box.value = before + item.text + after;
    var at = before.length + item.text.length;
    box.focus();
    try { box.setSelectionRange(at, at); } catch (error) { /* ignore */ }
    box.dispatchEvent(new Event("input", { bubbles: true }));
  }

  // A "/" at the start of the box or after a space or new line opens the list; the text after it searches.
  function check(box) {
    if (!slashBox(box)) return;
    var caret = box.selectionStart || 0;
    if (box.selectionEnd !== caret) { closePop(); return; }
    var text = box.value.slice(Math.max(0, caret - 40), caret);
    var match = /(^|[\s\u00a0])\/([^\s\/]{0,30})$/.exec(text);
    if (!match || (caret - 40 > 0 && match.index === 0 && match[1] === "")) { if (pop.box === box) closePop(); return; }
    var start = caret - match[2].length - 1;
    if (pop.box !== box || pop.start !== start) pop.index = 0;
    if (pop.box && pop.box !== box) closePop();
    pop.box = box;
    pop.start = start;
    pop.query = match[2];
    loadLibrary();
    paint();
  }

  document.addEventListener("input", function (event) {
    if (event.isComposing) return;
    var box = event.target;
    if (pop.box && box === pop.box) { check(box); return; }
    if (slashBox(box)) check(box);
  }, true);

  // Window capture runs before the page's own key handlers (Enter to send, Esc to close a dialog).
  window.addEventListener("keydown", function (event) {
    if (!pop.box || event.target !== pop.box || event.isComposing) return;
    var key = event.key;
    if (key === "ArrowDown" || key === "ArrowUp") {
      if (!pop.items.length) return;
      event.preventDefault();
      event.stopPropagation();
      pop.index = (pop.index + (key === "ArrowDown" ? 1 : pop.items.length - 1)) % pop.items.length;
      paint();
    } else if ((key === "Enter" && !event.shiftKey && !event.ctrlKey && !event.metaKey && !event.altKey) || key === "Tab") {
      if (!pop.items.length) { if (key === "Enter") closePop(); return; }
      event.preventDefault();
      event.stopPropagation();
      choose(pop.index);
    } else if (key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      closePop();
    }
  }, true);

  document.addEventListener("focusout", function (event) {
    if (pop.box && event.target === pop.box) setTimeout(function () { if (pop.box && document.activeElement !== pop.box) closePop(); }, 120);
  }, true);
  document.addEventListener("click", function (event) {
    if (pop.box && event.target === pop.box) check(pop.box);
  }, true);
  window.addEventListener("resize", function () { if (pop.box) place(); });
  window.addEventListener("hashchange", closePop);
  document.addEventListener("scroll", function (event) {
    if (!pop.box) return;
    if (pop.el && pop.el.contains(event.target)) return;
    place();
  }, true);

  YAJES.ux19 = {
    test: sendTest,
    testButton: testButton,
    review: review,
    duration: duration,
    onGetStartedChange: function (fn) { if (typeof fn === "function") gsListeners.push(fn); },
    touched: gsTouched,
    closeSlash: closePop
  };
})();
