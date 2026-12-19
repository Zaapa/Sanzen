using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Il dialogo di un NPC, da <c>gioco/dati/dialoghi.json</c> (ARCHITETTURA §8.1, SNZ-308): l'ID è quello dell'NPC che parla (oggi un
/// mercante di <c>mercanti.json</c>), le aperture dicono da quale battuta comincia e i nodi sono le battute con le loro scelte. Un NPC
/// nuovo che parla è una voce qui e i suoi testi, senza codice (E-1). I testi si ricavano (§11.2): <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;</c>
/// e <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;.&lt;scelta&gt;</c>.
/// <para>La validazione: l'NPC esiste; almeno un'apertura e l'ultima senza condizioni, così il dialogo si apre sempre; nodi e scelte
/// con ID validi e unici; ogni <c>node</c> e <c>next</c> nomina un nodo del dialogo; ogni nodo ha almeno una scelta senza condizioni e
/// si raggiunge da un'apertura; le condizioni e gli effetti con le regole del loro tipo.</para>
/// </summary>
/// <param name="Openings">Le aperture, nell'ordine in cui si provano.</param>
/// <param name="Nodes">Le battute dell'NPC.</param>
public sealed record DialogueDef(DialogueId Id, IReadOnlyList<DialogueOpeningDef> Openings, IReadOnlyList<DialogueNodeDef> Nodes)
    : IContentDef<DialogueId>
{
    /// <summary>
    /// SNZ-368: il dialogo si apre da un marcatore del luogo (il bancone della gilda), non da un mercante: l'ID non sta in <c>mercanti.json</c>.
    /// Il nome di chi parla resta <c>merchant.&lt;id&gt;.name</c>.
    /// </summary>
    public bool AtMarker { get; init; }

    /// <summary>Il nodo <paramref name="id"/>, o <c>null</c>.</summary>
    public DialogueNodeDef? NodeOf(string id) => Nodes.FirstOrDefault(node => string.Equals(node.Id, id, StringComparison.Ordinal));

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!AtMarker)
        {
            scope.RequireReference(new MerchantId(Id.Value), "id");
        }

        ValidateOpenings(scope);
        ValidateNodes(scope);
        ValidateReach(scope);
    }

    private void ValidateOpenings(ValidationScope scope)
    {
        if (Openings.Count == 0)
        {
            scope.Report("openings", ContentErrorCodes.InvalidValue, "almeno un'apertura");
            return;
        }

        for (var index = 0; index < Openings.Count; index++)
        {
            var field = $"openings[{index}]";
            RequireNode(scope, Openings[index].Node, $"{field}.node");
            ValidateConditions(scope, Openings[index].Conditions, $"{field}.when");
        }

        if (Openings[^1].Conditions.Count > 0)
        {
            scope.Report($"openings[{Openings.Count - 1}].when", ContentErrorCodes.InvalidValue, "l'ultima apertura vale sempre: niente condizioni");
        }
    }

    private void ValidateNodes(ValidationScope scope)
    {
        if (Nodes.Count == 0)
        {
            scope.Report("nodes", ContentErrorCodes.InvalidValue, "almeno un nodo");
        }

        for (var index = 0; index < Nodes.Count; index++)
        {
            var node = Nodes[index];
            var field = $"nodes[{index}]";
            RequireId(scope, node.Id, $"{field}.id", Nodes.Take(index).Select(earlier => earlier.Id));
            if (node.TurnInNext is { } thanks)
            {
                RequireNode(scope, thanks, $"{field}.turnInNext");
            }

            if (!node.Choices.Any(choice => choice.Conditions.Count == 0))
            {
                scope.Report($"{field}.choices", ContentErrorCodes.InvalidValue, "almeno una scelta senza condizioni");
            }

            for (var at = 0; at < node.Choices.Count; at++)
            {
                var choice = node.Choices[at];
                var choiceField = $"{field}.choices[{at}]";
                RequireId(scope, choice.Id, $"{choiceField}.id", node.Choices.Take(at).Select(earlier => earlier.Id));
                if (choice.Next is { } next)
                {
                    RequireNode(scope, next, $"{choiceField}.next");
                }

                ValidateConditions(scope, choice.Conditions, $"{choiceField}.when");
                for (var effect = 0; effect < choice.Outcomes.Count; effect++)
                {
                    choice.Outcomes[effect].Validate(scope, $"{choiceField}.effects[{effect}]");
                }
            }
        }
    }

    // Ogni nodo si raggiunge da un'apertura, passando per le scelte: uno che non si raggiunge è un testo che nessuno legge.
    private void ValidateReach(ValidationScope scope)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var waiting = new Queue<string>(Openings.Select(opening => opening.Node));
        while (waiting.TryDequeue(out var id))
        {
            if (NodeOf(id) is { } node && reached.Add(id))
            {
                foreach (var next in node.Choices.Select(choice => choice.Next).Append(node.TurnInNext).OfType<string>())
                {
                    waiting.Enqueue(next);
                }
            }
        }

        for (var index = 0; index < Nodes.Count; index++)
        {
            if (!reached.Contains(Nodes[index].Id))
            {
                scope.Report($"nodes[{index}].id", ContentErrorCodes.InvalidValue, $"{Nodes[index].Id} non si raggiunge da nessuna apertura");
            }
        }
    }

    private void RequireNode(ValidationScope scope, string node, string field)
    {
        if (NodeOf(node) is null)
        {
            scope.Report(field, ContentErrorCodes.UnknownReference, $"{node} ∉ nodes");
        }
    }

    private static void RequireId(ValidationScope scope, string id, string field, IEnumerable<string> earlier)
    {
        if (!ContentIdFormat.IsValid(id))
        {
            scope.Report(field, ContentErrorCodes.InvalidId, $"{id} ≠ {ContentIdFormat.Pattern}");
        }
        else if (earlier.Contains(id, StringComparer.Ordinal))
        {
            scope.Report(field, ContentErrorCodes.DuplicateId, id);
        }
    }

    private static void ValidateConditions(ValidationScope scope, IReadOnlyList<DialogueConditionDef> conditions, string field)
    {
        for (var index = 0; index < conditions.Count; index++)
        {
            conditions[index].Validate(scope, $"{field}[{index}]");
        }
    }
}
