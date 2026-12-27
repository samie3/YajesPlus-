(function () {
  "use strict";

  const PREFS_KEY = "yajes.prefs.v1";
  const GROUP_COUNT = 4;
  const GROUP_SIZE = 4;

  const I18N = {
    en: {
      appName: "Yajes Plus",
      brandTagline: "WhatsApp campaigns, leads and automation in one workspace.",
      point1: "Campaigns, leads and tools in one place",
      point2: "Full interface in English and Arabic",
      point3: "One key unlocks every tool",
      needHelp: "Need help?",
      title: "Activate Yajes Plus",
      subtitle: "Enter your license key to unlock your workspace.",
      keyLabel: "License key",
      clear: "Clear",
      pasteHint: "Paste the full key into any box. It fills in automatically.",
      submit: "Activate",
      activating: "Checking your license key…",
      success: "Activated. Opening your workspace…",
      secureNote: "Your key is checked online with the Yajes Plus license server.",
      terms: "Terms and privacy",
      errInvalid: "This license key is not valid. Check the key and try again.",
      errServerDown: "The license server is not responding. Try again in a moment or contact support.",
      errRejected: "The license server rejected this connection. Contact support.",
      errServerError: "The license server returned an error. Please try again later.",
      errBridge: "The activation service is unavailable. Restart Yajes Plus and try again.",
      trialActive: "Free trial on this device: {left} left, with every feature. No key is needed until it ends.",
      trialContinue: "Continue the free trial",
      trialEnded: "Your free {days}-day trial on this device has ended. Enter an activation key to keep using Yajes Plus. To get a key, contact us: https://plus.yaajes.com/ or help@yaajes.com.",
      trialEndedStore: "Your free {days}-day trial on this device has ended. To keep using Yajes Plus, get an activation key from us: contact us at https://plus.yaajes.com/ or help@yaajes.com, then enter the key here. Your contacts and history stay available."
    },
    ar: {
      appName: "ياجس بلس",
      brandTagline: "حملات واتساب والعملاء المحتملون والأتمتة في مساحة عمل واحدة.",
      point1: "الحملات والعملاء المحتملون والأدوات في مكان واحد",
      point2: "واجهة كاملة بالعربية والإنجليزية",
      point3: "مفتاح واحد يفتح كل الأدوات",
      needHelp: "تحتاج مساعدة؟",
      title: "تفعيل ياجس بلس",
      subtitle: "أدخل مفتاح الترخيص لفتح مساحة عملك.",
      keyLabel: "مفتاح الترخيص",
      clear: "مسح",
      pasteHint: "الصق المفتاح كاملًا في أي خانة وسيُوزَّع تلقائيًا.",
      submit: "تفعيل",
      activating: "جارٍ التحقق من مفتاح الترخيص…",
      success: "تم التفعيل. جارٍ فتح مساحة العمل…",
      secureNote: "يُتحقَّق من مفتاحك عبر خادم تراخيص ياجس بلس.",
      terms: "الشروط والخصوصية",
      errInvalid: "مفتاح الترخيص غير صالح. راجع المفتاح وحاول مرة أخرى.",
      errServerDown: "خادم الترخيص لا يستجيب. حاول بعد قليل أو تواصل مع الدعم.",
      errRejected: "رفض خادم الترخيص هذا الاتصال. تواصل مع الدعم.",
      errServerError: "أعاد خادم الترخيص خطأ. حاول لاحقًا.",
      errBridge: "خدمة التفعيل غير متاحة. أعد تشغيل ياجس بلس وحاول مجددًا.",
      trialActive: "تجربة مجانية على هذا الجهاز: متبقٍ {left} بكل المزايا. لا يلزم مفتاح حتى تنتهي.",
      trialContinue: "متابعة التجربة المجانية",
      trialEnded: "انتهت التجربة المجانية ({days} أيام) على هذا الجهاز. أدخل مفتاح التفعيل لمتابعة استخدام ياجس بلس. للحصول على مفتاح تواصل معنا: https://plus.yaajes.com/ أو help@yaajes.com.",
      trialEndedStore: "انتهت التجربة المجانية ({days} أيام) على هذا الجهاز. لمتابعة استخدام ياجس بلس احصل على مفتاح تفعيل منّا: تواصل معنا عبر https://plus.yaajes.com/ أو help@yaajes.com، ثم أدخل المفتاح هنا. جهات اتصالك وسجلّك يبقيان متاحين."
    }
  };

  const params = new URLSearchParams(location.search);
  const prefs = (() => {
    try {
      return JSON.parse(localStorage.getItem(PREFS_KEY)) || {};
    } catch (_) {
      return {};
    }
  })();

  if (prefs.theme === "dark") {
    document.body.classList.add("dark");
  }

  let language = params.get("lang") === "ar" ? "ar" : (prefs.language === "ar" ? "ar" : "en");
  let busy = false;

  const bridge = {
    available: !!(window.chrome && window.chrome.webview),
    sequence: 0,
    pending: new Map(),
    init() {
      if (!this.available) return false;
      window.chrome.webview.addEventListener("message", (event) => this.receive(event.data));
      return true;
    },
    send(type, payload, timeoutMs) {
      if (!this.available) return Promise.reject(new Error("bridge"));
      const id = "act-" + (++this.sequence);
      return new Promise((resolve, reject) => {
        const timer = setTimeout(() => {
          this.pending.delete(id);
          reject(new Error("timeout"));
        }, timeoutMs || 20000);
        this.pending.set(id, { resolve, reject, timer });
        window.chrome.webview.postMessage({ id, type, payload: payload || {} });
      });
    },
    receive(message) {
      if (!message || message.type !== "bridgeResponse") return;
      const item = this.pending.get(message.id);
      if (!item) return;
      clearTimeout(item.timer);
      this.pending.delete(message.id);
      if (message.ok) item.resolve(message.data || {});
      else item.reject(new Error(message.error || "error"));
    }
  };

  const keyGroups = document.getElementById("key-groups");
  const form = document.getElementById("activate-form");
  const submit = document.getElementById("submit-key");
  const submitLabel = document.getElementById("submit-label");
  const submitSpinner = document.getElementById("submit-spinner");
  const status = document.getElementById("act-status");
  const statusText = document.getElementById("act-status-text");
  const card = document.getElementById("act-card");
  const titlebar = document.getElementById("act-titlebar");
  const inputs = [];

  const t = (key, vars) => {
    let text = (I18N[language] && I18N[language][key]) || I18N.en[key] || key;
    if (vars) Object.keys(vars).forEach((name) => { text = text.split("{" + name + "}").join(String(vars[name])); });
    return text;
  };
  // 1.0.30: the device's free 3-day trial, from the "ready" reply (TrialClock.ForWeb).
  let trialInfo = null;
  let storeEdition = false;
  let freeLimit = 25;
  function trialLeft(trial) {
    const d = Math.max(0, trial.daysLeft | 0), h = Math.max(0, trial.hoursLeft | 0);
    if (d <= 1 && h > 0 && h < 24) {
      if (language === "ar") return h === 1 ? "ساعة واحدة" : h === 2 ? "ساعتان" : h <= 10 ? h + " ساعات" : h + " ساعة";
      return h === 1 ? "1 hour" : h + " hours";
    }
    if (language === "ar") return d === 1 ? "يوم واحد" : d === 2 ? "يومان" : d + " أيام";
    return d === 1 ? "1 day" : d + " days";
  }
  function renderTrial() {
    const box = document.getElementById("act-trial");
    const text = document.getElementById("act-trial-text");
    const button = document.getElementById("act-trial-continue");
    if (!box || !text || !button) return;
    if (!trialInfo || trialInfo.activated) { box.hidden = true; return; }
    box.hidden = false;
    box.setAttribute("data-trial", trialInfo.active ? "active" : "ended");
    if (trialInfo.active) {
      text.textContent = t("trialActive", { left: trialLeft(trialInfo) });
      button.textContent = t("trialContinue");
      button.hidden = false;
    } else {
      text.textContent = t(storeEdition ? "trialEndedStore" : "trialEnded", { days: trialInfo.days || 3, limit: freeLimit });
      button.hidden = true;
    }
  }
  const normalize = (value) => (value || "").replace(/[^a-z0-9]/gi, "");
  const keyValue = () => {
    const parts = [];
    for (let group = 0; group < GROUP_COUNT; group++) {
      parts.push(inputs.slice(group * GROUP_SIZE, (group + 1) * GROUP_SIZE).map((input) => input.value).join(""));
    }
    return parts.join("-");
  };
  const complete = () => inputs.every((input) => input.value.length === 1);

  function buildInputs() {
    for (let groupIndex = 0; groupIndex < GROUP_COUNT; groupIndex++) {
      if (groupIndex > 0) {
        const dash = document.createElement("span");
        dash.className = "act-key-dash";
        dash.textContent = "-";
        keyGroups.appendChild(dash);
      }
      const group = document.createElement("div");
      group.className = "act-key-group";
      for (let index = 0; index < GROUP_SIZE; index++) {
        const input = document.createElement("input");
        input.className = "act-key-input";
        input.type = "text";
        input.maxLength = 1;
        input.autocomplete = "off";
        input.spellcheck = false;
        input.setAttribute("aria-label", "License key " + (groupIndex * GROUP_SIZE + index + 1));
        group.appendChild(input);
        inputs.push(input);
      }
      keyGroups.appendChild(group);
    }
  }

  function focusNext(input) {
    const index = inputs.indexOf(input);
    if (index >= 0 && index < inputs.length - 1) inputs[index + 1].focus();
  }

  function fill(text) {
    const clean = normalize(text);
    if (!clean) return;
    inputs.forEach((input, index) => {
      input.value = index < clean.length ? clean[index] : "";
    });
    inputs[Math.min(clean.length, inputs.length - 1)].focus();
    refresh();
  }

  function refresh() {
    submit.disabled = busy || !complete();
  }

  function setStatus(kind, message) {
    status.hidden = false;
    status.className = "act-status act-status-" + kind;
    statusText.textContent = message;
  }

  function setBusy(value) {
    busy = value;
    submitSpinner.hidden = !value;
    submitLabel.textContent = value ? t("activating") : t("submit");
    refresh();
  }

  function applyLanguage(next, persist) {
    language = next === "ar" ? "ar" : "en";
    document.documentElement.lang = language;
    document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
    document.title = t("appName");
    document.querySelectorAll("[data-i18n]").forEach((element) => {
      element.textContent = t(element.dataset.i18n);
    });
    document.querySelectorAll(".lang-button").forEach((button) => {
      button.classList.toggle("active", button.dataset.lang === language);
    });
    if (!busy) {
      submitLabel.textContent = t("submit");
    }
    renderTrial();
    if (persist) {
      bridge.send("set-language", { language }, 8000).catch(() => {});
    }
  }

  function submitKey(event) {
    if (event) event.preventDefault();
    if (busy || !complete()) return;
    setBusy(true);
    setStatus("info", t("activating"));
    bridge.send("activate", { key: keyValue() }, 60000).then((data) => {
      if (data && data.ok) {
        setStatus("success", t("success"));
        return;
      }
      setBusy(false);
      const code = data && data.code;
      setStatus("error", code === "serverDown" ? t("errServerDown") : code === "rejected" ? t("errRejected") : code === "serverError" ? t("errServerError") : t("errInvalid"));
      card.classList.remove("shake");
      void card.offsetWidth;
      card.classList.add("shake");
    }).catch(() => {
      setBusy(false);
      setStatus("error", t("errBridge"));
    });
  }

  buildInputs();

  inputs.forEach((input) => {
    input.addEventListener("input", () => {
      const value = normalize(input.value).slice(-1);
      input.value = value;
      if (value) focusNext(input);
      refresh();
    });
    input.addEventListener("keydown", (event) => {
      const index = inputs.indexOf(input);
      if (event.key === "Backspace" && !input.value && index > 0) {
        event.preventDefault();
        inputs[index - 1].value = "";
        inputs[index - 1].focus();
        refresh();
      } else if (event.key === "ArrowLeft" && index > 0) {
        event.preventDefault();
        inputs[index - 1].focus();
      } else if (event.key === "ArrowRight" && index < inputs.length - 1) {
        event.preventDefault();
        inputs[index + 1].focus();
      } else if (event.key === "Enter") {
        submitKey(event);
      }
    });
    input.addEventListener("paste", (event) => {
      event.preventDefault();
      fill((event.clipboardData || window.clipboardData).getData("text"));
    });
    input.addEventListener("focus", () => input.select());
  });

  document.getElementById("clear-key").addEventListener("click", () => {
    inputs.forEach((input) => (input.value = ""));
    inputs[0].focus();
    status.hidden = true;
    refresh();
  });

  form.addEventListener("submit", submitKey);

  // During the trial the workspace opens without a key: closing this screen continues the trial.
  document.getElementById("act-trial-continue").addEventListener("click", () => {
    bridge.send("window-close", {}, 3000).catch(() => {});
  });

  document.querySelectorAll(".lang-button").forEach((button) => {
    button.addEventListener("click", () => applyLanguage(button.dataset.lang, true));
  });

  document.querySelectorAll("[data-window]").forEach((button) => {
    button.addEventListener("click", () => {
      bridge.send(button.dataset.window === "minimize" ? "window-minimize" : "window-close", {}, 3000).catch(() => {});
    });
  });

  titlebar.addEventListener("mousedown", (event) => {
    if (event.button !== 0 || event.target.closest("button, a, input")) return;
    bridge.send("window-drag", {}, 2000).catch(() => {});
  });

  // Web addresses come from the app (AppLinks.cs) with the "ready" reply; the terms page follows the interface language.
  let links = {};
  const linkUrl = (key) => key === "terms" ? (language === "ar" ? links.termsAr : links.termsEn) : links[key];
  document.addEventListener("click", (event) => {
    const link = event.target.closest("[data-link]");
    if (!link) return;
    event.preventDefault();
    const url = linkUrl(link.dataset.link);
    if (url) bridge.send("open-external", { url }, 5000).catch(() => {});
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && !busy) {
      bridge.send("window-close", {}, 3000).catch(() => {});
    }
  });

  applyLanguage(language, false);

  if (!bridge.init()) {
    setStatus("error", t("errBridge"));
  } else {
    bridge.send("ready", {}, 8000).then((data) => {
      if (data && data.links) links = data.links;
      if (data && data.trial && typeof data.trial === "object") trialInfo = data.trial;
      storeEdition = !!(data && data.store);
      if (data && data.freeLimit) freeLimit = data.freeLimit;
      renderTrial();
      if (data && data.language && data.language !== language) applyLanguage(data.language, false);
    }).catch(() => {});
  }

  inputs[0].focus();
})();
