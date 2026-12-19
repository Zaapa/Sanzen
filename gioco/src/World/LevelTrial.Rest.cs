using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;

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
/// <item>In gruppo (SNZ-404) un client la chiede all'ospite (<see cref="MatchSync.RequestExtraction"/>), che guarda se il suo personaggio è vivo, non
/// KO, a portata del punto e nella stanza di riposo, e poi porta in città solo lui (<see cref="DecideExtraction"/>): gli altri restano nel piano, e
/// quando ne escono l'ospite porta solo chi è nel dungeon. Vale anche sul server dedicato, che ha il posto del punto anche senza l'invito.
/// L'ospite che gioca, invece, si estrae ancora col gruppo (<see cref="BackToAltar"/>): il piano vive sull'ospite, che ne ha uno solo aperto
/// alla volta, insieme al suo personaggio.</item>
/// </list>
/// </summary>
public partial class LevelTrial
{
    /// <summary>L'invito del punto d'estrazione.</summary>
    public const string ExtractKey = "interaction.extract";

    /// <summary>L'invito del punto d'estrazione dopo il primo uso: il secondo conferma.</summary>
    public const string ExtractConfirmKey = "interaction.extract_confirm";

    /// <summary>
    /// Su un client, chi chiede all'ospite di estrarre il personaggio di questo PC dal piano col nome dato (la rete, SNZ-404: lo mette
    /// <see cref="_Ready"/>, con <see cref="MatchSync.RequestExtraction"/>): senza, il client non ha l'invito. Da soli e sull'ospite non serve.
    /// </summary>
    public Action<string>? AskExtraction { get; set; }

    // I punti d'estrazione del piano aperto (SNZ-404): l'ospite ci misura la portata di chi chiede di estrarsi.
    private readonly List<InteractionSpot> _extractions = [];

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
        _extractions.Add(spot);

        // Anche senza invito (il server dedicato non ha un personaggio) il posto c'è: l'ospite ci misura chi chiede di estrarsi.
        if (Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite)) is { } invite)
        {
            invite.Spots = [.. invite.Spots, spot];
        }
    }

    /// <summary>
    /// Sull'ospite (SNZ-404): il client <paramref name="peer"/> chiede di estrarsi dal piano <paramref name="name"/>. Se è il piano aperto, e il personaggio
    /// di chi chiede è vivo, in piedi, a portata del punto d'estrazione (la stessa dell'invito, <see cref="InteractionChoice.IsInReach"/>) e nella
    /// stanza di riposo, dall'ultima posizione buona, è un <c>FloorExtracted</c> per lui, e l'ospite porta solo lui davanti al portale dell'altare
    /// della città (<see cref="MatchSync.SendAlone"/>), con ciò che ha addosso; gli altri restano nel piano. Se no niente, e una riga nel registro.
    /// </summary>
    public void DecideExtraction(int peer, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (Match is not { IsHost: true } match)
        {
            return;
        }

        var why = WhyNotExtract(match, peer, name);
        var character = match.Present.FirstOrDefault(present => present.Peer == peer)?.CharacterId;
        var altar = AltarFront();
        if (why is null && (character is not { } id || altar is null || Place.Play is not { } play || !play.Simulation.Deeds.Extract(id, name)))
        {
            why = "senza personaggio, senza la città o fuori dal dungeon";
        }

        if (why is not null || altar is not { } front || !match.SendAlone(peer, front.Place, front.At))
        {
            GD.Print($"[riposo] l'estrazione chiesta dal peer {peer} da {name} non si fa: {why ?? "non è un client in partita"}");
            return;
        }

        GD.Print($"[riposo] il peer {peer} ({character:D}) si estrae da {name}: solo lui all'altare di {front.Place}");
    }

    // Perché l'estrazione chiesta non si fa, o null.
    private string? WhyNotExtract(MatchSync match, int peer, string name)
    {
        if (Level?.Plan.Level.Name != name || _extractions.Count == 0)
        {
            return "non è il piano aperto, o il piano non ha il punto d'estrazione";
        }

        if (_passing || match.IsGathering)
        {
            return "un passaggio è già partito, e chi è portato non è ancora arrivato";
        }

        if (match.Combat is { } combat && (combat.IsDead(peer) || combat.IsDown(peer)))
        {
            return "da morto o da KO";
        }

        if (match.PositionOf(peer) is not { } at)
        {
            return "non si sa dov'è";
        }

        var body = at + (Vector3.Up * InteractionSpot.CenterHeight);
        if (!InteractionChoice.IsInReach(new System.Numerics.Vector3(body.X, body.Y, body.Z), CentersOf(_extractions), Place.Interactions?.Reach ?? 0f))
        {
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"lontano, in ({body.X:0.0}, {body.Y:0.0}, {body.Z:0.0}), dal punto d'estrazione");
        }

        return Place.Play?.Simulation.State.Shelters.Contains(name, new System.Numerics.Vector3(at.X, at.Y, at.Z)) == true ? null : "fuori dalla stanza di riposo";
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
