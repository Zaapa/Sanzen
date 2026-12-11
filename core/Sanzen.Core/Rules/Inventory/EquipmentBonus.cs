namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Ciò che l'equipaggiamento cambia nel combattimento (T-015): l'arma aggiunge il suo danno a quello del
/// personaggio, l'armatura toglie la sua riduzione da ogni colpo subito, senza scendere sotto zero. I valori
/// vengono dalle definizioni degli oggetti; quando arriveranno le statistiche (T-018, E-2) questi saranno i
/// modificatori della fonte «equipaggiamento».
/// </summary>
public sealed record EquipmentBonus(int Damage, int DamageReduction)
{
    public static EquipmentBonus None { get; } = new(0, 0);

    /// <summary>Il danno di un colpo del personaggio, dato quello senza equipaggiamento.</summary>
    public int DamageDealt(int baseDamage) => baseDamage + Damage;

    /// <summary>Il danno che il personaggio subisce da un colpo di <paramref name="incoming"/>.</summary>
    public int DamageTaken(int incoming) => Math.Max(0, incoming - DamageReduction);
}
