using System;
using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public sealed class ActivityBar : UserControl
{
	public static ActivityBar Current;

	private readonly Label label = new Label();

	private readonly ProgressBar bar = new ProgressBar();

	public ActivityBar()
	{
		Height = 34;
		BackColor = Theme.NavySoft;
		label.Font = Theme.BodyFont;
		label.ForeColor = Theme.Navy;
		label.AutoSize = false;
		label.TextAlign = ContentAlignment.MiddleLeft;
		label.Text = "Working...";
		bar.Style = ProgressBarStyle.Marquee;
		bar.MarqueeAnimationSpeed = 30;
		Controls.Add(label);
		Controls.Add(bar);
		Visible = false;
	}

	public static bool ShowBusy(string message)
	{
		ActivityBar host = Current;
		if (host == null || host.IsDisposed || host.Parent == null || !host.Parent.Visible)
		{
			return false;
		}
		host.Run(delegate
		{
			host.ShowBusyInternal(message);
		});
		return true;
	}

	public static void HideBusy()
	{
		ActivityBar host = Current;
		if (host == null || host.IsDisposed)
		{
			return;
		}
		host.Run(delegate
		{
			host.Visible = false;
		});
	}

	private void Run(Action action)
	{
		if (InvokeRequired)
		{
			try
			{
				BeginInvoke(action);
			}
			catch (InvalidOperationException)
			{
			}
			return;
		}
		action();
	}

	private void ShowBusyInternal(string message)
	{
		label.Text = string.IsNullOrWhiteSpace(message) ? "Working..." : message;
		Visible = true;
		BringToFront();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		label.SetBounds(16, 0, Math.Max(0, Width - 224), Height);
		bar.SetBounds(Math.Max(0, Width - 194), 13, 178, 8);
	}
}
