using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Linq;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace ShopAssistantStickerUtility;

// Sharing one sticker setup across the shop's PCs (1.4.0). A setup file is this
// PC's settings.xml saved as "<shop> sticker setup.tpfsticker". It can be opened
// on another PC, or uploaded to ShopAssistant's Tools page, where the other PCs
// load it with tpfsticker://setup?from=<site>&shop=<id>&key=<key>.
internal static class SetupShare
{
	internal const string Extension = ".tpfsticker";

	// Program hands a double-clicked setup file to the window with this prefix.
	// Only a file named on the command line becomes such a message, never a link.
	internal const string FilePrefix = "setupfile:";

	private const int MaxBytes = 4 * 1024 * 1024;

	[DataContract]
	private sealed class Reply
	{
		[DataMember(Name = "xml")]
		public string Xml { get; set; }

		[DataMember(Name = "name")]
		public string Name { get; set; }

		[DataMember(Name = "error")]
		public string Error { get; set; }
	}

	internal static bool IsSetupFile(string arg)
	{
		return !string.IsNullOrEmpty(arg) && !StickerLink.IsLink(arg) && arg.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) && File.Exists(arg);
	}

	internal static string FileName(AppSettings settings)
	{
		string name = Regex.Replace(settings.ShopName ?? "", "[^A-Za-z0-9 &'().,-]+", " ").Trim();
		if (name.Length > 60)
		{
			name = name.Substring(0, 60).Trim();
		}
		return ((name.Length > 0) ? (name + " sticker setup") : "Sticker setup") + Extension;
	}

	// Only ShopAssistant's own sites (and a test copy on this PC) may hand over a setup.
	internal static Uri Site(string from)
	{
		if (!Uri.TryCreate(from ?? "", UriKind.Absolute, out Uri uri))
		{
			return null;
		}
		string host = uri.Host.ToLowerInvariant();
		bool hosted = uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && (host == "shopassistant-live.web.app" || host == "shopassistant-test.web.app" || host == "shopassistant-live.firebaseapp.com" || host == "shopassistant-test.firebaseapp.com");
		bool local = uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback;
		return (hosted || local) ? new Uri(uri.GetLeftPart(UriPartial.Authority) + "/") : null;
	}

	internal static bool ValidId(string value)
	{
		return value != null && Regex.IsMatch(value, "^[A-Za-z0-9_-]{1,80}$");
	}

	// Downloads the shop's setup from ShopAssistant. Returns the file's XML.
	internal static string Download(Uri site, string shop, string key)
	{
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(new Uri(site, "api/stickerSetupFetch"));
		request.Method = "POST";
		request.ContentType = "application/json";
		request.Timeout = 20000;
		request.ReadWriteTimeout = 20000;
		request.UserAgent = "ShopAssistantStickerUtility";
		request.AllowAutoRedirect = false;
		byte[] body = Encoding.UTF8.GetBytes("{\"shop\":\"" + shop + "\",\"key\":\"" + key + "\"}");
		using (Stream output = request.GetRequestStream())
		{
			output.Write(body, 0, body.Length);
		}
		Reply reply;
		try
		{
			using WebResponse response = request.GetResponse();
			reply = ReadReply(response);
		}
		catch (WebException ex) when (ex.Response != null)
		{
			Reply failure = null;
			try
			{
				failure = ReadReply(ex.Response);
			}
			catch (Exception)
			{
			}
			throw new InvalidDataException(failure?.Error ?? ex.Message);
		}
		if (string.IsNullOrEmpty(reply.Xml))
		{
			throw new InvalidDataException(reply.Error ?? "ShopAssistant has no sticker setup for this shop yet.");
		}
		return reply.Xml;
	}

	private static Reply ReadReply(WebResponse response)
	{
		using Stream input = response.GetResponseStream();
		using MemoryStream copy = new MemoryStream();
		byte[] buffer = new byte[65536];
		int read;
		while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
		{
			if (copy.Length + read > MaxBytes)
			{
				throw new InvalidDataException("The setup from ShopAssistant is larger than 4 MB.");
			}
			copy.Write(buffer, 0, read);
		}
		copy.Position = 0;
		return (Reply)new DataContractJsonSerializer(typeof(Reply)).ReadObject(copy);
	}

	// The file's setup, except printers: where the file names a printer this PC
	// doesn't have, this PC keeps its own printer for that sticker.
	internal static AppSettings Adopt(AppSettings current, AppSettings incoming, out bool keptPrinter)
	{
		HashSet<string> installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			foreach (string name in PrinterSettings.InstalledPrinters)
			{
				installed.Add(name);
			}
		}
		catch (Exception)
		{
		}
		bool kept = false;
		void Fix(PrintProfile into, PrintProfile here)
		{
			if (into == null || string.IsNullOrEmpty(into.PrinterName) || installed.Contains(into.PrinterName))
			{
				return;
			}
			string local = here?.PrinterName;
			into.PrinterName = (local != null && installed.Contains(local)) ? local : null;
			kept = true;
		}
		Fix(incoming, current);
		Fix(incoming.KeyTag, current.KeyTag ?? current);
		Fix(incoming.Review, current.Review ?? current);
		foreach (PartsStore store in new[] { incoming.Generic }.Concat(incoming.Stores))
		{
			if (store != null)
			{
				Fix(store.NewReturn, current);
				Fix(store.Core, current);
				Fix(store.Warranty, current);
			}
		}
		keptPrinter = kept;
		return incoming;
	}

	internal static string Summary(AppSettings incoming, string source)
	{
		StringBuilder text = new StringBuilder("Replace this PC's sticker setup with the one " + source + "?\n\n");
		if (!string.IsNullOrWhiteSpace(incoming.ShopName))
		{
			text.Append("Shop: ").Append(incoming.ShopName.Trim()).Append("\n");
		}
		text.Append("Stores: ").Append(incoming.Stores.Length).Append("\n");
		text.Append("Logo: ").Append((incoming.Logo != null && incoming.Logo.Length > 0) ? "yes" : "none").Append("\n");
		text.Append("Review link: ").Append(string.IsNullOrWhiteSpace(incoming.ReviewUrl) ? "none" : incoming.ReviewUrl).Append("\n");
		text.Append("\nLayouts, label sizes, packages and stores are replaced. Where the setup's printer isn't installed on this PC, this PC keeps its own printer. A copy of the old settings is kept.");
		return text.ToString();
	}
}
