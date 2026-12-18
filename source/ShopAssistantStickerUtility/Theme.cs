using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

// Colors, fonts and building blocks matching ShopAssistant's look
// (src/style.css in TPFDave/ShopAssistant: --forest, --primary, --highlight...).
internal static class Theme
{
	internal static readonly Color Background = Color.FromArgb(244, 245, 241);

	internal static readonly Color Ink = Color.FromArgb(29, 48, 46);

	internal static readonly Color Muted = Color.FromArgb(98, 115, 110);

	internal static readonly Color Accent = Color.FromArgb(37, 69, 54);

	internal static readonly Color AccentHover = Color.FromArgb(48, 88, 69);

	internal static readonly Color Forest = Color.FromArgb(25, 46, 41);

	internal static readonly Color ForestHover = Color.FromArgb(42, 62, 57);

	internal static readonly Color ForestActive = Color.FromArgb(60, 78, 74);

	internal static readonly Color SideInk = Color.FromArgb(200, 208, 206);

	internal static readonly Color Highlight = Color.FromArgb(239, 165, 117);

	internal static readonly Color Orange = Color.FromArgb(206, 120, 74);

	internal static readonly Color Error = Color.FromArgb(166, 52, 38);

	internal static readonly Color Border = Color.FromArgb(220, 225, 218);

	internal static readonly Color Hover = Color.FromArgb(236, 239, 233);

	internal const string FontName = "Segoe UI";

	// Windows display scaling (1.5 at 150%). Fonts grow with it on their own;
	// sizes given in pixels are multiplied by it so text is never cut off.
	internal static readonly float Factor = ReadFactor();

	private static float ReadFactor()
	{
		try
		{
			using Graphics graphics = Graphics.FromHwnd(IntPtr.Zero);
			return Math.Max(1f, graphics.DpiX / 96f);
		}
		catch (Exception)
		{
			return 1f;
		}
	}

	// Makes a scrolling column exactly as wide as what it holds plus its scroll bar,
	// so nothing is cut off at the side.
	internal static void FitColumn(TableLayoutPanel table, int column, ScrollableControl scroller)
	{
		if (scroller.Controls.Count == 0)
		{
			return;
		}
		Control inner = scroller.Controls[0];
		int width = inner.Left + inner.GetPreferredSize(Size.Empty).Width + inner.Margin.Right + scroller.Padding.Horizontal + SystemInformation.VerticalScrollBarWidth + 2;
		table.ColumnStyles[column] = new ColumnStyle(SizeType.Absolute, width);
	}

	internal static void ScaleToScreen(Control control)
	{
		if (Factor > 1.01f)
		{
			control.Scale(new SizeF(Factor, Factor));
		}
	}

	internal static Label Label(string text, int size, bool bold = false)
	{
		return new Label
		{
			AutoSize = true,
			Text = text,
			ForeColor = Ink,
			Font = new Font(FontName, size, bold ? FontStyle.Bold : FontStyle.Regular),
			Margin = Padding.Empty,
			UseMnemonic = false
		};
	}

	internal static Button Button(string text, bool primary = false)
	{
		Button button = new Button
		{
			Text = text,
			Height = 36,
			FlatStyle = FlatStyle.Flat,
			BackColor = primary ? Accent : Color.White,
			ForeColor = primary ? Color.White : Ink,
			Font = new Font(FontName, 10f, FontStyle.Bold),
			Cursor = Cursors.Hand,
			UseVisualStyleBackColor = false,
			// Never narrower than its text; widths set in code are the minimum.
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowOnly
		};
		button.FlatAppearance.BorderColor = primary ? Accent : Border;
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.MouseOverBackColor = primary ? AccentHover : Hover;
		button.FlatAppearance.MouseDownBackColor = primary ? Forest : Border;
		return button;
	}

	// A tab in the dark header, like ShopAssistant's sidebar links.
	internal static Button Tab(string text)
	{
		Button button = new Button
		{
			Text = text,
			Height = 38,
			FlatStyle = FlatStyle.Flat,
			BackColor = Forest,
			ForeColor = SideInk,
			Font = new Font(FontName, 10f, FontStyle.Bold),
			Cursor = Cursors.Hand,
			UseVisualStyleBackColor = false,
			Margin = new Padding(4, 0, 0, 0),
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowOnly
		};
		button.FlatAppearance.BorderSize = 0;
		button.FlatAppearance.MouseOverBackColor = ForestHover;
		button.FlatAppearance.MouseDownBackColor = ForestActive;
		button.Paint += delegate(object sender, PaintEventArgs e)
		{
			Button tab = (Button)sender;
			if (tab.Tag is bool selected && selected)
			{
				using SolidBrush brush = new SolidBrush(Highlight);
				e.Graphics.FillRectangle(brush, 0, tab.Height - 3, tab.Width, 3);
			}
		};
		return button;
	}

	internal static void SelectTab(Button tab, bool selected)
	{
		tab.Tag = selected;
		tab.BackColor = selected ? ForestActive : Forest;
		tab.ForeColor = selected ? Color.White : SideInk;
		tab.FlatAppearance.MouseOverBackColor = selected ? ForestActive : ForestHover;
		tab.Invalidate();
	}

