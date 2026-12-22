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
		foreach (YajesBrowser browser in WebAccountBrowsersSnapshot())
		{
			if (browser == null || browser.IsDisposed)
			{
				continue;
			}
			WebView2 view;
			try
			{
				view = Utils.GetActiveWebView(browser);
			}
			catch (Exception)
			{
				continue;
			}
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				continue;
			}
			// Already hooked views are checked again: a reload of WhatsApp Web (sign-in, reconnect) drops the page
			// script, and the guard in the script keeps a second run from adding a second listener.
			bool hooked = inboxHookHandlers.ContainsKey(view);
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
			if (!hooked)
			{
				EventHandler<CoreWebView2WebMessageReceivedEventArgs> handler = (sender, args) => InboxHookMessageReceived(view, args);
				view.CoreWebView2.WebMessageReceived += handler;
				inboxHookHandlers[view] = handler;
			}
			string script = "(async () => { try { if (window.__yajesInboxHook) return 'ok'; window.__yajesInboxHook = true;"
				+ " Store.Msg.on('add', (msg) => { try { const id = msg.id || {}; const serialized = String(id); const fromMe = !!id.fromMe;"
				+ " const chat = id.remote || (msg.chat && msg.chat.id ? String(msg.chat.id) : (msg.from || ''));"
				+ " let groupName = ''; let participant = ''; try { const chatStr = String(chat || ''); if (chatStr.indexOf('@g.us') >= 0) { participant = String(id.participant || msg.author || ''); const list = Store.Chat.getModelsArray() || []; const gc = list.find(c => String(c.id) === chatStr); groupName = gc ? (gc.formattedTitle || gc.name || '') : ''; } } catch (e) {}"
				+ " const data = { id: serialized, fromMe: fromMe, chatId: String(chat || ''), type: msg.type || '', t: msg.t || 0, body: msg.body || '', caption: msg.caption || '', name: msg.notifyName || '', participant: participant, groupName: groupName };"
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
			// Only WhatsApp Web itself may report incoming messages.
			if (!(e.Source ?? "").StartsWith("https://web.whatsapp.com/", StringComparison.OrdinalIgnoreCase))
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
			string chatId = at > 0 ? chatRaw.Substring(0, at) : chatRaw;
			chatId = new string(Array.FindAll(chatId.ToCharArray(), char.IsDigit));
			string name = data.Value<string>("name") ?? "";
			bool fromMe = data.Value<bool?>("fromMe") ?? false;
			if (chatRaw.EndsWith("@c.us", StringComparison.OrdinalIgnoreCase) && chatId.Length >= 6 && chatId.Length <= 15)
			{
				InboxRecordNumber(chatId, name, fromMe ? "out" : "in");
			}
			if (!fromMe && chatRaw.EndsWith("@g.us", StringComparison.OrdinalIgnoreCase))
			{
				string participantRaw = data.Value<string>("participant") ?? "";
				if (participantRaw.EndsWith("@c.us", StringComparison.OrdinalIgnoreCase))
				{
					string participantPart = participantRaw.Split('@')[0];
					string participantDigits = new string(Array.FindAll(participantPart.ToCharArray(), char.IsDigit));
					if (participantDigits.Length >= 6 && participantDigits.Length <= 15)
					{
						string groupName = (data.Value<string>("groupName") ?? "").Trim();
						if (groupName.Length == 0)
						{
							groupName = "Group";
						}
						if (groupName.Length > 14)
						{
							groupName = groupName.Substring(0, 14).Trim();
						}
						InboxRecordNumber(participantDigits, groupName + "-in", "in");
					}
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
				InboxRememberType(idValue, type);
				UnReadMessagesModel direct = new UnReadMessagesModel
				{
					id = idValue,
					body = AuditRules.InboxMessageText(type, data.Value<string>("body"), data.Value<string>("caption")),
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
}
