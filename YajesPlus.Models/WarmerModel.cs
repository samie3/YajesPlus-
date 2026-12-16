using System.Collections.Generic;

namespace YajesPlus.Models;

public class WarmerModel
{
	public List<WarmerContactModel> SelectedAccountNames { get; set; }

	public string selectedText { get; set; }

	public int delayFrom { get; set; }

	public int delayTo { get; set; }

	public int warmmingMethod { get; set; }
}
