using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Sim;

namespace Sanzen.Core.Tests.Sim;

// ARCHITETTURA §11.1 E-5 e §11.3: SimulationBuilder è l'unico punto di composizione di Core.
public class SimulationBuilderTests
{
    private sealed record Ticked(string System, long Tick) : IDomainEvent;

    private sealed class RecordingSystem(string name, List<string> log) : ISimSystem
    {
        public void Tick(SimTick tick) => log.Add($"{name} {tick.Number}");
    }

    private sealed class PublishingSystem(string name, EventBus events) : ISimSystem
    {
        public void Tick(SimTick tick) => events.Publish(new Ticked(name, tick.Number));
    }

    private interface IGreeter
    {
        string Greet();
    }

    private sealed class Greeter(string text) : IGreeter
    {
        public string Greet() => text;
    }

    [Fact]
    public void Tick_ReachesTheSystemsInTheOrderOfTheList()
    {
        var log = new List<string>();
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.AddSystem(new RecordingSystem("tempo", log));
        builder.AddSystem(new RecordingSystem("ricariche", log));
        builder.AddSystem(new RecordingSystem("ia", log));
        var simulation = builder.Build();

        simulation.Tick(new SimTick(1, 0.05));
        simulation.Tick(new SimTick(2, 0.05));

        Assert.Equal(["tempo 1", "ricariche 1", "ia 1", "tempo 2", "ricariche 2", "ia 2"], log);
        Assert.Equal(3, simulation.Systems.Count);
    }

    [Fact]
    public void Systems_PublishOnTheBusOfTheirSimulation()
    {
        var log = new List<string>();
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.AddSystem(new PublishingSystem("tempo", builder.Events));
        builder.Subscribe<Ticked>(ticked => log.Add($"{ticked.System} {ticked.Tick}"));
        var simulation = builder.Build();

        simulation.Tick(new SimTick(5, 0.05));

        Assert.Equal(["tempo 5"], log);
    }

    [Fact]
    public void Strategies_AreChosenByName()
    {
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.AddStrategy<IGreeter>("formal", new Greeter("buongiorno"));
        builder.AddStrategy<IGreeter>("casual", new Greeter("ciao"));
        var simulation = builder.Build();

        Assert.Equal("ciao", simulation.Strategies.Get<IGreeter>("casual").Greet());
        Assert.True(simulation.Strategies.TryGet<IGreeter>("formal", out var formal));
        Assert.Equal("buongiorno", formal!.Greet());
        Assert.False(simulation.Strategies.TryGet<IGreeter>("rude", out _));
        Assert.Throws<KeyNotFoundException>(() => simulation.Strategies.Get<IGreeter>("rude"));
    }

    [Fact]
    public void Strategies_SameNameTwice_IsADefect()
    {
        var builder = new SimulationBuilder(ContentDb.Empty);
        builder.AddStrategy<IGreeter>("formal", new Greeter("buongiorno"));

        Assert.Throws<InvalidOperationException>(() => builder.AddStrategy<IGreeter>("formal", new Greeter("salve")));
    }

    [Fact]
    public void CreateStandard_ComposesASimulationOnTheGivenContent()
    {
        var simulation = SimulationBuilder.CreateStandard(ContentDb.Empty).Build();

        Assert.Same(ContentDb.Empty, simulation.Content);
        simulation.Tick(new SimTick(1, 0.05));
    }

    [Fact]
    public void Build_SealsTheRegistrations()
    {
        var builder = new SimulationBuilder(ContentDb.Empty);
        var simulation = builder.Build();

        Assert.Same(ContentDb.Empty, simulation.Content);
        Assert.Throws<InvalidOperationException>(() => builder.AddSystem(new RecordingSystem("tardi", [])));
        Assert.Throws<InvalidOperationException>(() => builder.Subscribe<Ticked>(_ => { }));
        Assert.Throws<InvalidOperationException>(() => builder.AddStrategy<IGreeter>("tardi", new Greeter("")));
        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }
}
