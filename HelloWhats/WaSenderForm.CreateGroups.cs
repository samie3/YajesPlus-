using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;

namespace HelloWhats;

public partial class WaSenderForm
{
	private static readonly bool createGroupsToolRegistered = RegisterToolCommands("create-groups.", (form, type, payload) => form.ExecuteCreateGroupsCommand(type, payload));

	private static readonly Random createGroupsRandom = new Random();

	private readonly object createGroupsLock = new object();

	private CreateGroupsRun createGroupsRun = new CreateGroupsRun();

	private CancellationTokenSource createGroupsCancel;

	private sealed class CreateGroupsOptions
	{
		public string Before = "";

		public int Step = 1;

		public string After = "";

		public string NumbersPerGroup = "";

		public int Count = 1;

		public int PauseEvery = 10;

		public int PauseFrom = 10;

		public int PauseTo = 20;

		public int WaitFrom = 1;

		public int WaitTo = 10;

		public object ToWeb()
		{
			return new
			{
				before = Before,
				step = Step,
				after = After,
				numbersPerGroup = NumbersPerGroup,
				count = Count,
				pauseEvery = PauseEvery,
				pauseFrom = PauseFrom,
				pauseTo = PauseTo,
				waitFrom = WaitFrom,
				waitTo = WaitTo
			};
		}
	}

	private sealed class CreateGroupsLogEntry
	{
		public int Index;

		public string Name = "";

		public string Status = "";

		public string Detail = "";

		public string Time = "";

		public int Attempts;
	}

	private sealed class CreateGroupsRun
	{
		public string Status = "idle";

		public string Error = "";

		public string PauseReason = "";

		public int Total;

		public int Done;

		public int Success;

		public int Failed;

		public CreateGroupsOptions Options;

		public readonly List<CreateGroupsLogEntry> Log = new List<CreateGroupsLogEntry>();
	}

