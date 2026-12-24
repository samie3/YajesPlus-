using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using YajesPlus.Mac.Accounts;
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Bridge;

/// <summary>1.0.25: several WhatsApp accounts (Windows: YajesForm.WebBridge.cs accounts commands, WhatsAppAccounts.cs).</summary>
public sealed partial class Router
{
	private readonly object ledgerSync = new object();

	/// <summary>The account whose QR code the WhatsApp panel shows (null = the default account).</summary>
	private string panelAccount;

	private int accountsPushScheduled;

	private string lastDefaultStage = "";

	private static string LedgerPath => Path.Combine(MacPaths.DataFolder, "send-ledger.json");

	private MacAccount PanelAccount => Accounts.Find(panelAccount) ?? Accounts.Default;

	private object AccountCommand(string type, JObject payload)
	{
		string key = payload.Value<string>("id") ?? "";
		if (key.Length == 0)
		{
			key = payload.Value<string>("sessionId") ?? "";
		}
		switch (type)
		{
		case "list-accounts":
			return new { accounts = Accounts.List().Select(a => new { id = a.Id, sessionId = a.SessionId, name = a.Name, sessionName = a.Name, isDefault = a.IsDefault, proxy = "", connected = Accounts.Existing(a)?.IsReady == true }).ToList() };
		case "accounts.state":
			return new { accounts = Accounts.Snapshot(SentToday), dailyCap = (object)null, use = new Dictionary<string, string>() };
		case "add-account":
		{
			MacAccount account = Accounts.Add(payload.Value<string>("name"));
			// Windows 1.0.23: the new account opens and shows its QR code.
			OpenWhatsApp(account.Id, show: false);
			_ = Task.Delay(50).ContinueWith(_ => PushState());
			return new { ok = true, sessionId = account.SessionId, id = account.Id };
		}
		case "delete-account":
		{
			MacAccount account = Accounts.Require(key);
			CampaignRunner current = runner;
			if (current != null && !current.Run.Finished && current.Senders.Any(s => s.Id == account.Id))
			{
				throw new InvalidOperationException(T("This account is sending a campaign. Stop the campaign first.", "هذا الحساب يرسل حملة الآن. أوقف الحملة أولًا."));
			}
			Accounts.Remove(account.SessionId);
			if (panelAccount == account.Id)
			{
				panelAccount = null;
			}
			return new { ok = true };
		}
		case "set-default-account":
			Accounts.SetDefault(key);
			_ = Task.Delay(50).ContinueWith(_ => { PushState(); PushWhatsApp(force: true); });
			return new { ok = true };
		case "rename-account":
		case "accounts.rename":
			Accounts.Rename(key, payload.Value<string>("name"));
			return new { ok = true };
		case "open-account":
		case "accounts.show":
			OpenWhatsApp(key, show: false);
			return new { ok = true };
		case "accounts.connect":
		{
			MacAccount account = Accounts.Require(key);
			Accounts.Session(account).Start();
			ScheduleAccountsPush();
			return new { ok = true };
		}
		case "accounts.connect-all":
			Accounts.ConnectAll();
			ScheduleAccountsPush();
			return new { ok = true };
		case "accounts.check":
			Accounts.Require(key);
			ScheduleAccountsPush();
			return new { ok = true };
		case "accounts.disconnect":
			Accounts.Session(Accounts.Require(key)).Stop();
			return new { ok = true };
		case "accounts.use-for":
			throw new InvalidOperationException(T("Auto-reply, WhatsApp sync and Broadcast are not in the Mac version yet, so there is nothing to choose an account for.", "الرد التلقائي ومزامنة واتساب والبث غير متاحة في نسخة الماك بعد، فلا يوجد ما تختار له حسابًا."));
		case "account-save-proxy":
			throw new InvalidOperationException(T("A proxy per account is not in the Mac version yet. Each account connects through this Mac's own internet connection.", "البروكسي لكل حساب غير متاح في نسخة الماك بعد. يتصل كل حساب عبر اتصال الإنترنت في هذا الماك."));
		default:
			return null;
		}
	}

