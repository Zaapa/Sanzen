using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Le classi di un personaggio (SNZ-345, D-90): per ogni classe che ha punti o nodi sbloccati, il suo <see cref="ClassStanding"/>. Sta nel
/// <see cref="CharacterProgress"/>, quindi resta alla morte e al reset come il resto della crescita, e si salva in
/// <c>characters[].classes</c>. Non cambia: <see cref="With"/> ne dà uno nuovo, così chi lo confronta vede il cambio dal riferimento.
/// </summary>
public sealed class ClassBook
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

    /// <summary>Le classi che hanno punti o nodi, in ordine di ID (così il salvataggio è sempre lo stesso).</summary>
    public IReadOnlyList<KeyValuePair<ClassId, ClassStanding>> Standings =>
        [.. _standings.Where(pair => pair.Value.Points > 0 || pair.Value.Unlocked.Count > 0).OrderBy(pair => pair.Key.Value, StringComparer.Ordinal)];

    /// <summary>Come sta il personaggio con <paramref name="characterClass"/>; <see cref="ClassStanding.None"/> se non l'ha mai usata. Non alloca niente.</summary>
    public ClassStanding Of(ClassId characterClass) => _standings.TryGetValue(characterClass, out var standing) ? standing : ClassStanding.None;

    /// <summary>Un libro uguale a questo, con <paramref name="standing"/> per <paramref name="characterClass"/>; le altre classi non cambiano.</summary>
    public ClassBook With(ClassId characterClass, ClassStanding standing)
    {
        ArgumentNullException.ThrowIfNull(standing);
        return new ClassBook(_standings.Where(pair => pair.Key != characterClass).Append(new(characterClass, standing)));
    }
}
