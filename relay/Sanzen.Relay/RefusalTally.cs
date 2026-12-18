using System.Text;

namespace Sanzen.Relay;

/// <summary>I conteggi dei rifiuti dall'ultima riga riassuntiva.</summary>
internal sealed class RefusalTally
{
    private static readonly (RefusalKind Kind, string Label)[] Labels =
    [
        (RefusalKind.JoinBadSecret, "JOIN con partita o segreto sbagliati"),
        (RefusalKind.OpenBadKey, "aperture con chiave sbagliata o ripetute"),
        (RefusalKind.OpenClockSkew, "aperture fuori tempo"),
        (RefusalKind.BadHostToken, "richieste dell'ospite con gettone sbagliato"),
        (RefusalKind.InvalidRequest, "richieste non valide"),
        (RefusalKind.RateLimited, "richieste oltre il limite al secondo"),
        (RefusalKind.BlockedAddress, "richieste da indirizzi bloccati"),
        (RefusalKind.MatchesFull, "aperture con le partite al completo"),
        (RefusalKind.LinksFull, "JOIN con la partita al completo"),
        (RefusalKind.BandwidthDropped, "pacchetti scartati per il limite di banda"),
        (RefusalKind.UnknownSender, "pacchetti da mittenti sconosciuti"),
        (RefusalKind.AskBadSecret, "ASK con partita o segreto sbagliati"),
        (RefusalKind.ClaimBadKey, "CLAIM con numero o chiave del server sbagliati"),
        (RefusalKind.RenewBadKey, "RENEW con numero o chiave del server sbagliati"),
        (RefusalKind.ClaimClockSkew, "CLAIM o RENEW fuori tempo"),
        (RefusalKind.ClaimReplayed, "CLAIM o RENEW ripetuti"),
    ];

    private readonly long[] _counts = new long[Labels.Length];

    public void Add(RefusalKind kind) => _counts[(int)kind]++;

    public long Count(RefusalKind kind) => _counts[(int)kind];

    /// <summary>La riga riassuntiva dei conteggi diversi da zero, e li azzera; <c>null</c> se non ce n'è.</summary>
    public string? Flush()
    {
        var line = new StringBuilder();
        foreach (var (kind, label) in Labels)
        {
            var count = _counts[(int)kind];
            if (count == 0)
            {
                continue;
            }

            line.Append(line.Length == 0 ? string.Empty : "; ").Append(label).Append(' ').Append(count);
            _counts[(int)kind] = 0;
        }

        return line.Length == 0 ? null : line.ToString();
    }
}
