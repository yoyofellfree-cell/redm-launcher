using System;
using System.Drawing;
using System.Windows.Forms;

namespace RedZLauncher;

internal class ThemedDialog : WidgetHost
{
	private const int W = 470;

	private int result = -1;

	private readonly string title;

	private readonly string text;

	private static readonly Font TitleFont = Theme.DisplayFont(22f);

	private static readonly Font TextFont = Theme.Body(14f);

	private ThemedDialog(string title, string text, string[] buttons, int height)
		: base(470, height)
	{
		ThemedDialog themedDialog = this;
		this.title = title;
		this.text = text;
		StartPosition = FormStartPosition.CenterParent;
		ShowInTaskbar = false;
		KeyPreview = true;
		float num = (float)(422 - 10 * (buttons.Length - 1)) / (float)buttons.Length;
		for (int i = 0; i < buttons.Length; i++)
		{
			int idx = i;
			Widgets.Add(new ButtonWidget(24f + (float)i * (num + 10f), height - 62, num, 40f, buttons[i], (i != 0) ? BtnStyle.Outline : BtnStyle.Primary, () =>
			{
				themedDialog.result = idx;
				themedDialog.Close();
			})
			{
				Font = Theme.DisplayFont(17f)
			});
		}
		KeyDown += (object s, KeyEventArgs e) =>
		{
			if (e.KeyCode == Keys.Escape)
			{
				themedDialog.result = ((buttons.Length > 1) ? (buttons.Length - 1) : 0);
				themedDialog.Close();
			}
			if (e.KeyCode == Keys.Return)
			{
				themedDialog.result = 0;
				themedDialog.Close();
			}
		};
	}

	protected override void PaintBackground(Graphics g)
	{
		g.Clear(Color.FromArgb(12, 12, 12));
	}

	protected override void PaintScene(Graphics g)
	{
		SizeF sizeF = new SizeF((float)ClientSize.Width / UiScale, (float)ClientSize.Height / UiScale);
		using (Pen pen = new Pen(Theme.A(Theme.White, 90, 1f), 1f))
		{
			g.DrawRectangle(pen, 0.5f, 0.5f, sizeF.Width - 1f, sizeF.Height - 1f);
		}
		Theme.DrawSpaced(g, title.ToUpperInvariant(), TitleFont, Theme.White, 24f, 22f, 2f);
		using SolidBrush brush = new SolidBrush(Theme.Dim);
		g.DrawString(text, TextFont, brush, new RectangleF(24f, 62f, 422f, sizeF.Height - 62f - 76f));
	}

	public static int Ask(IWin32Window owner, string title, string text, params string[] buttons)
	{
		if (buttons.Length == 0)
		{
			buttons = new string[1] { "ОК" };
		}
		int num;
		using (Bitmap image = new Bitmap(1, 1))
		{
			using Graphics graphics = Graphics.FromImage(image);
			num = (int)graphics.MeasureString(text, TextFont, 422).Height;
		}
		using ThemedDialog themedDialog = new ThemedDialog(title, text, buttons, Math.Max(190, 62 + num + 96));
		Sfx.Click();
		themedDialog.ShowDialog(owner);
		return (themedDialog.result < 0) ? (buttons.Length - 1) : themedDialog.result;
	}
}
