using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal static class Program
{
	internal const string Title = "Shop Assistant Sticker Utility";

	[STAThread]
	private static void Main(string[] args)
	{
		string link = args.FirstOrDefault(StickerLink.IsLink);
		// A double-clicked setup file (1.4.0) goes to the window as an import.
		string setupFile = (link == null) ? args.FirstOrDefault(SetupShare.IsSetupFile) : null;
		if (setupFile != null)
		{
			link = SetupShare.FilePrefix + Path.GetFullPath(setupFile);
		}
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShopAssistantStickerUtility", "settings.xml");
		using Mutex mutex = new Mutex(initiallyOwned: true, SingleInstance.MutexName, out bool first);
		if (!first && SingleInstance.Send(link ?? (StickerLink.Scheme + "://open")))
		{
			return;
		}
		try
		{
			// Logo downloads from ShopAssistant links need TLS 1.2 on older Windows setups.
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch (NotSupportedException)
		{
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		// tpfsticker://review?print=1 and keytag?ro=…&print=1 print without showing the window.
		if (MainWindow.IsQuickPrint(link) && QuickPrint(path, StickerLink.Parse(link)))
		{
			return;
		}
		MainWindow window = new MainWindow(new SettingsStore(path));
		if (first)
		{
			SingleInstance.Listen(delegate(string message)
			{
				try
				{
					window.BeginInvoke((Action)delegate
					{
						window.OpenLink(message, bringToFront: !MainWindow.IsQuickPrint(message));
					});
				}
				catch (InvalidOperationException)
				{
				}
			});
		}
		if (link != null)
		{
			window.Shown += delegate
			{
				window.OpenLink(link, bringToFront: false);
			};
		}
		Application.Run(window);
		GC.KeepAlive(mutex);
	}

	// Prints one review sticker or key tag with the saved settings. Returns
	// false when something is missing, so the window opens and says what to fix.
	private static bool QuickPrint(string path, StickerLink link)
	{
		AppSettings settings;
		try
		{
			settings = new SettingsStore(path).Load();
		}
		catch (Exception)
		{
			return false;
		}
		bool keyTag = link.Action == "keytag";
		string number = link.Text("ro", 20);
		LabelJob job = keyTag ? new LabelJob(settings.KeyTag ?? settings, number, keyTag: true) : new LabelJob(settings, null, review: true);
		if ((keyTag ? number == null : string.IsNullOrWhiteSpace(settings.ReviewUrl)) || string.IsNullOrWhiteSpace(job.Profile.PrinterName))
		{
			return false;
		}
		try
		{
			StickerPrinter.Print(job);
		}
		catch (Exception ex)
		{
			MessageBox.Show("Could not print the " + (keyTag ? "key tag" : "review sticker") + ". " + ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		return true;
	}
}
