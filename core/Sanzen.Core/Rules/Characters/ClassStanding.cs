using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>Un nodo sbloccato e i punti che è costato quando si è sbloccato (SNZ-345): se l'albero lo perde, tornano alla classe.</summary>
public readonly record struct UnlockedNode(ClassNodeId Node, int Cost);

/// <summary>
/// Come sta un personaggio con una classe (SNZ-345, D-90): i punti non spesi di quella classe e i nodi del suo albero già sbloccati, col
/// costo pagato per ognuno, che restano per sempre; e dalla SNZ-351 la configurazione della classe, le abilità scelte per i posti della run
/// (<see cref="Slots"/>, <see cref="ClassLoadouts"/>). Non cambia: ogni cambio è uno nuovo (<see cref="ClassBook"/>). Due sono uguali se
/// hanno gli stessi punti e gli stessi nodi col loro costo, in qualunque ordine, e la stessa scelta dei posti.
/// </summary>
public sealed class ClassStanding : IEquatable<ClassStanding>
{
    private readonly HashSet<ClassNodeId> _unlocked;

    public ClassStanding(int points, IEnumerable<UnlockedNode> unlocked, IEnumerable<AbilityId?>? slots = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        ArgumentNullException.ThrowIfNull(unlocked);
        Points = points;
        _unlocked = [];
        var paid = new List<UnlockedNode>();
        foreach (var node in unlocked)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(node.Cost, nameof(unlocked));
            if (_unlocked.Add(node.Node))
            {
                paid.Add(node);
            }
        }

        Paid = paid;
        Unlocked = [.. paid.Select(node => node.Node)];
        Slots = slots is null ? null : [.. slots];
    }

    /// <summary>Nessun punto, nessun nodo e nessuna scelta dei posti: com'è ogni classe che il personaggio non ha mai usato.</summary>
    public static ClassStanding None { get; } = new(0, []);

    /// <summary>I punti non spesi.</summary>
    public int Points { get; }

    /// <summary>I nodi sbloccati, nell'ordine in cui si sono sbloccati.</summary>
    public IReadOnlyList<ClassNodeId> Unlocked { get; }

    /// <summary>I nodi sbloccati col loro costo pagato, nello stesso ordine.</summary>
    public IReadOnlyList<UnlockedNode> Paid { get; }

    /// <summary>
    /// Le abilità scelte alla gilda per i posti della run (SNZ-351), una per posto in ordine, coi posti vuoti a <c>null</c>; <c>null</c> se il
    /// personaggio non ha mai scelto, e allora i posti sono le abilità della classe (<see cref="ClassLoadouts.SlotsOf"/>).
    /// </summary>
    public IReadOnlyList<AbilityId?>? Slots { get; }

    /// <summary>Questa, coi posti <paramref name="slots"/>; punti e nodi restano.</summary>
    public ClassStanding WithSlots(IEnumerable<AbilityId?>? slots) => new(Points, Paid, slots);

    /// <summary>Se <paramref name="node"/> è sbloccato. Non alloca niente.</summary>
    public bool Has(ClassNodeId node) => _unlocked.Contains(node);

    public bool Equals(ClassStanding? other) =>
        other is not null && (ReferenceEquals(this, other) || (Points == other.Points && Paid.Count == other.Paid.Count && Paid.All(other.Paid.Contains)
            && (Slots is null ? other.Slots is null : other.Slots is not null && Slots.SequenceEqual(other.Slots))));

    public override bool Equals(object? obj) => Equals(obj as ClassStanding);

    /// <summary>Non dipende dall'ordine dei nodi, come <see cref="Equals(ClassStanding?)"/>.</summary>
    public override int GetHashCode()
    {
        var nodes = 0;
        foreach (var node in Paid)
        {
            nodes ^= node.GetHashCode();
        }

        return HashCode.Combine(Points, Paid.Count, nodes, Slots?.Count ?? -1);
    }
}
