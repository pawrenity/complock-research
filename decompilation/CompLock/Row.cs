using System;
using System.Collections.Generic;
using System.Drawing;

namespace CompLock;

internal sealed class Row : Canvas
{
	private readonly MainForm host;

	private readonly JObj item;

	private readonly bool isBase;

	public Point UpdateSpot;

	public readonly List<Row> Subs = new List<Row>();

	public string SubLabel;

	private bool sub;

	public string Id => item.Str("id");

	public Row(MainForm host, JObj item, bool isBase)
	{
		this.host = host;
		this.item = item;
		this.isBase = isBase;
	}

	public void Add(Row r)
	{
		r.sub = true;
		r.BackColor = Th.Panel;
		Subs.Add(r);
		Controls.Add(r);
	}

	public int Place(int w)
	{
		int num = Measure(w);
		if (Subs.Count == 0)
		{
			return num;
		}
		int num2 = Th.Px(14f);
		int num3 = num;
		foreach (Row sub in Subs)
		{
			int num4 = sub.Measure(w - 2 * num2);
			sub.SetBounds(num2, num3, w - 2 * num2, num4);
			sub.Invalidate();
			num3 += num4 + Th.Px(6f);
		}
		return num3 - Th.Px(6f) + num2;
	}

	protected override int Draw(Graphics g, int w, bool paint)
	{
		Pack pack = host.Pack;
		string id = item.Str("id");
		bool app = item.Bool("app");
		bool flag = isBase || (app ? pack.LowVideo : (pack.IsOn(id) || pack.Included(item)));
		List<JObj> list = Pack.Choices(item);
		JObj jObj = (flag ? pack.Chosen(item) : null);
		int num = Th.Px(sub ? 11 : 14);
		int num2 = Th.Px(38f);
		int num3 = Th.Px(20f);
		int num4 = num + num2 + Th.Px(12f);
		int num5 = w - num;
		int num6 = num;
		if (paint)
		{
			Th.Box(g, new Rectangle(0, 0, w - 1, Height - 1), Th.Px(sub ? 8 : 10), sub ? Th.Bg : Th.Panel, (flag && !isBase) ? Th.LineOn : Th.Line);
		}
		Rectangle r = new Rectangle(num, num6 + Th.Px(1f), num2, num3);
		if (paint && !isBase)
		{
			Th.Toggle(g, r, flag);
		}
		if (paint && isBase)
		{
			Rectangle rect = new Rectangle(num + Th.Px(9f), num6 + Th.Px(1f), num3, num3);
			using Pen pen = new Pen(Th.Good, Th.Px(2f));
			g.DrawEllipse(pen, rect);
			g.DrawLines(pen, new Point[3]
			{
				new Point(rect.X + Th.Px(5f), rect.Y + Th.Px(10f)),
				new Point(rect.X + Th.Px(9f), rect.Y + Th.Px(14f)),
				new Point(rect.X + Th.Px(15f), rect.Y + Th.Px(6f))
			});
		}
		JObj jObj2 = ((!isBase && jObj != null && (jObj.Str("avg") != null || jObj.Str("low") != null)) ? jObj : item);
		int num7 = num5;
		string[][] array = new string[2][]
		{
			new string[2] { "low", "1% low" },
			new string[2] { "avg", "avg" }
		};
		foreach (string[] array2 in array)
		{
			string text = jObj2.Str(array2[0]);
			if (text != null)
			{
				int num8 = Th.Measure(g, array2[1], Th.Small).Width;
				int num9 = Th.Measure(g, text, Th.Bold).Width;
				num7 -= num8;
				Th.Text(g, paint, array2[1], Th.Small, Th.Muted, num7, num6 + Th.Px(4f));
				num7 -= num9 + Th.Px(4f);
				Th.Text(g, paint, text, Th.Bold, flag ? Th.Tone(text) : Th.Muted, num7, num6);
				num7 -= Th.Px(14f);
			}
		}
		string s = item.Str("title") ?? id;
		Size size = Th.Measure(g, s, Th.Bold);
		Th.Text(g, paint, s, Th.Bold, flag ? Th.Fg : Th.Muted, num4, num6);
		if (!isBase)
		{
			Hot(new Rectangle(0, 0, Math.Max(num4 + size.Width, r.Right) + num, num6 + size.Height + Th.Px(6f)), paint, () =>
			{
				if (app)
				{
					host.SetVideo(!pack.LowVideo);
				}
				else
				{
					host.SetOn(id, !pack.IsOn(id));
				}
			});
		}
		int num10 = num4 + size.Width + Th.Px(10f);
		JObj jObj3 = item.Obj("updated");
		if (jObj3 != null && jObj3.Str("text") != null)
		{
			string s2 = ("Updated " + jObj3.Str("text")).ToUpperInvariant();
			Size size2 = Th.Measure(g, s2, Th.Caps);
			bool flag2 = jObj3.Bool("new");
			int num11 = (flag2 ? (size2.Width + Th.Px(24f)) : size2.Width);
			if (num10 + num11 < num7)
			{
				Rectangle r2 = new Rectangle(num10, num6 + Th.Px(1f), num11, size2.Height + Th.Px(6f));
				if (flag2)
				{
					if (paint)
					{
						Th.Box(g, r2, r2.Height / 2, Th.UpdateTint, Color.Empty);
						using SolidBrush brush = new SolidBrush(Th.Update);
						g.FillEllipse(brush, r2.X + Th.Px(8f), r2.Y + (r2.Height - Th.Px(6f)) / 2, Th.Px(6f), Th.Px(6f));
					}
					Th.Text(g, paint, s2, Th.Caps, Th.Update, r2.X + Th.Px(18f), r2.Y + Th.Px(3f));
				}
				else
				{
					Th.Text(g, paint, s2, Th.Caps, Th.Muted, r2.X, r2.Y + Th.Px(3f));
				}
				string href = jObj3.Str("href");
				if (href != null)
				{
					Hot(r2, paint, () =>
					{
						MainForm.Open(Web.Base + href);
					});
				}
				num10 += num11 + Th.Px(10f);
			}
		}
		string text2 = item.Str("by");
		if (text2 != null && num10 + Th.Measure(g, text2, Th.Small).Width < num7)
		{
			Th.Text(g, paint, text2, Th.Small, Th.Muted, num10, num6 + Th.Px(4f));
		}
		num6 += size.Height + Th.Px(4f);
		RowState rowState = host.StateOf(item, isBase);
		int num12 = 0;
		int val = num6;
		switch (rowState)
		{
		case RowState.Update:
		{
			int num13 = Th.Px(84f);
			int num14 = Th.Px(26f);
			Rectangle r3 = new Rectangle(num5 - num13, num6 + Th.Px(1f), num13, num14);
			if (paint)
			{
				Th.Box(g, r3, Th.Px(6f), Th.Update, Color.Empty);
			}
			Size size4 = Th.Measure(g, "Update", Th.Button);
			Th.Text(g, paint, "Update", Th.Button, Th.UpdateInk, r3.X + (num13 - size4.Width) / 2, r3.Y + (num14 - size4.Height) / 2);
			Hot(r3, paint, () =>
			{
				host.UpdateRow(item, isBase);
			});
			if (paint)
			{
				UpdateSpot = new Point(r3.X + num13 / 2, r3.Y + num14 / 2);
			}
			num12 = num13 + Th.Px(14f);
			val = r3.Bottom + Th.Px(4f);
			break;
		}
		case RowState.Installed:
		{
			Size size3 = Th.Measure(g, "Installed", Th.Small);
			Th.Text(g, paint, "Installed", Th.Small, Th.Ok, num5 - size3.Width, num6 + Th.Px(2f));
			num12 = size3.Width + Th.Px(14f);
			break;
		}
		}
		int num15 = num5 - num4 - num12;
		string text3 = ((pack.Included(item) && !pack.IsOn(id)) ? ("Part of " + pack.Option(item.Str("included")).Str("title") + ".") : item.Str("text"));
		if (!string.IsNullOrEmpty(text3))
		{
			int num16 = Th.Measure(g, text3, Th.Body, num15).Height;
			Th.Wrap(g, paint, text3, Th.Body, Th.Muted, new Rectangle(num4, num6, num15, num16));
			num6 += num16 + Th.Px(4f);
		}
		string text4 = jObj?.Str("warn") ?? item.Str("warn");
		if (!string.IsNullOrEmpty(text4))
		{
			int num17 = Th.Measure(g, text4, Th.Small, num15).Height;
			Th.Wrap(g, paint, text4, Th.Small, Th.Caution, new Rectangle(num4, num6, num15, num17));
			num6 += num17 + Th.Px(4f);
		}
		num6 = Math.Max(num6, val);
		num15 = num5 - num4;
		if (list.Count > 0)
		{
			num6 += Th.Px(4f);
			string text5 = item.Str("choice_label");
			int num18 = num4;
			int num19 = Th.Px(28f);
			if (text5 != null)
			{
				Th.Text(g, paint, text5.ToUpperInvariant(), Th.Caps, Th.Muted, num18, num6 + Th.Px(8f));
				num18 += Th.Measure(g, text5.ToUpperInvariant(), Th.Caps).Width + Th.Px(12f);
			}
			int num20 = num18;
			foreach (JObj item in list)
			{
				string s3 = item.Str("title") ?? item.Str("id");
				string cid = item.Str("id");
				int num21 = Th.Measure(g, s3, Th.Body).Width + Th.Px(24f);
				if (num18 + num21 > num5 && num18 > num20)
				{
					num18 = num20;
					num6 += num19 + Th.Px(6f);
				}
				Rectangle r4 = new Rectangle(num18, num6, num21, num19);
				bool flag3 = flag && jObj != null && jObj.Str("id") == cid;
				if (paint)
				{
					Th.Box(g, r4, Th.Px(6f), flag3 ? Th.Panel2 : Color.Empty, flag3 ? Th.Accent : Th.Line);
				}
				Th.Text(g, paint, s3, Th.Body, flag3 ? Th.Fg : Th.Muted, r4.X + Th.Px(12f), r4.Y + (num19 - Th.Measure(g, s3, Th.Body).Height) / 2);
				Hot(r4, paint, () =>
				{
					host.Choose(id, cid);
				});
				num18 += num21 + Th.Px(8f);
			}
			num6 += num19 + Th.Px(4f);
			string text6 = jObj?.Str("text");
			if (!string.IsNullOrEmpty(text6))
			{
				int num22 = Th.Measure(g, text6, Th.Small, num15).Height;
				Th.Wrap(g, paint, text6, Th.Small, Th.Muted, new Rectangle(num4, num6 + Th.Px(2f), num15, num22));
				num6 += num22 + Th.Px(6f);
			}
		}
		if (this.item.Obj("fov") != null && pack.Fov != null)
		{
			num6 += Th.Px(4f);
			string text7 = pack.FovValue();
			int i2 = pack.FovValues.IndexOf(text7);
			int num23 = Th.Px(28f);
			int num24 = Th.Px(30f);
			int num25 = Th.Px(150f);
			Th.Text(g, paint, "FIELD OF VIEW", Th.Caps, Th.Muted, num4, num6 + Th.Px(8f));
			int num26 = num4 + Th.Measure(g, "FIELD OF VIEW", Th.Caps).Width + Th.Px(12f);
			Rectangle r5 = new Rectangle(num26, num6, num24, num23);
			Rectangle r6 = new Rectangle(num26 + num24 + Th.Px(6f), num6, num25, num23);
			Rectangle r7 = new Rectangle(r6.Right + Th.Px(6f), num6, num24, num23);
			if (paint)
			{
				Th.Box(g, r5, Th.Px(6f), Color.Empty, Th.Line);
				Th.Box(g, r7, Th.Px(6f), Color.Empty, Th.Line);
				Th.Box(g, r6, Th.Px(6f), Th.Panel2, Th.Line);
				using (Pen pen2 = new Pen((i2 > 0) ? Th.Fg : Th.Line, Th.Px(2f)))
				{
					g.DrawLines(pen2, new Point[3]
					{
						new Point(r5.X + num24 / 2 + Th.Px(3f), r5.Y + Th.Px(8f)),
						new Point(r5.X + num24 / 2 - Th.Px(3f), r5.Y + num23 / 2),
						new Point(r5.X + num24 / 2 + Th.Px(3f), r5.Bottom - Th.Px(8f))
					});
				}
				using Pen pen3 = new Pen((i2 < pack.FovValues.Count - 1) ? Th.Fg : Th.Line, Th.Px(2f));
				g.DrawLines(pen3, new Point[3]
				{
					new Point(r7.X + num24 / 2 - Th.Px(3f), r7.Y + Th.Px(8f)),
					new Point(r7.X + num24 / 2 + Th.Px(3f), r7.Y + num23 / 2),
					new Point(r7.X + num24 / 2 - Th.Px(3f), r7.Bottom - Th.Px(8f))
				});
			}
			string s4;
			if (text7 == "0")
			{
				s4 = "Stock (your screen's)";
			}
			else
			{
				s4 = ((text7 == pack.FovDefault) ? (text7 + "  (CompLock's)") : text7);
			}
			Size size5 = Th.Measure(g, s4, Th.Body);
			Th.Text(g, paint, s4, Th.Body, Th.Fg, r6.X + (num25 - size5.Width) / 2, r6.Y + (num23 - size5.Height) / 2);
			if (i2 > 0)
			{
				Hot(r5, paint, () =>
				{
					host.SetFov(pack.FovValues[i2 - 1]);
				});
			}
			if (i2 >= 0 && i2 < pack.FovValues.Count - 1)
			{
				Hot(r7, paint, () =>
				{
					host.SetFov(pack.FovValues[i2 + 1]);
				});
			}
			num6 += num23 + Th.Px(2f);
		}
		if (Subs.Count > 0)
		{
			string text8 = (SubLabel ?? "").ToUpperInvariant();
			num6 += Th.Px(10f);
			Th.Text(g, paint, text8, Th.Caps, Th.Muted, num + Th.Px(2f), num6);
			return num6 + Th.Measure(g, (text8.Length > 0) ? text8 : "X", Th.Caps).Height + Th.Px(8f);
		}
		return num6 + num - Th.Px(2f);
	}
}
