using System;
using System.IO;
using System.IO.Compression;

namespace UIFormStudio.ThirdParty.Ntreev
{
    internal static class PsdCompression
    {
        internal static byte[] Inflate(byte[] compressed, int expectedLength)
        {
            if (compressed.Length < 6 || (compressed[0] & 15) != 8
                || ((compressed[0] << 8) + compressed[1]) % 31 != 0 || (compressed[1] & 32) != 0)
                throw new InvalidDataException("Invalid PSD ZIP header.");
            var data = new byte[expectedLength];
            using (var input = new MemoryStream(compressed, 2, compressed.Length - 6))
            using (var inflater = new DeflateStream(input, CompressionMode.Decompress))
            {
                int offset = 0;
                while (offset < data.Length)
                {
                    int count = inflater.Read(data, offset, data.Length - offset);
                    if (count == 0) throw new InvalidDataException("Truncated PSD ZIP channel.");
                    offset += count;
                }
                if (inflater.ReadByte() != -1) throw new InvalidDataException("PSD ZIP channel exceeds its dimensions.");
            }
            uint low = 1, high = 0;
            foreach (byte sample in data) { low = (low + sample) % 65521; high = (high + low) % 65521; }
            int end = compressed.Length - 4;
            uint checksum = ((uint)compressed[end] << 24) | ((uint)compressed[end + 1] << 16)
                | ((uint)compressed[end + 2] << 8) | compressed[end + 3];
            if (((high << 16) | low) != checksum) throw new InvalidDataException("PSD ZIP checksum mismatch.");
            return data;
        }

        internal static void UndoPrediction(byte[] data, int width, int height, int depth)
        {
            int stride = checked(width * (depth / 8));
            var row = depth == 32 ? new byte[stride] : null;
            for (int y = 0; y < height; y++)
            {
                int start = y * stride;
                if (depth == 16)
                {
                    int previous = 0;
                    for (int x = 0; x < stride; x += 2)
                    {
                        previous = (previous + (data[start + x] << 8) + data[start + x + 1]) & 65535;
                        data[start + x] = (byte)(previous >> 8);
                        data[start + x + 1] = (byte)previous;
                    }
                }
                else
                {
                    for (int x = 1; x < stride; x++) data[start + x] = unchecked((byte)(data[start + x] + data[start + x - 1]));
                    if (depth != 32) continue;
                    Buffer.BlockCopy(data, start, row, 0, stride);
                    for (int x = 0; x < width; x++)
                        for (int b = 0; b < 4; b++) data[start + x * 4 + b] = row[b * width + x];
                }
            }
        }
    }
}
