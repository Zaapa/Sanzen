using System.Collections.Generic;
using Godot;
using Sanzen.Core.Models;

namespace Sanzen.Gameplay;

/// <summary>
/// Le copie tinte dei materiali dei modelli (SNZ-121): due personaggi con la stessa tinta portano lo stesso materiale e la
/// stessa texture, e chi l'ha già preparata non la rifà mentre si gioca.
/// </summary>
public sealed class TintCache
{
    private readonly Dictionary<Texture2D, (Vector2I Size, byte[] Data)> _pixels = [];
    private readonly Dictionary<(StandardMaterial3D Source, string Tint), StandardMaterial3D> _tinted = [];

    /// <summary>Quante copie ha fatto.</summary>
    public int Count => _tinted.Count;

    /// <summary>I pixel di una texture, 4 byte RGBA ciascuno: non si cambiano.</summary>
    public byte[] Pixels(Texture2D texture) => Read(texture).Data;

    /// <summary>La copia tinta di <paramref name="source"/>, o lui stesso se non ha nessuno dei colori da cambiare.</summary>
    public StandardMaterial3D Get(StandardMaterial3D source, ModelTint tint)
    {
        if (_tinted.TryGetValue((source, tint.Key), out var known))
        {
            return known;
        }

        var (size, original) = Read(source.AlbedoTexture);
        var pixels = (byte[])original.Clone();
        var tinted = source;
        if (tint.Apply(pixels))
        {
            var texture = ImageTexture.CreateFromImage(Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgba8, pixels));
            tinted = (StandardMaterial3D)source.Duplicate();
            tinted.AlbedoTexture = texture;
            tinted.EmissionTexture = source.EmissionTexture is null ? null : texture;
        }

        _tinted.Add((source, tint.Key), tinted);
        return tinted;
    }

    private (Vector2I Size, byte[] Data) Read(Texture2D texture)
    {
        if (!_pixels.TryGetValue(texture, out var read))
        {
            using var image = texture.GetImage();
            image.ClearMipmaps();
            image.Convert(Image.Format.Rgba8);
            read = (image.GetSize(), image.GetData());
            _pixels.Add(texture, read);
        }

        return read;
    }
}
