using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace CompLock;

internal static class Steam
{
	public const string AppId = "1422450";

	private static readonly string[] Inside = new string[3] { "game\\citadel", "citadel", "" };

	private static readonly string[] Below = new string[6] { "game\\citadel", "citadel", "", "steamapps\\common\\Deadlock\\game\\citadel", "common\\Deadlock\\game\\citadel", "Deadlock\\game\\citadel" };

	private static readonly string[] Usual = new string[9] { "SteamLibrary", "Steam", "Program Files (x86)\\Steam", "Program Files\\Steam", "Games\\Steam", "Games\\SteamLibrary", "Steam Library", "SteamGames", "Games" };

	private static bool told;

	private static bool IsCitadel(string d)
	{
		try
		{
			if (!File.Exists(Path.Combine(d, "gameinfo.gi")))
			{
				return false;
			}
			return string.Equals(Path.GetFileName(d.TrimEnd('\\', '/')), "citadel", StringComparison.OrdinalIgnoreCase) || Directory.Exists(Path.Combine(d, "addons")) || File.Exists(Path.Combine(d, "pak01_dir.vpk"));
		}
		catch
		{
			return false;
		}
	}

	public static string CitadelOf(string dir, bool near = false)
	{
		if (string.IsNullOrEmpty(dir))
		{
			return null;
		}
		try
		{
			string text = Path.GetFullPath(dir.Trim().Trim('"'));
			int num = 0;
			while (text != null && num < ((!near) ? 1 : 6))
			{
				string[] array = ((num == 0 && near) ? Below : Inside);
				foreach (string text2 in array)
				{
					string text3 = ((text2 == "") ? text : Path.Combine(text, text2));
					if (IsCitadel(text3))
					{
						return Path.GetFullPath(text3);
					}
				}
				text = Path.GetDirectoryName(text);
				num++;
			}
			if (near)
			{
				string[] usual = Usual;
				foreach (string path in usual)
				{
					string text4 = InLibrary(Path.Combine(Path.GetFullPath(dir.Trim().Trim('"')), path));
					if (text4 != null)
					{
						return text4;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static string Why(string dir)
	{
		try
		{
			string fullPath = Path.GetFullPath(dir);
			if (!Directory.Exists(fullPath))
			{
				return "this app can't open " + fullPath;
			}
			string text = Path.Combine(fullPath, "game\\citadel\\gameinfo.gi");
			try
			{
				File.GetAttributes(text);
			}
			catch (UnauthorizedAccessException)
			{
				return "Windows won't let this app read " + text;
			}
			catch
			{
			}
			return "there is no game\\citadel\\gameinfo.gi in " + fullPath;
		}
		catch (Exception ex2)
		{
			return ex2.Message;
		}
	}

	public static List<string> Roots()
	{
		List<string> list = new List<string>();
		string environmentVariable = Environment.GetEnvironmentVariable("COMPLOCK_STEAM");
		if (!string.IsNullOrEmpty(environmentVariable))
		{
			list.Add(environmentVariable);
			return list;
		}
		string[][] array = new string[3][]
		{
			new string[2] { "HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath" },
			new string[2] { "HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\Valve\\Steam", "InstallPath" },
			new string[2] { "HKEY_LOCAL_MACHINE\\SOFTWARE\\Valve\\Steam", "InstallPath" }
		};
		foreach (string[] array2 in array)
		{
			try
			{
				string text = Registry.GetValue(array2[0], array2[1], null) as string;
				if (!string.IsNullOrEmpty(text) && !list.Contains(text.Replace('/', '\\')))
				{
					list.Add(text.Replace('/', '\\'));
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private static void AddLib(List<string> libs, string p)
	{
		if (string.IsNullOrEmpty(p))
		{
			return;
		}
		p = p.Replace('/', '\\');
		foreach (string lib in libs)
		{
			if (string.Equals(lib.TrimEnd('\\'), p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
		}
		libs.Add(p);
	}

	public static List<string> Libraries()
	{
		List<string> list = new List<string>();
		foreach (string item in Roots())
		{
			string[] array = new string[2] { "config\\libraryfolders.vdf", "steamapps\\libraryfolders.vdf" };
			foreach (string path in array)
			{
				try
				{
					string input = File.ReadAllText(Path.Combine(item, path));
					foreach (Match item2 in Regex.Matches(input, "^[ \\t]*\"(?:path|\\d+)\"[ \\t]+\"([^\"\\r\\n]+)\"", RegexOptions.Multiline))
					{
						string text = item2.Groups[1].Value.Replace("\\\\", "\\");
						if (text.IndexOf(":\\") == 1 || text.StartsWith("\\\\"))
						{
							AddLib(list, text);
						}
					}
				}
				catch
				{
				}
			}
			AddLib(list, item);
		}
		return list;
	}

	private static string InLibrary(string lib)
	{
		try
		{
			List<string> list = new List<string>();
			string path = Path.Combine(lib, "steamapps\\appmanifest_1422450.acf");
			try
			{
				if (File.Exists(path))
				{
					Match match = Regex.Match(File.ReadAllText(path), "\"installdir\"\\s+\"([^\"]+)\"");
					if (match.Success)
					{
						list.Add(match.Groups[1].Value);
					}
				}
			}
			catch
			{
			}
			if (!list.Contains("Deadlock"))
			{
				list.Add("Deadlock");
			}
			foreach (string item in list)
			{
				string text = CitadelOf(Path.Combine(lib, "steamapps\\common\\" + item));
				if (text != null)
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string FromRunning()
	{
		string[] array = new string[3] { "deadlock", "project8", "citadel" };
		foreach (string processName in array)
		{
			Process[] processesByName;
			try
			{
				processesByName = Process.GetProcessesByName(processName);
			}
			catch
			{
				continue;
			}
			string text = null;
			Process[] array2 = processesByName;
			foreach (Process process in array2)
			{
				try
				{
					if (text == null)
					{
						text = CitadelOf(Path.GetDirectoryName(process.MainModule.FileName), near: true);
					}
				}
				catch
				{
				}
				process.Dispose();
			}
			if (text != null)
			{
				return text;
			}
		}
		return null;
	}

	public static string FindGame()
	{
		List<string> list = Libraries();
		foreach (string item in list)
		{
			string text = InLibrary(item);
			if (text != null)
			{
				return text;
			}
		}
		if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COMPLOCK_STEAM")))
		{
			string[] array = new string[3] { "HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Steam App 1422450", "HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Steam App 1422450", "HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Steam App 1422450" };
			foreach (string keyName in array)
			{
				try
				{
					string text2 = CitadelOf(Registry.GetValue(keyName, "InstallLocation", null) as string);
					if (text2 != null)
					{
						return text2;
					}
				}
				catch
				{
				}
			}
			string text3 = FromRunning();
			if (text3 != null)
			{
				return text3;
			}
			try
			{
				DriveInfo[] drives = DriveInfo.GetDrives();
				foreach (DriveInfo driveInfo in drives)
				{
					try
					{
						if (driveInfo.DriveType != DriveType.Fixed || !driveInfo.IsReady)
						{
							continue;
						}
						string[] usual = Usual;
						foreach (string path in usual)
						{
							string text4 = InLibrary(Path.Combine(driveInfo.Name, path));
							if (text4 != null)
							{
								return text4;
							}
						}
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}
		if (!told)
		{
			Log.Write("game folder not found; Steam libraries looked in: " + ((list.Count > 0) ? string.Join("; ", list.ToArray()) : "none (Steam isn't in the registry)"));
		}
		told = true;
		return null;
	}

	public static bool Running(string citadel)
	{
		string value = Path.GetFullPath(Path.Combine(citadel, "..\\..")).TrimEnd('\\') + "\\";
		string[] array = new string[3] { "deadlock", "project8", "citadel" };
		foreach (string processName in array)
		{
			Process[] processesByName;
			try
			{
				processesByName = Process.GetProcessesByName(processName);
			}
			catch
			{
				continue;
			}
			bool flag = false;
			Process[] array2 = processesByName;
			foreach (Process process in array2)
			{
				try
				{
					if (Path.GetFullPath(process.MainModule.FileName).StartsWith(value, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
					}
				}
				catch
				{
					flag = true;
				}
				process.Dispose();
			}
			if (flag)
			{
				return true;
			}
		}
		return false;
	}
}
