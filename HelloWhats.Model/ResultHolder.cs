using System.Collections.Generic;

namespace HelloWhats.Model;

public class ResultHolder
{
	public string MainLink { get; set; }

	public List<string> subLinks { get; set; }

	public List<WebItemModel> mobiles { get; set; }

	public List<WebItemModel> emailIds { get; set; }
}
