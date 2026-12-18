using System;
using System.Collections.Generic;
using System.Linq;
using YajesPlus.MapsPlus;

// feat/maps (1.1.0): checks for phone normalisation, duplicate grouping/merging, website parsing, email syntax,
// grid planning and export filters. Prints each failure and exits 1 when any check fails.
internal static class Program
{
	private static int failures;
	private static int checks;

	private static void Equal<T>(T expected, T actual, string name)
	{
		checks++;
		if (!EqualityComparer<T>.Default.Equals(expected, actual))
		{
			failures++;
			Console.WriteLine("FAIL " + name + ": expected <" + expected + "> got <" + actual + ">");
		}
	}

	private static void True(bool value, string name)
	{
		Equal(true, value, name);
	}

	private static int Main()
	{
		Phones();
		Identity();
		Merge();
		Site();
		Emails();
		Grid();
		Filters();
		Console.WriteLine(checks + " checks, " + failures + " failed");
		return failures == 0 ? 0 : 1;
	}

	private static void Phones()
	{
		Equal("+966501234567", MapsPhone.ToE164("0501234567", "966"), "local mobile");
		Equal("+966501234567", MapsPhone.ToE164("050 123 4567", "966"), "spaced mobile");
		Equal("+966501234567", MapsPhone.ToE164("050-123-4567", "966"), "dashed mobile");
		Equal("+966501234567", MapsPhone.ToE164("501234567", "966"), "mobile without zero");
		Equal("+966501234567", MapsPhone.ToE164("966501234567", "966"), "966 prefix");
		Equal("+966501234567", MapsPhone.ToE164("+966 50 123 4567", "966"), "plus spaced");
		Equal("+966501234567", MapsPhone.ToE164("00966501234567", "966"), "00 prefix");
		Equal("+966501234567", MapsPhone.ToE164("+966 0501234567", "966"), "trunk zero after country code");
		Equal("+966501234567", MapsPhone.ToE164("٠٥٠١٢٣٤٥٦٧", "966"), "Arabic-Indic digits");
		Equal("+966501234567", MapsPhone.ToE164("۰۵۰۱۲۳۴۵۶۷", "966"), "Extended Arabic-Indic digits");
		Equal("+966126543210", MapsPhone.ToE164("012 654 3210", "966"), "Jeddah landline");
		Equal("+966920012345", MapsPhone.ToE164("920012345", "966"), "unified number");
		Equal("+966920012345", MapsPhone.ToE164("9200 12345", "966"), "unified number spaced");
		Equal("+9668001234567", MapsPhone.ToE164("800 123 4567", "966"), "toll free");
		Equal("+97142345678", MapsPhone.ToE164("+971 4 234 5678", "966"), "foreign international kept");
		Equal("+97142345678", MapsPhone.ToE164("04 234 5678", "971"), "other default country");
		Equal("+966501234567", MapsPhone.ToE164("0501234567 ext 12", "966"), "extension dropped");
		Equal("", MapsPhone.ToE164("", "966"), "empty");
		Equal("", MapsPhone.ToE164("12", "966"), "too short");
		Equal("", MapsPhone.ToE164("05012", "966"), "short Saudi");
		True(MapsPhone.IsSharedLine("+966920012345"), "unified is shared");
		True(!MapsPhone.IsSharedLine("+966501234567"), "mobile not shared");
	}

	private static void Identity()
	{
		string link = "https://www.google.com/maps/place/Cafe/data=!4m7!3m6!1s0x15c3d01fb1137e59:0xe059579737b118db!8m2!3d21.5!4d39.1?authuser=0&hl=en";
		List<string> keys = MapsPlaceIdentity.Keys("", "", link, "", true);
		True(keys.Contains("cid:" + Convert.ToUInt64("e059579737b118db", 16)), "cid from feature id");
		List<string> fromCid = MapsPlaceIdentity.Keys("", Convert.ToUInt64("e059579737b118db", 16).ToString(), "", "", true);
		True(keys.Intersect(fromCid).Any(), "link and cid agree");
		True(MapsPlaceIdentity.Keys("ChIJabc123456", "", "", "+966501234567", true).Contains("tel:+966501234567"), "phone key");
		True(!MapsPlaceIdentity.Keys("", "", "", "+966501234567", false).Any(), "phone key off");
		True(!MapsPlaceIdentity.Keys("", "", "", "+966920012345", true).Any(), "shared line ignored");
		True(MapsPlaceIdentity.Keys("", "", "https://maps.google.com/?cid=123456789", "", true).Contains("cid:123456789"), "cid param");
		Equal(MapsPlaceIdentity.Keys("", "", "https://www.google.com/maps/place/X/@1,2?hl=ar", "", true)[0],
			MapsPlaceIdentity.Keys("", "", "http://google.com/maps/place/X/@1,2/", "", true)[0], "url canonical");
	}

