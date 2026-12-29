using System;
using System.Drawing;

namespace RedZLauncher;

internal class LabelWidget : Widget
{
	public Func<string> Text;

	public Func<Color> Color;

	public Font Font;

	public float Spacing;

	public StringAlignment Align;

	public bool Wrap;

	public LabelWidget(float x, float y, float w, float h, Func<string> text, Font font, Color color)
		: base(x, y, w, h)
	{
		Text = text;
		Font = font;
		Func<Color> color2 = () => color;
		Color = color2;
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		Color color = Theme.A(Color(), alpha);
		string text = Text();
		if (Spacing > 0f)
		{
			float x = Bounds.X;
			if (Align == StringAlignment.Far)
			{
				x = Bounds.Right - Theme.MeasureSpaced(g, text, Font, Spacing);
			}
			Theme.DrawSpaced(g, text, Font, color, x, Bounds.Y, Spacing);
			return;
		}
		using SolidBrush brush = new SolidBrush(color);
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = Align;
		stringFormat.Trimming = StringTrimming.EllipsisWord;
		using StringFormat stringFormat2 = stringFormat;
		if (!Wrap)
		{
			stringFormat2.FormatFlags = StringFormatFlags.NoWrap;
		}
		g.DrawString(text, Font, brush, Bounds, stringFormat2);
	}
}
