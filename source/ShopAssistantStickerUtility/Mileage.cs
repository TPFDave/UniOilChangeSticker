using System.Globalization;
using System.Text.RegularExpressions;

namespace ShopAssistantStickerUtility;

internal static class Mileage
{
	internal static readonly CultureInfo Format = CultureInfo.GetCultureInfo("en-US");

	internal static bool TryRead(string text, out int miles)
	{
		text = text.Trim();
		miles = 0;
		if (Regex.IsMatch(text, "\\A(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)\\z"))
		{
			return int.TryParse(text, NumberStyles.AllowThousands, Format, out miles);
		}
		return false;
	}

	internal static long Next(int current, int interval, int rounding)
	{
		long num = (long)current + (long)interval;
		if (rounding != 0)
		{
			return (num + rounding / 2) / rounding * rounding;
		}
		return num;
	}
}
