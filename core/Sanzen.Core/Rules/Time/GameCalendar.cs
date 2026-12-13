using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Time;

/// <summary>
/// Il calendario della partita (SNZ-23, D-23, RF-30 … RF-33): giorni numerati e minuti, che scorrono solo a partita aperta.
/// Da solo e sull'ospite il tempo lo decide questo PC (<see cref="Decide"/>); su un client segue quello dell'ospite
/// (<see cref="Follow"/>) e fra un messaggio e l'altro va avanti da sé. Solo chi decide pubblica <see cref="DayStarted"/>.
/// L'ora non si mostra mai a schermo (RF-30): la legge, con <see cref="Now"/>, chi consulta un orologio nel mondo.
/// </summary>
public sealed class GameCalendar : IGameClock
{
    public const int MinutesPerHour = 60;
    public const int MinutesPerDay = 24 * MinutesPerHour;

    // La parte del minuto in corso già passata, da 0 a 1 escluso: non si salva.
    private double _partOfMinute;

    /// <summary>Se c'è una partita aperta di cui si sa l'ora. Un client non la sa finché non gliela dice l'ospite.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Se il tempo lo decide questo PC.</summary>
    public bool IsDeciding { get; private set; }

    public int Day { get; private set; } = 1;

    /// <summary>Il minuto del giorno, da 0 a 1439.</summary>
    public int MinuteOfDay { get; private set; }

    public long TotalGameMinutes { get; private set; }

    /// <summary>Che giorno è e che ora fa; <c>null</c> se non si sa.</summary>
    public GameTime? Now => IsRunning ? new GameTime(Day, MinuteOfDay / MinutesPerHour, MinuteOfDay % MinutesPerHour) : null;

    /// <summary>L'ora con la parte che manca alla seguente (6:30 è 6,5), continua da un passo all'altro: la segue la luce.</summary>
    public double HourOfDay => (MinuteOfDay + _partOfMinute) / MinutesPerHour;

    /// <summary>La partita aperta su questo PC riprende da qui, e il tempo lo decide lui.</summary>
    public void Decide(int day, int minuteOfDay, long totalGameMinutes) => Set(day, minuteOfDay, totalGameMinutes, true);

    /// <summary>Il tempo detto dall'ospite, su un client: vale subito, anche se torna indietro di poco.</summary>
    public void Follow(int day, int minuteOfDay, long totalGameMinutes) => Set(day, minuteOfDay, totalGameMinutes, false);

    /// <summary>La partita si chiude: il tempo si ferma, e non si sa più che ora è.</summary>
    public void Stop() => IsRunning = IsDeciding = false;

    /// <summary>Passano dei minuti di gioco. A ogni mezzanotte il giorno avanza e chi decide pubblica <see cref="DayStarted"/>.</summary>
    public void Advance(double gameMinutes, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        if (!(gameMinutes >= 0 && double.IsFinite(gameMinutes)))
        {
            throw new ArgumentOutOfRangeException(nameof(gameMinutes), gameMinutes, "Il tempo di gioco non torna indietro.");
        }

        if (!IsRunning)
        {
            return;
        }

        var passed = _partOfMinute + gameMinutes;
        var whole = (long)passed;
        _partOfMinute = 0;
        while (whole >= MinutesPerDay - MinuteOfDay)
        {
            whole -= MinutesPerDay - MinuteOfDay;
            TotalGameMinutes += MinutesPerDay - MinuteOfDay;
            MinuteOfDay = 0;
            Day++;
            if (IsDeciding)
            {
                publish(new DayStarted(Day));
            }
        }

        MinuteOfDay += (int)whole;
        TotalGameMinutes += whole;
        _partOfMinute = passed - Math.Floor(passed);
    }

    /// <summary>
    /// La giornata si chiude (RF-32): si passa al mattino del giorno dopo, all'ora <c>time.morningHour</c>, e poi si salva con
    /// <paramref name="save"/>, così nel salvataggio c'è anche ciò che il giorno nuovo ha cambiato. Se il salvataggio non
    /// riesce il giorno nuovo resta, e l'errore torna a chi ha chiamato. Chi dorme, e dove, lo decide chi la chiama.
    /// </summary>
    public Result<T> PassToMorning<T>(TimeParameters time, Action<IDomainEvent> publish, Func<Result<T>> save)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(save);
        if (!IsDeciding)
        {
            throw new InvalidOperationException("La giornata la chiude solo chi decide il tempo della partita.");
        }

        _partOfMinute = 0;
        Advance(MinutesPerDay - MinuteOfDay + (time.MorningHour * MinutesPerHour), publish);
        return save();
    }

    private void Set(int day, int minuteOfDay, long totalGameMinutes, bool deciding)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(minuteOfDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minuteOfDay, MinutesPerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(totalGameMinutes);
        (Day, MinuteOfDay, TotalGameMinutes, _partOfMinute) = (day, minuteOfDay, totalGameMinutes, 0);
        (IsRunning, IsDeciding) = (true, deciding);
    }
}
