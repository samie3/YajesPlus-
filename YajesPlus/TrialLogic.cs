using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace YajesPlus;

/// <summary>
/// 1.0.30, owner's decision (26 Dec 2026): every device gets an automatic free trial of 3 days with every feature, with
/// no key and no sign-up. Pure rules (no files, no registry, no network), unit tested in tools/tests/trial; the saved
/// record and where it lives are <see cref="TrialClock"/>.
///
/// Full app (MSI / ZIP): during the trial the workspace opens without a key; afterwards an activation key is needed, as
/// before. Store edition: during the trial there is no daily cap (the other safety limits stay); afterwards sending is
/// locked until an activation key is entered (owner, 27 Dec 2026: nothing free after the trial, <c>StoreLogic.FreeDailyMessages</c> is 0).
///
/// The record: "v1|start|lastSeen|signature", start and lastSeen as UTC ticks, the signature an HMAC-SHA256 over the
/// three fields and the device id (a hash of the Windows machine id, <c>TrialClock.DeviceId</c>). A record
/// copied from another PC, edited by hand or with a bad signature does not give a new trial: it counts as an ended one.
/// The clock set back by more than a day (before the start, or before the last time the app saw the clock) also ends it.
/// </summary>
public static class TrialLogic
{
	public const int TrialDays = 3;

	public static readonly TimeSpan Length = TimeSpan.FromDays(TrialDays);

	/// <summary>How far the clock may go back before it counts as set back on purpose (time zone and clock fixes).</summary>
	public static readonly TimeSpan ClockSlack = TimeSpan.FromDays(1);

	private const string Version = "v1";

	// Not a secret from a determined person (it ships inside the app); it stops casual edits of the saved record.
	private static readonly byte[] SignKey = Encoding.UTF8.GetBytes("yajes-plus/trial/v1/7f3c9a1e-5b2d-4e8f-a6c4-91d0b2e7f835");

	public enum State
	{
		/// <summary>No record anywhere: this is the first start on this device; the trial starts now.</summary>
		Fresh,
		Active,
		Ended,
		/// <summary>A record exists but it is not ours or was changed: no trial (same as ended).</summary>
		Tampered,
		/// <summary>The clock was set back: no trial (same as ended).</summary>
		ClockBack
	}

	public sealed class Record
	{
		public DateTime StartUtc;
		public DateTime LastSeenUtc;
	}

	public sealed class Status
	{
		public State State;
		public DateTime StartUtc;
		public DateTime EndUtc;
		public TimeSpan Left;

		public bool Active => State == State.Fresh || State == State.Active;

		/// <summary>Whole days left, rounded up (2.1 days left = 3; the last hours = 1); 0 when over.</summary>
		public int DaysLeft => TrialLogic.DaysLeft(Left);

		/// <summary>Hours left, rounded up; 0 when over.</summary>
		public int HoursLeft => Left <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(Left.TotalHours);
	}

	public static int DaysLeft(TimeSpan left)
	{
		if (left <= TimeSpan.Zero)
		{
			return 0;
		}
		return Math.Min(TrialDays, Math.Max(1, (int)Math.Ceiling(left.TotalDays - 1e-9)));
	}

	/// <summary>
	/// The trial state from the records read from every place they are kept (null or "" for a place that has none).
	/// The earliest valid start wins (deleting one copy never moves the start), the latest last-seen time guards
	/// against the clock being set back.
	/// </summary>
	public static Status Evaluate(IEnumerable<string> savedRecords, string deviceId, DateTime nowUtc)
	{
		bool anyRecord = false;
		bool anyValid = false;
		DateTime start = DateTime.MaxValue;
		DateTime lastSeen = DateTime.MinValue;
		if (savedRecords != null)
		{
			foreach (string text in savedRecords)
			{
				if (string.IsNullOrWhiteSpace(text))
				{
					continue;
				}
				anyRecord = true;
				Record record = Parse(text, deviceId);
				if (record == null)
				{
					continue;
				}
				anyValid = true;
				if (record.StartUtc < start)
				{
					start = record.StartUtc;
				}
				if (record.LastSeenUtc > lastSeen)
				{
					lastSeen = record.LastSeenUtc;
				}
			}
		}
		if (!anyRecord)
		{
			return new Status { State = State.Fresh, StartUtc = nowUtc, EndUtc = nowUtc + Length, Left = Length };
		}
		if (!anyValid)
		{
			return new Status { State = State.Tampered, StartUtc = nowUtc, EndUtc = nowUtc, Left = TimeSpan.Zero };
		}
		return StatusAt(start, lastSeen, nowUtc);
	}

