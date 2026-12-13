namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Se si sta in piedi o accovacciati (SNZ-112). Una pressione del comando abbassa, un'altra rialza, e anche mettersi a
/// correre rialza. Ci si rialza solo dove c'è spazio: se non c'è, la richiesta resta, e si torna in piedi appena si esce.
/// Chi si trova in piedi dove in piedi non ci sta (rientrato sotto un ostacolo basso) si abbassa da sé.
/// </summary>
public sealed class Posture
{
    private bool _wantsLow;
    private bool _ignoresRun;

    /// <summary>Vero se il corpo è basso.</summary>
    public bool IsLow { get; private set; }

    /// <summary>
    /// Il comando è stato premuto. Chi lo preme tenendo già la corsa si abbassa: per rialzarsi correndo la deve ripremere.
    /// </summary>
    public void Toggle()
    {
        _wantsLow = !_wantsLow;
        _ignoresRun = _wantsLow;
    }

    /// <summary>Ci si abbassa, comunque si fosse: la corsa, per rialzare, va ripremuta.</summary>
    public void Lower() => (_wantsLow, _ignoresRun) = (true, true);

    /// <summary>Ci si rialza per saltare (SNZ-118), comunque si fosse.</summary>
    public void Rise() => _wantsLow = false;

    /// <summary>Un passo.</summary>
    /// <param name="holdsRun">Il comando della corsa è giù.</param>
    /// <param name="wouldRun">E in piedi, adesso, correrebbe: ci si muove, e non all'indietro.</param>
    /// <param name="fitsStanding">Lì c'è posto per stare in piedi.</param>
    /// <param name="isSliding">Si sta scivolando (SNZ-119): il corpo è basso finché dura.</param>
    public void Step(bool holdsRun, bool wouldRun, bool fitsStanding, bool isSliding = false)
    {
        _ignoresRun &= holdsRun;
        _wantsLow &= !wouldRun || _ignoresRun;
        IsLow = _wantsLow || !fitsStanding || isSliding;
    }

    /// <summary>È morto: il corpo resta com'è, e tornando in vita si rialza, se c'è spazio.</summary>
    public void Forget() => (_wantsLow, _ignoresRun) = (false, false);
}
