using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FluentValidation.Results;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus;
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using WaAutoReplyBot.Models;
using YajesPlus.AutoReply.Validators;
using WASender;

namespace YajesPlus.AutoReply;

public class AddMessage : MyMaterialPopOp
{
	private MessageModel messageModel;

	private AddRule addRule;

	private List<ButtonsModel> buttonsModelList1;

	private List<PollModel> pollsModelList1;

	private GeneralSettingsModel generalSettingsModel;

	private ToolTip toolTipReplyMessage;

	private IContainer components = null;

	private MaterialCard materialCard1;

	private Panel panelReplyVars;

	private MaterialLabel lblReplyMessageExample;

	private MaterialButton btnInsertName;

	private MaterialButton materialButton1;

	private MaterialListView lstViewFiles;

	private MaterialMultiLineTextBox2 txtLongMessage;

	private MaterialButton materialButton3;

	private MaterialButton materialButton2;

	private ColumnHeader Files;

	private GroupBox groupBox11;

	private Panel panel1;

	private MaterialButton materialButton19;

	private WebBrowser webBrowser1;

	public AddMessage(MessageModel _messageModel, AddRule _addRule)
	{
		messageModel = _messageModel;
		addRule = _addRule;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		toolTipReplyMessage = new ToolTip();
		generalSettingsModel = Config.GetSettings();
		if (_messageModel.buttons == null)
		{
			buttonsModelList1 = new List<ButtonsModel>();
		}
		else
		{
			buttonsModelList1 = _messageModel.buttons;
		}
		if (_messageModel.polls == null)
		{
			pollsModelList1 = new List<PollModel>();
		}
		else
		{
			pollsModelList1 = _messageModel.polls;
		}
		webBrowser1.DocumentText = Storage.DocumentHtmlString;
		webBrowser1.DocumentCompleted += browser1_DocumentCompleted;
		if (_messageModel.polls != null && _messageModel.polls.Count() > 0)
		{
			Task.Factory.StartNew(delegate
			{
				Thread.Sleep(500);
				Invoke((Action)delegate
				{
					geteratePolls();
				});
			});
		}
		if (generalSettingsModel.browserType == 1)
		{
			groupBox11.Visible = false;
		}
		else
		{
			groupBox11.Visible = true;
		}
	}

