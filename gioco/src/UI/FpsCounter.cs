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
    private const string TextKey = "hud.frames";

    public Label Line => GetNode<Label>("Line");

    public override void _Ready()
    {
        GraphicsOptions.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Refresh;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            Line.Text = TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
            {
                ["fps"] = Performance.GetMonitor(Performance.Monitor.TimeFps).ToString("0", CultureInfo.InvariantCulture),
            });
        }
    }

    private void Refresh() => Visible = GraphicsOptions.Settings.ShowPerformance;
}
