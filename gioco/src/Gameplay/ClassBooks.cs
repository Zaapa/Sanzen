using System.Collections.Generic;
using System.Linq;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// Il passaggio di forma delle classi di un personaggio (SNZ-345) fra le regole (<see cref="ClassBook"/>), il salvataggio
/// (<see cref="CampaignClassStanding"/>) e la rete (<see cref="NetClassStanding"/>): sta qui perché in Sanzen.Core né <c>Save</c> né
/// <c>Net</c> usano <c>Rules</c> (ARCHITETTURA §11.4). Così anche la run aperta nel dungeon (SNZ-347), fra <see cref="ClassRun"/> e
/// <see cref="CampaignClassRun"/>. Nessuna regola.
/// </summary>
public static class ClassBooks
{
    /// <summary>La run salvata come run delle regole; <c>null</c> se il personaggio non era in una run (SNZ-347).</summary>
    public static ClassRun? RunOf(CampaignClassRun? run) => run is null ? null : new ClassRun(run.Class, run.Floors, run.Kills, run.Boss);

    /// <summary>La run aperta come si salva; <c>null</c> se non ce n'è una (SNZ-347).</summary>
    public static CampaignClassRun? ToSave(ClassRun? run) => run is { } open ? new CampaignClassRun(open.Class, open.Floors, open.Kills, open.Boss) : null;

    /// <summary>Le classi salvate come libro delle regole; nessuna, il libro vuoto.</summary>
    public static ClassBook Of(IReadOnlyList<CampaignClassStanding>? classes) =>
        classes is null || classes.Count == 0
            ? ClassBook.Empty
            : new ClassBook(classes.Select(standing => new KeyValuePair<ClassId, ClassStanding>(standing.Class,
                new ClassStanding(standing.Points, standing.Unlocked.Select(node => new UnlockedNode(node.Node, node.Cost)), standing.Slots))));

    /// <summary>Il libro come si salva, una voce per classe con punti, nodi o la scelta dei posti (SNZ-351), in ordine di ID.</summary>
    public static List<CampaignClassStanding> ToSave(ClassBook book) =>
        [.. book.Standings.Select(pair => new CampaignClassStanding(pair.Key, pair.Value.Points, [.. pair.Value.Paid.Select(node => new CampaignUnlockedNode(node.Node, node.Cost))], pair.Value.Slots))];

    /// <summary>Il libro come viaggia. La scelta dei posti (SNZ-351) non viaggia ancora: in rete i posti sono quelli della classe.</summary>
    public static List<NetClassStanding> ToNet(ClassBook book) =>
        [.. book.Standings.Select(pair => new NetClassStanding(pair.Key.Value, pair.Value.Points, [.. pair.Value.Paid.Select(node => new NetUnlockedNode(node.Node.Value, node.Cost))]))];

    /// <summary>Le classi salvate come viaggiano (il personaggio offerto, T-011).</summary>
    public static List<NetClassStanding> ToNet(IReadOnlyList<CampaignClassStanding>? classes) =>
        [.. (classes ?? []).Select(standing => new NetClassStanding(standing.Class.Value, standing.Points, [.. standing.Unlocked.Select(node => new NetUnlockedNode(node.Node.Value, node.Cost))]))];

    /// <summary>
    /// Le classi arrivate come si salvano; <c>null</c> se non si leggono (punti negativi, un ID vuoto, un costo non positivo, una classe o un
    /// nodo ripetuti).
    /// </summary>
    public static List<CampaignClassStanding>? ToSave(IReadOnlyList<NetClassStanding>? classes)
    {
        if (classes is null)
        {
            return [];
        }

        if (classes.Any(standing => standing is null || standing.Points < 0 || string.IsNullOrEmpty(standing.Class) || standing.Unlocked is null
                || standing.Unlocked.Any(node => node is null || string.IsNullOrEmpty(node.Node) || node.Cost <= 0)
                || standing.Unlocked.Select(node => node.Node).Distinct().Count() != standing.Unlocked.Count)
            || classes.Select(standing => standing.Class).Distinct().Count() != classes.Count)
        {
            return null;
        }

        return [.. classes.Select(standing => new CampaignClassStanding(new ClassId(standing.Class), standing.Points,
            [.. standing.Unlocked.Select(node => new CampaignUnlockedNode(new ClassNodeId(node.Node), node.Cost))]))];
    }

    /// <summary>Le classi arrivate come libro delle regole; <c>null</c> se non si leggono.</summary>
    public static ClassBook? FromNet(IReadOnlyList<NetClassStanding>? classes) => ToSave(classes) is { } saved ? Of(saved) : null;
}
