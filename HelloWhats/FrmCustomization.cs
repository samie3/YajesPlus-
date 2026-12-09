using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using WASender;

namespace HelloWhats;

public class FrmCustomization : MaterialForm
{
	private CustomFormConfig config;

	private ColorDialog colorDialog = new ColorDialog();

	private IContainer components;

	private GroupBox groupBoxColors;

	private Panel panelPrimary;

	private MaterialLabel labelPrimary;

	private MaterialLabel labelAccent;

	private Panel panelAccent;

	private MaterialLabel labelLight;

	private Panel panelLight;

	private MaterialLabel labelDark;

	private Panel panelDark;

	private GroupBox groupBoxTheme;

	private MaterialComboBox comboTheme;

	private MaterialComboBox comboTextShade;

	private MaterialLabel labelTextShade;

	private GroupBox groupBoxPreview;

	private Panel panelPreviewTop;

	private Label labelPreview;

	private Panel panelPreviewButton;

	private Label labelPreviewButton;

	private MaterialButton btnSave;

	private MaterialButton btnCancel;

	private MaterialButton btnReset;

	private MaterialTextBox txtAppName;

	private GroupBox groupBox1;

	private MaterialLabel labelAppName;

	private MaterialLabel labelDataFolderName;

	private MaterialTextBox txtDataFolderName;

	public FrmCustomization()
	{
		InitializeComponent();
		ApplyLanguage();
		LoadCurrentConfig();
		UpdatePreview();
	}

	private void ApplyLanguage()
	{
		Text = (string.IsNullOrEmpty(Strings.ThemeCustomization) ? "Theme Customization" : Strings.ThemeCustomization);
		groupBoxColors.Text = (string.IsNullOrEmpty(Strings.Colors) ? "Colors" : Strings.Colors);
		groupBoxTheme.Text = (string.IsNullOrEmpty(Strings.Theme) ? "Theme" : Strings.Theme);
		groupBoxPreview.Text = (string.IsNullOrEmpty(Strings.Preview) ? "Preview" : Strings.Preview);
		groupBox1.Text = (string.IsNullOrEmpty(Strings.ApplicationGroup) ? "Application" : Strings.ApplicationGroup);
		labelPrimary.Text = (string.IsNullOrEmpty(Strings.Primary) ? "Primary" : Strings.Primary);
		labelDark.Text = (string.IsNullOrEmpty(Strings.Dark) ? "Dark" : Strings.Dark);
		labelLight.Text = (string.IsNullOrEmpty(Strings.Light) ? "Light" : Strings.Light);
		labelAccent.Text = (string.IsNullOrEmpty(Strings.Accent) ? "Accent" : Strings.Accent);
		labelTextShade.Text = (string.IsNullOrEmpty(Strings.TextShade) ? "Text Shade" : Strings.TextShade);
		labelAppName.Text = (string.IsNullOrEmpty(Strings.AppNameLabel) ? "App Name" : Strings.AppNameLabel);
		labelDataFolderName.Text = (string.IsNullOrEmpty(Strings.DataFolderNameLabel) ? "Nome da pasta de dados" : Strings.DataFolderNameLabel);
		comboTheme.Items.Clear();
		comboTheme.Items.Add(string.IsNullOrEmpty(Strings.LightTheme) ? "Light Theme" : Strings.LightTheme);
		comboTheme.Items.Add(string.IsNullOrEmpty(Strings.DarkTheme) ? "Dark Theme" : Strings.DarkTheme);
		comboTextShade.Items.Clear();
		comboTextShade.Items.Add(string.IsNullOrEmpty(Strings.BlackText) ? "Black Text" : Strings.BlackText);
		comboTextShade.Items.Add(string.IsNullOrEmpty(Strings.WhiteText) ? "White Text" : Strings.WhiteText);
		btnSave.Text = (string.IsNullOrEmpty(Strings.Save) ? "Save" : Strings.Save);
		btnCancel.Text = (string.IsNullOrEmpty(Strings.Cancel) ? "Cancel" : Strings.Cancel);
		btnReset.Text = (string.IsNullOrEmpty(Strings.Reset) ? "Reset" : Strings.Reset);
	}

