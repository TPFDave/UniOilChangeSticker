using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace ShopAssistantStickerUtility;

internal static class StickerLayout
{
	internal static FieldPlacement[] Placements(AppSettings settings, bool review)
	{
		return review ? settings.ReviewPlacements : settings.Placements;
	}

	internal static List<StickerItem> Items(RectangleF area, AppSettings settings, Image logo, long? due, bool review = false)
	{
		List<StickerItem> list = review ? ReviewItems(area, settings, logo) : OilItems(area, settings, logo, due);
		FieldPlacement[] placements = Placements(settings, review);
		foreach (StickerItem item in list)
		{
			FieldPlacement fieldPlacement = ((placements == null) ? null : placements.FirstOrDefault((FieldPlacement p) => p != null && p.Field == item.Field));
			if (fieldPlacement != null && fieldPlacement.Width > 0f && fieldPlacement.Height > 0f)
			{
				item.Bounds = fieldPlacement.Resolve(area);
				item.FontSize = fieldPlacement.FontToHeight * item.Bounds.Height;
				if (item.Field == StickerField.Logo && settings.LockLogoAspect)
				{
					item.Bounds = FitImage(item.Bounds, logo);
				}
				if (item.Field == StickerField.QrCode)
				{
					item.Bounds = Square(item.Bounds);
				}
			}
		}
		return list;
	}

	// Review sticker: optional shop name and logo, a heading, the QR code and a line of text.
	// Wide labels put the code on the left and the words beside it.
	private static List<StickerItem> ReviewItems(RectangleF area, AppSettings settings, Image logo)
	{
		List<StickerItem> list = new List<StickerItem>();
		float margin = Math.Min(5f, Math.Min(area.Width, area.Height) * 0.045f);
		RectangleF inner = RectangleF.Inflate(area, 0f - margin, 0f - margin);
		if (inner.Width <= 0f || inner.Height <= 0f)
		{
			return list;
		}
		string name = settings.ReviewShowShop ? (settings.ShopName ?? "").Trim() : "";
		Image mark = settings.ReviewShowShop ? logo : null;
		string heading = (settings.ReviewHeading ?? "").Trim();
		string text = (settings.ReviewText ?? "").Trim();
		bool wide = inner.Width > inner.Height * 1.35f;
		RectangleF words = inner;
		if (wide)
		{
			float side = inner.Height;
			list.Add(new StickerItem(StickerField.QrCode, "", new RectangleF(inner.X, inner.Y, side, side), 0f));
			words = new RectangleF(inner.X + side + 4f, inner.Y, inner.Width - side - 4f, inner.Height);
		}
		float shopHeight = (name.Length > 0 || mark != null) ? Math.Min(30f, words.Height * (wide ? 0.27f : 0.17f)) : 0f;
		float headingHeight = heading.Length > 0 ? Math.Min(30f, words.Height * (wide ? 0.3f : 0.14f)) : 0f;
		float textHeight = text.Length > 0 ? Math.Min(34f, words.Height * (wide ? 0.36f : 0.15f)) : 0f;
		float y = words.Y;
		if (shopHeight > 0f)
		{
			RectangleF bounds = new RectangleF(words.X, y, words.Width, shopHeight * 0.92f);
			if (mark != null)
			{
				float logoWidth = (name.Length == 0) ? words.Width : (words.Width * 0.3f);
				list.Add(new StickerItem(StickerField.Logo, "", FitImage(new RectangleF(words.X, y, logoWidth, bounds.Height), mark), 0f));
				bounds.X += logoWidth + 3f;
				bounds.Width -= logoWidth + 3f;
			}
			if (name.Length > 0)
			{
				list.Add(new StickerItem(StickerField.ShopName, name, bounds, 17f));
			}
			y += shopHeight;
		}
		if (headingHeight > 0f)
		{
			list.Add(new StickerItem(StickerField.ReviewHeading, heading, new RectangleF(words.X, y, words.Width, headingHeight), 16f));
			y += headingHeight;
		}
		if (wide)
		{
			if (textHeight > 0f)
			{
				list.Add(new StickerItem(StickerField.ReviewText, text, new RectangleF(words.X, y, words.Width, Math.Max(textHeight, words.Bottom - y)), 13f));
			}
		}
		else
		{
			float codeHeight = inner.Bottom - textHeight - y;
			list.Add(new StickerItem(StickerField.QrCode, "", Square(new RectangleF(inner.X, y + 1f, inner.Width, codeHeight - 2f)), 0f));
			if (textHeight > 0f)
			{
				list.Add(new StickerItem(StickerField.ReviewText, text, new RectangleF(inner.X, inner.Bottom - textHeight, inner.Width, textHeight), 12f));
			}
		}
		return list;
	}

