namespace Sanzen.Relay;

/// <summary>
/// L'avvio del relay, separato da <see cref="Program"/> per le prove: legge la configurazione, rispetta
/// l'interruttore, gira finché <c>stop</c> non scatta. Codici d'uscita: 0 arresto normale, 2
/// configurazione o chiave non valide, 3 porte che non si aprono.
/// </summary>
public static class RelayApp
{
    public const string DefaultConfigPath = "/etc/sanzen-relay/relay.json";

    public static async Task<int> RunAsync(string[] args, IRelayLog log, TimeProvider time, CancellationToken stop)
    {
        var configPath = DefaultConfigPath;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--config" && i + 1 < args.Length)
            {
                configPath = args[++i];
            }
            else
            {
                log.Write("uso: Sanzen.Relay [--config <file>]");
                return 2;
            }
        }

        string json;
        try
        {
            json = await File.ReadAllTextAsync(configPath, stop).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write($"configurazione non leggibile ({e.GetType().Name})");
            return 2;
        }

        var options = RelayConfig.Parse(json, out var error);
        if (options is null)
        {
            log.Write($"configurazione non valida: {error}");
            return 2;
        }

        if (!options.Enabled)
        {
            // L'interruttore: il processo resta vivo (nessun riavvio a ripetizione) ma non apre porte.
            log.Write("relay spento dalla configurazione (enabled: false): nessuna porta aperta");
            try
            {
                await Task.Delay(Timeout.Infinite, stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }

            log.Write("arresto");
            return 0;
        }

        var key = RelayConfig.LoadGroupKey(options.GroupKeyFile, out error);
        if (key is null)
        {
            log.Write($"chiave del gruppo non valida: {error}");
            return 2;
        }

        var fixedMatches = RelayConfig.LoadFixedMatches(options, key, out error);
        if (fixedMatches is null)
        {
            log.Write($"partita fissa non valida: {error}");
            return 2;
        }

        using var server = new RelayServer(options, key, time, new CryptoRelayRandom(), log, fixedMatches);
        try
        {
            await server.RunAsync(stop).ConfigureAwait(false);
        }
        catch (System.Net.Sockets.SocketException e)
        {
            log.Write($"porte del relay non disponibili ({e.SocketErrorCode})");
            return 3;
        }

        return 0;
    }
}
