using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using OpenQA.Selenium;
using HelloWhats.Models;
using WASender.Models;
using WASender.enums;

namespace HelloWhats;

public class AutomationCommon
{
	private static string successImage = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAA8AAAALCAYAAACgR9dcAAAAGXRFWHRTb2Z0d2FyZQBBZG9iZSBJbWFnZVJlYWR5ccllPAAAAyZpVFh0WE1MOmNvbS5hZG9iZS54bXAAAAAAADw/eHBhY2tldCBiZWdpbj0i77u/IiBpZD0iVzVNME1wQ2VoaUh6cmVTek5UY3prYzlkIj8+IDx4OnhtcG1ldGEgeG1sbnM6eD0iYWRvYmU6bnM6bWV0YS8iIHg6eG1wdGs9IkFkb2JlIFhNUCBDb3JlIDUuNi1jMTM4IDc5LjE1OTgyNCwgMjAxNi8wOS8xNC0wMTowOTowMSAgICAgICAgIj4gPHJkZjpSREYgeG1sbnM6cmRmPSJodHRwOi8vd3d3LnczLm9yZy8xOTk5LzAyLzIyLXJkZi1zeW50YXgtbnMjIj4gPHJkZjpEZXNjcmlwdGlvbiByZGY6YWJvdXQ9IiIgeG1sbnM6eG1wPSJodHRwOi8vbnMuYWRvYmUuY29tL3hhcC8xLjAvIiB4bWxuczp4bXBNTT0iaHR0cDovL25zLmFkb2JlLmNvbS94YXAvMS4wL21tLyIgeG1sbnM6c3RSZWY9Imh0dHA6Ly9ucy5hZG9iZS5jb20veGFwLzEuMC9zVHlwZS9SZXNvdXJjZVJlZiMiIHhtcDpDcmVhdG9yVG9vbD0iQWRvYmUgUGhvdG9zaG9wIENDIDIwMTcgKFdpbmRvd3MpIiB4bXBNTTpJbnN0YW5jZUlEPSJ4bXAuaWlkOkY1ODVFMzhBMEI3QjExRUZCOUJBRURFRjQ4QjUxQzY4IiB4bXBNTTpEb2N1bWVudElEPSJ4bXAuZGlkOkY1ODVFMzhCMEI3QjExRUZCOUJBRURFRjQ4QjUxQzY4Ij4gPHhtcE1NOkRlcml2ZWRGcm9tIHN0UmVmOmluc3RhbmNlSUQ9InhtcC5paWQ6RjU4NUUzODgwQjdCMTFFRkI5QkFFREVGNDhCNTFDNjgiIHN0UmVmOmRvY3VtZW50SUQ9InhtcC5kaWQ6RjU4NUUzODkwQjdCMTFFRkI5QkFFREVGNDhCNTFDNjgiLz4gPC9yZGY6RGVzY3JpcHRpb24+IDwvcmRmOlJERj4gPC94OnhtcG1ldGE+IDw/eHBhY2tldCBlbmQ9InIiPz6hVX3cAAACE0lEQVR42oRSzWsTQRT/zcx+JFmaJlubkEZREVtpU6qlEaQ3EU9SlAga7cGDf4Fnbx49eJRePVSpSEDTEFQoFIoUC4IUSrVCTciHNa6tSfOx2dlxtkFFEHzw4PEev495b8i97YewucDq900kzZOweA0RZoIKFSXXgss5fFSHwjCxUM4+tjo/QjPR87fCurmm4D+hMR0QYuxJ4elitVOLg6hYsd4+OqQP5hUKAo0qoIQd1plWYy5r92ACjDAQQRLZ8ovn1bYE+uOy7aDU2YmW2pURajAD7+vr9/O1bPFZJfdSp2pMoypUmZIsvljNZbZbxePwxwDXBlplJIOJ5WtDMwvMnjUf5Hde3xFE4Mv+56Ml27pwcWB6LkANMleYXy40tkbhi0hFAjh7MLSBrXPm2UtHfLFXysb+5jCnDGBBQAUK9U9yMbl5SMPF+seJA0V4QAsxPfohGjiWanO73OBN0NtD6buDzCjA/tp7qi+OJevN9aVvK+keUIachZlRGQ2OX+bCWff2IelA+5jv3ZnwVEquvomu1VNRPBf93lgCLUTUUCtpTl9pu/YGF/z3JWiTtzyetRPGcCrMAh10d2VXk6kfAEPM3xkJnr4qSVcdtyupyR+wV3pslND8ZDiZDhDShdOAl4asJ8NTaUJITtoFIX//AfqrcORQEJYZ60vckKfaZZTuneofvymIluFS8V/xU4ABAAREzr5Wl0pAAAAAAElFTkSuQmCC";

