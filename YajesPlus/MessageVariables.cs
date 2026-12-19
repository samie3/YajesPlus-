using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// Message variables such as [FIRST_NAME] or [الاسم الأول]. English tokens produce English text and Arabic tokens
/// produce Arabic text, so a message never mixes languages. Digits are always Latin (what WhatsApp users in the Gulf
/// type and read). The same rules are mirrored in WebUI/app.js (previewVariables) for the composer preview.
/// </summary>
public static class MessageVariables
{
	private enum Kind
	{
		FullName,
		FirstName,
		Phone,
		City,
		Company,
		Date,
		HijriDate,
		Day,
		Time,
		DateTime,
		Greeting,
		Random
	}

	private static readonly Dictionary<string, (Kind Kind, bool Arabic)> Tokens = BuildTokens();

	private static readonly Regex TokenPattern = new Regex(@"\[([^\[\]\r\n]{1,40})\]", RegexOptions.Compiled);

	private static readonly string[] CityColumns = { "city", "town", "المدينة", "مدينة", "المدينه" };

	private static readonly string[] CompanyColumns = { "company", "business", "business name", "company name", "الشركة", "اسم الشركة", "الشركه", "المنشأة", "اسم المنشأة", "النشاط", "النشاط التجاري" };

	private static readonly string[] NamePrefixes = { "عبد", "أبو", "ابو", "أبي", "ابي", "بن", "ابن", "أم", "ام", "آل", "ال" };

	private static readonly string[] HijriMonthsAr = { "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة", "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة" };

	private static readonly string[] HijriMonthsEn = { "Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah", "Rajab", "Shaban", "Ramadan", "Shawwal", "Dhu al-Qadah", "Dhu al-Hijjah" };

	private static readonly string[] GregorianMonthsAr = { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" };

	private static readonly string[] DaysAr = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };

	private static readonly Random random = new Random();

	private static Dictionary<string, (Kind, bool)> BuildTokens()
	{
		Dictionary<string, (Kind, bool)> map = new Dictionary<string, (Kind, bool)>(StringComparer.Ordinal);
		void En(Kind kind, params string[] names)
		{
			foreach (string name in names)
			{
				map[Key(name)] = (kind, false);
			}
		}
		void Ar(Kind kind, params string[] names)
		{
			foreach (string name in names)
			{
				map[Key(name)] = (kind, true);
			}
		}
		En(Kind.FullName, "NAME", "FULL_NAME", "FULLNAME");
		En(Kind.FirstName, "FIRST_NAME", "FIRSTNAME");
		En(Kind.Phone, "PHONE", "NUMBER", "MOBILE");
		En(Kind.City, "CITY");
		En(Kind.Company, "COMPANY", "BUSINESS");
		En(Kind.Date, "DATE");
		En(Kind.HijriDate, "HIJRI_DATE", "HIJRI");
		En(Kind.Day, "DAY");
		En(Kind.Time, "TIME");
		En(Kind.DateTime, "DATETIME");
		En(Kind.Greeting, "GREETING");
		En(Kind.Random, "RANDOM");
		Ar(Kind.FullName, "الاسم", "الاسم الكامل");
		Ar(Kind.FirstName, "الاسم الأول", "الاسم الاول");
		Ar(Kind.Phone, "الهاتف", "رقم الجوال", "الجوال", "رقم الهاتف");
		Ar(Kind.City, "المدينة");
		Ar(Kind.Company, "اسم الشركة", "الشركة");
		Ar(Kind.Date, "التاريخ", "التاريخ الميلادي");
		Ar(Kind.HijriDate, "التاريخ الهجري");
		Ar(Kind.Day, "اليوم");
		Ar(Kind.Time, "الوقت");
		Ar(Kind.Greeting, "التحية");
		Ar(Kind.Random, "رقم عشوائي");
		return map;
	}

	private static string Key(string token)
	{
		string text = (token ?? "").Trim().Replace('_', ' ').Replace('-', ' ');
		text = Regex.Replace(text, @"\s+", " ");
		return text.ToUpperInvariant();
	}

	/// <summary>A per-recipient copy of a message's files, so a caption filled in for one recipient is never
	/// sent to the next one.</summary>
	public static List<FilesModel> CloneFiles(List<FilesModel> files)
	{
		if (files == null || files.Count == 0)
		{
			return files ?? new List<FilesModel>();
		}
		try
		{
			return Newtonsoft.Json.JsonConvert.DeserializeObject<List<FilesModel>>(Newtonsoft.Json.JsonConvert.SerializeObject(files)) ?? files;
		}
		catch (Exception)
		{
			return files;
		}
	}

