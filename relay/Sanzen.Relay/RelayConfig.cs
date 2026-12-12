using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Sanzen.Core.Net.Relay;

namespace Sanzen.Relay;

/// <summary>Legge e controlla la configurazione del relay e la chiave del gruppo.</summary>
public static class RelayConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    /// La configurazione dal testo JSON, o un errore in italiano. Un campo sconosciuto è un errore (una
    /// chiave scritta nel file di configurazione per sbaglio non passa in silenzio).
    /// </summary>
    public static RelayOptions? Parse(string json, out string? error)
    {
        RelayOptions? options;
        try
        {
            options = JsonSerializer.Deserialize<RelayOptions>(json, JsonOptions);
        }
        catch (JsonException e)
        {
            error = $"JSON non valido ({e.Path ?? "radice"}, riga {e.LineNumber + 1})";
            return null;
        }

        if (options is null)
        {
            error = "configurazione vuota";
            return null;
        }

        error = Validate(options);
        return error is null ? options : null;
    }

    /// <summary>
    /// La chiave del gruppo dal suo file: 32 cifre esadecimali (spazi e a capo intorno ammessi). L'errore
    /// non riporta mai il contenuto del file.
    /// </summary>
    public static byte[]? LoadGroupKey(string path, out string? error)
    {
        string text;
        try
        {
            text = File.ReadAllText(path).Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = $"file della chiave del gruppo non leggibile ({e.GetType().Name})";
            return null;
        }

        if (text.Length != RelayOpenRequest.GroupKeyLength * 2 || !text.All(char.IsAsciiHexDigit))
        {
            error = "il file della chiave del gruppo deve contenere 32 cifre esadecimali (128 bit)";
            return null;
        }

        error = null;
        return Convert.FromHexString(text);
    }

    private static string? Validate(RelayOptions o)
    {
        if (!IPAddress.TryParse(o.ListenAddress, out var address) || address.AddressFamily != AddressFamily.InterNetwork)
        {
            return "listenAddress deve essere un indirizzo IPv4";
        }

        int[] fixedPorts = [o.ClientPort, o.ControlPort, o.LinkPortFirst, o.LinkPortLast];
        if (fixedPorts.Any(p => p is < 1024 or > 65535))
        {
            return "le porte vanno da 1024 a 65535";
        }

        if (o.LinkPortLast < o.LinkPortFirst)
        {
            return "linkPortLast non può essere prima di linkPortFirst";
        }

        if (o.ClientPort == o.ControlPort || o.LinkPorts.Contains(o.ClientPort) || o.LinkPorts.Contains(o.ControlPort))
        {
            return "porta client, porta di controllo e porte di legame devono essere tutte diverse";
        }

        if (o.Enabled && string.IsNullOrWhiteSpace(o.GroupKeyFile))
        {
            return "groupKeyFile manca: il relay acceso vuole la chiave del gruppo";
        }

        var l = o.Limits;
        if (l is null)
        {
            return "limits non può essere null";
        }

        return (l.MaxMatches, l.MaxMatchesPerHostAddress, l.MaxLinksPerMatch) switch
        {
            ( < 1, _, _) => "limits.maxMatches deve essere almeno 1",
            (_, < 1, _) => "limits.maxMatchesPerHostAddress deve essere almeno 1",
            (_, _, < 1 or > RelayPending.MaxPorts) => $"limits.maxLinksPerMatch va da 1 a {RelayPending.MaxPorts}",
            _ when l.MatchMbitPerSecond is not (> 0 and <= 1000) => "limits.matchMbitPerSecond va da più di 0 a 1000",
            _ when l.IdleSeconds < 5 => "limits.idleSeconds deve essere almeno 5",
            _ when l.MaxMatchHours is not (> 0 and <= 168) => "limits.maxMatchHours va da più di 0 a 168",
            _ when l.RequestsPerSecond < 1 => "limits.requestsPerSecond deve essere almeno 1",
            _ when l.FailuresBeforeBlock < 1 => "limits.failuresBeforeBlock deve essere almeno 1",
            _ when l.FailureWindowSeconds < 1 => "limits.failureWindowSeconds deve essere almeno 1",
            _ when l.BlockMinutes < 1 => "limits.blockMinutes deve essere almeno 1",
            _ when l.ClockSkewSeconds is < 1 or > 600 => "limits.clockSkewSeconds va da 1 a 600",
            _ => null,
        };
    }
}
