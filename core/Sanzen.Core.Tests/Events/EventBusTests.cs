using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Sim;

namespace Sanzen.Core.Tests.Events;

// ARCHITETTURA §11.3: bus degli eventi sincrono, uno per simulazione, senza rientri.
public class EventBusTests
{
    private sealed record Ping(int Number) : IDomainEvent;

    private sealed record Pong(int Number) : IDomainEvent;

    [Fact]
    public void Publish_CallsHandlersSynchronouslyInSubscriptionOrder()
    {
        var log = new List<string>();
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.Subscribe<Ping>(ping => log.Add($"primo {ping.Number}"));
        builder.Subscribe<Pong>(pong => log.Add($"pong {pong.Number}"));
        builder.Subscribe<Ping>(ping => log.Add($"secondo {ping.Number}"));
        builder.Subscribe<IDomainEvent>(any => log.Add($"tutti {any.GetType().Name}"));
        var simulation = builder.Build();

        simulation.Events.Publish(new Ping(1));
        log.Add("dopo Publish");

        Assert.Equal(["primo 1", "secondo 1", "tutti Ping", "dopo Publish"], log);
    }

    [Fact]
    public void Publish_InsideAHandler_IsDeliveredAfterTheCurrentEvent()
    {
        var log = new List<string>();
        var builder = new SimulationBuilder(ContentDb.Empty);
        var events = builder.Events;
        builder.Subscribe<Ping>(ping =>
        {
            log.Add($"A ping {ping.Number}");
            events.Publish(new Pong(ping.Number));
            log.Add($"A fine {ping.Number}");
        });
        builder.Subscribe<Ping>(ping => log.Add($"B ping {ping.Number}"));
        builder.Subscribe<Pong>(pong => log.Add($"C pong {pong.Number}"));
        var simulation = builder.Build();

        simulation.Events.Publish(new Ping(1));

        Assert.Equal(["A ping 1", "A fine 1", "B ping 1", "C pong 1"], log);
    }

    [Fact]
    public void Publish_AfterAHandlerThrows_TheBusStillWorks()
    {
        var log = new List<string>();
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.Subscribe<Ping>(ping =>
        {
            if (ping.Number == 1)
            {
                throw new InvalidOperationException("difetto di prova");
            }

            log.Add($"ping {ping.Number}");
        });
        var simulation = builder.Build();

        Assert.Throws<InvalidOperationException>(() => simulation.Events.Publish(new Ping(1)));
        simulation.Events.Publish(new Ping(2));

        Assert.Equal(["ping 2"], log);
    }

    [Fact]
    public void EachSimulation_HasItsOwnBus()
    {
        var log = new List<string>();
        var first = new SimulationBuilder(ContentDb.Empty);
        first.Subscribe<Ping>(_ => log.Add("prima"));
        var firstSimulation = first.Build();
        var secondSimulation = new SimulationBuilder(ContentDb.Empty).Build();

        secondSimulation.Events.Publish(new Ping(1));

        Assert.Empty(log);
        Assert.NotSame(firstSimulation.Events, secondSimulation.Events);
    }
}
