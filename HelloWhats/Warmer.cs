using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AeroWizard;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender;

namespace HelloWhats;

public class Warmer : Form
{
	private WarmerModel warmerModel;

	private WaSenderForm waSenderForm;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private bool isGroupWarmer;

	private IContainer components;

	private StepWizardControl stepWizardControl1;

	private WizardPage wizardPage1;

	private WizardPage wizardPage2;

	private WizardPage wizardPage3;

	private DataGridView dataGridView1;

	private TextBox textBox1;

	private Label label1;

	private TextBox textBox2;

	private TextBox textBox3;

	private Label label2;

	private Label label3;

	private DataGridViewCheckBoxColumn Column1;

	private DataGridViewTextBoxColumn SesionName;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private Label label4;

	private MaterialComboBox materialComboBox1;

	private MaterialButton materialButton3;

	public Warmer(WaSenderForm _waSenderForm, bool _isGroupWarmer = false)
	{
		InitializeComponent();
		intLanguages();
		warmerModel = new WarmerModel();
		base.Icon = Strings.AppIcon;
		stepWizardControl1.TitleIcon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		isGroupWarmer = _isGroupWarmer;
	}

	private void intLanguages()
	{
		Text = Strings.WhatsAppWarmer;
		stepWizardControl1.Text = Strings.WhatsAppWarmer;
		stepWizardControl1.BackButtonToolTipText = Strings.Returnstoapreviouspage;
		stepWizardControl1.CancelButtonText = "&" + Strings.Cancel;
		stepWizardControl1.FinishButtonText = "&" + Strings.Finish;
		stepWizardControl1.NextButtonText = "&" + Strings.Next;
		stepWizardControl1.Pages[0].Text = Strings.SelectAccounts;
		stepWizardControl1.Pages[1].Text = Strings.Conversessions;
		stepWizardControl1.Pages[2].Text = Strings.DelaySettings;
		stepWizardControl1.SetStepText(stepWizardControl1.Pages[0], Strings.SelectAccounts);
		stepWizardControl1.SetStepText(stepWizardControl1.Pages[1], Strings.Conversessions);
		stepWizardControl1.SetStepText(stepWizardControl1.Pages[2], Strings.DelaySettings);
	}

	private void stepWizardControl1_SelectedPageChanged(object sender, EventArgs e)
	{
	}

	private void Warmer_Load(object sender, EventArgs e)
	{
		initlanguages();
		bindData();
		string datasetPath = Path.Combine(AppContext.BaseDirectory, "dataset.txt");
		string input = File.Exists(datasetPath) ? File.ReadAllText(datasetPath) : string.Empty;
		string text = Regex.Replace(input, "\\r\\n?|\\n", Environment.NewLine);
		textBox1.Text = text;
		Task.Factory.StartNew(delegate
		{
			Thread.Sleep(100);
			Invoke((Action)delegate
			{
				CheckForActivation();
			});
		});
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("1", Strings.OnetoOne);
		dictionary.Add("2", Strings.OnetoMany);
		materialComboBox1.DataSource = new BindingSource(dictionary, null);
		materialComboBox1.DisplayMember = "Value";
		materialComboBox1.ValueMember = "Key";
		if (isGroupWarmer)
		{
			label4.Visible = false;
			materialComboBox1.Visible = false;
			materialButton3.Visible = false;
		}
	}

	private void CheckForActivation()
	{
		pgbar = new Progressbar();
		backgroundWorker_productChecker = new BackgroundWorker();
		backgroundWorker_productChecker.DoWork += backgroundWorker_productChecker_DoWork;
		backgroundWorker_productChecker.RunWorkerCompleted += backgroundWorker2_RunWorkerCompleted;
		backgroundWorker_productChecker.RunWorkerAsync();
	}

