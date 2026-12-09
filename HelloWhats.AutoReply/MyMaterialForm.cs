using System.Windows.Forms;
using MaterialSkin.Controls;

namespace HelloWhats.AutoReply;

public class MyMaterialForm : MaterialForm
{
	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}
}
