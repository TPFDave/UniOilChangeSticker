using System;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace ShopAssistantStickerUtility;

// Keeps one window per Windows user. A second start (such as a tpfsticker://
// link clicked in ShopAssistant) hands its link to the open window and exits.
internal static class SingleInstance
{
	private const int MaxMessage = 16384;

	private static string PipeName
	{
		get
		{
			string user;
			try
			{
				user = WindowsIdentity.GetCurrent().User.Value;
			}
			catch (Exception)
			{
				user = Environment.UserName;
			}
			return "ShopAssistantStickerUtility-" + user;
		}
	}

	internal static string MutexName => "Local\\" + PipeName;

	[DllImport("user32.dll")]
	private static extern bool AllowSetForegroundWindow(int processId);

	internal static bool Send(string message)
	{
		try
		{
			try
			{
				AllowSetForegroundWindow(-1);
			}
			catch (Exception)
			{
			}
			using NamedPipeClientStream pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
			pipe.Connect(3000);
			byte[] bytes = Encoding.UTF8.GetBytes(message ?? "");
			if (bytes.Length > MaxMessage)
			{
				return false;
			}
			pipe.Write(bytes, 0, bytes.Length);
			pipe.Flush();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static void Listen(Action<string> received)
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			while (true)
			{
				try
				{
					using NamedPipeServerStream pipe = new NamedPipeServerStream(PipeName, PipeDirection.In, 1);
					pipe.WaitForConnection();
					using MemoryStream buffer = new MemoryStream();
					byte[] chunk = new byte[4096];
					int read;
					while ((read = pipe.Read(chunk, 0, chunk.Length)) > 0 && buffer.Length <= MaxMessage)
					{
						buffer.Write(chunk, 0, read);
					}
					if (buffer.Length <= MaxMessage)
					{
						received(Encoding.UTF8.GetString(buffer.ToArray()));
					}
				}
				catch (Exception)
				{
					Thread.Sleep(500);
				}
			}
		});
		thread.IsBackground = true;
		thread.Name = "Link listener";
		thread.Start();
	}
}
