using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus.UI;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;
using WASender.enums;

namespace YajesPlus;

public partial class YajesForm
{
	private WebShell webShell;

	private string webConnection = "disconnected";

	private bool webConnectionBusy;

	private bool webRunningState;

	private bool webHooksAttached;

	private string webBrowserSession = "";

	private sealed class WebCommandResult
	{
		public object Data { get; set; }

		public Func<Task<object>> Async { get; set; }

		public Action After { get; set; }
	}

	private void AttachWebShell(WebShell shell)
	{
		webShell = shell;
		if (webHooksAttached)
		{
			return;
		}
		webHooksAttached = true;
		webShell.CommandReceived += OnWebCommandReceived;
	}

	private async void InitializeWebShell()
	{
		if (webShell == null)
		{
			return;
		}
		// 1.0.27: heartbeat on the window thread; a freeze is written to logs\ui-stalls.log with what was running.
		UiWatchdog.Start(this);
		await webShell.InitializeAsync();
		if (Edition.Store)
		{
			// Store edition: no WhatsApp Web connection to watch or restore.
			return;
		}
		RefreshWebConnection();
		// 1.0.17: connect WhatsApp in the background with the saved session, reconnect after sleep/network loss.
		StartAutoConnect();
	}

	/// <summary>1.0.30: the activation screen opened from the workspace (trial chip); the state is pushed again after
	/// it closes so the chip shows "Activated" or the days left.</summary>
	private void ShowLicenseActivation()
	{
		try
		{
			using ActivateOnline activation = new ActivateOnline();
			activation.ShowDialog(this);
		}
		catch (Exception ex)
		{
			Utils.LogError("License.Activation", ex);
		}
		PushWebState();
	}

	private void PushWebState()
	{
		if (webShell == null || !webShell.IsReady)
		{
			return;
		}
		webShell.PostObject(new
		{
			type = "state",
			state = BuildWebState(push: true)
		});
	}

	// 1.0.28 (perf): the contacts, groups and recent chats the page was last sent. A state push whose lists are the
	// same sends listsSame = true instead of the lists again (they are up to 2,000 rows each and most pushes are about
	// a connection, a campaign or a setting); "ready" and "get-state" always send them in full.
	private string webStateListsSent;

	private bool WebStateListsUnchanged(object contacts, object groups, object recentChats, bool push)
	{
		string lists;
		try
		{
			lists = JsonConvert.SerializeObject(new object[] { contacts, groups, recentChats });
		}
		catch (Exception)
		{
			webStateListsSent = null;
			return false;
		}
		bool same = push && webStateListsSent != null && string.Equals(lists, webStateListsSent, StringComparison.Ordinal);
		webStateListsSent = lists;
		return same;
	}

