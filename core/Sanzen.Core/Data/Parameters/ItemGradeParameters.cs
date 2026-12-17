using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Quanto aggiunge il grado di un oggetto (<c>inventory.grades</c> in <c>parametri.json</c>, SNZ-272, MINIGIOCO_FABBRO §4.1): numeri fissi per
/// grado, uno per posto nell'ordine di <see cref="ItemGrade"/> (Comune, Buono, Fine, Capolavoro), per tipo di oggetto, quindi per ogni arma e
/// armatura. Ogni elenco ha un numero per grado, mai sotto 0 e mai sotto quello del grado prima.
/// </summary>
/// <param name="WeaponDamage">Quanto danno aggiunge il grado di un'arma.</param>
/// <param name="ArmorDamageReduction">Quanta riduzione del danno subito aggiunge il grado di un'armatura.</param>
public sealed record ItemGradeParameters(IReadOnlyList<int> WeaponDamage, IReadOnlyList<int> ArmorDamageReduction)
{
    /// <summary>Il danno di <paramref name="item"/> di grado <paramref name="grade"/>: quello dei dati e, per un'arma, il bonus del grado.</summary>
    public int Damage(ItemDef item, ItemGrade grade)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Damage + (item.Kind == ItemKind.Weapon ? Bonus(WeaponDamage, grade) : 0);
    }

    /// <summary>La riduzione del danno di <paramref name="item"/> di grado <paramref name="grade"/>: quella dei dati e, per un'armatura, il bonus del grado.</summary>
    public int DamageReduction(ItemDef item, ItemGrade grade)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.DamageReduction + (item.Kind == ItemKind.Armor ? Bonus(ArmorDamageReduction, grade) : 0);
    }

    private static int Bonus(IReadOnlyList<int> bonuses, ItemGrade grade) => (int)grade < bonuses.Count ? bonuses[(int)grade] : 0;
}
