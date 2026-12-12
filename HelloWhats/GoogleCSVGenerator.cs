using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using OfficeOpenXml;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender;

namespace HelloWhats;

public class GoogleCSVGenerator : MaterialForm
{
	private WaSenderForm waSenderForm;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private GeneralSettingsModel generalSettingsModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Column2;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private MaterialButton materialButton3;

	private SaveFileDialog savesampleExceldialog;

	public GoogleCSVGenerator(WaSenderForm _waSenderForm)
	{
		waSenderForm = _waSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		generalSettingsModel = Config.GetSettings();
	}

	private void GoogleCSVGenerator_Load(object sender, EventArgs e)
	{
		InitLanguage();
		Task.Factory.StartNew(delegate
		{
			Thread.Sleep(100);
			Invoke((Action)delegate
			{
				CheckForActivation();
			});
		});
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
			if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.CheckExecutingAssembly();
				return true;
			}
			WPPHelper.CheckExecutingAssembly();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void InitLanguage()
	{
		Text = Strings.GoogleContactsCSVGenerator;
		materialButton1.Text = Strings.UploadNumbersExcel;
		dataGridView1.Columns[0].HeaderText = Strings.Number;
		dataGridView1.Columns[1].HeaderText = Strings.Name;
		materialButton2.Text = Strings.GenrateRandomName;
		materialButton3.Text = Strings.ExportasGoogleContactCSV;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = DialogHelper.Prepare(new OpenFileDialog());
		openFileDialog.Title = Strings.SelectExcel;
		openFileDialog.DefaultExt = "xlsx";
		openFileDialog.Filter = "Excel Files|*.xlsx;";
		openFileDialog.Multiselect = false;
		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		string fileName = openFileDialog.FileName;
		FileInfo fileInfo = new FileInfo(fileName);
		if (fileInfo.Extension != ".xlsx")
		{
			Utils.showAlert(Strings.PleaseselectExcelfilesformatonly, Alert.enmType.Error);
			return;
		}
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using ExcelPackage excelPackage = new ExcelPackage(fileInfo);
		try
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets.FirstOrDefault();
			int num = dataGridView1.Rows.Count - 1;
			for (int i = 1; i < excelWorksheet.Dimension.Rows; i++)
			{
				try
				{
					string value = excelWorksheet.Cells[i + 1, 1].Value.ToString();
					dataGridView1.Rows.Add();
					dataGridView1.Rows[num].Cells[0].Value = value;
					try
					{
						string text = excelWorksheet.Cells[i + 1, 2].Value.ToString();
						if (text != "")
						{
							dataGridView1.Rows[num].Cells[1].Value = text;
						}
					}
					catch (Exception)
					{
					}
				}
				catch (Exception)
				{
				}
				num++;
			}
		}
		catch (Exception ex3)
		{
			Utils.LogError("GoogleCSVGenerator", ex3);
			Utils.showAlert(Strings.IsRTL() ? "تعذرت قراءة الملف. يرجى التحقق من الملف والمحاولة مرة أخرى." : "The file could not be read. Please check the file and try again.", Alert.enmType.Error);
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		GenerateRandomNames generateRandomNames = new GenerateRandomNames(this);
		generateRandomNames.ShowDialog();
	}

	public void GenerateNames(string prefix, int increment, string suffix)
	{
		int num = 1;
		for (int i = 0; i < dataGridView1.Rows.Count; i++)
		{
			if (!string.IsNullOrEmpty(Convert.ToString(dataGridView1.Rows[i].Cells[0].Value)) && dataGridView1.Rows[i].Cells[1].Value == null)
			{
				dataGridView1.Rows[i].Cells[1].Value = prefix + num + suffix;
				num += increment;
			}
		}
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		string text = "Name,Given Name,Additional Name,Family Name,Yomi Name,Given Name Yomi,Additional Name Yomi,Family Name Yomi,Name Prefix,Name Suffix,Initials,Nickname,Short Name,Maiden Name,Birthday,Gender,Location,Billing Information,Directory Server,Mileage,Occupation,Hobby,Sensitivity,Priority,Subject,Notes,Language,Photo,Group Membership,Phone 1 - Type,Phone 1 - Value" + Environment.NewLine;
		string text2 = "{NAME},{NAME},,,,,,,,,,,,,,,,,,,,,,,,,,,,Mobile,{NUMBER}" + Environment.NewLine;
		for (int i = 0; i < dataGridView1.Rows.Count; i++)
		{
			try
			{
				if (!string.IsNullOrEmpty(Convert.ToString(dataGridView1.Rows[i].Cells[0].Value)))
				{
					string text3 = text2.Replace("{NAME}", dataGridView1.Rows[i].Cells[1].Value.ToString());
					text3 = text3.Replace("{NUMBER}", dataGridView1.Rows[i].Cells[0].Value.ToString());
					text = text + text3 + Environment.NewLine;
				}
			}
			catch (Exception)
			{
			}
		}
		string text4 = "contacts_" + Guid.NewGuid().ToString();
		string text5 = Config.GetTempFolderPath() + "\\" + text4 + ".csv";
		File.AppendAllLines(text5, new string[1] { text });
		savesampleExceldialog.FileName = "NewContacts.csv";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text5, savesampleExceldialog.FileName.EndsWith(".csv") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".csv"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void GoogleCSVGenerator_FormClosing(object sender, FormClosingEventArgs e)
	{
		waSenderForm.Show();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GoogleCSVGenerator));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 97);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(849, 488);
		this.materialCard1.TabIndex = 0;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_microsoft_excel_24px;
		this.materialButton2.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton2.Location = new System.Drawing.Point(520, 19);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(312, 36);
		this.materialButton2.TabIndex = 5;
		this.materialButton2.Text = "Genrate Random Name";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_microsoft_excel_24px;
		this.materialButton1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton1.Location = new System.Drawing.Point(17, 19);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(329, 36);
		this.materialButton1.TabIndex = 4;
		this.materialButton1.Text = "Upload excel";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.Color.White;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.Column2);
		this.dataGridView1.Location = new System.Drawing.Point(17, 73);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(815, 398);
		this.dataGridView1.TabIndex = 0;
		this.Column1.HeaderText = "Number";
		this.Column1.Name = "Column1";
		this.Column2.HeaderText = "Name";
		this.Column2.Name = "Column2";
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_export_csv_24px;
		this.materialButton3.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton3.Location = new System.Drawing.Point(350, 605);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(516, 36);
		this.materialButton3.TabIndex = 5;
		this.materialButton3.Text = "Export as Google Contact CSV";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(883, 674);
		base.Controls.Add(this.materialButton3);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GoogleCSVGenerator";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GoogleCSVGenerator";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GoogleCSVGenerator_FormClosing);
		base.Load += new System.EventHandler(GoogleCSVGenerator_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
	}
}