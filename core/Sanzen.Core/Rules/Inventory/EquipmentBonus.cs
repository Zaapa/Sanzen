using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Ciò che l'equipaggiamento cambia nel combattimento (T-015): l'arma aggiunge il suo danno a quello del
/// personaggio, l'armatura toglie la sua riduzione da ogni colpo subito, senza scendere sotto zero. I valori
/// vengono dalle definizioni degli oggetti; nelle statistiche (T-018, E-2) sono i modificatori della fonte
/// «equipaggiamento» (<see cref="ToModifiers"/>).
/// </summary>
public sealed record EquipmentBonus(int Damage, int DamageReduction)
{
    public static EquipmentBonus None { get; } = new(0, 0);

    /// <summary>Il danno di un colpo del personaggio, dato quello senza equipaggiamento.</summary>
    public int DamageDealt(int baseDamage) => baseDamage + Damage;

    /// <summary>Il danno che il personaggio subisce da un colpo di <paramref name="incoming"/>.</summary>
    public int DamageTaken(int incoming) => Math.Max(0, incoming - DamageReduction);

    /// <summary>Gli stessi valori come modificatori <c>Add</c> della fonte <see cref="ModifierSources.Equipment"/>.</summary>
    public IReadOnlyList<StatModifier> ToModifiers() =>
    [
        new(StatId.Damage, ModifierKind.Add, Damage, ModifierSources.Equipment),
        new(StatId.DamageReduction, ModifierKind.Add, DamageReduction, ModifierSources.Equipment),
    ];
}
