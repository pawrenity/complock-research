using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CompLock;

internal sealed class Pack
{
	public readonly JObj D;

	public readonly JObj Files;

	public readonly List<JObj> Base;

	public readonly List<JObj> Options;

	public readonly List<JObj> Groups;

	public readonly List<JObj> BaseChoice = new List<JObj>();

	public readonly string GameinfoText;

	public readonly string Game;

	public readonly JObj Fov;

	public readonly List<string> FovValues = new List<string>();

	public readonly string FovDefault;

	public readonly string FovCvar;

	public Dictionary<string, object> Sel = new Dictionary<string, object>();

	public bool LowVideo = true;

	public int RenderScale = 100;

	private readonly Dictionary<string, object> kept = new Dictionary<string, object>();

	private readonly Dictionary<string, JObj> opt = new Dictionary<string, JObj>();

	public Pack(JObj d)
	{
		D = d;
		Base = d.Objs("base");
		Options = d.Objs("option");
		Groups = d.Objs("group");
		Files = d.Obj("files") ?? new JObj();
		GameinfoText = d.Str("gameinfo") ?? "";
		Game = d.Str("game") ?? "";
		foreach (JObj option in Options)
		{
			opt[option.Str("id")] = option;
		}
		foreach (JObj item in Base)
		{
			if (Choices(item).Count > 0)
			{
				BaseChoice.Add(item);
			}
			if (Fov == null && item.Obj("fov") != null)
			{
				Fov = item.Obj("fov");
			}
		}
		if (Fov != null)
		{
			FovCvar = Fov.Str("cvar");
			FovDefault = Fov.Str("default");
			double num = Fov.Num("from", 0.0);
			double num2 = Fov.Num("to", 0.0);
			double num3 = Fov.Num("by", 1.0);
			FovValues.Add("0");
			for (int i = 0; num + (double)i * num3 <= num2 + 1E-09; i++)
			{
				FovValues.Add((num + (double)i * num3).ToString("0.00", CultureInfo.InvariantCulture));
			}
		}
		Sel = Defaults();
	}

	public static List<JObj> Choices(JObj o)
	{
		return o.Objs("choice");
	}

