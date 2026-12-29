using System;
using System.Drawing;

namespace RedZLauncher;

internal abstract class Widget
{
	public RectangleF Bounds;

	public bool Visible = true;

	public bool Enabled = true;

	public bool Pressed;

	public bool Sound = true;

	public float Hover;

	public Action OnClick;

	public virtual bool Interactive => OnClick != null;

	public virtual bool Animated => false;

	public abstract void Paint(Graphics g, float alpha, long ms);

	public virtual void Wheel(int delta)
	{
	}

	public virtual void MouseMove(PointF p)
	{
	}

	protected Widget(float x, float y, float w, float h)
	{
		Bounds = new RectangleF(x, y, w, h);
	}
}
