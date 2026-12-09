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
using HelloWhats.UI;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace HelloWhats;

public partial class WaSenderForm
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
		await webShell.InitializeAsync();
		RefreshWebConnection();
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
			state = BuildWebState()
		});
	}

	private void OnWebCommandReceived(object sender, string json)
	{
		string id = null;
		try
		{
			JObject message = JObject.Parse(json);
			id = message.Value<string>("id");
			string type = Convert.ToString(message["type"]);
			JObject payload = message["payload"] as JObject ?? new JObject();
			if (string.IsNullOrWhiteSpace(type))
			{
				return;
			}
			if (type == "ready")
			{
				Reply(id, new { state = BuildWebState() });
				RefreshWebConnection();
				return;
			}
			WebCommandResult result = ExecuteWebCommand(type, payload);
			if (result.Async != null)
			{
				_ = RunWebCommandAsync(id, result.Async, result.After);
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
			ReplyError(id, ex.Message);
		}
	}

	private async Task RunWebCommandAsync(string id, Func<Task<object>> work, Action after)
	{
		try
		{
			object data = await work();
			Reply(id, data ?? new { ok = true });
			if (after != null)
			{
				BeginInvoke(after);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WebBridge", ex);
			ReplyError(id, ex.Message);
		}
	}

	private WebCommandResult ExecuteWebCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "get-state":
			return new WebCommandResult { Data = new { state = BuildWebState() } };
		case "save-message":
			SaveWebMessage(payload);
			return new WebCommandResult { Data = new { ok = true } };
		case "import-contacts":
			return ImportWebRows(isGroups: false);
		case "import-groups":
			return ImportWebRows(isGroups: true);
		case "paste-contacts":
			return PasteWebContacts(payload);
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
			return new WebCommandResult { Data = new { ok = true }, After = PushWebState };
		case "delete-account":
			DeleteWebAccount(payload.Value<string>("sessionId") ?? "");
			return new WebCommandResult { Data = new { ok = true } };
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
				After = delegate { OpenTool(new ManageAccounts(), Strings.Accounts); }
			};
		case "open-settings":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate { OpenTool(new GeneralSettings(this), Strings.Setting); }
			};
		case "open-folder":
			OpenWebDataFolder();
			return new WebCommandResult { Data = new { ok = true } };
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
			ClickCampaignButton("materialButton1");
			return new WebCommandResult { Data = new { ok = true } };
		case "stop-campaign":
			ClickCampaignButton("materialButton2");
			return new WebCommandResult { Data = new { ok = true } };
		default:
			if (type.StartsWith("contacts-file-", StringComparison.Ordinal))
			{
				return ExecuteContactsFileCommand(type, payload);
			}
			if (type.StartsWith("maps-", StringComparison.Ordinal))
			{
				return ExecuteMapsCommand(type, payload);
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

	private void ReplyError(string id, string message)
	{
		if (webShell == null || string.IsNullOrEmpty(id))
		{
			return;
		}
		webShell.PostObject(new
		{
			type = "bridgeResponse",
			id = id,
			ok = false,
			error = message ?? "Something went wrong."
		});
	}

	private object BuildWebState()
	{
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
			connection = webConnection,
			connected = webConnection == "connected",
			counts = new
			{
				contacts = ContactRowCount(),
				groups = GroupRowCount()
			},
			contacts = ReadContactsForWeb(),
			groups = ReadGroupsForWeb(),
			messages = new
			{
				contacts = new[] { txtMsgOne.Text ?? "", txtMsgTwo.Text ?? "", txtMsgThree.Text ?? "", txtMsgFour.Text ?? "", txtMsgFive.Text ?? "" },
				groups = new[] { txtMsgOneGroup.Text ?? "", txtMsgTwoGroup.Text ?? "", txtMsgTHreeGroup.Text ?? "", txtMsgFourGroup.Text ?? "", txtMsgFiveGroup.Text ?? "" }
			},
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
			advanced = ReadAdvancedSettings(),
			tools = ToolsHub.CatalogForWeb()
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

	private WebCommandResult ImportWebRows(bool isGroups)
	{
		int before = isGroups ? GroupRowCount() : ContactRowCount();
		if (isGroups)
		{
			btnUploadExcelGroup_Click(this, EventArgs.Empty);
		}
		else
		{
			btnUploadExcel_Click(this, EventArgs.Empty);
		}
		int after = isGroups ? GroupRowCount() : ContactRowCount();
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult
		{
			Data = new
			{
				count = after,
				added = Math.Max(0, after - before)
			}
		};
	}

	private WebCommandResult ExportWebContacts()
	{
		if (ContactRowCount() == 0)
		{
			throw new InvalidOperationException("Add contacts before exporting.");
		}
		using SaveFileDialog dialog = new SaveFileDialog
		{
			Title = "Export contacts",
			Filter = "CSV file (*.csv)|*.csv",
			FileName = "yajes-contacts-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv",
			OverwritePrompt = true
		};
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
		JObject settings;
		try
		{
			settings = File.Exists(path) && new FileInfo(path).Length > 0
				? JObject.Parse(File.ReadAllText(path))
				: new JObject();
		}
		catch (Exception)
		{
			settings = new JObject();
		}
		settings["selectedLanguage"] = language;
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllText(path, settings.ToString(Formatting.Indented));
		Strings.ReloadLanguage(language);
		Strings.ApplyRTL(this);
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
		try
		{
			string path = Config.GetGeneralSettingsFilePath();
			if (File.Exists(path) && new FileInfo(path).Length > 0)
			{
				return JObject.Parse(File.ReadAllText(path));
			}
		}
		catch (Exception)
		{
		}
		return new JObject();
	}

	private object ReadAdvancedSettings()
	{
		JObject settings = ReadGeneralSettings();
		return new
		{
			disableLinkPreview = settings.Value<bool?>("disableLinkPreview") ?? true,
			filterNumbers = settings.Value<bool?>("filterNumbersBeforeSendingMessage") ?? true,
			mapsLayout = Math.Max(1, Math.Min(2, settings.Value<int?>("crowlingMethod") ?? 1)),
			scrollDelay = Math.Max(1, Math.Min(60, settings.Value<int?>("scollDelay") ?? 2)),
			browserType = settings.Value<int?>("browserType") ?? 2
		};
	}

	private object SaveAdvancedSettings(JObject payload)
	{
		string path = Config.GetGeneralSettingsFilePath();
		JObject settings = ReadGeneralSettings();
		settings["disableLinkPreview"] = payload.Value<bool?>("disableLinkPreview") ?? true;
		settings["filterNumbersBeforeSendingMessage"] = payload.Value<bool?>("filterNumbers") ?? true;
		settings["crowlingMethod"] = Clamp(payload.Value<int?>("mapsLayout") ?? 1, 1, 2);
		settings["scollDelay"] = Clamp(payload.Value<int?>("scrollDelay") ?? 2, 1, 60);
		settings["browserType"] = 2;
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllText(path, settings.ToString(Formatting.Indented));
		try
		{
			generalSettingsModel = Config.GetSettings() ?? generalSettingsModel;
		}
		catch (Exception)
		{
		}
		return new { ok = true };
	}

	private void OpenWebBrowser(string sessionId = "")
	{
		string effectiveSession = string.IsNullOrWhiteSpace(sessionId) ? ResolveDefaultSessionId() : sessionId;
		WaSenderBrowser existing = Utils.waSenderBrowser;
		if (existing != null && !existing.IsDisposed && string.Equals(webBrowserSession, effectiveSession, StringComparison.OrdinalIgnoreCase))
		{
			OpenTool(existing, Strings.Browser);
			return;
		}
		CloseWebBrowser();
		WaSenderBrowser browser = string.IsNullOrWhiteSpace(sessionId) ? new WaSenderBrowser() : new WaSenderBrowser(sessionId);
		webBrowserSession = effectiveSession;
		Utils.waSenderBrowser = browser;
		OpenTool(browser, Strings.Browser);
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
		WaSenderBrowser browser = Utils.waSenderBrowser;
		webBrowserSession = "";
		Utils.waSenderBrowser = null;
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
		DataTable table = new SqLiteBaseRepository().ReadData();
		foreach (DataRow row in table.Rows)
		{
			if (Convert.ToString(row["sesionID"]) == sessionId && Convert.ToString(row["isDefault"]) == "1")
			{
				throw new InvalidOperationException("The default account cannot be deleted.");
			}
		}
		new SqLiteBaseRepository().DeleteSession(sessionId);
		try
		{
			string profile = Path.Combine(Config.GetProfilesFolderPath(), sessionId);
			if (Directory.Exists(profile))
			{
				Directory.Delete(profile, recursive: true);
			}
		}
		catch (Exception)
		{
		}
		CloseWebBrowser();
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
			list.Add(new { phone = phone, name = name });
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
		WaSenderBrowser browser = Utils.waSenderBrowser;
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
		webConnection = next;
		bool isConnected = next == "connected";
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
