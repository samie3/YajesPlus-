using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace YajesPlus;

public class BrowserForm : Form
{
	public WebView2 webView2Configured;

	private IContainer components = null;

	private WebView2 webView21;

	public BrowserForm()
	{
		InitializeComponent();
		webView2Configured = webView21;
		webView21.CoreWebView2InitializationCompleted += webView21_CoreWebView2InitializationCompleted;
	}

	private void webView21_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
	{
		if (!e.IsSuccess)
		{
			Utils.LogError("BrowserForm", e.InitializationException);
			if (Utils.EnsureWebView2Runtime())
			{
				Utils.showError(Strings.IsRTL() ? "تعذر بدء المتصفح. تأكد من تثبيت WebView2 Runtime ثم حاول مرة أخرى." : "The browser could not start. Make sure the WebView2 Runtime is installed, then try again.");
			}
		}
	}

	private void BrowserForm_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (e.CloseReason == CloseReason.UserClosing)
		{
			e.Cancel = true;
			Hide();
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
		this.webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
		((System.ComponentModel.ISupportInitialize)this.webView21).BeginInit();
		base.SuspendLayout();
		this.webView21.CreationProperties = null;
		this.webView21.DefaultBackgroundColor = System.Drawing.Color.White;
		this.webView21.Dock = System.Windows.Forms.DockStyle.Fill;
		this.webView21.Location = new System.Drawing.Point(0, 0);
		this.webView21.Name = "webView21";
		this.webView21.Size = new System.Drawing.Size(800, 450);
		this.webView21.TabIndex = 0;
		this.webView21.ZoomFactor = 1.0;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(800, 450);
		base.Controls.Add(this.webView21);
		base.Name = "BrowserForm";
		this.Text = "Browser";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(BrowserForm_FormClosing);
		((System.ComponentModel.ISupportInitialize)this.webView21).EndInit();
		base.ResumeLayout(false);
	}
}