	private static string failImage = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAA8AAAAPCAYAAAA71pVKAAAAGXRFWHRTb2Z0d2FyZQBBZG9iZSBJbWFnZVJlYWR5ccllPAAAAyZpVFh0WE1MOmNvbS5hZG9iZS54bXAAAAAAADw/eHBhY2tldCBiZWdpbj0i77u/IiBpZD0iVzVNME1wQ2VoaUh6cmVTek5UY3prYzlkIj8+IDx4OnhtcG1ldGEgeG1sbnM6eD0iYWRvYmU6bnM6bWV0YS8iIHg6eG1wdGs9IkFkb2JlIFhNUCBDb3JlIDUuNi1jMTM4IDc5LjE1OTgyNCwgMjAxNi8wOS8xNC0wMTowOTowMSAgICAgICAgIj4gPHJkZjpSREYgeG1sbnM6cmRmPSJodHRwOi8vd3d3LnczLm9yZy8xOTk5LzAyLzIyLXJkZi1zeW50YXgtbnMjIj4gPHJkZjpEZXNjcmlwdGlvbiByZGY6YWJvdXQ9IiIgeG1sbnM6eG1wPSJodHRwOi8vbnMuYWRvYmUuY29tL3hhcC8xLjAvIiB4bWxuczp4bXBNTT0iaHR0cDovL25zLmFkb2JlLmNvbS94YXAvMS4wL21tLyIgeG1sbnM6c3RSZWY9Imh0dHA6Ly9ucy5hZG9iZS5jb20veGFwLzEuMC9zVHlwZS9SZXNvdXJjZVJlZiMiIHhtcDpDcmVhdG9yVG9vbD0iQWRvYmUgUGhvdG9zaG9wIENDIDIwMTcgKFdpbmRvd3MpIiB4bXBNTTpJbnN0YW5jZUlEPSJ4bXAuaWlkOjE1MjdEMUFGMEI3QzExRUZCMEUwRUY0OTlBN0U4MDZEIiB4bXBNTTpEb2N1bWVudElEPSJ4bXAuZGlkOjE1MjdEMUIwMEI3QzExRUZCMEUwRUY0OTlBN0U4MDZEIj4gPHhtcE1NOkRlcml2ZWRGcm9tIHN0UmVmOmluc3RhbmNlSUQ9InhtcC5paWQ6MTUyN0QxQUQwQjdDMTFFRkIwRTBFRjQ5OUE3RTgwNkQiIHN0UmVmOmRvY3VtZW50SUQ9InhtcC5kaWQ6MTUyN0QxQUUwQjdDMTFFRkIwRTBFRjQ5OUE3RTgwNkQiLz4gPC9yZGY6RGVzY3JpcHRpb24+IDwvcmRmOlJERj4gPC94OnhtcG1ldGE+IDw/eHBhY2tldCBlbmQ9InIiPz4UlVbkAAACpElEQVR42nRSW0tUURRea+9zRmccR7sg6UN0e8i30JBIoocyER284C0jZTTRyuhFKCoi8EIS3aCILGXywpQElUh2fYi0MOoPVJTKdFEsFZ3OzOx99m6fkSbL+h72y17fWt/6voUTY2/B1eWr1F+9KWUamcXsHZf0nKyXxDAAkILhsgPadaC37qfis+FGMTmVRNI3PdYqSy9rrjsD1bE9vg7QKFAhwRz350tnfAVs39oPRgjAGQc4PLKZerv7ycxMslUn747lMc6WI891v6ajH9LBZoMIOAdBKMNaTz2UFHSyoRc7tTMXe8ncfBLY9IUaKYEDTmtgj50DNTEKTQNimrrovHGNfxxL1Z4P7SPGj8Qo0YIQIB2OIMHsrLOCogRh/v6kFIgQxDb4oJGEQomgLyJKASIcBlJW2kQwJ2fAbKirlYyrhRc1QASIiQEgRBEgKlcGlQ8VZSdpvvuKhspVvruwQ1LK9HbvBWRsWYS4BEqckEFetbdFVFU0Y1iAFnDEArUaVJd3kc9Tq6jP14Z2+1Iu42Cu3eCdaDjYHHQmAIIAMu90KHmqQf/DXeTJ0/1oSf0XlJHUP16y0nfTk/ztC6T4/YBfmQErbvfl0tPn+tAUDtA1+C8sl7nypa6mFt3u65pj8FEmbTvfh+IvojIHlKuR/H95oMxDqna/2tEu4l3TJM7nOwrBkMOStXiCUGSWnnZPImF/pKBiVL1Q9vS2EDEztxrVyUWhCkVY3U9x4Qmt9VQBr6/xSEIN6/KiKSqFODmVQiAjrRus7NQ0YCwyUR6orcfK8hYMhYDvKeplRw4XS10PQCi8kHXAAHNLRhc91to0wnUaxtFPa1hiwntRVnSIFub1YDAYOQ5O1LNx/TuQdEh+n11nBgwTtmV6tTrP8Z8CDACIVCz0o1LergAAAABJRU5ErkJggg==";

