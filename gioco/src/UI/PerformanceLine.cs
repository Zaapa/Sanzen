using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;

namespace Sanzen.UI;

/// <summary>
/// La riga di misura (T-067, ARCHITETTURA §7.6): fotogrammi al secondo, chiamate di disegno e primitive
/// dell'ultimo fotogramma, per guardare i limiti di un luogo. C'è solo coi comandi di prova accesi.
/// </summary>
public partial class PerformanceLine : CanvasLayer
{
    /// <summary>Il testo, con <c>{fps}</c>, <c>{calls}</c> e <c>{primitives}</c>.</summary>
    public const string TextKey = "debug.performance";

    public Label Line => GetNode<Label>("Line");

    public override void _Ready() => Visible = false;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            Line.Text = TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
            {
                ["fps"] = Read(Performance.Monitor.TimeFps),
                ["calls"] = Read(Performance.Monitor.RenderTotalDrawCallsInFrame),
                ["primitives"] = Read(Performance.Monitor.RenderTotalPrimitivesInFrame),
            });
        }
    }

    private static string Read(Performance.Monitor monitor) =>
        Performance.GetMonitor(monitor).ToString("0", CultureInfo.InvariantCulture);
}
