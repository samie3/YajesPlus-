using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;

// Group Finder web tool: runs the legacy GroupFinder search loop on a hidden instance
// and exposes its results to the WebView page through the group-finder.* bridge commands.
namespace HelloWhats;

public partial class WaSenderForm
{
	private static readonly bool toolGroupFinderRegistered = RegisterToolCommands("group-finder.", (form, type, payload) => form.ExecuteGroupFinderCommand(type, payload));

	private GroupFinder groupFinderForm;

	private BackgroundWorker groupFinderWorker;

	private string groupFinderKeyword = "";

	private bool groupFinderPendingDispose;

	private int groupFinderWatchdogToken;

	private const BindingFlags GroupFinderInstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic;

	private const BindingFlags GroupFinderStaticFlags = BindingFlags.Static | BindingFlags.NonPublic;

	private static string GroupFinderLabel(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteGroupFinderCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "group-finder.state":
			return new WebCommandResult { Data = GroupFinderSnapshot() };
		case "group-finder.search":
			return GroupFinderStart(payload);
		case "group-finder.stop":
			return GroupFinderStop();
		case "group-finder.clear":
			return GroupFinderClear();
		case "group-finder.export":
			return GroupFinderExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult GroupFinderStart(JObject payload)
	{
		string keyword = (payload.Value<string>("keyword") ?? "").Trim();
		if (keyword.Length == 0)
		{
			throw new InvalidOperationException(GroupFinderLabel("Type a keyword first.", "اكتب كلمة مفتاحية أولًا."));
		}
		if (keyword.Length > 120)
		{
			keyword = keyword.Substring(0, 120);
		}
		if (groupFinderForm != null && !groupFinderForm.IsDisposed && GroupFinderGetStatic<bool>("IsRunning"))
		{
			throw new InvalidOperationException(GroupFinderLabel("Stop the current search first.", "أوقف البحث الحالي أولًا."));
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				await GroupFinderWaitForIdle(20);
				GroupFinder form = EnsureGroupFinderForm();
				GroupFinderSetStatic("attempts", 0);
				GroupFinderSetStatic("group_no", 0);
				GroupFinderSetStatic("cntr", 0);
				DataGridView grid = (DataGridView)GroupFinderGetField(form, "dataGridView1");
				Label counter = (Label)GroupFinderGetField(form, "label1");
				grid.Rows.Clear();
				counter.Text = "0";
				((TextBox)GroupFinderGetField(form, "materialTextBox21")).Text = keyword;
				groupFinderKeyword = keyword;
				BackgroundWorker worker = new BackgroundWorker();
				GroupFinderSetField(form, "backgroundWorker1", worker);
				groupFinderWorker = worker;
				try
				{
					GroupFinderInvoke(form, "materialButton1_Click", form, EventArgs.Empty);
				}
				catch (Exception)
				{
					GroupFinderSetStatic("IsRunning", false);
					groupFinderWorker = null;
					throw;
				}
				GroupFinderStartWatchdog();
				return GroupFinderSnapshot();
			}
		};
	}

	private WebCommandResult GroupFinderStop()
	{
		groupFinderWatchdogToken++;
		GroupFinderSetStatic("IsRunning", false);
		return new WebCommandResult { Data = GroupFinderSnapshot() };
	}

	private WebCommandResult GroupFinderClear()
	{
		groupFinderWatchdogToken++;
		GroupFinderSetStatic("IsRunning", false);
		GroupFinder form = groupFinderForm;
		if (form != null && !form.IsDisposed)
		{
			try
			{
				((DataGridView)GroupFinderGetField(form, "dataGridView1")).Rows.Clear();
				((Label)GroupFinderGetField(form, "label1")).Text = "0";
			}
			catch (Exception)
			{
			}
			BackgroundWorker worker = groupFinderWorker;
			if (worker != null && worker.IsBusy)
			{
				groupFinderPendingDispose = true;
				groupFinderWorker = null;
				_ = GroupFinderDisposeWhenIdle(form, worker);
			}
			else
			{
				try
				{
					form.Dispose();
				}
				catch (Exception)
				{
				}
				groupFinderForm = null;
				groupFinderWorker = null;
				groupFinderPendingDispose = false;
			}
		}
		GroupFinderSetStatic("attempts", 0);
		GroupFinderSetStatic("group_no", 0);
		GroupFinderSetStatic("cntr", 0);
		groupFinderKeyword = "";
		return new WebCommandResult { Data = GroupFinderSnapshot() };
	}

