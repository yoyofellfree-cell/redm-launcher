using System;
using System.Drawing;

namespace RedZLauncher;

internal class CheckWidget : Widget
{
	public Func<bool> Checked;

	public string Text;

	private static readonly Font F = Theme.Body(13f);

	public CheckWidget(float x, float y, float w, float h, string text, Func<bool> isChecked, Action toggle)
		: base(x, y, w, h)
	{
		Text = text;
		Checked = isChecked;
		OnClick = toggle;
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		RectangleF rectangleF = new RectangleF(Bounds.X, Bounds.Y + (Bounds.Height - 15f) / 2f, 15f, 15f);
		using (Pen pen = new Pen(Theme.A(Theme.White, (int)(120f + 135f * Hover), alpha), 1f))
		{
			g.DrawRectangle(pen, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height);
		}
		if (Checked())
		{
			using SolidBrush brush = new SolidBrush(Theme.A(Theme.White, alpha));
			g.FillRectangle(brush, rectangleF.X + 3.5f, rectangleF.Y + 3.5f, rectangleF.Width - 7f, rectangleF.Height - 7f);
		}
		using SolidBrush brush2 = new SolidBrush(Theme.A(Theme.Lerp(Theme.Dim, Theme.White, Hover), alpha));
		StringFormat stringFormat = new StringFormat();
		stringFormat.LineAlignment = StringAlignment.Center;
		using StringFormat format = stringFormat;
		g.DrawString(Text, F, brush2, new RectangleF(rectangleF.Right + 9f, Bounds.Y, Bounds.Width - 24f, Bounds.Height), format);
	}
}
