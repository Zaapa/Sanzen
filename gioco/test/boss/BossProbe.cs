using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo del boss (SNZ-40), a sé perché test-game è già vicino al suo tetto di tempo: esegue <see cref="BossCheck"/>, scrive ogni controllo
/// fallito e chiude il motore col codice dell'esito (0 riuscito, 1 fallito); con <c>--catture=&lt;cartella&gt;</c> salva lì la pianta di ogni mossa.
/// Si lancia solo con strumenti/test-boss, che forza --headless.
/// </summary>
public partial class BossProbe : Node
{
    private const string Tag = "[test-boss]";

    public override async void _Ready()
    {
        var failures = new List<string>();
        try
        {
            var mainScenePath = ProjectSettings.GetSetting("application/run/main_scene").AsString();
            BossCheck.Captures = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith(InterfaceProbe.CapturesArgument, StringComparison.Ordinal))?[InterfaceProbe.CapturesArgument.Length..] is { } captures
                ? System.IO.Path.GetFullPath(captures) : null;
            failures.AddRange(await BossCheck.Run(this, GD.Load<PackedScene>(mainScenePath)));
        }
        catch (Exception exception)
        {
            failures.Add($"eccezione: {exception}");
        }

        foreach (var failure in failures)
        {
            GD.Print($"{Tag} FALLITO: {failure}");
        }

        GD.Print(failures.Count == 0 ? $"{Tag} RIUSCITO" : $"{Tag} {failures.Count} controlli falliti");
        GameExit.Quit(GetTree(), failures.Count == 0 ? 0 : 1);
    }
}
