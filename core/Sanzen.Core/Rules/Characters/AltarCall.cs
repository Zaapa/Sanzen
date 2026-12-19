namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La chiamata all'altare (SNZ-409): in gruppo, quando uno usa il portale della città, chi decide non porta subito tutti nel dungeon. Ognuno dei
/// personaggi presenti sceglie la sua classe della run; chi ha usato il portale l'ha già scelta. La discesa parte quando tutti hanno confermato, o
/// passato il tempo massimo (<c>dungeon.altarWaitSeconds</c>): chi non ha scelto entra con la classe che ha, quella proposta. Chi esce dalla partita
/// non si aspetta più. Nessun ID di classe qui (E-1): solo chi si aspetta e fino a quando.
/// </summary>
public sealed class AltarCall
{
    private readonly List<Guid> _waiting = [];
    private double _until;

    /// <summary>Se la chiamata è aperta: qualcuno ha usato il portale e la discesa non è ancora partita.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>I personaggi che non hanno ancora confermato la classe, nell'ordine in cui erano presenti.</summary>
    public IReadOnlyList<Guid> Waiting => _waiting;

    /// <summary>
    /// <paramref name="caller"/> ha usato il portale all'istante <paramref name="now"/> (in secondi), con i personaggi <paramref name="members"/> presenti:
    /// si aspettano tutti gli altri, al più per <paramref name="seconds"/>. Vero se la chiamata si apre; falso se non c'è nessuno da aspettare, e allora si
    /// entra subito, o se una chiamata è già aperta, che non cambia.
    /// </summary>
    public bool Open(IEnumerable<Guid> members, Guid? caller, double now, double seconds)
    {
        ArgumentNullException.ThrowIfNull(members);
        if (IsOpen)
        {
            return false;
        }

        _waiting.Clear();
        _waiting.AddRange(members.Distinct().Where(member => member != caller));
        IsOpen = _waiting.Count > 0;
        _until = now + Math.Max(0, seconds);
        return IsOpen;
    }

    /// <summary><paramref name="member"/> ha confermato la sua classe: vero se lo si aspettava.</summary>
    public bool Confirm(Guid member) => IsOpen && _waiting.Remove(member);

    /// <summary>Restano da aspettare solo quelli ancora in <paramref name="present"/>: vero se qualcuno è uscito.</summary>
    public bool Keep(IReadOnlyCollection<Guid> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return IsOpen && _waiting.RemoveAll(member => !present.Contains(member)) > 0;
    }

    /// <summary>I secondi interi che mancano al tempo massimo, all'istante <paramref name="now"/>; 0 a chiamata chiusa.</summary>
    public int SecondsLeft(double now) => IsOpen ? (int)Math.Ceiling(Math.Max(0, _until - now)) : 0;

    /// <summary>Se la discesa parte adesso: tutti hanno confermato, o il tempo massimo è passato.</summary>
    public bool IsDue(double now) => IsOpen && (_waiting.Count == 0 || now >= _until);

    /// <summary>La discesa è partita, o non partirà più: la chiamata si chiude.</summary>
    public void Close()
    {
        IsOpen = false;
        _waiting.Clear();
    }
}
