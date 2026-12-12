namespace Sanzen.Net.Transport;

/// <summary>Lo stato della partita sul relay (<see cref="IRelayHost"/>).</summary>
public enum RelayHostStatus
{
    /// <summary>L'ospite ha mandato <c>OPEN</c> e aspetta la risposta (al più <c>relay.openTimeoutSeconds</c>).</summary>
    Opening,

    /// <summary>Il relay ha aperto la partita: il codice d'invito è di formato 2.</summary>
    Open,

    /// <summary>Non si è aperta o non c'è più: il codice d'invito torna al formato 1 e la UI dice perché.</summary>
    Failed,
}
