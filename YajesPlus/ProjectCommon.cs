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
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using WASender.enums;
using WASender;

namespace YajesPlus;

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
			Utils.LogError("ProjectCommon.Fmark", ex);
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
			Utils.LogError("ProjectCommon.InjectWapiSelenium", ex);
		}
	}

	private static async Task InjectWapiWebView2(WebView2 wv, string sysFolder)
	{
		try
		{
			string fmark = GetFmark();
			await WPPHelper.InjectWapi(wv, fmark);
			await Task.Delay(3000);
		}
		catch (Exception ex)
		{
			Utils.LogError("ProjectCommon.InjectWapiWebView2", ex);
		}
	}

	public static string sanitiseNumber(string number)
	{
		number = number.Replace(" ", "").Replace("+", "").Replace("\\", "")
			.Replace("/", "")
			.Replace("-", "");
		return number;
	}

	public static string ReplaceKeyMarker(string text, List<ParameterModel> parameterModelList = null, string contactNameForNameVariable = null, string recipientNumber = null)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		// Every line is kept, blank lines included, so paragraph breaks reach the recipient as written.
		string[] lines = text.Replace("\r\n", "\n").Split('\n');
		for (int index = 0; index < lines.Length; index++)
		{
			string line = lines[index];
			if (line.Length == 0)
			{
				continue;
			}
			if (line.Contains("{{ KEY :"))
			{
				string inner = Utils.ExtractBetweenTwoStrings(line, "{{ KEY :", "}}", IncludeStartString: false, IncludeEndString: false);
				string[] options = inner.Split('|');
				line = line.Replace("{{ KEY :" + inner + "}}", options[Utils.getRandom(0, options.Length - 1)]);
			}
			if (line.Contains("{{ RANDOM }}"))
			{
				line = line.Replace("{{ RANDOM }}", Utils.getRandom(10000, 50000).ToString());
			}
			if (line.Contains("{{sys.date}}"))
			{
				line = line.Replace("{{sys.date}}", Utils.exactDatetime());
			}
			if (parameterModelList != null)
			{
				foreach (ParameterModel parameterModel in parameterModelList)
				{
					if (parameterModel == null || string.IsNullOrEmpty(parameterModel.ParameterName))
					{
						continue;
					}
					string marker = "{{" + parameterModel.ParameterName + "}}";
					int found = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
					while (found >= 0)
					{
						line = line.Substring(0, found) + (parameterModel.ParameterValue ?? "") + line.Substring(found + marker.Length);
						found = line.IndexOf(marker, found + (parameterModel.ParameterValue ?? "").Length, StringComparison.OrdinalIgnoreCase);
					}
				}
			}
			lines[index] = MessageVariables.Expand(line, contactNameForNameVariable, recipientNumber, parameterModelList);
		}
		string result = string.Join("\n", lines);
		// Single backticks break the WhatsApp Web script; ```monospace``` blocks are WhatsApp formatting and stay.
		result = result.Replace("```", "\u0001").Replace("`", "").Replace("\u0001", "```");
		return result;
	}

	public static void initWABrowser(YajesBrowser browser, InitStatusEnum _initStatus, InitStatusEnum initStatusEnum, Label lblInitStatus)
	{
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			return;
		}
		browser = new YajesBrowser();
		Utils.waSenderBrowser = browser;
		browser.Show();
	}
}
