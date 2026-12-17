using System.Collections.Generic;

namespace CompLock;

internal sealed class PakPart
{
	public string Name;

	public long Size;

	public long CSize;

	public uint Crc;

	public List<string> Urls = new List<string>();
}
