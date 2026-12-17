using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Net;

/// <summary>
/// La modalità server (docs/proposte/SERVER_DEDICATO.md §2, prova tecnica SD-1, SNZ-291): il gioco avviato con
/// <c>--headless</c> e, dopo <c>--</c>, con <c>--server</c> apre una partita senza personaggio proprio, senza menu, come
/// l'ospite di oggi, e la apre anche sul relay. Gli argomenti di questa prova, provvisori finché SD-2 non porta
/// <c>server.json</c>:
/// <list type="bullet">
/// <item><c>--porta=&lt;n&gt;</c>: la porta UDP su cui ascolta (di base <see cref="DefaultPort"/>, non quella del gioco);</item>
/// <item><c>--indirizzo=&lt;ipv4&gt;</c>: dove ascolta (di base tutte le interfacce; le prove mettono il loopback);</item>
/// <item><c>--relay=&lt;ipv4&gt;:&lt;porta client&gt;:&lt;porta di controllo&gt;</c>: un altro relay al posto di quello di <c>parametri.json</c>;</item>
/// <item><c>--chiave-gruppo=&lt;file&gt;</c>: il file con la chiave del gruppo, al posto di quella delle impostazioni;</item>
/// <item><c>--nome=&lt;testo&gt;</c>: il nome della partita nuova, se nella cartella dei salvataggi non ce n'è una;</item>
/// <item><c>--invito=&lt;file&gt;</c>: dove scrivere il codice d'invito intero (di base <c>invito.txt</c> nella cartella dei
/// salvataggi): porta il segreto di partita, quindi nel registro non va mai.</item>
/// </list>
/// La cartella dei salvataggi resta quella di <c>--saves-dir=</c>.
/// </summary>
public sealed record ServerOptions(string Address, int Port, string? RelayAddress, int RelayClientPort, int RelayControlPort, string? GroupKeyFile, string CampaignName, string? InviteFile)
{
    /// <summary>L'argomento che accende la modalità server.</summary>
    public const string Argument = "--server";

    /// <summary>La porta di base del server (la 27450 è quella del gioco e del relay).</summary>
    public const int DefaultPort = 27480;

    /// <summary>Il nome di base della partita nuova del server.</summary>
    public const string DefaultCampaignName = "Sanzen";

    /// <summary>Se la riga di comando chiede la modalità server.</summary>
    public static bool IsRequested(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        foreach (var arg in args)
        {
            if (arg == Argument)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gli argomenti del server, o il motivo per cui non si leggono (l'avvio si ferma, invece di inventare un valore).</summary>
    public static (ServerOptions? Options, string? Error) Parse(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var options = new ServerOptions(NetworkSettings.AllInterfaces, DefaultPort, null, 0, 0, null, DefaultCampaignName, null);
        foreach (var arg in args)
        {
            var equals = arg.IndexOf('=', StringComparison.Ordinal);
            var (key, value) = equals < 0 ? (arg, string.Empty) : (arg[..equals], arg[(equals + 1)..]);
            switch (key)
            {
                case "--porta":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1024 or > 65535)
                    {
                        return (null, $"--porta non valida: «{value}» (da 1024 a 65535)");
                    }

                    options = options with { Port = port };
                    break;
                case "--indirizzo":
                    if (!IPAddress.TryParse(value, out var address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return (null, $"--indirizzo non valido: «{value}» (un IPv4)");
                    }

                    options = options with { Address = address.ToString() };
                    break;
                case "--relay":
                    var parts = value.Split(':');
                    if (parts.Length != 3 || !IPAddress.TryParse(parts[0], out var relay) || relay.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork
                        || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var clientPort) || clientPort is < 1 or > 65535
                        || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var controlPort) || controlPort is < 1 or > 65535)
                    {
                        return (null, $"--relay non valido: «{value}» (ipv4:porta client:porta di controllo)");
                    }

                    options = options with { RelayAddress = relay.ToString(), RelayClientPort = clientPort, RelayControlPort = controlPort };
                    break;
                case "--chiave-gruppo":
                    if (value.Length == 0)
                    {
                        return (null, "--chiave-gruppo senza file");
                    }

                    options = options with { GroupKeyFile = value };
                    break;
                case "--nome":
                    if (value.Trim().Length == 0)
                    {
                        return (null, "--nome vuoto");
                    }

                    options = options with { CampaignName = value };
                    break;
                case "--invito":
                    if (value.Length == 0)
                    {
                        return (null, "--invito senza file");
                    }

                    options = options with { InviteFile = value };
                    break;
                default:
                    // Gli altri argomenti (--server, --saves-dir, quelli di Godot) non sono di questa lettura.
                    break;
            }
        }

        return (options, null);
    }

    /// <summary>Il relay del server: quello dei parametri, o quello degli argomenti con gli stessi tempi.</summary>
    public RelayParameters? RelayFrom(RelayParameters? parameters) => RelayAddress is null
        ? parameters
        : parameters is null
            ? new RelayParameters(RelayAddress, RelayClientPort, RelayControlPort, 2.0, 5.0, 1.0)
            : parameters with { Address = RelayAddress, ClientPort = RelayClientPort, ControlPort = RelayControlPort };

    /// <summary>Dove ascolta: nessun client parte da qui, quindi niente indirizzo né porta locale per il client.</summary>
    public NetworkSettings Network => new(Address, Port, null, 0);
}
