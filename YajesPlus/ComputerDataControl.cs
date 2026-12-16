using System;
using System.Management;
using System.Net;
using Newtonsoft.Json.Linq;

public class ComputerDataControl
{
	public static string GetProcessorId()
	{
		try
		{
			string result = string.Empty;
			SelectQuery query = new SelectQuery("Win32_processor");
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(query);
			ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			foreach (ManagementObject item in managementObjectCollection)
			{
				result = item["processorId"].ToString();
			}
			return result;
		}
		catch (Exception)
		{
			return "NOT-GetProcessorId";
		}
	}

	public static string GetMACAddress()
	{
		try
		{
			ManagementClass managementClass = new ManagementClass("Win32_NetworkAdapterConfiguration");
			ManagementObjectCollection instances = managementClass.GetInstances();
			string text = string.Empty;
			foreach (ManagementObject item in instances)
			{
				if (text.Equals(string.Empty))
				{
					if (Convert.ToBoolean(item["IPEnabled"]))
					{
						text = item["MacAddress"].ToString();
					}
					item.Dispose();
				}
				text = text.Replace(":", string.Empty);
			}
			return text;
		}
		catch (Exception)
		{
			return "NOT-GetMACAddress";
		}
	}

	public static string GetMotherBoardID()
	{
		try
		{
			string result = string.Empty;
			SelectQuery query = new SelectQuery("Win32_BaseBoard");
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(query);
			ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			foreach (ManagementObject item in managementObjectCollection)
			{
				result = item["SerialNumber"].ToString();
			}
			return result;
		}
		catch (Exception)
		{
			return "NOT-GetMotherBoardID";
		}
	}

	public static IPAddress GetMyIP()
	{
		if (LicenseConstants.myIp != null)
		{
			return LicenseConstants.myIp;
		}
		try
		{
			System.Net.HttpWebRequest request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://ip.dablioweb.com/");
			request.Timeout = 3000;
			request.ReadWriteTimeout = 3000;
			using System.Net.HttpWebResponse response = (System.Net.HttpWebResponse)request.GetResponse();
			using System.IO.StreamReader reader = new System.IO.StreamReader(response.GetResponseStream());
			string json = reader.ReadToEnd();
			JObject jObject = JObject.Parse(json);
			string text = (string?)jObject["ip"];
			if (text != null && !string.IsNullOrEmpty(text))
			{
				return LicenseConstants.myIp = IPAddress.Parse(text);
			}
			return IPAddress.Parse("127.0.0.1");
		}
		catch (Exception)
		{
			return IPAddress.Parse("127.0.0.1");
		}
	}
}