	private static void Merge()
	{
		List<MapsMergeRow> rows = new List<MapsMergeRow>
		{
			new MapsMergeRow { Key = "url:a", Link = "https://www.google.com/maps/place/A/data=!1s0x1:0xabc", Title = "Cafe A", Phone = "0501234567", Rating = "4.1", ReviewCount = "10", FirstSeen = "2026-01-01", LastSeen = "2026-01-01", SeenRuns = 1 },
			new MapsMergeRow { Key = "pid:P1", PlaceId = "P1", Cid = "2748", Title = "Cafe A", Phone = "+966 50 123 4567", Website = "https://a.sa", Rating = "4.3", ReviewCount = "25", FirstSeen = "2026-02-01", LastSeen = "2026-03-01", SeenRuns = 2, Emails = "info@a.sa" },
			new MapsMergeRow { Key = "pid:P2", PlaceId = "P2", Title = "Other", Phone = "0559999999", FirstSeen = "2026-01-01", LastSeen = "2026-01-01" },
			new MapsMergeRow { Key = "url:c", Link = "https://x/c", Title = "Cafe A branch", Phone = "0501234567", Emails = "Sales@A.sa, info@a.sa", Address = "Jeddah", FirstSeen = "2026-03-02", LastSeen = "2026-03-02", SeenRuns = 1 }
		};
		List<MapsMergeGroup> groups = MapsMerge.FindGroups(rows, "966", true);
		Equal(1, groups.Count, "one group");
		Equal("pid:P1", groups[0].Kept.Key, "keeps the Place ID row");
		Equal(2, groups[0].Removed.Count, "two removed");
		MapsMergeRow merged = MapsMerge.Merge(groups[0]);
		Equal("https://a.sa", merged.Website, "website kept");
		Equal("Jeddah", merged.Address, "address filled from duplicate");
		Equal("25", merged.ReviewCount, "highest reviews");
		Equal("4.3", merged.Rating, "rating of the most reviewed row");
		Equal("info@a.sa, sales@a.sa", merged.Emails, "emails combined");
		Equal("2026-01-01", merged.FirstSeen, "earliest first seen");
		Equal("2026-03-02", merged.LastSeen, "latest last seen");
		Equal(4, merged.SeenRuns, "runs summed");
		// Without phone matching only the CID shared through the link (0xabc = 2748) joins rows.
		List<MapsMergeGroup> noPhone = MapsMerge.FindGroups(rows, "966", false);
		Equal(1, noPhone.Count, "cid from link joins without phones");
		Equal(1, noPhone[0].Removed.Count, "branch with only the same phone stays separate");
	}

	private static void Site()
	{
		string html = "<html><body><a href=\"https://www.instagram.com/yajes.cafe/?hl=en\">IG</a>"
			+ "<a href='https://www.facebook.com/sharer/sharer.php?u=x'>share</a><a href=\"https://facebook.com/YajesCafe\">fb</a>"
			+ "<a href=\"https://twitter.com/intent/tweet?text=hi\">t</a><a href=\"https://x.com/yajes\">x</a>"
			+ "<a href=\"https://sa.linkedin.com/company/yajes/about\">li</a><a href=\"https://www.tiktok.com/@yajes\">tt</a>"
			+ "<a href=\"https://www.snapchat.com/add/yajes\">sc</a><a href=\"mailto:Info@Yajes.sa?subject=Hi\">mail</a>"
			+ "<p>sales [at] yajes.sa or contact@yajes.sa</p><img src=\"logo@2x.png\"><a href=\"/contact-us\">Contact</a>"
			+ "<script>var e='noreply@sentry.io';</script></body></html>";
		MapsSiteFindings found = MapsSiteParser.Parse(html, "https://yajes.sa/");
		Equal("https://www.instagram.com/yajes.cafe/", Get(found.Socials, "instagram"), "instagram");
		Equal("https://www.facebook.com/YajesCafe", Get(found.Socials, "facebook"), "facebook skips sharer");
		Equal("https://x.com/yajes", Get(found.Socials, "x"), "x skips intent");
		Equal("https://www.linkedin.com/company/yajes", Get(found.Socials, "linkedin"), "linkedin");
		Equal("https://www.tiktok.com/@yajes", Get(found.Socials, "tiktok"), "tiktok");
		Equal("https://www.snapchat.com/add/yajes", Get(found.Socials, "snapchat"), "snapchat");
		True(found.Emails.Contains("info@yajes.sa"), "mailto email");
		True(found.Emails.Contains("contact@yajes.sa"), "text email");
		True(!found.Emails.Any(email => email.Contains("2x.png")), "no image names");
		True(!found.Emails.Any(email => email.Contains("sentry")), "no script emails");
		Equal("https://yajes.sa/contact-us", found.ContactPage, "contact page");
	}

