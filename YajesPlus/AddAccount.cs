using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.Properties;
using YajesPlus.AutoReply;
using YajesPlus.UI;
using WASender;

namespace YajesPlus;

public class AddAccount : MyMaterialPopOp
{
	private ManageAccounts manageAccounts;

	private IContainer components = null;

	private TextBox materialTextBox21;

	private Button btnAdd;

	private Button btnCancel;

	public AddAccount(ManageAccounts _manageAccounts)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		manageAccounts = _manageAccounts;
	}

	private void AddAccount_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private void initLanguages()
	{
		Text = "Add account";
		btnAdd.Text = "Add account";
		btnCancel.Text = Strings.Cancel;
	}

	private void btnAdd_Click(object sender, EventArgs e)
	{
		if (!(materialTextBox21.Text != ""))
		{
			return;
		}
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
		}
		try
		{
			DataTable dataTable = new SqLiteBaseRepository().ReadDataExists(materialTextBox21.Text);
			if (dataTable.Rows.Count > 0)
			{
				MaterialMessageBox.Show("Error - " + Strings.SameNameAlreadyExists, UseRichTextBox: false);
				return;
			}
			new SqLiteBaseRepository().AddSession(materialTextBox21.Text);
			MaterialMessageBox.Show(Strings.AccountAddedSuccessfully, UseRichTextBox: false);
			manageAccounts.loadData();
			Close();
		}
		catch (Exception ex)
		{
			Utils.LogError("AddAccount", ex);
			MaterialMessageBox.Show(Strings.IsRTL() ? "تعذرت إضافة الحساب. يرجى المحاولة مرة أخرى." : "The account could not be added. Please try again.", UseRichTextBox: false);
		}
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddAccount));
		this.materialTextBox21 = SettingsStyle.Input(16, 42, 520);
		this.materialTextBox21.MaxLength = 20;
		this.btnAdd = SettingsStyle.PrimaryButton("Add account", 436, 14, 140);
		this.btnCancel = SettingsStyle.SecondaryButton("Cancel", 304, 14, 120);
		System.Windows.Forms.Panel card = Theme.CreateCard(552, 86);
		card.Location = new System.Drawing.Point(24, 168);
		card.Controls.Add(SettingsStyle.FieldLabel("Account name (for example: Sales 1)", 16, 16, 520));
		card.Controls.Add(this.materialTextBox21);
		System.Windows.Forms.Panel footer = SettingsStyle.CreateFooter(600);
		footer.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		footer.Location = new System.Drawing.Point(0, 270);
		footer.Controls.Add(this.btnCancel);
		footer.Controls.Add(this.btnAdd);
		System.Windows.Forms.Panel page = SettingsStyle.CreatePage(600, 270);
		page.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.btnAdd.Click += new System.EventHandler(btnAdd_Click);
		this.btnCancel.Click += new System.EventHandler(btnCancel_Click);
		base.SuspendLayout();
		base.Controls.Add(page);
		base.Controls.Add(SettingsStyle.Heading("Add account", 24, 84, 552));
#if STORE_EDITION
		base.Controls.Add(SettingsStyle.Note("Name this account so you can find it later.", 24, 116, 552, 36));
#else
		base.Controls.Add(SettingsStyle.Note("Name this account so you can find it later. Next you will scan one QR code with your phone.", 24, 116, 552, 36));
#endif
		base.Controls.Add(card);
		base.Controls.Add(footer);
		page.SendToBack();
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(600, 334);
		base.Icon = global::YajesPlus.Strings.AppIcon;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddAccount";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Add account";
		base.Load += new System.EventHandler(AddAccount_Load);
		base.ResumeLayout(false);
	}
}
