using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CompLock;

internal static class Program
{
	[STAThread]
	private static int Main(string[] args)
	{
		Web.Init();
		string mode = ((args.Length > 0) ? args[0] : "");
		try
		{
			if (mode == "--gameinfo")
			{
				return Gameinfo(args);
			}
			if (mode == "--find")
			{
				string text = ((args.Length > 1) ? Steam.CitadelOf(args[1], near: true) : Steam.FindGame());
				Console.WriteLine("found: " + (text ?? ("nothing" + ((args.Length > 1) ? (" (" + Steam.Why(args[1]) + ")") : ""))));
				return (text == null) ? 3 : 0;
			}
			if (mode == "--look" || mode == "--install" || mode == "--apply" || mode == "--update" || mode == "--remove" || mode == "--grimoire")
			{
				return Headless(args);
			}
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += (object s, ThreadExceptionEventArgs e) =>
			{
				Log.Write("error: " + e.Exception);
				if (mode != "--shot")
				{
					MessageBox.Show(e.Exception.Message, "CompLock", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				}
			};
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(defaultValue: false);
			if (mode == "--shot")
			{
				return MainForm.Shot(args[1], (args.Length > 2) ? args[2] : null, (args.Length > 3) ? args[3] : null);
			}
			Application.Run(new MainForm(null, null));
			return 0;
		}
		catch (Exception ex)
		{
			Log.Write("error: " + ex);
			Console.Error.WriteLine(ex.Message);
			if (args.Length == 0)
			{
				MessageBox.Show(ex.Message, "CompLock", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
			return 1;
		}
	}

	private static int Gameinfo(string[] a)
	{
		Pack pack = new Pack((JObj)Json.Parse(File.ReadAllText(a[1], Encoding.UTF8)));
		if (a[2] != "@default")
		{
			pack.Sel = pack.Decode((a[2] == "none") ? "" : a[2]);
		}
		Resolved resolved = pack.Resolve();
		List<string> list = new List<string>();
		foreach (PakFile pak in resolved.Paks)
		{
			list.Add(pak.File);
		}
		double[] array = pack.Estimate();
		JObj jObj = new JObj();
		jObj["code"] = pack.Encode();
		jObj["paks"] = string.Join(",", list.ToArray());
		jObj["down"] = (double)resolved.Down;
		jObj["est"] = Pack.Signed(array[0]) + " " + Pack.Signed(array[1]);
		jObj["gameinfo"] = Pack.Gameinfo(pack.GameinfoText, resolved.Lines, resolved.Off);
		jObj["mods"] = pack.ModsTxt(resolved);
		File.WriteAllText(a[3], Json.Write(jObj), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return 0;
	}

	private static int Headless(string[] a)
	{
		string text = Steam.CitadelOf(a[1]);
		if (text == null)
		{
			throw new Exception(a[1] + " isn't a Deadlock folder");
		}
		JObj jObj = Web.Load(20000, out var live, out var error);
		if (jObj == null)
		{
			throw new Exception("no pack data: " + error);
		}
		Pack pack = new Pack(jObj);
		pack.LowVideo = State.Load(Path.Combine(text, "addons")).Video != false && Environment.GetEnvironmentVariable("COMPLOCK_VIDEO") != "0";
		pack.RenderScale = (int.TryParse(Environment.GetEnvironmentVariable("COMPLOCK_SCALE"), out var result) ? result : 100);
		if (a[0] == "--remove")
		{
			bool flag = Installer.Remove(pack, text, out var gameinfoRestored);
			Console.WriteLine("removed: " + flag + ", gameinfo.gi restored: " + gameinfoRestored);
			return 0;
		}
		if (a[0] != "--update" && a.Length > 2)
		{
			pack.Sel = pack.Decode((a[2] == "none") ? "" : a[2]);
		}
		else
		{
			Dictionary<string, object> dictionary = Installer.Installed(pack, text);
			if (dictionary != null)
			{
				pack.Sel = dictionary;
			}
		}
		Check check = Installer.Look(pack, text);
		Console.WriteLine("pack: " + pack.Encode());
		Console.WriteLine(string.Concat("live: ", live, "  installed: ", check.Installed, "  up to date: ", check.UpToDate, "  pending: ", check.Pending, "  gameinfo: ", check.Gameinfo, "  gameinfo update: ", check.GameinfoUpdate, "  saved: ", check.Saved));
		foreach (PakPart item in check.Need)
		{
			Console.WriteLine((check.Updates.Contains(item) ? "update " : "need ") + item.Name + "  " + check.Owner[item].File + (check.Reuse.ContainsKey(item) ? ("  (here as " + Path.GetFileName(check.Reuse[item]) + ")") : ""));
		}
		foreach (string item2 in check.Changed)
		{
			Console.WriteLine("changed " + item2);
		}
		foreach (string item3 in check.Foreign)
		{
			Console.WriteLine("foreign " + item3 + (check.LookAlike.Contains(item3) ? "  (looks like the pack's)" : "") + (check.Who.ContainsKey(item3) ? ("  (" + check.Who[item3] + ")") : ""));
		}
		foreach (string oldCopy in check.OldCopies)
		{
			Console.WriteLine("old copy " + oldCopy + "  (like " + check.OldOf[oldCopy] + ")");
		}
		if (check.PerfPreset != null)
		{
			Console.WriteLine("performance settings in gameinfo.gi: " + check.PerfPreset);
		}
		foreach (string item4 in check.Stale)
		{
			Console.WriteLine("stale " + item4);
		}
		foreach (string item5 in check.Kept)
		{
			Console.WriteLine("kept " + item5);
		}
		Console.WriteLine("video: scale " + pack.RenderScale + "  on " + check.VideoOn + "  at the lowest: " + check.VideoOk + "  video pending: " + check.VideoPending + "  video update: " + check.VideoUpdate);
		Console.WriteLine("download: " + check.DownOf(check.Need));
		if (a[0] == "--look")
		{
			return 0;
		}
		if (a[0] == "--grimoire")
		{
			List<string> list = new List<string>();
			foreach (PakFile pak in check.R.Paks)
			{
				foreach (PakPart part in pak.Parts)
				{
					if (check.Current.Contains(pak.File) && !check.Kept.Contains(part.Name))
					{
						list.Add(part.Name);
					}
				}
			}
			Console.WriteLine("grimoire records changed: " + Managers.NameInGrimoire(text, new Dictionary<string, string>(), list));
			return 0;
		}
		Plan plan;
		if (a[0] == "--install")
		{
			plan = Plan.Full(check);
		}
		else
		{
			plan = ((a[0] == "--apply") ? Plan.Apply(check) : Plan.Update(check, (a[2] == "all") ? null : a[2], a[2] == "gameinfo"));
		}
		plan.Offline = !live;
		if (Environment.GetEnvironmentVariable("COMPLOCK_REPLACE") == "1")
		{
			foreach (string item6 in check.LookAlike)
			{
				plan.Replace.Add(item6);
			}
			if (plan.Cleanup)
			{
				plan.Drop.AddRange(check.OldCopies);
			}
		}
		Installer.Result result2 = Installer.Install(pack, check, plan, null);
		Console.WriteLine("updated: " + string.Join(", ", result2.Updated.ToArray()) + "  gameinfo: " + result2.Gameinfo);
		foreach (string item7 in result2.Removed)
		{
			Console.WriteLine("removed " + item7);
		}
		foreach (string item8 in result2.Moved)
		{
			Console.WriteLine("moved " + item8);
		}
		foreach (string item9 in result2.Left)
		{
			Console.WriteLine("left " + item9);
		}
		return 0;
	}
}
