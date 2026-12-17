using System;
using System.Collections.Generic;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Le casse finte delle prove della schermata (SNZ-241): tengono le richieste, e la prova dice com'è la cassa al posto dell'ospite. Quelle
/// vere sono in <c>MatchItems</c> (strumenti/test-gruppo).
/// </summary>
public sealed class FakeChests : IChestExchange
{
    public event Action<string>? ChestChanged;

    /// <summary>Le casse come le sa questo PC.</summary>
    public Dictionary<string, CharacterInventory> Known { get; } = [];

    /// <summary>Le casse a portata.</summary>
    public HashSet<string> InReach { get; } = [];

    /// <summary>Le casse aperte, in ordine.</summary>
    public List<string> Opened { get; } = [];

    /// <summary>Le richieste di prendere: la cassa e il posto, o <c>null</c> per tutto.</summary>
    public List<(string Key, int? Slot)> Taken { get; } = [];

    /// <summary>Le richieste di mettere: la cassa e il posto dello zaino.</summary>
    public List<(string Key, int Slot)> Put { get; } = [];

    public CharacterInventory? ChestOf(string key) => Known.GetValueOrDefault(key);

    public bool CanReachChest(string key) => InReach.Contains(key);

    public void OpenChest(string key) => Opened.Add(key);

    public void TakeFromChest(string key, int? slot) => Taken.Add((key, slot));

    public void PutInChest(string key, int slot) => Put.Add((key, slot));

    /// <summary>La prova dice com'è la cassa, come farebbe l'ospite.</summary>
    public void Tell(string key, CharacterInventory items)
    {
        Known[key] = items;
        ChestChanged?.Invoke(key);
    }
}
