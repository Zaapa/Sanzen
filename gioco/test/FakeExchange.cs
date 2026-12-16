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

    /// <summary>I corpi a portata che la prova mette davanti alla schermata (SNZ-43).</summary>
    public List<CorpseInReach> Corpses { get; } = [];

    /// <summary>Le richieste di prendere da un corpo: il corpo e la pila, o <c>null</c> per tutto.</summary>
    public List<(int Id, int? Slot)> Taken { get; } = [];

    public IReadOnlyList<CorpseInReach> CorpsesInReach() => Corpses;

    public void TakeFromCorpse(int id, int? slot) => Taken.Add((id, slot));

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
