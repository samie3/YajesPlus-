using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Models;
using WASender;
using WASender.enums;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// 1.0.17: when the campaign may start (signed in), what happens when WhatsApp is signed out in the middle (wait for the
/// QR scan and continue by itself, never sending twice), and sending a whole message (text, files, polls) through wa-js
/// with WhatsApp's confirmation. The old vendor path stays as the fallback when wa-js cannot start.
/// </summary>
public partial class RunSingle
{
	private bool initTickBusy;

	private bool initPresented;

	private DateTime initStartedAt = DateTime.MinValue;

	private WaStage initLastStage = WaStage.Unknown;

	/// <summary>"qr", "elsewhere" or "offline" while the campaign waits for WhatsApp (before the start or in the middle);
	/// null otherwise. Read by the run page.</summary>
	private volatile string whatsAppWait;

	/// <summary>One line for the run page when something needs the user's attention (Arabic or English).</summary>
	private volatile string runProblem;

	string ICampaignRunEngine.WhatsAppWait => whatsAppWait;

	string ICampaignRunEngine.Problem => runProblem;

	private static string Say(string english, string arabic)
	{
		return Strings.IsRTL() ? arabic : english;
	}

	private static string WaitName(WaStage stage)
	{
		return stage == WaStage.QrCode ? "qr" : stage == WaStage.OtherWindow ? "elsewhere" : "offline";
	}

	private static string WaitProblem(string wait)
	{
		switch (wait)
		{
		case "qr":
#if STORE_EDITION
			return Say("WhatsApp is signed out. Link it again from your phone; the campaign continues by itself.", "واتساب غير متصل. اربطه من هاتفك وستكمل الحملة تلقائيًا.");
#else
			return Say("WhatsApp is signed out. Scan the QR code with your phone; the campaign continues by itself.", "واتساب غير متصل. امسح رمز QR بهاتفك وستكمل الحملة تلقائيًا.");
#endif
		case "elsewhere":
			return Say("WhatsApp is open in another window. Press \"Use here\" in WhatsApp; the campaign continues by itself.", "واتساب مفتوح في نافذة أخرى. اضغط \"استخدام هنا\" في واتساب وستكمل الحملة تلقائيًا.");
		default:
			return Say("WhatsApp is not answering. Check the internet connection; the campaign continues by itself.", "واتساب لا يستجيب. تحقق من اتصال الإنترنت وستكمل الحملة تلقائيًا.");
		}
	}

	// ----- Before the start: wait until every sending account is signed in -------------------------------------

