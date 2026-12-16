namespace Sanzen.Core.Levels;

/// <summary>
/// Le misure e le chiusure di ARCHITETTURA §7.5 che <see cref="LevelCheck"/> controlla. Non sono errori dei dati: un luogo
/// che non le rispetta si apre lo stesso, e lo ferma la prova di livello 1.
/// </summary>
public static class LevelRuleCodes
{
    /// <summary>Non si sa da dove si entra: manca <c>inizio</c> o un'uscita.</summary>
    public const string NoStart = "no_start";

    /// <summary>Al chiuso, una cella senza soffitto.</summary>
    public const string NoCeiling = "no_ceiling";

    /// <summary>Un soffitto troppo basso.</summary>
    public const string LowCeiling = "low_ceiling";

    /// <summary>Al chiuso, un buco in un muro.</summary>
    public const string Gap = "gap";

    /// <summary>Si arriva camminando fuori dal luogo, o dove non c'è pavimento.</summary>
    public const string OpenEdge = "open_edge";

    /// <summary>All'aperto, si vede oltre il bordo.</summary>
    public const string LowEdge = "low_edge";

    /// <summary>Un corridoio più stretto di 4 m, che non è una porta.</summary>
    public const string Narrow = "narrow";

    /// <summary>Una stanza più piccola della misura minima, o del lato minimo della sua tipologia (SNZ-168).</summary>
    public const string SmallRoom = "small_room";

    /// <summary>Una stanza del dungeon più grande del lato massimo della sua tipologia (SNZ-168).</summary>
    public const string LargeRoom = "large_room";

    /// <summary>In una stanza del dungeon, un corridoio più largo di quanto dice la sua tipologia (SNZ-168).</summary>
    public const string WideCorridor = "wide_corridor";

    /// <summary>Una stanza del dungeon che non dice la sua tipologia (SNZ-168).</summary>
    public const string RoomType = "room_type";

    /// <summary>Un'uscita che non sta sul suo lato, o non è larga 2 m e alta 3.</summary>
    public const string Door = "door";

    /// <summary>Una scala stretta, ripida, con poco spazio sopra o che non porta da nessuna parte.</summary>
    public const string Stairs = "stairs";

    /// <summary>Si può cadere: un soppalco o il fianco di una scala senza parapetto.</summary>
    public const string OpenLedge = "open_ledge";

    /// <summary>Un marcatore in cui non si arriva.</summary>
    public const string Unreachable = "unreachable";
}
