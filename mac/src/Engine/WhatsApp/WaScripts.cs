using System;
using System.IO;

namespace YajesPlus.Mac.WhatsApp;

/// <summary>The page scripts the Windows app ships (assets/wa): WPPConnect wa-js, the Yajes bridge and the probe.
/// They are copied next to the Mac app into wa/ by the build.</summary>
internal static class WaScripts
{
	internal const string ConfigScript = "window.WPPConfig = window.WPPConfig || { deviceName: false, poweredBy: null, disableGoogleAnalytics: true, googleAnalyticsId: null, linkPreviewApiServers: null, sendStatusToDevice: false, syncAllStatus: false };";

	private static string library;

	private static string bridge;

	private static string probe;

	internal static string Folder => Path.Combine(AppContext.BaseDirectory, "wa");

	private static string Read(string name)
	{
		string path = Path.Combine(Folder, name);
		return File.Exists(path) ? File.ReadAllText(path) : null;
	}

	internal static string Library => library ??= Read("wppconnect-wa.js");

	internal static string Bridge => bridge ??= Read("wa-bridge.js");

	internal static string Probe => probe ??= Read("wa-probe.js");

	internal const string QrScript = "(function(){try{var c=document.querySelector('[data-ref] canvas')||document.querySelector('canvas[aria-label]')||document.querySelector('div[data-testid=\"qrcode\"] canvas');if(!c)return null;var ref=(c.closest('[data-ref]')||{}).getAttribute?c.closest('[data-ref]').getAttribute('data-ref'):'';return JSON.stringify({ref:ref||'',img:c.toDataURL('image/png')});}catch(e){return null}})()";

	internal const string MyNumberScript = "(function(){try{var w=window.WPP;if(!w||!w.isReady)return '';var id=w.conn.getMyUserId();return id?String(id.user||id._serialized||''):''}catch(e){return ''}})()";

	internal const string TakeAcksScript = "(function(){try{return window.__yajesWa&&window.__yajesWa.takeAcks?window.__yajesWa.takeAcks():null}catch(e){return null}})()";
}