	private void OnWebCommandReceived(object sender, string json)
	{
		string id = null;
		string commandName = "bridge";
		UiWatchdog.Scope watch = UiWatchdog.Track("bridge:(parsing)");
		try
		{
			JObject message = JObject.Parse(json);
			id = message.Value<string>("id");
			string type = Convert.ToString(message["type"]);
			// 1.0.27: every bridge command is timed on the window thread (logs\ui-stalls.log when it takes 500 ms or more).
			watch.Dispose();
			commandName = "bridge:" + type;
			watch = UiWatchdog.Track(commandName);
			JObject payload = message["payload"] as JObject ?? new JObject();
			if (string.IsNullOrWhiteSpace(type))
			{
				return;
			}
			if (Edition.Store && type == "ready")
			{
				StoreReady(id, payload);
				return;
			}
			if (type == "ready")
			{
				StartupTrace.Mark("bridge ready start");
				object readyState = BuildWebState();
				StartupTrace.Mark("bridge ready state built");
				Reply(id, new { state = readyState });
				StartupTrace.Mark("bridge ready replied");
				RefreshWebConnection();
				return;
			}
			WebCommandResult result = ExecuteWebCommand(type, payload);
			if (result.Async != null)
			{
				_ = RunWebCommandAsync(id, result.Async, result.After, commandName);
				return;
			}
			Reply(id, result.Data ?? new { ok = true });
			if (result.After != null)
			{
				BeginInvoke(result.After);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WebBridge", ex);
			ReplyError(id, WebFriendlyError(ex), ex);
		}
		finally
		{
			watch.Dispose();
		}
	}

	private async Task RunWebCommandAsync(string id, Func<Task<object>> work, Action after, string commandName = "bridge:async")
	{
		try
		{
			object data = await work();
			// 1.0.27: the reply (JSON of the result) is timed on the window thread too.
			using (UiWatchdog.Track(commandName + ":reply"))
			{
				Reply(id, data ?? new { ok = true });
			}
			if (after != null)
			{
				BeginInvoke(after);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WebBridge", ex);
			ReplyError(id, WebFriendlyError(ex), ex);
		}
	}

	private static string WebFriendlyError(Exception ex)
	{
		if (ex is InvalidOperationException || ex is ArgumentException)
		{
			return ex.Message;
		}
		return Strings.IsRTL() ? "حدث خطأ ما. أعد المحاولة." : "Something went wrong. Please try again.";
	}

	private WebCommandResult ExecuteWebCommand(string type, JObject payload)
	{
		if (Edition.Store)
		{
			// Microsoft Store edition: only its own commands and a short list of safe shared ones (YajesForm.StoreEdition.cs).
			if (type.StartsWith("store.", StringComparison.Ordinal))
			{
				return ExecuteStoreCommand(type, payload);
			}
			if (!StoreAllows(type))
			{
				throw new InvalidOperationException(StoreNotInEdition());
			}
		}
#if !STORE_EDITION
		// 1.0.36: the full edition also sends the Store edition's two official ways (assisted send, WhatsApp Business
		// Cloud API) next to WhatsApp Web; see YajesForm.SendMethods.cs.
		if (type.StartsWith("store.", StringComparison.Ordinal))
		{
			return ExecuteFullOfficialCommand(type, payload);
		}
#endif
		switch (type)
		{
		case "get-state":
			return new WebCommandResult { Data = new { state = BuildWebState() } };
		case "updates.check":
			return UpdatesCheck();
		case "updates.install":
			return UpdatesInstall(payload ?? new JObject());
		case "save-message":
			SaveWebMessage(payload);
			return new WebCommandResult { Data = new { ok = true } };
		case "save-buttons":
			return SaveWebButtons(payload);
		case "import-contacts":
			return ImportWebRows(isGroups: false);
		case "import-groups":
			return ImportWebRows(isGroups: true);
		case "paste-contacts":
			return PasteWebContacts(payload);
		case "contact-update":
			return UpdateWebContact(payload);
		case "contact-delete":
			return DeleteWebContact(payload);
		case "group-members-list":
			return GroupMembersList(payload);
		case "group-members-extract":
			return GroupMembersExtract(payload);
		case "group-members-save":
			return GroupMembersSave(payload);
		case "download-template":
			btnDownloadSample_Click(this, EventArgs.Empty);
			return new WebCommandResult { Data = new { ok = true } };
		case "download-group-template":
			btnGroupDownloadExcel_Click(this, EventArgs.Empty);
			return new WebCommandResult { Data = new { ok = true } };
		case "export-contacts":
			return ExportWebContacts();
		case "clear-contacts":
			gridTargets.Rows.Clear();
			RefreshMainScreens();
			webRunningState = false;
			return new WebCommandResult { Data = new { count = ContactRowCount() } };
		case "clear-groups":
			gridTargetsGroup.Rows.Clear();
			RefreshMainScreens();
			webRunningState = false;
			return new WebCommandResult { Data = new { count = GroupRowCount() } };
		case "list-accounts":
			return new WebCommandResult { Data = new { accounts = ReadAccountsForWeb() } };
		case "set-default-account":
			SetDefaultWebAccount(payload.Value<string>("id") ?? "");
			return new WebCommandResult { Data = new { ok = true }, After = delegate { PushWebState(); PushAccountsEvent(); } };
		case "delete-account":
			DeleteWebAccount(payload.Value<string>("sessionId") ?? "");
			return new WebCommandResult { Data = new { ok = true }, After = PushAccountsEvent };
		case "add-account":
			return AddWebAccount(payload);
		case "account-save-proxy":
			return SaveWebAccountProxy(payload);
		case "open-account":
			string accountSession = payload.Value<string>("sessionId") ?? "";
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { OpenWebBrowser(accountSession); }
			};
		case "set-language":
			return new WebCommandResult { Data = SetWebLanguage(payload), After = PushWebState };
		case "save-pacing":
			return new WebCommandResult { Data = SaveWebPacing(payload), After = PushWebState };
		case "save-advanced":
			return new WebCommandResult { Data = SaveAdvancedSettings(payload), After = PushWebState };
		case "save-skip-sent":
			// 1.0.18: Settings > Sending / campaign More options "Skip numbers already sent" (Safety Center cooldown).
			SetSkipSent(payload.Value<bool?>("enabled") ?? true);
			return new WebCommandResult { Data = new { ok = true, skipSent = SkipSentEnabled(), skipSentDays = SkipSentDays() }, After = PushWebState };
		case "open-tool":
			string toolId = payload.Value<string>("id") ?? "";
			string toolTitle = payload.Value<string>("title") ?? "";
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate
				{
					OpenToolById(toolId);
					if (toolHost != null && toolHost.Visible && !string.IsNullOrWhiteSpace(toolTitle))
					{
						toolHost.SetTitle(toolTitle);
					}
				}
			};
		case "open-whatsapp":
			return new WebCommandResult { Data = new { ok = true }, After = delegate { OpenWebBrowser(); } };
		case "open-accounts":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { OpenWebPage("accounts"); }
			};
		case "open-settings":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { OpenWebPage("settings"); }
			};
		case "open-folder":
			OpenWebDataFolder();
			return new WebCommandResult { Data = new { ok = true } };
		case "license.activate":
			// 1.0.30: "Enter activation key" from the trial chip: the same activation screen as at start.
			return new WebCommandResult { Data = new { ok = true }, After = ShowLicenseActivation };
		case "window-minimize":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { WindowState = FormWindowState.Minimized; }
			};
		case "window-toggle-maximize":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; }
			};
		case "window-close":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { Close(); }
			};
		case "start-campaign":
			string audience = payload.Value<string>("audience") ?? "contacts";
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate
				{
					if (audience == "groups")
					{
						btnStartGroup_Click(this, EventArgs.Empty);
					}
					else
					{
						btnStart_Click(this, EventArgs.Empty);
					}
				}
			};
		case "pause-campaign":
			// 1.0.23: the old studio card buttons go through the real run controls (an error when nothing runs, the
			// answer says paused or resumed) instead of clicking hidden buttons and always answering "ok".
			return ExecuteCampaignRunCommand(activeRun != null && activeRun.PauseHeld ? "campaign-run.resume" : "campaign-run.pause", payload ?? new JObject());
		case "stop-campaign":
			return ExecuteCampaignRunCommand("campaign-run.stop", payload ?? new JObject());
		default:
			if (type.StartsWith("contacts-file-", StringComparison.Ordinal))
			{
				return ExecuteContactsFileCommand(type, payload);
			}
			if (type.StartsWith("maps-", StringComparison.Ordinal))
			{
				return ExecuteMapsCommand(type, payload);
			}
			if (type.StartsWith("accounts.", StringComparison.Ordinal))
			{
				return ExecuteAccountsCommand(type, payload);
			}
			if (type.StartsWith("send-queue.", StringComparison.Ordinal))
			{
				return ExecuteSendQueueCommand(type, payload);
			}
			if (type.StartsWith("blocklist.", StringComparison.Ordinal))
			{
				return ExecuteBlockListCommand(type, payload);
			}
			if (IsCampaignRunCommand(type))
			{
				return ExecuteCampaignRunCommand(type, payload);
			}
			if (IsToolCommand(type))
			{
				return ExecuteToolCommand(type, payload);
			}
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private void Reply(string id, object data)
	{
		if (webShell == null || string.IsNullOrEmpty(id))
		{
			return;
		}
		if (data == null)
		{
			data = new { ok = true };
		}
		webShell.PostObject(new
		{
			type = "bridgeResponse",
			id = id,
			ok = true,
			data = data
		});
	}

	private void ReplyError(string id, string message, Exception ex = null)
	{
		if (webShell == null || string.IsNullOrEmpty(id))
		{
			return;
		}
		// 1.0.24 (P1): a Google failure carries a code (google.not-connected / reconnect / permission / service-off /
		// not-configured) and the permission it needs; app.js shows a fix-it card for it instead of a dead-end toast.
		YajesPlus.Google.GoogleException google = ex as YajesPlus.Google.GoogleException ?? ex?.InnerException as YajesPlus.Google.GoogleException;
		string code = google == null ? "" : YajesPlus.Google.GoogleErrors.Code(google.Kind);
		webShell.PostObject(new
		{
			type = "bridgeResponse",
			id = id,
			ok = false,
			error = message ?? "Something went wrong.",
			code = code,
			scope = google != null && google.Kind == YajesPlus.Google.GoogleErrorKind.MissingPermission ? google.Detail : ""
		});
	}

	private object BuildWebState(bool push = false)
	{
		List<object> contactsForWeb = ReadContactsForWeb();
		List<object> groupsForWeb = ReadGroupsForWeb();
		List<object> recentForWeb = WhatsAppRecentChatsForWeb();
		bool listsSame = WebStateListsUnchanged(contactsForWeb, groupsForWeb, recentForWeb, push);
		string version = "1.0.0";
		try
		{
			version = new Version(Application.ProductVersion).ToString(3);
		}
		catch (Exception)
		{
		}
		string dataFolder = "";
		try
		{
			dataFolder = Path.GetDirectoryName(Config.GetGeneralSettingsFilePath()) ?? "";
		}
		catch (Exception)
		{
		}
		return new
		{
			language = Strings.IsRTL() ? "ar" : "en",
			version = version,
			webview = webShell != null ? webShell.RuntimeVersion : "",
			dataFolder = dataFolder,
			license = "",
			// 1.0.30: the device's free 3-day trial (days left, or ended) for the top bar chip.
			trial = TrialClock.ForWeb(),
			connection = webConnection,
			connected = webConnection == "connected",
			counts = new
			{
				contacts = ContactRowCount(),
				groups = GroupRowCount()
			},
			contacts = listsSame ? null : contactsForWeb,
			groups = listsSame ? null : groupsForWeb,
			recentChats = listsSame ? null : recentForWeb,
			listsSame = listsSame,
			messages = new
			{
				contacts = new[] { txtMsgOne.Text ?? "", txtMsgTwo.Text ?? "", txtMsgThree.Text ?? "", txtMsgFour.Text ?? "", txtMsgFive.Text ?? "" },
				groups = new[] { txtMsgOneGroup.Text ?? "", txtMsgTwoGroup.Text ?? "", txtMsgTHreeGroup.Text ?? "", txtMsgFourGroup.Text ?? "", txtMsgFiveGroup.Text ?? "" }
			},
			savedButtons = ReadSavedButtonsForWeb(),
			savedButtonMeta = ReadSavedButtonMetaForWeb(),
			campaign = CampaignWebState(),
			pacing = new
			{
				contacts = new
				{
					pauseAfter = ReadInt(txtdelayAfterMessages, 0),
					pauseEvery = Math.Max(1, ReadInt(txtdelayAfterMessages, 1)),
					pauseFrom = ReadInt(txtdelayAfterMessagesFrom, 0),
					pauseTo = ReadInt(txtdelayAfterMessagesTo, 0),
					waitFrom = ReadInt(txtdelayAfterEveryMessageFrom, 0),
					waitTo = ReadInt(txtdelayAfterEveryMessageTo, 0)
				},
				groups = new
				{
					pauseAfter = ReadInt(txtdelayAfterMessagesGroup, 0),
					pauseEvery = Math.Max(1, ReadInt(txtdelayAfterMessagesGroup, 1)),
					pauseFrom = ReadInt(txtdelayAfterMessagesFromGroup, 0),
					pauseTo = ReadInt(txtdelayAfterMessagesToGroup, 0),
					waitFrom = ReadInt(txtdelayAfterEveryMessageFromGroup, 0),
					waitTo = ReadInt(txtdelayAfterEveryMessageToGroup, 0)
				}
			},
			running = FindRunningCampaign() != null,
			interrupted = InterruptedForWeb(),
			advanced = ReadAdvancedSettings(),
			tools = ToolsHub.CatalogForWeb(),
			links = AppLinks.ForWeb()
		};
	}

	private void SaveWebMessage(JObject payload)
	{
		string audience = payload.Value<string>("audience") == "groups" ? "groups" : "contacts";
		int variant = Math.Max(0, Math.Min(4, payload.Value<int?>("variant") ?? 0));
		string text = payload.Value<string>("text") ?? "";
		MaterialSkin.Controls.MaterialMultiLineTextBox2[] boxes = audience == "groups"
			? new[] { txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup }
			: new[] { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive };
		boxes[variant].Text = text;
		RefreshMainScreens();
	}

	private WebCommandResult SaveWebButtons(JObject payload)
	{
		string audience = payload.Value<string>("audience") == "groups" ? "groups" : "contacts";
		int variant = Math.Max(0, Math.Min(4, payload.Value<int?>("variant") ?? 0));
		JArray items = payload["buttons"] as JArray ?? new JArray();
		List<ButtonHolderModel> target;
		if (audience == "groups")
		{
			target = variant == 0 ? buttonsModelList6 : variant == 1 ? buttonsModelList7 : variant == 2 ? buttonsModelList8 : variant == 3 ? buttonsModelList9 : buttonsModelList10;
		}
		else
		{
			target = variant == 0 ? buttonsModelList1 : variant == 1 ? buttonsModelList2 : variant == 2 ? buttonsModelList3 : variant == 3 ? buttonsModelList4 : buttonsModelList5;
		}
		ButtonHolderModel holder = new ButtonHolderModel
		{
			title = CapButtonMeta(payload.Value<string>("title")),
			footer = CapButtonMeta(payload.Value<string>("footer")),
			buttons = new List<ButtonsModel>()
		};
		foreach (JToken token in items)
		{
			JObject item = token as JObject;
			if (item == null)
			{
				continue;
			}
			string text = (item.Value<string>("text") ?? "").Trim();
			if (text.Length == 0)
			{
				continue;
			}
			if (text.Length > 60)
			{
				text = text.Substring(0, 60);
			}
			string type = (item.Value<string>("type") ?? "url").Trim().ToLowerInvariant();
			ButtonsModel button = new ButtonsModel
			{
				id = Guid.NewGuid().ToString("N"),
				text = text
			};
			if (type == "phone")
			{
				string phone = (item.Value<string>("phone") ?? "").Trim();
				if (phone.Length == 0)
				{
					continue;
				}
				// Same rules as the dialog (message-variables.js validatePhone): digits and one leading + only.
				phone = MessageSpin.CleanButtonPhone(phone, out string phoneError);
				if (phone.Length == 0)
				{
					throw new InvalidOperationException(Strings.IsRTL() ? "رقم زر الاتصال «" + text + "» غير صحيح. اكتب أرقامًا فقط مع + اختيارية في البداية (7 إلى 15 رقمًا)." : "The call button \"" + text + "\" needs a phone number: digits only, with an optional + at the start (7 to 15 digits).");
				}
				button.buttonTypeEnum = ButtonTypeEnum.PHONE_NUMBER;
				button.phoneNumber = phone;
			}
			else
			{
				string url = (item.Value<string>("url") ?? "").Trim();
				if (url.Length == 0)
				{
					continue;
				}
				url = MessageSpin.CleanButtonUrl(url, out string urlError);
				if (url.Length == 0)
				{
					throw new InvalidOperationException(Strings.IsRTL() ? "رابط الزر «" + text + "» غير صحيح. اكتب رابطًا كاملًا مثل https://example.com" : "The link button \"" + text + "\" needs a valid web address, like https://example.com");
				}
				button.buttonTypeEnum = ButtonTypeEnum.URL;
				button.url = url;
			}
			holder.buttons.Add(button);
			if (holder.buttons.Count >= 3)
			{
				break;
			}
		}
		// Cleared only now, so a rejected button leaves the saved ones as they were.
		target.Clear();
		if (holder.buttons.Count > 0)
		{
			target.Add(holder);
		}
		return new WebCommandResult
		{
			Data = new
			{
				ok = true,
				count = holder.buttons.Count
			}
		};
	}

	/// <summary>Title and footer of a button message: one line, at most 60 characters (WhatsApp's limit).</summary>
	private static string CapButtonMeta(string value)
	{
		string text = (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
		return text.Length > 60 ? text.Substring(0, 60).TrimEnd() : text;
	}

	/// <summary>Title and footer saved with each slot's buttons, keyed like savedButtons ("contacts:0").</summary>
	private Dictionary<string, object> ReadSavedButtonMetaForWeb()
	{
		Dictionary<string, object> result = new Dictionary<string, object>();
		List<ButtonHolderModel>[] contacts = { buttonsModelList1, buttonsModelList2, buttonsModelList3, buttonsModelList4, buttonsModelList5 };
		List<ButtonHolderModel>[] groups = { buttonsModelList6, buttonsModelList7, buttonsModelList8, buttonsModelList9, buttonsModelList10 };
		for (int variant = 0; variant < 5; variant++)
		{
			AddSavedButtonMeta(result, "contacts", variant, contacts[variant]);
			AddSavedButtonMeta(result, "groups", variant, groups[variant]);
		}
		return result;
	}

	private static void AddSavedButtonMeta(Dictionary<string, object> result, string audience, int variant, List<ButtonHolderModel> holders)
	{
		ButtonHolderModel holder = holders == null ? null : holders.FirstOrDefault(item => item != null && item.buttons != null && item.buttons.Count > 0);
		if (holder == null)
		{
			return;
		}
		string title = CapButtonMeta(holder.title);
		string footer = CapButtonMeta(holder.footer);
		if (title.Length > 0 || footer.Length > 0)
		{
			result[audience + ":" + variant] = new { title, footer };
		}
	}

	private Dictionary<string, object> ReadSavedButtonsForWeb()
	{
		Dictionary<string, object> result = new Dictionary<string, object>();
		AddSavedButtons(result, "contacts", 0, buttonsModelList1);
		AddSavedButtons(result, "contacts", 1, buttonsModelList2);
		AddSavedButtons(result, "contacts", 2, buttonsModelList3);
		AddSavedButtons(result, "contacts", 3, buttonsModelList4);
		AddSavedButtons(result, "contacts", 4, buttonsModelList5);
		AddSavedButtons(result, "groups", 0, buttonsModelList6);
		AddSavedButtons(result, "groups", 1, buttonsModelList7);
		AddSavedButtons(result, "groups", 2, buttonsModelList8);
		AddSavedButtons(result, "groups", 3, buttonsModelList9);
		AddSavedButtons(result, "groups", 4, buttonsModelList10);
		return result;
	}

	private static void AddSavedButtons(Dictionary<string, object> result, string audience, int variant, List<ButtonHolderModel> holders)
	{
		ButtonHolderModel holder = holders == null ? null : holders.FirstOrDefault(item => item != null && item.buttons != null && item.buttons.Count > 0);
		if (holder == null)
		{
			return;
		}
		List<object> buttons = new List<object>();
		foreach (ButtonsModel button in holder.buttons)
		{
			if (buttons.Count >= 3)
			{
				break;
			}
			if (button == null)
			{
				continue;
			}
			string text = (button.text ?? "").Trim();
			if (text.Length == 0)
			{
				continue;
			}
			if (button.buttonTypeEnum == ButtonTypeEnum.PHONE_NUMBER)
			{
				string phone = (button.phoneNumber ?? "").Trim();
				if (phone.Length > 0)
				{
					buttons.Add(new { text, type = "phone", phone });
				}
			}
			else
			{
				string url = (button.url ?? "").Trim();
				if (url.Length > 0)
				{
					buttons.Add(new { text, type = "url", url });
				}
			}
		}
		if (buttons.Count > 0)
		{
			result[audience + ":" + variant] = buttons;
		}
	}

	private WebCommandResult ImportWebRows(bool isGroups)
	{
		// Any file type, one dialog, results shown in the page (YajesForm.FileImport.cs).
		return isGroups ? ImportWebGroupsFile() : ImportWebContactsFile();
	}

	private WebCommandResult ExportWebContacts()
	{
		if (ContactRowCount() == 0)
		{
			throw new InvalidOperationException("Add contacts before exporting.");
		}
		using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = "Export contacts",
			Filter = "CSV file (*.csv)|*.csv",
			FileName = "yajes-contacts-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv",
			OverwritePrompt = true
		});
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return new WebCommandResult { Data = new { cancelled = true, path = "" } };
		}
		using StreamWriter writer = new StreamWriter(dialog.FileName, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		string[] headers = gridTargets.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText ?? "").ToArray();
		writer.WriteLine(string.Join(",", headers.Select(CsvEscape)));
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string[] cells = row.Cells.Cast<DataGridViewCell>().Select(cell => Convert.ToString(cell.Value) ?? "").ToArray();
			if (cells.All(string.IsNullOrWhiteSpace))
			{
				continue;
			}
			writer.WriteLine(string.Join(",", cells.Select(CsvEscape)));
		}
		return new WebCommandResult { Data = new { path = dialog.FileName } };
	}

	private static string CsvEscape(string value)
	{
		string text = value ?? "";
		if (text.Contains(",") || text.Contains("\"") || text.Contains("\r") || text.Contains("\n"))
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}

	private object SetWebLanguage(JObject payload)
	{
		string language = payload.Value<string>("language") == "ar" ? "Arabic" : "English";
		string path = Config.GetGeneralSettingsFilePath();
		JObject settings = ReadGeneralSettings();
		if (settings == null)
		{
			throw new InvalidOperationException("The settings file could not be read, so the save was stopped. The damaged file was backed up.");
		}
		settings["selectedLanguage"] = language;
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		Utils.WriteAllTextAtomic(path, settings.ToString(Formatting.Indented));
		Strings.ReloadLanguage(language);
		// No Strings.ApplyRTL(this) here: changing RightToLeft/RightToLeftLayout on the main window recreates its
		// handle, which hid the window and reloaded the workspace. The web page switches direction by itself; the
		// main window's own layout direction follows the language at the next start.
		Text = Strings.AppTitle;
		if (toolHost != null)
		{
			toolHost.RightToLeft = Strings.IsRTL() ? RightToLeft.Yes : RightToLeft.No;
			toolHost.CloseCurrent();
		}
		RefreshMainScreens();
		return new { language = Strings.IsRTL() ? "ar" : "en" };
	}

	private object SaveWebPacing(JObject payload)
	{
		string audience = payload.Value<string>("audience") == "groups" ? "groups" : "contacts";
		int pauseEvery = Clamp(payload.Value<int?>("pauseEvery") ?? 1, 1, 86400);
		int pauseFrom = Clamp(payload.Value<int?>("pauseFrom") ?? 0, 0, 86400);
		int pauseTo = Clamp(payload.Value<int?>("pauseTo") ?? 0, 0, 86400);
		int waitFrom = Clamp(payload.Value<int?>("waitFrom") ?? 0, 0, 86400);
		int waitTo = Clamp(payload.Value<int?>("waitTo") ?? 0, 0, 86400);
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}
		if (waitTo < waitFrom)
		{
			waitTo = waitFrom;
		}
		if (audience == "groups")
		{
			txtdelayAfterMessagesGroup.Text = pauseEvery.ToString();
			txtdelayAfterMessagesFromGroup.Text = pauseFrom.ToString();
			txtdelayAfterMessagesToGroup.Text = pauseTo.ToString();
			txtdelayAfterEveryMessageFromGroup.Text = waitFrom.ToString();
			txtdelayAfterEveryMessageToGroup.Text = waitTo.ToString();
		}
		else
		{
			txtdelayAfterMessages.Text = pauseEvery.ToString();
			txtdelayAfterMessagesFrom.Text = pauseFrom.ToString();
			txtdelayAfterMessagesTo.Text = pauseTo.ToString();
			txtdelayAfterEveryMessageFrom.Text = waitFrom.ToString();
			txtdelayAfterEveryMessageTo.Text = waitTo.ToString();
		}
		return new { ok = true };
	}

	private static int Clamp(int value, int min, int max)
	{
		return Math.Max(min, Math.Min(max, value));
	}

	private JObject ReadGeneralSettings()
	{
		string path = Config.GetGeneralSettingsFilePath();
		try
		{
			if (!File.Exists(path) || new FileInfo(path).Length == 0)
			{
				return new JObject();
			}
			return JObject.Parse(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			Utils.LogError("WebBridge.ReadGeneralSettings", ex);
			try
			{
				if (File.Exists(path))
				{
					File.Move(path, path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
				}
			}
			catch (Exception backupEx)
			{
				Utils.LogError("WebBridge.ReadGeneralSettings.Backup", backupEx);
			}
			return null;
		}
	}

	private object ReadAdvancedSettings()
	{
		JObject settings = ReadGeneralSettings() ?? new JObject();
		return new
		{
			disableLinkPreview = settings.Value<bool?>("disableLinkPreview") ?? true,
			filterNumbers = settings.Value<bool?>("filterNumbersBeforeSendingMessage") ?? true,
			mapsLayout = Math.Max(1, Math.Min(2, settings.Value<int?>("crowlingMethod") ?? 1)),
			scrollDelay = Math.Max(1, Math.Min(60, settings.Value<int?>("scollDelay") ?? 2)),
			browserType = settings.Value<int?>("browserType") ?? 2,
			countryCode = settings.Value<string>("countryCode") ?? "966",
			autoPrefixLocalNumbers = settings.Value<bool?>("autoPrefixLocalNumbers") ?? true,
			skipSent = SkipSentEnabled(),
			skipSentDays = SkipSentDays(),
			// 1.0.19: "typing…" before each message (off unless the user turns it on).
			typingIndicator = settings.Value<bool?>("typingIndicator") ?? false
		};
	}

	private object SaveAdvancedSettings(JObject payload)
	{
		string path = Config.GetGeneralSettingsFilePath();
		JObject settings = ReadGeneralSettings();
		if (settings == null)
		{
			throw new InvalidOperationException("The settings file could not be read, so the save was stopped. The damaged file was backed up.");
		}
		settings["disableLinkPreview"] = payload.Value<bool?>("disableLinkPreview") ?? true;
		settings["filterNumbersBeforeSendingMessage"] = payload.Value<bool?>("filterNumbers") ?? true;
		settings["crowlingMethod"] = Clamp(payload.Value<int?>("mapsLayout") ?? 1, 1, 2);
		settings["scollDelay"] = Clamp(payload.Value<int?>("scrollDelay") ?? 2, 1, 60);
		settings["browserType"] = 2;
		string countryCode = new string((payload.Value<string>("countryCode") ?? "966").Where(char.IsDigit).ToArray());
		settings["countryCode"] = countryCode.Length >= 1 && countryCode.Length <= 4 ? countryCode : "966";
		settings["autoPrefixLocalNumbers"] = payload.Value<bool?>("autoPrefixLocalNumbers") ?? true;
		if (payload["typingIndicator"] != null && payload["typingIndicator"].Type == JTokenType.Boolean)
		{
			// Only when the page sends it, so an older page never turns it off or on by accident.
			settings["typingIndicator"] = payload.Value<bool>("typingIndicator");
		}
		PhoneRules.Invalidate();
		SendTyping.Invalidate();
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		Utils.WriteAllTextAtomic(path, settings.ToString(Formatting.Indented));
		try
		{
			generalSettingsModel = Config.GetSettings() ?? generalSettingsModel;
		}
		catch (Exception)
		{
		}
		return new { ok = true };
	}

	private static readonly Dictionary<string, YajesBrowser> webAccountBrowsers = new Dictionary<string, YajesBrowser>(StringComparer.OrdinalIgnoreCase);

	private static readonly List<string> webAccountBrowserOrder = new List<string>();

	/// <summary>Shows one account's WhatsApp page inside the main window (the default account when none is given).
	/// 1.0.23: every account lives in the accounts container (WhatsAppAccounts); this selects its tab instead of opening
	/// a separate window, so the other accounts stay connected.</summary>
	private void OpenWebBrowser(string sessionId = "")
	{
		string effectiveSession = string.IsNullOrWhiteSpace(sessionId) ? ResolveDefaultSessionId() : sessionId;
		InitAccountsRegistry();
		WhatsAppAccounts.Sync();
		webBrowserSession = effectiveSession;
		WhatsAppAccounts.Show(WhatsAppAccounts.IdForSession(effectiveSession));
	}

	private bool accountsRegistryHooked;

	/// <summary>1.0.23: connects the account registry to the main window (where its hidden window lives, how it is shown,
	/// and the live "accounts" event for the pages).</summary>
	private void InitAccountsRegistry()
	{
		HookWhatsAppSession();
		if (accountsRegistryHooked)
		{
			return;
		}
		accountsRegistryHooked = true;
		WhatsAppAccounts.Park = browser => toolHost != null && toolHost.Park(browser);
		WhatsAppAccounts.Present = browser => OpenTool(browser, Strings.Browser);
		WhatsAppAccounts.Changed += PushAccountsEvent;
	}

	/// <summary>Used by the campaign runs: the registry is hooked and its window exists (accounts not yet started are
	/// started by the run that needs them).</summary>
	internal void EnsureAccountsRegistry()
	{
		GeneralSettingsModelSafe(out int browserType);
		if (browserType != 2)
		{
			return;
		}
		InitAccountsRegistry();
		WhatsAppAccounts.Start(connectSaved: false);
	}

	private DateTime accountsPushedAt = DateTime.MinValue;

	/// <summary>Sends every account with its live status to the Web UI ("accounts" event; pages refresh their lists).</summary>
	private void PushAccountsEvent()
	{
		if (webShell == null || !webShell.IsReady || IsDisposed)
		{
			return;
		}
		try
		{
			accountsPushedAt = DateTime.UtcNow;
			webShell.PostObject(new { type = "accounts", accounts = AccountsSnapshotForWeb(), use = AccountUseSnapshot() });
		}
		catch (Exception ex)
		{
			Utils.LogError("Accounts.Push", ex);
		}
		// The single connection dot (primary account) follows too.
		RefreshWebConnection();
	}

	internal List<object> AccountsSnapshotForWeb()
	{
		return WhatsAppAccounts.Snapshot(SendGuardAccountRemaining, SendGuardAccountSentToday);
	}

	/// <summary>1.0.23 bridge: "accounts.state" (every account and its live status), "accounts.connect" (start one),
	/// "accounts.connect-all", "accounts.show" (show its WhatsApp page, for the QR code), "accounts.check" (look again
	/// now).</summary>
	private WebCommandResult ExecuteAccountsCommand(string type, JObject payload)
	{
		InitAccountsRegistry();
		string id = payload?.Value<string>("id") ?? "";
		if (id.Length == 0 && !string.IsNullOrEmpty(payload?.Value<string>("sessionId")))
		{
			WhatsAppAccounts.Sync();
			id = WhatsAppAccounts.IdForSession(payload.Value<string>("sessionId"));
		}
		switch (type)
		{
		case "accounts.state":
			if (WhatsAppAccounts.Container == null)
			{
				// Not started yet (very first look, or WhatsApp is set to the old Chrome mode): the saved accounts with
				// their saved-session status, nothing assumed connected.
				WhatsAppAccounts.Sync();
			}
			return new WebCommandResult { Data = new { accounts = AccountsSnapshotForWeb(), dailyCap = SendGuardDailyCap(), use = AccountUseSnapshot() } };
		case "accounts.use-for":
		{
			string kind = payload?.Value<string>("kind") ?? "";
			AccountUseSet(kind, id);
			return new WebCommandResult { Data = new { ok = true, use = AccountUseSnapshot() }, After = PushAccountsEvent };
		}
		case "accounts.connect":
			RequireAccount(id);
			return new WebCommandResult { Data = new { ok = true }, After = delegate { WhatsAppAccounts.Connect(id); } };
		case "accounts.connect-all":
			return new WebCommandResult { Data = new { ok = true }, After = WhatsAppAccounts.ConnectAll };
		case "accounts.show":
			RequireAccount(id);
			return new WebCommandResult { Data = new { ok = true }, After = delegate { WhatsAppAccounts.Show(id); } };
		case "accounts.check":
			RequireAccount(id);
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = async delegate
				{
					await WhatsAppAccounts.CheckNowAsync(id);
					PushAccountsEvent();
				}
			};
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static void RequireAccount(string id)
	{
		WhatsAppAccounts.Sync();
		if (string.IsNullOrEmpty(id) || WhatsAppAccounts.StateOf(id) == null)
		{
			throw new InvalidOperationException(Strings.IsRTL() ? "هذا الحساب لم يعد موجودًا." : "That account no longer exists.");
		}
	}

	private static List<YajesBrowser> WebAccountBrowsersSnapshot()
	{
		List<YajesBrowser> list = new List<YajesBrowser>();
		lock (webAccountBrowsers)
		{
			foreach (YajesBrowser browser in webAccountBrowsers.Values)
			{
				if (browser != null && !browser.IsDisposed && !list.Contains(browser))
				{
					list.Add(browser);
				}
			}
		}
		YajesBrowser active = Utils.waSenderBrowser;
		if (active != null && !active.IsDisposed && !list.Contains(active))
		{
			list.Add(active);
		}
		return list;
	}

	private string ResolveDefaultSessionId()
	{
		try
		{
			System.Data.DataTable table = new SqLiteBaseRepository().ReadData(getOnlyDefault: true);
			if (table.Rows.Count > 0)
			{
				return Convert.ToString(table.Rows[0]["sesionID"]) ?? "";
			}
		}
		catch (Exception)
		{
		}
		return "";
	}

	private void CloseWebBrowser()
	{
		if (WhatsAppAccounts.Container != null)
		{
			// 1.0.23: the accounts container is never closed (every account stays connected); just leave its page.
			webBrowserSession = "";
			if (toolHost != null && toolHost.Current is YajesBrowser shown && WhatsAppAccounts.IsContainer(shown))
			{
				toolHost.CloseCurrent();
			}
			WhatsAppAccounts.Sync();
			return;
		}
		YajesBrowser browser = Utils.waSenderBrowser;
		string closing = webBrowserSession;
		webBrowserSession = "";
		Utils.waSenderBrowser = null;
		lock (webAccountBrowsers)
		{
			if (!string.IsNullOrEmpty(closing))
			{
				webAccountBrowsers.Remove(closing);
				webAccountBrowserOrder.Remove(closing);
			}
		}
		if (browser == null)
		{
			return;
		}
		try
		{
			browser.Close();
		}
		catch (Exception)
		{
		}
		try
		{
			browser.Dispose();
		}
		catch (Exception)
		{
		}
	}

	private void SetDefaultWebAccount(string accountId)
	{
		if (string.IsNullOrWhiteSpace(accountId))
		{
			throw new InvalidOperationException("Choose an account first.");
		}
		new SqLiteBaseRepository().setPrimaryAccount(accountId);
		CloseWebBrowser();
	}

	private void DeleteWebAccount(string sessionId)
	{
		if (string.IsNullOrWhiteSpace(sessionId))
		{
			throw new InvalidOperationException("Choose an account first.");
		}
		if (Path.IsPathRooted(sessionId) || sessionId.IndexOfAny(new char[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) >= 0 || sessionId.Contains(".."))
		{
			throw new InvalidOperationException("That account no longer exists.");
		}
		string profilePath = Path.Combine(Config.GetProfilesFolderPath(), sessionId);
		string profilesRoot = Path.GetFullPath(Config.GetProfilesFolderPath()) + Path.DirectorySeparatorChar;
		if (!Path.GetFullPath(profilePath).StartsWith(profilesRoot, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("That account no longer exists.");
		}
		DataTable table = new SqLiteBaseRepository().ReadData();
		foreach (DataRow row in table.Rows)
		{
			if (Convert.ToString(row["sesionID"]) == sessionId && Convert.ToString(row["isDefault"]) == "1")
			{
				throw new InvalidOperationException("The default account cannot be deleted.");
			}
		}
		new SqLiteBaseRepository().DeleteSession(sessionId);
		// 1.0.23: closes the deleted account's WhatsApp view in the accounts container (its tab goes away).
		WhatsAppAccounts.Sync();
		YajesBrowser target = null;
		lock (webAccountBrowsers)
		{
			webAccountBrowsers.TryGetValue(sessionId, out target);
			webAccountBrowsers.Remove(sessionId);
			webAccountBrowserOrder.Remove(sessionId);
		}
		if (target != null && ReferenceEquals(Utils.waSenderBrowser, target))
		{
			CloseWebBrowser();
		}
		else if (target != null && !target.IsDisposed)
		{
			try
			{
				target.Close();
			}
			catch (Exception)
			{
			}
			try
			{
				target.Dispose();
			}
			catch (Exception)
			{
			}
		}
		DeleteProfileFolderLater(profilePath);
	}

	private void OpenWebDataFolder()
	{
		string folder = Path.GetDirectoryName(Config.GetGeneralSettingsFilePath()) ?? "";
		if (!Directory.Exists(folder))
		{
			throw new DirectoryNotFoundException("The workspace data folder was not found.");
		}
		Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
	}

	private WebCommandResult AddWebAccount(JObject payload)
	{
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (name.Length == 0)
		{
			throw new InvalidOperationException("Enter an account name.");
		}
		if (name.Length > 20)
		{
			name = name.Substring(0, 20).Trim();
		}
		SqLiteBaseRepository repository = new SqLiteBaseRepository();
		if (repository.ReadDataExists(name).Rows.Count > 0)
		{
			throw new InvalidOperationException("An account with this name already exists.");
		}
		bool first = repository.ReadData().Rows.Count == 0;
		string sessionId = Guid.NewGuid().ToString("N");
		repository.AddSession(name, sessionId, first);
		return new WebCommandResult
		{
			Data = new { ok = true, sessionId },
			After = delegate
			{
				// 1.0.23: the new account gets its own tab in the accounts container and its QR code is shown.
				OpenWebBrowser(sessionId);
				PushWebState();
				PushAccountsEvent();
			}
		};
	}

	private WebCommandResult SaveWebAccountProxy(JObject payload)
	{
		string sessionId = (payload.Value<string>("sessionId") ?? "").Trim();
		if (sessionId.Length == 0)
		{
			throw new InvalidOperationException("That account no longer exists.");
		}
		string server = (payload.Value<string>("server") ?? "").Trim();
		string port = (payload.Value<string>("port") ?? "").Trim();
		string user = payload.Value<string>("user") ?? "";
		string password = payload.Value<string>("password") ?? "";
		bool enabled = payload.Value<bool?>("enabled") ?? false;
		if (enabled && (server.Length == 0 || port.Length == 0))
		{
			throw new InvalidOperationException("Enter the proxy server and port.");
		}
		DataTable existing = new SqLiteBaseRepository().getSessionById(sessionId);
		if (existing.Rows.Count > 0)
		{
			if (user.Length == 0)
			{
				user = Convert.ToString(existing.Rows[0]["Proxy_UserName"]);
			}
			if (password.Length == 0)
			{
				password = Convert.ToString(existing.Rows[0]["Proxy_Password"]);
			}
		}
		int result = new SqLiteBaseRepository().setProxyDetails(sessionId, server, port, user, Utils.ProtectSecret(password), enabled ? 1 : 0);
		return new WebCommandResult { Data = new { ok = result > 0 }, After = PushWebState };
	}

	private List<object> ReadAccountsForWeb()
	{
		List<object> list = new List<object>();
		DataTable table = new SqLiteBaseRepository().ReadData();
		foreach (DataRow row in table.Rows)
		{
			bool isDefault = Convert.ToString(row["isDefault"]) == "1";
			bool proxyEnabled = Convert.ToString(row["Proxy_Enabled"]) == "1";
			string proxy = "";
			if (proxyEnabled)
			{
				proxy = Convert.ToString(row["Proxy_Server"]) + ":" + Convert.ToString(row["Proxy_Port"]);
			}
			list.Add(new
			{
				id = Convert.ToString(row["ID"]),
				sessionId = Convert.ToString(row["sesionID"]),
				name = Convert.ToString(row["sessionName"]),
				isDefault = isDefault,
				proxy = proxy
			});
		}
		return list;
	}

	private WebCommandResult UpdateWebContact(JObject payload)
	{
		int rowIndex = payload.Value<int?>("rowIndex") ?? -1;
		if (rowIndex < 0 || rowIndex >= gridTargets.Rows.Count || gridTargets.Rows[rowIndex].IsNewRow)
		{
			throw new InvalidOperationException("That contact is no longer in the list.");
		}
		string phone = (payload.Value<string>("phone") ?? "").Trim();
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (phone.Length == 0)
		{
			throw new InvalidOperationException("Enter a phone number.");
		}
		if (name.Length > 120)
		{
			name = name.Substring(0, 120);
		}
		DataGridViewRow row = gridTargets.Rows[rowIndex];
		row.Cells[0].Value = phone;
		if (gridTargets.Columns.Count > 1)
		{
			row.Cells[1].Value = name;
		}
		RefreshMainScreens();
		return new WebCommandResult { Data = new { ok = true, count = ContactRowCount() }, After = PushWebState };
	}

	private WebCommandResult DeleteWebContact(JObject payload)
	{
		int rowIndex = payload.Value<int?>("rowIndex") ?? -1;
		if (rowIndex < 0 || rowIndex >= gridTargets.Rows.Count || gridTargets.Rows[rowIndex].IsNewRow)
		{
			throw new InvalidOperationException("That contact is no longer in the list.");
		}
		gridTargets.Rows.RemoveAt(rowIndex);
		RefreshMainScreens();
		return new WebCommandResult { Data = new { ok = true, count = ContactRowCount() }, After = PushWebState };
	}

	private List<object> ReadContactsForWeb()
	{
		List<object> list = new List<object>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string phone = Convert.ToString(row.Cells[0].Value);
			string name = Convert.ToString(row.Cells[1].Value);
			if (string.IsNullOrWhiteSpace(phone) && string.IsNullOrWhiteSpace(name))
			{
				continue;
			}
			list.Add(new { phone = phone, name = name, rowIndex = row.Index });
			if (list.Count >= 2000)
			{
				break;
			}
		}
		return list;
	}

	private List<object> ReadGroupsForWeb()
	{
		List<object> list = new List<object>();
		foreach (DataGridViewRow row in gridTargetsGroup.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string name = Convert.ToString(row.Cells[0].Value);
			string groupId = Convert.ToString(row.Cells[1].Value);
			if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(groupId))
			{
				continue;
			}
			bool? canSend = null;
			string canSendText = Convert.ToString(row.Cells[2].Value);
			if (bool.TryParse(canSendText, out bool parsed))
			{
				canSend = parsed;
			}
			list.Add(new
			{
				name = name,
				groupId = groupId,
				canSend = canSend
			});
			if (list.Count >= 2000)
			{
				break;
			}
		}
		return list;
	}

	private int ContactRowCount()
	{
		int count = 0;
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			if (row.Cells[0].Value == null && row.Cells[1].Value == null)
			{
				continue;
			}
			count++;
		}
		return count;
	}

	private int GroupRowCount()
	{
		int count = 0;
		foreach (DataGridViewRow row in gridTargetsGroup.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			if (row.Cells[0].Value == null && row.Cells[1].Value == null)
			{
				continue;
			}
			count++;
		}
		return count;
	}

	private static int ReadInt(TextBoxBase box, int fallback)
	{
		if (box == null || !int.TryParse((box.Text ?? "").Trim(), out int value))
		{
			return fallback;
		}
		return Math.Max(0, Math.Min(86400, value));
	}

	private void RefreshWebConnection()
	{
		if (webShell == null || !webShell.IsReady || webConnectionBusy)
		{
			return;
		}
		HookWhatsAppSession();
		YajesBrowser browser = WhatsAppSession.Find();
		if (browser == null || browser.IsDisposed)
		{
			SetWebConnection("disconnected");
		}
		else
		{
			WebView2 view = null;
			try
			{
				view = Utils.GetActiveWebView(browser);
			}
			catch (Exception)
			{
			}
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				SetWebConnection("connecting");
			}
			else
			{
				webConnectionBusy = true;
				_ = ProbeWebConnection(view);
			}
		}
		bool running = FindRunningCampaign() != null;
		if (running != webRunningState)
		{
			webRunningState = running;
			PushWebState();
		}
	}

	/// <summary>Lets WhatsAppSession see the window inside the main window and the per-account windows.</summary>
	private void HookWhatsAppSession()
	{
		if (WhatsAppSession.HostBrowser == null)
		{
			WhatsAppSession.HostBrowser = () => toolHost != null ? toolHost.LiveBrowser : null;
		}
		if (WhatsAppSession.KnownBrowsers == null)
		{
			WhatsAppSession.KnownBrowsers = WebAccountBrowsersSnapshot;
		}
	}

	private static YajesBrowser FindOpenBrowser()
	{
		foreach (Form form in Application.OpenForms)
		{
			if (form is YajesBrowser browser && !browser.IsDisposed)
			{
				return browser;
			}
		}
		return null;
	}

	private async Task ProbeWebConnection(WebView2 view)
	{
		try
		{
			string script = "(function(){try{" +
				"if(document.body&&document.body.contains(document.getElementById('side')))return 'connected';" +
				"if(document.querySelector('#pane-side')||document.querySelector('[data-testid=\"chat-list\"]')||document.querySelector('[aria-label=\"Chat list\"]'))return 'connected';" +
				"if(document.querySelector('canvas[aria-label*=\"Scan\"]')||document.querySelector('canvas[aria-label*=\"scan\"]')||document.querySelector('div[data-testid=\"qrcode\"]')||document.querySelector('[data-ref]'))return 'qr';" +
				"if(document.querySelector('#app')||document.querySelector('div#initial_startup'))return 'connecting';" +
				"return 'connecting';}catch(e){return 'connecting';}})()";
			string raw = await view.ExecuteScriptAsync(script);
			string result = raw;
			try
			{
				result = JsonConvert.DeserializeObject<string>(raw) ?? raw;
			}
			catch (Exception)
			{
			}
			result = (result ?? "").Trim().ToLowerInvariant();
			if (result != "connected" && result != "qr")
			{
				result = "connecting";
			}
			SetWebConnection(result);
		}
		catch (Exception)
		{
			SetWebConnection("connecting");
		}
		finally
		{
			webConnectionBusy = false;
		}
	}

	private void SetWebConnection(string connection)
	{
		string next = connection == "connected" || connection == "qr" ? connection : (connection == "connecting" ? "connecting" : "disconnected");
		if (next == webConnection)
		{
			return;
		}
		string previous = webConnection;
		webConnection = next;
		bool isConnected = next == "connected";
		if (isConnected)
		{
			WhatsAppSession.EndHandover();
		}
		// No toast when the app itself swapped the WhatsApp window for a campaign, or while a campaign is getting
		// WhatsApp ready (its run page already shows that).
		bool intentional = WhatsAppSession.InHandover || (ActiveRunningCampaign() is ICampaignRunEngine running && running.Connection == WASender.enums.InitStatusEnum.Initialising);
		if (previous == "connected" && !isConnected && !intentional)
		{
			try
			{
				ToastHost host = ToastHost.Current;
				if (host != null && !host.IsDisposed)
				{
					host.Show(Strings.IsRTL() ? "انقطع اتصال واتساب. افتح الحساب لإعادة الاتصال." : "WhatsApp disconnected. Open the account to reconnect.", YajesPlus.Alerts.Alert.enmType.Warning);
				}
			}
			catch (Exception)
			{
			}
		}
		if (navRail != null)
		{
			navRail.SetConnected(isConnected);
		}
		if (toolsHub != null)
		{
			toolsHub.SetConnected(isConnected);
		}
		PushWebState();
	}
}
