using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace ShopAssistantStickerUtility;

internal sealed class SettingsStore
{
	private readonly string path;

	private readonly XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));

	internal bool HasSettings => File.Exists(path);

	internal SettingsStore(string path)
	{
		this.path = path;
	}

	internal AppSettings Load()
	{
		if (!HasSettings)
		{
			return new AppSettings();
		}
		using XmlReader xmlReader = XmlReader.Create(path, new XmlReaderSettings
		{
			MaxCharactersInDocument = 3000000L
		});
		AppSettings appSettings = (AppSettings)serializer.Deserialize(xmlReader);
		if (appSettings.Stores == null)
		{
			appSettings.Stores = new PartsStore[0];
		}
		if (Array.Exists(appSettings.Stores, (PartsStore s) => s == null || string.IsNullOrWhiteSpace(s.Name)))
		{
			throw new InvalidDataException("The saved store list contains an empty name.");
		}
		if (appSettings.Packages == null || appSettings.Packages.Length != 3 || Array.Exists(appSettings.Packages, (ServicePackage item) => item == null || item.Miles < 1 || string.IsNullOrWhiteSpace(item.Label)) || (appSettings.Rounding != 0 && appSettings.Rounding != 100 && appSettings.Rounding != 500) || appSettings.DefaultPackage < 0 || appSettings.DefaultPackage >= 3 || !Enum.IsDefined(typeof(LabelOrientation), appSettings.Orientation))
		{
			throw new InvalidDataException("The saved settings contain invalid package or rounding values.");
		}
		using (Sticker.ReadLogo(appSettings.Logo))
		{
		}
		return appSettings;
	}

	internal void Save(AppSettings settings)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		string sourceFileName = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream stream = new FileStream(sourceFileName, FileMode.CreateNew, FileAccess.Write))
			{
				serializer.Serialize(stream, settings);
			}
			if (File.Exists(path))
			{
				File.Replace(sourceFileName, path, null);
			}
			else
			{
				File.Move(sourceFileName, path);
			}
		}
		finally
		{
			if (File.Exists(sourceFileName))
			{
				File.Delete(sourceFileName);
			}
		}
	}
}
