using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace CompLock;

internal static class Th
{
	private const TextFormatFlags TF = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

	public static readonly Color Bg = Color.FromArgb(14, 14, 14);

	public static readonly Color Panel = Color.FromArgb(23, 23, 23);

	public static readonly Color Panel2 = Color.FromArgb(36, 36, 36);

	public static readonly Color Line = Color.FromArgb(44, 44, 44);

	public static readonly Color Fg = Color.FromArgb(245, 245, 245);

	public static readonly Color Muted = Color.FromArgb(163, 163, 163);

	public static readonly Color Accent = Color.FromArgb(217, 164, 65);

	public static readonly Color AccentInk = Color.FromArgb(21, 18, 10);

	public static readonly Color Knob = Color.FromArgb(250, 250, 250);

	public static readonly Color Track = Color.FromArgb(56, 56, 56);

	public static readonly Color LineOn = Color.FromArgb(64, 64, 64);

	public static readonly Color Ok = Color.FromArgb(74, 222, 128);

	public static readonly Color Caution = Color.FromArgb(248, 113, 113);

	public static readonly Color Good = Color.FromArgb(34, 197, 94);

	public static readonly Color Update = Color.FromArgb(217, 164, 65);

	public static readonly Color UpdateInk = Color.FromArgb(21, 18, 10);

	public static readonly Color UpdateTint = Color.FromArgb(43, 36, 19);

	public static float S = 1f;

	public static Font Body;

	public static Font Small;

	public static Font Bold;

	public static Font Big;

	public static Font Title;

	public static Font Caps;

	public static Font Button;

	public static void Init(float dpi)
	{
		S = dpi / 96f;
		Body = new Font("Segoe UI", 9.5f);
		Small = new Font("Segoe UI", 8.25f);
		Bold = new Font("Segoe UI", 10.5f, FontStyle.Bold);
		Big = new Font("Segoe UI", 15f, FontStyle.Bold);
		Title = new Font("Segoe UI", 17f, FontStyle.Bold);
		Caps = new Font("Segoe UI Semibold", 7.75f);
		Button = new Font("Segoe UI", 9f, FontStyle.Bold);
	}

	public static int Px(float v)
	{
		return (int)Math.Round(v * S);
	}

	public static Size Measure(Graphics g, string s, Font f)
	{
		return TextRenderer.MeasureText(g, s, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
	}

	public static Size Measure(Graphics g, string s, Font f, int width)
	{
		return TextRenderer.MeasureText(g, s, f, new Size(width, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
	}

	public static void Text(Graphics g, bool paint, string s, Font f, Color c, int x, int y)
	{
		if (paint)
		{
			TextRenderer.DrawText(g, s, f, new Point(x, y), c, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
		}
	}

	public static void Wrap(Graphics g, bool paint, string s, Font f, Color c, Rectangle r)
	{
		if (paint)
		{
			TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}

	public static void Clip(Graphics g, bool paint, string s, Font f, Color c, Rectangle r)
	{
		if (paint)
		{
			TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPrefix | TextFormatFlags.PathEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
	}

	public static void Tail(Graphics g, bool paint, string s, Font f, Color c, Rectangle r)
	{
		if (paint)
		{
			TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
	}

	public static string Few(List<string> l)
	{
		if (l.Count > 2)
		{
			return l[0] + ", " + l[1] + " and " + (l.Count - 2) + " more";
		}
		return string.Join(", ", l.ToArray());
	}

	public static GraphicsPath Round(Rectangle r, int rad)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = Math.Max(1, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void Box(Graphics g, Rectangle r, int rad, Color fill, Color border)
	{
		using GraphicsPath path = Round(r, rad);
		if (fill != Color.Empty)
		{
			using SolidBrush brush = new SolidBrush(fill);
			g.FillPath(brush, path);
		}
		if (border != Color.Empty)
		{
			using (Pen pen = new Pen(border, Math.Max(1f, S)))
			{
				g.DrawPath(pen, path);
				return;
			}
		}
	}

	public static void Toggle(Graphics g, Rectangle r, bool on)
	{
		Box(g, r, r.Height / 2, on ? Good : Track, Color.Empty);
		int num = r.Height - Px(6f);
		using SolidBrush brush = new SolidBrush(on ? Knob : Muted);
		g.FillEllipse(brush, on ? (r.Right - num - Px(3f)) : (r.X + Px(3f)), r.Y + Px(3f), num, num);
	}

	public static string Bytes(long n)
	{
		if (n >= 1048576)
		{
			double num = (double)n / 1048576.0;
			return num.ToString((num < 10.0) ? "0.0" : "0", CultureInfo.InvariantCulture) + " MB";
		}
		if (n >= 1024)
		{
			double num2 = (double)n / 1024.0;
			return num2.ToString((num2 < 10.0) ? "0.0" : "0", CultureInfo.InvariantCulture) + " KB";
		}
		return n + " B";
	}

	public static Color Tone(string v)
	{
		if (v == null || !v.StartsWith("+"))
		{
			if (v == null || (!v.StartsWith("−") && !v.StartsWith("-")))
			{
				return Muted;
			}
			return Caution;
		}
		return Ok;
	}
}
