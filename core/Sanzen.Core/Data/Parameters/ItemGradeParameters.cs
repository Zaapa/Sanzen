using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Quanto aggiunge il grado di un oggetto (<c>inventory.grades</c> in <c>parametri.json</c>, SNZ-272, MINIGIOCO_FABBRO §4.1): numeri fissi per
/// grado, uno per posto nell'ordine di <see cref="ItemGrade"/> (Comune, Buono, Fine, Capolavoro), per tipo di oggetto, quindi per ogni arma e
/// armatura. Ogni elenco ha un numero per grado, mai sotto 0 e mai sotto quello del grado prima.
/// </summary>
/// <param name="WeaponDamage">Quanto danno aggiunge il grado di un'arma.</param>
/// <param name="ArmorDamageReduction">Quanta riduzione del danno subito aggiunge il grado di un'armatura.</param>
/// <param name="PotionPower">Per quanto si moltiplicano la cura e il valore degli effetti di una pozione del grado (SNZ-281, MINIGIOCO_ALCHIMISTA
/// §5.1): da 1, mai sotto quello del grado prima. Lo applica chi fa bere (SNZ-282, <see cref="PotionEffects"/>).</param>
/// <param name="PotionDuration">Per quanto si moltiplica la durata degli effetti a tempo di una pozione del grado (SNZ-281, §5.1): da 1, mai sotto
/// quello del grado prima.</param>
public sealed record ItemGradeParameters(
    IReadOnlyList<int> WeaponDamage,
    IReadOnlyList<int> ArmorDamageReduction,
    IReadOnlyList<double> PotionPower,
    IReadOnlyList<double> PotionDuration)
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

    /// <summary>
    /// La cura <paramref name="heal"/> di una pozione di grado <paramref name="grade"/> (SNZ-282): moltiplicata per <see cref="PotionPower"/>, per
    /// eccesso e almeno 1 in più del grado prima. Una cura di 0 resta 0.
    /// </summary>
    public int PotionHeal(int heal, ItemGrade grade) => heal > 0 ? (int)Powered(heal, grade) : heal;

    /// <summary>
    /// <paramref name="effect"/> di una pozione di grado <paramref name="grade"/> (SNZ-282, MINIGIOCO_ALCHIMISTA §5.1): la cura con
    /// <see cref="PotionHeal"/>; un modificatore a tempo col valore, se è positivo, moltiplicato per <see cref="PotionPower"/> (quello che si somma
    /// alla base come la cura, quello che si somma al moltiplicatore senza arrotondare) e la durata per <see cref="PotionDuration"/>, arrotondata
    /// al secondo e mai sotto 1. Un valore negativo non si moltiplica; il Comune lascia tutto com'è, e gli altri effetti non cambiano.
    /// </summary>
    public EffectDef PotionEffect(EffectDef effect, ItemGrade grade)
    {
        ArgumentNullException.ThrowIfNull(effect);
        if (grade == ItemGrade.Common)
        {
            return effect;
        }

        return effect switch
        {
            HealEffectDef heal => heal with { Amount = PotionHeal(heal.Amount, grade) },
            ModifierEffectDef modifier => modifier with
            {
                Value = modifier.Value <= 0 ? modifier.Value
                    : modifier.Kind == ModifierKind.Add ? Powered(modifier.Value, grade)
                    : modifier.Value * Factor(PotionPower, grade),
                DurationSeconds = Math.Max(1, Math.Round(modifier.DurationSeconds * Factor(PotionDuration, grade), MidpointRounding.AwayFromZero)),
            },
            _ => effect,
        };
    }

    /// <summary>Gli effetti di <paramref name="potion"/> bevuta di grado <paramref name="grade"/>: la cura, se c'è, poi i suoi <c>effects</c>, ognuno col grado.</summary>
    public IReadOnlyList<EffectDef> PotionEffects(ItemDef potion, ItemGrade grade)
    {
        ArgumentNullException.ThrowIfNull(potion);
        var effects = new List<EffectDef>(potion.Effects.Count + 1);
        if (potion.Heal > 0)
        {
            effects.Add(new HealEffectDef(PotionHeal(potion.Heal, grade)));
        }

        effects.AddRange(potion.Effects.Select(effect => PotionEffect(effect, grade)));
        return effects;
    }

    // Il valore positivo del grado: per eccesso, e ogni grado almeno 1 sopra quello prima (con +4 i gradi non finiscono sullo stesso numero).
    // Il margine toglie l'errore dei double (1,4 × 60 non è esattamente 84).
    private double Powered(double value, ItemGrade grade)
    {
        var powered = value;
        for (var step = ItemGrade.Good; step <= grade; step++)
        {
            powered = Math.Max(Math.Ceiling((value * Factor(PotionPower, step)) - 1e-9), powered + 1);
        }

        return powered;
    }

    private static double Factor(IReadOnlyList<double> factors, ItemGrade grade) => (int)grade < factors.Count ? factors[(int)grade] : 1;

    private static int Bonus(IReadOnlyList<int> bonuses, ItemGrade grade) => (int)grade < bonuses.Count ? bonuses[(int)grade] : 0;
}
