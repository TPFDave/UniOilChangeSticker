using System;
using System.Drawing;
using System.Drawing.Printing;

namespace ShopAssistantStickerUtility;

internal sealed class StickerPaper
{
	internal SizeF Size;

	internal RectangleF Printable;

	internal bool TurnForReading(PrintProfile settings)
	{
		float num = Size.Width - Printable.Right;
		if (settings.PreferNarrowLeftMargin && Size.Width > Size.Height)
		{
			return Printable.Left - num > 1f;
		}
		return false;
	}

	internal RectangleF ReadingArea(PrintProfile settings)
	{
		if (!TurnForReading(settings))
		{
			return Printable;
		}
		return new RectangleF(Size.Width - Printable.Right, Size.Height - Printable.Bottom, Printable.Width, Printable.Height);
	}

	internal static StickerPaper FromPage(PageSettings page)
	{
		Rectangle bounds = page.Bounds;
		RectangleF printable = RectangleF.Intersect(bounds, page.PrintableArea);
		if (!(printable.Width > 0f) || !(printable.Height > 0f))
		{
			if (page.PrinterSettings.PrinterName.Equals("DYMO LabelWriter 450 Turbo", StringComparison.OrdinalIgnoreCase) && page.PaperSize.PaperName == "30252 Address" && page.PaperSize.Width == 109 && page.PaperSize.Height == 350)
			{
				float num = 109.666664f;
				StickerPaper stickerPaper = new StickerPaper();
				stickerPaper.Size = (page.Landscape ? new SizeF(350f, num) : new SizeF(num, 350f));
				stickerPaper.Printable = (page.Landscape ? new RectangleF(23f, 4f, 321f, 99.666664f) : new RectangleF(6f, 23f, 99.666664f, 321f));
				return stickerPaper;
			}
			printable = bounds;
		}
		StickerPaper stickerPaper2 = new StickerPaper();
		stickerPaper2.Size = bounds.Size;
		stickerPaper2.Printable = printable;
		return stickerPaper2;
	}

	internal static StickerPaper Placeholder()
	{
		StickerPaper stickerPaper = new StickerPaper();
		stickerPaper.Size = new SizeF(200f, 200f);
		stickerPaper.Printable = new RectangleF(0f, 0f, 200f, 200f);
		return stickerPaper;
	}

	internal static StickerPaper ForStock(PrintProfile settings)
	{
		if (settings.PaperWidth <= 0 || settings.PaperHeight <= 0)
		{
			return Placeholder();
		}
		SizeF size = ((settings.Orientation == LabelOrientation.Landscape) ? new SizeF(settings.PaperHeight, settings.PaperWidth) : new SizeF(settings.PaperWidth, settings.PaperHeight));
		StickerPaper stickerPaper = new StickerPaper();
		stickerPaper.Size = size;
		stickerPaper.Printable = new RectangleF(PointF.Empty, size);
		return stickerPaper;
	}
}
