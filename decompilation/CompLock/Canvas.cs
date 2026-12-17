using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CompLock;

internal class Canvas : Control
{
	private struct Hit
	{
		public Rectangle R;

		public Action Do;
	}

	private readonly List<Hit> hits = new List<Hit>();

	public Canvas()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		SetStyle(ControlStyles.Selectable, value: false);
		BackColor = Th.Bg;
	}

	protected void Hot(Rectangle r, bool paint, Action a)
	{
		if (paint)
		{
			Hit item = default;
			item.R = r;
			item.Do = a;
			hits.Add(item);
		}
	}

	protected virtual int Draw(Graphics g, int w, bool paint)
	{
		return 0;
	}

	public int Measure(int w)
	{
		using Graphics g = CreateGraphics();
		return Draw(g, w, paint: false);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		hits.Clear();
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		e.Graphics.Clear(BackColor);
		Draw(e.Graphics, Width, paint: true);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		bool flag = false;
		foreach (Hit hit in hits)
		{
			if (hit.R.Contains(e.Location))
			{
				flag = true;
			}
		}
		Cursor = (flag ? Cursors.Hand : Cursors.Default);
		base.OnMouseMove(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			Press(e.Location, redraw: false);
		}
		base.OnMouseDown(e);
	}

	public bool Press(Point at, bool redraw)
	{
		if (redraw)
		{
			using Graphics g = CreateGraphics();
			hits.Clear();
			Draw(g, Width, paint: true);
		}
		Hit[] array = hits.ToArray();
		for (int num = array.Length - 1; num >= 0; num--)
		{
			if (array[num].R.Contains(at))
			{
				array[num].Do();
				return true;
			}
		}
		return false;
	}
}