	// White panel with ShopAssistant's thin card border.
	internal static void Card(Control control)
	{
		control.BackColor = Color.White;
		control.Paint += delegate(object sender, PaintEventArgs e)
		{
			Control card = (Control)sender;
			using Pen pen = new Pen(Border);
			e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
		};
		control.Resize += delegate(object sender, EventArgs e)
		{
			((Control)sender).Invalidate();
		};
	}

	internal static FlowLayoutPanel Column(int width = 0)
	{
		return new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowOnly,
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			Margin = Padding.Empty,
			MinimumSize = new Size(width, 0)
		};
	}

	// ShopAssistant's mark: three slanted bars on a tilted orange tile.
	internal static void DrawMark(Graphics graphics, RectangleF box)
	{
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float size = Math.Min(box.Width, box.Height);
		float s = size / 33f;
		GraphicsState state = graphics.Save();
		graphics.TranslateTransform(box.X + box.Width / 2f, box.Y + box.Height / 2f);
		graphics.RotateTransform(-2f);
		float half = size / 2f - s;
		using (GraphicsPath tile = RoundedRectangle(new RectangleF(-half, -half, half * 2f, half * 2f), 9f * s))
		using (SolidBrush brush = new SolidBrush(Highlight))
		{
			graphics.FillPath(brush, tile);
		}
		// Bars: height and vertical offset as in .brand i b (9/16/11 px, 7/0/-5 px).
		float[] heights = { 9f, 16f, 11f };
		float[] offsets = { 3.5f, 0f, -2.5f };
		float barWidth = 4f * s;
		float gap = 2f * s;
		float x = -(barWidth * 3f + gap * 2f) / 2f;
		float skew = (float)Math.Tan(23.0 * Math.PI / 180.0);
		using (SolidBrush ink = new SolidBrush(Forest))
		{
			for (int i = 0; i < 3; i++)
			{
				float h = heights[i] * s;
				float top = offsets[i] * s - h / 2f;
				float lean = h * skew / 2f;
				PointF[] bar =
				{
					new PointF(x + lean, top),
					new PointF(x + barWidth + lean, top),
					new PointF(x + barWidth - lean, top + h),
					new PointF(x - lean, top + h)
				};
				graphics.FillPolygon(ink, bar);
				x += barWidth + gap;
			}
		}
		graphics.Restore(state);
	}

	private static GraphicsPath RoundedRectangle(RectangleF r, float radius)
	{
		float d = radius * 2f;
		GraphicsPath path = new GraphicsPath();
		path.AddArc(r.X, r.Y, d, d, 180f, 90f);
		path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
		path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
		path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
		path.CloseFigure();
		return path;
	}

	// Brand block for the header: mark, "Shop Assistant" and a subtitle.
	internal sealed class Brand : Control
	{
		private readonly string subtitle;

		internal Brand(string subtitle)
		{
			this.subtitle = subtitle;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, value: true);
			BackColor = Forest;
			Size = new Size(380, 44);
			Margin = Padding.Empty;
			AutoSize = true;
			AccessibleName = "Shop Assistant " + subtitle;
		}

		// Sized from the text at the screen's scaling, so the subtitle is never cut off.
		public override Size GetPreferredSize(Size proposedSize)
		{
			using Graphics graphics = CreateGraphics();
			float scale = graphics.DpiX / 96f;
			using Font name = new Font(FontName, 16f, FontStyle.Bold);
			using Font small = new Font(FontName, 12f, FontStyle.Regular);
			Size nameSize = TextRenderer.MeasureText(graphics, "Shop Assistant", name, Size.Empty, TextFormatFlags.NoPadding);
			Size smallSize = TextRenderer.MeasureText(graphics, subtitle, small, Size.Empty, TextFormatFlags.NoPadding);
			int width = (int)(60f * scale) + nameSize.Width + smallSize.Width;
			int height = Math.Max((int)(44f * scale), nameSize.Height + (int)(8f * scale));
			return new Size(width, height);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			Graphics graphics = e.Graphics;
			float scale = graphics.DpiX / 96f;
			float mark = 34f * scale;
			DrawMark(graphics, new RectangleF(0f, (Height - mark) / 2f, mark, mark));
			graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			using Font name = new Font(FontName, 16f, FontStyle.Bold);
			using Font small = new Font(FontName, 12f, FontStyle.Regular);
			int left = (int)(mark + 12f * scale);
			Size nameSize = TextRenderer.MeasureText(graphics, "Shop Assistant", name, Size.Empty, TextFormatFlags.NoPadding);
			int top = (Height - nameSize.Height) / 2;
			TextRenderer.DrawText(graphics, "Shop Assistant", name, new Point(left, top), Color.White, TextFormatFlags.NoPadding);
			Size smallSize = TextRenderer.MeasureText(graphics, subtitle, small, Size.Empty, TextFormatFlags.NoPadding);
			int smallTop = top + nameSize.Height - smallSize.Height - (int)(2f * scale);
			TextRenderer.DrawText(graphics, subtitle, small, new Point(left + nameSize.Width + (int)(8f * scale), smallTop), Highlight, TextFormatFlags.NoPadding);
		}
	}
}
