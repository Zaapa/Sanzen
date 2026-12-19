using System.Text.Json.Serialization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Una condizione di un dialogo (SNZ-308), in <c>when</c> di un'apertura o di una scelta di <c>dialoghi.json</c>: il campo
/// <c>type</c>, scritto per primo, sceglie il record (polimorfismo di <c>System.Text.Json</c>), e un tipo che l'elenco non ha è un
/// valore non valido. Ogni tipo ha chi lo giudica, registrato col nome di <see cref="TypeName"/> in
/// <c>Rules/Dialogue/DialogueConditions</c>. Una condizione nuova (la reputazione, una missione) è un record qui, una riga
/// <see cref="JsonDerivedTypeAttribute"/>, chi la giudica e la sua registrazione, con un test di livello 1.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = Discriminator)]
[JsonDerivedType(typeof(TimeOfDayConditionDef), TimeOfDayConditionDef.Name)]
[JsonDerivedType(typeof(JobConditionDef), JobConditionDef.Name)]
[JsonDerivedType(typeof(ClassConditionDef), ClassConditionDef.Name)]
[JsonDerivedType(typeof(RaceConditionDef), RaceConditionDef.Name)]
[JsonDerivedType(typeof(QuestReadyConditionDef), QuestReadyConditionDef.Name)]
public abstract record DialogueConditionDef
{
    /// <summary>Il campo che dice il tipo della condizione.</summary>
    public const string Discriminator = "type";

    /// <summary>Il nome del tipo, quello del campo <c>type</c> e di chi lo giudica.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>Le regole del tipo; <paramref name="field"/> è il percorso della condizione (es. <c>nodes[0].choices[1].when[0]</c>).</summary>
    public virtual void Validate(ValidationScope scope, string field)
    {
    }
}
