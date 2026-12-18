using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>Un nodo sbloccato e i punti che è costato quando si è sbloccato (SNZ-345): se l'albero lo perde, tornano alla classe.</summary>
public readonly record struct UnlockedNode(ClassNodeId Node, int Cost);

/// <summary>
/// Come sta un personaggio con una classe (SNZ-345, D-90): i punti non spesi di quella classe e i nodi del suo albero già sbloccati, col
/// costo pagato per ognuno, che restano per sempre. Non cambia: ogni cambio è uno nuovo (<see cref="ClassBook"/>).
/// </summary>
public sealed class ClassStanding
{
    private readonly HashSet<ClassNodeId> _unlocked;

    public ClassStanding(int points, IEnumerable<UnlockedNode> unlocked)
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
    }

    /// <summary>Nessun punto e nessun nodo: com'è ogni classe che il personaggio non ha mai usato.</summary>
    public static ClassStanding None { get; } = new(0, []);

    /// <summary>I punti non spesi.</summary>
    public int Points { get; }

    /// <summary>I nodi sbloccati, nell'ordine in cui si sono sbloccati.</summary>
    public IReadOnlyList<ClassNodeId> Unlocked { get; }

    /// <summary>I nodi sbloccati col loro costo pagato, nello stesso ordine.</summary>
    public IReadOnlyList<UnlockedNode> Paid { get; }

    /// <summary>Se <paramref name="node"/> è sbloccato. Non alloca niente.</summary>
    public bool Has(ClassNodeId node) => _unlocked.Contains(node);
}
