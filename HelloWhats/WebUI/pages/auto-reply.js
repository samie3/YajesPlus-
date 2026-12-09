(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "autoReply.title": "Auto reply",
    "autoReply.subtitle": "Reply automatically to incoming WhatsApp messages using the rules saved by the bot.",
    "autoReply.add": "Add rule",
    "autoReply.editTitle": "Edit rule",
    "autoReply.addTitle": "New rule",
    "autoReply.sender": "When the contact sends",
    "autoReply.type": "Trigger type",
    "autoReply.message": "Reply message",
    "autoReply.messageHint": "Only the first reply message is edited here.",
    "autoReply.moreMessages": "This rule has {count} reply messages. Editing here updates the first one and keeps the rest.",
    "autoReply.fallback": "Use as fallback",
    "autoReply.fallbackHint": "Replies when no other rule matches.",
    "autoReply.fallbackName": "Fallback",
    "autoReply.trigger": "Trigger",
    "autoReply.replies": "Reply",
    "autoReply.active": "Active",
    "autoReply.enabled": "Enabled",
    "autoReply.disabled": "Disabled",
    "autoReply.actions": "Actions",
    "autoReply.edit": "Edit",
    "autoReply.delete": "Delete",
    "autoReply.deleteTitle": "Delete rule?",
    "autoReply.deleteBody": "Delete \"{name}\"? This cannot be undone.",
    "autoReply.deleted": "Rule deleted",
    "autoReply.saved": "Rule saved",
    "autoReply.toggledOn": "Rule enabled",
    "autoReply.toggledOff": "Rule disabled",
    "autoReply.empty": "No auto reply rules yet",
    "autoReply.emptyBody": "Add a rule to reply automatically when a contact writes to you.",
    "autoReply.noMessage": "No reply message",
    "autoReply.loading": "Loading rules…",
    "autoReply.statRules": "Rules",
    "autoReply.statActive": "Enabled",
    "autoReply.statFallback": "Fallback",
    "autoReply.statMessages": "Reply messages",
    "autoReply.file": "Rules file",
    "autoReply.loadFailed": "The rules could not be loaded.",
    "autoReply.senderRequired": "Enter the text the contact sends.",
    "autoReply.messageRequired": "Add the reply message.",
    "autoReply.note": "Enabled state is saved with each rule. Restart the bot after changing rules.",
    "autoReply.type.Exact": "Exact match",
    "autoReply.type.Contains": "Contains",
    "autoReply.type.StartFrom": "Starts with",
    "autoReply.type.EndsWith": "Ends with",
    "autoReply.type.Fallback": "Fallback"
  });

  YAJES.i18n.add("ar", {
    "autoReply.title": "الرد التلقائي",
    "autoReply.subtitle": "رد تلقائيًا على رسائل واتساب الواردة باستخدام القواعد المحفوظة في البوت.",
    "autoReply.add": "إضافة قاعدة",
    "autoReply.editTitle": "تعديل القاعدة",
    "autoReply.addTitle": "قاعدة جديدة",
    "autoReply.sender": "عندما ترسل جهة الاتصال",
    "autoReply.type": "نوع التشغيل",
    "autoReply.message": "رسالة الرد",
    "autoReply.messageHint": "يتم تعديل أول رسالة رد فقط من هنا.",
    "autoReply.moreMessages": "تحتوي هذه القاعدة على {count} رسائل رد. التعديل هنا يحدّث الأولى ويحتفظ بالباقي.",
    "autoReply.fallback": "استخدامها كرد احتياطي",
    "autoReply.fallbackHint": "يرد عندما لا تتطابق أي قاعدة أخرى.",
    "autoReply.fallbackName": "احتياطي",
    "autoReply.trigger": "المشغّل",
    "autoReply.replies": "الرد",
    "autoReply.active": "مفعّلة",
    "autoReply.enabled": "مفعّلة",
    "autoReply.disabled": "معطّلة",
    "autoReply.actions": "الإجراءات",
    "autoReply.edit": "تعديل",
    "autoReply.delete": "حذف",
    "autoReply.deleteTitle": "حذف القاعدة؟",
    "autoReply.deleteBody": "هل تريد حذف \"{name}\"؟ لا يمكن التراجع عن ذلك.",
    "autoReply.deleted": "تم حذف القاعدة",
    "autoReply.saved": "تم حفظ القاعدة",
    "autoReply.toggledOn": "تم تفعيل القاعدة",
    "autoReply.toggledOff": "تم تعطيل القاعدة",
    "autoReply.empty": "لا توجد قواعد رد تلقائي بعد",
    "autoReply.emptyBody": "أضف قاعدة للرد تلقائيًا عندما تراسلك جهة اتصال.",
    "autoReply.noMessage": "لا توجد رسالة رد",
    "autoReply.loading": "جارٍ تحميل القواعد…",
    "autoReply.statRules": "القواعد",
    "autoReply.statActive": "المفعّلة",
    "autoReply.statFallback": "الاحتياطية",
    "autoReply.statMessages": "رسائل الرد",
    "autoReply.file": "ملف القواعد",
    "autoReply.loadFailed": "تعذر تحميل القواعد.",
    "autoReply.senderRequired": "أدخل النص الذي ترسله جهة الاتصال.",
    "autoReply.messageRequired": "أضف رسالة الرد.",
    "autoReply.note": "تُحفظ حالة التفعيل مع كل قاعدة. أعد تشغيل البوت بعد تغيير القواعد.",
    "autoReply.type.Exact": "تطابق تام",
    "autoReply.type.Contains": "يحتوي على",
    "autoReply.type.StartFrom": "يبدأ بـ",
    "autoReply.type.EndsWith": "ينتهي بـ",
    "autoReply.type.Fallback": "احتياطي"
  });

  var STYLE_ID = "auto-reply-page-style";
  var TYPES = ["Exact", "Contains", "StartFrom", "EndsWith"];
  var state = { loaded: false, loading: false, rules: [], path: "", error: "" };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".ar-page .ar-reply{max-width:360px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".ar-page .ar-type{background:var(--surface-soft);color:var(--muted)}",
      ".ar-page .ar-type.fallback{background:#fef0c7;color:#93370d}",
      ".ar-page .ar-switch{position:relative;width:36px;height:20px;border-radius:999px;border:1px solid var(--line-strong);background:var(--surface-strong);padding:0;cursor:pointer;transition:background 140ms ease,border-color 140ms ease}",
      ".ar-page .ar-switch::after{content:'';position:absolute;top:2px;inset-inline-start:2px;width:14px;height:14px;border-radius:50%;background:#fff;box-shadow:0 1px 2px rgba(16,24,40,.25);transition:transform 140ms ease}",
      ".ar-page .ar-switch.on{background:var(--brand);border-color:var(--brand)}",
      ".ar-page .ar-switch.on::after{transform:translateX(16px)}",
      "html[dir=\"rtl\"] .ar-page .ar-switch.on::after{transform:translateX(-16px)}",
      ".ar-page .ar-actions{display:flex;gap:4px;justify-content:flex-end}",
      ".ar-page .ar-actions .button.icon-only{width:30px;min-height:30px}",
      ".ar-page .ar-actions .icon{width:14px;height:14px}",
      ".ar-page .ar-trigger{min-width:0}",
      ".ar-page .ar-trigger strong{display:block;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".ar-form .field textarea{width:100%;min-height:92px;resize:vertical;padding:9px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font:inherit;font-size:12.5px;outline:none}",
      ".ar-form .field textarea:focus{border-color:#9ed5c9;box-shadow:0 0 0 3px var(--brand-soft)}",
      ".ar-form .ar-check{display:flex;align-items:center;gap:8px;font-size:12.5px;color:var(--ink-soft);cursor:pointer}",
      ".ar-form .ar-check input{width:15px;height:15px;accent-color:var(--brand)}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function statHtml(key, value, iconName) {
    return '<div class="stat"><div class="stat-top"><span>' + esc(t(key)) + '</span><span class="stat-icon">' + icon(iconName) + '</span></div><div class="stat-value">' + ui.num(value) + "</div></div>";
  }

  function statsHtml() {
    var active = state.rules.filter(function (rule) { return rule.active; }).length;
    var fallback = state.rules.filter(function (rule) { return rule.fallback; }).length;
    var messages = state.rules.reduce(function (total, rule) { return total + (Number(rule.messageCount) || 0); }, 0);
    return '<div class="stat-grid">' +
      statHtml("autoReply.statRules", state.rules.length, "message") +
      statHtml("autoReply.statActive", active, "check") +
      statHtml("autoReply.statFallback", fallback, "layers") +
      statHtml("autoReply.statMessages", messages, "compose") +
      "</div>";
  }

  function typeLabel(type, fallback) {
    if (fallback) return t("autoReply.type.Fallback");
    var key = "autoReply.type." + type;
    var label = t(key);
    return label === key ? (type || "—") : label;
  }

  function rowHtml(rule) {
    var trigger = rule.fallback
      ? '<span class="badge ar-type fallback">' + esc(t("autoReply.fallbackName")) + "</span>"
      : '<div class="ar-trigger"><strong title="' + esc(rule.sender) + '">' + esc(rule.sender || "—") + "</strong></div>";
    var message = rule.message
      ? esc(rule.message)
      : '<span class="subtle">' + esc(t("autoReply.noMessage")) + "</span>";
    var extra = rule.messageCount > 1 ? ' <span class="badge proxy">+' + ui.num(rule.messageCount - 1) + "</span>" : "";
    var attachments = rule.attachments ? ' <span class="badge proxy">' + icon("folder") + ui.num(rule.attachments) + "</span>" : "";
    return "<tr>" +
      "<td>" + trigger + "</td>" +
      '<td><span class="badge ar-type' + (rule.fallback ? " fallback" : "") + '">' + esc(typeLabel(rule.type, rule.fallback)) + "</span></td>" +
      '<td><div class="ar-reply" title="' + esc(rule.message) + '">' + message + extra + attachments + "</div></td>" +
      '<td><button class="ar-switch' + (rule.active ? " on" : "") + '" role="switch" aria-checked="' + (rule.active ? "true" : "false") + '" title="' + esc(rule.active ? t("autoReply.enabled") : t("autoReply.disabled")) + '" data-action="auto-reply-toggle" data-index="' + rule.index + '"></button></td>' +
      '<td><div class="ar-actions">' +
        '<button class="button ghost small icon-only" data-action="auto-reply-edit" data-index="' + rule.index + '" title="' + esc(t("autoReply.edit")) + '" aria-label="' + esc(t("autoReply.edit")) + '">' + icon("compose") + "</button>" +
        '<button class="button danger small icon-only" data-action="auto-reply-delete" data-index="' + rule.index + '" title="' + esc(t("autoReply.delete")) + '" aria-label="' + esc(t("autoReply.delete")) + '">' + icon("trash") + "</button>" +
      "</div></td>" +
    "</tr>";
  }

  function tableHtml() {
    return '<div class="table-wrap"><table>' +
      '<colgroup><col style="width:24%"><col style="width:16%"><col><col style="width:76px"><col style="width:110px"></colgroup>' +
      "<thead><tr>" +
        "<th>" + esc(t("autoReply.trigger")) + "</th>" +
        "<th>" + esc(t("autoReply.type")) + "</th>" +
        "<th>" + esc(t("autoReply.replies")) + "</th>" +
        "<th>" + esc(t("autoReply.active")) + "</th>" +
        '<th class="align-end">' + esc(t("autoReply.actions")) + "</th>" +
      "</tr></thead><tbody>" + state.rules.map(rowHtml).join("") + "</tbody></table></div>";
  }

  function contentHtml() {
    if (state.error) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.loaded) {
      return '<div class="card"><div class="empty-state"><div class="empty-icon">' + icon("refresh") + "</div><p>" + esc(t("autoReply.loading")) + "</p></div></div>";
    }
    if (!state.rules.length) {
      return '<div class="card">' + ui.emptyState("message", t("autoReply.empty"), t("autoReply.emptyBody"),
        '<button class="button primary" data-action="auto-reply-add">' + icon("plus") + esc(t("autoReply.add")) + "</button>") + "</div>";
    }
    return tableHtml();
  }

  function pageHtml() {
    return '<div class="page ar-page">' +
      ui.header("autoReply.title", "autoReply.subtitle",
        '<button class="button secondary" data-action="auto-reply-refresh">' + icon("refresh") + esc(t("common.refresh")) + "</button>" +
        '<button class="button primary" data-action="auto-reply-add">' + icon("plus") + esc(t("autoReply.add")) + "</button>") +
      '<div id="ar-stats">' + statsHtml() + "</div>" +
      '<div id="ar-content">' + contentHtml() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("autoReply.note")) + "</p>" +
      '<p class="muted text-xs mt-8" id="ar-path">' + esc(t("autoReply.file")) + ': <span class="mono">' + esc(state.path || "…") + "</span></p>" +
    "</div>";
  }

  function paint() {
    var stats = document.getElementById("ar-stats");
    if (stats) stats.innerHTML = statsHtml();
    var content = document.getElementById("ar-content");
    if (content) content.innerHTML = contentHtml();
    var path = document.getElementById("ar-path");
    if (path) path.innerHTML = esc(t("autoReply.file")) + ': <span class="mono">' + esc(state.path || "…") + "</span>";
  }

  function reload(force) {
    if (state.loading) return;
    if (state.loaded && !force) return;
    state.loading = true;
    ui.bridge.send("auto-reply.list", {}).then(function (data) {
      state.rules = data && Array.isArray(data.rules) ? data.rules : [];
      state.path = (data && data.path) || "";
      state.loaded = true;
      state.error = "";
    }).catch(function (error) {
      state.loaded = true;
      state.error = error.message || t("autoReply.loadFailed");
    }).finally(function () {
      state.loading = false;
      if (currentRoute() === "auto-reply") paint();
    });
  }

  function openEditor(index) {
    var rule = index >= 0 && index < state.rules.length ? state.rules[index] : null;
    var body = ui.showModal(rule ? t("autoReply.editTitle") : t("autoReply.addTitle"), "", [
      { label: t("common.cancel") },
      { label: t("common.save"), kind: "primary", onClick: function (element) { return saveEditor(index, element); } }
    ]);
    body.innerHTML = editorHtml(rule);
    var fallback = body.querySelector("#ar-fallback");
    var sender = body.querySelector("#ar-sender");
    if (fallback && sender) {
      fallback.addEventListener("change", function () {
        sender.disabled = fallback.checked;
        if (fallback.checked) sender.value = "";
      });
    }
    if (sender && !sender.disabled) sender.focus();
  }

  function editorHtml(rule) {
    var fallback = !!(rule && rule.fallback);
    var sender = rule && !rule.fallback ? rule.sender : "";
    var type = rule && rule.type ? rule.type : "Exact";
    var message = rule ? rule.message : "";
    var options = TYPES.map(function (item) {
      return '<option value="' + item + '"' + (item === type ? " selected" : "") + ">" + esc(t("autoReply.type." + item)) + "</option>";
    }).join("");
    return '<div class="ar-form">' +
      '<div class="field-grid">' +
        '<label class="field"><span>' + esc(t("autoReply.sender")) + '</span><input id="ar-sender" type="text" maxlength="50" value="' + esc(sender) + '"' + (fallback ? " disabled" : "") + "></label>" +
        '<label class="field"><span>' + esc(t("autoReply.type")) + '</span><select id="ar-type">' + options + "</select></label>" +
      "</div>" +
      '<label class="field mt-12"><span>' + esc(t("autoReply.message")) + '</span><textarea id="ar-message" rows="4">' + esc(message) + "</textarea></label>" +
      '<p class="muted text-xs">' + esc(t("autoReply.messageHint")) + "</p>" +
      '<label class="ar-check mt-12"><input id="ar-fallback" type="checkbox"' + (fallback ? " checked" : "") + "><span>" + esc(t("autoReply.fallback")) + "</span></label>" +
      '<p class="muted text-xs">' + esc(t("autoReply.fallbackHint")) + "</p>" +
      (rule && rule.messageCount > 1 ? '<div class="notice mt-12">' + icon("info") + "<span>" + esc(t("autoReply.moreMessages", { count: ui.num(rule.messageCount) })) + "</span></div>" : "") +
    "</div>";
  }

  function saveEditor(index, body) {
    var senderInput = body.querySelector("#ar-sender");
    var typeInput = body.querySelector("#ar-type");
    var messageInput = body.querySelector("#ar-message");
    var fallbackInput = body.querySelector("#ar-fallback");
    var fallback = !!(fallbackInput && fallbackInput.checked);
    var sender = senderInput ? senderInput.value.trim() : "";
    var message = messageInput ? messageInput.value : "";
    var existing = index >= 0 ? state.rules[index] : null;
    if (!fallback && !sender) {
      ui.toast(t("autoReply.senderRequired"), "warning");
      if (senderInput) senderInput.focus();
      return false;
    }
    if (!existing && !message.trim()) {
      ui.toast(t("autoReply.messageRequired"), "warning");
      if (messageInput) messageInput.focus();
      return false;
    }
    var payload = {
      sender: sender,
      type: typeInput ? typeInput.value : "Exact",
      message: message,
      fallback: fallback
    };
    if (index >= 0) payload.index = index;
    ui.bridge.send("auto-reply.save", payload).then(function () {
      ui.closeModal();
      ui.toast(t("autoReply.saved"), "success");
      reload(true);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
    return false;
  }

  function toggle(index) {
    var rule = state.rules[index];
    if (!rule) return;
    ui.bridge.send("auto-reply.toggle", { index: index, active: !rule.active }).then(function (data) {
      rule.active = !!(data && data.active);
      ui.toast(rule.active ? t("autoReply.toggledOn") : t("autoReply.toggledOff"), "success");
      paint();
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function confirmDelete(index) {
    var rule = state.rules[index];
    if (!rule) return;
    var label = rule.fallback ? t("autoReply.fallbackName") : (rule.sender || "—");
    ui.showModal(t("autoReply.deleteTitle"), t("autoReply.deleteBody", { name: label }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("auto-reply.delete", { index: index }).then(function () {
            ui.closeModal();
            ui.toast(t("autoReply.deleted"), "success");
            reload(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
  }

  injectStyle();

  YAJES.registerToolPage("auto-reply", {
    titleKey: "autoReply.title",
    render: pageHtml,
    bind: function () {
      reload(false);
    },
    actions: {
      "auto-reply-refresh": function () { reload(true); },
      "auto-reply-add": function () { openEditor(-1); },
      "auto-reply-edit": function (element) { openEditor(Number(element.getAttribute("data-index"))); },
      "auto-reply-toggle": function (element) { toggle(Number(element.getAttribute("data-index"))); },
      "auto-reply-delete": function (element) { confirmDelete(Number(element.getAttribute("data-index"))); }
    }
  });
})();
