using System;
using System.IO;
using System.Text;

namespace CompLock;

internal sealed class State
{
	public bool Exists;

	public string Pack = "";

	public JObj Files = new JObj();

	public long GiSize = -1L;

	public uint GiCrc;

	public bool? Video;

	public int? Scale;

	public static State Load(string addons)
	{
		State state = new State();
		try
		{
			string path = Path.Combine(addons, "complock.json");
			if (!File.Exists(path))
			{
				return state;
			}
			if (!(Json.Parse(File.ReadAllText(path, Encoding.UTF8)) is JObj jObj))
			{
				return state;
			}
			state.Exists = true;
			state.Pack = jObj.Str("pack") ?? "";
			state.Files = jObj.Obj("files") ?? new JObj();
			JObj jObj2 = jObj.Obj("gameinfo");
			if (jObj2 != null)
			{
				state.GiSize = jObj2.Long("size");
				state.GiCrc = (uint)jObj2.Long("crc");
			}
			if (jObj.Has("video"))
			{
				state.Video = jObj.Bool("video");
			}
			if (jObj.Has("render_scale"))
			{
				state.Scale = (int)jObj.Long("render_scale");
			}
		}
		catch (Exception ex)
		{
			Log.Write("state: " + ex.Message);
		}
		return state;
	}

	public void Save(string addons)
	{
		JObj jObj = new JObj();
		jObj["app"] = 3.0;
		jObj["pack"] = Pack;
		jObj["files"] = Files;
		JObj jObj2 = new JObj();
		jObj2["size"] = (double)GiSize;
		jObj2["crc"] = (double)GiCrc;
		jObj["gameinfo"] = jObj2;
		if (Video.HasValue)
		{
			jObj["video"] = Video.Value;
		}
		if (Scale.HasValue)
		{
			jObj["render_scale"] = (double)Scale.Value;
		}
		File.WriteAllText(Path.Combine(addons, "complock.json"), Json.Write(jObj), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		Exists = true;
	}

	public static JObj Entry(string src, FileInfo fi, uint crc, bool keep)
	{
		JObj jObj = new JObj();
		jObj["src"] = src;
		jObj["size"] = (double)fi.Length;
		jObj["crc"] = (double)crc;
		jObj["mtime"] = (double)fi.LastWriteTimeUtc.Ticks;
		if (keep)
		{
			jObj["keep"] = true;
		}
		return jObj;
	}
}
