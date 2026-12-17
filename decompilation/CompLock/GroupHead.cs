using System.Drawing;

namespace CompLock;

internal sealed class GroupHead : Canvas
{
	private readonly string title;

	public GroupHead(string title)
	{
		this.title = title;
	}

	protected override int Draw(Graphics g, int w, bool paint)
	{
		int num = Th.Px(14f);
		Th.Text(g, paint, title.ToUpperInvariant(), Th.Caps, Th.Fg, Th.Px(2f), num);
		return num + Th.Px(22f);
	}
}
