using System.Globalization;
using System.Text.Json.Serialization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Trees;

/// <summary>
/// Ciò che fa un nodo dell'albero di una classe quando si sblocca (SNZ-345, RF-139): il campo <c>type</c>, scritto per primo, sceglie il
/// record. I tipi sono codice e sono tre: sblocca un'abilità (<see cref="AbilityNodeEffectDef"/>), applica un potenziamento, cioè un
/// modificatore di una statistica già registrata (<see cref="ModifierNodeEffectDef"/>), o sblocca una sottoclasse
/// (<see cref="SubclassNodeEffectDef"/>). Il codice non guarda mai gli ID di classi e nodi (E-1).
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = Discriminator)]
[JsonDerivedType(typeof(AbilityNodeEffectDef), AbilityNodeEffectDef.Name)]
[JsonDerivedType(typeof(ModifierNodeEffectDef), ModifierNodeEffectDef.Name)]
[JsonDerivedType(typeof(SubclassNodeEffectDef), SubclassNodeEffectDef.Name)]
public abstract record ClassNodeEffectDef
{
    /// <summary>Il campo che dice il tipo dell'effetto.</summary>
    public const string Discriminator = "type";

    /// <summary>Il nome del tipo, quello del campo <c>type</c>.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>Le regole del tipo; <paramref name="field"/> è il percorso dell'effetto (es. <c>tree[0].effect</c>).</summary>
    internal abstract void Validate(ValidationScope scope, string field, ClassId owner);
}

/// <summary><c>{ "type": "ability", "ability": "whirlwind" }</c>: il nodo sblocca l'abilità, da <c>abilita.json</c>.</summary>
public sealed record AbilityNodeEffectDef(AbilityId Ability) : ClassNodeEffectDef
{
    public const string Name = "ability";

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field, ClassId owner) => scope.RequireReference(Ability, $"{field}.ability");
}

/// <summary>
/// <c>{ "type": "modifier", "stat": "max_health", "kind": "add", "value": 10 }</c>: il potenziamento, un modificatore per sempre su una
/// statistica dell'elenco chiuso (<see cref="StatId"/>), che vale solo nelle run fatte con la classe dell'albero.
/// </summary>
public sealed record ModifierNodeEffectDef(StatId Stat, ModifierKind Kind, double Value) : ClassNodeEffectDef
{
    public const string Name = "modifier";

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field, ClassId owner)
    {
        if (!double.IsFinite(Value))
        {
            scope.Report($"{field}.value", ContentErrorCodes.OutOfRange, $"{Value.ToString(CultureInfo.InvariantCulture)} non è un numero finito");
        }
    }
}

/// <summary><c>{ "type": "subclass", "class": "berserker" }</c>: il nodo sblocca la sottoclasse, una classe di <c>classi.json</c> diversa da quella dell'albero.</summary>
public sealed record SubclassNodeEffectDef(ClassId Class) : ClassNodeEffectDef
{
    public const string Name = "subclass";

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field, ClassId owner)
    {
        if (Class == owner)
        {
            scope.Report($"{field}.class", ContentErrorCodes.InvalidValue, $"{Class.Value}: è la classe dell'albero");
            return;
        }

        scope.RequireReference(Class, $"{field}.class");
    }
}
