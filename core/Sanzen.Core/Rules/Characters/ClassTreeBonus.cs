using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La somma dei potenziamenti sbloccati nell'albero della classe della run (SNZ-345), per statistica e modo (E-2): ciò che la fonte
/// <c>class_tree</c> mette nelle statistiche. Le statistiche sono un elenco chiuso (<see cref="StatId"/>), quindi lo è anche questa somma.
/// </summary>
public readonly record struct ClassTreeBonus(
    double MaxHealthAdd,
    double MaxHealthMultiply,
    double DamageAdd,
    double DamageMultiply,
    double DamageReductionAdd,
    double DamageReductionMultiply)
{
    /// <summary>Questa somma con <paramref name="value"/> in più sulla statistica <paramref name="stat"/>, nel modo <paramref name="kind"/>.</summary>
    public ClassTreeBonus Plus(StatId stat, ModifierKind kind, double value) => (stat, kind) switch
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
