using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// La somma dei modificatori dei pezzi indossati (SNZ-392, <c>modifiers</c> in <c>oggetti.json</c>), per statistica e modo: ciò che oltre al danno
/// e alla riduzione la fonte dell'equipaggiamento mette nelle statistiche. Le statistiche sono un elenco chiuso (<see cref="StatId"/>), quindi lo è
/// anche questa somma; è una struttura e non un elenco perché si chiede a ogni passo, senza allocare.
/// </summary>
public readonly record struct WornModifiers(
    double MaxHealthAdd,
    double MaxHealthMultiply,
    double DamageAdd,
    double DamageMultiply,
    double DamageReductionAdd,
    double DamageReductionMultiply)
{
    /// <summary>Questa somma con <paramref name="value"/> in più sulla statistica <paramref name="stat"/>, nel modo <paramref name="kind"/>.</summary>
    public WornModifiers Plus(StatId stat, ModifierKind kind, double value) => (stat, kind) switch
    {
        (StatId.MaxHealth, ModifierKind.Add) => this with { MaxHealthAdd = MaxHealthAdd + value },
        (StatId.MaxHealth, ModifierKind.Multiply) => this with { MaxHealthMultiply = MaxHealthMultiply + value },
        (StatId.Damage, ModifierKind.Add) => this with { DamageAdd = DamageAdd + value },
        (StatId.Damage, ModifierKind.Multiply) => this with { DamageMultiply = DamageMultiply + value },
        (StatId.DamageReduction, ModifierKind.Add) => this with { DamageReductionAdd = DamageReductionAdd + value },
        (StatId.DamageReduction, ModifierKind.Multiply) => this with { DamageReductionMultiply = DamageReductionMultiply + value },
        _ => throw new ArgumentOutOfRangeException(nameof(stat), $"{stat} {kind}"),
    };
}
