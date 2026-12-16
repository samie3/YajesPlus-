namespace YajesPlus;

public class StatusNotifier
{
	public delegate void StatusUpdateHandler(object sender, ProgressEventArgs e);

	public event StatusUpdateHandler OnUpdateStatus;

	public void UpdateStatus(string status)
	{
		if (this.OnUpdateStatus != null)
		{
			ProgressEventArgs e = new ProgressEventArgs(status);
			this.OnUpdateStatus(this, e);
		}
	}
}
