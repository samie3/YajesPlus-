(function () {
  "use strict";

  // Who a contacts campaign goes to: all contacts, saved lists (one click each), or picked contacts.
  // Backed by audience.* in YajesForm.Audience.cs (contact-lists.json). The last choice is remembered there.
  // Used by Quick send and the Campaigns launch panel: html() + bind(root, name, onChange) + payload() + count().
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  var I = YAJES.i18n;
  if (I && typeof I.add === "function") {
    I.add("en", {
      "ap.all": "All contacts",
      "ap.pick": "Pick contacts",
      "ap.saveList": "Save as list",
      "ap.listName": "List name",
      "ap.newList": "New list",
      "ap.deleteList": "Delete list",
      "ap.deleteTitle": "Delete this list?",
      "ap.deleteBody": "The list \"{name}\" is deleted. The contacts stay in your contacts.",
      "ap.summary": "{count} will get this message",
      "ap.summaryOne": "1 contact will get this message",
      "ap.none": "Choose all contacts, a list, or pick contacts.",
      "ap.search": "Search name or number",
      "ap.selectShown": "Select shown",
      "ap.selectShownCount": "Select the {count} shown",
      "ap.selectAll": "Select all",
      "ap.deselectAll": "Deselect all",
      "ap.pickedOf": "{count} of {total} selected",
      "ap.moreHidden": "{count} more: search to narrow the list",
      "ap.noMatch": "No contact matches the search.",
      "ap.clearPicked": "Clear",
      "ap.done": "Done",
      "ap.picked": "{count} picked",
      "ap.saved": "List saved",
      "ap.loadFailed": "Lists could not be loaded.",
      "ap.retry": "Retry",
      "ap.loading": "Loading contacts…"
    });
    I.add("ar", {
      "ap.all": "كل جهات الاتصال",
      "ap.pick": "اختيار جهات",
      "ap.saveList": "حفظ كقائمة",
      "ap.listName": "اسم القائمة",
      "ap.newList": "قائمة جديدة",
      "ap.deleteList": "حذف القائمة",
      "ap.deleteTitle": "حذف هذه القائمة؟",
      "ap.deleteBody": "ستُحذف القائمة \"{name}\". تبقى الأرقام في جهات الاتصال.",
      "ap.summary": "سيستلم الرسالة {count}",
      "ap.summaryOne": "سيستلم الرسالة رقم واحد",
      "ap.none": "اختر كل جهات الاتصال أو قائمة أو جهات محددة.",
      "ap.search": "ابحث بالاسم أو الرقم",
      "ap.selectShown": "تحديد الظاهر",
      "ap.selectShownCount": "تحديد الظاهر ({count})",
      "ap.selectAll": "تحديد الكل",
      "ap.deselectAll": "إلغاء تحديد الكل",
      "ap.pickedOf": "تم تحديد {count} من {total}",
      "ap.moreHidden": "{count} أخرى: ابحث لتضييق القائمة",
      "ap.noMatch": "لا توجد جهة تطابق البحث.",
      "ap.clearPicked": "مسح",
      "ap.done": "تم",
      "ap.picked": "تم اختيار {count}",
      "ap.saved": "تم حفظ القائمة",
      "ap.loadFailed": "تعذر تحميل القوائم.",
      "ap.retry": "إعادة المحاولة",
      "ap.loading": "جارٍ تحميل جهات الاتصال…"
    });
  }

  var ap = { data: null, loading: false, failed: false, sel: null, listeners: {}, saveTimer: null, contactsSeen: -1 };

  function key(phone) {
    var digits = String(phone || "").replace(/[٠-٩]/g, function (d) { return String(d.charCodeAt(0) - 0x0660); }).replace(/\D/g, "");
    return digits.replace(/^00/, "");
  }

  function notify() {
    Object.keys(ap.listeners).forEach(function (name) { try { ap.listeners[name](); } catch (error) { /* a page that is gone */ } });
  }

  function load(force) {
    if (ap.loading || (ap.data && !force)) return;
    ap.loading = true;
    ui.bridge.send("audience.state", {}, 30000).then(function (data) {
      ap.loading = false;
      ap.failed = false;
      ap.data = data || { lists: [], contacts: [] };
      ap.contactsSeen = contactsCount();
      if (!ap.sel) {
        var last = ap.data.last && ap.data.last.contacts;
        ap.sel = last ? normalize(last) : { mode: "all", lists: [], add: [], remove: [] };
      } else {
        ap.sel.lists = ap.sel.lists.filter(function (id) { return !!findList(id); });
      }
      notify();
    }).catch(function () {
      ap.loading = false;
      ap.failed = true;
      notify();
    });
  }

  function contactsCount() {
    var state = ui.state();
    return Number(state && state.counts && state.counts.contacts) || 0;
  }

  // Contacts changed (paste, import, delete): read them again so the count stays true.
  function refreshIfContactsChanged() {
    if (ap.data && contactsCount() !== ap.contactsSeen) load(true);
  }

  function normalize(value) {
    var v = value || {};
    return {
      mode: String(v.mode || "").toLowerCase() === "all" ? "all" : "pick",
      lists: Array.isArray(v.lists) ? v.lists.slice() : [],
      add: Array.isArray(v.add) ? v.add.slice() : [],
      remove: Array.isArray(v.remove) ? v.remove.slice() : []
    };
  }

  function findList(id) {
    return ((ap.data && ap.data.lists) || []).filter(function (list) { return list.id === id; })[0] || null;
  }

  // Same rules as ContactLists.Resolve: each number once, "remove" wins.
  function resolved() {
    if (!ap.data || !ap.sel) return [];
    var removed = {};
    ap.sel.remove.forEach(function (phone) { removed[key(phone)] = true; });
    var seen = {}, out = [];
    function take(phone) {
      var k = key(phone);
      if (k && !removed[k] && !seen[k]) { seen[k] = true; out.push(phone); }
    }
    if (ap.sel.mode === "all") {
      (ap.data.contacts || []).forEach(function (c) { take(c.phone); });
      return out;
    }
    ap.sel.lists.forEach(function (id) {
      var list = findList(id);
      if (list) (list.phones || []).forEach(take);
    });
    ap.sel.add.forEach(take);
    return out;
  }

  function changed() {
    clearTimeout(ap.saveTimer);
    ap.saveTimer = setTimeout(function () {
      ui.bridge.send("audience.last-save", { kind: "contacts", selection: ap.sel }).catch(function () { /* kept for the next launch */ });
    }, 600);
    notify();
  }

  function chip(label, count, active, attrs, extra) {
    return '<span class="ap-chip' + (active ? " active" : "") + '"><button type="button" class="ap-chip-pick" aria-pressed="' + active + '" ' + attrs + ">" +
      (active ? icon("check") : "") + '<bdi dir="auto">' + esc(label) + '</bdi><span class="count">' + esc(num(count)) + "</span></button>" + (extra || "") + "</span>";
  }

  function html() {
    load(false);
    refreshIfContactsChanged();
    if (ap.failed) {
      return '<div class="ap" data-ap><div class="notice warning">' + icon("alert") + "<span>" + esc(t("ap.loadFailed")) +
        '</span><button type="button" class="button secondary small" data-ap-action="retry">' + esc(t("ap.retry")) + "</button></div></div>";
    }
    if (!ap.data || !ap.sel) return '<div class="ap" data-ap><div class="empty-inline">' + esc(t("ap.loading")) + "</div></div>";
    var all = ap.sel.mode === "all";
    var chips = [chip(t("ap.all"), (ap.data.contacts || []).length, all, 'data-ap-action="all"')];
    (ap.data.lists || []).forEach(function (list) {
      var on = !all && ap.sel.lists.indexOf(list.id) >= 0;
      var del = '<button type="button" class="ap-chip-x" data-ap-action="delete" data-id="' + esc(list.id) + '" title="' + esc(t("ap.deleteList")) + '" aria-label="' + esc(t("ap.deleteList")) + '">' + icon("x") + "</button>";
      // 1.0.26: a smart list (rule) shows a mark and opens its conditions for editing.
      var edit = list.rule ? '<button type="button" class="ap-chip-x" data-ap-action="edit-rule" data-id="' + esc(list.id) + '" title="' + esc(t("sl.edit")) + '" aria-label="' + esc(t("sl.edit")) + '">' + icon("spark") + "</button>" : "";
      chips.push(chip(list.name, list.count, on, 'data-ap-action="list" data-id="' + esc(list.id) + '"' + (list.rule ? ' data-smart="1"' : ""), edit + del));
    });
    var picked = all ? 0 : ap.sel.add.length;
    var total = resolved().length;
    var summary = total ? (total === 1 ? t("ap.summaryOne") : t("ap.summary", { count: num(total) })) : t("ap.none");
    return '<div class="ap" data-ap>' +
      '<div class="ap-chips" role="group" aria-label="' + esc(t("qs.to")) + '">' + chips.join("") + "</div>" +
      '<div class="ap-row"><span class="ap-summary' + (total ? "" : " warn") + '">' + esc(summary) + "</span>" +
        '<span class="ap-tools">' +
          '<button type="button" class="button ghost small" data-ap-action="pick">' + icon("contacts") + esc(picked ? t("ap.picked", { count: num(picked) }) : t("ap.pick")) + "</button>" +
          (!all && total ? '<button type="button" class="button ghost small" data-ap-action="save">' + icon("star") + esc(t("ap.saveList")) + "</button>" : "") +
          (YAJES.smartLists ? '<button type="button" class="button ghost small" data-ap-action="smart" title="' + esc(t("sl.newTip")) + '">' + icon("spark") + esc(t("sl.new")) + "</button>" : "") +
        "</span></div></div>";
  }

  // 1.0.23 (P0.5): a wide dialog with a scrolling list and a footer that stays visible (Cancel / Done), Select all (every
  // contact), Select shown (the search results), Deselect all, and "n of total selected". Cancel (or Esc / the close
  // button) discards every change made in the dialog; only Done applies it.
  function openPicker() {
    var contacts = (ap.data && ap.data.contacts) || [];
    var picked = {};
    ap.sel.add.forEach(function (phone) { picked[key(phone)] = phone; });
    var body = ui.showModal(t("ap.pick"), "", [
      { label: t("common.cancel") },
      { label: t("ap.done"), kind: "primary", onClick: function () {
        if (ap.sel.mode === "all") ap.sel = { mode: "pick", lists: [], add: [], remove: [] };
        ap.sel.add = Object.keys(picked).map(function (k) { return picked[k]; });
        ap.sel.remove = [];
        changed();
      } }
    ], { wide: true });
    var modal = body && body.closest ? body.closest(".modal") : null;
    if (modal) modal.classList.add("p0-wide-modal");
    body.innerHTML = '<div class="ap-picker"><div class="ap-picker-bar"><input type="search" class="select" id="ap-search" dir="auto" placeholder="' + esc(t("ap.search")) + '" aria-label="' + esc(t("ap.search")) + '">' +
      '<span class="ap-picker-actions">' +
      '<button type="button" class="button ghost small" data-ap-pick="all">' + esc(t("ap.selectAll")) + "</button>" +
      '<button type="button" class="button ghost small" data-ap-pick="shown" hidden style="display:none">' + esc(t("ap.selectShown")) + "</button>" +
      '<button type="button" class="button ghost small" data-ap-pick="clear">' + esc(t("ap.deselectAll")) + "</button></span></div>" +
      '<div class="ap-picker-count" id="ap-picked" aria-live="polite"></div><div class="ap-picker-list" id="ap-list"></div></div>';
    var list = body.querySelector("#ap-list"), search = body.querySelector("#ap-search"), countEl = body.querySelector("#ap-picked");
    var shownButton = body.querySelector('[data-ap-pick="shown"]');
    // 1.0.26 (P3 performance): every contact can be shown, not only the first 400. Only the rows on screen are drawn
    // (fixed row height, as many columns as fit), so 50 000 contacts scroll as smoothly as 50.
    var ROW = 46, COL = 232;
    var current = [];
    function shown() {
      var q = (search.value || "").trim().toLowerCase(), qd = key(q);
      return contacts.filter(function (c) {
        if (!q) return true;
        return String(c.name || "").toLowerCase().indexOf(q) >= 0 || (qd && key(c.phone).indexOf(qd) >= 0);
      });
    }
    function paintCount() {
      countEl.textContent = t("ap.pickedOf", { count: num(Object.keys(picked).length), total: num(contacts.length) });
    }
    function paint() {
      var rows = shown();
      var filtered = !!(search.value || "").trim();
      if (shownButton) {
        shownButton.hidden = !filtered;
        shownButton.style.display = filtered ? "" : "none";
        shownButton.textContent = t("ap.selectShownCount", { count: num(rows.length) });
      }
      current = rows;
      list.scrollTop = 0;
      if (!rows.length) {
        list.classList.remove("ap-virtual");
        list.innerHTML = '<div class="empty-inline">' + esc(t("ap.noMatch")) + "</div>";
      } else {
        list.classList.add("ap-virtual");
        list.innerHTML = '<div class="ap-vspace"><div class="ap-vrows"></div></div>';
        paintRows();
      }
      paintCount();
    }
    function rowHtml(c) {
      var k = key(c.phone);
      return '<label class="check-row ap-pick-row"><input type="checkbox" data-ap-phone="' + esc(c.phone) + '"' + (picked[k] ? " checked" : "") + '><span><bdi dir="auto">' + esc(c.name || c.phone) + '</bdi><small dir="ltr">' + esc(c.phone) + "</small></span></label>";
    }
    function paintRows() {
      var space = list.querySelector(".ap-vspace"), holder = list.querySelector(".ap-vrows");
      if (!space || !holder) return;
      var cols = Math.max(1, Math.floor((list.clientWidth || COL) / COL));
      var lines = Math.ceil(current.length / cols);
      space.style.height = lines * ROW + "px";
      var first = Math.max(0, Math.floor(list.scrollTop / ROW) - 4);
      var last = Math.min(lines, Math.ceil((list.scrollTop + (list.clientHeight || 400)) / ROW) + 4);
      holder.style.transform = "translateY(" + first * ROW + "px)";
      holder.style.gridTemplateColumns = "repeat(" + cols + ", minmax(0, 1fr))";
      holder.innerHTML = current.slice(first * cols, last * cols).map(rowHtml).join("");
    }
    var frame = 0;
    list.addEventListener("scroll", function () {
      if (frame) return;
      frame = requestAnimationFrame(function () { frame = 0; paintRows(); });
    });
    search.addEventListener("input", paint);
    body.addEventListener("change", function (event) {
      var phone = event.target && event.target.getAttribute("data-ap-phone");
      if (phone === null || phone === undefined) return;
      if (event.target.checked) picked[key(phone)] = phone; else delete picked[key(phone)];
      paintCount();
    });
    body.addEventListener("click", function (event) {
      var b = event.target.closest && event.target.closest("[data-ap-pick]");
      if (!b) return;
      var what = b.getAttribute("data-ap-pick");
      if (what === "clear") picked = {};
      else (what === "all" ? contacts : shown()).forEach(function (c) { var k = key(c.phone); if (k) picked[k] = c.phone; });
      paintRows();
      paintCount();
    });
    paint();
    search.focus();
  }

  function act(button) {
    var action = button.getAttribute("data-ap-action");
    var id = button.getAttribute("data-id");
    if (action === "retry") { ap.failed = false; load(true); notify(); return; }
    if (!ap.sel) return;
    if (action === "all") {
      ap.sel = ap.sel.mode === "all" ? { mode: "pick", lists: [], add: [], remove: [] } : { mode: "all", lists: [], add: [], remove: [] };
      changed();
    } else if (action === "list") {
      if (ap.sel.mode === "all") ap.sel = { mode: "pick", lists: [], add: [], remove: [] };
      var at = ap.sel.lists.indexOf(id);
      if (at >= 0) ap.sel.lists.splice(at, 1); else ap.sel.lists.push(id);
      changed();
    } else if (action === "pick") {
      openPicker();
    } else if (action === "smart" || action === "edit-rule") {
      if (!YAJES.smartLists) return;
      YAJES.smartLists.open({ list: action === "edit-rule" ? findList(id) : null, onSaved: function (data) {
        if (data && data.state) ap.data = data.state;
        if (data && data.id && action === "smart") ap.sel = { mode: "pick", lists: [data.id], add: [], remove: [] };
        changed();
      } });
    } else if (action === "save") {
      ui.promptAction(t("ap.saveList"), t("ap.listName"), "", function (name) {
        ui.bridge.send("audience.list-create", { name: name, phones: resolved() }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          if (data && data.id) ap.sel = { mode: "pick", lists: [data.id], add: [], remove: [] };
          ui.toast(t("ap.saved"), "success");
          changed();
        }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
      });
    } else if (action === "delete") {
      var list = findList(id);
      if (!list) return;
      ui.confirmAction(t("ap.deleteTitle"), t("ap.deleteBody", { name: list.name }), t("ap.deleteList"), function () {
        ui.bridge.send("audience.list-delete", { id: id }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          ap.sel.lists = ap.sel.lists.filter(function (x) { return x !== id; });
          changed();
        }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
      });
    }
  }

  // One click listener for every picker on any page; each page registers onChange by name to repaint its counts.
  document.addEventListener("click", function (event) {
    var button = event.target && event.target.closest && event.target.closest("[data-ap] [data-ap-action]");
    if (button) { event.preventDefault(); event.stopPropagation(); act(button); }
  }, true);

  function bind(root, name, onChange) {
    if (typeof onChange === "function") ap.listeners[name] = onChange;
  }

  YAJES.audiencePicker = {
    html: html,
    bind: bind,
    ready: function () { return !!(ap.data && ap.sel); },
    count: function () { return resolved().length; },
    // Sent with campaign.start as "recipients" (AudienceSelection in ContactLists.cs).
    payload: function () { return ap.sel ? { mode: ap.sel.mode, lists: ap.sel.lists.slice(), add: ap.sel.add.slice(), remove: ap.sel.remove.slice() } : null; },
    reload: function () { load(true); },
    // UX 2.0: Contacts "Send to selected" picks exactly these numbers for the next campaign.
    usePhones: function (phones) {
      var seen = {};
      var add = (phones || []).filter(function (phone) { var k = key(phone); if (!k || seen[k]) return false; seen[k] = true; return true; });
      if (!add.length) return;
      ap.sel = { mode: "pick", lists: [], add: add, remove: [] };
      changed();
    },
    // ux20 (maps): choose an audience from another page (a list just saved from Google Maps leads), then read it again.
    select: function (selection) { ap.sel = normalize(selection); load(true); }
  };
})();
