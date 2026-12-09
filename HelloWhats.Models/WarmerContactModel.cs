using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

namespace HelloWhats.Models;

public class WarmerContactModel
{
	public string ID { get; set; }

	public string Name { get; set; }

	public string Number { get; set; }

	public string toAccountId { get; set; }

	public WebView2 webview { get; set; }

	public TabPage tabPage { get; set; }
}
