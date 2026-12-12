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
}
