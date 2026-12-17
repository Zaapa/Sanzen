using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Lo scudo di chi para (SNZ-190), coi numeri della sua classe (<see cref="GuardDef"/>). Tenendo il comando lo scudo è alzato: un colpo da davanti,
/// entro <see cref="GuardDef.ArcDegrees"/>, perde <see cref="GuardDef.Reduction"/> del suo danno e costa <see cref="GuardDef.StaminaPerBlock"/> di
/// stamina, quella del personaggio (<see cref="StaminaPool"/>, SNZ-246, che spendono anche gli attacchi); quando un colpo parato la finisce lo scudo
/// si abbassa. Con la stamina finita lo scudo si alza più piano (la persona, 17/12: «si alza più piano»): ci mette <see cref="GuardDef.RaiseSeconds"/>
/// per <see cref="StaminaPool.SpentSlowdown"/>, e finché non è su non para; con la stamina è su subito. A scudo giù la stamina torna, a scudo alzato no.
/// <para>La parata perfetta: un colpo da davanti che arriva entro <see cref="GuardDef.ParrySeconds"/> da quando lo scudo si è alzato non fa niente e
/// non costa niente; la finestra si apre quando lo scudo è su, anche dopo l'alzata lenta. Vale solo se prima lo scudo era stato giù per <see cref="GuardDef.ParryRearmSeconds"/>: alzarlo e abbassarlo di continuo non
/// tiene aperta la finestra. Che cosa succede a chi ha colpito e il contrattacco li decide <see cref="Damage"/>.</para>
/// Sta su chi lo usa, nel suo <see cref="Combatant"/>: sull'ospite quello che decide, su un client quello che si vede.
/// </summary>
public sealed class ShieldGuard
{
    private bool _isHeld;
    private bool _canParry;
    private double _raisedFor;
    private double _loweredFor = double.PositiveInfinity;

    // Gli arrotondamenti dei passi.
    private const double Slack = 1e-9;

    // Quanto manca perché lo scudo che si alza a stamina finita sia su; null se non si sta alzando.
    private double? _risingLeft;

    /// <param name="definition">I numeri dello scudo.</param>
    /// <param name="pool">La stamina del personaggio, che lo scudo spende e il cui tornare tiene fermo a scudo alzato.</param>
    public ShieldGuard(GuardDef definition, StaminaPool pool)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(pool);
        Definition = definition;
        Pool = pool;
    }

    public GuardDef Definition { get; }

    /// <summary>La stamina del personaggio, la stessa di <see cref="Combatant.Stamina"/>.</summary>
    public StaminaPool Pool { get; }

    /// <summary>La stamina di adesso, da 0 alla piena.</summary>
    public double Stamina => Pool.Current;

    /// <summary>Vero se lo scudo è alzato.</summary>
    public bool IsRaised { get; private set; }

    /// <summary>Vero mentre lo scudo si sta alzando, a stamina finita (SNZ-246): non para ancora.</summary>
    public bool IsRaising => _risingLeft is not null;

    /// <summary>Vero dopo che la stamina è finita, finché non torna piena: lo scudo si alza più piano.</summary>
    public bool IsSpent => Pool.IsSpent;

    /// <summary>Vero se adesso un colpo da davanti sarebbe una parata perfetta.</summary>
    public bool IsPerfect => IsRaised && _canParry && _raisedFor <= Definition.ParrySeconds;

    /// <summary>A che parte dell'andatura si va: <see cref="GuardDef.PaceShare"/> con lo scudo alzato, se no tutta.</summary>
    public float PaceShare => IsRaised ? (float)Definition.PaceShare : 1f;

    /// <summary>Il comando è tenuto, o no: lo scudo si alza o si abbassa adesso. Si può dire a ogni passo.</summary>
    public void Hold(bool isHeld)
    {
        _isHeld = isHeld;
        Settle();
    }

    /// <summary>Passano <paramref name="seconds"/> secondi: a scudo giù la stamina torna (la fa tornare lo scudo, che sa se è alzato).</summary>
    public void Tick(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        Pool.Tick(seconds, recovers: !IsRaised);
        if (IsRaised)
        {
            _raisedFor += seconds;
            return;
        }

        _loweredFor += seconds;
        _risingLeft -= seconds;
        Settle();
    }

    /// <summary>
    /// Arriva un colpo da <paramref name="attacker"/> su chi sta in <paramref name="defender"/> e guarda verso <paramref name="yaw"/> (la convenzione
    /// di <see cref="MeleeArc"/>): com'è andata per lo scudo. Un colpo parato, non perfetto, costa la resistenza, e se la finisce lo scudo si abbassa.
    /// </summary>
    public GuardOutcome Meet(Vector3 defender, float yaw, Vector3 attacker)
    {
        if (!IsRaised || !MeleeArc.IsWithinArc(new Vector2(defender.X, defender.Z), yaw, new Vector2(attacker.X, attacker.Z), Definition.ArcDegrees))
        {
            return GuardOutcome.None;
        }

        if (IsPerfect)
        {
            return GuardOutcome.Parried;
        }

        Spend(Definition.StaminaPerBlock);
        return GuardOutcome.Blocked;
    }

    /// <summary>Su un client: l'ospite ha detto che lo scudo ha parato un colpo, e la stamina scende come là.</summary>
    public void Blocked() => Spend(Definition.StaminaPerBlock);

    /// <summary>I punti che restano di un colpo di <paramref name="amount"/> parato dallo scudo.</summary>
    public int Reduce(int amount) => (int)Math.Round(amount * (1 - Definition.Reduction), MidpointRounding.AwayFromZero);

    // Un colpo parato: se finisce la stamina lo scudo si abbassa, e tenuto si rialza più piano.
    private void Spend(double stamina)
    {
        if (Pool.Spend(stamina).Exhausted)
        {
            Lower();
        }

        Settle();
    }

    private void Settle()
    {
        if (!_isHeld)
        {
            _risingLeft = null;
            Lower();
        }
        else if (!IsRaised && (!IsSpent || _risingLeft <= Slack))
        {
            (IsRaised, _raisedFor, _canParry, _risingLeft) = (true, 0, _loweredFor >= Definition.ParryRearmSeconds, null);
        }
        else if (!IsRaised)
        {
            _risingLeft ??= Definition.RaiseSeconds * Pool.SpentSlowdown;
            if (_risingLeft <= Slack)
            {
                (IsRaised, _raisedFor, _canParry, _risingLeft) = (true, 0, _loweredFor >= Definition.ParryRearmSeconds, null);
            }
        }
    }

    private void Lower()
    {
        if (IsRaised)
        {
            (IsRaised, _loweredFor) = (false, 0);
        }
    }
}
