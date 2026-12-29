using System;
using System.Drawing;

namespace RedZLauncher;

internal class VideoWidget : Widget
{
	public Func<Image> Thumb;

	public Func<string> Title;

	private static readonly Font TitleFont = Theme.BodyBold(14f);

	public VideoWidget(float x, float y, float w, float h, Func<Image> thumb, Func<string> title, Action click)
		: base(x, y, w, h)
	{
		Thumb = thumb;
		Title = title;
		OnClick = click;
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		RectangleF bounds = Bounds;
		float height = bounds.Width * 9f / 16f;
		RectangleF rectangleF = new RectangleF(bounds.X, bounds.Y, bounds.Width, height);
		Image image = Thumb();
		if (image != null)
		{
			Theme.DrawImage(g, image, rectangleF, alpha * (0.72f + 0.28f * Hover));
		}
		else
		{
			using SolidBrush brush = new SolidBrush(Theme.A(Theme.White, 16, alpha));
			g.FillRectangle(brush, rectangleF);
		}
		using (Pen pen = new Pen(Theme.A(Theme.White, (int)(50f + 150f * Hover), alpha), 1f))
		{
			g.DrawRectangle(pen, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height);
		}
		float num = 54f + 8f * Hover;
		RectangleF rect = new RectangleF(rectangleF.X + (rectangleF.Width - num) / 2f, rectangleF.Y + (rectangleF.Height - num) / 2f, num, num);
		using (SolidBrush brush2 = new SolidBrush(Theme.A(Theme.Lerp(Color.FromArgb(200, 0, 0, 0), Theme.White, Hover), alpha)))
		{
			g.FillEllipse(brush2, rect);
		}
		using (Pen pen2 = new Pen(Theme.A(Theme.White, alpha), 1.5f))
		{
			g.DrawEllipse(pen2, rect);
		}
		float num2 = num * 0.32f;
		PointF[] points = new PointF[3]
		{
			new PointF(rect.X + num / 2f - num2 * 0.38f, rect.Y + num / 2f - num2 / 2f),
			new PointF(rect.X + num / 2f - num2 * 0.38f, rect.Y + num / 2f + num2 / 2f),
			new PointF(rect.X + num / 2f + num2 * 0.62f, rect.Y + num / 2f)
		};
		using (SolidBrush brush3 = new SolidBrush(Theme.A(Theme.Lerp(Theme.White, Theme.Black, Hover), alpha)))
		{
			g.FillPolygon(brush3, points);
		}
		using SolidBrush brush4 = new SolidBrush(Theme.A(Theme.Lerp(Theme.Dim, Theme.White, 0.6f + 0.4f * Hover), alpha));
		StringFormat stringFormat = new StringFormat();
		stringFormat.Trimming = StringTrimming.EllipsisWord;
		using StringFormat format = stringFormat;
		g.DrawString(Title(), TitleFont, brush4, new RectangleF(bounds.X, rectangleF.Bottom + 10f, bounds.Width, bounds.Bottom - rectangleF.Bottom - 10f), format);
	}
}
