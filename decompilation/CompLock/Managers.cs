using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CompLock;

internal sealed class Managers
{
	private readonly HashSet<string> dmm = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, JObj> grimoire = new Dictionary<string, JObj>(StringComparer.OrdinalIgnoreCase);

	private readonly string addons;

	public bool Dmm;

	public bool Grimoire;

	private static readonly Dictionary<string, string> shaCache = new Dictionary<string, string>();

	private static string GrimoireDir => Environment.GetEnvironmentVariable("COMPLOCK_GRIMOIRE") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "grimoire");

	public Managers(string citadel)
	{
		addons = Path.Combine(citadel, "addons");
		try
		{
			string path = Path.Combine(addons, ".dmm.json");
			if (File.Exists(path))
			{
				Dmm = true;
				JObj jObj = ((JObj)Json.Parse(File.ReadAllText(path, Encoding.UTF8))).Obj("mods");
				if (jObj != null)
				{
					foreach (string key in jObj.Keys)
					{
						List<object> list = ((jObj.Obj(key) != null) ? jObj.Obj(key).Arr("currentVpks") : null);
						if (list == null)
						{
							continue;
						}
						foreach (object item in list)
						{
							if (item is string)
							{
								dmm.Add((string)item);
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("dmm: " + ex.Message);
		}
		try
		{
			string grimoireDir = GrimoireDir;
			string path2 = Path.Combine(grimoireDir, "settings.json");
			string path3 = Path.Combine(grimoireDir, "mod-metadata.json");
			if (File.Exists(path2))
			{
				string dir = ((JObj)Json.Parse(File.ReadAllText(path2, Encoding.UTF8))).Str("deadlockPath");
				Grimoire = string.Equals(Steam.CitadelOf(dir), Path.GetFullPath(citadel), StringComparison.OrdinalIgnoreCase);
			}
			if (!Grimoire || !File.Exists(path3))
			{
				return;
			}
			JObj jObj2 = (JObj)Json.Parse(File.ReadAllText(path3, Encoding.UTF8));
			foreach (string key2 in jObj2.Keys)
			{
				if (jObj2.Obj(key2) != null && key2.IndexOf('/') < 0)
				{
					grimoire[key2] = jObj2.Obj(key2);
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("grimoire: " + ex2.Message);
		}
	}

	private static string Sha256(string path)
	{
		FileInfo fileInfo = new FileInfo(path);
		string key = path.ToLowerInvariant() + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks;
		string value;
		lock (shaCache)
		{
			if (shaCache.TryGetValue(key, out value))
			{
				return value;
			}
		}
		using (SHA256 sHA = SHA256.Create())
		{
			using FileStream inputStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 131072);
			value = BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "").ToLowerInvariant();
		}
		lock (shaCache)
		{
			shaCache[key] = value;
			return value;
		}
	}

	public bool DmmHas(string name)
	{
		return dmm.Contains(name);
	}

	private static JObj ModInfo(string path)
	{
		try
		{
			byte[] array = Vpk.ReadEntry(path, "modinfo.json");
			return (array != null) ? (Json.Parse(Encoding.UTF8.GetString(array)) as JObj) : null;
		}
		catch
		{
			return null;
		}
	}

	private static string Identity(string path, JObj info)
	{
		string text = ((info != null && info.Obj("identity") != null) ? info.Obj("identity").Str("sha256") : null);
		if (string.IsNullOrEmpty(text))
		{
			return Sha256(path);
		}
		return text;
	}

	public static int NameInGrimoire(string citadel, IDictionary<string, string> moved, IEnumerable<string> ours)
	{
		Managers managers = new Managers(citadel);
		if (!managers.Grimoire)
		{
			return 0;
		}
		string text = Path.Combine(GrimoireDir, "mod-metadata.json");
		JObj jObj = (File.Exists(text) ? (Json.Parse(File.ReadAllText(text, Encoding.UTF8)) as JObj) : new JObj());
		if (jObj == null)
		{
			return 0;
		}
		int num = 0;
		foreach (KeyValuePair<string, string> item in moved)
		{
			JObj jObj2 = jObj.Obj(item.Key);
			if (jObj2 != null)
			{
				jObj.Remove(item.Key);
				num++;
				string path = Path.Combine(managers.addons, item.Value);
				if (File.Exists(path) && string.Equals(jObj2.Str("sha256"), Identity(path, ModInfo(path)), StringComparison.OrdinalIgnoreCase))
				{
					jObj[item.Value] = jObj2;
				}
			}
		}
		foreach (string our in ours)
		{
			string path2 = Path.Combine(managers.addons, our);
			JObj jObj3 = (File.Exists(path2) ? ModInfo(path2) : null);
			string text2 = jObj3?.Str("title");
			if (string.IsNullOrEmpty(text2))
			{
				continue;
			}
			string text3 = Identity(path2, jObj3);
			JObj jObj4 = jObj.Obj(our);
			if (jObj4 == null || !(jObj4.Str("modName") == text2) || !string.Equals(jObj4.Str("sha256"), text3, StringComparison.OrdinalIgnoreCase))
			{
				JObj jObj5 = new JObj();
				jObj5["modName"] = text2;
				if (!string.IsNullOrEmpty(jObj3.Str("author")))
				{
					jObj5["author"] = jObj3.Str("author");
				}
				jObj5["sha256"] = text3;
				jObj5["nsfw"] = false;
				jObj5["imprinted"] = true;
				jObj[our] = jObj5;
				num++;
			}
		}
		if (num == 0)
		{
			return 0;
		}
		Directory.CreateDirectory(GrimoireDir);
		string text4 = text + ".complock-tmp";
		File.WriteAllText(text4, Json.Write(jObj), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(text))
		{
			File.Copy(text, text + ".complock-bak", overwrite: true);
			File.Delete(text);
		}
		File.Move(text4, text);
		Log.Write("grimoire: " + num + " record" + ((num == 1) ? "" : "s") + " brought in line with the paks");
		return num;
	}

	public string Who(string name)
	{
		if (dmm.Contains(name))
		{
			return "on record in Deadlock Mod Manager";
		}
		if (!Grimoire)
		{
			return null;
		}
		try
		{
			if (grimoire.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value.Str("modName")) && string.Equals(value.Str("sha256"), Sha256(Path.Combine(addons, name)), StringComparison.OrdinalIgnoreCase))
			{
				return "in Grimoire as " + value.Str("modName");
			}
		}
		catch
		{
		}
		return "in Grimoire's list";
	}
}
