using System.Drawing;
using System.Windows.Forms;

namespace RedZLauncher;

internal class MonoMenuRenderer : ToolStripProfessionalRenderer
{
	private class MonoColors : ProfessionalColorTable
	{
		public override Color ToolStripDropDownBackground => Color.FromArgb(14, 14, 14);

		public override Color MenuBorder => Color.FromArgb(90, 90, 90);

		public override Color MenuItemBorder => Theme.White;

		public override Color MenuItemSelected => Theme.White;

		public override Color MenuItemSelectedGradientBegin => Theme.White;

		public override Color MenuItemSelectedGradientEnd => Theme.White;

		public override Color ImageMarginGradientBegin => Color.FromArgb(14, 14, 14);

		public override Color ImageMarginGradientMiddle => Color.FromArgb(14, 14, 14);

		public override Color ImageMarginGradientEnd => Color.FromArgb(14, 14, 14);

		public override Color SeparatorDark => Color.FromArgb(60, 60, 60);

		public override Color SeparatorLight => Color.FromArgb(14, 14, 14);

		public override Color CheckBackground => Color.Transparent;

		public override Color CheckSelectedBackground => Color.Transparent;

		public override Color CheckPressedBackground => Color.Transparent;
	}

	public MonoMenuRenderer()
		: base(new MonoColors())
	{
		RoundedEdges = false;
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		Color textColor;
		if (e.Item.Selected)
		{
			textColor = Theme.Black;
		}
		else
		{
			textColor = (e.Item.Enabled ? Theme.White : Theme.Faint);
		}
		e.TextColor = textColor;
		base.OnRenderItemText(e);
	}

	protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
	{
		Rectangle imageRectangle = e.ImageRectangle;
		using SolidBrush brush = new SolidBrush(e.Item.Selected ? Theme.Black : Theme.White);
		e.Graphics.FillRectangle(brush, imageRectangle.X + imageRectangle.Width / 2 - 3, imageRectangle.Y + imageRectangle.Height / 2 - 3, 6, 6);
	}
}
