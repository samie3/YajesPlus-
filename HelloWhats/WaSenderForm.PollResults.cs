using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json.Linq;
using WASender;
using WaSender.Models;

namespace HelloWhats;

public partial class WaSenderForm
{
	private static readonly bool pollResultsRegistered = RegisterToolCommands("poll-results.", (form, type, payload) => form.ExecutePollResultsCommand(type, payload));

	private readonly List<PollReportModel> pollResultsReports = new List<PollReportModel>();

	private string pollResultsSelectedId = "";

	private string pollResultsPhase = "idle";

	private int pollResultsProgress;

	private string pollResultsMessage = "";

	private DateTime pollResultsStartedAt;

	private CancellationTokenSource pollResultsCancel;

	private bool PollResultsRunning => pollResultsPhase == "scanning" || pollResultsPhase == "connecting";

	private static string PollResultsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecutePollResultsCommand(string type, JObject payload)
	{
		if (!pollResultsRegistered)
		{
			throw new InvalidOperationException("Poll results commands are not available.");
		}
		switch (type)
		{
		case "poll-results.state":
			return new WebCommandResult { Data = PollResultsSnapshot() };
		case "poll-results.connect":
			return PollResultsConnect();
		case "poll-results.groups":
			return PollResultsGroups();
		case "poll-results.fetch":
			return PollResultsFetch(payload);
		case "poll-results.stop":
			return PollResultsStop();
		case "poll-results.save":
			return PollResultsSave(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult PollResultsConnect()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return new WebCommandResult
			{
				Data = new
				{
					opened = true,
					connected = false,
					message = PollResultsText("WhatsApp browser opened. Scan the QR code if asked, then come back.", "تم فتح متصفح واتساب. امسح رمز QR إذا طُلب منك ثم عد إلى هنا.")
				},
				After = delegate { OpenWebBrowser(); }
			};
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				if (PollResultsRunning)
				{
					throw new InvalidOperationException(PollResultsText("A scan is already running.", "هناك فحص قيد التشغيل بالفعل."));
				}
				WebView2 view = PollResultsRequireView();
				pollResultsStartedAt = DateTime.UtcNow;
				pollResultsPhase = "connecting";
				pollResultsProgress = 5;
				pollResultsMessage = PollResultsText("Connecting to WhatsApp…", "جارٍ الاتصال بواتساب…");
				try
				{
					await PollResultsEnsureInjected(view, CancellationToken.None);
					await PollResultsWaitReady(view, CancellationToken.None);
					pollResultsPhase = "idle";
					pollResultsProgress = 0;
					pollResultsMessage = PollResultsText("WhatsApp is ready.", "واتساب جاهز.");
					return new { opened = false, connected = true, message = pollResultsMessage };
				}
				catch (Exception ex)
				{
					pollResultsPhase = "error";
					pollResultsMessage = ex.Message;
					throw;
				}
			}
		};
	}

