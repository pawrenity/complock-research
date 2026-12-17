using System.Drawing;
using System.IO;

namespace CompLock;

internal sealed class Head : Canvas
{
	private readonly MainForm host;

	public Head(MainForm host)
	{
		this.host = host;
	}

	protected override int Draw(Graphics g, int w, bool paint)
	{
		int num = Th.Px(20f);
		int num2 = Th.Px(14f);
		Th.Text(g, paint, "CompLock", Th.Title, Th.Fg, num, num2);
		int num3 = Th.Measure(g, "CompLock", Th.Title).Width;
		string s = "By jcStani  ·  23 Nov 2026";
		Th.Text(g, paint, s, Th.Body, Th.Muted, num + num3 + Th.Px(12f), num2 + Th.Px(11f));
		string s2 = Web.Base.Replace("https://", "");
		Size size = Th.Measure(g, s2, Th.Body);
		Th.Text(g, paint, s2, Th.Body, Th.Accent, w - num - size.Width, num2 + Th.Px(11f));
		Hot(new Rectangle(w - num - size.Width, num2 + Th.Px(6f), size.Width, size.Height + Th.Px(8f)), paint, () =>
		{
			MainForm.Open(Web.Base + "/");
		});
		num2 += Th.Px(44f);
		Th.Text(g, paint, "GAME FOLDER", Th.Caps, Th.Muted, num, num2 + Th.Px(3f));
		int num4 = num + Th.Measure(g, "GAME FOLDER", Th.Caps).Width + Th.Px(12f);
		string s3 = ((host.Citadel != null) ? "Change" : "Choose");
		Size size2 = Th.Measure(g, s3, Th.Body);
		string s4 = ((host.Citadel != null) ? Path.GetFullPath(Path.Combine(host.Citadel, "..\\..")) : "Not found. Pick the folder Steam opens with Manage › Browse local files.");
		Th.Clip(g, paint, s4, Th.Body, (host.Citadel != null) ? Th.Fg : Th.Caution, new Rectangle(num4, num2, w - num - size2.Width - Th.Px(16f) - num4, Th.Px(20f)));
		Th.Text(g, paint, s3, Th.Body, Th.Accent, w - num - size2.Width, num2);
		Hot(new Rectangle(w - num - size2.Width - Th.Px(6f), num2 - Th.Px(4f), size2.Width + Th.Px(12f), size2.Height + Th.Px(8f)), paint, () =>
		{
			host.PickFolder();
		});
		if (paint)
		{
			using Pen pen = new Pen(Th.Line);
			g.DrawLine(pen, 0, Height - 1, w, Height - 1);
		}
		return Th.Px(96f);
	}
}
