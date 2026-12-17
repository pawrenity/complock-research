using System.Collections.Generic;

namespace CompLock;

internal sealed class Resolved
{
	public List<PakFile> Paks = new List<PakFile>();

	public JObj Lines = new JObj();

	public JObj Off = new JObj();

	public long Down;

	public Dictionary<string, List<string>> ByItem = new Dictionary<string, List<string>>();

	public void Note(string id, string file)
	{
		if (!ByItem.ContainsKey(id))
		{
			ByItem[id] = new List<string>();
		}
		if (!ByItem[id].Contains(file))
		{
			ByItem[id].Add(file);
		}
	}
}
