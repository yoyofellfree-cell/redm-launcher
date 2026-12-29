using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RedZLauncher;

internal class ButtonWidget : Widget
{
	public Func<string> Text;

	public BtnStyle Style;

	public Font Font;

	public Action<Graphics, RectangleF, Color> Glyph;

	public StringAlignment Align = StringAlignment.Center;

	public ButtonWidget(float x, float y, float w, float h, string text, BtnStyle style, Action click)
		: base(x, y, w, h)
	{
		Func<string> text2 = () => text;
		Text = text2;
		Style = style;
		OnClick = click;
		Font = ((style == BtnStyle.Primary) ? Theme.DisplayFont(30f) : Theme.DisplayFont(17f));
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		RectangleF bounds = Bounds;
		if (Pressed)
		{
			bounds.Offset(0f, 1f);
		}
		float hover = Hover;
		Color c;
		switch (Style)
		{
		case BtnStyle.Primary:
		{
			using (GraphicsPath path3 = Theme.Round(bounds, 3f))
			{
				using (SolidBrush brush4 = new SolidBrush(Theme.A(Theme.Lerp(Theme.White, Color.FromArgb(10, 10, 10), hover), alpha)))
				{
					g.FillPath(brush4, path3);
				}
				using Pen pen3 = new Pen(Theme.A(Theme.White, alpha), 1.5f);
				g.DrawPath(pen3, path3);
			}
			c = Theme.Lerp(Theme.Black, Theme.White, hover);
			break;
		}
		case BtnStyle.Outline:
		{
			using (GraphicsPath path = Theme.Round(bounds, 3f))
			{
				using (SolidBrush brush2 = new SolidBrush(Theme.A(Theme.White, (int)(10f + 26f * hover), alpha)))
				{
					g.FillPath(brush2, path);
				}
				using Pen pen = new Pen(Theme.A(Theme.White, (int)(80f + 175f * hover), alpha), 1f);
				g.DrawPath(pen, path);
			}
			c = Theme.Lerp(Theme.Dim, Theme.White, 0.55f + 0.45f * hover);
			break;
		}
		case BtnStyle.Pill:
		{
			using (GraphicsPath path2 = Theme.Round(bounds, bounds.Height / 2f))
			{
				using (SolidBrush brush3 = new SolidBrush(Theme.A(Theme.White, (int)(255f * hover), alpha)))
				{
					g.FillPath(brush3, path2);
				}
				using Pen pen2 = new Pen(Theme.A(Theme.White, (int)(90f + 165f * hover), alpha), 1f);
				g.DrawPath(pen2, path2);
			}
			c = Theme.Lerp(Theme.White, Theme.Black, hover);
			break;
		}
		case BtnStyle.Icon:
		{
			using (SolidBrush brush = new SolidBrush(Theme.A(Theme.White, (int)(30f * hover), alpha)))
			{
				g.FillRectangle(brush, bounds);
			}
			c = Theme.Lerp(Theme.Dim, Theme.White, hover);
			break;
		}
		default:
			c = Theme.Lerp(Theme.Dim, Theme.White, hover);
			break;
		}
		c = Theme.A(c, alpha);
		string text = Text();
		if (Glyph != null && string.IsNullOrEmpty(text))
		{
			Glyph(g, bounds, c);
			return;
		}
		float num = 0f;
		if (Glyph != null)
		{
			float num2 = bounds.Height * 0.46f;
			RectangleF arg = new RectangleF(bounds.X + bounds.Height * 0.38f, bounds.Y + (bounds.Height - num2) / 2f, num2, num2);
			Glyph(g, arg, c);
			num = num2 + bounds.Height * 0.25f;
		}
		using (SolidBrush brush5 = new SolidBrush(c))
		{
			StringFormat stringFormat = new StringFormat();
			stringFormat.Alignment = Align;
			stringFormat.LineAlignment = StringAlignment.Center;
			stringFormat.Trimming = StringTrimming.EllipsisCharacter;
			stringFormat.FormatFlags = StringFormatFlags.NoWrap;
			using StringFormat format = stringFormat;
			RectangleF layoutRectangle = new RectangleF(bounds.X + num + (float)((Align == StringAlignment.Near) ? 14 : 0), bounds.Y + 1f, bounds.Width - num - (float)((Align == StringAlignment.Near) ? 28 : 0), bounds.Height);
			if (Glyph != null && Style == BtnStyle.Pill)
			{
				layoutRectangle.Width -= bounds.Height * 0.3f;
			}
			g.DrawString(text, Font, brush5, layoutRectangle, format);
		}
		if (Style == BtnStyle.Ghost && hover > 0.01f)
		{
			SizeF sizeF = g.MeasureString(text, Font);
			float num3;
			if (Align == StringAlignment.Far)
			{
				num3 = bounds.Right - sizeF.Width + 3f;
			}
			else
			{
				num3 = ((Align == StringAlignment.Center) ? (bounds.X + (bounds.Width - sizeF.Width) / 2f + 3f) : (bounds.X + num));
			}
			using Pen pen4 = new Pen(Theme.A(Theme.White, (int)(200f * hover), alpha), 1f);
			g.DrawLine(pen4, num3, bounds.Bottom - 4f, num3 + (sizeF.Width - 6f) * hover, bounds.Bottom - 4f);
		}
	}
}
