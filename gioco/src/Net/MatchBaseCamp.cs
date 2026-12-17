using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Save;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Net;

/// <summary>
/// Le strutture costruite sui lotti del campo base (SNZ-26), su ogni PC. Le decide chi decide (l'ospite, o questo PC da soli): le legge
/// dalla partita salvata (<see cref="Load"/>), le scrive nella partita prima del salvataggio della costruzione (<see cref="Record"/>) e le
/// dice a chi entra e a tutti quando cambiano (<see cref="BaseCampUpdate"/>); il client tiene quelle dette dall'ospite. Sono del gruppo:
/// chi le ha pagate non conta. A ogni cambio <see cref="Changed"/>, e i luoghi rimettono gli edifici sui lotti. Nessuna RPC: le manda
/// <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="content">I dati, con le strutture: un id che non c'è, detto dall'ospite, non si prende.</param>
/// <param name="campaign">La partita di chi decide.</param>
/// <param name="keep">Tiene la partita cambiata, senza salvarla: la salva subito dopo chi ha deciso, insieme all'inventario di chi paga.</param>
public sealed class MatchBaseCamp(MatchSync match, ContentDb content, Func<Campaign?> campaign, Action<Campaign> keep)
{
    private const string Tag = "[Sanzen] campo base:";

    /// <summary>Le strutture costruite, nell'ordine in cui sono nate.</summary>
    public BuiltStructures Built { get; } = new();

    /// <summary>Il luogo coi lotti, il campo base; <c>null</c> se il gioco non ce l'ha.</summary>
    public string? Place { get; init; }

    /// <summary>I nomi dei lotti del campo base, quelli su cui si può costruire.</summary>
    public IReadOnlyCollection<string> Plots { get; init; } = [];

    /// <summary>I marcatori dei lotti del campo base, in metri dall'angolo del luogo (SNZ-230).</summary>
    public IReadOnlyList<LevelMarker> PlotMarkers { get; init; } = [];

    /// <summary>
    /// Dove sta un punto del mondo: il luogo e il punto dall'angolo del luogo (SNZ-230); il luogo è <c>null</c> fuori da ogni luogo del gioco,
    /// cioè nella scena e nei luoghi di prova. Senza, niente è raggiungibile.
    /// </summary>
    public Func<Vector3, (string? Place, Vector3 At)>? Locate { get; init; }

    /// <summary>Le strutture sono cambiate: una nuova, o quelle dette dalla partita o dall'ospite.</summary>
    public event Action? Changed;

    /// <summary>
    /// Gli edifici da mettere sui lotti di <paramref name="place"/>: per ogni lotto costruito il <c>visual</c> della sua struttura. Vuoto per
    /// gli altri luoghi.
    /// </summary>
    public IReadOnlyDictionary<string, string> BuildingsOn(string place) =>
        place != Place ? new Dictionary<string, string>()
        : Built.All.Where(built => content.Structures.TryGet(built.StructureId, out _))
            .ToDictionary(built => built.PlotId, built => content.Structures.Get(built.StructureId).Visual);

    /// <summary>
    /// Sull'ospite (SNZ-230): <c>null</c> se chi sta in <paramref name="at"/> può usare la <paramref name="structure"/> (lavorarci, prendere dal
    /// suo deposito), se no l'errore: non è costruita, o chi chiede è oltre <c>interaction.workReach</c> dal suo lotto
    /// (<see cref="StructureReach"/>). Eccezione dei luoghi di prova («vai fucina») e della scena di prova, che stanno fuori da ogni luogo
    /// del gioco: lì la struttura del luogo conta come presente, senza lotto e senza distanza. Un client non può mettersi fuori dai luoghi
    /// con un messaggio: l'ospite ne controlla la posizione (movimento e viaggi).
    /// </summary>
    public CoreError? CanUse(StructureId structure, Vector3 at)
    {
        var (place, local) = Locate?.Invoke(at) ?? (string.Empty, at);
        if (place is null)
        {
            return null;
        }

        var reach = (float)content.Parameters.Interaction.WorkReach;
        return StructureReach.Check(Built, structure, homes => place == Place && Sanzen.Core.Levels.Plots.IsNearAny(PlotMarkers, homes, local.X, local.Z, reach));
    }

    /// <summary>Chi decide: le strutture della partita salvata, anche a chi è già entrato.</summary>
    public void Load(Campaign from)
    {
        ArgumentNullException.ThrowIfNull(from);
        Built.Replace((from.BaseCamp ?? CampaignBaseCamp.Empty).Plots.Select(plot => new BuiltStructure(plot.PlotId, plot.StructureId)));
        GD.Print($"{Tag} {Built.All.Count} strutture costruite nella partita");
        TellAll();
    }

    /// <summary>Chi decide, appena costruita una struttura: la mette nella partita, che chi ha deciso salva subito dopo.</summary>
    public void Record()
    {
        if (campaign() is { } current)
        {
            keep(current with { BaseCamp = new CampaignBaseCamp([.. Built.All.Select(built => new CampaignPlot(built.PlotId, built.StructureId))]) });
        }
    }

    /// <summary>Chi decide, dopo il salvataggio: le strutture a tutti i client nel mondo, e qui i luoghi le mettono sui lotti.</summary>
    public void TellAll()
    {
        if (match.IsHost)
        {
            var update = Update();
            foreach (var peer in match.Session!.PeersInWorld)
            {
                match.SendBaseCamp(peer, update);
            }
        }

        Changed?.Invoke();
    }

    /// <summary>Sull'ospite: il client <paramref name="peer"/> è appena entrato, e sa che cosa è costruito.</summary>
    public void Welcome(int peer) => match.SendBaseCamp(peer, Update());

    /// <summary>Sul client: le strutture dette dall'ospite; <c>null</c> o una struttura che i dati non hanno, e restano quelle di prima.</summary>
    public void Receive(BaseCampUpdate? update)
    {
        if (update is null || update.Plots.Any(plot => !content.Structures.TryGet(new StructureId(plot.StructureId), out _)))
        {
            match.LogRefusal(MatchSync.HostPeer, $"{Tag} strutture illeggibili o sconosciute dall'ospite: scartate");
            return;
        }

        Built.Replace(update.Plots.Select(plot => new BuiltStructure(plot.PlotId, new StructureId(plot.StructureId))));
        GD.Print($"{Tag} dall'ospite {Built.All.Count} strutture costruite");
        Changed?.Invoke();
    }

    private BaseCampUpdate Update() => new([.. Built.All.Select(built => new NetPlot(built.PlotId, built.StructureId.Value))]);
}
