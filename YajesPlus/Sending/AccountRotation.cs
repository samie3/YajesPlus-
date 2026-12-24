using System;
using System.Collections.Generic;
using System.Linq;

namespace YajesPlus;

/// <summary>One sending account as the rotation sees it.</summary>
internal sealed class RotationAccount
{
	public string Id = "";

	public string Name = "";

	/// <summary>Confirmed signed in right now (registry status "connected").</summary>
	public bool Ready;

	/// <summary>Messages it may still send today (daily limit per number minus what it sent today). int.MaxValue = no
	/// limit.</summary>
	public int Remaining = int.MaxValue;

	/// <summary>Recipients sent from it in this run.</summary>
	public int Used;

	/// <summary>Why it was left out ("logged-out", "error", "daily limit"), for the run log.</summary>
	public string SkipReason = "";

	public bool Usable => Ready && Remaining > 0;
}

/// <summary>
/// 1.0.23: which account sends to the next recipient of a multi-number campaign. Pure logic, unit tested
/// (tools/tests/campaign-engine).
///
/// The campaign's plan (switch every N recipients, least used first) gives each recipient a planned sender. At send
/// time the planned sender is used when it is ready and still has daily capacity. Otherwise the recipient goes to the
/// next ready account with capacity (fewest sends in this run first, then the campaign's account order), so a
/// signed-out or restricted number never stalls the campaign. When no account can send, the answer is null and the
/// run holds (signed out) or stops for the day (every number at its daily limit).
/// </summary>
internal static class AccountRotation
{
	/// <summary>Plans a sender for every recipient: blocks of <paramref name="switchEvery"/> recipients per account, in
	/// account order, the same spread as the old RunSingle loop (which this replaces). Returns account ids.</summary>
	public static List<string> Plan(IList<string> accountIds, int recipients, int switchEvery)
	{
		List<string> plan = new List<string>(Math.Max(0, recipients));
		List<string> ids = (accountIds ?? new List<string>()).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
		if (ids.Count == 0)
		{
			for (int i = 0; i < recipients; i++)
			{
				plan.Add("");
			}
			return plan;
		}
		int block = Math.Max(1, switchEvery);
		for (int i = 0; i < recipients; i++)
		{
			plan.Add(ids[(i / block) % ids.Count]);
		}
		return plan;
	}

	/// <summary>The account that sends to this recipient now: the planned one when usable, else the next usable one.
	/// Null when none can send.</summary>
	public static RotationAccount Pick(IList<RotationAccount> accounts, string plannedId)
	{
		if (accounts == null || accounts.Count == 0)
		{
			return null;
		}
		RotationAccount planned = accounts.FirstOrDefault(a => string.Equals(a.Id, plannedId, StringComparison.Ordinal));
		if (planned != null && planned.Usable)
		{
			return planned;
		}
		RotationAccount best = null;
		int bestOrder = int.MaxValue;
		for (int i = 0; i < accounts.Count; i++)
		{
			RotationAccount candidate = accounts[i];
			if (!candidate.Usable)
			{
				continue;
			}
			if (best == null || candidate.Used < best.Used || (candidate.Used == best.Used && i < bestOrder))
			{
				best = candidate;
				bestOrder = i;
			}
		}
		return best;
	}

	/// <summary>Counts one confirmed send from this account.</summary>
	public static void Sent(RotationAccount account)
	{
		if (account == null)
		{
			return;
		}
		account.Used++;
		if (account.Remaining != int.MaxValue && account.Remaining > 0)
		{
			account.Remaining--;
		}
	}

	/// <summary>1.0.28: recipients still to send per account, counted by their planned sender (the plan above, updated
	/// when a recipient is moved to another account at send time). Done recipients and recipients with no planned
	/// sender are not counted. The send loop may still move a waiting recipient to another account (signed out, daily
	/// limit), so this is the plan as it stands now, not a promise.</summary>
	public static Dictionary<string, int> PendingByAccount(IEnumerable<KeyValuePair<string, bool>> plannedAndDone)
	{
		Dictionary<string, int> map = new Dictionary<string, int>(StringComparer.Ordinal);
		if (plannedAndDone == null)
		{
			return map;
		}
		foreach (KeyValuePair<string, bool> recipient in plannedAndDone)
		{
			if (recipient.Value || string.IsNullOrEmpty(recipient.Key))
			{
				continue;
			}
			map[recipient.Key] = map.TryGetValue(recipient.Key, out int count) ? count + 1 : 1;
		}
		return map;
	}

	/// <summary>Why nobody can send: "daily-limit" when every ready account used its day, "not-ready" otherwise.</summary>
	public static string Blocked(IList<RotationAccount> accounts)
	{
		if (accounts == null || accounts.Count == 0)
		{
			return "not-ready";
		}
		bool anyReady = accounts.Any(a => a.Ready);
		return anyReady && accounts.Where(a => a.Ready).All(a => a.Remaining <= 0) ? "daily-limit" : "not-ready";
	}
}
