using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che cosa chiede un annuncio della bacheca (SNZ-364, docs/BACHECA_QUEST.md §3): nel file è <c>"hunt"</c> (Caccia: uccidere N di una specie),
/// <c>"deliver"</c> (Raccolta: consegnare al bancone N di un oggetto), <c>"reach_floor"</c> (Profondità: arrivare a un piano) o
/// <c>"defeat_boss"</c> (Capo: vincere il boss di un dungeon). Ogni tipo ha i suoi campi in <c>goal</c> (<see cref="QuestGoalDef"/>).
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<QuestKind>))]
public enum QuestKind
{
    Hunt,
    Deliver,
    ReachFloor,
    DefeatBoss,
}
