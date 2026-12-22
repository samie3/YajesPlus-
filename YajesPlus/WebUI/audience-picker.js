(function () {
  "use strict";

  // Who a contacts campaign goes to: all contacts, saved lists (one click each), or picked contacts.
  // Backed by audience.* in YajesForm.Audience.cs (contact-lists.json). The last choice is remembered there.
  // Used by Quick send and the Campaigns launch panel: html() + bind(root, name, onChange) + payload() + count().
  // 1.0.21: the same for group campaigns in .groups (all groups, saved group lists, or picked groups).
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
      "ap.clearPicked": "Clear",
      "ap.done": "Done",
      "ap.picked": "{count} picked",
      "ap.saved": "List saved",
      "ap.loadFailed": "Lists could not be loaded.",
      "ap.retry": "Retry",
      "ap.loading": "Loading contacts…",
      "ap.g.all": "All groups",
      "ap.g.pick": "Pick groups",
      "ap.g.summary": "{count} groups will get this message",
      "ap.g.summaryOne": "1 group will get this message",
      "ap.g.none": "Choose all groups, a list, or pick groups.",
      "ap.g.search": "Search groups",
      "ap.g.empty": "No groups yet. Get your groups from WhatsApp first.",
      "ap.g.open": "Get groups",
      "ap.g.deleteBody": "The list \"{name}\" is deleted. The groups are not changed."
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
      "ap.clearPicked": "مسح",
      "ap.done": "تم",
      "ap.picked": "تم اختيار {count}",
      "ap.saved": "تم حفظ القائمة",
      "ap.loadFailed": "تعذر تحميل القوائم.",
      "ap.retry": "إعادة المحاولة",
      "ap.loading": "جارٍ تحميل جهات الاتصال…",
      "ap.g.all": "كل المجموعات",
      "ap.g.pick": "اختيار مجموعات",
      "ap.g.summary": "ستستلم الرسالة {count} مجموعة",
      "ap.g.summaryOne": "ستستلم الرسالة مجموعة واحدة",
      "ap.g.none": "اختر كل المجموعات أو قائمة أو مجموعات محددة.",
      "ap.g.search": "ابحث في المجموعات",
      "ap.g.empty": "لا توجد مجموعات بعد. اجلب مجموعاتك من واتساب أولًا.",
      "ap.g.open": "جلب المجموعات",
      "ap.g.deleteBody": "ستُحذف القائمة \"{name}\". لن تتغير المجموعات."
    });
  }

  var ap = { data: null, loading: false, failed: false, sel: null, gsel: null, listeners: {}, saveTimer: null, gsaveTimer: null, contactsSeen: -1, groupsSeen: -1 };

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
      ap.groupsSeen = groupsCount();
      if (!ap.gsel) {
        var lastGroups = ap.data.last && ap.data.last.groups;
        ap.gsel = lastGroups ? gnormalize(lastGroups) : { mode: "all", groups: [], groupLists: [] };
      } else {
        ap.gsel.groupLists = ap.gsel.groupLists.filter(function (id) { return !!findGroupList(id); });
      }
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

  function groupsCount() {
    var state = ui.state();
    return Number(state && state.counts && state.counts.groups) || 0;
  }

  // Contacts or groups changed (paste, import, sync, delete): read them again so the count stays true.
  function refreshIfContactsChanged() {
    if (ap.data && (contactsCount() !== ap.contactsSeen || groupsCount() !== ap.groupsSeen)) load(true);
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
      chips.push(chip(list.name, list.count, on, 'data-ap-action="list" data-id="' + esc(list.id) + '"', del));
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
        "</span></div></div>";
  }

  function openPicker() {
    var contacts = (ap.data && ap.data.contacts) || [];
    var picked = {};
    ap.sel.add.forEach(function (phone) { picked[key(phone)] = phone; });
    var body = ui.showModal(t("ap.pick"), "", [
      { label: t("ap.done"), kind: "primary", onClick: function () {
        if (ap.sel.mode === "all") ap.sel = { mode: "pick", lists: [], add: [], remove: [] };
        ap.sel.add = Object.keys(picked).map(function (k) { return picked[k]; });
        ap.sel.remove = [];
        changed();
      } }
    ]);
    body.innerHTML = '<div class="ap-picker"><div class="ap-picker-bar"><input type="search" class="select" id="ap-search" dir="auto" placeholder="' + esc(t("ap.search")) + '">' +
      '<button type="button" class="button ghost small" data-ap-pick="shown">' + esc(t("ap.selectShown")) + "</button>" +
      '<button type="button" class="button ghost small" data-ap-pick="clear">' + esc(t("ap.clearPicked")) + "</button></div>" +
      '<div class="ap-picker-count" id="ap-picked"></div><div class="ap-picker-list" id="ap-list"></div></div>';
    var list = body.querySelector("#ap-list"), search = body.querySelector("#ap-search"), countEl = body.querySelector("#ap-picked");
    var LIMIT = 400;
    function shown() {
      var q = (search.value || "").trim().toLowerCase(), qd = key(q);
      return contacts.filter(function (c) {
        if (!q) return true;
        return String(c.name || "").toLowerCase().indexOf(q) >= 0 || (qd && key(c.phone).indexOf(qd) >= 0);
      });
    }
    function paint() {
      var rows = shown();
      list.innerHTML = rows.slice(0, LIMIT).map(function (c) {
        var k = key(c.phone);
        return '<label class="check-row ap-pick-row"><input type="checkbox" data-ap-phone="' + esc(c.phone) + '"' + (picked[k] ? " checked" : "") + '><span><bdi dir="auto">' + esc(c.name || c.phone) + '</bdi><small dir="ltr">' + esc(c.phone) + "</small></span></label>";
      }).join("") + (rows.length > LIMIT ? '<div class="subtle">+' + esc(num(rows.length - LIMIT)) + "</div>" : "");
      countEl.textContent = t("ap.picked", { count: num(Object.keys(picked).length) });
    }
    search.addEventListener("input", paint);
    body.addEventListener("change", function (event) {
      var phone = event.target && event.target.getAttribute("data-ap-phone");
      if (phone === null || phone === undefined) return;
      if (event.target.checked) picked[key(phone)] = phone; else delete picked[key(phone)];
      countEl.textContent = t("ap.picked", { count: num(Object.keys(picked).length) });
    });
    body.addEventListener("click", function (event) {
      var b = event.target.closest && event.target.closest("[data-ap-pick]");
      if (!b) return;
      if (b.getAttribute("data-ap-pick") === "clear") picked = {};
      else shown().forEach(function (c) { picked[key(c.phone)] = c.phone; });
      paint();
    });
    paint();
    search.focus();
  }

  function act(button) {
    var action = button.getAttribute("data-ap-action");
    var id = button.getAttribute("data-id");
    if (action === "retry") { ap.failed = false; load(true); notify(); return; }
    if (action.indexOf("g-") === 0) { gact(action, id); return; }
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
    } else if (action === "save") {
      ui.promptAction(t("ap.saveList"), t("ap.listName"), "", function (name) {
        ui.bridge.send("audience.list-create", { name: name, phones: resolved() }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          if (data && data.id) ap.sel = { mode: "pick", lists: [data.id], add: [], remove: [] };
          ui.toast(t("ap.saved"), "success");
          changed();
        }).catch(function (error) { ui.toast((error && error.message) || t("toast.error"), "error"); });
      });
    } else if (action === "delete") {
      var list = findList(id);
      if (!list) return;
      ui.confirmAction(t("ap.deleteTitle"), t("ap.deleteBody", { name: list.name }), t("ap.deleteList"), function () {
        ui.bridge.send("audience.list-delete", { id: id }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          ap.sel.lists = ap.sel.lists.filter(function (x) { return x !== id; });
          changed();
        }).catch(function (error) { ui.toast((error && error.message) || t("toast.error"), "error"); });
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

  // ----- 1.0.21: groups (ApplyGroupAudience in YajesForm.Audience.cs) -----

  function gnormalize(value) {
    var v = value || {};
    return {
      mode: String(v.mode || "").toLowerCase() === "all" ? "all" : "pick",
      groups: Array.isArray(v.groups) ? v.groups.slice() : [],
      groupLists: Array.isArray(v.groupLists) ? v.groupLists.slice() : []
    };
  }

  function allGroups() {
    return (ap.data && ap.data.groups) || [];
  }

  function findGroupList(id) {
    return ((ap.data && ap.data.groupLists) || []).filter(function (list) { return list.id === id; })[0] || null;
  }

  // The groups the campaign goes to, as the app resolves them: picked groups and the groups of the chosen lists that
  // are among your groups now, each once.
  function gresolved() {
    if (!ap.data || !ap.gsel) return [];
    var groups = allGroups();
    if (ap.gsel.mode === "all") return groups.slice();
    var wanted = {};
    ap.gsel.groups.forEach(function (id) { wanted[id] = true; });
    ap.gsel.groupLists.forEach(function (listId) {
      var list = findGroupList(listId);
      if (list) (list.groups || []).forEach(function (id) { wanted[id] = true; });
    });
    return groups.filter(function (g) { return wanted[g.id]; });
  }

  function gchanged() {
    clearTimeout(ap.gsaveTimer);
    ap.gsaveTimer = setTimeout(function () {
      ui.bridge.send("audience.last-save", { kind: "groups", selection: ap.gsel }).catch(function () { /* kept for the next launch */ });
    }, 600);
    notify();
  }

  function ghtml() {
    load(false);
    refreshIfContactsChanged();
    if (ap.failed) {
      return '<div class="ap" data-ap><div class="notice warning">' + icon("alert") + "<span>" + esc(t("ap.loadFailed")) +
        '</span><button type="button" class="button secondary small" data-ap-action="retry">' + esc(t("ap.retry")) + "</button></div></div>";
    }
    if (!ap.data || !ap.gsel) return '<div class="ap" data-ap><div class="empty-inline">' + esc(t("ap.loading")) + "</div></div>";
    var groups = allGroups();
    if (!groups.length) {
      return '<div class="ap" data-ap><div class="ap-row"><span class="ap-summary warn">' + esc(t("ap.g.empty")) + "</span>" +
        '<span class="ap-tools"><button type="button" class="button secondary small" data-action="show-groups">' + icon("group") + esc(t("ap.g.open")) + "</button></span></div></div>";
    }
    var all = ap.gsel.mode === "all";
    var chips = [chip(t("ap.g.all"), groups.length, all, 'data-ap-action="g-all"')];
    ((ap.data && ap.data.groupLists) || []).forEach(function (list) {
      var on = !all && ap.gsel.groupLists.indexOf(list.id) >= 0;
      var del = '<button type="button" class="ap-chip-x" data-ap-action="g-delete" data-id="' + esc(list.id) + '" title="' + esc(t("ap.deleteList")) + '" aria-label="' + esc(t("ap.deleteList")) + '">' + icon("x") + "</button>";
      chips.push(chip(list.name, list.count, on, 'data-ap-action="g-list" data-id="' + esc(list.id) + '"', del));
    });
    var picked = all ? 0 : ap.gsel.groups.length;
    var total = gresolved().length;
    var summary = total ? (total === 1 ? t("ap.g.summaryOne") : t("ap.g.summary", { count: num(total) })) : t("ap.g.none");
    return '<div class="ap" data-ap>' +
      '<div class="ap-chips" role="group" aria-label="' + esc(t("qs.to")) + '">' + chips.join("") + "</div>" +
      '<div class="ap-row"><span class="ap-summary' + (total ? "" : " warn") + '">' + esc(summary) + "</span>" +
        '<span class="ap-tools">' +
          '<button type="button" class="button ghost small" data-ap-action="g-pick">' + icon("group") + esc(picked ? t("ap.picked", { count: num(picked) }) : t("ap.g.pick")) + "</button>" +
          (!all && total ? '<button type="button" class="button ghost small" data-ap-action="g-save">' + icon("star") + esc(t("ap.saveList")) + "</button>" : "") +
        "</span></div></div>";
  }

  function openGroupPicker() {
    var groups = allGroups();
    // Starts from what is chosen now (all groups, lists and picked ones), so Done keeps the same groups unless changed.
    var picked = {};
    gresolved().forEach(function (g) { picked[g.id] = true; });
    var body = ui.showModal(t("ap.g.pick"), "", [
      { label: t("ap.done"), kind: "primary", onClick: function () {
        ap.gsel = { mode: "pick", groups: groups.filter(function (g) { return picked[g.id]; }).map(function (g) { return g.id; }), groupLists: [] };
        gchanged();
      } }
    ]);
    body.innerHTML = '<div class="ap-picker"><div class="ap-picker-bar"><input type="search" class="select" id="ap-search" dir="auto" placeholder="' + esc(t("ap.g.search")) + '">' +
      '<button type="button" class="button ghost small" data-ap-pick="shown">' + esc(t("ap.selectShown")) + "</button>" +
      '<button type="button" class="button ghost small" data-ap-pick="clear">' + esc(t("ap.clearPicked")) + "</button></div>" +
      '<div class="ap-picker-count" id="ap-picked"></div><div class="ap-picker-list" id="ap-list"></div></div>';
    var list = body.querySelector("#ap-list"), search = body.querySelector("#ap-search"), countEl = body.querySelector("#ap-picked");
    var LIMIT = 400;
    function count() { return Object.keys(picked).filter(function (id) { return picked[id]; }).length; }
    function shown() {
      var q = (search.value || "").trim().toLowerCase();
      return groups.filter(function (g) { return !q || String(g.name || "").toLowerCase().indexOf(q) >= 0; });
    }
    function paint() {
      var rows = shown();
      list.innerHTML = rows.slice(0, LIMIT).map(function (g, index) {
        return '<label class="check-row ap-pick-row"><input type="checkbox" data-ap-group="' + index + '"' + (picked[g.id] ? " checked" : "") + '><span><bdi dir="auto">' + esc(g.name || g.id) + "</bdi></span></label>";
      }).join("") + (rows.length > LIMIT ? '<div class="subtle">+' + esc(num(rows.length - LIMIT)) + "</div>" : "");
      countEl.textContent = t("ap.picked", { count: num(count()) });
    }
    search.addEventListener("input", paint);
    body.addEventListener("change", function (event) {
      var index = event.target && event.target.getAttribute("data-ap-group");
      if (index === null || index === undefined) return;
      var g = shown()[Number(index)];
      if (!g) return;
      picked[g.id] = !!event.target.checked;
      countEl.textContent = t("ap.picked", { count: num(count()) });
    });
    body.addEventListener("click", function (event) {
      var b = event.target.closest && event.target.closest("[data-ap-pick]");
      if (!b) return;
      if (b.getAttribute("data-ap-pick") === "clear") picked = {};
      else shown().forEach(function (g) { picked[g.id] = true; });
      paint();
    });
    paint();
    search.focus();
  }

  function gact(action, id) {
    if (!ap.gsel) return;
    if (action === "g-all") {
      ap.gsel = ap.gsel.mode === "all" ? { mode: "pick", groups: [], groupLists: [] } : { mode: "all", groups: [], groupLists: [] };
      gchanged();
    } else if (action === "g-list") {
      if (ap.gsel.mode === "all") ap.gsel = { mode: "pick", groups: [], groupLists: [] };
      var at = ap.gsel.groupLists.indexOf(id);
      if (at >= 0) ap.gsel.groupLists.splice(at, 1); else ap.gsel.groupLists.push(id);
      gchanged();
    } else if (action === "g-pick") {
      openGroupPicker();
    } else if (action === "g-save") {
      ui.promptAction(t("ap.saveList"), t("ap.listName"), "", function (name) {
        var groups = gresolved().map(function (g) { return { id: g.id, name: g.name || "" }; });
        ui.bridge.send("audience.group-list-create", { name: name, groups: groups }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          if (data && data.id) ap.gsel = { mode: "pick", groups: [], groupLists: [data.id] };
          ui.toast(t("ap.saved"), "success");
          gchanged();
        }).catch(function (error) { ui.toast((error && error.message) || t("toast.error"), "error"); });
      });
    } else if (action === "g-delete") {
      var list = findGroupList(id);
      if (!list) return;
      ui.confirmAction(t("ap.deleteTitle"), t("ap.g.deleteBody", { name: list.name }), t("ap.deleteList"), function () {
        ui.bridge.send("audience.group-list-delete", { id: id }).then(function (data) {
          if (data && data.state) ap.data = data.state;
          ap.gsel.groupLists = ap.gsel.groupLists.filter(function (x) { return x !== id; });
          gchanged();
        }).catch(function (error) { ui.toast((error && error.message) || t("toast.error"), "error"); });
      });
    }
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
    select: function (selection) { ap.sel = normalize(selection); load(true); },
    // 1.0.21: group campaigns. payload() is sent with campaign.start as "recipients" (mode, groups, groupLists).
    groups: {
      html: ghtml,
      ready: function () { return !!(ap.data && ap.gsel); },
      count: function () { return gresolved().length; },
      payload: function () { return ap.gsel ? { mode: ap.gsel.mode, groups: ap.gsel.groups.slice(), groupLists: ap.gsel.groupLists.slice() } : null; },
      // Picks exactly these groups (by id), e.g. the groups a finished campaign did not reach.
      useIds: function (ids) {
        var seen = {};
        var groups = (ids || []).map(String).filter(function (id) { if (!id || seen[id]) return false; seen[id] = true; return true; });
        if (!groups.length) return;
        ap.gsel = { mode: "pick", groups: groups, groupLists: [] };
        gchanged();
      }
    }
  };
})();
