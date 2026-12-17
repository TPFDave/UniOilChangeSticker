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
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShopAssistantStickerUtility", "settings.xml");
		MainWindow window = new MainWindow(new SettingsStore(path));
		if (first)
		{
			SingleInstance.Listen(delegate(string message)
			{
				try
				{
					window.BeginInvoke((Action)delegate
					{
						window.OpenLink(message, bringToFront: true);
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
}
