using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal class StickerPreview : Control
{
	protected AppSettings settings;

	protected StickerPaper paper = StickerPaper.Placeholder();

	protected Image logo;

	private byte[] logoBytes;

	private LabelJob job;

	internal long? Due;

	// Set on the layout editor while it edits the review sticker.
	internal bool Review;

	protected PrintProfile Profile => (job == null) ? settings : job.Profile;

	internal StickerPaper Geometry => paper;

	internal bool PaperReady { get; private set; }

	protected virtual float PreviewAllowance => 0f;

	protected RectangleF LabelBounds
	{
		get
		{
			float num = Math.Min(((float)base.Width - 34f) / (paper.Size.Width + 2f * PreviewAllowance), ((float)base.Height - 54f) / (paper.Size.Height + 2f * PreviewAllowance));
			if (num <= 0f)
			{
				return RectangleF.Empty;
			}
			float num2 = num * paper.Size.Width;
			float num3 = num * paper.Size.Height;
			return new RectangleF(((float)base.Width - num2) / 2f, ((float)base.Height - num3) / 2f, num2, num3);
		}
	}

	internal StickerPreview()
	{
		base.AccessibleName = "Sticker preview";
		DoubleBuffered = true;
		base.ResizeRedraw = true;
		BackColor = Color.White;
	}

	internal virtual void SetSticker(AppSettings value, StickerPaper geometry, bool paperReady)
	{
		SetJob(new LabelJob(value, Due, Review), geometry, paperReady);
	}

	internal void SetJob(LabelJob value, StickerPaper geometry, bool paperReady)
	{
		byte[] array = ((value.Oil == null) ? null : value.Oil.Logo);
		if (array != logoBytes)
		{
			if (logo != null)
			{
				logo.Dispose();
			}
			logo = Sticker.ReadLogo(array);
			logoBytes = array;
		}
		job = value;
		settings = value.Oil;
		Due = value.Due;
		paper = geometry;
		PaperReady = paperReady;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Rectangle rectangle = Rectangle.Inflate(base.ClientRectangle, 0, -10);
		if (rectangle.Width > 35 && rectangle.Height > 35 && job != null)
		{
			using (SolidBrush brush = new SolidBrush(Theme.Background))
			{
				graphics.FillRectangle(brush, rectangle);
			}
			RectangleF labelBounds = LabelBounds;
			float num = labelBounds.Width / paper.Size.Width;
			using (SolidBrush brush2 = new SolidBrush(Theme.Border))
			{
				graphics.FillRectangle(brush2, labelBounds.X + 2f, labelBounds.Y + 3f, labelBounds.Width, labelBounds.Height);
			}
			graphics.FillRectangle(Brushes.White, labelBounds);
			GraphicsState gstate = graphics.Save();
			graphics.SetClip(labelBounds);
			graphics.TranslateTransform(labelBounds.X, labelBounds.Y);
			graphics.ScaleTransform(num, num);
			RectangleF rect = paper.ReadingArea(job.Profile);
			graphics.IntersectClip(rect);
			graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			try
			{
				job.Draw(graphics, paper, rect.Location, logo);
			}
			catch (InvalidOperationException ex)
			{
				graphics.Restore(gstate);
				TextRenderer.DrawText(graphics, ex.Message, Font, rectangle, Theme.Error, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
				return;
			}
			graphics.Restore(gstate);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && logo != null)
		{
			logo.Dispose();
		}
		base.Dispose(disposing);
	}
}
