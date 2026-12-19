(function () {
  "use strict";
  const ui = window.YAJES.ui;
  const { t, esc, icon, header, toast, bridge, render } = ui;

  window.YAJES.i18n.add("en", {
    "aiReply.title": "AI Reply",
    "aiReply.subtitle": "Reply to customers automatically with an AI model of your choice.",
    "aiReply.provider": "Provider",
    "aiReply.presets": "Quick setup",
    "aiReply.baseUrl": "Server address",
    "aiReply.model": "Model",
    "aiReply.apiKey": "API key",
    "aiReply.apiKeyPlaceholder": "Paste the key here",
    "aiReply.keyHint": "Paste your API key. Yajes Plus detects the provider and picks its latest model.",
    "aiReply.detected": "Ready: {provider} · {model}",
    "aiReply.autoLatest": "latest model",
    "aiReply.detecting": "Detecting provider and model…",
    "aiReply.detectFailed": "The key was saved, but the provider could not be reached. Check the key and try again.",
    "aiReply.advanced": "Advanced settings",
    "aiReply.advancedHint": "Only needed for Ollama, LM Studio, llama.cpp or your own server.",
    "aiReply.systemPrompt": "Assistant instructions",
    "aiReply.temperature": "Creativity (0 to 2)",
    "aiReply.maxTokens": "Longest reply (tokens)",
    "aiReply.enabled": "AI replies",
    "aiReply.save": "Save",
    "aiReply.test": "Test connection",
    "aiReply.loadModels": "Load models",
    "aiReply.saved": "AI settings saved.",
    "aiReply.connected": "Connected to {provider}. Models available: {count}.",
    "aiReply.noServer": "No AI server answered. Check the provider, server address and API key.",
    "aiReply.loadingModels": "Loading models…",
    "aiReply.presetApplied": "{provider} settings applied.",
    "aiReply.keyNeeded": "Enter the API key for this provider.",
    "aiReply.providerChanged": "Switched to {provider}. Check the server address, model and API key.",
    "aiReply.promptTitle": "Saved instructions",
    "aiReply.promptBody": "Save the instructions above under a name to reuse them later.",
    "aiReply.promptLibrary": "Saved",
    "aiReply.promptName": "Save as",
    "aiReply.promptNamePlaceholder": "Example: Ramadan offer",
    "aiReply.promptSave": "Save prompt",
    "aiReply.promptDelete": "Delete",
    "aiReply.promptBuiltin": "Built-in prompts",
    "aiReply.promptSaved": "My prompts",
    "aiReply.promptNone": "No prompts yet",
    "aiReply.promptLoaded": "Template added. Review the instructions, then save.",
    "aiReply.promptSavedToast": "Prompt saved.",
    "aiReply.promptDeleted": "Prompt deleted.",
    "aiReply.promptNameRequired": "Enter a name for the prompt.",
    "aiReply.promptEmpty": "The prompt text is empty.",
    "aiReply.promptBuiltinDelete": "Built-in prompts cannot be deleted.",
    "aiReply.voiceTitle": "Voice",
    "aiReply.voiceBody": "Turn customer voice notes into text and replies into audio. Works with OpenAI or any OpenAI-compatible voice service.",
    "aiReply.voiceBaseUrl": "Voice server",
    "aiReply.voiceApiKey": "Voice API key",
    "aiReply.voiceApiKeyPlaceholder": "Paste the voice key here",
    "aiReply.voiceModel": "Text-to-speech model",
    "aiReply.transcribeModel": "Speech-to-text model",
    "aiReply.voice": "Voice",
    "aiReply.voiceNote": "Anthropic has no voice service, so voice always uses the voice server above.",
    "aiReply.playground": "Try it",
    "aiReply.playgroundBody": "Write a customer message and see the reply. Nothing is sent to WhatsApp.",
    "aiReply.messagePlaceholder": "Example: Do you deliver to Jeddah?",
    "aiReply.send": "Generate reply",
    "aiReply.clear": "Clear",
    "aiReply.thinking": "Writing…",
    "aiReply.empty": "No reply yet. Write a message and press Generate reply.",
    "aiReply.failed": "The AI request did not go through. Try again.",
    "aiReply.replyReady": "Reply ready.",
    "aiReply.emptyReply": "The model returned an empty reply. Try another model or prompt.",
    "aiReply.attachAudio": "Attach audio",
    "aiReply.transcribe": "Transcribe",
    "aiReply.transcribing": "Transcribing…",
    "aiReply.transcribed": "Transcript added to the message box.",
    "aiReply.transcribeEmpty": "No speech was detected in this audio.",
    "aiReply.transcribeFailed": "The audio could not be transcribed.",
    "aiReply.audioAttached": "Audio ready: {name}. Press Transcribe.",
    "aiReply.audioHint": "Optional: attach a voice note to turn it into text.",
    "aiReply.audioNone": "Attach an audio file first.",
    "aiReply.audioTooLarge": "Audio is too large. Use a file under 9 MB.",
    "aiReply.audioReadFailed": "The audio file could not be read.",
    "aiReply.voiceReply": "Voice reply",
    "aiReply.speaking": "Creating audio…",
    "aiReply.voiceReady": "Voice reply ready.",
    "aiReply.voiceUnavailable": "Voice reply is unavailable. Check the voice settings.",
    "aiReply.download": "Download",
    "aiReply.enabledDesc": "When on, Auto Reply answers messages that match no rule with an AI reply.",
    "aiReply.promptUse": "Use a template",
    "aiReply.promptSelectFirst": "Choose saved instructions first.",
    "aiReply.providerCustom": "Other (OpenAI-compatible)"
  });

  window.YAJES.i18n.add("ar", {
    "aiReply.title": "الرد الذكي",
    "aiReply.subtitle": "ردّ على عملائك تلقائيًا بنموذج الذكاء الاصطناعي الذي تختاره.",
    "aiReply.provider": "المزوّد",
    "aiReply.presets": "إعداد سريع",
    "aiReply.baseUrl": "عنوان الخادم",
    "aiReply.model": "النموذج",
    "aiReply.apiKey": "مفتاح API",
    "aiReply.apiKeyPlaceholder": "الصق المفتاح هنا",
    "aiReply.keyHint": "الصق مفتاح API، وسيتعرّف ياجس بلس على المزوّد ويختار أحدث نماذجه تلقائيًا.",
    "aiReply.detected": "جاهز: {provider} · {model}",
    "aiReply.autoLatest": "أحدث نموذج",
    "aiReply.detecting": "جارٍ التعرف على المزوّد والنموذج…",
    "aiReply.detectFailed": "حُفظ المفتاح، لكن تعذّر الوصول إلى المزوّد. تحقق من المفتاح وحاول مرة أخرى.",
    "aiReply.advanced": "إعدادات متقدمة",
    "aiReply.advancedHint": "لا تحتاجها إلا مع Ollama أو LM Studio أو llama.cpp أو خادمك الخاص.",
    "aiReply.systemPrompt": "تعليمات المساعد",
    "aiReply.temperature": "درجة الإبداع (من 0 إلى 2)",
    "aiReply.maxTokens": "أقصى طول للرد (رموز)",
    "aiReply.enabled": "الرد الذكي",
    "aiReply.save": "حفظ",
    "aiReply.test": "اختبار الاتصال",
    "aiReply.loadModels": "تحميل النماذج",
    "aiReply.saved": "تم حفظ إعدادات الذكاء الاصطناعي.",
    "aiReply.connected": "تم الاتصال بـ {provider}. النماذج المتاحة: {count}.",
    "aiReply.noServer": "لم يستجب أي خادم ذكاء اصطناعي. تحقق من المزوّد وعنوان الخادم ومفتاح API.",
    "aiReply.loadingModels": "جارٍ تحميل النماذج…",
    "aiReply.presetApplied": "تم تطبيق إعدادات {provider}.",
    "aiReply.keyNeeded": "أدخل مفتاح API الخاص بهذا المزوّد.",
    "aiReply.providerChanged": "تم التبديل إلى {provider}. تحقق من عنوان الخادم والنموذج ومفتاح API.",
    "aiReply.promptTitle": "التعليمات المحفوظة",
    "aiReply.promptBody": "احفظ التعليمات أعلاه باسم لتستخدمها لاحقًا.",
    "aiReply.promptLibrary": "المحفوظة",
    "aiReply.promptName": "الحفظ باسم",
    "aiReply.promptNamePlaceholder": "مثال: عرض رمضان",
    "aiReply.promptSave": "حفظ التعليمات",
    "aiReply.promptDelete": "حذف",
    "aiReply.promptBuiltin": "تعليمات جاهزة",
    "aiReply.promptSaved": "تعليماتي",
    "aiReply.promptNone": "لا توجد تعليمات بعد",
    "aiReply.promptLoaded": "أُضيف القالب. راجع التعليمات ثم احفظ.",
    "aiReply.promptSavedToast": "تم حفظ التعليمات.",
    "aiReply.promptDeleted": "تم حذف التعليمات.",
    "aiReply.promptNameRequired": "أدخل اسمًا للتعليمات.",
    "aiReply.promptEmpty": "نص التعليمات فارغ.",
    "aiReply.promptBuiltinDelete": "لا يمكن حذف التعليمات الجاهزة.",
    "aiReply.voiceTitle": "الصوت",
    "aiReply.voiceBody": "حوّل الرسائل الصوتية إلى نص والردود إلى صوت. يعمل مع OpenAI أو أي خدمة صوت متوافقة معها.",
    "aiReply.voiceBaseUrl": "خادم الصوت",
    "aiReply.voiceApiKey": "مفتاح API للصوت",
    "aiReply.voiceApiKeyPlaceholder": "الصق مفتاح الصوت هنا",
    "aiReply.voiceModel": "نموذج تحويل النص إلى صوت",
    "aiReply.transcribeModel": "نموذج تحويل الكلام إلى نص",
    "aiReply.voice": "الصوت",
    "aiReply.voiceNote": "لا تقدّم Anthropic خدمة صوتية، لذلك يستخدم الصوت دائمًا خادم الصوت أعلاه.",
    "aiReply.playground": "جرّب الرد",
    "aiReply.playgroundBody": "اكتب رسالة عميل وشاهد الرد. لن يُرسل شيء إلى واتساب.",
    "aiReply.messagePlaceholder": "مثال: هل التوصيل متاح لجدة؟",
    "aiReply.send": "توليد الرد",
    "aiReply.clear": "مسح",
    "aiReply.thinking": "جارٍ كتابة الرد…",
    "aiReply.empty": "لا يوجد رد بعد. اكتب رسالة واضغط «توليد الرد».",
    "aiReply.failed": "لم يكتمل طلب الذكاء الاصطناعي. حاول مرة أخرى.",
    "aiReply.replyReady": "الرد جاهز.",
    "aiReply.emptyReply": "أعاد النموذج ردًا فارغًا. جرّب نموذجًا أو تعليمات أخرى.",
    "aiReply.attachAudio": "إرفاق صوت",
    "aiReply.transcribe": "تحويل إلى نص",
    "aiReply.transcribing": "جارٍ التحويل إلى نص…",
    "aiReply.transcribed": "أُضيف النص إلى مربع الرسالة.",
    "aiReply.transcribeEmpty": "لم يُعثر على كلام في هذا الملف الصوتي.",
    "aiReply.transcribeFailed": "تعذر تفريغ الصوت.",
    "aiReply.audioAttached": "الملف الصوتي جاهز: {name}. اضغط «تحويل إلى نص».",
    "aiReply.audioHint": "اختياري: أرفق رسالة صوتية لتحويلها إلى نص.",
    "aiReply.audioNone": "أرفق ملفًا صوتيًا أولًا.",
    "aiReply.audioTooLarge": "الملف الصوتي كبير جدًا. استخدم ملفًا أقل من 9 ميغابايت.",
    "aiReply.audioReadFailed": "تعذر قراءة الملف الصوتي.",
    "aiReply.voiceReply": "رد صوتي",
    "aiReply.speaking": "جارٍ إنشاء الصوت…",
    "aiReply.voiceReady": "الرد الصوتي جاهز.",
    "aiReply.voiceUnavailable": "الرد الصوتي غير متاح. تحقق من إعدادات الصوت.",
    "aiReply.download": "تنزيل",
    "aiReply.enabledDesc": "عند التفعيل، يرد الرد التلقائي على الرسائل التي لا تطابق أي قاعدة بردّ من الذكاء الاصطناعي.",
    "aiReply.promptUse": "استخدم قالبًا جاهزًا",
    "aiReply.promptSelectFirst": "اختر تعليمات محفوظة أولًا.",
    "aiReply.providerCustom": "مزوّد آخر (متوافق مع OpenAI)"
  });

  const PROVIDERS = [
    { id: "ollama", label: "Ollama" },
    { id: "lmstudio", label: "LM Studio" },
    { id: "llamacpp", label: "llama.cpp" },
    { id: "openai", label: "OpenAI (ChatGPT)" },
    { id: "anthropic", label: "Anthropic Claude" },
    { id: "openrouter", label: "OpenRouter" },
    { id: "deepseek", label: "DeepSeek" },
    { id: "groq", label: "Groq" },
    { id: "custom", label: "Custom (OpenAI-compatible)" }
  ];

  const VOICES = ["alloy", "ash", "ballad", "coral", "echo", "fable", "onyx", "nova", "sage", "shimmer", "verse"];

  const state = {
    config: null,
    presets: [],
    models: [],
    prompts: [],
    messages: [],
    busy: false,
    speaking: false,
    transcribing: false,
    loading: false,
    audioFile: null,
    voiceReply: null,
    status: { message: "", kind: "" }
  };

  function loadConfig() {
    if (state.loading) return;
    state.loading = true;
    bridge.send("ai-reply.state", {}).then((data) => {
      const config = data || {};
      state.config = config;
      state.prompts = Array.isArray(config.prompts) ? config.prompts : [];
      state.loading = false;
      render();
    }).catch((error) => {
      state.loading = false;
      const message = error.message || t("aiReply.failed");
      setStatus(message, "error");
      toast(message, "error");
    });
    bridge.send("ai-reply.quick-setup", {}).then((data) => {
      state.presets = Array.isArray(data.presets) ? data.presets : [];
      if (state.config) render();
    }).catch(() => { });
  }

  function configValue(key, fallback) {
    const config = state.config || {};
    return config[key] === undefined || config[key] === null ? fallback : config[key];
  }

  function field(id, labelKey, input) {
    return `<label class="field"><span>${esc(t(labelKey))}</span>${input}</label>`;
  }

  function setValue(id, value) {
    const input = document.getElementById(id);
    if (input) input.value = value == null ? "" : String(value);
  }

  // The catch-all provider is named in the interface language; every other provider keeps its brand name.
  function nameFor(id, name) {
    return id === "custom" ? t("aiReply.providerCustom") : name;
  }

  function providerLabel(id) {
    if (id === "custom") return t("aiReply.providerCustom");
    const preset = state.presets.find((item) => item.provider === id);
    if (preset) return preset.name;
    const fallback = PROVIDERS.find((item) => item.id === id);
    return fallback ? fallback.label : (id || "");
  }

  function currentLanguage() {
    return document.documentElement && document.documentElement.lang === "ar" ? "ar" : "en";
  }

  function localizedPrompt(prompt) {
    if (!prompt || !prompt.builtin) return prompt;
    const arabic = currentLanguage() === "ar";
    return {
      id: prompt.id,
      name: (arabic ? prompt.nameAr : prompt.nameEn) || prompt.name || "",
      text: (arabic ? prompt.textAr : prompt.textEn) || prompt.text || "",
      builtin: true
    };
  }

  function providerOptions() {
    const current = String(configValue("provider", "ollama"));
    const list = [];
    const add = (id, label) => {
      if (id && !list.some((item) => item.id === id)) list.push({ id: id, label: label || id });
    };
    state.presets.forEach((preset) => add(preset.provider, nameFor(preset.provider, preset.name)));
    PROVIDERS.forEach((provider) => add(provider.id, nameFor(provider.id, provider.label)));
    if (current && !list.some((item) => item.id === current)) add(current, current);
    return list.map((item) => `<option value="${esc(item.id)}" ${item.id === current ? "selected" : ""}>${esc(item.label)}</option>`).join("");
  }

  function promptOptions(selectedId) {
    const selected = selectedId || "";
    const option = (prompt) => `<option value="${esc(prompt.id)}" data-builtin="${prompt.builtin ? "1" : "0"}" ${prompt.id === selected ? "selected" : ""}>${esc(prompt.name)}</option>`;
    const builtins = state.prompts.filter((prompt) => prompt.builtin).map(localizedPrompt);
    const customs = state.prompts.filter((prompt) => !prompt.builtin);
    let html = "";
    if (builtins.length) html += `<optgroup label="${esc(t("aiReply.promptBuiltin"))}">${builtins.map(option).join("")}</optgroup>`;
    if (customs.length) html += `<optgroup label="${esc(t("aiReply.promptSaved"))}">${customs.map(option).join("")}</optgroup>`;
    return html || `<option value="">${esc(t("aiReply.promptNone"))}</option>`;
  }

  function voiceOptions() {
    const current = String(configValue("voice", "alloy"));
    const list = VOICES.indexOf(current) >= 0 ? VOICES.slice() : [current].concat(VOICES);
    return list.map((voice) => `<option value="${esc(voice)}" ${voice === current ? "selected" : ""}>${esc(voice)}</option>`).join("");
  }

  function modelsHtml() {
    if (!state.models.length) return "";
    return `<div class="toolbar-left" style="flex-wrap:wrap;gap:6px">${state.models.map((model) => `<span class="badge default mono">${esc(model)}</span>`).join("")}</div>`;
  }

  function providerSelect() {
    return `<select id="ai-provider" dir="ltr">${providerOptions()}</select>`;
  }

  // The built-in default instructions, shown in the interface language until the user writes their own.
  const DEFAULT_PROMPTS = {
    en: "You are a helpful WhatsApp assistant for a Saudi business. Reply briefly, politely and naturally in the customer's language (Arabic or English).",
    ar: "أنت مساعد واتساب لنشاط تجاري سعودي. ردّ باختصار وبأسلوب مهذب وطبيعي، وبلغة العميل (العربية أو الإنجليزية)."
  };
  function instructionsValue() {
    const saved = String(configValue("systemPrompt", "") || "").trim();
    if (!saved || saved === DEFAULT_PROMPTS.en || saved === DEFAULT_PROMPTS.ar) return DEFAULT_PROMPTS[currentLanguage()];
    return saved;
  }

  function setupCard() {
    const presets = state.presets.map((preset) => `<button type="button" class="button ghost small" data-action="ai-preset" data-provider="${esc(preset.provider)}" data-base="${esc(preset.baseUrl || "")}" data-model="${esc(preset.model || "")}" data-name="${esc(nameFor(preset.provider, preset.name))}" data-needs-key="${preset.needsKey ? "1" : "0"}">${esc(nameFor(preset.provider, preset.name))}</button>`).join("");
    const provider = providerLabel(configValue("provider", "ollama"));
    const modelRaw = String(configValue("model", "") || "");
    const model = (!modelRaw || modelRaw === "auto") ? "" : modelRaw;
    const hasKey = !!configValue("hasApiKey", false);
    const readyLine = hasKey
      ? t("aiReply.detected", { provider: provider, model: model || t("aiReply.autoLatest") })
      : t("aiReply.keyHint");
    const builtins = state.prompts.filter((prompt) => prompt.builtin).map(localizedPrompt);
    const customs = state.prompts.filter((prompt) => !prompt.builtin);
    const templateSelect = builtins.length || customs.length
      ? `<select id="ai-template" class="select ai-template" aria-label="${esc(t("aiReply.promptUse"))}"><option value="">${esc(t("aiReply.promptUse"))}</option>${builtins.length ? `<optgroup label="${esc(t("aiReply.promptBuiltin"))}">${builtins.map((prompt) => `<option value="${esc(prompt.id)}">${esc(prompt.name)}</option>`).join("")}</optgroup>` : ""}${customs.length ? `<optgroup label="${esc(t("aiReply.promptSaved"))}">${customs.map((prompt) => `<option value="${esc(prompt.id)}">${esc(prompt.name)}</option>`).join("")}</optgroup>` : ""}</select>`
      : "";
    return `<div class="card pad mb-16 ai-setup">
      <div class="setting-row ai-enable"><div class="setting-copy"><strong>${esc(t("aiReply.enabled"))}</strong><small>${esc(t("aiReply.enabledDesc"))}</small></div><label class="switch"><input id="ai-enabled" type="checkbox" ${configValue("enabled", false) ? "checked" : ""} aria-label="${esc(t("aiReply.enabled"))}"><span></span></label></div>
      <label class="field mt-16"><span>${esc(t("aiReply.apiKey"))}</span><input id="ai-key" type="password" dir="ltr" placeholder="${esc(configValue("apiKeyMasked", "") || t("aiReply.apiKeyPlaceholder"))}" autocomplete="off" spellcheck="false"></label>
      <div class="mt-8 text-xs subtle" id="ai-detect-line">${esc(readyLine)}</div>
      <div class="field mt-16"><div class="ai-label-row"><label for="ai-prompt">${esc(t("aiReply.systemPrompt"))}</label>${templateSelect}</div>
        <textarea id="ai-prompt" class="paste-area" style="min-height:96px" dir="auto" spellcheck="false">${esc(instructionsValue())}</textarea></div>
      <details class="advanced-box mt-16">
        <summary>${esc(t("aiReply.advanced"))}</summary>
        <div class="advanced-body">
          <div class="field-grid">
            ${field("ai-provider", "aiReply.provider", providerSelect())}
            ${field("ai-base", "aiReply.baseUrl", `<input id="ai-base" type="text" dir="ltr" value="${esc(configValue("baseUrl", "http://localhost:11434/v1"))}" spellcheck="false">`)}
            ${field("ai-model", "aiReply.model", `<input id="ai-model" type="text" dir="ltr" value="${esc(configValue("model", "llama3.2"))}" list="ai-model-list" spellcheck="false"><datalist id="ai-model-list">${state.models.map((item) => `<option value="${esc(item)}"></option>`).join("")}</datalist>`)}
            ${field("ai-temp", "aiReply.temperature", `<input id="ai-temp" type="number" min="0" max="2" step="0.1" value="${esc(configValue("temperature", 0.7))}">`)}
            ${field("ai-maxtokens", "aiReply.maxTokens", `<input id="ai-maxtokens" type="number" min="16" max="4096" step="16" value="${esc(configValue("maxTokens", 256))}">`)}
          </div>
          <div class="mt-8 text-xs subtle">${esc(t("aiReply.advancedHint"))}</div>
          ${presets ? `<div class="ai-presets mt-12"><span class="text-xs subtle">${esc(t("aiReply.presets"))}</span>${presets}</div>` : ""}
          <div id="ai-models" class="mt-12" style="display:${state.models.length ? "block" : "none"}">${modelsHtml()}</div>
          <div class="toolbar-right mt-12">
            <button type="button" class="button secondary small" data-action="ai-load-models">${esc(t("aiReply.loadModels"))}</button>
            <button type="button" class="button secondary small" data-action="ai-test">${esc(t("aiReply.test"))}</button>
          </div>
          <h3 class="ai-sub">${esc(t("aiReply.promptTitle"))}</h3>
          <p class="text-xs subtle">${esc(t("aiReply.promptBody"))}</p>
          <div class="field-grid mt-8">
            ${field("ai-prompt-select", "aiReply.promptLibrary", `<select id="ai-prompt-select">${promptOptions("")}</select>`)}
            ${field("ai-prompt-name", "aiReply.promptName", `<input id="ai-prompt-name" type="text" maxlength="60" placeholder="${esc(t("aiReply.promptNamePlaceholder"))}">`)}
          </div>
          <div class="toolbar-right mt-12">
            <button type="button" class="button secondary small" data-action="ai-prompt-save">${esc(t("aiReply.promptSave"))}</button>
            <button type="button" class="button ghost small danger-text" data-action="ai-prompt-delete">${icon("trash")}${esc(t("aiReply.promptDelete"))}</button>
          </div>
          <h3 class="ai-sub">${esc(t("aiReply.voiceTitle"))}</h3>
          <p class="text-xs subtle">${esc(t("aiReply.voiceBody"))}</p>
          <div class="field-grid mt-8">
            ${field("ai-voice-key", "aiReply.voiceApiKey", `<input id="ai-voice-key" type="password" dir="ltr" placeholder="${esc(configValue("voiceApiKeyMasked", "") || t("aiReply.voiceApiKeyPlaceholder"))}" autocomplete="off">`)}
            ${field("ai-voice", "aiReply.voice", `<select id="ai-voice" dir="ltr">${voiceOptions()}</select>`)}
            ${field("ai-voice-base", "aiReply.voiceBaseUrl", `<input id="ai-voice-base" type="text" dir="ltr" value="${esc(configValue("voiceBaseUrl", "https://api.openai.com/v1"))}" spellcheck="false">`)}
            ${field("ai-voice-model", "aiReply.voiceModel", `<input id="ai-voice-model" type="text" dir="ltr" value="${esc(configValue("voiceModel", "gpt-4o-mini-tts"))}" spellcheck="false">`)}
            ${field("ai-transcribe-model", "aiReply.transcribeModel", `<input id="ai-transcribe-model" type="text" dir="ltr" value="${esc(configValue("transcribeModel", "whisper-1"))}" spellcheck="false">`)}
          </div>
          <div class="text-xs subtle mt-8">${esc(t("aiReply.voiceNote"))}</div>
        </div>
      </details>
      <div class="toolbar-right mt-16"><button type="button" class="button primary" data-action="ai-save">${esc(t("aiReply.save"))}</button></div>
    </div>`;
  }

  function lastAssistant() {
    for (let index = state.messages.length - 1; index >= 0; index -= 1) {
      if (state.messages[index].role === "assistant") return state.messages[index];
    }
    return null;
  }

  function audioLabel() {
    if (state.transcribing) return t("aiReply.transcribing");
    if (state.audioFile) return t("aiReply.audioAttached", { name: state.audioFile.fileName });
    return t("aiReply.audioHint");
  }

  function audioPlayer() {
    if (!state.voiceReply || !state.voiceReply.base64) return "";
    const mime = state.voiceReply.mime || "audio/mpeg";
    const fileName = state.voiceReply.fileName || "reply.mp3";
    const source = `data:${mime};base64,${state.voiceReply.base64}`;
    return `<div class="mt-16">
      <audio controls preload="metadata" src="${source}" style="width:100%"></audio>
      <div class="toolbar-right mt-12">
        <a class="button secondary small" download="${esc(fileName)}" href="${source}">${icon("download")}${esc(t("aiReply.download"))}</a>
      </div>
    </div>`;
  }

  function chatCard() {
    const locked = state.busy || state.transcribing || state.speaking;
    const reply = lastAssistant();
    const bubbles = state.messages.length
      ? state.messages.map((message) => `<div class="notice" style="border:0;margin:6px 0;white-space:pre-wrap;background:${message.role === "user" ? "var(--surface-soft)" : "var(--brand-soft)"};color:${message.role === "user" ? "var(--ink)" : "var(--brand-ink)"}">${esc(message.text)}</div>`).join("")
      : `<div class="empty-inline">${esc(t("aiReply.empty"))}</div>`;
    return `<div class="card pad">
      <div class="section-head" style="margin-top:0"><div><h2>${esc(t("aiReply.playground"))}</h2><p>${esc(t("aiReply.playgroundBody"))}</p></div></div>
      <div class="mb-16">${bubbles}</div>
      <div class="toolbar" style="align-items:flex-start;flex-wrap:wrap">
        <div class="toolbar-left" style="flex:1;min-width:240px"><textarea id="ai-chat-input" class="paste-area" style="min-height:48px;font-family:inherit" placeholder="${esc(t("aiReply.messagePlaceholder"))}" ${locked ? "disabled" : ""}></textarea></div>
        <div class="toolbar-right" style="flex-wrap:wrap">
          <label class="button ghost small">${icon("upload")}${esc(t("aiReply.attachAudio"))}<input id="ai-audio-file" type="file" accept="audio/*" hidden ${locked ? "disabled" : ""}></label>
          ${state.audioFile || state.transcribing ? `<button class="button secondary" data-action="ai-transcribe" ${locked ? "disabled" : ""}>${esc(state.transcribing ? t("aiReply.transcribing") : t("aiReply.transcribe"))}</button>` : ""}
          ${reply || state.speaking ? `<button class="button secondary" data-action="ai-voice-reply" ${locked ? "disabled" : ""}>${esc(state.speaking ? t("aiReply.speaking") : t("aiReply.voiceReply"))}</button>` : ""}
          ${state.messages.length || state.voiceReply ? `<button class="button ghost" data-action="ai-clear" ${locked ? "disabled" : ""}>${esc(t("aiReply.clear"))}</button>` : ""}
          <button class="button primary" data-action="ai-send" ${locked ? "disabled" : ""}>${icon("spark")}${esc(state.busy ? t("aiReply.thinking") : t("aiReply.send"))}</button>
        </div>
      </div>
      <div class="mt-12 text-xs subtle" id="ai-audio-name">${esc(audioLabel())}</div>
      ${audioPlayer()}
    </div>`;
  }

  function statusLine() {
    const status = state.status || {};
    const visible = !!status.message;
    const color = status.kind === "error" ? ";color:var(--danger)" : status.kind === "warning" ? ";color:var(--warning)" : "";
    const kindClass = status.kind === "success" ? " success" : status.kind === "warning" ? " warning" : "";
    return `<div id="ai-status" class="notice mt-12${kindClass}" role="status" aria-live="polite" style="display:${visible ? "flex" : "none"}${color}">${esc(status.message || "")}</div>`;
  }

  function setStatus(message, kind) {
    state.status = { message: message || "", kind: kind || "" };
    const element = document.getElementById("ai-status");
    if (!element) return;
    element.textContent = message || "";
    element.style.display = message ? "flex" : "none";
    element.style.color = kind === "error" ? "var(--danger)" : kind === "warning" ? "var(--warning)" : "";
    element.className = "notice mt-12" + (kind === "success" ? " success" : kind === "warning" ? " warning" : "");
  }

  function renderChat() {
    const host = document.getElementById("ai-chat-card");
    if (!host) return;
    const current = document.getElementById("ai-chat-input");
    const typed = current ? current.value : "";
    host.innerHTML = chatCard();
    const input = document.getElementById("ai-chat-input");
    if (input && typed) input.value = typed;
    bindAudioFile();
  }

  function renderModels() {
    const host = document.getElementById("ai-models");
    if (host) {
      host.innerHTML = modelsHtml();
      host.style.display = state.models.length ? "block" : "none";
    }
    const list = document.getElementById("ai-model-list");
    if (list) list.innerHTML = state.models.map((model) => `<option value="${esc(model)}"></option>`).join("");
  }

  function renderPromptOptions(selectedId) {
    const select = document.getElementById("ai-prompt-select");
    if (!select) return;
    const current = selectedId === undefined ? select.value : selectedId;
    select.innerHTML = promptOptions(current || "");
  }

  function readFields() {
    const value = (id) => {
      const input = document.getElementById(id);
      return input ? input.value : "";
    };
    const checked = (id) => {
      const input = document.getElementById(id);
      return !!(input && input.checked);
    };
    const temperature = Number(value("ai-temp"));
    const maxTokens = Number(value("ai-maxtokens"));
    return {
      provider: value("ai-provider"),
      baseUrl: value("ai-base").trim(),
      model: value("ai-model").trim(),
      apiKey: value("ai-key"),
      systemPrompt: value("ai-prompt"),
      temperature: Number.isFinite(temperature) ? temperature : 0.7,
      maxTokens: Number.isFinite(maxTokens) ? maxTokens : 256,
      enabled: checked("ai-enabled"),
      voiceBaseUrl: value("ai-voice-base").trim(),
      voiceApiKey: value("ai-voice-key"),
      voiceModel: value("ai-voice-model").trim(),
      transcribeModel: value("ai-transcribe-model").trim(),
      voice: value("ai-voice")
    };
  }

  function chatOverrides(fields) {
    return {
      provider: fields.provider,
      baseUrl: fields.baseUrl,
      model: fields.model,
      apiKey: fields.apiKey,
      systemPrompt: fields.systemPrompt,
      temperature: fields.temperature,
      maxTokens: fields.maxTokens
    };
  }

  function applyPreset(element) {
    const provider = element.getAttribute("data-provider") || "";
    const name = element.getAttribute("data-name") || provider;
    const base = element.getAttribute("data-base") || "";
    const model = element.getAttribute("data-model") || "";
    const needsKey = element.getAttribute("data-needs-key") === "1";
    setValue("ai-provider", provider);
    if (provider !== "custom") {
      setValue("ai-base", base);
      setValue("ai-model", model);
    }
    state.models = [];
    renderModels();
    setStatus(t("aiReply.presetApplied", { provider: name }) + (needsKey ? " " + t("aiReply.keyNeeded") : ""), "info");
    if (needsKey) {
      const key = document.getElementById("ai-key");
      if (key) key.focus();
    } else if (provider === "custom") {
      const baseInput = document.getElementById("ai-base");
      if (baseInput) baseInput.focus();
    }
  }

  function onProviderChanged(event) {
    const select = event.currentTarget;
    const preset = state.presets.find((item) => item.provider === select.value);
    if (!preset) return;
    if (preset.provider !== "custom") {
      setValue("ai-base", preset.baseUrl || "");
      setValue("ai-model", preset.model || "");
    }
    state.models = [];
    renderModels();
    setStatus(t("aiReply.providerChanged", { provider: nameFor(preset.provider, preset.name) }), "info");
  }

  function applyDetection(result) {
    if (!result) return;
    if (result.provider) setValue("ai-provider", result.provider);
    if (result.baseUrl) setValue("ai-base", result.baseUrl);
    if (result.model) setValue("ai-model", result.model);
    state.models = Array.isArray(result.models) ? result.models : state.models;
    renderModels();
    const line = document.getElementById("ai-detect-line");
    if (line) line.textContent = t("aiReply.detected", { provider: providerLabel(result.provider), model: result.model || t("aiReply.autoLatest") });
  }

  function detectFromKey(apiKey) {
    setStatus(t("aiReply.detecting"), "info");
    return bridge.send("ai-reply.detect", { apiKey: apiKey }, 40000).then((data) => {
      const result = data || {};
      applyDetection(result);
      setStatus(t("aiReply.detected", { provider: providerLabel(result.provider), model: result.model || t("aiReply.autoLatest") }), "success");
      return result;
    }).catch((error) => {
      setStatus(error.message || t("aiReply.detectFailed"), "warning");
      return {};
    });
  }

  function onKeyChanged(event) {
    const input = event.currentTarget;
    const value = String(input.value || "").trim();
    if (value.length < 8) return;
    detectFromKey(value);
  }

  function saveSettings() {
    const fields = readFields();
    const keyInput = document.getElementById("ai-key");
    const typedKey = keyInput ? keyInput.value.trim() : "";
    const detected = typedKey ? detectFromKey(typedKey) : Promise.resolve({});
    detected.then((result) => {
      const found = result || {};
      if (found.provider) {
        fields.provider = found.provider;
        fields.baseUrl = found.baseUrl || fields.baseUrl;
        fields.model = found.model || fields.model;
      }
      bridge.send("ai-reply.save", fields).then(() => {
        toast(t("aiReply.saved"), "success");
        setStatus(t("aiReply.saved"), "success");
        state.config = null;
        state.loading = false;
        loadConfig();
      }).catch((error) => {
        const message = error.message || t("aiReply.failed");
        setStatus(message, "error");
        toast(message, "error");
      });
    });
  }

  function loadModels(command) {
    const fields = readFields();
    setStatus(t("aiReply.loadingModels"), "info");
    bridge.send(command, { provider: fields.provider, baseUrl: fields.baseUrl, apiKey: fields.apiKey }, 30000).then((data) => {
      const result = data || {};
      state.models = Array.isArray(result.models) ? result.models : [];
      renderModels();
      const modelInput = document.getElementById("ai-model");
      if (modelInput && !modelInput.value && state.models.length) modelInput.value = state.models[0];
      const message = t("aiReply.connected", { provider: providerLabel(result.provider || fields.provider), count: state.models.length });
      setStatus(message, "success");
      toast(message, "success");
    }).catch((error) => {
      const message = error.message || t("aiReply.noServer");
      setStatus(message, "error");
      toast(message, "error");
    });
  }

  function sendChat() {
    const input = document.getElementById("ai-chat-input");
    const text = input ? input.value.trim() : "";
    if (!text || state.busy || state.transcribing || state.speaking) return;
    const fields = readFields();
    const context = state.messages.slice(-4).map((message) => (message.role === "user" ? "Customer: " : "Assistant: ") + message.text).join("\n");
    if (input) input.value = "";
    state.messages.push({ role: "user", text: text });
    state.busy = true;
    state.voiceReply = null;
    renderChat();
    setStatus(t("aiReply.thinking"), "info");
    bridge.send("ai-reply.generate", Object.assign({ text: text, context: context }, chatOverrides(fields)), 90000).then((data) => {
      const reply = String((data && data.reply) || "").trim();
      if (reply) {
        state.messages.push({ role: "assistant", text: reply });
        setStatus(t("aiReply.replyReady"), "success");
      } else {
        setStatus(t("aiReply.emptyReply"), "warning");
      }
    }).catch((error) => {
      const message = error.message || t("aiReply.failed");
      setStatus(message, "error");
      toast(message, "error");
    }).finally(() => {
      state.busy = false;
      renderChat();
    });
  }

  function clearChat() {
    if (state.busy || state.transcribing || state.speaking) return;
    state.messages = [];
    state.voiceReply = null;
    state.audioFile = null;
    setStatus("", "");
    const input = document.getElementById("ai-chat-input");
    if (input) input.value = "";
    renderChat();
  }

  function onAudioFileChosen(event) {
    const file = event.target && event.target.files ? event.target.files[0] : null;
    if (!file) return;
    if (file.size > 9 * 1024 * 1024) {
      setStatus(t("aiReply.audioTooLarge"), "error");
      event.target.value = "";
      return;
    }
    const reader = new FileReader();
    reader.onload = function () {
      const result = String(reader.result || "");
      const marker = result.indexOf("base64,");
      state.audioFile = {
        base64: marker >= 0 ? result.slice(marker + 7) : result,
        fileName: file.name || "audio.webm",
        mime: file.type || "audio/webm"
      };
      renderChat();
      setStatus(t("aiReply.audioAttached", { name: state.audioFile.fileName }), "info");
    };
    reader.onerror = function () {
      setStatus(t("aiReply.audioReadFailed"), "error");
    };
    reader.readAsDataURL(file);
  }

  function bindAudioFile() {
    const input = document.getElementById("ai-audio-file");
    if (!input || input.getAttribute("data-bound") === "1") return;
    input.setAttribute("data-bound", "1");
    input.addEventListener("change", onAudioFileChosen);
  }

  function transcribeAudio() {
    if (!state.audioFile || state.transcribing || state.speaking) {
      setStatus(t("aiReply.audioNone"), "error");
      return;
    }
    const file = state.audioFile;
    state.transcribing = true;
    renderChat();
    setStatus(t("aiReply.transcribing"), "info");
    bridge.send("ai-reply.transcribe", { base64: file.base64, fileName: file.fileName, mime: file.mime }, 150000).then((data) => {
      const text = String((data && data.text) || "").trim();
      state.audioFile = null;
      state.transcribing = false;
      renderChat();
      if (!text) {
        setStatus(t("aiReply.transcribeEmpty"), "error");
        return;
      }
      const input = document.getElementById("ai-chat-input");
      if (input) {
        input.value = text;
        input.focus();
      }
      setStatus(t("aiReply.transcribed"), "success");
    }).catch((error) => {
      state.transcribing = false;
      renderChat();
      const message = error.message || t("aiReply.transcribeFailed");
      setStatus(message, "error");
      toast(message, "error");
    });
  }

  function speakReply() {
    const reply = lastAssistant();
    if (!reply || state.speaking) return;
    const voiceField = document.getElementById("ai-voice");
    const voice = voiceField ? voiceField.value : "";
    state.speaking = true;
    state.voiceReply = null;
    renderChat();
    setStatus(t("aiReply.speaking"), "info");
    bridge.send("ai-reply.speak", { text: reply.text, voice: voice }, 150000).then((data) => {
      const base64 = String((data && data.base64) || "");
      state.speaking = false;
      state.voiceReply = base64
        ? { base64: base64, mime: (data && data.mime) || "audio/mpeg", fileName: (data && data.fileName) || "reply.mp3" }
        : null;
      renderChat();
      setStatus(state.voiceReply ? t("aiReply.voiceReady") : t("aiReply.voiceUnavailable"), state.voiceReply ? "success" : "error");
    }).catch((error) => {
      state.speaking = false;
      renderChat();
      const message = error.message || t("aiReply.voiceUnavailable");
      setStatus(message, "error");
      toast(message, "error");
    });
  }

  function savePrompt() {
    const area = document.getElementById("ai-prompt");
    const text = area ? area.value.trim() : "";
    if (!text) {
      setStatus(t("aiReply.promptEmpty"), "error");
      return;
    }
    const nameInput = document.getElementById("ai-prompt-name");
    const name = nameInput ? nameInput.value.trim() : "";
    const select = document.getElementById("ai-prompt-select");
    const selected = select ? state.prompts.find((item) => item.id === select.value) : null;
    let payload;
    if (name) {
      payload = { name: name, text: text };
    } else if (selected && !selected.builtin) {
      payload = { id: selected.id, name: selected.name, text: text };
    } else {
      setStatus(t("aiReply.promptNameRequired"), "error");
      if (nameInput) nameInput.focus();
      return;
    }
    bridge.send("ai-reply.prompt-save", payload).then((data) => {
      const result = data || {};
      state.prompts = Array.isArray(result.prompts) ? result.prompts : state.prompts;
      renderPromptOptions(result.id || "");
      if (nameInput) nameInput.value = "";
      setStatus(t("aiReply.promptSavedToast"), "success");
      toast(t("aiReply.promptSavedToast"), "success");
    }).catch((error) => {
      const message = error.message || t("aiReply.failed");
      setStatus(message, "error");
      toast(message, "error");
    });
  }

  function deletePrompt() {
    const select = document.getElementById("ai-prompt-select");
    const prompt = select ? state.prompts.find((item) => item.id === select.value) : null;
    if (!prompt) {
      setStatus(t("aiReply.promptSelectFirst"), "error");
      return;
    }
    if (prompt.builtin) {
      setStatus(t("aiReply.promptBuiltinDelete"), "error");
      return;
    }
    bridge.send("ai-reply.prompt-delete", { id: prompt.id }).then((data) => {
      const result = data || {};
      state.prompts = Array.isArray(result.prompts) ? result.prompts : state.prompts;
      renderPromptOptions("");
      setStatus(t("aiReply.promptDeleted"), "success");
      toast(t("aiReply.promptDeleted"), "success");
    }).catch((error) => {
      const message = error.message || t("aiReply.failed");
      setStatus(message, "error");
      toast(message, "error");
    });
  }

  function bindPage() {
    bindAudioFile();
    if (!state.config) {
      loadConfig();
      return;
    }
    const provider = document.getElementById("ai-provider");
    if (provider && provider.getAttribute("data-bound") !== "1") {
      provider.setAttribute("data-bound", "1");
      provider.addEventListener("change", onProviderChanged);
    }
    const template = document.getElementById("ai-template");
    if (template && template.getAttribute("data-bound") !== "1") {
      template.setAttribute("data-bound", "1");
      template.addEventListener("change", () => {
        const found = state.prompts.find((item) => item.id === template.value);
        template.value = "";
        if (!found) return;
        const area = document.getElementById("ai-prompt");
        if (area) { area.value = localizedPrompt(found).text; area.focus(); }
        setStatus(t("aiReply.promptLoaded"), "success");
      });
    }
    const key = document.getElementById("ai-key");
    if (key && key.getAttribute("data-bound") !== "1") {
      key.setAttribute("data-bound", "1");
      key.addEventListener("change", onKeyChanged);
    }
  }

  function page() {
    return `<div class="page">
      ${header("aiReply.title", "aiReply.subtitle", "")}
      ${statusLine()}
      ${setupCard()}
      <div id="ai-chat-card">${chatCard()}</div>
    </div>`;
  }

  window.YAJES.registerToolPage("ai-reply", {
    titleKey: "aiReply.title",
    render: page,
    bind: bindPage,
    actions: {
      "ai-preset": applyPreset,
      "ai-save": saveSettings,
      "ai-load-models": function () { loadModels("ai-reply.models"); },
      "ai-test": function () { loadModels("ai-reply.test"); },
      "ai-send": sendChat,
      "ai-clear": clearChat,
      "ai-transcribe": transcribeAudio,
      "ai-voice-reply": speakReply,
      "ai-prompt-save": savePrompt,
      "ai-prompt-delete": deletePrompt
    }
  });
})();
