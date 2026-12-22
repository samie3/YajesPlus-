using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using WASender;
using WASender.Models;
using YajesPlus.Contacts;
using YajesPlus.Validators;

namespace YajesPlus;

/// <summary>
/// Saved contact lists and the audience of a campaign (who it goes to). Lists live in contact-lists.json in the app's
/// data folder, next to the other saved data. Used by the shared audience picker (WebUI/audience-picker.js) on the
/// Send page, the Campaigns launch panel and Broadcast.
/// </summary>
public partial class YajesForm
{
	private static readonly bool audienceCommandsRegistered = RegisterToolCommands("audience.", (form, type, payload) => form.ExecuteAudienceCommand(type, payload));

	private static readonly JsonSerializerSettings audienceJson = new JsonSerializerSettings
	{
		ContractResolver = new CamelCasePropertyNamesContractResolver(),
		NullValueHandling = NullValueHandling.Ignore
	};

	private ContactListData audienceData;

	private static string AudienceText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string AudiencePath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "contact-lists.json");
	}

	private ContactListData AudienceData()
	{
		if (audienceData != null)
		{
			return audienceData;
		}
		ContactListData data = null;
		try
		{
			string path = AudiencePath();
			if (File.Exists(path))
			{
				data = JsonConvert.DeserializeObject<ContactListData>(File.ReadAllText(path), audienceJson);
			}
		}
		catch (Exception ex)
		{
			// A damaged file is kept aside (never overwritten silently) and the lists start empty.
			Utils.LogError("Audience.Load", ex);
			try
			{
				File.Copy(AudiencePath(), AudiencePath() + ".damaged-" + DateTime.Now.ToString("yyyyMMddHHmmss"), overwrite: true);
			}
			catch (Exception)
			{
			}
		}
		data = data ?? new ContactListData();
		data.Lists = (data.Lists ?? new List<ContactList>()).Where(list => list != null && !string.IsNullOrEmpty(list.Id)).ToList();
		foreach (ContactList list in data.Lists)
		{
			list.Members = list.Members ?? new List<ContactListMember>();
		}
		data.GroupLists = (data.GroupLists ?? new List<GroupList>()).Where(list => list != null && !string.IsNullOrEmpty(list.Id)).ToList();
		foreach (GroupList list in data.GroupLists)
		{
			list.Groups = (list.Groups ?? new List<GroupListItem>()).Where(group => group != null && !string.IsNullOrWhiteSpace(group.Id)).ToList();
		}
		data.Last = data.Last != null ? new Dictionary<string, AudienceSelection>(data.Last, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, AudienceSelection>(StringComparer.OrdinalIgnoreCase);
		audienceData = data;
		return data;
	}

	private void SaveAudienceData()
	{
		string path = AudiencePath();
		string temp = path + ".tmp";
		try
		{
			File.WriteAllText(temp, JsonConvert.SerializeObject(AudienceData(), Formatting.None, audienceJson));
			if (File.Exists(path))
			{
				File.Replace(temp, path, null);
			}
			else
			{
				File.Move(temp, path);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Audience.Save", ex);
			throw new InvalidOperationException(AudienceText("The lists could not be saved. Check that the data folder can be written to.", "تعذر حفظ القوائم. تأكد من إمكانية الكتابة في مجلد البيانات."));
		}
	}

	private WebCommandResult ExecuteAudienceCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		ContactListData data = AudienceData();
		DateTime now = DateTime.Now;
		switch ((type ?? "").ToLowerInvariant())
		{
		case "audience.state":
			return new WebCommandResult { Data = AudienceState() };
		case "audience.list-create":
		{
			string name = RequireListName(data, payload.Value<string>("name"), null);
			if (data.Lists.Count >= ContactLists.MaxLists)
			{
				throw new InvalidOperationException(AudienceText("You have the most lists allowed. Delete one first.", "وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
			}
			ContactList list = ContactLists.Create(data, name, MembersFromPhones(PayloadPhones(payload)), now);
			SaveAudienceData();
			return new WebCommandResult { Data = new { id = list.Id, count = list.Members.Count, state = AudienceState() } };
		}
		case "audience.list-from-text":
			return AudienceListFromText(data, payload, now);
		case "audience.list-add":
		{
			ContactList list = RequireList(data, payload.Value<string>("id"));
			int added = ContactLists.AddMembers(list, MembersFromPhones(PayloadPhones(payload)), now);
			SaveAudienceData();
			return new WebCommandResult { Data = new { added, count = list.Members.Count, state = AudienceState() } };
		}
		case "audience.list-remove":
		{
			ContactList list = RequireList(data, payload.Value<string>("id"));
			int removed = ContactLists.RemoveMembers(list, PayloadPhones(payload), now);
			SaveAudienceData();
			return new WebCommandResult { Data = new { removed, count = list.Members.Count, state = AudienceState() } };
		}
		case "audience.list-rename":
		{
			ContactList list = RequireList(data, payload.Value<string>("id"));
			list.Name = RequireListName(data, payload.Value<string>("name"), list.Id);
			list.Updated = now;
			SaveAudienceData();
			return new WebCommandResult { Data = new { state = AudienceState() } };
		}
		case "audience.list-delete":
		{
			ContactList list = RequireList(data, payload.Value<string>("id"));
			data.Lists.Remove(list);
			foreach (string kind in data.Last.Keys.ToList())
			{
				data.Last[kind] = ContactLists.Clean(data.Last[kind], data);
			}
			SaveAudienceData();
			return new WebCommandResult { Data = new { state = AudienceState() } };
		}
		case "audience.group-list-create":
		{
			// 1.0.21: the groups picked for a group campaign, saved under a name.
			string name = ContactLists.CleanName(payload.Value<string>("name"));
			if (name.Length == 0)
			{
				throw new InvalidOperationException(AudienceText("Give the list a name.", "اكتب اسمًا للقائمة."));
			}
			if (ContactLists.GroupListNameTaken(data, name, null))
			{
				throw new InvalidOperationException(AudienceText("A list with this name already exists.", "توجد قائمة بهذا الاسم."));
			}
			if (data.GroupLists.Count >= ContactLists.MaxLists)
			{
				throw new InvalidOperationException(AudienceText("You have the most lists allowed. Delete one first.", "وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
			}
			List<GroupListItem> groups = payload["groups"] is JArray array
				? array.OfType<JObject>().Select(item => new GroupListItem { Id = item.Value<string>("id") ?? "", Name = item.Value<string>("name") ?? "" }).ToList()
				: new List<GroupListItem>();
			GroupList list = ContactLists.CreateGroupList(data, name, groups, now);
			if (list.Groups.Count == 0)
			{
				data.GroupLists.Remove(list);
				throw new InvalidOperationException(AudienceText("Choose at least one group, or all groups.", "اختر مجموعة واحدة على الأقل أو كل المجموعات."));
			}
			SaveAudienceData();
			return new WebCommandResult { Data = new { id = list.Id, count = list.Groups.Count, state = AudienceState() } };
		}
		case "audience.group-list-delete":
		{
			GroupList list = ContactLists.FindGroupList(data, payload.Value<string>("id")) ?? throw new InvalidOperationException(AudienceText("That list was deleted.", "تم حذف هذه القائمة."));
			data.GroupLists.Remove(list);
			foreach (string kind in data.Last.Keys.ToList())
			{
				data.Last[kind] = ContactLists.Clean(data.Last[kind], data);
			}
			SaveAudienceData();
			return new WebCommandResult { Data = new { state = AudienceState() } };
		}
		case "audience.last-save":
		{
			string kind = AudienceKind(payload.Value<string>("kind"));
			AudienceSelection selection = ParseSelection(payload["selection"] as JObject);
			data.Last[kind] = ContactLists.Clean(selection, data);
			SaveAudienceData();
			return new WebCommandResult { Data = new { ok = true } };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static string AudienceKind(string kind)
	{
		return kind == "groups" ? "groups" : "contacts";
	}

	private static string RequireListName(ContactListData data, string name, string exceptId)
	{
		string clean = ContactLists.CleanName(name);
		if (clean.Length == 0)
		{
			throw new InvalidOperationException(AudienceText("Give the list a name.", "اكتب اسمًا للقائمة."));
		}
		if (ContactLists.NameTaken(data, clean, exceptId))
		{
			throw new InvalidOperationException(AudienceText("A list with this name already exists.", "توجد قائمة بهذا الاسم."));
		}
		return clean;
	}

	private static ContactList RequireList(ContactListData data, string id)
	{
		return ContactLists.Find(data, id) ?? throw new InvalidOperationException(AudienceText("That list was deleted.", "تم حذف هذه القائمة."));
	}

	private static List<string> PayloadPhones(JObject payload)
	{
		return payload["phones"] is JArray array ? array.Select(item => Convert.ToString(item) ?? "").Where(item => item.Trim().Length > 0).ToList() : new List<string>();
	}

	/// <summary>Every contact in the contacts list (number and name), in order.</summary>
	private List<ContactListMember> AudienceContacts()
	{
		List<ContactListMember> list = new List<ContactListMember>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string phone = (Convert.ToString(row.Cells[0].Value) ?? "").Trim();
			if (phone.Length == 0)
			{
				continue;
			}
			list.Add(new ContactListMember { Phone = phone, Name = gridTargets.Columns.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "").Trim() : "" });
		}
		return list;
	}

	/// <summary>List members for these numbers, with the name the contact has in the contacts list.</summary>
	private List<ContactListMember> MembersFromPhones(List<string> phones)
	{
		Dictionary<string, ContactListMember> byKey = new Dictionary<string, ContactListMember>(StringComparer.Ordinal);
		foreach (ContactListMember contact in AudienceContacts())
		{
			string key = ContactLists.Key(contact.Phone);
			if (key.Length > 0 && !byKey.ContainsKey(key))
			{
				byKey[key] = contact;
			}
		}
		return phones.Select(phone => byKey.TryGetValue(ContactLists.Key(phone), out ContactListMember known) ? known : new ContactListMember { Phone = phone.Trim(), Name = "" }).ToList();
	}

	/// <summary>Paste: the numbers (and names) are added to the contacts when new, and saved as a list.</summary>
	private WebCommandResult AudienceListFromText(ContactListData data, JObject payload, DateTime now)
	{
		string name = RequireListName(data, payload.Value<string>("name"), null);
		ContactParseResult parsed = ContactTextParser.Parse(payload.Value<string>("text") ?? "", null, ContactLists.MaxMembers);
		if (parsed.Contacts.Count == 0)
		{
			throw new InvalidOperationException(AudienceText("No phone numbers found in that text.", "لم يتم العثور على أرقام في هذا النص."));
		}
		HashSet<string> existing = new HashSet<string>(AudienceContacts().Select(contact => ContactLists.Key(contact.Phone)), StringComparer.Ordinal);
		int addedToContacts = 0;
		SuspendMainRefresh();
		try
		{
			foreach (ParsedContact contact in parsed.Contacts)
			{
				if (!existing.Add(ContactLists.Key(contact.Number)))
				{
					continue;
				}
				int index = gridTargets.Rows.Add();
				gridTargets.Rows[index].Cells[0].Value = contact.Number;
				if (gridTargets.Columns.Count > 1)
				{
					gridTargets.Rows[index].Cells[1].Value = contact.Name;
				}
				addedToContacts++;
			}
		}
		finally
		{
			ResumeMainRefresh();
		}
		ContactList list = ContactLists.Create(data, name, parsed.Contacts.Select(contact => new ContactListMember { Phone = contact.Number, Name = contact.Name }), now);
		SaveAudienceData();
		return new WebCommandResult
		{
			Data = new { id = list.Id, count = list.Members.Count, addedToContacts, invalid = parsed.Invalid, duplicates = parsed.Duplicates, state = AudienceState() },
			After = PushWebState
		};
	}

	private object AudienceState()
	{
		ContactListData data = AudienceData();
		List<object> groups = new List<object>();
		foreach (DataGridViewRow row in gridTargetsGroup.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string groupName = (Convert.ToString(row.Cells[0].Value) ?? "").Trim();
			string groupId = row.Cells.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "").Trim() : "";
			if (groupName.Length == 0 && groupId.Length == 0)
			{
				continue;
			}
			groups.Add(new { id = groupId.Length > 0 ? groupId : groupName, name = groupName });
		}
		return new
		{
			lists = data.Lists.Select(list => new
			{
				id = list.Id,
				name = list.Name,
				count = list.Members.Count,
				phones = list.Members.Select(member => member.Phone).ToList(),
				names = list.Members.Select(member => member.Name ?? "").ToList()
			}).ToList(),
			contacts = AudienceContacts().Select(contact => new { phone = contact.Phone, name = contact.Name }).ToList(),
			groups,
			groupLists = data.GroupLists.Select(list => new
			{
				id = list.Id,
				name = list.Name,
				count = list.Groups.Count,
				groups = list.Groups.Select(group => group.Id).ToList()
			}).ToList(),
			last = new
			{
				contacts = data.Last.TryGetValue("contacts", out AudienceSelection contacts) ? ContactLists.Clean(contacts, data) : null,
				groups = data.Last.TryGetValue("groups", out AudienceSelection groupChoice) ? ContactLists.Clean(groupChoice, data) : null
			}
		};
	}

	private static AudienceSelection ParseSelection(JObject value)
	{
		if (value == null)
		{
			return null;
		}
		try
		{
			return value.ToObject<AudienceSelection>(JsonSerializer.Create(audienceJson));
		}
		catch (Exception)
		{
			return null;
		}
	}

	/// <summary>
	/// Narrows a contacts campaign to the chosen audience. No "recipients" in the request = every contact (older
	/// callers). The choice is remembered as the last audience.
	/// </summary>
	private void ApplyContactAudience(WASenderSingleTransModel model, JObject payload)
	{
		JObject recipients = payload?["recipients"] as JObject;
		if (recipients == null || model == null)
		{
			return;
		}
		// 1.0.20: numbers typed or pasted in the Send page's box (recipients.text) are the audience by themselves: read
		// with the paste parser (any layout, names, Arabic digits, country code), not saved to the contacts or lists.
		string boxText = recipients.Value<string>("text");
		bool fromBox = !string.IsNullOrWhiteSpace(boxText);
		ContactListData data = AudienceData();
		AudienceSelection selection = null;
		List<ContactListMember> chosen;
		if (fromBox)
		{
			chosen = AudienceFromText(boxText);
			if (chosen.Count == 0)
			{
				throw new InvalidOperationException(AudienceText("No phone numbers were found in the box.", "لم يُعثر على أرقام هواتف في المربع."));
			}
		}
		else
		{
			selection = ContactLists.Clean(ParseSelection(recipients), data);
			chosen = ContactLists.Resolve(selection, AudienceContacts(), data);
		}
		if (chosen.Count == 0)
		{
			throw new InvalidOperationException(AudienceText("Choose who gets this message: a list, some contacts, or all contacts.", "اختر من سيستلم الرسالة: قائمة أو بعض جهات الاتصال أو كل جهات الاتصال."));
		}
		Dictionary<string, ContactModel> byKey = new Dictionary<string, ContactModel>(StringComparer.Ordinal);
		foreach (ContactModel contact in model.contactList ?? new List<ContactModel>())
		{
			string key = ContactLists.Key(contact.number);
			if (key.Length > 0 && !byKey.ContainsKey(key))
			{
				byKey[key] = contact;
			}
		}
		string nameColumn = gridTargets.Columns.Count > 1 ? gridTargets.Columns[1].HeaderText : "Name";
		List<ContactModel> result = new List<ContactModel>();
		foreach (ContactListMember member in chosen)
		{
			if (byKey.TryGetValue(ContactLists.Key(member.Phone), out ContactModel known))
			{
				result.Add(known);
				continue;
			}
			// In a list but no longer in the contacts: sent with the number and the name saved in the list.
			ContactModel extra = new ContactModel
			{
				number = member.Phone,
				name = member.Name ?? "",
				sendStatusModel = new SendStatusModel { isDone = false },
				parameterModelList = new List<ParameterModel>()
			};
			if (!string.IsNullOrEmpty(member.Name))
			{
				extra.parameterModelList.Add(new ParameterModel { ParameterName = nameColumn, ParameterValue = member.Name });
			}
			extra.validationFailures = new ContactModelValidator().Validate(extra).Errors;
			result.Add(extra);
		}
		model.contactList = result;
		model.validationFailures = new WASenderSingleTransModelValidator().Validate(model).Errors;
		if (!fromBox)
		{
			RememberAudience("contacts", selection);
		}
	}

	/// <summary>The numbers (and names next to them) in pasted text, each once, in the order they appear.</summary>
	private static List<ContactListMember> AudienceFromText(string text)
	{
		ContactParseResult parsed = ContactTextParser.Parse(text ?? "", null, ContactLists.MaxMembers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return parsed.Contacts.Select(contact => new ContactListMember { Phone = contact.Number, Name = contact.Name ?? "" }).ToList();
	}

	/// <summary>Narrows a group campaign to the chosen groups (by group id, or name when a row has no id).</summary>
	private void ApplyGroupAudience(WASenderGroupTransModel model, JObject payload)
	{
		JObject recipients = payload?["recipients"] as JObject;
		if (recipients == null || model == null)
		{
			return;
		}
		AudienceSelection selection = ContactLists.Clean(ParseSelection(recipients), AudienceData());
		if (!selection.IsAll)
		{
			HashSet<string> ids = new HashSet<string>(ContactLists.ResolveGroups(selection, AudienceData()), StringComparer.Ordinal);
			model.groupList = (model.groupList ?? new List<GroupModel>()).Where(group => ids.Contains(string.IsNullOrEmpty(group.GroupId) ? group.Name : group.GroupId)).ToList();
			if (model.groupList.Count == 0)
			{
				throw new InvalidOperationException(AudienceText("Choose at least one group, or all groups.", "اختر مجموعة واحدة على الأقل أو كل المجموعات."));
			}
			model.validationFailures = new WASenderGroupTransModelValidator().Validate(model).Errors;
		}
		RememberAudience("groups", selection);
	}

	private void RememberAudience(string kind, AudienceSelection selection)
	{
		try
		{
			AudienceData().Last[kind] = selection;
			SaveAudienceData();
		}
		catch (Exception ex)
		{
			Utils.LogError("Audience.Remember", ex);
		}
	}
}
