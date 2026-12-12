using System.Runtime.InteropServices;
using Sanzen.Relay;

// sanzen-relay (A-27): inoltra le partite di Sanzen fra case diverse. Runbook in relay/README.md.
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
using var stop = new CancellationTokenSource();
void OnSignal(PosixSignalContext context)
{
    context.Cancel = true;
    stop.Cancel();
}

using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
var time = TimeProvider.System;
return await RelayApp.RunAsync(args, new ConsoleRelayLog(time), time, stop.Token).ConfigureAwait(false);
