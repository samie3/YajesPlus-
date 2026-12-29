using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FluentValidation.Results;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;
using YajesPlus.Validators;

namespace YajesPlus;

/// <summary>
/// Composer attachments, the launch panel on the Campaigns page and the sending pace. The launch panel builds
/// the campaign here and opens the run view directly; the old launcher windows are gone.
/// </summary>
public partial class YajesForm
{
	private static readonly bool campaignCommandsRegistered = RegisterToolCommands("campaign.", (form, type, payload) => form.ExecuteCampaignCommand(type, payload));

	private bool sendingPaceApplied;

	private static string CampaignText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteCampaignCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "campaign.attach":
			return CampaignAttach(payload);
		case "campaign.attachment-caption":
			return CampaignAttachmentCaption(payload);
		case "campaign.attachment-remove":
			return CampaignAttachmentRemove(payload);
		case "campaign.launch-info":
			return CampaignLaunchInfo(payload);
		case "campaign.start":
			return CampaignStart(payload);
		case "campaign.pace":
			return new WebCommandResult { Data = new { pace = PaceView(CurrentSendingPace()) } };
		case "campaign.pace-save":
			return CampaignPaceSave(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>Extra state for the composer and Campaigns page, sent with every state push.</summary>
	private object CampaignWebState()
	{
		SendingPace pace = CurrentSendingPace();
		if (!sendingPaceApplied)
		{
			sendingPaceApplied = true;
			ApplyPaceToForm(pace);
		}
		Dictionary<string, object> attachments = new Dictionary<string, object>();
		foreach (string audienceName in new[] { "contacts", "groups" })
		{
			for (int index = 0; index < 5; index++)
			{
				List<object> files = AttachmentsView(AttachmentGrid(audienceName, index));
				if (files.Count > 0)
				{
					attachments[audienceName + ":" + index] = files;
				}
			}
		}
		return new
		{
			attachments,
			pace = PaceView(pace)
		};
	}

	// ----- Attachments -------------------------------------------------------------------------------

	private DataGridView AttachmentGrid(string audienceName, int index)
	{
		index = Math.Max(0, Math.Min(4, index));
		DataGridView[] grids = audienceName == "groups"
			? new[] { dataGridView6, dataGridView7, dataGridView8, dataGridView9, dataGridView10 }
			: new[] { dataGridView1, dataGridView2, dataGridView3, dataGridView4, dataGridView5 };
		return grids[index];
	}

	private static string PayloadAudience(JObject payload)
	{
		return payload.Value<string>("audience") == "groups" ? "groups" : "contacts";
	}

	private static int PayloadVariant(JObject payload)
	{
		return Math.Max(0, Math.Min(4, payload.Value<int?>("variant") ?? 0));
	}

	private static List<object> AttachmentsView(DataGridView grid)
	{
		List<object> list = new List<object>();
		foreach (DataGridViewRow row in grid.Rows)
		{
			if (row.IsNewRow || !(row.Tag is FilesModel file) || string.IsNullOrWhiteSpace(file.filePath))
			{
				continue;
			}
			long size = 0;
			bool exists = false;
			try
			{
				FileInfo info = new FileInfo(file.filePath);
				exists = info.Exists;
				size = exists ? info.Length : 0;
			}
			catch (Exception)
			{
			}
			list.Add(new
			{
				id = file.Id ?? "",
				name = Path.GetFileName(file.filePath),
				kind = CampaignAttachments.DisplayKind(file.filePath, file.type),
				caption = file.Caption ?? "",
				captionAllowed = CampaignAttachments.SupportsCaption(file),
				size,
				exists,
				type = (Path.GetExtension(file.filePath) ?? "").TrimStart('.').ToUpperInvariant(),
				thumb = exists ? AttachmentThumbnails.For(file.filePath, CampaignAttachments.DisplayKind(file.filePath, file.type)) : ""
			});
		}
		return list;
	}

	private WebCommandResult CampaignAttach(JObject payload)
	{
		string audienceName = PayloadAudience(payload);
		int index = PayloadVariant(payload);
		string kind = CampaignAttachments.NormalizeKind(payload.Value<string>("kind"));
		DataGridView grid = AttachmentGrid(audienceName, index);
		using (OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog()))
		{
			dialog.Title = CampaignText("Attach a file", "إرفاق ملف");
			dialog.Filter = CampaignAttachments.Filter(kind, Strings.IsRTL());
			dialog.Multiselect = true;
			dialog.RestoreDirectory = true;
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, attachments = AttachmentsView(grid) } };
			}
			List<string> large = new List<string>();
			foreach (string path in dialog.FileNames)
			{
				if (!File.Exists(path))
				{
					continue;
				}
				if (new FileInfo(path).Length > 16L * 1024 * 1024)
				{
					large.Add(Path.GetFileName(path));
				}
				FilesModel file = CampaignAttachments.Create(path, kind, audienceName == "groups");
				int rowIndex = grid.Rows.Add(Utils.getatachmenttype(file.type), path, "");
				grid.Rows[rowIndex].Tag = file;
			}
			return new WebCommandResult
			{
				Data = new
				{
					attachments = AttachmentsView(grid),
					warning = large.Count == 0 ? "" : CampaignText("Files over 16 MB may not reach WhatsApp: ", "الملفات الأكبر من 16 ميجابايت قد لا تصل عبر واتساب: ") + string.Join(", ", large)
				}
			};
		}
	}

	private static DataGridViewRow FindAttachmentRow(DataGridView grid, string id)
	{
		foreach (DataGridViewRow row in grid.Rows)
		{
			if (!row.IsNewRow && row.Tag is FilesModel file && string.Equals(file.Id, id, StringComparison.Ordinal))
			{
				return row;
			}
		}
		throw new InvalidOperationException(CampaignText("That attachment was already removed.", "تمت إزالة هذا المرفق مسبقًا."));
	}

	private WebCommandResult CampaignAttachmentCaption(JObject payload)
	{
		DataGridView grid = AttachmentGrid(PayloadAudience(payload), PayloadVariant(payload));
		DataGridViewRow row = FindAttachmentRow(grid, payload.Value<string>("id") ?? "");
		FilesModel file = (FilesModel)row.Tag;
		string caption = (payload.Value<string>("caption") ?? "").Replace("\r\n", "\n");
		if (caption.Length > 1024)
		{
			caption = caption.Substring(0, 1024);
		}
		file.Caption = CampaignAttachments.SupportsCaption(file) ? caption : "";
		if (row.Cells.Count > 2)
		{
			row.Cells[2].Value = file.Caption;
		}
		return new WebCommandResult { Data = new { ok = true } };
	}

	private WebCommandResult CampaignAttachmentRemove(JObject payload)
	{
		DataGridView grid = AttachmentGrid(PayloadAudience(payload), PayloadVariant(payload));
		DataGridViewRow row = FindAttachmentRow(grid, payload.Value<string>("id") ?? "");
		grid.Rows.Remove(row);
		return new WebCommandResult { Data = new { attachments = AttachmentsView(grid) } };
	}

	// ----- Building the campaign ---------------------------------------------------------------------

	private WASenderSingleTransModel BuildSingleCampaignModel(WASenderSingleTransModel model)
	{
		model = model ?? new WASenderSingleTransModel();
		model.contactList = new List<ContactModel>();
		for (int i = 0; i < gridTargets.Rows.Count; i++)
		{
			DataGridViewRow row = gridTargets.Rows[i];
			if (row.IsNewRow || (row.Cells[0].Value == null && (row.Cells.Count < 2 || row.Cells[1].Value == null)))
			{
				continue;
			}
			ContactModel contact = new ContactModel
			{
				number = Convert.ToString(row.Cells[0].Value) ?? "",
				name = row.Cells.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "") : "",
				sendStatusModel = new SendStatusModel { isDone = false },
				parameterModelList = new List<ParameterModel>()
			};
			for (int column = 1; column < gridTargets.ColumnCount; column++)
			{
				object value = row.Cells[column].Value;
				if (value == null)
				{
					continue;
				}
				contact.parameterModelList.Add(new ParameterModel
				{
					ParameterName = gridTargets.Columns[column].HeaderText,
					ParameterValue = Convert.ToString(value)
				});
			}
			contact.validationFailures = new ContactModelValidator().Validate(contact).Errors;
			model.contactList.Add(contact);
		}
		model.settings = CurrentSendingPace().ToSettings();
		model.settings.validationFailures = new SingleSettingModelValidator().Validate(model.settings).Errors;
		model.messages = new List<MesageModel>
		{
			CheckAndSendtoMessageModel(txtMsgOne, dataGridView1, pollModelList1, buttonsModelList1),
			CheckAndSendtoMessageModel(txtMsgTwo, dataGridView2, pollModelList2, buttonsModelList2),
			CheckAndSendtoMessageModel(txtMsgThree, dataGridView3, pollModelList3, buttonsModelList3),
			CheckAndSendtoMessageModel(txtMsgFour, dataGridView4, pollModelList4, buttonsModelList4),
			CheckAndSendtoMessageModel(txtMsgFive, dataGridView5, pollModelList5, buttonsModelList5)
		};
		foreach (MesageModel message in model.messages)
		{
			if (message != null)
			{
				// 1.0.28: the stop line ("للإيقاف أرسل: إلغاء" / "To stop these messages, reply STOP"), Settings > Sending, on by
				// default. Added to the copy that is sent (the editor keeps the text as written) and never twice.
				if (!string.IsNullOrWhiteSpace(message.longMessage))
				{
					message.longMessage = ComplianceMessage(message.longMessage);
				}
				message.validationFailures = new MesageModelValidator().Validate(message).Errors;
			}
		}
		model.validationFailures = new WASenderSingleTransModelValidator().Validate(model).Errors;
		return model;
	}

	private WASenderGroupTransModel BuildGroupCampaignModel(WASenderGroupTransModel model)
	{
		model = model ?? new WASenderGroupTransModel();
		model.groupList = new List<GroupModel>();
		for (int i = 0; i < gridTargetsGroup.Rows.Count; i++)
		{
			DataGridViewRow row = gridTargetsGroup.Rows[i];
			if (row.IsNewRow || row.Cells[0].Value == null)
			{
				continue;
			}
			GroupModel group = new GroupModel
			{
				Name = Convert.ToString(row.Cells[0].Value) ?? "",
				GroupId = row.Cells.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "") : "",
				sendStatusModel = new SendStatusModel { isDone = false }
			};
			string canSend = row.Cells.Count > 2 ? Convert.ToString(row.Cells[2].Value) : null;
			group.CanSend = canSend == "True" ? true : canSend == "False" ? false : (bool?)null;
			group.validationFailures = new GroupModelValidator().Validate(group).Errors;
			model.groupList.Add(group);
		}
		model.settings = CurrentSendingPace().ToSettings();
		model.settings.validationFailures = new SingleSettingModelValidator().Validate(model.settings).Errors;
		model.messages = new List<MesageModel>
		{
			CheckAndSendtoMessageModel(txtMsgOneGroup, dataGridView6, pollModelList6),
			CheckAndSendtoMessageModel(txtMsgTwoGroup, dataGridView7, pollModelList7),
			CheckAndSendtoMessageModel(txtMsgTHreeGroup, dataGridView8, pollModelList8),
			CheckAndSendtoMessageModel(txtMsgFourGroup, dataGridView9, pollModelList9),
			CheckAndSendtoMessageModel(txtMsgFiveGroup, dataGridView10, pollModelList10)
		};
		model.validationFailures = new WASenderGroupTransModelValidator().Validate(model).Errors;
		return model;
	}

	private static string FirstFailure(IEnumerable<ValidationFailure> failures, string prefix = "")
	{
		ValidationFailure failure = failures?.FirstOrDefault(item => item != null && !string.IsNullOrWhiteSpace(item.ErrorMessage));
		return failure == null ? null : (prefix + failure.ErrorMessage).Trim();
	}

	private static string SingleCampaignProblem(WASenderSingleTransModel model)
	{
		string problem = FirstFailure(model.validationFailures) ?? FirstFailure(model.settings?.validationFailures);
		if (problem != null)
		{
			return problem;
		}
		foreach (MesageModel message in model.messages.Where(item => item != null))
		{
			problem = FirstFailure(message.validationFailures);
			if (problem != null)
			{
				return problem;
			}
		}
		for (int i = 0; i < model.contactList.Count; i++)
		{
			problem = FirstFailure(model.contactList[i].validationFailures, Strings.RowNo + " " + (i + 1) + ": ");
			if (problem != null)
			{
				return problem;
			}
		}
		return null;
	}

	private static string GroupCampaignProblem(WASenderGroupTransModel model)
	{
		string problem = FirstFailure(model.validationFailures) ?? FirstFailure(model.settings?.validationFailures);
		if (problem != null)
		{
			return problem;
		}
		for (int i = 0; i < model.groupList.Count; i++)
		{
			problem = FirstFailure(model.groupList[i].validationFailures, Strings.RowNo + " " + (i + 1) + ": ");
			if (problem != null)
			{
				return problem;
			}
		}
		return null;
	}

	// ----- Launch panel ------------------------------------------------------------------------------

	private static List<DataRow> CampaignAccountRows()
	{
		DataTable table = new SqLiteBaseRepository().ReadData();
		return table.Rows.Cast<DataRow>()
			.OrderByDescending(row => Convert.ToString(row["isDefault"]) == "1")
			.ThenBy(row => Convert.ToString(row["sessionName"]), StringComparer.CurrentCultureIgnoreCase)
			.ToList();
	}

	private WebCommandResult CampaignLaunchInfo(JObject payload)
	{
		bool groups = PayloadAudience(payload) == "groups";
		GeneralSettingsModel general = Config.GetSettings();
		List<object> accounts = new List<object>();
		foreach (DataRow row in CampaignAccountRows())
		{
			// 1.0.23: with the live status, the WhatsApp number and what it may still send today (daily limit per
			// number), so the sender checkboxes show which accounts can send.
			string accountId = Convert.ToString(row["ID"]);
			AccountState live = WhatsAppAccounts.StateOf(accountId);
			accounts.Add(new
			{
				id = accountId,
				sessionId = Convert.ToString(row["sesionID"]),
				name = Convert.ToString(row["sessionName"]),
				primary = Convert.ToString(row["isDefault"]) == "1",
				status = live != null ? live.StatusName : "logged-out",
				detail = live != null ? live.Detail : "",
				number = live != null ? live.Number : "",
				profileName = live != null ? live.ProfileName : "",
				remainingToday = SendGuardAccountRemaining(accountId)
			});
		}
		return new WebCommandResult
		{
			Data = new
			{
				accounts,
				multiAccount = !groups && general != null && general.browserType == 2,
				pace = PaceView(CurrentSendingPace()),
				defaultName = CampaignLaunchRequest.DefaultName(DateTime.Now, Strings.IsRTL())
			}
		};
	}

	private WebCommandResult CampaignStart(JObject payload)
	{
		if (FindRunningCampaign() != null)
		{
			throw new InvalidOperationException(CampaignText("A campaign is already running. Stop it before starting another.", "توجد حملة قيد التشغيل. أوقفها قبل بدء حملة أخرى."));
		}
#if !STORE_EDITION
		// 1.0.36: one send at a time across the three ways (an assisted / Cloud API send is open).
		FullThrowIfOfficialOpen();
#endif
		CampaignLaunchRequest request = CampaignLaunchRequest.Parse(payload, DateTime.Now, Strings.IsRTL());
		// Quick send: only the first message is sent, even when the full editor holds more versions.
		bool firstMessageOnly = payload != null && (payload.Value<bool?>("firstMessageOnly") ?? false);
		return request.IsGroups ? StartGroupCampaign(request, payload) : StartSingleCampaign(request, firstMessageOnly, payload);
	}

	private WebCommandResult StartSingleCampaign(CampaignLaunchRequest request, bool firstMessageOnly = false, JObject payload = null)
	{
		WASenderSingleTransModel model = BuildSingleCampaignModel(null);
		// Only the chosen audience (lists, picked contacts, or all contacts when chosen); see YajesForm.Audience.cs.
		ApplyContactAudience(model, payload);
		// 1.0.19: numbers that cannot be phone numbers are left out (the review before Start counts them).
		DropUnusableTargets(model);
		if (firstMessageOnly && model.messages != null)
		{
			for (int i = 1; i < model.messages.Count; i++)
			{
				model.messages[i] = null;
			}
			if (model.messages.Count == 0 || model.messages[0] == null)
			{
				throw new InvalidOperationException(CampaignText("Write your message or add an attachment first.", "اكتب رسالتك أو أضف مرفقًا أولًا."));
			}
			model.validationFailures = new WASenderSingleTransModelValidator().Validate(model).Errors;
		}
		string problem = SingleCampaignProblem(model);
		if (problem != null)
		{
			throw new InvalidOperationException(problem);
		}
		GeneralSettingsModel general = Config.GetSettings();
		List<ConnectedAccountModel> selected = new List<ConnectedAccountModel>();
		if (general != null && general.browserType == 2)
		{
			foreach (DataRow row in CampaignAccountRows())
			{
				string sessionId = Convert.ToString(row["sesionID"]);
				if (request.Accounts.Contains(sessionId, StringComparer.Ordinal))
				{
					selected.Add(new ConnectedAccountModel
					{
						ID = Convert.ToString(row["ID"]),
						sessionName = Convert.ToString(row["sessionName"]),
						sesionID = sessionId
					});
				}
			}
			if (selected.Count == 0)
			{
				throw new InvalidOperationException(CampaignText("Choose at least one WhatsApp account to send from.", "اختر حساب واتساب واحدًا على الأقل للإرسال منه."));
			}
		}
		int messageCount = model.messages.Count(item => item != null);
		model.CampaignName = request.Name;
		model.selectedAccounts = selected;
		model.IsRotateMessages = messageCount >= 2 && request.Rotate;
		model.swipeAccountAfterMessages = request.SwitchEvery;
		model.isSafeMode = request.SafeMode;
		model.friendlyNumbers = null;
		model.sendTofriendlyNumbersAfterMessages = 0;
		wASenderSingleTransModel = model;
		if (request.Later)
		{
			model.generalSettingsModel = general;
			return ScheduleCampaign(request, JsonConvert.SerializeObject(model), "SINGLE");
		}
		return new WebCommandResult
		{
			Data = new { started = true, scheduled = false },
			After = delegate
			{
				// Keep the WhatsApp window that is already open when it can send from the chosen accounts; only a
				// window that cannot (other accounts) is closed, quietly, and the run opens the right one.
				HookWhatsAppSession();
				PrepareWhatsAppFor(general != null && general.browserType == 2 ? selected : null);
				RunSingle run = new RunSingle(model, this);
				// 1.0.20: started from the Send page, the progress stays on that page.
				StartRunInApp(run, payload?.Value<string>("stay"));
			}
		};
	}

	private WebCommandResult StartGroupCampaign(CampaignLaunchRequest request, JObject payload = null)
	{
		WASenderGroupTransModel model = BuildGroupCampaignModel(null);
		ApplyGroupAudience(model, payload);
		string problem = GroupCampaignProblem(model);
		if (problem != null)
		{
			throw new InvalidOperationException(problem);
		}
		model.CampaignName = request.Name;
		model.IsRotateMessages = model.messages.Count(item => item != null) >= 2 && request.Rotate;
		model.tagAll = false;
		wASenderGroupTransModel = model;
		if (request.Later)
		{
			DataTable primary = new SqLiteBaseRepository().ReadData(getOnlyDefault: true);
			if (primary.Rows.Count == 0)
			{
				throw new InvalidOperationException(CampaignText("Add a WhatsApp account first.", "أضف حساب واتساب أولًا."));
			}
			model.generalSettingsModel = Config.GetSettings();
			model.sessionId = Convert.ToString(primary.Rows[0]["sesionId"]);
			return ScheduleCampaign(request, JsonConvert.SerializeObject(model), "GROUP");
		}
		return new WebCommandResult
		{
			Data = new { started = true, scheduled = false },
			After = delegate
			{
				HookWhatsAppSession();
				WhatsAppSession.Find();
				RunGroup run = new RunGroup(model, this);
				StartRunInApp(run);
			}
		};
	}

	/// <summary>Makes the shared WhatsApp window the one that can send from these accounts. Returns it, or null when
	/// none is open that can (the shared window is then closed as an intentional handover).</summary>
	internal static YajesBrowser PrepareWhatsAppFor(List<ConnectedAccountModel> accounts)
	{
		YajesBrowser usable = WhatsAppSession.FindFor(accounts);
		if (usable != null)
		{
			return usable;
		}
		WhatsAppSession.ReleaseFor(accounts);
		return null;
	}

	private WebCommandResult ScheduleCampaign(CampaignLaunchRequest request, string json, string type)
	{
		ValidateScheduleSlot(null, request.Name, request.At);
		HashSet<string> before = new HashSet<string>(LoadSchedules().Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
		new SqLiteBaseRepository().InsertSchedule(request.Name, request.At, json, type);
		SchedulesModel created = LoadSchedules().FirstOrDefault(item => item != null && !before.Contains(item.Id));
		if (created == null)
		{
			// Never report a schedule that was not saved (1.0.23: no fake success).
			throw new InvalidOperationException(CampaignText("The schedule could not be saved. Try again.", "تعذّر حفظ الجدول. أعد المحاولة."));
		}
		if (request.Repeat != CampaignRepeat.Once)
		{
			Dictionary<string, string> rules = CampaignRepeat.Load(CampaignDataPath(CampaignRepeat.FileName));
			rules[created.Id] = request.Repeat;
			CampaignRepeat.Save(CampaignDataPath(CampaignRepeat.FileName), rules);
		}
		// 1.0.23: the app's own schedule table (time zone, repeat, started once).
		Book.Upsert(created.Id, request.Name, type, request.AtUtc, request.TimeZone, request.Repeat, request.At, DateTime.UtcNow);
		return new WebCommandResult
		{
			Data = new
			{
				id = created.Id,
				started = false,
				scheduled = true,
				at = request.At.ToString("yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture),
				repeat = request.Repeat,
				timeZone = request.TimeZone
			},
			After = delegate { scheduleAdded(forceRetart: true); }
		};
	}

	/// <summary>Called when a schedule starts: a daily or weekly schedule adds its next run right away, with
	/// the campaign exactly as it was saved.</summary>
	internal void QueueNextRepeat(SchedulesModel schedule)
	{
		if (schedule == null || string.IsNullOrWhiteSpace(schedule.Id))
		{
			return;
		}
		try
		{
			string path = CampaignDataPath(CampaignRepeat.FileName);
			Dictionary<string, string> rules = CampaignRepeat.Load(path);
			if (!rules.TryGetValue(schedule.Id, out string repeat))
			{
				return;
			}
			// 1.0.23: the next run keeps the clock time in the schedule's own time zone (across daylight saving changes).
			ScheduleEntry entry = Book.Find(schedule.Id);
			DateTime nextUtc = entry != null
				? ScheduleBook.NextOccurrenceUtc(entry.DueUtc, entry.TimeZone, repeat, DateTime.UtcNow)
				: ScheduleBook.ToUtc(CampaignRepeat.NextOccurrence(schedule.scheduleDatetime, repeat, DateTime.Now), TimeZoneInfo.Local);
			DateTime next = LocalFromUtc(nextUtc);
			HashSet<string> before = new HashSet<string>(LoadSchedules().Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
			new SqLiteBaseRepository().InsertSchedule(schedule.ScheduleName, next, schedule.JsonString, schedule.Type);
			List<SchedulesModel> all = LoadSchedules();
			SchedulesModel created = all.FirstOrDefault(item => item != null && !before.Contains(item.Id));
			rules.Remove(schedule.Id);
			if (created != null)
			{
				rules[created.Id] = repeat;
				Book.Upsert(created.Id, schedule.ScheduleName, schedule.Type, nextUtc, entry?.TimeZone, repeat, next, DateTime.UtcNow);
			}
			HashSet<string> existing = new HashSet<string>(all.Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
			foreach (string stale in rules.Keys.Where(id => !existing.Contains(id)).ToList())
			{
				rules.Remove(stale);
			}
			CampaignRepeat.Save(path, rules);
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRepeat", ex);
		}
	}

	/// <summary>A repeating schedule that was missed (the PC was off) still gets its next run.</summary>
	internal void QueueMissedRepeats()
	{
		try
		{
			Dictionary<string, string> rules = CampaignRepeat.Load(CampaignDataPath(CampaignRepeat.FileName));
			if (rules.Count == 0)
			{
				return;
			}
			foreach (SchedulesModel schedule in LoadSchedules())
			{
				if (schedule != null && rules.ContainsKey(schedule.Id) && string.Equals(schedule.status, "MISSED", StringComparison.OrdinalIgnoreCase))
				{
					QueueNextRepeat(schedule);
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRepeat", ex);
		}
	}

	/// <summary>The legacy start buttons and menu entries open the launch panel instead of a window.</summary>
	private void OpenCampaignLaunch(string audienceName)
	{
		OpenWebPage("campaigns");
		if (webShell != null && !webShell.IsDisposed)
		{
			webShell.PostObject(new { type = "campaign-launch", audience = audienceName == "groups" ? "groups" : "contacts" });
		}
	}

	// ----- Sending pace ------------------------------------------------------------------------------

	private static string CampaignDataPath(string fileName)
	{
		string folder = Path.GetDirectoryName(ScheduleSettingsFilePath());
		return Path.Combine(folder ?? "", fileName);
	}

	internal static SendingPace CurrentSendingPace()
	{
		return SendingPace.Load(CampaignDataPath(SendingPace.FileName));
	}

	private static object PaceView(SendingPace pace)
	{
		return new
		{
			preset = pace.Preset,
			waitFrom = pace.WaitFrom,
			waitTo = pace.WaitTo,
			pauseEvery = pace.PauseEvery,
			pauseFrom = pace.PauseFrom,
			pauseTo = pace.PauseTo
		};
	}

	private WebCommandResult CampaignPaceSave(JObject payload)
	{
		string preset = (payload.Value<string>("preset") ?? "").Trim().ToLowerInvariant();
		SendingPace pace;
		if (preset == SendingPace.Custom)
		{
			pace = SendingPace.CreateCustom(
				payload.Value<int?>("waitFrom") ?? 0,
				payload.Value<int?>("waitTo") ?? 0,
				payload.Value<int?>("pauseEvery") ?? 1,
				payload.Value<int?>("pauseFrom") ?? 0,
				payload.Value<int?>("pauseTo") ?? 0);
		}
		else if (SendingPace.Presets.Contains(preset))
		{
			pace = SendingPace.FromPreset(preset);
		}
		else
		{
			throw new InvalidOperationException(CampaignText("Choose a sending pace.", "اختر سرعة الإرسال."));
		}
		pace.Save(CampaignDataPath(SendingPace.FileName));
		ApplyPaceToForm(pace);
		return new WebCommandResult { Data = new { pace = PaceView(pace) }, After = PushWebState };
	}

	/// <summary>Keeps the hidden legacy delay fields in step, so anything still reading them sends at the
	/// chosen pace too.</summary>
	private void ApplyPaceToForm(SendingPace pace)
	{
		SingleSettingModel settings = pace.ToSettings();
		txtdelayAfterMessages.Text = settings.delayAfterMessages.ToString();
		txtdelayAfterMessagesFrom.Text = settings.delayAfterMessagesFrom.ToString();
		txtdelayAfterMessagesTo.Text = settings.delayAfterMessagesTo.ToString();
		txtdelayAfterEveryMessageFrom.Text = settings.delayAfterEveryMessageFrom.ToString();
		txtdelayAfterEveryMessageTo.Text = settings.delayAfterEveryMessageTo.ToString();
		txtdelayAfterMessagesGroup.Text = settings.delayAfterMessages.ToString();
		txtdelayAfterMessagesFromGroup.Text = settings.delayAfterMessagesFrom.ToString();
		txtdelayAfterMessagesToGroup.Text = settings.delayAfterMessagesTo.ToString();
		txtdelayAfterEveryMessageFromGroup.Text = settings.delayAfterEveryMessageFrom.ToString();
		txtdelayAfterEveryMessageToGroup.Text = settings.delayAfterEveryMessageTo.ToString();
	}
}
