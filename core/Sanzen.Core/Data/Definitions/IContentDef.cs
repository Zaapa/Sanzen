using Sanzen.Core.Common;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una definizione di contenuto (ARCHITETTURA §11.2): un record letto da un file di
/// <c>gioco/dati/</c>, con l'ID come primo campo. Lo schema è il record: i parametri del costruttore
/// senza default sono obbligatori, gli altri prendono il default scritto lì.
/// </summary>
public interface IContentDef<TId>
    where TId : struct, IContentId<TId>
{
    TId Id { get; }

    /// <summary>
    /// Le regole del tipo e i riferimenti ad altri registri (ricetta → oggetti, classe → abilità…),
    /// controllati dopo che tutti i registri sono letti. Ogni errore va in <paramref name="scope"/>.
    /// </summary>
    void Validate(ValidationScope scope)
    {
    }
}