	internal static RectangleF Square(RectangleF box)
	{
		float side = Math.Max(0f, Math.Min(box.Width, box.Height));
		return new RectangleF(box.X + (box.Width - side) / 2f, box.Y + (box.Height - side) / 2f, side, side);
	}

	private static List<StickerItem> OilItems(RectangleF area, AppSettings settings, Image logo, long? due)
	{
		List<StickerItem> list = new List<StickerItem>();
		float num = Math.Min(5f, Math.Min(area.Width, area.Height) * 0.045f);
		RectangleF rectangleF = RectangleF.Inflate(area, 0f - num, 0f - num);
		if (rectangleF.Width <= 0f || rectangleF.Height <= 0f)
		{
			return list;
		}
		string text = (settings.ShopName ?? "").Trim();
		string text2 = (settings.Address ?? "").Trim();
		string text3 = (settings.Phone ?? "").Trim();
		string text4 = (settings.ShowNotes ? (settings.Notes ?? "").Trim() : "");
		float num2 = ((text.Length > 0 || logo != null) ? Math.Min(36f, rectangleF.Height * 0.23f) : 0f);
		float num3 = ((text2.Length + text3.Length == 0) ? 0f : Math.Min(48f, rectangleF.Height * ((text4.Length == 0) ? 0.31f : 0.24f)));
		float num4 = ((text4.Length == 0) ? 0f : Math.Min(37f, rectangleF.Height * 0.19f));
		float num5 = rectangleF.Height - num2 - num3 - num4;
		float num6 = num5 * 0.31f;
		float num7 = rectangleF.Top + num2;
		RectangleF bounds = new RectangleF(rectangleF.X, rectangleF.Y, rectangleF.Width, num2 * 0.91f);
		if (logo != null)
		{
			float num8 = ((text.Length == 0) ? rectangleF.Width : (rectangleF.Width * 0.28f));
			RectangleF box = new RectangleF(rectangleF.X, rectangleF.Y, num8, bounds.Height);
			list.Add(new StickerItem(StickerField.Logo, "", FitImage(box, logo), 0f));
			bounds.X += num8 + 3f;
			bounds.Width -= num8 + 3f;
		}
		if (text.Length > 0)
		{
			list.Add(new StickerItem(StickerField.ShopName, text, bounds, 19f));
		}
		list.Add(new StickerItem(StickerField.Heading, "NEXT OIL CHANGE", new RectangleF(rectangleF.X, num7, rectangleF.Width, num6), 13f));
		string text5 = (due.HasValue ? (due.Value.ToString("N0", Mileage.Format) + " mi") : "--- mi");
		list.Add(new StickerItem(StickerField.Mileage, text5, new RectangleF(rectangleF.X, num7 + num6, rectangleF.Width, (num5 - num6) * 0.94f), 43f));
		float num9 = num7 + num5;
		int num10 = ((text2.Length != 0) ? text2.Split('\n').Length : 0);
		float num11 = ((text3.Length == 0) ? num3 : (num3 * (float)num10 / (float)(num10 + 1)));
		if (text2.Length > 0)
		{
			list.Add(new StickerItem(StickerField.Address, text2, new RectangleF(rectangleF.X, num9, rectangleF.Width, num11), 12f));
		}
		if (text3.Length > 0)
		{
			list.Add(new StickerItem(StickerField.Phone, text3, new RectangleF(rectangleF.X, num9 + num11, rectangleF.Width, num3 - num11), 12f));
		}
		if (text4.Length > 0)
		{
			list.Add(new StickerItem(StickerField.Notes, text4, new RectangleF(rectangleF.X, num9 + num3, rectangleF.Width, num4), 10f));
		}
		return list;
	}

	internal static RectangleF FitImage(RectangleF box, Image image)
	{
		float num = Math.Min(box.Width / (float)image.Width, box.Height / (float)image.Height);
		SizeF sizeF = new SizeF((float)image.Width * num, (float)image.Height * num);
		return new RectangleF(box.X + (box.Width - sizeF.Width) / 2f, box.Y + (box.Height - sizeF.Height) / 2f, sizeF.Width, sizeF.Height);
	}
}
