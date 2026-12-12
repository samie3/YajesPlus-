#define DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;

namespace HelloWhats;

public class EmailExtractor
{
	public static HashSet<string> visitedUrls;

	private static string FindCorrectEmail(List<string[]> Items)
	{
		foreach (string[] Item in Items)
		{
			if (Item[0].IndexOf("@mail.com", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf("@email.com", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf("example", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf(".jpg", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf(".gif", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf("esempio", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf("javascript", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf(".png", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf(".io", StringComparison.InvariantCultureIgnoreCase) == -1 && Item[0].IndexOf(".tri", StringComparison.InvariantCultureIgnoreCase) == -1)
			{
				return Item[0].Replace("mailto:", "");
			}
		}
		return "";
	}

	public static async Task<string> GetEmailAsync(string Url)
	{
		string[] ContactPageUrls = new string[8] { "contact", "contactus", "contacty", "kontakt", "conta", "contacts", "cont", "contact_us" };
		if (visitedUrls == null)
		{
			visitedUrls = new HashSet<string>();
		}
		visitedUrls.Clear();
		string str = "";
		int num = 5000;
		bool flag = false;
		Timer timer = new Timer
		{
			Interval = num
		};
		timer.Elapsed += delegate
		{
			flag = true;
		};
		timer.Start();
		if (Url == null || Url == "")
		{
			return str;
		}
		Url = Url.Replace("https:", "http:");
		string hTML = HTTPScraper.ClearString(await HTTPScraper.GetPageAsync(Url));
		List<string[]> list = HTTPScraper.ParseHTML(hTML, "((?<withsubject>(?<=mailto\\:)([a-zA-Z0-9_\\-\\.]+)@((\\[[0-9]{1,3}\\.[0-9]{1,3}\\.[0-9]{1,3}\\.)|(([a-zA-Z0-9\\-]+\\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(?=\\?))|(?<withoutsubject>(?<=mailto\\:)([a-zA-Z0-9_\\-\\.]+)@((\\[[0-9]{1,3}\\.[0-9]{1,3}\\.[0-9]{1,3}\\.)|(([a-zA-Z0-9\\-]+\\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(?=\")))");
		if (list.Count <= 0)
		{
			string str3 = "";
			list = HTTPScraper.ParseHTML(hTML, "href=(\"|'|)(.*?)(\"|'|)[>|\\s]");
			foreach (string[] strArrays2 in list)
			{
				string[] array = ContactPageUrls;
				foreach (string value in array)
				{
					if (strArrays2[2].IndexOf(value, StringComparison.InvariantCultureIgnoreCase) < 0)
					{
						continue;
					}
					str3 = strArrays2[2];
					if (str3.IndexOf("http") != -1)
					{
						string text = Url.Replace("http://", "").Replace("https://", "").Replace("www.", "");
						if (str3.IndexOf(text.Split('/')[0]) == -1)
						{
							str3 = "";
						}
					}
					else
					{
						str3 = ((str3[0] != '/') ? ("http://" + Url.TrimEnd('/').Replace("http://", "") + "/" + str3) : ("http://" + Url.TrimEnd('/') + str3));
					}
					if (str3 != "" && !str3.Contains(".css") && !str3.Contains(".ico") && !str3.Contains(".woff") && !str3.Contains(".svg") && !str3.Contains(".pdf") && !str3.Contains(".png") && !str3.Contains(".jpg") && !str3.Contains(".js") && !visitedUrls.Contains(str3))
					{
						hTML = HTTPScraper.ClearString(await HTTPScraper.GetPageAsync(str3));
						Debug.WriteLine(str3);
						visitedUrls.Add(str3);
						list = HTTPScraper.ParseHTML(hTML, "(mailto\\:|)([\\w\\.\\-]+)@((([\\-\\w]+\\.)+[a-zA-Z]{2,4})|(([0-9]{1,3}\\.){3}[0-9]{1,3}))");
						if (list.Count > 0)
						{
							str = FindCorrectEmail(list).Replace("mailto:", "");
							goto end_IL_0566;
						}
					}
				}
				continue;
				end_IL_0566:
				break;
			}
		}
		else
		{
			str = FindCorrectEmail(list).Replace("mailto:", "");
		}
		return str;
	}

	public static string GetEmail(string Url, string[] ContactPageUrls)
	{
		if (visitedUrls == null)
		{
			visitedUrls = new HashSet<string>();
		}
		visitedUrls.Clear();
		string result = "";
		int num = 5000;
		bool flag = false;
		Timer timer = new Timer
		{
			Interval = num
		};
		timer.Elapsed += delegate
		{
			flag = true;
		};
		timer.Start();
		if (Url == null || Url == "")
		{
			return result;
		}
		Url = Url.Replace("https:", "http:");
		string hTML = HTTPScraper.ClearString(HTTPScraper.GetPage(Url));
		List<string[]> list = HTTPScraper.ParseHTML(hTML, "((?<withsubject>(?<=mailto\\:)([a-zA-Z0-9_\\-\\.]+)@((\\[[0-9]{1,3}\\.[0-9]{1,3}\\.[0-9]{1,3}\\.)|(([a-zA-Z0-9\\-]+\\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(?=\\?))|(?<withoutsubject>(?<=mailto\\:)([a-zA-Z0-9_\\-\\.]+)@((\\[[0-9]{1,3}\\.[0-9]{1,3}\\.[0-9]{1,3}\\.)|(([a-zA-Z0-9\\-]+\\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(?=\")))");
		if (list.Count <= 0)
		{
			string str3 = "";
			list = HTTPScraper.ParseHTML(hTML, "href=(\"|'|)(.*?)(\"|'|)[>|\\s]");
			foreach (string[] item in list)
			{
				foreach (string value in ContactPageUrls)
				{
					if (item[2].IndexOf(value, StringComparison.InvariantCultureIgnoreCase) < 0)
					{
						continue;
					}
					str3 = item[2];
					if (str3.IndexOf("http") != -1)
					{
						string text = Url.Replace("http://", "").Replace("https://", "").Replace("www.", "");
						if (str3.IndexOf(text.Split('/')[0]) == -1)
						{
							str3 = "";
						}
					}
					else
					{
						str3 = ((str3[0] != '/') ? ("http://" + Url.TrimEnd('/').Replace("http://", "") + "/" + str3) : ("http://" + Url.TrimEnd('/') + str3));
					}
					if (str3 != "" && !str3.Contains(".css") && !str3.Contains(".ico") && !str3.Contains(".woff") && !str3.Contains(".svg") && !str3.Contains(".pdf") && !str3.Contains(".png") && !str3.Contains(".jpg") && !str3.Contains(".js") && !visitedUrls.Contains(str3))
					{
						hTML = HTTPScraper.ClearString(HTTPScraper.GetPage(str3));
						Debug.WriteLine(str3);
						visitedUrls.Add(str3);
						list = HTTPScraper.ParseHTML(hTML, "(mailto\\:|)([\\w\\.\\-]+)@((([\\-\\w]+\\.)+[a-zA-Z]{2,4})|(([0-9]{1,3}\\.){3}[0-9]{1,3}))");
						if (list.Count > 0)
						{
							result = FindCorrectEmail(list).Replace("mailto:", "");
							goto end_IL_035a;
						}
					}
				}
				continue;
				end_IL_035a:
				break;
			}
		}
		else
		{
			result = FindCorrectEmail(list).Replace("mailto:", "");
		}
		return result;
	}
}
