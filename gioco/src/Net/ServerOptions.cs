using System;
using System.Collections.Generic;
using System.IO;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// La riga di comando del server dedicato (docs/proposte/SERVER_DEDICATO.md §2.2, SNZ-292): il gioco avviato con <c>--headless</c> e,
/// dopo <c>--</c>, con <c>--server</c> apre la sua partita senza personaggio proprio, senza menu. Gli argomenti:
/// <list type="bullet">
/// <item><c>--server</c>: accende la modalità server;</item>
/// <item><c>--cartella=&lt;percorso&gt;</c>: la cartella del server (partita, copie di riserva, <c>server.json</c>, codice d'invito); di
/// base <c>dati-server</c> nella cartella da cui parte il gioco, cioè accanto allo script;</item>
/// <item><c>--config=&lt;file&gt;</c>: le impostazioni del server; di base <c>server.json</c> nella cartella.</item>
/// </list>
/// Tutto il resto sta in <c>server.json</c> (<see cref="ServerConfig"/>), così lo script non cambia mai. Gli argomenti di prova
/// (<c>--saves-dir</c>, <c>--test-scene</c>) non valgono in modalità server.
/// </summary>
/// <param name="Folder">La cartella del server, assoluta.</param>
/// <param name="ConfigFile">Il file delle impostazioni, assoluto.</param>
public sealed record ServerOptions(string Folder, string ConfigFile)
{
    /// <summary>L'argomento che accende la modalità server.</summary>
    public const string Argument = "--server";

    /// <summary>La cartella di base, relativa alla cartella da cui parte il gioco.</summary>
    public const string DefaultFolder = "dati-server";

    /// <summary>Il file con il codice d'invito intero, nella cartella del server (§6.1): porta il segreto di partita.</summary>
    public const string InviteFileName = "codice-invito.txt";

    private const string FolderArgument = "--cartella=";
    private const string ConfigArgument = "--config=";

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

    /// <summary>La cartella del server se la riga di comando chiede la modalità server, se no <c>null</c>.</summary>
    public static string? FolderOf(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var list = new List<string>(args);
        return IsRequested(list) && Parse(list).Options is { } options ? options.Folder : null;
    }

    /// <summary>Gli argomenti del server, o il motivo per cui non si leggono (l'avvio si ferma, invece di inventare un valore).</summary>
    public static (ServerOptions? Options, string? Error) Parse(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? folder = null;
        string? config = null;
        foreach (var arg in args)
        {
            if (arg.StartsWith(FolderArgument, StringComparison.Ordinal))
            {
                folder = arg[FolderArgument.Length..];
                if (folder.Length == 0)
                {
                    return (null, "--cartella senza percorso");
                }
            }
            else if (arg.StartsWith(ConfigArgument, StringComparison.Ordinal))
            {
                config = arg[ConfigArgument.Length..];
                if (config.Length == 0)
                {
                    return (null, "--config senza file");
                }
            }
        }

        var root = Path.GetFullPath(folder ?? DefaultFolder);
        return (new ServerOptions(root, Path.GetFullPath(config ?? ServerConfig.FileName, root)), null);
    }

    /// <summary>Il file della chiave di <paramref name="config"/>, assoluto: un percorso relativo vale nella cartella del server.</summary>
    public string KeyFile(ServerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Path.GetFullPath(config.RelayKeyFile, Folder);
    }

    /// <summary>Dove scrivere il codice d'invito.</summary>
    public string InviteFile => Path.Combine(Folder, InviteFileName);

    /// <summary>Il relay del server: quello dei parametri, coi campi di <paramref name="config"/> che lo cambiano.</summary>
    public static RelayParameters? RelayFrom(ServerConfig config, RelayParameters? parameters)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.RelayAddress is null && config.RelayClientPort is null && config.RelayControlPort is null)
        {
            return parameters;
        }

        var basis = parameters ?? new RelayParameters(string.Empty, 0, 0, 2.0, 5.0, 1.0, 10.0);
        return basis with
        {
            Address = config.RelayAddress ?? basis.Address,
            ClientPort = config.RelayClientPort ?? basis.ClientPort,
            ControlPort = config.RelayControlPort ?? basis.ControlPort,
        };
    }

    /// <summary>Dove ascolta il peer ENet del server (U-7): tutte le interfacce, o l'indirizzo di <c>bindAddress</c>.</summary>
    public static NetworkSettings Network(ServerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new(config.BindAddress == ServerConfig.AllInterfaces ? NetworkSettings.AllInterfaces : config.BindAddress, config.Port, null, 0);
    }
}
