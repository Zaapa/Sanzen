namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che il salvataggio chiede ai luoghi del gioco per far ricominciare un personaggio (T-011, D-42): lo dà
/// chi compone il gioco, e quando i luoghi verranno dai dati lo daranno loro.
/// </summary>
/// <param name="BaseCamp">Il campo base: dove comincia il personaggio nuovo e chi ha un ultimo punto non più valido.</param>
/// <param name="Exists">Se quel punto sta in un luogo che c'è.</param>
/// <param name="IsDungeon">Se quel luogo è un dungeon.</param>
public sealed record WorldPlaces(CharacterLocation BaseCamp, Func<CharacterLocation, bool> Exists, Func<string, bool> IsDungeon)
{
    /// <summary>
    /// Davanti al portale del dungeon, sull'altare della città (ND-01, D-86): dove ricomincia chi era in un luogo che non c'è più, come la
    /// regione uscita dal gioco; <c>null</c> se la città non ha il portale, e allora vale il campo base.
    /// </summary>
    public CharacterLocation? Altar { get; init; }

    /// <summary>
    /// Se il luogo con questo nome è uno di quelli del gioco (ND-01): chi era in uno che non lo è più ricomincia all'<see cref="Altar"/>.
    /// Senza, ogni luogo si dà per conosciuto.
    /// </summary>
    public Func<string, bool>? Knows { get; init; }
}
