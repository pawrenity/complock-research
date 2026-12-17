using System;
using System.Collections.Generic;

namespace CompLock;

internal sealed class Check
{
	public string Citadel;

	public string Addons;

	public string ExpectedGameinfo;

	public string ExpectedMods;

	public string InstalledCode;

	public string WasGameinfo;

	public Resolved R;

	public State St;

	public List<PakPart> Need = new List<PakPart>();

	public List<PakPart> Updates = new List<PakPart>();

	public Dictionary<PakPart, string> Reuse = new Dictionary<PakPart, string>();

	public Dictionary<PakPart, PakFile> Owner = new Dictionary<PakPart, PakFile>();

	public HashSet<string> Current = new HashSet<string>();

	public List<string> Changed = new List<string>();

	public List<string> Foreign = new List<string>();

	public List<string> Stale = new List<string>();

	public List<string> Kept = new List<string>();

	public List<string> LookAlike = new List<string>();

	public List<string> OldCopies = new List<string>();

	public Dictionary<string, string> OldOf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> Who = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public string PerfPreset;

	public List<string> VideoFiles = new List<string>();

	public string VideoSeed;

	public bool VideoOn;

	public bool VideoOk;

	public bool VideoDiffers;

	public bool VideoPending;

	public bool VideoUpdate;

	public Gi Gameinfo;

	public bool GameinfoUpdate;

	public bool GameinfoPending;

	public bool Installed;

	public bool Saved;

	public List<PakPart> Installs
	{
		get
		{
			List<PakPart> list = new List<PakPart>();
			foreach (PakPart item in Need)
			{
				if (!Updates.Contains(item))
				{
					list.Add(item);
				}
			}
			return list;
		}
	}

	public bool HasUpdates
	{
		get
		{
			if (Updates.Count <= 0 && !GameinfoUpdate)
			{
				return VideoUpdate;
			}
			return true;
		}
	}

	public bool Pending
	{
		get
		{
			if (Installs.Count <= 0 && Stale.Count <= 0 && (Gameinfo == Gi.Ok || !GameinfoPending) && Saved && !VideoPending)
			{
				return OldCopies.Count > 0;
			}
			return true;
		}
	}

	public bool UpToDate
	{
		get
		{
			if (!Pending)
			{
				return !HasUpdates;
			}
			return false;
		}
	}

	public long DownOf(IEnumerable<PakPart> parts)
	{
		long num = 0L;
		foreach (PakPart part in parts)
		{
			if (!Reuse.ContainsKey(part))
			{
				num += part.CSize;
			}
		}
		return num;
	}

	public List<string> Titles(IEnumerable<PakPart> parts)
	{
		List<string> list = new List<string>();
		foreach (PakPart part in parts)
		{
			if (!list.Contains(Owner[part].Title))
			{
				list.Add(Owner[part].Title);
			}
		}
		return list;
	}
}
