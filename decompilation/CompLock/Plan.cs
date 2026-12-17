using System;
using System.Collections.Generic;

namespace CompLock;

internal sealed class Plan
{
	public HashSet<string> Only;

	public List<string> Keep = new List<string>();

	public HashSet<string> Replace = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public bool Stale;

	public bool Save;

	public bool Offline;

	public bool Cleanup;

	public List<string> Drop = new List<string>();

	public string Gameinfo;

	public bool Video;

	public static Plan Full(Check c)
	{
		Plan plan = new Plan();
		plan.Stale = true;
		plan.Save = true;
		plan.Cleanup = true;
		plan.Gameinfo = ((c.Gameinfo != Gi.Ok) ? c.ExpectedGameinfo : null);
		plan.Video = c.VideoOn && c.VideoDiffers;
		return plan;
	}

	public static Plan Apply(Check c)
	{
		Plan plan = new Plan();
		plan.Only = new HashSet<string>();
		foreach (PakPart install in c.Installs)
		{
			plan.Only.Add(install.Name);
		}
		plan.Stale = true;
		plan.Save = true;
		plan.Cleanup = true;
		plan.Gameinfo = ((c.Gameinfo != Gi.Ok && c.GameinfoPending) ? c.ExpectedGameinfo : null);
		plan.Video = c.VideoOn && c.VideoPending;
		return plan;
	}

	public static Plan Update(Check c, string id, bool gameinfo)
	{
		Plan plan = new Plan();
		plan.Only = new HashSet<string>();
		List<string> list = ((id != null && c.R.ByItem.ContainsKey(id)) ? c.R.ByItem[id] : new List<string>());
		foreach (PakPart update in c.Updates)
		{
			if (id == null || list.Contains(c.Owner[update].File))
			{
				plan.Only.Add(update.Name);
			}
		}
		plan.Gameinfo = (((id == null || gameinfo) && c.GameinfoUpdate) ? c.WasGameinfo : null);
		plan.Video = (id == null || id == "video") && c.VideoUpdate;
		return plan;
	}
}
