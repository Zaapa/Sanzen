using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.UI;

/// <summary>Un anello del KO sopra un compagno a terra: dove sta sullo schermo e com'è pieno.</summary>
public readonly record struct RingMark(Vector2 At, KnockoutGauge Gauge);

/// <summary>
/// I segni del KO (SNZ-203, rifatti in SNZ-210): niente scritta grande, un anello piccolo nello stile «Forgia» che si svuota col tempo del KO,
/// con la croce al centro; mentre un compagno rianima si riempie e l'icona diventa un cuore. Uno è nell'HUD di chi è a terra (con una riga
/// piccola: quanto resta e chi può rianimare), gli altri sopra i compagni a terra, visibili a tutti (<see cref="KnockoutPainter"/> li disegna).
/// Solo presentazione: il KO lo decide chi decide, e <c>MatchKnockouts</c> a ogni passo dice che cosa mostrare.
/// </summary>
public partial class KnockoutRings : CanvasLayer
{
    /// <summary>La scena dei segni.</summary>
    public const string Scene = "res://scenes/ui/knockout_rings.tscn";

    /// <summary>Il tempo che resta, con <c>{seconds}</c>.</summary>
    public const string TimeKey = "hud.knockout.time";

    /// <summary>Chi può rianimare, con <c>{names}</c>.</summary>
    public const string RescuersKey = "hud.knockout.rescuers";

    /// <summary>Nessuno può rianimare.</summary>
    public const string NobodyKey = "hud.knockout.nobody";

    /// <summary>Chi sta rianimando, con <c>{name}</c>.</summary>
    public const string RevivingKey = "hud.knockout.reviving";

    private readonly List<string> _shown = [];
    private readonly List<RingMark> _others = [];
    private Label? _caption;
    private KnockoutPainter? _painter;
    private double _shownSeconds = -1;
    private string? _shownReviver;

    /// <summary>La riga piccola sotto l'anello di chi è a terra: visibile solo da KO.</summary>
    public Label Caption => _caption ??= GetNode<Label>("Caption");

    /// <summary>Chi disegna gli anelli.</summary>
    public KnockoutPainter Painter => _painter ??= GetNode<KnockoutPainter>("Painter");

    /// <summary>L'anello dell'HUD di chi è a terra; <c>null</c> se questo PC non è KO.</summary>
    public KnockoutGauge? Own { get; private set; }

    /// <summary>Gli anelli sopra i compagni a terra, come si vedono adesso.</summary>
    public IReadOnlyList<RingMark> Others => _others;

    public override void _Ready() => Caption.Visible = false;

    /// <summary>
    /// Da KO, con l'anello <paramref name="gauge"/>, <paramref name="seconds"/> che restano, i nomi di chi può rianimare e, se qualcuno lo sta
    /// facendo, il suo nome; <c>null</c> se non è KO, e l'anello sparisce.
    /// </summary>
    public void ShowOwn(KnockoutGauge? gauge, double seconds, IReadOnlyList<string> rescuers, string? reviver)
    {
        ArgumentNullException.ThrowIfNull(rescuers);
        Own = gauge;
        Caption.Visible = gauge is not null;
        Painter.Own = gauge;
        Painter.QueueRedraw();
        if (gauge is null)
        {
            return;
        }

        // Il testo si rifà solo se cambia: il secondo, chi può rianimare, o chi lo sta facendo.
        var whole = Math.Ceiling(seconds);
        if (whole == _shownSeconds && reviver == _shownReviver && SameNames(rescuers))
        {
            return;
        }

        (_shownSeconds, _shownReviver) = (whole, reviver);
        _shown.Clear();
        for (var index = 0; index < rescuers.Count; index++)
        {
            _shown.Add(rescuers[index]);
        }

        var time = TextTemplate.Fill(Tr(TimeKey), new Dictionary<string, string> { ["seconds"] = whole.ToString(CultureInfo.InvariantCulture) });
        var who = reviver is not null ? TextTemplate.Fill(Tr(RevivingKey), new Dictionary<string, string> { ["name"] = reviver })
            : rescuers.Count == 0 ? Tr(NobodyKey)
            : TextTemplate.Fill(Tr(RescuersKey), new Dictionary<string, string> { ["names"] = string.Join(", ", rescuers) });
        Caption.Text = $"{time}\n{who}";
    }

    /// <summary>Gli anelli sopra i compagni a terra: <paramref name="marks"/>, già in coordinate dello schermo.</summary>
    public void ShowOthers(IReadOnlyList<RingMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        _others.Clear();
        _others.AddRange(marks);
        Painter.Others = _others;
        Painter.QueueRedraw();
    }

    private bool SameNames(IReadOnlyList<string> rescuers)
    {
        if (rescuers.Count != _shown.Count)
        {
            return false;
        }

        for (var index = 0; index < rescuers.Count; index++)
        {
            if (rescuers[index] != _shown[index])
            {
                return false;
            }
        }

        return true;
    }
}
