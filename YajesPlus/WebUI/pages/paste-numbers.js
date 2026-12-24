// Paste numbers: one dialog for every place that takes a list of phone numbers (contacts, contacts file,
// add members, number checker). Pasting is read at once by the app (numbers.parse, the same parser the add
// commands use): any separators, names before or after a number, Saudi formats and Arabic-Indic digits.
// The box opens already filled when the clipboard holds numbers, so most pastes are a single click.
(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t;
  var esc = ui.esc;

  YAJES.i18n.add("en", {
    "paste.label": "Numbers",
    "paste.placeholder": "Paste here from Excel, WhatsApp or any text.\n0501234567 Ahmed\nSara: +966 55 987 6543\n٠٥٤٤٤٤٤٤٤٤, 0533333333",
    "paste.hint": "Any layout works: one per line or many per line, with or without names. Local numbers get your country code.",
    "paste.reading": "Reading numbers…",
    "paste.ready": "{count} numbers ready",
    "paste.readyOne": "1 number ready",
    "paste.none": "No phone numbers found yet",
    "paste.repeated": "{count} repeated",
    "paste.existing": "{count} already in the list",
    "paste.invalid": "{count} not valid",
    "paste.named": "{count} with names",
    "paste.more": "and {count} more",
    "paste.fromClipboard": "Filled from your clipboard.",
    "paste.clear": "Clear",
    "paste.add": "Add {count} numbers",
    "paste.addOne": "Add 1 number",
    "paste.addNone": "Add numbers",
    "paste.adding": "Adding…",
    "paste.added": "{count} numbers added.",
    "paste.addedOne": "1 number added.",
    "paste.nothingNew": "No new numbers to add.",
    "paste.skipped": "Skipped: {list}.",
    "paste.full": "{count} left out because the list is full",
    "paste.noName": "No name"
  });
  YAJES.i18n.add("ar", {
    "paste.label": "الأرقام",
    "paste.placeholder": "الصق هنا من Excel أو واتساب أو أي نص.\n0501234567 أحمد\nسارة: ‎+966 55 987 6543\n٠٥٤٤٤٤٤٤٤٤، 0533333333",
    "paste.hint": "أي ترتيب يعمل: رقم في كل سطر أو عدة أرقام في السطر، مع الأسماء أو بدونها. يُضاف رمز دولتك إلى الأرقام المحلية.",
    "paste.reading": "جارٍ قراءة الأرقام…",
    "paste.ready": "جاهز للإضافة: {count}",
    "paste.readyOne": "جاهز للإضافة: رقم واحد",
    "paste.none": "لم يُعثر على أرقام هواتف بعد",
    "paste.repeated": "مكرر: {count}",
    "paste.existing": "موجود مسبقًا: {count}",
    "paste.invalid": "غير صالح: {count}",
    "paste.named": "بأسماء: {count}",
    "paste.more": "و{count} غيرها",
    "paste.fromClipboard": "عُبّئ من الحافظة.",
    "paste.clear": "مسح",
    "paste.add": "إضافة الأرقام ({count})",
    "paste.addOne": "إضافة الرقم",
    "paste.addNone": "إضافة الأرقام",
    "paste.adding": "جارٍ الإضافة…",
    "paste.added": "تمت إضافة الأرقام: {count}.",
    "paste.addedOne": "تمت إضافة رقم واحد.",
    "paste.nothingNew": "لا توجد أرقام جديدة لإضافتها.",
    "paste.skipped": "تم تخطي: {list}.",
    "paste.full": "لم يُضف لامتلاء القائمة: {count}",
    "paste.noName": "بدون اسم"
  });

  var STYLE = [
    ".pn-area{width:100%;min-height:150px;max-height:280px;resize:vertical;font:inherit;font-size:13px;line-height:1.6;padding:10px 12px;border:1px solid var(--line);border-radius:10px;background:var(--surface-soft);outline:none;unicode-bidi:plaintext}",
    ".pn-area:focus{border-color:var(--brand-line);box-shadow:0 0 0 3px var(--brand-soft);background:var(--surface)}",
    ".pn-hint{margin:6px 0 0;color:var(--muted);font-size:11.5px;line-height:1.55}",
    ".pn-summary{margin-top:12px;border:1px solid var(--line);border-radius:10px;overflow:hidden;background:var(--surface)}",
    ".pn-summary[hidden]{display:none}",
    ".pn-head{display:flex;align-items:center;gap:10px;flex-wrap:wrap;padding:10px 12px;background:var(--surface-soft);border-bottom:1px solid var(--line)}",
    ".pn-count{font-weight:700;font-size:14px;color:var(--ink)}",
    ".pn-count.zero{color:var(--muted);font-weight:600;font-size:13px}",
    ".pn-chips{display:flex;gap:6px;flex-wrap:wrap}",
    ".pn-chip{font-size:11px;padding:2px 8px;border-radius:999px;background:var(--surface-strong);color:var(--ink-soft)}",
    ".pn-chip.warn{background:var(--warning-soft);color:var(--warning)}",
    ".pn-list{list-style:none;margin:0;padding:4px 0;max-height:168px;overflow:auto}",
    ".pn-list li{display:flex;justify-content:space-between;gap:12px;padding:4px 12px;font-size:12.5px}",
    ".pn-list .pn-num{font-variant-numeric:tabular-nums;direction:ltr;unicode-bidi:isolate;color:var(--ink)}",
    ".pn-list .pn-name{color:var(--ink-soft);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;min-width:0}",
    ".pn-list .pn-name.none{color:var(--subtle)}",
    ".pn-list .pn-more{color:var(--muted);justify-content:center}",
    ".pn-clip{display:flex;align-items:center;gap:8px;margin:0 0 8px;font-size:11.5px;color:var(--muted)}",
    ".pn-clip button{border:0;background:none;padding:0;color:var(--brand);font:inherit;cursor:pointer}",
    ".pn-clip[hidden]{display:none}"
  ].join("\n");

  function ensureStyle() {
    if (document.getElementById("pn-style")) return;
    var style = document.createElement("style");
    style.id = "pn-style";
    style.textContent = STYLE;
    document.head.appendChild(style);
  }

  // +966 50 123 4567 for Saudi numbers, +<digits> for the rest; WhatsApp ids stay as they are.
  function formatNumber(value) {
    var text = String(value || "");
    if (text.indexOf("@") >= 0) return text;
    if (/^9665\d{8}$/.test(text) || /^9661\d{8}$/.test(text)) {
      return "+966 " + text.slice(3, 5) + " " + text.slice(5, 8) + " " + text.slice(8);
    }
    return /^\d+$/.test(text) ? "+" + text : text;
  }

  function plural(count, oneKey, manyKey) {
    return count === 1 ? t(oneKey) : t(manyKey, { count: ui.num(count) });
  }

  /**
   * options: title, body, target ("contacts" | "contacts-file" | "add-members" | "number-checker"),
   * commit(text) -> Promise of the add command's reply ({added, duplicates, existing, invalid, full}),
   * done(reply) optional, after the dialog closed.
   */
  function open(options) {
    var opts = options || {};
    ensureStyle();
    var stateRef = { text: "", result: null, seq: 0, timer: null, busy: false };
    var body = ui.showModal(opts.title || t("paste.label"), opts.body || "", [
      { label: t("modal.cancel") },
      { label: t("paste.addNone"), kind: "primary", onClick: function () { submit(); return false; } }
    ]);
    body.innerHTML =
      '<p class="pn-clip" id="pn-clip" hidden><span>' + esc(t("paste.fromClipboard")) + '</span><button type="button" id="pn-clear">' + esc(t("paste.clear")) + "</button></p>" +
      '<label class="field"><span>' + esc(t("paste.label")) + '</span><textarea id="paste-numbers-text" class="pn-area" dir="auto" spellcheck="false" autocomplete="off" placeholder="' + esc(t("paste.placeholder")) + '"></textarea></label>' +
      '<p class="pn-hint" id="pn-hint">' + esc(t("paste.hint")) + "</p>" +
      '<div class="pn-summary" id="pn-summary" hidden aria-live="polite"></div>';
    var modal = body.closest(".modal");
    var area = body.querySelector("#paste-numbers-text");
    var summary = body.querySelector("#pn-summary");
    var hint = body.querySelector("#pn-hint");
    var clip = body.querySelector("#pn-clip");
    var primary = modal ? modal.querySelector(".modal-actions .button.primary") : null;

    function setPrimary() {
      if (!primary) return;
      var count = stateRef.result ? stateRef.result.count : 0;
      primary.disabled = stateRef.busy || count === 0;
      primary.textContent = stateRef.busy ? t("paste.adding") : count > 0 ? plural(count, "paste.addOne", "paste.add") : t("paste.addNone");
    }

    function renderSummary() {
      var result = stateRef.result;
      if (!stateRef.text.trim()) {
        summary.hidden = true;
        hint.hidden = false;
        return;
      }
      hint.hidden = true;
      summary.hidden = false;
      if (!result) {
        summary.innerHTML = '<div class="pn-head"><span class="pn-count zero">' + esc(t("paste.reading")) + "</span></div>";
        return;
      }
      var chips = [];
      if (result.named) chips.push('<span class="pn-chip">' + esc(t("paste.named", { count: ui.num(result.named) })) + "</span>");
      if (result.duplicates) chips.push('<span class="pn-chip">' + esc(t("paste.repeated", { count: ui.num(result.duplicates) })) + "</span>");
      if (result.existing) chips.push('<span class="pn-chip">' + esc(t("paste.existing", { count: ui.num(result.existing) })) + "</span>");
      if (result.invalid) chips.push('<span class="pn-chip warn">' + esc(t("paste.invalid", { count: ui.num(result.invalid) })) + "</span>");
      var head = result.count > 0
        ? '<span class="pn-count">' + esc(plural(result.count, "paste.readyOne", "paste.ready")) + "</span>"
        : '<span class="pn-count zero">' + esc(t("paste.none")) + "</span>";
      var rows = (result.numbers || []).slice(0, 50).map(function (item) {
        return '<li><span class="pn-num">' + esc(formatNumber(item.number)) + "</span>" +
          (item.name ? '<span class="pn-name" dir="auto">' + esc(item.name) + "</span>" : '<span class="pn-name none">' + esc(t("paste.noName")) + "</span>") + "</li>";
      });
      if (result.count > rows.length && rows.length) rows.push('<li class="pn-more">' + esc(t("paste.more", { count: ui.num(result.count - rows.length) })) + "</li>");
      summary.innerHTML = '<div class="pn-head">' + head + '<span class="pn-chips">' + chips.join("") + "</span></div>" +
        (rows.length ? '<ul class="pn-list">' + rows.join("") + "</ul>" : "");
    }

    function parse(delay) {
      clearTimeout(stateRef.timer);
      stateRef.text = area.value;
      if (!stateRef.text.trim()) {
        stateRef.result = null;
        renderSummary();
        setPrimary();
        return;
      }
      var seq = ++stateRef.seq;
      stateRef.timer = setTimeout(function () {
        if (!stateRef.result) renderSummary();
        ui.bridge.send("numbers.parse", { text: stateRef.text, target: opts.target || "" }, 60000).then(function (data) {
          if (seq !== stateRef.seq || !document.body.contains(area)) return;
          stateRef.result = {
            count: Number(data.count) || 0,
            duplicates: Number(data.duplicates) || 0,
            existing: Number(data.existing) || 0,
            invalid: Number(data.invalid) || 0,
            named: Number(data.named) || 0,
            numbers: Array.isArray(data.numbers) ? data.numbers : []
          };
          renderSummary();
          setPrimary();
        }).catch(function (error) {
          if (seq !== stateRef.seq) return;
          ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
        });
      }, delay);
    }

    function submit() {
      if (stateRef.busy || !stateRef.result || !stateRef.result.count) return;
      stateRef.busy = true;
      setPrimary();
      Promise.resolve(opts.commit(area.value)).then(function (reply) {
        stateRef.busy = false;
        ui.closeModal();
        report(reply || {});
        if (typeof opts.done === "function") opts.done(reply || {});
      }).catch(function (error) {
        stateRef.busy = false;
        setPrimary();
        ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      });
    }

    area.addEventListener("paste", function () { clip.hidden = true; setTimeout(function () { parse(0); }, 0); });
    area.addEventListener("input", function () { clip.hidden = true; parse(220); });
    area.addEventListener("keydown", function (event) {
      if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
        event.preventDefault();
        submit();
      }
    });
    body.querySelector("#pn-clear").addEventListener("click", function () {
      area.value = "";
      clip.hidden = true;
      parse(0);
      area.focus();
    });
    setPrimary();
    renderSummary();
    area.focus();

    // Open already filled when the clipboard holds phone numbers.
    ui.bridge.send("numbers.clipboard", {}, 15000).then(function (data) {
      var text = data && typeof data.text === "string" ? data.text : "";
      if (!text.trim() || area.value || !document.body.contains(area)) return;
      ui.bridge.send("numbers.parse", { text: text, target: opts.target || "" }, 60000).then(function (parsed) {
        if (area.value || !document.body.contains(area) || !(Number(parsed.count) > 0 || Number(parsed.existing) > 0)) return;
        area.value = text;
        clip.hidden = false;
        parse(0);
        area.select();
      }).catch(function () { });
    }).catch(function () { });
  }

  // One toast after adding: what was added and, when anything was left out, why.
  function report(reply) {
    var added = Number(reply.added) || 0;
    var skipped = [];
    if (Number(reply.duplicates)) skipped.push(t("paste.repeated", { count: ui.num(reply.duplicates) }));
    if (Number(reply.existing)) skipped.push(t("paste.existing", { count: ui.num(reply.existing) }));
    if (Number(reply.invalid)) skipped.push(t("paste.invalid", { count: ui.num(reply.invalid) }));
    if (Number(reply.full)) skipped.push(t("paste.full", { count: ui.num(reply.full) }));
    var message = added > 0 ? plural(added, "paste.addedOne", "paste.added") : t("paste.nothingNew");
    if (skipped.length) message += " " + t("paste.skipped", { list: skipped.join(state().language === "ar" ? "، " : ", ") });
    ui.toast(message, added > 0 ? "success" : "info");
  }

  function state() {
    return typeof ui.state === "function" ? ui.state() : {};
  }

  YAJES.pasteNumbers = { open: open, format: formatNumber };
})();
