using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FluentValidation.Results;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats;
using HelloWhats.Properties;
using WaAutoReplyBot.Models;
using HelloWhats.AutoReply.Validators;
using WaAutoReplyBot.enums;

namespace HelloWhats.AutoReply;

public class AddRule : MyMaterialPopOp
{
	private RuleTransactionModel ruleTransactionModel;

	private WaAutoReplyForm waAutoReplyForm;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialComboBox cboCondition;

	private Label materialLabel1;

	private MaterialTextBox txtUserInput;

	private Label materialLabel2;

	private Label materialLabel3;

	private MaterialCard materialCard2;

	private MaterialListView lstMessages;

	private ColumnHeader Message;

	private ColumnHeader Attachments;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private MaterialButton materialButton3;

	private MaterialButton btnDelete;

	private MaterialCheckbox materialCheckbox1;

	private MaterialButton materialButton4;

	private MaterialButton materialButton5;

	private Label label2;

	private Label label3;

	public AddRule(RuleTransactionModel _ruleTransactionModel, WaAutoReplyForm _waAutoReplyForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		ruleTransactionModel = _ruleTransactionModel;
		waAutoReplyForm = _waAutoReplyForm;
		if (ruleTransactionModel.messages == null)
		{
			ruleTransactionModel.messages = new List<MessageModel>();
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		AddMessage addMessage = new AddMessage(new MessageModel(), this);
		addMessage.ShowDialog();
	}

	public void AddNewMesage(MessageModel _messageModel)
	{
		if (!_messageModel.IsEditMode)
		{
			ListViewItem value = new ListViewItem(new string[2]
			{
				_messageModel.LongMessage,
				_messageModel.Files.Count().ToString()
			});
			lstMessages.Items.Add(value);
			ruleTransactionModel.messages.Add(_messageModel);
		}
		else
		{
			int index = lstMessages.SelectedItems[0].Index;
			ListViewItem value2 = new ListViewItem(new string[2]
			{
				_messageModel.LongMessage,
				_messageModel.Files.Count().ToString()
			});
			lstMessages.Items[index] = value2;
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void lstMessages_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Delete)
		{
			List<string> list = new List<string>();
			foreach (ListViewItem selectedItem in lstMessages.SelectedItems)
			{
				list.Add(selectedItem.Text);
			}
			foreach (string item in list)
			{
				MessageModel item2 = ruleTransactionModel.messages.Single((MessageModel r) => r.LongMessage == item);
				ruleTransactionModel.messages.Remove(item2);
			}
		}
		Utils.removeListViewItem(e, lstMessages);
	}

	private void AddRule_Load(object sender, EventArgs e)
	{
		init();
		InitLanguage();
	}

	private void InitLanguage()
	{
		Text = Strings.AddRule;
		materialLabel2.Text = Strings.If;
		materialCheckbox1.Text = Strings.Usefallback;
		txtUserInput.Hint = Strings.UserSend;
		materialLabel1.Text = Strings.Which;
		cboCondition.Hint = Strings.Condition;
		materialLabel3.Text = Strings.ThenReplywith;
		materialButton1.Text = Strings.AddMessage;
		lstMessages.Columns[0].Text = Strings.Message;
		lstMessages.Columns[1].Text = Strings.Attachments;
		materialButton2.Text = Strings.Cancel;
		btnDelete.Text = Strings.Delete;
		materialButton3.Text = Strings.Save;
		label3.Text = Strings.ToeditaMessagedoubleclickonit;
		label2.Text = Strings.Note;
	}

	private void init()
	{
		cboCondition.DataSource = Enum.GetValues(typeof(OperatorsEnum));
		if (!ruleTransactionModel.IsFallBack)
		{
			txtUserInput.Text = ruleTransactionModel.userInput;
		}
		materialCheckbox1.Checked = ruleTransactionModel.IsFallBack;
		foreach (MessageModel message in ruleTransactionModel.messages)
		{
			ListViewItem value = new ListViewItem(new string[2]
			{
				message.LongMessage,
				message.Files.Count().ToString()
			});
			lstMessages.Items.Add(value);
		}
		if (ruleTransactionModel.IsEditMode)
		{
			btnDelete.Visible = true;
		}
		cboCondition.SelectedIndex = cboCondition.FindStringExact(ruleTransactionModel.operatorsEnum.ToString());
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		ruleTransactionModel.userInput = txtUserInput.Text;
		ruleTransactionModel.operatorsEnum = (OperatorsEnum)Enum.Parse(typeof(OperatorsEnum), cboCondition.Text);
		ruleTransactionModel.IsSaved = true;
		ruleTransactionModel.IsFallBack = materialCheckbox1.Checked;
		if (ruleTransactionModel.IsFallBack)
		{
			ruleTransactionModel.userInput = "(" + Strings.fallback + ")";
		}
		List<ValidationFailure> list = new RuleTransactionModelValidator().Validate(ruleTransactionModel).Errors.ToList();
		if (list.Count() > 0)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(list[0].ErrorMessage, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		else
		{
			waAutoReplyForm.AddRuleTRansaction(ruleTransactionModel);
			Close();
		}
	}

	private void lstMessages_DoubleClick(object sender, EventArgs e)
	{
		int index = lstMessages.SelectedItems[0].Index;
		ruleTransactionModel.messages[index].IsEditMode = true;
		AddMessage addMessage = new AddMessage(ruleTransactionModel.messages[index], this);
		addMessage.ShowDialog();
	}

	private void AddRule_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Escape)
		{
			Close();
		}
	}

