using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.Properties;
using YajesPlus.AutoReply;
using WASender;

namespace YajesPlus;

public class AddKeyMarker : MyMaterialPopOp
{
	private KeyMarker keyMarker;

	private string PreviousText;

	private IContainer components = null;

	private MaterialCard materialCard1;

	private MaterialButton btnSave;

	private MaterialMultiLineTextBox2 materialMultiLineTextBox21;

	private MaterialButton btnDelete;

	public AddKeyMarker(KeyMarker _keyMarker, string previous = "")
	{
		keyMarker = _keyMarker;
		PreviousText = previous;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
	}

	private void init()
	{
		Text = Strings.AddKeyMarker;
		btnSave.Text = Strings.SaveNClose;
		btnDelete.Text = Strings.Delete;
		if (PreviousText != "")
		{
			materialMultiLineTextBox21.Text = PreviousText;
		}
		else
		{
			btnDelete.Enabled = false;
		}
	}

	private void btnSave_Click(object sender, EventArgs e)
	{
		string msg = materialMultiLineTextBox21.Text;
		if (!msg.StartsWith("{{") || !msg.EndsWith("}}") || msg.Trim().Contains(Environment.NewLine))
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.KeyMarkerFormatinIncorrect, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
			return;
		}
		if (!msg.StartsWith("{{ KEY :"))
		{
			MaterialSnackBar materialSnackBar2 = new MaterialSnackBar(Strings.WrongKey, Strings.OK, UseAccentColor: true);
			materialSnackBar2.Show(this);
			return;
		}
		string keyMarkersFilePath = Config.GetKeyMarkersFilePath();
		string text = "";
		if (!File.Exists(keyMarkersFilePath))
		{
			File.Create(keyMarkersFilePath).Close();
		}
		else
		{
			text = File.ReadAllText(keyMarkersFilePath);
		}
		if (PreviousText == "")
		{
			if (text.Contains(msg))
			{
				MaterialSnackBar materialSnackBar3 = new MaterialSnackBar(Strings.SelectedKeyMarkeralreadyExist, Strings.OK, UseAccentColor: true);
				materialSnackBar3.Show(this);
				return;
			}
			string contents = text + Environment.NewLine + msg;
			YajesPlus.Utils.WriteAllTextAtomic(keyMarkersFilePath, contents);
		}
		else
		{
			string text2 = text.Replace(PreviousText, msg) + Environment.NewLine;
			int num = (from x in text2.Split('\n')
				where x.Trim().Replace("\r", "") == msg
				select x).Count();
			if (num > 1)
			{
				MaterialSnackBar materialSnackBar4 = new MaterialSnackBar(Strings.SelectedKeyMarkeralreadyExist, Strings.OK, UseAccentColor: true);
				materialSnackBar4.Show(this);
				return;
			}
			YajesPlus.Utils.WriteAllTextAtomic(keyMarkersFilePath, text2);
		}
		keyMarker.LoadMarkers();
		Hide();
	}

	private void btnDelete_Click(object sender, EventArgs e)
	{
		string keyMarkersFilePath = Config.GetKeyMarkersFilePath();
		string text = File.ReadAllText(keyMarkersFilePath);
		string contents = text.Replace(PreviousText, "");
		YajesPlus.Utils.WriteAllTextAtomic(keyMarkersFilePath, contents);
		keyMarker.LoadMarkers();
		Hide();
	}

	private void AddKeyMarker_Load(object sender, EventArgs e)
	{
		InitLanguage();
	}

	private void InitLanguage()
	{
		Text = Strings.AddKeyMarker;
		btnDelete.Text = Strings.Delete;
		btnSave.Text = Strings.Save;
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
		this.materialMultiLineTextBox21 = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.btnDelete = new MaterialSkin.Controls.MaterialButton();
		this.btnSave = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialMultiLineTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 92);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(470, 248);
		this.materialCard1.TabIndex = 0;
		this.materialMultiLineTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialMultiLineTextBox21.AnimateReadOnly = false;
		this.materialMultiLineTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialMultiLineTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialMultiLineTextBox21.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.materialMultiLineTextBox21.Depth = 0;
		this.materialMultiLineTextBox21.HideSelection = true;
		this.materialMultiLineTextBox21.Location = new System.Drawing.Point(17, 17);
		this.materialMultiLineTextBox21.MaxLength = 32767;
		this.materialMultiLineTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialMultiLineTextBox21.Name = "materialMultiLineTextBox21";
		this.materialMultiLineTextBox21.PasswordChar = '\0';
		this.materialMultiLineTextBox21.ReadOnly = false;
		this.materialMultiLineTextBox21.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.materialMultiLineTextBox21.SelectedText = "";
		this.materialMultiLineTextBox21.SelectionLength = 0;
		this.materialMultiLineTextBox21.SelectionStart = 0;
		this.materialMultiLineTextBox21.ShortcutsEnabled = true;
		this.materialMultiLineTextBox21.Size = new System.Drawing.Size(436, 211);
		this.materialMultiLineTextBox21.TabIndex = 0;
		this.materialMultiLineTextBox21.TabStop = false;
		this.materialMultiLineTextBox21.Text = "{{ KEY : hi | hello | hi there | greetings }}";
		this.materialMultiLineTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialMultiLineTextBox21.UseSystemPasswordChar = false;
		this.btnDelete.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.btnDelete.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnDelete.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnDelete.Depth = 0;
		this.btnDelete.HighEmphasis = true;
		this.btnDelete.Icon = YajesPlus.Properties.Resources.icons8_Delete_24px;
		this.btnDelete.Location = new System.Drawing.Point(17, 373);
		this.btnDelete.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnDelete.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnDelete.Name = "btnDelete";
		this.btnDelete.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnDelete.Size = new System.Drawing.Size(101, 36);
		this.btnDelete.TabIndex = 2;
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
		this.btnSave.Icon = YajesPlus.Properties.Resources.icons8_save_24px;
		this.btnSave.Location = new System.Drawing.Point(401, 373);
		this.btnSave.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnSave.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSave.Name = "btnSave";
		this.btnSave.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSave.Size = new System.Drawing.Size(86, 36);
		this.btnSave.TabIndex = 1;
		this.btnSave.Text = "Save";
		this.btnSave.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSave.UseAccentColor = false;
		this.btnSave.UseVisualStyleBackColor = true;
		this.btnSave.Click += new System.EventHandler(btnSave_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(504, 428);
		base.Controls.Add(this.btnDelete);
		base.Controls.Add(this.btnSave);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddKeyMarker";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "AddKeyMarker";
		base.Load += new System.EventHandler(AddKeyMarker_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
