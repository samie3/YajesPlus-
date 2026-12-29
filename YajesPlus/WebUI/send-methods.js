(function () {
  "use strict";

  // 1.0.36 (full edition only; the Store package never ships this file): the Send screen's way to send.
  //   * "qr"       WhatsApp Web, linked with a QR code (the full app's own engine, unchanged; app.js launch panel).
  //   * "assisted" the Store edition's assisted send: the app opens each chat with the message typed in, you press Send.
  //   * "cloud"    the Store edition's official WhatsApp Business Cloud API send (your own Meta credentials).
  // The two official ways use the Store edition's bridge commands (store.*, YajesForm.StoreEdition.cs) through
  // YajesForm.SendMethods.cs: the audience is the Send screen's own (picker or pasted numbers), consent and the
  // opt-out list are checked, people messaged recently by any way are skipped, one send at a time across the three ways.
  // Drawn by app.js: selectorHtml() + goHtml() in column 3 of Send, fromHtml() in column 1, cloudCardHtml() in
  // Settings > Connections.
  var YAJES = window.YAJES = window.YAJES || {};
  var ui = function () { return YAJES.ui || {}; };
  var t = function (key, vars) { var u = ui(); return u.t ? u.t(key, vars) : key; };
  var esc = function (value) { var u = ui(); return u.esc ? u.esc(value) : String(value == null ? "" : value); };
  var icon = function (name) { var u = ui(); return u.icon ? u.icon(name) : ""; };
  var num = function (value) { var u = ui(); return u.num ? u.num(value) : String(value); };
  var bridge = function () { return ui().bridge; };
  var KEY = "yajes.sendmethod.v1";

  (function addStyles() {
    if (document.getElementById("sm-styles")) return;
    var style = document.createElement("style");
    style.id = "sm-styles";
    style.textContent =
      ".sm-methods{display:flex;flex-wrap:wrap;width:100%}.ui2-go .sm-methods button,.sm-methods button{flex:1 1 auto;min-width:0;padding:0 8px;display:inline-flex;align-items:center;justify-content:center;gap:4px;white-space:nowrap}" +
      ".sm-methods button span{overflow:hidden;text-overflow:ellipsis}.sm-methods button[disabled]{opacity:.55;cursor:not-allowed}" +
      ".sm-hint{margin:6px 0 0;font-size:var(--fs-sm,12.5px);color:var(--muted);line-height:1.45}" +
      ".sm-box{display:flex;flex-direction:column;gap:8px;margin-top:10px}" +
      ".sm-counts{display:flex;flex-wrap:wrap;gap:4px 10px;font-size:var(--fs-sm,12.5px);color:var(--muted)}.sm-counts strong{color:var(--ink)}" +
      ".sm-row{display:flex;gap:8px;align-items:center;flex-wrap:wrap}.sm-row .field{flex:1 1 120px;min-width:0}" +
      ".sm-progress{height:6px;border-radius:3px;background:var(--line);overflow:hidden}.sm-progress span{display:block;height:100%;background:var(--accent,#16a34a)}" +
      ".sm-person{padding:8px 10px;border:1px solid var(--line);border-radius:var(--r-sm,8px);background:var(--surface-strong);display:flex;flex-direction:column;gap:4px}" +
      ".sm-person strong{overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sm-person .sm-msg{max-height:84px;overflow:auto;white-space:pre-wrap;font-size:var(--fs-sm,12.5px);color:var(--muted)}" +
      ".sm-actions{display:flex;flex-wrap:wrap;gap:6px}.sm-actions .button{flex:1 1 auto}.sm-actions.sm-inline .button{flex:0 0 auto}" +
      ".sm-cloud-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px}" +
      ".sm-cloud-grid input{width:100%}.sm-status{display:inline-flex;align-items:center;gap:6px}";
    document.head.appendChild(style);
  })();

  var I = YAJES.i18n;
  if (I && typeof I.add === "function") {
    I.add("en", {
      "sm.way": "Send with",
      "sm.qr": "WhatsApp Web",
      "sm.assisted": "Assisted",
      "sm.cloud": "Cloud API",
      "sm.qrTitle": "WhatsApp Web (QR)",
      "sm.assistedTitle": "Assisted (you press Send)",
      "sm.cloudTitle": "Official Cloud API",
      "sm.qrHint": "Sends from your linked WhatsApp (QR code) with the pace and safety settings.",
      "sm.assistedHint": "Opens each chat in WhatsApp with the message typed in. You press Send.",
      "sm.cloudHint": "Sends through the official WhatsApp Business Cloud API with your Meta account.",
      "sm.busy": "A send is running. The way can be changed when it ends.",
      "sm.fromAssisted": "WhatsApp on this PC (you press Send)",
      "sm.fromCloud": "Cloud API: {name}",
      "sm.fromCloudNone": "Cloud API not set up yet",
      "sm.noGroups": "Groups are sent with WhatsApp Web only.",
      "sm.setup": "Set up Cloud API",
      "sm.setupNeed": "Connect the WhatsApp Business Cloud API in Settings > Connections first.",
      "sm.kind": "Message",
      "sm.kindText": "Text",
      "sm.kindTemplate": "Approved template",
      "sm.tplName": "Template name",
      "sm.tplLang": "Language",
      "sm.tplParams": "Values for {{1}}, {{2}}…",
      "sm.tplParamsHint": "One per line. [Name] works too.",
      "sm.tplLoad": "My templates",
      "sm.tplPick": "Choose a template",
      "sm.textNote": "Text messages reach only people who wrote to you in the last 24 hours. Use an approved template for everyone else.",
      "sm.confirm": "These people agreed to get messages from me",
      "sm.confirmNeed": "Confirm that they agreed, or mark who agreed in Contacts.",
      "sm.counts.send": "{count} will get it",
      "sm.counts.optedOut": "{count} asked to stop",
      "sm.counts.noConsent": "{count} without agreement",
      "sm.counts.recent": "{count} messaged recently",
      "sm.counts.invalid": "{count} not a number",
      "sm.counts.duplicates": "{count} repeated",
      "sm.checking": "Checking who gets it…",
      "sm.attachNote": "Files and buttons are not sent this way; only the text of the first message.",
      "sm.stopLine": "The stop line from Settings > Sending is added.",
      "sm.startAssisted": "Start assisted send · {count}",
      "sm.startCloud": "Send with Cloud API · {count}",
      "sm.started": "Send started",
      "sm.qrBusyOfficial": "An assisted or Cloud API send is open. Finish or stop it first.",
      "sm.run.title": "Sending · {mode}",
      "sm.run.counts": "{sent} sent · {left} left · {failed} failed · {skipped} skipped",
      "sm.run.running": "Sending…",
      "sm.run.paused": "Paused",
      "sm.run.limit": "Stopped",
      "sm.run.finished": "Finished",
      "sm.run.stopped": "Stopped",
      "sm.run.open": "Open chat",
      "sm.run.reopen": "Open again",
      "sm.run.sent": "I sent it",
      "sm.run.skip": "Skip",
      "sm.run.optout": "Asked to stop",
      "sm.run.continue": "Continue",
      "sm.run.stop": "Stop",
      "sm.run.stopConfirm": "Stop this send? People not sent yet will not get the message.",
      "sm.run.close": "Done",
      "sm.run.next": "Next: {name}",
      "sm.run.gated": "Not opened: {detail}",
      "sm.cloud.title": "WhatsApp Business Cloud API",
      "sm.cloud.desc": "Official sending with your own Meta app (developers.facebook.com > WhatsApp > API Setup). The token is kept encrypted on this PC.",
      "sm.cloud.phoneId": "Phone number ID",
      "sm.cloud.businessId": "WhatsApp Business account ID (for templates)",
      "sm.cloud.token": "Access token",
      "sm.cloud.tokenKept": "Saved (leave empty to keep it)",
      "sm.cloud.version": "Graph API version",
      "sm.cloud.save": "Save and check",
      "sm.cloud.clear": "Disconnect",
      "sm.cloud.connected": "Connected: {name}",
      "sm.cloud.notConnected": "Not connected",
      "sm.cloud.saved": "Cloud API connected",
      "sm.openIn": "Assisted send opens chats in",
      "sm.openInApp": "WhatsApp app",
      "sm.openInWeb": "Browser (wa.me)"
    });
    I.add("ar", {
      "sm.way": "الإرسال عبر",
      "sm.qr": "واتساب ويب",
      "sm.assisted": "بمساعدتك",
      "sm.cloud": "Cloud API",
      "sm.qrTitle": "واتساب ويب (QR)",
      "sm.assistedTitle": "بمساعدتك (أنت تضغط إرسال)",
      "sm.cloudTitle": "Cloud API الرسمي",
      "sm.qrHint": "يرسل من واتساب المربوط برمز QR مع إعدادات السرعة والأمان.",
      "sm.assistedHint": "يفتح كل محادثة في واتساب والرسالة مكتوبة. أنت تضغط إرسال.",
      "sm.cloudHint": "يرسل عبر WhatsApp Business Cloud API الرسمي بحساب Meta الخاص بك.",
      "sm.busy": "يوجد إرسال قيد التشغيل. يمكن تغيير الطريقة بعد انتهائه.",
      "sm.fromAssisted": "واتساب على هذا الجهاز (أنت تضغط إرسال)",
      "sm.fromCloud": "Cloud API: {name}",
      "sm.fromCloudNone": "لم يُضبط Cloud API بعد",
      "sm.noGroups": "المجموعات تُرسل عبر واتساب ويب فقط.",
      "sm.setup": "ضبط Cloud API",
      "sm.setupNeed": "اربط WhatsApp Business Cloud API من الإعدادات > الاتصالات أولًا.",
      "sm.kind": "الرسالة",
      "sm.kindText": "نص",
      "sm.kindTemplate": "قالب معتمد",
      "sm.tplName": "اسم القالب",
      "sm.tplLang": "اللغة",
      "sm.tplParams": "قيم {{1}} و{{2}}…",
      "sm.tplParamsHint": "قيمة في كل سطر. يمكن استخدام [الاسم].",
      "sm.tplLoad": "قوالبي",
      "sm.tplPick": "اختر قالبًا",
      "sm.textNote": "الرسالة النصية تصل فقط لمن راسلك خلال آخر 24 ساعة. استخدم قالبًا معتمدًا للبقية.",
      "sm.confirm": "هؤلاء وافقوا على استلام رسائلي",
      "sm.confirmNeed": "أكّد أنهم وافقوا، أو حدّد من وافق في جهات الاتصال.",
      "sm.counts.send": "سيستلمها {count}",
      "sm.counts.optedOut": "{count} طلبوا الإيقاف",
      "sm.counts.noConsent": "{count} بلا موافقة",
      "sm.counts.recent": "{count} تمت مراسلتهم مؤخرًا",
      "sm.counts.invalid": "{count} ليست أرقامًا",
      "sm.counts.duplicates": "{count} مكررة",
      "sm.checking": "جارٍ التحقق ممن سيستلم…",
      "sm.attachNote": "لا تُرسل الملفات والأزرار بهذه الطريقة؛ نص الرسالة الأولى فقط.",
      "sm.stopLine": "يُضاف سطر الإيقاف من الإعدادات > الإرسال.",
      "sm.startAssisted": "ابدأ الإرسال بمساعدتك · {count}",
      "sm.startCloud": "أرسل عبر Cloud API · {count}",
      "sm.started": "بدأ الإرسال",
      "sm.qrBusyOfficial": "يوجد إرسال بمساعدتك أو عبر Cloud API مفتوح. أنهِه أو أوقفه أولًا.",
      "sm.run.title": "الإرسال · {mode}",
      "sm.run.counts": "أُرسل {sent} · بقي {left} · فشل {failed} · تُخطي {skipped}",
      "sm.run.running": "جارٍ الإرسال…",
      "sm.run.paused": "متوقف مؤقتًا",
      "sm.run.limit": "متوقف",
      "sm.run.finished": "انتهى",
      "sm.run.stopped": "أُوقف",
      "sm.run.open": "افتح المحادثة",
      "sm.run.reopen": "افتح مرة أخرى",
      "sm.run.sent": "أرسلتها",
      "sm.run.skip": "تخطَّ",
      "sm.run.optout": "طلب الإيقاف",
      "sm.run.continue": "متابعة",
      "sm.run.stop": "إيقاف",
      "sm.run.stopConfirm": "إيقاف هذا الإرسال؟ من لم تُرسل لهم بعد لن يستلموا الرسالة.",
      "sm.run.close": "تم",
      "sm.run.next": "التالي: {name}",
      "sm.run.gated": "لم تُفتح: {detail}",
      "sm.cloud.title": "WhatsApp Business Cloud API",
      "sm.cloud.desc": "إرسال رسمي بتطبيق Meta الخاص بك (developers.facebook.com > WhatsApp > API Setup). يُحفظ الرمز مشفرًا على هذا الجهاز.",
      "sm.cloud.phoneId": "Phone number ID",
      "sm.cloud.businessId": "معرّف حساب واتساب للأعمال (للقوالب)",
      "sm.cloud.token": "رمز الوصول (Access token)",
      "sm.cloud.tokenKept": "محفوظ (اتركه فارغًا للإبقاء عليه)",
      "sm.cloud.version": "إصدار Graph API",
      "sm.cloud.save": "حفظ وتحقق",
      "sm.cloud.clear": "فصل",
      "sm.cloud.connected": "متصل: {name}",
      "sm.cloud.notConnected": "غير متصل",
      "sm.cloud.saved": "تم ربط Cloud API",
      "sm.openIn": "الإرسال بمساعدتك يفتح المحادثات في",
      "sm.openInApp": "تطبيق واتساب",
      "sm.openInWeb": "المتصفح (wa.me)"
    });
  }

  var METHODS = ["qr", "assisted", "cloud"];
  var sm = {
    method: "qr",
    store: null,          // store.state answer (settings, cloud, session)
    loading: false,
    preview: null, previewBusy: false, previewKey: "", previewTimer: null,
    confirm: false,
    cloudKind: "text", templateName: "", templateLanguage: "ar", templateParameters: "", templates: null,
    busy: false, cloudBusy: false
  };
  try { var saved = localStorage.getItem(KEY); if (METHODS.indexOf(saved) >= 0) sm.method = saved; } catch (e) { }

  function session() { return sm.store && sm.store.session ? sm.store.session : null; }
  function isOpen(s) { return !!s && (s.status === "running" || s.status === "paused" || s.status === "limit"); }
  function qrRunning() { var u = ui(); var st = u.state ? u.state() : null; return !!(st && st.running); }
  function cloudReady() { return !!(sm.store && sm.store.cloud && sm.store.cloud.configured); }
  function redraw() { var u = ui(); if (u.renderLaunch) u.renderLaunch(); }
  function redrawAll() { var u = ui(); if (u.render) u.render(); }
  function fail(error) { var u = ui(); if (u.errorToast) u.errorToast(error); }

  function load(force) {
    if (sm.loading || (sm.store && !force) || !bridge() || !bridge().available) return;
    sm.loading = true;
    bridge().send("store.state", {}, 30000).then(function (data) {
      sm.loading = false;
      sm.store = data || {};
      redraw();
      if (ui().state && (location.hash || "").indexOf("settings") >= 0) redrawAll();
    }).catch(function () { sm.loading = false; });
  }

  // The current session pushed by the app while a Cloud API send runs (StorePost "session").
  window.addEventListener("yajes:store", function (event) {
    var message = event.detail || {};
    if (message.kind === "session") {
      if (!sm.store) sm.store = {};
      sm.store.session = message.data || null;
      redraw();
    }
  });

  function setMethod(value) {
    var next = METHODS.indexOf(value) >= 0 ? value : "qr";
    if (next === sm.method) return;
    if (qrRunning() || isOpen(session())) { var u = ui(); if (u.toast) u.toast(t("sm.busy"), "info"); return; }
    sm.method = next;
    try { localStorage.setItem(KEY, next); } catch (e) { }
    sm.preview = null; sm.previewKey = "";
    if (next !== "qr") load(true);
    var ctx = ui().launchContext ? ui().launchContext() : null;
    if (next !== "qr" && ctx && ctx.audience === "groups" && ui().setSendSource) { ui().setSendSource("contacts"); return; }
    redrawAll();
  }

  function selectorHtml() {
    if (!sm.store) load(false);
    var locked = qrRunning() || isOpen(session());
    var hint = locked ? t("sm.busy") : t("sm." + sm.method + "Hint");
    return '<div class="launch-section sm-way"><span class="launch-label">' + esc(t("sm.way")) + '</span>' +
      '<div class="segmented sm-methods" role="radiogroup" aria-label="' + esc(t("sm.way")) + '">' +
      METHODS.map(function (m) {
        var on = sm.method === m;
        return '<button type="button" role="radio" aria-checked="' + on + '" class="' + (on ? "active" : "") + '" data-action="sm-method" data-value="' + m + '" title="' + esc(t("sm." + m + "Title")) + '"' + (locked && !on ? " disabled" : "") + '><span>' + esc(t("sm." + m)) + '</span></button>';
      }).join("") + '</div><p class="sm-hint">' + esc(hint) + '</p></div>';
  }

  // The Cloud API sender: its name (either script) and its number (always left to right), so Arabic text never
  // reorders the digits.
  function cloudName() {
    var c = (sm.store && sm.store.cloud) || {};
    return (c.verifiedName ? '<bdi>' + esc(c.verifiedName) + '</bdi>' : "") + (c.verifiedName && c.displayNumber ? " · " : "") + (c.displayNumber ? '<span dir="ltr">' + esc(c.displayNumber) + '</span>' : "");
  }

  function fromHtml() {
    var text = sm.method === "assisted" ? esc(t("sm.fromAssisted"))
      : cloudReady() ? esc(t("sm.fromCloud", { name: "\u0001" })).replace("\u0001", cloudName()) : esc(t("sm.fromCloudNone"));
    return '<div class="audience-row"><span>' + esc(t("sm.way")) + '</span><strong>' + text + '</strong></div>';
  }

  function firstMessage(ctx) {
    var texts = (ctx && ctx.messages) || [];
    for (var i = 0; i < texts.length; i++) if (String(texts[i] || "").trim()) return { text: String(texts[i]).trim(), index: i };
    return { text: "", index: 0 };
  }

  function payloadFor(ctx) {
    var message = firstMessage(ctx);
    var p = {
      mode: sm.method,
      audience: { source: "picker", recipients: ctx.recipients || { mode: "pick", lists: [], add: [], remove: [] } },
      confirm: sm.confirm,
      message: message.text,
      title: ctx.name || ""
    };
    if (sm.method === "cloud") {
      p.cloudKind = sm.cloudKind;
      p.templateName = sm.templateName.trim();
      p.templateLanguage = sm.templateLanguage.trim() || "ar";
      p.templateParameters = sm.templateParameters;
    }
    return p;
  }

  function schedulePreview(ctx) {
    if (!ctx.count) { sm.preview = null; sm.previewKey = ""; return; }
    var p = payloadFor(ctx);
    var key = JSON.stringify([p.audience, p.confirm, p.message, p.mode]);
    if (key === sm.previewKey) return;
    sm.previewKey = key;
    clearTimeout(sm.previewTimer);
    sm.previewBusy = true;
    sm.previewTimer = setTimeout(function () {
      bridge().send("store.preview", p, 60000).then(function (data) {
        if (sm.previewKey !== key) return;
        sm.previewBusy = false; sm.preview = data || null; redraw();
      }).catch(function (error) {
        if (sm.previewKey !== key) return;
        sm.previewBusy = false; sm.preview = { error: (ui().plainError ? ui().plainError(error && error.message) : String(error && error.message || "")) }; redraw();
      });
    }, 350);
  }

  function countsHtml() {
    if (sm.previewBusy) return '<div class="sm-counts" role="status"><span>' + esc(t("sm.checking")) + '</span></div>';
    var p = sm.preview;
    if (!p) return "";
    if (p.error) return '<div class="notice warning">' + icon("alert") + '<span>' + esc(p.error) + '</span></div>';
    var parts = ['<strong>' + esc(t("sm.counts.send", { count: num(p.send || 0) })) + '</strong>'];
    [["optedOut", p.optedOut], ["noConsent", sm.confirm ? 0 : p.noConsent], ["recent", p.recent], ["invalid", p.invalid], ["duplicates", p.duplicates]].forEach(function (pair) {
      if (pair[1]) parts.push('<span>' + esc(t("sm.counts." + pair[0], { count: num(pair[1]) })) + '</span>');
    });
    return '<div class="sm-counts" role="status">' + parts.join("") + '</div>';
  }

  function seg(field, value, label) {
    var on = sm[field] === value;
    return '<button type="button" role="radio" aria-checked="' + on + '" class="' + (on ? "active" : "") + '" data-action="sm-seg" data-field="' + field + '" data-value="' + value + '">' + esc(label) + '</button>';
  }

  function templateFields() {
    var list = Array.isArray(sm.templates) ? sm.templates.filter(function (x) { return String(x.status || "").toUpperCase() === "APPROVED"; }) : null;
    var pick = list && list.length ? '<label class="field"><span>' + esc(t("sm.tplPick")) + '</span><select class="select" id="sm-tpl-pick"><option value=""></option>' +
      list.map(function (x, i) { return '<option value="' + i + '"' + (x.name === sm.templateName && x.language === sm.templateLanguage ? " selected" : "") + '>' + esc(x.name + " · " + x.language) + '</option>'; }).join("") + '</select></label>' : "";
    return '<div class="sm-row"><label class="field"><span>' + esc(t("sm.tplName")) + '</span><input type="text" id="sm-tpl-name" dir="ltr" maxlength="512" value="' + esc(sm.templateName) + '"></label>' +
      '<label class="field" style="flex:0 1 84px"><span>' + esc(t("sm.tplLang")) + '</span><input type="text" id="sm-tpl-lang" dir="ltr" maxlength="15" value="' + esc(sm.templateLanguage) + '"></label></div>' +
      '<button type="button" class="button ghost small" data-action="sm-tpl-load">' + icon("refresh") + esc(t("sm.tplLoad")) + '</button>' + pick +
      '<label class="field"><span>' + esc(t("sm.tplParams")) + '</span><textarea id="sm-tpl-params" rows="2" dir="auto" placeholder="' + esc(t("sm.tplParamsHint")) + '">' + esc(sm.templateParameters) + '</textarea></label>';
  }

  // Column 3 of Send for the two official ways: either the open send, or what is needed to start one.
  function goHtml(ctx) {
    if (!sm.store) { load(false); return '<div class="sm-box"><div class="sm-counts">' + esc(t("sm.checking")) + '</div></div>'; }
    var s = session();
    if (s && (isOpen(s) || s.status === "finished" || s.status === "stopped")) return runHtml(s);
    if (sm.method === "cloud" && !cloudReady()) {
      return '<div class="sm-box"><div class="notice warning">' + icon("alert") + '<span>' + esc(t("sm.setupNeed")) + '</span></div>' +
        '<button type="button" class="button primary" data-action="sm-setup">' + icon("plug") + esc(t("sm.setup")) + '</button></div>';
    }
    schedulePreview(ctx);
    var message = firstMessage(ctx);
    var template = sm.method === "cloud" && sm.cloudKind === "template";
    var needsConfirm = !!(sm.preview && sm.preview.noConsent && !sm.confirm);
    var send = sm.preview && !sm.preview.error ? Number(sm.confirm ? sm.preview.withConfirmation : sm.preview.send) || 0 : 0;
    var blocked = qrRunning() ? t("sm.busy")
      : !ctx.count ? t(ctx.source === "paste" ? "ui2.paste.need" : "launch.needRecipients")
      : (!template && !message.text) ? t("launch.needMessage")
      : (template && !sm.templateName.trim()) ? t("sm.tplName")
      : (!send && needsConfirm) ? t("sm.confirmNeed") : "";
    var notes = [];
    if (!template && ctx.hasExtras) notes.push(t("sm.attachNote"));
    if (!template && ctx.stopLine) notes.push(t("sm.stopLine"));
    if (sm.method === "cloud" && !template) notes.push(t("sm.textNote"));
    var kind = sm.method === "cloud" ? '<div class="launch-section"><span class="launch-label">' + esc(t("sm.kind")) + '</span><div class="segmented sm-methods" role="radiogroup" aria-label="' + esc(t("sm.kind")) + '">' +
      seg("cloudKind", "text", t("sm.kindText")) + seg("cloudKind", "template", t("sm.kindTemplate")) + '</div></div>' : "";
    var label = t(sm.method === "cloud" ? "sm.startCloud" : "sm.startAssisted", { count: num(send || ctx.count || 0) });
    return '<div class="sm-box">' + kind + (template ? templateFields() : "") +
      '<label class="check-row"><input type="checkbox" id="sm-confirm"' + (sm.confirm ? " checked" : "") + '><span><strong>' + esc(t("sm.confirm")) + '</strong></span></label>' +
      countsHtml() +
      (notes.length ? '<p class="sm-hint">' + notes.map(esc).join("<br>") + '</p>' : "") +
      (blocked ? '<div class="notice warning">' + icon("alert") + '<span>' + esc(blocked) + '</span></div>' : "") +
      '<div class="launch-go"><button type="button" class="button primary large" data-action="sm-start"' + (blocked || sm.busy || !send ? " disabled" : "") + '>' + icon("send") + esc(label) + '</button></div></div>';
  }

  function runHtml(s) {
    var total = Number(s.total) || 0;
    var done = (Number(s.sent) || 0) + (Number(s.failed) || 0) + (Number(s.skipped) || 0) + (Number(s.optedOut) || 0);
    var pct = total ? Math.round(done * 100 / total) : 0;
    var modeName = t(s.mode === "cloud" ? "sm.cloud" : "sm.assisted");
    var status = t("sm.run." + (["running", "paused", "limit", "finished", "stopped"].indexOf(s.status) >= 0 ? s.status : "running"));
    var head = '<div class="sm-row"><strong>' + esc(t("sm.run.title", { mode: modeName })) + '</strong><span class="badge default">' + esc(status) + '</span></div>' +
      '<div class="sm-progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="' + pct + '"><span style="width:' + pct + '%"></span></div>' +
      '<div class="sm-counts">' + esc(t("sm.run.counts", { sent: num(s.sent || 0), left: num(s.pending || 0), failed: num(s.failed || 0), skipped: num((s.skipped || 0) + (s.optedOut || 0)) })) + '</div>' +
      (s.problem ? '<div class="notice warning">' + icon("alert") + '<span>' + esc(s.problem) + '</span></div>' : "");
    var body = "";
    if (s.status === "finished" || s.status === "stopped") {
      body = '<div class="sm-actions"><button type="button" class="button primary" data-action="sm-close">' + icon("check") + esc(t("sm.run.close")) + '</button></div>';
    } else if (s.mode === "assisted") {
      var c = s.current;
      var person = c ? '<div class="sm-person"><strong dir="auto">' + esc(c.name || "") + ' <span class="muted" dir="ltr">+' + esc(c.phone) + '</span></strong><div class="sm-msg" dir="auto">' + esc(c.message || "") + '</div></div>' : "";
      body = person + '<div class="sm-actions">' +
        '<button type="button" class="button primary" data-action="sm-open">' + icon("message") + esc(t(c && c.status === "opened" ? "sm.run.reopen" : "sm.run.open")) + '</button>' +
        '<button type="button" class="button secondary" data-action="sm-mark" data-status="sent"' + (c && c.status === "opened" ? "" : " disabled") + '>' + icon("check") + esc(t("sm.run.sent")) + '</button></div>' +
        '<div class="sm-actions"><button type="button" class="button ghost small" data-action="sm-mark" data-status="skipped">' + esc(t("sm.run.skip")) + '</button>' +
        '<button type="button" class="button ghost small" data-action="sm-mark" data-status="optout">' + esc(t("sm.run.optout")) + '</button>' +
        '<button type="button" class="button ghost small danger-text" data-action="sm-stop">' + esc(t("sm.run.stop")) + '</button></div>';
    } else {
      body = '<div class="sm-actions">' + (s.status === "running" ? "" : '<button type="button" class="button primary" data-action="sm-resume">' + icon("play") + esc(t("sm.run.continue")) + '</button>') +
        '<button type="button" class="button secondary danger-text" data-action="sm-stop">' + icon("x") + esc(t("sm.run.stop")) + '</button></div>';
    }
    return '<div class="sm-box" role="status">' + head + body + '</div>';
  }

  function afterSession(data) {
    if (!sm.store) sm.store = {};
    if (data && data.session !== undefined) sm.store.session = data.session;
    redrawAll();
  }

  function act(promise) {
    sm.busy = true;
    redraw();
    return promise.then(function (data) { sm.busy = false; return data; }, function (error) { sm.busy = false; redraw(); fail(error); throw error; });
  }

  var actions = {
    "sm-method": function (el) { setMethod(el.getAttribute("data-value")); },
    "sm-seg": function (el) { sm[el.getAttribute("data-field")] = el.getAttribute("data-value"); sm.previewKey = ""; redraw(); },
    "sm-setup": function () { var u = ui(); if (u.openSettingsTab) u.openSettingsTab("integrations"); else if (u.navigate) u.navigate("settings"); },
    "sm-start": function () {
      var ctx = ui().launchContext ? ui().launchContext() : null;
      if (!ctx || sm.busy) return;
      act(bridge().send("store.session.start", payloadFor(ctx), 120000)).then(function (data) {
        var u = ui(); if (u.toast) u.toast(t("sm.started"), "success");
        if (u.logActivity) u.logActivity("campaignLaunched");
        sm.preview = null; sm.previewKey = "";
        afterSession(data);
      }).catch(function () { });
    },
    "sm-open": function () {
      var s = session(); if (!s) return;
      act(bridge().send("store.session.open", { index: s.index })).then(function (data) {
        if (data && data.gated) { var u = ui(); if (u.toast) u.toast(t("sm.run.gated", { detail: data.detail || "" }), "info"); }
        afterSession(data);
      }).catch(function () { });
    },
    "sm-mark": function (el) {
      var s = session(); if (!s) return;
      act(bridge().send("store.session.mark", { index: s.index, status: el.getAttribute("data-status") })).then(afterSession).catch(function () { });
    },
    "sm-resume": function () { act(bridge().send("store.session.resume", {})).then(afterSession).catch(function () { }); },
    "sm-stop": function () {
      var u = ui();
      var go = function () { act(bridge().send("store.session.stop", {})).then(function () { load(true); }).catch(function () { }); };
      if (u.confirmAction) u.confirmAction(t("sm.run.stop"), t("sm.run.stopConfirm"), t("sm.run.stop"), go); else go();
    },
    "sm-close": function () { act(bridge().send("store.session.close", {})).then(function () { sm.store.session = null; load(true); redrawAll(); }).catch(function () { }); },
    "sm-tpl-load": function () {
      act(bridge().send("store.cloud.templates", {}, 60000)).then(function (data) { sm.templates = (data && data.templates) || []; redraw(); }).catch(function () { });
    },
    "sm-cloud-save": function () {
      var v = function (id) { var el = document.getElementById(id); return el ? el.value.trim() : ""; };
      sm.cloudBusy = true; redrawAll();
      bridge().send("store.cloud.save", { phoneNumberId: v("sm-cloud-phone"), businessAccountId: v("sm-cloud-business"), token: v("sm-cloud-token"), apiVersion: v("sm-cloud-version") }, 60000).then(function () {
        sm.cloudBusy = false; var u = ui(); if (u.toast) u.toast(t("sm.cloud.saved"), "success"); load(true);
      }).catch(function (error) { sm.cloudBusy = false; redrawAll(); fail(error); });
    },
    "sm-cloud-clear": function () {
      bridge().send("store.cloud.clear", {}).then(function () { load(true); }).catch(fail);
    }
  };
  YAJES.toolActions = YAJES.toolActions || {};
  Object.keys(actions).forEach(function (name) { YAJES.toolActions[name] = actions[name]; });

  function onInput(event) {
    var target = event.target;
    if (!target || !target.id || target.id.indexOf("sm-") !== 0) return;
    switch (target.id) {
      case "sm-confirm": sm.confirm = target.checked; redraw(); break;
      case "sm-tpl-name": sm.templateName = target.value; if (event.type === "change") redraw(); break;
      case "sm-tpl-lang": sm.templateLanguage = target.value; break;
      case "sm-tpl-params": sm.templateParameters = target.value; break;
      case "sm-tpl-pick": {
        var list = (sm.templates || []).filter(function (x) { return String(x.status || "").toUpperCase() === "APPROVED"; });
        var pick = list[Number(target.value)];
        if (pick) { sm.templateName = pick.name; sm.templateLanguage = pick.language || sm.templateLanguage; redraw(); }
        break;
      }
      case "sm-open-in":
        if (event.type === "change") bridge().send("store.settings.save", { openIn: target.value === "web" ? "web" : "app" }).then(function () { load(true); }).catch(fail);
        break;
    }
  }
  document.addEventListener("input", onInput);
  document.addEventListener("change", onInput);

  // Settings > Connections: the Cloud API credentials (store.cloud.save checks them with Meta before saving).
  function cloudCardHtml() {
    if (!sm.store) { load(false); }
    var c = (sm.store && sm.store.cloud) || {};
    var settings = (sm.store && sm.store.settings) || {};
    var status = c.configured
      ? '<span class="sm-status"><span class="badge default">' + esc(t("sm.cloud.connected", { name: "\u0001" })).replace("\u0001", cloudName()) + '</span></span>'
      : '<span class="sm-status"><span class="badge default">' + esc(t("sm.cloud.notConnected")) + '</span></span>';
    var field = function (id, label, value, type, placeholder) {
      return '<label class="field"><span>' + esc(label) + '</span><input id="' + id + '" type="' + (type || "text") + '" dir="ltr" autocomplete="off" spellcheck="false" value="' + esc(value || "") + '"' + (placeholder ? ' placeholder="' + esc(placeholder) + '"' : "") + '></label>';
    };
    return '<section class="card settings-card" id="sm-cloud-card"><div class="card-header"><div><h2>' + esc(t("sm.cloud.title")) + '</h2></div><div class="card-actions">' + status + '</div></div><div class="card-body">' +
      '<p class="sm-hint" style="margin-top:0">' + esc(t("sm.cloud.desc")) + '</p>' +
      '<div class="sm-cloud-grid">' +
      field("sm-cloud-phone", t("sm.cloud.phoneId"), c.phoneNumberId, "text", "1234567890") +
      field("sm-cloud-business", t("sm.cloud.businessId"), c.businessAccountId, "text", "") +
      field("sm-cloud-token", t("sm.cloud.token"), "", "password", c.hasToken ? t("sm.cloud.tokenKept") : "") +
      field("sm-cloud-version", t("sm.cloud.version"), c.apiVersion || "v27.0", "text", "v27.0") +
      '</div><div class="sm-actions sm-inline mt-12"><button type="button" class="button primary small" data-action="sm-cloud-save"' + (sm.cloudBusy ? " disabled" : "") + '>' + icon("check") + esc(t("sm.cloud.save")) + '</button>' +
      (c.configured ? '<button type="button" class="button ghost small danger-text" data-action="sm-cloud-clear">' + icon("trash") + esc(t("sm.cloud.clear")) + '</button>' : "") + '</div>' +
      '<div class="setting-row mt-12"><div class="setting-copy"><strong>' + esc(t("sm.openIn")) + '</strong></div><div class="setting-control"><select class="select" id="sm-open-in" aria-label="' + esc(t("sm.openIn")) + '">' +
      '<option value="app"' + (settings.openIn !== "web" ? " selected" : "") + '>' + esc(t("sm.openInApp")) + '</option><option value="web"' + (settings.openIn === "web" ? " selected" : "") + '>' + esc(t("sm.openInWeb")) + '</option></select></div></div>' +
      '</div></section>';
  }

  YAJES.sendMethods = {
    method: function () { return sm.method; },
    isOfficial: function () { return sm.method === "assisted" || sm.method === "cloud"; },
    officialOpen: function () { return isOpen(session()); },
    selectorHtml: selectorHtml,
    fromHtml: fromHtml,
    goHtml: goHtml,
    cloudCardHtml: cloudCardHtml,
    load: load
  };
})();
