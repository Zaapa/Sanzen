namespace Sanzen.Net;

/// <summary>Da dove prende lo stato un <see cref="ReplicatedBody"/> (T-010).</summary>
public enum BodyMode
{
    /// <summary>Sull'ospite: la radice la muove la logica dell'ospite, il componente la pubblica.</summary>
    Source,

    /// <summary>Sull'ospite: gli stati arrivano già controllati (il personaggio di un client) e si mostrano interpolati.</summary>
    Fed,

    /// <summary>Sul client: gli stati arrivano dall'ospite e si mostrano interpolati.</summary>
    Remote,

    /// <summary>Su tutti: l'entità sta ferma dov'è nata (un oggetto a terra); dopo la nascita non viaggia niente.</summary>
    Still,
}
