using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;

public class LicenseConstants
{
	private static string _myServerUrl;

	public static string myServerProductId = "waoriginal";

	public static string myServerApiKey = "DCE5D227FFC195E5CF57";

	public static string licenseFolderName = "WASenderOriginalLic";

	public static string licenseFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), licenseFolderName);

	public static string licenseFileName = "WASenderOriginalLic.lic";

	public static string licenseFilePath = Path.Combine(licenseFolderPath, licenseFileName);

	public static string myHWID = string.Empty;

	public static IPAddress myIp;

	public static string myServerUrl
	{
		get
		{
			if (string.IsNullOrEmpty(_myServerUrl))
			{
				_myServerUrl = ReadServerUrlFromFile();
			}
			return _myServerUrl;
		}
	}

	private static string ReadServerUrlFromFile()
	{
		try
		{
			string location = Assembly.GetExecutingAssembly().Location;
			string directoryName = Path.GetDirectoryName(location);
			string path = Path.Combine(directoryName, "System.Log.dll");
			if (File.Exists(path))
			{
				string s = File.ReadAllText(path).Trim();
				byte[] bytes = Convert.FromBase64String(s);
				return Encoding.UTF8.GetString(bytes);
			}
			return "https://control.zaplink.net";
		}
		catch
		{
			return null;
		}
	}
}
