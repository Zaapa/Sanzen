using System;
using System.Collections.Generic;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Gameplay.Gathering;

/// <summary>
/// I nodi di risorse e i distruttibili su questo PC (SNZ-34): i posti dei luoghi costruiti qui (<see cref="GatheringLook"/>, uno per
/// marcatore) e i segni che l'ospite fa nascere per tutti (<see cref="GatheringMark"/>), con la stessa chiave. Un posto col suo segno è
/// intero; senza, è consumato o rotto: così ogni PC vede lo stato che dice l'ospite, anche chi entra dopo. Una cassa (SNZ-241) non ha
/// segno: è sempre intera, e aprirla lo dice <see cref="Opened"/>. Non decide niente: lo fa chi decide la partita (<c>Net/MatchGathering</c>,
/// <c>Net/MatchItems</c> per le casse).
/// </summary>
public sealed class GatheringBoard
{
    private readonly Dictionary<string, GatheringLook> _looks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GatheringMark> _marks = new(StringComparer.Ordinal);

    /// <summary>Un posto o un segno è arrivato o se n'è andato: la chiave.</summary>
    public event Action<string>? Changed;

    /// <summary>Chi gioca su questo PC usa il nodo con questa chiave; lo riceve chi decide o chi chiede all'ospite.</summary>
    public event Action<string>? Used;

    /// <summary>Chi gioca su questo PC apre la cassa con questa chiave (SNZ-241); la riceve la schermata dell'inventario.</summary>
    public event Action<string>? Opened;

    /// <summary>
    /// Un distruttibile di un luogo costruito qui si è rotto (SNZ-244): il suo segno se n'è andato mentre il posto c'era. Lo sa ogni PC, perché
    /// il segno lo toglie l'ospite per tutti; la chiave.
    /// </summary>
    public event Action<string>? Broken;

    /// <summary>I posti dei luoghi costruiti su questo PC, per chiave.</summary>
    public IReadOnlyDictionary<string, GatheringLook> Looks => _looks;

    /// <summary>Il segno del posto <paramref name="key"/>, se c'è: allora il posto è intero.</summary>
    public GatheringMark? MarkOf(string key) => _marks.GetValueOrDefault(key);

    /// <summary>Se il posto <paramref name="key"/> è intero.</summary>
    public bool IsWhole(string key) => _marks.ContainsKey(key);

    /// <summary>Chi gioca su questo PC usa il nodo <paramref name="key"/>.</summary>
    public void Use(string key) => Used?.Invoke(key);

    /// <summary>Chi gioca su questo PC apre la cassa <paramref name="key"/>.</summary>
    public void Open(string key) => Opened?.Invoke(key);

    internal void Show(GatheringLook look)
    {
        _looks[look.Key] = look;
        Changed?.Invoke(look.Key);
    }

    internal void Hide(GatheringLook look)
    {
        if (_looks.TryGetValue(look.Key, out var known) && ReferenceEquals(known, look))
        {
            _looks.Remove(look.Key);
        }
    }

    internal void Arrive(GatheringMark mark)
    {
        _marks[mark.Key] = mark;
        Changed?.Invoke(mark.Key);
    }

    internal void Leave(GatheringMark mark)
    {
        if (_marks.TryGetValue(mark.Key, out var known) && ReferenceEquals(known, mark))
        {
            _marks.Remove(mark.Key);
            Changed?.Invoke(mark.Key);
            if (mark.Kind == GatheringKind.Breakable && _looks.ContainsKey(mark.Key))
            {
                Broken?.Invoke(mark.Key);
            }
        }
    }
}
