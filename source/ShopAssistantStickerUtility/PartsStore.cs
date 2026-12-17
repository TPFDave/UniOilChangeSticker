namespace ShopAssistantStickerUtility;

public class PartsStore
{
	public string Name { get; set; }

	public PrintProfile NewReturn { get; set; }

	public PrintProfile Core { get; set; }

	public PrintProfile Warranty { get; set; }

	internal PartsStore Copy()
	{
		return (PartsStore)MemberwiseClone();
	}

	internal LabelPreset[] Buttons(AppSettings settings)
	{
		string text = (string.IsNullOrEmpty(Name) ? "" : (Name + " "));
		PartsStore parent = settings.Generic;
		return new LabelPreset[3]
		{
			new LabelPreset(text + "NEW RETURN", () => NewReturn, delegate(PrintProfile value)
			{
				NewReturn = value;
			}, delegate
			{
				object obj3;
				if (this != parent)
				{
					obj3 = parent.NewReturn;
					if (obj3 == null)
					{
						return settings;
					}
				}
				else
				{
					obj3 = settings;
				}
				return (PrintProfile)obj3;
			}, "Return"),
			new LabelPreset(text + "CORE", () => Core, delegate(PrintProfile value)
			{
				Core = value;
			}, delegate
			{
				object obj2;
				if (this != parent)
				{
					obj2 = parent.Core;
					if (obj2 == null)
					{
						return settings;
					}
				}
				else
				{
					obj2 = settings;
				}
				return (PrintProfile)obj2;
			}, "Core"),
			new LabelPreset(text + "WARRANTY", () => Warranty, delegate(PrintProfile value)
			{
				Warranty = value;
			}, delegate
			{
				object obj;
				if (this != parent)
				{
					obj = parent.Warranty;
					if (obj == null)
					{
						return settings;
					}
				}
				else
				{
					obj = settings;
				}
				return (PrintProfile)obj;
			}, "Warranty")
		};
	}
}
