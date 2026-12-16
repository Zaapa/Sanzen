using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;

namespace Sanzen.UI;

/// <summary>
/// Il segno del KO (SNZ-203): finché il personaggio di questo PC è KO dice quanti secondi restano e chi lo può rianimare, i compagni in piedi;
/// se non c'è nessuno, che nessuno può. Solo presentazione: il KO lo decide chi decide, e glielo dice <c>MatchKnockouts</c> a ogni passo.
/// </summary>
public partial class KnockoutBanner : CanvasLayer
{
    /// <summary>La scena del segno.</summary>
    public const string Scene = "res://scenes/ui/knockout_banner.tscn";

    /// <summary>Il tempo che resta, con <c>{seconds}</c>.</summary>
    public const string TimeKey = "hud.knockout.time";

    /// <summary>Chi può rianimare, con <c>{names}</c>.</summary>
    public const string RescuersKey = "hud.knockout.rescuers";

    /// <summary>Nessuno può rianimare.</summary>
    public const string NobodyKey = "hud.knockout.nobody";

    private readonly List<string> _shown = [];
    private Label? _label;
    private double _shownSeconds = -1;

    /// <summary>L'etichetta: visibile solo da KO.</summary>
    public Label Label => _label ??= GetNode<Label>("Label");

    public override void _Ready() => Label.Visible = false;

    /// <summary>Da KO, con <paramref name="seconds"/> che restano e i nomi di chi può rianimare; <c>null</c> se non è KO, e il segno sparisce.</summary>
    public void Show(double? seconds, IReadOnlyList<string> rescuers)
    {
        ArgumentNullException.ThrowIfNull(rescuers);
        Label.Visible = seconds is not null;
        if (seconds is not { } left)
        {
            return;
        }

        // Il testo si rifà solo se cambia: il secondo, o chi può rianimare.
        var whole = Math.Ceiling(left);
        if (whole == _shownSeconds && SameNames(rescuers))
        {
            return;
        }

        _shownSeconds = whole;
        _shown.Clear();
        for (var index = 0; index < rescuers.Count; index++)
        {
            _shown.Add(rescuers[index]);
        }

        var time = TextTemplate.Fill(Tr(TimeKey), new Dictionary<string, string> { ["seconds"] = whole.ToString(CultureInfo.InvariantCulture) });
        var who = rescuers.Count == 0 ? Tr(NobodyKey) : TextTemplate.Fill(Tr(RescuersKey), new Dictionary<string, string> { ["names"] = string.Join(", ", rescuers) });
        Label.Text = $"{time}\n{who}";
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
