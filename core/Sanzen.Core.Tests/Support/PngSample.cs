using System.Buffers.Binary;
using System.IO.Compression;

namespace Sanzen.Core.Tests.Support;

/// <summary>Un PNG campione scritto a mano: ogni riga usa un filtro diverso, come fanno i programmi veri.</summary>
public static class PngSample
{
    public static readonly byte[] Clay = [0xcb, 0x99, 0x89, 0xff];

    /// <summary>Un PNG a 8 bit RGBA (RGB con <paramref name="colorType"/> 2); <paramref name="pixel"/> dà 4 byte.</summary>
    public static byte[] Create(
        int width, int height, Func<int, int, byte[]>? pixel = null, byte colorType = 6, byte bitDepth = 8, byte interlace = 0, byte[]? ancillary = null,
        bool breakChecksum = false)
    {
        var channels = colorType == 2 ? 3 : 4;
        var rows = new byte[height][];
        for (var y = 0; y < height; y++)
        {
            rows[y] = [.. Enumerable.Range(0, width).SelectMany(x => (pixel?.Invoke(x, y) ?? Clay).Take(channels))];
        }

        using var raw = new MemoryStream();
        using (var zlib = new ZLibStream(raw, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (var y = 0; y < height; y++)
            {
                zlib.Write(Filter(rows[y], y == 0 ? new byte[rows[y].Length] : rows[y - 1], channels, y % 5));
            }
        }

        // La somma di zlib sono gli ultimi 4 byte.
        var data = raw.ToArray();
        data[^1] ^= (byte)(breakChecksum ? 1 : 0);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = bitDepth;
        header[9] = colorType;
        header[12] = interlace;
        return
        [
            0x89, (byte)'P', (byte)'N', (byte)'G', 0x0d, 0x0a, 0x1a, 0x0a,
            .. Chunk("IHDR", header), .. ancillary is null ? [] : Chunk("tEXt", ancillary),
            .. Chunk("IDAT", data), .. Chunk("IEND", []),
        ];
    }

    private static byte[] Filter(byte[] row, byte[] above, int channels, int filter)
    {
        var filtered = new byte[row.Length + 1];
        filtered[0] = (byte)filter;
        for (var i = 0; i < row.Length; i++)
        {
            int left = i < channels ? 0 : row[i - channels], up = above[i], corner = i < channels ? 0 : above[i - channels];
            int a = Math.Abs(up - corner), b = Math.Abs(left - corner), c = Math.Abs(left + up - (2 * corner));
            var guess = filter switch
            {
                0 => 0,
                1 => left,
                2 => up,
                3 => (left + up) / 2,
                _ => a <= b && a <= c ? left : b <= c ? up : corner,
            };
            filtered[i + 1] = (byte)(row[i] - guess);
        }

        return filtered;
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), Crc(chunk.AsSpan(4, 4 + data.Length)));
        return chunk;
    }

    private static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xedb88320;
            }
        }

        return ~crc;
    }
}
