using System;
using System.Drawing;

namespace CompLock;

internal sealed class Foot : Canvas
{
	private readonly MainForm host;

	public Point ButtonSpot;

	public Foot(MainForm host)
	{
		this.host = host;
		BackColor = Th.Panel;
	}

	protected override int Draw(Graphics g, int w, bool paint)
	{
		int num = Th.Px(20f);
		int num2 = Th.Px(14f);
		if (paint)
		{
			using Pen pen = new Pen(Th.Line);
			g.DrawLine(pen, 0, 0, w, 0);
		}
		if (paint && host.Busy && host.Total > 0)
		{
			using SolidBrush brush = new SolidBrush(Th.Accent);
			g.FillRectangle(brush, 0, 0, (int)((double)w * Math.Min(1.0, (double)host.Got / (double)host.Total)), Th.Px(3f));
		}
		string s = host.Status(out var c);
		Size size = Th.Measure(g, "More", Th.Body);
		Th.Tail(g, paint, s, Th.Body, c, new Rectangle(num, num2, w - 2 * num - size.Width - Th.Px(16f), Th.Px(20f)));
		Th.Text(g, paint, "More", Th.Body, Th.Accent, w - num - size.Width, num2);
		Rectangle more = default;
		ref Rectangle reference = ref more;
		reference = new Rectangle(w - num - size.Width - Th.Px(6f), num2 - Th.Px(4f), size.Width + Th.Px(12f), size.Height + Th.Px(8f));
		Hot(more, paint, () =>
		{
			host.ShowMore(this, new Point(more.Left, more.Bottom));
		});
		num2 += Th.Px(30f);
		int num3 = Th.Px(170f);
		int num4 = Th.Px(44f);
		Rectangle rectangle = new Rectangle(w - num - num3, num2, num3, num4);
		string text = host.Button(out var can);
		bool flag = text == "Update all";
		if (paint)
		{
			Rectangle r = rectangle;
			int rad = Th.Px(8f);
			Color fill;
			if (can)
			{
				fill = (flag ? Th.Update : Th.Accent);
			}
			else
			{
				fill = Th.Panel2;
			}
			Th.Box(g, r, rad, fill, can ? Color.Empty : Th.Line);
		}
		Size size2 = Th.Measure(g, text, Th.Bold);
		bool paint2 = paint;
		Font bold = Th.Bold;
		Color c2;
		if (can)
		{
			c2 = (flag ? Th.UpdateInk : Th.AccentInk);
		}
		else
		{
			c2 = Th.Muted;
		}
		Th.Text(g, paint2, text, bold, c2, rectangle.X + (num3 - size2.Width) / 2, rectangle.Y + (num4 - size2.Height) / 2);
		if (can)
		{
			Hot(rectangle, paint, () =>
			{
				host.ButtonClicked();
			});
		}
		if (paint)
		{
			ButtonSpot = new Point(rectangle.X + num3 / 2, rectangle.Y + num4 / 2);
		}
		if (host.Pack != null)
		{
			double[] array = host.Pack.Estimate();
			Th.Text(g, paint, "ESTIMATED FPS GAIN", Th.Caps, Th.Muted, num, num2);
			int num5 = num;
			int num6 = num2 + Th.Px(14f);
			string[][] array2 = new string[2][]
			{
				new string[2]
				{
					Pack.Signed(array[0]),
					"avg"
				},
				new string[2]
				{
					Pack.Signed(array[1]),
					"1% low"
				}
			};
			foreach (string[] array3 in array2)
			{
				Th.Text(g, paint, array3[0], Th.Big, Th.Tone(array3[0]), num5, num6);
				num5 += Th.Measure(g, array3[0], Th.Big).Width + Th.Px(5f);
				Th.Text(g, paint, array3[1], Th.Small, Th.Muted, num5, num6 + Th.Px(11f));
				num5 += Th.Measure(g, array3[1], Th.Small).Width + Th.Px(18f);
			}
		}
		return num2 + num4 + Th.Px(16f);
	}
}
