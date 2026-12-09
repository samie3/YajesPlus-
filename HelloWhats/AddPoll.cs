using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class AddPoll : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private AddMessage addMessage;

	private PollModel pollModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private DataGridView dataGridView1;

	private MaterialLabel materialLabel1;

	private DataGridViewTextBoxColumn Options;

	private MaterialButton btnSave;

	private MaterialButton btnDelete;

	private MaterialLabel materialLabel2;

	private MaterialComboBox materialComboBox1;

	public AddPoll(PollModel model, AddMessage _addMessage)
	{
		pollModel = model;
		addMessage = _addMessage;
		InitializeComponent();
	}

	public AddPoll(PollModel model, WaSenderForm _waSenderForm)
	{
		pollModel = model;
		waSenderForm = _waSenderForm;
		InitializeComponent();
	}

	private void AddPoll_Load(object sender, EventArgs e)
	{
		base.Icon = Strings.AppIcon;
		initLanguages();
		loadIfedit();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("1", Strings.SingleSelect);
		dictionary.Add("2", Strings.MultiSelect);
		materialComboBox1.DataSource = new BindingSource(dictionary, null);
		materialComboBox1.DisplayMember = "Value";
		materialComboBox1.ValueMember = "Key";
		if (pollModel.selectableCount != 1)
		{
			materialComboBox1.SelectedValue = "2";
		}
	}

	private void loadIfedit()
	{
		if (pollModel.editMode)
		{
			btnDelete.Show();
			materialTextBox21.Text = pollModel.PollName;
			int num = 0;
			{
				foreach (string option in pollModel.Options)
				{
					dataGridView1.Rows.Add();
					dataGridView1.Rows[num].Cells[0].Value = option;
					num++;
				}
				return;
			}
		}
		btnDelete.Hide();
	}

	private void initLanguages()
	{
		Text = Strings.AddPoll;
		materialTextBox21.Hint = Strings.PollName;
		btnSave.Text = Strings.Save;
		btnDelete.Text = Strings.Delete;
		dataGridView1.Columns[0].HeaderText = Strings.Options;
		materialLabel2.Text = Strings.selectableCount;
		materialLabel1.Text = Strings.Options;
	}

	private void btnSave_Click(object sender, EventArgs e)
	{
		GenerateModel();
	}

	private void GenerateModel()
	{
		if (!(materialTextBox21.Text != "") || dataGridView1.Rows.Count <= 0)
		{
			return;
		}
		pollModel.PollName = materialTextBox21.Text;
		pollModel.id = Guid.NewGuid().ToString();
		pollModel.Options = new List<string>();
		try
		{
			if (Convert.ToString(materialComboBox1.SelectedValue) == "1")
			{
				pollModel.selectableCount = 1;
			}
			else
			{
				pollModel.selectableCount = 2;
			}
		}
		catch (Exception)
		{
		}
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			if (item.Cells[0].Value != null)
			{
				string text = item.Cells[0].Value.ToString();
				if (text != "")
				{
					pollModel.Options.Add(text);
				}
			}
		}
		List<string> source = (from x in pollModel.Options
			group x by x into @group
			where @group.Count() > 1
			select @group.Key).ToList();
		if (source.Count() > 0)
		{
			MessageBox.Show(source.FirstOrDefault(), Strings.DuplicateValue);
			return;
		}
		if (waSenderForm != null)
		{
			waSenderForm.RecievPoll(pollModel);
		}
		else if (addMessage != null)
		{
			addMessage.RecievPolls(pollModel);
		}
		Close();
	}

	private void btnDelete_Click(object sender, EventArgs e)
	{
		if (waSenderForm != null)
		{
			waSenderForm.RemovePoll(pollModel);
		}
		else if (addMessage != null)
		{
			addMessage.RemovePoll(pollModel);
		}
		Close();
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
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.materialLabel2 = new MaterialSkin.Controls.MaterialLabel();
		this.btnDelete = new MaterialSkin.Controls.MaterialButton();
		this.btnSave = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Options = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialComboBox1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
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
		this.materialComboBox1.Location = new System.Drawing.Point(254, 513);
		this.materialComboBox1.MaxDropDownItems = 4;
		this.materialComboBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialComboBox1.Name = "materialComboBox1";
		this.materialComboBox1.Size = new System.Drawing.Size(267, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 7;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Depth = 0;
		this.materialLabel2.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(17, 532);
		this.materialLabel2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(120, 19);
		this.materialLabel2.TabIndex = 6;
		this.materialLabel2.Text = "Selectable Count";
		this.btnDelete.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.btnDelete.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnDelete.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnDelete.Depth = 0;
		this.btnDelete.HighEmphasis = true;
		this.btnDelete.Icon = HelloWhats.Properties.Resources.icons8_Delete_24px;
		this.btnDelete.Location = new System.Drawing.Point(17, 598);
		this.btnDelete.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnDelete.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnDelete.Name = "btnDelete";
		this.btnDelete.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnDelete.Size = new System.Drawing.Size(101, 36);
		this.btnDelete.TabIndex = 5;
		this.btnDelete.Text = "Delete";
		this.btnDelete.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.btnDelete.UseAccentColor = false;
		this.btnDelete.UseVisualStyleBackColor = true;
		this.btnDelete.Click += new System.EventHandler(btnDelete_Click);
		this.btnSave.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnSave.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnSave.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnSave.Depth = 0;
		this.btnSave.HighEmphasis = true;
		this.btnSave.Icon = HelloWhats.Properties.Resources.icons8_save_24px;
		this.btnSave.Location = new System.Drawing.Point(435, 598);
		this.btnSave.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnSave.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSave.Name = "btnSave";
		this.btnSave.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSave.Size = new System.Drawing.Size(86, 36);
		this.btnSave.TabIndex = 4;
		this.btnSave.Text = "Save";
		this.btnSave.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSave.UseAccentColor = false;
		this.btnSave.UseVisualStyleBackColor = true;
		this.btnSave.Click += new System.EventHandler(btnSave_Click);
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Poll Name";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(17, 99);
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
		this.materialTextBox21.Size = new System.Drawing.Size(504, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 173);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(504, 323);
		this.materialCard1.TabIndex = 0;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.Color.White;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Options);
		this.dataGridView1.Location = new System.Drawing.Point(17, 60);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.Size = new System.Drawing.Size(470, 246);
		this.dataGridView1.TabIndex = 1;
		this.Options.HeaderText = "Options";
		this.Options.Name = "Options";
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(18, 18);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(56, 19);
		this.materialLabel1.TabIndex = 0;
		this.materialLabel1.Text = "Options";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(538, 653);
		base.Controls.Add(this.materialComboBox1);
		base.Controls.Add(this.materialLabel2);
		base.Controls.Add(this.btnDelete);
		base.Controls.Add(this.btnSave);
		base.Controls.Add(this.materialTextBox21);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddPoll";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "AddPoll";
		base.Load += new System.EventHandler(AddPoll_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
