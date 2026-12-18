using System;
using System.Collections.Generic;

namespace ShopAssistantStickerUtility;

// A tpfsticker:// link from ShopAssistant, for example
// tpfsticker://oil?vehicle=2015%20Ford%20F-150&ro=12345
// tpfsticker://keytag?ro=12345
// tpfsticker://review
// tpfsticker://shop?name=...&address=...&phone=...&logo=https://...&review=https://...
internal sealed class StickerLink
{
	internal const string Scheme = "tpfsticker";

	internal readonly string Action;

	private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	internal string this[string key]
	{
		get
		{
			values.TryGetValue(key, out string value);
			return value;
		}
	}

	private StickerLink(string action)
	{
		Action = action;
	}

	internal static bool IsLink(string text)
	{
		return text != null && text.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase);
	}

	internal static StickerLink Parse(string text)
	{
		if (!IsLink(text))
		{
			return null;
		}
		string rest = text.Substring(Scheme.Length + 1).TrimStart('/');
		int question = rest.IndexOf('?');
		string action = (question < 0 ? rest : rest.Substring(0, question)).Trim('/').ToLowerInvariant();
		StickerLink link = new StickerLink(action.Length == 0 ? "open" : action);
		if (question >= 0)
		{
			foreach (string pair in rest.Substring(question + 1).Split('&'))
			{
				if (pair.Length == 0)
				{
					continue;
				}
				int equals = pair.IndexOf('=');
				string key = Decode(equals < 0 ? pair : pair.Substring(0, equals));
				string value = equals < 0 ? "" : Decode(pair.Substring(equals + 1));
				link.values[key] = value.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
			}
		}
		return link;
	}

	private static string Decode(string value)
	{
		try
		{
			return Uri.UnescapeDataString(value.Replace('+', ' '));
		}
		catch (Exception)
		{
			return value;
		}
	}

	// Keeps text from a link to a sensible length.
	internal string Text(string key, int max)
	{
		string value = this[key];
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		return value.Length > max ? value.Substring(0, max) : value;
	}
}
