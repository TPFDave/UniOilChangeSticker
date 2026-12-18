using System;

namespace ShopAssistantStickerUtility;

internal sealed class LabelPreset
{
	internal readonly string Name;

	internal readonly string ButtonText;

	internal readonly Func<PrintProfile> Read;

	internal readonly Action<PrintProfile> Write;

	internal readonly Func<PrintProfile> Fallback;

	internal PrintProfile Profile => Read() ?? Fallback();

	internal LabelPreset(string name, Func<PrintProfile> read, Action<PrintProfile> write, Func<PrintProfile> fallback, string buttonText = null)
	{
		Name = name;
		ButtonText = buttonText;
		Read = read;
		Write = write;
		Fallback = fallback;
	}

	public override string ToString()
	{
		return Name;
	}
}
