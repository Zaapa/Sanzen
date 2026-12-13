using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Time;

namespace Sanzen.Core.Sim;

/// <summary>
/// Il sistema del tempo (ARCHITETTURA §11.3, SNZ-23): a ogni passo il calendario va avanti di quanto vale quel pezzo di tempo
/// reale, con un giorno lungo <c>time.dayLengthRealMinutes</c> minuti. Senza una partita aperta non fa niente.
/// </summary>
public sealed class TimeSystem(GameCalendar calendar, ContentDb content, Action<IDomainEvent> publish) : ISimSystem
{
    private const double SecondsPerMinute = 60;

    private readonly GameCalendar _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
    private readonly ContentDb _content = content ?? throw new ArgumentNullException(nameof(content));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    public void Tick(SimTick tick)
    {
        if (_calendar.IsRunning)
        {
            var dayInSeconds = _content.Parameters.Time.DayLengthRealMinutes * SecondsPerMinute;
            _calendar.Advance(tick.DeltaSeconds * GameCalendar.MinutesPerDay / dayInSeconds, _publish);
        }
    }
}
