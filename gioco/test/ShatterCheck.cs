using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Gameplay.Gathering;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 delle schegge di ciò che si rompe (SNZ-244), dentro <see cref="GatheringCheck"/>: rotto un distruttibile colpendolo, i pezzi e la
/// polvere ci sono, coi colori della texture del suo modello (un barile e un vaso non hanno gli stessi), non scendono sotto il pavimento e
/// spariscono nel tempo della voce. Dieci rotture insieme, la prova di prestazione: nascere e volare non creano memoria, e un fotogramma
/// costa poco (il migliore di alcuni giri, perché nei primi alloca il runtime).
/// </summary>
public static class ShatterCheck
{
    private const int Together = 10;
    private const int Frames = 60;
    private const int Rounds = 5;
    private const double MostMicroseconds = 1000;

    public static List<string> Run(ShatterBursts bursts, GatheringLook broken, IReadOnlyList<GatheringLook> breakables)
    {
        ArgumentNullException.ThrowIfNull(bursts);
        ArgumentNullException.ThrowIfNull(broken);
        var failures = new List<string>();
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"schegge: {failure}");
            }
        }

        var (shards, dust) = (bursts.Shards, bursts.Dust);
        var shatter = broken.Definition?.Shatter;
        Expect(shatter is not null, $"{broken.Key} si rompe senza schegge nei dati");
        Expect(bursts.Bursts >= 1 && bursts.LastKey == broken.Key, $"rotto {broken.Key}, le rotture mostrate sono {bursts.Bursts} (l'ultima {bursts.LastKey})");
        Expect(shards.Count > 0 && dust.Count > 0, $"rotto {broken.Key}, ci sono {shards.Count} pezzi e {dust.Count} cubetti di polvere");

        // I colori: tutti della texture del modello, e quelli dei pezzi fra questi.
        var colors = bursts.ColorsOf(broken) ?? [];
        var painted = TextureColors(broken);
        Expect(colors.Count > 0 && colors.All(painted.Contains), $"i colori dei pezzi {Names(colors)} non sono tutti della texture di {broken.Definition?.Piece.Value}");
        var shown = Enumerable.Range(0, shards.Count).Select(shards.ColorOf).ToList();
        Expect(shown.All(colors.Contains), $"ci sono pezzi di colori non del modello: {Names(shown.Except(colors))}");
        var others = breakables.Where(look => look.Definition?.Piece != broken.Definition?.Piece).Select(bursts.ColorsOf).FirstOrDefault(other => other is not null);
        Expect(others is null || !others.SequenceEqual(colors), $"un altro distruttibile ha gli stessi colori di {broken.Definition?.Piece.Value}: {Names(colors)}");

        // Volano: mai sotto il pavimento, e spariscono nel tempo della voce.
        var under = 0;
        var seconds = 0f;
        for (; seconds < (shatter?.Seconds ?? 2) + 0.5 && shards.Count + dust.Count > 0; seconds += 1f / 60)
        {
            shards._Process(1.0 / 60);
            dust._Process(1.0 / 60);
            under += Enumerable.Range(0, shards.Count).Count(index => shards.PlaceOf(index).Y < shards.FloorOf(index) - 0.001f);
        }

        Expect(under == 0, $"{under} volte un pezzo è sotto il pavimento");
        Expect(shards.Count == 0 && dust.Count == 0, $"dopo {seconds:0.0} s restano {shards.Count} pezzi e {dust.Count} cubetti di polvere");

        // Dieci rotture insieme.
        var all = breakables.Where(look => look.Definition?.Shatter is not null).ToList();
        if (all.Count == 0)
        {
            Expect(false, "nessun distruttibile con le schegge");
            return failures;
        }

        var (least, fastest, most) = (long.MaxValue, double.MaxValue, 0);
        for (var round = 0; round < Rounds; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.GetTimestamp();
            for (var index = 0; index < Together; index++)
            {
                bursts.Burst(all[index % all.Count]);
            }

            most = Math.Max(most, shards.Count + dust.Count);
            for (var frame = 0; frame < Frames; frame++)
            {
                shards._Process(1.0 / 60);
                dust._Process(1.0 / 60);
            }

            fastest = Math.Min(fastest, Stopwatch.GetElapsedTime(watch).TotalMicroseconds / Frames);
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            shards._Process(1000);
            dust._Process(1000);
        }

        // Quanti ne nascono con la grafica di adesso: a distanza visibile corta se ne vedono meno.
        var expected = Enumerable.Range(0, Together).Select(index => all[index % all.Count].Definition!.Shatter!)
            .Sum(shatter => Mathf.RoundToInt(shatter.Pieces * shards.Share) + Mathf.RoundToInt(shatter.Dust * dust.Share));
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"[test-game] schegge: colori di {broken.Definition?.Piece.Value} {Names(colors)}; {Together} rotture insieme, {most} cubetti, {fastest:0.0} µs e {(double)least / Frames:0.000} byte a fotogramma"));
        Expect(expected > 0 && most == expected, $"{Together} rotture insieme fanno {most} cubetti, attesi {expected}");
        Expect(least == 0, $"{Together} rotture e {Frames} fotogrammi allocano {least} byte");
        Expect(fastest < MostMicroseconds, $"con {Together} rotture insieme un fotogramma costa {fastest:0.0} µs");
        return failures;
    }

    // I colori opachi della texture del modello intero del posto.
    private static HashSet<Color> TextureColors(GatheringLook look)
    {
        var colors = new HashSet<Color>();
        var figure = look.Definition is { } definition ? look.GetNodeOrNull(definition.Piece.Value) : null;
        foreach (var node in figure?.FindChildren("*", nameof(MeshInstance3D), true, false) ?? [])
        {
            var mesh = (MeshInstance3D)node;
            for (var surface = 0; surface < mesh.GetSurfaceOverrideMaterialCount(); surface++)
            {
                if (mesh.GetActiveMaterial(surface) is not BaseMaterial3D { AlbedoTexture: { } texture })
                {
                    continue;
                }

                using var image = texture.GetImage();
                if (image.IsCompressed())
                {
                    image.Decompress();
                }

                image.Convert(Image.Format.Rgba8);
                for (var y = 0; y < image.GetHeight(); y++)
                {
                    for (var x = 0; x < image.GetWidth(); x++)
                    {
                        var pixel = image.GetPixel(x, y);
                        if (pixel.A8 >= 128)
                        {
                            colors.Add(Color.Color8((byte)pixel.R8, (byte)pixel.G8, (byte)pixel.B8));
                        }
                    }
                }
            }
        }

        return colors;
    }

    private static string Names(IEnumerable<Color> colors) => string.Join(", ", colors.Select(color => color.ToHtml(false)));
}
