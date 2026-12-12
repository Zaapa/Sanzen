using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;

namespace Sanzen.UI;

/// <summary>
/// «Mostra prestazioni» (SNZ-96, RF-105): i fotogrammi al secondo in un angolo, sopra ogni schermata, nei menu e in
/// partita, anche nel gioco esportato. La riga di misura completa (<see cref="PerformanceLine"/>) resta un comando di prova.
/// </summary>
public partial class FpsCounter : CanvasLayer
{
    private static readonly StringName TextKey = "hud.frames";

    // Il testo si rifà solo se cambia: un testo per fotogramma è lavoro per il GC (SNZ-105).
    private (double Frames, string Language)? _shown;

    public Label Line => GetNode<Label>("Line");

    public override void _Ready()
    {
        GraphicsOptions.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Refresh;

    public override void _Process(double delta)
    {
        var now = (Frames: Performance.GetMonitor(Performance.Monitor.TimeFps), Localization.Language);
        if (Visible && _shown != now)
        {
            _shown = now;
            Line.Text = TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
            {
                ["fps"] = now.Frames.ToString("0", CultureInfo.InvariantCulture),
            });
        }
    }

    private void Refresh() => Visible = GraphicsOptions.Settings.ShowPerformance;
}
