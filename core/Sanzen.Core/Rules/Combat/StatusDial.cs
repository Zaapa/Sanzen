namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Le icone degli stati di un combattente (SNZ-302, docs/ABILITA_CLASSE.md §7): sopra un nemico, e sotto la vita di chi gioca. Una per stato, nell'ordine
/// di <see cref="StatusBadgeKind"/>, ognuna col suo arco che si svuota (<see cref="Drain"/>). Il temprato non si mostra mentre è ancora congelato, e la
/// protezione che uno ha messo su di sé (lo scudo alzato dal balzo) non è «protetto». Una per combattente, riusata: non crea niente.
/// </summary>
public sealed class StatusDial
{
    /// <summary>Quante icone al più.</summary>
    public const int Most = 6;

    private readonly Drain[] _drains = [new(), new(), new(), new(), new(), new()];

    /// <summary>
    /// Le icone di <paramref name="statuses"/> in <paramref name="into"/> (almeno <see cref="Most"/> posti), e quante sono. <paramref name="self"/> è chi
    /// li porta, se lo si sa: la sua protezione propria non si mostra.
    /// </summary>
    public int Read(CombatStatuses statuses, Guid? self, Span<StatusBadge> into)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        if (into.Length < Most)
        {
            throw new ArgumentException($"servono almeno {Most} posti", nameof(into));
        }

        var count = 0;
        Put(into, ref count, StatusBadgeKind.Taunted, statuses.TauntSeconds);
        Put(into, ref count, StatusBadgeKind.Burning, statuses.BurnSeconds);
        Put(into, ref count, StatusBadgeKind.Frozen, statuses.FrozenSeconds);
        Put(into, ref count, StatusBadgeKind.Chilled, statuses.IsChilled ? statuses.ChillSeconds : 0, statuses.ChillStacks);
        Put(into, ref count, StatusBadgeKind.Tempered, statuses.IsFrozen ? 0 : statuses.TemperedSeconds);
        Put(into, ref count, StatusBadgeKind.Sheltered, self is { } owner && statuses.ShelteredBy == owner ? 0 : statuses.ShelterSeconds);
        return count;
    }

    // Uno stato: il suo arco scende sempre, anche quando non c'è (così riparte pieno), e c'è un'icona solo se resta del tempo.
    private void Put(Span<StatusBadge> into, ref int count, StatusBadgeKind kind, double seconds, int stacks = 0)
    {
        var fill = _drains[(int)kind].Fill(seconds);
        if (fill > 0)
        {
            into[count++] = new StatusBadge(kind, fill, stacks);
        }
    }
}