	/// <summary>campaign.launch-info: the sender checkboxes (Windows YajesForm.Campaign.cs CampaignLaunchInfo).</summary>
	private object LaunchInfo(JObject payload)
	{
		List<MacAccount> list = Accounts.List();
		return new
		{
			accounts = list.Select(a =>
			{
				AccountState live = Accounts.State(a);
				return new
				{
					id = a.Id,
					sessionId = a.SessionId,
					name = a.Name,
					primary = a.IsDefault,
					status = live.StatusName,
					detail = live.Detail,
					number = live.Number,
					profileName = live.ProfileName,
					remainingToday = -1
				};
			}).ToList(),
			multiAccount = payload.Value<string>("audience") != "groups" && list.Count > 1,
			pace = CurrentPace().View(),
			defaultName = CampaignLaunchRequest.DefaultName(DateTime.Now, Arabic)
		};
	}

	/// <summary>The accounts a run sends from: the chosen ones (session ids or account ids) in account order, or the
	/// default one when none was chosen.</summary>
	private List<RunSender> SendersFor(IEnumerable<string> chosen, bool required)
	{
		List<string> keys = (chosen ?? Enumerable.Empty<string>()).Where(k => !string.IsNullOrWhiteSpace(k)).ToList();
		List<MacAccount> picked = keys.Count == 0
			? new List<MacAccount> { Accounts.Default }
			: Accounts.List().Where(a => keys.Contains(a.SessionId) || keys.Contains(a.Id)).ToList();
		if (picked.Count == 0)
		{
			if (required)
			{
				throw new InvalidOperationException(T("Choose at least one WhatsApp account to send from.", "اختر حساب واتساب واحدًا على الأقل للإرسال منه."));
			}
			picked.Add(Accounts.Default);
		}
		return picked.Select(a => new RunSender { Id = a.Id, Name = a.Name, Session = Accounts.Session(a) }).ToList();
	}

	/// <summary>Per sending account of the run: status, sent, failed, delivered (campaign-run.js accountsHtml).</summary>
	private List<object> RunAccounts(CampaignRun run)
	{
		Dictionary<string, AccountTally> tallies = run.PerAccount().ToDictionary(t => t.Id);
		List<object> list = new List<object>();
		IEnumerable<string> ids = (runner != null && runner.Run == run ? runner.Senders.Select(s => s.Id) : run.Accounts) ?? Enumerable.Empty<string>();
		foreach (string id in ids.Distinct())
		{
			MacAccount account = Accounts.Find(id);
			tallies.TryGetValue(id, out AccountTally tally);
			AccountState live = account != null ? Accounts.State(account) : null;
			list.Add(new
			{
				id,
				name = account?.Name ?? tally?.Name ?? id,
				number = account?.Number ?? "",
				status = live?.StatusName ?? "error",
				sent = tally?.Sent ?? 0,
				failed = tally?.Failed ?? 0,
				delivered = tally?.Delivered ?? -1,
				read = tally?.Read ?? -1,
				remainingToday = -1
			});
		}
		return list;
	}

	// ----- Sent today per account (Windows SendLedger, linked) ---------------------------------------------------

	private JObject LoadLedger()
	{
		try
		{
			return File.Exists(LedgerPath) ? JObject.Parse(File.ReadAllText(LedgerPath)) : new JObject();
		}
		catch (Exception ex)
		{
			MacLog.Error("ledger", ex);
			return new JObject();
		}
	}

	internal void CountSend(string accountId)
	{
		lock (ledgerSync)
		{
			JObject history = LoadLedger();
			SendLedger.CountSend(history, SendLedger.Day(DateTime.Now), accountId ?? SendLedger.NoAccount);
			MacPaths.WriteAtomic(LedgerPath, history.ToString(Newtonsoft.Json.Formatting.None));
		}
		ScheduleAccountsPush();
	}

	internal int SentToday(string accountId)
	{
		lock (ledgerSync)
		{
			JObject history = LoadLedger();
			string today = SendLedger.Day(DateTime.Now);
			JObject accounts = (history["daily_accounts"] as JObject)?[today] as JObject;
			return accounts?.Value<int?>(accountId) ?? 0;
		}
	}

	internal int SentTodayTotal()
	{
		lock (ledgerSync)
		{
			return SendLedger.TodayCount(LoadLedger(), SendLedger.Day(DateTime.Now));
		}
	}

	// ----- The WhatsApp panel (QR code) and the live account list ------------------------------------------------

