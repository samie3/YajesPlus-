using System;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace YajesPlus.UI;

/// <summary>
/// 1.0.19: the off-screen browsers of Group Finder and Social Finder are parked between searches: hidden, low memory
/// target and suspended (no script, timers or network), and woken before the next search. They keep their own profile
/// folders (WebView2-GroupFinder, WebView2-SocialFinder): both tools wipe cookies and site storage of their profile
/// when a search engine blocks them, which must never reach the main window's profile.
/// </summary>
internal static class ToolBrowserIdle
{
	public static async Task ParkAsync(WebView2 view)
	{
		try
		{
			CoreWebView2 core = view == null || view.IsDisposed ? null : view.CoreWebView2;
			if (core == null || core.IsSuspended)
			{
				return;
			}
			core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
			view.Visible = false;
			await core.TrySuspendAsync();
		}
		catch (Exception ex)
		{
			Utils.LogError("ToolBrowserIdle.Park", ex);
		}
	}

	public static void Wake(WebView2 view)
	{
		try
		{
			CoreWebView2 core = view == null || view.IsDisposed ? null : view.CoreWebView2;
			if (core == null)
			{
				return;
			}
			if (!view.Visible)
			{
				view.Visible = true;
			}
			if (core.IsSuspended)
			{
				core.Resume();
			}
			core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal;
		}
		catch (Exception ex)
		{
			Utils.LogError("ToolBrowserIdle.Wake", ex);
		}
	}
}
