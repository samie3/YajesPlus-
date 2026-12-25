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

namespace YajesPlus;

public partial class YajesForm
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
			// No language chosen: take it from the text (share of Arabic letters).
			lang = TemplateDetectLang(text, Strings.IsRTL() ? "ar" : "en");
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

	internal static string TemplateDetectLang(string text, string fallback)
	{
		return TextLanguage.Detect(text, fallback);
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
			lang = string.IsNullOrWhiteSpace(lang) ? TemplateDetectLang(cleanText, defaultLang) : NormalizeTemplateLang(lang, defaultLang),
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
		// 1.0.28: Saudi occasions with the line that tells the customer how to stop (shown first).
		foreach (YajesPlus.Contacts.OccasionTemplate occasion in YajesPlus.Contacts.OccasionTemplates.All)
		{
			TemplatesAddPair(list, occasion.Key, occasion.NameEn, occasion.NameAr, occasion.Category, occasion.TextEn, occasion.TextAr);
		}
		TemplatesAddPair(list, "greeting", "Quick greeting", "تحية سريعة", "greetings",
			"[GREETING] [FIRST_NAME],\nHope you are having a {good|great} day. How can we help you today?",
			"[التحية] [الاسم الأول]،\nنتمنى لك يومًا {سعيدًا|جميلًا}. كيف نقدر نساعدك اليوم؟");
		TemplatesAddPair(list, "welcome", "Welcome new customer", "ترحيب بعميل جديد", "greetings",
			"Welcome [FIRST_NAME],\nThank you for choosing us. Our team is ready to help with anything you need.\nReply to this message anytime.",
			"أهلًا وسهلًا [الاسم الأول]،\nشكرًا لاختيارك لنا. فريقنا جاهز لمساعدتك في كل ما تحتاجه.\nراسلنا على هذا الرقم في أي وقت.");
		TemplatesAddPair(list, "friday", "Friday blessing", "جمعة مباركة", "seasonal",
			"Jumu'ah Mubarak, [FIRST_NAME].\nMay your day be filled with calm, blessings and time with the people you love.",
			"جمعة مباركة يا [الاسم الأول]،\nتقبّل الله منا ومنكم صالح الأعمال، وجعل يومك مليئًا بالطمأنينة والخير.");
		TemplatesAddPair(list, "weekend-offer", "Weekend offer", "عروض نهاية الأسبوع", "offers",
			"Weekend offer\n[FIRST_NAME], enjoy {15%|20%|25%} off your favourite items this weekend only.\nUse code {WEEKEND|FRIDAY|SAVE} at checkout.",
			"عروض نهاية الأسبوع\n[الاسم الأول]، استفد من خصم {15%|20%|25%} على منتجاتك المفضلة هذا الأسبوع فقط.\nاستخدم كود {WEEKEND|FRIDAY|SAVE} عند الطلب.");
		TemplatesAddPair(list, "eid", "Eid greeting", "تهنئة العيد", "seasonal",
			"Eid Mubarak, [FIRST_NAME].\nMay this Eid bring joy, health and blessings to you and your family.",
			"عيدكم مبارك يا [الاسم الأول]،\nأسعد الله أيامكم، وكل عام وأنتم بخير وصحة وسعادة.");
		TemplatesAddPair(list, "ramadan-offer", "Ramadan offer", "عرض رمضان", "seasonal",
			"Ramadan Kareem, [FIRST_NAME].\nOur Ramadan offer is here: {10%|15%|20%} off all orders this month.\nOrder before 4 PM for same-day delivery.",
			"رمضان كريم يا [الاسم الأول]،\nوصل عرض رمضان: خصم {10%|15%|20%} على جميع الطلبات طوال الشهر.\nاطلب قبل الساعة 4 عصرًا ليصلك طلبك في اليوم نفسه.");
		TemplatesAddPair(list, "national-day", "Saudi National Day", "اليوم الوطني السعودي", "seasonal",
			"Happy Saudi National Day, [FIRST_NAME].\nCelebrate with us and enjoy {10%|15%|20%} off your order this week.",
			"كل عام ووطننا بخير يا [الاسم الأول]،\nاحتفل معنا بعرض اليوم الوطني: خصم {10%|15%|20%} على طلبك هذا الأسبوع.");
		TemplatesAddPair(list, "price-inquiry", "Price inquiry reply", "رد على استفسار السعر", "support",
			"Thanks for reaching out, [FIRST_NAME].\nTell me which item you are interested in and I will confirm the price and availability right away.",
			"شكرًا لتواصلك يا [الاسم الأول]،\nأخبرني بالمنتج الذي يهمك وسأؤكد لك السعر والتوفر مباشرة.");
		TemplatesAddPair(list, "delivery", "Delivery times and areas", "مواعيد ومناطق التوصيل", "support",
			"Delivery information\n[FIRST_NAME], orders placed before 4 PM arrive the same day; other areas usually take {2|3} days.\nDelivery is free for orders above {150|200|250} SAR.",
			"معلومات التوصيل\n[الاسم الأول]، الطلبات قبل الساعة 4 عصرًا تصل في اليوم نفسه، وباقي المناطق عادةً خلال {2|3} أيام.\nالتوصيل مجاني للطلبات فوق {150|200|250} ريال.");
		TemplatesAddPair(list, "order-confirm", "Order confirmation", "تأكيد الطلب", "orders",
			"Order confirmed\nThank you [FIRST_NAME], we received order #[RANDOM] on [DATE] and started preparing it.\nWe will message you again as soon as it is ready.",
			"تم تأكيد الطلب\nشكرًا يا [الاسم الأول]، استلمنا طلبك رقم [رقم عشوائي] بتاريخ [التاريخ] وبدأنا تجهيزه.\nسنراسلك فور جاهزيته.");
		TemplatesAddPair(list, "order-ready", "Order ready", "الطلب جاهز", "orders",
			"Your order is ready\n[FIRST_NAME], your order is packed and ready for delivery.\nOur driver will call you on [PHONE] before arriving.",
			"طلبك جاهز\n[الاسم الأول]، تم تجهيز طلبك وتغليفه وهو جاهز للتوصيل.\nسيتصل بك المندوب على [الهاتف] قبل الوصول.");
		TemplatesAddPair(list, "appointment", "Appointment reminder", "تذكير بالموعد", "reminders",
			"Appointment reminder\nHi [FIRST_NAME], this is a friendly reminder of your upcoming appointment.\nReply YES to confirm or message us to reschedule.",
			"تذكير بموعدك\nأهلًا [الاسم الأول]، نذكّرك بموعدك القادم معنا.\nأرسل «نعم» للتأكيد، أو راسلنا لتغيير الموعد.");
		TemplatesAddPair(list, "thanks", "Thank you after purchase", "شكر بعد الشراء", "orders",
			"Thank you for your order, [FIRST_NAME].\nWe hope you are enjoying it. A quick review helps other customers find us.\nIf anything is not right, reply here and we will fix it.",
			"شكرًا لطلبك يا [الاسم الأول]،\nنتمنى أن يكون قد أعجبك. تقييمك السريع يساعد عملاء آخرين على الوصول إلينا.\nإذا احتجت أي مساعدة فراسلنا هنا وسنعالج الأمر فورًا.");
		TemplatesAddPair(list, "restock", "Back in stock", "توفر المنتج مجددًا", "offers",
			"Back in stock\nGood news, [FIRST_NAME]: the item you asked about is available again.\nQuantities are limited, so reply now to reserve yours.",
			"توفر المنتج من جديد\nخبر سعيد يا [الاسم الأول]: المنتج الذي سألت عنه متوفر مرة أخرى.\nالكمية محدودة، فراسلنا الآن لحجز طلبك.");
		TemplatesAddPair(list, "follow-up", "Polite follow-up", "متابعة ودية", "reminders",
			"Hi [FIRST_NAME], I wanted to follow up on your last message.\nIs there anything I can help you with today?",
			"أهلًا [الاسم الأول]، أحببت أن أتابع معك بخصوص رسالتك الأخيرة.\nهل تحتاج أي مساعدة اليوم؟");
		// Marketing
		TemplatesAddPair(list, "new-arrival", "New arrivals", "وصل حديثًا", "offers",
			"{Hi|Hello} [FIRST_NAME],\nOur new collection {just arrived|is here}. Be the first to see it before it sells out.\nReply \"NEW\" and we will send you the photos.",
			"{أهلًا|مرحبًا} [الاسم الأول]،\n{وصلت|نزلت} تشكيلتنا الجديدة، وكن أول من يشوفها قبل نفادها.\nأرسل «جديد» ونرسل لك الصور.");
		TemplatesAddPair(list, "flash-sale", "Flash sale", "تخفيضات سريعة", "offers",
			"Flash sale, [FIRST_NAME]!\n{Today only|For the next 24 hours}: {20%|25%|30%} off selected items.\nReply now to order before stock runs out.",
			"تخفيضات سريعة يا [الاسم الأول]!\n{اليوم فقط|خلال 24 ساعة فقط}: خصم {20%|25%|30%} على منتجات مختارة.\nراسلنا الآن واطلب قبل نفاد الكمية.");
		TemplatesAddPair(list, "loyalty", "Thank-you discount for loyal customers", "خصم شكر للعملاء المميزين", "offers",
			"[FIRST_NAME], {thank you|thanks a lot} for being with us.\nAs a {small|special} thank you, here is {10%|15%} off your next order with code THANKS.",
			"[الاسم الأول]، {شكرًا لك|نشكرك من القلب} على ثقتك فينا.\nوكهدية {بسيطة|خاصة} لك: خصم {10%|15%} على طلبك القادم بكود THANKS.");
		TemplatesAddPair(list, "referral", "Refer a friend", "ادعُ صديقًا", "offers",
			"{Hi|Hello} [FIRST_NAME],\nShare us with a friend: when they order, you {both|each} get {50|75} SAR credit.\nJust send them this number.",
			"{أهلًا|مرحبًا} [الاسم الأول]،\nشارك متجرنا مع صديق، وعند أول طلب له {يحصل كل منكما|تحصلان معًا} على رصيد {50|75} ريال.\nأرسل له هذا الرقم فقط.");
		TemplatesAddPair(list, "free-delivery", "Free delivery this week", "توصيل مجاني هذا الأسبوع", "offers",
			"Good news, [FIRST_NAME]: delivery is free on {all orders|every order} {this week|until Thursday}.\nReply with what you need and we will handle the rest.",
			"خبر حلو يا [الاسم الأول]: التوصيل مجاني على {جميع الطلبات|كل الطلبات} {هذا الأسبوع|حتى يوم الخميس}.\nأرسل لنا طلبك ونتكفل بالباقي.");
		TemplatesAddPair(list, "last-chance", "Last chance", "الفرصة الأخيرة", "offers",
			"[FIRST_NAME], {last chance|final reminder}: our offer ends {tonight|tomorrow}.\nReply \"YES\" and we will reserve yours.",
			"[الاسم الأول]، {فرصة أخيرة|تذكير أخير}: عرضنا ينتهي {الليلة|بكرة}.\nأرسل «نعم» ونحجز طلبك.");
		// Greetings
		TemplatesAddPair(list, "good-morning", "Good morning", "صباح الخير", "greetings",
			"{Good morning|Morning} [FIRST_NAME],\nWishing you a {great|lovely|productive} day. We are here if you need anything.",
			"{صباح الخير|صباح النور} يا [الاسم الأول]،\nنتمنى لك يومًا {جميلًا|سعيدًا|موفقًا}، ونحن هنا إذا احتجت أي شيء.");
		TemplatesAddPair(list, "thanks-contact", "Thanks for contacting us", "شكرًا لتواصلك", "greetings",
			"{Thanks|Thank you} for {contacting|messaging} us, [FIRST_NAME].\nWe {received|got} your message and will reply {shortly|very soon}.",
			"{شكرًا|نشكرك} على تواصلك يا [الاسم الأول].\n{وصلتنا|استلمنا} رسالتك وسنرد عليك {قريبًا|خلال وقت قصير}.");
		TemplatesAddPair(list, "birthday", "Birthday wishes", "تهنئة عيد الميلاد", "greetings",
			"Happy birthday, [FIRST_NAME]! {🎉|🎂}\nWishing you a year full of {joy|happiness} and success. Enjoy {15%|20%} off any order this week as our gift.",
			"كل عام وأنت بخير يا [الاسم الأول]! {🎉|🎂}\nنتمنى لك سنة مليئة {بالفرح|بالسعادة} والنجاح، وهديتنا لك خصم {15%|20%} على أي طلب هذا الأسبوع.");
		TemplatesAddPair(list, "new-year", "New year greeting", "تهنئة العام الجديد", "seasonal",
			"Happy new year, [FIRST_NAME]!\nThank you for being with us. {Wishing you|May you have} a year of health and success.",
			"عام سعيد يا [الاسم الأول]!\nشكرًا لأنك معنا، {ونتمنى لك|وأسأل الله لك} عامًا مليئًا بالصحة والنجاح.");
		TemplatesAddPair(list, "ramadan-greeting", "Ramadan greeting", "تهنئة رمضان", "seasonal",
			"Ramadan Mubarak, [FIRST_NAME].\nMay this month bring you {peace|calm} and blessings.",
			"{مبارك عليكم الشهر|رمضان مبارك} يا [الاسم الأول]،\nأعاده الله علينا وعليكم بالخير {واليُمن|والبركات}.");
		TemplatesAddPair(list, "eid-adha", "Eid al-Adha greeting", "تهنئة عيد الأضحى", "seasonal",
			"Eid al-Adha Mubarak, [FIRST_NAME].\n{Wishing you and your family|May you and your family have} a blessed Eid.",
			"عيد أضحى مبارك يا [الاسم الأول]،\n{تقبّل الله منا ومنكم|أعاده الله عليكم بالخير}، وكل عام وأنتم بخير.");
		// Follow-up
		TemplatesAddPair(list, "quote-follow-up", "Quote follow-up", "متابعة عرض السعر", "reminders",
			"{Hi|Hello} [FIRST_NAME],\nJust following up on the quote we sent. {Do you have any questions?|Is there anything you would like us to change?}",
			"{أهلًا|مرحبًا} [الاسم الأول]،\nأتابع معك بخصوص عرض السعر اللي أرسلناه. {هل عندك أي استفسار؟|هل تحب نعدّل شيء فيه؟}");
		TemplatesAddPair(list, "cart-reminder", "Unfinished order reminder", "تذكير بطلب لم يكتمل", "reminders",
			"[FIRST_NAME], {you left|there are} items waiting in your order.\nReply \"DONE\" and we will {complete|confirm} it for you.",
			"[الاسم الأول]، {طلبك ما اكتمل|عندك منتجات بانتظارك}.\nأرسل «تم» ونكمل الطلب عنك.");
		TemplatesAddPair(list, "no-reply-follow-up", "Gentle follow-up after no reply", "متابعة لطيفة بعد عدم الرد", "reminders",
			"{Hi|Hello again} [FIRST_NAME],\nI did not want my last message to get lost. {Is now a good time to talk?|Would you like more details?}",
			"{أهلًا|مرحبًا مرة ثانية} [الاسم الأول]،\nحبيت أتأكد إن رسالتي السابقة وصلتك. {هل الوقت مناسب نتكلم؟|تحب أرسل لك تفاصيل أكثر؟}");
		TemplatesAddPair(list, "payment-reminder", "Payment reminder", "تذكير بالدفع", "reminders",
			"{Hi|Hello} [FIRST_NAME], a {friendly|quick} reminder that your invoice is due on [DATE].\nReply here if you have any questions.",
			"{أهلًا|مرحبًا} [الاسم الأول]، {تذكير بسيط|تذكير ودي} بأن موعد سداد فاتورتك [التاريخ].\nراسلنا هنا لأي استفسار.");
		TemplatesAddPair(list, "feedback", "Ask for feedback", "طلب رأي العميل", "support",
			"{Hi|Hello} [FIRST_NAME],\nHow was your {experience|order} with us? Rate us from 1 to 5, it {really helps|means a lot}.",
			"{أهلًا|مرحبًا} [الاسم الأول]،\nكيف كانت {تجربتك|طلبيتك} معنا؟ قيّمنا من 1 إلى 5، رأيك {يهمنا كثيرًا|يساعدنا نتحسن}.");
		TemplatesAddPair(list, "after-visit", "Thanks after a visit", "شكر بعد الزيارة", "support",
			"{Thank you|Thanks} for visiting us, [FIRST_NAME].\nIf you need anything else, just reply to this message.",
			"{شكرًا|نشكرك} على زيارتك يا [الاسم الأول].\nإذا احتجت أي شيء، رد على هذه الرسالة.");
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
