using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CompLock;

internal static class Installer
{
	public sealed class Result
	{
		public List<string> Updated = new List<string>();

		public List<string> Removed = new List<string>();

		public List<string> Moved = new List<string>();

		public List<string> Left = new List<string>();

		public bool Gameinfo;

		public bool BackedUp;

		public bool Video;

		public int Named;
	}

	private static readonly Regex PakName = new Regex("^pak(\\d\\d)_(dir|\\d{3})\\.vpk$", RegexOptions.IgnoreCase);

	private static readonly Dictionary<string, uint> crcCache = new Dictionary<string, uint>();

	private static uint CrcOf(string path, State st)
	{
		FileInfo fileInfo = new FileInfo(path);
		string key = path.ToLowerInvariant() + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks;
		uint value;
		lock (crcCache)
		{
			if (crcCache.TryGetValue(key, out value))
			{
				return value;
			}
		}
		JObj jObj = st?.Files.Obj(fileInfo.Name);
		value = (uint)((jObj == null || jObj.Long("size") != fileInfo.Length || jObj.Long("mtime") != (long)(double)fileInfo.LastWriteTimeUtc.Ticks) ? Crc32.OfFile(path) : jObj.Long("crc"));
		lock (crcCache)
		{
			crcCache[key] = value;
			return value;
		}
	}

	private static string ReadText(string path)
	{
		try
		{
			return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
		}
		catch
		{
			return null;
		}
	}

	private static bool HasAddonsPath(string gameinfo)
	{
		if (gameinfo != null)
		{
			return Regex.IsMatch(gameinfo, "^\\s*Game\\s+\"?citadel/addons", RegexOptions.Multiline);
		}
		return false;
	}

