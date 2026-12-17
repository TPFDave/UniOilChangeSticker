namespace ShopAssistantStickerUtility;

public class PrintProfile
{
	public string PrinterName { get; set; }

	public string PaperName { get; set; }

	public int PaperWidth { get; set; }

	public int PaperHeight { get; set; }

	public LabelOrientation Orientation { get; set; }

	public bool PreferNarrowLeftMargin { get; set; }

	public PrintProfile()
	{
		PreferNarrowLeftMargin = true;
	}

	internal PrintProfile Copy()
	{
		PrintProfile printProfile = new PrintProfile();
		printProfile.PrinterName = PrinterName;
		printProfile.PaperName = PaperName;
		printProfile.PaperWidth = PaperWidth;
		printProfile.PaperHeight = PaperHeight;
		printProfile.Orientation = Orientation;
		printProfile.PreferNarrowLeftMargin = PreferNarrowLeftMargin;
		return printProfile;
	}
}
