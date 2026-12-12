namespace Sanzen.Core.Levels;

/// <summary>
/// Il caso dei luoghi (SplitMix64): solo conti su interi, quindi dallo stesso seme escono gli stessi numeri su ogni PC e con
/// ogni versione di .NET, cosa che <see cref="Random"/> non promette.
/// </summary>
internal struct LevelRandom
{
    private const ulong Step = 0x9E3779B97F4A7C15UL;

    private ulong _state;

    /// <summary>Un caso per ogni cosa del luogo: cambiare una cella non sposta ciò che è sparso nelle altre.</summary>
    public LevelRandom(int seed, int what, int x, int layer, int z)
    {
        _state = (ulong)seed;
        foreach (var part in (ReadOnlySpan<int>)[what, x, layer, z])
        {
            _state = Next() ^ (uint)part;
        }
    }

    public ulong Next()
    {
        var mixed = _state += Step;
        mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
        mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
        return mixed ^ (mixed >> 31);
    }

    /// <summary>Da 0 compreso a <paramref name="below"/> escluso.</summary>
    public int Below(int below) => (int)(Next() % (ulong)below);

    /// <summary>Da 0 compreso a 1 escluso, a passi di 1/4096: un <c>float</c> lo scrive esatto.</summary>
    public float Fraction() => (Next() >> 52) / 4096f;
}
