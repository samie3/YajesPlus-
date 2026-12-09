using System;
using System.Collections.Generic;

namespace HelloWhats;

public static class LicenseGate
{
	public const string ValidKey = "LicencaValida";

	public static bool IsValid(IDictionary<object, object> result)
	{
		if (result == null)
		{
			return false;
		}
		return result.TryGetValue(ValidKey, out object value) && value is bool valid && valid;
	}

	public static bool IsExpired(DateTime endDate, DateTime now)
	{
		return endDate < now;
	}
}