	public static JObj DefaultChoice(JObj o)
	{
		List<JObj> list = Choices(o);
		foreach (JObj item in list)
		{
			if (item.Bool("default"))
			{
				return item;
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list[0];
	}

	public JObj Option(string id)
	{
		if (!opt.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}

	private object Get(string id)
	{
		if (!Sel.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}

	public bool IsOn(string id)
	{
		object obj = Get(id);
		if (obj != null)
		{
			if (obj is bool)
			{
				return (bool)obj;
			}
			return true;
		}
		return false;
	}

	public bool Included(JObj o)
	{
		string text = o.Str("included");
		if (text != null)
		{
			return IsOn(text);
		}
		return false;
	}

	public string ChoiceId(string id)
	{
		return Get(id) as string;
	}

	public JObj Chosen(JObj o)
	{
		string text = ChoiceId(o.Str("id"));
		foreach (JObj item in Choices(o))
		{
			if (item.Str("id") == text)
			{
				return item;
			}
		}
		return null;
	}

	public void SetOn(string id, bool on)
	{
		JObj jObj = Option(id);
		bool flag = Choices(jObj).Count > 0;
		if (on)
		{
			if (!flag)
			{
				Sel[id] = true;
			}
			else if (!(Get(id) is string))
			{
				if (kept.TryGetValue(id, out var value) && value is string)
				{
					Sel[id] = value;
				}
				else
				{
					Sel[id] = DefaultChoice(jObj).Str("id");
				}
			}
		}
		else
		{
			if (flag)
			{
				kept[id] = Get(id);
			}
			if (jObj.Has("gameinfo_else"))
			{
				Sel[id] = false;
			}
			else
			{
				Sel.Remove(id);
			}
		}
	}

	public void Choose(string id, string cid)
	{
		Sel[id] = cid;
	}

	public string FovValue()
	{
		object obj;
		if (Fov != null)
		{
			obj = Get("fov") as string;
			if (obj == null)
			{
				return FovDefault;
			}
		}
		else
		{
			obj = null;
		}
		return (string)obj;
	}

	public void SetFov(string v)
	{
		if (v == FovDefault)
		{
			Sel.Remove("fov");
		}
		else
		{
			Sel["fov"] = v;
		}
	}

	private Dictionary<string, object> WithBase(Dictionary<string, object> s)
	{
		foreach (JObj item in BaseChoice)
		{
			s.TryGetValue(item.Str("id"), out var value);
			bool flag = false;
			foreach (JObj item2 in Choices(item))
			{
				if (item2.Str("id") == value as string)
				{
					flag = true;
				}
			}
			if (!flag)
			{
				s[item.Str("id")] = DefaultChoice(item).Str("id");
			}
		}
		return s;
	}

	public Dictionary<string, object> Defaults()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		foreach (JObj option in Options)
		{
			if (option.Bool("on"))
			{
				dictionary[option.Str("id")] = ((Choices(option).Count > 0) ? DefaultChoice(option).Str("id") : ((object)true));
			}
		}
		return WithBase(dictionary);
	}

	public string Encode()
	{
		List<string> list = new List<string>();
		foreach (JObj item in BaseChoice)
		{
			if (ChoiceId(item.Str("id")) != DefaultChoice(item).Str("id"))
			{
				list.Add(item.Str("id") + ":" + ChoiceId(item.Str("id")));
			}
		}
		foreach (JObj option in Options)
		{
			if (IsOn(option.Str("id")) && !option.Has("gameinfo_else"))
			{
				list.Add((Get(option.Str("id")) is bool) ? option.Str("id") : (option.Str("id") + ":" + Get(option.Str("id"))));
			}
		}
		foreach (JObj option2 in Options)
		{
			if (option2.Has("gameinfo_else") && !IsOn(option2.Str("id")))
			{
				list.Add(option2.Str("id") + ":off");
			}
		}
		if (Fov != null && Get("fov") is string)
		{
			list.Add("fov:" + Get("fov"));
		}
		return string.Join(",", list.ToArray());
	}

	public Dictionary<string, object> Decode(string text)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		foreach (JObj option in Options)
		{
			if (option.Has("gameinfo_else"))
			{
				dictionary[option.Str("id")] = true;
			}
		}
		string[] array = (text ?? "").Split(',');
		foreach (string text2 in array)
		{
			string[] array2 = text2.Split(':');
			string text3 = array2[0];
			string text4 = ((array2.Length > 1) ? array2[1] : null);
			bool flag = text4 == "off" || text4 == "false";
			if (text3 == "fov")
			{
				if (Fov != null && FovValues.Contains(text4) && text4 != FovDefault)
				{
					dictionary["fov"] = text4;
				}
				continue;
			}
			JObj jObj = Option(text3);
			if (jObj == null)
			{
				foreach (JObj item in BaseChoice)
				{
					if (item.Str("id") == text3)
					{
						jObj = item;
					}
				}
			}
			if (jObj == null)
			{
				continue;
			}
			if (jObj.Has("gameinfo_else"))
			{
				dictionary[text3] = !flag;
			}
			else if (Choices(jObj).Count > 0)
			{
				JObj jObj2 = DefaultChoice(jObj);
				foreach (JObj item2 in Choices(jObj))
				{
					if (item2.Str("id") == text4)
					{
						jObj2 = item2;
					}
				}
				dictionary[text3] = jObj2.Str("id");
			}
			else if (!flag)
			{
				dictionary[text3] = true;
			}
		}
		return WithBase(dictionary);
	}

	private static void AddPaks(List<string> files, JObj x)
	{
		string text = x.Str("pak");
		if (text != null && !files.Contains(text))
		{
			files.Add(text);
		}
		List<object> list = x.Arr("paks");
		if (list == null)
		{
			return;
		}
		foreach (object item in list)
		{
			if (item is string && !files.Contains((string)item))
			{
				files.Add((string)item);
			}
		}
	}

	public PakFile FileOf(string name)
	{
		JObj jObj = Files.Obj(name);
		if (jObj == null)
		{
			throw new Exception("the pack names " + name + ", which the site doesn't list");
		}
		PakFile pakFile = new PakFile();
		pakFile.File = name;
		pakFile.Title = jObj.Str("title");
		pakFile.Num = (int)jObj.Long("num");
		foreach (JObj item in jObj.Objs("parts"))
		{
			PakPart pakPart = new PakPart();
			pakPart.Name = item.Str("name");
			pakPart.Size = item.Long("size");
			pakPart.CSize = item.Long("csize");
			pakPart.Crc = (uint)item.Long("crc");
			if (item["url"] is string)
			{
				pakPart.Urls.Add((string)item["url"]);
			}
			else
			{
				foreach (object item2 in item.Arr("url"))
				{
					pakPart.Urls.Add((string)item2);
				}
			}
			pakFile.Parts.Add(pakPart);
		}
		return pakFile;
	}

	public Resolved Resolve()
	{
		Resolved resolved = new Resolved();
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		foreach (JObj option in Options)
		{
			if (option.Str("flag") != null && IsOn(option.Str("id")))
			{
				list2.Add(option.Str("flag"));
			}
		}
		foreach (JObj item in BaseChoice)
		{
			JObj jObj = Chosen(item) ?? DefaultChoice(item);
			if (jObj.Str("flag") != null)
			{
				list2.Add(jObj.Str("flag"));
			}
			resolved.Lines.Assign(jObj.Obj("gameinfo"));
			resolved.Off.Assign(jObj.Obj("gameinfo_off"));
		}
		foreach (JObj item2 in Base)
		{
			resolved.Lines.Assign(item2.Obj("gameinfo"));
			List<string> list3 = new List<string>(list2);
			list3.Sort(string.CompareOrdinal);
			string text = string.Join("+", list3.ToArray());
			string text2 = item2.Str("pak");
			if (text2 != null)
			{
				JObj jObj2 = item2.Obj("variants");
				string text3 = ((text != "" && jObj2 != null) ? jObj2.Str(text) : null);
				if (!list.Contains(text3 ?? text2))
				{
					list.Add(text3 ?? text2);
				}
				resolved.Note(item2.Str("id"), text3 ?? text2);
			}
			List<object> list4 = item2.Arr("paks");
			if (list4 == null)
			{
				continue;
			}
			foreach (object item3 in list4)
			{
				if (item3 is string)
				{
					if (!list.Contains((string)item3))
					{
						list.Add((string)item3);
					}
					resolved.Note(item2.Str("id"), (string)item3);
				}
			}
		}
		if (Fov != null && Get("fov") is string)
		{
			resolved.Lines[FovCvar] = Get("fov");
		}
		foreach (JObj option2 in Options)
		{
			string id = option2.Str("id");
			if (!IsOn(id))
			{
				resolved.Lines.Assign(option2.Obj("gameinfo_else"));
			}
			if (!IsOn(id) || Included(option2))
			{
				continue;
			}
			JObj jObj3 = Chosen(option2);
			JObj[] array = new JObj[2] { option2, jObj3 };
			foreach (JObj jObj4 in array)
			{
				if (jObj4 == null)
				{
					continue;
				}
				AddPaks(list, jObj4);
				if (jObj4.Str("pak") != null)
				{
					resolved.Note(id, jObj4.Str("pak"));
				}
				if (jObj4.Arr("paks") != null)
				{
					foreach (object item4 in jObj4.Arr("paks"))
					{
						if (item4 is string)
						{
							resolved.Note(id, (string)item4);
						}
					}
				}
				resolved.Lines.Assign(jObj4.Obj("gameinfo"));
				resolved.Off.Assign(jObj4.Obj("gameinfo_off"));
			}
		}
		foreach (string key in resolved.Lines.Keys)
		{
			resolved.Off.Remove(key);
		}
		foreach (string item5 in list)
		{
			resolved.Paks.Add(FileOf(item5));
		}
		resolved.Paks.Sort((PakFile a, PakFile b) => a.Num.CompareTo(b.Num));
		for (int num = 1; num < resolved.Paks.Count; num++)
		{
			if (resolved.Paks[num].Num == resolved.Paks[num - 1].Num)
			{
				throw new Exception("two paks with the same number: " + resolved.Paks[num - 1].File + ", " + resolved.Paks[num].File);
			}
		}
		foreach (PakFile pak in resolved.Paks)
		{
			foreach (PakPart part in pak.Parts)
			{
				resolved.Down += part.CSize;
			}
		}
		return resolved;
	}

	private static double Pct(object v)
	{
		Match match = Regex.Match((v as string) ?? "", "^([+−-]?)(\\d+(?:\\.\\d+)?)%$");
		if (!match.Success)
		{
			return 0.0;
		}
		string value = match.Groups[1].Value;
		return (double)((!(value != "") || !(value != "+")) ? 1 : (-1)) * double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) / 100.0;
	}

	private static double N(JObj x, string k)
	{
		return Pct((x["est_" + k] as string) ?? x[k]);
	}

	private static bool Times(double[] into, JObj x, JObj by)
	{
		bool flag = false;
		string[] array = new string[2] { "avg", "low" };
		for (int i = 0; i < 2; i++)
		{
			double num = (1.0 + N(x, array[i])) / ((by != null) ? (1.0 + N(by, array[i])) : 1.0);
			into[i] *= num;
			flag = flag || num != 1.0;
		}
		return flag;
	}

	public double[] Estimate()
	{
		double[] array = new double[2] { 1.0, 1.0 };
		double[] array2 = new double[2] { 1.0, 1.0 };
		int num = 0;
		foreach (JObj item in Base)
		{
			Times(array, item, null);
			if (Choices(item).Count > 0 && Times(array2, Chosen(item) ?? DefaultChoice(item), DefaultChoice(item)))
			{
				num++;
			}
		}
		foreach (JObj option in Options)
		{
			if (IsOn(option.Str("id")) && !Included(option))
			{
				JObj jObj = Chosen(option);
				if (Times(array2, (jObj != null && (jObj.Str("avg") != null || jObj.Str("low") != null)) ? jObj : option, null))
				{
					num++;
				}
			}
		}
		JObj jObj2 = D.Obj("est_scale");
		double num2 = jObj2?.Num("n", 0.0) ?? 0.0;
		double num3 = ((jObj2 != null && num2 > 1.0) ? Math.Min(1.0, (double)Math.Max(0, num - 1) / (num2 - 1.0)) : 0.0);
		double y = ((jObj2 != null) ? (1.0 + (jObj2.Num("avg", 1.0) - 1.0) * num3) : 1.0);
		double y2 = ((jObj2 != null) ? (1.0 + (jObj2.Num("low", 1.0) - 1.0) * num3) : 1.0);
		return new double[2]
		{
			array[0] * Math.Pow(array2[0], y) - 1.0,
			array[1] * Math.Pow(array2[1], y2) - 1.0
		};
	}

	public static string Signed(double x)
	{
		return ((x < 0.0) ? "−" : "+") + (Math.Abs(x) * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
	}

	public static string Gameinfo(string text, JObj convars, JObj off)
	{
		Match match = Regex.Match(text, "^(\\t*)ConVars[ \\t]*\\r?\\n\\1\\{[ \\t]*\\r?\\n", RegexOptions.Multiline);
		if (!match.Success)
		{
			throw new Exception("gameinfo.gi has no ConVars block");
		}
		string value = match.Groups[1].Value;
		int num = match.Index + match.Length;
		int num2 = text.IndexOf("\n" + value + "}", num, StringComparison.Ordinal);
		if (num2 < 0)
		{
			throw new Exception("gameinfo.gi's ConVars block doesn't end");
		}
		string text2 = text.Substring(num, num2 - num);
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string key in convars.Keys)
		{
			string text3 = "\"" + Regex.Escape(key) + "\"";
			string v = (string)convars[key];
			Regex regex = new Regex("^(\\s*" + text3 + "\\s+)\"[^\"\\r\\n]*\"", RegexOptions.Multiline);
			Regex regex2 = new Regex("^([ \\t]*)//[ \\t]*(" + text3 + "\\s+)\"[^\"\\r\\n]*\"", RegexOptions.Multiline);
			if (regex.IsMatch(text2))
			{
				text2 = regex.Replace(text2, (Match x) => x.Groups[1].Value + "\"" + v + "\"", 1);
			}
			else if (regex2.IsMatch(text2))
			{
				text2 = regex2.Replace(text2, (Match x) => x.Groups[1].Value + x.Groups[2].Value + "\"" + v + "\"", 1);
			}
			else
			{
				stringBuilder.Append(value + "\t\"" + key + "\" \"" + v + "\"\n");
			}
		}
		if (off != null)
		{
			foreach (string key2 in off.Keys)
			{
				if (convars.Has(key2))
				{
					continue;
				}
				string text4 = "\"" + Regex.Escape(key2) + "\"";
				Regex regex3 = new Regex("^([ \\t]*)(" + text4 + "\\s+\"[^\"\\r\\n]*\")", RegexOptions.Multiline);
				if (regex3.IsMatch(text2))
				{
					text2 = regex3.Replace(text2, (Match x) => x.Groups[1].Value + "// " + x.Groups[2].Value, 1);
					continue;
				}
				stringBuilder.Append(value + "\t// \"" + key2 + "\" \"" + (string)off[key2] + "\"\n");
			}
		}
		string text5 = ((stringBuilder.Length > 0) ? string.Concat(value, "\t// CompLock Pack Builder\n", stringBuilder, "\n") : "");
		return text.Substring(0, num) + text5 + text2 + text.Substring(num2);
	}

	public string ShareUrl()
	{
		string text = Encode();
		return Web.Base + "/?pack=" + ((text != "") ? text : "none") + "#build";
	}

	public string ModsTxt(Resolved r)
	{
		List<string> list = new List<string>();
		list.Add("CompLock pack, made with the Pack Builder. pak01 loads first, and a lower number wins when two paks");
		list.Add("change the same file. Delete these files to remove it, then verify the game files in Steam.");
		list.Add("");
		foreach (PakFile pak in r.Paks)
		{
			List<string> list2 = new List<string>();
			foreach (PakPart part in pak.Parts)
			{
				list2.Add(part.Name);
			}
			list.Add(string.Join(" + ", list2.ToArray()) + "  " + pak.Title + "  (" + pak.File + ")");
		}
		list.Add("");
		list.Add("gameinfo.gi: CompLock's" + ((r.Lines.Count + r.Off.Count > 0) ? ", with" : ""));
		foreach (string key in r.Lines.Keys)
		{
			list.Add(string.Concat("  \"", key, "\" \"", r.Lines[key], "\""));
		}
		foreach (string key2 in r.Off.Keys)
		{
			list.Add(string.Concat("  // \"", key2, "\" \"", r.Off[key2], "\"  (commented out)"));
		}
		list.Add("");
		list.Add("This pack in the Pack Builder: " + ShareUrl());
		list.Add("");
		return string.Join("\r\n", list.ToArray());
	}

	public static List<string> Listed(string modsTxt)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(modsTxt) || !modsTxt.StartsWith("CompLock", StringComparison.Ordinal))
		{
			return list;
		}
		string[] array = modsTxt.Split('\n');
		foreach (string text in array)
		{
			if (!Regex.IsMatch(text, "^pak\\d\\d_"))
			{
				continue;
			}
			string text2 = text.Split(new string[1] { "  " }, StringSplitOptions.None)[0];
			string[] array2 = text2.Split(new string[1] { " + " }, StringSplitOptions.None);
			foreach (string text3 in array2)
			{
				if (Regex.IsMatch(text3.Trim(), "^pak\\d\\d_(dir|\\d{3})\\.vpk$"))
				{
					list.Add(text3.Trim());
				}
			}
		}
		return list;
	}

	public static string LinkOf(string modsTxt)
	{
		if (string.IsNullOrEmpty(modsTxt) || !modsTxt.StartsWith("CompLock", StringComparison.Ordinal))
		{
			return null;
		}
		Match match = Regex.Match(modsTxt, "\\?pack=([^#\\s]*)");
		if (!match.Success)
		{
			return null;
		}
		if (!(match.Groups[1].Value == "none"))
		{
			return match.Groups[1].Value;
		}
		return "";
	}
}
