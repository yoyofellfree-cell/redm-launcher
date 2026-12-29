using System.Drawing;

namespace RedZLauncher;

internal class CardWidget : Widget
{
	public string Title;

	public float LineInset = 16f;

	private static readonly Font TitleFont = Theme.DisplayFont(15f);

	public CardWidget(float x, float y, float w, float h, string title)
		: base(x, y, w, h)
	{
		Title = title;
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		RectangleF bounds = Bounds;
		using (SolidBrush brush = new SolidBrush(Theme.A(Color.Black, 150, alpha)))
		{
			g.FillRectangle(brush, bounds);
		}
		using (Pen pen = new Pen(Theme.A(Theme.White, 34, alpha), 1f))
		{
			g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
		}
		using (Pen pen2 = new Pen(Theme.A(Theme.White, 200, alpha), 1.5f))
		{
			float num = 9f;
			g.DrawLines(pen2, new PointF[3]
			{
				new PointF(bounds.X, bounds.Y + num),
				new PointF(bounds.X, bounds.Y),
				new PointF(bounds.X + num, bounds.Y)
			});
			g.DrawLines(pen2, new PointF[3]
			{
				new PointF(bounds.Right - num, bounds.Y),
				new PointF(bounds.Right, bounds.Y),
				new PointF(bounds.Right, bounds.Y + num)
			});
			g.DrawLines(pen2, new PointF[3]
			{
				new PointF(bounds.X, bounds.Bottom - num),
				new PointF(bounds.X, bounds.Bottom),
				new PointF(bounds.X + num, bounds.Bottom)
			});
			g.DrawLines(pen2, new PointF[3]
			{
				new PointF(bounds.Right - num, bounds.Bottom),
				new PointF(bounds.Right, bounds.Bottom),
				new PointF(bounds.Right, bounds.Bottom - num)
			});
		}
		if (string.IsNullOrEmpty(Title))
		{
			return;
		}
		float num2 = Theme.DrawSpaced(g, Title, TitleFont, Theme.A(Theme.White, alpha), bounds.X + 16f, bounds.Y + 13f, 2.2f);
		using Pen pen3 = new Pen(Theme.A(Theme.White, 40, alpha), 1f);
		if (bounds.Right - LineInset > num2 + 20f)
		{
			g.DrawLine(pen3, num2 + 10f, bounds.Y + 22f, bounds.Right - LineInset, bounds.Y + 22f);
		}
	}
}
