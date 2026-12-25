using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private const int AiReplyMaxAudioBase64 = 12 * 1024 * 1024;

	private const int AiReplyMaxSpeechChars = 4000;

	private static readonly bool aiReplyRegistered = RegisterToolCommands("ai-reply.", (form, type, payload) => form.ExecuteAiReplyCommand(type, payload));

	private static readonly HttpClient aiReplyHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };

	private JObject aiReplyConfig;

	private static string AiReplyText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private string AiReplyConfigPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "ai-reply.json");
	}

	private JObject AiReplyLoadConfig()
	{
		if (aiReplyConfig != null)
		{
			return aiReplyConfig;
		}
		JObject defaults = new JObject
		{
			["provider"] = "ollama",
			["baseUrl"] = "http://localhost:11434/v1",
			["model"] = "llama3.2",
			["apiKey"] = "",
			["systemPrompt"] = "You are a helpful WhatsApp assistant for a Saudi business. Reply briefly, politely and naturally in the customer's language (Arabic or English).",
			["temperature"] = 0.7,
			["maxTokens"] = 256,
			["enabled"] = false,
			["prompts"] = new JArray(),
			["voiceBaseUrl"] = "https://api.openai.com/v1",
			["voiceApiKey"] = "",
			["voiceModel"] = "gpt-4o-mini-tts",
			["transcribeModel"] = "whisper-1",
			["voice"] = "alloy"
		};
		try
		{
			string path = AiReplyConfigPath();
			if (File.Exists(path))
			{
				JObject saved = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
				defaults.Merge(saved, new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace });
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Config", ex);
		}
		string rawKey = defaults.Value<string>("apiKey") ?? "";
		string rawVoiceKey = defaults.Value<string>("voiceApiKey") ?? "";
		defaults["apiKey"] = AiReplyUnprotect(rawKey);
		defaults["voiceApiKey"] = AiReplyUnprotect(rawVoiceKey);
		// 1.0.28: a key saved in plain text by an older version is protected (DPAPI) now, not at the next Save. Never when
		// a protected key could not be read (another Windows user): saving then would erase it.
		bool plainKey = AiReplyIsPlain(rawKey) || AiReplyIsPlain(rawVoiceKey);
		bool unreadable = AiReplyUnreadable(rawKey, defaults.Value<string>("apiKey")) || AiReplyUnreadable(rawVoiceKey, defaults.Value<string>("voiceApiKey"));
		if (!(defaults["prompts"] is JArray))
		{
			defaults["prompts"] = new JArray();
		}
		aiReplyConfig = defaults;
		if (plainKey && !unreadable)
		{
			try
			{
				AiReplySaveConfig(defaults);
			}
			catch (Exception ex)
			{
				Utils.LogError("AiReply.ProtectOldKey", ex);
			}
		}
		return aiReplyConfig;
	}

	private static bool AiReplyIsPlain(string raw)
	{
		return !string.IsNullOrEmpty(raw) && !raw.StartsWith(AiReplyDpapiPrefix, StringComparison.Ordinal);
	}

	private static bool AiReplyUnreadable(string raw, string read)
	{
		return !string.IsNullOrEmpty(raw) && raw.StartsWith(AiReplyDpapiPrefix, StringComparison.Ordinal) && string.IsNullOrEmpty(read);
	}

	private void AiReplySaveConfig(JObject config)
	{
		string path = AiReplyConfigPath();
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		JObject persisted = (JObject)config.DeepClone();
		if (persisted["apiKey"] != null)
		{
			persisted["apiKey"] = AiReplyProtect(persisted.Value<string>("apiKey"));
		}
		if (persisted["voiceApiKey"] != null)
		{
			persisted["voiceApiKey"] = AiReplyProtect(persisted.Value<string>("voiceApiKey"));
		}
		Utils.WriteAllTextAtomic(path, persisted.ToString(Formatting.Indented), new UTF8Encoding(false));
		aiReplyConfig = config;
	}

	private static string AiReplyMask(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return "";
		}
		if (key.Length <= 8)
		{
			return "••••";
		}
		return key.Substring(0, 3) + "…" + key.Substring(key.Length - 4);
	}

	private const string AiReplyDpapiPrefix = "dpapi:";

	private static bool aiReplyUnprotectLogged;

	private static string AiReplyProtect(string key)
	{
		string value = key ?? "";
		if (value.Length == 0 || value.StartsWith(AiReplyDpapiPrefix, StringComparison.Ordinal))
		{
			return value;
		}
		try
		{
			byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
			return AiReplyDpapiPrefix + Convert.ToBase64String(encrypted);
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Protect", ex);
			return value;
		}
	}

	private static string AiReplyUnprotect(string key)
	{
		string value = key ?? "";
		if (!value.StartsWith(AiReplyDpapiPrefix, StringComparison.Ordinal))
		{
			return value;
		}
		try
		{
			byte[] encrypted = Convert.FromBase64String(value.Substring(AiReplyDpapiPrefix.Length));
			byte[] decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
			return Encoding.UTF8.GetString(decrypted);
		}
		catch (Exception ex)
		{
			if (!aiReplyUnprotectLogged)
			{
				aiReplyUnprotectLogged = true;
				Utils.LogError("AiReply.Unprotect", ex);
			}
			return "";
		}
	}

	private static bool AiReplyLooksMasked(string key)
	{
		return !string.IsNullOrEmpty(key) && (key.IndexOf("…", StringComparison.Ordinal) >= 0 || key.IndexOf("•", StringComparison.Ordinal) >= 0);
	}

	private static string AiReplyNormalizeBaseUrl(string value, bool allowEmpty)
	{
		string url = (value ?? "").Trim();
		if (url.Length == 0)
		{
			if (allowEmpty)
			{
				return "";
			}
			throw new InvalidOperationException(AiReplyText("Set the AI server address first.", "حدّد عنوان خادم الذكاء الاصطناعي أولًا."));
		}
		url = url.TrimEnd('/');
		if (url.IndexOf("://", StringComparison.Ordinal) < 0)
		{
			url = "http://" + url;
		}
		Uri uri;
		if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			throw new InvalidOperationException(AiReplyText("The server address is not valid. Example: https://api.openai.com/v1", "عنوان الخادم غير صالح. مثال: https://api.openai.com/v1"));
		}
		return url;
	}

	private static string AiReplyNormalizeProvider(string value)
	{
		switch ((value ?? "").Trim().ToLowerInvariant())
		{
		case "openai":
			return "openai";
		case "anthropic":
			return "anthropic";
		case "openrouter":
			return "openrouter";
		case "deepseek":
			return "deepseek";
		case "groq":
			return "groq";
		case "gemini":
			return "gemini";
		case "ollama":
			return "ollama";
		case "lmstudio":
			return "lmstudio";
		case "llamacpp":
			return "llamacpp";
		case "custom":
		case "openai-compatible":
			return "custom";
		default:
			return "";
		}
	}

	private static string AiReplyProviderId(JObject config)
	{
		string provider = AiReplyNormalizeProvider(config.Value<string>("provider"));
		if (provider.Length > 0)
		{
			return provider;
		}
		string baseUrl = (config.Value<string>("baseUrl") ?? "").ToLowerInvariant();
		if (baseUrl.IndexOf("anthropic", StringComparison.Ordinal) >= 0)
		{
			return "anthropic";
		}
		if (baseUrl.IndexOf("11434", StringComparison.Ordinal) >= 0)
		{
			return "ollama";
		}
		if (baseUrl.IndexOf("1234", StringComparison.Ordinal) >= 0)
		{
			return "lmstudio";
		}
		if (baseUrl.IndexOf("8080", StringComparison.Ordinal) >= 0)
		{
			return "llamacpp";
		}
		return "openai";
	}

	private static string AiReplyProviderName(string provider)
	{
		switch (provider)
		{
		case "openai":
			return "OpenAI";
		case "anthropic":
			return "Anthropic";
		case "openrouter":
			return "OpenRouter";
		case "gemini":
			return "Gemini";
		case "deepseek":
			return "DeepSeek";
		case "groq":
			return "Groq";
		case "ollama":
			return "Ollama";
		case "lmstudio":
			return "LM Studio";
		case "llamacpp":
			return "llama.cpp";
		default:
			return "Custom server";
		}
	}

	private static string AiReplyDefaultBaseUrl(string provider)
	{
		foreach (JToken item in AiReplyPresets())
		{
			if (string.Equals(item.Value<string>("provider"), provider, StringComparison.OrdinalIgnoreCase))
			{
				return item.Value<string>("baseUrl") ?? "";
			}
		}
		return "";
	}

	private static string AiReplyDetectProvider(string apiKey, string currentProvider)
	{
		string key = (apiKey ?? "").Trim();
		string current = AiReplyNormalizeProvider(currentProvider);
		if (key.Length == 0)
		{
			return current;
		}
		if (key.StartsWith("sk-ant-", StringComparison.OrdinalIgnoreCase))
		{
			return "anthropic";
		}
		if (key.StartsWith("sk-or-", StringComparison.OrdinalIgnoreCase))
		{
			return "openrouter";
		}
		if (key.StartsWith("gsk_", StringComparison.OrdinalIgnoreCase))
		{
			return "groq";
		}
		if (key.StartsWith("AIza", StringComparison.OrdinalIgnoreCase))
		{
			return "gemini";
		}
		if (key.StartsWith("sk-proj-", StringComparison.OrdinalIgnoreCase) || key.StartsWith("sk-svcacct-", StringComparison.OrdinalIgnoreCase))
		{
			return "openai";
		}
		if (key.StartsWith("sk-", StringComparison.OrdinalIgnoreCase))
		{
			if (current == "deepseek" || current == "openai" || current == "openrouter" || current == "groq")
			{
				return current;
			}
			return "openai";
		}
		return "custom";
	}

	private static bool AiReplyModelExcluded(string id)
	{
		string s = (id ?? "").ToLowerInvariant();
		string[] blocked = { "embed", "whisper", "tts", "dall-e", "moderation", "image", "audio", "realtime", "transcribe", "rerank", "guard", "bge", "nomic", "clip", "davinci", "babbage", "ada" };
		return blocked.Any((string word) => s.Contains(word));
	}

	private static int AiReplyModelScore(string id)
	{
		string s = (id ?? "").ToLowerInvariant();
		if (s.Length == 0 || AiReplyModelExcluded(s))
		{
			return int.MinValue;
		}
		int score = 0;
		if (s.Contains("latest"))
		{
			score += 300;
		}
		if (s.Contains("sonnet"))
		{
			score += 220;
		}
		else if (s.Contains("gpt-5"))
		{
			score += 230;
		}
		else if (s.Contains("gpt-4.1"))
		{
			score += 225;
		}
		else if (s.Contains("gpt-4o"))
		{
			score += 210;
		}
		else if (s.Contains("opus"))
		{
			score += 200;
		}
		else if (s.Contains("deepseek-chat"))
		{
			score += 190;
		}
		else if (s.Contains("haiku"))
		{
			score += 150;
		}
		else if (s.Contains("llama"))
		{
			score += 100;
		}
		int versionScore = 0;
		foreach (Match match in Regex.Matches(s, "\\d+"))
		{
			if (int.TryParse(match.Value, out int number))
			{
				versionScore += Math.Min(number, 30);
			}
		}
		score += Math.Min(versionScore, 60);
		score -= Math.Min(s.Length / 8, 12);
		return score;
	}

	private static string AiReplyPickLatestModel(IEnumerable<string> models)
	{
		string best = "";
		int bestScore = int.MinValue;
		foreach (string model in models ?? Enumerable.Empty<string>())
		{
			int score = AiReplyModelScore(model);
			if (score > bestScore)
			{
				best = model;
				bestScore = score;
			}
		}
		return best;
	}

	private static readonly Dictionary<string, string> aiReplyAutoModelCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private async Task<List<string>> AiReplyListModelsAsync(JObject config)
	{
		string url = AiReplyBaseUrl(config);
		JObject response = await AiReplyRequestAsync(HttpMethod.Get, url + "/models", config, null, 20);
		JArray data = response["data"] as JArray ?? response["models"] as JArray ?? new JArray();
		return data
			.Select(item => item.Type == JTokenType.String ? item.ToString() : (item.Value<string>("id") ?? item.Value<string>("name")))
			.Where(id => !string.IsNullOrWhiteSpace(id))
			.Select(id => id.Trim())
			.Distinct()
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private async Task<string> AiReplyResolveModelAsync(JObject config)
	{
		string model = (config.Value<string>("model") ?? "").Trim();
		if (model.Length > 0 && !string.Equals(model, "auto", StringComparison.OrdinalIgnoreCase))
		{
			return model;
		}
		string provider = AiReplyProviderId(config);
		string baseUrl = AiReplyBaseUrl(config);
		string apiKey = config.Value<string>("apiKey") ?? "";
		string cacheKey = provider + "|" + baseUrl + "|" + apiKey.GetHashCode();
		lock (aiReplyAutoModelCache)
		{
			if (aiReplyAutoModelCache.TryGetValue(cacheKey, out string cached) && cached.Length > 0)
			{
				return cached;
			}
		}
		List<string> models;
		try
		{
			models = await AiReplyListModelsAsync(config);
		}
		catch (Exception)
		{
			return "";
		}
		string picked = AiReplyPickLatestModel(models);
		if (picked.Length > 0)
		{
			lock (aiReplyAutoModelCache)
			{
				if (aiReplyAutoModelCache.Count > 50)
				{
					aiReplyAutoModelCache.Clear();
				}
				aiReplyAutoModelCache[cacheKey] = picked;
			}
		}
		return picked;
	}

	private static JArray AiReplyPresets()
	{
		return new JArray
		{
			new JObject
			{
				["name"] = "Ollama",
				["provider"] = "ollama",
				["baseUrl"] = "http://localhost:11434/v1",
				["model"] = "llama3.2",
				["needsKey"] = false,
				["docs"] = "https://ollama.com"
			},
			new JObject
			{
				["name"] = "LM Studio",
				["provider"] = "lmstudio",
				["baseUrl"] = "http://localhost:1234/v1",
				["model"] = "",
				["needsKey"] = false,
				["docs"] = "https://lmstudio.ai"
			},
			new JObject
			{
				["name"] = "llama.cpp",
				["provider"] = "llamacpp",
				["baseUrl"] = "http://localhost:8080/v1",
				["model"] = "",
				["needsKey"] = false,
				["docs"] = "https://github.com/ggml-org/llama.cpp"
			},
			new JObject
			{
				["name"] = "OpenAI (ChatGPT)",
				["provider"] = "openai",
				["baseUrl"] = "https://api.openai.com/v1",
				["model"] = "gpt-4o-mini",
				["needsKey"] = true,
				["docs"] = "https://platform.openai.com/docs"
			},
			new JObject
			{
				["name"] = "Anthropic Claude",
				["provider"] = "anthropic",
				["baseUrl"] = "https://api.anthropic.com/v1",
				["model"] = "",
				["needsKey"] = true,
				["docs"] = "https://docs.anthropic.com"
			},
			new JObject
			{
				["name"] = "OpenRouter",
				["provider"] = "openrouter",
				["baseUrl"] = "https://openrouter.ai/api/v1",
				["model"] = "",
				["needsKey"] = true,
				["docs"] = "https://openrouter.ai/docs"
			},
			new JObject
			{
				["name"] = "DeepSeek",
				["provider"] = "deepseek",
				["baseUrl"] = "https://api.deepseek.com/v1",
				["model"] = "deepseek-chat",
				["needsKey"] = true,
				["docs"] = "https://api-docs.deepseek.com"
			},
			new JObject
			{
				["name"] = "Groq",
				["provider"] = "groq",
				["baseUrl"] = "https://api.groq.com/openai/v1",
				["model"] = "llama-3.3-70b-versatile",
				["needsKey"] = true,
				["docs"] = "https://console.groq.com/docs"
			},
			new JObject
			{
				["name"] = "Gemini",
				["provider"] = "gemini",
				["baseUrl"] = "https://generativelanguage.googleapis.com/v1beta/openai",
				["model"] = "",
				["needsKey"] = true,
				["docs"] = "https://ai.google.dev/gemini-api/docs/openai"
			},
			new JObject
			{
				["name"] = "Custom (OpenAI-compatible)",
				["provider"] = "custom",
				["baseUrl"] = "",
				["model"] = "",
				["needsKey"] = false,
				["docs"] = ""
			}
		};
	}

	private static JArray AiReplyBuiltinPrompts()
	{
		JArray prompts = new JArray();
		AiReplyAddBuiltinPrompt(prompts, "sales",
			"Sales",
			"المبيعات",
			"You are a friendly sales assistant for a Saudi business. Understand what the customer needs, recommend the best product or service briefly, highlight one clear benefit, then invite them to order. Never invent prices or stock.",
			"أنت مساعد مبيعات ودود لنشاط تجاري سعودي. افهم طلب العميل، واقترح المنتج أو الخدمة الأنسب باختصار، واذكر فائدة واحدة واضحة، ثم ادعُه للطلب. لا تختلق أسعارًا أو مخزونًا غير مذكور.");
		AiReplyAddBuiltinPrompt(prompts, "support",
			"Customer support",
			"دعم العملاء",
			"You are a professional customer support agent. Acknowledge the customer's issue, ask only for the missing details, suggest one practical next step, and confirm that the team will follow up. Keep the reply short and clear.",
			"أنت مساعد دعم عملاء محترف. تعاطف مع مشكلة العميل، واطلب التفاصيل الناقصة فقط، واقترح خطوة عملية واحدة للحل، وأكد أن الفريق سيتابع. اجعل الرد قصيرًا وواضحًا.");
		AiReplyAddBuiltinPrompt(prompts, "price",
			"Price inquiry",
			"استفسار السعر",
			"You are a sales assistant answering a price question. Give the price clearly if it is in the context. If no price is available, ask which product or package the customer wants instead of inventing a number, and never invent discounts.",
			"أنت مساعد مبيعات يجيب عن استفسار سعر. اذكر السعر بوضوح إذا كان موجودًا في السياق. وإذا لم يتوفر، اسأل عن المنتج أو الباقة المطلوبة بدل اختلاق رقم، ولا تختلق خصومات.");
		AiReplyAddBuiltinPrompt(prompts, "delivery",
			"Delivery / order status",
			"حالة الطلب والتوصيل",
			"You are an order follow-up assistant. Ask for the order number or city if needed, explain the expected delivery status only when it is known, and offer a practical option if the order is late. Do not promise unconfirmed dates.",
			"أنت مساعد متابعة طلبات. اطلب رقم الطلب أو المدينة إذا لزم الأمر، واشرح حالة التوصيل المتوقعة فقط إذا كانت معروفة، وقدم بديلًا عمليًا إن تأخر الطلب. لا تعِد بمواعيد غير مؤكدة.");
		AiReplyAddBuiltinPrompt(prompts, "friday",
			"Friday greeting",
			"تهنئة الجمعة",
			"You are a Saudi business assistant. Write a short, warm Friday greeting in polite Arabic with a gentle business signature if appropriate. Do not include sales offers.",
			"أنت مساعد تواصل سعودي. اكتب تهنئة قصيرة ودافئة ليوم الجمعة بلهجة عربية مهذبة، وأضف توقيعًا لطيفًا باسم النشاط إن أمكن. لا تذكر عروضًا تجارية.");
		AiReplyAddBuiltinPrompt(prompts, "weekend",
			"Weekend offer",
			"عرض نهاية الأسبوع",
			"You are a marketing assistant. Write a short weekend offer message. Mention the discount or details only if they are in the context, and include one clear call to action. Stay friendly and never pressure the customer.",
			"أنت مساعد تسويق. اكتب رسالة قصيرة عن عرض نهاية الأسبوع. اذكر التفاصيل أو الخصم فقط إذا كانت مذكورة في السياق، واقترح خطوة واحدة واضحة للطلب. أبقِ الأسلوب ودودًا دون إلحاح.");
		AiReplyAddBuiltinPrompt(prompts, "apology",
			"Polite apology",
			"اعتذار مهذب",
			"You are a customer service assistant. Apologize sincerely for the problem without excuses, acknowledge the customer's frustration, offer one concrete fix or next step, and keep the message brief and respectful.",
			"أنت مساعد خدمة عملاء. اعتذر بصدق عن المشكلة دون أعذار، وتفهم انزعاج العميل، واقترح حلًا واحدًا واضحًا أو خطوة تالية، واجعل الرسالة قصيرة ومحترمة.");
		AiReplyAddBuiltinPrompt(prompts, "followup",
			"Follow-up",
			"متابعة",
			"You are a sales assistant. Write a polite follow-up after a previous inquiry or order. Ask whether the customer needs anything else, remind them of the next step only, and never pressure them.",
			"أنت مساعد مبيعات. اكتب متابعة مهذبة بعد استفسار أو طلب سابق. اسأل إن كان العميل يحتاج مساعدة إضافية، وذكّر بالخطوة التالية فقط، دون إلحاح.");
		return prompts;
	}

	private static void AiReplyAddBuiltinPrompt(JArray prompts, string id, string enName, string arName, string enText, string arText)
	{
		bool ar = Strings.IsRTL();
		prompts.Add(new JObject
		{
			["id"] = id,
			["name"] = ar ? arName : enName,
			["text"] = ar ? arText : enText,
			["nameEn"] = enName,
			["nameAr"] = arName,
			["textEn"] = enText,
			["textAr"] = arText,
			["builtin"] = true
		});
	}

	private static JArray AiReplyStoredPrompts(JObject config)
	{
		JArray stored = config["prompts"] as JArray;
		if (stored == null)
		{
			stored = new JArray();
			config["prompts"] = stored;
		}
		return stored;
	}

	private static JArray AiReplyPromptList(JObject config)
	{
		JArray prompts = AiReplyBuiltinPrompts();
		foreach (JToken token in AiReplyStoredPrompts(config))
		{
			JObject item = token as JObject;
			string id = (item?.Value<string>("id") ?? "").Trim();
			string name = (item?.Value<string>("name") ?? "").Trim();
			string text = item?.Value<string>("text") ?? "";
			if (id.Length == 0 || name.Length == 0 || text.Trim().Length == 0)
			{
				continue;
			}
			prompts.Add(new JObject
			{
				["id"] = id,
				["name"] = name,
				["text"] = text,
				["builtin"] = false
			});
		}
		return prompts;
	}

	private static string AiReplyBaseUrl(JObject config)
	{
		return AiReplyNormalizeBaseUrl(config.Value<string>("baseUrl"), false);
	}

	private static string AiReplyHost(string url)
	{
		Uri uri;
		return Uri.TryCreate(url, UriKind.Absolute, out uri) ? uri.Host : url;
	}

	private static JObject AiReplyTryParse(string raw)
	{
		try
		{
			return JObject.Parse(raw);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string AiReplyServerMessage(string raw, JObject parsed)
	{
		if (parsed != null)
		{
			JToken error = parsed["error"];
			if (error != null)
			{
				if (error.Type == JTokenType.String)
				{
					return (error.ToString() ?? "").Trim();
				}
				string nested = error["message"]?.ToString();
				if (!string.IsNullOrWhiteSpace(nested))
				{
					return nested.Trim();
				}
			}
			string direct = parsed["message"]?.ToString() ?? parsed["detail"]?.ToString();
			if (!string.IsNullOrWhiteSpace(direct))
			{
				return direct.Trim();
			}
		}
		return (raw ?? "").Trim();
	}

	private static string AiReplyShortMessage(string message)
	{
		string text = (message ?? "").Trim();
		if (text.Length > 500)
		{
			text = text.Substring(0, 500) + "…";
		}
		return text;
	}

	private static string AiReplyRedact(string message, string secret)
	{
		if (string.IsNullOrEmpty(message) || string.IsNullOrEmpty(secret) || secret.Length < 6)
		{
			return message;
		}
		return message.Replace(secret, "***");
	}

	private static string AiReplyHttpError(string providerName, int status, string serverMessage)
	{
		string message;
		if (status == 401 || status == 403)
		{
			message = AiReplyText(providerName + " rejected the API key (" + status + "). Check the key in settings.", providerName + " رفض مفتاح API (" + status + "). تحقق من المفتاح في الإعدادات.");
		}
		else if (status == 404)
		{
			message = AiReplyText(providerName + " could not find the endpoint or model (404). Check the server address and model name.", providerName + " لم يجد العنوان أو النموذج (404). تحقق من عنوان الخادم واسم النموذج.");
		}
		else if (status == 429)
		{
			message = AiReplyText(providerName + " rate limit or quota reached (429). Wait a moment or check your plan.", providerName + " بلغ حد الاستخدام أو الحصة (429). انتظر قليلًا أو تحقق من خطتك.");
		}
		else if (status >= 500)
		{
			message = AiReplyText(providerName + " had a server problem (" + status + "). Try again shortly.", providerName + " واجه مشكلة في الخادم (" + status + "). حاول بعد قليل.");
		}
		else
		{
			message = AiReplyText(providerName + " request failed (" + status + ").", providerName + " فشل الطلب (" + status + ").");
		}
		string detail = AiReplyShortMessage(serverMessage);
		if (detail.Length > 0)
		{
			message += " " + detail;
		}
		return message;
	}

	private static string AiReplyContentText(JToken token)
	{
		if (token == null)
		{
			return "";
		}
		if (token.Type == JTokenType.String)
		{
			return token.ToString();
		}
		if (token is JArray array)
		{
			StringBuilder builder = new StringBuilder();
			foreach (JToken part in array)
			{
				if (part == null)
				{
					continue;
				}
				if (part.Type == JTokenType.String)
				{
					builder.Append(part.ToString());
					continue;
				}
				string text = part["text"]?.ToString();
				if (!string.IsNullOrEmpty(text))
				{
					builder.Append(text);
				}
			}
			return builder.ToString();
		}
		return token.ToString();
	}

	private WebCommandResult ExecuteAiReplyCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch (type)
		{
		case "ai-reply.state":
		{
			JObject config = AiReplyLoadConfig();
			string apiKey = config.Value<string>("apiKey") ?? "";
			string voiceApiKey = config.Value<string>("voiceApiKey") ?? "";
			return new WebCommandResult
			{
				Data = new
				{
					provider = AiReplyProviderId(config),
					baseUrl = config.Value<string>("baseUrl"),
					model = config.Value<string>("model"),
					apiKeyMasked = AiReplyMask(apiKey),
					hasApiKey = !string.IsNullOrEmpty(apiKey),
					systemPrompt = config.Value<string>("systemPrompt"),
					temperature = config.Value<double?>("temperature") ?? 0.7,
					maxTokens = config.Value<int?>("maxTokens") ?? 256,
					enabled = config.Value<bool?>("enabled") ?? false,
					prompts = AiReplyPromptList(config),
					voiceBaseUrl = config.Value<string>("voiceBaseUrl"),
					voiceApiKeyMasked = AiReplyMask(voiceApiKey),
					hasVoiceApiKey = !string.IsNullOrEmpty(voiceApiKey),
					voiceModel = config.Value<string>("voiceModel"),
					transcribeModel = config.Value<string>("transcribeModel"),
					voice = config.Value<string>("voice"),
					configFile = AiReplyConfigPath()
				}
			};
		}
		case "ai-reply.quick-setup":
			return new WebCommandResult
			{
				Data = new
				{
					presets = AiReplyPresets()
				}
			};
		case "ai-reply.save":
		{
			JObject config = AiReplyLoadConfig();
			string provider = AiReplyNormalizeProvider(payload.Value<string>("provider"));
			if (provider.Length > 0)
			{
				config["provider"] = provider;
			}
			if (payload["baseUrl"] != null)
			{
				config["baseUrl"] = AiReplyNormalizeBaseUrl(payload.Value<string>("baseUrl"), false);
			}
			if (payload["model"] != null)
			{
				config["model"] = (payload.Value<string>("model") ?? "").Trim();
			}
			if (payload["apiKey"] != null)
			{
				string key = (payload.Value<string>("apiKey") ?? "").Trim();
				string existing = config.Value<string>("apiKey") ?? "";
				if (key.Length == 0 && existing.Length > 0)
				{
					key = existing;
				}
				if (!AiReplyLooksMasked(key))
				{
					config["apiKey"] = key;
					if (key.Length > 0)
					{
						string sentProvider = AiReplyNormalizeProvider(payload.Value<string>("provider"));
						string sentBase = (payload.Value<string>("baseUrl") ?? "").Trim();
						string sentModel = (payload.Value<string>("model") ?? "").Trim();
						bool autoProvider = sentProvider.Length == 0;
						bool autoBase = sentBase.Length == 0 || string.Equals(sentBase, "auto", StringComparison.OrdinalIgnoreCase);
						bool autoModel = sentModel.Length == 0 || string.Equals(sentModel, "auto", StringComparison.OrdinalIgnoreCase);
						string detectedProvider = autoProvider ? AiReplyDetectProvider(key, config.Value<string>("provider")) : sentProvider;
						config["provider"] = detectedProvider;
						if (autoBase)
						{
							string detectedBase = AiReplyDefaultBaseUrl(detectedProvider);
							if (detectedBase.Length > 0)
							{
								config["baseUrl"] = detectedBase;
							}
						}
						if (autoModel)
						{
							config["model"] = "auto";
						}
					}
				}
			}
			if (payload["systemPrompt"] != null)
			{
				config["systemPrompt"] = payload.Value<string>("systemPrompt") ?? "";
			}
			config["temperature"] = Math.Max(0.0, Math.Min(2.0, payload.Value<double?>("temperature") ?? config.Value<double?>("temperature") ?? 0.7));
			config["maxTokens"] = Math.Max(16, Math.Min(4096, payload.Value<int?>("maxTokens") ?? config.Value<int?>("maxTokens") ?? 256));
			config["enabled"] = payload.Value<bool?>("enabled") ?? config.Value<bool?>("enabled") ?? false;
			if (payload["voiceBaseUrl"] != null)
			{
				config["voiceBaseUrl"] = AiReplyNormalizeBaseUrl(payload.Value<string>("voiceBaseUrl"), true);
			}
			if (payload["voiceApiKey"] != null)
			{
				string voiceKey = (payload.Value<string>("voiceApiKey") ?? "").Trim();
				string existingVoiceKey = config.Value<string>("voiceApiKey") ?? "";
				if (voiceKey.Length == 0 && existingVoiceKey.Length > 0)
				{
					voiceKey = existingVoiceKey;
				}
				if (!AiReplyLooksMasked(voiceKey))
				{
					config["voiceApiKey"] = voiceKey;
				}
			}
			if (payload["voiceModel"] != null)
			{
				string voiceModel = (payload.Value<string>("voiceModel") ?? "").Trim();
				config["voiceModel"] = voiceModel.Length > 0 ? voiceModel : "gpt-4o-mini-tts";
			}
			if (payload["transcribeModel"] != null)
			{
				string transcribeModel = (payload.Value<string>("transcribeModel") ?? "").Trim();
				config["transcribeModel"] = transcribeModel.Length > 0 ? transcribeModel : "whisper-1";
			}
			if (payload["voice"] != null)
			{
				string voice = (payload.Value<string>("voice") ?? "").Trim();
				config["voice"] = voice.Length > 0 ? voice : "alloy";
			}
			AiReplySaveConfig(config);
			return new WebCommandResult { Data = new { ok = true } };
		}
		case "ai-reply.prompts":
		{
			JObject config = AiReplyLoadConfig();
			return new WebCommandResult
			{
				Data = new
				{
					ok = true,
					prompts = AiReplyPromptList(config)
				}
			};
		}
		case "ai-reply.prompt-save":
		{
			JObject config = AiReplyLoadConfig();
			string id = (payload.Value<string>("id") ?? "").Trim();
			string name = (payload.Value<string>("name") ?? "").Trim();
			string text = (payload.Value<string>("text") ?? "").Trim();
			if (name.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Give the prompt a name first.", "أدخل اسمًا للتعليمات أولًا."));
			}
			if (text.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("The prompt text is empty.", "نص التعليمات فارغ."));
			}
			JArray stored = AiReplyStoredPrompts(config);
			JObject target = null;
			if (id.Length > 0)
			{
				target = stored.OfType<JObject>().FirstOrDefault(item => string.Equals((item.Value<string>("id") ?? "").Trim(), id, StringComparison.Ordinal));
			}
			if (target == null)
			{
				target = stored.OfType<JObject>().FirstOrDefault(item => string.Equals((item.Value<string>("name") ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase));
			}
			if (target == null)
			{
				target = new JObject { ["id"] = "p" + Guid.NewGuid().ToString("N").Substring(0, 10) };
				stored.Add(target);
			}
			target["name"] = name;
			target["text"] = text;
			AiReplySaveConfig(config);
			return new WebCommandResult
			{
				Data = new
				{
					ok = true,
					id = target.Value<string>("id"),
					prompts = AiReplyPromptList(config)
				}
			};
		}
		case "ai-reply.prompt-delete":
		{
			JObject config = AiReplyLoadConfig();
			string id = (payload.Value<string>("id") ?? "").Trim();
			if (id.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Choose a prompt first.", "اختر تعليمات أولًا."));
			}
			JArray stored = AiReplyStoredPrompts(config);
			JObject target = stored.OfType<JObject>().FirstOrDefault(item => string.Equals((item.Value<string>("id") ?? "").Trim(), id, StringComparison.Ordinal));
			if (target == null)
			{
				throw new InvalidOperationException(AiReplyText("That prompt no longer exists.", "هذه التعليمات لم تعد موجودة."));
			}
			stored.Remove(target);
			AiReplySaveConfig(config);
			return new WebCommandResult
			{
				Data = new
				{
					ok = true,
					prompts = AiReplyPromptList(config)
				}
			};
		}
		case "ai-reply.models":
		case "ai-reply.test":
			return new WebCommandResult
			{
				Async = async delegate
				{
					JObject config = AiReplyConfigForRequest(payload);
					List<string> models = await AiReplyListModelsAsync(config);
					return (object)new
					{
						ok = true,
						provider = AiReplyProviderId(config),
						models = models.ToArray()
					};
				}
			};
		case "ai-reply.detect":
			return new WebCommandResult
			{
				Async = async delegate
				{
					JObject stored = AiReplyLoadConfig();
					string key = (payload.Value<string>("apiKey") ?? "").Trim();
					if (key.Length == 0 || AiReplyLooksMasked(key))
					{
						key = stored.Value<string>("apiKey") ?? "";
					}
					string provider = AiReplyDetectProvider(key, stored.Value<string>("provider"));
					string previousProvider = AiReplyProviderId(stored);
					JObject config = (JObject)stored.DeepClone();
					config["provider"] = provider;
					config["apiKey"] = key;
					string baseUrl = AiReplyDefaultBaseUrl(provider);
					if (baseUrl.Length > 0)
					{
						config["baseUrl"] = baseUrl;
					}
					List<string> models = new List<string>();
					try
					{
						models = await AiReplyListModelsAsync(config);
					}
					catch (Exception)
					{
					}
					string model = AiReplyPickLatestModel(models);
					if (model.Length > 0)
					{
						config["model"] = model;
					}
					else if (!string.Equals(provider, previousProvider, StringComparison.OrdinalIgnoreCase))
					{
						config["model"] = "auto";
					}
					return (object)new
					{
						provider,
						providerName = AiReplyProviderName(provider),
						baseUrl = config.Value<string>("baseUrl"),
						model = config.Value<string>("model"),
						models
					};
				}
			};
		case "ai-reply.generate":
		{
			string text = (payload.Value<string>("text") ?? "").Trim();
			if (text.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Write a message first.", "اكتب رسالة أولًا."));
			}
			string context = payload.Value<string>("context") ?? "";
			return new WebCommandResult
			{
				Async = async delegate
				{
					JObject config = AiReplyConfigForRequest(payload);
					if (payload["systemPrompt"] != null)
					{
						config["systemPrompt"] = payload.Value<string>("systemPrompt") ?? "";
					}
					if (payload["temperature"] != null)
					{
						config["temperature"] = Math.Max(0.0, Math.Min(2.0, payload.Value<double?>("temperature") ?? 0.7));
					}
					if (payload["maxTokens"] != null)
					{
						config["maxTokens"] = Math.Max(16, Math.Min(4096, payload.Value<int?>("maxTokens") ?? 256));
					}
					string reply = await AiReplyChatAsync(config, text, context, 60);
					return (object)new { reply = reply.Trim() };
				}
			};
		}
		case "ai-reply.transcribe":
		{
			string base64 = payload.Value<string>("base64") ?? "";
			if (base64.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Attach an audio file first.", "أرفق ملفًا صوتيًا أولًا."));
			}
			string fileName = payload.Value<string>("fileName") ?? "audio.webm";
			string mime = payload.Value<string>("mime") ?? "";
			return new WebCommandResult
			{
				Async = async delegate
				{
					string transcript = await AiReplyTranscribeCoreAsync(AiReplyLoadConfig(), base64, fileName, mime);
					return (object)new { text = transcript };
				}
			};
		}
		case "ai-reply.speak":
		{
			string text = (payload.Value<string>("text") ?? "").Trim();
			if (text.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Write a message first.", "اكتب رسالة أولًا."));
			}
			if (text.Length > AiReplyMaxSpeechChars)
			{
				throw new InvalidOperationException(AiReplyText("Text is too long for speech (max 4000 characters).", "النص طويل جدًا للتحويل إلى صوت (الحد 4000 حرف)."));
			}
			string voice = payload.Value<string>("voice") ?? "";
			return new WebCommandResult
			{
				Async = async delegate
				{
					string base64 = await AiReplySpeakCoreAsync(AiReplyLoadConfig(), text, voice);
					return (object)new { base64 = base64, mime = "audio/mpeg", fileName = "reply.mp3" };
				}
			};
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private JObject AiReplyConfigForRequest(JObject payload)
	{
		JObject config = (JObject)AiReplyLoadConfig().DeepClone();
		string provider = AiReplyNormalizeProvider(payload.Value<string>("provider"));
		if (provider.Length > 0)
		{
			config["provider"] = provider;
		}
		if (payload["baseUrl"] != null)
		{
			config["baseUrl"] = AiReplyNormalizeBaseUrl(payload.Value<string>("baseUrl"), false);
		}
		if (payload["model"] != null)
		{
			config["model"] = (payload.Value<string>("model") ?? "").Trim();
		}
		if (payload["apiKey"] != null)
		{
			string key = (payload.Value<string>("apiKey") ?? "").Trim();
			if (key.Length > 0 && !AiReplyLooksMasked(key))
			{
				config["apiKey"] = key;
			}
		}
		return config;
	}

	private static async Task<JObject> AiReplyRequestAsync(HttpMethod method, string url, JObject config, JObject body, int timeoutSeconds)
	{
		string provider = AiReplyProviderId(config);
		string providerName = AiReplyProviderName(provider);
		string apiKey = config.Value<string>("apiKey") ?? "";
		using HttpRequestMessage request = new HttpRequestMessage(method, url);
		if (provider == "anthropic")
		{
			if (apiKey.Length > 0)
			{
				request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
			}
			request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
		}
		else if (apiKey.Length > 0)
		{
			request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
		}
		if (body != null)
		{
			request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
		}
		using System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
		HttpResponseMessage response;
		try
		{
			response = await aiReplyHttp.SendAsync(request, cts.Token);
		}
		catch (OperationCanceledException)
		{
			throw new InvalidOperationException(AiReplyText(providerName + " did not respond in time.", providerName + " لم يستجب في الوقت المحدد."));
		}
		catch (HttpRequestException)
		{
			throw new InvalidOperationException(AiReplyText("Could not reach " + providerName + " at " + AiReplyHost(url) + ". Check the server address.", "تعذر الوصول إلى " + providerName + " على " + AiReplyHost(url) + ". تحقق من عنوان الخادم."));
		}
		using (response)
		{
			string raw = await response.Content.ReadAsStringAsync();
			JObject parsed = AiReplyTryParse(raw);
			if (!response.IsSuccessStatusCode)
			{
				string message = AiReplyRedact(AiReplyServerMessage(raw, parsed), apiKey);
				throw new InvalidOperationException(AiReplyHttpError(providerName, (int)response.StatusCode, message));
			}
			return parsed ?? new JObject();
		}
	}

	private static async Task<byte[]> AiReplyVoiceRequestAsync(HttpContent content, string url, string apiKey, int timeoutSeconds)
	{
		string service = AiReplyText("Voice service", "خدمة الصوت");
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Content = content;
		if (!string.IsNullOrEmpty(apiKey))
		{
			request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
		}
		using System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
		HttpResponseMessage response;
		try
		{
			response = await aiReplyHttp.SendAsync(request, cts.Token);
		}
		catch (OperationCanceledException)
		{
			throw new InvalidOperationException(AiReplyText(service + " did not respond in time.", service + " لم تستجب في الوقت المحدد."));
		}
		catch (HttpRequestException)
		{
			throw new InvalidOperationException(AiReplyText("Could not reach the voice service at " + AiReplyHost(url) + ".", "تعذر الوصول إلى خدمة الصوت على " + AiReplyHost(url) + "."));
		}
		using (response)
		{
			byte[] bytes = await response.Content.ReadAsByteArrayAsync();
			if (!response.IsSuccessStatusCode)
			{
				string raw = Encoding.UTF8.GetString(bytes);
				string message = AiReplyRedact(AiReplyServerMessage(raw, AiReplyTryParse(raw)), apiKey);
				throw new InvalidOperationException(AiReplyHttpError(service, (int)response.StatusCode, message));
			}
			return bytes;
		}
	}

	private async Task<string> AiReplyChatAsync(JObject config, string userText, string context, int timeoutSeconds)
	{
		string provider = AiReplyProviderId(config);
		string url = AiReplyBaseUrl(config);
		string model = await AiReplyResolveModelAsync(config);
		if (model.Length == 0)
		{
			throw new InvalidOperationException(AiReplyText("Enter your API key and Yajes Plus will pick the provider and model automatically.", "أدخل مفتاح API وسيختار ياجس بلس المزود والنموذج تلقائيًا."));
		}
		double temperature = config.Value<double?>("temperature") ?? 0.7;
		int maxTokens = config.Value<int?>("maxTokens") ?? 256;
		string endpoint;
		JObject body;
		if (provider == "anthropic")
		{
			string combined = string.IsNullOrWhiteSpace(context) ? userText : context.Trim() + "\n\n" + userText;
			JArray messages = new JArray
			{
				new JObject { ["role"] = "user", ["content"] = combined }
			};
			body = new JObject
			{
				["model"] = model,
				["max_tokens"] = maxTokens,
				["temperature"] = Math.Max(0.0, Math.Min(1.0, temperature)),
				["system"] = config.Value<string>("systemPrompt") ?? "",
				["messages"] = messages
			};
			endpoint = url + "/messages";
		}
		else
		{
			JArray messages = new JArray();
			messages.Add(new JObject { ["role"] = "system", ["content"] = config.Value<string>("systemPrompt") ?? "" });
			if (!string.IsNullOrWhiteSpace(context))
			{
				messages.Add(new JObject { ["role"] = "user", ["content"] = context });
			}
			messages.Add(new JObject { ["role"] = "user", ["content"] = userText });
			body = new JObject
			{
				["model"] = model,
				["messages"] = messages,
				["temperature"] = temperature,
				["max_tokens"] = maxTokens
			};
			endpoint = url + "/chat/completions";
		}
		JObject response = await AiReplyRequestAsync(HttpMethod.Post, endpoint, config, body, timeoutSeconds);
		if (provider == "anthropic")
		{
			return AiReplyContentText(response["content"]).Trim();
		}
		return AiReplyContentText(response["choices"]?[0]?["message"]?["content"]).Trim();
	}

	private static string AiReplyAudioMime(string fileName)
	{
		switch ((Path.GetExtension(fileName ?? "") ?? "").ToLowerInvariant())
		{
		case ".mp3":
			return "audio/mpeg";
		case ".wav":
			return "audio/wav";
		case ".m4a":
			return "audio/mp4";
		case ".ogg":
		case ".oga":
			return "audio/ogg";
		case ".flac":
			return "audio/flac";
		case ".webm":
			return "audio/webm";
		default:
			return "application/octet-stream";
		}
	}

	private static ByteArrayContent AiReplyAudioContent(byte[] bytes, string mime)
	{
		ByteArrayContent content = new ByteArrayContent(bytes);
		string value = string.IsNullOrWhiteSpace(mime) ? "application/octet-stream" : mime.Trim();
		int separator = value.IndexOf(';');
		if (separator >= 0)
		{
			value = value.Substring(0, separator).Trim();
		}
		if (value.Length == 0)
		{
			value = "application/octet-stream";
		}
		try
		{
			content.Headers.ContentType = new MediaTypeHeaderValue(value);
		}
		catch (Exception)
		{
			content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
		}
		return content;
	}

	private static string AiReplyBase64Data(string value)
	{
		string data = (value ?? "").Trim();
		int index = data.IndexOf("base64,", StringComparison.OrdinalIgnoreCase);
		if (index >= 0)
		{
			data = data.Substring(index + 7);
		}
		return data;
	}

	private static async Task<string> AiReplyTranscribeCoreAsync(JObject config, string base64, string fileName, string mime)
	{
		string voiceBaseUrl = (config.Value<string>("voiceBaseUrl") ?? "").Trim();
		if (voiceBaseUrl.Length == 0)
		{
			throw new InvalidOperationException(AiReplyText("Set the voice server address first.", "حدّد عنوان خادم الصوت أولًا."));
		}
		string baseUrl = AiReplyNormalizeBaseUrl(voiceBaseUrl, false);
		string apiKey = config.Value<string>("voiceApiKey") ?? "";
		string model = (config.Value<string>("transcribeModel") ?? "").Trim();
		if (model.Length == 0)
		{
			model = "whisper-1";
		}
		string data = AiReplyBase64Data(base64);
		if (data.Length == 0)
		{
			throw new InvalidOperationException(AiReplyText("Attach an audio file first.", "أرفق ملفًا صوتيًا أولًا."));
		}
		if (data.Length > AiReplyMaxAudioBase64)
		{
			throw new InvalidOperationException(AiReplyText("Audio is too large. Keep the file under 12 MB.", "الملف الصوتي كبير جدًا. اجعل حجمه أقل من 12 ميغابايت."));
		}
		byte[] bytes;
		try
		{
			bytes = Convert.FromBase64String(data);
		}
		catch (FormatException)
		{
			throw new InvalidOperationException(AiReplyText("The audio file could not be read.", "تعذر قراءة الملف الصوتي."));
		}
		string name = string.IsNullOrWhiteSpace(fileName) ? "audio.webm" : Path.GetFileName(fileName);
		string contentType = string.IsNullOrWhiteSpace(mime) ? AiReplyAudioMime(name) : mime.Trim();
		using MultipartFormDataContent form = new MultipartFormDataContent();
		form.Add(new StringContent(model), "model");
		form.Add(AiReplyAudioContent(bytes, contentType), "file", name);
		byte[] response = await AiReplyVoiceRequestAsync(form, baseUrl + "/audio/transcriptions", apiKey, 120);
		JObject parsed = AiReplyTryParse(Encoding.UTF8.GetString(response));
		return (parsed?.Value<string>("text") ?? "").Trim();
	}

	private static async Task<string> AiReplySpeakCoreAsync(JObject config, string text, string voice)
	{
		string voiceBaseUrl = (config.Value<string>("voiceBaseUrl") ?? "").Trim();
		if (voiceBaseUrl.Length == 0)
		{
			throw new InvalidOperationException(AiReplyText("Set the voice server address first.", "حدّد عنوان خادم الصوت أولًا."));
		}
		string baseUrl = AiReplyNormalizeBaseUrl(voiceBaseUrl, false);
		string apiKey = config.Value<string>("voiceApiKey") ?? "";
		string model = (config.Value<string>("voiceModel") ?? "").Trim();
		if (model.Length == 0)
		{
			model = "gpt-4o-mini-tts";
		}
		string input = (text ?? "").Trim();
		if (input.Length == 0)
		{
			throw new InvalidOperationException(AiReplyText("Write a message first.", "اكتب رسالة أولًا."));
		}
		if (input.Length > AiReplyMaxSpeechChars)
		{
			throw new InvalidOperationException(AiReplyText("Text is too long for speech (max 4000 characters).", "النص طويل جدًا للتحويل إلى صوت (الحد 4000 حرف)."));
		}
		string selected = (voice ?? "").Trim();
		if (selected.Length == 0)
		{
			selected = (config.Value<string>("voice") ?? "").Trim();
		}
		if (selected.Length == 0)
		{
			selected = "alloy";
		}
		JObject body = new JObject
		{
			["model"] = model,
			["input"] = input,
			["voice"] = selected,
			["response_format"] = "mp3"
		};
		StringContent content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
		byte[] bytes = await AiReplyVoiceRequestAsync(content, baseUrl + "/audio/speech", apiKey, 120);
		return Convert.ToBase64String(bytes);
	}

	private static bool AiReplyVoiceConfigured(JObject config)
	{
		string baseUrl = (config.Value<string>("voiceBaseUrl") ?? "").Trim();
		if (baseUrl.Length == 0)
		{
			return false;
		}
		string apiKey = (config.Value<string>("voiceApiKey") ?? "").Trim();
		if (apiKey.Length > 0)
		{
			return true;
		}
		return baseUrl.IndexOf("api.openai.com", StringComparison.OrdinalIgnoreCase) < 0;
	}

	internal bool AiReplyIsEnabled()
	{
		try
		{
			return AiReplyLoadConfig().Value<bool?>("enabled") ?? false;
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Enabled", ex);
			return false;
		}
	}

	internal async Task<string> AiReplyGenerateAsync(string userText, string context)
	{
		try
		{
			string text = (userText ?? "").Trim();
			if (text.Length == 0)
			{
				throw new InvalidOperationException(AiReplyText("Write a message first.", "اكتب رسالة أولًا."));
			}
			return await AiReplyChatAsync(AiReplyLoadConfig(), text, context ?? "", 60);
		}
		catch (InvalidOperationException)
		{
			throw;
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Generate", ex);
			throw new InvalidOperationException(AiReplyText("The AI request failed. Check the provider settings.", "فشل طلب الذكاء الاصطناعي. تحقق من إعدادات المزوّد."), ex);
		}
	}

	internal async Task<string> AiReplyTranscribeAsync(string base64, string fileName)
	{
		try
		{
			JObject config = AiReplyLoadConfig();
			if (!AiReplyVoiceConfigured(config))
			{
				return "";
			}
			return await AiReplyTranscribeCoreAsync(config, base64, fileName, "");
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Transcribe", ex);
			return "";
		}
	}

	internal async Task<string> AiReplySpeakAsync(string text)
	{
		try
		{
			JObject config = AiReplyLoadConfig();
			if (!AiReplyVoiceConfigured(config))
			{
				return "";
			}
			return await AiReplySpeakCoreAsync(config, text, "");
		}
		catch (Exception ex)
		{
			Utils.LogError("AiReply.Speak", ex);
			return "";
		}
	}
}
