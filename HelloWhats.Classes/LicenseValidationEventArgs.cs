using System;

namespace HelloWhats.Classes;

public class LicenseValidationEventArgs : EventArgs
{
	public TimeSpan TimeSinceLastValidation { get; set; }

	public DateTime ValidationTime { get; set; }

	public bool IsValid { get; set; }
}
