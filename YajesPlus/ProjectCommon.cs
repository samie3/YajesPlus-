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
#if STORE_EDITION
			string pageScript = null;
#else
			string pageScript = Resources.wppconnect;
#endif
			string fmark = GetFmark();
			string script = pageScript + fmark;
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

	/// <summary>The text one recipient gets: MessageVariables.Fill (markers, {a|b} spintax, [variables]) plus the
	/// WhatsApp Web clean-up. Call once per recipient and keep the result for the report.</summary>
	public static string ReplaceKeyMarker(string text, List<ParameterModel> parameterModelList = null, string contactNameForNameVariable = null, string recipientNumber = null)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		// Every line is kept, blank lines included, so paragraph breaks reach the recipient as written.
		string result = MessageVariables.Fill(text, contactNameForNameVariable, recipientNumber, parameterModelList);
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
