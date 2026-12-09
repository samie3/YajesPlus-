using System.Globalization;
using System.Windows.Forms;

namespace HelloWhats.CustomInputs;

public class Int32TextBox : TextBox
{
	protected override void OnKeyPress(KeyPressEventArgs e)
	{
		base.OnKeyPress(e);
		NumberFormatInfo numberFormat = CultureInfo.CurrentCulture.NumberFormat;
		string text = e.KeyChar.ToString();
		if (!char.IsDigit(text, 0) && (base.SelectionStart != 0 || !text.Equals(numberFormat.NegativeSign)) && ((e.KeyChar != '\u0016' && e.KeyChar != '\u0003') || (Control.ModifierKeys & Keys.Control) != Keys.Control) && e.KeyChar != '\b')
		{
			e.Handled = true;
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 770)
		{
			string text = Clipboard.GetText();
			if (string.IsNullOrEmpty(text) || (text.IndexOf('+') >= 0 && base.SelectionStart != 0) || !int.TryParse(text, out var result) || (result < 0 && base.SelectionStart != 0))
			{
				return;
			}
		}
		base.WndProc(ref m);
	}
}
