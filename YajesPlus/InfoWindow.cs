using System;
using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.Properties;
using YajesPlus.AutoReply;

namespace YajesPlus;

public class InfoWindow : MyMaterialPopOp
{
	private string readmoreImageBase = "";

	private int infoRowNumbr;

	private IContainer components = null;

	private MaterialCard materialCard1;

	private WebBrowser webBrowser1;

	private MaterialButton materialButton1;

	public InfoWindow(int _infoRowNumbr)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		infoRowNumbr = _infoRowNumbr;
	}

	private void InfoWindow_Load(object sender, EventArgs e)
	{
		initLanguages();
		setText();
	}

	private void setText()
	{
		if (infoRowNumbr == 0)
		{
			StringBuilder stringBuilder = new StringBuilder("");
			stringBuilder.AppendLine("<html>");
			stringBuilder.AppendLine("<body style='font-family: monospace;'>");
			stringBuilder.AppendLine("<p>" + Strings.NAMEvariableinsertsausersnameintoamessageautomaticallywhilesendingmessages + "</p>");
			stringBuilder.AppendLine("<p>" + Strings.Donottranslatethisvariableintoanyotherlanguage + ".</p>");
			stringBuilder.AppendLine("<p style='color:red'>" + Strings.ImportantNotethisvariableonlyworksforthosenumberswho + ".</p>");
			stringBuilder.AppendLine("</body></html>");
			webBrowser1.DocumentText = stringBuilder.ToString();
		}
		else if (infoRowNumbr == 1)
		{
			StringBuilder stringBuilder2 = new StringBuilder("");
			stringBuilder2.AppendLine("<html>");
			stringBuilder2.AppendLine("<body style='font-family: monospace;'>");
			stringBuilder2.AppendLine(Strings.SPOILERthisvariableSendWhatsAppmessageswithspoilertags + ".");
			stringBuilder2.AppendLine("<img src='https://i.imgur.com/QxY9jxR.png' />");
			stringBuilder2.AppendLine("<img src='https://i.ibb.co/qg1DsgG/QxY9jxR.png' />");
			stringBuilder2.AppendLine("<p style='color:red'>" + Strings.NoteSpoilerswillnotworkforiOS + ".</p>");
			stringBuilder2.AppendLine("</body></html>");
			webBrowser1.DocumentText = stringBuilder2.ToString();
		}
	}

	private void initLanguages()
	{
		Text = Strings.Info;
		materialButton1.Text = Strings.Close;
	}

	private void materialButton1_Click(object sender, EventArgs e)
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.webBrowser1 = new System.Windows.Forms.WebBrowser();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.webBrowser1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 97);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(508, 465);
		this.materialCard1.TabIndex = 1;
		this.webBrowser1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser1.Location = new System.Drawing.Point(17, 17);
		this.webBrowser1.MinimumSize = new System.Drawing.Size(20, 20);
		this.webBrowser1.Name = "webBrowser1";
		this.webBrowser1.Size = new System.Drawing.Size(474, 431);
		this.webBrowser1.TabIndex = 1;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = YajesPlus.Properties.Resources.icons8_close_window_24px;
		this.materialButton1.Location = new System.Drawing.Point(366, 580);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(159, 36);
		this.materialButton1.TabIndex = 2;
		this.materialButton1.Text = "Close";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(542, 627);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.Name = "InfoWindow";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Info";
		base.Load += new System.EventHandler(InfoWindow_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
