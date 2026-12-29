using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace RedZLauncher;

internal static class Theme
{
	public static readonly Color Black;

	public static readonly Color White;

	public static readonly Color Dim;

	public static readonly Color Faint;

	public static FontFamily Display;

	public static FontFamily Headline;

	public static Image Logo;

	public static Image Background;

	static Theme()
	{
		Black = Color.FromArgb(6, 6, 6);
		White = Color.FromArgb(242, 240, 235);
		Dim = Color.FromArgb(160, 158, 152);
		Faint = Color.FromArgb(96, 95, 92);
		Logo = LoadImage("logo.png");
		Background = LoadImage("bg.png");
		Display = LoadFont("display.ttf") ?? new FontFamily("Segoe UI");
		Headline = LoadFont("headline.ttf") ?? new FontFamily("Impact");
	}

	private static FontFamily LoadFont(string name)
	{
		byte[] array = LoadBytes(name);
		if (array == null)
		{
			return null;
		}
		PrivateFontCollection privateFontCollection = new PrivateFontCollection();
		IntPtr intPtr = Marshal.AllocCoTaskMem(array.Length);
		Marshal.Copy(array, 0, intPtr, array.Length);
		privateFontCollection.AddMemoryFont(intPtr, array.Length);
		return privateFontCollection.Families[0];
	}

	public static byte[] LoadBytes(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
		if (stream == null)
		{
			return null;
		}
		MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	public static Image LoadImage(string name)
	{
		byte[] array = LoadBytes(name);
		if (array != null)
		{
			return Image.FromStream(new MemoryStream(array));
		}
		return null;
	}

	public static Font DisplayFont(float px)
	{
		return new Font(Display, px, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Font HeadlineFont(float px)
	{
		return new Font(Headline, px, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Font Body(float px)
	{
		return new Font("Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Font BodyBold(float px)
	{
		return new Font("Segoe UI Semibold", px, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Font Mono(float px)
	{
		return new Font("Consolas", px, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Color A(Color c, float alpha)
	{
		return Color.FromArgb((int)Math.Max(0f, Math.Min(255f, (float)(int)c.A * alpha)), c.R, c.G, c.B);
	}

	public static Color A(Color c, int a, float alpha)
	{
		return Color.FromArgb((int)Math.Max(0f, Math.Min(255f, (float)a * alpha)), c.R, c.G, c.B);
	}

	public static Color Lerp(Color a, Color b, float t)
	{
		t = Math.Max(0f, Math.Min(1f, t));
		return Color.FromArgb((int)((float)(int)a.A + (float)(b.A - a.A) * t), (int)((float)(int)a.R + (float)(b.R - a.R) * t), (int)((float)(int)a.G + (float)(b.G - a.G) * t), (int)((float)(int)a.B + (float)(b.B - a.B) * t));
	}

	public static GraphicsPath Round(RectangleF r, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
		if (num <= 0.5f)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void DrawImage(Graphics g, Image img, RectangleF dst, float alpha)
	{
		if (img == null || alpha <= 0.01f)
		{
			return;
		}
		if (alpha >= 0.99f)
		{
			g.DrawImage(img, dst);
			return;
		}
		using ImageAttributes imageAttributes = new ImageAttributes();
		imageAttributes.SetColorMatrix(new ColorMatrix
		{
			Matrix33 = alpha
		});
		g.DrawImage(img, new PointF[3]
		{
			dst.Location,
			new PointF(dst.Right, dst.Top),
			new PointF(dst.Left, dst.Bottom)
		}, new RectangleF(0f, 0f, img.Width, img.Height), GraphicsUnit.Pixel, imageAttributes);
	}

	public static Bitmap Grayscale(Image src, int w, int h)
	{
		Bitmap bitmap = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
		using Graphics graphics = Graphics.FromImage(bitmap);
		using ImageAttributes imageAttributes = new ImageAttributes();
		imageAttributes.SetColorMatrix(new ColorMatrix(new float[5][]
		{
			new float[5] { 0.34385f, 0.34385f, 0.34385f, 0f, 0f },
			new float[5] { 0.67505f, 0.67505f, 0.67505f, 0f, 0f },
			new float[5] { 0.1311f, 0.1311f, 0.1311f, 0f, 0f },
			new float[5] { 0f, 0f, 0f, 1f, 0f },
			new float[5] { -0.06f, -0.06f, -0.06f, 0f, 1f }
		}));
		graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
		float num = (float)(src.Width * h) / (float)w;
		float srcY = Math.Max(0f, ((float)src.Height - num) / 2f);
		graphics.DrawImage(src, new Rectangle(0, 0, w, h), 0f, srcY, src.Width, Math.Min(num, src.Height), GraphicsUnit.Pixel, imageAttributes);
		return bitmap;
	}

	public static float DrawSpaced(Graphics g, string text, Font f, Color c, float x, float y, float spacing)
	{
		using SolidBrush brush = new SolidBrush(c);
		StringFormat genericTypographic = StringFormat.GenericTypographic;
		for (int i = 0; i < text.Length; i++)
		{
			char c2 = text[i];
			string text2 = c2.ToString();
			g.DrawString(text2, f, brush, x, y, genericTypographic);
			float num = ((c2 == ' ') ? (f.Size * 0.3f) : g.MeasureString(text2, f, PointF.Empty, genericTypographic).Width);
			x += num + spacing;
		}
		return x;
	}

	public static float MeasureSpaced(Graphics g, string text, Font f, float spacing)
	{
		StringFormat genericTypographic = StringFormat.GenericTypographic;
		float num = 0f;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			num += ((c == ' ') ? (f.Size * 0.3f) : g.MeasureString(c.ToString(), f, PointF.Empty, genericTypographic).Width) + spacing;
		}
		return num - spacing;
	}
}
