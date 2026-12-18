using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che cosa serve per finire un annuncio (SNZ-364, <c>goal</c> in <c>quest.json</c>). Ogni tipo (<see cref="QuestKind"/>) ha i suoi campi, e
/// gli altri non si scrivono: la Caccia <see cref="SpeciesId"/> e <see cref="Count"/>; la Raccolta <see cref="ItemId"/> e <see cref="Count"/>; la
/// Profondità <see cref="Floor"/>; il Capo <see cref="SpeciesId"/>, il boss di un dungeon. Lo controlla <see cref="QuestDef.Validate"/>.
/// </summary>
public sealed record QuestGoalDef
{
    /// <summary>La specie da uccidere (Caccia) o il boss da vincere (Capo), da <c>specie.json</c>.</summary>
    public SpeciesId? SpeciesId { get; init; }

    /// <summary>L'oggetto da consegnare (Raccolta), da <c>oggetti.json</c>.</summary>
    public ItemId? ItemId { get; init; }

    /// <summary>Quanti (Caccia e Raccolta), da 1; negli altri tipi non si scrive.</summary>
    public int Count { get; init; }

    /// <summary>Il piano da raggiungere (Profondità), da 1 all'ultimo piano del dungeon più profondo; negli altri tipi non si scrive.</summary>
    public int Floor { get; init; }
}
