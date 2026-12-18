using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Come finisce un lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §4 e §6): se c'è il prodotto, il suo grado, il punteggio del lavoro e
/// l'esperienza del job di chi l'ha fatto.
/// </summary>
/// <param name="HasProduct">Vero se il prodotto va nel deposito: un lavoro finito, o smesso dopo la colata.</param>
/// <param name="Grade">Il grado del prodotto; Comune se non ce n'è.</param>
/// <param name="Score">Il punteggio del lavoro, da 0 a 100; <c>null</c> se il lavoro non è finito.</param>
/// <param name="Experience">L'esperienza del job; 0 se il lavoro è smesso prima della colata.</param>
/// <param name="ExtraProducts">I prodotti in più oltre la quantità della ricetta, dello stesso grado: la boccetta in più di un lavoro che
/// imbottiglia, finito Fine (a sorte) o Capolavoro (SNZ-281, MINIGIOCO_ALCHIMISTA §5.1); 0 se no, e sempre 0 per un lavoro smesso.</param>
public sealed record HandworkOutcome(bool HasProduct, ItemGrade Grade, int? Score, int Experience, int ExtraProducts = 0)
{
    /// <summary>Un lavoro smesso prima della colata: niente è stato tolto e niente si dà (D-1).</summary>
    public static HandworkOutcome Nothing { get; } = new(false, ItemGrade.Common, null, 0);
}
