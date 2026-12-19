using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Levels;

/// <summary>Che cosa cambia un luogo, e quindi in quale luogo si può fare (<see cref="PlaceUse"/>).</summary>
public enum PlaceAct
{
    /// <summary>Costruire su un lotto.</summary>
    Build,

    /// <summary>Rompere un distruttibile o un pezzo che si rompe, o consumare un nodo di risorse.</summary>
    Break,

    /// <summary>Aprire il baule.</summary>
    OpenChest,
}

/// <summary>
/// Che cosa si può fare in un luogo, secondo il suo tipo (SNZ-30, RF-40, RF-41). In città non si costruisce e non si distrugge
/// niente, e il baule non si apre: vale per ogni edificio che ci sta, che resta com'è, coi suoi rompibili che si vedono e fermano.
/// Negli altri luoghi tutto come prima. Lo chiede chi costruisce, chi rompe e chi apre, prima di farlo: in gruppo l'ospite.
/// </summary>
public static class PlaceUse
{
    /// <summary>Se nel luogo di tipo <paramref name="place"/> si può fare <paramref name="act"/>.</summary>
    public static bool Allows(LevelKind place, PlaceAct act) => place != LevelKind.Town || act switch
    {
        PlaceAct.Build or PlaceAct.Break or PlaceAct.OpenChest => false,
        _ => true,
    };

    /// <summary>Che cosa fa al luogo l'interazione di un marcatore, o <c>null</c> se non lo cambia (un mercante, un letto).</summary>
    public static PlaceAct? ActOf(LevelMarkerKind marker) => marker switch
    {
        LevelMarkerKind.Plot => PlaceAct.Build,
        LevelMarkerKind.Breakable or LevelMarkerKind.OreNode or LevelMarkerKind.HerbNode => PlaceAct.Break,
        LevelMarkerKind.Chest or LevelMarkerKind.GroupChest => PlaceAct.OpenChest,
        _ => null,
    };

    /// <summary>
    /// Se nel luogo di tipo <paramref name="place"/> il marcatore <paramref name="marker"/> offre la sua interazione. L'albero della classe si apre
    /// fuori dal dungeon (SNZ-351, D-98): nelle sue stanze no.
    /// </summary>
    public static bool Offers(LevelKind place, LevelMarkerKind marker) =>
        marker == LevelMarkerKind.ClassTree ? !place.IsDungeonRoom() : ActOf(marker) is not { } act || Allows(place, act);

    /// <summary>
    /// Se nel luogo di tipo <paramref name="place"/> si hanno in mano le abilità della classe e i posti rapidi delle pozioni (SNZ-384): la classe vale
    /// nel dungeon, dal piano 1 in poi, e nei luoghi di prova; in città, negli edifici e al campo base no, e l'HUD non li mostra. <c>null</c> è la scena
    /// di prova, che non è un luogo del gioco: lì tutto come prima.
    /// </summary>
    public static bool UsesClassKit(LevelKind? place) => place is not { } kind || kind.IsDungeonRoom() || kind == LevelKind.Trial;

    /// <summary>Se nel luogo di tipo <paramref name="place"/> il pezzo <paramref name="piece"/> si rompe; se no ferma come un altro.</summary>
    public static bool Breaks(LevelKind place, PieceDef piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return piece.Breakable && Allows(place, PlaceAct.Break);
    }
}
