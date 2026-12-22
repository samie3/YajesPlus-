using System;
using System.Windows.Forms;

namespace YajesPlus;

/// <summary>
/// Messages from background work (campaign windows, tools) shown in the main window's own dialog and toasts, in the
/// interface language. Falls back to a right-to-left aware message box only while the Web UI is not loaded yet.
/// </summary>
public partial class YajesForm
{
	internal static YajesForm Current { get; private set; }

	/// <summary>Shows a dialog in the main window. Safe to call from any thread.</summary>
	internal static void Notice(string titleEnglish, string titleArabic, string bodyEnglish, string bodyArabic, string kind = "error")
	{
		bool arabic = Strings.IsRTL();
		string title = arabic ? titleArabic : titleEnglish;
		string body = arabic ? bodyArabic : bodyEnglish;
		if (Post(new { type = "notice", kind, title, body }, bringToFront: true))
		{
			return;
		}
		MessageBox.Show(body, title, MessageBoxButtons.OK, kind == "error" ? MessageBoxIcon.Error : MessageBoxIcon.Information, MessageBoxDefaultButton.Button1,
			arabic ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : 0);
	}

	/// <summary>Shows a short toast in the main window. Safe to call from any thread; dropped when no window can show it.</summary>
	internal static void Toast(string english, string arabic, string kind = "info")
	{
		Post(new { type = "toast", message = Strings.IsRTL() ? arabic : english, kind }, bringToFront: false);
	}

	private static bool Post(object message, bool bringToFront)
	{
		YajesForm form = Current;
		if (form == null || form.IsDisposed || !form.IsHandleCreated || form.webShell == null || !form.webShell.IsReady)
		{
			return false;
		}
		form.BeginInvoke(new Action(delegate
		{
			if (form.IsDisposed || form.webShell == null)
			{
				return;
			}
			if (bringToFront)
			{
				if (!form.Visible)
				{
					form.Show();
				}
				if (form.WindowState == FormWindowState.Minimized)
				{
					form.WindowState = FormWindowState.Normal;
				}
				form.Activate();
			}
			form.webShell.PostObject(message);
		}));
		return true;
	}
}
