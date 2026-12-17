using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace CompLock;

internal static class Web
{
	public const int AppVersion = 3;

	public static string Base = "https://deadlockconfig.com";

	public static string LastRaw;

	public static readonly string DataDir = Environment.GetEnvironmentVariable("COMPLOCK_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CompLock");

	private static string CachePath => Path.Combine(DataDir, "pack-data.json");

	public static void Init()
	{
		string environmentVariable = Environment.GetEnvironmentVariable("COMPLOCK_SITE");
		if (!string.IsNullOrEmpty(environmentVariable))
		{
			Base = environmentVariable.TrimEnd('/');
		}
		try
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
		}
		catch
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
		}
		ServicePointManager.DefaultConnectionLimit = 4;
	}

	public static HttpWebResponse Get(string url, int timeoutMs)
	{
		return (HttpWebResponse)Request(url, timeoutMs).GetResponse();
	}

	public static HttpWebRequest Request(string url, int timeoutMs)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.UserAgent = "CompLock-App/" + 3;
		httpWebRequest.Timeout = timeoutMs;
		httpWebRequest.ReadWriteTimeout = Math.Max(timeoutMs, 30000);
		httpWebRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		return httpWebRequest;
	}

	private static JObj Checked(string json)
	{
		if (!(Json.Parse(json) is JObj jObj) || jObj.Obj("files") == null || jObj.Arr("base") == null || jObj.Arr("option") == null || jObj.Str("gameinfo") == null)
		{
			throw new Exception("the site's pack data isn't in the form this app knows");
		}
		return jObj;
	}

	public static JObj Cached()
	{
		try
		{
			return File.Exists(CachePath) ? Checked(File.ReadAllText(CachePath, Encoding.UTF8)) : null;
		}
		catch
		{
			return null;
		}
	}

	public static JObj Load(int timeoutMs, out bool live, out string error)
	{
		live = false;
		error = null;
		try
		{
			string input;
			using (HttpWebResponse httpWebResponse = Get(Base + "/", timeoutMs))
			{
				using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
				input = streamReader.ReadToEnd();
			}
			Match match = Regex.Match(input, "<script id=\"pack-data\" type=\"application/json\">(.*?)</script>", RegexOptions.Singleline);
			if (!match.Success)
			{
				throw new Exception("the site's main page has no pack data");
			}
			JObj result = Checked(match.Groups[1].Value);
			try
			{
				Directory.CreateDirectory(DataDir);
				File.WriteAllText(CachePath, match.Groups[1].Value, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch
			{
			}
			LastRaw = match.Groups[1].Value;
			live = true;
			return result;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			Log.Write("site: " + ex.Message);
			return Cached();
		}
	}
}
