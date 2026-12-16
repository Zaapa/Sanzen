using System.Buffers.Binary;
using System.IO.Compression;

namespace Sanzen.Core.Models;

/// <summary>
/// Un'immagine in memoria, 4 byte RGBA per pixel, per righe dall'alto (SNZ-199): la texture letta da un PNG dei modelli
/// o l'icona di un oggetto da scrivere. Il PNG che scrive è sempre a 8 bit RGBA, senza filtri né pezzi in più.
/// </summary>
public sealed class RgbaImage
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

    public RgbaImage(int width, int height, byte[]? pixels = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        Pixels = pixels ?? new byte[width * height * 4];
        if (Pixels.Length != width * height * 4)
        {
            throw new ArgumentException($"{Pixels.Length} byte ≠ {width} × {height} × 4", nameof(pixels));
        }
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>I pixel, RGBA, per righe.</summary>
    public byte[] Pixels { get; }

    /// <summary>L'immagine di un PNG a 8 bit RGB o RGBA non interlacciato; <c>null</c> se il file non lo è o è rotto.</summary>
    public static RgbaImage? FromPng(byte[] file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (PngImage.Read(file) is not { IsEightBitColor: true, IsInterlaced: false } png || png.ReadPixels() is not { } pixels)
        {
            return null;
        }

        return new RgbaImage(png.Width, png.Height, pixels);
    }

    /// <summary>Il colore del pixel, RGBA.</summary>
    public ReadOnlySpan<byte> At(int x, int y) => Pixels.AsSpan(((y * Width) + x) * 4, 4);

    /// <summary>Vero se le due immagini hanno la stessa misura e gli stessi pixel.</summary>
    public bool SamePixels(RgbaImage other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Width == other.Width && Height == other.Height && Pixels.AsSpan().SequenceEqual(other.Pixels);
    }

    /// <summary>Il PNG dell'immagine: stessi pixel, stessi byte.</summary>
    public byte[] ToPng()
    {
        using var raw = new MemoryStream();
        using (var zlib = new ZLibStream(raw, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            for (var y = 0; y < Height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(Pixels, y * Width * 4, Width * 4);
            }
        }

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), Height);
        header[8] = 8;
        header[9] = 6;
        using var file = new MemoryStream();
        file.Write(Signature);
        WriteChunk(file, "IHDR"u8, header);
        WriteChunk(file, "IDAT"u8, raw.ToArray());
        WriteChunk(file, "IEND"u8, []);
        return file.ToArray();
    }

    private static void WriteChunk(MemoryStream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        var typed = new byte[4 + data.Length];
        type.CopyTo(typed);
        data.CopyTo(typed.AsSpan(4));
        file.Write(typed);
        BinaryPrimitives.WriteUInt32BigEndian(number, PngImage.Crc(typed));
        file.Write(number);
    }
}