	private void OpenWhatsApp(string accountKey, bool show)
	{
		MacAccount account = string.IsNullOrEmpty(accountKey) ? PanelAccount : Accounts.Require(accountKey);
		panelAccount = account.Id;
		WaSession session = Accounts.Session(account);
		session.Start();
		PushWhatsApp(force: true, open: true);
		ScheduleAccountsPush();
		if (show)
		{
			session.Show();
		}
	}

	private void OnAccountsChanged()
	{
		PushWhatsApp(force: false);
		ScheduleAccountsPush();
		if (runner != null)
		{
			SchedulePush();
		}
	}

	/// <summary>Sends the account list to the pages ("accounts", p0.js) at most about 3 times a second.</summary>
	private void ScheduleAccountsPush()
	{
		if (Interlocked.Exchange(ref accountsPushScheduled, 1) == 1)
		{
			return;
		}
		_ = Task.Delay(300).ContinueWith(_ =>
		{
			Interlocked.Exchange(ref accountsPushScheduled, 0);
			PushAccounts();
		});
	}

	internal void PushAccounts()
	{
		try
		{
			Post(new { type = "accounts", accounts = Accounts.Snapshot(SentToday), use = new Dictionary<string, string>() });
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.push", ex);
		}
	}

	/// <summary>Tells the page's WhatsApp panel (mac-shim.js) where the shown account is: stage, QR code, error.</summary>
	private void PushWhatsApp(bool force, bool open = false)
	{
		MacAccount account = PanelAccount;
		WaSession session = Accounts.Session(account);
		string qr = session.QrImage;
		string key = account.Id + "|" + session.Stage + "|" + (qr?.Length ?? 0) + "|" + (qr == null ? "" : qr.Substring(Math.Max(0, qr.Length - 32))) + "|" + session.ErrorCode;
		string defaultStage = Session.Stage;
		bool stateChanged = defaultStage != lastDefaultStage;
		lastDefaultStage = defaultStage;
		if (!force && !open && key == lastSessionKey)
		{
			if (stateChanged)
			{
				PushState();
			}
			return;
		}
		lastSessionKey = key;
		Post(new
		{
			type = "mac-whatsapp",
			open,
			accountId = account.Id,
			accountName = account.Name,
			accounts = Accounts.List().Count,
			stage = session.Stage,
			connection = session.Connection,
			qr,
			error = session.ErrorCode,
			detail = session.ErrorDetail,
			running = runner != null && !runner.Run.Finished
		});
		if (stateChanged || force)
		{
			PushState();
		}
	}

	/// <summary>testsend.send: the first message to the sender's own number (the chosen account, else the default).</summary>
	private async Task<object> TestSend(JObject payload)
	{
		List<string> messages = MessagesFor(payload, firstOnly: true);
		if (messages.Count == 0)
		{
			throw new InvalidOperationException(T("Write the message first.", "اكتب الرسالة أولًا."));
		}
		List<string> chosen = (payload["accounts"] as JArray)?.Select(item => Convert.ToString(item)).ToList() ?? new List<string>();
		RunSender sender = SendersFor(chosen, required: false)[0];
		WaSession session = sender.Session;
		session.Start();
		if (!session.IsReady)
		{
			panelAccount = sender.Id;
			PushWhatsApp(force: true, open: true);
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
			if (!await session.WaitReadyAsync(cts.Token))
			{
				throw new InvalidOperationException(T("Link WhatsApp first: scan the QR code with your phone.", "اربط واتساب أولًا: امسح رمز QR بهاتفك."));
			}
		}
		string me = await session.Page.MyNumberAsync();
		if (me.Length == 0)
		{
			throw new InvalidOperationException(T("Your own number could not be read from WhatsApp. Try again in a moment.", "تعذّرت قراءة رقمك من واتساب. أعد المحاولة بعد قليل."));
		}
		string text = MessageVariables.Fill(messages[0], null, me, null, 1);
		WaJsResult.Send result = await session.Page.SendTextAsync(me, text, MacSettings.Current.LinkPreview);
		if (result.State != WaJsResult.SendState.Sent)
		{
			throw new InvalidOperationException(T("The test message was not sent. Check that WhatsApp is connected and try again.", "لم تُرسل رسالة الاختبار. تأكد من اتصال واتساب ثم أعد المحاولة."));
		}
		return new { ok = true, to = "+" + me };
	}
}
