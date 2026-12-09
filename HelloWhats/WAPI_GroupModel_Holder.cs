using System.Collections.Generic;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats;

internal class WAPI_GroupModel_Holder
{
	public List<string> groupIds { get; set; }

	public List<WAPI_GroupModel> groups { get; set; }
}
