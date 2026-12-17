using System.Linq;

namespace ShopAssistantStickerUtility;

public class AppSettings : PrintProfile
{
	public string ShopName { get; set; }

	public string Address { get; set; }

	public string Phone { get; set; }

	public bool ShowNotes { get; set; }

	public string Notes { get; set; }

	public ServicePackage[] Packages { get; set; }

	public int Rounding { get; set; }

	public int DefaultPackage { get; set; }

	public PrintProfile KeyTag { get; set; }

	public PartsStore Generic { get; set; }

	public PartsStore[] Stores { get; set; }

	public byte[] Logo { get; set; }

	public bool LockLogoAspect { get; set; }

	public FieldPlacement[] Placements { get; set; }

	// Review sticker: link for the QR code, its wording and its own layout and printer.
	public string ReviewUrl { get; set; }

	public string ReviewHeading { get; set; }

	public string ReviewText { get; set; }

	public bool ReviewShowShop { get; set; }

	public PrintProfile Review { get; set; }

	public FieldPlacement[] ReviewPlacements { get; set; }

	internal const string DefaultReviewHeading = "HOW DID WE DO?";

	internal const string DefaultReviewText = "Scan to leave us a Google review";

	internal AppSettings Draft()
	{
		AppSettings appSettings = (AppSettings)MemberwiseClone();
		appSettings.Generic = Generic.Copy();
		appSettings.Stores = Stores.Select((PartsStore s) => s.Copy()).ToArray();
		return appSettings;
	}

	public AppSettings()
	{
		LockLogoAspect = true;
		ReviewShowShop = true;
		ReviewHeading = DefaultReviewHeading;
		ReviewText = DefaultReviewText;
		Generic = new PartsStore();
		Stores = new PartsStore[0];
		Packages = new ServicePackage[3]
		{
			new ServicePackage
			{
				Label = "Package 1",
				Miles = 3000
			},
			new ServicePackage
			{
				Label = "Package 2",
				Miles = 5000
			},
			new ServicePackage
			{
				Label = "Package 3",
				Miles = 7500
			}
		};
	}
}
