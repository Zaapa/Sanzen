using System.Text.Json.Serialization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Un effetto di una scelta di un dialogo (SNZ-308), in <c>effects</c> di <c>dialoghi.json</c>: come le condizioni, il campo
/// <c>type</c>, scritto per primo, sceglie il record. Li decide chi decide la partita (l'ospite; da soli, questo PC): le regole
/// (<c>Rules/Dialogue/DialogueRules.Choose</c>) dicono quali effetti scattano, e ogni tipo ha il suo gestore, registrato in
/// <c>Boot/GameComposition</c>. Un effetto nuovo (dare una missione) è un record qui, una riga
/// <see cref="JsonDerivedTypeAttribute"/>, un gestore e la sua registrazione.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = Discriminator)]
[JsonDerivedType(typeof(OpenShopEffectDef), OpenShopEffectDef.Name)]
public abstract record DialogueEffectDef
{
    /// <summary>Il campo che dice il tipo dell'effetto.</summary>
    public const string Discriminator = "type";

    /// <summary>Il nome del tipo, quello del campo <c>type</c> e del gestore registrato.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>Le regole del tipo; <paramref name="field"/> è il percorso dell'effetto.</summary>
    public virtual void Validate(ValidationScope scope, string field)
    {
    }
}
