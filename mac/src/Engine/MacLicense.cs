using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Mac;

/// <summary>
/// The Windows activation, on the Mac: the same licence server, product, API key and answers
/// (LicenseConstants.cs, linked; LicenseControl.CheckLicenseFile / CheckLicense rewritten with HttpClient because the
/// Windows code relies on WMI and a .NET Framework-only helper). The saved licence is checked at every start; without a
/// valid one the app shows the activation page, exactly like Windows. The machine id is this Mac's
/// (<see cref="MacPlatform.MachineId"/>), so a Mac uses its own activation.
/// </summary>
public static class MacLicense
{
	public sealed class Result
	{
		public bool Valid;

		/// <summary>For the activation page: invalid, rejected, serverDown, serverError.</summary>
		public string Code = "invalid";
	}

	private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

	private static string publicIp;

	public static bool HasSavedLicense => File.Exists(MacPaths.LicenseFile) && File.ReadAllText(MacPaths.LicenseFile).Trim().Length > 0;

	/// <summary>Checks the saved licence with the server (Windows: LicenseControl.CheckLicenseFile).</summary>
	public static Result CheckSaved()
	{
		try
		{
			if (!File.Exists(MacPaths.LicenseFile))
			{
				return new Result();
			}
			string licenseKey = File.ReadAllText(MacPaths.LicenseFile).Trim();
			if (licenseKey.Length == 0)
			{
				return new Result();
			}
			string body = JsonConvert.SerializeObject(new { product_id = LicenseConstants.myServerProductId, license_file = licenseKey });
			using HttpResponseMessage response = Post("/api/verify_license", body);
			string text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
			bool valid = response.IsSuccessStatusCode && FirstPartTrue(text);
			MacLog.Write("licence", "saved licence " + (valid ? "valid" : "not valid") + " (HTTP " + (int)response.StatusCode + ")");
			return new Result { Valid = Accept(valid), Code = valid ? "" : "invalid" };
		}
		catch (Exception ex)
		{
			MacLog.Error("licence.check", ex);
			return new Result { Code = "serverDown" };
		}
	}

	/// <summary>Activates a licence key and saves the server's token (Windows: LicenseControl.CheckLicense).</summary>
	public static Result Activate(string licenseKey)
	{
		try
		{
			string body = JsonConvert.SerializeObject(new { product_id = LicenseConstants.myServerProductId, license_code = licenseKey, client_name = "", verify_type = "non_envato" });
			using HttpResponseMessage response = Post("/api/activate_license", body);
			int status = (int)response.StatusCode;
			if (!response.IsSuccessStatusCode)
			{
				MacLog.Write("licence", "activation refused (HTTP " + status + ")");
				return new Result { Code = status == 401 || status == 403 ? "rejected" : "serverError" };
			}
			string text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
			if (string.IsNullOrWhiteSpace(text))
			{
				return new Result { Code = "serverDown" };
			}
			if (!FirstPartTrue(text))
			{
				MacLog.Write("licence", "activation not accepted");
				return new Result { Code = "invalid" };
			}
			string[] parts = Clean(text).Split(',');
			string token = parts.Length > 3 && parts[3].Contains(':') ? parts[3].Split(':')[1] : "";
			try
			{
				MacPaths.WriteAtomic(MacPaths.LicenseFile, token + Environment.NewLine);
			}
			catch (Exception ex)
			{
				MacLog.Error("licence.save", ex);
			}
			MacLog.Write("licence", "activated");
			return new Result { Valid = Accept(true), Code = "" };
		}
		catch (HttpRequestException ex)
		{
			MacLog.Error("licence.activate", ex);
			return new Result { Code = "serverDown" };
		}
		catch (Exception ex)
		{
			MacLog.Error("licence.activate", ex);
			return new Result { Code = "serverDown" };
		}
	}

	/// <summary>Same decision as the Windows LicenseGate (the "LicencaValida" flag).</summary>
	private static bool Accept(bool valid)
	{
		return LicenseGate.IsValid(new Dictionary<object, object> { { LicenseGate.ValidKey, valid } });
	}

	private static string Clean(string text)
	{
		return (text ?? "").Replace("\"", string.Empty).Trim().Trim('{').Trim('}');
	}

	/// <summary>The Windows rule: the first field of the answer (status) contains "true".</summary>
	internal static bool FirstPartTrue(string text)
	{
		string[] parts = Clean(text).Split(',');
		return parts.Length > 0 && parts[0].Contains("true");
	}

	private static HttpResponseMessage Post(string path, string json)
	{
		string server = LicenseConstants.myServerUrl ?? "https://control.zaplink.net";
		HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, server.TrimEnd('/') + path)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		};
		request.Headers.TryAddWithoutValidation("LB-API-KEY", LicenseConstants.myServerApiKey);
		request.Headers.TryAddWithoutValidation("LB-URL", "http://" + MacPlatform.MachineId() + ".hwid");
		request.Headers.TryAddWithoutValidation("LB-IP", PublicIp());
		return Http.Send(request);
	}

	/// <summary>The public IP the Windows app sends too (ip.dablioweb.com, 3 s); 127.0.0.1 when unknown.</summary>
	private static string PublicIp()
	{
		if (publicIp != null)
		{
			return publicIp;
		}
		try
		{
			using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
			string json = client.GetStringAsync("http://ip.dablioweb.com/").GetAwaiter().GetResult();
			string ip = JObject.Parse(json).Value<string>("ip");
			if (!string.IsNullOrEmpty(ip) && IPAddress.TryParse(ip, out _))
			{
				return publicIp = ip;
			}
		}
		catch (Exception)
		{
		}
		return "127.0.0.1";
	}
}
