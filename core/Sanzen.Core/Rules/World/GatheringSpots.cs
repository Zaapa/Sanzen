using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// I nodi di risorse e gli oggetti distruttibili dei luoghi (SNZ-34, T-034, ARCHITETTURA §7.5, §8.1). Ognuno sta su un marcatore
/// (<c>nodo_minerale</c>, <c>nodo_erba</c>, <c>distruttibile</c>) e ha la sua chiave, il luogo e la cella (<c>Levels/GatheringMarkers</c>), uguale
/// su ogni PC e da un salvataggio all'altro; la sua voce di <c>raccolta.json</c> la sceglie la chiave fra quelle del suo tipo
/// (<see cref="DefinitionOf"/>). Un nodo usato, o un distruttibile rotto, dà ciò che dice la voce (<see cref="Take"/>) e resta
/// consumato fino al giorno di gioco in cui torna com'era (<see cref="Regrow"/>), che è ciò che si salva (<see cref="Spent"/>). Le
/// regole sono di chi decide: l'ospite, o da soli questo PC.
/// </summary>
public sealed class GatheringSpots
{
    private const int IdBytes = 16;

    private readonly Dictionary<GatheringKind, GatheringDef[]> _byKind;
    private readonly SortedDictionary<string, int> _spent = new(StringComparer.Ordinal);

    /// <param name="definitions">Le voci di <c>raccolta.json</c>, nell'ordine del file.</param>
    /// <param name="spent">Ciò che il salvataggio dice consumato o rotto; <c>null</c> è niente.</param>
    public GatheringSpots(IReadOnlyList<GatheringDef> definitions, IEnumerable<SpentSpot>? spent)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        _byKind = definitions.GroupBy(definition => definition.Kind).ToDictionary(group => group.Key, group => group.ToArray());
        foreach (var spot in spent ?? [])
        {
            _spent[spot.Key] = spot.ReadyDay;
        }
    }

    /// <summary>Ciò che è consumato o rotto adesso, col giorno in cui torna, nell'ordine delle chiavi: lo si salva così.</summary>
    public IReadOnlyList<SpentSpot> Spent => [.. _spent.Select(spot => new SpentSpot(spot.Key, spot.Value))];

    /// <summary>L'identità del combattente di un distruttibile (chi si colpisce), la stessa su ogni PC: viene dalla chiave.</summary>
    public static Guid CombatantIdOf(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"raccolta\n{key}")).AsSpan(0, IdBytes));
    }

    /// <summary>
    /// Se dal centro del corpo <paramref name="body"/> si arriva al nodo, il cui punto d'invito è <paramref name="spot"/>, entro
    /// <paramref name="reach"/> metri: come l'invito (<see cref="InteractionChoice"/>), contato nello spazio.
    /// </summary>
    public static bool CanReach(Vector3 body, Vector3 spot, float reach) => Vector3.Distance(body, spot) <= reach;

    /// <summary>
    /// La voce di <paramref name="kind"/> che tocca alla chiave <paramref name="key"/>: con una voce sola quella, con più voci una
    /// scelta dalla chiave e sempre la stessa; <c>null</c> se i dati non ne hanno.
    /// </summary>
    public GatheringDef? DefinitionOf(string key, GatheringKind kind)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byKind.TryGetValue(kind, out var definitions) ? definitions[(int)(Fnv(key) % (uint)definitions.Length)] : null;
    }

    /// <summary>Se il nodo o il distruttibile <paramref name="key"/> è consumato o rotto.</summary>
    public bool IsSpent(string key) => _spent.ContainsKey(key);

    /// <summary>
    /// Il nodo <paramref name="key"/> si raccoglie, o il distruttibile si rompe, nel giorno di gioco <paramref name="today"/>: dà ciò che
    /// dice la sua voce (<see cref="LootTable"/>, col caso di <paramref name="roll"/>) e resta consumato per i giorni della voce. Se è già
    /// consumato, o i dati non hanno voci del suo tipo, non dà niente e niente cambia.
    /// </summary>
    public Result<IReadOnlyList<(ItemId Item, int Quantity)>> Take(string key, GatheringKind kind, int today, Func<double> roll)
    {
        ArgumentNullException.ThrowIfNull(roll);
        if (IsSpent(key))
        {
            return Result<IReadOnlyList<(ItemId Item, int Quantity)>>.Failure([new Error(GatheringErrorCodes.Spent, key)]);
        }

        if (DefinitionOf(key, kind) is not { } definition)
        {
            return Result<IReadOnlyList<(ItemId Item, int Quantity)>>.Failure([new Error(GatheringErrorCodes.Unknown, $"{kind} · {key}")]);
        }

        _spent[key] = today + definition.Days;
        return Result<IReadOnlyList<(ItemId Item, int Quantity)>>.Success(LootTable.Roll(definition.Loot, roll));
    }

    /// <summary>Nel giorno di gioco <paramref name="today"/> torna com'era ciò che doveva tornare entro oggi: le loro chiavi, in ordine.</summary>
    public IReadOnlyList<string> Regrow(int today)
    {
        var ready = _spent.Where(spot => spot.Value <= today).Select(spot => spot.Key).ToList();
        foreach (var key in ready)
        {
            _spent.Remove(key);
        }

        return ready;
    }

    // FNV-1a a 32 bit sui byte UTF-8: lo stesso numero su ogni PC e con ogni versione di .NET (string.GetHashCode cambia a ogni avvio).
    private static uint Fnv(string text)
    {
        var hash = 2166136261u;
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            hash = unchecked((hash ^ value) * 16777619u);
        }

        return hash;
    }
}
