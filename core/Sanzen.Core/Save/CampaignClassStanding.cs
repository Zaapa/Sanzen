using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Come sta un personaggio salvato con una classe (SNZ-345, dalla versione 19):
/// <c>{ "class": "warrior", "points": 2, "unlocked": [ { "node": "…", "cost": 1 } ] }</c>, i punti non spesi e i nodi sbloccati del suo
/// albero, nell'ordine in cui si sono sbloccati, col costo pagato (che torna alla classe se l'albero perde il nodo). Le regole sono in <c>Rules/Characters</c>
/// (<c>ClassBook</c>); il passaggio fra le due forme sta in Godot, perché <c>Save</c> non usa <c>Rules</c> (§11.4).
/// </summary>
public sealed record CampaignClassStanding(ClassId Class, int Points, IReadOnlyList<CampaignUnlockedNode> Unlocked);

/// <summary>Un nodo sbloccato nel salvataggio (SNZ-345): l'ID e i punti che è costato.</summary>
public sealed record CampaignUnlockedNode(ClassNodeId Node, int Cost);
