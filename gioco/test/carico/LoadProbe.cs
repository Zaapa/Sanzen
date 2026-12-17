using System;
using Godot;
using Sanzen.Boot;
using Sanzen.Tests.Net;

namespace Sanzen.Tests;

/// <summary>
/// <see cref="DrawLoadCheck"/> da sola (SNZ-263): <c>--solo=&lt;luogo&gt;</c> per uno. Chiude il motore col codice dell'esito. Si lancia solo con
/// <c>strumenti/test-carico</c>.
/// </summary>
public partial class LoadProbe : Node
{
    private const string Tag = "[carico]";

    public override async void _Ready()
    {
        var code = 2;
        try
        {
            var only = new ProbeOptions(OS.GetCmdlineUserArgs()).Get("solo", string.Empty);
            var failures = await DrawLoadCheck.Run(this, GD.Load<PackedScene>("res://scenes/main.tscn"), only == string.Empty ? null : only);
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
}
