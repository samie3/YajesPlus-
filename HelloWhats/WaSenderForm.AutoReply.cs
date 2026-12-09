using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WaAutoReplyBot.enums;
using WaAutoReplyBot.Models;

namespace HelloWhats;

public partial class WaSenderForm
{
	private static readonly object autoReplyRulesLock = new object();

	private static readonly bool autoReplyCommandsRegistered = RegisterToolCommands("auto-reply.", (form, type, payload) => form.ExecuteAutoReplyCommand(type, payload));

	private static string AutoReplyText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string AutoReplyRulesPath()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WaAutoreplyRules.json");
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
		case "auto-reply.delete":
			return AutoReplyDelete(payload ?? new JObject());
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
		File.WriteAllText(path, JsonConvert.SerializeObject(rules, Formatting.Indented));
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
				throw new InvalidOperationException(AutoReplyText("Enter the text the contact sends.", "أدخل النص الذي يرسله جهة الاتصال."));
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
}
