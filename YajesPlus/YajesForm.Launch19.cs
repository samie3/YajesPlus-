using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;
using YajesPlus.Contacts;

namespace YajesPlus;

/// <summary>
/// 1.0.19: the review before a campaign starts (who is sent to, who is skipped and why, how long it takes), "Send a
/// test to me" (the rendered message to the connected account's own number) and the getting-started checklist state.
/// The review counts follow the sending loop: opted out (block list) and repeated numbers are skipped by the run; a
/// number that cannot be a phone number is left out before the run starts (DropUnusableTargets).
/// </summary>
public partial class YajesForm
{
	private static readonly bool reviewCommandsRegistered = RegisterToolCommands("review.", (form, type, payload) => form.ExecuteReviewCommand(type, payload));

	private static readonly bool testSendCommandsRegistered = RegisterToolCommands("testsend.", (form, type, payload) => form.ExecuteTestSendCommand(type, payload));

	private static readonly bool getStartedCommandsRegistered = RegisterToolCommands("getstarted.", (form, type, payload) => form.ExecuteGetStartedCommand(type, payload));

	private bool testSendBusy;

	private static string Launch19Text(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	// ----- Review ------------------------------------------------------------------------------------

	private WebCommandResult ExecuteReviewCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "review.campaign":
			return new WebCommandResult { Data = ReviewCampaign(payload ?? new JObject()) };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>A phone number with a usable digit count, or a WhatsApp id ("...@lid", "...@c.us").</summary>
	internal static bool UsableTarget(string target)
	{
		string text = (target ?? "").Trim();
		if (text.Length == 0)
		{
			return false;
		}
		if (text.IndexOf('@') > 0)
		{
			return true;
		}
		// 1.0.27: a linked id kept as "lid:..." or its digits saved as a "+number" (1.0.26 and older) is not a phone number.
		if (YajesPlus.Contacts.WaJid.IsLid(text) || YajesPlus.Contacts.WaJid.LooksLikeLidDigits(text))
		{
			return false;
		}
		int digits = PhoneNormalizer.Digits(text).Length;
		return digits >= PhoneNormalizer.MinDigits && digits <= PhoneNormalizer.MaxDigits;
	}

	/// <summary>Leaves out numbers that cannot be phone numbers, so the run never tries them. Returns how many.</summary>
	private static int DropUnusableTargets(WASenderSingleTransModel model)
	{
		if (model?.contactList == null)
		{
			return 0;
		}
		int before = model.contactList.Count;
		model.contactList = model.contactList.Where(contact => contact != null && UsableTarget(contact.number)).ToList();
		int dropped = before - model.contactList.Count;
		if (dropped > 0 && model.contactList.Count == 0)
		{
			throw new InvalidOperationException(Launch19Text("None of the chosen numbers is a valid phone number.", "لا يوجد رقم هاتف صحيح بين الأرقام المختارة."));
		}
		return dropped;
	}

	private static string DigitsKey(string number)
	{
		return (number ?? "").Replace("+", "").Replace(" ", "").Replace("-", "");
	}

	private object ReviewCampaign(JObject payload)
	{
		bool groups = PayloadAudience(payload) == "groups";
		bool firstOnly = payload.Value<bool?>("firstMessageOnly") ?? false;
		bool rotate = payload.Value<bool?>("rotate") ?? true;
		bool paused = SendGuardIsPaused();
		List<MesageModel> messages;
		int total = 0;
		int sendable = 0;
		int optedOut = 0;
		int duplicate = 0;
		int invalid = 0;
		int recent = 0;
		ContactModel sample = null;
		string sampleGroup = "";
		if (!groups)
		{
			WASenderSingleTransModel model = BuildSingleCampaignModel(null);
			ApplyContactAudience(model, payload);
			messages = model.messages ?? new List<MesageModel>();
			// 1.0.28: block list + opt-out list, matched the way the send loop matches them (RunSingle).
			YajesPlus.Contacts.SendExclusions blocked = SendExclusionsCurrent();
			RunOnce once = new RunOnce();
			foreach (ContactModel contact in model.contactList ?? new List<ContactModel>())
			{
				if (contact == null)
				{
					continue;
				}
				total++;
				if (!UsableTarget(contact.number))
				{
					invalid++;
				}
				else if (blocked.Excludes(contact.number))
				{
					optedOut++;
				}
				else if (!once.Add(contact.number))
				{
					duplicate++;
				}
				else if (!paused && SendGuardIsBlocked(contact.number))
				{
					recent++;
				}
				else
				{
					sendable++;
					sample = sample ?? contact;
				}
			}
		}
		else
		{
			WASenderGroupTransModel model = BuildGroupCampaignModel(null);
			ApplyGroupAudience(model, payload);
			messages = model.messages ?? new List<MesageModel>();
			RunOnce once = new RunOnce();
			foreach (GroupModel group in model.groupList ?? new List<GroupModel>())
			{
				if (group == null)
				{
					continue;
				}
				total++;
				if (!once.Add(string.IsNullOrEmpty(group.GroupId) ? group.Name : group.GroupId))
				{
					duplicate++;
					continue;
				}
				sendable++;
				if (sampleGroup.Length == 0)
				{
					sampleGroup = group.Name ?? "";
				}
			}
		}
		List<MesageModel> filled = messages.Where(item => item != null).ToList();
		if (firstOnly && filled.Count > 1)
		{
			filled = filled.Take(1).ToList();
		}
		int perRecipient = filled.Count >= 2 && rotate ? 1 : Math.Max(1, filled.Count);
		SendingPace pace = CurrentSendingPace();
		double wait = (pace.WaitFrom + pace.WaitTo) / 2.0 + 4.0;
		double pause = (pace.PauseFrom + pace.PauseTo) / 2.0;
		int sends = sendable * perRecipient;
		int pauses = pace.PauseEvery > 0 && sends > 0 ? (sends - 1) / pace.PauseEvery : 0;
		long estimate = (long)Math.Round(sends * wait + pauses * pause);
		MesageModel first = filled.FirstOrDefault();
		object preview = null;
		if (first != null)
		{
			string text = first.longMessage ?? "";
			try
			{
				text = sample != null
					? ProjectCommon.ReplaceKeyMarker(text, sample.parameterModelList, string.IsNullOrWhiteSpace(sample.name) ? null : sample.name, sample.number)
					: ProjectCommon.ReplaceKeyMarker(text);
				if (first.buttons != null && first.buttons.Count() > 0)
				{
					text = ButtonFallback.Compose(text, first.buttons[0]);
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("Review.Preview", ex);
			}
			preview = new
			{
				text,
				to = sample != null ? (string.IsNullOrWhiteSpace(sample.name) ? sample.number : sample.name) : sampleGroup,
				files = (first.files ?? new List<FilesModel>()).Where(file => file != null && !string.IsNullOrWhiteSpace(file.filePath)).Select(file => new
				{
					name = Path.GetFileName(file.filePath),
					kind = TestFileKind(file)
				}).ToList(),
				polls = (first.polls ?? new List<PollModel>()).Count(poll => poll != null)
			};
		}
		return new
		{
			audience = groups ? "groups" : "contacts",
			total,
			sendable,
			skipped = new { optedOut, duplicate, invalid, recent },
			paused,
			messages = filled.Count,
			perRecipient,
			estimateSeconds = estimate,
			pace = PaceView(pace),
			accounts = ReviewAccountNames(payload),
			preview
		};
	}

	private static List<string> ReviewAccountNames(JObject payload)
	{
		HashSet<string> chosen = new HashSet<string>((payload["accounts"] as JArray)?.Select(item => Convert.ToString(item) ?? "") ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
		List<string> names = new List<string>();
		try
		{
			foreach (System.Data.DataRow row in CampaignAccountRows())
			{
				string id = Convert.ToString(row["sesionID"]);
				bool primary = Convert.ToString(row["isDefault"]) == "1";
				if (chosen.Count > 0 ? chosen.Contains(id) : primary)
				{
					names.Add(Convert.ToString(row["sessionName"]) ?? "");
				}
			}
			if (names.Count == 0 && chosen.Count == 0)
			{
				System.Data.DataRow first = CampaignAccountRows().FirstOrDefault();
				if (first != null)
				{
					names.Add(Convert.ToString(first["sessionName"]) ?? "");
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Review.Accounts", ex);
		}
		return names;
	}

	// ----- Send a test to me -------------------------------------------------------------------------

	private WebCommandResult ExecuteTestSendCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "testsend.send":
		{
			JObject request = payload ?? new JObject();
			return new WebCommandResult { Async = () => TestSendAsync(request) };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static MesageModel PickMessage(List<MesageModel> messages, int variant)
	{
		if (messages == null)
		{
			return null;
		}
		if (variant >= 0 && variant < messages.Count && messages[variant] != null)
		{
			return messages[variant];
		}
		return messages.FirstOrDefault(item => item != null);
	}

	private static string TestFileKind(FilesModel file)
	{
		string extension = (Path.GetExtension(file.filePath) ?? "").ToLowerInvariant();
		if (file.type == StaticMethods.audio || extension == ".ogg" || extension == ".mp3" || extension == ".m4a" || extension == ".wav")
		{
			return "audio";
		}
		if (extension == ".mp4" || extension == ".mov" || extension == ".3gp")
		{
			return "video";
		}
		if (extension == ".jpg" || extension == ".jpeg" || extension == ".png" || extension == ".gif" || extension == ".webp" || extension == ".bmp")
		{
			return "image";
		}
		return "document";
	}

	private async Task<object> TestSendAsync(JObject payload)
	{
		if (testSendBusy)
		{
			throw new InvalidOperationException(Launch19Text("A test is already being sent.", "يجري إرسال تجربة الآن."));
		}
		testSendBusy = true;
		try
		{
			bool groups = PayloadAudience(payload) == "groups";
			int variant = Math.Max(0, Math.Min(4, payload.Value<int?>("variant") ?? 0));
			MesageModel message;
			ContactModel sample = null;
			if (!groups)
			{
				WASenderSingleTransModel model = BuildSingleCampaignModel(null);
				try
				{
					ApplyContactAudience(model, payload);
				}
				catch (InvalidOperationException)
				{
					// No audience chosen yet: the test still goes out, with the variables of the first contact.
				}
				message = PickMessage(model.messages, variant);
				sample = (model.contactList ?? new List<ContactModel>()).FirstOrDefault(contact => contact != null && UsableTarget(contact.number));
			}
			else
			{
				message = PickMessage(BuildGroupCampaignModel(null).messages, variant);
			}
			if (message == null)
			{
				throw new InvalidOperationException(Launch19Text("Write your message or add an attachment first.", "اكتب رسالتك أو أضف مرفقًا أولًا."));
			}
			WebView2 view = InboxResolveView();
			if (view == null)
			{
				throw new InvalidOperationException(Launch19Text("Connect WhatsApp first.", "اربط واتساب أولًا."));
			}
			WaJs.Readiness ready = await WaJs.EnsureDetailedAsync(view, 15000);
			if (!ready.Ready)
			{
				throw new InvalidOperationException(Launch19Text("WhatsApp is not ready yet. Try again in a moment.", "واتساب غير جاهز بعد. حاول بعد لحظات."));
			}
			string own = "";
			try
			{
				own = InboxNormalizeNumber(await WPPHelper.getMyUserId(view));
			}
			catch (Exception ex)
			{
				Utils.LogError("TestSend.Own", ex);
			}
			if (string.IsNullOrEmpty(own))
			{
				throw new InvalidOperationException(Launch19Text("Your WhatsApp number could not be read. Check that WhatsApp is connected.", "تعذرت قراءة رقم واتساب الخاص بك. تأكد من أن واتساب متصل."));
			}
			string sampleName = sample != null && !string.IsNullOrWhiteSpace(sample.name) ? sample.name : null;
			string sampleNumber = sample != null ? sample.number : own;
			List<ParameterModel> parameters = sample?.parameterModelList;
			string text = ProjectCommon.ReplaceKeyMarker(message.longMessage ?? "", parameters, sampleName, sampleNumber);
			if (message.buttons != null && message.buttons.Count() > 0)
			{
				text = ButtonFallback.Compose(text, message.buttons[0]);
			}
			GeneralSettingsModel general = Config.GetSettings();
			bool linkPreview = general == null || !general.disableLinkPreview;
			int sent = 0;
			int skippedParts = 0;
			async Task Handle(Task<WaJsResult.Send> sending)
			{
				WaJsResult.Send result = await sending;
				if (result.State == WaJsResult.SendState.Sent)
				{
					sent++;
					return;
				}
				SendDiagnostics.Write("test", "test send -> " + result.State + (string.IsNullOrEmpty(result.Why) ? "" : " (" + result.Why + ")"));
				if (result.State == WaJsResult.SendState.FailedWhileSending)
				{
					throw new InvalidOperationException(Launch19Text("WhatsApp did not confirm the test. Check your own chat before sending it again.", "لم يؤكد واتساب إرسال التجربة. راجع محادثتك مع نفسك قبل الإرسال مرة أخرى."));
				}
				throw new InvalidOperationException(Launch19Text("The test could not be sent. Check the WhatsApp connection and try again.", "تعذر إرسال التجربة. تحقق من اتصال واتساب وحاول مرة أخرى."));
			}
			bool textInCaption = false;
			foreach (FilesModel source in MessageVariables.CloneFiles(message.files))
			{
				if (source == null || string.IsNullOrWhiteSpace(source.filePath))
				{
					continue;
				}
				bool media = source.type == StaticMethods.media || source.type == null || source.type == "" || source.type == StaticMethods.audio;
				if (!media || !File.Exists(source.filePath))
				{
					skippedParts++;
					continue;
				}
				string kind = TestFileKind(source);
				string extension = (Path.GetExtension(source.filePath) ?? "").ToLowerInvariant();
				bool ptt = extension == ".ogg";
				string mime = ptt ? "audio/ogg" : (extension == ".mp4" ? "video/mp4" : MimeMapping.GetMimeMapping(source.filePath));
				string caption = source.attachWithMainMessage ? text : (source.Caption != null ? ProjectCommon.ReplaceKeyMarker(source.Caption, parameters, sampleName, sampleNumber) : "");
				if (source.attachWithMainMessage && !ptt)
				{
					textInCaption = true;
				}
				string dataUrl = "data:" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(source.filePath));
				await Handle(WaJs.SendFileAsync(view, own, dataUrl, kind, ptt ? "" : caption, Path.GetFileName(source.filePath), ptt ? "audio/ogg; codecs=opus" : mime, ptt));
				if (ptt && !string.IsNullOrEmpty(caption) && !source.attachWithMainMessage)
				{
					await Handle(WaJs.SendTextAsync(view, own, caption, linkPreview));
				}
				await Task.Delay(800);
			}
			if (!textInCaption && !string.IsNullOrWhiteSpace(text))
			{
				await Handle(WaJs.SendTextAsync(view, own, text, linkPreview));
			}
			foreach (PollModel poll in message.polls ?? new List<PollModel>())
			{
				if (poll == null)
				{
					continue;
				}
				await Task.Delay(600);
				await Handle(WaJs.SendPollAsync(view, own, poll.PollName, (poll.Options ?? new List<string>()).ToArray(), poll.selectableCount));
			}
			if (sent == 0)
			{
				throw new InvalidOperationException(Launch19Text("There is nothing in this message that can be sent as a test.", "لا يوجد في هذه الرسالة ما يمكن إرساله كتجربة."));
			}
			GetStartedSave(state => state["testSentAt"] = DateTime.Now.ToString("o"));
			return new
			{
				sent,
				skippedParts,
				to = own.Length > 4 ? "…" + own.Substring(own.Length - 4) : own,
				sample = sample != null ? (sampleName ?? sample.number ?? "") : ""
			};
		}
		finally
		{
			testSendBusy = false;
		}
	}

	// ----- Getting started ---------------------------------------------------------------------------

	private static string GetStartedPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "getting-started.json");
	}

	private static JObject GetStartedLoad()
	{
		try
		{
			string path = GetStartedPath();
			if (File.Exists(path))
			{
				return JObject.Parse(File.ReadAllText(path)) ?? new JObject();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("GetStarted.Load", ex);
		}
		return new JObject();
	}

	private static void GetStartedSave(Action<JObject> change)
	{
		try
		{
			JObject state = GetStartedLoad();
			change(state);
			Utils.WriteAllTextAtomic(GetStartedPath(), state.ToString(Formatting.None));
		}
		catch (Exception ex)
		{
			Utils.LogError("GetStarted.Save", ex);
		}
	}

	private WebCommandResult ExecuteGetStartedCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "getstarted.state":
		{
			JObject state = GetStartedLoad();
			int templates = 0;
			try
			{
				templates = TemplatesLoadStore().Count;
			}
			catch (Exception ex)
			{
				Utils.LogError("GetStarted.Templates", ex);
			}
			return new WebCommandResult
			{
				Data = new
				{
					templates,
					testSent = state.Value<string>("testSentAt") != null,
					hidden = state.Value<bool?>("hidden") == true
				}
			};
		}
		case "getstarted.hide":
		{
			bool hidden = payload?.Value<bool?>("hidden") ?? true;
			GetStartedSave(state => state["hidden"] = hidden);
			return new WebCommandResult { Data = new { hidden } };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}
}
