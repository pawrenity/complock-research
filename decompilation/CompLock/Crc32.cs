using System.IO;

namespace CompLock;

internal static class Crc32
{
	private static readonly uint[] T = Table();

	private static uint[] Table()
	{
		uint[] array = new uint[256];
		for (uint num = 0u; num < 256; num++)
		{
			uint num2 = num;
			for (int i = 0; i < 8; i++)
			{
				num2 = (((num2 & 1) != 0) ? (0xEDB88320u ^ (num2 >> 1)) : (num2 >> 1));
			}
			array[num] = num2;
		}
		return array;
	}

	public static uint Update(uint crc, byte[] b, int n)
	{
		for (int i = 0; i < n; i++)
		{
			crc = T[(crc ^ b[i]) & 0xFF] ^ (crc >> 8);
		}
		return crc;
	}

	public static uint Of(byte[] b)
	{
		return Update(uint.MaxValue, b, b.Length) ^ 0xFFFFFFFFu;
	}

	public static uint OfFile(string path)
	{
		uint num = uint.MaxValue;
		byte[] array = new byte[131072];
		using (FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 131072, FileOptions.SequentialScan))
		{
			int n;
			while ((n = fileStream.Read(array, 0, array.Length)) > 0)
			{
				num = Update(num, array, n);
			}
		}
		return num ^ 0xFFFFFFFFu;
	}
}
