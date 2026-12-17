using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Toasts;

namespace Sanzen.UI;

/// <summary>Una riga di un avviso piccolo: l'icona, se c'è, e il testo già tradotto.</summary>
public sealed record ToastLine(Texture2D? Icon, string Text);

/// <summary>
/// Gli avvisi piccoli (SNZ-269), nello stile Forgia (tipo <c>ToastPanel</c>), in un angolo che non copre il centro né le barre: ognuno ha
/// l'icona e una riga di testo, compare dopo il precedente, resta qualche secondo e svanisce. La pila sta in un numero massimo di righe
/// (<c>toasts.maxLines</c>): se gli avvisi sono di più, l'ultima riga li riassume. Riusabile per ogni messaggio breve; solo presentazione.
/// </summary>
public partial class ToastStack : CanvasLayer
{
    /// <summary>Il gruppo di ogni avviso a schermo (per chi li conta: le prove).</summary>
    public const string ToastGroup = "toast";

    /// <summary>Il testo del riassunto: «e altri {count} oggetti».</summary>
    public const string MoreKey = "toast.more";

    private const string PanelType = "ToastPanel";
    private const string IconName = "icon";
    private const float FadeInSeconds = 0.15f;

    /// <summary>I numeri degli avvisi (<c>toasts</c> in <c>parametri.json</c>): li dà chi avvia la partita.</summary>
    public ToastParameters? Parameters { get; set; }

    /// <summary>Gli avvisi a schermo (anche quelli che aspettano il loro turno).</summary>
    public IEnumerable<Node> Toasts => Column.GetChildren();

    private VBoxContainer Column => GetNode<VBoxContainer>("Column");

    /// <summary>Mostra un gruppo di avvisi, uno dopo l'altro; se non stanno nella pila, l'ultimo riga dice quanti altri sono.</summary>
    public void Show(IReadOnlyList<ToastLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var parameters = Parameters ?? throw new InvalidOperationException("Gli avvisi non hanno i loro parametri (toasts).");
        var plan = ToastStackRules.Plan(lines.Count, parameters.MaxLines);
        var delay = 0.0;
        for (var i = 0; i < plan.Shown; i++)
        {
            Add(lines[i], delay, parameters);
            delay += parameters.StaggerSeconds;
        }

        if (plan.Hidden > 0)
        {
            var more = TextTemplate.Fill(Tr(MoreKey), new Dictionary<string, string> { ["count"] = plan.Hidden.ToString(CultureInfo.InvariantCulture) });
            Add(new ToastLine(null, more), delay, parameters);
        }

        // La pila non supera le sue righe: chi era già a schermo e non ci sta più cede il posto.
        while (Column.GetChildCount() > parameters.MaxLines)
        {
            var oldest = Column.GetChild(0);
            Column.RemoveChild(oldest);
            oldest.QueueFree();
        }
    }

    /// <summary>Mostra un solo avviso.</summary>
    public void Show(ToastLine line) => Show([line]);

    private void Add(ToastLine line, double delay, ToastParameters parameters)
    {
        var panel = new PanelContainer { ThemeTypeVariation = PanelType, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Modulate = new Color(1, 1, 1, 0) };
        panel.AddToGroup(ToastGroup);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(row);
        var side = Column.GetThemeConstant(IconName, PanelType);
        if (line.Icon is not null)
        {
            row.AddChild(new TextureRect
            {
                Texture = line.Icon,
                CustomMinimumSize = new Vector2(side, side),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        row.AddChild(new Label { Text = line.Text, ThemeTypeVariation = "HudLabel", AutoTranslateMode = AutoTranslateModeEnum.Disabled, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore });
        Column.AddChild(panel);

        var hold = Math.Max(0, parameters.Seconds - parameters.FadeSeconds - FadeInSeconds);
        var tween = panel.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => panel.Visible = true));
        tween.TweenProperty(panel, "modulate:a", 1.0f, FadeInSeconds);
        tween.TweenInterval(hold);
        tween.TweenProperty(panel, "modulate:a", 0.0f, parameters.FadeSeconds);
        tween.TweenCallback(Callable.From(panel.QueueFree));
    }
}
