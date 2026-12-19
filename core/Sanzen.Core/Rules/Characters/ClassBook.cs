using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Le classi di un personaggio (SNZ-345, D-90): per ogni classe che ha punti o nodi sbloccati, il suo <see cref="ClassStanding"/>. Sta nel
/// <see cref="CharacterProgress"/>, quindi resta alla morte e al reset come il resto della crescita, e si salva in
/// <c>characters[].classes</c>. Non cambia: <see cref="With"/> ne dà uno nuovo. Due libri sono uguali se hanno le stesse classi coi
/// loro punti e nodi (<see cref="Standings"/>), qualunque sia l'oggetto: una classe senza punti né nodi vale quanto una che non c'è.
/// </summary>
public sealed class ClassBook : IEquatable<ClassBook>
{
    private readonly Dictionary<ClassId, ClassStanding> _standings;

    public ClassBook(IEnumerable<KeyValuePair<ClassId, ClassStanding>> standings)
    {
        ArgumentNullException.ThrowIfNull(standings);
        _standings = [];
        foreach (var (characterClass, standing) in standings)
        {
            ArgumentNullException.ThrowIfNull(standing);
            _standings[characterClass] = standing;
        }
    }

    /// <summary>Nessuna classe con punti o nodi: il personaggio appena creato.</summary>
    public static ClassBook Empty { get; } = new([]);

    /// <summary>Le classi che hanno punti, nodi o, dalla SNZ-351, una scelta dei posti, in ordine di ID (così il salvataggio è sempre lo stesso).</summary>
    public IReadOnlyList<KeyValuePair<ClassId, ClassStanding>> Standings =>
        [.. _standings.Where(pair => pair.Value.Points > 0 || pair.Value.Unlocked.Count > 0 || pair.Value.Slots is not null).OrderBy(pair => pair.Key.Value, StringComparer.Ordinal)];

    /// <summary>Come sta il personaggio con <paramref name="characterClass"/>; <see cref="ClassStanding.None"/> se non l'ha mai usata. Non alloca niente.</summary>
    public ClassStanding Of(ClassId characterClass) => _standings.TryGetValue(characterClass, out var standing) ? standing : ClassStanding.None;

    /// <summary>Un libro uguale a questo, con <paramref name="standing"/> per <paramref name="characterClass"/>; le altre classi non cambiano.</summary>
    public ClassBook With(ClassId characterClass, ClassStanding standing)
    {
        ArgumentNullException.ThrowIfNull(standing);
        return new ClassBook(_standings.Where(pair => pair.Key != characterClass).Append(new(characterClass, standing)));
    }

    public bool Equals(ClassBook? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        var mine = Standings;
        var theirs = other.Standings;
        return mine.Count == theirs.Count
            && mine.Zip(theirs).All(pair => pair.First.Key == pair.Second.Key && pair.First.Value.Equals(pair.Second.Value));
    }

    public override bool Equals(object? obj) => Equals(obj as ClassBook);

    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var (characterClass, standing) in Standings)
        {
            hash.Add(characterClass);
            hash.Add(standing);
        }

        return hash.ToHashCode();
    }
}
