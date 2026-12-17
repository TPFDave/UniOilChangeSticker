using System.Drawing;

namespace ShopAssistantStickerUtility;

internal sealed class LabelJob
{
	internal readonly PrintProfile Profile;

	internal readonly AppSettings Oil;

	internal readonly string Text;

	internal readonly bool IsKeyTag;

	internal readonly long? Due;

	internal readonly bool IsReview;

	internal int Copies = 1;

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
			if (IsReview)
			{
				return "Review sticker";
			}
			return "Oil change sticker";
		}
	}

	internal LabelJob(AppSettings oil, long? due, bool review = false)
	{
		Oil = oil;
		Profile = review ? (oil.Review ?? oil) : oil;
		Due = due;
		IsReview = review;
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
			Sticker.Draw(graphics, new RectangleF(origin, paper.Printable.Size), Oil, logo, Due, IsReview);
		}
		else
		{
			Sticker.DrawQuickLabel(graphics, paper.Size, paper.ReadingArea(Profile), origin, Text, IsKeyTag);
		}
	}
}
