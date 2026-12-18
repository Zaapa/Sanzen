using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Se un personaggio ha l'arma in mano o riposta (ARCHITETTURA §7.4 «Le armi riposte»). La estrae chi colpisce, chi è colpito e chi è
/// preso di mira, e <see cref="CombatParameters.SheatheAfterSeconds"/> dopo l'ultimo di questi la ripone. Il comando la estrae e la ripone
/// quando si vuole: estratta così resta fuori finché non lo si ripreme, e riposta così torna in mano al prossimo colpo, dato o preso.
/// <para>Chi ha un'arma con cui non sa ancora colpire (<c>showsWeapon</c> falso in <c>classi.json</c>) la prende solo col comando, e per
/// colpire la ripone; il tiro invece la tiene in mano (<see cref="Shot"/>).</para>
/// Non tocca danni né tempi: dice solo che cosa si vede.
/// </summary>
/// <param name="parameters">I tempi.</param>
/// <param name="strikesWithIt">Se i colpi della classe sono fatti con l'arma.</param>
public sealed class WeaponDraw(CombatParameters parameters, bool strikesWithIt)
{
    private double _left;
    private bool _isHeld;
    private bool _isPutAway;
    private bool _wasDead;

    /// <summary>Vero se l'arma è in mano.</summary>
    public bool IsDrawn { get; private set; }

    /// <summary>È partito un suo colpo.</summary>
    public void Strike()
    {
        if (strikesWithIt)
        {
            Blow();
        }
        else
        {
            (IsDrawn, _isHeld) = (false, false);
        }
    }

    /// <summary>
    /// Ha tirato (SNZ-358): l'arco è l'arma con cui si tira, anche per chi non colpisce con la sua arma, e il tiro lo tiene in mano come un colpo
    /// tiene la spada. Estratto col comando, come lo estrae la mira, resta in mano finché non lo si ripreme.
    /// </summary>
    public void Shot() => Blow();

    /// <summary>Ha preso un colpo.</summary>
    public void Hurt()
    {
        if (strikesWithIt)
        {
            Blow();
        }
    }

    /// <summary>Tiene lo scudo alzato (SNZ-190): le armi escono e restano fuori, anche se le aveva riposte col comando. Si dice a ogni passo.</summary>
    public void Guard() => Blow();

    /// <summary>Un nemico l'ha preso di mira: si può dire una volta o a ogni passo. Chi l'arma l'ha appena riposta da sé non la riestrae.</summary>
    public void Targeted()
    {
        if (strikesWithIt)
        {
            _left = parameters.SheatheAfterSeconds;
            IsDrawn |= !_isPutAway;
        }
    }

    /// <summary>Il comando: estrae o ripone.</summary>
    public void Toggle()
    {
        IsDrawn = !IsDrawn;
        (_isHeld, _isPutAway) = (IsDrawn, !IsDrawn);
    }

    /// <summary>
    /// Passa il tempo. Chi muore resta com'è, cioè come lo si vede: <paramref name="isInHand"/> dice dov'è l'arma sul corpo, che il colpo
    /// mortale o un gesto a metà possono aver lasciato dall'altra parte. Tornato in vita ha l'arma riposta.
    /// </summary>
    public void Step(double seconds, bool isDead, bool isInHand)
    {
        if (isDead || _wasDead)
        {
            (_left, _isHeld, _isPutAway, IsDrawn) = (0, false, false, isInHand && isDead);
            _wasDead = isDead;
            return;
        }

        _left = Math.Max(0, _left - seconds);
        if (_left <= 0)
        {
            (IsDrawn, _isPutAway) = (_isHeld, false);
        }
    }

    private void Blow()
    {
        (_left, _isPutAway, IsDrawn) = (parameters.SheatheAfterSeconds, false, true);
    }
}