	/// <summary>True when the text uses a variable that needs the recipient's name.</summary>
	public static bool UsesName(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		foreach (Match match in TokenPattern.Matches(text))
		{
			if (Tokens.TryGetValue(Key(match.Groups[1].Value), out var token) && (token.Kind == Kind.FullName || token.Kind == Kind.FirstName))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Replaces every known variable. Unknown [x|y] groups are spintax (one option chosen at random).</summary>
	public static string Expand(string text, string name, string number, IEnumerable<ParameterModel> parameters, DateTime? now = null)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0)
		{
			return text;
		}
		DateTime at = now ?? DateTime.Now;
		bool removedSomething = false;
		string result = TokenPattern.Replace(text, delegate (Match match)
		{
			string content = match.Groups[1].Value.Trim();
			if (content.Length == 0)
			{
				return match.Value;
			}
			if (Tokens.TryGetValue(Key(content), out var token))
			{
				string value = Value(token.Kind, token.Arabic, name, number, parameters, at);
				if (string.IsNullOrEmpty(value))
				{
					removedSomething = true;
				}
				return value ?? "";
			}
			if (content.IndexOf('|') >= 0 || content.IndexOf(',') >= 0 || content.IndexOf('،') >= 0)
			{
				string[] options = content.Split(new[] { '|', ',', '،' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).Where(item => item.Length > 0).ToArray();
				if (options.Length > 0)
				{
					lock (random)
					{
						return options[random.Next(options.Length)];
					}
				}
			}
			return match.Value;
		});
		if (removedSomething)
		{
			// "Hello [NAME], ..." with no name becomes "Hello, ..." rather than "Hello , ...".
			result = Regex.Replace(result, @"[ \t]{2,}", " ");
			result = Regex.Replace(result, @"[ \t]+([,،.!؟?:؛])", "$1");
			result = Regex.Replace(result, @"(^|\n)[ \t]+", "$1");
			result = Regex.Replace(result, @"[ \t]+(\n|$)", "$1");
		}
		return result;
	}

	private static string Value(Kind kind, bool arabic, string name, string number, IEnumerable<ParameterModel> parameters, DateTime at)
	{
		switch (kind)
		{
		case Kind.FullName:
			return CleanName(name);
		case Kind.FirstName:
			return FirstName(name);
		case Kind.Phone:
			return DisplayPhone(number);
		case Kind.City:
			return Column(parameters, CityColumns);
		case Kind.Company:
			return Column(parameters, CompanyColumns);
		case Kind.Date:
			return arabic ? at.Day + " " + GregorianMonthsAr[at.Month - 1] + " " + at.Year : at.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
		case Kind.HijriDate:
			return HijriDate(at, arabic);
		case Kind.Day:
			return arabic ? DaysAr[(int)at.DayOfWeek] : at.ToString("dddd", CultureInfo.InvariantCulture);
		case Kind.Time:
			return Time(at, arabic);
		case Kind.DateTime:
			return (arabic ? at.Day + " " + GregorianMonthsAr[at.Month - 1] + " " + at.Year : at.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)) + " " + Time(at, arabic);
		case Kind.Greeting:
			if (arabic)
			{
				return at.Hour < 12 ? "صباح الخير" : "مساء الخير";
			}
			return at.Hour < 12 ? "Good morning" : at.Hour < 17 ? "Good afternoon" : "Good evening";
		case Kind.Random:
			lock (random)
			{
				return random.Next(1000, 10000).ToString(CultureInfo.InvariantCulture);
			}
		default:
			return "";
		}
	}

	private static string Time(DateTime at, bool arabic)
	{
		int hour = at.Hour % 12 == 0 ? 12 : at.Hour % 12;
		string suffix = arabic ? (at.Hour < 12 ? "ص" : "م") : (at.Hour < 12 ? "AM" : "PM");
		return hour.ToString(CultureInfo.InvariantCulture) + ":" + at.Minute.ToString("00", CultureInfo.InvariantCulture) + " " + suffix;
	}

	public static string HijriDate(DateTime at, bool arabic)
	{
		try
		{
			UmAlQuraCalendar calendar = new UmAlQuraCalendar();
			int day = calendar.GetDayOfMonth(at);
			int month = calendar.GetMonth(at);
			int year = calendar.GetYear(at);
			return arabic ? day + " " + HijriMonthsAr[month - 1] + " " + year + " هـ" : day + " " + HijriMonthsEn[month - 1] + " " + year + " AH";
		}
		catch (ArgumentOutOfRangeException)
		{
			return "";
		}
	}

	private static string CleanName(string name)
	{
		string text = (name ?? "").Trim();
		if (text.Length == 0 || !text.Any(char.IsLetter))
		{
			return "";
		}
		return Regex.Replace(text, @"\s+", " ");
	}

	public static string FirstName(string name)
	{
		string text = CleanName(name);
		if (text.Length == 0)
		{
			return "";
		}
		string[] parts = text.Split(' ');
		if (parts.Length > 1 && NamePrefixes.Contains(parts[0]))
		{
			return parts[0] + " " + parts[1];
		}
		return parts[0];
	}

	private static string DisplayPhone(string number)
	{
		string text = (number ?? "").Trim();
		int at = text.IndexOf('@');
		if (at > 0)
		{
			text = text.Substring(0, at);
		}
		string digits = new string(text.Where(char.IsDigit).ToArray());
		if (digits.Length == 0)
		{
			return "";
		}
		return "+" + digits;
	}

	private static string Column(IEnumerable<ParameterModel> parameters, string[] names)
	{
		if (parameters == null)
		{
			return "";
		}
		foreach (ParameterModel parameter in parameters)
		{
			if (parameter == null || string.IsNullOrWhiteSpace(parameter.ParameterName))
			{
				continue;
			}
			string column = parameter.ParameterName.Trim().ToLowerInvariant();
			if (names.Contains(column))
			{
				return (parameter.ParameterValue ?? "").Trim();
			}
		}
		return "";
	}
}
