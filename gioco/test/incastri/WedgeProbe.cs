using System;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Tests.Net;

namespace Sanzen.Tests;

/// <summary>
/// <see cref="WedgeCheck"/> per intero, coi parametri dopo <c>--</c>: <c>--semi=1,2</c>, <c>--spigoli</c> e <c>--giri</c> per ogni seme e
/// luogo, <c>--ogni</c> per provare nei posti una corsa ogni tante, <c>--solo</c> per una parte, dal nome. Chiude il motore col codice dell'esito. Si lancia solo con
/// <c>strumenti/test-incastri</c>.
/// </summary>
public partial class WedgeProbe : Node
{
    private const string Tag = "[incastri]";
    private const string MainScene = "res://scenes/main.tscn";

    public override async void _Ready()
    {
        var code = 2;
        try
        {
            var options = new ProbeOptions(OS.GetCmdlineUserArgs());
            var size = new WedgeCheck.Size(Number(options.Get("ogni", "1")), Number(options.Get("spigoli", "1000")), Number(options.Get("giri", "200")),
                [.. options.Require("semi").Split(',').Select(Number)], options.Get("solo", string.Empty));
            var failures = await WedgeCheck.RunAll(this, GD.Load<PackedScene>(MainScene), size);
            foreach (var failure in failures)
            {
                GD.PrintErr($"{Tag} FALLITO: {failure}");
            }

            code = failures.Count == 0 ? 0 : 1;
        }
        catch (Exception e)
        {
            GD.PrintErr($"{Tag} ERRORE: {e}");
        }

        GD.Print($"{Tag} esito {code}");
        GameExit.Quit(GetTree(), code);
    }

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);
}
