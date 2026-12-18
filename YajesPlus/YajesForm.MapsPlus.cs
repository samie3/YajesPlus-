using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using YajesPlus.Google;
using YajesPlus.GoogleMaps;
using YajesPlus.MapsPlus;

namespace YajesPlus;

// Yajes Plus 1.1.0 (feat/maps): WebUI commands for the "Maps power tools" page (WebUI/pages/maps-plus.js):
// duplicate clean-up, enrichment, whole-city grid settings and filtered export. Commands start with "maps-plus-".
public partial class YajesForm
{
	private const int MapsPlusPreviewMax = 200;

	private WebCommandResult ExecuteMapsPlusCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "maps-plus-state":
			return new WebCommandResult { Async = () => Task.Run(() => (object)MapsPlusState()) };
		case "maps-plus-settings-save":
			return MapsPlusSaveSettings(payload);
		case "maps-plus-clean":
			return new WebCommandResult { Async = () => Task.Run(() => MapsPlusClean()) };
		case "maps-plus-job-options-save":
			return MapsPlusSaveJobOptions(payload);
		case "maps-plus-grid-estimate":
			return new WebCommandResult { Data = new { tiles = MapsPlusEstimate(payload) } };
		case "maps-plus-tiles-reset":
			return MapsPlusResetTiles(payload);
		case "maps-plus-enrich":
			return MapsPlusStartEnrich(payload);
		case "maps-plus-enrich-stop":
			MapsPlusEnrichJob.RequestStop();
			return new WebCommandResult { Data = new { ok = true } };
		case "maps-plus-categories":
			return new WebCommandResult { Data = new { categories = new MapsPlusStore().Categories().Select(item => new { name = item.Key, count = item.Value }).ToList() } };
		case "maps-plus-preview":
			return new WebCommandResult { Async = () => Task.Run(() => MapsPlusPreview(payload)) };
		case "maps-plus-export":
			return MapsPlusExport(payload);
		case "maps-plus-open-link":
			MapsPlusOpenLink(payload.Value<string>("url") ?? "");
			return new WebCommandResult { Data = new { ok = true } };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>Opens a social profile found by enrichment in the browser (https and the six known networks only).</summary>
	private static void MapsPlusOpenLink(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return;
		}
		string host = uri.Host.ToLowerInvariant();
		string[] allowed = { "instagram.com", "facebook.com", "x.com", "linkedin.com", "tiktok.com", "snapchat.com" };
		if (allowed.Any(domain => host == domain || host.EndsWith("." + domain, StringComparison.Ordinal)))
		{
			System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
		}
	}

	private void MapsPlusForgetJob(string jobId)
	{
		try
		{
			new MapsPlusStore().DeleteJobData(jobId);
		}
		catch (Exception ex)
		{
			Utils.LogError("GoogleMaps", ex);
		}
	}

	private object MapsPlusState()
	{
		MapsPlusStore store = new MapsPlusStore();
		string country = MapsPlusPipeline.DefaultCountryCode();
		Dictionary<string, MapsPlusJobOptions> options = store.AllJobOptions();
		Dictionary<string, MapsPlusExtra> extras = store.AllExtras();
		MapsStore maps = new MapsStore(); // background thread: its own connection rather than the UI's MapsDb
		List<MapsPlaceRow> places = maps.QueryAllPlaces("");
		List<MapsJob> jobs = maps.ListJobs();
		return new
		{
			countryCode = country,
			mergeByPhone = store.MergeByPhone,
			duplicates = store.CountDuplicates(country),
			stats = new
			{
				places = places.Count,
				withPhone = places.Count(row => row.Phone.Length > 0),
				withWebsite = places.Count(row => row.Website.Length > 0),
				withEmail = places.Count(row => row.Emails.Length > 0),
				validEmail = places.Count(row => MapsPlusExtraOf(extras, row.Key).EmailStatus == MapsEmailStatus.Valid),
				withSocial = places.Count(row => MapsPlusExtraOf(extras, row.Key).Socials.Count > 0)
			},
			enrich = new { running = MapsPlusEnrichJob.Running, done = MapsPlusEnrichJob.Done, total = MapsPlusEnrichJob.Total },
			cities = MapsGrid.Cities.Select(city => new { id = city.Id, en = city.NameEn, ar = city.NameAr, lat = city.Latitude, lng = city.Longitude, radiusKm = city.RadiusKm, tileKm = city.TileKm }).ToList(),
			limits = new { minRadiusKm = MapsGrid.MinRadiusKm, maxRadiusKm = MapsGrid.MaxRadiusKm, minTileKm = MapsGrid.MinTileKm, maxTileKm = MapsGrid.MaxTileKm, maxTiles = MapsGrid.MaxTiles },
			jobs = jobs.Select(job =>
			{
				MapsPlusJobOptions item = options.TryGetValue(job.Id, out MapsPlusJobOptions found) ? found : new MapsPlusJobOptions { JobId = job.Id };
				List<MapsPlusTileRow> tiles = item.Grid ? store.GetTiles(job.Id) : new List<MapsPlusTileRow>();
				return new
				{
					id = job.Id,
					name = job.Name,
					status = job.Status,
					running = IsMapsJobActive(job.Id),
					engineEmail = job.Email,
					enrich = item.Enrich,
					grid = item.Grid,
					city = item.City,
					latitude = item.Latitude,
					longitude = item.Longitude,
					radiusKm = item.RadiusKm,
					tileKm = item.TileKm,
					zoom = item.Zoom,
					effectiveZoom = item.EffectiveZoom,
					lastMerged = item.LastMerged,
					lastEnriched = item.LastEnriched,
					tiles = new
					{
						total = item.Grid && tiles.Count == 0 ? MapsGrid.Plan(item.Latitude, item.Longitude, item.RadiusKm, item.TileKm).Count : tiles.Count,
						done = tiles.Count(tile => tile.Status == "done"),
						failed = tiles.Count(tile => tile.Status == "failed"),
						running = tiles.Count(tile => tile.Status == "running")
					}
				};
			}).ToList()
		};
	}

	private static MapsPlusExtra MapsPlusExtraOf(Dictionary<string, MapsPlusExtra> extras, string key)
	{
		return extras.TryGetValue(key, out MapsPlusExtra extra) ? extra : new MapsPlusExtra { Key = key };
	}

	private WebCommandResult MapsPlusSaveSettings(JObject payload)
	{
		MapsPlusStore store = new MapsPlusStore();
		if (payload["mergeByPhone"] != null)
		{
			store.MergeByPhone = payload.Value<bool>("mergeByPhone");
		}
		return new WebCommandResult { Async = () => Task.Run(() => (object)new { state = MapsPlusState() }) };
	}

	private object MapsPlusClean()
	{
		if (MapsPlusAnyRunActive())
		{
			throw new InvalidOperationException(MapsJobRules.Text("Wait for the running Google Maps search to finish, then clean duplicates.", "انتظر حتى ينتهي بحث Google Maps الجاري، ثم نظّف المكررات."));
		}
		MapsPlusStore store = new MapsPlusStore();
		string country = MapsPlusPipeline.DefaultCountryCode();
		int phones = store.NormalizePhones(null, country);
		MapsMergeResult result = store.MergeDuplicates(country, "");
		MapsLog.Write("dedupe", "Manual clean-up: " + phones.ToString(CultureInfo.InvariantCulture) + " phone(s) normalised, " + result.Merged.ToString(CultureInfo.InvariantCulture) + " duplicate(s) merged.");
		return new { merged = result.Merged, groups = result.Groups, phones = phones, state = MapsPlusState() };
	}

	private bool MapsPlusAnyRunActive()
	{
		lock (mapsRuns)
		{
			return mapsRuns.Count > 0;
		}
	}

	private WebCommandResult MapsPlusSaveJobOptions(JObject payload)
	{
		string jobId = payload.Value<string>("jobId") ?? "";
		MapsJob job = MapsDb.GetJob(jobId);
		if (job == null)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This search no longer exists.", "لم يعد هذا البحث موجودًا."));
		}
		if (IsMapsJobActive(jobId))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before changing it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل تعديله."));
		}
		MapsPlusStore store = new MapsPlusStore();
		MapsPlusJobOptions options = store.GetJobOptions(jobId);
		options.Enrich = payload.Value<bool?>("enrich") ?? false;
		options.Grid = payload.Value<bool?>("grid") ?? false;
		options.City = (payload.Value<string>("city") ?? "").Trim();
		if (options.City.Length > 40)
		{
			options.City = options.City.Substring(0, 40);
		}
		options.Latitude = payload.Value<double?>("latitude") ?? 0;
		options.Longitude = payload.Value<double?>("longitude") ?? 0;
		options.RadiusKm = payload.Value<double?>("radiusKm") ?? 10;
		options.TileKm = payload.Value<double?>("tileKm") ?? 3;
		options.Zoom = payload.Value<int?>("zoom") ?? 0;
		if (options.Grid)
		{
			MapsPlusValidateGrid(options);
		}
		bool planChanged = store.SaveJobOptions(options);
		if (planChanged && (job.Status == "paused" || job.Status == "failed" || job.Status == "cancelled"))
		{
			// A new area cannot resume the old one: the next start begins again.
			job.ResultsFile = "";
			job.Status = "idle";
			job.ModifiedAt = MapsStore.Timestamp();
			MapsDb.SaveJob(job);
		}
		return new WebCommandResult { Async = () => Task.Run(() => (object)new { state = MapsPlusState() }) };
	}

	private static void MapsPlusValidateGrid(MapsPlusJobOptions options)
	{
		if (options.Latitude < -85 || options.Latitude > 85 || options.Longitude < -180 || options.Longitude > 180 || (options.Latitude == 0 && options.Longitude == 0))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Choose a city or enter the centre's latitude and longitude.", "اختر مدينة أو أدخل خط العرض وخط الطول للمركز."));
		}
		if (options.RadiusKm < MapsGrid.MinRadiusKm || options.RadiusKm > MapsGrid.MaxRadiusKm)
		{
			throw new InvalidOperationException(MapsJobRules.Text(
				"The radius must be between " + MapsGrid.MinRadiusKm.ToString(CultureInfo.InvariantCulture) + " and " + MapsGrid.MaxRadiusKm.ToString(CultureInfo.InvariantCulture) + " km.",
				"يجب أن يكون نصف القطر بين " + MapsGrid.MinRadiusKm.ToString(CultureInfo.InvariantCulture) + " و" + MapsGrid.MaxRadiusKm.ToString(CultureInfo.InvariantCulture) + " كم."));
		}
		if (options.TileKm < MapsGrid.MinTileKm || options.TileKm > MapsGrid.MaxTileKm)
		{
			throw new InvalidOperationException(MapsJobRules.Text(
				"The tile size must be between " + MapsGrid.MinTileKm.ToString(CultureInfo.InvariantCulture) + " and " + MapsGrid.MaxTileKm.ToString(CultureInfo.InvariantCulture) + " km.",
				"يجب أن يكون حجم المربع بين " + MapsGrid.MinTileKm.ToString(CultureInfo.InvariantCulture) + " و" + MapsGrid.MaxTileKm.ToString(CultureInfo.InvariantCulture) + " كم."));
		}
		if (options.Zoom != 0 && (options.Zoom < 10 || options.Zoom > 18))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Zoom must be Auto or between 10 and 18.", "يجب أن يكون التكبير تلقائيًا أو بين 10 و18."));
		}
		int count = MapsGrid.Plan(options.Latitude, options.Longitude, options.RadiusKm, options.TileKm).Count;
		if (count > MapsGrid.MaxTiles)
		{
			throw new InvalidOperationException(MapsJobRules.Text(
				"That makes " + count.ToString(CultureInfo.InvariantCulture) + " tiles; the limit is " + MapsGrid.MaxTiles.ToString(CultureInfo.InvariantCulture) + ". Use bigger tiles or a smaller radius.",
				"هذا ينتج " + count.ToString(CultureInfo.InvariantCulture) + " مربعًا والحد " + MapsGrid.MaxTiles.ToString(CultureInfo.InvariantCulture) + ". كبّر المربعات أو صغّر نصف القطر."));
		}
	}

	private static int MapsPlusEstimate(JObject payload)
	{
		double latitude = payload.Value<double?>("latitude") ?? 0;
		double longitude = payload.Value<double?>("longitude") ?? 0;
		double radius = payload.Value<double?>("radiusKm") ?? 0;
		double tile = payload.Value<double?>("tileKm") ?? 0;
		if (tile < MapsGrid.MinTileKm || radius <= 0 || radius > MapsGrid.MaxRadiusKm)
		{
			return 0;
		}
		return MapsGrid.Plan(latitude, longitude, radius, tile).Count;
	}

	private WebCommandResult MapsPlusResetTiles(JObject payload)
	{
		string jobId = payload.Value<string>("jobId") ?? "";
		if (IsMapsJobActive(jobId))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before changing it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل تعديله."));
		}
		new MapsPlusStore().ResetTiles(jobId);
		return new WebCommandResult { Async = () => Task.Run(() => (object)new { state = MapsPlusState() }) };
	}

	private WebCommandResult MapsPlusStartEnrich(JObject payload)
	{
		bool onlyMissing = payload.Value<bool?>("onlyMissing") ?? true;
		if (!MapsPlusEnrichJob.TryStart())
		{
			throw new InvalidOperationException(MapsJobRules.Text("Enrichment is already running.", "الإثراء يعمل بالفعل."));
		}
		Task.Run(() =>
		{
			int improved = 0;
			int total = 0;
			string error = "";
			try
			{
				MapsPlusStore store = new MapsPlusStore();
				List<MapsPlusStore.EnrichCandidate> candidates = store.EnrichCandidates(null, onlyMissing);
				total = candidates.Count;
				MapsPlusEnrichJob.Report(0, total);
				int lastPercent = -1;
				improved = MapsEnricher.Run(store, candidates, MapsPlusEnrichJob.StopRequested, (done, count) =>
				{
					MapsPlusEnrichJob.Report(done, count);
					int percent = done * 100 / Math.Max(1, count);
					if (percent != lastPercent)
					{
						lastPercent = percent;
						MapsPlusPost(new { type = "maps-plus", kind = "enrich", running = true, done = done, total = count });
					}
				});
			}
			catch (Exception ex)
			{
				Utils.LogError("GoogleMaps", ex);
				error = MapsJobRules.Text("Enrichment stopped: ", "توقف الإثراء: ") + ex.Message;
			}
			finally
			{
				bool stopped = MapsPlusEnrichJob.StopRequested();
				MapsPlusEnrichJob.Finish();
				MapsPlusPost(new { type = "maps-plus", kind = "enrich-finished", running = false, done = MapsPlusEnrichJob.Done, total = total, improved = improved, stopped = stopped, error = error });
			}
		});
		return new WebCommandResult { Data = new { started = true } };
	}

	private void MapsPlusPost(object payload)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		try
		{
			BeginInvoke(new Action(() => PostMapsEvent(payload)));
		}
		catch (InvalidOperationException)
		{
		}
	}

	// ----- Filtered preview and export -------------------------------------------------------

	private sealed class MapsPlusLead
	{
		public MapsPlaceRow Row;
		public MapsPlusExtra Extra;
	}

	private static MapsExportFilter MapsPlusFilter(JObject payload)
	{
		JObject filters = payload["filters"] as JObject ?? new JObject();
		MapsExportFilter filter = new MapsExportFilter
		{
			Query = filters.Value<string>("q") ?? "",
			MinRating = filters.Value<double?>("minRating") ?? 0,
			MinReviews = filters.Value<int?>("minReviews") ?? 0,
			HasWebsite = filters.Value<bool?>("hasWebsite") ?? false,
			HasPhone = filters.Value<bool?>("hasPhone") ?? false,
			HasEmail = filters.Value<bool?>("hasEmail") ?? false,
			ValidEmailOnly = filters.Value<bool?>("validEmail") ?? false,
			HasSocial = filters.Value<bool?>("hasSocial") ?? false
		};
		if (filters["categories"] is JArray categories)
		{
			filter.Categories = categories.Select(item => item.ToString().Trim()).Where(item => item.Length > 0).Take(100).ToList();
		}
		return filter;
	}

	private List<MapsPlusLead> MapsPlusFilteredLeads(MapsExportFilter filter)
	{
		Dictionary<string, MapsPlusExtra> extras = new MapsPlusStore().AllExtras();
		return new MapsStore().QueryAllPlaces(filter.Query)
			.Select(row => new MapsPlusLead { Row = row, Extra = MapsPlusExtraOf(extras, row.Key) })
			.Where(lead => filter.Matches(lead.Row.Rating, lead.Row.ReviewCount, lead.Row.Website, lead.Row.Phone, lead.Row.Emails, lead.Extra.EmailStatus, lead.Row.Category, lead.Extra.Socials.Count > 0))
			.ToList();
	}

	private object MapsPlusPreview(JObject payload)
	{
		List<MapsPlusLead> leads = MapsPlusFilteredLeads(MapsPlusFilter(payload));
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = Math.Min(MapsPlusPreviewMax, Math.Max(1, payload.Value<int?>("limit") ?? 50));
		return new
		{
			total = leads.Count,
			offset = offset,
			limit = limit,
			rows = leads.Skip(offset).Take(limit).Select(lead => new
			{
				key = lead.Row.Key,
				title = lead.Row.Title,
				category = lead.Row.Category,
				phone = lead.Row.Phone,
				phoneRaw = lead.Extra.PhoneRaw,
				website = lead.Row.Website,
				emails = lead.Row.Emails,
				emailStatus = lead.Extra.EmailStatus,
				emailChecks = lead.Extra.EmailChecks,
				socials = lead.Extra.Socials,
				rating = lead.Row.Rating,
				reviews = lead.Row.ReviewCount,
				address = lead.Row.Address,
				link = lead.Row.Link
			}).ToList()
		};
	}

	private static string MapsPlusStatusLabel(string status)
	{
		switch (status)
		{
		case MapsEmailStatus.Valid:
			return MapsJobRules.Text("Valid", "صالح");
		case MapsEmailStatus.NoMx:
			return MapsJobRules.Text("No mail server", "لا يوجد خادم بريد");
		case MapsEmailStatus.Invalid:
			return MapsJobRules.Text("Invalid", "غير صالح");
		case MapsEmailStatus.Unknown:
			return MapsJobRules.Text("Not verified", "لم يتم التحقق");
		default:
			return "";
		}
	}

	private static List<string> MapsPlusHeaders(bool arabic)
	{
		List<string> header = arabic
			? new List<string> { "النشاط", "التصنيف", "الجوال", "الموقع", "البريد", "العنوان", "التقييم", "المراجعات", "خط العرض", "خط الطول", "رابط قوقل ماب", "معرّف المكان", "أول ظهور", "آخر ظهور", "مرات الظهور" }
			: MapsExportHeaders.ToList();
		header.AddRange(arabic
			? new[] { "الجوال كما في قوقل ماب", "حالة البريد", "Instagram", "Facebook", "X", "LinkedIn", "TikTok", "Snapchat" }
			: new[] { "Phone as on Google Maps", "Email status", "Instagram", "Facebook", "X", "LinkedIn", "TikTok", "Snapchat" });
		return header;
	}

	private static List<string> MapsPlusCells(MapsPlusLead lead)
	{
		List<string> cells = MapsExportCells(lead.Row).ToList();
		cells.Add(lead.Extra.PhoneRaw);
		cells.Add(MapsPlusStatusLabel(lead.Extra.EmailStatus));
		foreach (string network in MapsSiteParser.Networks)
		{
			cells.Add(lead.Extra.Socials.TryGetValue(network, out string url) ? url : "");
		}
		return cells;
	}

	private WebCommandResult MapsPlusExport(JObject payload)
	{
		string format = (payload.Value<string>("format") ?? "csv").ToLowerInvariant();
		List<MapsPlusLead> leads = MapsPlusFilteredLeads(MapsPlusFilter(payload));
		if (leads.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("No leads match these filters.", "لا توجد نتائج تطابق هذه الفلاتر."));
		}
		bool arabic = Strings.IsRTL();
		List<string> header = MapsPlusHeaders(arabic);
		if (format == "sheets")
		{
			string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			string title = MapsJobRules.Text("Yajes Plus leads (filtered) ", "نتائج ياجس بلس (مفلترة) ") + stamp;
			string tab = MapsJobRules.Text("Leads", "النتائج");
			List<IList<string>> rows = leads.Select(lead => (IList<string>)MapsPlusCells(lead)).ToList();
			return new WebCommandResult
			{
				Async = () => GoogleRun(async () =>
				{
					GoogleSheetResult sheet = await GoogleApi.CreateSheetAsync(title, tab, header, rows, arabic);
					GoogleOpenUrl(sheet.Url);
					return new { format = "sheets", url = sheet.Url, count = sheet.Rows, cancelled = false };
				})
			};
		}
		bool excel = format == "xlsx";
		string stampName = DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = MapsJobRules.Text("Export Google Maps leads", "تصدير نتائج Google Maps"),
			Filter = excel ? "Excel workbook (*.xlsx)|*.xlsx" : "CSV file (*.csv)|*.csv",
			FileName = "yajes-maps-leads-" + stampName + (excel ? ".xlsx" : ".csv"),
			OverwritePrompt = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", count = 0, format = format } };
			}
			if (excel)
			{
				MapsPlusWriteExcel(dialog.FileName, header, leads, arabic);
			}
			else
			{
				using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
				{
					writer.WriteLine(string.Join(",", header.Select(CsvEscape)));
					foreach (MapsPlusLead lead in leads)
					{
						writer.WriteLine(string.Join(",", MapsPlusCells(lead).Select(MapsCsvCell).Select(CsvEscape)));
					}
				}
			}
			return new WebCommandResult { Data = new { cancelled = false, path = dialog.FileName, count = leads.Count, format = format } };
		}
	}

	private static void MapsPlusWriteExcel(string path, List<string> header, List<MapsPlusLead> leads, bool arabic)
	{
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		if (File.Exists(path))
		{
			File.Delete(path);
		}
		using (ExcelPackage package = new ExcelPackage(new FileInfo(path)))
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add(arabic ? "النتائج" : "Leads");
			sheet.View.RightToLeft = arabic;
			for (int column = 0; column < header.Count; column++)
			{
				sheet.Cells[1, column + 1].Value = header[column];
			}
			sheet.Row(1).Style.Font.Bold = true;
			int row = 2;
			foreach (MapsPlusLead lead in leads)
			{
				List<string> cells = MapsPlusCells(lead);
				for (int column = 0; column < cells.Count; column++)
				{
					string value = MapsCsvCell(cells[column]);
					double number;
					// Rating, reviews and coordinates stay numbers so Excel can sort and filter them.
					if ((column == 6 || column == 7 || column == 8 || column == 9) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
					{
						sheet.Cells[row, column + 1].Value = number;
					}
					else
					{
						sheet.Cells[row, column + 1].Value = value;
					}
				}
				row++;
			}
			sheet.View.FreezePanes(2, 1);
			if (row > 2)
			{
				sheet.Cells[1, 1, row - 1, header.Count].AutoFilter = true;
			}
			package.Save();
		}
	}
}
