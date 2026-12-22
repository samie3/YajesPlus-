using System;
using System.Collections.Generic;
using System.Text;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// Round 3: WhatsApp Web cannot send real interactive buttons reliably (they often do not show on iPhone, or do not
/// arrive at all). With WhatsApp Web (browser type 2) a message with buttons is sent as plain text that always arrives:
/// the title, the message, numbered options (reply buttons), links and phone numbers written out, then the footer.
/// The Buttons dialog says so in one line (composer.buttonsTextNote, EN + AR).
/// </summary>
internal static class ButtonFallback
{
	public static string Compose(string message, ButtonHolderModel holder)
	{
		StringBuilder text = new StringBuilder();
		string title = (holder?.title ?? "").Trim();
		string body = message ?? "";
		string footer = (holder?.footer ?? "").Trim();
		if (title.Length > 0)
		{
			text.Append('*').Append(title).Append('*').Append('\n');
		}
		text.Append(body.TrimEnd());
		List<string> lines = Lines(holder);
		if (lines.Count > 0)
		{
			text.Append(text.Length > 0 ? "\n\n" : "");
			text.Append(string.Join("\n", lines));
		}
		if (footer.Length > 0)
		{
			text.Append("\n\n_").Append(footer).Append('_');
		}
		return text.ToString();
	}

	/// <summary>One line per button: "1. Yes" for a reply, "Text: https://..." for a link, "Text: +966..." for a call.</summary>
	public static List<string> Lines(ButtonHolderModel holder)
	{
		List<string> lines = new List<string>();
		if (holder?.buttons == null)
		{
			return lines;
		}
		int option = 0;
		foreach (ButtonsModel button in holder.buttons)
		{
			if (button == null)
			{
				continue;
			}
			string label = (button.text ?? "").Trim();
			string url = (button.url ?? "").Trim();
			string phone = (button.phoneNumber ?? "").Trim();
			if (url.Length > 0)
			{
				lines.Add(label.Length > 0 ? label + ": " + url : url);
			}
			else if (phone.Length > 0)
			{
				lines.Add(label.Length > 0 ? label + ": " + phone : phone);
			}
			else if (label.Length > 0)
			{
				option++;
				lines.Add(option + ". " + label);
			}
		}
		return lines;
	}
}
