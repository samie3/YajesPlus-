using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace HelloWhats;

public partial class WaSenderForm
{
	private const int TemplateLimit = 500;

	private const int TemplateNameLimit = 80;

	private const int TemplateTextLimit = 8000;

	private static readonly object templatesLock = new object();

	private static readonly string[] TemplateCategories = { "greetings", "offers", "orders", "support", "reminders", "seasonal" };

	private static readonly bool templatesCommandsRegistered = RegisterToolCommands("templates.", (form, type, payload) => form.ExecuteTemplatesCommand(type, payload));

	private sealed class MessageTemplate
	{
		public string id;
		public string name;
		public string category;
		public string lang;
		public string text;
		public string createdAt;
		public string updatedAt;
	}

	private static string TemplatesText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string TemplatesStorePath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "templates.json");
	}

	private static string TemplatesNow()
	{
		return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
	}

	private static string TemplatesNewId()
	{
		return "tpl-" + Guid.NewGuid().ToString("N");
	}

	private WebCommandResult ExecuteTemplatesCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "templates.state":
			return TemplatesState();
		case "templates.save":
			return TemplatesSave(payload ?? new JObject());
		case "templates.delete":
			return TemplatesDelete(payload ?? new JObject());
		case "templates.duplicate":
			return TemplatesDuplicate(payload ?? new JObject());
		case "templates.import":
			return TemplatesImport(payload ?? new JObject());
		case "templates.export":
			return TemplatesExport(payload ?? new JObject());
		case "templates.preview":
			return TemplatesPreview(payload ?? new JObject());
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult TemplatesState()
	{
		lock (templatesLock)
		{
			List<MessageTemplate> customs = TemplatesLoadStore();
			string sampleName = TemplatesText("Ahmed", "أحمد");
			string sampleNumber = "+966500000000";
			List<object> builtins = TemplateBuiltins().Select(template => TemplatesPayload(template, true, sampleNumber)).ToList();
			List<object> customItems = customs.Select(template => TemplatesPayload(template, false, sampleNumber)).ToList();
			return new WebCommandResult
			{
				Data = new
				{
					builtins,
					customs = customItems,
					categories = TemplateCategories,
					path = TemplatesStorePath(),
					limit = TemplateLimit,
					count = builtins.Count + customItems.Count,
					sampleName,
					sampleNumber
				}
			};
		}
	}

	private static object TemplatesPayload(MessageTemplate template, bool builtin, string sampleNumber)
	{
		string sampleName = template.lang == "ar" ? "أحمد" : "Ahmed";
		return new
		{
			id = template.id,
			name = template.name,
			category = template.category,
			lang = template.lang,
			text = template.text,
			builtin,
			createdAt = template.createdAt,
			updatedAt = template.updatedAt,
			preview = ProjectCommon.ReplaceKeyMarker(template.text ?? "", null, sampleName, sampleNumber)
		};
	}

	private WebCommandResult TemplatesSave(JObject payload)
	{
		string name = (payload.Value<string>("name") ?? "").Trim();
		string text = (payload.Value<string>("text") ?? "").Trim();
		string category = (payload.Value<string>("category") ?? "").Trim().ToLowerInvariant();
		string lang = (payload.Value<string>("lang") ?? "").Trim().ToLowerInvariant();
		if (name.Length == 0)
		{
			throw new InvalidOperationException(TemplatesText("Enter a template name.", "أدخل اسم القالب."));
		}
		if (name.Length > TemplateNameLimit)
		{
			throw new InvalidOperationException(TemplatesText("Keep the template name under 80 characters.", "اجعل اسم القالب أقل من 80 حرفًا."));
		}
		if (text.Length == 0)
		{
			throw new InvalidOperationException(TemplatesText("Write the template message first.", "اكتب نص القالب أولًا."));
		}
		if (text.Length > TemplateTextLimit)
		{
			throw new InvalidOperationException(TemplatesText("The template message is too long (8,000 characters maximum).", "نص القالب طويل جدًا (8,000 حرف كحد أقصى)."));
		}
		if (!TemplateCategories.Contains(category))
		{
			throw new InvalidOperationException(TemplatesText("Choose a valid category.", "اختر تصنيفًا صالحًا."));
		}
		if (lang != "en" && lang != "ar")
		{
			throw new InvalidOperationException(TemplatesText("Choose English or Arabic.", "اختر الإنجليزية أو العربية."));
		}
		lock (templatesLock)
		{
			List<MessageTemplate> templates = TemplatesLoadStore();
			string id = (payload.Value<string>("id") ?? "").Trim();
			MessageTemplate existing = null;
			if (id.Length > 0)
			{
				existing = templates.FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
				if (existing == null)
				{
					throw new InvalidOperationException(TemplatesText("That template no longer exists. Refresh the list.", "لم يعد هذا القالب موجودًا. حدّث القائمة."));
				}
			}
			if (existing == null && templates.Count >= TemplateLimit)
			{
				throw new InvalidOperationException(TemplatesText("You can keep up to 500 custom templates.", "يمكنك حفظ 500 قالب مخصص كحد أقصى."));
			}
			string now = TemplatesNow();
			if (existing == null)
			{
				existing = new MessageTemplate
				{
					id = TemplatesNewId(),
					createdAt = now
				};
				templates.Insert(0, existing);
			}
			existing.name = name;
			existing.text = text;
			existing.category = category;
			existing.lang = lang;
			existing.updatedAt = now;
			TemplatesSaveStore(templates);
			return new WebCommandResult
			{
				Data = new
				{
					saved = true,
					id = existing.id
				}
			};
		}
	}

	private WebCommandResult TemplatesDelete(JObject payload)
	{
		string id = (payload.Value<string>("id") ?? "").Trim();
		lock (templatesLock)
		{
			List<MessageTemplate> templates = TemplatesLoadStore();
			MessageTemplate target = templates.FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
			if (target == null)
			{
				if (TemplateBuiltins().Any(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase)))
				{
					throw new InvalidOperationException(TemplatesText("Built-in templates cannot be deleted. Duplicate one and edit the copy.", "لا يمكن حذف القوالب المدمجة. انسخ القالب وعدّل النسخة."));
				}
				throw new InvalidOperationException(TemplatesText("That template no longer exists. Refresh the list.", "لم يعد هذا القالب موجودًا. حدّث القائمة."));
			}
			templates.Remove(target);
			TemplatesSaveStore(templates);
			return new WebCommandResult
			{
				Data = new
				{
					deleted = true,
					id = target.id
				}
			};
		}
	}

	private WebCommandResult TemplatesDuplicate(JObject payload)
	{
		string id = (payload.Value<string>("id") ?? "").Trim();
		lock (templatesLock)
		{
			List<MessageTemplate> templates = TemplatesLoadStore();
			MessageTemplate source = templates.FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
			if (source == null)
			{
				source = TemplateBuiltins().FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
			}
			if (source == null)
			{
				throw new InvalidOperationException(TemplatesText("That template no longer exists. Refresh the list.", "لم يعد هذا القالب موجودًا. حدّث القائمة."));
			}
			if (templates.Count >= TemplateLimit)
			{
				throw new InvalidOperationException(TemplatesText("You can keep up to 500 custom templates.", "يمكنك حفظ 500 قالب مخصص كحد أقصى."));
			}
			string name = (payload.Value<string>("name") ?? "").Trim();
			if (name.Length == 0)
			{
				string suffix = " " + TemplatesText("Copy", "نسخة");
				string baseName = source.name ?? "";
				int max = Math.Max(1, TemplateNameLimit - suffix.Length);
				if (baseName.Length > max)
				{
					baseName = baseName.Substring(0, max).TrimEnd();
				}
				name = baseName + suffix;
			}
			if (name.Length > TemplateNameLimit)
			{
				name = name.Substring(0, TemplateNameLimit).TrimEnd();
			}
			string now = TemplatesNow();
			MessageTemplate copy = new MessageTemplate
			{
				id = TemplatesNewId(),
				name = name,
				category = source.category,
				lang = source.lang,
				text = source.text,
				createdAt = now,
				updatedAt = now
			};
			templates.Insert(0, copy);
			TemplatesSaveStore(templates);
			return new WebCommandResult
			{
				Data = new
				{
					duplicated = true,
					id = copy.id,
					name = copy.name
				}
			};
		}
	}

	private WebCommandResult TemplatesImport(JObject payload)
	{
		string raw = payload.Value<string>("text") ?? "";
		if (string.IsNullOrWhiteSpace(raw))
		{
			throw new InvalidOperationException(TemplatesText("Paste at least one template to import.", "الصق قالبًا واحدًا على الأقل للاستيراد."));
		}
		string defaultCategory = NormalizeTemplateCategory(payload.Value<string>("category"), "greetings");
		string defaultLang = NormalizeTemplateLang(payload.Value<string>("lang"), Strings.IsRTL() ? "ar" : "en");
		string format = (payload.Value<string>("format") ?? "csv").Trim().ToLowerInvariant();
		List<MessageTemplate> parsed = format == "text" || format == "plain"
			? TemplatesParseText(raw, defaultCategory, defaultLang)
			: TemplatesParseCsv(raw, defaultCategory, defaultLang);
		lock (templatesLock)
		{
			List<MessageTemplate> templates = TemplatesLoadStore();
			List<MessageTemplate> accepted = new List<MessageTemplate>();
			int skipped = 0;
			foreach (MessageTemplate template in parsed)
			{
				if (templates.Count + accepted.Count >= TemplateLimit)
				{
					skipped++;
					continue;
				}
				accepted.Add(template);
			}
			if (accepted.Count > 0)
			{
				templates.InsertRange(0, accepted);
				TemplatesSaveStore(templates);
			}
			return new WebCommandResult
			{
				Data = new
				{
					added = accepted.Count,
					skipped,
					count = templates.Count,
					limit = TemplateLimit
				}
			};
		}
	}

	private WebCommandResult TemplatesExport(JObject payload)
	{
		List<MessageTemplate> rows;
		lock (templatesLock)
		{
			rows = TemplatesLoadStore();
			if (payload.Value<bool?>("includeBuiltins") ?? false)
			{
				rows.AddRange(TemplateBuiltins());
			}
		}
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(TemplatesText("No templates to export.", "لا توجد قوالب للتصدير."));
		}
		using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = TemplatesText("Export templates", "تصدير القوالب"),
			Filter = TemplatesText("CSV file (*.csv)|*.csv", "ملف CSV (*.csv)|*.csv"),
			FileName = "yajes-templates-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv",
			DefaultExt = "csv",
			AddExtension = true,
			OverwritePrompt = true,
			RestoreDirectory = true
		});
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return new WebCommandResult
			{
				Data = new
				{
					saved = false,
					cancelled = true,
					path = "",
					count = 0
				}
			};
		}
		using (StreamWriter writer = new StreamWriter(dialog.FileName, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
		{
			writer.WriteLine("name,category,lang,text");
			foreach (MessageTemplate template in rows)
			{
				writer.WriteLine(
					TemplatesCsvField(template.name) + "," +
					TemplatesCsvField(template.category) + "," +
					TemplatesCsvField(template.lang) + "," +
					TemplatesCsvField(template.text));
			}
		}
		return new WebCommandResult
		{
			Data = new
			{
				saved = true,
				path = dialog.FileName,
				count = rows.Count
			}
		};
	}

	private WebCommandResult TemplatesPreview(JObject payload)
	{
		string id = (payload.Value<string>("id") ?? "").Trim();
		string text = payload.Value<string>("text");
		if (string.IsNullOrWhiteSpace(text) && id.Length > 0)
		{
			MessageTemplate template;
			lock (templatesLock)
			{
				template = TemplatesFind(id);
			}
			if (template == null)
			{
				throw new InvalidOperationException(TemplatesText("That template no longer exists. Refresh the list.", "لم يعد هذا القالب موجودًا. حدّث القائمة."));
			}
			text = template.text;
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			throw new InvalidOperationException(TemplatesText("Write the template message first.", "اكتب نص القالب أولًا."));
		}
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (name.Length == 0)
		{
			name = TemplatesText("Ahmed", "أحمد");
		}
		string number = (payload.Value<string>("number") ?? "").Trim();
		if (number.Length == 0)
		{
			number = "+966500000000";
		}
		return new WebCommandResult
		{
			Data = new
			{
				preview = ProjectCommon.ReplaceKeyMarker(text, null, name, number),
				name,
				number
			}
		};
	}

	private static MessageTemplate TemplatesFind(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}
		MessageTemplate custom = TemplatesLoadStore().FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
		if (custom != null)
		{
			return custom;
		}
		return TemplateBuiltins().FirstOrDefault(template => string.Equals(template.id, id, StringComparison.OrdinalIgnoreCase));
	}

	private static List<MessageTemplate> TemplatesLoadStore()
	{
		string path = TemplatesStorePath();
		if (!File.Exists(path))
		{
			return new List<MessageTemplate>();
		}
		string json = File.ReadAllText(path, Encoding.UTF8);
		if (string.IsNullOrWhiteSpace(json))
		{
			return new List<MessageTemplate>();
		}
		JArray array;
		try
		{
			array = JArray.Parse(json);
		}
		catch (JsonException ex)
		{
			throw new InvalidOperationException(TemplatesText("The template file could not be read: ", "تعذرت قراءة ملف القوالب: ") + ex.Message);
		}
		if (array == null)
		{
			return new List<MessageTemplate>();
		}
		List<MessageTemplate> templates = new List<MessageTemplate>();
		foreach (JToken token in array)
		{
			JObject item = token as JObject;
			if (item == null)
			{
				continue;
			}
			MessageTemplate template = new MessageTemplate
			{
				id = (item.Value<string>("id") ?? "").Trim(),
				name = (item.Value<string>("name") ?? "").Trim(),
				category = (item.Value<string>("category") ?? "").Trim().ToLowerInvariant(),
				lang = (item.Value<string>("lang") ?? "").Trim().ToLowerInvariant(),
				text = item.Value<string>("text") ?? "",
				createdAt = item.Value<string>("createdAt") ?? "",
				updatedAt = item.Value<string>("updatedAt") ?? ""
			};
			if (template.id.Length == 0 || template.name.Length == 0 || template.text.Trim().Length == 0)
			{
				continue;
			}
			if (!TemplateCategories.Contains(template.category))
			{
				template.category = "greetings";
			}
			if (template.lang != "en" && template.lang != "ar")
			{
				template.lang = "en";
			}
			templates.Add(template);
			if (templates.Count >= TemplateLimit)
			{
				break;
			}
		}
		return templates;
	}

	private static void TemplatesSaveStore(List<MessageTemplate> templates)
	{
		string path = TemplatesStorePath();
		string directory = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		JArray array = new JArray();
		foreach (MessageTemplate template in templates)
		{
			array.Add(new JObject
			{
				["id"] = template.id,
				["name"] = template.name,
				["category"] = template.category,
				["lang"] = template.lang,
				["text"] = template.text,
				["createdAt"] = template.createdAt,
				["updatedAt"] = template.updatedAt
			});
		}
		string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			File.WriteAllText(temp, array.ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			if (File.Exists(path))
			{
				File.Replace(temp, path, null);
			}
			else
			{
				File.Move(temp, path);
			}
		}
		finally
		{
			if (File.Exists(temp))
			{
				File.Delete(temp);
			}
		}
	}

	private static string NormalizeTemplateCategory(string value, string fallback)
	{
		string key = (value ?? "").Trim().ToLowerInvariant();
		switch (key)
		{
		case "greeting":
		case "greetings":
		case "ترحيب":
			return "greetings";
		case "offer":
		case "offers":
		case "عروض":
			return "offers";
		case "order":
		case "orders":
		case "طلبات":
			return "orders";
		case "support":
		case "دعم":
			return "support";
		case "reminder":
		case "reminders":
		case "تذكير":
			return "reminders";
		case "seasonal":
		case "مواسم":
			return "seasonal";
		default:
			string safe = (fallback ?? "").Trim().ToLowerInvariant();
			return TemplateCategories.Contains(safe) ? safe : "greetings";
		}
	}

	private static string NormalizeTemplateLang(string value, string fallback)
	{
		string key = (value ?? "").Trim().ToLowerInvariant();
		if (key.StartsWith("ar") || key == "arabic" || key == "العربية" || key == "عربي")
		{
			return "ar";
		}
		if (key.StartsWith("en") || key == "english" || key == "الإنجليزية")
		{
			return "en";
		}
		return fallback == "ar" ? "ar" : "en";
	}

	private static List<List<string>> TemplatesCsvRows(string raw)
	{
		List<List<string>> rows = new List<List<string>>();
		List<string> row = new List<string>();
		StringBuilder field = new StringBuilder();
		bool quoted = false;
		string input = raw ?? "";
		for (int index = 0; index < input.Length; index++)
		{
			char current = input[index];
			if (quoted)
			{
				if (current == '"')
				{
					if (index + 1 < input.Length && input[index + 1] == '"')
					{
						field.Append('"');
						index++;
					}
					else
					{
						quoted = false;
					}
				}
				else
				{
					field.Append(current);
				}
				continue;
			}
			if (current == '"' && field.ToString().Trim().Length == 0)
			{
				field.Clear();
				quoted = true;
				continue;
			}
			if (current == ',' || current == '\t')
			{
				row.Add(field.ToString());
				field.Clear();
				continue;
			}
			if (current == '\r')
			{
				continue;
			}
			if (current == '\n')
			{
				row.Add(field.ToString());
				field.Clear();
				rows.Add(row);
				row = new List<string>();
				continue;
			}
			field.Append(current);
		}
		if (field.Length > 0 || row.Count > 0)
		{
			row.Add(field.ToString());
			rows.Add(row);
		}
		return rows;
	}

	private static List<MessageTemplate> TemplatesParseCsv(string raw, string defaultCategory, string defaultLang)
	{
		List<MessageTemplate> result = new List<MessageTemplate>();
		List<List<string>> rows = TemplatesCsvRows(raw);
		if (rows.Count == 0)
		{
			return result;
		}
		int nameIndex = 0;
		int categoryIndex = 1;
		int langIndex = 2;
		int textIndex = 3;
		bool header = false;
		int headerName = TemplatesCsvHeader(rows[0], "name");
		int headerText = TemplatesCsvHeader(rows[0], "text");
		if (headerName >= 0 && headerText >= 0)
		{
			header = true;
			nameIndex = headerName;
			textIndex = headerText;
			categoryIndex = TemplatesCsvHeader(rows[0], "category");
			langIndex = TemplatesCsvHeader(rows[0], "lang");
			if (langIndex < 0)
			{
				langIndex = TemplatesCsvHeader(rows[0], "language");
			}
		}
		for (int index = header ? 1 : 0; index < rows.Count; index++)
		{
			List<string> row = rows[index];
			string name;
			string text;
			string category;
			string lang;
			if (header)
			{
				name = TemplatesCsvCell(row, nameIndex);
				text = TemplatesCsvCell(row, textIndex);
				category = TemplatesCsvCell(row, categoryIndex);
				lang = TemplatesCsvCell(row, langIndex);
			}
			else if (row.Count >= 4)
			{
				name = TemplatesCsvCell(row, 0);
				category = TemplatesCsvCell(row, 1);
				lang = TemplatesCsvCell(row, 2);
				text = TemplatesCsvCell(row, 3);
			}
			else if (row.Count == 3)
			{
				name = TemplatesCsvCell(row, 0);
				category = TemplatesCsvCell(row, 1);
				lang = "";
				text = TemplatesCsvCell(row, 2);
			}
			else if (row.Count == 2)
			{
				name = TemplatesCsvCell(row, 0);
				category = "";
				lang = "";
				text = TemplatesCsvCell(row, 1);
			}
			else
			{
				continue;
			}
			TemplatesAddImported(result, name, text, category, lang, defaultCategory, defaultLang);
		}
		return result;
	}

	private static List<MessageTemplate> TemplatesParseText(string raw, string defaultCategory, string defaultLang)
	{
		List<MessageTemplate> result = new List<MessageTemplate>();
		string normalized = (raw ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
		List<List<string>> blocks = new List<List<string>>();
		List<string> block = new List<string>();
		foreach (string line in normalized.Split('\n'))
		{
			if (string.IsNullOrWhiteSpace(line))
			{
				if (block.Count > 0)
				{
					blocks.Add(block);
					block = new List<string>();
				}
				continue;
			}
			block.Add(line.TrimEnd());
		}
		if (block.Count > 0)
		{
			blocks.Add(block);
		}
		foreach (List<string> lines in blocks)
		{
			string name;
			string text;
			if (lines.Count >= 2 && lines[0].Trim().Length <= TemplateNameLimit)
			{
				name = lines[0].Trim();
				text = string.Join("\n", lines.Skip(1)).Trim();
			}
			else
			{
				text = string.Join("\n", lines).Trim();
				name = TemplatesNameFromText(text);
			}
			TemplatesAddImported(result, name, text, "", "", defaultCategory, defaultLang);
		}
		return result;
	}

	private static void TemplatesAddImported(List<MessageTemplate> target, string name, string text, string category, string lang, string defaultCategory, string defaultLang)
	{
		string cleanName = (name ?? "").Trim();
		string cleanText = (text ?? "").Trim();
		if (cleanName.Length == 0 || cleanText.Length == 0)
		{
			return;
		}
		if (cleanName.Length > TemplateNameLimit)
		{
			cleanName = cleanName.Substring(0, TemplateNameLimit).TrimEnd();
		}
		if (cleanText.Length > TemplateTextLimit)
		{
			return;
		}
		string now = TemplatesNow();
		target.Add(new MessageTemplate
		{
			id = TemplatesNewId(),
			name = cleanName,
			category = NormalizeTemplateCategory(category, defaultCategory),
			lang = NormalizeTemplateLang(lang, defaultLang),
			text = cleanText,
			createdAt = now,
			updatedAt = now
		});
	}

	private static int TemplatesCsvHeader(List<string> row, string name)
	{
		for (int index = 0; index < row.Count; index++)
		{
			string cell = (row[index] ?? "").Trim().TrimStart('\uFEFF');
			if (string.Equals(cell, name, StringComparison.OrdinalIgnoreCase))
			{
				return index;
			}
		}
		return -1;
	}

	private static string TemplatesCsvCell(List<string> row, int index)
	{
		if (row == null || index < 0 || index >= row.Count)
		{
			return "";
		}
		return (row[index] ?? "").Trim().TrimStart('\uFEFF');
	}

	private static string TemplatesNameFromText(string text)
	{
		string clean = string.Join(" ", (text ?? "").Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));
		if (clean.Length == 0)
		{
			return "";
		}
		return clean.Length <= 40 ? clean : clean.Substring(0, 40).TrimEnd() + "…";
	}

	private static string TemplatesCsvField(string value)
	{
		string text = value ?? "";
		if (text.IndexOfAny(new[] { ',', '"', '\r', '\n', '\t' }) >= 0)
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}

	private static List<MessageTemplate> TemplateBuiltins()
	{
		List<MessageTemplate> list = new List<MessageTemplate>();
		TemplatesAddPair(list, "greeting", "Quick greeting", "تحية سريعة", "greetings",
			"Hello [NAME] 👋\nHope you're having a [good|great] day. How can we help you today?",
			"مرحبًا [NAME] 👋\nنتمنى لك يومًا [سعيدًا|مميزًا]. كيف نقدر نساعدك اليوم؟");
		TemplatesAddPair(list, "welcome", "Welcome new customer", "ترحيب بعميل جديد", "greetings",
			"Welcome [NAME]! 🌟\nThank you for choosing us. We're glad to have you with us, and our team is ready to help with anything you need.\nReply to this message anytime — we're here for you.",
			"أهلًا وسهلًا [NAME]! 🌟\nشكرًا لاختيارك لنا. يسعدنا انضمامك إلينا، وفريقنا جاهز لمساعدتك في أي شيء تحتاجه.\nرد على هذه الرسالة في أي وقت — نحن هنا من أجلك.");
		TemplatesAddPair(list, "friday", "Friday blessing", "جمعة مباركة", "seasonal",
			"Peaceful Friday, [NAME] 🌙\nMay your day be filled with calm, blessings and time with the people you love.\nJumu'ah Mubarak.",
			"جمعة مباركة [NAME] 🌙\nتقبل الله منا ومنك صالح الأعمال، وجعل يومك مليئًا بالطمأنينة والخير.\nجمعة مباركة.");
		TemplatesAddPair(list, "weekend-offer", "Weekend offer", "عروض الويكند", "offers",
			"Weekend offer 🎉\n[NAME], enjoy [15%|20%|25%] off your favourite items this weekend only.\nUse code [WEEKEND|FRIDAY|SAVE] before [DATE].\nDelivery is available in Jeddah, Riyadh and Makkah.",
			"عروض الويكند 🎉\n[NAME]، استفد من خصم [15%|20%|25%] على منتجاتك المفضلة هذا الويكند فقط.\nاستخدم كود [WEEKEND|FRIDAY|SAVE] قبل [DATE].\nالتوصيل متاح في جدة والرياض ومكة.");
		TemplatesAddPair(list, "eid", "Eid greeting", "تهنئة العيد", "seasonal",
			"Eid Mubarak [NAME] 🌙✨\nMay this Eid bring joy, health and blessings to you and your family.\nWith warm wishes from all of us.",
			"عيد مبارك [NAME] 🌙✨\nأسعد الله عيدك، وكل عام وأنت وأهلك بخير وصحة وسعادة.\nمع أطيب تحياتنا.");
		TemplatesAddPair(list, "ramadan-offer", "Ramadan offer", "عرض رمضان", "seasonal",
			"Ramadan Kareem [NAME] 🌙\nOur Ramadan offer is here: [10%|15%|20%] off all orders until [DATE].\nOrder before [TIME] for same-day delivery in Jeddah, Riyadh and Makkah.",
			"رمضان كريم [NAME] 🌙\nعرض رمضان وصل: خصم [10%|15%|20%] على جميع الطلبات حتى [DATE].\nاطلب قبل [TIME] للتوصيل في نفس اليوم داخل جدة والرياض ومكة.");
		TemplatesAddPair(list, "national-day", "Saudi National Day", "اليوم الوطني السعودي", "seasonal",
			"Happy Saudi National Day [NAME] 🇸🇦\nCelebrate with us — enjoy [10%|15%|20%] off your order until [DATE].\nProud to serve you across the Kingdom.",
			"كل عام ووطننا بخير [NAME] 🇸🇦\nاحتفل معنا بعرض اليوم الوطني: خصم [10%|15%|20%] على طلبك حتى [DATE].\nفخورون بخدمتك في جميع مناطق المملكة.");
		TemplatesAddPair(list, "price-inquiry", "Price inquiry reply", "رد على استفسار السعر", "support",
			"Thanks for reaching out, [NAME] 🙌\nTell me which item caught your eye and I'll confirm the exact price and availability right away.\nWe deliver to Jeddah, Riyadh and Makkah.",
			"شكرًا لتواصلك [NAME] 🙌\nحدد لي المنتج الذي أعجبك وسأؤكد لك السعر النهائي والتوفر مباشرة.\nنوصل إلى جدة والرياض ومكة.");
		TemplatesAddPair(list, "delivery", "Delivery times and areas", "مواعيد ومناطق التوصيل", "support",
			"Delivery information 🚚\n[NAME], we deliver to Jeddah, Riyadh and Makkah.\nOrders placed before [TIME] arrive the same day; other areas usually take [2|3] days.\nDelivery is free for orders above [150|200|250] SAR.",
			"معلومات التوصيل 🚚\n[NAME]، نوصل إلى جدة والرياض ومكة.\nالطلبات قبل [TIME] تصل في نفس اليوم، وباقي المناطق عادة خلال [2|3] أيام.\nالتوصيل مجاني للطلبات فوق [150|200|250] ريال.");
		TemplatesAddPair(list, "order-confirm", "Order confirmation", "تأكيد الطلب", "orders",
			"Order confirmed ✅\nThank you [NAME], we've received order #[RANDOM] and started preparing it.\nWe'll message you again as soon as it's ready. Expected delivery: [DAY] at [TIME].",
			"تم تأكيد الطلب ✅\nشكرًا [NAME]، استلمنا طلبك رقم #[RANDOM] وبدأنا بتجهيزه.\nسنراسلك فور جاهزيته. موعد التسليم المتوقع: [DAY] الساعة [TIME].");
		TemplatesAddPair(list, "order-ready", "Order ready", "الطلب جاهز", "orders",
			"Your order is ready 🎉\n[NAME], your order is packed and ready for delivery.\nOur driver will contact you on [PHONE] before arriving. Please keep your phone nearby.",
			"طلبك جاهز 🎉\n[NAME]، تم تجهيز طلبك وتغليفه وهو جاهز للتوصيل.\nسيتواصل معك المندوب على [PHONE] قبل الوصول. نرجو إبقاء الجوال قريبًا.");
		TemplatesAddPair(list, "appointment", "Appointment reminder", "تذكير بالموعد", "reminders",
			"Appointment reminder ⏰\nHi [NAME], this is a friendly reminder of your appointment on [DAY] at [TIME].\nReply YES to confirm or message us to reschedule. See you soon!",
			"تذكير بموعدك ⏰\nمرحبًا [NAME]، نذكّرك بموعدك يوم [DAY] الساعة [TIME].\nرد بـ نعم للتأكيد أو راسلنا لتغيير الموعد. نراك قريبًا!");
		TemplatesAddPair(list, "thanks", "Thank you after purchase", "شكر بعد الشراء", "orders",
			"Thank you for your order [NAME] 💚\nWe hope you're enjoying it. Your feedback means a lot to us, and a quick review helps other customers find us.\nIf anything isn't perfect, reply here and we'll make it right.",
			"شكرًا لطلبك [NAME] 💚\nنتمنى أنك استمتعت به. رأيك يهمنا كثيرًا، وتقييمك السريع يساعد عملاء آخرين على الوصول إلينا.\nإذا احتجت أي مساعدة، رد هنا وسنصلح الأمر فورًا.");
		TemplatesAddPair(list, "restock", "Back in stock", "توفر المنتج مجددًا", "offers",
			"Back in stock 🔔\nGood news [NAME] — the item you asked about is available again.\nQuantities are limited, so reply now to reserve yours before [DATE].",
			"وصل مجددًا 🔔\nخبر سعيد [NAME] — المنتج الذي سألت عنه متوفر مرة أخرى.\nالكميات محدودة، رد الآن لحجز طلبك قبل [DATE].");
		TemplatesAddPair(list, "follow-up", "Polite follow-up", "متابعة ودية", "reminders",
			"Just checking in 👋\nHi [NAME], I wanted to follow up on your last message. Is there anything I can help you with today?\nNo pressure at all — I'm here whenever you're ready.",
			"متابعة ودية 👋\nمرحبًا [NAME]، حبيت أتابع معك بخصوص رسالتك الأخيرة. هل تحتاج أي مساعدة اليوم؟\nلا يوجد أي ضغط — أنا هنا وقت ما تكون جاهز.");
		return list;
	}

	private static void TemplatesAddPair(List<MessageTemplate> target, string key, string nameEn, string nameAr, string category, string textEn, string textAr)
	{
		target.Add(TemplatesBuiltin(key, nameEn, category, "en", textEn));
		target.Add(TemplatesBuiltin(key, nameAr, category, "ar", textAr));
	}

	private static MessageTemplate TemplatesBuiltin(string key, string name, string category, string lang, string text)
	{
		return new MessageTemplate
		{
			id = "builtin-" + lang + "-" + key,
			name = name,
			category = category,
			lang = lang,
			text = text,
			createdAt = "",
			updatedAt = ""
		};
	}
}
