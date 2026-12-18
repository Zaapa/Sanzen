using System.Text.Json.Serialization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// Un effetto di un'abilità (ARCHITETTURA §11.3), in <c>effects</c> di <c>abilita.json</c>: il campo
/// <c>type</c>, scritto per primo, sceglie il record (polimorfismo di <c>System.Text.Json</c>), e un tipo
/// che l'elenco non ha è un valore non valido. Ogni tipo ha il suo gestore, registrato col nome di
/// <see cref="TypeName"/> in <c>SimulationBuilder</c>. Un effetto nuovo è un record qui, una riga
/// <see cref="JsonDerivedTypeAttribute"/>, un gestore e la sua registrazione, con un test di livello 1.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = Discriminator)]
[JsonDerivedType(typeof(DamageEffectDef), DamageEffectDef.Name)]
[JsonDerivedType(typeof(HealEffectDef), HealEffectDef.Name)]
[JsonDerivedType(typeof(ModifierEffectDef), ModifierEffectDef.Name)]
[JsonDerivedType(typeof(KnockbackEffectDef), KnockbackEffectDef.Name)]
[JsonDerivedType(typeof(TauntEffectDef), TauntEffectDef.Name)]
[JsonDerivedType(typeof(GuardAllyEffectDef), GuardAllyEffectDef.Name)]
[JsonDerivedType(typeof(BurnEffectDef), BurnEffectDef.Name)]
[JsonDerivedType(typeof(FreezeEffectDef), FreezeEffectDef.Name)]
public abstract record EffectDef
{
    /// <summary>Il campo che dice il tipo dell'effetto.</summary>
    public const string Discriminator = "type";

    /// <summary>Il nome del tipo, quello del campo <c>type</c> e del gestore registrato.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>
    /// In un'abilità a colpi (SNZ-299, <see cref="AbilityDef.Pulses"/>), se l'effetto vale al colpo <paramref name="pulse"/> (da 0) di
    /// <paramref name="pulses"/>: di solito a ognuno. Un'abilità senza colpi è un colpo solo, lo 0 di 1.
    /// </summary>
    public virtual bool AppliesOn(int pulse, int pulses) => true;

    /// <summary>
    /// Fin dove arriva attorno al punto in cui si cercano i bersagli, in metri (SNZ-300: la provocazione e la protezione del balzo, attorno
    /// all'atterraggio); 0 se non arriva attorno a un punto, e i bersagli li dà la forma.
    /// </summary>
    [JsonIgnore]
    public virtual double Reach => 0;

    /// <summary>Le regole del tipo; <paramref name="field"/> è il percorso dell'effetto (es. <c>effects[0]</c>).</summary>
    public virtual void Validate(ValidationScope scope, string field)
    {
    }
}
