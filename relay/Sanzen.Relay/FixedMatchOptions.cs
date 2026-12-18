namespace Sanzen.Relay;

/// <summary>
/// Una partita fissa nella configurazione (<c>fixedMatches</c>, SNZ-295): il numero, che il server dedicato scrive in
/// <c>relayMatch</c> del suo <c>server.json</c>, e i due file del segreto (64 bit, 16 cifre esadecimali) e della chiave del server
/// (128 bit, 32 cifre esadecimali, diversa da quella del gruppo). Nessun valore segreto sta nella configurazione.
/// </summary>
public sealed record FixedMatchOptions
{
    /// <summary>Il numero della partita (32 bit, diverso da 0): va nel codice d'invito, e nessuna partita aperta con <c>OPEN</c> lo riceve.</summary>
    public uint MatchNumber { get; init; }

    /// <summary>Il file del segreto della partita: 16 cifre esadecimali. Cambiarlo (e riavviare il relay) revoca il codice d'invito.</summary>
    public string SecretFile { get; init; } = string.Empty;

    /// <summary>Il file della chiave del server: 32 cifre esadecimali, leggibile solo dal relay.</summary>
    public string ServerKeyFile { get; init; } = string.Empty;

    /// <summary>I legami della partita fissa: i 4 giocatori del server, che non è un giocatore.</summary>
    public int MaxLinks { get; init; } = 4;
}
