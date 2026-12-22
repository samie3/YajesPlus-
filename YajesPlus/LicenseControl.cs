using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Async.Reviser;

public class LicenseControl
{
	private const int HTTP_TIMEOUT = 15000;

	public static string LastError = "";

	private static HttpWebRequest CreateRequest(string url)
	{
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
		request.Method = "POST";
		request.ContentType = "application/json";
		request.Timeout = HTTP_TIMEOUT;
		request.ReadWriteTimeout = HTTP_TIMEOUT;
		request.Headers.Add("LB-API-KEY", LicenseConstants.myServerApiKey);
		// The public IP lookup is a network call and the machine ID a WMI query: run them side by side.
		System.Threading.Tasks.Task<string> ip = System.Threading.Tasks.Task.Run(() => ComputerDataControl.GetMyIP().ToString());
		request.Headers.Add("LB-URL", "http://" + GetHWID() + ".hwid");
		request.Headers.Add("LB-IP", ip.GetAwaiter().GetResult());
		return request;
	}

	public static Dictionary<object, object> CheckLicenseFile()
	{
		try
		{
			if (!Directory.Exists(LicenseConstants.licenseFolderPath))
			{
				Directory.CreateDirectory(LicenseConstants.licenseFolderPath);
			}
			if (!File.Exists(LicenseConstants.licenseFilePath))
			{
				return MakeFalse("00.00.00.05");
			}

			// The token is kept encrypted for the Windows user (DPAPI); a plain token from an older version is encrypted here.
			string stored = File.ReadAllText(LicenseConstants.licenseFilePath).Trim();
			string licenseKey = YajesPlus.Utils.UnprotectSecret(stored).Trim();
			if (licenseKey.Length > 0 && !stored.StartsWith("dpapi:", StringComparison.Ordinal))
			{
				SaveLicenseToken(licenseKey);
			}

			ServicePointManager.SecurityProtocol = YajesPlus.AuditRules.HardenTls(ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12);
			string payload = Newtonsoft.Json.JsonConvert.SerializeObject(new { product_id = LicenseConstants.myServerProductId, license_file = licenseKey });
			HttpWebRequest httpWebRequest = CreateRequest(LicenseConstants.myServerUrl + "/api/verify_license");
			byte[] body = Encoding.UTF8.GetBytes(payload);
			httpWebRequest.ContentLength = body.Length;
			using (Stream stream = httpWebRequest.GetRequestStream())
			{
				stream.Write(body, 0, body.Length);
			}
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				string responseText = new StreamReader(httpWebResponse.GetResponseStream()).ReadToEnd();
				responseText = responseText.Replace("\"", string.Empty).Trim('{').Trim('}');
				string[] parts = responseText.Split(',');
				if (!parts[0].Contains("true"))
				{
					return MakeFalse("false2");
				}
				string verifiedToken = parts.Length > 3 ? parts[3].Split(':')[1] : licenseKey;
				return new Dictionary<object, object> { { "LicencaValida", IsAccepted(responseText, verifiedToken) } };
			}
		}
		catch
		{
			return MakeFalse("00.00.00.03");
		}
	}

	private static void SaveLicenseToken(string token)
	{
		try
		{
			Directory.CreateDirectory(LicenseConstants.licenseFolderPath);
			File.WriteAllText(LicenseConstants.licenseFilePath, YajesPlus.Utils.ProtectSecret((token ?? "").Trim()) + Environment.NewLine);
		}
		catch (Exception ex)
		{
			YajesPlus.Utils.LogError("License.Save", ex);
		}
	}

	public static Dictionary<object, object> CheckLicense(string licenseKey, string clientName = null)
	{
		LastError = "";
		try
		{
			ServicePointManager.SecurityProtocol = YajesPlus.AuditRules.HardenTls(ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12);
			string payload = Newtonsoft.Json.JsonConvert.SerializeObject(new { product_id = LicenseConstants.myServerProductId, license_code = licenseKey, client_name = clientName ?? "", verify_type = "non_envato" });
			HttpWebRequest httpWebRequest = CreateRequest(LicenseConstants.myServerUrl + "/api/activate_license");
			byte[] body = Encoding.UTF8.GetBytes(payload);
			httpWebRequest.ContentLength = body.Length;
			using (Stream stream = httpWebRequest.GetRequestStream())
			{
				stream.Write(body, 0, body.Length);
			}
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				string responseText = new StreamReader(httpWebResponse.GetResponseStream()).ReadToEnd();
				if (string.IsNullOrWhiteSpace(responseText))
				{
					LastError = "server_no_reply";
				}
				responseText = responseText.Replace("\"", string.Empty).Trim('{').Trim('}');
				string[] parts = responseText.Split(',');

				if (parts[0].Contains("true"))
				{
					string token = parts.Length > 3 ? parts[3].Split(':')[1] : "";
					try
					{
						SaveLicenseToken(token);
					}
					catch
					{
					}
					return new Dictionary<object, object> { { "LicencaValida", IsAccepted(responseText, token) } };
				}

				return MakeFalse("false1");
			}
		}
		catch (WebException ex) when (ex.Response is HttpWebResponse errorResponse)
		{
			int status = (int)errorResponse.StatusCode;
			LastError = status == 401 || status == 403 ? "server_rejected" : "server_error";
			return MakeFalse("false4");
		}
		catch
		{
			LastError = "server_unreachable";
			return MakeFalse("false3");
		}
	}

	public static bool CheckActivationServer(string serverUrl)
	{
		try
		{
			ServicePointManager.SecurityProtocol = YajesPlus.AuditRules.HardenTls(ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12);
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serverUrl);
			request.Method = "HEAD";
			request.Timeout = HTTP_TIMEOUT;
			request.AllowAutoRedirect = true;
			using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
			{
				return response.StatusCode == HttpStatusCode.OK;
			}
		}
		catch
		{
			return false;
		}
	}

	// The machine ID cannot change while the app runs; the WMI queries behind it are slow, so they run once.
	private static string cachedHwid;

	public static string GetHWID()
	{
		string known = cachedHwid;
		if (known != null)
		{
			return LicenseConstants.myHWID = known;
		}
		try
		{
			string processorId = ComputerDataControl.GetProcessorId();
			string motherBoardID = ComputerDataControl.GetMotherBoardID();
			string id = GenerateSHA(processorId + motherBoardID);
			cachedHwid = id;
			return LicenseConstants.myHWID = id;
		}
		catch
		{
			return "NULL";
		}
	}

	private static string GenerateSHA(string inputString)
	{
		SHA1 sha1 = SHA1.Create();
		byte[] bytes = Encoding.UTF8.GetBytes(inputString);
		byte[] hash = sha1.ComputeHash(bytes);
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < hash.Length; i++)
		{
			sb.Append(hash[i].ToString("X2"));
		}
		return sb.ToString().ToLower();
	}

	private static bool IsAccepted(string responseText, string token)
	{
		return MethodoInfo.IPEndPointer(responseText, token, LicenseConstants.myServerProductId) != null;
	}

	private static Dictionary<object, object> MakeFalse(string code)
	{
		return new Dictionary<object, object> { { code, false } };
	}
}
