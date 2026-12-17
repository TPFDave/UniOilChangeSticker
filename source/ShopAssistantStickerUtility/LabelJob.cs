using System.Drawing;

namespace ShopAssistantStickerUtility;

internal sealed class LabelJob
{
	internal readonly PrintProfile Profile;

	internal readonly AppSettings Oil;

	internal readonly string Text;

	internal readonly bool IsKeyTag;

	internal readonly long? Due;

	internal string Title
	{
		get
		{
			if (Oil == null)
			{
				if (!IsKeyTag)
				{
					return Text;
				}
				return "Key tag";
			}
			return "Oil change sticker";
		}
	}

	internal LabelJob(AppSettings oil, long? due)
	{
		Profile = (Oil = oil);
		Due = due;
	}

	internal LabelJob(PrintProfile profile, string text, bool keyTag = false)
	{
		Profile = profile;
		Text = text;
		IsKeyTag = keyTag;
	}

	internal void Draw(Graphics graphics, StickerPaper paper, PointF origin, Image logo)
	{
		if (Oil != null)
		{
			Sticker.Draw(graphics, new RectangleF(origin, paper.Printable.Size), Oil, logo, Due);
		}
		else
		{
			Sticker.DrawQuickLabel(graphics, paper.Size, paper.ReadingArea(Profile), origin, Text, IsKeyTag);
		}
	}
}
