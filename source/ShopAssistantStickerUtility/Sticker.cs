using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace ShopAssistantStickerUtility;

internal static class Sticker
{
	internal static Image ReadLogo(byte[] bytes)
	{
		if (bytes == null || bytes.Length == 0)
		{
			return null;
		}
		using MemoryStream stream = new MemoryStream(bytes);
		using Image original = Image.FromStream(stream);
		return new Bitmap(original);
	}

	internal static byte[] ConvertLogo(string path)
	{
		using Image image = Image.FromFile(path);
		float num = Math.Min(1f, 500f / (float)Math.Max(image.Width, image.Height));
		using Bitmap bitmap = new Bitmap(Math.Max(1, (int)(num * (float)image.Width)), Math.Max(1, (int)(num * (float)image.Height)));
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(Color.Transparent);
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.DrawImage(image, 0, 0, bitmap.Width, bitmap.Height);
		}
		MakeMonochrome(bitmap);
		using MemoryStream memoryStream = new MemoryStream();
		bitmap.Save(memoryStream, ImageFormat.Png);
		return memoryStream.ToArray();
	}

	private static void MakeMonochrome(Bitmap image)
	{
		Color[] array = new Color[image.Width * image.Height];
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < image.Height; i++)
		{
			for (int j = 0; j < image.Width; j++)
			{
				Color pixel = image.GetPixel(j, i);
				array[i * image.Width + j] = pixel;
				flag |= LightnessOnWhite(pixel) < 170;
				flag2 |= pixel.A < 128;
			}
		}
		bool flag3 = !flag && flag2;
		for (int k = 0; k < image.Height; k++)
		{
			for (int l = 0; l < image.Width; l++)
			{
				Color pixel2 = array[k * image.Width + l];
				bool flag4 = (flag3 ? (pixel2.A >= 128) : (LightnessOnWhite(pixel2) < 170));
				image.SetPixel(l, k, flag4 ? Color.Black : Color.White);
			}
		}
	}

	private static int LightnessOnWhite(Color pixel)
	{
		int num = (299 * pixel.R + 587 * pixel.G + 114 * pixel.B) / 1000;
		return (pixel.A * num + (255 - pixel.A) * 255) / 255;
	}

	internal const string SampleReviewUrl = "Add your Google review link in Settings";

	internal static void Draw(Graphics graphics, RectangleF printable, AppSettings settings, Image logo, long? due, bool review = false)
	{
		foreach (StickerItem item in StickerLayout.Items(printable, settings, logo, due, review))
		{
			if (item.Field == StickerField.QrCode)
			{
				string url = (settings.ReviewUrl ?? "").Trim();
				DrawQr(graphics, QrCode.Encode(url.Length > 0 ? url : SampleReviewUrl), item.Bounds);
			}
			else if (item.Field == StickerField.Logo)
			{
				InterpolationMode interpolationMode = graphics.InterpolationMode;
				graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
				graphics.DrawImage(logo, item.Bounds);
				graphics.InterpolationMode = interpolationMode;
			}
			else
			{
				bool flag = SingleLine(item.Field);
				DrawText(graphics, item.Text, item.Bounds, item.FontSize, flag || item.Field == StickerField.ShopName, flag);
			}
		}
	}

	private static bool SingleLine(StickerField field)
	{
		return field == StickerField.Heading || field == StickerField.Mileage || field == StickerField.ReviewHeading;
	}

	internal static float TextWidth(Graphics graphics, StickerItem item)
	{
		bool flag = SingleLine(item.Field);
		return DrawText(graphics, item.Text, item.Bounds, item.FontSize, flag || item.Field == StickerField.ShopName, flag, paint: false);
	}

	// Black modules on white with a two-module quiet zone inside the box.
	internal static void DrawQr(Graphics graphics, QrCode code, RectangleF box)
	{
		float side = Math.Min(box.Width, box.Height);
		if (side <= 0f)
		{
			return;
		}
		float module = side / (code.Size + 4);
		float left = box.X + (box.Width - side) / 2f + 2f * module;
		float top = box.Y + (box.Height - side) / 2f + 2f * module;
		SmoothingMode smoothing = graphics.SmoothingMode;
		PixelOffsetMode offset = graphics.PixelOffsetMode;
		graphics.SmoothingMode = SmoothingMode.None;
		graphics.PixelOffsetMode = PixelOffsetMode.Half;
		for (int y = 0; y < code.Size; y++)
		{
			for (int x = 0; x < code.Size; x++)
			{
				if (code[x, y])
				{
					// Edges come from rounding shared lines so neighbors meet without gaps.
					float x0 = left + x * module;
					float y0 = top + y * module;
					graphics.FillRectangle(Brushes.Black, x0, y0, left + (x + 1) * module - x0, top + (y + 1) * module - y0);
				}
			}
		}
		graphics.SmoothingMode = smoothing;
		graphics.PixelOffsetMode = offset;
	}

	internal static void DrawQuickLabel(Graphics g, SizeF stock, RectangleF area, PointF origin, string text, bool keyTag)
	{
		GraphicsState gstate = g.Save();
		try
		{
			g.TranslateTransform(origin.X - area.X, origin.Y - area.Y);
			if (stock.Height > stock.Width)
			{
				g.TranslateTransform(stock.Width, 0f);
				g.RotateTransform(90f);
				area = new RectangleF(area.Top, stock.Width - area.Right, area.Height, area.Width);
				stock = new SizeF(stock.Height, stock.Width);
			}
			float num = Math.Min(area.Height, area.Width) * 0.045f;
			if (!keyTag)
			{
				RectangleF bounds = RectangleF.Inflate(area, 0f - num, 0f - num);
				DrawText(g, text, bounds, bounds.Height, bold: true, singleLine: true, paint: true, requireFit: true);
				return;
			}
			float num2 = stock.Width / 2f;
			float num3 = Math.Max(area.Left, stock.Width - area.Right) + num;
			float num4 = num2 - 2f * num3;
			if (num4 <= 0f)
			{
				throw new InvalidOperationException("The selected roll has too little room for two key tag faces.");
			}
			for (int i = 0; i < 2; i++)
			{
				RectangleF rectangleF = new RectangleF((float)i * num2 + num3, area.Top + num, num4, area.Height - 2f * num);
				RectangleF bounds2 = new RectangleF(rectangleF.Left, rectangleF.Top, rectangleF.Width, rectangleF.Height * 0.29f);
				RectangleF bounds3 = new RectangleF(rectangleF.Left, bounds2.Bottom, rectangleF.Width, rectangleF.Height - bounds2.Height);
				DrawText(g, "RO #", bounds2, bounds2.Height, bold: true, singleLine: true, paint: true, requireFit: true);
				DrawText(g, text, bounds3, bounds3.Height, bold: true, singleLine: true, paint: true, requireFit: true);
			}
		}
		finally
		{
			g.Restore(gstate);
		}
	}

	private static float DrawText(Graphics graphics, string value, RectangleF bounds, float maxSize, bool bold, bool singleLine, bool paint = true, bool requireFit = false)
	{
		if (string.IsNullOrWhiteSpace(value) || bounds.Width <= 0f || bounds.Height <= 0f)
		{
			return 0f;
		}
		using StringFormat stringFormat = new StringFormat(StringFormat.GenericTypographic);
		stringFormat.Alignment = StringAlignment.Center;
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		stringFormat.FormatFlags = StringFormatFlags.LineLimit | (singleLine ? StringFormatFlags.NoWrap : ((StringFormatFlags)0));
		float num = Math.Min(maxSize, bounds.Height);
		while (true)
		{
			using (Font font = new Font("Segoe UI", Math.Max(1f, num), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
			{
				SizeF sizeF = graphics.MeasureString(value, font, new SizeF(singleLine ? 10000f : bounds.Width, 10000f), stringFormat);
				if (!(sizeF.Width > bounds.Width) && !(sizeF.Height > bounds.Height))
				{
					goto IL_00ee;
				}
				if (!(num > 4f))
				{
					if (requireFit)
					{
						throw new InvalidOperationException("The text won't fit. Shorten it or choose a larger label.");
					}
					goto IL_00ee;
				}
				goto end_IL_008f;
				IL_00ee:
				if (paint)
				{
					graphics.DrawString(value, font, Brushes.Black, bounds, stringFormat);
				}
				return sizeF.Width;
				end_IL_008f:;
			}
			num *= 0.9f;
		}
	}
}