	/// <summary>The state at <paramref name="nowUtc"/> for a known start and last-seen time (also used between
	/// reads, so a trial that ends while the app is open ends on time).</summary>
	public static Status StatusAt(DateTime startUtc, DateTime lastSeenUtc, DateTime nowUtc)
	{
		DateTime end = startUtc + Length;
		if (nowUtc < startUtc - ClockSlack || (lastSeenUtc > DateTime.MinValue && nowUtc < lastSeenUtc - ClockSlack))
		{
			return new Status { State = State.ClockBack, StartUtc = startUtc, EndUtc = end, Left = TimeSpan.Zero };
		}
		TimeSpan left = end - nowUtc;
		if (left > Length)
		{
			// The clock is a little behind the start (inside the slack): never more than the full trial.
			left = Length;
		}
		if (left <= TimeSpan.Zero)
		{
			return new Status { State = State.Ended, StartUtc = startUtc, EndUtc = end, Left = TimeSpan.Zero };
		}
		return new Status { State = State.Active, StartUtc = startUtc, EndUtc = end, Left = left };
	}

	public static string Format(DateTime startUtc, DateTime lastSeenUtc, string deviceId)
	{
		string body = Version + "|" + startUtc.Ticks.ToString(CultureInfo.InvariantCulture) + "|" + lastSeenUtc.Ticks.ToString(CultureInfo.InvariantCulture);
		return body + "|" + Sign(body, deviceId);
	}

	/// <summary>The record, or null when it is not a valid record for this device.</summary>
	public static Record Parse(string text, string deviceId)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		string[] parts = text.Trim().Split('|');
		if (parts.Length != 4 || parts[0] != Version)
		{
			return null;
		}
		if (!long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out long startTicks)
			|| !long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out long seenTicks))
		{
			return null;
		}
		if (startTicks <= 0 || startTicks > DateTime.MaxValue.Ticks || seenTicks <= 0 || seenTicks > DateTime.MaxValue.Ticks)
		{
			return null;
		}
		string body = parts[0] + "|" + parts[1] + "|" + parts[2];
		if (!FixedEquals(Sign(body, deviceId), parts[3]))
		{
			return null;
		}
		return new Record { StartUtc = new DateTime(startTicks, DateTimeKind.Utc), LastSeenUtc = new DateTime(seenTicks, DateTimeKind.Utc) };
	}

	/// <summary>Full app: the workspace may open with a key, in the Store edition (data stays viewable, sending locked after the trial), or during the trial.</summary>
	public static bool WorkspaceAllowed(bool keyActive, bool storeEdition, bool trialActive)
	{
		return keyActive || storeEdition || trialActive;
	}

	/// <summary>Store edition: sending allowed (no daily cap) with a key or during the trial; otherwise sending is locked.</summary>
	public static bool StoreNoDailyCap(bool keyActive, bool trialActive)
	{
		return keyActive || trialActive;
	}

	private static string Sign(string body, string deviceId)
	{
		using HMACSHA256 hmac = new HMACSHA256(SignKey);
		byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body + "|" + (deviceId ?? "").Trim().ToLowerInvariant()));
		StringBuilder sb = new StringBuilder(hash.Length * 2);
		foreach (byte b in hash)
		{
			sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
		}
		return sb.ToString();
	}

	private static bool FixedEquals(string a, string b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		int diff = 0;
		for (int i = 0; i < a.Length; i++)
		{
			diff |= a[i] ^ b[i];
		}
		return diff == 0;
	}
}