	public static IWebElement WaitUntilElementVisible(IWebDriver driver, By by, int attempts = 10)
	{
		IWebElement webElement = null;
		int num = 0;
		while (webElement == null && num < attempts)
		{
			webElement = check(driver, by);
			num++;
		}
		return webElement;
	}

	public static IWebElement WaitUntilElementDispose(IWebDriver driver, By by, int attempts = 10, bool doClick = false, string matchText = "")
	{
		IWebElement webElement = check(driver, by);
		int num = 0;
		while (webElement != null && num < attempts)
		{
			webElement = check(driver, by, doClick, matchText);
			num++;
		}
		return webElement;
	}

	private static IWebElement check(IWebDriver driver, By by, bool doClick = false, string matchText = "")
	{
		Thread.Sleep(1000);
		if (IsElementPresent(by, driver))
		{
			IWebElement webElement = driver.FindElement(by);
			if (doClick)
			{
				if (matchText != "")
				{
					if (matchText == webElement.Text)
					{
						webElement.Click();
					}
				}
				else
				{
					webElement.Click();
				}
			}
			return webElement;
		}
		return null;
	}

	public static string GenerateReport(WASenderGroupTransModel wASenderSingleTransModel)
	{
		try
		{
			return GenerateGroupReport(wASenderSingleTransModel);
		}
		catch (Exception ex)
		{
			Utils.LogError("AutomationCommon.GenerateReport", ex);
			return "";
		}
	}

