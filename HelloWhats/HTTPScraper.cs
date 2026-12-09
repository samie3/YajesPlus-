using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HelloWhats;

public static class HTTPScraper
{
	public static List<string[]> ParseHTML(string HTML, string Template)
	{
		List<string[]> list = new List<string[]>();
		Match match = Regex.Match(HTML, Template);
		while (match.Success)
		{
			string[] array = new string[match.Groups.Count];
			for (int i = 0; i < match.Groups.Count; i++)
			{
				array[i] = match.Groups[i].Value;
			}
			list.Add(array);
			match = match.NextMatch();
		}
		return list;
	}

	public static string ClearString(string Source)
	{
		Source = Source.Replace("   ", " ");
		char[] array = Source.ToCharArray();
		char[] array2 = new char[3] { '\n', '\r', '\t' };
		for (int i = 0; i < Source.Length - 1; i++)
		{
			if (Source[i] == ' ' && Source[i + 1] == ' ')
			{
				array[i] = '*';
				array[i + 1] = '*';
			}
			for (int j = 0; j < array2.Length; j++)
			{
				if (array[i] == array2[j])
				{
					array[i] = '*';
				}
			}
		}
		return new string(array).Replace("*", "");
	}

	public static async Task<string> GetPageAsync(string Url)
	{
		try
		{
			ServicePointManager.Expect100Continue = false;
			ServicePointManager.DefaultConnectionLimit = 7000;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(Url);
			httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/67.0.3396.99 Safari/537.36";
			httpWebRequest.KeepAlive = false;
			httpWebRequest.MaximumAutomaticRedirections = 15;
			httpWebRequest.AllowAutoRedirect = true;
			httpWebRequest.Timeout = 7000;
			HttpWebResponse httpWebResponse = (HttpWebResponse)(await httpWebRequest.GetResponseAsync());
			Stream responseStream = httpWebResponse.GetResponseStream();
			StreamReader streamReader = new StreamReader(responseStream);
			string result = streamReader.ReadToEnd();
			streamReader.Close();
			streamReader.Dispose();
			responseStream.Close();
			responseStream.Dispose();
			httpWebResponse.Close();
			return result;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	public static string GetPage(string Url, string PostData)
	{
		try
		{
			ServicePointManager.Expect100Continue = false;
			ServicePointManager.DefaultConnectionLimit = 7000;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Ssl3;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(Url);
			httpWebRequest.MaximumAutomaticRedirections = 15;
			httpWebRequest.AllowAutoRedirect = true;
			httpWebRequest.Timeout = 7000;
			httpWebRequest.Method = "POST";
			byte[] bytes = Encoding.UTF8.GetBytes(PostData);
			httpWebRequest.ContentType = "application/x-www-form-urlencoded";
			httpWebRequest.ContentLength = bytes.Length;
			Stream requestStream = httpWebRequest.GetRequestStream();
			requestStream.Write(bytes, 0, bytes.Length);
			requestStream.Close();
			HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			Stream responseStream = httpWebResponse.GetResponseStream();
			StreamReader streamReader = new StreamReader(responseStream);
			string result = streamReader.ReadToEnd();
			streamReader.Close();
			streamReader.Dispose();
			responseStream.Close();
			responseStream.Dispose();
			httpWebResponse.Close();
			return result;
		}
		catch
		{
			return "";
		}
	}

	public static string GetPage(string Url)
	{
		try
		{
			ServicePointManager.Expect100Continue = false;
			ServicePointManager.DefaultConnectionLimit = 7000;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(Url);
			httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/67.0.3396.99 Safari/537.36";
			httpWebRequest.KeepAlive = false;
			httpWebRequest.MaximumAutomaticRedirections = 15;
			httpWebRequest.AllowAutoRedirect = true;
			httpWebRequest.Timeout = 7000;
			HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			Stream responseStream = httpWebResponse.GetResponseStream();
			StreamReader streamReader = new StreamReader(responseStream);
			string result = streamReader.ReadToEnd();
			streamReader.Close();
			streamReader.Dispose();
			responseStream.Close();
			responseStream.Dispose();
			httpWebResponse.Close();
			return result;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}
}
