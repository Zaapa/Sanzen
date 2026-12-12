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

    // Il testo si rifà solo se cambia: un testo per fotogramma è lavoro per il GC (SNZ-105).
    private (double Fps, double Calls, double Primitives)? _shown;

    public Label Line => GetNode<Label>("Line");

    public override void _Ready() => Visible = false;

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        var now = (
            Fps: Performance.GetMonitor(Performance.Monitor.TimeFps),
            Calls: Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
            Primitives: Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
        if (_shown != now)
        {
            _shown = now;
            Line.Text = TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
            {
                ["fps"] = Write(now.Fps),
                ["calls"] = Write(now.Calls),
                ["primitives"] = Write(now.Primitives),
            });
        }
    }

    private static string Write(double value) => value.ToString("0", CultureInfo.InvariantCulture);
}
