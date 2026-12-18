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
    public static byte[]? LoadGroupKey(string path, out string? error) => LoadHex(path, RelayOpenRequest.GroupKeyLength, "della chiave del gruppo", out error);

    /// <summary>
    /// Le partite fisse (SNZ-295): il segreto (16 cifre esadecimali) e la chiave del server (32) dai loro file. Un file che manca o non
    /// è una chiave, o una chiave del server uguale a quella del gruppo (K-3), è un errore: il relay non parte. L'errore non riporta
    /// mai il contenuto dei file.
    /// </summary>
    public static IReadOnlyList<FixedMatch>? LoadFixedMatches(RelayOptions options, byte[] groupKey, out string? error)
    {
        var loaded = new List<FixedMatch>();
        foreach (var f in options.FixedMatches)
        {
            var secret = LoadHex(f.SecretFile, sizeof(ulong), $"del segreto della partita fissa {f.MatchNumber}", out error);
            if (secret is null)
            {
                return null;
            }

            var key = LoadHex(f.ServerKeyFile, RelayFixedRequest.ServerKeyLength, $"della chiave del server della partita fissa {f.MatchNumber}", out error);
            if (key is null)
            {
                return null;
            }

            if (System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(key, groupKey))
            {
                error = $"la chiave del server della partita fissa {f.MatchNumber} è uguale alla chiave del gruppo: crea una chiave del server sua (relay/README.md)";
                return null;
            }

            loaded.Add(new FixedMatch(f.MatchNumber, System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(secret), key, f.MaxLinks));
        }

        error = null;
        return loaded;
    }

    private static byte[]? LoadHex(string path, int bytes, string what, out string? error)
    {
        string text;
        try
        {
            text = File.ReadAllText(path).Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = $"file {what} non leggibile ({e.GetType().Name})";
            return null;
        }

        if (text.Length != bytes * 2 || !text.All(char.IsAsciiHexDigit))
        {
            error = $"il file {what} deve contenere {bytes * 2} cifre esadecimali ({bytes * 8} bit)";
            return null;
        }

        error = null;
        return Convert.FromHexString(text);
    }

    /// <summary>Al più una partita fissa nella Versione 1 (S-5), col numero diverso da 0, i due file e i legami da 1 a 8.</summary>
    private static string? ValidateFixedMatches(IReadOnlyList<FixedMatchOptions>? fixedMatches)
    {
        if (fixedMatches is null)
        {
            return "fixedMatches non può essere null";
        }

        if (fixedMatches.Count > 1)
        {
            return "fixedMatches: al più una partita fissa";
        }

        foreach (var f in fixedMatches)
        {
            if (f is null)
            {
                return "fixedMatches: una voce vuota";
            }

            if (f.MatchNumber == 0)
            {
                return "fixedMatches: matchNumber va da 1 a 4294967295";
            }

            if (string.IsNullOrWhiteSpace(f.SecretFile) || string.IsNullOrWhiteSpace(f.ServerKeyFile))
            {
                return "fixedMatches: secretFile e serverKeyFile sono obbligatori";
            }

            if (f.MaxLinks is < 1 or > RelayPending.MaxPorts)
            {
                return $"fixedMatches: maxLinks va da 1 a {RelayPending.MaxPorts}";
            }
        }

        return null;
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

        if (ValidateFixedMatches(o.FixedMatches) is { } fixedError)
        {
            return fixedError;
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
            _ when l.FixedLeaseHours is not (>= 2 and <= 168) => "limits.fixedLeaseHours va da 2 a 168 (il server rinnova ogni ora)",
            _ => null,
        };
    }
}
