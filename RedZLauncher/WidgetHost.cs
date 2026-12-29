using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RedZLauncher;

internal class WidgetHost : Form
{
	protected readonly List<Widget> Widgets = new List<Widget>();

	protected float UiScale = 1f;

	protected float UiAlpha = 1f;

	protected int TitleBarHeight = 40;

	protected readonly Stopwatch Clock = Stopwatch.StartNew();

	private readonly Timer anim = new Timer
	{
		Interval = 15
	};

	private Widget hovered;

	private Widget pressed;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ClassStyle |= 131072;
			createParams.Style |= 131072;
			return createParams;
		}
	}

	protected virtual bool Animating => false;

	public WidgetHost(int w, int h)
	{
		FormBorderStyle = FormBorderStyle.None;
		BackColor = Theme.Black;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		using (Graphics graphics = CreateGraphics())
		{
			UiScale = Math.Max(1f, graphics.DpiX / 96f);
		}
		ClientSize = new Size((int)((float)w * UiScale), (int)((float)h * UiScale));
		anim.Tick += (object param0, EventArgs param1) =>
		{
			Tick();
		};
		anim.Start();
	}

	private void Tick()
	{
		bool flag = Animating;
		float val = 0.12f;
		foreach (Widget widget in Widgets)
		{
			float num = ((widget == hovered && widget.Enabled) ? 1f : 0f);
			if (Math.Abs(widget.Hover - num) > 0.001f)
			{
				widget.Hover += (float)Math.Sign(num - widget.Hover) * Math.Min(val, Math.Abs(num - widget.Hover));
				flag = true;
			}
			if (widget.Animated && widget.Visible)
			{
				flag = true;
			}
		}
		if (flag)
		{
			Invalidate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
		graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		PaintBackground(graphics);
		graphics.ScaleTransform(UiScale, UiScale);
		PaintScene(graphics);
		if (UiAlpha > 0.01f)
		{
			foreach (Widget widget in Widgets)
			{
				if (widget.Visible)
				{
					widget.Paint(graphics, UiAlpha * (widget.Enabled ? 1f : 0.35f), Clock.ElapsedMilliseconds);
				}
			}
		}
		PaintOverlay(graphics);
	}

	protected virtual void PaintBackground(Graphics g)
	{
		g.Clear(Theme.Black);
	}

	protected virtual void PaintScene(Graphics g)
	{
	}

	protected virtual void PaintOverlay(Graphics g)
	{
	}

	private PointF Logical(Point p)
	{
		return new PointF((float)p.X / UiScale, (float)p.Y / UiScale);
	}

	private Widget HitTest(Point p)
	{
		if (UiAlpha < 0.5f)
		{
			return null;
		}
		PointF pt = Logical(p);
		for (int num = Widgets.Count - 1; num >= 0; num--)
		{
			Widget widget = Widgets[num];
			if (widget.Visible && widget.Interactive && widget.Bounds.Contains(pt))
			{
				return widget;
			}
		}
		return null;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		Widget widget = HitTest(e.Location);
		if (widget != hovered)
		{
			hovered = widget;
			Cursor = ((widget != null && widget.Enabled && widget.OnClick != null) ? Cursors.Hand : Cursors.Default);
		}
		widget?.MouseMove(Logical(e.Location));
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hovered = null;
		Cursor = Cursors.Default;
	}

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			Widget widget = HitTest(e.Location);
			if (widget != null && widget.Enabled && widget.OnClick != null)
			{
				pressed = widget;
				widget.Pressed = true;
				Invalidate();
			}
			else if ((float)e.Y < (float)TitleBarHeight * UiScale && widget == null)
			{
				ReleaseCapture();
				SendMessage(Handle, 161, 2, 0);
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		Widget widget = pressed;
		pressed = null;
		if (widget == null)
		{
			return;
		}
		widget.Pressed = false;
		Invalidate();
		if (widget == HitTest(e.Location) && widget.Enabled && widget.OnClick != null)
		{
			if (widget.Sound)
			{
				Sfx.Click();
			}
			widget.OnClick();
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		PointF pt = Logical(e.Location);
		foreach (Widget widget in Widgets)
		{
			if (widget.Visible && widget.Bounds.Contains(pt))
			{
				widget.Wheel(e.Delta);
				Invalidate();
			}
		}
	}

	public Point ScreenPoint(float x, float y)
	{
		return PointToScreen(new Point((int)(x * UiScale), (int)(y * UiScale)));
	}
}