	private Color PrimaryToColor(Primary primary)
	{
		ColorScheme colorScheme = new ColorScheme(primary, Primary.Green400, Primary.Green900, Accent.Green700, TextShade.WHITE);
		return colorScheme.PrimaryColor;
	}

	private Color AccentToColor(Accent accent)
	{
		ColorScheme colorScheme = new ColorScheme(Primary.Green700, Primary.Green400, Primary.Green900, accent, TextShade.WHITE);
		return colorScheme.AccentColor;
	}

	private Primary ColorToPrimary(Color color)
	{
		Dictionary<Primary, Color> dictionary = new Dictionary<Primary, Color>
		{
			{
				Primary.Red700,
				PrimaryToColor(Primary.Red700)
			},
			{
				Primary.Green700,
				PrimaryToColor(Primary.Green700)
			},
			{
				Primary.Blue700,
				PrimaryToColor(Primary.Blue700)
			},
			{
				Primary.Amber700,
				PrimaryToColor(Primary.Amber700)
			},
			{
				Primary.Orange700,
				PrimaryToColor(Primary.Orange700)
			},
			{
				Primary.Purple700,
				PrimaryToColor(Primary.Purple700)
			},
			{
				Primary.Cyan700,
				PrimaryToColor(Primary.Cyan700)
			},
			{
				Primary.Teal700,
				PrimaryToColor(Primary.Teal700)
			}
		};
		Primary result = Primary.Green700;
		double num = double.MaxValue;
		foreach (KeyValuePair<Primary, Color> item in dictionary)
		{
			double num2 = ColorDistance(color, item.Value);
			if (num2 < num)
			{
				num = num2;
				result = item.Key;
			}
		}
		return result;
	}

	private Accent ColorToAccent(Color color)
	{
		Dictionary<Accent, Color> dictionary = new Dictionary<Accent, Color>
		{
			{
				Accent.Red700,
				AccentToColor(Accent.Red700)
			},
			{
				Accent.Green700,
				AccentToColor(Accent.Green700)
			},
			{
				Accent.Blue700,
				AccentToColor(Accent.Blue700)
			},
			{
				Accent.Amber700,
				AccentToColor(Accent.Amber700)
			},
			{
				Accent.Orange700,
				AccentToColor(Accent.Orange700)
			},
			{
				Accent.Purple700,
				AccentToColor(Accent.Purple700)
			},
			{
				Accent.Cyan700,
				AccentToColor(Accent.Cyan700)
			},
			{
				Accent.Teal700,
				AccentToColor(Accent.Teal700)
			}
		};
		Accent result = Accent.Green700;
		double num = double.MaxValue;
		foreach (KeyValuePair<Accent, Color> item in dictionary)
		{
			double num2 = ColorDistance(color, item.Value);
			if (num2 < num)
			{
				num = num2;
				result = item.Key;
			}
		}
		return result;
	}

	private double ColorDistance(Color c1, Color c2)
	{
		return Math.Sqrt(Math.Pow(c1.R - c2.R, 2.0) + Math.Pow(c1.G - c2.G, 2.0) + Math.Pow(c1.B - c2.B, 2.0));
	}

	private void LoadCurrentConfig()
	{
		config = CustomFormConfig.LoadConfig();
		LoadConfigToUI();
	}

	private void LoadConfigToUI()
	{
		panelPrimary.BackColor = PrimaryToColor(config.PrimaryColor);
		panelDark.BackColor = PrimaryToColor(config.DarkColor);
		panelLight.BackColor = PrimaryToColor(config.LightColor);
		panelAccent.BackColor = AccentToColor(config.AccentColor);
		comboTheme.SelectedIndex = ((config.Theme == MaterialSkinManager.Themes.DARK) ? 1 : 0);
		comboTextShade.SelectedIndex = ((config.TextShade == TextShade.WHITE) ? 1 : 0);
		txtAppName.Text = config.AppName;
		txtDataFolderName.Text = Config.GetDataFolderName();
	}