	private WebCommandResult GroupFinderExport(JObject payload)
	{
		List<KeyValuePair<string, string>> rows = GroupFinderRows();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(GroupFinderLabel("Search for groups first.", "ابحث عن المجموعات أولًا."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = GroupFinderLabel("Save group links", "حفظ روابط المجموعات"),
				Filter = GroupFinderLabel("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = GroupFinderExcelName(groupFinderKeyword),
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", exported = 0 } };
			}
			path = dialog.FileName;
		}
		if (!path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
		{
			path += ".xlsx";
		}
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Sheet1");
			sheet.Cells[1, 1].Value = Strings.GroupName;
			sheet.Cells[1, 2].Value = Strings.Link;
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Key;
				sheet.Cells[index + 2, 2].Value = rows[index].Value;
			}
			sheet.Column(1).AutoFit();
			sheet.Column(2).AutoFit();
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path, exported = rows.Count } };
	}

	private static string GroupFinderExcelName(string keyword)
	{
		string name = string.IsNullOrWhiteSpace(keyword) ? "GroupFinder" : keyword.Trim();
		foreach (char invalid in Path.GetInvalidFileNameChars())
		{
			name = name.Replace(invalid, '_');
		}
		if (name.Length > 80)
		{
			name = name.Substring(0, 80);
		}
		return name + "_Group_Links.xlsx";
	}

	private GroupFinder EnsureGroupFinderForm()
	{
		if (groupFinderForm != null && !groupFinderForm.IsDisposed)
		{
			return groupFinderForm;
		}
		GroupFinder form = new GroupFinder(this);
		groupFinderForm = form;
		// The legacy form fills its grid from a background worker with Control.Invoke.
		// Create the handles up front so those updates can be marshalled while the form stays hidden.
		_ = form.Handle;
		_ = ((DataGridView)GroupFinderGetField(form, "dataGridView1")).Handle;
		_ = ((Label)GroupFinderGetField(form, "label1")).Handle;
		GroupFinderSetStatic("IsRunning", false);
		GroupFinderSetStatic("attempts", 0);
		GroupFinderSetStatic("group_no", 0);
		GroupFinderSetStatic("cntr", 0);
		return form;
	}

	private async Task GroupFinderWaitForIdle(int seconds)
	{
		DateTime deadline = DateTime.UtcNow.AddSeconds(seconds);
		while ((groupFinderWorker != null && groupFinderWorker.IsBusy) || groupFinderPendingDispose)
		{
			if (DateTime.UtcNow > deadline)
			{
				throw new InvalidOperationException(GroupFinderLabel("The previous search is still stopping. Try again in a moment.", "لا يزال البحث السابق يتوقف. أعد المحاولة بعد لحظات."));
			}
			await Task.Delay(200);
		}
	}

	private async Task GroupFinderDisposeWhenIdle(GroupFinder form, BackgroundWorker worker)
	{
		DateTime deadline = DateTime.UtcNow.AddSeconds(60);
		while (worker.IsBusy && DateTime.UtcNow < deadline)
		{
			await Task.Delay(250);
		}
		if (groupFinderForm != form)
		{
			return;
		}
		try
		{
			if (!form.IsDisposed)
			{
				form.Dispose();
			}
		}
		catch (Exception)
		{
		}
		groupFinderForm = null;
		groupFinderWorker = null;
		groupFinderPendingDispose = false;
	}

	private void GroupFinderStartWatchdog()
	{
		int token = ++groupFinderWatchdogToken;
		_ = GroupFinderWatchdogLoop(token);
	}

	private async Task GroupFinderWatchdogLoop(int token)
	{
		while (token == groupFinderWatchdogToken)
		{
			await Task.Delay(800);
			if (token != groupFinderWatchdogToken)
			{
				return;
			}
			try
			{
				if (!GroupFinderGetStatic<bool>("IsRunning"))
				{
					return;
				}
				if (GroupFinderGetStatic<int>("attempts") >= 6)
				{
					// The legacy loop has no exit once every source is exhausted; stop it instead of spinning.
					GroupFinderSetStatic("IsRunning", false);
					return;
				}
			}
			catch (Exception)
			{
				return;
			}
		}
	}

	private List<KeyValuePair<string, string>> GroupFinderRows()
	{
		List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>();
		if (groupFinderPendingDispose || groupFinderForm == null || groupFinderForm.IsDisposed)
		{
			return rows;
		}
		DataGridView grid = (DataGridView)GroupFinderGetField(groupFinderForm, "dataGridView1");
		foreach (DataGridViewRow row in grid.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string name = Convert.ToString(row.Cells[0].Value) ?? "";
			string link = Convert.ToString(row.Cells[1].Value) ?? "";
			if (name.Length == 0 && link.Length == 0)
			{
				continue;
			}
			rows.Add(new KeyValuePair<string, string>(name, link));
		}
		return rows;
	}

	private object GroupFinderSnapshot()
	{
		bool running = false;
		bool stopping = false;
		int attempts = 0;
		List<KeyValuePair<string, string>> rows = GroupFinderRows();
		if (groupFinderForm != null && !groupFinderForm.IsDisposed)
		{
			running = GroupFinderGetStatic<bool>("IsRunning");
			attempts = GroupFinderGetStatic<int>("attempts");
			stopping = !running && groupFinderWorker != null && groupFinderWorker.IsBusy;
		}
		return new
		{
			running,
			stopping,
			keyword = groupFinderKeyword,
			attempts,
			count = rows.Count,
			rows = rows.Select(row => new { name = row.Key, link = row.Value }).ToList()
		};
	}

	private static FieldInfo GroupFinderFieldInfo(string name, bool isStatic)
	{
		FieldInfo field = typeof(GroupFinder).GetField(name, (isStatic ? GroupFinderStaticFlags : GroupFinderInstanceFlags) | BindingFlags.Public);
		if (field == null)
		{
			throw new InvalidOperationException("Group Finder field not found: " + name);
		}
		return field;
	}

	private static object GroupFinderGetField(GroupFinder form, string name)
	{
		return GroupFinderFieldInfo(name, isStatic: false).GetValue(form);
	}

	private static void GroupFinderSetField(GroupFinder form, string name, object value)
	{
		GroupFinderFieldInfo(name, isStatic: false).SetValue(form, value);
	}

	private static T GroupFinderGetStatic<T>(string name)
	{
		return (T)GroupFinderFieldInfo(name, isStatic: true).GetValue(null);
	}

	private static void GroupFinderSetStatic(string name, object value)
	{
		GroupFinderFieldInfo(name, isStatic: true).SetValue(null, value);
	}

	private static void GroupFinderInvoke(GroupFinder form, string method, params object[] args)
	{
		MethodInfo info = typeof(GroupFinder).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		if (info == null)
		{
			throw new InvalidOperationException("Group Finder method not found: " + method);
		}
		try
		{
			info.Invoke(form, args);
		}
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			throw ex.InnerException;
		}
	}
}
