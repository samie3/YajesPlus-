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
    "aiReply.providerCustom": "Other (OpenAI-compatible)",
    "aiReply.desk.running": "Running",
    "aiReply.desk.today": "{count} replies today",
    "aiReply.desk.paused": "Paused",
    "aiReply.desk.waiting": "Waiting for WhatsApp",
    "aiReply.desk.checking": "Checking…",
    "aiReply.desk.start": "Start auto reply",
    "aiReply.desk.pause": "Pause auto reply",
    "aiReply.desk.started": "Auto reply started",
    "aiReply.desk.stopped": "Auto reply paused",
    "aiReply.desk.recent": "Recent replies",
    "aiReply.desk.avg": "{value} s average reply",
    "aiReply.desk.emptyTitle": "No replies yet",
    "aiReply.desk.emptyRunning": "Replies sent while Yajes Plus is open appear here.",
    "aiReply.desk.emptyPaused": "Auto reply is paused. Start it to answer new messages with your rules and AI.",
    "aiReply.desk.memoryNote": "Shown until Yajes Plus closes. Message text is not saved on this PC.",
    "aiReply.desk.byRule": "Rule “{rule}”",
    "aiReply.desk.byFallback": "Fallback rule",
    "aiReply.desk.byAi": "AI reply",
    "aiReply.desk.byVoice": "AI voice note",
    "aiReply.desk.byYou": "Sent by you",
    "aiReply.desk.seconds": "{value} s",
    "aiReply.desk.group": "Group",
    "aiReply.desk.now": "now",
    "aiReply.desk.minutes": "{n} min",
    "aiReply.desk.hours": "{n} h",
    "aiReply.desk.followPlaceholder": "Type a follow-up to take over…",
    "aiReply.desk.followSend": "Send",
    "aiReply.desk.followSending": "Sending…",
    "aiReply.desk.followSent": "Message sent.",
    "aiReply.desk.followEmpty": "Write the message first.",
    "aiReply.desk.followGroup": "Follow-ups from here are for contacts only.",
    "aiReply.desk.rulesTitle": "Reply rules & AI",
    "aiReply.desk.how": "How to reply",
    "aiReply.desk.modeRules": "Rules only",
    "aiReply.desk.modeAi": "Rules, then AI",
    "aiReply.desk.modeRulesHint": "Only messages that match a rule get a reply.",
    "aiReply.desk.aiOn": "AI replies on",
    "aiReply.desk.aiOff": "AI replies off",
    "aiReply.desk.keyMissing": "Add an API key below so the AI can answer.",
    "aiReply.desk.triggers": "Rule triggers",
    "aiReply.desk.rulesCount": "{active} of {total} rules on",
    "aiReply.desk.more": "+{count}",
    "aiReply.desk.noRules": "No rules yet. Add rules for common questions such as prices or location.",
    "aiReply.desk.rulesFailed": "The rules could not be loaded.",
    "aiReply.desk.manageRules": "Manage rules",
    "aiReply.desk.addRule": "Add a rule",
    "aiReply.desk.aiModel": "AI model"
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
    "aiReply.providerCustom": "مزوّد آخر (متوافق مع OpenAI)",
    "aiReply.desk.running": "يعمل",
    "aiReply.desk.today": "الردود اليوم: {count}",
    "aiReply.desk.paused": "متوقف",
    "aiReply.desk.waiting": "بانتظار واتساب",
    "aiReply.desk.checking": "جارٍ التحقق…",
    "aiReply.desk.start": "تشغيل الرد التلقائي",
    "aiReply.desk.pause": "إيقاف الرد التلقائي",
    "aiReply.desk.started": "تم تشغيل الرد التلقائي",
    "aiReply.desk.stopped": "تم إيقاف الرد التلقائي",
    "aiReply.desk.recent": "الردود الأخيرة",
    "aiReply.desk.avg": "متوسط الرد {value} ث",
    "aiReply.desk.emptyTitle": "لا توجد ردود بعد",
    "aiReply.desk.emptyRunning": "تظهر هنا الردود المرسلة أثناء فتح ياجس بلس.",
    "aiReply.desk.emptyPaused": "الرد التلقائي متوقف. شغّله للرد على الرسائل الجديدة بقواعدك وبالذكاء الاصطناعي.",
    "aiReply.desk.memoryNote": "تبقى هنا حتى إغلاق ياجس بلس، ولا يُحفظ نص الرسائل على هذا الجهاز.",
    "aiReply.desk.byRule": "قاعدة «{rule}»",
    "aiReply.desk.byFallback": "الرد الاحتياطي",
    "aiReply.desk.byAi": "رد ذكي",
    "aiReply.desk.byVoice": "رسالة صوتية ذكية",
    "aiReply.desk.byYou": "أرسلتها أنت",
    "aiReply.desk.seconds": "{value} ث",
    "aiReply.desk.group": "مجموعة",
    "aiReply.desk.now": "الآن",
    "aiReply.desk.minutes": "{n} د",
    "aiReply.desk.hours": "{n} س",
    "aiReply.desk.followPlaceholder": "اكتب متابعة لتتولى المحادثة بنفسك…",
    "aiReply.desk.followSend": "إرسال",
    "aiReply.desk.followSending": "جارٍ الإرسال…",
    "aiReply.desk.followSent": "تم إرسال الرسالة.",
    "aiReply.desk.followEmpty": "اكتب الرسالة أولًا.",
    "aiReply.desk.followGroup": "المتابعة من هنا لجهات الاتصال فقط.",
    "aiReply.desk.rulesTitle": "قواعد الرد والذكاء الاصطناعي",
    "aiReply.desk.how": "طريقة الرد",
    "aiReply.desk.modeRules": "القواعد فقط",
    "aiReply.desk.modeAi": "القواعد ثم الذكاء الاصطناعي",
    "aiReply.desk.modeRulesHint": "لا يُرد إلا على الرسائل التي تطابق قاعدة.",
    "aiReply.desk.aiOn": "تم تفعيل الرد الذكي",
    "aiReply.desk.aiOff": "تم إيقاف الرد الذكي",
    "aiReply.desk.keyMissing": "أضف مفتاح API بالأسفل ليتمكن الذكاء الاصطناعي من الرد.",
    "aiReply.desk.triggers": "كلمات تشغيل القواعد",
    "aiReply.desk.rulesCount": "{active} من {total} قواعد مفعّلة",
    "aiReply.desk.more": "+{count}",
    "aiReply.desk.noRules": "لا توجد قواعد بعد. أضف قواعد للأسئلة الشائعة مثل الأسعار أو الموقع.",
    "aiReply.desk.rulesFailed": "تعذر تحميل القواعد.",
    "aiReply.desk.manageRules": "إدارة القواعد",
    "aiReply.desk.addRule": "إضافة قاعدة",
    "aiReply.desk.aiModel": "نموذج الذكاء الاصطناعي"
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
    status: { message: "", kind: "" },
    // UX 2.0 desk: the reply engine (inbox.state), the rules summary (auto-reply.list) and the open conversation.
    engine: null,
    engineLoading: false,
    engineTimer: null,
    engineBusy: false,
    toggling: false,
    rules: null,
    rulesError: "",
    rulesLoading: false,
    rulesAt: 0,
    chat: "",
    following: false
  };

  // UX 2.0 styles (ux20-ai.css), shared with Auto reply; same cache stamp as the page scripts.
  (function addStyles() {
    if (document.getElementById("ux20-ai-css")) return;
    let stamp = "";
    try { stamp = new URLSearchParams(location.search).get("v") || ""; } catch (error) { stamp = ""; }
    const link = document.createElement("link");
    link.id = "ux20-ai-css";
    link.rel = "stylesheet";
    link.href = "ux20-ai.css" + (stamp ? "?v=" + encodeURIComponent(stamp) : "");
    document.head.appendChild(link);
  })();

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
      ? `<select id="ai-template" class="select ai-template" data-pk-combo aria-label="${esc(t("aiReply.promptUse"))}"><option value="">${esc(t("aiReply.promptUse"))}</option>${builtins.length ? `<optgroup label="${esc(t("aiReply.promptBuiltin"))}">${builtins.map((prompt) => `<option value="${esc(prompt.id)}">${esc(prompt.name)}</option>`).join("")}</optgroup>` : ""}${customs.length ? `<optgroup label="${esc(t("aiReply.promptSaved"))}">${customs.map((prompt) => `<option value="${esc(prompt.id)}">${esc(prompt.name)}</option>`).join("")}</optgroup>` : ""}</select>`
      : "";
    return `<div class="card pad ai-setup ux20-side">
      <div class="ux20-card-head"><h2>${icon("settings")}<span>${esc(t("aiReply.desk.rulesTitle"))}</span></h2></div>
      <div class="ux20-block" id="ai-desk-mode">${modeHtml()}</div>
      <div class="ux20-block" id="ai-desk-rules">${rulesHtml()}</div>
      <div class="ux20-block">
      <span class="ux20-label">${icon("bot")}${esc(t("aiReply.desk.aiModel"))}</span>
      <label class="field mt-8"><span>${esc(t("aiReply.apiKey"))}</span><input id="ai-key" type="password" dir="ltr" placeholder="${esc(configValue("apiKeyMasked", "") || t("aiReply.apiKeyPlaceholder"))}" autocomplete="off" spellcheck="false"></label>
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
            ${field("ai-prompt-select", "aiReply.promptLibrary", `<select id="ai-prompt-select" data-pk-combo>${promptOptions("")}</select>`)}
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
      </div>
      <div class="ux20-save"><button type="button" class="button primary" data-action="ai-save">${icon("check")}${esc(t("aiReply.save"))}</button></div>
    </div>`;
  }

  // ---- UX 2.0 desk: engine status, recent replies, reply mode and rules (real data from inbox.* / auto-reply.list) ----

  const LOCAL_PROVIDERS = ["ollama", "lmstudio", "llamacpp"];
  const ENGINE_POLL_MS = 4000;

  function engineSettings() {
    return state.engine && state.engine.settings ? state.engine.settings : null;
  }

  // The reply engine reads inbox aiEnabled; ai-reply "enabled" is kept in step for older builds.
  function aiModeOn() {
    const settings = engineSettings();
    if (settings) return !!settings.aiEnabled;
    return !!configValue("enabled", false);
  }

  function hasRules() {
    return !!(state.rules && state.rules.length);
  }

  function chipHtml() {
    const data = state.engine;
    if (!data) return `<span class="ux20-chip">${esc(t("aiReply.desk.checking"))}</span>`;
    if (!data.running) return `<span class="ux20-chip paused" role="status"><span class="ux20-dot"></span>${esc(t("aiReply.desk.paused"))}</span>`;
    if (!data.connected) return `<span class="ux20-chip warn" role="status"><span class="ux20-dot"></span>${esc(t("aiReply.desk.running"))} · ${esc(t("aiReply.desk.waiting"))}</span>`;
    return `<span class="ux20-chip ok" role="status"><span class="ux20-dot"></span>${esc(t("aiReply.desk.running"))} · ${esc(t("aiReply.desk.today", { count: ui.num(Number(data.repliesToday) || 0) }))}</span>`;
  }

  function deskToggleHtml() {
    if (!state.engine) return "";
    const running = !!state.engine.running;
    return `<button type="button" class="button ${running ? "secondary" : "primary"}" id="ai-desk-toggle" data-action="ai-desk-toggle" ${state.toggling ? "disabled" : ""}>${icon(running ? "pause" : "play")}${esc(t(running ? "aiReply.desk.pause" : "aiReply.desk.start"))}</button>`;
  }

  function recentList() {
    return state.engine && Array.isArray(state.engine.recent) ? state.engine.recent : [];
  }

  // Conversations newest first; each holds its entries oldest first.
  function conversations() {
    const map = new Map();
    recentList().forEach((entry) => {
      const key = String(entry.chat || entry.id || "");
      if (!map.has(key)) map.set(key, { key: key, entries: [] });
      map.get(key).entries.unshift(entry);
    });
    return Array.from(map.values());
  }

  function whoLabel(entry) {
    if (entry.group) return t("aiReply.desk.group");
    if (entry.name) return entry.name;
    return entry.number ? "\u200e+" + entry.number : "—";
  }

  function agoText(value) {
    const time = Date.parse(value || "");
    if (!isFinite(time)) return "";
    const minutes = Math.floor((Date.now() - time) / 60000);
    if (minutes < 1) return t("aiReply.desk.now");
    if (minutes < 60) return t("aiReply.desk.minutes", { n: ui.num(minutes) });
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return t("aiReply.desk.hours", { n: ui.num(hours) });
    return ui.formatDate(value, "date") || "";
  }

  function secondsText(value) {
    const number = Number(value) || 0;
    return t("aiReply.desk.seconds", { value: number.toLocaleString(currentLanguage() === "ar" ? "ar" : "en", { maximumFractionDigits: 1 }) });
  }

  function sourceHtml(entry) {
    const seconds = Number(entry.seconds) > 0 ? " · " + secondsText(entry.seconds) : "";
    if (entry.source === "manual") return `${icon("accounts")}<span>${esc(t("aiReply.desk.byYou"))}</span>`;
    if (entry.source === "voice") return `${icon("audio")}<span>${esc(t("aiReply.desk.byVoice") + seconds)}</span>`;
    if (entry.source === "ai") return `${icon("spark")}<span>${esc(t("aiReply.desk.byAi") + seconds)}</span>`;
    const rule = entry.rule ? t("aiReply.desk.byRule", { rule: entry.rule }) : t("aiReply.desk.byFallback");
    return `${icon("bolt")}<span>${esc(rule + seconds)}</span>`;
  }

  function averageText() {
    const timed = recentList().filter((entry) => entry.source !== "manual" && Number(entry.seconds) > 0);
    if (!timed.length) return "";
    const total = timed.reduce((sum, entry) => sum + Number(entry.seconds), 0);
    const value = Math.round((total / timed.length) * 10) / 10;
    return t("aiReply.desk.avg", { value: value.toLocaleString(currentLanguage() === "ar" ? "ar" : "en", { maximumFractionDigits: 1 }) });
  }

  function inboxHtml() {
    const average = averageText();
    const head = `<div class="ux20-card-head"><h2>${icon("message")}<span>${esc(t("aiReply.desk.recent"))}</span></h2>${average ? `<span class="ux20-chip subtle">${icon("clock")}${esc(average)}</span>` : ""}</div>`;
    if (!state.engine) return head + `<div class="empty-inline">${esc(t("aiReply.desk.checking"))}</div>`;
    const list = conversations();
    if (!list.length) {
      // The Start / Pause button stays in the page header (one main action per screen).
      const running = !!state.engine.running;
      return head + ui.emptyState("message", t("aiReply.desk.emptyTitle"), t(running ? "aiReply.desk.emptyRunning" : "aiReply.desk.emptyPaused"), "");
    }
    if (!list.some((item) => item.key === state.chat)) state.chat = list[0].key;
    const current = list.find((item) => item.key === state.chat);
    const strip = list.slice(0, 12).map((item) => {
      const last = item.entries[item.entries.length - 1];
      const lastIncoming = item.entries.slice().reverse().find((entry) => entry.incoming) || last;
      const active = item.key === state.chat;
      return `<button type="button" class="ux20-thread${active ? " active" : ""}" data-action="ai-desk-thread" data-chat="${esc(item.key)}" aria-pressed="${active ? "true" : "false"}">
        <span class="ux20-thread-top"><strong dir="auto">${esc(whoLabel(last))}</strong><span class="ux20-ago">${esc(agoText(last.at))}</span></span>
        <span class="ux20-thread-text" dir="auto">${esc(lastIncoming.incoming || lastIncoming.reply || "")}</span>
      </button>`;
    }).join("");
    const first = current.entries[0];
    const who = `<bdi>${esc(whoLabel(first))}</bdi>` + (!first.group && first.name && first.number ? ` · <bdi dir="ltr">+${esc(first.number)}</bdi>` : "");
    const messages = current.entries.map((entry) => {
      const incoming = entry.incoming ? `<div class="ux20-msg in"><div class="ux20-bubble" dir="auto">${esc(entry.incoming)}</div></div>` : "";
      return incoming + `<div class="ux20-msg out"><span class="ux20-meta">${sourceHtml(entry)}<span class="ux20-ago">${esc(agoText(entry.at))}</span></span><div class="ux20-bubble" dir="auto">${esc(entry.reply)}</div></div>`;
    }).join("");
    const latest = current.entries[current.entries.length - 1];
    const follow = first.group
      ? `<p class="text-xs subtle mt-12">${esc(t("aiReply.desk.followGroup"))}</p>`
      : `<div class="ux20-follow">
          <input id="ai-desk-follow" type="text" dir="auto" maxlength="4000" placeholder="${esc(t("aiReply.desk.followPlaceholder"))}" aria-label="${esc(t("aiReply.desk.followPlaceholder"))}" ${state.following ? "disabled" : ""}>
          <button type="button" class="button secondary" data-action="ai-desk-follow" data-id="${esc(latest.id)}" data-keep-label ${state.following ? "disabled" : ""}>${icon("arrow")}${esc(t(state.following ? "aiReply.desk.followSending" : "aiReply.desk.followSend"))}</button>
        </div>`;
    return head + `<div class="ux20-threads" role="list">${strip}</div>
      <div class="ux20-thread-view">
        <span class="ux20-who">${who}</span>
        ${messages}
      </div>
      ${follow}
      <p class="text-xs subtle mt-8">${esc(t("aiReply.desk.memoryNote"))}</p>`;
  }

  function modeHtml() {
    const on = aiModeOn();
    const provider = String(configValue("provider", "ollama"));
    const keyMissing = on && !configValue("hasApiKey", false) && LOCAL_PROVIDERS.indexOf(provider) < 0;
    return `<span class="ux20-label" id="ai-desk-how">${esc(t("aiReply.desk.how"))}</span>
      <div class="ux20-seg" role="group" aria-labelledby="ai-desk-how">
        <button type="button" data-action="ai-desk-mode" data-mode="rules" aria-pressed="${on ? "false" : "true"}">${icon("bolt")}${esc(t("aiReply.desk.modeRules"))}</button>
        <button type="button" data-action="ai-desk-mode" data-mode="ai" aria-pressed="${on ? "true" : "false"}">${icon("spark")}${esc(t("aiReply.desk.modeAi"))}</button>
      </div>
      <p class="ux20-hint">${esc(t(on ? "aiReply.enabledDesc" : "aiReply.desk.modeRulesHint"))}</p>
      ${keyMissing ? `<div class="notice warning mt-8">${icon("alert")}<span>${esc(t("aiReply.desk.keyMissing"))}</span></div>` : ""}`;
  }

  function rulesHtml() {
    const label = `<span class="ux20-label">${icon("bolt")}${esc(t("aiReply.desk.triggers"))}</span>`;
    if (state.rulesError) return label + `<p class="ux20-hint">${esc(state.rulesError)}</p>`;
    if (!state.rules) return label + `<p class="ux20-hint">${esc(t("aiReply.desk.checking"))}</p>`;
    if (!state.rules.length) {
      return label + `<p class="ux20-hint">${esc(t("aiReply.desk.noRules"))}</p>
        <div class="ux20-row-end"><button type="button" class="button secondary small" data-action="ai-desk-rules">${icon("plus")}${esc(t("aiReply.desk.addRule"))}</button></div>`;
    }
    const active = state.rules.filter((rule) => rule.active);
    const words = active.filter((rule) => !rule.fallback && rule.sender).map((rule) => rule.sender);
    const shown = words.slice(0, 8);
    const tags = shown.map((word) => `<span class="ux20-tag" dir="auto">${esc(word)}</span>`).join("")
      + (words.length > shown.length ? `<span class="ux20-tag more">${esc(t("aiReply.desk.more", { count: ui.num(words.length - shown.length) }))}</span>` : "")
      + (active.some((rule) => rule.fallback) ? `<span class="ux20-tag fallback">${esc(t("aiReply.desk.byFallback"))}</span>` : "");
    return label + (tags ? `<div class="ux20-tags">${tags}</div>` : "")
      + `<div class="ux20-row-between"><span class="ux20-hint">${esc(t("aiReply.desk.rulesCount", { active: ui.num(active.length), total: ui.num(state.rules.length) }))}</span>
        <button type="button" class="button ghost small" data-action="ai-desk-rules" data-keep-label>${icon("settings")}${esc(t("aiReply.desk.manageRules"))}</button></div>`;
  }

  function paintDesk() {
    if (!document.getElementById("ai-desk-inbox")) return;
    const chip = document.getElementById("ai-desk-chip");
    if (chip) chip.innerHTML = chipHtml();
    const actions = document.getElementById("ai-desk-actions");
    if (actions) actions.innerHTML = deskToggleHtml();
    const mode = document.getElementById("ai-desk-mode");
    if (mode) mode.innerHTML = modeHtml();
    const rules = document.getElementById("ai-desk-rules");
    if (rules) rules.innerHTML = rulesHtml();
    paintInbox(false);
  }

  // Repaints the conversation list only when it changed, keeping a typed follow-up and its focus.
  function paintInbox(force) {
    const host = document.getElementById("ai-desk-inbox");
    if (!host) return;
    const signature = JSON.stringify([state.chat, state.following, !!(state.engine && state.engine.running), recentList().map((entry) => entry.id + agoText(entry.at))]);
    if (!force && host.getAttribute("data-sig") === signature) return;
    const input = document.getElementById("ai-desk-follow");
    const typed = input ? input.value : "";
    const focused = !!input && document.activeElement === input;
    host.innerHTML = inboxHtml();
    host.setAttribute("data-sig", signature);
    const next = document.getElementById("ai-desk-follow");
    if (next && typed) next.value = typed;
    if (next && focused) next.focus();
    const view = host.querySelector(".ux20-thread-view");
    if (view) view.scrollTop = view.scrollHeight;
  }

  function loadEngine() {
    if (state.engineLoading) return;
    state.engineLoading = true;
    bridge.send("inbox.state", {}, 15000).then((data) => {
      state.engine = data || null;
      paintDesk();
      startEnginePoll();
    }).catch(() => {
      // The page still works without the engine (settings and Try it); the chip says it is checking.
    }).finally(() => {
      state.engineLoading = false;
    });
  }

  function stopEnginePoll() {
    if (state.engineTimer) {
      clearInterval(state.engineTimer);
      state.engineTimer = null;
    }
  }

  function startEnginePoll() {
    stopEnginePoll();
    state.engineTimer = setInterval(() => {
      if (!document.getElementById("ai-desk-inbox")) {
        stopEnginePoll();
        return;
      }
      if (document.hidden || state.engineBusy) return;
      state.engineBusy = true;
      bridge.send("inbox.state", {}, 15000).then((data) => {
        if (data && typeof data.running === "boolean") state.engine = data;
        const chip = document.getElementById("ai-desk-chip");
        if (chip) chip.innerHTML = chipHtml();
        paintInbox(false);
      }).catch(() => { }).finally(() => {
        state.engineBusy = false;
      });
    }, ENGINE_POLL_MS);
  }

  function loadRules() {
    if (state.rulesLoading) return;
    state.rulesLoading = true;
    bridge.send("auto-reply.list", {}).then((data) => {
      state.rules = data && Array.isArray(data.rules) ? data.rules : [];
      state.rulesError = "";
    }).catch((error) => {
      state.rulesError = (error && error.message) || t("aiReply.desk.rulesFailed");
    }).finally(() => {
      state.rulesLoading = false;
      state.rulesAt = Date.now();
      const host = document.getElementById("ai-desk-rules");
      if (host) host.innerHTML = rulesHtml();
    });
  }

  function toggleEngine() {
    if (!state.engine || state.toggling) return;
    const running = !!state.engine.running;
    state.toggling = true;
    paintDesk();
    bridge.send(running ? "inbox.stop" : "inbox.start", {}, 30000).then((data) => {
      if (data && typeof data.running === "boolean") state.engine = data;
      toast(t(running ? "aiReply.desk.stopped" : "aiReply.desk.started"), "success");
    }).catch((error) => {
      toast((error && error.message) || t("aiReply.failed"), "error");
    }).finally(() => {
      state.toggling = false;
      paintDesk();
      paintInbox(true);
    });
  }

  function setMode(element) {
    const on = element.getAttribute("data-mode") === "ai";
    if (on === aiModeOn()) return;
    bridge.send("inbox.save", { aiEnabled: on }, 20000).then((data) => {
      if (data && typeof data.running === "boolean") state.engine = data;
      if (state.config) state.config.enabled = on;
      const mode = document.getElementById("ai-desk-mode");
      if (mode) mode.innerHTML = modeHtml();
      toast(t(on ? "aiReply.desk.aiOn" : "aiReply.desk.aiOff"), "success");
    }).catch((error) => {
      toast((error && error.message) || t("aiReply.failed"), "error");
    });
  }

  function selectThread(element) {
    state.chat = element.getAttribute("data-chat") || "";
    paintInbox(true);
  }

  function sendFollow(element) {
    const input = document.getElementById("ai-desk-follow");
    const text = input ? input.value.trim() : "";
    if (!text) {
      toast(t("aiReply.desk.followEmpty"), "error");
      if (input) input.focus();
      return;
    }
    if (state.following) return;
    state.following = true;
    paintInbox(true);
    bridge.send("inbox.send-manual", { id: element.getAttribute("data-id") || "", text: text }, 120000).then((data) => {
      if (data && typeof data.running === "boolean") state.engine = data;
      const field = document.getElementById("ai-desk-follow");
      if (field) field.value = "";
      toast(t("aiReply.desk.followSent"), "success");
      state.following = false;
      paintInbox(true);
      const next = document.getElementById("ai-desk-follow");
      if (next) next.value = "";
    }).catch((error) => {
      state.following = false;
      paintInbox(true);
      toast((error && error.message) || t("aiReply.failed"), "error");
    });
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
          <button class="button secondary" data-action="ai-send" ${locked ? "disabled" : ""}>${icon("spark")}${esc(state.busy ? t("aiReply.thinking") : t("aiReply.send"))}</button>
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
      enabled: aiModeOn(),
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
        if (state.engine) bridge.send("inbox.save", { aiEnabled: !!fields.enabled }, 20000).catch(() => { });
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
    if (!state.engine) loadEngine();
    else {
      paintInbox(true);
      startEnginePoll();
      bridge.send("inbox.state", {}, 15000).then((data) => { if (data && typeof data.running === "boolean") { state.engine = data; paintDesk(); } }).catch(() => { });
    }
    if (!state.rulesLoading && (!state.rules || Date.now() - state.rulesAt > 10000)) loadRules();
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
    const setupFirst = !!state.config && !configValue("hasApiKey", false) && !hasRules();
    return `<div class="page ux20-desk">
      <div class="page-header">
        <div><div class="ux20-title-row"><h1>${esc(t("aiReply.title"))}${ui.tip(t("aiReply.subtitle"))}</h1><span id="ai-desk-chip">${chipHtml()}</span></div></div>
        <div class="header-actions" id="ai-desk-actions">${deskToggleHtml()}</div>
      </div>
      ${statusLine()}
      <div class="ux20-desk-grid${setupFirst ? " setup-first" : ""}">
        <section class="ux20-desk-main">
          <div class="card pad ux20-inbox" id="ai-desk-inbox">${inboxHtml()}</div>
          <div id="ai-chat-card">${chatCard()}</div>
        </section>
        <section class="ux20-desk-side-col">${setupCard()}</section>
      </div>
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
      "ai-prompt-delete": deletePrompt,
      "ai-desk-toggle": toggleEngine,
      "ai-desk-mode": setMode,
      "ai-desk-thread": selectThread,
      "ai-desk-follow": sendFollow,
      "ai-desk-rules": function () { location.hash = "auto-reply"; }
    }
  });
})();
