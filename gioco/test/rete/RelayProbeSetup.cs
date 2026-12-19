using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using Sanzen.Boot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Save;
using Sanzen.Net;

namespace Sanzen.Tests.Net;

/// <summary>
/// R-3 (SNZ-68): il relay vero (<c>relay/Sanzen.Relay</c>, avviato da strumenti/test-relay-gioco su
/// 127.0.0.1) nella prova di sincronizzazione. Dai parametri della prova: indirizzo e porte del relay, la
/// chiave del gruppo di prova (scritta nelle impostazioni dell'ospite, come la scrive la persona nelle
/// Opzioni) e gli indirizzi «di rete locale» del client, che decidono l'ordine dei tentativi del formato 2
/// (<c>--lan=none</c>: subito il relay; <c>--lan=loopback</c>: prima il diretto, l'ospite è su 127.0.0.1).
/// </summary>
public static class RelayProbeSetup
{
    /// <summary>Se la prova passa dal relay vero (<c>--relay-address=…</c>).</summary>
    public static bool Enabled(ProbeOptions options) => options.Get("relay-address", string.Empty).Length > 0;

    /// <summary>La chiave di prova nelle impostazioni locali dell'ospite, prima che la scena principale le legga.</summary>
    public static void WriteGroupKey(ProbeOptions options)
    {
        var file = options.Get("group-key-file", string.Empty);
        if (file.Length == 0)
        {
            return;
        }

        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        if (!settings.IsSuccess || !store.Save(settings.Value with { GroupKey = Core.Net.Relay.GroupKey.Normalize(File.ReadAllText(file)) }).IsSuccess)
        {
            throw new InvalidOperationException("chiave del gruppo di prova non scritta nelle impostazioni");
        }
    }

    /// <summary>Il relay della prova nella sessione, e gli indirizzi di chi entra.</summary>
    public static void Configure(ProbeOptions options, Session session)
    {
        session.Relay = Parameters(options, options.RequireInt("relay-control-port"));
        IPAddress[] lan = options.Get("lan", "none") == "loopback" ? [IPAddress.Loopback] : [];
        session.JoinAddresses = () => lan;
    }

    /// <summary>
    /// I parametri del relay della prova, con la porta di controllo data (anche una dove nessuno ascolta); il tetto dell'attesa del gruppo
    /// (SNZ-405) da <c>--gather-seconds</c>, se no 10 s, come il segnaposto di <c>relay.gatherSeconds</c>.
    /// </summary>
    public static RelayParameters Parameters(ProbeOptions options, int controlPort) => new(
        options.Require("relay-address"),
        options.RequireInt("relay-client-port"),
        controlPort,
        2.0,
        5.0,
        double.Parse(options.Get("relay-poll", "1"), CultureInfo.InvariantCulture),
        double.Parse(options.Get("gather-seconds", "10"), CultureInfo.InvariantCulture));

    /// <summary>Le porte di legame del relay (<c>--relay-link-ports=prima-ultima</c>): un peer dell'ospite su una di queste è entrato via relay.</summary>
    public static bool IsLinkPort(ProbeOptions options, int port)
    {
        var range = options.Require("relay-link-ports").Split('-').Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        return port >= range[0] && port <= range[1];
    }
}
