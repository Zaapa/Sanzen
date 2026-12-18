using System.Buffers.Binary;

namespace Sanzen.Core.Rules.Guild;

/// <summary>
/// Il caso della bacheca (SNZ-366): SplitMix64 dal giocatore e dalla settimana, solo conti su interi, quindi dallo stesso seme escono gli stessi
/// annunci su ogni PC e con ogni versione di .NET, cosa che <see cref="Random"/> non promette.
/// </summary>
internal struct QuestRandom
{
    private const ulong Step = 0x9E3779B97F4A7C15UL;

    private ulong _state;

    public QuestRandom(Guid characterId, long week)
    {
        Span<byte> bytes = stackalloc byte[16];
        characterId.TryWriteBytes(bytes);
        _state = unchecked((ulong)week);
        _state = Next() ^ BinaryPrimitives.ReadUInt64LittleEndian(bytes[..8]);
        _state = Next() ^ BinaryPrimitives.ReadUInt64LittleEndian(bytes[8..]);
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
}
