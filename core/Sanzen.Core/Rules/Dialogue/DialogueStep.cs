using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// L'esito di una scelta (SNZ-308): gli effetti che scattano, nell'ordine dei dati, e il nodo che segue (<c>null</c> se il dialogo
/// finisce).
/// </summary>
public sealed record DialogueStep(IReadOnlyList<DialogueEffectDef> Effects, DialogueView? Next);
