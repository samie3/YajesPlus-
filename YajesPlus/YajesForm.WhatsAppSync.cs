using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private sealed class WhatsAppRecentChat
	{
		public string Name { get; set; } = "";

		public string Phone { get; set; } = "";

		public bool IsGroup { get; set; }
	}

	private static readonly bool whatsAppSyncRegistered = RegisterToolCommands("whatsapp-sync.", (form, type, payload) => form.ExecuteWhatsAppSyncCommand(type, payload));

	private static readonly List<WhatsAppRecentChat> whatsAppRecentChats = new List<WhatsAppRecentChat>();

	private static bool whatsAppRecentChatsLoaded;

	private static bool whatsAppRecentChatsSaveErrorLogged;

	private string whatsAppSyncLastError = "";

	private string whatsAppSyncLastAt = "";

	private WebCommandResult ExecuteWhatsAppSyncCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "whatsapp-sync.state":
			return new WebCommandResult { Data = WhatsAppSyncState() };
		case "whatsapp-sync.contacts":
			return WhatsAppSyncContacts();
		case "whatsapp-sync.recent":
			return WhatsAppSyncRecent();
		case "whatsapp-sync.groups":
			return WhatsAppSyncGroups();
		case "whatsapp-sync.add-recent":
			return WhatsAppSyncAddRecent(payload ?? new JObject());
		case "whatsapp-sync.load-cache":
			return WhatsAppSyncLoadCache();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object WhatsAppSyncState()
	{
		WhatsAppSyncEnsureRecentChatsLoaded();
		int contacts = 0;
		int recent = 0;
		lock (whatsAppSyncLock)
		{
			contacts = ContactRowCount();
			recent = whatsAppRecentChats.Count;
		}
		return new
		{
			connected = webConnection == "connected",
			contacts,
			groups = GroupRowCount(),
			recent,
			lastError = whatsAppSyncLastError,
			lastAt = whatsAppSyncLastAt
		};
	}

	private static readonly object whatsAppSyncLock = new object();

	private WebCommandResult WhatsAppSyncContacts()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = await WhatsAppSyncViewAsync();
				List<WAPI_ContactModel> contacts = null;
				for (int attempt = 0; attempt < 3; attempt++)
				{
					contacts = await WhatsAppSyncTimeout(WPPHelper.getMyContacts(view), 120);
					if (contacts != null && contacts.Count > 0)
					{
						break;
					}
					await Task.Delay(1500);
				}
				if (contacts == null || contacts.Count == 0)
				{
					throw new InvalidOperationException(WhatsAppSyncText("WhatsApp returned no contacts. Open a chat, wait for it to load, then try again.", "لم يُرجع واتساب أي جهات. افتح محادثة وانتظر تحميلها ثم أعد المحاولة."));
				}
				int added = 0;
				int duplicates = 0;
				HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				lock (whatsAppSyncLock)
				{
					foreach (DataGridViewRow row in gridTargets.Rows)
					{
						if (row.IsNewRow)
						{
							continue;
						}
						string key = WhatsAppSyncDigits(Convert.ToString(row.Cells[0].Value));
						if (key.Length > 0)
						{
							existing.Add(key);
						}
					}
				}
				SuspendMainRefresh();
				bool gridWasVisible = gridTargets.Visible;
				bool gridAllowsAdd = gridTargets.AllowUserToAddRows;
				gridTargets.Visible = false;
				gridTargets.AllowUserToAddRows = false;
				try
				{
					gridTargets.SuspendLayout();
					try
					{
						List<string[]> pending = new List<string[]>();
						foreach (WAPI_ContactModel contact in contacts)
						{
							if (contact == null || contact.isGroup)
							{
								continue;
							}
							string number = WhatsAppSyncNormalize(contact.number);
							string key = WhatsAppSyncDigits(number);
							// 1.0.27: WhatsApp's helper falls back to the linked id's digits when it has no number for a
							// contact; those are not phone numbers and never go into Contacts.
							if (YajesPlus.Contacts.WaJid.LooksLikeLidDigits(contact.number ?? "") || YajesPlus.Contacts.WaJid.IsLid(contact.number ?? ""))
							{
								continue;
							}
							if (key.Length < 6)
							{
								continue;
							}
							if (!existing.Add(key))
							{
								duplicates++;
								continue;
							}
							pending.Add(new[] { number, contact.Name ?? "" });
							added++;
							if (gridTargets.Rows.Count + pending.Count >= 100000)
							{
								break;
							}
							if (pending.Count >= 500)
							{
								WhatsAppSyncAppendBatch(gridTargets, pending);
								pending.Clear();
								// 1.0.27: a real pause, so Windows sees the window answer between batches. Task.Yield ran
								// the next batch straight away inside the same message (the 1.0.26 "not responding").
								await Task.Delay(1);
							}
						}
						WhatsAppSyncAppendBatch(gridTargets, pending);
					}
					finally
					{
						gridTargets.ResumeLayout(true);
					}
				}
				finally
				{
					gridTargets.AllowUserToAddRows = gridAllowsAdd;
					gridTargets.Visible = gridWasVisible;
					ResumeMainRefresh();
				}
				whatsAppSyncLastAt = DateTime.UtcNow.ToString("o");
				whatsAppSyncLastError = "";
				RefreshMainScreens();
				PushWebState();
				WhatsAppSyncSaveCache();
				return (object)new
				{
					added,
					duplicates,
					count = ContactRowCount(),
					snapshot = WhatsAppSyncState()
				};
			}
		};
	}

	private WebCommandResult WhatsAppSyncRecent()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = await WhatsAppSyncViewAsync();
				List<JObject> chats = await WhatsAppSyncFetchChatsAsync(view);
				string debug = "";
				if (chats.Count == 0)
				{
					try
					{
						debug = await view.ExecuteScriptAsync("(function(){try{return JSON.stringify({store:typeof Store, chat:typeof Store.Chat, count:(Store.Chat&&Store.Chat.getModelsArray)?Store.Chat.getModelsArray().length:-1});}catch(e){return 'ERR '+e.message;}})()");
					}
					catch (Exception ex)
					{
						debug = ex.Message;
					}
				}
				List<WhatsAppRecentChat> rows = new List<WhatsAppRecentChat>();
				HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (JObject chat in chats)
				{
					string number = WhatsAppSyncNormalize(chat.Value<string>("number") ?? "");
					string key = WhatsAppSyncDigits(number);
					if (key.Length < 6 || !seen.Add(key))
					{
						continue;
					}
					rows.Add(new WhatsAppRecentChat
					{
						Name = chat.Value<string>("name") ?? "",
						Phone = number,
						IsGroup = chat.Value<bool?>("isGroup") ?? false
					});
					if (rows.Count >= 1000)
					{
						break;
					}
				}
				lock (whatsAppSyncLock)
				{
					whatsAppRecentChats.Clear();
					whatsAppRecentChats.AddRange(rows);
				}
				whatsAppSyncLastAt = DateTime.UtcNow.ToString("o");
				whatsAppSyncLastError = "";
				PushWebState();
				WhatsAppSyncSaveRecentCache();
				return (object)new
				{
					count = rows.Count,
					debug,
					rows = rows.Select(chat => (object)new { name = chat.Name, phone = chat.Phone, isGroup = chat.IsGroup }).ToList()
				};
			}
		};
	}

	private static async Task<List<JObject>> WhatsAppSyncFetchChatsAsync(WebView2 view)
	{
		List<JObject> rows = new List<JObject>();
		string script = "(function () { try { const chats = Store.Chat.getModelsArray() || []; const rows = [];"
			+ " for (const c of chats) { try { const id = c.id || c.__x_id || {}; const raw = id._serialized ? String(id._serialized) : String(id);"
			+ " const server = raw.indexOf('@') >= 0 ? raw.split('@')[1] : ''; const isGroup = server === 'g.us' || (typeof c.isGroup === 'function' && c.isGroup());"
			+ " let number = ''; if (server === 'c.us' || server === 's.whatsapp.net' || server === 'g.us') { number = raw.split('@')[0]; }"
			+ " else if (server === 'lid') { const phone = c.contact && c.contact.phoneNumber ? String(c.contact.phoneNumber._serialized || c.contact.phoneNumber) : ''; number = phone ? phone.split('@')[0] : ''; }"
			+ " if (!number && server !== 'g.us' && c.contact && c.contact.id) { const cid = c.contact.id; const craw = cid._serialized ? String(cid._serialized) : String(cid); if (craw.split('@')[1] !== 'lid') number = craw.split('@')[0]; }"
			+ " if (!number) continue; const contact = c.contact || {}; const name = isGroup ? (c.name || c.formattedTitle || contact.name || '') : (contact.name || contact.verifiedName || contact.pushname || '');"
			+ " rows.push({ name: name, number: String(number), isGroup: !!isGroup }); if (rows.length >= 1200) break; } catch(e) {} }"
			+ " return JSON.stringify(rows); } catch(e) { return '[]'; } })()";
		string raw = await view.ExecuteScriptAsync(script);
		if (string.IsNullOrWhiteSpace(raw))
		{
			return rows;
		}
		JToken token;
		try
		{
			token = JToken.Parse(raw);
		}
		catch (Exception)
		{
			return rows;
		}
		if (token.Type == JTokenType.String)
		{
			try
			{
				token = JToken.Parse(token.Value<string>() ?? "[]");
			}
			catch (Exception)
			{
				return rows;
			}
		}
		JArray array = token as JArray;
		if (array != null)
		{
			foreach (JToken item in array)
			{
				JObject row = item as JObject;
				if (row != null)
				{
					rows.Add(row);
				}
			}
		}
		return rows;
	}

	private WebCommandResult WhatsAppSyncGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = await WhatsAppSyncViewAsync();
				List<WAPI_GroupModel> groups = await WhatsAppSyncTimeout(WPPHelper.getMyGroups(view), 120);
				if (groups == null)
				{
					groups = new List<WAPI_GroupModel>();
				}
				int added = 0;
				int duplicates = 0;
				SuspendMainRefresh();
				bool gridWasVisible = gridTargetsGroup.Visible;
				gridTargetsGroup.Visible = false;
				try
				{
					lock (whatsAppSyncLock)
					{
						HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
						foreach (DataGridViewRow row in gridTargetsGroup.Rows)
						{
							if (row.IsNewRow)
							{
								continue;
							}
							string id = Convert.ToString(row.Cells[1].Value);
							if (!string.IsNullOrWhiteSpace(id))
							{
								existing.Add(id.Trim());
							}
						}
						foreach (WAPI_GroupModel group in groups)
						{
							if (group == null || string.IsNullOrWhiteSpace(group.GroupId))
							{
								continue;
							}
							if (!existing.Add(group.GroupId.Trim()))
							{
								duplicates++;
								continue;
							}
							int index = gridTargetsGroup.Rows.Add();
							gridTargetsGroup.Rows[index].Cells[0].Value = group.GroupName ?? "";
							gridTargetsGroup.Rows[index].Cells[1].Value = group.GroupId ?? "";
							if (gridTargetsGroup.Columns.Count > 2)
							{
								gridTargetsGroup.Rows[index].Cells[2].Value = group.CanSend ? "true" : "false";
							}
							added++;
							if (gridTargetsGroup.Rows.Count >= 10000)
							{
								break;
							}
						}
					}
				}
				finally
				{
					gridTargetsGroup.Visible = gridWasVisible;
					ResumeMainRefresh();
				}
				whatsAppSyncLastAt = DateTime.UtcNow.ToString("o");
				whatsAppSyncLastError = "";
				RefreshMainScreens();
				PushWebState();
				return (object)new
				{
					added,
					duplicates,
					count = GroupRowCount(),
					snapshot = WhatsAppSyncState()
				};
			}
		};
	}

	private WebCommandResult WhatsAppSyncAddRecent(JObject payload)
	{
		string number = WhatsAppSyncNormalize(payload.Value<string>("phone") ?? "");
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (WhatsAppSyncDigits(number).Length < 6)
		{
			throw new InvalidOperationException(WhatsAppSyncText("Enter a valid phone number.", "أدخل رقم هاتف صالحًا."));
		}
		lock (whatsAppSyncLock)
		{
			string key = WhatsAppSyncDigits(number);
			foreach (DataGridViewRow row in gridTargets.Rows)
			{
				if (row.IsNewRow)
				{
					continue;
				}
				if (WhatsAppSyncDigits(Convert.ToString(row.Cells[0].Value)) == key)
				{
					return new WebCommandResult { Data = new { ok = true, exists = true, count = ContactRowCount() } };
				}
			}
			int index = gridTargets.Rows.Add();
			gridTargets.Rows[index].Cells[0].Value = number;
			if (gridTargets.Columns.Count > 1)
			{
				gridTargets.Rows[index].Cells[1].Value = name;
			}
		}
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult { Data = new { ok = true, exists = false, count = ContactRowCount() } };
	}

	private static string WhatsAppSyncCachePath()
	{
		return System.IO.Path.Combine(Config.GetSysFolderPath(), "whatsapp-contacts.json");
	}

	private void WhatsAppSyncSaveCache()
	{
		try
		{
			List<object> rows = new List<object>();
			lock (whatsAppSyncLock)
			{
				foreach (DataGridViewRow row in gridTargets.Rows)
				{
					if (row.IsNewRow)
					{
						continue;
					}
					string number = Convert.ToString(row.Cells[0].Value) ?? "";
					if (string.IsNullOrWhiteSpace(number))
					{
						continue;
					}
					rows.Add(new
					{
						number,
						name = gridTargets.Columns.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "") : ""
					});
					if (rows.Count >= 100000)
					{
						break;
					}
				}
			}
			string path = WhatsAppSyncCachePath();
			string temp = path + ".tmp";
			System.IO.File.WriteAllText(temp, Newtonsoft.Json.JsonConvert.SerializeObject(new { savedAt = DateTime.UtcNow.ToString("o"), rows }), new System.Text.UTF8Encoding(false));
			if (System.IO.File.Exists(path))
			{
				try
				{
					System.IO.File.Replace(temp, path, null);
				}
				catch (Exception)
				{
					System.IO.File.Copy(temp, path, overwrite: true);
					System.IO.File.Delete(temp);
				}
			}
			else
			{
				System.IO.File.Move(temp, path);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppSync.CacheSave", ex);
		}
	}

	private static string WhatsAppSyncRecentCachePath()
	{
		return System.IO.Path.Combine(Config.GetSysFolderPath(), "whatsapp-recent.json");
	}

	private static void WhatsAppSyncSaveRecentCache()
	{
		try
		{
			List<WhatsAppRecentChat> rows;
			lock (whatsAppSyncLock)
			{
				rows = whatsAppRecentChats.Take(2000).ToList();
			}
			string path = WhatsAppSyncRecentCachePath();
			string temp = path + ".tmp";
			System.IO.File.WriteAllText(temp, Newtonsoft.Json.JsonConvert.SerializeObject(new { savedAt = DateTime.UtcNow.ToString("o"), rows }), new System.Text.UTF8Encoding(false));
			if (System.IO.File.Exists(path))
			{
				try
				{
					System.IO.File.Replace(temp, path, null);
				}
				catch (Exception)
				{
					System.IO.File.Copy(temp, path, overwrite: true);
					System.IO.File.Delete(temp);
				}
			}
			else
			{
				System.IO.File.Move(temp, path);
			}
		}
		catch (Exception ex)
		{
			if (!whatsAppRecentChatsSaveErrorLogged)
			{
				whatsAppRecentChatsSaveErrorLogged = true;
				Utils.LogError("WhatsAppSync.RecentCache", ex);
			}
		}
	}

	private static void WhatsAppSyncEnsureRecentChatsLoaded()
	{
		if (whatsAppRecentChatsLoaded)
		{
			return;
		}
		lock (whatsAppSyncLock)
		{
			if (whatsAppRecentChatsLoaded)
			{
				return;
			}
			whatsAppRecentChatsLoaded = true;
			try
			{
				string path = WhatsAppSyncRecentCachePath();
				if (!System.IO.File.Exists(path))
				{
					return;
				}
				JObject root = JObject.Parse(System.IO.File.ReadAllText(path, System.Text.Encoding.UTF8));
				JArray rows = root["rows"] as JArray;
				if (rows == null)
				{
					return;
				}
				List<WhatsAppRecentChat> loaded = new List<WhatsAppRecentChat>();
				foreach (JToken token in rows)
				{
					JObject item = token as JObject;
					if (item == null)
					{
						continue;
					}
					loaded.Add(new WhatsAppRecentChat
					{
						Name = item.Value<string>("Name") ?? item.Value<string>("name") ?? "",
						Phone = item.Value<string>("Phone") ?? item.Value<string>("phone") ?? "",
						IsGroup = item.Value<bool?>("IsGroup") ?? item.Value<bool?>("isGroup") ?? false
					});
					if (loaded.Count >= 2000)
					{
						break;
					}
				}
				whatsAppRecentChats.Clear();
				whatsAppRecentChats.AddRange(loaded);
			}
			catch (Exception ex)
			{
				whatsAppRecentChats.Clear();
				Utils.LogError("WhatsAppSync.RecentCache", ex);
			}
		}
	}

	private WebCommandResult WhatsAppSyncLoadCache()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				try
				{
					if (ContactRowCount() > 0)
					{
						return (object)new { count = ContactRowCount(), cached = true };
					}
					string path = WhatsAppSyncCachePath();
					if (!System.IO.File.Exists(path))
					{
						return (object)new { count = 0, cached = false };
					}
					HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					lock (whatsAppSyncLock)
					{
						foreach (DataGridViewRow row in gridTargets.Rows)
						{
							if (row.IsNewRow)
							{
								continue;
							}
							existing.Add(WhatsAppSyncDigits(Convert.ToString(row.Cells[0].Value)));
						}
					}
					int room = Math.Max(0, 100000 - gridTargets.Rows.Count);
					// 1.0.27: reading, parsing and filtering the cache (tens of thousands of people) happens off the
					// window thread. 1.0.26 added them to the list in one go on the window thread when Contacts opened
					// with an empty list, and Windows showed "Yajes Plus is not responding" (13 s with 20,000 people).
					List<string[]> pending = await Task.Run(() => WhatsAppSyncReadCacheRows(path, existing, room));
					if (pending.Count == 0)
					{
						return (object)new { count = ContactRowCount(), added = 0, cached = true };
					}
					if (ContactRowCount() > 0)
					{
						// Something else filled the list while the cache was being read.
						return (object)new { count = ContactRowCount(), cached = true };
					}
					int added = 0;
					SuspendMainRefresh();
					bool gridWasVisible = gridTargets.Visible;
					bool gridAllowsAdd = gridTargets.AllowUserToAddRows;
					gridTargets.Visible = false;
					gridTargets.AllowUserToAddRows = false;
					try
					{
						for (int start = 0; start < pending.Count; start += 500)
						{
							using (UiWatchdog.Track("whatsapp-sync.load-cache:batch"))
							{
								WhatsAppSyncAppendBatch(gridTargets, pending.GetRange(start, Math.Min(500, pending.Count - start)));
							}
							added = Math.Min(pending.Count, start + 500);
							// A real pause between batches so the window keeps answering.
							await Task.Delay(1);
						}
					}
					finally
					{
						gridTargets.AllowUserToAddRows = gridAllowsAdd;
						gridTargets.Visible = gridWasVisible;
						ResumeMainRefresh();
					}
					RefreshMainScreens();
					PushWebState();
					return (object)new { count = ContactRowCount(), added, cached = true };
				}
				catch (Exception ex)
				{
					Utils.LogError("WhatsAppSync.CacheLoad", ex);
					return (object)new { count = ContactRowCount(), cached = false, error = ex.Message };
				}
			}
		};
	}

	/// <summary>1.0.27: the cached WhatsApp contacts that can go into Contacts (background thread; no UI access).</summary>
	private static List<string[]> WhatsAppSyncReadCacheRows(string path, HashSet<string> existing, int room)
	{
		List<string[]> pending = new List<string[]>();
		JObject root = JObject.Parse(System.IO.File.ReadAllText(path, System.Text.Encoding.UTF8));
		if (!(root["rows"] is JArray rows))
		{
			return pending;
		}
		foreach (JToken token in rows)
		{
			if (pending.Count >= room)
			{
				break;
			}
			if (!(token is JObject item))
			{
				continue;
			}
			string rawNumber = item.Value<string>("number") ?? "";
			// A linked id (LID) saved by an older version is not a phone number.
			if (YajesPlus.Contacts.WaJid.IsLid(rawNumber) || YajesPlus.Contacts.WaJid.LooksLikeLidDigits(rawNumber))
			{
				continue;
			}
			string number = WhatsAppSyncNormalize(rawNumber);
			string key = WhatsAppSyncDigits(number);
			if (key.Length < 6 || !existing.Add(key))
			{
				continue;
			}
			pending.Add(new[] { number, YajesPlus.Contacts.WaJid.CleanName(item.Value<string>("name") ?? "") });
		}
		return pending;
	}

	private async Task<WebView2> WhatsAppSyncViewAsync()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(WhatsAppSyncText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا ثم أبقِه متصلًا."));
		}
		// 1.0.23: the account chosen for sync (primary by default).
		WebView2 view = AccountViewFor("sync");
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(WhatsAppSyncText("Open the WhatsApp chat list first, then try again.", "افتح قائمة محادثات واتساب أولًا ثم أعد المحاولة."));
		}
		try
		{
			if (!await WPPHelper.isWPPinjected(view))
			{
				await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
				await Task.Delay(1200);
			}
			Task ready = WPPHelper.isListReady(view);
			Task delay = Task.Delay(TimeSpan.FromSeconds(60));
			if (await Task.WhenAny(ready, delay) == ready)
			{
				await ready;
			}
		}
		catch (Exception ex)
		{
			whatsAppSyncLastError = ex.Message;
		}
		return view;
	}

	private static async Task<T> WhatsAppSyncTimeout<T>(Task<T> task, int seconds)
	{
		Task delay = Task.Delay(TimeSpan.FromSeconds(seconds));
		if (await Task.WhenAny(task, delay) != task)
		{
			throw new InvalidOperationException(WhatsAppSyncText("WhatsApp did not respond in time. Try again.", "لم يستجب واتساب في الوقت المحدد. أعد المحاولة."));
		}
		return await task;
	}

	private static string WhatsAppSyncText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string WhatsAppSyncDigits(string value)
	{
		return new string((value ?? "").Where(char.IsDigit).ToArray());
	}

	private static string WhatsAppSyncNormalize(string value)
	{
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		string normalized = PhoneRules.NormalizeNumber(text);
		if (normalized.Length == 0)
		{
			return "";
		}
		string digits = WhatsAppSyncDigits(normalized);
		if (digits.Length < 6 || digits.Length > 20)
		{
			return "";
		}
		return "+" + digits;
	}

	private static void WhatsAppSyncAppendBatch(DataGridView grid, List<string[]> batch)
	{
		if (grid == null || batch == null || batch.Count == 0)
		{
			return;
		}
		// 1.0.27: whole rows in one AddRange (one RowsAdded, no per-cell CellValueChanged).
		int columns = grid.Columns.Count;
		DataGridViewRow[] created = new DataGridViewRow[batch.Count];
		for (int i = 0; i < batch.Count; i++)
		{
			object[] values = new object[Math.Max(1, columns)];
			values[0] = batch[i][0];
			if (columns > 1)
			{
				values[1] = batch[i][1];
			}
			DataGridViewRow row = new DataGridViewRow();
			row.CreateCells(grid, values);
			created[i] = row;
		}
		grid.Rows.AddRange(created);
	}

	internal static List<object> WhatsAppRecentChatsForWeb()
	{
		WhatsAppSyncEnsureRecentChatsLoaded();
		lock (whatsAppSyncLock)
		{
			return whatsAppRecentChats
				.Select(chat => (object)new
				{
					// 1.0.27: one clean name; a linked id saved by an older version is not shown as a phone number.
					name = chat.IsGroup ? chat.Name : YajesPlus.Contacts.WaJid.CleanName(chat.Name),
					phone = !chat.IsGroup && (YajesPlus.Contacts.WaJid.IsLid(chat.Phone) || YajesPlus.Contacts.WaJid.LooksLikeLidDigits(chat.Phone)) ? "" : chat.Phone,
					isGroup = chat.IsGroup
				})
				.ToList();
		}
	}
}