	private void AddRule_FormClosing(object sender, FormClosingEventArgs e)
	{
		waAutoReplyForm.HandleChieldEditMode();
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		MaterialDialog materialDialog = new MaterialDialog(this, Strings.Confirm, Strings.AreyousuretodeletethisRule, Strings.OK, ShowCancelButton: true, Strings.Cancel);
		if (materialDialog.ShowDialog(this).ToString() == "OK")
		{
			waAutoReplyForm.RemoveItem();
			Close();
		}
	}

	private void materialCheckbox1_CheckedChanged(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			materialCard1.Enabled = false;
		}
		else
		{
			materialCard1.Enabled = true;
		}
	}

	private void materialButton4_Click_1(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.Fallbackmessagemeansifanyincommingmessage + Environment.NewLine + Environment.NewLine + Strings.forexampleIdontunderstandthat, Strings.WhatIs + " " + Strings.Fallback, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		MessageBox.Show("Exact -" + Strings.IfincomingmessagematchEXACTwithyourrulemessage + Environment.NewLine + Strings.RuleMessagehi + Environment.NewLine + Strings.Usersnedhi + Environment.NewLine + Environment.NewLine + "Contains -" + Strings.IfincomingmessageCONTAINSwithanyspecificword + Environment.NewLine + Strings.ieRuleMessagenotworking + Environment.NewLine + Strings.UserSendheythereproductisnotworking + Environment.NewLine + Environment.NewLine + "StartForm -" + Strings.IfincomingmessageStartwithanyspecificword + Environment.NewLine + Strings.ieRuleMessageSameError + Environment.NewLine + Strings.UserSendSameerrorafterthesameprocess + Environment.NewLine + Environment.NewLine + "EndsWith - " + Strings.IfincomingmessageEndswithanyspecificword + Environment.NewLine + Strings.ieRuleMessageThankYou + Environment.NewLine + Strings.UserSendHaveagoodaybrothankyou, Strings.WhatIs + " " + Strings.Condition, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddRule));
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.btnDelete = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lstMessages = new MaterialSkin.Controls.MaterialListView();
		this.Message = new System.Windows.Forms.ColumnHeader();
		this.Attachments = new System.Windows.Forms.ColumnHeader();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.cboCondition = new MaterialSkin.Controls.MaterialComboBox();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.txtUserInput = new MaterialSkin.Controls.MaterialTextBox();
		this.label2 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.materialCard2.SuspendLayout();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = null;
		this.materialButton4.Location = new System.Drawing.Point(585, 83);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(40, 47);
		this.materialButton4.TabIndex = 10;
		this.materialButton4.Text = "?";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click_1);
		this.materialCheckbox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(405, 86);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(122, 37);
		this.materialCheckbox1.TabIndex = 9;
		this.materialCheckbox1.Text = "Use fallback";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialCheckbox1.CheckedChanged += new System.EventHandler(materialCheckbox1_CheckedChanged);
		this.btnDelete.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.btnDelete.AutoSize = false;
		this.btnDelete.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnDelete.BackColor = System.Drawing.Color.DarkRed;
		this.btnDelete.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnDelete.Depth = 0;
		this.btnDelete.HighEmphasis = true;
		this.btnDelete.Icon = HelloWhats.Properties.Resources.icons8_Delete_24px;
		this.btnDelete.Location = new System.Drawing.Point(241, 602);
		this.btnDelete.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnDelete.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnDelete.Name = "btnDelete";
		this.btnDelete.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnDelete.Size = new System.Drawing.Size(146, 36);
		this.btnDelete.TabIndex = 8;
		this.btnDelete.Text = "Delete";
		this.btnDelete.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.btnDelete.UseAccentColor = false;
		this.btnDelete.UseVisualStyleBackColor = false;
		this.btnDelete.Visible = false;
		this.btnDelete.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_save_24px;
		this.materialButton3.Location = new System.Drawing.Point(496, 602);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(121, 36);
		this.materialButton3.TabIndex = 7;
		this.materialButton3.Text = "Save";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_cancel_25px_1;
		this.materialButton2.Location = new System.Drawing.Point(17, 602);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(146, 36);
		this.materialButton2.TabIndex = 6;
		this.materialButton2.Text = "Cancel";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_add_new_24px;
		this.materialButton1.Location = new System.Drawing.Point(426, 326);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(191, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Add Message";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lstMessages);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(17, 381);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(608, 206);
		this.materialCard2.TabIndex = 4;
		this.lstMessages.AutoSizeTable = false;
		this.lstMessages.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.lstMessages.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.lstMessages.Columns.AddRange(new System.Windows.Forms.ColumnHeader[2] { this.Message, this.Attachments });
		this.lstMessages.Depth = 0;
		this.lstMessages.Dock = System.Windows.Forms.DockStyle.Fill;
		this.lstMessages.FullRowSelect = true;
		this.lstMessages.Location = new System.Drawing.Point(14, 14);
		this.lstMessages.MinimumSize = new System.Drawing.Size(200, 100);
		this.lstMessages.MouseLocation = new System.Drawing.Point(-1, -1);
		this.lstMessages.MouseState = MaterialSkin.MouseState.OUT;
		this.lstMessages.MultiSelect = false;
		this.lstMessages.Name = "lstMessages";
		this.lstMessages.OwnerDraw = true;
		this.lstMessages.Size = new System.Drawing.Size(580, 178);
		this.lstMessages.TabIndex = 0;
		this.lstMessages.UseCompatibleStateImageBehavior = false;
		this.lstMessages.View = System.Windows.Forms.View.Details;
		this.lstMessages.DoubleClick += new System.EventHandler(lstMessages_DoubleClick);
		this.lstMessages.KeyDown += new System.Windows.Forms.KeyEventHandler(lstMessages_KeyDown);
		this.Message.Text = "Message";
		this.Message.Width = 350;
		this.Attachments.Text = "Attachments";
		this.Attachments.Width = 160;
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.Location = new System.Drawing.Point(14, 332);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(128, 18);
		this.materialLabel3.TabIndex = 3;
		this.materialLabel3.Text = "Then, Reply with...";
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(14, 90);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(27, 18);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "If...";
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton5);
		this.materialCard1.Controls.Add(this.cboCondition);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.txtUserInput);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 136);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(608, 178);
		this.materialCard1.TabIndex = 0;
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = null;
		this.materialButton5.Location = new System.Drawing.Point(532, 94);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(40, 47);
		this.materialButton5.TabIndex = 11;
		this.materialButton5.Text = "?";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		this.cboCondition.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.cboCondition.AutoResize = false;
		this.cboCondition.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.cboCondition.Depth = 0;
		this.cboCondition.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.cboCondition.DropDownHeight = 174;
		this.cboCondition.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.cboCondition.DropDownWidth = 121;
		this.cboCondition.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
		this.cboCondition.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.cboCondition.FormattingEnabled = true;
		this.cboCondition.Hint = "Condition";
		this.cboCondition.IntegralHeight = false;
		this.cboCondition.ItemHeight = 43;
		this.cboCondition.Location = new System.Drawing.Point(237, 94);
		this.cboCondition.MaxDropDownItems = 4;
		this.cboCondition.MouseState = MaterialSkin.MouseState.OUT;
		this.cboCondition.Name = "cboCondition";
		this.cboCondition.Size = new System.Drawing.Size(273, 49);
		this.cboCondition.StartIndex = 0;
		this.cboCondition.TabIndex = 2;
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(16, 108);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(50, 18);
		this.materialLabel1.TabIndex = 1;
		this.materialLabel1.Text = "Which";
		this.txtUserInput.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtUserInput.AnimateReadOnly = false;
		this.txtUserInput.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.txtUserInput.Depth = 0;
		this.txtUserInput.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.txtUserInput.Hint = "User Send...";
		this.txtUserInput.LeadingIcon = null;
		this.txtUserInput.Location = new System.Drawing.Point(17, 17);
		this.txtUserInput.MaxLength = 50;
		this.txtUserInput.MouseState = MaterialSkin.MouseState.OUT;
		this.txtUserInput.Multiline = false;
		this.txtUserInput.Name = "txtUserInput";
		this.txtUserInput.Size = new System.Drawing.Size(555, 50);
		this.txtUserInput.TabIndex = 0;
		this.txtUserInput.Text = "";
		this.txtUserInput.TrailingIcon = null;
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(14, 676);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(38, 17);
		this.label2.TabIndex = 13;
		this.label2.Text = "Note";
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label3.AutoSize = true;
		this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label3.Location = new System.Drawing.Point(75, 676);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(239, 17);
		this.label3.TabIndex = 15;
		this.label3.Text = "To edit a Message, double-click on it";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(642, 718);
		base.Controls.Add(this.label3);
		base.Controls.Add(this.label2);
		base.Controls.Add(this.materialButton4);
		base.Controls.Add(this.materialCheckbox1);
		base.Controls.Add(this.btnDelete);
		base.Controls.Add(this.materialButton3);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialLabel3);
		base.Controls.Add(this.materialLabel2);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddRule";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Add Rule";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(AddRule_FormClosing);
		base.Load += new System.EventHandler(AddRule_Load);
		base.KeyDown += new System.Windows.Forms.KeyEventHandler(AddRule_KeyDown);
		this.materialCard2.ResumeLayout(false);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
