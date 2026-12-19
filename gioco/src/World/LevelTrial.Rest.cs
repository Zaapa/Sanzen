using System;
using System.Linq;
using Godot;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Gameplay.Interactions;

namespace Sanzen.World;

/// <summary>
/// La stanza di riposo di ogni piano (SNZ-171, DG-13). Le regole sono di Sanzen.Core: qui si aprono e si mostrano.
/// <list type="bullet">
/// <item>Su ogni PC il suo pavimento diventa il riparo del piano (<c>Shelters</c> della simulazione): dentro non si colpisce né si è colpiti, vita e
/// ricariche tornano (<c>RestSystem</c>), e i nemici si fermano alla soglia (<c>Enemy</c>).</item>
/// <item>Al punto <c>estrazione</c> chi decide (da soli questo PC, in gruppo l'ospite) trova l'invito «Estraiti»: il primo uso chiede la conferma
/// (<see cref="ExtractionConfirm"/>), il secondo entro <c>dungeon.rest.confirmSeconds</c> estrae. L'estrazione è un <c>FloorExtracted</c>, il punto di
/// rientro (DG-19), e porta davanti all'altare della città (<see cref="BackToAltar"/>) con tutto ciò che si ha addosso.</item>
/// <item>Su un client l'invito c'è solo se la rete sa chiedere l'estrazione all'ospite (<see cref="AskExtraction"/>): la richiesta è sua.</item>
/// </list>
/// </summary>
public partial class LevelTrial
{
    /// <summary>L'invito del punto d'estrazione.</summary>
    public const string ExtractKey = "interaction.extract";

    /// <summary>L'invito del punto d'estrazione dopo il primo uso: il secondo conferma.</summary>
    public const string ExtractConfirmKey = "interaction.extract_confirm";

    /// <summary>
    /// Su un client, chi chiede all'ospite di estrarre il personaggio di questo PC dal piano col nome dato (la rete, SNZ-400): senza, il client non ha
    /// l'invito. Da soli e sull'ospite non serve.
    /// </summary>
    public Action<string>? AskExtraction { get; set; }

    /// <summary>Quante estrazioni ha fatto chi gioca su questo PC: le prove lo leggono.</summary>
    public int Extractions { get; private set; }

    // Il riparo e il punto d'estrazione del piano appena costruito, su ogni PC.
    private void AddRest(LevelPlan plan, LevelPlace level, Node3D shown, string name)
    {
        if (Place.Play?.Simulation is not { } simulation || Floors?.RestOf(name) is not { Count: > 0 } cells)
        {
            return;
        }

        simulation.State.Shelters.Open(name, shown.Position.X, shown.Position.Z, cells);
        GD.Print($"[riposo] {name}: la stanza di riposo ha {cells.Count} celle");
        if (plan.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == RestPoints.Extraction) is not { } point
            || Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite)) is not { } invite
            || (IsClient && AskExtraction is null))
        {
            return;
        }

        var confirm = new ExtractionConfirm(simulation.Content.Parameters.Dungeon.Rest.ConfirmSeconds);
        var spot = InteractionSpot.At(
            point,
            () => TranslationServer.Translate(confirm.IsAsked(Now()) ? ExtractConfirmKey : ExtractKey).ToString(),
            () =>
            {
                if (confirm.Use(Now()))
                {
                    Callable.From(() => Extract(name)).CallDeferred();
                }
            });
        level.AddChild(spot);
        invite.Spots = [.. invite.Spots, spot];
    }

    /// <summary>
    /// Chi gioca su questo PC si estrae dal piano <paramref name="name"/>: da soli e sull'ospite subito, il punto di rientro e poi l'altare; su un client
    /// lo chiede all'ospite. Falso se non si può.
    /// </summary>
    public bool Extract(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (IsClient)
        {
            AskExtraction?.Invoke(name);
            return AskExtraction is not null;
        }

        if (Place.Play is not { } play || !play.Simulation.Deeds.Extract(play.CharacterId, name) || !BackToAltar())
        {
            return false;
        }

        Extractions++;
        GD.Print($"[riposo] {play.CharacterId:D} si estrae da {name}");
        return true;
    }

    private static double Now() => Time.GetTicksMsec() / 1000.0;
}
