(function () {
  "use strict";
  if (!window.YAJES || !window.YAJES.registerToolPage || !window.YAJES.ui) return;
  const ui = window.YAJES.ui;
  const { t, esc, icon, header, toast, bridge, render } = ui;

  window.YAJES.i18n.add("en", {
    "safety.title": "Safety Center",
    "safety.subtitle": "One place to pause automation, protect your number and review recent sends.",
    "safety.statusTitle": "Automation status",
    "safety.running": "Running normally",
    "safety.paused": "All automation is paused",
    "safety.runningBody": "Schedulers and auto-replies may send according to your limits.",
    "safety.pausedBody": "No campaign, broadcast, status or auto-reply will be sent until you resume.",
    "safety.pause": "Pause all automation",
    "safety.resume": "Resume automation",
    "safety.settingsTitle": "Sending limits",
    "safety.settingsBody": "These limits apply to every tool that sends messages.",
    "safety.cooldown": "14-day send cooldown",
    "safety.cooldownDesc": "Skip any number that received a message recently. Recommended for marketing lists.",
    "safety.cooldownDays": "Cooldown days",
    "safety.dailyCap": "Daily message cap",
    "safety.save": "Save limits",
    "safety.saved": "Safety limits saved.",
    "safety.activityTitle": "Today's activity",
    "safety.sentToday": "Sent today",
    "safety.uniqueNumbers": "Numbers in history",
    "safety.lastSent": "Last send",
    "safety.recentTitle": "Recent sends",
    "safety.recentBody": "The ledger used by the cooldown. Clear it only if you want to message these numbers again.",
    "safety.search": "Search number or name",
    "safety.number": "Number",
    "safety.name": "Name",
    "safety.count": "Messages",
    "safety.when": "Last sent",
    "safety.export": "Export CSV",
    "safety.clear": "Clear history",
    "safety.clearTitle": "Clear the send history?",
    "safety.clearBody": "This removes the cooldown ledger. Numbers become available for sending again.",
    "safety.cleared": "Send history cleared.",
    "safety.empty": "No sends recorded yet.",
    "safety.refresh": "Refresh",
    "safety.howTitle": "How safety works",
    "safety.howBody": "Pause stops every scheduler immediately. The cooldown skips recently messaged numbers. The daily cap stops bulk sends for the rest of the day.",
    "safety.file": "Data file",
    "safety.never": "Never",
    "safety.pausedBadge": "Paused",
    "safety.runningBadge": "Active"
  });

  window.YAJES.i18n.add("ar", {
    "safety.title": "مركز الأمان",
    "safety.subtitle": "مكان واحد لإيقاف الأتمتة وحماية رقمك ومراجعة آخر الإرسالات.",
    "safety.statusTitle": "حالة الأتمتة",
    "safety.running": "تعمل بشكل طبيعي",
    "safety.paused": "كل الأتمتة متوقفة",
    "safety.runningBody": "قد ترسل الجدولة والردود التلقائية وفق حدودك.",
    "safety.pausedBody": "لن تُرسل أي حملة أو بث أو حالة أو رد تلقائي حتى تستأنف.",
    "safety.pause": "إيقاف كل الأتمتة",
    "safety.resume": "استئناف الأتمتة",
    "safety.settingsTitle": "حدود الإرسال",
    "safety.settingsBody": "تنطبق هذه الحدود على كل أداة ترسل رسائل.",
    "safety.cooldown": "تهدئة الإرسال 14 يومًا",
    "safety.cooldownDesc": "تجاوز أي رقم استلم رسالة مؤخرًا. موصى به لقوائم التسويق.",
    "safety.cooldownDays": "أيام التهدئة",
    "safety.dailyCap": "الحد اليومي للرسائل",
    "safety.save": "حفظ الحدود",
    "safety.saved": "تم حفظ حدود الأمان.",
    "safety.activityTitle": "نشاط اليوم",
    "safety.sentToday": "أُرسل اليوم",
    "safety.uniqueNumbers": "أرقام في السجل",
    "safety.lastSent": "آخر إرسال",
    "safety.recentTitle": "آخر الإرسالات",
    "safety.recentBody": "السجل الذي تستخدمه التهدئة. امسحه فقط إذا أردت مراسلة هذه الأرقام مجددًا.",
    "safety.search": "ابحث بالرقم أو الاسم",
    "safety.number": "الرقم",
    "safety.name": "الاسم",
    "safety.count": "الرسائل",
    "safety.when": "آخر إرسال",
    "safety.export": "تصدير CSV",
    "safety.clear": "مسح السجل",
    "safety.clearTitle": "مسح سجل الإرسال؟",
    "safety.clearBody": "سيؤدي هذا إلى إزالة سجل التهدئة، وتصبح الأرقام متاحة للإرسال مرة أخرى.",
    "safety.cleared": "تم مسح سجل الإرسال.",
    "safety.empty": "لا توجد إرسالات مسجلة بعد.",
    "safety.refresh": "تحديث",
    "safety.howTitle": "كيف يعمل الأمان",
    "safety.howBody": "الإيقاف يوقف كل الجدولة فورًا. التهدئة تتجاوز الأرقام التي تمت مراسلتها مؤخرًا. الحد اليومي يوقف الإرسال الجماعي لبقية اليوم.",
    "safety.file": "ملف البيانات",
    "safety.never": "أبدًا",
    "safety.pausedBadge": "متوقف",
    "safety.runningBadge": "نشط"
  });

  const state = { snapshot: null, busy: false, query: "", poll: null };

  function load() {
    bridge.send("safety.state", {}).then(function (data) {
      state.snapshot = data || {};
      render();
    }).catch(function (error) {
      toast(error.message || t("toast.error"), "error");
    });
  }

  function ensurePolling() {
    if (state.poll) return;
    state.poll = setInterval(function () {
      if ((location.hash || "").replace(/^#/, "") !== "safety") return;
      if (!state.busy) load();
    }, 4000);
  }

  function formatWhen(value) {
    if (!value) return t("safety.never");
    const date = new Date(value);
    if (isNaN(date.getTime())) return value;
    try {
      return date.toLocaleString(ui.state().language === "ar" ? "ar-SA" : "en-GB", { dateStyle: "medium", timeStyle: "short" });
    } catch (_) {
      return date.toLocaleString();
    }
  }

  function formatNumber(value) {
    const digits = String(value || "").replace(/[^0-9]/g, "");
    return digits ? "+" + digits : "—";
  }

  function recentRows() {
    const snapshot = state.snapshot || {};
    const query = state.query.trim().toLowerCase();
    const rows = (snapshot.recent || []).filter(function (row) {
      if (!query) return true;
      return [row.number, row.name].some(function (value) { return String(value || "").toLowerCase().indexOf(query) >= 0; });
    });
    if (!rows.length) {
      return '<tr><td colspan="4"><div class="empty-inline">' + esc(t("safety.empty")) + "</div></td></tr>";
    }
    return rows.map(function (row) {
      return "<tr>" +
        '<td><span class="mono num">' + esc(formatNumber(row.number)) + "</span></td>" +
        "<td>" + esc(row.name || "—") + "</td>" +
        '<td class="num">' + esc(String(row.count || 0)) + "</td>" +
        "<td>" + esc(formatWhen(row.lastSent)) + "</td>" +
        "</tr>";
    }).join("");
  }

  function page() {
    const snapshot = state.snapshot || {};
    const paused = snapshot.paused === true;
    const recent = snapshot.recent || [];
    return '<div class="page">' +
      header("safety.title", "safety.subtitle", '<button class="button ghost" data-route="tools">' + icon("arrow") + esc(t("nav.tools")) + "</button>") +
      '<div class="card pad mb-16" style="border-color:' + (paused ? "var(--warning)" : "var(--line)") + '">' +
        '<div class="section-head" style="margin-top:0"><div><h2>' + esc(t("safety.statusTitle")) + "</h2><p>" + esc(paused ? t("safety.pausedBody") : t("safety.runningBody")) + "</p></div>" +
        '<span class="badge ' + (paused ? "proxy" : "default") + '">' + esc(paused ? t("safety.pausedBadge") : t("safety.runningBadge")) + "</span></div>" +
        '<div class="toolbar"><div class="toolbar-left"><strong>' + esc(paused ? t("safety.paused") : t("safety.running")) + "</strong></div>" +
        '<div class="toolbar-right"><button class="button ' + (paused ? "primary" : "danger") + '" data-action="' + (paused ? "safety-resume" : "safety-pause") + '">' +
        icon(paused ? "check" : "alert") + esc(paused ? t("safety.resume") : t("safety.pause")) + "</button></div></div>" +
      "</div>" +
      '<div class="field-grid mb-16">' +
        '<div class="card pad">' +
          '<div class="section-head" style="margin-top:0"><div><h2>' + esc(t("safety.settingsTitle")) + "</h2><p>" + esc(t("safety.settingsBody")) + "</p></div></div>" +
          '<div class="setting-row"><div class="setting-copy"><strong>' + esc(t("safety.cooldown")) + "</strong><small>" + esc(t("safety.cooldownDesc")) + "</small></div>" +
          '<label class="switch"><input id="safety-cooldown-enabled" type="checkbox" ' + (snapshot.cooldownEnabled !== false ? "checked" : "") + "><span></span></label></div>" +
          '<div class="field-grid mt-12">' +
            '<label class="field"><span>' + esc(t("safety.cooldownDays")) + '</span><input id="safety-cooldown-days" type="number" min="0" max="365" value="' + esc(String(snapshot.cooldownDays == null ? 14 : snapshot.cooldownDays)) + '"></label>' +
            '<label class="field"><span>' + esc(t("safety.dailyCap")) + '</span><input id="safety-daily-cap" type="number" min="1" max="1000" value="' + esc(String(snapshot.dailyCap == null ? 80 : snapshot.dailyCap)) + '"></label>' +
          "</div>" +
          '<div class="toolbar-right mt-12"><button class="button primary" data-action="safety-save">' + esc(t("safety.save")) + "</button></div>" +
        "</div>" +
        '<div class="card pad">' +
          '<div class="section-head" style="margin-top:0"><div><h2>' + esc(t("safety.activityTitle")) + "</h2><p>" + esc(t("safety.howBody")) + "</p></div></div>" +
          '<div class="stat-grid" style="grid-template-columns:repeat(2,minmax(0,1fr))">' +
            '<div class="stat"><div class="stat-top"><span>' + esc(t("safety.sentToday")) + '</span><span class="stat-icon">' + icon("activity") + '</span></div><div class="stat-value">' + esc(String(snapshot.sentToday || 0)) + " / " + esc(String(snapshot.dailyCap || 80)) + "</div></div>" +
            '<div class="stat"><div class="stat-top"><span>' + esc(t("safety.uniqueNumbers")) + '</span><span class="stat-icon">' + icon("contacts") + '</span></div><div class="stat-value">' + esc(String(snapshot.uniqueNumbers || 0)) + "</div></div>" +
          "</div>" +
          '<dl class="kv mt-12"><dt>' + esc(t("safety.lastSent")) + "</dt><dd>" + esc(formatWhen(snapshot.lastSent)) + "</dd></dl>" +
          '<dl class="kv"><dt>' + esc(t("safety.file")) + '</dt><dd class="mono" style="direction:ltr;text-align:start">' + esc(snapshot.settingsPath || "safety.json") + "</dd></dl>" +
        "</div>" +
      "</div>" +
      '<div class="card pad">' +
        '<div class="section-head" style="margin-top:0"><div><h2>' + esc(t("safety.recentTitle")) + "</h2><p>" + esc(t("safety.recentBody")) + "</p></div>" +
        '<div class="toolbar-right"><button class="button secondary small" data-action="safety-export" ' + (recent.length ? "" : "disabled") + ">" + icon("download") + esc(t("safety.export")) + "</button>" +
        '<button class="button danger small" data-action="safety-clear" ' + (recent.length ? "" : "disabled") + ">" + icon("trash") + esc(t("safety.clear")) + "</button></div></div>" +
        '<div class="toolbar"><div class="toolbar-left" style="flex:1"><label class="search-field">' + icon("search") + '<input id="safety-search" type="search" value="' + esc(state.query) + '" placeholder="' + esc(t("safety.search")) + '" autocomplete="off"></label></div>' +
        '<div class="toolbar-right"><button class="button ghost small" data-action="safety-refresh">' + icon("refresh") + esc(t("safety.refresh")) + "</button></div></div>" +
        '<div class="table-wrap"><table><thead><tr><th>' + esc(t("safety.number")) + "</th><th>" + esc(t("safety.name")) + "</th><th>" + esc(t("safety.count")) + "</th><th>" + esc(t("safety.when")) + "</th></tr></thead>" +
        '<tbody id="safety-rows">' + recentRows() + "</tbody></table></div>" +
      "</div>" +
    "</div>";
  }

  window.YAJES.registerToolPage("safety", {
    titleKey: "safety.title",
    render: page,
    bind: function () {
      if (!state.snapshot) load();
      ensurePolling();
      const search = document.getElementById("safety-search");
      if (search) {
        search.addEventListener("input", function () {
          state.query = search.value;
          const rows = document.getElementById("safety-rows");
          if (rows) rows.innerHTML = recentRows();
        });
      }
    },
    actions: {
      "safety-refresh": function () { load(); },
      "safety-pause": function () {
        state.busy = true;
        bridge.send("safety.pause-all", {}).then(function (data) {
          state.snapshot = data || {};
          toast(t("safety.paused"), "info");
          render();
        }).catch(function (error) { toast(error.message || t("toast.error"), "error"); }).finally(function () { state.busy = false; });
      },
      "safety-resume": function () {
        state.busy = true;
        bridge.send("safety.resume-all", {}).then(function (data) {
          state.snapshot = data || {};
          toast(t("safety.running"), "success");
          render();
        }).catch(function (error) { toast(error.message || t("toast.error"), "error"); }).finally(function () { state.busy = false; });
      },
      "safety-save": function () {
        const enabled = document.getElementById("safety-cooldown-enabled");
        const days = document.getElementById("safety-cooldown-days");
        const cap = document.getElementById("safety-daily-cap");
        state.busy = true;
        bridge.send("safety.save", {
          cooldownEnabled: enabled ? enabled.checked : true,
          cooldownDays: days ? Math.max(0, Math.min(365, Number(days.value) || 0)) : 14,
          dailyCap: cap ? Math.max(1, Math.min(1000, Number(cap.value) || 80)) : 80
        }).then(function (data) {
          state.snapshot = data || {};
          toast(t("safety.saved"), "success");
          render();
        }).catch(function (error) { toast(error.message || t("toast.error"), "error"); }).finally(function () { state.busy = false; });
      },
      "safety-export": function () {
        bridge.send("safety.export", {}).then(function (data) {
          if (data && data.cancelled) return;
          toast((data && data.exported ? data.exported : 0) + " → " + (data && data.path ? data.path : ""), "success");
        }).catch(function (error) { toast(error.message || t("toast.error"), "error"); });
      },
      "safety-clear": function () {
        ui.showModal(t("safety.clearTitle"), t("safety.clearBody"), [
          { label: t("modal.cancel") },
          { label: t("modal.remove"), kind: "primary", onClick: function () {
            bridge.send("safety.clear-history", {}).then(function (data) {
              state.snapshot = data || {};
              toast(t("safety.cleared"), "success");
              render();
            }).catch(function (error) { toast(error.message || t("toast.error"), "error"); });
          } }
        ]);
      }
    }
  });
})();
