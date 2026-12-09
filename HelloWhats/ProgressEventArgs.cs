using System;

namespace HelloWhats;

public class ProgressEventArgs : EventArgs
{
	public string Status { get; private set; }

	public ProgressEventArgs(string status)
	{
		Status = status;
	}
}