	private void backgroundWorker2_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		pgbar.Close();
		if (e.Cancelled)
		{
			MessageBox.Show("Operation was canceled");
			return;
		}
		if (e.Error != null)
		{
			MessageBox.Show("Operation was canceled");
			return;
		}
		try
		{
			if (!(bool)e.Result)
			{
				MessageBox.Show(Strings.ProductIsNotActivated, Strings.ProductIsNotActivated, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}
		catch (Exception)
		{
		}
	}

	private void backgroundWorker_productChecker_DoWork(object sender, DoWorkEventArgs e)
	{
		e.Result = CheckForActivationInternal();
	}

	private bool CheckForActivationInternal()
	{
		try
		{
			WPPHelper.CheckExecutingAssembly();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void initlanguages()
	{
		if (isGroupWarmer)
		{
			Text = Strings.WhatsAppGroupWarmer;
			stepWizardControl1.Title = Strings.WhatsAppGroupWarmer;
		}
		else
		{
			Text = Strings.WhatsAppWarmer;
			stepWizardControl1.Title = Strings.WhatsAppWarmer;
		}
		stepWizardControl1.Text = Strings.Prepare + " " + Strings.WhatsAppWarmer;
		wizardPage1.Text = Strings.SelectAccounts;
		wizardPage2.Text = Strings.Conversessions;
		wizardPage3.Text = Strings.DelaySettings;
		stepWizardControl1.Pages[0].Text = Strings.SelectAccounts;
		stepWizardControl1.Pages[1].Text = Strings.Conversessions;
		stepWizardControl1.Pages[2].Text = Strings.DelaySettings;
		materialButton1.Text = Strings.Clear;
		materialButton2.Text = Strings.Selecttextfile;
		label1.Text = Strings.Delaybetween;
		label2.Text = Strings.and;
		label3.Text = Strings.Seconds;
		stepWizardControl1.FinishButtonText = "&" + Strings.Finish;
		stepWizardControl1.CancelButtonText = "&" + Strings.Cancel;
		stepWizardControl1.NextButtonText = "&" + Strings.Next;
		dataGridView1.Columns[0].HeaderText = Strings.Select;
		dataGridView1.Columns[1].HeaderText = Strings.AccountName;
		label4.Text = Strings.WarmingMethod;
	}

	private async void bindData()
	{
		dataGridView1.Rows.Clear();
		DataTable dataTable = new SqLiteBaseRepository().ReadData();
		foreach (DataRow row in dataTable.Rows)
		{
			new List<AccountReadyNessModel>();
			dataGridView1.Rows.Add(false, row["sessionName"].ToString());
			dataGridView1.Rows[dataGridView1.RowCount - 1].Tag = row;
		}
	}

	private void textBox2_TextChanged(object sender, EventArgs e)
	{
	}

	private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
	{
		if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.')
		{
			e.Handled = true;
		}
		if (e.KeyChar == '.' && (sender as TextBox).Text.IndexOf('.') > -1)
		{
			e.Handled = true;
		}
	}

	private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
	{
		if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.')
		{
			e.Handled = true;
		}
		if (e.KeyChar == '.' && (sender as TextBox).Text.IndexOf('.') > -1)
		{
			e.Handled = true;
		}
	}

	private void wizardPage1_Commit(object sender, WizardPageConfirmEventArgs e)
	{
		int num = 0;
		warmerModel.SelectedAccountNames = new List<WarmerContactModel>();
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			if (Convert.ToBoolean(item.Cells[0].Value))
			{
				DataRow dataRow = (DataRow)item.Tag;
				string iD = dataRow["ID"].ToString();
				warmerModel.SelectedAccountNames.Add(new WarmerContactModel
				{
					Name = item.Cells[1].Value.ToString(),
					Number = "",
					ID = iD
				});
				num++;
			}
		}
		if (num < 2)
		{
			e.Cancel = true;
			MessageBox.Show(Strings.PleaseSelectTWOormoreaccounts);
		}
	}

	private void wizardPage2_Commit(object sender, WizardPageConfirmEventArgs e)
	{
		if (textBox1.Text == "")
		{
			e.Cancel = true;
			MessageBox.Show(Strings.PleaseselctyourInputfile);
		}
		else
		{
			warmerModel.selectedText = textBox1.Text;
		}
	}

	private void wizardPage3_Commit(object sender, WizardPageConfirmEventArgs e)
	{
		if (textBox2.Text == "" || textBox3.Text == "")
		{
			e.Cancel = true;
			MessageBox.Show(Strings.PleaseenteryourDelaysettings);
			return;
		}
		warmerModel.delayFrom = Convert.ToInt32(textBox2.Text);
		warmerModel.delayTo = Convert.ToInt32(textBox3.Text);
		warmerModel.warmmingMethod = Convert.ToInt32(materialComboBox1.SelectedValue);
		if (isGroupWarmer)
		{
			Hide();
			RunGroupWarmer runGroupWarmer = new RunGroupWarmer(warmerModel);
			runGroupWarmer.ShowDialog();
		}
		else
		{
			Hide();
			RunWarmer runWarmer = new RunWarmer(warmerModel);
			runWarmer.ShowDialog();
		}
	}

	private void materialButton1_Click_1(object sender, EventArgs e)
	{
		textBox1.Text = "";
	}

	private void materialButton2_Click_1(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.InitialDirectory = "c:\\";
		openFileDialog.Filter = "Text files (*.txt)|*.txt;";
		openFileDialog.FilterIndex = 0;
		openFileDialog.RestoreDirectory = true;
		if (openFileDialog.ShowDialog() == DialogResult.OK)
		{
			string fileName = openFileDialog.FileName;
			string text = File.ReadAllText(fileName);
			textBox1.Text = text;
		}
	}

	private void Warmer_FormClosed(object sender, FormClosedEventArgs e)
	{
	}

	private void Warmer_FormClosing(object sender, FormClosingEventArgs e)
	{
		waSenderForm.Show();
	}

	private void materialButton3_Click_2(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.Onetoonemeans + Environment.NewLine + "* " + Strings.RecommendedIfyouhavenewwhatsappaccounts + Environment.NewLine + Environment.NewLine + Strings.OnetoManymeans + Environment.NewLine + "* " + Strings.RecommendedifyouhaveOldWhatsAppAccounts, Strings.WhatIs + " " + Strings.WarmingMethod, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Warmer));
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
		this.stepWizardControl1 = new AeroWizard.StepWizardControl();
		this.wizardPage1 = new AeroWizard.WizardPage();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.SesionName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.wizardPage2 = new AeroWizard.WizardPage();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.wizardPage3 = new AeroWizard.WizardPage();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.label4 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.textBox3 = new System.Windows.Forms.TextBox();
		this.label2 = new System.Windows.Forms.Label();
		this.textBox2 = new System.Windows.Forms.TextBox();
		this.label1 = new System.Windows.Forms.Label();
		((System.ComponentModel.ISupportInitialize)this.stepWizardControl1).BeginInit();
		this.wizardPage1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		this.wizardPage2.SuspendLayout();
		this.wizardPage3.SuspendLayout();
		base.SuspendLayout();
		this.stepWizardControl1.ClassicStyle = AeroWizard.WizardClassicStyle.Automatic;
		this.stepWizardControl1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.stepWizardControl1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.stepWizardControl1.Location = new System.Drawing.Point(0, 0);
		this.stepWizardControl1.Name = "stepWizardControl1";
		this.stepWizardControl1.Pages.Add(this.wizardPage1);
		this.stepWizardControl1.Pages.Add(this.wizardPage2);
		this.stepWizardControl1.Pages.Add(this.wizardPage3);
		this.stepWizardControl1.ShowProgressInTaskbarIcon = true;
		this.stepWizardControl1.StepListFont = new System.Drawing.Font("Segoe UI", 15f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.World);
		this.stepWizardControl1.StepListWidth = 200;
		this.stepWizardControl1.TabIndex = 0;
		this.stepWizardControl1.Title = "WhatsApp Warmer";
		this.stepWizardControl1.TitleIcon = (System.Drawing.Icon)resources.GetObject("stepWizardControl1.TitleIcon");
		this.stepWizardControl1.SelectedPageChanged += new System.EventHandler(stepWizardControl1_SelectedPageChanged);
		this.wizardPage1.Controls.Add(this.dataGridView1);
		this.wizardPage1.Name = "wizardPage1";
		this.wizardPage1.Size = new System.Drawing.Size(727, 434);
		this.stepWizardControl1.SetStepText(this.wizardPage1, "Select Accounts");
		this.wizardPage1.TabIndex = 2;
		this.wizardPage1.Text = "Select Accounts";
		this.wizardPage1.Commit += new System.EventHandler<AeroWizard.WizardPageConfirmEventArgs>(wizardPage1_Commit);
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		dataGridViewCellStyle.SelectionBackColor = System.Drawing.Color.White;
		dataGridViewCellStyle.SelectionForeColor = System.Drawing.Color.Black;
		this.dataGridView1.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.Color.White;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.SesionName);
		this.dataGridView1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.dataGridView1.GridColor = System.Drawing.SystemColors.ControlDarkDark;
		this.dataGridView1.Location = new System.Drawing.Point(8, 13);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.TabIndex = 1;
		this.Column1.HeaderText = "Select";
		this.Column1.Name = "Column1";
		this.Column1.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.Column1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.SesionName.FillWeight = 300f;
		this.SesionName.HeaderText = "SesionName";
		this.SesionName.Name = "SesionName";
		this.wizardPage2.Controls.Add(this.materialButton2);
		this.wizardPage2.Controls.Add(this.materialButton1);
		this.wizardPage2.Controls.Add(this.textBox1);
		this.wizardPage2.Name = "wizardPage2";
		this.wizardPage2.Size = new System.Drawing.Size(727, 434);
		this.stepWizardControl1.SetStepText(this.wizardPage2, "Conversessions");
		this.wizardPage2.TabIndex = 3;
		this.wizardPage2.Text = "Conversessions";
		this.wizardPage2.Commit += new System.EventHandler<AeroWizard.WizardPageConfirmEventArgs>(wizardPage2_Commit);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_txt_24px;
		this.materialButton2.Location = new System.Drawing.Point(465, 379);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(242, 36);
		this.materialButton2.TabIndex = 6;
		this.materialButton2.Text = "Select text file";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click_1);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_erase_24px2;
		this.materialButton1.Location = new System.Drawing.Point(21, 379);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(142, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Clear";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click_1);
		this.textBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.textBox1.Location = new System.Drawing.Point(21, 16);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.Size = new System.Drawing.Size(686, 328);
		this.textBox1.TabIndex = 0;
		this.wizardPage3.Controls.Add(this.materialButton3);
		this.wizardPage3.Controls.Add(this.materialComboBox1);
		this.wizardPage3.Controls.Add(this.label4);
		this.wizardPage3.Controls.Add(this.label3);
		this.wizardPage3.Controls.Add(this.textBox3);
		this.wizardPage3.Controls.Add(this.label2);
		this.wizardPage3.Controls.Add(this.textBox2);
		this.wizardPage3.Controls.Add(this.label1);
		this.wizardPage3.IsFinishPage = true;
		this.wizardPage3.Name = "wizardPage3";
		this.wizardPage3.Size = new System.Drawing.Size(727, 434);
		this.stepWizardControl1.SetStepText(this.wizardPage3, "Delay Settings");
		this.wizardPage3.TabIndex = 4;
		this.wizardPage3.Text = "Delay Settings";
		this.wizardPage3.Commit += new System.EventHandler<AeroWizard.WizardPageConfirmEventArgs>(wizardPage3_Commit);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = null;
		this.materialButton3.Location = new System.Drawing.Point(648, 103);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(40, 56);
		this.materialButton3.TabIndex = 7;
		this.materialButton3.Text = "?";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click_2);
		this.materialComboBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialComboBox1.AutoResize = false;
		this.materialComboBox1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialComboBox1.Depth = 0;
		this.materialComboBox1.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.materialComboBox1.DropDownHeight = 174;
		this.materialComboBox1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.materialComboBox1.DropDownWidth = 121;
		this.materialComboBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
		this.materialComboBox1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialComboBox1.FormattingEnabled = true;
		this.materialComboBox1.IntegralHeight = false;
		this.materialComboBox1.ItemHeight = 43;
		this.materialComboBox1.Location = new System.Drawing.Point(182, 107);
		this.materialComboBox1.MaxDropDownItems = 4;
		this.materialComboBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialComboBox1.Name = "materialComboBox1";
		this.materialComboBox1.Size = new System.Drawing.Size(420, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 6;
		this.label4.AutoSize = true;
		this.label4.Location = new System.Drawing.Point(31, 121);
		this.label4.Name = "label4";
		this.label4.Size = new System.Drawing.Size(125, 20);
		this.label4.TabIndex = 5;
		this.label4.Text = "Warming Method";
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label3.AutoSize = true;
		this.label3.Location = new System.Drawing.Point(552, 33);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(64, 20);
		this.label3.TabIndex = 4;
		this.label3.Text = "Seconds";
		this.textBox3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.textBox3.Location = new System.Drawing.Point(391, 27);
		this.textBox3.Name = "textBox3";
		this.textBox3.Size = new System.Drawing.Size(127, 27);
		this.textBox3.TabIndex = 3;
		this.textBox3.Text = "10";
		this.textBox3.KeyPress += new System.Windows.Forms.KeyPressEventHandler(textBox3_KeyPress);
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(318, 33);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(34, 20);
		this.label2.TabIndex = 2;
		this.label2.Text = "and";
		this.textBox2.Location = new System.Drawing.Point(162, 30);
		this.textBox2.Name = "textBox2";
		this.textBox2.Size = new System.Drawing.Size(127, 27);
		this.textBox2.TabIndex = 1;
		this.textBox2.Text = "5";
		this.textBox2.TextChanged += new System.EventHandler(textBox2_TextChanged);
		this.textBox2.KeyPress += new System.Windows.Forms.KeyPressEventHandler(textBox2_KeyPress);
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(31, 30);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(108, 20);
		this.label1.TabIndex = 0;
		this.label1.Text = "Delay between";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(975, 608);
		base.Controls.Add(this.stepWizardControl1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "Warmer";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Warmer";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(Warmer_FormClosing);
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(Warmer_FormClosed);
		base.Load += new System.EventHandler(Warmer_Load);
		((System.ComponentModel.ISupportInitialize)this.stepWizardControl1).EndInit();
		this.wizardPage1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		this.wizardPage2.ResumeLayout(false);
		this.wizardPage2.PerformLayout();
		this.wizardPage3.ResumeLayout(false);
		this.wizardPage3.PerformLayout();
		base.ResumeLayout(false);
	}
}
