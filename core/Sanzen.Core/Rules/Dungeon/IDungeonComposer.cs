using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Chi compone un piano del dungeon dai pezzi disegnati a mano (ARCHITETTURA §11.3): una strategia registrata in
/// <c>SimulationBuilder</c> col suo nome, che il bioma sceglie col campo <c>composer</c>. Lo stesso seme dà lo stesso piano.
/// <paramref name="groups"/> sono i gruppi di stanze caricati, fra i quali quelli dei temi del bioma (SNZ-186): il compositore prende quelli
/// che il piano vuole, per nome.
/// </summary>
public interface IDungeonComposer
{
    Result<FloorLayout> Compose(FloorSeed seed, BiomeDef biome, IReadOnlyList<RoomGroup> groups);
}