	private static string GenerateGroupReport(WASenderGroupTransModel wASenderSingleTransModel)
	{
		string text = "";
		try
		{
			text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "bootstrap.min.css"));
		}
		catch (Exception ex)
		{
			Utils.LogError("AutomationCommon.GenerateReport", ex);
		}
		string text2 = "<head> <meta charset=\"UTF-8\"></head> <style>";
		text2 += text;
		text2 += "</style>";
		text2 += "<body><div class=\"container\"><center><h1>";
		text2 += WebUtility.HtmlEncode(wASenderSingleTransModel.CampaignName ?? "");
		text2 += " </h1></center>";
		int num = 0;
		if (wASenderSingleTransModel.messages != null)
		{
			foreach (MesageModel message in wASenderSingleTransModel.messages)
			{
				if (message != null)
				{
					num++;
					string text3 = message.longMessage ?? "";
					if (text3.Contains("[NAME]") && wASenderSingleTransModel.groupList != null && wASenderSingleTransModel.groupList.Count > 0)
					{
						string newValue = wASenderSingleTransModel.groupList[0].Name ?? "(Nome)";
						text3 = text3.Replace("[NAME]", newValue);
					}
					else if (text3.Contains("[NAME]"))
					{
						text3 = text3.Replace("[NAME]", "(Nome)");
					}
					text2 += " <div class='panel panel-default'>";
					text2 += "  <div class='panel-heading'>";
					text2 = text2 + "      " + Strings.Message + " " + num;
					text2 += "  </div>";
					text2 += "  <div class='panel-body'>";
					text2 += WebUtility.HtmlEncode(text3);
					text2 += "  </div>";
					text2 = text2 ?? "";
					text2 = text2 ?? "";
					text2 += "</div>";
					text2 += "<br/>";
				}
			}
		}
		int num2 = wASenderSingleTransModel.groupList.Where((GroupModel x) => x.sendStatusModel.sendStatusEnum == SendStatusEnum.Success).Count();
		int num3 = wASenderSingleTransModel.groupList.Where((GroupModel x) => x.sendStatusModel.sendStatusEnum != SendStatusEnum.Success).Count();
		text2 += " <div class='panel panel-default'>";
		text2 += "  <div class='panel-heading'>";
		text2 = text2 + "       " + Strings.Summery;
		text2 += "  </div>";
		text2 += "  <div class='panel-body'>";
		text2 = text2 + Strings.TotalSuccess + "  = " + num2 + " / ";
		text2 = text2 + Strings.TotalFail + "  = " + num3;
		text2 += "  </div>";
		text2 = text2 ?? "";
		text2 = text2 ?? "";
		text2 += "</div>";
		text2 += "<br/>";
		text2 = text2 + "<table class=\"table table-bordered\"><thead><tr><th>" + Strings.ChatName + "</th><th>" + Strings.Result + "</th></tr></thead><tbody>";
		foreach (GroupModel group in wASenderSingleTransModel.groupList)
		{
			text2 += "<tr>";
			text2 += "<td>";
			text2 += WebUtility.HtmlEncode(group.Name ?? "");
			text2 += "</td>";
			text2 += "<td>";
			text2 = ((group.sendStatusModel.sendStatusEnum != SendStatusEnum.Success) ? (text2 + "<img src=\"" + failImage + "\"> " + Strings.Failed + " - " + group.sendStatusModel.sendStatusEnum) : (text2 + "<img src=\"" + successImage + "\"> " + Strings.Success));
			text2 += "</td>";
			text2 += "</tr>";
		}
		string text4 = "";
		text4 += "<script>";
		text4 += "function downloadDiv(filename, elementId, mimeType) {";
		text4 += "     var elementHtml = elementId;";
		text4 += "     var link = document.createElement('a');";
		text4 += "     mimeType = mimeType || 'text/plain';";
		text4 += "     link.setAttribute('download', filename);";
		text4 += "     link.setAttribute('href', 'data:' + mimeType  +  ';charset=utf-8,' + encodeURIComponent(elementHtml));";
		text4 += "     link.click(); ";
		text4 += "}";
		text4 += "</script>";
		return text2 + "</tbody></table><button type=\"button\" onClick='downloadDiv( document.getElementsByTagName(\"h1\")[0].innerText+\".html\",document.body.innerHTML,\"text/html\");'> " + Strings.DownloadReport + "</a></div></div></body>" + text4;
	}

	public static string GenerateReport(WASenderSingleTransModel wASenderSingleTransModel)
	{
		try
		{
			return GenerateSingleReport(wASenderSingleTransModel);
		}
		catch (Exception ex)
		{
			Utils.LogError("AutomationCommon.GenerateReport", ex);
			return "";
		}
	}

	private static string GenerateSingleReport(WASenderSingleTransModel wASenderSingleTransModel)
	{
		string text = "";
		try
		{
			text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "bootstrap.min.css"));
		}
		catch (Exception ex)
		{
			Utils.LogError("AutomationCommon.GenerateReport", ex);
		}
		string text2 = "<style>";
		text2 += text;
		text2 += "</style>";
		text2 += "<body><div class=\"container\"><center><h1>";
		text2 += WebUtility.HtmlEncode(wASenderSingleTransModel.CampaignName ?? "");
		text2 += " </h1></center>";
		int num = 0;
		foreach (MesageModel message in wASenderSingleTransModel.messages)
		{
			if (message != null)
			{
				num++;
				string text3 = message.longMessage ?? "";
				if (text3.Contains("[NAME]") && wASenderSingleTransModel.contactList != null && wASenderSingleTransModel.contactList.Count > 0)
				{
					string newValue = wASenderSingleTransModel.contactList[0].name ?? "(Nome)";
					text3 = text3.Replace("[NAME]", newValue);
				}
				else if (text3.Contains("[NAME]"))
				{
					text3 = text3.Replace("[NAME]", "(Nome)");
				}
				text2 += " <div class='panel panel-default'>";
				text2 += "  <div class='panel-heading'>";
				text2 = text2 + Strings.Message + "       " + num;
				text2 += "  </div>";
				text2 += "  <div class='panel-body'>";
				text2 += WebUtility.HtmlEncode(text3);
				text2 += "  </div>";
				text2 = text2 ?? "";
				text2 = text2 ?? "";
				text2 += "</div>";
				text2 += "<br/>";
			}
		}
		int num2 = wASenderSingleTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.sendStatusEnum == SendStatusEnum.Success).Count();
		int num3 = wASenderSingleTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.sendStatusEnum != SendStatusEnum.Success).Count();
		text2 += " <div class='panel panel-default'>";
		text2 += "  <div class='panel-heading'>";
		text2 = text2 + "       " + Strings.Summery;
		text2 += "  </div>";
		text2 += "  <div class='panel-body'>";
		text2 = text2 + Strings.TotalSuccess + "  = " + num2 + " / ";
		text2 = text2 + Strings.TotalFail + "  = " + num3;
		text2 += "  </div>";
		text2 = text2 ?? "";
		text2 = text2 ?? "";
		text2 += "</div>";
		text2 += "<br/>";
		text2 = text2 + "<table class=\"table table-bordered\"><thead><tr><th>" + Strings.ChatName + "</th><th>" + Strings.Result + "</th></tr></thead><tbody>";
		foreach (ContactModel contact in wASenderSingleTransModel.contactList)
		{
			text2 += "<tr>";
			text2 += "<td>";
			text2 += WebUtility.HtmlEncode(contact.number ?? "");
			text2 += "</td>";
			text2 += "<td>";
			text2 = ((contact.sendStatusModel.sendStatusEnum != SendStatusEnum.Success) ? (text2 + "<img src=\"" + failImage + "\"> " + Strings.Failed + " - " + contact.sendStatusModel.sendStatusEnum) : (text2 + "<img src=\"" + successImage + "\"> " + Strings.Success + (contact.isFriendly ? (" - " + Strings.FriendlyNumber) : "")));
			text2 += "</td>";
			text2 += "</tr>";
		}
		string text4 = "";
		text4 += "<script>";
		text4 += "function downloadDiv(filename, elementId, mimeType){";
		text4 += "var elementHtml = elementId;";
		text4 += "var link = document.createElement('a');";
		text4 += "mimeType = mimeType || 'text/plain';";
		text4 += "link.setAttribute('download', filename);";
		text4 += "link.setAttribute('href', 'data:' + mimeType  +  ';charset=utf-8,' + encodeURIComponent(elementHtml));link.click();}";
		text4 += "</script>";
		return text2 + "</tbody></table><button type=\"button\" onClick='downloadDiv( document.getElementsByTagName(\"h1\")[0].innerText+\".html\",document.body.innerHTML,\"text/html\");'> " + Strings.DownloadReport + "</a></div></div></body>" + text4;
	}

	public static void isLoadingWeb(IWebDriver driver)
	{
		By obj = By.XPath("//div[contains(@class, '_1INL_') and contains(@class, '_1iyey') and contains(@class, '_1UG2S') ]");
		if (IsElementPresent(obj, driver))
		{
			WaitUntilElementDispose(driver, obj, 500);
		}
	}

	public static string RemoveSpecialCharacters(string str)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in str)
		{
			if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_')
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	public static void checkConnection(IWebDriver driver)
	{
		By obj = By.CssSelector("[data-testid='alert-phone']");
		if (IsElementPresent(obj, driver))
		{
			WaitUntilElementDispose(driver, obj, 5000, doClick: true);
		}
		By obj2 = By.CssSelector("[data-testid='alert-computer']");
		if (IsElementPresent(obj2, driver))
		{
			WaitUntilElementDispose(driver, obj2, 5000, doClick: true);
		}
		string text = "";
		By obj3 = By.XPath("//div[contains(@class, 'tvf2evcx') and contains(@class, 'm0h2a7mj') and contains(@class, 'lb5m6g5c') and contains(@class, 'j7l1k36l') and contains(@class, 'ktfrpxia') and contains(@class, 'nu7pwgvd') and contains(@class, 'gjuq5ydh') ]");
		if (!IsElementPresent(obj3, driver))
		{
			return;
		}
		ReadOnlyCollection<IWebElement> readOnlyCollection = driver.FindElements(obj3);
		foreach (IWebElement item in readOnlyCollection)
		{
			if (item.Text == "RETRY NOW")
			{
				WaitUntilElementDispose(driver, obj3, 500, doClick: true, "Retry Now");
			}
		}
	}

	public static bool IsElementPresent(By by, IWebElement element)
	{
		try
		{
			element.FindElement(by);
			return true;
		}
		catch (NoSuchElementException)
		{
			return false;
		}
	}

	public static bool IsElementPresent(By by, IWebDriver driver)
	{
		try
		{
			driver.FindElement(by);
			return true;
		}
		catch (NoSuchElementException)
		{
			return false;
		}
	}

	public static void ChangeCampStatus(CampaignStatusEnum _campaignStatus, Label lblRunStatus)
	{
		switch (_campaignStatus)
		{
		case CampaignStatusEnum.NotStarted:
			lblRunStatus.ForeColor = Color.Orange;
			lblRunStatus.Text = Strings.NotStarted;
			break;
		case CampaignStatusEnum.Starting:
			lblRunStatus.ForeColor = Color.Gray;
			lblRunStatus.Text = Strings.Starting;
			break;
		case CampaignStatusEnum.Running:
			lblRunStatus.ForeColor = Color.Green;
			lblRunStatus.Text = Strings.Running;
			break;
		case CampaignStatusEnum.Paused:
			lblRunStatus.ForeColor = Color.Blue;
			lblRunStatus.Text = Strings.Paused;
			break;
		case CampaignStatusEnum.Stopped:
			lblRunStatus.ForeColor = Color.Red;
			lblRunStatus.Text = Strings.Stopped;
			break;
		case CampaignStatusEnum.Error:
			lblRunStatus.ForeColor = Color.DarkRed;
			lblRunStatus.Text = Strings.Error;
			break;
		case CampaignStatusEnum.Finish:
			lblRunStatus.ForeColor = Color.DarkGray;
			lblRunStatus.Text = Strings.Completed;
			break;
		case CampaignStatusEnum.GettingEmailIds:
			lblRunStatus.ForeColor = Color.Green;
			lblRunStatus.Text = Strings.GettignEmailIds;
			break;
		case CampaignStatusEnum.NoPollFound:
			lblRunStatus.ForeColor = Color.Red;
			lblRunStatus.Text = Strings.NoPollsfound;
			break;
		}
	}

	public static void ChangeInitStatus(InitStatusEnum _initStatus, Label lblInitStatus)
	{
		switch (_initStatus)
		{
		case InitStatusEnum.NotInitialised:
			lblInitStatus.ForeColor = Color.Orange;
			lblInitStatus.Text = Strings.NotInitialised;
			break;
		case InitStatusEnum.Initialising:
			lblInitStatus.ForeColor = Color.Gray;
			lblInitStatus.Text = Strings.Initialising;
			break;
		case InitStatusEnum.Initialised:
			lblInitStatus.ForeColor = Color.Green;
			lblInitStatus.Text = Strings.initialised;
			break;
		case InitStatusEnum.Unable:
			lblInitStatus.ForeColor = Color.DarkRed;
			lblInitStatus.Text = Strings.Error;
			break;
		case InitStatusEnum.Stopped:
			lblInitStatus.ForeColor = Color.Red;
			lblInitStatus.Text = Strings.Stopped;
			break;
		case InitStatusEnum.Error_Click_on_Start:
			lblInitStatus.ForeColor = Color.Red;
			lblInitStatus.Text = Strings.ErrorClickonStartButtonagain;
			break;
		}
	}

	public static List<string> GetNumbers(string List)
	{
		List = List.Replace(" ", "");
		List = List.Replace("+", "");
		List = List.Replace("-", "");
		List = List.Replace("/", "");
		List = List.Replace("\\", "");
		List = List.Replace("(", "");
		List = List.Replace(")", "");
		List = List.Replace("，", ",");
		List<string> list = new List<string>();
		string[] array = List.Split(',');
		string[] array2 = array;
		foreach (string item in array2)
		{
			list.Add(item);
		}
		return list;
	}
}