	public static Dictionary<string, string> Recognize(Pack pack, string addons, State st)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (!Directory.Exists(addons))
		{
			return dictionary;
		}
		Dictionary<long, List<KeyValuePair<string, PakPart>>> dictionary2 = new Dictionary<long, List<KeyValuePair<string, PakPart>>>();
		foreach (string key in pack.Files.Keys)
		{
			foreach (PakPart part in pack.FileOf(key).Parts)
			{
				if (!dictionary2.ContainsKey(part.Size))
				{
					dictionary2[part.Size] = new List<KeyValuePair<string, PakPart>>();
				}
				dictionary2[part.Size].Add(new KeyValuePair<string, PakPart>(key, part));
			}
		}
		string[] files = Directory.GetFiles(addons, "pak*.vpk");
		foreach (string text in files)
		{
			if (!PakName.IsMatch(Path.GetFileName(text)) || !dictionary2.TryGetValue(new FileInfo(text).Length, out var value))
			{
				continue;
			}
			uint num;
			try
			{
				num = CrcOf(text, st);
			}
			catch
			{
				continue;
			}
			foreach (KeyValuePair<string, PakPart> item in value)
			{
				if (item.Value.Crc == num)
				{
					dictionary[text] = item.Key;
					break;
				}
			}
		}
		return dictionary;
	}

	public static string InstalledCode(string citadel)
	{
		string text = Path.Combine(citadel, "addons");
		State state = State.Load(text);
		if (!state.Exists)
		{
			return Pack.LinkOf(ReadText(Path.Combine(text, "mods.txt")));
		}
		return state.Pack;
	}

	public static Dictionary<string, object> Installed(Pack pack, string citadel)
	{
		string addons = Path.Combine(citadel, "addons");
		string text = InstalledCode(citadel);
		if (text != null)
		{
			return pack.Decode(text);
		}
		Dictionary<string, string> dictionary = Recognize(pack, addons, null);
		HashSet<string> hashSet = new HashSet<string>(dictionary.Values);
		HashSet<string> hashSet2 = Twins(pack, addons, dictionary);
		if (hashSet.Count == 0 && hashSet2.Count == 0)
		{
			return null;
		}
		string input = ReadText(Path.Combine(citadel, "gameinfo.gi")) ?? "";
		List<string> list = new List<string>();
		foreach (JObj item in pack.BaseChoice)
		{
			JObj jObj = item.Obj("variants");
			foreach (JObj item2 in Pack.Choices(item))
			{
				string text2 = ((item2.Str("flag") != null && jObj != null) ? jObj.Str(item2.Str("flag")) : item.Str("pak"));
				if (text2 != null && hashSet.Contains(text2))
				{
					list.Add(item.Str("id") + ":" + item2.Str("id"));
				}
			}
		}
		foreach (JObj option in pack.Options)
		{
			string text3 = option.Str("id");
			List<JObj> list2 = Pack.Choices(option);
			bool flag = false;
			if (list2.Count > 0)
			{
				foreach (JObj item3 in list2)
				{
					if (item3.Str("pak") != null && hashSet.Contains(item3.Str("pak")))
					{
						list.Add(text3 + ":" + item3.Str("id"));
						flag = true;
					}
				}
				if (!flag)
				{
					foreach (JObj item4 in list2)
					{
						if (item4.Str("pak") != null && hashSet2.Contains(item4.Str("pak")))
						{
							list.Add(text3 + ":" + Pack.DefaultChoice(option).Str("id"));
							flag = true;
							break;
						}
					}
				}
			}
			else if (option.Str("pak") != null)
			{
				flag = hashSet.Contains(option.Str("pak")) || hashSet2.Contains(option.Str("pak"));
				if (flag)
				{
					list.Add(text3);
				}
			}
			else if (option.Obj("gameinfo") != null)
			{
				flag = true;
				foreach (string key in option.Obj("gameinfo").Keys)
				{
					if (!Regex.IsMatch(input, "^\\s*\"" + Regex.Escape(key) + "\"\\s+\"" + Regex.Escape((string)option.Obj("gameinfo")[key]) + "\"", RegexOptions.Multiline))
					{
						flag = false;
					}
				}
				if (flag)
				{
					list.Add(text3);
				}
			}
			if (!flag && option.Has("gameinfo_else"))
			{
				list.Add(text3 + ":off");
			}
		}
		if (pack.Fov != null)
		{
			Match match = Regex.Match(input, "^\\s*\"" + Regex.Escape(pack.FovCvar) + "\"\\s+\"([^\"\\r\\n]*)\"", RegexOptions.Multiline);
			if (match.Success)
			{
				list.Add("fov:" + match.Groups[1].Value);
			}
		}
		return pack.Decode(string.Join(",", list.ToArray()));
	}

	private static HashSet<string> Twins(Pack pack, string addons, Dictionary<string, string> exact)
	{
		HashSet<string> hashSet = new HashSet<string>();
		if (!Directory.Exists(addons))
		{
			return hashSet;
		}
		string[] files = Directory.GetFiles(addons, "pak*.vpk");
		foreach (string text in files)
		{
			string fileName = Path.GetFileName(text);
			if (!PakName.IsMatch(fileName) || !fileName.EndsWith("_dir.vpk", StringComparison.OrdinalIgnoreCase) || exact.ContainsKey(text))
			{
				continue;
			}
			foreach (string key in pack.Files.Keys)
			{
				foreach (PakPart part in pack.FileOf(key).Parts)
				{
					if (Vpk.Twin(text, part))
					{
						hashSet.Add(key);
					}
				}
			}
		}
		return hashSet;
	}

	public static Check Look(Pack pack, string citadel)
	{
		Check check = new Check();
		check.Citadel = citadel;
		check.Addons = Path.Combine(citadel, "addons");
		check.R = pack.Resolve();
		check.St = State.Load(check.Addons);
		string text = ReadText(Path.Combine(citadel, "gameinfo.gi"));
		check.ExpectedGameinfo = Pack.Gameinfo(pack.GameinfoText, check.R.Lines, check.R.Off);
		check.PerfPreset = GameinfoPaths.PerfPreset(text);
		check.ExpectedMods = pack.ModsTxt(check.R);
		Managers managers = new Managers(citadel);
		check.InstalledCode = InstalledCode(citadel);
		string text2 = ReadText(Path.Combine(check.Addons, "mods.txt"));
		Dictionary<string, string> dictionary = Recognize(pack, check.Addons, check.St);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string key in check.St.Files.Keys)
		{
			hashSet.Add(key);
		}
		foreach (string item in Pack.Listed(text2))
		{
			hashSet.Add(item);
		}
		foreach (string item2 in new List<string>(dictionary.Keys))
		{
			if (!hashSet.Contains(Path.GetFileName(item2)) && managers.DmmHas(Path.GetFileName(item2)))
			{
				dictionary.Remove(item2);
			}
		}
		foreach (string key2 in dictionary.Keys)
		{
			hashSet.Add(Path.GetFileName(key2));
		}
		check.Installed = check.St.Exists || hashSet.Count > 0;
		HashSet<string> hashSet2 = new HashSet<string>();
		if (check.InstalledCode != null)
		{
			Pack pack2 = new Pack(pack.D);
			pack2.Sel = pack2.Decode(check.InstalledCode);
			Resolved resolved = pack2.Resolve();
			foreach (PakFile pak in resolved.Paks)
			{
				hashSet2.Add(pak.File);
			}
			check.WasGameinfo = Pack.Gameinfo(pack.GameinfoText, resolved.Lines, resolved.Off);
		}
		HashSet<string> hashSet3 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (PakFile pak2 in check.R.Paks)
		{
			bool flag = true;
			foreach (PakPart part in pak2.Parts)
			{
				check.Owner[part] = pak2;
				hashSet3.Add(part.Name);
				string text3 = Path.Combine(check.Addons, part.Name);
				bool flag2 = false;
				if (File.Exists(text3))
				{
					FileInfo fileInfo = new FileInfo(text3);
					uint num = CrcOf(text3, check.St);
					if (fileInfo.Length == part.Size && num == part.Crc)
					{
						continue;
					}
					JObj jObj = check.St.Files.Obj(part.Name);
					bool flag3 = jObj != null && jObj.Long("size") == fileInfo.Length && (uint)jObj.Long("crc") == num;
					if (jObj != null && jObj.Bool("keep") && flag3)
					{
						check.Kept.Add(part.Name);
						flag = false;
						continue;
					}
					if (!flag3 && !dictionary.ContainsKey(text3))
					{
						bool flag4 = Vpk.Alike(text3, part);
						if (hashSet.Contains(part.Name) && flag4)
						{
							if (jObj != null)
							{
								check.Changed.Add(part.Name);
							}
						}
						else
						{
							check.Foreign.Add(part.Name);
							flag2 = true;
							if (flag4)
							{
								check.LookAlike.Add(part.Name);
							}
							string text4 = managers.Who(part.Name);
							if (text4 != null)
							{
								check.Who[part.Name] = text4;
							}
						}
					}
				}
				flag = false;
				check.Need.Add(part);
				if (hashSet2.Contains(pak2.File) && !flag2)
				{
					check.Updates.Add(part);
				}
				foreach (KeyValuePair<string, string> item3 in dictionary)
				{
					if (!string.Equals(Path.GetFileName(item3.Key), part.Name, StringComparison.OrdinalIgnoreCase) && new FileInfo(item3.Key).Length == part.Size && CrcOf(item3.Key, check.St) == part.Crc)
					{
						check.Reuse[part] = item3.Key;
						break;
					}
				}
			}
			if (flag)
			{
				check.Current.Add(pak2.File);
			}
		}
		foreach (string item4 in hashSet)
		{
			if (hashSet3.Contains(item4))
			{
				continue;
			}
			string text5 = Path.Combine(check.Addons, item4);
			if (File.Exists(text5))
			{
				JObj jObj2 = check.St.Files.Obj(item4);
				bool flag5 = dictionary.ContainsKey(text5) || jObj2 == null;
				if (!flag5)
				{
					FileInfo fileInfo2 = new FileInfo(text5);
					flag5 = !jObj2.Bool("keep") && jObj2.Long("size") == fileInfo2.Length && (uint)jObj2.Long("crc") == CrcOf(text5, check.St);
				}
				if (flag5)
				{
					check.Stale.Add(item4);
				}
			}
		}
		string[] array = (Directory.Exists(check.Addons) ? Directory.GetFiles(check.Addons, "pak*.vpk") : new string[0]);
		foreach (string path in array)
		{
			string fileName = Path.GetFileName(path);
			if (!PakName.IsMatch(fileName) || !fileName.EndsWith("_dir.vpk", StringComparison.OrdinalIgnoreCase) || hashSet.Contains(fileName) || hashSet3.Contains(fileName) || managers.DmmHas(fileName))
			{
				continue;
			}
			foreach (PakFile pak3 in check.R.Paks)
			{
				bool flag6 = false;
				foreach (PakPart part2 in pak3.Parts)
				{
					if (Vpk.Twin(path, part2))
					{
						flag6 = true;
					}
				}
				if (flag6)
				{
					check.OldCopies.Add(fileName);
					check.OldOf[fileName] = pak3.Title;
					string text6 = managers.Who(fileName);
					if (text6 != null)
					{
						check.Who[fileName] = text6;
					}
					break;
				}
			}
		}
		if (GameinfoPaths.Same(text, check.ExpectedGameinfo))
		{
			check.Gameinfo = Gi.Ok;
		}
		else
		{
			byte[] bytes = Encoding.UTF8.GetBytes(text ?? "");
			if (check.St.Exists && check.St.GiSize == bytes.Length && check.St.GiCrc == Crc32.Of(bytes))
			{
				check.Gameinfo = Gi.Outdated;
			}
			else
			{
				check.Gameinfo = (HasAddonsPath(text) ? Gi.Edited : Gi.Reset);
			}
		}
		check.GameinfoPending = check.WasGameinfo == null || check.WasGameinfo != check.ExpectedGameinfo;
		check.GameinfoUpdate = check.WasGameinfo != null && check.Gameinfo != Gi.Ok && !GameinfoPaths.Same(text, check.WasGameinfo);
		check.Saved = check.St.Exists && check.St.Pack == pack.Encode() && text2 == check.ExpectedMods;
		check.VideoOn = pack.LowVideo;
		check.VideoFiles = Video.Targets(citadel, check.ExpectedGameinfo, out var seed);
		check.VideoSeed = seed;
		bool flag7 = false;
		foreach (string videoFile in check.VideoFiles)
		{
			string text7 = ReadText(videoFile);
			if (text7 != null)
			{
				flag7 = true;
				if (!Video.IsMin(text7, pack.RenderScale))
				{
					check.VideoDiffers = true;
				}
			}
			else if (seed != null)
			{
				flag7 = true;
				check.VideoDiffers = true;
			}
		}
		bool flag8 = check.St.Video == true;
		bool flag9 = check.St.Scale == pack.RenderScale;
		check.VideoOk = check.VideoOn && flag7 && !check.VideoDiffers;
		check.VideoPending = ((!check.VideoOn) ? flag8 : (check.VideoDiffers && (!flag8 || !flag9)));
		check.VideoUpdate = check.VideoOn && flag8 && flag9 && check.VideoDiffers;
		return check;
	}

	private static void Fetch(PakPart p, string dest, Action<int> tick)
	{
		using PartStream partStream = new PartStream(p.Urls, tick);
		using DeflateStream deflateStream = new DeflateStream(partStream, CompressionMode.Decompress);
		using FileStream fileStream = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
		using SHA256 sHA = SHA256.Create();
		byte[] array = new byte[65536];
		uint num = uint.MaxValue;
		long num2 = 0L;
		int num3;
		while ((num3 = deflateStream.Read(array, 0, array.Length)) > 0)
		{
			num2 += num3;
			if (num2 > p.Size)
			{
				throw new Exception(p.Name + " is larger than the site says; nothing replaced");
			}
			fileStream.Write(array, 0, num3);
			num = Crc32.Update(num, array, num3);
			sHA.TransformBlock(array, 0, num3, null, 0);
		}
		while (partStream.Read(array, 0, array.Length) > 0)
		{
		}
		sHA.TransformFinalBlock(array, 0, 0);
		string text = BitConverter.ToString(sHA.Hash).Replace("-", "").ToLowerInvariant();
		Match match = Regex.Match(p.Urls[0], "\\.([0-9a-f]{10})(\\.\\d+)?\\.z$");
		if (num2 != p.Size || (num ^ 0xFFFFFFFFu) != p.Crc || partStream.Total != p.CSize || (match.Success && !text.StartsWith(match.Groups[1].Value)))
		{
			throw new Exception(p.Name + " didn't check out; nothing replaced");
		}
	}

	private static int FreeNumber(Pack pack, string addons, HashSet<int> taken)
	{
		int num = 0;
		foreach (string key in pack.Files.Keys)
		{
			num = Math.Max(num, pack.FileOf(key).Num);
		}
		HashSet<int> hashSet = new HashSet<int>(taken);
		string[] files = Directory.GetFiles(addons, "pak*.vpk");
		foreach (string path in files)
		{
			Match match = PakName.Match(Path.GetFileName(path));
			if (match.Success)
			{
				hashSet.Add(int.Parse(match.Groups[1].Value));
			}
		}
		string path2 = Path.Combine(addons, ".disabled");
		if (Directory.Exists(path2))
		{
			string[] files2 = Directory.GetFiles(path2, "pak*.vpk");
			foreach (string path3 in files2)
			{
				Match match2 = PakName.Match(Path.GetFileName(path3));
				if (match2.Success)
				{
					hashSet.Add(int.Parse(match2.Groups[1].Value));
				}
			}
		}
		for (int k = num + 1; k < 100; k++)
		{
			if (!hashSet.Contains(k))
			{
				return k;
			}
		}
		throw new Exception("no free pak number left in addons");
	}

	public static Result Install(Pack pack, Check c, Plan plan, Action<long, long> progress)
	{
		bool createdNew;
		using Mutex mutex = new Mutex(initiallyOwned: true, "Local\\CompLockInstall", out createdNew);
		if (!createdNew)
		{
			throw new Exception("CompLock is already installing in another window");
		}
		try
		{
			return Run(pack, c, plan, progress ?? ((Action<long, long>)((long param0, long param1) =>
			{
			})));
		}
		finally
		{
			mutex.ReleaseMutex();
		}
	}

	private static Result Run(Pack pack, Check c, Plan plan, Action<long, long> progress)
	{
		if (Steam.Running(c.Citadel))
		{
			throw new Exception("Deadlock is running. Close it first");
		}
		Result result = new Result();
		Directory.CreateDirectory(c.Addons);
		string text = Path.Combine(c.Addons, ".complock-tmp");
		if (Directory.Exists(text))
		{
			Directory.Delete(text, recursive: true);
		}
		Directory.CreateDirectory(text);
		try
		{
			List<PakPart> list = new List<PakPart>();
			foreach (PakPart item2 in c.Need)
			{
				if (plan.Only == null || plan.Only.Contains(item2.Name))
				{
					if (plan.Keep.Contains(item2.Name) || (plan.Offline && !c.Reuse.ContainsKey(item2)))
					{
						result.Left.Add(item2.Name);
					}
					else
					{
						list.Add(item2);
					}
				}
			}
			long total = 0L;
			long got = 0L;
			foreach (PakPart item3 in list)
			{
				if (!c.Reuse.ContainsKey(item3))
				{
					total += item3.CSize;
				}
			}
			progress(0L, total);
			foreach (PakPart item4 in list)
			{
				if (!c.Reuse.ContainsKey(item4))
				{
					Fetch(item4, Path.Combine(text, item4.Name), (int n) =>
					{
						got += n;
						progress(got, total);
					});
				}
			}
			HashSet<int> hashSet = new HashSet<int>();
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (PakPart item5 in list)
			{
				if (!c.Foreign.Contains(item5.Name))
				{
					continue;
				}
				string value = PakName.Match(item5.Name).Groups[1].Value;
				if (plan.Replace.Contains(item5.Name))
				{
					string[] files = Directory.GetFiles(c.Addons, "pak" + value + "_*.vpk");
					foreach (string path in files)
					{
						if (Regex.IsMatch(Path.GetFileName(path), "^pak\\d\\d_\\d{3}\\.vpk$", RegexOptions.IgnoreCase))
						{
							File.Delete(path);
						}
					}
					continue;
				}
				int item = FreeNumber(pack, c.Addons, hashSet);
				hashSet.Add(item);
				string[] files2 = Directory.GetFiles(c.Addons, "pak" + value + "_*.vpk");
				foreach (string text2 in files2)
				{
					Match match = PakName.Match(Path.GetFileName(text2));
					if (match.Success)
					{
						string text3 = "pak" + item.ToString("00") + "_" + match.Groups[2].Value + ".vpk";
						File.Move(text2, Path.Combine(c.Addons, text3));
						dictionary[Path.GetFileName(text2)] = text3;
						result.Moved.Add(Path.GetFileName(text2) + " to " + text3);
					}
				}
			}
			foreach (PakPart item6 in list)
			{
				if (c.Reuse.ContainsKey(item6) && File.Exists(c.Reuse[item6]))
				{
					File.Move(c.Reuse[item6], Path.Combine(text, item6.Name));
				}
				else if (c.Reuse.ContainsKey(item6))
				{
					Fetch(item6, Path.Combine(text, item6.Name), (int param0) =>
					{
					});
				}
			}
			foreach (PakPart item7 in list)
			{
				string text4 = Path.Combine(c.Addons, item7.Name);
				if (File.Exists(text4))
				{
					File.Delete(text4);
				}
				File.Move(Path.Combine(text, item7.Name), text4);
				c.St.Files[item7.Name] = State.Entry(c.Owner[item7].File, new FileInfo(text4), item7.Crc, keep: false);
				if (!result.Updated.Contains(c.Owner[item7].Title))
				{
					result.Updated.Add(c.Owner[item7].Title);
				}
			}
			foreach (string item8 in plan.Keep)
			{
				string text5 = Path.Combine(c.Addons, item8);
				if (File.Exists(text5))
				{
					c.St.Files[item8] = State.Entry("", new FileInfo(text5), Crc32.OfFile(text5), keep: true);
				}
			}
			if (plan.Stale)
			{
				foreach (string item9 in c.Stale)
				{
					string path2 = Path.Combine(c.Addons, item9);
					if (File.Exists(path2))
					{
						File.Delete(path2);
						result.Removed.Add(item9);
					}
					c.St.Files.Remove(item9);
				}
			}
			foreach (string item10 in plan.Drop)
			{
				Match match2 = PakName.Match(item10);
				if (!match2.Success)
				{
					continue;
				}
				string[] files3 = Directory.GetFiles(c.Addons, "pak" + match2.Groups[1].Value + "_*.vpk");
				foreach (string path3 in files3)
				{
					if (PakName.IsMatch(Path.GetFileName(path3)))
					{
						File.Delete(path3);
					}
				}
				result.Removed.Add(item10);
				c.St.Files.Remove(item10);
			}
			foreach (string item11 in new List<string>(c.St.Files.Keys))
			{
				if (!File.Exists(Path.Combine(c.Addons, item11)))
				{
					c.St.Files.Remove(item11);
				}
			}
			string text6 = Path.Combine(c.Citadel, "gameinfo.gi");
			if (plan.Gameinfo != null)
			{
				byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(GameinfoPaths.Keep(plan.Gameinfo, ReadText(text6)));
				if (File.Exists(text6) && (c.Gameinfo == Gi.Reset || (c.Gameinfo == Gi.Edited && !File.Exists(text6 + ".complock-bak"))))
				{
					File.Copy(text6, text6 + ".complock-bak", overwrite: true);
					result.BackedUp = true;
				}
				File.WriteAllBytes(text6, bytes);
				c.St.GiSize = bytes.Length;
				c.St.GiCrc = Crc32.Of(bytes);
				result.Gameinfo = true;
			}
			else if (c.Gameinfo == Gi.Ok)
			{
				byte[] bytes2 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(c.ExpectedGameinfo);
				c.St.GiSize = bytes2.Length;
				c.St.GiCrc = Crc32.Of(bytes2);
			}
			if (plan.Video)
			{
				foreach (string videoFile in c.VideoFiles)
				{
					if (Video.Apply(videoFile, c.VideoSeed, pack.RenderScale))
					{
						result.Video = true;
					}
				}
				c.St.Video = true;
				c.St.Scale = pack.RenderScale;
			}
			bool flag = true;
			foreach (string item12 in result.Left)
			{
				if (!plan.Keep.Contains(item12))
				{
					flag = false;
				}
			}
			if (plan.Save && flag)
			{
				File.WriteAllText(Path.Combine(c.Addons, "mods.txt"), c.ExpectedMods, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				c.St.Pack = pack.Encode();
				if (!c.VideoOn)
				{
					c.St.Video = false;
				}
				else if (c.VideoOk)
				{
					c.St.Video = true;
					c.St.Scale = pack.RenderScale;
				}
			}
			else if (!c.St.Exists)
			{
				c.St.Pack = c.InstalledCode ?? "";
			}
			c.St.Save(c.Addons);
			try
			{
				List<string> list2 = new List<string>();
				foreach (PakFile pak in c.R.Paks)
				{
					foreach (PakPart part in pak.Parts)
					{
						string text7 = Path.Combine(c.Addons, part.Name);
						if (!File.Exists(text7))
						{
							continue;
						}
						JObj jObj = c.St.Files.Obj(part.Name);
						bool num4;
						if (jObj == null)
						{
							if (new FileInfo(text7).Length != part.Size)
							{
								continue;
							}
							num4 = CrcOf(text7, c.St) == part.Crc;
						}
						else
						{
							num4 = !jObj.Bool("keep");
						}
						if (num4)
						{
							list2.Add(part.Name);
						}
					}
				}
				result.Named = Managers.NameInGrimoire(c.Citadel, dictionary, list2);
			}
			catch (Exception ex)
			{
				Log.Write("grimoire: " + ex.Message);
			}
		}
		finally
		{
			try
			{
				Directory.Delete(text, recursive: true);
			}
			catch
			{
			}
		}
		Log.Write("installed: " + ((result.Updated.Count > 0) ? string.Join(", ", result.Updated.ToArray()) : "no pak") + (result.Gameinfo ? ", gameinfo.gi" : "") + (result.Video ? ", video.txt at the lowest settings" : "") + ((result.Removed.Count > 0) ? ("; removed " + string.Join(", ", result.Removed.ToArray())) : "") + ((result.Moved.Count > 0) ? ("; moved " + string.Join(", ", result.Moved.ToArray())) : "") + ((result.Left.Count > 0) ? ("; left alone " + string.Join(", ", result.Left.ToArray())) : ""));
		return result;
	}

	public static bool Remove(Pack pack, string citadel, out bool gameinfoRestored)
	{
		if (Steam.Running(citadel))
		{
			throw new Exception("Deadlock is running. Close it first");
		}
		string text = Path.Combine(citadel, "addons");
		State state = State.Load(text);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string key in state.Files.Keys)
		{
			if (!state.Files.Obj(key).Bool("keep"))
			{
				hashSet.Add(key);
			}
		}
		foreach (string item in Pack.Listed(ReadText(Path.Combine(text, "mods.txt"))))
		{
			if (state.Files.Obj(item) == null || !state.Files.Obj(item).Bool("keep"))
			{
				hashSet.Add(item);
			}
		}
		foreach (string key2 in Recognize(pack, text, state).Keys)
		{
			hashSet.Add(Path.GetFileName(key2));
		}
		bool result = false;
		foreach (string item2 in hashSet)
		{
			string path = Path.Combine(text, item2);
			if (File.Exists(path))
			{
				File.Delete(path);
				result = true;
			}
		}
		string[] array = new string[2] { "mods.txt", "complock.json" };
		foreach (string text2 in array)
		{
			if (File.Exists(Path.Combine(text, text2)) && (text2 != "mods.txt" || (ReadText(Path.Combine(text, text2)) ?? "").StartsWith("CompLock")))
			{
				File.Delete(Path.Combine(text, text2));
			}
		}
		string text3 = Path.Combine(citadel, "gameinfo.gi");
		string text4 = text3 + ".complock-bak";
		gameinfoRestored = File.Exists(text4);
		if (gameinfoRestored)
		{
			File.Copy(text4, text3, overwrite: true);
			File.Delete(text4);
		}
		bool flag = false;
		try
		{
			flag = Video.Restore(citadel);
		}
		catch (Exception ex)
		{
			Log.Write("video: " + ex.Message);
		}
		Log.Write("removed" + (gameinfoRestored ? ", gameinfo.gi restored" : "") + (flag ? ", video.txt restored" : ""));
		return result;
	}
}
