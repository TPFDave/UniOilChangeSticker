using System;
using System.Collections.Generic;
using System.Text;

namespace ShopAssistantStickerUtility;

// A small QR code encoder (byte mode, error correction level M, versions 1-40),
// following the QR code standard (ISO/IEC 18004). Medium correction keeps codes
// readable when a thermal label is a little smudged or curved.
internal sealed class QrCode
{
	// Error correction codewords per block and number of blocks, level M, versions 0-40.
	private static readonly int[] EccPerBlock =
	{
		-1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26,
		26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28
	};

	private static readonly int[] BlockCount =
	{
		-1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16,
		17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49
	};

	internal readonly int Version;

	internal readonly int Size;

	private readonly bool[,] modules;

	private readonly bool[,] function;

	// Row y, column x.
	internal bool this[int x, int y] => modules[y, x];

	internal static QrCode Encode(string text)
	{
		byte[] data = Encoding.UTF8.GetBytes(text ?? "");
		for (int version = 1; version <= 40; version++)
		{
			int capacityBits = DataCodewords(version) * 8;
			int countBits = version <= 9 ? 8 : 16;
			int used = 4 + countBits + data.Length * 8;
			if (used <= capacityBits)
			{
				return new QrCode(version, data);
			}
		}
		throw new InvalidOperationException("The link is too long for a QR code. Use the short link from your Google Business Profile.");
	}

	private QrCode(int version, byte[] data)
	{
		Version = version;
		Size = version * 4 + 17;
		modules = new bool[Size, Size];
		function = new bool[Size, Size];
		DrawFunctionPatterns();
		byte[] codewords = AddErrorCorrection(Pack(version, data));
		DrawCodewords(codewords);
		int best = 0;
		int bestPenalty = int.MaxValue;
		for (int mask = 0; mask < 8; mask++)
		{
			ApplyMask(mask);
			DrawFormatBits(mask);
			int penalty = Penalty();
			if (penalty < bestPenalty)
			{
				best = mask;
				bestPenalty = penalty;
			}
			ApplyMask(mask);
		}
		ApplyMask(best);
		DrawFormatBits(best);
	}

	private static int RawDataModules(int version)
	{
		int result = (16 * version + 128) * version + 64;
		if (version >= 2)
		{
			int align = version / 7 + 2;
			result -= (25 * align - 10) * align - 55;
			if (version >= 7)
			{
				result -= 36;
			}
		}
		return result;
	}

	private static int DataCodewords(int version)
	{
		return RawDataModules(version) / 8 - EccPerBlock[version] * BlockCount[version];
	}

	private static byte[] Pack(int version, byte[] data)
	{
		List<bool> bits = new List<bool>();
		Action<int, int> add = delegate(int value, int length)
		{
			for (int i = length - 1; i >= 0; i--)
			{
				bits.Add(((value >> i) & 1) != 0);
			}
		};
		add(4, 4);
		add(data.Length, version <= 9 ? 8 : 16);
		foreach (byte b in data)
		{
			add(b, 8);
		}
		int capacity = DataCodewords(version) * 8;
		add(0, Math.Min(4, capacity - bits.Count));
		add(0, (8 - bits.Count % 8) % 8);
		for (int pad = 0xEC; bits.Count < capacity; pad ^= 0xEC ^ 0x11)
		{
			add(pad, 8);
		}
		byte[] result = new byte[bits.Count / 8];
		for (int i = 0; i < bits.Count; i++)
		{
			if (bits[i])
			{
				result[i >> 3] |= (byte)(0x80 >> (i & 7));
			}
		}
		return result;
	}

	private byte[] AddErrorCorrection(byte[] data)
	{
		int blocks = BlockCount[Version];
		int eccLength = EccPerBlock[Version];
		int raw = RawDataModules(Version) / 8;
		int shortBlocks = blocks - raw % blocks;
		int shortLength = raw / blocks;
		byte[] divisor = Divisor(eccLength);
		List<byte[]> all = new List<byte[]>();
		int k = 0;
		for (int i = 0; i < blocks; i++)
		{
			int length = shortLength - eccLength + (i < shortBlocks ? 0 : 1);
			byte[] block = new byte[shortLength + 1];
			Array.Copy(data, k, block, 0, length);
			byte[] ecc = Remainder(data, k, length, divisor);
			k += length;
			Array.Copy(ecc, 0, block, block.Length - eccLength, eccLength);
			all.Add(block);
		}
		List<byte> result = new List<byte>(raw);
		for (int i = 0; i < shortLength + 1; i++)
		{
			for (int j = 0; j < all.Count; j++)
			{
				if (i != shortLength - eccLength || j >= shortBlocks)
				{
					result.Add(all[j][i]);
				}
			}
		}
		return result.ToArray();
	}