	private static string Get(Dictionary<string, string> map, string key)
	{
		return map.TryGetValue(key, out string value) ? value : "";
	}

	private static void Emails()
	{
		True(MapsEmailSyntax.IsValid("info@yajes.sa"), "simple");
		True(MapsEmailSyntax.IsValid("first.last+tag@sub.example.com"), "plus and dots");
		True(!MapsEmailSyntax.IsValid("info@yajes"), "no tld");
		True(!MapsEmailSyntax.IsValid("info@@yajes.sa"), "double at");
		True(!MapsEmailSyntax.IsValid(".info@yajes.sa"), "leading dot");
		True(!MapsEmailSyntax.IsValid("icon@2x.png"), "asset");
		Equal("yajes.sa", MapsEmailSyntax.Domain("Info@Yajes.SA"), "domain");
		Equal(MapsEmailStatus.Valid, MapsEmailStatus.Best(new[] { "invalid", "valid" }), "best valid");
		Equal(MapsEmailStatus.NoMx, MapsEmailStatus.Best(new[] { "invalid", "no_mx" }), "best no_mx");
		Equal("", MapsEmailStatus.Best(new string[0]), "best none");
	}

	private static void Grid()
	{
		List<MapsGridTile> single = MapsGrid.Plan(21.5433, 39.1728, 1, 3);
		True(single.Count >= 1 && single.Count <= 9, "small area has few tiles");
		List<MapsGridTile> jeddah = MapsGrid.Plan(21.5433, 39.1728, 20, 3);
		True(jeddah.Count > 100 && jeddah.Count < MapsGrid.MaxTiles, "Jeddah preset under the limit (" + jeddah.Count + ")");
		True(jeddah.Select(tile => tile.Index).SequenceEqual(Enumerable.Range(0, jeddah.Count)), "indexes in order");
		True(jeddah.Any(tile => Math.Abs(tile.Latitude - 21.5433) < 1e-6 && Math.Abs(tile.Longitude - 39.1728) < 1e-6), "centre tile");
		double maxLat = jeddah.Max(tile => tile.Latitude);
		True(Math.Abs((maxLat - 21.5433) * 110.574 - 21) < 0.01, "northmost tile within one tile of the radius");
		foreach (MapsCityPreset city in MapsGrid.Cities)
		{
			int count = MapsGrid.Plan(city.Latitude, city.Longitude, city.RadiusKm, city.TileKm).Count;
			True(count > 0 && count <= MapsGrid.MaxTiles, "preset " + city.Id + " tiles " + count);
		}
		Equal("21.5433,39.1728", single.First(tile => Math.Abs(tile.Latitude - 21.5433) < 1e-6 && Math.Abs(tile.Longitude - 39.1728) < 1e-6).Geo, "geo text invariant");
		Equal(15, MapsGrid.AutoZoom(2), "zoom 2 km");
		Equal(14, MapsGrid.AutoZoom(3), "zoom 3 km");
		Equal(12, MapsGrid.AutoZoom(10), "zoom 10 km");
	}

	private static void Filters()
	{
		MapsExportFilter filter = new MapsExportFilter { MinRating = 4, MinReviews = 20, HasPhone = true, Categories = new List<string> { "Cafe" } };
		True(filter.Matches("4.5", "120", "", "+966501234567", "", "", "cafe", false), "matches");
		True(!filter.Matches("3.9", "120", "", "+966501234567", "", "", "Cafe", false), "rating too low");
		True(!filter.Matches("4.5", "5", "", "+966501234567", "", "", "Cafe", false), "too few reviews");
		True(!filter.Matches("4.5", "120", "", "", "", "", "Cafe", false), "no phone");
		True(!filter.Matches("4.5", "120", "", "+966501234567", "", "", "Restaurant", false), "other category");
		True(filter.Matches("٤٫٥", "١٢٠", "", "+966501234567", "", "", "Cafe", false), "Arabic digits in rating/reviews");
		MapsExportFilter email = new MapsExportFilter { HasEmail = true, ValidEmailOnly = true, HasWebsite = true, HasSocial = true };
		True(email.Matches("", "", "https://a.sa", "", "a@a.sa", "valid", "", true), "valid email");
		True(!email.Matches("", "", "https://a.sa", "", "a@a.sa", "no_mx", "", true), "risky email filtered");
		True(!email.Matches("", "", "https://a.sa", "", "a@a.sa", "valid", "", false), "no social filtered");
	}
}
