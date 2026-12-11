namespace Sanzen.Core.Save;

/// <summary>
/// Il tempo di gioco della partita (ARCHITETTURA §8.2; le regole del calendario sono di T-023). Gli
/// istanti futuri si scrivono in <see cref="TotalGameMinutes"/>.
/// </summary>
public sealed record CampaignTime(int GameDay, int MinuteOfDay, long TotalGameMinutes)
{
    /// <summary>L'inizio di una partita nuova: il primo giorno, al minuto zero.</summary>
    public static CampaignTime Start { get; } = new(1, 0, 0);
}