	private static byte[] Divisor(int degree)
	{
		byte[] result = new byte[degree];
		result[degree - 1] = 1;
		int root = 1;
		for (int i = 0; i < degree; i++)
		{
			for (int j = 0; j < degree; j++)
			{
				result[j] = Multiply(result[j], root);
				if (j + 1 < degree)
				{
					result[j] ^= result[j + 1];
				}
			}
			root = Multiply(root, 2);
		}
		return result;
	}

	private static byte[] Remainder(byte[] data, int start, int length, byte[] divisor)
	{
		byte[] result = new byte[divisor.Length];
		for (int n = start; n < start + length; n++)
		{
			int factor = data[n] ^ result[0];
			Array.Copy(result, 1, result, 0, result.Length - 1);
			result[result.Length - 1] = 0;
			for (int i = 0; i < result.Length; i++)
			{
				result[i] ^= Multiply(divisor[i], factor);
			}
		}
		return result;
	}

	private static byte Multiply(int x, int y)
	{
		int z = 0;
		for (int i = 7; i >= 0; i--)
		{
			z = (z << 1) ^ ((z >> 7) * 0x11D);
			z ^= ((y >> i) & 1) * x;
		}
		return (byte)z;
	}

	private void Set(int x, int y, bool dark)
	{
		modules[y, x] = dark;
		function[y, x] = true;
	}

