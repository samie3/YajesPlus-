using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Async.Reviser;
using Microsoft.Web.WebView2.WinForms;
using OpenQA.Selenium;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public static class ProjectCommon
{
	public static Dictionary<object, object> Reply { get; set; }

	private static string GetFmark()
	{
		string input = (string)MethodoInfo.WapiReturn();
		input = Regex.Replace(input, "<\\?php.*?\\?>", "", RegexOptions.Singleline);
		try
		{
			string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
			string path = Path.Combine(baseDirectory, "chatTemplate.csv");
			if (File.Exists(path))
			{
				string text = File.ReadAllText(path);
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error reading chatTemplate.csv: " + ex.Message);
		}
		return input;
	}

	public static async Task injectWapi(object browser, string sysFolder = null)
	{
		if (browser is IWebDriver driver)
		{
			await InjectWapiSelenium(driver);
		}
		else if (browser is WebView2 wv)
		{
			await InjectWapiWebView2(wv, sysFolder);
		}
	}

	private static async Task InjectWapiSelenium(IWebDriver driver)
	{
		try
		{
			IJavaScriptExecutor javaScriptExecutor = (IJavaScriptExecutor)driver;
			string wppconnect = Resources.wppconnect;
			string fmark = GetFmark();
			string script = wppconnect + fmark;
			javaScriptExecutor.ExecuteAsyncScript(script);
			await Task.Delay(2000);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Selenium inject error: " + ex.Message);
		}
	}

	private static async Task InjectWapiWebView2(WebView2 wv, string sysFolder)
	{
		try
		{
			string fmark = GetFmark();
			await WPPHelper.InjectWapi(wv, fmark);
			Thread.Sleep(3000);
		}
		catch (Exception ex)
		{
			Console.WriteLine("WebView2 inject error: " + ex.Message);
		}
	}

	public static string sanitiseNumber(string number)
	{
		number = number.Replace(" ", "").Replace("+", "").Replace("\\", "")
			.Replace("/", "")
			.Replace("-", "");
		return number;
	}

	public static string ReplaceKeyMarker(string text, List<ParameterModel> parameterModelList = null, string contactNameForNameVariable = null)
	{
		if (text == null)
		{
			text = "";
		}
		string[] array = text.Split('\n');
		string text2 = "";
		int num = 1;
		string[] array2 = array;
		foreach (string text3 in array2)
		{
			if (!(text3 != ""))
			{
				continue;
			}
			string text4 = text3;
			if (text3.Contains("{{ KEY :"))
			{
				string text5 = Utils.ExtractBetweenTwoStrings(text3, "{{ KEY :", "}}", IncludeStartString: false, IncludeEndString: false);
				string[] array3 = text5.Split('|');
				string newValue = array3[Utils.getRandom(0, array3.Length - 1)];
				text4 = text3.Replace("{{ KEY :" + text5 + "}}", newValue);
			}
			if (text4.Contains("{{ RANDOM }}"))
			{
				string newValue2 = Utils.getRandom(10000, 50000).ToString();
				text4 = text4.Replace("{{ RANDOM }}", newValue2);
			}
			if (text4.Contains("{{sys.date}}"))
			{
				string text6 = Utils.getRandom(10000, 50000).ToString();
				text4 = text4.Replace("{{sys.date}}", Utils.exactDatetime());
			}
			if (parameterModelList != null)
			{
				foreach (ParameterModel parameterModel in parameterModelList)
				{
					if (text4.ToLower().Contains("{{" + parameterModel.ParameterName.ToLower() + "}}"))
					{
						text4 = text4.Replace("{{" + parameterModel.ParameterName + "}}", parameterModel.ParameterValue);
					}
				}
			}
			if (text4.Contains("[NAME]"))
			{
				text4 = text4.Replace("[NAME]", contactNameForNameVariable ?? "");
			}
			if (num < array.Count())
			{
				text4 += "\n";
				text2 += text4;
			}
			else
			{
				text2 += text4;
			}
			num++;
		}
		return text2.Replace("`", "");
	}

	public static void initWABrowser(WaSenderBrowser browser, InitStatusEnum _initStatus, InitStatusEnum initStatusEnum, Label lblInitStatus)
	{
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			return;
		}
		browser = new WaSenderBrowser();
		Utils.waSenderBrowser = browser;
		browser.Show();
	}
}