	private void UpdatePreview()
	{
		panelPreviewTop.BackColor = PrimaryToColor(config.PrimaryColor);
		panelPreviewButton.BackColor = AccentToColor(config.AccentColor);
		Color foreColor = ((config.TextShade == TextShade.WHITE) ? Color.White : Color.Black);
		panelPreviewTop.ForeColor = foreColor;
		labelPreview.ForeColor = foreColor;
	}

	private void PanelColor_Click(object sender, EventArgs e)
	{
		if (!(sender is Panel panel))
		{
			return;
		}
		colorDialog.Color = panel.BackColor;
		if (colorDialog.ShowDialog() == DialogResult.OK)
		{
			panel.BackColor = colorDialog.Color;
			if (panel == panelPrimary)
			{
				config.PrimaryColor = ColorToPrimary(colorDialog.Color);
			}
			else if (panel == panelDark)
			{
				config.DarkColor = ColorToPrimary(colorDialog.Color);
			}
			else if (panel == panelLight)
			{
				config.LightColor = ColorToPrimary(colorDialog.Color);
			}
			else if (panel == panelAccent)
			{
				config.AccentColor = ColorToAccent(colorDialog.Color);
			}
			UpdatePreview();
		}
	}

	private void ComboTheme_SelectedIndexChanged(object sender, EventArgs e)
	{
		config.Theme = ((comboTheme.SelectedIndex == 1) ? MaterialSkinManager.Themes.DARK : MaterialSkinManager.Themes.LIGHT);
		UpdatePreview();
	}

	private void ComboTextShade_SelectedIndexChanged(object sender, EventArgs e)
	{
		config.TextShade = ((comboTextShade.SelectedIndex == 1) ? TextShade.WHITE : TextShade.BLACK);
		UpdatePreview();
	}