	private void DrawFunctionPatterns()
	{
		for (int i = 0; i < Size; i++)
		{
			Set(6, i, i % 2 == 0);
			Set(i, 6, i % 2 == 0);
		}
		DrawFinder(3, 3);
		DrawFinder(Size - 4, 3);
		DrawFinder(3, Size - 4);
		int[] align = AlignmentPositions();
		for (int i = 0; i < align.Length; i++)
		{
			for (int j = 0; j < align.Length; j++)
			{
				bool corner = (i == 0 && j == 0) || (i == 0 && j == align.Length - 1) || (i == align.Length - 1 && j == 0);
				if (!corner)
				{
					for (int dy = -2; dy <= 2; dy++)
					{
						for (int dx = -2; dx <= 2; dx++)
						{
							Set(align[i] + dx, align[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
						}
					}
				}
			}
		}
		DrawFormatBits(0);
		if (Version >= 7)
		{
			int rem = Version;
			for (int i = 0; i < 12; i++)
			{
				rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
			}
			int bits = (Version << 12) | rem;
			for (int i = 0; i < 18; i++)
			{
				bool bit = ((bits >> i) & 1) != 0;
				int a = Size - 11 + i % 3;
				int b = i / 3;
				Set(a, b, bit);
				Set(b, a, bit);
			}
		}
	}

	private void DrawFinder(int x, int y)
	{
		for (int dy = -4; dy <= 4; dy++)
		{
			for (int dx = -4; dx <= 4; dx++)
			{
				int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
				int xx = x + dx;
				int yy = y + dy;
				if (xx >= 0 && xx < Size && yy >= 0 && yy < Size)
				{
					Set(xx, yy, distance != 2 && distance != 4);
				}
			}
		}
	}

	private int[] AlignmentPositions()
	{
		if (Version == 1)
		{
			return new int[0];
		}
		int count = Version / 7 + 2;
		int step = Version == 32 ? 26 : (Version * 4 + count * 2 + 1) / (count * 2 - 2) * 2;
		int[] result = new int[count];
		result[0] = 6;
		for (int i = count - 1, position = Size - 7; i >= 1; i--, position -= step)
		{
			result[i] = position;
		}
		return result;
	}

	private void DrawFormatBits(int mask)
	{
		// Level M has format value 0.
		int data = mask;
		int rem = data;
		for (int i = 0; i < 10; i++)
		{
			rem = (rem << 1) ^ ((rem >> 9) * 0x537);
		}
		int bits = ((data << 10) | rem) ^ 0x5412;
		Func<int, bool> bit = (int i) => ((bits >> i) & 1) != 0;
		for (int i = 0; i <= 5; i++)
		{
			Set(8, i, bit(i));
		}
		Set(8, 7, bit(6));
		Set(8, 8, bit(7));
		Set(7, 8, bit(8));
		for (int i = 9; i < 15; i++)
		{
			Set(14 - i, 8, bit(i));
		}
		for (int i = 0; i < 8; i++)
		{
			Set(Size - 1 - i, 8, bit(i));
		}
		for (int i = 8; i < 15; i++)
		{
			Set(8, Size - 15 + i, bit(i));
		}
		Set(8, Size - 8, dark: true);
	}

	private void DrawCodewords(byte[] data)
	{
		int i = 0;
		for (int right = Size - 1; right >= 1; right -= 2)
		{
			if (right == 6)
			{
				right = 5;
			}
			for (int vert = 0; vert < Size; vert++)
			{
				for (int j = 0; j < 2; j++)
				{
					int x = right - j;
					bool upward = ((right + 1) & 2) == 0;
					int y = upward ? Size - 1 - vert : vert;
					if (!function[y, x] && i < data.Length * 8)
					{
						modules[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
						i++;
					}
				}
			}
		}
	}

	private void ApplyMask(int mask)
	{
		for (int y = 0; y < Size; y++)
		{
			for (int x = 0; x < Size; x++)
			{
				bool invert;
				switch (mask)
				{
				case 0: invert = (x + y) % 2 == 0; break;
				case 1: invert = y % 2 == 0; break;
				case 2: invert = x % 3 == 0; break;
				case 3: invert = (x + y) % 3 == 0; break;
				case 4: invert = (x / 3 + y / 2) % 2 == 0; break;
				case 5: invert = x * y % 2 + x * y % 3 == 0; break;
				case 6: invert = (x * y % 2 + x * y % 3) % 2 == 0; break;
				default: invert = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
				}
				if (invert && !function[y, x])
				{
					modules[y, x] = !modules[y, x];
				}
			}
		}
	}

	// The standard's mask penalty: long runs, 2x2 blocks, finder look-alikes
	// and an uneven dark/light balance all cost points.
	private int Penalty()
	{
		int result = 0;
		int dark = 0;
		for (int pass = 0; pass < 2; pass++)
		{
			for (int a = 0; a < Size; a++)
			{
				int run = 1;
				for (int b = 0; b < Size; b++)
				{
					bool here = pass == 0 ? modules[a, b] : modules[b, a];
					if (b > 0)
					{
						bool before = pass == 0 ? modules[a, b - 1] : modules[b - 1, a];
						if (here == before)
						{
							run++;
							if (run == 5)
							{
								result += 3;
							}
							else if (run > 5)
							{
								result++;
							}
						}
						else
						{
							run = 1;
						}
					}
					if (b + 6 < Size && Finderish(pass, a, b))
					{
						result += 40;
					}
				}
			}
		}
		for (int y = 0; y < Size; y++)
		{
			for (int x = 0; x < Size; x++)
			{
				if (modules[y, x])
				{
					dark++;
				}
				if (x + 1 < Size && y + 1 < Size)
				{
					bool c = modules[y, x];
					if (c == modules[y, x + 1] && c == modules[y + 1, x] && c == modules[y + 1, x + 1])
					{
						result += 3;
					}
				}
			}
		}
		int total = Size * Size;
		int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
		result += Math.Max(0, k) * 10;
		return result;
	}

	// 1:1:3:1:1 dark-light pattern with four light modules on one side.
	private bool Finderish(int pass, int a, int b)
	{
		Func<int, bool> at = delegate(int i)
		{
			if (i < 0 || i >= Size)
			{
				return false;
			}
			return pass == 0 ? modules[a, i] : modules[i, a];
		};
		bool core = at(b) && !at(b + 1) && at(b + 2) && at(b + 3) && at(b + 4) && !at(b + 5) && at(b + 6);
		if (!core)
		{
			return false;
		}
		bool lightBefore = !at(b - 1) && !at(b - 2) && !at(b - 3) && !at(b - 4);
		bool lightAfter = !at(b + 7) && !at(b + 8) && !at(b + 9) && !at(b + 10);
		return lightBefore || lightAfter;
	}
}
