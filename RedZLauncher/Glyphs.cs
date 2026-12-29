using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RedZLauncher;

internal static class Glyphs
{
	public static void Close(Graphics g, RectangleF r, Color c)
	{
		float num = 5f;
		float num2 = r.X + r.Width / 2f;
		float num3 = r.Y + r.Height / 2f;
		using Pen pen = new Pen(c, 1.3f);
		g.DrawLine(pen, num2 - num, num3 - num, num2 + num, num3 + num);
		g.DrawLine(pen, num2 - num, num3 + num, num2 + num, num3 - num);
	}

	public static void Minimize(Graphics g, RectangleF r, Color c)
	{
		float num = r.X + r.Width / 2f;
		float num2 = r.Y + r.Height / 2f;
		using Pen pen = new Pen(c, 1.3f);
		g.DrawLine(pen, num - 6f, num2, num + 6f, num2);
	}

	public static Action<Graphics, RectangleF, Color> Speaker(Func<bool> on)
	{
		return (Graphics g, RectangleF r, Color c) =>
		{
			float num = r.X + r.Width / 2f - 3f;
			float num2 = r.Y + r.Height / 2f;
			using (SolidBrush brush = new SolidBrush(c))
			{
				g.FillPolygon(brush, new PointF[6]
				{
					new PointF(num - 6f, num2 - 3f),
					new PointF(num - 3f, num2 - 3f),
					new PointF(num + 2f, num2 - 7f),
					new PointF(num + 2f, num2 + 7f),
					new PointF(num - 3f, num2 + 3f),
					new PointF(num - 6f, num2 + 3f)
				});
			}
			using Pen pen = new Pen(c, 1.2f);
			if (on())
			{
				g.DrawArc(pen, num + 1f, num2 - 4f, 6f, 8f, -60f, 120f);
				g.DrawArc(pen, num + 1f, num2 - 7f, 10f, 14f, -60f, 120f);
			}
			else
			{
				g.DrawLine(pen, num + 5f, num2 - 3f, num + 11f, num2 + 3f);
				g.DrawLine(pen, num + 5f, num2 + 3f, num + 11f, num2 - 3f);
			}
		};
	}

	public static void YouTube(Graphics g, RectangleF r, Color c)
	{
		RectangleF r2 = new RectangleF(r.X, r.Y + r.Height * 0.15f, r.Width, r.Height * 0.7f);
		using (GraphicsPath path = Theme.Round(r2, r2.Height * 0.28f))
		{
			using Pen pen = new Pen(c, 1.3f);
			g.DrawPath(pen, path);
		}
		float num = r2.X + r2.Width / 2f;
		float num2 = r2.Y + r2.Height / 2f;
		float num3 = r2.Height * 0.42f;
		using SolidBrush brush = new SolidBrush(c);
		g.FillPolygon(brush, new PointF[3]
		{
			new PointF(num - num3 * 0.4f, num2 - num3 / 2f),
			new PointF(num - num3 * 0.4f, num2 + num3 / 2f),
			new PointF(num + num3 * 0.6f, num2)
		});
	}

	public static void RuTube(Graphics g, RectangleF r, Color c)
	{
		using (GraphicsPath path = Theme.Round(r, r.Width * 0.22f))
		{
			using Pen pen = new Pen(c, 1.3f);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", r.Height * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel);
		using SolidBrush brush = new SolidBrush(c);
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = StringAlignment.Center;
		stringFormat.LineAlignment = StringAlignment.Center;
		using StringFormat format = stringFormat;
		g.DrawString("R", font, brush, new RectangleF(r.X, r.Y + 0.5f, r.Width, r.Height), format);
	}

	public static void VK(Graphics g, RectangleF r, Color c)
	{
		using (GraphicsPath path = Theme.Round(r, r.Width * 0.22f))
		{
			using Pen pen = new Pen(c, 1.3f);
			g.DrawPath(pen, path);
		}
		using Font font = new Font("Segoe UI", r.Height * 0.5f, FontStyle.Bold, GraphicsUnit.Pixel);
		using SolidBrush brush = new SolidBrush(c);
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = StringAlignment.Center;
		stringFormat.LineAlignment = StringAlignment.Center;
		using StringFormat format = stringFormat;
		g.DrawString("VK", font, brush, new RectangleF(r.X - 2f, r.Y + 0.5f, r.Width + 4f, r.Height), format);
	}

	public static void Discord(Graphics g, RectangleF r, Color c)
	{
		RectangleF r2 = new RectangleF(r.X, r.Y + r.Height * 0.18f, r.Width, r.Height * 0.66f);
		using (GraphicsPath path = Theme.Round(r2, r2.Height * 0.4f))
		{
			using Pen pen = new Pen(c, 1.3f);
			g.DrawPath(pen, path);
		}
		using SolidBrush brush = new SolidBrush(c);
		float num = r.Width * 0.16f;
		g.FillEllipse(brush, r2.X + r2.Width * 0.3f - num / 2f, r2.Y + r2.Height * 0.45f - num / 2f, num, num);
		g.FillEllipse(brush, r2.X + r2.Width * 0.7f - num / 2f, r2.Y + r2.Height * 0.45f - num / 2f, num, num);
	}
}
