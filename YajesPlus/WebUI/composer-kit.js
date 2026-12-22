/* Composer kit: the one-click phrase library (greetings, openers, closings, thanks, emoji, smart variables),
   the "uniqueness" hint with sample variations, and the WhatsApp button value checks. Used by the main
   composer (app.js), Broadcast Studio and Templates, so every message box behaves the same.
   Text rules live in message-variables.js (fill = spin + expand), which mirrors MessageVariables.Fill in C#. */
(function () {
  "use strict";

  var YAJES = window.YAJES = window.YAJES || {};

  /* Phrase library. Each phrase is spintax, so every recipient gets one of the options.
     Greetings marked with [التحية] / [GREETING] follow the time of day when the message is sent. */
  var LIBRARY = {
    ar: {
      greetings: [
        "[التحية]",
        "{[التحية]|أهلاً|مرحباً|حياك الله}",
        "{مساء الخير|مساء النور|أهلاً|أهلاً وسهلاً}",
        "{صباح الخير|صباح النور|صباح الورد|صباح السعادة}",
        "{السلام عليكم|أهلاً وسهلاً|مرحباً|حياك الله}",
        "{أهلاً|مرحباً|هلا} [الاسم الأول|بك]"
      ],
      openers: [
        "{أتمنى أن تكون بخير|أرجو أن تكون بأفضل حال|عساك بخير وعافية}",
        "{يسعدنا تواصلك معنا|سعداء بالتواصل معك|يسرّنا أن نشاركك}",
        "{لدينا عرض خاص لك|عندنا خبر يهمّك|حبينا نشاركك جديدنا}",
        "{نذكّرك بأن|حبينا نذكّرك أن|تذكير لطيف:}"
      ],
      closings: [
        "{مع خالص التحية|تحياتنا|مع أطيب التمنيات|دمت بخير}",
        "{بانتظار ردك|يسعدنا ردك|نسعد بخدمتك دائماً}",
        "{لأي استفسار راسلنا هنا|نحن في خدمتك|لا تتردد بالتواصل معنا}"
      ],
      thanks: [
        "{شكراً لك|شكراً جزيلاً|نشكرك|ممتنّين لك}",
        "{شكراً لثقتك بنا|نقدّر ثقتك|شكراً لاختيارك لنا}",
        "{يعطيك العافية|الله يسعدك|جزاك الله خير}"
      ],
      emoji: ["{😊|🙂|😃}", "{🌹|🌸|💐}", "{👋|🙌|🤝}", "{✨|🌟|⭐}", "{🎉|🥳|🎊}", "{❤️|💚|💙}", "{🙏|🤍}", "{☕|🌙|☀️}"],
      variables: [
        "[الاسم|عميلنا العزيز]",
        "[الاسم الأول|عزيزي]",
        "[التحية]",
        "[التاريخ الهجري]",
        "[التاريخ]",
        "[اليوم]",
        "[المدينة]",
        "[اسم الشركة]",
        "[رقم عشوائي]"
      ]
    },
    en: {
      greetings: [
        "[GREETING]",
        "{[GREETING]|Hi|Hello|Hey}",
        "{Hi|Hello|Hey|Hi there}",
        "{Good morning|Morning|Hi there}",
        "{Good evening|Evening|Hello}",
        "{Hi|Hello|Hey} [FIRST_NAME|there]"
      ],
      openers: [
        "{Hope you're doing well|Hope you're having a great day|Hope all is well}",
        "{We have something special for you|Quick update for you|Here's something you'll like}",
        "{Just a friendly reminder|A quick reminder|Heads up}:"
      ],
      closings: [
        "{Best regards|Kind regards|Cheers|All the best}",
        "{Looking forward to hearing from you|Just reply to this message|We're here if you need anything}",
        "{Have a great day|Have a lovely evening|Take care}"
      ],
      thanks: [
        "{Thank you|Thanks a lot|Many thanks|Thanks so much}",
        "{Thanks for choosing us|We appreciate your trust|Thanks for being with us}"
      ],
      emoji: ["{😊|🙂|😃}", "{🌹|🌸|💐}", "{👋|🙌|🤝}", "{✨|🌟|⭐}", "{🎉|🥳|🎊}", "{❤️|💚|💙}", "{🙏|🤍}", "{☕|🌙|☀️}"],
      variables: [
        "[NAME|there]",
        "[FIRST_NAME|friend]",
        "[GREETING]",
        "[HIJRI_DATE]",
        "[DATE]",
        "[DAY]",
        "[CITY]",
        "[COMPANY]",
        "[RANDOM]"
      ]
    }
  };

  var CATEGORIES = ["greetings", "openers", "closings", "thanks", "emoji", "variables"];

  function vars() { return YAJES.messageVariables; }
  function ui() { return YAJES.ui || {}; }
  function t(key, params) { return ui().t ? ui().t(key, params) : key; }
  function esc(value) {
    return String(value == null ? "" : value).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }
  function icon(name) { return ui().icon ? ui().icon(name) : ""; }
  function uiLanguage() {
    var state = ui().state ? ui().state() : null;
    return state && state.language === "ar" ? "ar" : (document.documentElement.lang === "ar" ? "ar" : "en");
  }
  function num(value) { return ui().num ? ui().num(value) : String(value); }

  /* Sample recipient used when the page has no real one. */
  /* Sample recipient used when the page has no real one. A sample name follows the token's language
     ([الاسم] gets an Arabic name, [NAME] an English one); a real name from the page is used as it is. */
  function sampleContext(realName) {
    var hasName = !!(realName && String(realName).trim());
    return {
      name: hasName ? realName : "",
      number: "+966551234567",
      params: [],
      now: new Date(),
      sample: function (kind, arabic) {
        if (kind === "City") return arabic ? "الرياض" : "Riyadh";
        if (kind === "Company") return arabic ? "مؤسسة النخبة" : "Al Nukhba Trading";
        if (!hasName && (kind === "FullName" || kind === "FirstName")) {
          var full = arabic ? "عبد الله القحطاني" : "Abdullah Alqahtani";
          return kind === "FullName" ? full : vars().firstName(full);
        }
        return undefined;
      }
    };
  }

  function insertAt(textarea, value) {
    if (!textarea || !value) return;
    var start = textarea.selectionStart == null ? textarea.value.length : textarea.selectionStart;
    var end = textarea.selectionEnd == null ? start : textarea.selectionEnd;
    var before = textarea.value.slice(0, start);
    var text = value;
    var after = textarea.value.slice(end);
    if (before && !/\s$/.test(before)) text = " " + text;
    if (after && !/^[\s،,.!؟?]/.test(after)) text = text + " ";
    textarea.setRangeText(text, start, end, "end");
    textarea.focus();
    textarea.dispatchEvent(new Event("input", { bubbles: true }));
  }

  function previewOf(text, context) {
    var list = vars().samples(text, context, 1);
    return list[0] || "";
  }

  /* mount(host, textarea, { context: () => ctx }) adds the Library button, the uniqueness hint and the
     sample variations under a message box. Returns { update }. */
  function mount(host, textarea, options) {
    if (!host || !textarea || !vars()) return { update: function () {} };
    var opts = options || {};
    var lang = uiLanguage();
    var category = "greetings";
    var showSamples = false;
    var seed = 11;
    host.classList.add("ck-bar");
    host.innerHTML =
      '<div class="ck-lib">' +
        '<button type="button" class="token ck-lib-button" aria-haspopup="dialog" aria-expanded="false">' + icon("spark") + "<span>" + esc(t("ck.library")) + "</span></button>" +
        '<div class="ck-panel" role="dialog" aria-label="' + esc(t("ck.library")) + '"></div>' +
      "</div>" +
      '<button type="button" class="ck-unique" aria-expanded="false"></button>' +
      '<div class="ck-samples" hidden></div>';
    var button = host.querySelector(".ck-lib-button");
    var panel = host.querySelector(".ck-panel");
    var pill = host.querySelector(".ck-unique");
    var list = host.querySelector(".ck-samples");

    function context() {
      var extra = (typeof opts.context === "function" ? opts.context() : null) || {};
      var base = sampleContext(extra.name);
      if (extra.number) base.number = extra.number;
      return base;
    }

    function renderPanel() {
      var items = (LIBRARY[lang] || LIBRARY.en)[category] || [];
      panel.innerHTML =
        '<div class="ck-panel-head"><strong>' + esc(t("ck.library")) + "</strong>" +
          '<div class="ck-lang" role="group" aria-label="' + esc(t("ck.contentLanguage")) + '">' +
            '<button type="button" data-ck-lang="ar" class="' + (lang === "ar" ? "active" : "") + '">العربية</button>' +
            '<button type="button" data-ck-lang="en" class="' + (lang === "en" ? "active" : "") + '">English</button>' +
          "</div></div>" +
        '<div class="ck-cats" role="tablist">' + CATEGORIES.map(function (id) {
          return '<button type="button" role="tab" aria-selected="' + (id === category) + '" data-ck-cat="' + id + '" class="' + (id === category ? "active" : "") + '">' + esc(t("ck.cat." + id)) + "</button>";
        }).join("") + "</div>" +
        '<p class="ck-cat-hint">' + esc(t("ck.catHint." + category)) + "</p>" +
        '<div class="ck-items' + (category === "emoji" ? " ck-emoji" : "") + '">' + items.map(function (text, index) {
          var example = previewOf(text, context());
          return '<button type="button" class="ck-item" data-ck-item="' + index + '" dir="auto" title="' + esc(t("ck.insertTip")) + '">' +
            '<span class="ck-item-text">' + esc(text) + "</span>" +
            (category === "emoji" ? "" : '<small class="ck-item-example">' + esc(t("ck.example", { value: example || "-" })) + "</small>") +
            "</button>";
        }).join("") + "</div>" +
        '<p class="ck-panel-foot">' + esc(t("ck.syntaxHint")) + "</p>";
      panel.querySelectorAll("[data-ck-lang]").forEach(function (item) {
        item.onclick = function () { lang = item.getAttribute("data-ck-lang"); renderPanel(); };
      });
      panel.querySelectorAll("[data-ck-cat]").forEach(function (item) {
        item.onclick = function () { category = item.getAttribute("data-ck-cat"); renderPanel(); };
      });
      panel.querySelectorAll("[data-ck-item]").forEach(function (item) {
        item.onclick = function () {
          var value = items[Number(item.getAttribute("data-ck-item"))];
          closePanel();
          insertAt(textarea, value);
        };
      });
    }

    var closeLayer = null;
    function closePanel() {
      if (closeLayer) { var close = closeLayer; closeLayer = null; close("insert"); }
      else { panel.classList.remove("open"); button.setAttribute("aria-expanded", "false"); }
    }
    button.onclick = function () {
      lang = lang || uiLanguage();
      renderPanel();
      panel.classList.remove("ck-up");
      if (ui().popover) {
        closeLayer = ui().popover(button, panel, { onClose: function () { closeLayer = null; } });
      } else {
        var open = !panel.classList.contains("open");
        panel.classList.toggle("open", open);
        button.setAttribute("aria-expanded", String(open));
      }
      // Open upwards when there is no room below (message box near the bottom of the window or a dialog).
      if (panel.classList.contains("open")) {
        var rect = panel.getBoundingClientRect();
        var room = button.getBoundingClientRect();
        if (rect.bottom > window.innerHeight - 8 && room.top - 8 > window.innerHeight - room.bottom) panel.classList.add("ck-up");
      }
    };

    function update() {
      var text = textarea.value || "";
      var info = vars().uniqueness(text);
      pill.className = "ck-unique level-" + info.level;
      var count = info.variations >= 1e12 ? "1,000,000,000,000+" : num(info.variations);
      pill.innerHTML = '<span class="ck-dot"></span><span>' + esc(t("ck.unique." + info.level)) + "</span>" +
        (info.variations > 1 ? '<small>' + esc(t("ck.versions", { count: count })) + "</small>" : "") +
        (text.trim() ? '<small class="ck-toggle">' + esc(t(showSamples ? "ck.hideSamples" : "ck.showSamples")) + "</small>" : "");
      pill.title = t("ck.uniqueTip." + info.level);
      pill.disabled = !text.trim();
      pill.setAttribute("aria-expanded", String(showSamples));
      if (!showSamples || !text.trim()) { list.hidden = true; list.innerHTML = ""; return; }
      var samples = vars().samples(text, Object.assign({}, context(), { seed: seed }), 3);
      list.hidden = false;
      list.innerHTML = '<div class="ck-samples-head"><span>' + esc(t("ck.samplesTitle")) + '</span><button type="button" class="text-link ck-shuffle">' + icon("refresh") + esc(t("ck.shuffle")) + "</button></div>" +
        samples.map(function (sample, index) {
          return '<div class="ck-sample" dir="auto"><span class="ck-sample-n">' + (index + 1) + "</span><p>" + esc(sample) + "</p></div>";
        }).join("") +
        (samples.length < 2 ? '<p class="ck-sample-tip">' + esc(t("ck.addVariety")) + "</p>" : "");
      var shuffle = list.querySelector(".ck-shuffle");
      if (shuffle) shuffle.onclick = function () { seed += 101; update(); };
    }
    pill.onclick = function () { showSamples = !showSamples; update(); };

    var timer = null;
    textarea.addEventListener("input", function () {
      clearTimeout(timer);
      timer = setTimeout(update, 180);
    });
    update();
    return { update: update };
  }

  /* ---- WhatsApp buttons dialog ---- */
  function buttonError(code, type) {
    if (type === "phone") return t("ck.phone." + (code || "chars"));
    return t("ck.url." + (code || "url"));
  }

  /* Wires the rows of the buttons dialog: the right placeholder and keyboard per type, cleans phone numbers
     as they are typed (spaces, dashes, Arabic digits) and shows the error under the field. */
  function bindButtonRows(body, rowCount) {
    if (!body) return;
    for (var i = 0; i < (rowCount || 3); i++) {
      (function (index) {
        var type = body.querySelector("#btn-type-" + index);
        var input = body.querySelector("#btn-value-" + index);
        if (!type || !input) return;
        var error = document.createElement("div");
        error.className = "ck-field-error";
        error.id = "btn-error-" + index;
        error.setAttribute("role", "alert");
        error.hidden = true;
        var row = input.parentNode;
        row.parentNode.insertBefore(error, row.nextSibling);
        input.setAttribute("aria-describedby", error.id);
        function apply() {
          var phone = type.value === "phone";
          input.placeholder = phone ? t("ck.phonePlaceholder") : t("ck.urlPlaceholder");
          input.inputMode = phone ? "tel" : "url";
          input.maxLength = phone ? 22 : 2000;
          clearError(input, error);
        }
        type.addEventListener("change", function () { apply(); if (input.value.trim()) checkRow(body, index, true); });
        input.addEventListener("input", function () {
          if (type.value === "phone") {
            // Keep only what a number can hold while typing; letters are dropped right away.
            var latin = vars().latinDigits(input.value);
            var cleaned = latin.replace(/[^0-9+\s\-().]/g, "");
            if (cleaned !== input.value) {
              input.value = cleaned;
              if (cleaned !== latin) { showError(input, error, t("ck.phone.chars")); return; }
            }
          }
          clearError(input, error);
        });
        input.addEventListener("blur", function () { if (input.value.trim()) checkRow(body, index, true); });
        apply();
      })(i);
    }
  }

  function showError(input, error, message) {
    if (!error) return;
    error.textContent = message;
    error.hidden = false;
    input.classList.add("ck-invalid");
    input.setAttribute("aria-invalid", "true");
  }
  function clearError(input, error) {
    if (error) { error.hidden = true; error.textContent = ""; }
    input.classList.remove("ck-invalid");
    input.removeAttribute("aria-invalid");
  }

  /* Checks one row; with fix=true a valid value is written back in its clean form. Returns the button or null. */
  function checkRow(body, index, fix) {
    var textInput = body.querySelector("#btn-text-" + index);
    var type = body.querySelector("#btn-type-" + index);
    var input = body.querySelector("#btn-value-" + index);
    var error = body.querySelector("#btn-error-" + index);
    if (!type || !input) return { skip: true };
    var text = (textInput && textInput.value || "").trim();
    var raw = input.value.trim();
    if (!text && !raw) { clearError(input, error); return { skip: true }; }
    if (!text) {
      if (textInput) { textInput.classList.add("ck-invalid"); textInput.setAttribute("aria-invalid", "true"); }
      showError(input, error, t("ck.needText"));
      return { invalid: true, focus: textInput };
    }
    if (textInput) { textInput.classList.remove("ck-invalid"); textInput.removeAttribute("aria-invalid"); }
    var phone = type.value === "phone";
    var result = phone ? vars().validatePhone(raw) : vars().validateUrl(raw);
    if (!result.ok) {
      showError(input, error, buttonError(result.error, phone ? "phone" : "url"));
      return { invalid: true, focus: input };
    }
    if (fix) input.value = result.value;
    clearError(input, error);
    return phone ? { button: { text: text, type: "phone", phone: result.value } } : { button: { text: text, type: "url", url: result.value } };
  }

  /* Validates every row before Apply. Returns { ok, buttons }; on a problem the first bad field gets focus. */
  function validateButtonRows(body, rowCount) {
    var buttons = [];
    var firstBad = null;
    for (var i = 0; i < (rowCount || 3); i++) {
      var row = checkRow(body, i, true);
      if (row.invalid && !firstBad) firstBad = row.focus;
      if (row.button) buttons.push(row.button);
    }
    if (firstBad) { firstBad.focus(); return { ok: false, buttons: buttons }; }
    return { ok: true, buttons: buttons };
  }

  YAJES.composerKit = {
    library: LIBRARY,
    mount: mount,
    insertAt: insertAt,
    bindButtonRows: bindButtonRows,
    validateButtonRows: validateButtonRows
  };
})();
