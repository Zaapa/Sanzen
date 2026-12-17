namespace Sanzen.Core.Rules.World;

/// <summary>
/// Chi arriva nel luogo di una grande cassa (SNZ-254): per ogni giocatore la cassa del luogo in cui era l'ultima volta che lo si è
/// guardato. Si arriva quando la cassa cambia e quella nuova c'è; la prima volta che lo si guarda (chi entra in partita, chi rinasce nel
/// salvataggio) non è un arrivo, e nemmeno uscire dal luogo di una cassa. La tiene chi decide: l'ospite, o da soli questo PC.
/// </summary>
public sealed class ChestArrivals
{
    private readonly Dictionary<int, string?> _where = [];

    /// <summary>
    /// Il giocatore <paramref name="who"/> adesso è nel luogo della grande cassa <paramref name="chest"/> (<c>null</c>: dove non ce n'è).
    /// Vero se vi è appena arrivato da un altro luogo.
    /// </summary>
    public bool Arrives(int who, string? chest)
    {
        var known = _where.TryGetValue(who, out var before);
        _where[who] = chest;
        return known && chest is not null && !string.Equals(before, chest, StringComparison.Ordinal);
    }

    /// <summary>Il giocatore <paramref name="who"/> non c'è più: se torna, la prima volta non è un arrivo.</summary>
    public void Forget(int who) => _where.Remove(who);
}
