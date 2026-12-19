using System;
using System.Collections.Generic;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;

namespace Sanzen.UI;

/// <summary>
/// Ciò che gli effetti dei dialoghi fanno sul PC di chi parla (SNZ-308), un gestore per tipo, registrati in <c>Boot/GameComposition</c>
/// (E-5). Un effetto che cambia la partita lo fa chi decide, prima di rispondere; qui arriva ciò che si vede (aprire il negozio).
/// Un tipo senza gestore è un difetto: lo dice <see cref="Handles"/>, che una prova del motore controlla su tutti i tipi dei dati.
/// </summary>
public sealed class DialogueEffects
{
    private readonly Dictionary<string, Action<DialogueId, DialogueEffectDef>> _byType = new(StringComparer.Ordinal);

    /// <summary>Aggiunge il gestore del tipo <paramref name="typeName"/>: uno solo per tipo.</summary>
    public DialogueEffects Register(string typeName, Action<DialogueId, DialogueEffectDef> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_byType.TryAdd(typeName, handler))
        {
            throw new InvalidOperationException($"L'effetto {typeName} ha già il suo gestore.");
        }

        return this;
    }

    /// <summary>Se il tipo <paramref name="typeName"/> ha un gestore.</summary>
    public bool Handles(string typeName) => _byType.ContainsKey(typeName);

    /// <summary>Fa, nell'ordine, gli effetti <paramref name="effects"/> della scelta di chi parla con l'NPC <paramref name="npc"/>.</summary>
    public void Apply(DialogueId npc, IReadOnlyList<DialogueEffectDef> effects)
    {
        ArgumentNullException.ThrowIfNull(effects);
        foreach (var effect in effects)
        {
            if (!_byType.TryGetValue(effect.TypeName, out var handler))
            {
                throw new InvalidOperationException($"Nessun gestore per l'effetto {effect.TypeName}: va registrato in GameComposition.");
            }

            handler(npc, effect);
        }
    }
}
