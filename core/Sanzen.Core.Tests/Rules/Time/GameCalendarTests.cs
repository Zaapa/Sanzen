using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Time;

// SNZ-23: RF-30 … RF-33, D-23, D-38.
public sealed class GameCalendarTests
{
    private static readonly TimeParameters Parameters = new(20, 7);

    private readonly List<IDomainEvent> _events = [];

    [Fact]
    public void OnlyAnOpenGame_HasATime()
    {
        var calendar = new GameCalendar();
        calendar.Advance(600, _events.Add);

        Assert.False(calendar.IsRunning);
        Assert.Null(calendar.Now);
        Assert.Equal(0, calendar.TotalGameMinutes);

        calendar.Decide(3, 840, 3720);
        Assert.Equal(new GameTime(3, 14, 0), calendar.Now);
        Assert.Equal(3720, ((IGameClock)calendar).TotalGameMinutes);

        calendar.Stop();
        calendar.Advance(600, _events.Add);
        Assert.Null(calendar.Now);
        Assert.Equal(3720, calendar.TotalGameMinutes);
        Assert.Empty(_events);
    }

    [Fact]
    public void AtMidnight_TheDayAdvances_AndTheElapsedTimeGoesOn()
    {
        var calendar = At(3, 23, 58);

        calendar.Advance(1.5, _events.Add);
        Assert.Equal(new GameTime(3, 23, 59), calendar.Now);
        Assert.Equal(23 + (59.5 / 60), calendar.HourOfDay, 9);
        Assert.Empty(_events);

        calendar.Advance(1, _events.Add);
        Assert.Equal(new GameTime(4, 0, 0), calendar.Now);
        Assert.Equal(3 * 1440, calendar.TotalGameMinutes);
        Assert.Equal([new DayStarted(4)], _events);
    }

    [Fact]
    public void SeveralMidnightsAtOnce_AreOneDayStartedEach_AndWhoListensReadsThatMidnight()
    {
        var calendar = At(1, 12, 0);
        var read = new List<(GameTime?, long)>();

        calendar.Advance((2 * 1440) + 90, happened =>
        {
            _events.Add(happened);
            read.Add((calendar.Now, calendar.TotalGameMinutes));
        });

        Assert.Equal([new DayStarted(2), new DayStarted(3)], _events);
        Assert.Equal([(new GameTime(2, 0, 0), 1440L), (new GameTime(3, 0, 0), 2880L)], read);
        Assert.Equal(new GameTime(3, 13, 30), calendar.Now);
    }

    [Fact]
    public void OnAClient_TheTimeIsTheHosts_GoesOnByItself_AndPublishesNothing()
    {
        var calendar = new GameCalendar();

        calendar.Follow(2, 1439, 2879);
        calendar.Advance(2, _events.Add);
        Assert.Equal((true, false, new GameTime(3, 0, 1)), (calendar.IsRunning, calendar.IsDeciding, calendar.Now));
        Assert.Empty(_events);

        // Un salto vale subito; all'indietro, che l'ospite non fa mai, dal secondo messaggio.
        calendar.Follow(3, 60, 2940, 0.5);
        Assert.Equal((new GameTime(3, 1, 0), 2940.5), (calendar.Now, calendar.ElapsedMinutes));
        calendar.Follow(1, 0, 0);
        Assert.Equal(2940.5, calendar.ElapsedMinutes);
        calendar.Follow(1, 1, 1);
        Assert.Equal((new GameTime(1, 0, 1), 1.0), (calendar.Now, calendar.ElapsedMinutes));
        Assert.Throws<InvalidOperationException>(() => calendar.PassToMorning(Parameters, _events.Add, () => Result<int>.Success(1)));
    }

