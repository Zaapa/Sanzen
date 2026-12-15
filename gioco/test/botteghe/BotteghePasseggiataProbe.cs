using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo delle botteghe dei mestieri (SNZ-158): esegue <see cref="ShopWalkCheck"/>, scrive ogni controllo fallito e chiude
/// il motore col codice dell'esito (0 riuscito, 1 fallito). Si lancia solo con strumenti/test-botteghe, che forza --headless.
/// </summary>
public partial class BotteghePasseggiataProbe : Node
{
    private const string Tag = "[test-botteghe]";

    public override async void _Ready()
    {
        var failures = new List<string>();
        try
        {
            failures.AddRange(await ShopWalkCheck.Run(this, GD.Load<PackedScene>("res://scenes/world/test_play.tscn")));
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
