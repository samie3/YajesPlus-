using System.Windows.Forms;

namespace HelloWhats.AutoReply;

public class MyMaterialPopOp : MyMaterialForm
{
	protected override bool ProcessDialogKey(Keys keyData)
	{
		if (Control.ModifierKeys == Keys.None && keyData == Keys.Escape)
		{
			Close();
			return true;
		}
		return base.ProcessDialogKey(keyData);
	}
}
