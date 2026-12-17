using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Runtime.InteropServices;

namespace ShopAssistantStickerUtility;

internal static class StickerPrinter
{
	private enum DeviceCap
	{
		HorizontalResolution = 8,
		VerticalResolution = 10,
		DpiX = 88,
		DpiY = 90,
		PageWidth = 110,
		PageHeight = 111,
		OffsetX = 112,
		OffsetY = 113
	}

	internal const string WindowsDefault = "(Windows default)";

	internal const string CustomPaper = "(Custom size)";

	[DllImport("gdi32.dll")]
	private static extern int GetDeviceCaps(IntPtr hdc, DeviceCap capability);

	internal static PrinterSettings ResolvePrinter(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new InvalidOperationException("Choose a printer in Settings before printing.");
		}
		PrinterSettings printerSettings = new PrinterSettings();
		if (name != "(Windows default)")
		{
			printerSettings.PrinterName = name;
		}
		if (!printerSettings.IsValid)
		{
			throw new InvalidOperationException("The selected printer is unavailable. Choose an installed printer in Settings.");
		}
		return printerSettings;
	}

	internal static PageSettings ResolvePage(PrinterSettings printer, PrintProfile settings)
	{
		PageSettings defaultPageSettings = printer.DefaultPageSettings;
		if (settings.PaperName == "(Custom size)")
		{
			IEnumerable<PaperSize> source = printer.PaperSizes.Cast<PaperSize>();
			defaultPageSettings.PaperSize = source.FirstOrDefault((PaperSize form) => form.Width == settings.PaperWidth && form.Height == settings.PaperHeight) ?? new PaperSize("Oil change sticker", settings.PaperWidth, settings.PaperHeight);
		}
		else if (!string.IsNullOrEmpty(settings.PaperName))
		{
			PaperSize paperSize = printer.PaperSizes.Cast<PaperSize>().FirstOrDefault((PaperSize form) => form.PaperName == settings.PaperName && form.Width == settings.PaperWidth && form.Height == settings.PaperHeight);
			if (paperSize == null)
			{
				throw new InvalidOperationException("The selected label size is unavailable on this printer. Choose a size in Settings.");
			}
			defaultPageSettings.PaperSize = paperSize;
		}
		if (settings.Orientation != 0)
		{
			defaultPageSettings.Landscape = settings.Orientation == LabelOrientation.Landscape;
		}
		defaultPageSettings.Color = false;
		defaultPageSettings.Margins = new Margins(0, 0, 0, 0);
		return defaultPageSettings;
	}

	internal static StickerPaper Preview(PrintProfile settings)
	{
		if (string.IsNullOrEmpty(settings.PrinterName))
		{
			return StickerPaper.ForStock(settings);
		}
		PrinterSettings printer = ResolvePrinter(settings.PrinterName);
		PageSettings pageSettings = ResolvePage(printer, settings);
		StickerPaper stickerPaper = TryMeasure(printer, pageSettings);
		VerifySize(stickerPaper, pageSettings.Bounds.Size);
		return stickerPaper ?? StickerPaper.FromPage(pageSettings);
	}

	internal static string Print(LabelJob job, string outputFile = null)
	{
		PrintProfile profile = job.Profile;
		PrinterSettings printerSettings = ResolvePrinter(profile.PrinterName);
		PageSettings page = ResolvePage(printerSettings, profile);
		Size expected = page.Bounds.Size;
		VerifySize(TryMeasure(printerSettings, page), expected);
		printerSettings.Copies = 1;
		if (outputFile != null)
		{
			printerSettings.PrintToFile = true;
			printerSettings.PrintFileName = outputFile;
		}
		Image logo = Sticker.ReadLogo((job.Oil == null) ? null : job.Oil.Logo);
		try
		{
			using PrintDocument printDocument = new PrintDocument();
			printDocument.DocumentName = job.Title;
			printDocument.PrinterSettings = printerSettings;
			printDocument.DefaultPageSettings = page;
			printDocument.PrintController = new StandardPrintController();
			int printed = 0;
			printDocument.PrintPage += delegate(object sender, PrintPageEventArgs args)
			{
				float dpiX;
				float dpiY;
				StickerPaper stickerPaper = ReadDevice(args.Graphics, out dpiX, out dpiY);
				VerifySize(stickerPaper, expected);
				args.Graphics.PageUnit = GraphicsUnit.Pixel;
				args.Graphics.ScaleTransform(dpiX / 100f, dpiY / 100f);
				DrawPage(args.Graphics, stickerPaper ?? StickerPaper.FromPage(page), job, logo);
				printed++;
				args.HasMorePages = printed < Math.Max(1, job.Copies);
			};
			try
			{
				printDocument.Print();
			}
			catch (ExternalException innerException)
			{
				throw new InvalidOperationException("Windows could not complete the job on " + printerSettings.PrinterName + ". Check the printer connection and Windows print queue.", innerException);
			}
		}
		finally
		{
			if (logo != null)
			{
				((IDisposable)logo).Dispose();
			}
		}
		return printerSettings.PrinterName;
	}

	internal static void DrawPage(Graphics graphics, StickerPaper paper, LabelJob job, Image logo)
	{
		GraphicsState gstate = graphics.Save();
		try
		{
			if (paper.TurnForReading(job.Profile))
			{
				graphics.TranslateTransform(paper.Printable.Width, paper.Printable.Height);
				graphics.ScaleTransform(-1f, -1f);
			}
			job.Draw(graphics, paper, PointF.Empty, logo);
		}
		finally
		{
			graphics.Restore(gstate);
		}
	}

	private static void VerifySize(StickerPaper paper, Size expected)
	{
		if (paper != null && (Math.Abs(paper.Size.Width - (float)expected.Width) > 8f || Math.Abs(paper.Size.Height - (float)expected.Height) > 8f))
		{
			throw new InvalidOperationException("The printer driver reported a different page size. Choose the roll's listed label size and orientation in Settings.");
		}
	}

	private static StickerPaper TryMeasure(PrinterSettings printer, PageSettings page)
	{
		try
		{
			using Graphics graphics = printer.CreateMeasurementGraphics(page);
			float dpiX;
			float dpiY;
			return ReadDevice(graphics, out dpiX, out dpiY);
		}
		catch (ExternalException)
		{
			return null;
		}
		catch (OutOfMemoryException)
		{
			return null;
		}
	}

	private static StickerPaper ReadDevice(Graphics graphics, out float dpiX, out float dpiY)
	{
		dpiX = graphics.DpiX;
		dpiY = graphics.DpiY;
		IntPtr hdc = graphics.GetHdc();
		try
		{
			int deviceCaps = GetDeviceCaps(hdc, DeviceCap.DpiX);
			int deviceCaps2 = GetDeviceCaps(hdc, DeviceCap.DpiY);
			int deviceCaps3 = GetDeviceCaps(hdc, DeviceCap.PageWidth);
			int deviceCaps4 = GetDeviceCaps(hdc, DeviceCap.PageHeight);
			int deviceCaps5 = GetDeviceCaps(hdc, DeviceCap.HorizontalResolution);
			int deviceCaps6 = GetDeviceCaps(hdc, DeviceCap.VerticalResolution);
			if (deviceCaps <= 0 || deviceCaps2 <= 0 || deviceCaps3 <= 0 || deviceCaps4 <= 0 || deviceCaps5 <= 0 || deviceCaps6 <= 0)
			{
				return null;
			}
			dpiX = deviceCaps;
			dpiY = deviceCaps2;
			StickerPaper stickerPaper = new StickerPaper();
			stickerPaper.Size = new SizeF((float)(deviceCaps3 * 100) / dpiX, (float)(deviceCaps4 * 100) / dpiY);
			stickerPaper.Printable = new RectangleF((float)(GetDeviceCaps(hdc, DeviceCap.OffsetX) * 100) / dpiX, (float)(GetDeviceCaps(hdc, DeviceCap.OffsetY) * 100) / dpiY, (float)(deviceCaps5 * 100) / dpiX, (float)(deviceCaps6 * 100) / dpiY);
			return stickerPaper;
		}
		finally
		{
			graphics.ReleaseHdc(hdc);
		}
	}
}
