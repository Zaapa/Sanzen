namespace Sanzen.Core.Save;

/// <summary>
/// Il tempo di gioco della partita (ARCHITETTURA §8.2; le regole stanno in <c>Rules/Time/GameCalendar</c>, SNZ-23). Gli
/// istanti futuri si scrivono in <see cref="TotalGameMinutes"/>.
/// </summary>
public sealed record CampaignTime(int GameDay, int MinuteOfDay, long TotalGameMinutes)
{
    private const int MinutesPerHour = 60;

    /// <summary>L'inizio del tempo di gioco: il primo giorno, al minuto zero.</summary>
    public static CampaignTime Start { get; } = new(1, 0, 0);

    /// <summary>L'inizio di una partita nuova (SNZ-23): il mattino del primo giorno, all'ora <c>time.morningHour</c>.</summary>
    public static CampaignTime FirstMorning(int morningHour) => new(1, morningHour * MinutesPerHour, morningHour * MinutesPerHour);
}
