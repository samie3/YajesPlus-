using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using YajesPlus.Contacts;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

public partial class YajesForm
{
	private WebCommandResult PasteWebContacts(JObject payload)
	{
		string text = payload.Value<string>("text") ?? "";
		List<string> existing = new List<string>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			existing.Add(Convert.ToString(row.Cells[0].Value) ?? "");
		}
		ContactParseResult parsed = ContactTextParser.Parse(text, existing, 100000);
		int added = 0;
		SuspendMainRefresh();
		try
		{
			foreach (ParsedContact contact in parsed.Contacts)
			{
				int index = gridTargets.Rows.Add();
				gridTargets.Rows[index].Cells[0].Value = contact.Number;
				if (gridTargets.Columns.Count > 1)
				{
					gridTargets.Rows[index].Cells[1].Value = contact.Name;
				}
				added++;
			}
		}
		finally
		{
			ResumeMainRefresh();
		}
		PushWebState();
		return new WebCommandResult
		{
			Data = new
			{
				added = added,
				duplicates = parsed.Duplicates,
				existing = parsed.Existing,
				invalid = parsed.Invalid,
				count = ContactRowCount()
			}
		};
	}
}
