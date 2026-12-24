using System.Net;

namespace YajesPlus;

/// <summary>
/// 1.0.26 (audit A10): the legacy WinForms button / poll previews build a small HTML page from the user's own button
/// text. Every value is escaped before it goes into the page, so a button called "&lt;img onerror=…&gt;" shows as text
/// instead of running.
/// </summary>
internal static class HtmlPreview
{
	/// <summary>Text for between tags.</summary>
	public static string Text(string value)
	{
		return WebUtility.HtmlEncode(value ?? "");
	}

	/// <summary>A value for a single-quoted attribute (id='…').</summary>
	public static string Attr(object value)
	{
		return WebUtility.HtmlEncode(value?.ToString() ?? "").Replace("'", "&#39;");
	}
}
