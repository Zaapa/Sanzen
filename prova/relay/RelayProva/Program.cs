// Relay di PROVA della card R-1 (SNZ-66), solo su 127.0.0.1: non e' il servizio sanzen-relay di R-2.
// Lo avvia prova/relay/prova-relay.ps1; esce da solo dopo qualche secondo senza traffico.
using Sanzen.Prova.Relay;

Console.OutputEncoding = System.Text.Encoding.UTF8;
RelayOptions options;
try
{
    options = RelayOptions.Parse(args);
}
catch (Exception e) when (e is ArgumentException or FormatException)
{
    Console.Error.WriteLine($"[relay-prova] parametri: {e.Message}");
    return 2;
}

using var relay = new Relay(options);
return relay.Run();
