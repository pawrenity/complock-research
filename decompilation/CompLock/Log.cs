using System;
using System.IO;

namespace CompLock;

internal static class Log
{
	private static readonly object gate = new object();

	public static void Write(string s)
	{
		try
		{
			lock (gate)
			{
				Directory.CreateDirectory(Web.DataDir);
				string text = Path.Combine(Web.DataDir, "log.txt");
				if (File.Exists(text) && new FileInfo(text).Length > 200000)
				{
					File.Delete(text);
				}
				File.AppendAllText(text, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\r\n");
			}
		}
		catch
		{
		}
	}
}