	private void BtnSave_Click(object sender, EventArgs e)
	{
		config.AppName = (string.IsNullOrWhiteSpace(txtAppName.Text) ? "Yajes Plus" : txtAppName.Text.Trim());
		if (!string.IsNullOrWhiteSpace(txtDataFolderName.Text))
		{
			Config.SetDataFolderName(txtDataFolderName.Text.Trim());
		}
		config.SaveConfig();
		MessageBox.Show(Strings.ThemeSavedMessage, Strings.ThemeSaved, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		Close();
	}

	private void BtnCancel_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void BtnReset_Click(object sender, EventArgs e)
	{
		config = new CustomFormConfig();
		LoadConfigToUI();
		UpdatePreview();
	}

	private void TxtAppName_TextChanged(object sender, EventArgs e)
	{
		if (labelPreview != null)
		{
			labelPreview.Text = (string.IsNullOrWhiteSpace(txtAppName.Text) ? "Yajes Plus" : txtAppName.Text.Trim());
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
		this.groupBoxColors = new System.Windows.Forms.GroupBox();
		this.labelAccent = new MaterialSkin.Controls.MaterialLabel();
		this.panelAccent = new System.Windows.Forms.Panel();
		this.labelLight = new MaterialSkin.Controls.MaterialLabel();
		this.panelLight = new System.Windows.Forms.Panel();
		this.labelDark = new MaterialSkin.Controls.MaterialLabel();
		this.panelDark = new System.Windows.Forms.Panel();
		this.labelPrimary = new MaterialSkin.Controls.MaterialLabel();
		this.panelPrimary = new System.Windows.Forms.Panel();
		this.groupBoxTheme = new System.Windows.Forms.GroupBox();
		this.comboTextShade = new MaterialSkin.Controls.MaterialComboBox();
		this.labelTextShade = new MaterialSkin.Controls.MaterialLabel();
		this.comboTheme = new MaterialSkin.Controls.MaterialComboBox();
		this.txtAppName = new MaterialSkin.Controls.MaterialTextBox();
		this.labelDataFolderName = new MaterialSkin.Controls.MaterialLabel();
		this.txtDataFolderName = new MaterialSkin.Controls.MaterialTextBox();
		this.groupBoxPreview = new System.Windows.Forms.GroupBox();
		this.panelPreviewButton = new System.Windows.Forms.Panel();
		this.labelPreviewButton = new System.Windows.Forms.Label();
		this.panelPreviewTop = new System.Windows.Forms.Panel();
		this.labelPreview = new System.Windows.Forms.Label();
		this.btnSave = new MaterialSkin.Controls.MaterialButton();
		this.btnCancel = new MaterialSkin.Controls.MaterialButton();
		this.btnReset = new MaterialSkin.Controls.MaterialButton();
		this.groupBox1 = new System.Windows.Forms.GroupBox();
		this.labelAppName = new MaterialSkin.Controls.MaterialLabel();
		this.groupBoxColors.SuspendLayout();
		this.groupBoxTheme.SuspendLayout();
		this.groupBoxPreview.SuspendLayout();
		this.panelPreviewButton.SuspendLayout();
		this.panelPreviewTop.SuspendLayout();
		this.groupBox1.SuspendLayout();
		base.SuspendLayout();
		this.groupBoxColors.Controls.Add(this.labelAccent);
		this.groupBoxColors.Controls.Add(this.panelAccent);
		this.groupBoxColors.Controls.Add(this.labelLight);
		this.groupBoxColors.Controls.Add(this.panelLight);
		this.groupBoxColors.Controls.Add(this.labelDark);
		this.groupBoxColors.Controls.Add(this.panelDark);
		this.groupBoxColors.Controls.Add(this.labelPrimary);
		this.groupBoxColors.Controls.Add(this.panelPrimary);
		this.groupBoxColors.Location = new System.Drawing.Point(12, 78);
		this.groupBoxColors.Name = "groupBoxColors";
		this.groupBoxColors.Size = new System.Drawing.Size(200, 200);
		this.groupBoxColors.TabIndex = 0;
		this.groupBoxColors.TabStop = false;
		this.groupBoxColors.Text = "Colors";
		this.labelAccent.AutoSize = true;
		this.labelAccent.Depth = 0;
		this.labelAccent.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelAccent.Location = new System.Drawing.Point(10, 160);
		this.labelAccent.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelAccent.Name = "labelAccent";
		this.labelAccent.Size = new System.Drawing.Size(49, 19);
		this.labelAccent.TabIndex = 7;
		this.labelAccent.Text = "Accent";
		this.panelAccent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.panelAccent.Cursor = System.Windows.Forms.Cursors.Hand;
		this.panelAccent.Location = new System.Drawing.Point(80, 155);
		this.panelAccent.Name = "panelAccent";
		this.panelAccent.Size = new System.Drawing.Size(100, 30);
		this.panelAccent.TabIndex = 6;
		this.panelAccent.Click += new System.EventHandler(PanelColor_Click);
		this.labelLight.AutoSize = true;
		this.labelLight.Depth = 0;
		this.labelLight.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelLight.Location = new System.Drawing.Point(10, 120);
		this.labelLight.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelLight.Name = "labelLight";
		this.labelLight.Size = new System.Drawing.Size(37, 19);
		this.labelLight.TabIndex = 5;
		this.labelLight.Text = "Light";
		this.panelLight.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.panelLight.Cursor = System.Windows.Forms.Cursors.Hand;
		this.panelLight.Location = new System.Drawing.Point(80, 115);
		this.panelLight.Name = "panelLight";
		this.panelLight.Size = new System.Drawing.Size(100, 30);
		this.panelLight.TabIndex = 4;
		this.panelLight.Click += new System.EventHandler(PanelColor_Click);
		this.labelDark.AutoSize = true;
		this.labelDark.Depth = 0;
		this.labelDark.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelDark.Location = new System.Drawing.Point(10, 80);
		this.labelDark.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelDark.Name = "labelDark";
		this.labelDark.Size = new System.Drawing.Size(34, 19);
		this.labelDark.TabIndex = 3;
		this.labelDark.Text = "Dark";
		this.panelDark.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.panelDark.Cursor = System.Windows.Forms.Cursors.Hand;
		this.panelDark.Location = new System.Drawing.Point(80, 75);
		this.panelDark.Name = "panelDark";
		this.panelDark.Size = new System.Drawing.Size(100, 30);
		this.panelDark.TabIndex = 2;
		this.panelDark.Click += new System.EventHandler(PanelColor_Click);
		this.labelPrimary.AutoSize = true;
		this.labelPrimary.Depth = 0;
		this.labelPrimary.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelPrimary.Location = new System.Drawing.Point(10, 40);
		this.labelPrimary.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelPrimary.Name = "labelPrimary";
		this.labelPrimary.Size = new System.Drawing.Size(56, 19);
		this.labelPrimary.TabIndex = 1;
		this.labelPrimary.Text = "Primary";
		this.panelPrimary.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.panelPrimary.Cursor = System.Windows.Forms.Cursors.Hand;
		this.panelPrimary.Location = new System.Drawing.Point(80, 35);
		this.panelPrimary.Name = "panelPrimary";
		this.panelPrimary.Size = new System.Drawing.Size(100, 30);
		this.panelPrimary.TabIndex = 0;
		this.panelPrimary.Click += new System.EventHandler(PanelColor_Click);
		this.groupBoxTheme.Controls.Add(this.comboTextShade);
		this.groupBoxTheme.Controls.Add(this.labelTextShade);
		this.groupBoxTheme.Controls.Add(this.comboTheme);
		this.groupBoxTheme.Location = new System.Drawing.Point(230, 78);
		this.groupBoxTheme.Name = "groupBoxTheme";
		this.groupBoxTheme.Size = new System.Drawing.Size(200, 200);
		this.groupBoxTheme.TabIndex = 1;
		this.groupBoxTheme.TabStop = false;
		this.groupBoxTheme.Text = "Theme";
		this.comboTextShade.AutoResize = false;
		this.comboTextShade.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.comboTextShade.Depth = 0;
		this.comboTextShade.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.comboTextShade.DropDownHeight = 174;
		this.comboTextShade.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.comboTextShade.DropDownWidth = 121;
		this.comboTextShade.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
		this.comboTextShade.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.comboTextShade.FormattingEnabled = true;
		this.comboTextShade.IntegralHeight = false;
		this.comboTextShade.ItemHeight = 43;
		this.comboTextShade.Items.AddRange(new object[2] { "Black Text", "White Text" });
		this.comboTextShade.Location = new System.Drawing.Point(10, 115);
		this.comboTextShade.MaxDropDownItems = 4;
		this.comboTextShade.MouseState = MaterialSkin.MouseState.OUT;
		this.comboTextShade.Name = "comboTextShade";
		this.comboTextShade.Size = new System.Drawing.Size(170, 49);
		this.comboTextShade.StartIndex = 0;
		this.comboTextShade.TabIndex = 3;
		this.comboTextShade.SelectedIndexChanged += new System.EventHandler(ComboTextShade_SelectedIndexChanged);
		this.labelTextShade.AutoSize = true;
		this.labelTextShade.Depth = 0;
		this.labelTextShade.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelTextShade.Location = new System.Drawing.Point(9, 86);
		this.labelTextShade.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelTextShade.Name = "labelTextShade";
		this.labelTextShade.Size = new System.Drawing.Size(81, 19);
		this.labelTextShade.TabIndex = 2;
		this.labelTextShade.Text = "Text Shade";
		this.comboTheme.AutoResize = false;
		this.comboTheme.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.comboTheme.Depth = 0;
		this.comboTheme.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.comboTheme.DropDownHeight = 174;
		this.comboTheme.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.comboTheme.DropDownWidth = 121;
		this.comboTheme.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
		this.comboTheme.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.comboTheme.FormattingEnabled = true;
		this.comboTheme.IntegralHeight = false;
		this.comboTheme.ItemHeight = 43;
		this.comboTheme.Items.AddRange(new object[2] { "Light Theme", "Dark Theme" });
		this.comboTheme.Location = new System.Drawing.Point(10, 16);
		this.comboTheme.MaxDropDownItems = 4;
		this.comboTheme.MouseState = MaterialSkin.MouseState.OUT;
		this.comboTheme.Name = "comboTheme";
		this.comboTheme.Size = new System.Drawing.Size(170, 49);
		this.comboTheme.StartIndex = 0;
		this.comboTheme.TabIndex = 1;
		this.comboTheme.SelectedIndexChanged += new System.EventHandler(ComboTheme_SelectedIndexChanged);
		this.txtAppName.AnimateReadOnly = false;
		this.txtAppName.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.txtAppName.Depth = 0;
		this.txtAppName.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.txtAppName.LeadingIcon = null;
		this.txtAppName.Location = new System.Drawing.Point(10, 55);
		this.txtAppName.MaxLength = 50;
		this.txtAppName.MouseState = MaterialSkin.MouseState.OUT;
		this.txtAppName.Multiline = false;
		this.txtAppName.Name = "txtAppName";
		this.txtAppName.Size = new System.Drawing.Size(170, 50);
		this.txtAppName.TabIndex = 4;
		this.txtAppName.Text = "";
		this.txtAppName.TrailingIcon = null;
		this.txtAppName.TextChanged += new System.EventHandler(TxtAppName_TextChanged);
		this.labelDataFolderName.AutoSize = true;
		this.labelDataFolderName.Depth = 0;
		this.labelDataFolderName.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelDataFolderName.Location = new System.Drawing.Point(10, 110);
		this.labelDataFolderName.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelDataFolderName.Name = "labelDataFolderName";
		this.labelDataFolderName.Size = new System.Drawing.Size(140, 19);
		this.labelDataFolderName.TabIndex = 6;
		this.labelDataFolderName.Text = "Nome da pasta de dados";
		this.txtDataFolderName.AnimateReadOnly = false;
		this.txtDataFolderName.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.txtDataFolderName.Depth = 0;
		this.txtDataFolderName.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.txtDataFolderName.LeadingIcon = null;
		this.txtDataFolderName.Location = new System.Drawing.Point(10, 135);
		this.txtDataFolderName.MaxLength = 80;
		this.txtDataFolderName.MouseState = MaterialSkin.MouseState.OUT;
		this.txtDataFolderName.Multiline = false;
		this.txtDataFolderName.Name = "txtDataFolderName";
		this.txtDataFolderName.Size = new System.Drawing.Size(170, 50);
		this.txtDataFolderName.TabIndex = 7;
		this.txtDataFolderName.Text = "";
		this.txtDataFolderName.TrailingIcon = null;
		this.groupBoxPreview.Controls.Add(this.panelPreviewButton);
		this.groupBoxPreview.Controls.Add(this.panelPreviewTop);
		this.groupBoxPreview.Location = new System.Drawing.Point(230, 284);
		this.groupBoxPreview.Name = "groupBoxPreview";
		this.groupBoxPreview.Size = new System.Drawing.Size(200, 120);
		this.groupBoxPreview.TabIndex = 2;
		this.groupBoxPreview.TabStop = false;
		this.groupBoxPreview.Text = "Preview";
		this.panelPreviewButton.Controls.Add(this.labelPreviewButton);
		this.panelPreviewButton.Location = new System.Drawing.Point(10, 75);
		this.panelPreviewButton.Name = "panelPreviewButton";
		this.panelPreviewButton.Size = new System.Drawing.Size(80, 30);
		this.panelPreviewButton.TabIndex = 1;
		this.labelPreviewButton.AutoSize = true;
		this.labelPreviewButton.Location = new System.Drawing.Point(20, 8);
		this.labelPreviewButton.Name = "labelPreviewButton";
		this.labelPreviewButton.Size = new System.Drawing.Size(38, 13);
		this.labelPreviewButton.TabIndex = 0;
		this.labelPreviewButton.Text = "Button";
		this.panelPreviewTop.Controls.Add(this.labelPreview);
		this.panelPreviewTop.Location = new System.Drawing.Point(10, 25);
		this.panelPreviewTop.Name = "panelPreviewTop";
		this.panelPreviewTop.Size = new System.Drawing.Size(170, 40);
		this.panelPreviewTop.TabIndex = 0;
		this.labelPreview.AutoSize = true;
		this.labelPreview.Location = new System.Drawing.Point(50, 14);
		this.labelPreview.Name = "labelPreview";
		this.labelPreview.Size = new System.Drawing.Size(62, 13);
		this.labelPreview.TabIndex = 0;
		this.labelPreview.Text = "Yajes Plus";
		this.btnSave.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnSave.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnSave.Depth = 0;
		this.btnSave.HighEmphasis = true;
		this.btnSave.Icon = null;
		this.btnSave.Location = new System.Drawing.Point(8, 503);
		this.btnSave.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnSave.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSave.Name = "btnSave";
		this.btnSave.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSave.Size = new System.Drawing.Size(64, 36);
		this.btnSave.TabIndex = 3;
		this.btnSave.Text = "Save";
		this.btnSave.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSave.UseAccentColor = false;
		this.btnSave.UseVisualStyleBackColor = true;
		this.btnSave.Click += new System.EventHandler(BtnSave_Click);
		this.btnCancel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnCancel.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnCancel.Depth = 0;
		this.btnCancel.HighEmphasis = true;
		this.btnCancel.Icon = null;
		this.btnCancel.Location = new System.Drawing.Point(92, 503);
		this.btnCancel.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnCancel.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnCancel.Name = "btnCancel";
		this.btnCancel.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnCancel.Size = new System.Drawing.Size(77, 36);
		this.btnCancel.TabIndex = 4;
		this.btnCancel.Text = "Cancel";
		this.btnCancel.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.btnCancel.UseAccentColor = false;
		this.btnCancel.UseVisualStyleBackColor = true;
		this.btnCancel.Click += new System.EventHandler(BtnCancel_Click);
		this.btnReset.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnReset.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnReset.Depth = 0;
		this.btnReset.HighEmphasis = true;
		this.btnReset.Icon = null;
		this.btnReset.Location = new System.Drawing.Point(189, 503);
		this.btnReset.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnReset.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnReset.Name = "btnReset";
		this.btnReset.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnReset.Size = new System.Drawing.Size(65, 36);
		this.btnReset.TabIndex = 5;
		this.btnReset.Text = "Reset";
		this.btnReset.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.btnReset.UseAccentColor = false;
		this.btnReset.UseVisualStyleBackColor = true;
		this.btnReset.Click += new System.EventHandler(BtnReset_Click);
		this.groupBox1.Controls.Add(this.labelDataFolderName);
		this.groupBox1.Controls.Add(this.txtDataFolderName);
		this.groupBox1.Controls.Add(this.labelAppName);
		this.groupBox1.Controls.Add(this.txtAppName);
		this.groupBox1.Location = new System.Drawing.Point(12, 284);
		this.groupBox1.Name = "groupBox1";
		this.groupBox1.Size = new System.Drawing.Size(200, 200);
		this.groupBox1.TabIndex = 3;
		this.groupBox1.TabStop = false;
		this.groupBox1.Text = "Application";
		this.labelAppName.AutoSize = true;
		this.labelAppName.Depth = 0;
		this.labelAppName.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.labelAppName.Location = new System.Drawing.Point(10, 25);
		this.labelAppName.MouseState = MaterialSkin.MouseState.HOVER;
		this.labelAppName.Name = "labelAppName";
		this.labelAppName.Size = new System.Drawing.Size(75, 19);
		this.labelAppName.TabIndex = 5;
		this.labelAppName.Text = "App Name";
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(450, 548);
		base.Controls.Add(this.btnReset);
		base.Controls.Add(this.btnCancel);
		base.Controls.Add(this.btnSave);
		base.Controls.Add(this.groupBoxPreview);
		base.Controls.Add(this.groupBoxTheme);
		base.Controls.Add(this.groupBoxColors);
		base.Controls.Add(this.groupBox1);
		base.MaximizeBox = false;
		base.Name = "FrmCustomization";
		base.Sizable = false;
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
		this.Text = "Theme Customization";
		this.groupBoxColors.ResumeLayout(false);
		this.groupBoxColors.PerformLayout();
		this.groupBoxTheme.ResumeLayout(false);
		this.groupBoxTheme.PerformLayout();
		this.groupBoxPreview.ResumeLayout(false);
		this.panelPreviewButton.ResumeLayout(false);
		this.panelPreviewButton.PerformLayout();
		this.panelPreviewTop.ResumeLayout(false);
		this.panelPreviewTop.PerformLayout();
		this.groupBox1.ResumeLayout(false);
		this.groupBox1.PerformLayout();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
