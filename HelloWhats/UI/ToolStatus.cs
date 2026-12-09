using System.Windows.Forms;
using WASender.enums;

namespace HelloWhats.UI;

public static class ToolStatus
{
	public static void StyleConnection(Label label, InitStatusEnum status)
	{
		switch (status)
		{
		case InitStatusEnum.Initialised:
			label.Text = "Connected";
			label.ForeColor = Theme.Success;
			break;
		case InitStatusEnum.NotInitialised:
			label.Text = "Not connected";
			label.ForeColor = Theme.Warning;
			break;
		case InitStatusEnum.Unable:
		case InitStatusEnum.Stopped:
		case InitStatusEnum.Error_Click_on_Start:
			label.ForeColor = Theme.Danger;
			break;
		default:
			label.ForeColor = Theme.InkMuted;
			break;
		}
	}

	public static void StyleRun(Label label, CampaignStatusEnum status)
	{
		switch (status)
		{
		case CampaignStatusEnum.Running:
		case CampaignStatusEnum.Finish:
			label.ForeColor = Theme.Success;
			break;
		case CampaignStatusEnum.Paused:
			label.ForeColor = Theme.Warning;
			break;
		case CampaignStatusEnum.Stopped:
		case CampaignStatusEnum.Error:
		case CampaignStatusEnum.NoPollFound:
			label.ForeColor = Theme.Danger;
			break;
		default:
			label.ForeColor = Theme.InkMuted;
			break;
		}
	}
}
