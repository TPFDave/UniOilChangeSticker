using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace ShopAssistantStickerUtility;

internal sealed class SettingsStore
{
	private readonly string path;

	private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(AppSettings));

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
		using XmlReader xmlReader = XmlReader.Create(path, ReaderSettings);
		return Read(xmlReader);
	}

	private static XmlReaderSettings ReaderSettings => new XmlReaderSettings
	{
		MaxCharactersInDocument = 3000000L
	};

	// A setup file (1.4.0) is the same XML as settings.xml, so a file exported on
	// one PC is checked the same way as this PC's own settings.
	internal static AppSettings ReadSetup(string xml)
	{
		using XmlReader xmlReader = XmlReader.Create(new StringReader(xml ?? ""), ReaderSettings);
		return Read(xmlReader);
	}

	internal static AppSettings ReadSetupFile(string file)
	{
		using XmlReader xmlReader = XmlReader.Create(file, ReaderSettings);
		return Read(xmlReader);
	}

	internal static void WriteSetupFile(AppSettings settings, string file)
	{
		string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
			{
				Serializer.Serialize(stream, settings);
			}
			if (File.Exists(file))
			{
				File.Delete(file);
			}
			File.Move(temp, file);
		}
		finally
		{
			if (File.Exists(temp))
			{
				File.Delete(temp);
			}
		}
	}

	// Keeps a copy of this PC's settings before a setup file replaces them.
	internal void Backup()
	{
		if (HasSettings)
		{
			File.Copy(path, Path.Combine(Path.GetDirectoryName(path), "settings-before-import.xml"), overwrite: true);
		}
	}

	private static AppSettings Read(XmlReader xmlReader)
	{
		AppSettings appSettings;
		try
		{
			appSettings = (AppSettings)Serializer.Deserialize(xmlReader);
		}
		catch (InvalidOperationException ex)
		{
			throw new InvalidDataException("This isn't a sticker setup file, or it is damaged.", ex);
		}
		if (appSettings.Stores == null)
		{
			appSettings.Stores = new PartsStore[0];
		}
		if (appSettings.Generic == null)
		{
			appSettings.Generic = new PartsStore();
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
				Serializer.Serialize(stream, settings);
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
