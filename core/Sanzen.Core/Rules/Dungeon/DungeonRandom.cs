namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Il caso della composizione (SplitMix64, come quello dei luoghi): solo conti su interi, quindi dallo stesso seme escono gli stessi
/// numeri su ogni PC e con ogni versione di .NET, cosa che <see cref="Random"/> non promette.
/// </summary>
internal struct DungeonRandom
{
    private const ulong Step = 0x9E3779B97F4A7C15UL;

    private ulong _state;

    public DungeonRandom(long week, int floor, int attempt)
    {
        _state = unchecked((ulong)week);
        foreach (var part in (ReadOnlySpan<int>)[floor, attempt])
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

    /// <summary>Da <paramref name="least"/> a <paramref name="most"/>, estremi compresi.</summary>
    public int Between(int least, int most) => least + Below(most - least + 1);

    /// <summary>Da 0 compreso a 1 escluso, a passi di 1/2^24.</summary>
    public double Fraction() => (Next() >> 40) / (double)(1 << 24);

    /// <summary>Vero con probabilità <paramref name="chance"/>.</summary>
    public bool Chance(double chance) => Fraction() < chance;

    /// <summary>Uno a caso.</summary>
    public T Pick<T>(IReadOnlyList<T> items) => items[Below(items.Count)];
}