	private WebCommandResult PollResultsGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				if (PollResultsRunning)
				{
					throw new InvalidOperationException(PollResultsText("A scan is already running.", "هناك فحص قيد التشغيل بالفعل."));
				}
				WebView2 view = PollResultsRequireView();
				using CancellationTokenSource cancel = new CancellationTokenSource();
				pollResultsCancel = cancel;
				pollResultsStartedAt = DateTime.UtcNow;
				pollResultsPhase = "scanning";
				pollResultsProgress = 10;
				pollResultsMessage = PollResultsText("Starting the poll scan…", "جارٍ بدء فحص التصويتات…");
				try
				{
					CancellationToken token = cancel.Token;
					await PollResultsEnsureInjected(view, token);
					await PollResultsWaitReady(view, token);
					pollResultsProgress = 30;
					pollResultsMessage = PollResultsText("Reading polls from your chats…", "جارٍ قراءة التصويتات من محادثاتك…");
					List<PollReportModel> reports = await PollResultsTimeout(WPPHelper.GetPollResults(view), 180, PollResultsText("Reading poll results timed out. Keep WhatsApp open and try again.", "انتهت مهلة قراءة نتائج التصويت. أبقِ واتساب مفتوحًا وأعد المحاولة."));
					token.ThrowIfCancellationRequested();
					pollResultsReports.Clear();
					if (reports != null)
					{
						pollResultsReports.AddRange(reports);
					}
					pollResultsSelectedId = pollResultsReports.Count > 0 ? PollResultsId(0) : "";
					pollResultsProgress = 100;
					pollResultsPhase = "done";
					pollResultsMessage = pollResultsReports.Count > 0
						? PollResultsText("Found " + pollResultsReports.Count + " poll groups.", "عدد التصويتات المكتشفة: " + pollResultsReports.Count + ".")
						: PollResultsText("No polls were found in your chats.", "لم يتم العثور على تصويتات في محادثاتك.");
					return PollResultsSnapshot();
				}
				catch (OperationCanceledException)
				{
					pollResultsPhase = "stopped";
					pollResultsMessage = PollResultsText("Scan stopped.", "تم إيقاف الفحص.");
					return PollResultsSnapshot();
				}
				catch (Exception ex)
				{
					pollResultsPhase = "error";
					pollResultsMessage = ex.Message;
					throw;
				}
				finally
				{
					if (pollResultsCancel == cancel)
					{
						pollResultsCancel = null;
					}
				}
			}
		};
	}

	private WebCommandResult PollResultsFetch(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		if (pollResultsReports.Count == 0)
		{
			throw new InvalidOperationException(PollResultsText("Scan your polls first.", "افحص التصويتات أولًا."));
		}
		int index = -1;
		for (int i = 0; i < pollResultsReports.Count; i++)
		{
			if (PollResultsId(i) == id)
			{
				index = i;
				break;
			}
		}
		if (index < 0)
		{
			throw new InvalidOperationException(PollResultsText("That poll is no longer in the list. Scan again.", "هذا التصويت لم يعد في القائمة. أعد الفحص."));
		}
		pollResultsSelectedId = id;
		return new WebCommandResult { Data = PollResultsDetail(pollResultsReports[index], index) };
	}

	private WebCommandResult PollResultsStop()
	{
		CancellationTokenSource cancel = pollResultsCancel;
		if (cancel != null)
		{
			try
			{
				cancel.Cancel();
			}
			catch (ObjectDisposedException)
			{
			}
		}
		if (PollResultsRunning)
		{
			pollResultsPhase = "stopped";
			pollResultsMessage = PollResultsText("Scan stopped.", "تم إيقاف الفحص.");
		}
		return new WebCommandResult { Data = PollResultsSnapshot() };
	}

	private WebCommandResult PollResultsSave(JObject payload)
	{
		if (pollResultsReports.Count == 0)
		{
			throw new InvalidOperationException(PollResultsText("Scan polls before saving the report.", "افحص التصويتات قبل حفظ التقرير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = PollResultsText("Save poll results", "حفظ نتائج التصويت"),
				Filter = PollResultsText("HTML report (*.html)|*.html", "تقرير HTML (*.html)|*.html"),
				FileName = "PollResult.html",
				DefaultExt = "html",
				AddExtension = true,
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "" } };
			}
			path = dialog.FileName;
		}
		if (!path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
		{
			path += ".html";
		}
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		File.WriteAllText(path, PollResultsBuildHtml(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		return new WebCommandResult { Data = new { cancelled = false, path } };
	}

	private object PollResultsSnapshot()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		bool browserOpen = browser != null && !browser.IsDisposed;
		int progress = pollResultsProgress;
		if (PollResultsRunning)
		{
			double elapsed = Math.Max(0, (DateTime.UtcNow - pollResultsStartedAt).TotalSeconds);
			progress = Math.Max(progress, Math.Min(90, 15 + (int)(elapsed * 2)));
		}
		int votes = 0;
		foreach (PollReportModel report in pollResultsReports)
		{
			if (report.options == null)
			{
				continue;
			}
			foreach (PollOptionsReturnModel option in report.options)
			{
				votes += option.selectedVotesList == null ? 0 : option.selectedVotesList.Count;
			}
		}
		return new
		{
			connected = webConnection == "connected",
			browserOpen,
			running = PollResultsRunning,
			phase = pollResultsPhase,
			progress,
			message = pollResultsMessage,
			rtl = Strings.IsRTL(),
			scanned = pollResultsReports.Count > 0,
			polls = pollResultsReports.Select((report, index) => new
			{
				id = PollResultsId(index),
				name = PollResultsName(report, index),
				options = report.options == null ? 0 : report.options.Count,
				voters = report.options == null ? 0 : report.options.Sum(option => option.selectedVotesList == null ? 0 : option.selectedVotesList.Count),
				unreacted = report.unreactedList == null ? 0 : report.unreactedList.Count
			}).ToList(),
			votes,
			selectedId = pollResultsSelectedId,
			reportReady = pollResultsReports.Count > 0
		};
	}

	private object PollResultsDetail(PollReportModel report, int index)
	{
		List<object> options = new List<object>();
		int voters = 0;
		if (report.options != null)
		{
			foreach (PollOptionsReturnModel option in report.options)
			{
				List<string> senders = new List<string>();
				if (option.selectedVotesList != null)
				{
					foreach (SelectedVotesReturlModel vote in option.selectedVotesList)
					{
						string sender = PollResultsCleanId(vote.sender);
						if (!string.IsNullOrWhiteSpace(sender))
						{
							senders.Add(sender);
						}
					}
				}
				voters += senders.Count;
				options.Add(new { name = option.name ?? "", voters = senders });
			}
		}
		List<string> unreacted = new List<string>();
		if (report.unreactedList != null)
		{
			foreach (SelectedVotesReturnModel item in report.unreactedList)
			{
				string chatId = PollResultsCleanId(item.chatId);
				if (!string.IsNullOrWhiteSpace(chatId))
				{
					unreacted.Add(chatId);
				}
			}
		}
		return new
		{
			id = PollResultsId(index),
			name = PollResultsName(report, index),
			options,
			unreacted,
			voters,
			unreactedCount = unreacted.Count
		};
	}

	private static string PollResultsId(int index)
	{
		return "poll-" + index;
	}

	private static string PollResultsName(PollReportModel report, int index)
	{
		string name = report == null ? "" : report.PollName;
		if (!string.IsNullOrWhiteSpace(name))
		{
			return name;
		}
		return PollResultsText("Poll", "تصويت") + " " + (index + 1);
	}

	private static string PollResultsCleanId(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "";
		}
		return id.Replace("@c.us", "");
	}

	private string PollResultsBuildHtml()
	{
		bool rtl = Strings.IsRTL();
		StringBuilder html = new StringBuilder();
		html.Append("<!DOCTYPE html><html").Append(rtl ? " dir=\"rtl\"" : "").Append("><head><meta charset=\"utf-8\"><title>");
		html.Append(PollResultsHtmlEncode(Strings.GetPollResults));
		html.Append("</title></head><body>");
		html.Append(rtl ? "<table dir='rtl' style='width:100%;border:1px solid black;text-align:right;' border='1'>" : "<table style='width:100%;border:1px solid black;' border='1'>");
		html.Append("<thead><tr>");
		html.Append("<th style='border:1px solid black;'>").Append(PollResultsHtmlEncode(Strings.PollName)).Append("</th>");
		html.Append("<th style='border:1px solid black;'>").Append(PollResultsHtmlEncode(Strings.PollOptions)).Append("</th>");
		html.Append("<th style='border:1px solid black;'>").Append(PollResultsHtmlEncode(Strings.NonReactedNumbers)).Append("</th>");
		html.Append("</tr></thead><tbody>");
		foreach (PollReportModel report in pollResultsReports)
		{
			html.Append("<tr><td style='border:1px solid black;vertical-align:top;'>").Append(PollResultsHtmlEncode(report.PollName ?? "")).Append("</td>");
			html.Append("<td style='border:1px solid black;'>");
			html.Append("<table border='1' style='width:100%;border:1px solid black;'><thead><tr>");
			html.Append("<th style='border:1px solid black;'>").Append(PollResultsHtmlEncode(Strings.Option)).Append("</th>");
			html.Append("<th style='border:1px solid black;'>").Append(PollResultsHtmlEncode(Strings.VotedNumbers)).Append("</th>");
			html.Append("</tr></thead><tbody>");
			if (report.options != null)
			{
				foreach (PollOptionsReturnModel option in report.options)
				{
					html.Append("<tr><td style='width:50%;border:1px solid black;'>").Append(PollResultsHtmlEncode(option.name ?? "")).Append("</td>");
					html.Append("<td style='border:1px solid black;'>");
					if (option.selectedVotesList != null)
					{
						foreach (SelectedVotesReturlModel vote in option.selectedVotesList)
						{
							html.Append(PollResultsHtmlEncode(PollResultsCleanId(vote.sender))).Append("<br>");
						}
					}
					html.Append("</td></tr>");
				}
			}
			html.Append("</tbody></table></td>");
			html.Append("<td style='border:1px solid black;vertical-align:top;'>");
			if (report.unreactedList != null)
			{
				foreach (SelectedVotesReturnModel item in report.unreactedList)
				{
					html.Append(PollResultsHtmlEncode(PollResultsCleanId(item.chatId))).Append("<br>");
				}
			}
			html.Append("</td></tr>");
		}
		html.Append("</tbody></table></body></html>");
		return html.ToString();
	}

	private static string PollResultsHtmlEncode(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
	}

	private WebView2 PollResultsRequireView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(PollResultsText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(PollResultsText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private static async Task PollResultsEnsureInjected(WebView2 view, CancellationToken token)
	{
		if (!await WPPHelper.isWPPinjected(view))
		{
			await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
			await Task.Delay(1000, token);
		}
	}

	private static async Task PollResultsWaitReady(WebView2 view, CancellationToken token)
	{
		DateTime deadline = DateTime.UtcNow.AddSeconds(60);
		while (DateTime.UtcNow < deadline)
		{
			token.ThrowIfCancellationRequested();
			if (await WPPHelper.isWaInited(view))
			{
				return;
			}
			await Task.Delay(1000, token);
		}
		throw new TimeoutException(PollResultsText("WhatsApp is not ready. Scan the QR code if needed, open a chat and try again.", "واتساب غير جاهز. امسح رمز QR إذا لزم، افتح محادثة ثم أعد المحاولة."));
	}

	private static async Task<T> PollResultsTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}
}
