using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo della città (SNZ-30), a sé perché test-game è già vicino al suo tetto di tempo: esegue <see cref="TownCheck"/>, <see cref="FirstPersonCheck"/> e <see cref="MerchantPlayCheck"/>,
/// scrive ogni controllo fallito e chiude il motore col codice dell'esito (0 riuscito, 1 fallito). Si lancia solo con
/// strumenti/test-citta, che forza --headless.
/// </summary>
public partial class CittaProbe : Node
{
    private const string Tag = "[test-città]";

    public override async void _Ready()
    {
        var failures = new List<string>();
        try
        {
            failures.AddRange(await TownCheck.Run(this, GD.Load<PackedScene>("res://scenes/world/test_play.tscn")));
            failures.AddRange(await FirstPersonCheck.Run(this, GD.Load<PackedScene>("res://scenes/world/test_play.tscn")));
            failures.AddRange(await MerchantPlayCheck.Run(this, GD.Load<PackedScene>("res://scenes/world/test_play.tscn")));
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
