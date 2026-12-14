using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Ids;

/// <summary>
/// L'aspetto di un personaggio (SNZ-121): solo ID, di <c>tinte.json</c>, <c>vestiti.json</c> e, per gli occhi (SNZ-147), <c>occhi.json</c>. La barba (SNZ-151) ha il colore dei capelli. Lo stesso record sta nel
/// salvataggio e viaggia in rete. La lettura non fallisce mai (<see cref="CharacterAppearanceJsonConverter"/>): ciò che
/// manca o non è un testo resta un ID vuoto, e un aspetto con un ID che i registri non hanno vale quello di partenza
/// (<see cref="Registries.Appearances.OrStarting"/>).
/// </summary>
[JsonConverter(typeof(CharacterAppearanceJsonConverter))]
public sealed record CharacterAppearance(
    DyeId Skin,
    WearableId Hair,
    DyeId HairDye,
    WearableId Top,
    DyeId TopDye,
    WearableId Bottom,
    DyeId BottomDye,
    WearableId Shoes,
    DyeId ShoesDye,
    EyesId Eyes,
    DyeId EyesDye,
    WearableId Beard);
