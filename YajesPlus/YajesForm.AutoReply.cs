using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WaAutoReplyBot.enums;
using WaAutoReplyBot.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly object autoReplyRulesLock = new object();

	private static readonly bool autoReplyCommandsRegistered = RegisterToolCommands("auto-reply.", (form, type, payload) => form.ExecuteAutoReplyCommand(type, payload));

	private static string AutoReplyText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string AutoReplyRulesPath()
	{
		// %LocalAppData%\YajesPlus\Data\WaAutoreplyRules.json since 1.0.22 (%ProgramData%\WaAutoreplyRules.json before).
		return AppPaths.AutoReplyRulesFile;
	}

	private WebCommandResult ExecuteAutoReplyCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "auto-reply.list":
			return AutoReplyList();
		case "auto-reply.save":
			return AutoReplySave(payload ?? new JObject());
		case "auto-reply.toggle":
			return AutoReplyToggle(payload ?? new JObject());
		case "auto-reply.toggle-all":
			return AutoReplyToggleAll(payload ?? new JObject());
		case "auto-reply.delete":
			return AutoReplyDelete(payload ?? new JObject());
		case "auto-reply.test":
			return AutoReplyTest(payload ?? new JObject());
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static List<RuleTransactionModel> LoadAutoReplyRules()
	{
		string path = AutoReplyRulesPath();
		if (!File.Exists(path))
		{
			return new List<RuleTransactionModel>();
		}
		string json = File.ReadAllText(path);
		if (string.IsNullOrWhiteSpace(json))
		{
			return new List<RuleTransactionModel>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<RuleTransactionModel>>(json) ?? new List<RuleTransactionModel>();
		}
		catch (JsonException ex)
		{
			throw new InvalidOperationException(AutoReplyText("The auto reply rules file could not be read: ", "تعذرت قراءة ملف قواعد الرد التلقائي: ") + ex.Message);
		}
	}

	private static void SaveAutoReplyRules(List<RuleTransactionModel> rules)
	{
		string path = AutoReplyRulesPath();
		string directory = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		Utils.WriteAllTextAtomic(path, JsonConvert.SerializeObject(rules, Formatting.Indented));
	}

	private static int AutoReplyIndex(JObject payload, int count)
	{
		int index = payload.Value<int?>("index") ?? -1;
		if (index < 0 || index >= count)
		{
			throw new InvalidOperationException(AutoReplyText("That rule no longer exists. Refresh the list and try again.", "لم تعد هذه القاعدة موجودة. حدّث القائمة ثم أعد المحاولة."));
		}
		return index;
	}

	private WebCommandResult AutoReplyList()
	{
		lock (autoReplyRulesLock)
		{
			List<RuleTransactionModel> rules = LoadAutoReplyRules();
			List<object> items = new List<object>();
			for (int index = 0; index < rules.Count; index++)
			{
				RuleTransactionModel rule = rules[index];
				if (rule == null)
				{
					continue;
				}
				List<MessageModel> messages = rule.messages ?? new List<MessageModel>();
				MessageModel first = messages.FirstOrDefault(message => message != null);
				items.Add(new
				{
					index,
					sender = rule.userInput ?? "",
					type = rule.operatorsEnum.ToString(),
					fallback = rule.IsFallBack,
					active = rule.IsActive,
					messageCount = messages.Count,
					message = first != null ? (first.LongMessage ?? "") : "",
					attachments = messages.Where(message => message != null && message.Files != null).Sum(message => message.Files.Count)
				});
			}
			return new WebCommandResult
			{
				Data = new
				{
					path = AutoReplyRulesPath(),
					rules = items
				}
			};
		}
	}

	private WebCommandResult AutoReplySave(JObject payload)
	{
		string sender = (payload.Value<string>("sender") ?? "").Trim();
		string typeText = (payload.Value<string>("type") ?? "").Trim();
		string message = payload.Value<string>("message") ?? "";
		bool fallback = payload.Value<bool?>("fallback") ?? false;
		if (!Enum.TryParse(typeText, true, out OperatorsEnum operators) || !Enum.IsDefined(typeof(OperatorsEnum), operators))
		{
			throw new InvalidOperationException(AutoReplyText("Choose a valid trigger type.", "اختر نوع تشغيل صالحًا."));
		}
		if (!fallback)
		{
			if (string.IsNullOrWhiteSpace(sender))
			{
				throw new InvalidOperationException(AutoReplyText("Enter the text the contact sends.", "أدخل النص الذي ترسله جهة الاتصال."));
			}
			if (sender.Length > 50)
			{
				throw new InvalidOperationException(AutoReplyText("The trigger text can be at most 50 characters.", "يمكن أن يكون نص التشغيل 50 حرفًا كحد أقصى."));
			}
		}
		lock (autoReplyRulesLock)
		{
			List<RuleTransactionModel> rules = LoadAutoReplyRules();
			RuleTransactionModel rule;
			if (payload.Value<int?>("index").HasValue)
			{
				int index = AutoReplyIndex(payload, rules.Count);
				rule = rules[index];
				if (rule == null)
				{
					rule = new RuleTransactionModel();
					rules[index] = rule;
				}
			}
			else
			{
				rule = new RuleTransactionModel
				{
					IsActive = true
				};
				rules.Add(rule);
			}
			if (rule.messages == null)
			{
				rule.messages = new List<MessageModel>();
			}
			rule.userInput = fallback ? "(" + Strings.fallback + ")" : sender;
			rule.operatorsEnum = operators;
			rule.IsFallBack = fallback;
			rule.IsSaved = true;
			rule.IsEditMode = false;
			if (!string.IsNullOrWhiteSpace(message))
			{
				MessageModel target = rule.messages.FirstOrDefault(item => item != null);
				if (target == null)
				{
					target = new MessageModel
					{
						Files = new List<string>()
					};
					rule.messages.Add(target);
				}
				target.LongMessage = message;
			}
			if (rule.messages.Count == 0)
			{
				throw new InvalidOperationException(AutoReplyText("Add at least one reply message.", "أضف رسالة رد واحدة على الأقل."));
			}
			SaveAutoReplyRules(rules);
			return new WebCommandResult
			{
				Data = new
				{
					index = rules.IndexOf(rule),
					count = rules.Count
				}
			};
		}
	}

	private WebCommandResult AutoReplyToggle(JObject payload)
	{
		lock (autoReplyRulesLock)
		{
			List<RuleTransactionModel> rules = LoadAutoReplyRules();
			int index = AutoReplyIndex(payload, rules.Count);
			RuleTransactionModel rule = rules[index];
			if (rule == null)
			{
				throw new InvalidOperationException(AutoReplyText("That rule no longer exists. Refresh the list and try again.", "لم تعد هذه القاعدة موجودة. حدّث القائمة ثم أعد المحاولة."));
			}
			bool active = payload.Value<bool?>("active") ?? !rule.IsActive;
			rule.IsActive = active;
			SaveAutoReplyRules(rules);
			return new WebCommandResult
			{
				Data = new
				{
					index,
					active
				}
			};
		}
	}

	private WebCommandResult AutoReplyToggleAll(JObject payload)
	{
		lock (autoReplyRulesLock)
		{
			List<RuleTransactionModel> rules = LoadAutoReplyRules();
			List<RuleTransactionModel> entries = rules.Where(rule => rule != null).ToList();
			if (entries.Count == 0)
			{
				return new WebCommandResult
				{
					Data = new
					{
						active = false,
						count = 0,
						activeCount = 0,
						total = 0
					}
				};
			}
			bool active = payload.Value<bool?>("active") ?? !entries.All(rule => rule.IsActive);
			foreach (RuleTransactionModel rule in entries)
			{
				rule.IsActive = active;
			}
			SaveAutoReplyRules(rules);
			return new WebCommandResult
			{
				Data = new
				{
					active,
					count = entries.Count,
					activeCount = active ? entries.Count : 0,
					total = entries.Count
				}
			};
		}
	}

	private WebCommandResult AutoReplyDelete(JObject payload)
	{
		lock (autoReplyRulesLock)
		{
			List<RuleTransactionModel> rules = LoadAutoReplyRules();
			int index = AutoReplyIndex(payload, rules.Count);
			rules.RemoveAt(index);
			SaveAutoReplyRules(rules);
			return new WebCommandResult
			{
				Data = new
				{
					index,
					count = rules.Count
				}
			};
		}
	}

	// 1.0.21: the Automation screen's test box. Runs a typed message through the same matcher the inbox uses
	// (AutoReplyMatchRule on the saved rules); read-only, nothing is sent or saved.
	private WebCommandResult AutoReplyTest(JObject payload)
	{
		string body = payload.Value<string>("text") ?? "";
		List<RuleTransactionModel> rules = AutoReplyRulesSnapshot();
		RuleTransactionModel rule = AutoReplyMatchRule(rules, body);
		return new WebCommandResult
		{
			Data = new
			{
				matched = rule != null,
				index = rule != null ? rules.IndexOf(rule) : -1,
				keyword = rule != null && !rule.IsFallBack ? (rule.userInput ?? "") : "",
				type = rule != null ? rule.operatorsEnum.ToString() : "",
				fallback = rule != null && rule.IsFallBack,
				reply = rule != null ? AutoReplyRuleMessage(rule) : "",
				attachments = rule != null && AutoReplyRuleHasAttachments(rule)
			}
		};
	}

	internal static List<RuleTransactionModel> AutoReplyRulesSnapshot()
	{
		lock (autoReplyRulesLock)
		{
			return LoadAutoReplyRules();
		}
	}

	internal static string AutoReplyRuleMessage(RuleTransactionModel rule)
	{
		if (rule?.messages == null)
		{
			return "";
		}
		foreach (MessageModel message in rule.messages)
		{
			if (message != null && !string.IsNullOrWhiteSpace(message.LongMessage))
			{
				return message.LongMessage;
			}
		}
		return "";
	}

	internal static bool AutoReplyRuleHasAttachments(RuleTransactionModel rule)
	{
		return rule?.messages != null && rule.messages.Any(message => message != null && message.Files != null && message.Files.Count > 0);
	}

	internal static RuleTransactionModel AutoReplyMatchRule(List<RuleTransactionModel> rules, string body)
	{
		if (rules == null || rules.Count == 0)
		{
			return null;
		}
		string text = body ?? "";
		List<RuleTransactionModel> active = rules.Where(rule => rule != null && rule.IsActive).ToList();
		if (active.Count == 0)
		{
			return null;
		}
		RuleTransactionModel match = AutoReplyLastMatch(active, rule => !rule.IsFallBack
			&& rule.operatorsEnum == OperatorsEnum.StartFrom
			&& !string.IsNullOrWhiteSpace(rule.userInput)
			&& text.StartsWith(rule.userInput, StringComparison.OrdinalIgnoreCase));
		if (match != null)
		{
			return match;
		}
		match = AutoReplyLastMatch(active, rule => !rule.IsFallBack
			&& rule.operatorsEnum == OperatorsEnum.EndsWith
			&& !string.IsNullOrWhiteSpace(rule.userInput)
			&& text.EndsWith(rule.userInput, StringComparison.OrdinalIgnoreCase));
		if (match != null)
		{
			return match;
		}
		match = AutoReplyLastMatch(active, rule => !rule.IsFallBack
			&& rule.operatorsEnum == OperatorsEnum.Exact
			&& string.Equals(text, rule.userInput ?? "", StringComparison.OrdinalIgnoreCase));
		if (match != null)
		{
			return match;
		}
		match = AutoReplyLastMatch(active, rule => !rule.IsFallBack
			&& rule.operatorsEnum == OperatorsEnum.Contains
			&& AutoReplyContainsAll(text, rule.userInput));
		if (match != null)
		{
			return match;
		}
		string[] words = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		match = AutoReplyLastMatch(active, rule => !rule.IsFallBack
			&& rule.operatorsEnum == OperatorsEnum.Contains
			&& words.Any(word => string.Equals(word, (rule.userInput ?? "").Trim(), StringComparison.OrdinalIgnoreCase)));
		if (match != null)
		{
			return match;
		}
		List<RuleTransactionModel> fallbacks = active.Where(rule => rule.IsFallBack).ToList();
		return fallbacks.Count == 0 ? null : fallbacks[new Random().Next(fallbacks.Count)];
	}

	private static RuleTransactionModel AutoReplyLastMatch(List<RuleTransactionModel> rules, Func<RuleTransactionModel, bool> predicate)
	{
		RuleTransactionModel result = null;
		foreach (RuleTransactionModel rule in rules)
		{
			if (predicate(rule))
			{
				result = rule;
			}
		}
		return result;
	}

	private static bool AutoReplyContainsAll(string text, string ruleText)
	{
		if (string.IsNullOrWhiteSpace(ruleText))
		{
			return false;
		}
		string source = text.ToLowerInvariant();
		foreach (string term in ruleText.Split(','))
		{
			string cleaned = term.Trim().ToLowerInvariant();
			if (cleaned.Length == 0)
			{
				continue;
			}
			bool all = true;
			foreach (string word in cleaned.Split(' '))
			{
				if (word.Length == 0)
				{
					continue;
				}
				if (source.IndexOf(word, StringComparison.Ordinal) < 0)
				{
					all = false;
					break;
				}
			}
			if (all)
			{
				return true;
			}
		}
		return false;
	}
}
