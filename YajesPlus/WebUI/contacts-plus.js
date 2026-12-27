(function () {
  "use strict";

  // Contacts and Leads for big lists:
  //   YAJES.importWizard  — import a contacts file: the app guesses the phone, name, city and tags columns, the user fixes
  //                         them with four dropdowns, sees valid / already in contacts / invalid / duplicate / opted-out
  //                         counts, imports, and can save the file as a list (contact-import.* in YajesForm.ContactImport.cs).
  //   YAJES.savedViews    — named filter + sort per page, picked and deleted from chips (views.* in YajesForm.SavedViews.cs).
  //   YAJES.vlist         — table body that draws only the rows on screen (fixed row height), so 50k+ rows stay smooth.
  //   YAJES.contactsGrid  — the Contacts tab on top of the three (contacts-view.rows).
  // The column-mapping step follows the pattern of react-spreadsheet-import (MIT); no code is copied from it. Files are
  // read in C# (ContactFileReader), so no CSV library is bundled.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.ui || YAJES.contactsGrid) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  (function addStyles() {
    if (document.getElementById("cp-styles")) return;
    var link = document.createElement("link");
    link.id = "cp-styles";
    link.rel = "stylesheet";
    link.href = "contacts-plus.css" + (location.search || "");
    document.head.appendChild(link);
  })();

  var I = YAJES.i18n;
  if (I && typeof I.add === "function") {
    I.add("en", {
      "cp.importTitle": "Import contacts",
      "cp.phone": "Phone",
      "cp.name": "Name",
      "cp.city": "City",
      "cp.tags": "Tags",
      "cp.none": "None",
      "cp.wholeRow": "Find numbers in each row",
      "cp.column": "Column {n}",
      "cp.header": "First row is titles",
      "cp.valid": "New",
      "cp.existing": "Already in contacts",
      "cp.invalid": "Invalid",
      "cp.duplicates": "Duplicates",
      "cp.optedOut": "Opted out",
      "cp.stopBadge": "Asked to stop",
      "cp.blockBadge": "Block list",
      "cp.stopTip": "Asked to stop: campaigns skip this number",
      "cp.blockTip": "On the block list (Settings > Sending): campaigns skip this number",
      "cp.optOut": "Stop campaign messages to this number",
      "cp.optIn": "Allow campaign messages again",
      "cp.filterStopped": "Asked to stop",
      "cp.optOutSel": "Stop messages",
      "cp.optInSel": "Allow messages",
      "cp.optOutDone": "{count} will not get campaign messages",
      "cp.optInDone": "{count} can get campaign messages again",
      "cp.optNothing": "Nothing changed",
      "cp.optInConfirmTitle": "Allow messages again?",
      "cp.optInConfirmBody": "Only do this if the customer asked to get your messages again.",
      "cp.optInConfirm": "Allow messages",
      "aud.health.stopped": "{count} asked to stop",
      "cp.overLimit": "Over the limit",
      "cp.saveList": "Save as list",
      "cp.listName": "List name",
      "cp.import": "Import {count}",
      "cp.importOnly": "Save list",
      "cp.checking": "Checking…",
      "cp.reading": "Reading the file…",
      "cp.imported": "{count} contacts imported",
      "cp.importedNone": "No new contacts",
      "cp.listSaved": "list \"{name}\" saved ({count})",
      "cp.truncated": "Only the first 200,000 rows were read.",
      "cp.views": "Views",
      "cp.saveView": "Save view",
      "cp.viewName": "View name",
      "cp.viewSaved": "View saved",
      "cp.deleteView": "Delete view",
      "cp.deleteViewTitle": "Delete this view?",
      "cp.deleteViewBody": "The view \"{name}\" is deleted. No contacts or leads are removed.",
      "cp.allCities": "All cities",
      "cp.allTags": "All tags",
      "cp.allLists": "All lists",
      "cp.anyStatus": "Any status",
      "cp.notMessaged": "Not messaged",
      "cp.messaged": "Messaged",
      "cp.sortName": "Name A–Z",
      "cp.sortNameDesc": "Name Z–A",
      "cp.sortPhone": "Number",
      "cp.sortNew": "Newest first",
      "cp.sortCity": "City",
      "cp.reset": "Reset",
      "cp.shown": "{shown} of {total}",
      "cp.noMatch": "No contacts match this view.",
      "cp.listFromView": "Save as list",
      "cp.loading": "Loading…",
      "cp.retry": "Retry",
      "cp.storeRemoved": "{count} removed contacts are kept",
      "cp.storeRemovedOne": "1 removed contact is kept",
      "cp.storeRestore": "Restore",
      "cp.storeRestoreTip": "Put every removed contact back in the list",
      "cp.storeRestored": "{count} contacts are back in your list.",
      "cp.storeRestoredNone": "There were no removed contacts to restore.",
      "cp.storeSaved": "Saved on this PC",
      "cp.storeSavedTip": "Your contacts list is kept in the contacts file and is there after Yajes Plus restarts."
    });
    I.add("ar", {
      "cp.importTitle": "استيراد جهات الاتصال",
      "cp.phone": "الجوال",
      "cp.name": "الاسم",
      "cp.city": "المدينة",
      "cp.tags": "الوسوم",
      "cp.none": "بدون",
      "cp.wholeRow": "ابحث عن الأرقام في كل صف",
      "cp.column": "العمود {n}",
      "cp.header": "الصف الأول عناوين",
      "cp.valid": "جديدة",
      "cp.existing": "موجودة في جهات الاتصال",
      "cp.invalid": "غير صالحة",
      "cp.duplicates": "مكررة",
      "cp.optedOut": "ألغت الاشتراك",
      "cp.stopBadge": "طلب الإيقاف",
      "cp.blockBadge": "قائمة الحظر",
      "cp.stopTip": "طلب إيقاف الرسائل: الحملات تتجاوز هذا الرقم",
      "cp.blockTip": "في قائمة الحظر (الإعدادات > الإرسال): الحملات تتجاوز هذا الرقم",
      "cp.optOut": "إيقاف رسائل الحملات لهذا الرقم",
      "cp.optIn": "السماح برسائل الحملات مجددًا",
      "cp.filterStopped": "طلبوا الإيقاف",
      "cp.optOutSel": "إيقاف الرسائل",
      "cp.optInSel": "السماح بالرسائل",
      "cp.optOutDone": "{count} لن تصلهم رسائل الحملات",
      "cp.optInDone": "{count} يمكن أن تصلهم رسائل الحملات مجددًا",
      "cp.optNothing": "لم يتغير شيء",
      "cp.optInConfirmTitle": "السماح بالرسائل مجددًا؟",
      "cp.optInConfirmBody": "افعل ذلك فقط إذا طلب العميل أن تصله رسائلك مجددًا.",
      "cp.optInConfirm": "السماح بالرسائل",
      "aud.health.stopped": "{count} طلبوا الإيقاف",
      "cp.overLimit": "فوق الحد",
      "cp.saveList": "حفظ كقائمة",
      "cp.listName": "اسم القائمة",
      "cp.import": "استيراد {count}",
      "cp.importOnly": "حفظ القائمة",
      "cp.checking": "جارٍ التحقق…",
      "cp.reading": "جارٍ قراءة الملف…",
      "cp.imported": "تم استيراد {count} جهة اتصال",
      "cp.importedNone": "لا توجد جهات اتصال جديدة",
      "cp.listSaved": "تم حفظ القائمة \"{name}\" ({count})",
      "cp.truncated": "تمت قراءة أول 200,000 صف فقط.",
      "cp.views": "العروض",
      "cp.saveView": "حفظ العرض",
      "cp.viewName": "اسم العرض",
      "cp.viewSaved": "تم حفظ العرض",
      "cp.deleteView": "حذف العرض",
      "cp.deleteViewTitle": "حذف هذا العرض؟",
      "cp.deleteViewBody": "سيُحذف العرض \"{name}\". لا تُحذف أي جهات اتصال أو نتائج.",
      "cp.allCities": "كل المدن",
      "cp.allTags": "كل الوسوم",
      "cp.allLists": "كل القوائم",
      "cp.anyStatus": "أي حالة",
      "cp.notMessaged": "لم تُراسَل",
      "cp.messaged": "تمت مراسلتها",
      "cp.sortName": "الاسم أ–ي",
      "cp.sortNameDesc": "الاسم ي–أ",
      "cp.sortPhone": "الرقم",
      "cp.sortNew": "الأحدث أولًا",
      "cp.sortCity": "المدينة",
      "cp.reset": "إعادة ضبط",
      "cp.shown": "{shown} من {total}",
      "cp.noMatch": "لا توجد جهات اتصال تطابق هذا العرض.",
      "cp.listFromView": "حفظ كقائمة",
      "cp.loading": "جارٍ التحميل…",
      "cp.retry": "إعادة المحاولة",
      "cp.storeRemoved": "{count} جهة اتصال محذوفة محفوظة",
      "cp.storeRemovedOne": "جهة اتصال محذوفة واحدة محفوظة",
      "cp.storeRestore": "استعادة",
      "cp.storeRestoreTip": "إرجاع كل جهات الاتصال المحذوفة إلى القائمة",
      "cp.storeRestored": "عادت {count} جهة اتصال إلى قائمتك.",
      "cp.storeRestoredNone": "لا توجد جهات اتصال محذوفة لاستعادتها.",
      "cp.storeSaved": "محفوظة على هذا الجهاز",
      "cp.storeSavedTip": "قائمة جهات الاتصال محفوظة في ملف جهات الاتصال وتبقى بعد إعادة تشغيل يجيس بلس."
    });
  }

  function lang() {
    var s = typeof ui.state === "function" ? ui.state() : null;
    return s && s.language === "ar" ? "ar" : "en";
  }

  function collator() {
    return new Intl.Collator(lang() === "ar" ? "ar" : "en", { numeric: true, sensitivity: "base" });
  }

  function digitsKey(value) {
    var digits = String(value || "").replace(/[٠-٩]/g, function (d) { return String(d.charCodeAt(0) - 0x0660); })
      .replace(/[۰-۹]/g, function (d) { return String(d.charCodeAt(0) - 0x06F0); }).replace(/\D/g, "");
    return digits.length > 8 && digits.indexOf("00") === 0 ? digits.slice(2) : digits;
  }

  function showPhone(value) {
    var text = String(value || "").trim();
    var digits = text.replace(/[^0-9]/g, "");
    if (!digits) return text;
    if (digits.indexOf("00") === 0) digits = digits.slice(2);
    if (digits.indexOf("0") === 0 && digits.length >= 9) return "+966" + digits.slice(1);
    return "+" + digits;
  }

  function errorToast(error) {
    ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
  }

  function option(value, label, selected) {
    return '<option value="' + esc(value) + '"' + (selected ? " selected" : "") + ">" + esc(label) + "</option>";
  }

  // ---- Rows on screen only ----

  // A table whose tbody draws only the visible rows (plus a margin), with spacer rows standing in for the rest.
  // Every row must have the same height (CSS: .cp-vt rows are one line).
  function vlist(scroller, opts) {
    var tbody = scroller.querySelector("tbody");
    var lastKey = "";
    var frame = 0;
    var columns = opts.columns || 1;
    function spacer(height) {
      return '<tr class="cp-spacer" aria-hidden="true" style="height:' + height + 'px"><td colspan="' + columns + '"></td></tr>';
    }
    function paint(force) {
      if (!tbody || !tbody.isConnected) return;
      var count = opts.count();
      var height = opts.rowHeight;
      var head = scroller.querySelector("thead");
      var top = Math.max(0, scroller.scrollTop - (head ? head.offsetHeight : 0));
      var visible = Math.ceil((scroller.clientHeight || 640) / height);
      // 1.0.28: the drawn range moves in steps of BLOCK rows, so scrolling redraws the rows once every BLOCK rows
      // instead of on every frame; the margin keeps at least BLOCK rows drawn above and below what is on screen.
      var BLOCK = 12;
      var from = Math.max(0, Math.floor((Math.floor(top / height) - BLOCK) / BLOCK) * BLOCK);
      var to = Math.min(count, from + visible + 3 * BLOCK);
      var key = from + ":" + to + ":" + count;
      if (!force && key === lastKey) return;
      lastKey = key;
      if (!count) {
        tbody.innerHTML = opts.empty ? opts.empty() : "";
        return;
      }
      var html = from > 0 ? spacer(from * height) : "";
      for (var index = from; index < to; index++) html += opts.row(index);
      if (to < count) html += spacer((count - to) * height);
      tbody.innerHTML = html;
      if (opts.onRange) opts.onRange(from, to);
    }
    scroller.addEventListener("scroll", function () {
      if (opts.onScroll) opts.onScroll(scroller.scrollTop);
      if (frame) return;
      frame = requestAnimationFrame(function () { frame = 0; paint(false); });
    }, { passive: true });
    if (typeof ResizeObserver === "function") {
      new ResizeObserver(function () { paint(false); }).observe(scroller);
    }
    return { paint: paint, refresh: function () { paint(true); } };
  }

  // ---- Saved views ----

  var SV = { views: {}, loading: {}, handlers: {} };

  function loadViews(scope, force) {
    if (SV.views[scope] && !force) return Promise.resolve(SV.views[scope]);
    if (SV.loading[scope]) return SV.loading[scope];
    SV.loading[scope] = ui.bridge.send("views.list", { scope: scope }, 30000).then(function (data) {
      SV.loading[scope] = null;
      SV.views[scope] = Array.isArray(data && data.views) ? data.views : [];
      return SV.views[scope];
    }).catch(function (error) {
      SV.loading[scope] = null;
      SV.views[scope] = SV.views[scope] || [];
      throw error;
    });
    return SV.loading[scope];
  }

  function findView(scope, id) {
    return (SV.views[scope] || []).filter(function (view) { return view.id === id; })[0] || null;
  }

  function viewsBar(scope, activeId) {
    var chips = (SV.views[scope] || []).map(function (view) {
      var active = view.id === activeId;
      return '<span class="ap-chip' + (active ? " active" : "") + '">' +
        '<button type="button" class="ap-chip-pick" data-sv-apply="' + esc(view.id) + '" aria-pressed="' + (active ? "true" : "false") + '">' + icon("bookmark") + "<bdi>" + esc(view.name) + "</bdi></button>" +
        '<button type="button" class="ap-chip-x" data-sv-delete="' + esc(view.id) + '" aria-label="' + esc(t("cp.deleteView")) + '" title="' + esc(t("cp.deleteView")) + '">' + icon("x") + "</button></span>";
    }).join("");
    return '<div class="cp-views" data-sv-scope="' + esc(scope) + '">' + chips +
      '<button type="button" class="button ghost small" data-sv-save>' + icon("plus") + esc(t("cp.saveView")) + "</button></div>";
  }

  // handler: { get(): filter, apply(filter, id), activeId(), saved(id), deleted(id) }
  function registerViews(scope, handler) {
    SV.handlers[scope] = handler;
  }

  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest && event.target.closest("[data-sv-apply], [data-sv-delete], [data-sv-save]");
    if (!target) return;
    var host = target.closest("[data-sv-scope]");
    var scope = host && host.getAttribute("data-sv-scope");
    var handler = scope && SV.handlers[scope];
    if (!handler) return;
    event.preventDefault();
    if (target.hasAttribute("data-sv-apply")) {
      var id = target.getAttribute("data-sv-apply");
      var view = findView(scope, id);
      if (!view) return;
      if (handler.activeId() === id) handler.apply(null, "");
      else handler.apply(view.filter || {}, id);
      return;
    }
    if (target.hasAttribute("data-sv-delete")) {
      var doomed = findView(scope, target.getAttribute("data-sv-delete"));
      if (!doomed) return;
      ui.confirmAction(t("cp.deleteViewTitle"), t("cp.deleteViewBody", { name: doomed.name }), t("cp.deleteView"), function () {
        ui.bridge.send("views.delete", { scope: scope, id: doomed.id }).then(function (data) {
          SV.views[scope] = Array.isArray(data && data.views) ? data.views : [];
          handler.deleted(doomed.id);
        }).catch(errorToast);
      });
      return;
    }
    var current = findView(scope, handler.activeId());
    ui.promptAction(t("cp.saveView"), t("cp.viewName"), current ? current.name : "", function (name) {
      ui.bridge.send("views.save", { scope: scope, name: name, filter: handler.get() }).then(function (data) {
        SV.views[scope] = Array.isArray(data && data.views) ? data.views : [];
        ui.toast(t("cp.viewSaved"), "success");
        handler.saved(data && data.id);
      }).catch(errorToast);
    });
  });

  // ---- Import wizard ----

  var W = null;

  function columnLabel(index) {
    var title = W.header ? String(W.raw[0] && W.raw[0][index] || "").trim() : "";
    var first = (W.header ? W.raw[1] : W.raw[0]) || [];
    var sample = String(first[index] || "").trim();
    if (title) return title;
    return t("cp.column", { n: num(index + 1) }) + (sample ? " · " + (sample.length > 20 ? sample.slice(0, 20) + "…" : sample) : "");
  }

  function mapSelect(field) {
    var value = W.mapping[field];
    var html = '<label class="field cp-map-field"><span>' + esc(t("cp." + field)) + "</span><select data-cp-map=\"" + field + '">';
    if (field !== "phone") html += option("-1", t("cp.none"), value < 0);
    for (var index = 0; index < W.width; index++) html += option(String(index), columnLabel(index), value === index);
    if (field === "phone") html += option("-1", t("cp.wholeRow"), value < 0);
    return html + "</select></label>";
  }

  function sampleRows() {
    var rows = W.header ? W.raw.slice(1) : W.raw;
    return rows.slice(0, 4);
  }

  function previewTable() {
    var fields = ["phone", "name", "city", "tags"].filter(function (field) { return W.mapping[field] >= 0 || field === "phone"; });
    var head = fields.map(function (field) { return "<th>" + esc(t("cp." + field)) + "</th>"; }).join("");
    var body = sampleRows().map(function (row) {
      return "<tr>" + fields.map(function (field) {
        var column = W.mapping[field];
        var value = column >= 0 ? String(row[column] || "") : row.filter(Boolean).join(" ");
        return "<td><bdi" + (field === "phone" ? ' dir="ltr"' : "") + ">" + esc(value) + "</bdi></td>";
      }).join("") + "</tr>";
    }).join("");
    return '<table class="cp-sample"><thead><tr>' + head + "</tr></thead><tbody>" + body + "</tbody></table>";
  }

  function countsHtml() {
    var c = W.counts || {};
    var items = [
      ["valid", c.valid, "ok"],
      ["existing", c.existing, ""],
      ["invalid", c.invalid, "bad"],
      ["duplicates", c.duplicates, ""],
      ["optedOut", c.optedOut, "bad"]
    ];
    if (c.overLimit) items.push(["overLimit", c.overLimit, "bad"]);
    return items.map(function (item) {
      return '<span class="cp-count ' + item[2] + (Number(item[1]) ? "" : " zero") + '"><strong>' + esc(num(Number(item[1]) || 0)) + "</strong>" + esc(t("cp." + item[0])) + "</span>";
    }).join("") + (W.busy ? '<span class="cp-count wait"><span class="spinner"></span>' + esc(t("cp.checking")) + "</span>" : "");
  }

  function wizardBody() {
    return '<div class="cp-wiz">' +
      '<div class="cp-map">' + mapSelect("phone") + mapSelect("name") + mapSelect("city") + mapSelect("tags") + "</div>" +
      '<label class="cp-check"><input type="checkbox" data-cp-header' + (W.header ? " checked" : "") + "> " + esc(t("cp.header")) + "</label>" +
      '<div class="cp-sample-wrap" id="cp-sample">' + previewTable() + "</div>" +
      '<div class="cp-counts" id="cp-counts" aria-live="polite">' + countsHtml() + "</div>" +
      (W.truncated ? '<div class="cp-note">' + esc(t("cp.truncated")) + "</div>" : "") +
      '<div class="cp-save"><label class="cp-check"><input type="checkbox" id="cp-save-list"' + (W.saveList ? " checked" : "") + "> " + esc(t("cp.saveList")) + "</label>" +
      '<input type="text" id="cp-list-name" maxlength="60" value="' + esc(W.listName) + '" placeholder="' + esc(t("cp.listName")) + '"' + (W.saveList ? "" : " disabled") + "></div>" +
      "</div>";
  }

  function primaryButton() {
    var layer = document.querySelector(".modal-layer.open, .modal-layer");
    var buttons = layer ? layer.querySelectorAll(".modal-actions .button.primary") : [];
    return buttons.length ? buttons[buttons.length - 1] : null;
  }

  function updatePrimary() {
    var button = primaryButton();
    if (!button || !W) return;
    var c = W.counts || {};
    var valid = Number(c.valid) || 0;
    var canList = W.saveList && (Number(c.list) || 0) > 0;
    button.textContent = valid > 0 ? t("cp.import", { count: num(valid) }) : (canList ? t("cp.importOnly") : t("cp.import", { count: num(0) }));
    button.disabled = W.busy || W.committing || (!valid && !canList);
  }

  function refreshWizard(full) {
    var body = document.getElementById("modal-body");
    if (!body || !W) return;
    if (full) {
      body.innerHTML = wizardBody();
    } else {
      var sample = document.getElementById("cp-sample");
      if (sample) sample.innerHTML = previewTable();
      var counts = document.getElementById("cp-counts");
      if (counts) counts.innerHTML = countsHtml();
    }
    updatePrimary();
  }

  function mappingPayload() {
    return { header: W.header, phone: W.mapping.phone, name: W.mapping.name, city: W.mapping.city, tags: W.mapping.tags };
  }

  function requestPreview() {
    if (!W) return;
    clearTimeout(W.timer);
    W.busy = true;
    refreshWizard(false);
    var ticket = ++W.ticket;
    W.timer = setTimeout(function () {
      ui.bridge.send("contact-import.preview", { mapping: mappingPayload() }, 300000).then(function (data) {
        if (!W || ticket !== W.ticket) return;
        W.busy = false;
        W.counts = data && data.counts;
        refreshWizard(false);
      }).catch(function (error) {
        if (!W || ticket !== W.ticket) return;
        W.busy = false;
        refreshWizard(false);
        errorToast(error);
      });
    }, 200);
  }

  function bindWizard() {
    var body = document.getElementById("modal-body");
    if (!body) return;
    body.addEventListener("change", function (event) {
      var target = event.target;
      if (!W || !target) return;
      if (target.hasAttribute("data-cp-map")) {
        var field = target.getAttribute("data-cp-map");
        var value = Number(target.value);
        // One column, one meaning: the phone column cannot be reused; any other column moves to the field just set.
        if (field !== "phone" && value >= 0 && value === W.mapping.phone) value = -1;
        ["name", "city", "tags"].forEach(function (other) {
          if (other !== field && value >= 0 && W.mapping[other] === value) W.mapping[other] = -1;
        });
        W.mapping[field] = value;
        refreshWizard(true);
        requestPreview();
      } else if (target.hasAttribute("data-cp-header")) {
        W.header = !!target.checked;
        refreshWizard(true);
        requestPreview();
      } else if (target.id === "cp-save-list") {
        W.saveList = !!target.checked;
        var input = document.getElementById("cp-list-name");
        if (input) {
          input.disabled = !W.saveList;
          if (W.saveList) { input.focus(); input.select(); }
        }
        updatePrimary();
      }
    });
    body.addEventListener("input", function (event) {
      if (W && event.target && event.target.id === "cp-list-name") W.listName = event.target.value;
    });
  }

  function commitWizard() {
    if (!W || W.busy || W.committing) return false;
    var listName = W.saveList ? String(W.listName || "").trim() : "";
    if (W.saveList && !listName) {
      var input = document.getElementById("cp-list-name");
      if (input) input.focus();
      return false;
    }
    W.committing = true;
    var button = primaryButton();
    if (button) { button.disabled = true; button.innerHTML = '<span class="spinner"></span>' + esc(t("cp.checking")); }
    var wizard = W;
    ui.bridge.send("contact-import.commit", { mapping: mappingPayload(), listName: listName }, 600000).then(function (data) {
      wizard.done = true;
      W = null;
      ui.closeModal();
      var added = Number(data && data.added) || 0;
      var parts = [added ? t("cp.imported", { count: num(added) }) : t("cp.importedNone")];
      if (data && data.listId) parts.push(t("cp.listSaved", { name: listName, count: num(data.listCount || 0) }));
      // UI 2.0: the next step sits in the same toast: "Send" opens Send with these contacts (the new list) picked.
      var listId = data && data.listId;
      ui.toast(parts.join(" · "), added || listId ? "success" : "info", added || listId ? { label: t("ui2.next.send"), run: function () {
        if (listId && YAJES.audiencePicker && typeof YAJES.audiencePicker.select === "function") YAJES.audiencePicker.select({ mode: "pick", lists: [listId] });
        location.hash = "send";
      } } : null);
      if (added && typeof ui.logActivity === "function") ui.logActivity("importContacts", { value: String(added) });
      if (YAJES.audiencePicker && typeof YAJES.audiencePicker.reload === "function") YAJES.audiencePicker.reload();
      CG.sig = "";
    }).catch(function (error) {
      wizard.committing = false;
      refreshWizard(false);
      errorToast(error);
    });
    return false;
  }

  function openWizard() {
    if (W && W.opening) return;
    W = { opening: true };
    var waitToast = setTimeout(function () { if (W && W.opening) ui.toast(t("cp.reading"), "info"); }, 900);
    ui.bridge.send("contact-import.open", {}, 600000).then(function (data) {
      clearTimeout(waitToast);
      if (!data || data.cancelled) { W = null; return; }
      var headers = Array.isArray(data.headers) ? data.headers : [];
      var sample = Array.isArray(data.sample) ? data.sample : [];
      var mapping = data.mapping || {};
      W = {
        width: headers.length,
        header: !!mapping.header,
        raw: mapping.header ? [headers].concat(sample) : sample,
        mapping: { phone: num0(mapping.phone), name: num0(mapping.name), city: num0(mapping.city), tags: num0(mapping.tags) },
        counts: data.counts || {},
        truncated: !!data.truncated,
        saveList: false,
        listName: String(data.fileName || "").replace(/\.[^.]+$/, "").slice(0, 60),
        busy: false,
        committing: false,
        ticket: 0,
        timer: null,
        done: false
      };
      var wizard = W;
      ui.showModal(t("cp.importTitle"), String(data.fileName || ""), [
        { label: t("modal.cancel") },
        { label: t("cp.import", { count: num(0) }), kind: "primary", onClick: commitWizard }
      ], {
        wide: true,
        onClose: function () {
          if (!wizard.done) ui.bridge.send("contact-import.close", {}).catch(function () { });
          if (W === wizard) W = null;
        }
      });
      refreshWizard(true);
      bindWizard();
    }).catch(function (error) {
      clearTimeout(waitToast);
      W = null;
      errorToast(error);
    });
  }

  function num0(value) {
    var n = Number(value);
    return isFinite(n) ? n : -1;
  }

  // ---- Contacts grid ----

  var ROW = 36; // 1.0.21: compact rows (contacts-plus.css .cp-vt rows match)
  var CG = {
    rows: null, hasCity: false, hasTags: false, lists: [], loading: false, failed: false, sig: "",
    filter: { q: "", city: "", tag: "", list: "", messaged: "", sort: "name" },
    viewId: "", view: null, shown: [], scrollTop: 0, list: null,
    // UX 2.0: picked rows (rowIndex -> phone) for the bulk bar: save as list, send to selected.
    sel: {}, selCount: 0
  };

  function stateSig() {
    var s = ui.state();
    var head = (s.contacts || []).map(function (c) { return (c.phone || "") + "~" + (c.name || ""); }).join("|");
    var hash = 0;
    for (var i = 0; i < head.length; i++) hash = (hash * 31 + head.charCodeAt(i)) | 0;
    return (s.counts && s.counts.contacts) + ":" + hash;
  }

  function tagsOf(row) {
    return String(row[4] || "").split(/[,;|،]+/).map(function (tag) { return tag.trim(); }).filter(Boolean);
  }

  function topValues(values) {
    var counts = {};
    values.forEach(function (value) {
      var k = value.toLocaleLowerCase();
      if (!counts[k]) counts[k] = { name: value, count: 0 };
      counts[k].count++;
    });
    return Object.keys(counts).map(function (k) { return counts[k]; }).sort(function (a, b) { return b.count - a.count; }).slice(0, 300);
  }

  function filtered() {
    var rows = CG.rows || [];
    var f = CG.filter;
    var q = String(f.q || "").trim().toLowerCase();
    var qDigits = digitsKey(q);
    var city = String(f.city || "").toLowerCase();
    var tag = String(f.tag || "").toLowerCase();
    var listKeys = null;
    if (f.list) {
      var list = CG.lists.filter(function (item) { return item.id === f.list; })[0];
      listKeys = {};
      (list ? list.keys : []).forEach(function (key) { listKeys[key] = true; });
    }
    var out = [];
    for (var i = 0; i < rows.length; i++) {
      var row = rows[i];
      if (q) {
        // 1.0.28: own search key (row[6] is the source since 1.0.27, so name search found nobody).
        if (row._q === undefined) row._q = (row[2] + " " + row[1] + " " + row[3] + " " + row[4] + " " + (row[7] || "")).toLowerCase();
        if (row._q.indexOf(q) < 0 && !(qDigits.length >= 3 && digitsKey(row[1]).indexOf(qDigits) >= 0)) continue;
      }
      if (city && String(row[3] || "").toLowerCase() !== city) continue;
      if (tag && !tagsOf(row).some(function (item) { return item.toLowerCase() === tag; })) continue;
      if (listKeys && !listKeys[digitsKey(row[1])]) continue;
      if (f.messaged === "no" && (row[5] || row[8])) continue;
      if (f.messaged === "yes" && !row[5]) continue;
      if (f.messaged === "stopped" && !row[8]) continue;
      out.push(row);
    }
    var cmp = collator().compare;
    var sort = f.sort || "name";
    out.sort(function (a, b) {
      switch (sort) {
        case "-name": return cmp(b[2] || "\uffff", a[2] || "\uffff");
        case "phone": return cmp(String(a[1]), String(b[1]));
        case "new": return b[0] - a[0];
        case "city": return cmp(a[3] || "\uffff", b[3] || "\uffff") || cmp(a[2] || "", b[2] || "");
        default: return cmp(a[2] || "\uffff", b[2] || "\uffff");
      }
    });
    return out;
  }

  function rowHtml(index) {
    var row = CG.shown[index];
    if (!row) return "";
    var name = row[2] || t("contacts.unnamed");
    var tags = tagsOf(row);
    var picked = !!CG.sel[row[0]];
    return '<tr data-cg-row="' + index + '"' + (picked ? ' class="aud-picked"' : "") + ">" +
      '<td class="aud-check-cell"><input type="checkbox" class="aud-check" data-cg-sel="' + index + '"' + (picked ? " checked" : "") + ' aria-label="' + esc(t("aud.sel.row")) + '"></td>' +
      '<td><div class="cell-main"><span class="row-avatar">' + esc((name[0] || "#").toUpperCase()) + '</span><span class="cell-name"><bdi>' + esc(name) + "</bdi></span></div></td>" +
      '<td><span class="mono num" dir="ltr">' + esc(showPhone(row[1]) || "—") + "</span></td>" +
      (CG.hasCity ? "<td><bdi>" + esc(row[3] || "") + "</bdi></td>" : "") +
      (CG.hasTags ? '<td><span class="cp-tags">' + tags.slice(0, 3).map(function (tag) { return '<span class="cp-tag"><bdi>' + esc(tag) + "</bdi></span>"; }).join("") + (tags.length > 3 ? '<span class="cp-tag">+' + esc(num(tags.length - 3)) + "</span>" : "") + "</span></td>" : "") +
      "<td>" + statusBadge(row) + "</td>" +
      '<td><div class="row-actions">' +
      '<button class="icon-button" data-action="google-follow" data-name="' + esc(row[2] || "") + '" data-phone="' + esc(row[1] || "") + '" title="' + esc(t("google.followTip")) + '" aria-label="' + esc(t("google.followTip")) + '">' + icon("clock") + "</button>" +
      (row[8] === 2 ? "" : '<button class="icon-button" data-cg-optout="' + index + '" title="' + esc(t(row[8] ? "cp.optIn" : "cp.optOut")) + '" aria-label="' + esc(t(row[8] ? "cp.optIn" : "cp.optOut")) + '">' + icon(row[8] ? "check" : "shield") + "</button>") +
      '<button class="icon-button" data-action="contact-edit" data-row="' + Number(row[0]) + '" title="' + esc(t("contacts.edit")) + '" aria-label="' + esc(t("contacts.edit")) + '">' + icon("compose") + "</button>" +
      '<button class="icon-button" data-action="contact-delete" data-row="' + Number(row[0]) + '" title="' + esc(t("contacts.delete")) + '" aria-label="' + esc(t("contacts.delete")) + '">' + icon("trash") + "</button>" +
      "</div></td></tr>";
  }

  // 1.0.28: asked to stop (opt-out list) or block list first, then messaged / ready.
  function statusBadge(row) {
    if (row[8] === 1) return '<span class="badge danger" title="' + esc(t("cp.stopTip")) + '">' + icon("shield") + esc(t("cp.stopBadge")) + "</span>";
    if (row[8] === 2) return '<span class="badge danger" title="' + esc(t("cp.blockTip")) + '">' + icon("shield") + esc(t("cp.blockBadge")) + "</span>";
    return row[5] ? '<span class="badge proxy">' + esc(t("cp.messaged")) + "</span>" : '<span class="badge default">' + icon("check") + esc(t("contacts.ready")) + "</span>";
  }

  function columnCount() {
    return 5 + (CG.hasCity ? 1 : 0) + (CG.hasTags ? 1 : 0);
  }

  function filtersHtml() {
    var f = CG.filter;
    var rows = CG.rows || [];
    var html = "";
    if (CG.hasCity) {
      html += '<select class="cp-select" data-cg-filter="city" aria-label="' + esc(t("cp.city")) + '">' + option("", t("cp.allCities"), !f.city) +
        topValues(rows.map(function (row) { return String(row[3] || "").trim(); }).filter(Boolean)).map(function (item) { return option(item.name, item.name + " (" + num(item.count) + ")", f.city.toLowerCase() === item.name.toLowerCase()); }).join("") + "</select>";
    }
    if (CG.hasTags) {
      var all = [];
      rows.forEach(function (row) { all.push.apply(all, tagsOf(row)); });
      html += '<select class="cp-select" data-cg-filter="tag" aria-label="' + esc(t("cp.tags")) + '">' + option("", t("cp.allTags"), !f.tag) +
        topValues(all).map(function (item) { return option(item.name, item.name + " (" + num(item.count) + ")", f.tag.toLowerCase() === item.name.toLowerCase()); }).join("") + "</select>";
    }
    if (CG.lists.length) {
      html += '<select class="cp-select" data-cg-filter="list" aria-label="' + esc(t("cp.allLists")) + '">' + option("", t("cp.allLists"), !f.list) +
        CG.lists.map(function (list) { return option(list.id, list.name + " (" + num(list.keys.length) + ")", f.list === list.id); }).join("") + "</select>";
    }
    html += '<select class="cp-select" data-cg-filter="messaged" aria-label="' + esc(t("cp.anyStatus")) + '">' + option("", t("cp.anyStatus"), !f.messaged) + option("no", t("cp.notMessaged"), f.messaged === "no") + option("yes", t("cp.messaged"), f.messaged === "yes") + option("stopped", t("cp.filterStopped"), f.messaged === "stopped") + "</select>";
    html += '<select class="cp-select" data-cg-filter="sort" aria-label="' + esc(t("cp.sortName")) + '">' + option("name", t("cp.sortName"), f.sort === "name") + option("-name", t("cp.sortNameDesc"), f.sort === "-name") +
      option("phone", t("cp.sortPhone"), f.sort === "phone") + option("new", t("cp.sortNew"), f.sort === "new") + (CG.hasCity ? option("city", t("cp.sortCity"), f.sort === "city") : "") + "</select>";
    return html;
  }

  function isFiltered() {
    var f = CG.filter;
    return !!(f.q || f.city || f.tag || f.list || f.messaged);
  }

  function footerText() {
    var total = (CG.rows || []).length;
    return t("cp.shown", { shown: num(CG.shown.length), total: num(total) });
  }

  // UX 2.0: how much of the list shown is still to message (row[5] = already messaged).
  function healthHtml() {
    if (!CG.rows || !CG.shown.length) return "";
    var messaged = 0, stopped = 0;
    for (var i = 0; i < CG.shown.length; i++) { if (CG.shown[i][8]) stopped++; else if (CG.shown[i][5]) messaged++; }
    var ready = CG.shown.length - messaged - stopped;
    return '<span class="aud-health ok">' + icon("check") + esc(t("aud.health.ready", { count: num(ready) })) + "</span>" +
      (messaged ? '<span class="aud-health">' + icon("message") + esc(t("aud.health.messaged", { count: num(messaged) })) + "</span>" : "") +
      (stopped ? '<span class="aud-health">' + icon("shield") + esc(t("aud.health.stopped", { count: num(stopped) })) + "</span>" : "");
  }

  function allShownPicked() {
    if (!CG.shown.length || CG.selCount < CG.shown.length) return false;
    for (var i = 0; i < CG.shown.length; i++) if (!CG.sel[CG.shown[i][0]]) return false;
    return true;
  }

  function bulkHtml() {
    var n = CG.selCount;
    return '<div class="aud-bulk" id="cg-bulk"' + (n ? "" : " hidden") + ' role="region" aria-live="polite">' +
      '<span class="aud-bulk-count">' + icon("check") + '<strong id="cg-bulk-count">' + esc(n === 1 ? t("aud.sel.one") : t("aud.sel.count", { count: num(n) })) + "</strong></span>" +
      '<span class="aud-bulk-actions">' +
      '<button type="button" class="button secondary small" data-keep-label data-cg-bulk="list">' + icon("layers") + esc(t("aud.sel.saveList")) + "</button>" +
      '<button type="button" class="button ghost small" data-keep-label data-cg-bulk="optout" title="' + esc(t("cp.optOut")) + '">' + icon("shield") + esc(t("cp.optOutSel")) + "</button>" +
      '<button type="button" class="button ghost small" data-keep-label data-cg-bulk="optin" title="' + esc(t("cp.optIn")) + '">' + icon("check") + esc(t("cp.optInSel")) + "</button>" +
      '<button type="button" class="button primary small" data-keep-primary data-cg-bulk="send">' + icon("campaigns") + esc(t("aud.sel.send")) + "</button>" +
      '<button type="button" class="icon-button" data-cg-bulk="clear" title="' + esc(t("aud.sel.clear")) + '" aria-label="' + esc(t("aud.sel.clear")) + '">' + icon("x") + "</button>" +
      "</span></div>";
  }

  function updateBulk() {
    var bar = document.getElementById("cg-bulk");
    if (bar) {
      bar.hidden = !CG.selCount;
      var count = document.getElementById("cg-bulk-count");
      if (count) count.textContent = CG.selCount === 1 ? t("aud.sel.one") : t("aud.sel.count", { count: num(CG.selCount) });
    }
    var all = document.querySelector("[data-cg-sel-all]");
    if (all) {
      var every = allShownPicked();
      all.checked = every;
      all.indeterminate = !every && CG.selCount > 0;
    }
  }

  function pickedPhones() {
    return Object.keys(CG.sel).map(function (key) { return CG.sel[key]; });
  }

  function clearPicked() {
    CG.sel = {};
    CG.selCount = 0;
    updateBulk();
    if (CG.list) CG.list.refresh();
  }

  function gridHtml() {
    var head = '<th class="aud-check-cell"><input type="checkbox" class="aud-check" data-cg-sel-all aria-label="' + esc(t("aud.sel.all")) + '"></th>' +
      '<th style="width:30%">' + esc(t("contacts.table.name")) + '</th><th style="width:' + (CG.hasCity || CG.hasTags ? "20" : "30") + '%">' + esc(t("contacts.table.number")) + "</th>" +
      (CG.hasCity ? "<th>" + esc(t("cp.city")) + "</th>" : "") + (CG.hasTags ? "<th>" + esc(t("cp.tags")) + "</th>" : "") +
      '<th style="width:130px">' + esc(t("contacts.table.status")) + '</th><th style="width:152px">' + esc(t("contacts.table.action")) + "</th>";
    var body;
    if (CG.failed) body = '<tr><td colspan="' + columnCount() + '"><div class="empty-inline">' + esc(t("toast.error")) + ' <button type="button" class="text-link" data-cg-retry>' + esc(t("cp.retry")) + "</button></div></td></tr>";
    else if (!CG.rows) body = '<tr><td colspan="' + columnCount() + '"><div class="empty-inline"><span class="spinner"></span> ' + esc(t("cp.loading")) + "</div></td></tr>";
    else body = "";
    return '<div class="cp-bar" id="cg-bar">' + viewsBar("contacts", CG.viewId) + '<span class="cp-filters" id="cg-filters">' + filtersHtml() + "</span>" +
      '<span class="cp-bar-end">' + (YAJES.smartLists ? '<button type="button" class="button ghost small" data-cg-smart title="' + esc(t("sl.newTip")) + '">' + icon("spark") + esc(t("sl.new")) + "</button>" : "") +
      '<button type="button" class="icon-button" data-cg-reset title="' + esc(t("cp.reset")) + '" aria-label="' + esc(t("cp.reset")) + '"' + (isFiltered() || CG.viewId ? "" : " hidden") + ">" + icon("refresh") + "</button>" +
      '<button type="button" class="icon-button" data-cg-list title="' + esc(t("cp.listFromView")) + '" aria-label="' + esc(t("cp.listFromView")) + '"' + (isFiltered() && CG.shown.length ? "" : " hidden") + ">" + icon("layers") + "</button></span></div>" +
      bulkHtml() +
      '<div class="table-wrap cp-wrap"><div class="cp-scroll" id="cg-scroll"><table class="cp-vt"><thead><tr>' + head + '</tr></thead><tbody id="cg-body">' + body + "</tbody></table></div>" +
      '<div class="table-footer"><span id="cg-footer">' + (CG.rows ? esc(footerText()) : "") + '</span><span class="cp-store" id="cg-store">' + storeHtml() + '</span><span class="aud-health-row" id="cg-health">' + healthHtml() + "</span></div></div>";
  }

  // 1.0.26: the contacts list is kept in the contacts store; removed contacts stay there and can be restored.
  function storeHtml() {
    var s = CG.store;
    if (!s) return "";
    if (s.error) return '<span class="cp-store-warn" role="alert">' + icon("alert") + "<span>" + esc(s.error) + "</span></span>";
    var html = s.saving ? '<span class="cp-store-ok" title="' + esc(t("cp.storeSavedTip")) + '">' + icon("check") + esc(t("cp.storeSaved")) + "</span>" : "";
    if (s.removed > 0) {
      html += '<span class="cp-store-removed">' + esc(s.removed === 1 ? t("cp.storeRemovedOne") : t("cp.storeRemoved", { count: num(s.removed) })) +
        ' <button type="button" class="text-link" data-cg-restore title="' + esc(t("cp.storeRestoreTip")) + '">' + esc(t("cp.storeRestore")) + "</button></span>";
    }
    return html;
  }

  function loadStore() {
    ui.bridge.send("contacts-store.state", {}, 30000).then(function (data) {
      CG.store = data || null;
      var holder = document.getElementById("cg-store");
      if (holder) holder.innerHTML = storeHtml();
    }).catch(function () { /* the list still works; the status line stays empty */ });
  }

  function onContactsPage() {
    return !!document.getElementById("cg-scroll");
  }

  function recompute(resetScroll) {
    CG.shown = CG.rows ? filtered() : [];
    if (!onContactsPage()) return;
    var scroller = document.getElementById("cg-scroll");
    if (resetScroll && scroller) { scroller.scrollTop = 0; CG.scrollTop = 0; }
    var footer = document.getElementById("cg-footer");
    if (footer) footer.textContent = CG.rows ? footerText() : "";
    var health = document.getElementById("cg-health");
    if (health) health.innerHTML = healthHtml();
    updateBulk();
    var reset = document.querySelector("[data-cg-reset]");
    if (reset) reset.hidden = !(isFiltered() || CG.viewId);
    var listButton = document.querySelector("[data-cg-list]");
    if (listButton) listButton.hidden = !(isFiltered() && CG.shown.length);
    if (CG.list) CG.list.refresh();
  }

  function repaintBar() {
    var bar = document.getElementById("cg-bar");
    if (!bar) return;
    var holder = document.createElement("div");
    holder.innerHTML = gridHtml();
    bar.replaceWith(holder.firstChild);
  }

  function fetchRows() {
    if (CG.loading) return;
    CG.loading = true;
    loadStore();
    var sig = stateSig();
    Promise.all([
      ui.bridge.send("contacts-view.rows", {}, 120000),
      loadViews("contacts").catch(function () { return []; })
    ]).then(function (results) {
      var data = results[0] || {};
      CG.loading = false;
      CG.failed = false;
      CG.sig = sig;
      CG.rows = Array.isArray(data.rows) ? data.rows : [];
      CG.sel = {};
      CG.selCount = 0;
      CG.hasCity = !!data.hasCity;
      CG.hasTags = !!data.hasTags;
      CG.lists = Array.isArray(data.lists) ? data.lists : [];
      CG.shown = filtered();
      if (onContactsPage()) {
        var scroll = CG.scrollTop;
        var wrap = document.getElementById("cg-scroll");
        var host = wrap && wrap.closest(".cp-host");
        if (host) { host.innerHTML = gridHtml(); bindGrid(); }
        var scroller = document.getElementById("cg-scroll");
        if (scroller) scroller.scrollTop = scroll;
        if (CG.list) CG.list.refresh();
      }
    }).catch(function () {
      CG.loading = false;
      CG.failed = true;
      if (onContactsPage()) {
        var body = document.getElementById("cg-body");
        if (body) body.innerHTML = '<tr><td colspan="' + columnCount() + '"><div class="empty-inline">' + esc(t("toast.error")) + ' <button type="button" class="text-link" data-cg-retry>' + esc(t("cp.retry")) + "</button></div></td></tr>";
      }
    });
  }

  function bindGrid() {
    var scroller = document.getElementById("cg-scroll");
    if (!scroller) return;
    CG.list = vlist(scroller, {
      rowHeight: ROW,
      columns: columnCount(),
      count: function () { return CG.rows ? CG.shown.length : 0; },
      row: rowHtml,
      empty: function () { return CG.rows ? '<tr><td colspan="' + columnCount() + '"><div class="empty-inline">' + esc(t("cp.noMatch")) + "</div></td></tr>" : ""; },
      onScroll: function (top) { CG.scrollTop = top; }
    });
    if (CG.rows) {
      scroller.scrollTop = CG.scrollTop;
      CG.list.refresh();
    }
  }

  registerViews("contacts", {
    get: function () { return Object.assign({}, CG.filter); },
    activeId: function () { return CG.viewId; },
    apply: function (filter, id) {
      CG.viewId = id || "";
      CG.filter = Object.assign({ q: "", city: "", tag: "", list: "", messaged: "", sort: "name" }, filter || {});
      var search = document.getElementById("contacts-search");
      if (search) search.value = CG.filter.q || "";
      CG.shown = CG.rows ? filtered() : [];
      repaintBar();
      recompute(true);
    },
    saved: function (id) { CG.viewId = id || CG.viewId; repaintBar(); },
    deleted: function (id) { if (CG.viewId === id) CG.viewId = ""; repaintBar(); }
  });

  document.addEventListener("change", function (event) {
    var target = event.target;
    if (!target || !target.hasAttribute || !target.hasAttribute("data-cg-filter")) return;
    CG.filter[target.getAttribute("data-cg-filter")] = target.value;
    recompute(true);
  });

  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest && event.target.closest("[data-cg-reset], [data-cg-list], [data-cg-retry], [data-cg-smart], [data-cg-restore]");
    if (!target) return;
    event.preventDefault();
    if (target.hasAttribute("data-cg-retry")) { CG.failed = false; fetchRows(); return; }
    if (target.hasAttribute("data-cg-smart")) {
      var f = CG.filter;
      YAJES.smartLists.open({ rule: { city: f.city || "", tag: f.tag || "", text: f.q || "" }, name: (findView("contacts", CG.viewId) || {}).name || "", onSaved: function () { CG.sig = ""; fetchRows(); } });
      return;
    }
    if (target.hasAttribute("data-cg-restore")) {
      target.disabled = true;
      ui.bridge.send("contacts-store.restore", {}, 120000).then(function (data) {
        var n = (data && data.restored) || 0;
        ui.toast(n ? t("cp.storeRestored", { count: num(n) }) : t("cp.storeRestoredNone"), n ? "success" : "info");
        CG.sig = "";
        fetchRows();
      }).catch(function (error) { target.disabled = false; errorToast(error); });
      return;
    }
    if (target.hasAttribute("data-cg-reset")) { SV.handlers.contacts.apply(null, ""); return; }
    var phones = CG.shown.map(function (row) { return row[1]; });
    ui.promptAction(t("cp.listFromView"), t("cp.listName"), (findView("contacts", CG.viewId) || {}).name || "", function (name) {
      ui.bridge.send("audience.list-create", { name: name, phones: phones }, 120000).then(function (data) {
        ui.toast(t("cp.listSaved", { name: name, count: num((data && data.count) || phones.length) }), "success");
        if (YAJES.audiencePicker && typeof YAJES.audiencePicker.reload === "function") YAJES.audiencePicker.reload();
        CG.sig = "";
        fetchRows();
      }).catch(errorToast);
    });
  });

  // UX 2.0 selection: one box per row, one in the header for every row shown, and the bulk bar.
  document.addEventListener("change", function (event) {
    var target = event.target;
    if (!target || !target.hasAttribute) return;
    if (target.hasAttribute("data-cg-sel")) {
      var row = CG.shown[Number(target.getAttribute("data-cg-sel"))];
      if (!row) return;
      if (target.checked && !CG.sel[row[0]]) { CG.sel[row[0]] = row[1]; CG.selCount++; }
      else if (!target.checked && CG.sel[row[0]]) { delete CG.sel[row[0]]; CG.selCount--; }
      var tr = target.closest("tr");
      if (tr) tr.classList.toggle("aud-picked", target.checked);
      updateBulk();
      return;
    }
    if (target.hasAttribute("data-cg-sel-all")) {
      var on = !allShownPicked();
      for (var i = 0; i < CG.shown.length; i++) {
        var item = CG.shown[i];
        if (on && !CG.sel[item[0]]) { CG.sel[item[0]] = item[1]; CG.selCount++; }
        else if (!on && CG.sel[item[0]]) { delete CG.sel[item[0]]; CG.selCount--; }
      }
      updateBulk();
      if (CG.list) CG.list.refresh();
    }
  });

  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest && event.target.closest("[data-cg-bulk]");
    if (!target) return;
    event.preventDefault();
    var what = target.getAttribute("data-cg-bulk");
    if (what === "clear") { clearPicked(); return; }
    var phones = pickedPhones();
    if (!phones.length) return;
    if (what === "optout" || what === "optin") { setOptOut(phones, what === "optout", true); return; }
    if (what === "list") {
      ui.promptAction(t("aud.sel.saveList"), t("cp.listName"), "", function (name) {
        ui.bridge.send("audience.list-create", { name: name, phones: phones }, 120000).then(function (data) {
          ui.toast(t("cp.listSaved", { name: name, count: num((data && data.count) || phones.length) }), "success");
          if (YAJES.audiencePicker && typeof YAJES.audiencePicker.reload === "function") YAJES.audiencePicker.reload();
          CG.sig = "";
          fetchRows();
        }).catch(errorToast);
      });
      return;
    }
    // Send to selected: the campaign's audience picker gets exactly these contacts, then the launch panel opens.
    if (YAJES.audiencePicker && typeof YAJES.audiencePicker.usePhones === "function") YAJES.audiencePicker.usePhones(phones);
    ui.toast(t("aud.sel.sendReady", { count: num(phones.length) }), "success");
    if (typeof ui.openLaunch === "function") ui.openLaunch("contacts");
    else ui.navigate("campaigns");
  });

  // 1.0.28: opt out / back in from the list (one row's shield button, or the selection bar). Opting back in asks first.
  function setOptOut(phones, optOut, fromSelection) {
    function run() {
      ui.bridge.send("optout.set", { phones: phones, optOut: optOut, source: "contacts" }, 120000).then(function (data) {
        var n = (data && data.changed) || 0;
        ui.toast(n ? t(optOut ? "cp.optOutDone" : "cp.optInDone", { count: num(n) }) : t("cp.optNothing"), n ? "success" : "info");
        if (fromSelection) clearPicked();
        CG.sig = "";
        fetchRows();
      }).catch(errorToast);
    }
    if (optOut) run();
    else ui.confirmAction(t("cp.optInConfirmTitle"), t("cp.optInConfirmBody"), t("cp.optInConfirm"), run);
  }

  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest && event.target.closest("[data-cg-optout]");
    if (!target) return;
    event.preventDefault();
    var row = CG.shown[Number(target.getAttribute("data-cg-optout"))];
    if (!row) return;
    setOptOut([row[1]], !row[8], false);
  });

  var searchTimer = null;
  document.addEventListener("input", function (event) {
    if (!event.target || event.target.id !== "contacts-search" || !onContactsPage()) return;
    var value = event.target.value;
    clearTimeout(searchTimer);
    searchTimer = setTimeout(function () {
      CG.filter.q = value;
      recompute(true);
    }, 120);
  });

  YAJES.vlist = vlist;
  YAJES.savedViews = { load: loadViews, bar: viewsBar, register: registerViews, find: findView };
  YAJES.importWizard = { open: openWizard };
  YAJES.contactsGrid = {
    // The Contacts tab (contacts only, not Recent or Groups) when there is at least one contact.
    html: function () {
      var search = document.getElementById("contacts-search");
      if (search) CG.filter.q = search.value;
      if (CG.rows) CG.shown = filtered();
      return '<div class="cp-host">' + gridHtml() + "</div>";
    },
    bind: function () {
      var search = document.getElementById("contacts-search");
      if (search && search.value !== CG.filter.q) { CG.filter.q = search.value; if (CG.rows) CG.shown = filtered(); }
      bindGrid();
      if (!CG.rows || CG.sig !== stateSig()) fetchRows();
    }
  };

  // This file loads after the first screen; show the grid if Contacts is already open.
  if (location.hash === "#contacts" && document.getElementById("contacts-search")) ui.render();
})();
