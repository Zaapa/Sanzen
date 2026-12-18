using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sanzen.Core.Common;

namespace Sanzen.Core.Save;

/// <summary>
/// Le impostazioni del server dedicato, <c>server.json</c> nella sua cartella (docs/proposte/SERVER_DEDICATO.md §2.3, SNZ-292): un
/// file che la persona apre col Blocco note. Ogni campo ha il suo valore di base salvo <c>schemaVersion</c>; un campo sconosciuto o
/// sbagliato ferma l'avvio col suo motivo, invece di partire con valori inventati. Nessun segreto sta qui: la chiave sta nel file
/// di <see cref="RelayKeyFile"/>.
/// </summary>
/// <param name="CampaignId">La partita da tenere; <c>null</c> per <c>"nuova"</c>: il server la crea e scrive qui il suo id (§3.3).</param>
/// <param name="CampaignName">Il nome della partita nuova.</param>
/// <param name="Port">La porta UDP locale del peer ENet, da cui il server parla col relay: non si apre nel firewall.</param>
/// <param name="BindAddress">L'indirizzo locale del peer ENet (U-7): <c>0.0.0.0</c> (tutte le interfacce) o un IPv4, per esempio il loopback se il relay sta sulla stessa macchina.</param>
/// <param name="RelayKeyFile">Il file con la chiave del server, che prende la partita fissa sul relay (S-1); relativo alla cartella del server.</param>
/// <param name="RelayMatch">
/// Il numero della partita fissa del relay (<c>fixedMatches</c> nella sua configurazione; SD-11, SNZ-295). Il server non parte senza:
/// si entra solo da lì, e il codice d'invito non cambia.
/// </param>
/// <param name="RelayAddress">L'IPv4 del relay; <c>null</c>: quello di <c>parametri.json</c>.</param>
/// <param name="RelayClientPort">La porta dei client del relay; <c>null</c>: quella di <c>parametri.json</c>.</param>
/// <param name="RelayControlPort">La porta di controllo del relay; <c>null</c>: quella di <c>parametri.json</c>.</param>
/// <param name="AcceptNewMembers">Se chi non è membro della partita può entrare e creare un personaggio (§4.2).</param>
/// <param name="AutosaveMinutes">Ogni quanti minuti reali il server salva, se c'è qualcuno o se qualcosa è cambiato (§3.1).</param>
/// <param name="BackupsKept">Quante copie di riserva recenti tenere (§3.2), più una al giorno per <see cref="ServerBackups.DailyDays"/> giorni.</param>
/// <param name="PauseWhenEmpty">Se il mondo si ferma quando non c'è nessuno (§5, D-85).</param>
public sealed record ServerConfig(
    Guid? CampaignId,
    string CampaignName,
    int Port,
    string BindAddress,
    string RelayKeyFile,
    uint? RelayMatch,
    string? RelayAddress,
    int? RelayClientPort,
    int? RelayControlPort,
    bool AcceptNewMembers,
    double AutosaveMinutes,
    int BackupsKept,
    bool PauseWhenEmpty)
{
    /// <summary>La versione della forma del file.</summary>
    public const int CurrentSchemaVersion = 1;

    public const string FileName = "server.json";

    /// <summary>Il valore di <c>campaign</c> che chiede una partita nuova.</summary>
    public const string NewCampaign = "nuova";

    /// <summary>La porta di base del server (la 27450 è del gioco e del relay).</summary>
    public const int DefaultPort = 27480;

    public const string DefaultCampaignName = "Sanzen";
    public const string DefaultKeyFile = "chiave-server";
    public const string AllInterfaces = "0.0.0.0";
    public const double DefaultAutosaveMinutes = 5;
    public const int DefaultBackupsKept = 48;

    /// <summary>Il più breve intervallo dei salvataggi (6 s, per le prove) e il più lungo (un giorno).</summary>
    public const double MinAutosaveMinutes = 0.1;

    public const double MaxAutosaveMinutes = 1440;
    public const int MaxBackupsKept = 1000;

    /// <summary>Il codice dell'errore: il file non va bene, e l'avvio si ferma.</summary>
    public const string Invalid = "server_config_invalid";

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>Le impostazioni di base, con la partita nuova.</summary>
    public static ServerConfig Default { get; } = new(
        null, DefaultCampaignName, DefaultPort, AllInterfaces, DefaultKeyFile, null, null, null, null, true, DefaultAutosaveMinutes, DefaultBackupsKept, true);

    /// <summary>Le impostazioni scritte nel testo, o tutti i motivi per cui non vanno bene.</summary>
    public static Result<ServerConfig> Read(string? text)
    {
        JsonObject root;
        try
        {
            if (JsonNode.Parse(text ?? string.Empty, documentOptions: DocumentOptions) is not JsonObject parsed)
            {
                return Fail("la radice non è un oggetto JSON");
            }

            root = parsed;
        }
        catch (JsonException exception)
        {
            return Fail($"JSON non valido: {exception.Message}");
        }

        var errors = new List<Error>();
        var config = Default;
        if (!root.ContainsKey("schemaVersion"))
        {
            errors.Add(Problem("schemaVersion manca"));
        }

        foreach (var (name, node) in root)
        {
            switch (name)
            {
                case "schemaVersion":
                    if (Integer(node) != CurrentSchemaVersion)
                    {
                        errors.Add(Problem($"schemaVersion deve essere {CurrentSchemaVersion}"));
                    }

                    break;
                case "campaign":
                    var campaign = Text(node);
                    if (campaign == NewCampaign)
                    {
                        config = config with { CampaignId = null };
                    }
                    else if (campaign is not null && Guid.TryParseExact(campaign, "D", out var id) && id != Guid.Empty)
                    {
                        config = config with { CampaignId = id };
                    }
                    else
                    {
                        errors.Add(Problem($"campaign deve essere \"{NewCampaign}\" o l'id di una partita"));
                    }

                    break;
                case "campaignName":
                    var title = Text(node);
                    if (!CampaignStore.IsValidName(title))
                    {
                        errors.Add(Problem("campaignName deve essere un nome non vuoto"));
                    }
                    else
                    {
                        config = config with { CampaignName = title! };
                    }

                    break;
                case "port":
                    config = ReadPort(node, name, errors) is { } port ? config with { Port = port } : config;
                    break;
                case "bindAddress":
                    if (Text(node) is { } bind && IPAddress.TryParse(bind, out var address) && address.AddressFamily == AddressFamily.InterNetwork
                        && address.ToString() == bind)
                    {
                        config = config with { BindAddress = bind };
                    }
                    else
                    {
                        errors.Add(Problem("bindAddress deve essere un IPv4, o 0.0.0.0 per tutte le interfacce"));
                    }

                    break;
                case "relayKeyFile":
                    if (Text(node) is { Length: > 0 } keyFile && keyFile.Trim() == keyFile)
                    {
                        config = config with { RelayKeyFile = keyFile };
                    }
                    else
                    {
                        errors.Add(Problem("relayKeyFile deve essere il percorso di un file"));
                    }

                    break;
                case "relayMatch":
                    if (Integer(node) is { } match && match is > 0 and <= uint.MaxValue)
                    {
                        config = config with { RelayMatch = (uint)match };
                    }
                    else
                    {
                        errors.Add(Problem("relayMatch deve essere un intero da 1 a 4294967295"));
                    }

                    break;
                case "relayAddress":
                    if (Text(node) is { } relay && IPAddress.TryParse(relay, out var relayAddress) && relayAddress.AddressFamily == AddressFamily.InterNetwork
                        && !relayAddress.Equals(IPAddress.Any) && relayAddress.ToString() == relay)
                    {
                        config = config with { RelayAddress = relay };
                    }
                    else
                    {
                        errors.Add(Problem("relayAddress deve essere l'IPv4 del relay"));
                    }

                    break;
                case "relayClientPort":
                    config = ReadPort(node, name, errors) is { } clientPort ? config with { RelayClientPort = clientPort } : config;
                    break;
                case "relayControlPort":
                    config = ReadPort(node, name, errors) is { } controlPort ? config with { RelayControlPort = controlPort } : config;
                    break;
                case "acceptNewMembers":
                    config = Flag(node, name, errors) is { } accept ? config with { AcceptNewMembers = accept } : config;
                    break;
                case "autosaveMinutes":
                    if (node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<double>(out var minutes)
                        && minutes is >= MinAutosaveMinutes and <= MaxAutosaveMinutes)
                    {
                        config = config with { AutosaveMinutes = minutes };
                    }
                    else
                    {
                        errors.Add(Problem(string.Create(CultureInfo.InvariantCulture, $"autosaveMinutes deve essere un numero da {MinAutosaveMinutes} a {MaxAutosaveMinutes}")));
                    }

                    break;
                case "backupsKept":
                    if (Integer(node) is { } kept && kept is >= 1 and <= MaxBackupsKept)
                    {
                        config = config with { BackupsKept = (int)kept };
                    }
                    else
                    {
                        errors.Add(Problem($"backupsKept deve essere un intero da 1 a {MaxBackupsKept}"));
                    }

                    break;
                case "pauseWhenEmpty":
                    config = Flag(node, name, errors) is { } pause ? config with { PauseWhenEmpty = pause } : config;
                    break;
                default:
                    errors.Add(Problem($"campo sconosciuto «{name}»"));
                    break;
            }
        }

        return errors.Count == 0 ? Result<ServerConfig>.Success(config) : Result<ServerConfig>.Failure(errors);
    }

    /// <summary>
    /// Il testo del file con <c>campaign</c> uguale all'id della partita creata (§2.3): gli altri campi restano com'erano.
    /// Il testo deve essere uno che <see cref="Read"/> accetta.
    /// </summary>
    public static string WithCampaign(string text, Guid campaignId)
    {
        if (JsonNode.Parse(text, documentOptions: DocumentOptions) is not JsonObject root)
        {
            throw new ArgumentException("server.json non è un oggetto JSON.", nameof(text));
        }

        root["campaign"] = campaignId.ToString("D");
        return root.ToJsonString(WriteOptions) + "\n";
    }

    private static Result<ServerConfig> Fail(string detail) => Result<ServerConfig>.Failure([Problem(detail)]);

    private static Error Problem(string detail) => new(Invalid, $"{FileName}: {detail}");

    private static string? Text(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    private static long? Integer(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<long>(out var number) ? number : null;

    private static int? ReadPort(JsonNode? node, string name, List<Error> errors)
    {
        if (Integer(node) is { } port && port is >= 1024 and <= 65535)
        {
            return (int)port;
        }

        errors.Add(Problem($"{name} deve essere una porta da 1024 a 65535"));
        return null;
    }

    private static bool? Flag(JsonNode? node, string name, List<Error> errors)
    {
        if (node is JsonValue value && value.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
        {
            return value.GetValue<bool>();
        }

        errors.Add(Problem($"{name} deve essere true o false"));
        return null;
    }
}
