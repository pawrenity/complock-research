using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CompLock;

internal sealed class MainForm : Form
{
	public Pack Pack;

	public string Citadel;

	public bool Busy;

	public long Got;

	public long Total;

	private Check check;

	private bool live;

	private bool tooOld;

	private string loadError;

	private string note;

	private Color noteColor;

	private int generation;

	private readonly Settings settings = Settings.Load();

	private readonly Head head;

	private readonly Foot foot;

	private readonly Panel list = new Panel();

	private readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();

	private readonly System.Windows.Forms.Timer settle = new System.Windows.Forms.Timer();

	private readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();

	private readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();

	private readonly bool shot;

	private DateTime siteAt;

	private string siteRaw;

	private string baseCode;

	private bool siteBusy;

	private bool siteNewer;

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
	private static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

	public MainForm(string shotFolder, string shotPack)
	{
		using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
		{
			Th.Init(graphics.DpiX);
		}
		shot = shotFolder != null || shotPack != null;
		Text = "CompLock";
		BackColor = Th.Bg;
		ForeColor = Th.Fg;
		StartPosition = FormStartPosition.CenterScreen;
		ClientSize = new Size(Th.Px(780f), Math.Min(Th.Px(900f), Screen.PrimaryScreen.WorkingArea.Height - Th.Px(60f)));
		MinimumSize = new Size(Th.Px(620f), Th.Px(520f));
		try
		{
			using Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("CompLock.icon.ico");
			Icon = new Icon(stream);
		}
		catch
		{
		}
		head = new Head(this);
		foot = new Foot(this);
		head.Dock = DockStyle.Top;
		head.Height = Th.Px(96f);
		foot.Dock = DockStyle.Bottom;
		foot.Height = Th.Px(104f);
		list.Dock = DockStyle.Fill;
		list.AutoScroll = true;
		list.BackColor = Th.Bg;
		Controls.Add(list);
		Controls.Add(foot);
		Controls.Add(head);
		list.Resize += (object param0, EventArgs param1) =>
		{
			Arrange();
		};
		list.HandleCreated += (object param0, EventArgs param1) =>
		{
			try
			{
				SetWindowTheme(list.Handle, "DarkMode_Explorer", null);
			}
			catch
			{
			}
		};
		tick.Interval = 100;
		tick.Tick += (object param0, EventArgs param1) =>
		{
			if (Busy)
			{
				foot.Invalidate();
			}
		};
		tick.Start();
		settle.Interval = 800;
		settle.Tick += (object param0, EventArgs param1) =>
		{
			settle.Stop();
			Auto(site: false);
		};
		poll.Interval = 300000;
		poll.Tick += (object param0, EventArgs param1) =>
		{
			Auto(site: true);
		};
		if (!shot)
		{
			poll.Start();
		}
		if (shot)
		{
			LoadNow(shotFolder, shotPack);
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		try
		{
			int value = 1;
			DwmSetWindowAttribute(Handle, 20, ref value, 4);
		}
		catch
		{
		}
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (!shot)
		{
			Reload();
		}
	}

	protected override void OnActivated(EventArgs e)
	{
		base.OnActivated(e);
		if (foot != null)
		{
			Auto(site: true);
		}
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		Unwatch();
		base.OnFormClosed(e);
	}

	private void Auto(bool site)
	{
		if (!shot && !Busy && Pack != null && Citadel != null)
		{
			Recheck(quiet: true);
			if (site)
			{
				CheckSite();
			}
		}
	}

	private void CheckSite()
	{
		if (siteBusy || (DateTime.UtcNow - siteAt).TotalMinutes < 5.0)
		{
			return;
		}
		siteBusy = true;
		Task.Factory.StartNew(() =>
		{
			Web.Load(20000, out var flag, out var _);
			string raw = (flag ? Web.LastRaw : null);
			Post(() =>
			{
				siteBusy = false;
				siteAt = DateTime.UtcNow;
				if (raw != null && !(raw == siteRaw) && !Busy && Pack != null)
				{
					if (baseCode != null && Pack.Encode() != baseCode)
					{
						siteNewer = true;
						foot.Invalidate();
					}
					else
					{
						Reload();
					}
				}
			});
		});
	}

	private void Unwatch()
	{
		foreach (FileSystemWatcher watcher in watchers)
		{
			try
			{
				watcher.EnableRaisingEvents = false;
				watcher.Dispose();
			}
			catch
			{
			}
		}
		watchers.Clear();
	}

	private void Watch()
	{
		Unwatch();
		if (shot || Pack == null || Citadel == null)
		{
			return;
		}
		List<string[]> list = new List<string[]>();
		list.Add(new string[2] { Citadel, "gameinfo.gi" });
		list.Add(new string[2]
		{
			Path.Combine(Citadel, "addons"),
			"*.*"
		});
		if (check != null)
		{
			foreach (string videoFile in check.VideoFiles)
			{
				list.Add(new string[2]
				{
					Path.GetDirectoryName(videoFile),
					"video.txt"
				});
			}
		}
		foreach (string[] item in list)
		{
			try
			{
				if (!Directory.Exists(item[0]))
				{
					continue;
				}
				FileSystemWatcher fileSystemWatcher = new FileSystemWatcher(item[0], item[1]);
				fileSystemWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite;
				fileSystemWatcher.SynchronizingObject = this;
				FileSystemEventHandler value = (object param0, FileSystemEventArgs param1) =>
				{
					if (!Busy)
					{
						settle.Stop();
						settle.Start();
					}
				};
				fileSystemWatcher.Changed += value;
				fileSystemWatcher.Created += value;
				fileSystemWatcher.Deleted += value;
				fileSystemWatcher.Renamed += (object param0, RenamedEventArgs param1) =>
				{
					if (!Busy)
					{
						settle.Stop();
						settle.Start();
					}
				};
				fileSystemWatcher.EnableRaisingEvents = true;
				watchers.Add(fileSystemWatcher);
			}
			catch (Exception ex)
			{
				Log.Write("watch: " + ex.Message);
			}
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		list.AutoScrollPosition = new Point(0, -list.AutoScrollPosition.Y - e.Delta * Th.Px(70f) / 120);
		base.OnMouseWheel(e);
	}

	private void Post(Action a)
	{
		try
		{
			if (!IsDisposed && IsHandleCreated)
			{
				BeginInvoke(a);
			}
		}
		catch
		{
		}
	}

	public static void Open(string what)
	{
		try
		{
			Process.Start(what);
		}
		catch
		{
		}
	}

	private void LoadNow(string folder, string code)
	{
		JObj jObj = Web.Load(20000, out live, out loadError);
		Citadel = ((!string.IsNullOrEmpty(folder)) ? Steam.CitadelOf(folder) : settings.Citadel());
		if (jObj != null)
		{
			tooOld = jObj.Num("app_min", 0.0) > 3.0;
			Pack = new Pack(jObj);
			if (Citadel != null)
			{
				Pack.LowVideo = State.Load(Path.Combine(Citadel, "addons")).Video != false;
			}
			Dictionary<string, object> dictionary;
			if (code != null)
			{
				dictionary = Pack.Decode((code == "none") ? "" : code);
			}
			else
			{
				dictionary = ((Citadel != null) ? Installer.Installed(Pack, Citadel) : null);
			}
			if (dictionary != null)
			{
				Pack.Sel = dictionary;
			}
			if (Citadel != null)
			{
				check = Installer.Look(Pack, Citadel);
			}
			Build();
		}
	}

	private void Reload()
	{
		Pack = null;
		check = null;
		loadError = null;
		note = null;
		Build();
		int gen = ++generation;
		Task.Factory.StartNew(() =>
		{
			JObj data = Web.Load(20000, out var lv, out var error);
			string raw = (lv ? Web.LastRaw : null);
			string cit = settings.Citadel();
			Pack p = null;
			Check c = null;
			string fail = error;
			try
			{
				if (data != null)
				{
					p = new Pack(data);
					if (cit != null)
					{
						p.LowVideo = State.Load(Path.Combine(cit, "addons")).Video != false;
					}
					Dictionary<string, object> dictionary = ((cit != null) ? Installer.Installed(p, cit) : null);
					if (dictionary != null)
					{
						p.Sel = dictionary;
					}
					if (cit != null)
					{
						c = Installer.Look(p, cit);
					}
				}
			}
			catch (Exception ex)
			{
				fail = ex.Message;
				Log.Write("load: " + ex);
			}
			Post(() =>
			{
				if (gen == generation)
				{
					live = lv;
					loadError = fail;
					Citadel = cit;
					Pack = p;
					check = c;
					if (raw != null)
					{
						siteRaw = raw;
					}
					siteAt = DateTime.UtcNow;
					siteNewer = false;
					baseCode = ((p != null) ? p.Encode() : null);
					tooOld = data != null && data.Num("app_min", 0.0) > 3.0;
					Build();
				}
			});
		});
	}

	private void Recheck(bool quiet = false)
	{
		if (!quiet)
		{
			check = null;
			foot.Invalidate();
		}
		if (Pack == null || Citadel == null)
		{
			return;
		}
		int gen = ++generation;
		Pack p = Pack;
		string cit = Citadel;
		Task.Factory.StartNew(() =>
		{
			Check c = null;
			string fail = null;
			try
			{
				lock (p)
				{
					c = Installer.Look(p, cit);
				}
			}
			catch (Exception ex)
			{
				fail = ex.Message;
				Log.Write("look: " + ex);
			}
			Post(() =>
			{
				if (gen == generation)
				{
					check = c;
					if (fail != null)
					{
						Say(fail, Th.Caution);
					}
					Arrange();
					foot.Invalidate();
				}
			});
		});
	}

	private void Build()
	{
		list.SuspendLayout();
		foreach (Control item in new List<Control>(ToList(list.Controls)))
		{
			list.Controls.Remove(item);
			item.Dispose();
		}
		if (Pack != null)
		{
			list.Controls.Add(new GroupHead("Always in your pack"));
			HashSet<string> hashSet = new HashSet<string>();
			foreach (JObj item2 in Pack.Base)
			{
				Row row = new Row(this, item2, isBase: true);
				string text = item2.Str("toggles");
				if (text != null)
				{
					hashSet.Add(text);
					row.SubLabel = item2.Str("toggles_label");
					foreach (JObj option in Pack.Options)
					{
						if (option.Str("group") == text)
						{
							row.Add(new Row(this, option, isBase: false));
						}
					}
				}
				list.Controls.Add(row);
			}
			foreach (JObj group in Pack.Groups)
			{
				if (hashSet.Contains(group.Str("id")))
				{
					continue;
				}
				bool flag = false;
				foreach (JObj option2 in Pack.Options)
				{
					if (!(option2.Str("group") != group.Str("id")))
					{
						if (!flag)
						{
							list.Controls.Add(new GroupHead(group.Str("title") ?? ""));
						}
						flag = true;
						list.Controls.Add(new Row(this, option2, isBase: false));
					}
				}
			}
			JObj jObj = new JObj();
			jObj["id"] = "video";
			jObj["app"] = true;
			jObj["title"] = "Recommended Video Settings";
			jObj["text"] = "Sets the quality options in your video.txt to the game's lowest: no ambient occlusion, bloom, anti-aliasing, upscaler, depth of field or motion blur, low shadows, fog, textures and shaders, and the render scale to 100%. Resolution and window mode stay as they are.";
			list.Controls.Add(new GroupHead("This PC"));
			list.Controls.Add(new Row(this, jObj, isBase: false));
		}
		list.ResumeLayout();
		Arrange();
		head.Invalidate();
		foot.Invalidate();
		Watch();
	}

	private static IEnumerable<Control> ToList(Control.ControlCollection cc)
	{
		foreach (Control item in cc)
		{
			yield return item;
		}
	}

	private void Arrange()
	{
		int num = Th.Px(20f);
		int num2 = list.ClientSize.Width - 2 * num;
		int num3 = Th.Px(4f) + list.AutoScrollPosition.Y;
		if (num2 < 50)
		{
			return;
		}
		foreach (Control control in list.Controls)
		{
			if (control is Canvas canvas)
			{
				int num4 = ((canvas is Row row) ? row.Place(num2) : canvas.Measure(num2));
				canvas.SetBounds(num, num3, num2, num4);
				num3 += num4 + ((canvas is Row) ? Th.Px(8f) : 0);
				canvas.Invalidate();
			}
		}
		list.AutoScrollMargin = new Size(0, Th.Px(14f));
	}

	private void Changed()
	{
		note = null;
		Arrange();
		Recheck();
	}

	public void SetOn(string id, bool on)
	{
		if (!Busy)
		{
			lock (Pack)
			{
				Pack.SetOn(id, on);
			}
			Changed();
		}
	}

	public void Choose(string id, string cid)
	{
		if (!Busy)
		{
			lock (Pack)
			{
				Pack.Choose(id, cid);
			}
			Changed();
		}
	}

	public void SetFov(string v)
	{
		if (!Busy)
		{
			lock (Pack)
			{
				Pack.SetFov(v);
			}
			Changed();
		}
	}

	public void SetVideo(bool on)
	{
		if (!Busy)
		{
			lock (Pack)
			{
				Pack.LowVideo = on;
			}
			Changed();
		}
	}

	public void PickFolder()
	{
		if (Busy)
		{
			return;
		}
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "Deadlock's folder: the one Steam opens with Manage › Browse local files";
		folderBrowserDialog.ShowNewFolderButton = false;
		if (Citadel != null)
		{
			folderBrowserDialog.SelectedPath = Path.GetFullPath(Path.Combine(Citadel, "..\\.."));
		}
		if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
		{
			string text = Steam.CitadelOf(folderBrowserDialog.SelectedPath, near: true);
			if (text == null)
			{
				string text2 = Steam.Why(folderBrowserDialog.SelectedPath);
				Log.Write("folder picked but not taken: " + folderBrowserDialog.SelectedPath + ": " + text2);
				Say("That isn't Deadlock's folder: " + text2 + ". Pick the folder named Deadlock.", Th.Caution);
			}
			else
			{
				settings.Game = text;
				settings.Save();
				Reload();
			}
		}
	}

	private void Say(string s, Color c)
	{
		note = s;
		noteColor = c;
		foot.Invalidate();
	}

	public RowState StateOf(JObj item, bool isBase)
	{
		Check check = this.check;
		if (check == null || Busy)
		{
			return RowState.None;
		}
		if (item.Bool("app"))
		{
			if (!check.VideoUpdate)
			{
				if (!check.VideoOk)
				{
					return RowState.None;
				}
				return RowState.Installed;
			}
			return RowState.Update;
		}
		if (isBase && item.Str("pak") == null)
		{
			if (!check.GameinfoUpdate)
			{
				if (check.WasGameinfo == null)
				{
					return RowState.None;
				}
				return RowState.Installed;
			}
			return RowState.Update;
		}
		if (!check.R.ByItem.TryGetValue(item.Str("id"), out var value))
		{
			return RowState.None;
		}
		foreach (PakPart update in check.Updates)
		{
			if (value.Contains(check.Owner[update].File))
			{
				return RowState.Update;
			}
		}
		foreach (string item2 in value)
		{
			if (!check.Current.Contains(item2))
			{
				return RowState.None;
			}
		}
		return RowState.Installed;
	}

	public string Status(out Color c)
	{
		c = Th.Muted;
		if (Busy)
		{
			c = Th.Fg;
			if (Total <= 0)
			{
				return "Working…";
			}
			return "Working… " + Th.Bytes(Got) + " of " + Th.Bytes(Total);
		}
		if (Pack == null)
		{
			if (loadError != null)
			{
				c = Th.Caution;
				return "Couldn't load the pack from " + Web.Base.Replace("https://", "") + ": " + loadError;
			}
			return "Checking " + Web.Base.Replace("https://", "") + "…";
		}
		if (tooOld)
		{
			c = Th.Caution;
			return "This app is too old for the current pack. Get the new one from " + Web.Base.Replace("https://", "") + ".";
		}
		if (note != null)
		{
			c = noteColor;
			return note;
		}
		string text = (live ? "" : "  ·  The site can't be reached: this is the last pack that loaded.");
		if (siteNewer)
		{
			text += "  ·  The site has changes: More › Check for updates now.";
		}
		if (Citadel == null)
		{
			c = Th.Caution;
			return "Deadlock's folder wasn't found. Choose it above.";
		}
		if (check == null)
		{
			return "Checking the game folder…";
		}
		if (check.UpToDate)
		{
			c = Th.Ok;
			return "Up to date." + ((check.Kept.Count > 0) ? ("  Kept as yours: " + string.Join(", ", check.Kept.ToArray()) + ".") : "") + text;
		}
		c = Th.Fg;
		if (!check.Pending)
		{
			List<string> list = check.Titles(check.Updates);
			if (check.GameinfoUpdate)
			{
				list.Add("gameinfo.gi");
			}
			if (check.VideoUpdate)
			{
				list.Add("Recommended Video Settings");
			}
			long num = check.DownOf(check.Updates);
			return "Updates available: " + Th.Few(list) + "." + ((num > 0) ? ("  ·  " + Th.Bytes(num)) : "") + text;
		}
		List<string> list2 = check.Titles(check.Installs);
		if (check.VideoOn && check.VideoPending)
		{
			list2.Add("Recommended Video Settings");
		}
		long num2 = check.DownOf(check.Installs);
		string text2 = ((num2 > 0) ? ("  ·  " + Th.Bytes(num2) + " to download") : "") + (check.HasUpdates ? "  ·  Updates are on their rows" : "") + text;
		if (!check.Installed)
		{
			return "Not installed yet." + text2;
		}
		string text3 = ((list2.Count > 0) ? ("To install: " + Th.Few(list2) + ".  ") : "") + ((check.Stale.Count > 0) ? ("To remove: " + Th.Few(check.Stale) + ".  ") : "") + ((check.OldCopies.Count > 0) ? ("Other copies of the pack's mods: " + Th.Few(check.OldCopies) + ".  ") : "");
		if (text3 == "")
		{
			text3 = ((check.Gameinfo != Gi.Ok && check.GameinfoPending) ? "gameinfo.gi changes with your selection." : "Apply saves this selection in the game folder.");
		}
		return text3.TrimEnd(new char[0]) + text2;
	}

	public string Button(out bool can)
	{
		can = false;
		if (Busy)
		{
			return "Working…";
		}
		if (Pack == null)
		{
			can = loadError != null;
			if (!can)
			{
				return "Install";
			}
			return "Try again";
		}
		if (tooOld)
		{
			return "Install";
		}
		if (Citadel == null)
		{
			can = true;
			return "Choose folder";
		}
		if (check == null)
		{
			return "Checking…";
		}
		if (check.UpToDate)
		{
			return "Up to date";
		}
		can = true;
		if (check.Pending)
		{
			if (!check.Installed)
			{
				return "Install";
			}
			return "Apply";
		}
		return "Update all";
	}

	public void ButtonClicked()
	{
		if (Busy)
		{
			return;
		}
		if (Pack == null)
		{
			Reload();
		}
		else if (Citadel == null)
		{
			PickFolder();
		}
		else if (check != null && !check.UpToDate)
		{
			if (check.Pending)
			{
				Start(Plan.Apply(check), "Installed. Start Deadlock.");
			}
			else
			{
				Start(Plan.Update(check, null, gameinfo: false), "Updated. Start Deadlock.");
			}
		}
	}

	public void UpdateRow(JObj item, bool isBase)
	{
		if (!Busy && check != null)
		{
			Start(Plan.Update(check, item.Str("id"), isBase && item.Str("pak") == null), "Updated " + (item.Str("title") ?? item.Str("id")) + ".");
		}
	}

	private static string[] Labelled(Check c, List<string> names)
	{
		List<string> list = new List<string>();
		foreach (string name in names)
		{
			list.Add(c.Who.ContainsKey(name) ? (name + "   (" + c.Who[name] + ")") : name);
		}
		return list.ToArray();
	}

	private void Start(Plan plan, string done)
	{
		if (Steam.Running(Citadel))
		{
			Say("Deadlock is running. Close it, then press the button again.", Th.Caution);
			return;
		}
		Check c = check;
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		foreach (string item in c.Changed)
		{
			if (plan.Only == null || plan.Only.Contains(item))
			{
				list.Add(item);
			}
		}
		foreach (string item2 in c.Foreign)
		{
			if (plan.Only == null || plan.Only.Contains(item2))
			{
				list2.Add(item2);
			}
		}
		if (list.Count > 0)
		{
			switch (MessageBox.Show(this, "These files were changed outside CompLock since it installed them:\n\n    " + string.Join("\n    ", list.ToArray()) + "\n\nYes: replace them with the site's.\nNo: keep mine. CompLock leaves them alone for as long as they stay as they are.", "CompLock", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question))
			{
			case DialogResult.Cancel:
				return;
			case DialogResult.No:
				plan.Keep.AddRange(list);
				break;
			}
		}
		List<string> list3 = new List<string>();
		foreach (string item3 in list2)
		{
			if (c.LookAlike.Contains(item3))
			{
				list3.Add(item3);
			}
		}
		if (list3.Count > 0)
		{
			switch (MessageBox.Show(this, "These look like other copies of mods in the pack (they replace mostly the same game files):\n\n    " + string.Join("\n    ", Labelled(c, list3)) + "\n\nYes: replace them with the pack's.\nNo: keep them too, moved to free numbers. The pack's win where both change a file.\nCancel: change nothing, for example to turn that option off in the pack and keep your own.", "CompLock", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question))
			{
			case DialogResult.Cancel:
				return;
			case DialogResult.Yes:
				foreach (string item4 in list3)
				{
					plan.Replace.Add(item4);
					list2.Remove(item4);
				}
				break;
			}
		}
		if (list2.Count > 0)
		{
			bool flag = false;
			foreach (string item5 in list2)
			{
				if (c.Who.ContainsKey(item5))
				{
					flag = true;
				}
			}
			DialogResult dialogResult = MessageBox.Show(this, "Other mods in addons use file names the pack needs:\n\n    " + string.Join("\n    ", Labelled(c, list2)) + "\n\nThey will be moved to free numbers after the pack's, so they keep working. Where they change the same file as the pack, the pack wins." + (flag ? "\n\nA mod manager knows its mods by file name. After the move it will show the moved ones as unknown, and may show the pack's files under their old names: don't remove or update those entries there. Close the manager first, then let it look at the folder again." : ""), "CompLock", MessageBoxButtons.OKCancel, MessageBoxIcon.Asterisk);
			if (dialogResult != DialogResult.OK)
			{
				return;
			}
		}
		if (plan.Cleanup && c.OldCopies.Count > 0)
		{
			List<string> list4 = new List<string>();
			foreach (string oldCopy in c.OldCopies)
			{
				list4.Add(oldCopy + "   (like " + c.OldOf[oldCopy] + (c.Who.ContainsKey(oldCopy) ? ("; " + c.Who[oldCopy]) : "") + ")");
			}
			switch (MessageBox.Show(this, "These look like other copies of mods in the pack, under other numbers:\n\n    " + string.Join("\n    ", list4.ToArray()) + "\n\nYes: remove them. The pack installs its own.\nNo: keep them. Where two paks change the same file, the lower number wins.\nCancel: change nothing.", "CompLock", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question))
			{
			case DialogResult.Cancel:
				return;
			case DialogResult.Yes:
				plan.Drop.AddRange(c.OldCopies);
				break;
			default:
				plan.Keep.AddRange(c.OldCopies);
				break;
			}
		}
		if (plan.Gameinfo != null && c.PerfPreset != null)
		{
			DialogResult dialogResult2 = MessageBox.Show(this, "gameinfo.gi has " + c.PerfPreset + "'s performance settings in it. This replaces them with the pack's.\n\nTurn that feature off in " + c.PerfPreset + ": it puts its settings back when they are gone, and the pack's would then show as an update again.", "CompLock", MessageBoxButtons.OKCancel, MessageBoxIcon.Asterisk);
			if (dialogResult2 != DialogResult.OK)
			{
				return;
			}
		}
		Busy = true;
		Got = 0L;
		Total = 0L;
		note = null;
		Arrange();
		foot.Invalidate();
		Pack p = Pack;
		Task.Factory.StartNew(() =>
		{
			string fail = null;
			Installer.Result res = null;
			Check after = null;
			try
			{
				lock (p)
				{
					res = Installer.Install(p, c, plan, (long got, long total) =>
					{
						Got = got;
						Total = total;
					});
					after = Installer.Look(p, c.Citadel);
				}
			}
			catch (Exception ex)
			{
				fail = ex.Message;
				Log.Write("install: " + ex);
			}
			Post(() =>
			{
				Busy = false;
				generation++;
				if (fail != null)
				{
					Recheck();
					Arrange();
					Say(fail + (fail.EndsWith(".") ? "" : "."), Th.Caution);
				}
				else
				{
					check = after;
					if (after != null && after.InstalledCode != null)
					{
						baseCode = after.InstalledCode;
					}
					string text = done;
					if (res.Removed.Count > 0)
					{
						text = text + "  Removed: " + string.Join(", ", res.Removed.ToArray()) + ".";
					}
					if (res.Moved.Count > 0)
					{
						text = text + "  Moved: " + string.Join(", ", res.Moved.ToArray()) + ".";
					}
					if (res.Video)
					{
						text += "  Video settings are set.";
					}
					if (res.Named > 0)
					{
						text += "  Grimoire's names for the pack were corrected.";
					}
					if (res.BackedUp)
					{
						text += "  The gameinfo.gi from before is kept as gameinfo.gi.complock-bak.";
					}
					Arrange();
					Say(text, Th.Ok);
				}
			});
		});
	}

	public void ShowMore(Control at, Point where)
	{
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Items.Add("Check for updates now", null, (object param0, EventArgs param1) =>
		{
			if (!Busy)
			{
				Reload();
			}
		});
		contextMenuStrip.Items.Add("Open the addons folder", null, (object param0, EventArgs param1) =>
		{
			if (Citadel != null)
			{
				Open(Path.Combine(Citadel, "addons"));
			}
		}).Enabled = Citadel != null;
		if (Citadel != null && AnyKept())
		{
			contextMenuStrip.Items.Add("Stop keeping my own files", null, (object param0, EventArgs param1) =>
			{
				try
				{
					State state = State.Load(Path.Combine(Citadel, "addons"));
					foreach (string item in new List<string>(state.Files.Keys))
					{
						if (state.Files.Obj(item).Bool("keep"))
						{
							state.Files.Remove(item);
						}
					}
					state.Save(Path.Combine(Citadel, "addons"));
					Recheck();
				}
				catch (Exception ex)
				{
					Say(ex.Message, Th.Caution);
				}
			});
		}
		if (Citadel != null && check != null && new Managers(Citadel).Grimoire)
		{
			contextMenuStrip.Items.Add("Correct the pack's names in Grimoire", null, (object param0, EventArgs param1) =>
			{
				try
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
					int num = Managers.NameInGrimoire(Citadel, new Dictionary<string, string>(), list);
					Say((num > 0) ? "Grimoire's names for the pack were corrected. It shows them when it next looks at the folder." : "Grimoire already has the pack's names.", Th.Ok);
				}
				catch (Exception ex)
				{
					Say(ex.Message, Th.Caution);
				}
			});
		}
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add("Remove CompLock from the game…", null, (object param0, EventArgs param1) =>
		{
			RemoveClicked();
		}).Enabled = Citadel != null && Pack != null && !Busy;
		contextMenuStrip.Items.Add("Open the log", null, (object param0, EventArgs param1) =>
		{
			Open(Path.Combine(Web.DataDir, "log.txt"));
		});
		contextMenuStrip.Show(at, where);
	}

	private bool AnyKept()
	{
		try
		{
			State state = State.Load(Path.Combine(Citadel, "addons"));
			foreach (string key in state.Files.Keys)
			{
				if (state.Files.Obj(key).Bool("keep"))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private void RemoveClicked()
	{
		if (MessageBox.Show(this, "Remove the pack's files from the game folder?\n\nOther mods in addons are left alone.", "CompLock", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
		{
			return;
		}
		try
		{
			Installer.Remove(Pack, Citadel, out var gameinfoRestored);
			Recheck();
			Say(gameinfoRestored ? "Removed. gameinfo.gi is the one from before the pack again." : "Removed. To get the game's own gameinfo.gi back, verify the game files in Steam.", Th.Ok);
		}
		catch (Exception ex)
		{
			Say(ex.Message + ".", Th.Caution);
		}
	}

	public static int Shot(string file, string folder, string code)
	{
		using (MainForm mainForm = new MainForm(folder ?? "", code))
		{
			string environmentVariable = Environment.GetEnvironmentVariable("COMPLOCK_SHOT_H");
			if (!string.IsNullOrEmpty(environmentVariable))
			{
				mainForm.ClientSize = new Size(mainForm.ClientSize.Width, int.Parse(environmentVariable));
			}
			mainForm.StartPosition = FormStartPosition.Manual;
			mainForm.Location = new Point(-4000, 0);
			mainForm.ShowInTaskbar = false;
			mainForm.Show();
			mainForm.Arrange();
			Application.DoEvents();
			string[] array = (Environment.GetEnvironmentVariable("COMPLOCK_SHOT_DO") ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (string text in array)
			{
				bool flag = false;
				if (text == "bottom")
				{
					mainForm.list.AutoScrollPosition = new Point(0, 100000);
					flag = true;
				}
				else if (text == "button")
				{
					mainForm.foot.Press(new Point(-9, -9), redraw: true);
					flag = mainForm.foot.Press(mainForm.foot.ButtonSpot, redraw: false);
				}
				else
				{
					List<Row> list = new List<Row>();
					foreach (Control control3 in mainForm.list.Controls)
					{
						if (control3 is Row row)
						{
							list.Add(row);
							list.AddRange(row.Subs);
						}
					}
					foreach (Row item in list)
					{
						if ("toggle:" + item.Id == text)
						{
							flag = item.Press(new Point(Th.Px(30f), Th.Px(24f)), redraw: true);
						}
						if ("update:" + item.Id == text)
						{
							item.UpdateSpot = new Point(-9, -9);
							item.Press(item.UpdateSpot, redraw: true);
							flag = item.Press(item.UpdateSpot, redraw: false);
						}
					}
				}
				Console.WriteLine(text + ": " + (flag ? "clicked" : "nothing to click"));
				DateTime dateTime = DateTime.Now.AddSeconds(180.0);
				do
				{
					Application.DoEvents();
					Thread.Sleep(20);
				}
				while ((mainForm.Busy || (mainForm.check == null && mainForm.Citadel != null)) && DateTime.Now < dateTime);
			}
			mainForm.Arrange();
			Application.DoEvents();
			using Bitmap bitmap = new Bitmap(mainForm.ClientSize.Width, mainForm.ClientSize.Height);
			Control[] array2 = new Control[3] { mainForm.list, mainForm.foot, mainForm.head };
			foreach (Control control2 in array2)
			{
				using Bitmap bitmap2 = new Bitmap(control2.Width, control2.Height);
				control2.DrawToBitmap(bitmap2, new Rectangle(0, 0, control2.Width, control2.Height));
				using Graphics graphics = Graphics.FromImage(bitmap);
				graphics.DrawImage(bitmap2, control2.Left, control2.Top);
			}
			bitmap.Save(file, ImageFormat.Png);
		}
		return 0;
	}
}
