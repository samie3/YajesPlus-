using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using OpenQA.Selenium;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class ChooseGroup : MyMaterialPopOp
{
	private GetGroupMember getGroupMember;

	private GroupMemberAdder groupMemberAdder;

	private List<WAPI_GroupModel> wAPI_GroupModel;

	private GeneralSettingsModel generalSettingsModel;

	private GrabGroupActiveMembers grabGroupActiveMembers;

	private RunGroupWarmer runGroupWarmer;

	private WaSenderBrowser browser;

	private bool searchCommunity;

	private IWebDriver driver;

	private bool allowRefresh = true;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private ListBox materialListBox1;

	private MaterialTextBox2 materialTextBox21;

	private MaterialButton materialButton2;

	public ChooseGroup(RunGroupWarmer _runGroupWarmer, List<WAPI_GroupModel> _wAPI_GroupModel)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		runGroupWarmer = _runGroupWarmer;
		init(_wAPI_GroupModel);
	}

	public ChooseGroup(GroupMemberAdder _groupMemberAdder, List<WAPI_GroupModel> _wAPI_GroupModel)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		groupMemberAdder = _groupMemberAdder;
		init(_wAPI_GroupModel);
	}

	public ChooseGroup(GrabGroupActiveMembers _grabGroupActiveMembers, List<WAPI_GroupModel> _wAPI_GroupModel)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		grabGroupActiveMembers = _grabGroupActiveMembers;
		init(_wAPI_GroupModel);
	}

	public ChooseGroup(GetGroupMember _getGroupMember, List<WAPI_GroupModel> _wAPI_GroupModel, bool _MultiSelect = false, bool _searchCommunity = false)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		getGroupMember = _getGroupMember;
		searchCommunity = _searchCommunity;
		if (_MultiSelect)
		{
			materialListBox1.SelectionMode = SelectionMode.MultiSimple;
		}
		init(_wAPI_GroupModel);
	}

	private void init(List<WAPI_GroupModel> _wAPI_GroupModel)
	{
		generalSettingsModel = Config.GetSettings();
		if (generalSettingsModel.browserType == 1)
		{
			Utils.SetDriver();
			driver = Utils.Driver;
		}
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
		}
		wAPI_GroupModel = _wAPI_GroupModel;
		initLanguage();
		try
		{
			foreach (WAPI_GroupModel item in wAPI_GroupModel)
			{
				MaterialListBoxItem materialListBoxItem = new MaterialListBoxItem();
				materialListBoxItem.Text = item.GroupName;
			}
		}
		catch (Exception)
		{
		}
		materialListBox1.DataSource = wAPI_GroupModel;
		materialListBox1.ValueMember = "GroupId";
		materialListBox1.DisplayMember = "GroupName";
	}

	private void initLanguage()
	{
		Text = Strings.ChooseGroup;
		materialButton1.Text = Strings.Select;
		materialTextBox21.Hint = Strings.Search;
		materialButton2.Text = Strings.Refresh;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialListBox1.SelectedIndex < 0)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.PleaseSelectGroup, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
			return;
		}
		if (getGroupMember != null)
		{
			List<WAPI_GroupModel> list = new List<WAPI_GroupModel>();
			foreach (WAPI_GroupModel selectedItem in materialListBox1.SelectedItems)
			{
				list.Add(selectedItem);
			}
			getGroupMember.ReturnBack(list);
		}
		else if (groupMemberAdder != null)
		{
			WAPI_GroupModel index = (WAPI_GroupModel)materialListBox1.SelectedItems[0];
			groupMemberAdder.ReturnBack(index);
		}
		else if (grabGroupActiveMembers != null)
		{
			WAPI_GroupModel index2 = (WAPI_GroupModel)materialListBox1.SelectedItems[0];
			grabGroupActiveMembers.ReturnBack(index2);
		}
		else if (runGroupWarmer != null)
		{
			WAPI_GroupModel selectedGroup = (WAPI_GroupModel)materialListBox1.SelectedItems[0];
			runGroupWarmer.ReturnBack(selectedGroup);
		}
		Close();
	}

	private void materialTextBox21_TextChanged(object sender, EventArgs e)
	{
		materialListBox1.DataSource = wAPI_GroupModel.Where((WAPI_GroupModel x) => x.GroupName.ToUpper().Contains(materialTextBox21.Text.ToUpper())).ToList();
		materialListBox1.ValueMember = "GroupId";
		materialListBox1.DisplayMember = "GroupName";
	}

	private async void materialButton2_Click(object sender, EventArgs e)
	{
		materialButton2.Enabled = false;
		try
		{
			if (generalSettingsModel.browserType == 1)
			{
				if (Config.SendingType == 1)
				{
					if (!WAPIHelper.IsWAPIInjected(driver))
					{
						await ProjectCommon.injectWapi(driver);
					}
					if (searchCommunity)
					{
						wAPI_GroupModel = WAPIHelper.getMyCommunities(driver);
					}
					else
					{
						wAPI_GroupModel = await WAPIHelper.getMyGroups(driver);
					}
					init(wAPI_GroupModel);
				}
			}
			else if (generalSettingsModel.browserType == 2)
			{
				WebView2 wv = Utils.GetActiveWebView(browser);
				if (wv == null)
				{
					return;
				}
				if (!(await WPPHelper.isWPPinjected(wv)))
				{
					await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
					await Task.Delay(1000);
				}
				if (searchCommunity)
				{
					wAPI_GroupModel = await WPPHelper.getMyCommunities(wv);
				}
				else
				{
					wAPI_GroupModel = await WPPHelper.getMyGroups(wv);
				}
				init(wAPI_GroupModel);
			}
			if (groupMemberAdder != null)
			{
				groupMemberAdder.wAPI_GroupModel = wAPI_GroupModel;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("ChooseGroup.Refresh", ex);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.IsRTL() ? "تعذر تحديث قائمة المجموعات. يرجى المحاولة مرة أخرى." : "The group list could not be refreshed. Please try again.", Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		finally
		{
			materialButton2.Enabled = true;
		}
	}

	private void ChooseGroup_Load(object sender, EventArgs e)
	{
		if (runGroupWarmer != null)
		{
			materialButton2.Visible = false;
			Text = Strings.CommonGroups;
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
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialListBox1 = new System.Windows.Forms.ListBox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_checkmark_24px;
		this.materialButton1.Location = new System.Drawing.Point(303, 661);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(181, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Select";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Controls.Add(this.materialListBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 149);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(473, 492);
		this.materialCard1.TabIndex = 0;
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Search";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(7, 20);
		this.materialTextBox21.Margin = new System.Windows.Forms.Padding(4);
		this.materialTextBox21.MaxLength = 32767;
		this.materialTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.PasswordChar = '\0';
		this.materialTextBox21.PrefixSuffixText = null;
		this.materialTextBox21.ReadOnly = false;
		this.materialTextBox21.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox21.SelectedText = "";
		this.materialTextBox21.SelectionLength = 0;
		this.materialTextBox21.SelectionStart = 0;
		this.materialTextBox21.ShortcutsEnabled = true;
		this.materialTextBox21.Size = new System.Drawing.Size(460, 48);
		this.materialTextBox21.TabIndex = 2;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.materialTextBox21.TextChanged += new System.EventHandler(materialTextBox21_TextChanged);
		this.materialListBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialListBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 15f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.materialListBox1.FormattingEnabled = true;
		this.materialListBox1.ItemHeight = 29;
		this.materialListBox1.Location = new System.Drawing.Point(7, 96);
		this.materialListBox1.Margin = new System.Windows.Forms.Padding(4);
		this.materialListBox1.Name = "materialListBox1";
		this.materialListBox1.Size = new System.Drawing.Size(459, 323);
		this.materialListBox1.TabIndex = 1;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_refresh_24px;
		this.materialButton2.Location = new System.Drawing.Point(378, 99);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(112, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Refresh";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(503, 718);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.MaximizeBox = false;
		base.Name = "ChooseGroup";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "ChooseGroup";
		base.Load += new System.EventHandler(ChooseGroup_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
