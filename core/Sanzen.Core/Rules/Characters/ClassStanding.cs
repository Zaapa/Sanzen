using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Come sta un personaggio con una classe (SNZ-345, D-90): i punti non spesi di quella classe e i nodi del suo albero già sbloccati, che
/// restano per sempre. Non cambia: ogni cambio è uno nuovo (<see cref="ClassBook"/>).
/// </summary>
public sealed class ClassStanding
{
    private readonly HashSet<ClassNodeId> _unlocked;

    public ClassStanding(int points, IEnumerable<ClassNodeId> unlocked)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        ArgumentNullException.ThrowIfNull(unlocked);
        Points = points;
        Unlocked = [.. unlocked.Distinct()];
        _unlocked = [.. Unlocked];
    }

    /// <summary>Nessun punto e nessun nodo: com'è ogni classe che il personaggio non ha mai usato.</summary>
    public static ClassStanding None { get; } = new(0, []);

    /// <summary>I punti non spesi.</summary>
    public int Points { get; }

    /// <summary>I nodi sbloccati, nell'ordine in cui si sono sbloccati.</summary>
    public IReadOnlyList<ClassNodeId> Unlocked { get; }

    /// <summary>Se <paramref name="node"/> è sbloccato. Non alloca niente.</summary>
    public bool Has(ClassNodeId node) => _unlocked.Contains(node);
}
