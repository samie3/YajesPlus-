using System.Collections.Generic;
using YajesPlus.Models;
using WASender.Models;

namespace YajesPlus;

internal class WAPI_GroupModel_Holder
{
	public List<string> groupIds { get; set; }

	public List<WAPI_GroupModel> groups { get; set; }
}
