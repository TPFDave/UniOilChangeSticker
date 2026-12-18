using System.Drawing;

namespace ShopAssistantStickerUtility;

public class FieldPlacement
{
	public StickerField Field { get; set; }

	public float X { get; set; }

	public float Y { get; set; }

	public float Width { get; set; }

	public float Height { get; set; }

	public float FontToHeight { get; set; }

	internal RectangleF Resolve(RectangleF area)
	{
		return new RectangleF(area.X + X * area.Width, area.Y + Y * area.Height, Width * area.Width, Height * area.Height);
	}
}
