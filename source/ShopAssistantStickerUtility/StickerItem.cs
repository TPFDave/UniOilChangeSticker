using System.Drawing;

namespace ShopAssistantStickerUtility;

internal sealed class StickerItem
{
	internal readonly StickerField Field;

	internal readonly string Text;

	internal RectangleF Bounds;

	internal float FontSize;

	public string DisplayName
	{
		get
		{
			if (Field == StickerField.ShopName)
			{
				return "Shop name";
			}
			if (Field == StickerField.Heading)
			{
				return "Next oil change heading";
			}
			if (Field == StickerField.Mileage)
			{
				return "Next service mileage";
			}
			if (Field == StickerField.ReviewHeading)
			{
				return "Heading";
			}
			if (Field == StickerField.QrCode)
			{
				return "QR code";
			}
			if (Field == StickerField.ReviewText)
			{
				return "Review text";
			}
			return Field.ToString();
		}
	}

	internal StickerItem(StickerField field, string text, RectangleF bounds, float fontSize)
	{
		Field = field;
		Text = text;
		Bounds = bounds;
		FontSize = fontSize;
	}
}
