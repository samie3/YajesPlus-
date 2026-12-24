(function () {
  "use strict";

  // 1.0.26 (P1): smart lists. A list saved with conditions (city, category, source, tag, date added, words) instead of
  // people picked by hand. It fills itself from the contacts store and is worked out again after every import, after
  // the daily Maps refresh and right before every send (YajesForm.ContactsSync.cs, Contacts/ContactRules.cs).
  // YAJES.smartLists.open({ rule, list, onSaved }) opens the dialog; list = an existing smart list to edit.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  var I = YAJES.i18n;
  if (I && typeof I.add === "function") {
    I.add("en", {
      "sl.title": "Smart list",
      "sl.titleEdit": "Edit smart list",
      "sl.hint": "Pick the conditions. The list fills itself and stays up to date as contacts are added.",
      "sl.name": "List name",
      "sl.namePlaceholder": "e.g. Riyadh dentists",
      "sl.city": "City",
      "sl.category": "Category",
      "sl.source": "Came from",
      "sl.tag": "Tag or search",
      "sl.added": "Added",
      "sl.words": "Name contains",
      "sl.wordsPlaceholder": "Words in the name, category or city",
      "sl.any": "Any",
      "sl.anyTime": "Any time",
      "sl.days1": "Today",
      "sl.days7": "Last 7 days",
      "sl.days30": "Last 30 days",
      "sl.days90": "Last 90 days",
      "sl.count": "{count} contacts match now",
      "sl.countOne": "1 contact matches now",
      "sl.countNone": "No contacts match these conditions yet. The list fills itself when matching contacts are added.",
      "sl.counting": "Counting…",
      "sl.pickOne": "Choose at least one condition.",
      "sl.nameRequired": "Enter a name for the list.",
      "sl.save": "Save smart list",
      "sl.saved": "Smart list \"{name}\" saved: {count} contacts.",
      "sl.badge": "Smart",
      "sl.badgeTip": "Fills itself from its conditions",
      "sl.new": "Smart list",
      "sl.newTip": "A list that fills itself: choose a city, category, source, tag or date added",
      "sl.edit": "Edit conditions",
      "sl.src.maps": "Google Maps",
      "sl.src.contacts-list": "Contacts list",
      "sl.src.list": "Saved lists",
      "sl.src.whatsapp": "WhatsApp",
      "sl.src.google": "Google Contacts",
      "sl.src.file": "File import",
      "sl.loadFailed": "The conditions couldn't be loaded. Close this window and try again."
    });
    I.add("ar", {
      "sl.title": "قائمة ذكية",
      "sl.titleEdit": "تعديل القائمة الذكية",
      "sl.hint": "اختر الشروط. تمتلئ القائمة تلقائيًا وتبقى محدّثة كلما أُضيفت جهات اتصال.",
      "sl.name": "اسم القائمة",
      "sl.namePlaceholder": "مثال: أطباء أسنان الرياض",
      "sl.city": "المدينة",
      "sl.category": "التصنيف",
      "sl.source": "المصدر",
      "sl.tag": "الوسم أو البحث",
      "sl.added": "تاريخ الإضافة",
      "sl.words": "الاسم يحتوي على",
      "sl.wordsPlaceholder": "كلمات في الاسم أو التصنيف أو المدينة",
      "sl.any": "الكل",
      "sl.anyTime": "أي وقت",
      "sl.days1": "اليوم",
      "sl.days7": "آخر 7 أيام",
      "sl.days30": "آخر 30 يومًا",
      "sl.days90": "آخر 90 يومًا",
      "sl.count": "{count} جهة اتصال مطابقة الآن",
      "sl.countOne": "جهة اتصال واحدة مطابقة الآن",
      "sl.countNone": "لا توجد جهات اتصال مطابقة لهذه الشروط بعد. ستمتلئ القائمة تلقائيًا عند إضافة جهات مطابقة.",
      "sl.counting": "جارٍ العد…",
      "sl.pickOne": "اختر شرطًا واحدًا على الأقل.",
      "sl.nameRequired": "أدخل اسمًا للقائمة.",
      "sl.save": "حفظ القائمة الذكية",
      "sl.saved": "تم حفظ القائمة الذكية \"{name}\": {count} جهة اتصال.",
      "sl.badge": "ذكية",
      "sl.badgeTip": "تمتلئ تلقائيًا حسب شروطها",
      "sl.new": "قائمة ذكية",
      "sl.newTip": "قائمة تمتلئ تلقائيًا: اختر مدينة أو تصنيفًا أو مصدرًا أو وسمًا أو تاريخ إضافة",
      "sl.edit": "تعديل الشروط",
      "sl.src.maps": "خرائط Google",
      "sl.src.contacts-list": "قائمة جهات الاتصال",
      "sl.src.list": "القوائم المحفوظة",
      "sl.src.whatsapp": "واتساب",
      "sl.src.google": "جهات اتصال Google",
      "sl.src.file": "استيراد ملف",
      "sl.loadFailed": "تعذر تحميل الشروط. أغلق هذه النافذة وحاول مرة أخرى."
    });
  }

  function sourceLabel(value) {
    var key = "sl.src." + value;
    var text = t(key);
    return text === key ? value : text;
  }

  function options(items, selected, label) {
    var seen = false;
    var html = '<option value="">' + esc(t("sl.any")) + "</option>" + (items || []).map(function (item) {
      var on = selected && String(item.value).toLowerCase() === String(selected).toLowerCase();
      if (on) seen = true;
      return '<option value="' + esc(item.value) + '"' + (on ? " selected" : "") + ">" + esc((label ? label(item.value) : item.value) + " (" + num(item.count) + ")") + "</option>";
    }).join("");
    // A condition saved earlier that no contact has right now stays selectable.
    if (selected && !seen) html += '<option value="' + esc(selected) + '" selected>' + esc(label ? label(selected) : selected) + "</option>";
    return html;
  }

  function readRule(body) {
    var value = function (id) { var el = body.querySelector("#" + id); return el ? String(el.value || "").trim() : ""; };
    return {
      city: value("sl-city"), category: value("sl-category"), source: value("sl-source"), tag: value("sl-tag"),
      addedDays: Number(value("sl-added")) || 0, text: value("sl-text")
    };
  }

  function emptyRule(rule) {
    return !rule.city && !rule.category && !rule.source && !rule.tag && !rule.addedDays && !rule.text;
  }

  function open(opts) {
    opts = opts || {};
    var list = opts.list || null;
    var rule = Object.assign({ city: "", category: "", source: "", tag: "", addedDays: 0, text: "" }, (list && list.rule) || opts.rule || {});
    var body = ui.showModal(list ? t("sl.titleEdit") : t("sl.title"), t("sl.hint"), [
      { label: t("common.cancel") },
      { label: t("sl.save"), kind: "primary", onClick: function (element) { return save(element, list, opts.onSaved); } }
    ]);
    var modal = body && body.closest ? body.closest(".modal") : null;
    if (modal) modal.classList.add("sl-modal");
    body.innerHTML = '<div class="sl-form"><div class="empty-inline"><span class="spinner"></span> ' + esc(t("sl.counting")) + "</div></div>";
    ui.bridge.send("audience.rule-facets", {}, 60000).then(function (facets) {
      if (!document.body.contains(body)) return;
      facets = facets || {};
      var days = [0, 1, 7, 30, 90];
      if (rule.addedDays && days.indexOf(rule.addedDays) < 0) days.push(rule.addedDays);
      body.innerHTML = '<div class="sl-form">' +
        '<label class="field"><span>' + esc(t("sl.name")) + '</span><input id="sl-name" type="text" maxlength="60" dir="auto" placeholder="' + esc(t("sl.namePlaceholder")) + '" value="' + esc((list && list.name) || opts.name || "") + '"></label>' +
        '<div class="sl-grid">' +
        '<label class="field"><span>' + esc(t("sl.city")) + '</span><select id="sl-city" class="select">' + options(facets.cities, rule.city) + "</select></label>" +
        '<label class="field"><span>' + esc(t("sl.category")) + '</span><select id="sl-category" class="select">' + options(facets.categories, rule.category) + "</select></label>" +
        '<label class="field"><span>' + esc(t("sl.source")) + '</span><select id="sl-source" class="select">' + options(facets.sources, rule.source, sourceLabel) + "</select></label>" +
        '<label class="field"><span>' + esc(t("sl.tag")) + '</span><select id="sl-tag" class="select">' + options(facets.tags, rule.tag) + "</select></label>" +
        '<label class="field"><span>' + esc(t("sl.added")) + '</span><select id="sl-added" class="select">' + days.map(function (d) {
          var label = d === 0 ? t("sl.anyTime") : (t("sl.days" + d) !== "sl.days" + d ? t("sl.days" + d) : num(d));
          return '<option value="' + d + '"' + (Number(rule.addedDays) === d ? " selected" : "") + ">" + esc(label) + "</option>";
        }).join("") + "</select></label>" +
        '<label class="field"><span>' + esc(t("sl.words")) + '</span><input id="sl-text" type="text" maxlength="80" dir="auto" placeholder="' + esc(t("sl.wordsPlaceholder")) + '" value="' + esc(rule.text || "") + '"></label>' +
        "</div>" +
        '<div class="sl-count" id="sl-count" role="status" aria-live="polite"></div></div>';
      var timer = null;
      var seq = 0;
      var count = function () {
        var current = readRule(body);
        var out = body.querySelector("#sl-count");
        if (!out) return;
        if (emptyRule(current)) { out.className = "sl-count warn"; out.textContent = t("sl.pickOne"); return; }
        out.className = "sl-count";
        out.innerHTML = '<span class="spinner"></span> ' + esc(t("sl.counting"));
        var mine = ++seq;
        ui.bridge.send("audience.rule-preview", { rule: current }, 60000).then(function (data) {
          if (mine !== seq || !document.body.contains(out)) return;
          var n = (data && data.count) || 0;
          out.className = "sl-count" + (n ? " ok" : " warn");
          var names = (data && data.sample || []).map(function (item) { return item.name || item.phone; }).filter(Boolean).slice(0, 4);
          out.innerHTML = icon(n ? "check" : "info") + "<span>" + esc(n === 0 ? t("sl.countNone") : n === 1 ? t("sl.countOne") : t("sl.count", { count: num(n) })) +
            (names.length ? ' <bdi dir="auto" class="subtle">' + esc(names.join("، ")) + (n > names.length ? "…" : "") + "</bdi>" : "") + "</span>";
        }).catch(function (error) {
          if (mine !== seq || !document.body.contains(out)) return;
          out.className = "sl-count warn";
          out.textContent = window.YAJES.ui.plainError(error && error.message);
        });
      };
      var later = function () { clearTimeout(timer); timer = setTimeout(count, 250); };
      body.addEventListener("change", later);
      body.addEventListener("input", later);
      count();
      var name = body.querySelector("#sl-name");
      if (name) name.focus();
    }).catch(function (error) {
      if (!document.body.contains(body)) return;
      body.innerHTML = '<div class="notice warning">' + icon("alert") + "<span>" + esc((error && error.message) || t("sl.loadFailed")) + "</span></div>";
    });
  }

  function save(body, list, onSaved) {
    var nameInput = body.querySelector("#sl-name");
    if (!nameInput) return false;
    var name = String(nameInput.value || "").trim();
    var rule = readRule(body);
    if (!name) { ui.toast(t("sl.nameRequired"), "warning"); nameInput.focus(); return false; }
    if (emptyRule(rule)) { ui.toast(t("sl.pickOne"), "warning"); return false; }
    var primary = body.closest(".modal") && body.closest(".modal").querySelector(".modal-actions .button.primary");
    if (primary) { primary.disabled = true; primary.classList.add("is-busy"); }
    ui.bridge.send("audience.rule-save", { id: list ? list.id : "", name: name, rule: rule }, 120000).then(function (data) {
      ui.closeModal && ui.closeModal();
      ui.toast(t("sl.saved", { name: name, count: num((data && data.count) || 0) }), "success");
      if (YAJES.audiencePicker && typeof YAJES.audiencePicker.reload === "function") YAJES.audiencePicker.reload();
      if (typeof onSaved === "function") onSaved(data);
    }).catch(function (error) {
      if (primary) { primary.disabled = false; primary.classList.remove("is-busy"); }
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    return false;
  }

  YAJES.smartLists = { open: open, badge: function () { return '<span class="sl-badge" title="' + esc(t("sl.badgeTip")) + '">' + icon("spark") + esc(t("sl.badge")) + "</span>"; } };
})();