	/// <summary>The init timer for the WhatsApp window (browser type 2). Replaces the vendor check
	/// (WPPHelper.isWaInited) that stopped for good after five page-loading errors. Never stops on an error; shows
	/// WhatsApp (QR code) when the user has to scan; creates the view of account tabs that were never shown.</summary>
	private async Task InitTickWebView2Async()
	{
		if (initTickBusy)
		{
			return;
		}
		initTickBusy = true;
		try
		{
			if (browser == null || browser.IsDisposed || runReleased)
			{
				return;
			}
			if (initStartedAt == DateTime.MinValue)
			{
				initStartedAt = DateTime.UtcNow;
				SendDiagnostics.Write("connect", "campaign \"" + wASenderSingleTransModel.CampaignName + "\": waiting for WhatsApp");
			}
			List<MainUC> views = SendingViews();
			if (views.Count == 0)
			{
				return;
			}
			MainUC pending = views.FirstOrDefault(view => view.webView21 == null || view.webView21.IsDisposed || view.webView21.CoreWebView2 == null);
			bool container = WhatsAppAccounts.IsContainer(browser);
			if (container)
			{
				// 1.0.23: accounts in the registry start in the background (no tab has to be shown).
				foreach (MainUC view in views)
				{
					string id = AccountIdOf(view);
					if (id.Length > 0 && WhatsAppAccounts.StateOf(id) != null && !WhatsAppAccounts.StateOf(id).Started)
					{
						WhatsAppAccounts.Connect(id);
					}
				}
			}
			if (pending != null && container)
			{
				// Start as soon as one chosen account is signed in, once the others had 30 s to come up; a signed-out
				// account is skipped while sending (its recipients go to the next ready account).
				bool anyReady = false;
				foreach (MainUC view in views)
				{
					if (view.webView21 != null && !view.webView21.IsDisposed && view.webView21.CoreWebView2 != null && WaReadiness.IsSignedIn(await WaJs.StageAsync(view.webView21)))
					{
						anyReady = true;
						break;
					}
				}
				if (!anyReady || (DateTime.UtcNow - initStartedAt).TotalSeconds < 30)
				{
					if (runInApp && !initPresented && !anyReady && (DateTime.UtcNow - initStartedAt).TotalSeconds > 20)
					{
						initPresented = true;
						runBrowserPresenter?.Invoke(browser);
					}
					return;
				}
				pending = null;
				views = views.Where(view => view.webView21 != null && !view.webView21.IsDisposed && view.webView21.CoreWebView2 != null).ToList();
			}
			if (pending != null)
			{
				// A view is created when its tab is shown: show the tab of the account that has none yet.
				ShowTabOf(pending);
				pending.EnsureInitialized();
				if (runInApp && !initPresented && (DateTime.UtcNow - initStartedAt).TotalSeconds > 3)
				{
					initPresented = true;
					runBrowserPresenter?.Invoke(browser);
				}
				return;
			}
			WaStage worst = WaStage.Ready;
			WaStage best = WaStage.Unknown;
			foreach (MainUC view in views)
			{
				WaStage stage = await WaJs.StageAsync(view.webView21);
				if (WaReadiness.IsSignedIn(stage) && !WaReadiness.IsSignedIn(best))
				{
					best = stage;
				}
				if (!WaReadiness.IsSignedIn(stage))
				{
					worst = stage;
					if (!container)
					{
						break;
					}
				}
				else if (stage == WaStage.SignedIn && WaReadiness.IsSignedIn(worst))
				{
					worst = WaStage.SignedIn;
				}
			}
			if (container && views.Count > 1 && WaReadiness.IsSignedIn(best) && !WaReadiness.IsSignedIn(worst) && (DateTime.UtcNow - initStartedAt).TotalSeconds >= 30)
			{
				// 1.0.23: one signed-out account no longer blocks the campaign: the ready ones send, the others are
				// skipped until they are signed in again.
				SendDiagnostics.Write("connect", "starting with the signed-in accounts; signed-out ones are skipped");
				worst = best;
			}
			if (worst != initLastStage)
			{
				SendDiagnostics.Write("connect", "WhatsApp: " + worst);
				initLastStage = worst;
			}
			if (!WaReadiness.IsSignedIn(worst))
			{
				string wait = WaReadiness.NeedsUser(worst) ? WaitName(worst) : null;
				whatsAppWait = wait;
				runProblem = wait != null ? WaitProblem(wait) : null;
				if (wait != null && runInApp && !initPresented)
				{
					// Signed out: show WhatsApp with its QR code. Once scanned, the run page comes back by itself.
					initPresented = true;
					runBrowserPresenter?.Invoke(browser);
				}
				return;
			}
			whatsAppWait = null;
			runProblem = null;
			timerInitChecker.Stop();
			foreach (MainUC mainUC in views)
			{
				if (!await WPPHelper.isWPPinjected(mainUC.webView21))
				{
					mainUC._isWPPIJected = false;
				}
			}
			SendDiagnostics.Write("connect", "signed in on " + views.Count + " account(s) after " + (int)(DateTime.UtcNow - initStartedAt).TotalSeconds + " s");
			ChangeInitStatus(InitStatusEnum.Initialised);
			initBackgroundWorker();
			startAutoRun();
			if ((schedulesModel != null || runInApp) && !isAllFocused && browser.singleMainUC == null && !container)
			{
				isAllFocused = true;
				foreach (TabPage tabPage in browser.tabControl1.TabPages)
				{
					browser.tabControl1.SelectedTab = tabPage;
					await Task.Delay(500);
				}
			}
		}
		catch (Exception ex)
		{
			// Never stop waiting because of one failed look (the page may be reloading); the next tick tries again.
			SendDiagnostics.Write("connect", "check failed, trying again: " + ex.GetType().Name + " " + ex.Message);
		}
		finally
		{
			initTickBusy = false;
		}
	}

	/// <summary>The saved account id of a WhatsApp view in a tabbed window ("" for a single-account window).</summary>
	private static string AccountIdOf(MainUC view)
	{
		Control parent = view?.Parent;
		while (parent != null && !(parent is TabPage))
		{
			parent = parent.Parent;
		}
		return parent is TabPage page && page.Tag is System.Data.DataRow row ? Convert.ToString(row["ID"]) ?? "" : "";
	}

	private void ShowTabOf(MainUC view)
	{
		try
		{
			Control parent = view.Parent;
			while (parent != null && !(parent is TabPage))
			{
				parent = parent.Parent;
			}
			if (parent is TabPage page && browser.tabControl1.SelectedTab != page)
			{
				browser.tabControl1.SelectedTab = page;
			}
		}
		catch (Exception)
		{
		}
	}

	// ----- During the campaign: signed out in the middle -> wait for the scan, then continue -------------------

