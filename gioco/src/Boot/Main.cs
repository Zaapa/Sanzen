using System.Collections.Generic;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Sim;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena principale. Non ha regole: all'avvio compone la simulazione con
/// <see cref="GameComposition"/> dai dati di <c>res://dati/</c>; se i dati hanno errori mostra la
/// schermata con la loro lista e non entra in partita. Registra nel log che la scena e la libreria
/// Sanzen.Core sono caricate (la riga la cercano le prove headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    private const string DataDirectory = "res://dati";
    private const string ContentErrorsScene = "res://scenes/boot/content_errors.tscn";

    /// <summary>La sorgente dei dati; se manca si leggono quelli del gioco. La sostituiscono le prove di livello 2.</summary>
    public IContentSource? ContentSource { get; set; }

    /// <summary>La simulazione composta all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public Simulation? Simulation { get; private set; }

    public override void _Ready()
    {
        var coreName = typeof(AssemblyMarker).Assembly.GetName();
        GD.Print($"[Sanzen] scena di prova pronta ({coreName.Name} {coreName.Version})");

        var composed = GameComposition.Compose(ContentSource ?? new GodotContentSource(DataDirectory));
        if (!composed.IsSuccess)
        {
            ShowContentErrors(composed.Errors);
            return;
        }

        Simulation = composed.Value;
        GD.Print($"[Sanzen] dati di gioco caricati (contentHash {Simulation.Content.ContentHash})");
        GD.Print($"[Sanzen] parametri: player.maxHealth = {Simulation.Content.Parameters.Player.MaxHealth}");
    }

    private void ShowContentErrors(IReadOnlyList<CoreError> errors)
    {
        foreach (var error in errors)
        {
            GD.PrintErr($"[Sanzen] errore nei dati: {error}");
        }

        var screen = GD.Load<PackedScene>(ContentErrorsScene).Instantiate<ContentErrorsScreen>();
        AddChild(screen);
        screen.ShowErrors(errors);
    }
}
