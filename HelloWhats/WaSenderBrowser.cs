using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TradeWright.UI.Forms;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using WASender;

namespace HelloWhats;

public class WaSenderBrowser : Form
{
	public List<ConnectedAccountModel> selectedAccounts;

	private IContainer components;

	private Label label1;

	public TabControlExtra tabControl1;

	public bool isMultiMode { get; set; }

	public string sessionId { get; set; }

	public MainUC singleMainUC { get; private set; }

	public WaSenderBrowser(List<ConnectedAccountModel> _selectedAccounts)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		isMultiMode = true;
		sessionId = "";
		selectedAccounts = _selectedAccounts;
	}

	private void init()
	{
		Utils.ApplyBranding(this, Strings.Browser);
	}

	public WaSenderBrowser()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		isMultiMode = false;
		sessionId = "";
	}

	public WaSenderBrowser(bool _isMultiMode = false)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		isMultiMode = _isMultiMode;
	}

	public WaSenderBrowser(string _sessionId = "")
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		isMultiMode = false;
		sessionId = _sessionId;
	}

	private void Browser_Load(object sender, EventArgs e)
	{
		base.Icon = Strings.AppIcon;
		init();
		tabControl1.DisplayStyle = TradeWright.UI.Forms.TabStyle.None;
		tabControl1.Visible = false;
		label1.Text = Strings.Loding;
		label1.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
		label1.ForeColor = Color.FromArgb(52, 64, 84);
		CheckForSessions();
		tabControl1.SelectedIndexChanged += delegate
		{
			InitializeSelectedTab();
		};
		InitializeSelectedTab();
	}

	private void InitializeSelectedTab()
	{
		if (singleMainUC != null)
		{
			singleMainUC.EnsureInitialized();
			return;
		}
		if (tabControl1 == null || tabControl1.SelectedTab == null)
		{
			return;
		}
		Control[] found = tabControl1.SelectedTab.Controls.Find("MainUC", searchAllChildren: false);
		if (found.Length > 0 && found[0] is MainUC main)
		{
			main.EnsureInitialized();
		}
	}

	private void CheckForSessions()
	{
		DataTable dataTable = new SqLiteBaseRepository().ReadData();
		if (dataTable.Rows.Count == 0)
		{
			new SqLiteBaseRepository().AddSession("Profile1", null, setDefault: true);
		}
		if (!isMultiMode && (sessionId == null || sessionId == ""))
		{
			dataTable = new SqLiteBaseRepository().ReadData(getOnlyDefault: true);
		}
		else if (sessionId != null && sessionId != "")
		{
			dataTable = new SqLiteBaseRepository().getBySessionId(sessionId);
		}
		else
		{
			dataTable = new SqLiteBaseRepository().ReadData();
			if (selectedAccounts != null && selectedAccounts.Count() > 0)
			{
				DataTable dataTable2 = new DataTable();
				dataTable2.Columns.Add("Id");
				dataTable2.Columns.Add("sessionName");
				dataTable2.Columns.Add("sesionId");
				dataTable2.Columns.Add("isDefault");
				dataTable2.Columns.Add("Proxy_Enabled");
				dataTable2.Columns.Add("Proxy_Server");
				dataTable2.Columns.Add("Proxy_Port");
				dataTable2.Columns.Add("Proxy_UserName");
				dataTable2.Columns.Add("Proxy_Password");
				foreach (DataRow item in dataTable.Rows)
				{
					int num = selectedAccounts.Where((ConnectedAccountModel x) => x.ID == item["ID"].ToString()).Count();
					if (num > 0)
					{
						DataRow dataRow = dataTable2.NewRow();
						dataRow["ID"] = item["ID"];
						dataRow["sessionName"] = item["sessionName"];
						dataRow["sesionId"] = item["sesionId"];
						dataRow["isDefault"] = item["isDefault"];
						dataRow["Proxy_Enabled"] = item["Proxy_Enabled"];
						dataRow["Proxy_Server"] = item["Proxy_Server"];
						dataRow["Proxy_Port"] = item["Proxy_Port"];
						dataRow["Proxy_UserName"] = item["Proxy_UserName"];
						dataRow["Proxy_Password"] = item["Proxy_Password"];
						dataTable2.Rows.Add(dataRow);
					}
				}
				dataTable = dataTable2;
			}
		}
		if (dataTable.Rows.Count > 0)
		{
			label1.Visible = false;
		}
		else
		{
			tabControl1.Hide();
			label1.Text = "1) " + Strings.YouhaventaddedanyaccountyetToaddnewaccountpleaseuseACCOUNTSbutton + Environment.NewLine + "2) " + Strings.PrimaryInstruction;
		}
		try
		{
			dataTable.DefaultView.Sort = "isDefault desc";
			dataTable = dataTable.DefaultView.ToTable();
		}
		catch (Exception)
		{
		}
		bool useDirect = !isMultiMode && dataTable.Rows.Count == 1;
		if (dataTable.Rows.Count > 0 && !useDirect)
		{
			tabControl1.Visible = true;
			tabControl1.Show();
		}
		else
		{
			tabControl1.Visible = false;
		}
		foreach (DataRow item2 in dataTable.Rows)
		{
			if (useDirect)
			{
				int directProxy = 0;
				try
				{
					directProxy = Convert.ToInt32(item2["Proxy_Enabled"]);
				}
				catch (Exception ex)
				{
					Utils.LogError("WaSenderBrowser", ex);
				}
				ProxyModel directProxyModel = null;
				if (directProxy == 1)
				{
					try
					{
						directProxyModel = new ProxyModel
						{
							Proxy_Server = item2["Proxy_Server"].ToString(),
							Proxy_Port = item2["Proxy_Port"].ToString(),
							Proxy_UserName = item2["Proxy_UserName"].ToString(),
							Proxy_Password = Utils.UnprotectSecret(item2["Proxy_Password"].ToString())
						};
					}
					catch (Exception)
					{
					}
				}
				singleMainUC = new MainUC(item2["sesionID"].ToString(), directProxyModel);
				singleMainUC.Dock = DockStyle.Fill;
				Controls.Add(singleMainUC);
				singleMainUC.BringToFront();
				return;
			}
			bool flag = false;
			List<string> list = new List<string>();
			foreach (TabPage tabPage3 in tabControl1.TabPages)
			{
				list.Add(tabPage3.Text);
			}
			int num2 = list.Where((string _) => _ == item2["sessionName"].ToString()).ToList().Count();
			if (num2 > 0)
			{
				flag = true;
			}
			if (flag)
			{
				continue;
			}
			TabPage tabPage2 = new TabPage(item2["sessionName"].ToString());
			int num3 = 0;
			try
			{
				num3 = Convert.ToInt32(item2["Proxy_Enabled"]);
			}
			catch (Exception ex)
			{
				Utils.LogError("WaSenderBrowser", ex);
			}
			ProxyModel proxyModel = null;
			if (num3 == 1)
			{
				try
				{
					proxyModel = new ProxyModel();
					proxyModel.Proxy_Server = item2["Proxy_Server"].ToString();
					proxyModel.Proxy_Port = item2["Proxy_Port"].ToString();
					proxyModel.Proxy_UserName = item2["Proxy_UserName"].ToString();
					proxyModel.Proxy_Password = Utils.UnprotectSecret(item2["Proxy_Password"].ToString());
				}
				catch (Exception)
				{
				}
			}
			MainUC mainUC = new MainUC(item2["sesionID"].ToString(), proxyModel);
			mainUC.Dock = DockStyle.Fill;
			tabPage2.Dock = DockStyle.Fill;
			tabPage2.Controls.Add(mainUC);
			tabPage2.Tag = item2;
			tabControl1.TabPages.Add(tabPage2);
			tabControl1.Visible = true;
			label1.Visible = false;
		}
	}

	private void WaSenderBrowser_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (object.ReferenceEquals(Utils.waSenderBrowser, this))
		{
			Utils.waSenderBrowser = null;
		}
		TestClass testClass = Utils.testClass;
		testClass.UpdateStatus("");
		foreach (TabPage tabPage in tabControl1.TabPages)
		{
			MainUC mainUC = (MainUC)tabPage.Controls["MainUC"];
			if (mainUC != null)
			{
				mainUC.webView21.Dispose();
			}
		}
		if (singleMainUC != null)
		{
			singleMainUC.webView21.Dispose();
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(WaSenderBrowser));
		this.tabControl1 = new TradeWright.UI.Forms.TabControlExtra();
		this.label1 = new System.Windows.Forms.Label();
		base.SuspendLayout();
		this.tabControl1.DisplayStyle = TradeWright.UI.Forms.TabStyle.None;
		this.tabControl1.DisplayStyleProvider.BlendStyle = TradeWright.UI.Forms.BlendStyle.Normal;
		this.tabControl1.DisplayStyleProvider.BorderColorDisabled = System.Drawing.SystemColors.ControlLight;
		this.tabControl1.DisplayStyleProvider.BorderColorFocused = System.Drawing.Color.FromArgb(127, 157, 185);
		this.tabControl1.DisplayStyleProvider.BorderColorHighlighted = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.BorderColorSelected = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.BorderColorUnselected = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorFocused = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorFocusedActive = System.Drawing.Color.White;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorHighlighted = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorHighlightedActive = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorSelected = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorSelectedActive = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonFillColorUnselected = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorFocused = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorFocusedActive = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorHighlighted = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorHighlightedActive = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorSelected = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorSelectedActive = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserButtonOutlineColorUnselected = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.CloserColorFocused = System.Drawing.Color.Black;
		this.tabControl1.DisplayStyleProvider.CloserColorFocusedActive = System.Drawing.Color.Red;
		this.tabControl1.DisplayStyleProvider.CloserColorHighlighted = System.Drawing.Color.Black;
		this.tabControl1.DisplayStyleProvider.CloserColorHighlightedActive = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.CloserColorSelected = System.Drawing.Color.Black;
		this.tabControl1.DisplayStyleProvider.CloserColorSelectedActive = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.CloserColorUnselected = System.Drawing.Color.Empty;
		this.tabControl1.DisplayStyleProvider.FocusTrack = false;
		this.tabControl1.DisplayStyleProvider.HotTrack = true;
		this.tabControl1.DisplayStyleProvider.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.tabControl1.DisplayStyleProvider.Opacity = 1f;
		this.tabControl1.DisplayStyleProvider.Overlap = 0;
		this.tabControl1.DisplayStyleProvider.Padding = new System.Drawing.Point(6, 5);
		this.tabControl1.DisplayStyleProvider.PageBackgroundColorDisabled = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.PageBackgroundColorFocused = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.PageBackgroundColorHighlighted = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.PageBackgroundColorSelected = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.PageBackgroundColorUnselected = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.Radius = 3;
		this.tabControl1.DisplayStyleProvider.SelectedTabIsLarger = true;
		this.tabControl1.DisplayStyleProvider.ShowTabCloser = true;
		this.tabControl1.DisplayStyleProvider.TabColorDisabled1 = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.TabColorDisabled2 = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.TabColorFocused1 = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.TabColorFocused2 = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.TabColorHighLighted1 = System.Drawing.Color.FromArgb(236, 244, 252);
		this.tabControl1.DisplayStyleProvider.TabColorHighLighted2 = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.TabColorSelected1 = System.Drawing.Color.FromArgb(247, 247, 255);
		this.tabControl1.DisplayStyleProvider.TabColorSelected2 = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.TabColorUnSelected1 = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.TabColorUnSelected2 = System.Drawing.Color.FromArgb(198, 223, 255);
		this.tabControl1.DisplayStyleProvider.TabPageMargin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		this.tabControl1.DisplayStyleProvider.TextColorDisabled = System.Drawing.SystemColors.ControlDark;
		this.tabControl1.DisplayStyleProvider.TextColorFocused = System.Drawing.SystemColors.ControlText;
		this.tabControl1.DisplayStyleProvider.TextColorHighlighted = System.Drawing.SystemColors.ControlText;
		this.tabControl1.DisplayStyleProvider.TextColorSelected = System.Drawing.SystemColors.ControlText;
		this.tabControl1.DisplayStyleProvider.TextColorUnselected = System.Drawing.SystemColors.ControlText;
		this.tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.tabControl1.HotTrack = true;
		this.tabControl1.Location = new System.Drawing.Point(0, 0);
		this.tabControl1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.tabControl1.Name = "tabControl1";
		this.tabControl1.SelectedIndex = 0;
		this.tabControl1.Size = new System.Drawing.Size(1238, 699);
		this.tabControl1.TabIndex = 0;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 11f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(17, 16);
		this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(898, 190);
		this.label1.TabIndex = 1;
		this.label1.Text = "label1";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1238, 699);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.tabControl1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "WaSenderBrowser";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Browser";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(WaSenderBrowser_FormClosing);
		base.Load += new System.EventHandler(Browser_Load);
		base.ResumeLayout(false);
	}
}