	/// <summary>Before each recipient: when WhatsApp is signed out (QR) or open elsewhere, waits (the run page shows
	/// WhatsApp and says why) until it is signed in again or the user stops. The recipient was not marked "sending" yet,
	/// so nothing is sent twice. Returns the stage it continues with.</summary>
	private async Task<WaStage> WaitUntilSignedInAsync(WebView2 wv)
	{
		WaStage stage = await WaJs.StageAsync(wv);
		if (WaReadiness.IsSignedIn(stage))
		{
			return stage;
		}
		DateTime since = DateTime.UtcNow;
		string announced = null;
		int unknownLooks = 0;
		while (!IsStopped && !runReleased)
		{
			if (WaReadiness.IsSignedIn(stage))
			{
				break;
			}
			string wait = WaReadiness.NeedsUser(stage) ? WaitName(stage) : ((DateTime.UtcNow - since).TotalSeconds > 45 ? "offline" : null);
			if (stage == WaStage.Unknown && ++unknownLooks > 40 && wv.IsDisposed)
			{
				break;
			}
			if (wait != announced)
			{
				announced = wait;
				whatsAppWait = wait;
				runProblem = wait != null ? WaitProblem(wait) : null;
				SendDiagnostics.Write("resume", "paused before the next recipient: " + stage + (wait != null ? " (waiting for the user)" : ""));
			}
			await Task.Delay(1500);
			if (wv.IsDisposed)
			{
				break;
			}
			stage = await WaJs.StageAsync(wv);
		}
		if (announced != null)
		{
			SendDiagnostics.Write("resume", WaReadiness.IsSignedIn(stage) ? "signed in again after " + (int)(DateTime.UtcNow - since).TotalSeconds + " s, continuing" : "stopped while waiting for WhatsApp");
		}
		whatsAppWait = null;
		runProblem = null;
		return stage;
	}

	// ----- Sending a whole message through wa-js ---------------------------------------------------------------

