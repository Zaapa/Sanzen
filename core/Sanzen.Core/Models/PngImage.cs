using System.Buffers.Binary;
using System.IO.Compression;

namespace Sanzen.Core.Models;

/// <summary>
/// Un PNG quanto basta a controllarlo (ARCHITETTURA §7.4, «Texture e materiali»), senza pacchetti: la misura e
/// il formato di ogni PNG; i pixel solo a 8 bit RGB o RGBA, non interlacciati.
/// </summary>
internal sealed class PngImage
{
    private const byte Rgb = 2;
    private const byte Rgba = 6;
    private const int HeaderLength = 13;

    // Lunghezza e tipo prima dei dati, CRC dopo.
    private const int ChunkHead = 8;
    private const int ChunkOverhead = ChunkHead + 4;

    private static readonly byte[] Signature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

    private readonly byte[] _file;
    private readonly int _channels;

    private PngImage(byte[] file, ReadOnlySpan<byte> header)
    {
        _file = file;
        Width = BinaryPrimitives.ReadInt32BigEndian(header);
        Height = BinaryPrimitives.ReadInt32BigEndian(header[4..]);
        byte bitDepth = header[8], colorType = header[9];
        IsEightBitColor = bitDepth == 8 && colorType is Rgb or Rgba;
        IsInterlaced = header[12] != 0;
        _channels = colorType == Rgba ? 4 : 3;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Vero se è a 8 bit per canale, RGB o RGBA.</summary>
    public bool IsEightBitColor { get; }

    public bool IsInterlaced { get; }

    /// <summary>L'immagine, o <c>null</c> se il file non comincia come un PNG.</summary>
    public static PngImage? Read(byte[] file)
    {
        var start = Signature.Length + ChunkHead;
        if (file.Length < start + HeaderLength
            || !file.AsSpan().StartsWith(Signature) || !file.AsSpan(Signature.Length + 4, 4).SequenceEqual("IHDR"u8))
        {
            return null;
        }

        var image = new PngImage(file, file.AsSpan(start, HeaderLength));
        return image.Width > 0 && image.Height > 0 ? image : null;
    }

    /// <summary>I pixel, 4 byte RGBA ciascuno per righe; <c>null</c> se i dati sono rotti (CRC e somma di zlib compresi) o mancano.</summary>
    public byte[]? ReadPixels()
    {
        if (!IsEightBitColor || IsInterlaced)
        {
            throw new InvalidOperationException("Si leggono solo i PNG a 8 bit RGB o RGBA non interlacciati.");
        }

        if (Data() is not { } data)
        {
            return null;
        }

        var stride = Width * _channels;
        var pixels = new byte[Width * Height * 4];
        byte[] above = new byte[stride], row = new byte[stride];
        try
        {
            using var zlib = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress);
            for (var y = 0; y < Height; y++)
            {
                var filter = zlib.ReadByte();
                if (filter is < 0 or > 4)
                {
                    return null;
                }

                zlib.ReadExactly(row);
                Unfilter(row, above, filter);
                for (var x = 0; x < Width; x++)
                {
                    var pixel = pixels.AsSpan(((y * Width) + x) * 4, 4);
                    pixel[3] = byte.MaxValue;
                    row.AsSpan(x * _channels, _channels).CopyTo(pixel);
                }

                (above, row) = (row, above);
            }

            // Arrivare in fondo fa controllare a zlib la sua somma.
            zlib.ReadByte();
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            return null;
        }

        return pixels;
    }

    // I dati compressi, dai pezzi IDAT in fila.
    private byte[]? Data()
    {
        using var data = new MemoryStream();
        var position = Signature.Length;
        while (position + ChunkOverhead <= _file.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(_file.AsSpan(position));
            if (length < 0 || length > _file.Length - position - ChunkOverhead)
            {
                return null;
            }

            var type = _file.AsSpan(position + 4, 4);
            var crc = BinaryPrimitives.ReadUInt32BigEndian(_file.AsSpan(position + ChunkHead + length));
            if (crc != Crc(_file.AsSpan(position + 4, 4 + length)))
            {
                return null;
            }

            if (type.SequenceEqual("IEND"u8))
            {
                return data.ToArray();
            }

            if (type.SequenceEqual("IDAT"u8))
            {
                data.Write(_file, position + ChunkHead, length);
            }

            position += length + ChunkOverhead;
        }

        return null;
    }

    internal static uint Crc(ReadOnlySpan<byte> bytes)
    {
        const uint polynomial = 0xedb88320;
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ polynomial;
            }
        }

        return ~crc;
    }

    private void Unfilter(byte[] row, byte[] above, int filter)
    {
        for (var i = 0; i < row.Length; i++)
        {
            int left = i < _channels ? 0 : row[i - _channels], up = above[i], corner = i < _channels ? 0 : above[i - _channels];
            row[i] += (byte)(filter switch
            {
                0 => 0,
                1 => left,
                2 => up,
                3 => (left + up) / 2,
                _ => Paeth(left, up, corner),
            });
        }
    }

    private static int Paeth(int left, int up, int corner)
    {
        int toLeft = Math.Abs(up - corner), toUp = Math.Abs(left - corner), toCorner = Math.Abs(left + up - (2 * corner));
        return toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner;
    }
}
