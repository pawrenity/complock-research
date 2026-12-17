using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace CompLock;

internal static class Video
{
	public const string Title = "Recommended Video Settings";

	public const string Text = "Sets the quality options in your video.txt to the game's lowest: no ambient occlusion, bloom, anti-aliasing, upscaler, depth of field or motion blur, low shadows, fog, textures and shaders, and the render scale to 100%. Resolution and window mode stay as they are.";

	public const int DefaultScale = 100;

	private const string ScaleKey = "setting.mat_viewportscale";

	private static readonly string[][] Min = new string[14][]
	{
		new string[2] { "setting.r_citadel_ssao_quality", "0" },
		new string[2] { "setting.r_effects_bloom", "false" },
		new string[2] { "setting.r_post_bloom", "false" },
		new string[2] { "setting.r_citadel_antialiasing", "0" },
		new string[2] { "setting.r_citadel_upscaling", "0" },
		new string[2] { "setting.r_depth_of_field", "false" },
		new string[2] { "setting.r_arealights", "false" },
		new string[2] { "setting.r_texture_stream_mip_bias", "2" },
		new string[2] { "setting.r_dashboard_render_quality", "0" },
		new string[2] { "setting.shaderquality", "0" },
		new string[2] { "setting.r_citadel_fog_quality", "0" },
		new string[2] { "setting.r_citadel_motion_blur", "0" },
		new string[2] { "setting.r_citadel_shadow_quality", "0" },
		new string[2] { "setting.useadvanced", "1" }
	};

	private static string ScaleText(int percent)
	{
		return ((double)percent / 100.0).ToString("0.##", CultureInfo.InvariantCulture);
	}

	private static bool ScaleIs(string value, int percent)
	{
		if (double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return Math.Abs(result - (double)percent / 100.0) < 0.005;
		}
		return false;
	}

	private static string Norm(string v)
	{
		v = v.Trim().ToLowerInvariant();
		if (!(v == "false"))
		{
			if (!(v == "true"))
			{
				return v;
			}
			return "1";
		}
		return "0";
	}

	private static Regex Line(string key)
	{
		return new Regex("^([ \\t]*\"" + Regex.Escape(key) + "\"[ \\t]+)\"([^\"\\r\\n]*)\"", RegexOptions.IgnoreCase | RegexOptions.Multiline);
	}

	public static bool IsMin(string text, int scale)
	{
		Match match = Line("setting.mat_viewportscale").Match(text);
		if (!match.Success || !ScaleIs(match.Groups[2].Value, scale))
		{
			return false;
		}
		string[][] min = Min;
		foreach (string[] array in min)
		{
			Match match2 = Line(array[0]).Match(text);
			if (!match2.Success || Norm(match2.Groups[2].Value) != Norm(array[1]))
			{
				return false;
			}
		}
		return true;
	}

	public static string ToMin(string text, int scale)
	{
		string text2 = (text.Contains("\r\n") ? "\r\n" : "\n");
		StringBuilder stringBuilder = new StringBuilder();
		Match match = Line("setting.mat_viewportscale").Match(text);
		if (!match.Success)
		{
			stringBuilder.Append("\t\"setting.mat_viewportscale\"\t\t\"" + ScaleText(scale) + "\"" + text2);
		}
		else if (!ScaleIs(match.Groups[2].Value, scale))
		{
			text = Line("setting.mat_viewportscale").Replace(text, (Match x) => x.Groups[1].Value + "\"" + ScaleText(scale) + "\"", 1);
		}
		string[][] min = Min;
		foreach (string[] array in min)
		{
			Regex regex = Line(array[0]);
			string to = array[1];
			Match match2 = regex.Match(text);
			if (!match2.Success)
			{
				stringBuilder.Append("\t\"" + array[0] + "\"\t\t\"" + to + "\"" + text2);
			}
			else if (Norm(match2.Groups[2].Value) != Norm(to))
			{
				text = regex.Replace(text, (Match x) => x.Groups[1].Value + "\"" + to + "\"", 1);
			}
		}
		if (stringBuilder.Length > 0)
		{
			int num2 = text.LastIndexOf('}');
			if (num2 < 0)
			{
				throw new Exception("video.txt isn't in the form the game writes");
			}
			text = text.Insert(text.LastIndexOf('\n', num2) + 1, stringBuilder.ToString());
		}
		return text;
	}

	private static List<string> UserFiles()
	{
		List<string> list = new List<string>();
		foreach (string item in Steam.Roots())
		{
			try
			{
				string path = Path.Combine(item, "userdata");
				if (!Directory.Exists(path))
				{
					continue;
				}
				string[] directories = Directory.GetDirectories(path);
				foreach (string path2 in directories)
				{
					string text = Path.Combine(path2, "1422450\\local\\cfg\\video.txt");
					if (File.Exists(text) && !list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
			catch
			{
			}
		}
		list.Sort((string a, string b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
		return list;
	}

	public static List<string> Targets(string citadel, string gameinfo, out string seed)
	{
		seed = null;
		List<string> list = UserFiles();
		if (gameinfo != null && Regex.IsMatch(gameinfo, "^[ \\t]*\"UserSettingsPathID\"[ \\t]+\"USRLOCAL\"", RegexOptions.IgnoreCase | RegexOptions.Multiline))
		{
			return list;
		}
		string text = Path.Combine(citadel, "cfg\\video.txt");
		if (!File.Exists(text) && list.Count > 0)
		{
			seed = list[0];
		}
		List<string> list2 = new List<string>();
		list2.Add(text);
		return list2;
	}

	private static void WriteKeepingReadOnly(string file, string text)
	{
		FileAttributes fileAttributes = (File.Exists(file) ? File.GetAttributes(file) : FileAttributes.Normal);
		if ((fileAttributes & FileAttributes.ReadOnly) != 0)
		{
			File.SetAttributes(file, fileAttributes & ~FileAttributes.ReadOnly);
		}
		File.WriteAllText(file, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if ((fileAttributes & FileAttributes.ReadOnly) != 0)
		{
			File.SetAttributes(file, fileAttributes);
		}
	}

	public static bool Apply(string file, string seed, int scale)
	{
		string text = (File.Exists(file) ? file : seed);
		if (text == null || !File.Exists(text))
		{
			return false;
		}
		string text2 = File.ReadAllText(text, Encoding.UTF8);
		string text3 = ToMin(text2, scale);
		if (File.Exists(file) && text3 == text2)
		{
			return false;
		}
		if (File.Exists(file) && !File.Exists(file + ".complock-bak"))
		{
			File.Copy(file, file + ".complock-bak");
		}
		Directory.CreateDirectory(Path.GetDirectoryName(file));
		WriteKeepingReadOnly(file, text3);
		return true;
	}

	public static bool Restore(string citadel)
	{
		bool result = false;
		List<string> list = UserFiles();
		list.Add(Path.Combine(citadel, "cfg\\video.txt"));
		foreach (string item in list)
		{
			string path = item + ".complock-bak";
			if (File.Exists(path))
			{
				WriteKeepingReadOnly(item, File.ReadAllText(path, Encoding.UTF8));
				File.Delete(path);
				result = true;
			}
		}
		return result;
	}
}