	private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };

	/// <summary>Whether every part of this message can go through wa-js: text, media files (image, video, voice
	/// note, document), audio files and polls. Buttons, locations, contact cards, stickers and video notes keep the
	/// vendor path.</summary>
	private static bool WaJsCanSendWhole(MesageModel message, bool ignoreButtons = false)
	{
		if (message == null || (!ignoreButtons && message.buttons != null && message.buttons.Count() > 0))
		{
			return false;
		}
		foreach (FilesModel file in message.files ?? new List<FilesModel>())
		{
			if (file == null)
			{
				continue;
			}
			bool media = file.type == StaticMethods.media || file.type == null || file.type == "";
			if (!media && file.type != StaticMethods.audio)
			{
				return false;
			}
		}
		return true;
	}

	private sealed class FilePart
	{
		public string DataUrl;
		public string Type;
		public string Caption;
		public string FileName;
		public string Mime;
		public bool Ptt;
	}

	private static FilePart BuildFilePart(FilesModel file, string caption)
	{
		string extension = Path.GetExtension(file.filePath) ?? "";
		string mime = MimeMapping.GetMimeMapping(file.filePath);
		FilePart part = new FilePart { FileName = Path.GetFileName(file.filePath), Caption = caption ?? "" };
		if (file.type == StaticMethods.audio)
		{
			part.Type = "audio";
		}
		else if (extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase))
		{
			part.Type = "video";
			mime = "video/mp4";
		}
		else if (extension.Equals(".ogg", StringComparison.OrdinalIgnoreCase))
		{
			// The vendor path sends .ogg as a voice note.
			part.Type = "audio";
			part.Ptt = true;
			mime = "audio/ogg; codecs=opus";
		}
		else if (ImageExtensions.Contains(extension))
		{
			part.Type = "image";
		}
		else
		{
			part.Type = "document";
			if (extension.Equals(".apk", StringComparison.OrdinalIgnoreCase))
			{
				mime = "application/vnd.android.package-archive";
			}
		}
		part.Mime = mime;
		part.DataUrl = "data:" + (mime.Contains(";") ? mime.Substring(0, mime.IndexOf(';')) : mime) + ";base64," + Convert.ToBase64String(File.ReadAllBytes(file.filePath));
		return part;
	}

	/// <summary>
	/// Sends text, files and polls of one message through wa-js, each one confirmed by WhatsApp.
	/// Returns true when everything was sent; null when nothing went out and the old path may send the whole message
	/// (wa-js not ready, or the first part could not start). Throws (with sendFailed / sendNotOnWhatsApp set) when the
	/// recipient must be reported as Failed / Not on WhatsApp; a part that may have gone out is never sent again.
	/// </summary>
	private async Task<bool?> SendWholeWithWaJsAsync(MesageModel message, ContactModel item, WebView2 wv, string text, string nameForVariables)
	{
		WaJs.Readiness ready = await WaJs.EnsureDetailedAsync(wv, 15000);
		if (!ready.Ready)
		{
#if STORE_EDITION
			logger.WriteLog("Page helper not ready (" + ready.Stage + "); old sending path for " + item.number);
#else
			logger.WriteLog("WhatsApp Web helper not ready (" + ready.Stage + "); old sending path for " + item.number);
#endif
#if STORE_EDITION
			SendDiagnostics.Write("send", "page helper not ready for " + SendDiagnostics.Mask(item.number) + " (" + ready.Stage + ", " + ready.Detail + "): old path");
#else
			SendDiagnostics.Write("send", "wa-js not ready for " + SendDiagnostics.Mask(item.number) + " (" + ready.Stage + ", " + ready.Detail + "): old path");
#endif
			return null;
		}
		int sentParts = 0;
		bool textInCaption = false;
		async Task<bool> Handle(Task<WaJsResult.Send> sending, string what)
		{
			WaJsResult.Send result = await sending;
			switch (result.State)
			{
			case WaJsResult.SendState.Sent:
				// 1.0.19: remembered for delivered / read ticks (bookkeeping only).
				WaJs.RecordSent(runMonitor?.Id, item.number, result);
				sentParts++;
				return true;
			case WaJsResult.SendState.NotOnWhatsApp:
				sendNotOnWhatsApp = sentParts == 0;
				sendFailed = true;
				throw new InvalidOperationException("Not on WhatsApp: " + item.number);
			case WaJsResult.SendState.FailedBeforeSend:
				if (sentParts == 0)
				{
					logger.WriteLog("Send check failed for " + item.number + " (" + result.Why + "); old sending path.");
					return false;
				}
				sendFailed = true;
				runProblem = Say("A message part could not be sent (" + what + "). The contact is marked Failed and will not be sent to again.", "تعذر إرسال جزء من الرسالة (" + what + "). سُجّل الرقم كفاشل ولن يُرسل إليه مرة أخرى.");
				throw new InvalidOperationException("Part not sent for " + item.number + ": " + result.Why);
			default:
				sendFailed = true;
				runProblem = Say("WhatsApp did not confirm a message. That contact is marked Failed and will not be sent to again.", "لم يؤكد واتساب إرسال رسالة. سُجّل الرقم كفاشل ولن يُرسل إليه مرة أخرى.");
				throw new InvalidOperationException("Send not confirmed for " + item.number + ": " + result.Why);
			}
		}
		foreach (FilesModel source in MessageVariables.CloneFiles(message.files))
		{
			if (source == null || string.IsNullOrWhiteSpace(source.filePath))
			{
				continue;
			}
			if (!File.Exists(source.filePath))
			{
				SendDiagnostics.Write("send", "attachment missing on disk: " + Path.GetFileName(source.filePath));
				logger.WriteLog("Attachment not found: " + source.filePath);
				continue;
			}
			string caption = source.attachWithMainMessage ? text : (source.Caption != null ? ProjectCommon.ReplaceKeyMarker(source.Caption, item.parameterModelList, nameForVariables, item.number) : "");
			if (source.attachWithMainMessage)
			{
				textInCaption = true;
			}
			FilePart part = BuildFilePart(source, caption);
			if (!await Handle(WaJs.SendFileAsync(wv, item.number, part.DataUrl, part.Type, part.Ptt ? "" : part.Caption, part.FileName, part.Mime, part.Ptt, SendTyping.ForText(part.Ptt ? "" : part.Caption)), part.Type))
			{
				return null;
			}
			if (part.Ptt && !string.IsNullOrEmpty(part.Caption) && !source.attachWithMainMessage)
			{
				// A voice note has no caption: the vendor path sent it as text after the note.
				await Handle(WaJs.SendTextAsync(wv, item.number, part.Caption, !generalSettingsModel.disableLinkPreview, SendTyping.ForText(part.Caption)), "text");
			}
			if (source.attachWithMainMessage && part.Ptt && !string.IsNullOrEmpty(text))
			{
				textInCaption = false;
			}
			await Task.Delay(Utils.getRandom(1200, 2500));
		}
		if (!textInCaption && !string.IsNullOrEmpty(text))
		{
			if (!await Handle(WaJs.SendTextAsync(wv, item.number, text, !generalSettingsModel.disableLinkPreview, SendTyping.ForText(text)), "text"))
			{
				return null;
			}
		}
		foreach (PollModel poll in message.polls ?? new List<PollModel>())
		{
			if (poll == null)
			{
				continue;
			}
			await Task.Delay(Utils.getRandom(600, 1200));
			if (!await Handle(WaJs.SendPollAsync(wv, item.number, poll.PollName, (poll.Options ?? new List<string>()).ToArray(), poll.selectableCount, SendTyping.ForText(poll.PollName)), "poll"))
			{
				return null;
			}
		}
		return sentParts > 0 ? true : (bool?)null;
	}
}
