using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Lo scudo di chi para (SNZ-190), coi numeri della sua classe (<see cref="GuardDef"/>). Tenendo il comando lo scudo è alzato: un colpo da davanti,
/// entro <see cref="GuardDef.ArcDegrees"/>, perde <see cref="GuardDef.Reduction"/> del suo danno e costa <see cref="GuardDef.StaminaPerBlock"/> di
/// resistenza; quando la resistenza finisce lo scudo si abbassa, e non si rialza finché non è tornata piena. A scudo giù la resistenza torna.
/// <para>La parata perfetta: un colpo da davanti che arriva entro <see cref="GuardDef.ParrySeconds"/> da quando lo scudo si è alzato non fa niente e
/// non costa niente. Vale solo se prima lo scudo era stato giù per <see cref="GuardDef.ParryRearmSeconds"/>: alzarlo e abbassarlo di continuo non
/// tiene aperta la finestra. Che cosa succede a chi ha colpito e il contrattacco li decide <see cref="Damage"/>.</para>
/// Sta su chi lo usa, nel suo <see cref="Combatant"/>: sull'ospite quello che decide, su un client quello che si vede.
/// </summary>
public sealed class ShieldGuard
{
    private bool _isHeld;
    private bool _canParry;
    private double _raisedFor;
    private double _loweredFor = double.PositiveInfinity;

    public ShieldGuard(GuardDef definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Definition = definition;
        Stamina = definition.Stamina;
    }

    public GuardDef Definition { get; }

    /// <summary>La resistenza di adesso, da 0 a <see cref="GuardDef.Stamina"/>.</summary>
    public double Stamina { get; private set; }

    /// <summary>Vero se lo scudo è alzato.</summary>
    public bool IsRaised { get; private set; }

    /// <summary>Vero dopo che la resistenza è finita, finché non torna piena: lo scudo non si alza.</summary>
    public bool IsSpent { get; private set; }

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

    /// <summary>Passano <paramref name="seconds"/> secondi: a scudo giù la resistenza torna.</summary>
    public void Tick(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (IsRaised)
        {
            _raisedFor += seconds;
            return;
        }

        _loweredFor += seconds;
        Stamina = Math.Min(Definition.Stamina, Stamina + (Definition.StaminaPerSecond * seconds));
        if (IsSpent && Stamina >= Definition.Stamina)
        {
            IsSpent = false;
            Settle();
        }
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

    /// <summary>Su un client: l'ospite ha detto che lo scudo ha parato un colpo, e la resistenza scende come là.</summary>
    public void Blocked() => Spend(Definition.StaminaPerBlock);

    /// <summary>I punti che restano di un colpo di <paramref name="amount"/> parato dallo scudo.</summary>
    public int Reduce(int amount) => (int)Math.Round(amount * (1 - Definition.Reduction), MidpointRounding.AwayFromZero);

    private void Spend(double stamina)
    {
        Stamina = Math.Max(0, Stamina - stamina);
        if (Stamina <= 0)
        {
            IsSpent = true;
            Settle();
        }
    }

    private void Settle()
    {
        var wanted = _isHeld && !IsSpent;
        if (wanted && !IsRaised)
        {
            (IsRaised, _raisedFor, _canParry) = (true, 0, _loweredFor >= Definition.ParryRearmSeconds);
        }
        else if (!wanted && IsRaised)
        {
            (IsRaised, _loweredFor) = (false, 0);
        }
    }
}
