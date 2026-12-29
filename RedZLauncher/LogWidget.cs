using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RedZLauncher;

internal class LogWidget(float x, float y, float w, float h) : Widget(x, y, w, h)
{
	private const float LineH = 15.5f;

	private readonly List<string> lines = new List<string>();

	private readonly object sync = new object();

	private int scroll;

	private static readonly Font F = Theme.Mono(12f);

	public override bool Interactive => true;

	public void Add(string line)
	{
		lock (sync)
		{
			lines.Add(line);
			if (lines.Count > 600)
			{
				lines.RemoveRange(0, 100);
			}
			if (scroll > 0)
			{
				scroll++;
			}
		}
	}

	public string AllText()
	{
		lock (sync)
		{
			return string.Join("\r\n", lines);
		}
	}

	public override void Wheel(int delta)
	{
		scroll = Math.Max(0, scroll + ((delta > 0) ? 3 : (-3)));
	}

	public override void Paint(Graphics g, float alpha, long ms)
	{
		float num = g.MeasureString("MMMMMMMMMM", F, PointF.Empty, StringFormat.GenericTypographic).Width / 10f;
		int max = Math.Max(20, (int)((Bounds.Width - 4f) / num));
		List<string> list = new List<string>();
		lock (sync)
		{
			foreach (string line in lines)
			{
				Wrap(line, max, list);
			}
		}
		int num2 = (int)(Bounds.Height / 15.5f);
		scroll = Math.Min(scroll, Math.Max(0, list.Count - num2));
		int num3 = Math.Max(0, list.Count - num2 - scroll);
		GraphicsState gstate = g.Save();
		g.SetClip(Bounds);
		using (SolidBrush solidBrush = new SolidBrush(Theme.A(Theme.Dim, alpha)))
		{
			using SolidBrush solidBrush2 = new SolidBrush(Theme.A(Theme.White, alpha));
			float num4 = Bounds.Y;
			for (int i = num3; i < Math.Min(list.Count, num3 + num2); i++)
			{
				string text = list[i];
				bool flag = text.Contains("Рекомендуется") || text.Contains("НЕ ОК") || text.Contains("Ошибка") || text.StartsWith("===");
				g.DrawString(text, F, flag ? solidBrush2 : solidBrush, Bounds.X, num4, StringFormat.GenericTypographic);
				num4 += 15.5f;
			}
		}
		g.Restore(gstate);
		if (scroll > 0)
		{
			using (SolidBrush brush = new SolidBrush(Theme.A(Theme.White, 120, alpha)))
			{
				g.DrawString("▼ ещё " + scroll, F, brush, Bounds.Right - 70f, Bounds.Bottom - 15.5f);
			}
		}
	}

	private static void Wrap(string line, int max, List<string> outp)
	{
		string text = "          ";
		bool flag = true;
		while (line.Length > max)
		{
			int num = line.LastIndexOf(' ', max);
			if (num < max / 2)
			{
				num = max;
			}
			outp.Add(line.Substring(0, num));
			line = text + line.Substring(num).TrimStart(new char[0]);
			flag = false;
		}
		if (line.Trim().Length > 0 || flag)
		{
			outp.Add(line);
		}
	}
}
