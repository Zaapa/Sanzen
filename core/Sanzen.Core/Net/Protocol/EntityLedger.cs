namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Le entità replicate della partita, dalla parte dell'ospite (T-010): ognuna col suo numero, che non si
/// riusa, il suo tipo e se si raccoglie. La raccolta è atomica (ARCHITETTURA §6.1): la prima richiesta
/// per un oggetto lo prende e lo toglie, ogni richiesta dopo riceve <see cref="ClaimResult.AlreadyTaken"/>
/// (rifiuto silenzioso). Chi ha preso che cosa resta scritto, per dirlo a chi arriva tardi.
/// </summary>
public sealed class EntityLedger
{
    private readonly Dictionary<int, (string Kind, bool Collectible)> _entities = [];
    private readonly Dictionary<int, int> _claims = [];
    private int _lastId;

    public int Count => _entities.Count;

    /// <summary>Una nuova entità; restituisce il suo numero.</summary>
    public int Add(string kind, bool collectible)
    {
        var id = ++_lastId;
        _entities[id] = (kind, collectible);
        return id;
    }

    public bool Contains(int id) => _entities.ContainsKey(id);

    public string? KindOf(int id) => _entities.TryGetValue(id, out var entity) ? entity.Kind : null;

    /// <summary>Toglie l'entità (un nemico ucciso, un oggetto che sparisce); <c>false</c> se non c'era.</summary>
    public bool Remove(int id) => _entities.Remove(id);

    /// <summary>Il peer <paramref name="peerId"/> chiede di raccogliere l'oggetto <paramref name="id"/>.</summary>
    public ClaimResult TryClaim(int id, int peerId)
    {
        if (_claims.ContainsKey(id))
        {
            return ClaimResult.AlreadyTaken;
        }

        if (!_entities.TryGetValue(id, out var entity))
        {
            return ClaimResult.Unknown;
        }

        if (!entity.Collectible)
        {
            return ClaimResult.NotCollectible;
        }

        _entities.Remove(id);
        _claims[id] = peerId;
        return ClaimResult.Claimed;
    }

    /// <summary>Chi ha preso l'oggetto, se è stato preso.</summary>
    public int? ClaimedBy(int id) => _claims.TryGetValue(id, out var peer) ? peer : null;
}
