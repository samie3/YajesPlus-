using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private Timer inboxHookTimer;

	private readonly Dictionary<WebView2, EventHandler<CoreWebView2WebMessageReceivedEventArgs>> inboxHookHandlers = new Dictionary<WebView2, EventHandler<CoreWebView2WebMessageReceivedEventArgs>>();

	private bool inboxHookBusy;

	private void InboxHookEnsureStarted()
	{
		if (IsDisposed || Disposing || inboxHookTimer != null)
		{
			return;
		}
		inboxHookTimer = new Timer
		{
			Interval = 10000
		};
		inboxHookTimer.Tick += InboxHookTick;
		inboxHookTimer.Start();
	}

	private async void InboxHookTick(object sender, EventArgs e)
	{
		if (inboxHookBusy)
		{
			return;
		}
		inboxHookBusy = true;
		try
		{
			await InboxHookTryAttachAsync();
		}
		catch (Exception ex)
		{
			Utils.LogError("Inbox.Hook", ex);
		}
		finally
		{
			inboxHookBusy = false;
		}
	}

	private async Task InboxHookTryAttachAsync()
	{
		foreach (WebView2 dead in new List<WebView2>(inboxHookHandlers.Keys))
		{
			if (dead.IsDisposed || dead.CoreWebView2 == null)
			{
				inboxHookHandlers.Remove(dead);
			}
		}
		List<WebView2> views = new List<WebView2>();
		foreach (YajesBrowser browser in WebAccountBrowsersSnapshot())
		{
			if (browser == null || browser.IsDisposed || WhatsAppAccounts.IsContainer(browser))
			{
				continue;
			}
			try
			{
				views.Add(Utils.GetActiveWebView(browser));
			}
			catch (Exception)
			{
			}
		}
		if (WhatsAppAccounts.Container != null)
		{
			// 1.0.23: the account chosen for auto reply (primary by default), not the selected tab.
			views.Add(AccountViewFor("autoReply"));
		}
		foreach (WebView2 view in views)
		{
			if (view == null || view.IsDisposed || view.CoreWebView2 == null || inboxHookHandlers.ContainsKey(view))
			{
				continue;
			}
			bool injected = false;
			try
			{
				injected = await WPPHelper.isWPPinjected(view);
			}
			catch (Exception)
			{
			}
			if (!injected)
			{
				continue;
			}
			EventHandler<CoreWebView2WebMessageReceivedEventArgs> handler = (sender, args) => InboxHookMessageReceived(view, args);
			view.CoreWebView2.WebMessageReceived += handler;
			inboxHookHandlers[view] = handler;
			string script = "(async () => { try { if (window.__yajesInboxHook) return 'ok'; window.__yajesInboxHook = true;"
				+ " Store.Msg.on('add', (msg) => { try { const id = msg.id || {}; const serialized = String(id); const fromMe = !!id.fromMe;"
				+ " const chat = id.remote || (msg.chat && msg.chat.id ? String(msg.chat.id) : (msg.from || ''));"
				+ " let groupName = ''; let participant = ''; try { const chatStr = String(chat || ''); if (chatStr.indexOf('@g.us') >= 0) { participant = String(id.participant || msg.author || ''); const list = Store.Chat.getModelsArray() || []; const gc = list.find(c => String(c.id) === chatStr); groupName = gc ? (gc.formattedTitle || gc.name || '') : ''; } } catch (e) {}"
				+ " const data = { id: serialized, fromMe: fromMe, chatId: String(chat || ''), type: msg.type || '', t: msg.t || 0, body: msg.body || '', name: msg.notifyName || '', participant: participant, groupName: groupName };"
				+ " chrome.webview.postMessage({ type: 'yajes-inbox', _data: JSON.stringify(data) }); } catch (e) {} }); return 'ok'; } catch (e) { return 'error'; } })()";
			try
			{
				await view.ExecuteScriptAsync(script);
			}
			catch (Exception ex)
			{
				Utils.LogError("Inbox.Hook", ex);
			}
		}
	}

	private void InboxHookMessageReceived(WebView2 view, CoreWebView2WebMessageReceivedEventArgs e)
	{
		try
		{
			// 1.0.28: only WhatsApp Web itself may report messages (they save numbers); any other page is ignored.
			if (!YajesPlus.Contacts.WaJid.IsWhatsAppWebOrigin(e.Source))
			{
				return;
			}
			JObject message = JObject.Parse(e.WebMessageAsJson);
			if (!string.Equals(message.Value<string>("type"), "yajes-inbox", StringComparison.Ordinal))
			{
				return;
			}
			JObject data = JObject.Parse(message.Value<string>("_data") ?? "{}");
			string chatRaw = data.Value<string>("chatId") ?? "";
			int at = chatRaw.IndexOf('@');
			string name = data.Value<string>("name") ?? "";
			bool fromMe = data.Value<bool?>("fromMe") ?? false;
			// 1.0.27: only a phone id (@c.us) is recorded here as a number. msg.notifyName is the SENDER's profile name, so
			// an outgoing message no longer saves your own name on the other person's row. A chat under a linked id
			// (@lid) is recorded by the incoming-message path below, which asks WhatsApp for its number first.
			// Incoming one-to-one messages are recorded once, by the incoming-message path (it honours "save numbers
			// automatically"); 1.0.26 also recorded them here, so every message counted twice under "Incoming".
			string chatPhone = YajesPlus.Contacts.WaJid.Phone(chatRaw);
			if (fromMe && chatPhone.Length > 0 && chatRaw.IndexOf('@') > 0)
			{
				InboxRecordNumber(chatPhone, "", "out");
			}
			if (!fromMe && YajesPlus.Contacts.WaJid.Kind(chatRaw) == YajesPlus.Contacts.WaJidKind.Group)
			{
				// A group member who wrote: saved with their own profile name and the group as the label (1.0.26 saved
				// "<group, cut to 14 letters>-in" as the name). A member WhatsApp shows only by linked id is saved once
				// WhatsApp gives the number, never by the id's digits.
				string participantRaw = data.Value<string>("participant") ?? "";
				string groupLabel = YajesPlus.Contacts.WaJid.CleanName(data.Value<string>("groupName") ?? "");
				if (groupLabel.Length > 40)
				{
					groupLabel = groupLabel.Substring(0, 40).Trim();
				}
				string participantPhone = YajesPlus.Contacts.WaJid.Phone(participantRaw);
				if (participantPhone.Length > 0 && participantRaw.IndexOf('@') > 0)
				{
					InboxRecordNumber(participantPhone, name, "in", groupLabel);
				}
				else if (YajesPlus.Contacts.WaJid.IsLid(participantRaw) && view != null && !view.IsDisposed)
				{
					_ = InboxRecordLidParticipantAsync(view, participantRaw, name, groupLabel);
				}
			}
			if (fromMe)
			{
				return;
			}
			string idValue = data.Value<string>("id") ?? "";
			string type = data.Value<string>("type") ?? "";
			long stamp = data.Value<long?>("t") ?? 0;
			long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			bool recent = stamp <= 0 || Math.Abs(now - stamp) <= 180;
			bool isMessage = type != "gp2" && type != "notification" && type != "e2e_notification" && type != "protocol"
				&& type != "reaction" && type != "poll_creation" && type != "call_log" && type != "revoked";
			if (recent && isMessage && idValue.Length > 0 && at > 0 && view != null && !view.IsDisposed && view.CoreWebView2 != null)
			{
				UnReadMessagesModel direct = new UnReadMessagesModel
				{
					id = idValue,
					body = data.Value<string>("body") ?? "",
					chatId = chatRaw,
					isPoll = false
				};
				_ = InboxProcessMessageAsync(view, direct);
				return;
			}
			_ = InboxPollAsync(false);
		}
		catch (Exception)
		{
		}
	}

	private async Task InboxRecordLidParticipantAsync(WebView2 view, string participant, string name, string groupLabel)
	{
		try
		{
			if (!InboxSettingsSnapshot().AutoSave)
			{
				return;
			}
			string phone = await InboxResolveNumberAsync(view, participant);
			if (phone.StartsWith("+", StringComparison.Ordinal))
			{
				InboxRecordNumber(phone, name, "in", groupLabel);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Inbox.Hook", ex);
		}
	}
}
