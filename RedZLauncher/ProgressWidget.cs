using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RedZLauncher;

internal class ProgressWidget : Widget
{
	public Func<float> Value;

	public override bool Animated => true;

	public ProgressWidget(float x, float y, float w, float h, Func<float> value)
		: base(x, y, w, h)
	{
		Value = value;
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		RectangleF bounds = Bounds;
		using (SolidBrush brush = new SolidBrush(Theme.A(Theme.White, 30, alpha)))
		{
			g.FillRectangle(brush, bounds);
		}
		float num = Math.Max(0f, Math.Min(1f, Value()));
		using (SolidBrush brush2 = new SolidBrush(Theme.A(Theme.White, alpha)))
		{
			g.FillRectangle(brush2, bounds.X, bounds.Y, bounds.Width * num, bounds.Height);
		}
		float num2 = bounds.X + (float)(ms % 1600) / 1600f * (bounds.Width + 80f) - 80f;
		using LinearGradientBrush linearGradientBrush = new LinearGradientBrush(new PointF(num2, 0f), new PointF(num2 + 80f, 0f), Color.Transparent, Theme.A(Theme.White, 160, alpha));
		linearGradientBrush.SetBlendTriangularShape(0.5f);
		g.FillRectangle(linearGradientBrush, Math.Max(bounds.X, num2), bounds.Y, Math.Min(80f, bounds.Right - Math.Max(bounds.X, num2)), bounds.Height);
	}
}
