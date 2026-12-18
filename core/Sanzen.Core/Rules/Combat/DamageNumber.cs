using Sanzen.Core.Common;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il numero che compare sopra chi è colpito o curato (SNZ-225): di che tipo è e quanti punti dice. Il valore è quello deciso da chi decide (l'ospite,
/// o da soli questo PC): sul client arriva con la vita detta dall'ospite, quindi tutti vedono lo stesso numero dello stesso colpo.
/// </summary>
/// <param name="Kind">Di che tipo: il colore, o il segno.</param>
/// <param name="Value">I punti; 0 per la parata perfetta, la schivata e il colpo preso da chi protegge, che hanno il segno al posto del numero.</param>
public readonly record struct DamageNumber(DamageNumberKind Kind, int Value)
{
    /// <summary>La schivata (SNZ-113): il segno, senza numero.</summary>
    public static DamageNumber Dodged => new(DamageNumberKind.Dodge, 0);

    /// <summary>Se si mostra il numero; se no, il segno del tipo.</summary>
    public bool ShowsValue => Kind is not (DamageNumberKind.Parry or DamageNumberKind.Dodge or DamageNumberKind.Covered);

    /// <summary>
    /// Il numero di un colpo: la parata perfetta ha il suo segno, il colpo preso da chi protegge la parola «Protetto» e la bruciatura il suo numero
    /// (SNZ-298); se no i punti persi (anche 0, se l'armatura li toglie tutti, e dopo una parata ciò
    /// che resta), col colore di chi li ha persi. Chi qui non ha un combattente (sul client, un compagno) è un alleato.
    /// </summary>
    /// <param name="damaged">Il colpo.</param>
    /// <param name="team">La squadra del colpito, se combatte qui.</param>
    public static DamageNumber Of(CombatantDamaged damaged, CombatTeam? team)
    {
        ArgumentNullException.ThrowIfNull(damaged);
        if (damaged.Guard == GuardOutcome.Parried)
        {
            return new DamageNumber(DamageNumberKind.Parry, 0);
        }

        if (damaged.Guard == GuardOutcome.Covered)
        {
            return new DamageNumber(DamageNumberKind.Covered, 0);
        }

        if (damaged.Burn)
        {
            return new DamageNumber(DamageNumberKind.Burn, damaged.Amount);
        }

        return new DamageNumber(team is null or CombatTeam.Players ? DamageNumberKind.AllyDamage : DamageNumberKind.EnemyDamage, damaged.Amount);
    }

    /// <summary>Il numero di una cura: i punti resi.</summary>
    public static DamageNumber Of(CombatantHealed healed)
    {
        ArgumentNullException.ThrowIfNull(healed);
        return new DamageNumber(DamageNumberKind.Heal, healed.Amount);
    }

    /// <summary>
    /// Sul client, i punti di una cura nella vita <paramref name="now"/> detta dall'ospite dopo <paramref name="before"/>; 0 se non è una cura. È una
    /// cura la vita che sale senza un colpo (<paramref name="hit"/>: un colpo, anche schivato), con la stessa massima, per chi era vivo e non KO e
    /// non lo è: chi rinasce o è rialzato torna, non si cura, e una massima che cambia (un livello, l'equipaggiamento) non è una cura.
    /// </summary>
    public static int HealIn(ToldHealth before, ToldHealth now, bool hit)
    {
        var healed = !hit && now.Max == before.Max && before is { Health: > 0, Down: false } && !now.Down;
        return healed ? Math.Max(0, now.Health - before.Health) : 0;
    }
}
