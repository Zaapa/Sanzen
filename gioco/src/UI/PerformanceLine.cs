using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Time;

namespace Sanzen.UI;

/// <summary>
/// La riga di misura (T-067, ARCHITETTURA §7.6): fotogrammi al secondo, chiamate di disegno e primitive
/// dell'ultimo fotogramma, per guardare i limiti di un luogo, e il giorno e l'ora della partita (SNZ-23). C'è solo coi comandi di prova accesi.
/// </summary>
public partial class PerformanceLine : CanvasLayer
{
    /// <summary>Il testo, con <c>{fps}</c>, <c>{calls}</c> e <c>{primitives}</c>.</summary>
    public const string TextKey = "debug.performance";

    /// <summary>Il giorno e l'ora, con <c>{day}</c> e <c>{time}</c> (SNZ-23): solo qui, perché nel gioco l'ora non si mostra mai.</summary>
    public const string TimeKey = "debug.time";

    // Il testo si rifà solo se cambia: un testo per fotogramma è lavoro per il GC (SNZ-105).
    private (double Fps, double Calls, double Primitives, GameTime? Time)? _shown;

    /// <summary>Il calendario della partita, se c'è.</summary>
    public GameCalendar? Calendar { get; set; }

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
            Primitives: Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame),
            Time: Calendar?.Now);
        if (_shown != now)
        {
            _shown = now;
            Line.Text = TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
            {
                ["fps"] = Write(now.Fps),
                ["calls"] = Write(now.Calls),
                ["primitives"] = Write(now.Primitives),
            });
            if (now.Time is { } time)
            {
                Line.Text += TextTemplate.Fill(Tr(TimeKey), new Dictionary<string, string>
                {
                    ["day"] = Write(time.Day),
                    ["time"] = string.Create(CultureInfo.InvariantCulture, $"{time.Hour:00}:{time.Minute:00}"),
                });
            }
        }
    }

    private static string Write(double value) => value.ToString("0", CultureInfo.InvariantCulture);
}
