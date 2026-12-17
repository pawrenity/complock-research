using System.Collections.Generic;

namespace CompLock;

internal sealed class PakFile
{
	public string File;

	public string Title;

	public int Num;

	public List<PakPart> Parts = new List<PakPart>();
}
