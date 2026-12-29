using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private bool backgroundServicesStarted;

	private void StartBackgroundServices()
	{
		if (backgroundServicesStarted)
		{
			return;
		}
		backgroundServicesStarted = true;
		if (Edition.Store)
		{
			// Store edition: only its own reminders; no WhatsApp Web inbox, auto-reply or broadcast engine.
			StoreStartBackground();
			return;
		}
		// Campaigns left unfinished by a crash, power loss or restart: offered for resume on Home and the campaign page.
		RefreshInterruptedCampaigns();
#if !STORE_EDITION
		// 1.0.36: official send ways (assisted / Cloud API) in the full edition: a Cloud API send cut by a crash is
		// recovered (nobody sent twice) and waits for Continue, as in the Store edition.
		try
		{
			StoreStartBackground();
		}
		catch (Exception ex)
		{
			Utils.LogError("SendMethods.Start", ex);
		}
#endif
		try
		{
			InboxEnsureStarted();
			InboxHookEnsureStarted();
		}
		catch (Exception ex)
		{
			Utils.LogError("Inbox.Start", ex);
		}
		try
		{
			BroadcastEnsureStarted();
		}
		catch (Exception ex)
		{
			Utils.LogError("Broadcast.Start", ex);
		}
		ProfileFoldersGarbageCollect();
	}

	private static void DeleteProfileFolderLater(string profile)
	{
		if (string.IsNullOrWhiteSpace(profile))
		{
			return;
		}
		string fullProfile;
		string profilesRoot;
		try
		{
			fullProfile = Path.GetFullPath(profile);
			profilesRoot = Path.GetFullPath(Config.GetProfilesFolderPath()) + Path.DirectorySeparatorChar;
		}
		catch (Exception)
		{
			return;
		}
		if (!fullProfile.StartsWith(profilesRoot, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		Task.Run(async delegate
		{
			for (int attempt = 0; attempt < 12; attempt++)
			{
				try
				{
					if (!Directory.Exists(fullProfile))
					{
						return;
					}
					Directory.Delete(fullProfile, true);
					return;
				}
				catch (Exception)
				{
				}
				await Task.Delay(1500);
			}
		});
	}

	private static void ProfileFoldersGarbageCollect()
	{
		Task.Run(delegate
		{
			try
			{
				string root = Config.GetProfilesFolderPath();
				if (!Directory.Exists(root))
				{
					return;
				}
				HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (DataRow row in new SqLiteBaseRepository().ReadData().Rows)
				{
					string id = Convert.ToString(row["sesionID"]);
					if (!string.IsNullOrWhiteSpace(id))
					{
						known.Add(id.Trim());
					}
				}
				foreach (string dir in Directory.GetDirectories(root))
				{
					string name = Path.GetFileName(dir);
					if (known.Contains(name) || !Guid.TryParse(name, out Guid _))
					{
						continue;
					}
					try
					{
						Directory.Delete(dir, true);
					}
					catch (Exception)
					{
					}
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("Profiles.GC", ex);
			}
		});
	}
}