    [Theory]
    [InlineData(3.0)]
    [InlineData(-3.0)]
    [InlineData(0.3)]
    [InlineData(-0.3)]
    public void OnAClient_ASmallDifference_IsCaughtUpLittleByLittle_NeverGoingBack(double gap)
    {
        // A cavallo di mezzanotte, come il resto.
        var (calendar, host) = (new GameCalendar(), 1438.5);
        calendar.Follow(1, 1438, 1438, 0.5);
        host += gap;
        for (var message = 0; message < 2; message++)
        {
            calendar.Follow(host < 1440 ? 1 : 2, (int)host % 1440, (int)host, host - Math.Floor(host));
        }

        Assert.Equal(1438.5, calendar.ElapsedMinutes);

        // Passi di un decimo di minuto: ognuno vale fra mezzo e uno e mezzo, e dopo il doppio della differenza è la stessa ora.
        for (var step = 0; step < 70; step++)
        {
            var before = calendar.ElapsedMinutes;
            calendar.Advance(0.1, _events.Add);
            Assert.InRange(calendar.ElapsedMinutes - before, 0.05 - 1e-9, 0.15 + 1e-9);
            host += 0.1;
        }

        Assert.Equal(host, calendar.ElapsedMinutes, 6);
        Assert.Equal((2, 1440L), (calendar.Day, calendar.TotalGameMinutes - calendar.MinuteOfDay));
        Assert.Empty(_events);
    }

    [Fact]
    public void OnAClient_OneLateMessage_ChangesNothing_AndOfTwoTheLessLateIsBelieved()
    {
        var calendar = new GameCalendar();
        calendar.Follow(1, 600, 600);
        calendar.Advance(20, _events.Add);

        calendar.Follow(1, 617, 617);
        calendar.Advance(1, _events.Add);
        Assert.Equal(621, calendar.ElapsedMinutes, 9);

        // Il seguente è puntuale, quindi quello di prima era solo in ritardo.
        calendar.Follow(1, 621, 621);
        calendar.Follow(1, 616, 616);
        calendar.Follow(1, 619, 619);
        calendar.Advance(10, _events.Add);
        Assert.Equal(629, calendar.ElapsedMinutes, 9);
    }