	private static string CreateGroupsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteCreateGroupsCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "create-groups.state":
			return new WebCommandResult { Data = new { state = CreateGroupsSnapshot() } };
		case "create-groups.connect":
			return ConnectCreateGroups();
		case "create-groups.start":
			return StartCreateGroups(payload);
		case "create-groups.stop":
			return StopCreateGroups();
		case "create-groups.clear":
			return ClearCreateGroups();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ConnectCreateGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = RequireCreateGroupsView();
				bool ready = await CreateGroupsTimeout(WPPHelper.isWaInited(view), 30, CreateGroupsText("Connecting to WhatsApp timed out.", "انتهت مهلة الاتصال بواتساب."));
				if (!ready)
				{
					throw new InvalidOperationException(CreateGroupsText("WhatsApp is not ready. Finish signing in and open a chat, then try again.", "واتساب غير جاهز. أكمل تسجيل الدخول وافتح محادثة ثم أعد المحاولة."));
				}
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(1000);
				}
				SetWebConnection("connected");
				return new
				{
					connected = true,
					state = CreateGroupsSnapshot()
				};
			}
		};
	}

	private WebCommandResult StartCreateGroups(JObject payload)
	{
		CreateGroupsOptions options = ReadCreateGroupsOptions(payload);
		WebView2 view = RequireCreateGroupsView();
		CancellationTokenSource cancel = new CancellationTokenSource();
		CreateGroupsRun run = new CreateGroupsRun
		{
			Status = "running",
			Total = options.Count,
			Options = options
		};
		lock (createGroupsLock)
		{
			if (createGroupsRun.Status == "running" || createGroupsRun.Status == "paused" || createGroupsRun.Status == "stopping")
			{
				throw new InvalidOperationException(CreateGroupsText("A run is already in progress. Stop it first.", "هناك عملية إنشاء قيد التنفيذ. أوقفها أولًا."));
			}
			createGroupsCancel?.Dispose();
			createGroupsCancel = cancel;
			createGroupsRun = run;
		}
		_ = Task.Run(() => RunCreateGroupsAsync(view, run, options, cancel.Token));
		return new WebCommandResult { Data = new { state = CreateGroupsSnapshot() } };
	}

	private WebCommandResult StopCreateGroups()
	{
		CancellationTokenSource cancel;
		lock (createGroupsLock)
		{
			if (createGroupsRun.Status == "stopping")
			{
				return new WebCommandResult { Data = new { state = CreateGroupsSnapshot() } };
			}
			if (createGroupsRun.Status != "running" && createGroupsRun.Status != "paused")
			{
				throw new InvalidOperationException(CreateGroupsText("There is no run to stop.", "لا توجد عملية لإيقافها."));
			}
			createGroupsRun.Status = "stopping";
			cancel = createGroupsCancel;
		}
		cancel?.Cancel();
		return new WebCommandResult { Data = new { state = CreateGroupsSnapshot() } };
	}

	private WebCommandResult ClearCreateGroups()
	{
		lock (createGroupsLock)
		{
			if (createGroupsRun.Status == "running" || createGroupsRun.Status == "paused" || createGroupsRun.Status == "stopping")
			{
				throw new InvalidOperationException(CreateGroupsText("Stop the current run before clearing the log.", "أوقف العملية الحالية قبل مسح السجل."));
			}
			createGroupsCancel?.Dispose();
			createGroupsCancel = null;
			createGroupsRun = new CreateGroupsRun();
		}
		return new WebCommandResult { Data = new { state = CreateGroupsSnapshot() } };
	}

	private async Task RunCreateGroupsAsync(WebView2 view, CreateGroupsRun run, CreateGroupsOptions options, CancellationToken token)
	{
		string status = "finished";
		string error = "";
		try
		{
			long number = options.Step;
			for (int index = 0; index < options.Count; index++)
			{
				token.ThrowIfCancellationRequested();
				view = await CreateGroupsWaitForConnectionAsync(view, run, token);
				string name = options.Before + number.ToString(CultureInfo.InvariantCulture) + options.After;
				number += options.Step;
				bool success = false;
				string detail = "";
				int attempts = 0;
				for (int attempt = 1; attempt <= 2 && !success; attempt++)
				{
					token.ThrowIfCancellationRequested();
					if (attempt > 1)
					{
						await Task.Delay(1500, token);
						view = await CreateGroupsWaitForConnectionAsync(view, run, token);
					}
					attempts = attempt;
					try
					{
						string result = await Task.Run(() => WPPHelper.CreateGroup(view, name, options.NumbersPerGroup));
						success = !string.IsNullOrEmpty(result) && result != "{}" && result != "null" && result.IndexOf("\"id\":", StringComparison.Ordinal) >= 0;
						if (success)
						{
							detail = "";
						}
						else
						{
							string attemptDetail = CreateGroupsShorten(result, 240);
							if (attemptDetail.Length > 0)
							{
								detail = attemptDetail;
							}
						}
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex)
					{
						detail = CreateGroupsShorten(ex.Message, 240);
						Utils.LogError("CreateGroups", ex);
					}
				}
				if (success && attempts > 1)
				{
					detail = CreateGroupsText("Succeeded on retry.", "نجح بعد إعادة المحاولة.");
				}
				else if (!success && attempts > 1 && detail.Length > 0)
				{
					detail = CreateGroupsText("Failed after retry: ", "فشل بعد إعادة المحاولة: ") + detail;
				}
				CreateGroupsAppendLog(run, index + 1, name, success, detail, attempts);
				token.ThrowIfCancellationRequested();
				if (index == options.Count - 1)
				{
					break;
				}
				int wait = CreateGroupsRandomSeconds(options.WaitFrom, options.WaitTo);
				if (wait > 0)
				{
					await Task.Delay(TimeSpan.FromSeconds(wait), token);
				}
				if ((index + 1) % options.PauseEvery == 0)
				{
					int pause = CreateGroupsRandomSeconds(options.PauseFrom, options.PauseTo);
					if (pause > 0)
					{
						await Task.Delay(TimeSpan.FromSeconds(pause), token);
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
			status = "stopped";
			error = CreateGroupsText("Stopped.", "تم الإيقاف.");
		}
		catch (Exception ex)
		{
			status = "failed";
			error = ex.Message;
			Utils.LogError("CreateGroups", ex);
		}
		finally
		{
			lock (createGroupsLock)
			{
				run.Status = status;
				run.Error = error;
				run.PauseReason = "";
				if (createGroupsRun == run)
				{
					createGroupsCancel = null;
				}
			}
		}
	}

	private async Task<WebView2> CreateGroupsWaitForConnectionAsync(WebView2 view, CreateGroupsRun run, CancellationToken token)
	{
		bool waiting = false;
		while (true)
		{
			token.ThrowIfCancellationRequested();
			view = CreateGroupsActiveView(view);
			if (CreateGroupsConnection() == "connected")
			{
				break;
			}
			if (!waiting)
			{
				waiting = true;
				lock (createGroupsLock)
				{
					if (run.Status == "running")
					{
						run.Status = "paused";
						run.PauseReason = CreateGroupsText("WhatsApp disconnected. The run is paused and continues automatically when WhatsApp reconnects. Press Stop to end it.", "انقطع اتصال واتساب. تم إيقاف العملية مؤقتًا وستُستأنف تلقائيًا عند إعادة الاتصال. اضغط إيقاف لإنهائها.");
					}
				}
			}
			await Task.Delay(2000, token);
		}
		if (waiting)
		{
			lock (createGroupsLock)
			{
				if (run.Status == "paused")
				{
					run.Status = "running";
					run.PauseReason = "";
				}
			}
		}
		return view;
	}

	private static WebView2 CreateGroupsActiveView(WebView2 fallback)
	{
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			if (browser != null && !browser.IsDisposed)
			{
				WebView2 active = Utils.GetActiveWebView(browser);
				if (active != null && !active.IsDisposed && active.CoreWebView2 != null)
				{
					return active;
				}
			}
		}
		catch (Exception)
		{
		}
		return fallback;
	}

	private void CreateGroupsAppendLog(CreateGroupsRun run, int index, string name, bool success, string detail, int attempts)
	{
		lock (createGroupsLock)
		{
			run.Done++;
			if (success)
			{
				run.Success++;
			}
			else
			{
				run.Failed++;
			}
			run.Log.Add(new CreateGroupsLogEntry
			{
				Index = index,
				Name = name,
				Status = success ? "success" : "failed",
				Detail = detail ?? "",
				Time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
				Attempts = attempts
			});
		}
	}

	private object CreateGroupsSnapshot()
	{
		lock (createGroupsLock)
		{
			CreateGroupsRun run = createGroupsRun;
			return new
			{
				status = run.Status,
				running = run.Status == "running" || run.Status == "paused" || run.Status == "stopping",
				paused = run.Status == "paused",
				stopping = run.Status == "stopping",
				connection = CreateGroupsConnection(),
				total = run.Total,
				done = run.Done,
				success = run.Success,
				failed = run.Failed,
				error = run.Error,
				pauseReason = run.PauseReason,
				options = run.Options == null ? null : run.Options.ToWeb(),
				log = run.Log.Select(entry => new
				{
					index = entry.Index,
					name = entry.Name,
					status = entry.Status,
					detail = entry.Detail,
					time = entry.Time,
					attempts = entry.Attempts
				}).ToList()
			};
		}
	}

	private CreateGroupsOptions ReadCreateGroupsOptions(JObject payload)
	{
		CreateGroupsOptions options = new CreateGroupsOptions();
		string before = payload.Value<string>("before") ?? "";
		if (before.Trim().Length == 0)
		{
			throw new InvalidOperationException(CreateGroupsText("Enter the text before the number.", "أدخل النص قبل الرقم."));
		}
		options.Before = before;
		options.Step = payload.Value<int?>("step") ?? 0;
		if (options.Step < 1 || options.Step > 1000000)
		{
			throw new InvalidOperationException(CreateGroupsText("Number step must be between 1 and 1000000.", "خطوة الرقم يجب أن تكون بين 1 و1000000."));
		}
		options.After = payload.Value<string>("after") ?? "";
		string numbers = CreateGroupsNormalizeDigits(payload.Value<string>("numbersPerGroup") ?? "");
		if (numbers.Trim().Length == 0)
		{
			throw new InvalidOperationException(CreateGroupsText("Enter the number to add to each group.", "أدخل الرقم المراد إضافته لكل مجموعة."));
		}
		options.NumbersPerGroup = numbers;
		options.Count = payload.Value<int?>("count") ?? 0;
		if (options.Count < 1 || options.Count > 10000)
		{
			throw new InvalidOperationException(CreateGroupsText("How many groups must be between 1 and 10000.", "عدد المجموعات يجب أن يكون بين 1 و10000."));
		}
		options.PauseEvery = CreateGroupsReadSeconds(payload, "pauseEvery", 10, 1);
		options.PauseFrom = CreateGroupsReadSeconds(payload, "pauseFrom", 10, 0);
		options.PauseTo = CreateGroupsReadSeconds(payload, "pauseTo", 20, 0);
		options.WaitFrom = CreateGroupsReadSeconds(payload, "waitFrom", 1, 0);
		options.WaitTo = CreateGroupsReadSeconds(payload, "waitTo", 10, 0);
		if (options.PauseTo < options.PauseFrom || options.WaitTo < options.WaitFrom)
		{
			throw new InvalidOperationException(CreateGroupsText("The end value must be greater than or equal to the start value.", "يجب أن تكون القيمة النهائية أكبر من أو تساوي قيمة البداية."));
		}
		CreateGroupsValidateName(options);
		return options;
	}

	private static int CreateGroupsReadSeconds(JObject payload, string name, int fallback, int min)
	{
		int value = payload.Value<int?>(name) ?? fallback;
		if (value < min || value > 86400)
		{
			throw new InvalidOperationException(CreateGroupsText("Waits and pauses must be whole numbers between 0 and 86400 seconds.", "يجب أن تكون فترات الانتظار والتوقف أرقامًا صحيحة بين 0 و86400 ثانية."));
		}
		return value;
	}

	private static void CreateGroupsValidateName(CreateGroupsOptions options)
	{
		string before = options.Before ?? "";
		string after = options.After ?? "";
		if (CreateGroupsHasControlChars(before) || CreateGroupsHasControlChars(after))
		{
			throw new InvalidOperationException(CreateGroupsText("The group name cannot contain line breaks or control characters.", "لا يمكن أن يحتوي اسم المجموعة على أسطر جديدة أو أحرف تحكم."));
		}
		long lastNumber = (long)options.Step * options.Count;
		string sample = before + lastNumber.ToString(CultureInfo.InvariantCulture) + after;
		if (sample.Trim().Length == 0)
		{
			throw new InvalidOperationException(CreateGroupsText("The generated group name is empty.", "اسم المجموعة الناتج فارغ."));
		}
		if (sample.Length > 100)
		{
			throw new InvalidOperationException(CreateGroupsText("Group names must be 100 characters or fewer. Shorten the text or the number step.", "يجب أن تكون أسماء المجموعات 100 حرف أو أقل. اختصر النص أو خطوة الرقم."));
		}
	}

	private static bool CreateGroupsHasControlChars(string value)
	{
		foreach (char c in value ?? "")
		{
			if (char.IsControl(c))
			{
				return true;
			}
		}
		return false;
	}

	private static string CreateGroupsNormalizeDigits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			if (c >= '\u0660' && c <= '\u0669')
			{
				builder.Append((char)('0' + (c - '\u0660')));
			}
			else if (c >= '\u06F0' && c <= '\u06F9')
			{
				builder.Append((char)('0' + (c - '\u06F0')));
			}
			else if (c == '\u200E' || c == '\u200F' || c == '\u061C' || (c >= '\u202A' && c <= '\u202E'))
			{
				continue;
			}
			else
			{
				builder.Append(c);
			}
		}
		return builder.ToString();
	}

	private WebView2 RequireCreateGroupsView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(CreateGroupsText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(CreateGroupsText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private string CreateGroupsConnection()
	{
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			if (browser == null || browser.IsDisposed)
			{
				return "disconnected";
			}
			WebView2 view = Utils.GetActiveWebView(browser);
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				return "connecting";
			}
			if (webConnection == "connected")
			{
				return "connected";
			}
			return webConnection == "qr" ? "qr" : "connecting";
		}
		catch (Exception)
		{
			return "disconnected";
		}
	}

	private static async Task<T> CreateGroupsTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}

	private static int CreateGroupsRandomSeconds(int min, int max)
	{
		if (max < min)
		{
			int swap = min;
			min = max;
			max = swap;
		}
		if (max == min)
		{
			return min;
		}
		lock (createGroupsRandom)
		{
			return createGroupsRandom.Next(min, max + 1);
		}
	}

	private static string CreateGroupsShorten(string value, int length)
	{
		string text = (value ?? "").Trim();
		if (text.Length <= length)
		{
			return text;
		}
		return text.Substring(0, length) + "…";
	}
}
