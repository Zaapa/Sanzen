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
    public const int MinutesPerDay = GameTimeLimits.MinutesPerDay;

    /// <summary>Una differenza più grande, in minuti di gioco, è un salto; una più piccola un client la recupera poco a poco.</summary>
    public const int JumpMinutes = 10;

    // Quanto corre di più, o di meno, un client che recupera: mai indietro.
    private const double CatchUpRate = 0.5;

    // Su un client: quanto manca all'ora dell'ospite, in minuti di gioco (negativo se è andato più in là); di quanto l'ultimo messaggio
    // era più indietro, se non si è ancora creduto; e se deve stare fermo.
    private double _gap;
    private double _doubt;
    private bool _isHeld;

    /// <summary>Se c'è una partita aperta di cui si sa l'ora. Un client non la sa finché non gliela dice l'ospite.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Se il tempo lo decide questo PC.</summary>
    public bool IsDeciding { get; private set; }

    public int Day { get; private set; } = 1;

    /// <summary>Il minuto del giorno, da 0 a 1439.</summary>
    public int MinuteOfDay { get; private set; }

    public long TotalGameMinutes { get; private set; }

    /// <summary>La parte del minuto in corso già passata, da 0 a 1 escluso: non si salva.</summary>
    public double PartOfMinute { get; private set; }

    /// <summary>Il tempo trascorso, con la parte del minuto in corso.</summary>
    public double ElapsedMinutes => TotalGameMinutes + PartOfMinute;

    /// <summary>Che giorno è e che ora fa; <c>null</c> se non si sa.</summary>
    public GameTime? Now => IsRunning ? new GameTime(Day, MinuteOfDay / MinutesPerHour, MinuteOfDay % MinutesPerHour) : null;

    /// <summary>L'ora con la parte che manca alla seguente (6:30 è 6,5), continua da un passo all'altro: la segue la luce.</summary>
    public double HourOfDay => (MinuteOfDay + PartOfMinute) / MinutesPerHour;

    /// <summary>La partita aperta su questo PC riprende da qui, e il tempo lo decide lui.</summary>
    public void Decide(int day, int minuteOfDay, long totalGameMinutes) => Set(day, minuteOfDay, totalGameMinutes, 0, true);

    /// <summary>
    /// Il tempo detto dall'ospite, su un client. La prima volta e a ogni salto (<see cref="JumpMinutes"/>) vale subito; una differenza
    /// piccola, per il ritardo della rete o un PC lento, si recupera andando un po' più in fretta o più piano, così la luce non scatta.
    /// Un messaggio può solo arrivare tardi: se dice un'ora più indietro di quella attesa ci si crede dal secondo di fila.
    /// </summary>
    public void Follow(int day, int minuteOfDay, long totalGameMinutes, double partOfMinute = 0)
    {
        Check(day, minuteOfDay, totalGameMinutes, partOfMinute);
        var minutes = totalGameMinutes - TotalGameMinutes;
        if (IsRunning && !IsDeciding && ((day - Day) * (long)MinutesPerDay) + minuteOfDay - MinuteOfDay == minutes)
        {
            var change = minutes + partOfMinute - PartOfMinute - _gap;
            var sure = change < 0 ? Math.Max(change, _doubt) : change;
            if (Math.Abs(_gap + sure) <= JumpMinutes)
            {
                (_gap, _doubt, _isHeld) = (_gap + sure, change - sure, false);
                return;
            }
        }

        Set(day, minuteOfDay, totalGameMinutes, partOfMinute, false);
    }

    /// <summary>Su un client: l'ospite è fermo, o tace da troppo. L'ora resta questa finché non ne dice un'altra.</summary>
    public void Hold()
    {
        if (!IsDeciding)
        {
            _isHeld = true;
        }
    }

    /// <summary>
    /// Il comando di prova «ora» o «giorno» (SNZ-213): il calendario va al giorno <paramref name="day"/>, al minuto <paramref name="minuteOfDay"/>,
    /// subito e senza gli eventi del giorno nuovo. Il tempo trascorso cambia della stessa differenza, e non va sotto zero. Solo chi decide.
    /// </summary>
    public void MoveTo(int day, int minuteOfDay)
    {
        if (!IsDeciding)
        {
            throw new InvalidOperationException("Il calendario lo sposta solo chi decide il tempo della partita.");
        }

        var total = TotalGameMinutes + ((day - (long)Day) * MinutesPerDay) + minuteOfDay - MinuteOfDay;
        Set(day, minuteOfDay, Math.Max(0, total), 0, true);
    }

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

        if (!IsRunning || _isHeld)
        {
            return;
        }

        var caughtUp = Math.Clamp(_gap, -gameMinutes * CatchUpRate, gameMinutes * CatchUpRate);
        _gap -= caughtUp;
        var passed = PartOfMinute + gameMinutes + caughtUp;
        var whole = (long)passed;
        PartOfMinute = 0;
        while (whole >= MinutesPerDay - MinuteOfDay)
        {
            if (Day == GameTimeLimits.MaxDay)
            {
                // Più in là il salvataggio non si rileggerebbe: il tempo si ferma qui.
                TotalGameMinutes += MinutesPerDay - 1 - MinuteOfDay;
                MinuteOfDay = MinutesPerDay - 1;
                return;
            }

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
        PartOfMinute = passed - Math.Floor(passed);
    }

    /// <summary>
    /// La giornata si chiude (RF-32): si passa al prossimo mattino che viene, all'ora <c>time.morningHour</c>: dopo mezzanotte è
    /// quello dello stesso giorno, dall'ora del mattino in poi quello del giorno dopo. Poi si salva con <paramref name="save"/>, così nel salvataggio c'è anche ciò che il giorno nuovo ha cambiato. Se il salvataggio non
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

        PartOfMinute = 0;
        var untilMorning = (time.MorningHour * MinutesPerHour) - MinuteOfDay;
        Advance(untilMorning > 0 ? untilMorning : untilMorning + MinutesPerDay, publish);
        return save();
    }

    private void Set(int day, int minuteOfDay, long totalGameMinutes, double partOfMinute, bool deciding)
    {
        Check(day, minuteOfDay, totalGameMinutes, partOfMinute);
        (Day, MinuteOfDay, TotalGameMinutes, PartOfMinute) = (day, minuteOfDay, totalGameMinutes, partOfMinute);
        (IsRunning, IsDeciding, _gap, _doubt, _isHeld) = (true, deciding, 0, 0, false);
    }

    private static void Check(int day, int minuteOfDay, long totalGameMinutes, double partOfMinute)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, GameTimeLimits.MaxDay);
        ArgumentOutOfRangeException.ThrowIfNegative(minuteOfDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minuteOfDay, MinutesPerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(totalGameMinutes);
        if (partOfMinute is not (>= 0 and < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(partOfMinute), partOfMinute, "La parte di un minuto va da 0 a 1 escluso.");
        }
    }
}
