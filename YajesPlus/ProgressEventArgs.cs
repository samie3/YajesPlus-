using System;

namespace YajesPlus;

public class ProgressEventArgs : EventArgs
{
	public string Status { get; private set; }

	public ProgressEventArgs(string status)
	{
		Status = status;
	}
}
