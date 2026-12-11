using System.Globalization;

namespace Sanzen.Prova.Relay;

/// <summary>I parametri del relay di prova, da <c>--chiave=valore</c>: porte, partita e segreto li sceglie lo script.</summary>
public sealed record RelayOptions(
    int ClientPort,
    int ControlPort,
    int FirstLinkPort,
    int LastLinkPort,
    int JunkPort,
    uint Match,
    byte[] Secret,
    int HostEnetPort,
    int FullLinks,
    int JunkAfterBinds,
    double JunkDelaySec,
    double IdleExitSec,
    double TimeoutSec)
{
    public static RelayOptions Parse(string[] args)
    {
        var values = args.Where(a => a.StartsWith("--", StringComparison.Ordinal) && a.Contains('='))
            .ToDictionary(a => a[2..a.IndexOf('=')], a => a[(a.IndexOf('=') + 1)..], StringComparer.Ordinal);
        int Int(string key, int? fallback = null) => values.TryGetValue(key, out var v)
            ? int.Parse(v, CultureInfo.InvariantCulture)
            : fallback ?? throw new ArgumentException($"manca --{key}=...");
        double Real(string key, double fallback) => values.TryGetValue(key, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : fallback;
        var secret = Convert.FromHexString(values.GetValueOrDefault("secret") ?? throw new ArgumentException("manca --secret=... (16 cifre esadecimali)"));
        if (secret.Length != 8)
        {
            throw new ArgumentException("--secret: 8 byte (16 cifre esadecimali)");
        }

        var first = Int("link-port");
        var options = new RelayOptions(Int("client-port"), Int("control-port"), first, first + Int("links", 8) - 1, Int("junk-port"),
            uint.Parse(values.GetValueOrDefault("match") ?? throw new ArgumentException("manca --match=..."), CultureInfo.InvariantCulture),
            secret, Int("host-enet-port", 0), Int("full-links", 3), Int("junk-after", 3), Real("junk-delay", 3), Real("idle-exit", 3), Real("timeout", 300));
        foreach (var port in new[] { options.ClientPort, options.ControlPort, options.FirstLinkPort, options.LastLinkPort, options.JunkPort })
        {
            if (port is < 1024 or > 65535 or 27450)
            {
                throw new ArgumentException($"porta {port} non ammessa (1024-65535, mai la 27450 del gioco)");
            }
        }

        return options;
    }
}
