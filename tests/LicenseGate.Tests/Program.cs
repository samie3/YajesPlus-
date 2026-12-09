using System;
using System.Collections.Generic;
using HelloWhats;

internal static class Program
{
	private static int passed;
	private static int failed;

	private static void Check(string name, bool condition)
	{
		if (condition) { passed++; Console.WriteLine("PASS  " + name); }
		else { failed++; Console.WriteLine("FAIL  " + name); }
	}

	private static int Main()
	{
		var now = new DateTime(2026, 12, 5, 12, 0, 0);

		Check("null result is not valid", !LicenseGate.IsValid(null));
		Check("empty result is not valid", !LicenseGate.IsValid(new Dictionary<object, object>()));
		Check("LicencaValida=true is valid", LicenseGate.IsValid(new Dictionary<object, object> { { "LicencaValida", true } }));
		Check("LicencaValida=false is invalid", !LicenseGate.IsValid(new Dictionary<object, object> { { "LicencaValida", false } }));
		Check("string \"true\" is not accepted", !LicenseGate.IsValid(new Dictionary<object, object> { { "LicencaValida", "true" } }));
		Check("numeric 1 is not accepted", !LicenseGate.IsValid(new Dictionary<object, object> { { "LicencaValida", 1 } }));
		Check("null value is not accepted", !LicenseGate.IsValid(new Dictionary<object, object> { { "LicencaValida", null } }));
		Check("other keys do not grant a license", !LicenseGate.IsValid(new Dictionary<object, object> { { "Other", true } }));

		Check("license ended yesterday is expired", LicenseGate.IsExpired(now.AddDays(-1), now));
		Check("license ending tomorrow is not expired", !LicenseGate.IsExpired(now.AddDays(1), now));
		Check("license ending exactly now is not expired", !LicenseGate.IsExpired(now, now));

		Console.WriteLine();
		Console.WriteLine("Passed: " + passed + "  Failed: " + failed);
		return failed == 0 ? 0 : 1;
	}
}