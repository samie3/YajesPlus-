using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace YajesPlus.GoogleMaps;

internal static class MapsJobRules
{
	public const int MaxQueries = 50;
	public const int MaxQueryLength = 200;
	public const int MaxNameLength = 80;

	internal static string Text(string english, string arabic)
	{
		return Strings.IsRTL() ? arabic : english;
	}
	public const int MinDepth = 1;
	public const int MaxDepth = 200;

	public static MapsJob FromPayload(JObject payload, MapsJob existing)
	{
		string requestedId = payload.Value<string>("id") ?? "";
		MapsJob job = existing ?? new MapsJob
		{
			Id = requestedId.Length > 0 ? requestedId : Guid.NewGuid().ToString("N"),
			CreatedAt = MapsStore.Timestamp(),
			Status = "idle"
		};
		job.Name = payload.Value<string>("name") ?? "";
		job.Queries = ParseQueries(ReadLines(payload["queries"]));
		job.Depth = payload.Value<int?>("depth") ?? 10;
		job.Lang = payload.Value<string>("lang") ?? "en";
		job.Email = payload.Value<bool?>("email") ?? false;
		job.Daily = payload.Value<bool?>("daily") ?? false;
		Validate(job);
		job.ModifiedAt = MapsStore.Timestamp();
		return job;
	}

	public static IEnumerable<string> ReadLines(JToken token)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return Enumerable.Empty<string>();
		}
		if (token.Type == JTokenType.Array)
		{
			return ((JArray)token).Select(item => item.ToString());
		}
		return new[] { token.ToString() };
	}

	public static List<string> ParseQueries(IEnumerable<string> values)
	{
		List<string> result = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string raw in values ?? Enumerable.Empty<string>())
		{
			foreach (string line in (raw ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
			{
				string query = line.Trim();
				if (query.Length > 0 && seen.Add(query))
				{
					result.Add(query);
				}
			}
		}
		return result;
	}

	public static void Validate(MapsJob job)
	{
		if (string.IsNullOrWhiteSpace(job.Id))
		{
			job.Id = Guid.NewGuid().ToString("N");
		}
		job.Name = (job.Name ?? "").Trim();
		if (job.Queries.Count == 0)
		{
			throw new InvalidOperationException(Text("Add at least one search.", "أضف عبارة بحث واحدة على الأقل."));
		}
		if (job.Queries.Count > MaxQueries)
		{
			throw new InvalidOperationException(Text("Use at most " + MaxQueries + " searches in one job.", "استخدم " + MaxQueries + " عبارة بحث كحد أقصى في المهمة الواحدة."));
		}
		if (job.Queries.Any(query => query.Length > MaxQueryLength))
		{
			throw new InvalidOperationException(Text("Each search must be " + MaxQueryLength + " characters or fewer.", "يجب ألا تتجاوز كل عبارة بحث " + MaxQueryLength + " حرفًا."));
		}
		if (job.Depth < MinDepth || job.Depth > MaxDepth)
		{
			throw new InvalidOperationException(Text("Scroll depth must be between " + MinDepth + " and " + MaxDepth + ".", "يجب أن يكون عمق التمرير بين " + MinDepth + " و" + MaxDepth + "."));
		}
		job.Lang = job.Lang == "ar" ? "ar" : "en";
		if (job.Name.Length == 0)
		{
			job.Name = job.Queries[0];
		}
		if (job.Name.Length > MaxNameLength)
		{
			job.Name = job.Name.Substring(0, MaxNameLength);
		}
	}
}
