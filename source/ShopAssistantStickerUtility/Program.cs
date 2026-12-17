using System;
using System.IO;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal static class Program
{
	internal const string Title = "Shop Assistant Sticker Utility";

	[STAThread]
	private static void Main()
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShopAssistantStickerUtility", "settings.xml");
		Application.Run(new MainWindow(new SettingsStore(path)));
	}
}