    [Fact]
    public void OnAClient_AHeldTime_StandsStill_UntilTheHostSpeaksAgain()
    {
        var calendar = new GameCalendar();
        calendar.Follow(1, 600, 600);
        calendar.Hold();
        calendar.Advance(5, _events.Add);
        Assert.Equal(new GameTime(1, 10, 0), calendar.Now);

        calendar.Follow(1, 600, 600);
        calendar.Advance(5, _events.Add);
        Assert.Equal(new GameTime(1, 10, 5), calendar.Now);

        // Chi decide il tempo non lo ferma nessuno.
        var host = At(1, 10, 0);
        host.Hold();
        host.Advance(5, _events.Add);
        Assert.Equal(new GameTime(1, 10, 5), host.Now);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, -1, 0)]
    [InlineData(1, 1440, 0)]
    [InlineData(1, 0, -1)]
    public void ATimeThatDoesNotExist_IsADefect(int day, int minute, long total) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar().Decide(day, minute, total));

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TheTimeNeverGoesBack(double minutes) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => At(1, 8, 0).Advance(minutes, _events.Add));

    // «Sì, stesso giorno» (la persona, 13/12/2026): chi dorme dopo mezzanotte si sveglia quella mattina, non quella dopo.
    [Theory]
    [InlineData(22, 30, 4)]
    [InlineData(23, 59, 4)]
    [InlineData(0, 0, 3)]
    [InlineData(2, 15, 3)]
    [InlineData(6, 59, 3)]
    [InlineData(7, 0, 4)]
    [InlineData(14, 0, 4)]
    public void PassToMorning_IsTheNextMorningToCome_ThenItSaves(int hour, int minute, int wakesOnDay)
    {
        var calendar = At(3, hour, minute);
        calendar.Advance(0.4, _events.Add);
        var order = new List<string>();

        var saved = calendar.PassToMorning(
            Parameters,
            happened => order.Add($"{happened}"),
            () =>
            {
                order.Add($"salva {calendar.Now}");
                return Result<int>.Success(7);
            });

        // Il giorno comincia a mezzanotte: se è già passata non comincia un'altra volta.
        Assert.Equal(7, saved.Value);
        Assert.Equal(new GameTime(wakesOnDay, 7, 0), calendar.Now);
        Assert.Equal(((wakesOnDay - 1) * 1440) + 420, calendar.ElapsedMinutes);
        Assert.Equal(7.0, calendar.HourOfDay);
        var saving = $"salva {new GameTime(wakesOnDay, 7, 0)}";
        Assert.Equal(wakesOnDay == 3 ? [saving] : [$"{new DayStarted(4)}", saving], order);
    }

    [Fact]
    public void PassToMorning_WhenTheSaveFails_KeepsTheNewDay_AndGivesTheError()
    {
        var calendar = At(3, 22, 0);

        var saved = calendar.PassToMorning(Parameters, _events.Add, () => Result<int>.Failure([new Error("save_write_failed", "disco pieno")]));

        Assert.Equal("save_write_failed", Assert.Single(saved.Errors).Code);
        Assert.Equal(new GameTime(4, 7, 0), calendar.Now);
    }

    [Fact]
    public void InTheSimulation_ADayLastsItsRealMinutes_AndWhatIsDailySubscribesToDayStarted()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Write(TestParameters.FileName, TestParameters.With(dayLengthRealMinutes: 24));
        var content = ContentLoader.Load(data.Source).Value;
        var days = new List<int>();
        var simulation = SimulationBuilder.CreateStandard(content).Subscribe<DayStarted>(started => days.Add(started.GameDay)).Build();
        var calendar = simulation.State.Calendar;

        // Nel menu, a partita chiusa, il tempo è fermo.
        simulation.Tick(new SimTick(1, 600));
        Assert.Null(calendar.Now);

        // Con un giorno di 24 minuti reali, un minuto di gioco è un secondo: 10 ore sono 600 secondi, a 30 passi al secondo.
        calendar.Decide(3, 840, 3720);
        for (var step = 0; step < 600 * 30; step++)
        {
            simulation.Tick(new SimTick(step, 1 / 30.0));
        }

        Assert.InRange(calendar.TotalGameMinutes, (3 * 1440) - 1, 3 * 1440);
        simulation.Tick(new SimTick(0, 1));
        Assert.Equal([4], days);
    }

    [Fact]
    public void WithoutContents_TheStandardSimulationStillTicks() =>
        SimulationBuilder.CreateStandard(ContentDb.Empty).Build().Tick(new SimTick(1, 0.05));

    // SNZ-213: «ora» e «giorno» della console di prova spostano il calendario di chi decide, senza gli eventi del giorno nuovo.
    [Fact]
    public void MoveTo_PutsTheCalendarOnThatDayAndMinute_AndTheElapsedTimeMovesAsMuch()
    {
        var calendar = new GameCalendar();
        calendar.Decide(3, 840, 3720);

        calendar.MoveTo(3, 1350);
        Assert.Equal(new GameTime(3, 22, 30), calendar.Now);
        Assert.Equal(3720 + 510, calendar.TotalGameMinutes);

        calendar.MoveTo(5, 1350);
        Assert.Equal(new GameTime(5, 22, 30), calendar.Now);
        Assert.Equal(3720 + 510 + 2880, calendar.TotalGameMinutes);

        calendar.MoveTo(1, 0);
        Assert.Equal(new GameTime(1, 0, 0), calendar.Now);
        Assert.Equal(0, calendar.TotalGameMinutes);
        Assert.Empty(_events);
    }

    [Fact]
    public void MoveTo_IsOnlyForWhoDecides()
    {
        var calendar = new GameCalendar();
        calendar.Follow(3, 840, 3720);

        Assert.Throws<InvalidOperationException>(() => calendar.MoveTo(3, 900));
        Assert.Throws<InvalidOperationException>(() => new GameCalendar().MoveTo(1, 0));
    }

    private static GameCalendar At(int day, int hour, int minute)
    {
        var calendar = new GameCalendar();
        calendar.Decide(day, (hour * 60) + minute, ((day - 1) * 1440L) + (hour * 60) + minute);
        return calendar;
    }
}
