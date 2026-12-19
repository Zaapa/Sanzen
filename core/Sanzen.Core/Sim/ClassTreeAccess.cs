using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Sim;

/// <summary>
/// Dove si apre l'albero della classe (SNZ-351, ND-09, D-98): alla gilda, e comunque fuori dal dungeon; in un piano del dungeon (un luogo che un bioma
/// ha fra i suoi piani, come per le gesta, <see cref="DungeonDeeds"/>) no. Lo chiede chi apre la schermata, prima di aprirla.
/// </summary>
public static class ClassTreeAccess
{
    /// <summary>Se nel luogo <paramref name="place"/> l'albero della classe si apre.</summary>
    public static bool Opens(ContentDb content, string place)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(place);
        return DungeonDeeds.FloorOf(content, place) is null;
    }
}
