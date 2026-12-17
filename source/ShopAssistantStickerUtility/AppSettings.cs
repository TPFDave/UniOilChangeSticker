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
