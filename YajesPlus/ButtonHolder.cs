using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using WASender.enums;
using YajesPlus.AutoReply;

namespace YajesPlus;

public class ButtonHolder : MyMaterialPopOp
{
	private YajesForm waSenderForm;

	private ButtonHolderModel buttonHolderModel;

	private IContainer components = null;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private MaterialLabel materialLabel1;

	private MaterialButton materialButton1;

	private WebBrowser webBrowser1;

	private MaterialTextBox2 materialTextBox22;

	private MaterialButton materialButton2;

	private MaterialButton materialButton3;

	private MaterialLabel materialLabel2;

	private MaterialComboBox materialComboBox1;

	public ButtonHolder(YajesForm _waSenderForm, ButtonHolderModel _buttonHolderModel)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		buttonHolderModel = _buttonHolderModel;
		waSenderForm = _waSenderForm;
		if (buttonHolderModel.buttons == null)
		{
			buttonHolderModel.buttons = new List<ButtonsModel>();
		}
		fillifrequired();
	}

	private void fillifrequired()
	{
		materialTextBox21.Text = buttonHolderModel.title;
		materialTextBox22.Text = buttonHolderModel.footer;
	}

	private void ButtonHolder_Load(object sender, EventArgs e)
	{
		initLanguages();
		webBrowser1.DocumentCompleted += browser1_DocumentCompleted;
		materialComboBox1.DisplayMember = "Text";
		materialComboBox1.ValueMember = "Value";
		materialComboBox1.Items.Add(new
		{
			Text = Strings.CalltoActionButton,
			Value = "1"
		});
		materialComboBox1.Items.Add(new
		{
			Text = Strings.ReplyButtons,
			Value = "2"
		});
		List<ButtonsModel> buttons = buttonHolderModel.buttons;
		if (buttonHolderModel.buttonType == "1")
		{
			materialComboBox1.SelectedIndex = 0;
		}
		else if (buttonHolderModel.buttonType == "2")
		{
			materialComboBox1.SelectedIndex = 1;
		}
		buttonHolderModel.buttons = buttons;
		if (buttonHolderModel.buttons != null && buttonHolderModel.buttons.Count() > 0)
		{
			Task.Factory.StartNew(delegate
			{
				Thread.Sleep(100);
				Invoke((Action)delegate
				{
					generateButtons();
				});
			});
		}
		if (buttonHolderModel.editMode)
		{
			materialButton3.Visible = true;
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
			string buttonType = ((dynamic)materialComboBox1.SelectedItem).Value;
			ButtonsModel buttonsModel = buttonHolderModel.buttons.Where((ButtonsModel x) => x.id == btnId).FirstOrDefault();
			buttonsModel.editMode = true;
			AddButton addButton = new AddButton(buttonsModel, this, buttonType);
			addButton.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void initLanguages()
	{
		Text = Strings.Buttons;
		materialTextBox21.Hint = Strings.title + "*";
		materialLabel1.Text = Strings.Buttons;
		materialButton1.Text = Strings.AddButton;
		materialTextBox22.Hint = Strings.FooterText;
		materialLabel2.Text = Strings.ButtonType;
	}

	public void RecievButton(ButtonsModel _buttonsModel)
	{
		if (_buttonsModel.editMode)
		{
			int index = buttonHolderModel.buttons.FindIndex((ButtonsModel x) => x.id == _buttonsModel.id);
			_buttonsModel.editMode = false;
			buttonHolderModel.buttons[index] = _buttonsModel;
		}
		else
		{
			buttonHolderModel.buttons.Add(_buttonsModel);
		}
		generateButtons();
	}

	private void generateButtons()
	{
		string text = Storage.DocumentHtmlString;
		string documentButtonStypeStrig = Storage.DocumentButtonStypeStrig;
		foreach (ButtonsModel button in buttonHolderModel.buttons)
		{
			string text2 = "";
			text2 = ((button.buttonTypeEnum != ButtonTypeEnum.PHONE_NUMBER) ? ((button.buttonTypeEnum != ButtonTypeEnum.URL) ? button.text : ("\ud83d\udd17 " + button.text)) : ("\ud83d\udcde" + button.text));
			text = text + "<button style='margin:5px;width:100%;" + documentButtonStypeStrig + "' type='button' id='" + HtmlPreview.Attr(button.id) + "' >" + HtmlPreview.Text(text2) + "</button>";
		}
		webBrowser1.DocumentText = text + "</body></html>";
		if (buttonHolderModel.buttons.Count() >= 3)
		{
			materialButton1.Enabled = false;
		}
		else
		{
			materialButton1.Enabled = true;
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialComboBox1.SelectedIndex < 0)
		{
			Utils.showError(Strings.PleaseSelectButtonType);
			return;
		}
		ButtonsModel buttonsModel = new ButtonsModel();
		buttonsModel.buttonTypeEnum = ButtonTypeEnum.NONE;
		string buttonType = ((dynamic)materialComboBox1.SelectedItem).Value;
		AddButton addButton = new AddButton(buttonsModel, this, buttonType);
		addButton.ShowDialog();
	}

	public void RemoveButton(ButtonsModel _buttonsModel)
	{
		int index = buttonHolderModel.buttons.FindIndex((ButtonsModel x) => x.id == _buttonsModel.id);
		buttonHolderModel.buttons.Remove(buttonHolderModel.buttons[index]);
		generateButtons();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		if (buttonHolderModel.buttons.Count() == 0)
		{
			Utils.showError(Strings.PleaseaddOneorMoreButtons);
			return;
		}
		if (materialTextBox21.Text == "")
		{
			Utils.showError(Strings.PleaseEnterTitle);
			return;
		}
		buttonHolderModel.title = materialTextBox21.Text;
		buttonHolderModel.footer = materialTextBox22.Text;
		waSenderForm.RecievButton(buttonHolderModel);
		Close();
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		waSenderForm.RemoveButton(buttonHolderModel);
		Close();
	}

	private void materialComboBox1_SelectedIndexChanged(object sender, EventArgs e)
	{
		string documentHtmlString = Storage.DocumentHtmlString;
		webBrowser1.DocumentText = documentHtmlString;
		string buttonType = ((dynamic)materialComboBox1.SelectedItem).Value;
		buttonHolderModel.buttonType = buttonType;
		buttonHolderModel.buttons = new List<ButtonsModel>();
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.materialLabel2 = new MaterialSkin.Controls.MaterialLabel();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.webBrowser1 = new System.Windows.Forms.WebBrowser();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialComboBox1);
		this.materialCard1.Controls.Add(this.materialLabel2);
		this.materialCard1.Controls.Add(this.materialButton3);
		this.materialCard1.Controls.Add(this.materialTextBox22);
		this.materialCard1.Controls.Add(this.webBrowser1);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(14, 86);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(422, 686);
		this.materialCard1.TabIndex = 0;
		this.materialComboBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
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
		this.materialComboBox1.Location = new System.Drawing.Point(158, 85);
		this.materialComboBox1.MaxDropDownItems = 4;
		this.materialComboBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialComboBox1.Name = "materialComboBox1";
		this.materialComboBox1.Size = new System.Drawing.Size(246, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 8;
		this.materialComboBox1.SelectedIndexChanged += new System.EventHandler(materialComboBox1_SelectedIndexChanged);
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Depth = 0;
		this.materialLabel2.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(17, 102);
		this.materialLabel2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(87, 19);
		this.materialLabel2.TabIndex = 7;
		this.materialLabel2.Text = "Button Type";
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = YajesPlus.Properties.Resources.icons8_Delete_24px;
		this.materialButton3.Location = new System.Drawing.Point(20, 627);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(179, 36);
		this.materialButton3.TabIndex = 6;
		this.materialButton3.Text = "Delete";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Visible = false;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Footer";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(17, 541);
		this.materialTextBox22.MaxLength = 100;
		this.materialTextBox22.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox22.Name = "materialTextBox22";
		this.materialTextBox22.PasswordChar = '\0';
		this.materialTextBox22.PrefixSuffixText = null;
		this.materialTextBox22.ReadOnly = false;
		this.materialTextBox22.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox22.SelectedText = "";
		this.materialTextBox22.SelectionLength = 0;
		this.materialTextBox22.SelectionStart = 0;
		this.materialTextBox22.ShortcutsEnabled = true;
		this.materialTextBox22.Size = new System.Drawing.Size(388, 48);
		this.materialTextBox22.TabIndex = 5;
		this.materialTextBox22.TabStop = false;
		this.materialTextBox22.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox22.TrailingIcon = null;
		this.materialTextBox22.UseSystemPasswordChar = false;
		this.webBrowser1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser1.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser1.Location = new System.Drawing.Point(17, 224);
		this.webBrowser1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.webBrowser1.MinimumSize = new System.Drawing.Size(20, 20);
		this.webBrowser1.Name = "webBrowser1";
		this.webBrowser1.ScrollBarsEnabled = false;
		this.webBrowser1.Size = new System.Drawing.Size(388, 284);
		this.webBrowser1.TabIndex = 3;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = YajesPlus.Properties.Resources.icons8_save_24px;
		this.materialButton2.Location = new System.Drawing.Point(225, 627);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(179, 36);
		this.materialButton2.TabIndex = 4;
		this.materialButton2.Text = "Add";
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
		this.materialButton1.Icon = YajesPlus.Properties.Resources.icons8_add_24px1;
		this.materialButton1.Location = new System.Drawing.Point(158, 160);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(247, 36);
		this.materialButton1.TabIndex = 3;
		this.materialButton1.Text = "Add Button";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(17, 174);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(56, 19);
		this.materialLabel1.TabIndex = 2;
		this.materialLabel1.Text = "Buttons";
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Title";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(17, 17);
		this.materialTextBox21.MaxLength = 100;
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
		this.materialTextBox21.Size = new System.Drawing.Size(388, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(453, 789);
		base.Controls.Add(this.materialCard1);
		base.Name = "ButtonHolder";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "ButtonHolder";
		base.Load += new System.EventHandler(ButtonHolder_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
