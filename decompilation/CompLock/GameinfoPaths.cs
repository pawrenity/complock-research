using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CompLock;

internal static class GameinfoPaths
{
	private sealed class Entry
	{
		public string Key;

		public string Path;

		public string Text;

		public string Indent;

		public int Start;
	}

	private static readonly string[] Known = new string[9] { "game_uilanguage citadel_*language*", "game_lowviolence citadel_lv", "game citadel", "game core", "mod citadel", "write citadel", "mod core", "write core", "game citadel/addons" };

	private static bool Find(string text, out int start, out int end)
	{
		start = (end = 0);
		Match match = Regex.Match(text, "^[ \\t]*\"?SearchPaths\"?[ \\t]*(?:\\r?\\n[ \\t]*)?\\{[ \\t]*\\r?\\n", RegexOptions.Multiline);
		if (!match.Success)
		{
			return false;
		}
		start = match.Index + match.Length;
		Match match2 = new Regex("^[ \\t]*\\}", RegexOptions.Multiline).Match(text, start);
		if (!match2.Success)
		{
			return false;
		}
		end = match2.Index;
		return true;
	}

	private static List<Entry> Entries(string body)
	{
		List<Entry> list = new List<Entry>();
		int num = 0;
		while (num < body.Length)
		{
			int num2 = body.IndexOf('\n', num);
			int num3 = ((num2 < 0) ? body.Length : (num2 + 1));
			string text = body.Substring(num, num3 - num);
			string text2 = text;
			int num4 = text2.IndexOf("//", StringComparison.Ordinal);
			if (num4 >= 0)
			{
				text2 = text2.Substring(0, num4);
			}
			string[] array = text2.Split(new char[4] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length >= 2)
			{
				Entry entry = new Entry();
				string text3 = array[0].Trim('"');
				string text4 = array[1].Trim('"');
				entry.Key = text3.ToLowerInvariant();
				entry.Path = text4.Replace('\\', '/').ToLowerInvariant();
				entry.Text = text3 + "\t\t\t\t" + text4;
				entry.Start = num;
				entry.Indent = text.Substring(0, text.Length - text.TrimStart(' ', '\t').Length);
				list.Add(entry);
			}
			num = num3;
		}
		return list;
	}

	public static bool Same(string current, string expected)
	{
		if (current == expected)
		{
			return true;
		}
		if (current == null || expected == null || !Find(expected, out var start, out var end) || !Find(current, out var start2, out var end2))
		{
			return false;
		}
		if (current.Substring(0, start2) != expected.Substring(0, start) || current.Substring(end2) != expected.Substring(end))
		{
			return false;
		}
		foreach (Entry item in Entries(current.Substring(start2, end2 - start2)))
		{
			if (item.Key == "game" && item.Path == "citadel/addons")
			{
				return true;
			}
		}
		return false;
	}

	public static string Keep(string expected, string current)
	{
		if (current == null || !Find(expected, out var start, out var end) || !Find(current, out var start2, out var end2))
		{
			return expected;
		}
		string text = current.Substring(start2, end2 - start2);
		List<Entry> list = Entries(text);
		List<Entry> list2 = Entries(expected.Substring(start, end - start));
		bool flag = false;
		foreach (Entry item in list)
		{
			if (Array.IndexOf(Known, item.Key + " " + item.Path) < 0)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return expected;
		}
		List<Entry> list3 = new List<Entry>();
		foreach (Entry item2 in list2)
		{
			bool flag2 = false;
			foreach (Entry item3 in list)
			{
				if (item3.Key == item2.Key && item3.Path == item2.Path)
				{
					flag2 = true;
				}
			}
			if (!flag2)
			{
				list3.Add(item2);
			}
		}
		if (list3.Count > 0)
		{
			int num = text.Length;
			string indent = list[0].Indent;
			string text2 = (text.Contains("\r\n") ? "\r\n" : "\n");
			foreach (Entry item4 in list)
			{
				if (item4.Key == "game" && item4.Path == "citadel")
				{
					num = item4.Start;
					indent = item4.Indent;
					break;
				}
			}
			StringBuilder stringBuilder = new StringBuilder();
			if (num == text.Length && text.Length > 0 && !text.EndsWith("\n"))
			{
				stringBuilder.Append(text2);
			}
			stringBuilder.Append(indent + "// CompLock BEGIN" + text2);
			foreach (Entry item5 in list3)
			{
				stringBuilder.Append(indent + item5.Text + text2);
			}
			stringBuilder.Append(indent + "// CompLock END" + text2);
			text = text.Insert(num, stringBuilder.ToString());
		}
		return expected.Substring(0, start) + text + expected.Substring(end);
	}

	public static string PerfPreset(string current)
	{
		if (current == null)
		{
			return null;
		}
		if (current.IndexOf("// grimoire-perf", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "Grimoire";
		}
		if (current.IndexOf("// dmm-perf", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "Deadlock Mod Manager";
		}
		return null;
	}
}
