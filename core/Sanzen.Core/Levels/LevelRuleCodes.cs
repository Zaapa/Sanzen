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

    /// <summary>Una stanza più piccola della misura minima.</summary>
    public const string SmallRoom = "small_room";

    /// <summary>Un'uscita che non sta sul suo lato, o non è larga 2 m e alta 3.</summary>
    public const string Door = "door";

    /// <summary>Un marcatore in cui non si arriva.</summary>
    public const string Unreachable = "unreachable";
}
