using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace CompLock;

internal static class Vpk
{
	private static readonly Dictionary<string, HashSet<string>> cache = new Dictionary<string, HashSet<string>>();

	private static byte[] Read(Stream s, int n)
	{
		byte[] array = new byte[n];
		int num;
		for (int i = 0; i < n; i += num)
		{
			num = s.Read(array, i, n - i);
			if (num <= 0)
			{
				throw new EndOfStreamException();
			}
		}
		return array;
	}

	private static string Str(byte[] t, ref int i)
	{
		int j;
		for (j = i; t[j] != 0; j++)
		{
		}
		string result = Encoding.UTF8.GetString(t, i, j - i);
		i = j + 1;
		return result;
	}

	private static HashSet<string> Tree(Stream s)
	{
		byte[] value = Read(s, 12);
		uint num = BitConverter.ToUInt32(value, 4);
		uint num2 = BitConverter.ToUInt32(value, 8);
		if (BitConverter.ToUInt32(value, 0) != 1437209140 || (num != 1 && num != 2) || num2 > 67108864)
		{
			throw new InvalidDataException("not a pak");
		}
		if (num == 2)
		{
			Read(s, 16);
		}
		byte[] array = Read(s, (int)num2);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		int i = 0;
		while (true)
		{
			string text = Str(array, ref i);
			if (text == "")
			{
				break;
			}
			while (true)
			{
				string text2 = Str(array, ref i);
				if (text2 == "")
				{
					break;
				}
				while (true)
				{
					string text3 = Str(array, ref i);
					if (text3 == "")
					{
						break;
					}
					i += 18 + BitConverter.ToUInt16(array, i + 4);
					string text4 = ((text2 == " ") ? "" : (text2 + "/")) + text3 + ((text == " ") ? "" : ("." + text));
					if (text2 != " " || !Regex.IsMatch(text4, "^(addoninfo\\.txt|modinfo\\.json|readme(\\.txt|\\.md)?)$", RegexOptions.IgnoreCase))
					{
						hashSet.Add(text4);
					}
				}
			}
		}
		return hashSet;
	}

	private static HashSet<string> Local(string path)
	{
		FileInfo fileInfo = new FileInfo(path);
		string key = path.ToLowerInvariant() + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks;
		HashSet<string> value;
		lock (cache)
		{
			if (cache.TryGetValue(key, out value))
			{
				return value;
			}
		}
		using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
		{
			value = Tree(s);
		}
		lock (cache)
		{
			cache[key] = value;
			return value;
		}
	}

	private static HashSet<string> Remote(PakPart p)
	{
		HashSet<string> value;
		lock (cache)
		{
			if (cache.TryGetValue(p.Urls[0], out value))
			{
				return value;
			}
		}
		using (PartStream stream = new PartStream(p.Urls, (int param0) =>
		{
		}))
		{
			using DeflateStream s = new DeflateStream(stream, CompressionMode.Decompress);
			value = Tree(s);
		}
		lock (cache)
		{
			cache[p.Urls[0]] = value;
			return value;
		}
	}

	public static bool Alike(string path, PakPart p)
	{
		try
		{
			HashSet<string> hashSet = Local(path);
			HashSet<string> hashSet2 = Remote(p);
			int num = 0;
			foreach (string item in hashSet)
			{
				if (hashSet2.Contains(item))
				{
					num++;
				}
			}
			return num > 0 && num * 2 >= hashSet.Count;
		}
		catch
		{
			return false;
		}
	}

	public static bool Twin(string path, PakPart p)
	{
		try
		{
			HashSet<string> hashSet = Local(path);
			HashSet<string> hashSet2 = Remote(p);
			int num = 0;
			foreach (string item in hashSet)
			{
				if (hashSet2.Contains(item))
				{
					num++;
				}
			}
			return num > 0 && num * 5 >= hashSet.Count * 3 && num * 5 >= hashSet2.Count * 3;
		}
		catch
		{
			return false;
		}
	}

	public static byte[] ReadEntry(string path, string wanted)
	{
		try
		{
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			byte[] value = Read(fileStream, 12);
			uint num = BitConverter.ToUInt32(value, 4);
			uint num2 = BitConverter.ToUInt32(value, 8);
			if (BitConverter.ToUInt32(value, 0) != 1437209140 || (num != 1 && num != 2) || num2 > 67108864)
			{
				return null;
			}
			int num3 = ((num == 2) ? 28 : 12);
			if (num == 2)
			{
				Read(fileStream, 16);
			}
			byte[] array = Read(fileStream, (int)num2);
			int i = 0;
			while (true)
			{
				string text = Str(array, ref i);
				if (text == "")
				{
					break;
				}
				while (true)
				{
					string text2 = Str(array, ref i);
					if (text2 == "")
					{
						break;
					}
					while (true)
					{
						string text3 = Str(array, ref i);
						if (text3 == "")
						{
							break;
						}
						int num4 = BitConverter.ToUInt16(array, i + 4);
						int num5 = BitConverter.ToUInt16(array, i + 6);
						int sourceIndex = i + 18;
						uint num6 = BitConverter.ToUInt32(array, i + 8);
						uint num7 = BitConverter.ToUInt32(array, i + 12);
						i += 18 + num4;
						string a = ((text2 == " ") ? "" : (text2 + "/")) + text3 + ((text == " ") ? "" : ("." + text));
						if (!string.Equals(a, wanted, StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						if (num5 != 32767)
						{
							return null;
						}
						byte[] array2 = new byte[num4 + num7];
						Array.Copy(array, sourceIndex, array2, 0, num4);
						fileStream.Position = num3 + num2 + num6;
						int num8;
						for (int j = 0; j < num7; j += num8)
						{
							num8 = fileStream.Read(array2, num4 + j, (int)num7 - j);
							if (num8 <= 0)
							{
								return null;
							}
						}
						return array2;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
