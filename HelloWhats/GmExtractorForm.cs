using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Newtonsoft.Json;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class GmExtractorForm : MyMaterialForm
{
	private MaterialSkinManager materialSkinManager;

	private GeneralSettingsModel generalSettingsModel;

	private OldClassic c;

	private NewUI u;

	private WaSenderForm waSenderForm;

	private IContainer components;

	private MaterialCard materialCard1;

	public GmExtractorForm(WaSenderForm _WASender)
	{
		waSenderForm = _WASender;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		generalSettingsModel = Config.GetSettings();
	}

	private void GmExtractorForm_Load(object sender, EventArgs e)
	{
		initLanguage();
		int num = ((generalSettingsModel.crowlingMethod == 0) ? 1 : generalSettingsModel.crowlingMethod);
		if (num == 1)
		{
			materialCard1.Controls.Clear();
			u = new NewUI(this);
			u.Dock = DockStyle.Fill;
			materialCard1.Controls.Add(u);
		}
		else
		{
			materialCard1.Controls.Clear();
			c = new OldClassic(this);
			c.Dock = DockStyle.Fill;
			materialCard1.Controls.Add(c);
		}
	}

	public void checkBrowserType()
	{
		try
		{
			GeneralSettingsModel settings = Config.GetSettings();
			if (settings.crowlingMethod == 1)
			{
				materialCard1.Controls.Clear();
				u = new NewUI(this);
				u.Dock = DockStyle.Fill;
				materialCard1.Controls.Add(u);
			}
			else
			{
				materialCard1.Controls.Clear();
				c = new OldClassic(this);
				c.Dock = DockStyle.Fill;
				materialCard1.Controls.Add(c);
			}
		}
		catch (Exception)
		{
		}
	}

	private void initLanguage()
	{
		Text = Strings.GoogleMapDataEExtractor;
	}

	private void materialCard1_Paint(object sender, PaintEventArgs e)
	{
	}

	private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
	{
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (!File.Exists(generalSettingsFilePath))
		{
			File.Create(generalSettingsFilePath).Close();
		}
		string contents = JsonConvert.SerializeObject(generalSettingsModel, Formatting.Indented);
		File.WriteAllText(generalSettingsFilePath, contents);
		MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.LanguageIsSet, Strings.OK, UseAccentColor: true);
		materialSnackBar.Show(this);
	}

	private void GmExtractorForm_FormClosing(object sender, FormClosingEventArgs e)
	{
		try
		{
			if (c != null)
			{
				c.driver.Quit();
			}
		}
		catch (Exception)
		{
		}
		if (u != null)
		{
			u.closeBroser();
		}
		waSenderForm.formReturn(success: true);
	}

	public void importNumbers(List<GMapModel> gMapModelList)
	{
		Close();
		waSenderForm.gmapDataReturn(gMapModelList);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GmExtractorForm));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(4, 78);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(1038, 714);
		this.materialCard1.TabIndex = 27;
		this.materialCard1.Paint += new System.Windows.Forms.PaintEventHandler(materialCard1_Paint);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1059, 800);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GmExtractorForm";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GmExtractorForm";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GmExtractorForm_FormClosing);
		base.Load += new System.EventHandler(GmExtractorForm_Load);
		base.ResumeLayout(false);
	}
}
