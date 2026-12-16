using System;
using System.Collections.Generic;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Lo scambio finto delle prove di T-016: tiene le richieste di dare della schermata, e la prova risponde al
/// posto dell'ospite. Quello vero è <c>MatchItems</c> (strumenti/test-oggetti).
/// </summary>
public sealed class FakeExchange : IItemExchange
{
    public event Action<string?>? Answered;

    public event Action? InventoryChanged;

    public List<(int Slot, Guid To)> Given { get; } = [];

    public IReadOnlyList<GroundPile> GroundInReach() => [];

    public void Drop(int slot) => throw new NotSupportedException();

    public void PickUp(int id) => throw new NotSupportedException();

    public void Give(int slot, Guid characterId) => Given.Add((slot, characterId));

    public void Arrange(int slot, int to, int? quantity = null) => throw new NotSupportedException();

    public void Answer(string? code)
    {
        InventoryChanged?.Invoke();
        Answered?.Invoke(code);
    }
}