	private void browser1_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		webBrowser1.Document.Body.MouseDown += Body_MouseDown1;
	}

	private void Body_MouseDown1(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = webBrowser1.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollsModelList1.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void btnInsertName_Click(object sender, EventArgs e)
	{
		int selectionStart = txtLongMessage.SelectionStart;
		string text = txtLongMessage.Text ?? "";
		string text2 = "[NAME]";
		txtLongMessage.Text = text.Insert(selectionStart, text2);
		txtLongMessage.SelectionStart = selectionStart + text2.Length;
		txtLongMessage.Focus();
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		Utils.selectFileForMessage(lstViewFiles);
	}

	private void lstViewFiles_KeyDown(object sender, KeyEventArgs e)
	{
		Utils.removeListViewItem(e, lstViewFiles);
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		messageModel.LongMessage = txtLongMessage.Text;
		messageModel.Files = new List<string>();
		foreach (ListViewItem item in lstViewFiles.Items)
		{
			messageModel.Files.Add(item.Text);
		}
		messageModel.buttons = buttonsModelList1;
		messageModel.polls = pollsModelList1;
		List<ValidationFailure> list = new MessageModelValidator().Validate(messageModel).Errors.ToList();
		if (list.Count() > 0)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(list[0].ErrorMessage, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		else
		{
			addRule.AddNewMesage(messageModel);
			Close();
		}
	}

	private void AddMessage_Load(object sender, EventArgs e)
	{
		init();
		initLanguage();
	}

	private void initLanguage()
	{
		Text = Strings.ReplyMessage;
		txtLongMessage.Hint = Strings.TypeYourMessagehere;
		materialButton1.Text = Strings.Addfile;
		materialButton3.Text = Strings.Cancel;
		materialButton2.Text = Strings.Add;
		lstViewFiles.Columns[0].Text = Strings.Files;
		groupBox11.Text = Strings.Polls;
		materialButton19.Text = Strings.AddPoll;
		lblReplyMessageExample.Text = (string.IsNullOrEmpty(Strings.ReplyMessageExample) ? "Example: Hi [NAME], how can I help?" : Strings.ReplyMessageExample);
		btnInsertName.Text = (string.IsNullOrEmpty(Strings.VariableNameButton) ? "[NAME]" : Strings.VariableNameButton);
		toolTipReplyMessage.SetToolTip(btnInsertName, string.IsNullOrEmpty(Strings.VariableNameDescription) ? "Inserts the contact's name from WhatsApp" : Strings.VariableNameDescription);
	}

	private void init()
	{
		txtLongMessage.Text = messageModel.LongMessage;
		if (messageModel.Files == null)
		{
			messageModel.Files = new List<string>();
		}
		foreach (string file in messageModel.Files)
		{
			lstViewFiles.Items.Add(file);
		}
	}

	private void AddMessage_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Escape)
		{
			Close();
		}
	}

	private void materialButton19_Click(object sender, EventArgs e)
	{
		ShowAddButtonDialog();
	}

	private void ShowAddButtonDialog()
	{
		PollModel model = new PollModel();
		AddPoll addPoll = new AddPoll(model, this);
		addPoll.ShowDialog();
	}

	public void RecievPolls(PollModel _buttonsModel)
	{
		if (_buttonsModel.editMode)
		{
			int index = pollsModelList1.FindIndex((PollModel x) => x.id == _buttonsModel.id);
			_buttonsModel.editMode = false;
			pollsModelList1[index] = _buttonsModel;
		}
		else
		{
			pollsModelList1.Add(_buttonsModel);
		}
		geteratePolls();
	}

	private void geteratePolls()
	{
		string text = Storage.DocumentHtmlString;
		string documentButtonStypeStrig = Storage.DocumentButtonStypeStrig;
		foreach (PollModel item in pollsModelList1)
		{
			string text2 = "\ud83d\udcca " + item.PollName;
			text = text + "<button style='margin:5px;" + documentButtonStypeStrig + "' type='button' id='" + HtmlPreview.Attr(item.id) + "' >" + HtmlPreview.Text(text2) + "</button>";
		}
		webBrowser1.DocumentText = text + "</body></html>";
	}

	public void RemovePoll(PollModel _pollModel)
	{
		int index = pollsModelList1.FindIndex((PollModel x) => x.id == _pollModel.id);
		pollsModelList1.Remove(pollsModelList1[index]);
		geteratePolls();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddMessage));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.panelReplyVars = new System.Windows.Forms.Panel();
		this.lblReplyMessageExample = new MaterialSkin.Controls.MaterialLabel();
		this.btnInsertName = new MaterialSkin.Controls.MaterialButton();
		this.groupBox11 = new System.Windows.Forms.GroupBox();
		this.panel1 = new System.Windows.Forms.Panel();
		this.materialButton19 = new MaterialSkin.Controls.MaterialButton();
		this.webBrowser1 = new System.Windows.Forms.WebBrowser();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.lstViewFiles = new MaterialSkin.Controls.MaterialListView();
		this.Files = new System.Windows.Forms.ColumnHeader();
		this.txtLongMessage = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.materialCard1.SuspendLayout();
		this.groupBox11.SuspendLayout();
		this.panel1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.panelReplyVars);
		this.materialCard1.Controls.Add(this.groupBox11);
		this.materialCard1.Controls.Add(this.materialButton3);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.lstViewFiles);
		this.materialCard1.Controls.Add(this.txtLongMessage);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 90);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(914, 582);
		this.materialCard1.TabIndex = 0;
		this.panelReplyVars.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.panelReplyVars.Controls.Add(this.lblReplyMessageExample);
		this.panelReplyVars.Controls.Add(this.btnInsertName);
		this.panelReplyVars.Location = new System.Drawing.Point(17, 17);
		this.panelReplyVars.Name = "panelReplyVars";
		this.panelReplyVars.Size = new System.Drawing.Size(479, 36);
		this.panelReplyVars.TabIndex = 77;
		this.lblReplyMessageExample.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.lblReplyMessageExample.Depth = 0;
		this.lblReplyMessageExample.Font = new System.Drawing.Font("Roboto", 12f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.lblReplyMessageExample.Location = new System.Drawing.Point(0, 8);
		this.lblReplyMessageExample.MouseState = MaterialSkin.MouseState.HOVER;
		this.lblReplyMessageExample.Name = "lblReplyMessageExample";
		this.lblReplyMessageExample.Size = new System.Drawing.Size(320, 22);
		this.lblReplyMessageExample.TabIndex = 0;
		this.lblReplyMessageExample.Text = "Example: Hi [NAME], how can I help?";
		this.btnInsertName.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.btnInsertName.AutoSize = false;
		this.btnInsertName.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInsertName.Depth = 0;
		this.btnInsertName.HighEmphasis = true;
		this.btnInsertName.Icon = null;
		this.btnInsertName.Location = new System.Drawing.Point(326, 0);
		this.btnInsertName.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnInsertName.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInsertName.Name = "btnInsertName";
		this.btnInsertName.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInsertName.Size = new System.Drawing.Size(153, 36);
		this.btnInsertName.TabIndex = 1;
		this.btnInsertName.Text = "[NAME]";
		this.btnInsertName.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.btnInsertName.UseAccentColor = false;
		this.btnInsertName.UseVisualStyleBackColor = true;
		this.btnInsertName.Click += new System.EventHandler(btnInsertName_Click);
		this.groupBox11.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox11.Controls.Add(this.panel1);
		this.groupBox11.Location = new System.Drawing.Point(15, 410);
		this.groupBox11.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.groupBox11.Name = "groupBox11";
		this.groupBox11.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.groupBox11.Size = new System.Drawing.Size(899, 89);
		this.groupBox11.TabIndex = 76;
		this.groupBox11.TabStop = false;
		this.groupBox11.Text = "Polls";
		this.panel1.AutoScroll = true;
		this.panel1.Controls.Add(this.materialButton19);
		this.panel1.Controls.Add(this.webBrowser1);
		this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel1.Location = new System.Drawing.Point(3, 17);
		this.panel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.panel1.Name = "panel1";
		this.panel1.Size = new System.Drawing.Size(893, 70);
		this.panel1.TabIndex = 0;
		this.materialButton19.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton19.AutoSize = false;
		this.materialButton19.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton19.BackgroundImage = YajesPlus.Properties.Resources.file_download;
		this.materialButton19.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton19.Depth = 0;
		this.materialButton19.HighEmphasis = true;
		this.materialButton19.Icon = YajesPlus.Properties.Resources.icons8_add_24px;
		this.materialButton19.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton19.Location = new System.Drawing.Point(25, 14);
		this.materialButton19.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton19.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton19.Name = "materialButton19";
		this.materialButton19.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton19.Size = new System.Drawing.Size(207, 39);
		this.materialButton19.TabIndex = 5;
		this.materialButton19.Text = "Add Poll";
		this.materialButton19.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton19.UseAccentColor = false;
		this.materialButton19.UseVisualStyleBackColor = true;
		this.materialButton19.Click += new System.EventHandler(materialButton19_Click);
		this.webBrowser1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser1.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser1.Location = new System.Drawing.Point(287, 2);
		this.webBrowser1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.webBrowser1.MinimumSize = new System.Drawing.Size(20, 20);
		this.webBrowser1.Name = "webBrowser1";
		this.webBrowser1.Size = new System.Drawing.Size(591, 59);
		this.webBrowser1.TabIndex = 2;
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = YajesPlus.Properties.Resources.icons8_cancel_25px_1;
		this.materialButton3.Location = new System.Drawing.Point(18, 526);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(155, 36);
		this.materialButton3.TabIndex = 75;
		this.materialButton3.Text = "Cancel";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = YajesPlus.Properties.Resources.icons8_save_24px;
		this.materialButton2.Location = new System.Drawing.Point(728, 526);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(168, 36);
		this.materialButton2.TabIndex = 74;
		this.materialButton2.Text = "Add ";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = YajesPlus.Properties.Resources.icons8_file_24px;
		this.materialButton1.Location = new System.Drawing.Point(728, 17);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(168, 36);
		this.materialButton1.TabIndex = 73;
		this.materialButton1.Text = "Add FIle";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.lstViewFiles.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.lstViewFiles.AutoSizeTable = false;
		this.lstViewFiles.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.lstViewFiles.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.lstViewFiles.Columns.AddRange(new System.Windows.Forms.ColumnHeader[1] { this.Files });
		this.lstViewFiles.Depth = 0;
		this.lstViewFiles.FullRowSelect = true;
		this.lstViewFiles.Location = new System.Drawing.Point(547, 77);
		this.lstViewFiles.MinimumSize = new System.Drawing.Size(200, 100);
		this.lstViewFiles.MouseLocation = new System.Drawing.Point(-1, -1);
		this.lstViewFiles.MouseState = MaterialSkin.MouseState.OUT;
		this.lstViewFiles.Name = "lstViewFiles";
		this.lstViewFiles.OwnerDraw = true;
		this.lstViewFiles.ShowItemToolTips = true;
		this.lstViewFiles.Size = new System.Drawing.Size(349, 328);
		this.lstViewFiles.TabIndex = 72;
		this.lstViewFiles.UseCompatibleStateImageBehavior = false;
		this.lstViewFiles.View = System.Windows.Forms.View.Details;
		this.lstViewFiles.KeyDown += new System.Windows.Forms.KeyEventHandler(lstViewFiles_KeyDown);
		this.Files.Text = "Files";
		this.Files.Width = 450;
		this.txtLongMessage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtLongMessage.AnimateReadOnly = false;
		this.txtLongMessage.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtLongMessage.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtLongMessage.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtLongMessage.Depth = 0;
		this.txtLongMessage.HideSelection = true;
		this.txtLongMessage.Hint = "Type Your Message here";
		this.txtLongMessage.Location = new System.Drawing.Point(17, 56);
		this.txtLongMessage.MaxLength = int.MaxValue;
		this.txtLongMessage.MouseState = MaterialSkin.MouseState.OUT;
		this.txtLongMessage.Name = "txtLongMessage";
		this.txtLongMessage.PasswordChar = '\0';
		this.txtLongMessage.ReadOnly = false;
		this.txtLongMessage.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtLongMessage.SelectedText = "";
		this.txtLongMessage.SelectionLength = 0;
		this.txtLongMessage.SelectionStart = 0;
		this.txtLongMessage.ShortcutsEnabled = true;
		this.txtLongMessage.Size = new System.Drawing.Size(479, 349);
		this.txtLongMessage.TabIndex = 71;
		this.txtLongMessage.TabStop = false;
		this.txtLongMessage.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtLongMessage.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(948, 689);
		base.Controls.Add(this.materialCard1);
		base.Icon = global::YajesPlus.Strings.AppIcon;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddMessage";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Reply Message";
		base.Load += new System.EventHandler(AddMessage_Load);
		base.KeyDown += new System.Windows.Forms.KeyEventHandler(AddMessage_KeyDown);
		this.materialCard1.ResumeLayout(false);
		this.groupBox11.ResumeLayout(false);
		this.panel1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
