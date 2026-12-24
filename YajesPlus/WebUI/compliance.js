(function () {
  "use strict";

  // 1.0.28 (compliance). Two Settings cards, drawn by app.js through YAJES.compliance:
  //   * Settings > Sending, "Customers who asked to stop": keyword replies (STOP, إلغاء, إيقاف, توقف, لا ترسل), the stop
  //     line added to campaign messages (on by default, own wording allowed), the opt-out list with "Allow again", adding
  //     numbers by hand, and the log of every change (time and source). Bridge: compliance.state / compliance.save,
  //     optout.list / optout.set (YajesForm.Compliance.cs).
  //   * Settings > Advanced, "Backup and restore": one file with contacts, lists, templates, saved numbers, opt-out list
  //     and settings. Restore checks the file first, saves a backup of the current data, then restarts the app.
  //     Bridge: backup.create, backup.pick, backup.restore.
  var YAJES = window.YAJES = window.YAJES || {};
  var ui = function () { return YAJES.ui || {}; };
  var t = function (key, vars) { var u = ui(); return u.t ? u.t(key, vars) : key; };
  var esc = function (value) { var u = ui(); return u.esc ? u.esc(value) : String(value == null ? "" : value); };
  var icon = function (name) { var u = ui(); return u.icon ? u.icon(name) : ""; };
  var num = function (value) { var u = ui(); return u.num ? u.num(value) : String(value); };

  (function addStyles() {
    if (document.getElementById("co-styles")) return;
    var style = document.createElement("style");
    style.id = "co-styles";
    style.textContent = ".co-list{display:flex;flex-direction:column;gap:2px;max-height:260px;overflow:auto;margin-top:8px}" +
      ".co-row{display:flex;align-items:center;gap:10px;flex-wrap:wrap;padding:4px 0;border-bottom:1px solid var(--border,rgba(0,0,0,.06))}" +
      ".co-row .co-who{min-width:160px}.co-row .co-meta{flex:1;min-width:140px}.co-list-wrap{margin-top:12px}" +
      ".co-add,.co-log{margin-top:12px}.co-add summary,.co-log summary{cursor:pointer;display:inline-flex;align-items:center;gap:6px}" +
      ".co-add textarea{width:100%;margin-top:8px}.co-line{display:flex;gap:8px;align-items:center;flex-wrap:wrap}.co-line input{min-width:220px;max-width:340px}";
    document.head.appendChild(style);
  })();

  var I = YAJES.i18n;
  if (I && typeof I.add === "function") {
    I.add("en", {
      "co.title": "Customers who asked to stop",
      "co.desc": "When a customer replies STOP, UNSUBSCRIBE, إلغاء, إيقاف, توقف or لا ترسل, Yajes Plus stops sending them campaign messages. Campaigns also skip everyone on the block list.",
      "co.detect": "Stop on reply",
      "co.detectDesc": "A short reply such as STOP or إلغاء puts the sender on this list. Normal messages, like \"cancel my order\", don't.",
      "co.append": "Add the stop line to campaign messages",
      "co.appendDesc": "Each campaign message ends with a line that tells the customer how to stop. Not added twice.",
      "co.line": "Stop line",
      "co.lineDesc": "Leave empty to use the line for the message's language.",
      "co.lineDefault": "Arabic: {ar} · English: {en}",
      "co.saveLine": "Save line",
      "co.saved": "Saved",
      "co.listTitle": "{count} people asked to stop",
      "co.listEmpty": "Nobody has asked to stop yet.",
      "co.allow": "Allow again",
      "co.allowTitle": "Allow messages again?",
      "co.allowBody": "Only do this if {phone} asked to get your messages again.",
      "co.add": "Add numbers",
      "co.addPlaceholder": "One number per line",
      "co.addButton": "Stop messages to these numbers",
      "co.added": "{count} added. Campaigns will skip them.",
      "co.addedNone": "No new numbers added.",
      "co.invalid": "{count} weren't phone numbers",
      "co.log": "History",
      "co.logEmpty": "No changes yet.",
      "co.action.out": "Asked to stop",
      "co.action.out-again": "Asked to stop again",
      "co.action.in": "Allowed again",
      "co.action.in-again": "Allowed again",
      "co.src.reply": "WhatsApp reply",
      "co.src.contacts": "Contacts",
      "co.src.settings": "Settings",
      "co.src.manual": "By hand",
      "co.src.store": "Store page",
      "co.src.contacts-old": "Contacts",
      "co.loading": "Loading…",
      "bk.title": "Backup and restore",
      "bk.desc": "One file with your contacts, lists, templates, saved numbers, the stop list and your settings. WhatsApp sign-ins, the licence and passwords are never in it.",
      "bk.create": "Make a backup",
      "bk.createDesc": "Save it on a USB drive or in the cloud, so a new PC can have everything back.",
      "bk.created": "Backup saved: {count} files",
      "bk.restore": "Restore a backup",
      "bk.restoreDesc": "Yajes Plus checks the file first and keeps a copy of your current data before it restores.",
      "bk.confirmTitle": "Restore this backup?",
      "bk.confirmBody": "Backup from {date} (version {version}), {count} files. Your current data is saved first in Documents\\Yajes Plus\\Backups, then Yajes Plus restarts.",
      "bk.confirm": "Restore",
      "bk.restoring": "Restoring… Yajes Plus will restart.",
      "bk.restored": "Restored {count} files. Restarting…"
    });
    I.add("ar", {
      "co.title": "العملاء الذين طلبوا إيقاف الرسائل",
      "co.desc": "عندما يرد العميل بـ إلغاء أو إيقاف أو توقف أو لا ترسل أو STOP، يتوقف يجيس بلس عن إرسال رسائل الحملات له. وتتجاوز الحملات أيضًا كل من في قائمة الحظر.",
      "co.detect": "الإيقاف عند الرد",
      "co.detectDesc": "الرد القصير مثل إلغاء أو STOP يضيف المرسل إلى هذه القائمة. الرسائل العادية مثل «إلغاء الطلب» لا تضيفه.",
      "co.append": "إضافة سطر الإيقاف إلى رسائل الحملات",
      "co.appendDesc": "تنتهي كل رسالة حملة بسطر يوضح للعميل كيف يوقف الرسائل، ولا يُضاف مرتين.",
      "co.line": "سطر الإيقاف",
      "co.lineDesc": "اتركه فارغًا لاستخدام السطر المناسب للغة الرسالة.",
      "co.lineDefault": "العربي: {ar} · الإنجليزي: {en}",
      "co.saveLine": "حفظ السطر",
      "co.saved": "تم الحفظ",
      "co.listTitle": "{count} طلبوا إيقاف الرسائل",
      "co.listEmpty": "لم يطلب أحد إيقاف الرسائل بعد.",
      "co.allow": "السماح مجددًا",
      "co.allowTitle": "السماح بالرسائل مجددًا؟",
      "co.allowBody": "افعل ذلك فقط إذا طلب {phone} أن تصله رسائلك مجددًا.",
      "co.add": "إضافة أرقام",
      "co.addPlaceholder": "رقم في كل سطر",
      "co.addButton": "إيقاف الرسائل لهذه الأرقام",
      "co.added": "أُضيف {count}. ستتجاوزهم الحملات.",
      "co.addedNone": "لم تُضف أرقام جديدة.",
      "co.invalid": "{count} ليست أرقام هواتف",
      "co.log": "السجل",
      "co.logEmpty": "لا توجد تغييرات بعد.",
      "co.action.out": "طلب الإيقاف",
      "co.action.out-again": "طلب الإيقاف مرة أخرى",
      "co.action.in": "سُمح له مجددًا",
      "co.action.in-again": "سُمح له مجددًا",
      "co.src.reply": "رد واتساب",
      "co.src.contacts": "جهات الاتصال",
      "co.src.settings": "الإعدادات",
      "co.src.manual": "يدويًا",
      "co.src.store": "صفحة المتجر",
      "co.src.contacts-old": "جهات الاتصال",
      "co.loading": "جارٍ التحميل…",
      "bk.title": "النسخ الاحتياطي والاستعادة",
      "bk.desc": "ملف واحد فيه جهات الاتصال والقوائم والقوالب والأرقام المحفوظة وقائمة الإيقاف وإعداداتك. لا يحتوي على تسجيلات دخول واتساب ولا الترخيص ولا كلمات المرور.",
      "bk.create": "إنشاء نسخة احتياطية",
      "bk.createDesc": "احفظها على ذاكرة USB أو في السحابة، ليعود كل شيء على جهاز جديد.",
      "bk.created": "تم حفظ النسخة الاحتياطية: {count} ملفات",
      "bk.restore": "استعادة نسخة احتياطية",
      "bk.restoreDesc": "يفحص يجيس بلس الملف أولًا ويحتفظ بنسخة من بياناتك الحالية قبل الاستعادة.",
      "bk.confirmTitle": "استعادة هذه النسخة؟",
      "bk.confirmBody": "نسخة بتاريخ {date} (الإصدار {version})، {count} ملفات. تُحفظ بياناتك الحالية أولًا في المستندات\\Yajes Plus\\Backups، ثم يُعاد تشغيل يجيس بلس.",
      "bk.confirm": "استعادة",
      "bk.restoring": "جارٍ الاستعادة… سيُعاد تشغيل يجيس بلس.",
      "bk.restored": "تمت استعادة {count} ملفات. جارٍ إعادة التشغيل…"
    });
  }

  var co = { state: null, list: null, loading: false, busy: false, showLog: false };

  function bridge() { return ui().bridge; }

  function errorToast(error) {
    var u = ui();
    if (u.errorToast) u.errorToast(error);
    else if (u.toast) u.toast((error && error.message) || String(error), "error");
  }

  function when(value) {
    var u = ui();
    return value && u.formatDate ? u.formatDate(value, "auto") : (value || "");
  }

  function load() {
    var b = bridge();
    if (co.loading || !b || !b.available) return;
    co.loading = true;
    Promise.all([ui().bridge.send("compliance.state", {}), ui().bridge.send("optout.list", {}, 60000)]).then(function (results) {
      co.loading = false;
      co.state = results[0] || {};
      co.list = results[1] || { items: [], log: [], count: 0 };
      paint();
    }).catch(function (error) { co.loading = false; errorToast(error); });
  }

  function switchRow(id, titleKey, descKey, checked) {
    return '<div class="setting-row keep-desc"><div class="setting-copy"><strong>' + esc(t(titleKey)) + "</strong><small>" + esc(t(descKey)) + "</small></div>" +
      '<div class="setting-control"><label class="switch"><input id="' + id + '" type="checkbox"' + (checked ? " checked" : "") + (co.busy || !co.state ? " disabled" : "") + ' aria-label="' + esc(t(titleKey)) + '"><span></span></label></div></div>';
  }

  function sourceLabel(source) {
    var key = "co.src." + (source || "manual");
    var label = t(key);
    return label === key ? (source || "") : label;
  }

  function listHtml() {
    var list = co.list;
    if (!list) return '<div class="empty-inline">' + esc(t("co.loading")) + "</div>";
    var items = list.items || [];
    var html = '<div class="co-list-head"><strong>' + esc(t("co.listTitle", { count: num(items.length) })) + "</strong></div>";
    if (!items.length) html += '<div class="empty-inline">' + esc(t("co.listEmpty")) + "</div>";
    else {
      html += '<div class="co-list">' + items.slice(0, 500).map(function (item) {
        return '<div class="co-row"><span class="co-who"><span class="mono num" dir="ltr">' + esc(item.phone) + "</span>" + (item.name ? ' <bdi class="muted">' + esc(item.name) + "</bdi>" : "") + "</span>" +
          '<span class="co-meta text-sm muted">' + esc(sourceLabel(item.source)) + (item.detail ? " «" + esc(item.detail) + "»" : "") + " · " + esc(when(item.at)) + "</span>" +
          '<button type="button" class="button ghost small" data-keep-label data-co-allow="' + esc(item.key) + '" data-co-phone="' + esc(item.phone) + '">' + esc(t("co.allow")) + "</button></div>";
      }).join("") + "</div>";
    }
    html += '<details class="co-add"><summary>' + icon("plus") + esc(t("co.add")) + '</summary><textarea id="co-add-numbers" rows="4" dir="ltr" spellcheck="false" placeholder="' + esc(t("co.addPlaceholder")) + '"></textarea>' +
      '<div class="mt-12"><button type="button" class="button secondary small" data-keep-label data-co-add>' + icon("shield") + esc(t("co.addButton")) + "</button></div></details>";
    var log = list.log || [];
    html += '<details class="co-log"' + (co.showLog ? " open" : "") + "><summary>" + icon("activity") + esc(t("co.log")) + "</summary>" +
      (log.length ? '<div class="co-list">' + log.map(function (entry) {
        return '<div class="co-row"><span class="mono num" dir="ltr">' + esc(entry.phone) + '</span><span class="text-sm">' + esc(t("co.action." + entry.action)) + '</span><span class="co-meta text-sm muted">' + esc(sourceLabel(entry.source)) + (entry.detail ? " «" + esc(entry.detail) + "»" : "") + " · " + esc(when(entry.at)) + "</span></div>";
      }).join("") + "</div>" : '<div class="empty-inline">' + esc(t("co.logEmpty")) + "</div>") + "</details>";
    return html;
  }

  function bodyHtml() {
    var s = co.state || {};
    var line = '<div class="setting-row keep-desc"><div class="setting-copy"><strong>' + esc(t("co.line")) + "</strong><small>" + esc(t("co.lineDesc")) + " " +
      esc(t("co.lineDefault", { ar: s.defaultLineAr || "للإيقاف أرسل: إلغاء", en: s.defaultLineEn || "To stop these messages, reply STOP" })) + "</small></div>" +
      '<div class="setting-control co-line"><input class="select" id="co-line" type="text" dir="auto" maxlength="200" value="' + esc(s.optOutLine || "") + '" placeholder="' + esc(s.defaultLineAr || "") + '"' + (co.busy || !co.state ? " disabled" : "") + ">" +
      '<button type="button" class="button secondary small" data-keep-label data-co-save-line' + (co.busy || !co.state ? " disabled" : "") + ">" + esc(t("co.saveLine")) + "</button></div></div>";
    return switchRow("co-detect", "co.detect", "co.detectDesc", s.detectKeywords !== false) +
      switchRow("co-append", "co.append", "co.appendDesc", s.appendOptOutLine !== false) + line +
      '<div class="co-list-wrap">' + listHtml() + "</div>";
  }

  function optOutCardHtml() {
    if (!co.state && !co.loading) load();
    return '<section class="card settings-card" id="co-card"><div class="card-header"><div><h2>' + esc(t("co.title")) + "</h2><p>" + esc(t("co.desc")) + "</p></div></div>" +
      '<div class="card-body" id="co-body">' + bodyHtml() + "</div></section>";
  }

  function paint() {
    var body = document.getElementById("co-body");
    if (body) body.innerHTML = bodyHtml();
  }

  function save(change) {
    var b = bridge();
    if (!b || co.busy) return;
    co.busy = true;
    paint();
    ui().bridge.send("compliance.save", change).then(function (data) {
      co.busy = false;
      co.state = data || co.state;
      paint();
      if (ui().toast) ui().toast(t("co.saved"), "success");
    }).catch(function (error) {
      co.busy = false;
      co.state = null;
      load();
      errorToast(error);
    });
  }

  function setOptOut(phones, optOut) {
    var b = bridge();
    if (!b) return Promise.resolve(null);
    return ui().bridge.send("optout.set", { phones: phones, optOut: optOut, source: "settings" }, 120000).then(function (data) {
      return ui().bridge.send("optout.list", {}, 60000).then(function (list) {
        co.list = list || co.list;
        paint();
        return data;
      });
    });
  }

  document.addEventListener("change", function (event) {
    var target = event.target;
    if (!target || !target.id) return;
    if (target.id === "co-detect") save({ detectKeywords: target.checked });
    else if (target.id === "co-append") save({ appendOptOutLine: target.checked });
  });

  document.addEventListener("toggle", function (event) {
    if (event.target && event.target.classList && event.target.classList.contains("co-log")) co.showLog = event.target.open;
  }, true);

  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest && event.target.closest("[data-co-save-line], [data-co-allow], [data-co-add], [data-bk-create], [data-bk-restore]");
    if (!target) return;
    event.preventDefault();
    if (target.hasAttribute("data-co-save-line")) {
      var input = document.getElementById("co-line");
      save({ optOutLine: input ? input.value : "" });
      return;
    }
    if (target.hasAttribute("data-co-allow")) {
      var key = target.getAttribute("data-co-allow");
      var phone = target.getAttribute("data-co-phone") || key;
      ui().confirmAction(t("co.allowTitle"), t("co.allowBody", { phone: phone }), t("co.allow"), function () {
        setOptOut([key], false).catch(errorToast);
      });
      return;
    }
    if (target.hasAttribute("data-co-add")) {
      var box = document.getElementById("co-add-numbers");
      var phones = String(box ? box.value : "").split(/[\r\n,;]+/).map(function (line) { return line.trim(); }).filter(Boolean);
      if (!phones.length) return;
      target.disabled = true;
      setOptOut(phones, true).then(function (data) {
        var n = (data && data.changed) || 0;
        var bad = (data && data.invalid) || 0;
        ui().toast((n ? t("co.added", { count: num(n) }) : t("co.addedNone")) + (bad ? " · " + t("co.invalid", { count: num(bad) }) : ""), n ? "success" : "info");
      }).catch(function (error) { target.disabled = false; errorToast(error); });
      return;
    }
    if (target.hasAttribute("data-bk-create")) { createBackup(target); return; }
    if (target.hasAttribute("data-bk-restore")) pickBackup(target);
  });

  // ----- Backup and restore -----

  function backupCardHtml() {
    return '<section class="card settings-card" id="bk-card"><div class="card-header"><div><h2>' + esc(t("bk.title")) + "</h2><p>" + esc(t("bk.desc")) + "</p></div></div>" +
      '<div class="card-body">' +
      '<div class="setting-row keep-desc"><div class="setting-copy"><strong>' + esc(t("bk.create")) + "</strong><small>" + esc(t("bk.createDesc")) + "</small></div>" +
      '<div class="setting-control"><button type="button" class="button secondary small" data-keep-label data-bk-create>' + icon("download") + esc(t("bk.create")) + "</button></div></div>" +
      '<div class="setting-row keep-desc"><div class="setting-copy"><strong>' + esc(t("bk.restore")) + "</strong><small>" + esc(t("bk.restoreDesc")) + "</small></div>" +
      '<div class="setting-control"><button type="button" class="button ghost small" data-keep-label data-bk-restore>' + icon("upload") + esc(t("bk.restore")) + "</button></div></div>" +
      "</div></section>";
  }

  function createBackup(button) {
    var b = bridge();
    if (!b) return;
    button.disabled = true;
    ui().bridge.send("backup.create", {}, 600000).then(function (data) {
      button.disabled = false;
      if (data && !data.cancelled) ui().toast(t("bk.created", { count: num(data.files || 0) }), "success");
    }).catch(function (error) { button.disabled = false; errorToast(error); });
  }

  function pickBackup(button) {
    var b = bridge();
    if (!b) return;
    button.disabled = true;
    ui().bridge.send("backup.pick", {}, 600000).then(function (data) {
      button.disabled = false;
      if (!data || data.cancelled) return;
      ui().confirmAction(t("bk.confirmTitle"), t("bk.confirmBody", { date: when(data.createdUtc), version: data.appVersion || "?", count: num(data.files || 0) }), t("bk.confirm"), function () {
        ui().toast(t("bk.restoring"), "info");
        ui().bridge.send("backup.restore", { path: data.path }, 600000).then(function (result) {
          ui().toast(t("bk.restored", { count: num((result && result.restored) || 0) }), "success");
        }).catch(errorToast);
      });
    }).catch(function (error) { button.disabled = false; errorToast(error); });
  }

  YAJES.compliance = {
    optOutCardHtml: optOutCardHtml,
    backupCardHtml: backupCardHtml,
    reload: function () { co.state = null; co.list = null; load(); }
  };
})();
