using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Trees;

/// <summary>
/// La validazione all'avvio dell'albero di una classe (SNZ-345): ID dei nodi ben scritti e non ripetuti, costi maggiori di 0, prerequisiti
/// che esistono nello stesso albero, nessun ciclo di prerequisiti, effetti con riferimenti che esistono. Ogni errore nomina il file, la
/// classe e il campo (<c>tree[i]…</c>), e il dettaglio comincia col nodo.
/// </summary>
internal static class ClassTreeCheck
{
    public static void Validate(ValidationScope scope, ClassId owner, IReadOnlyList<ClassNodeDef> tree)
    {
        var known = new HashSet<ClassNodeId>();
        for (var index = 0; index < tree.Count; index++)
        {
            var node = tree[index];
            var field = Field(index);
            if (!ContentIdFormat.IsValid(node.Id.Value))
            {
                scope.Report($"{field}.id", ContentErrorCodes.InvalidId, $"nodo '{node.Id.Value}': non è un ID ({ContentIdFormat.Pattern})");
            }
            else if (!known.Add(node.Id))
            {
                scope.Report($"{field}.id", ContentErrorCodes.DuplicateId, $"nodo '{node.Id.Value}': è già nell'albero");
            }

            if (node.Cost <= 0)
            {
                scope.Report($"{field}.cost", ContentErrorCodes.OutOfRange, $"nodo '{node.Id.Value}': costo {node.Cost.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }

            node.Effect.Validate(scope, $"{field}.effect", owner);
        }

        for (var index = 0; index < tree.Count; index++)
        {
            var node = tree[index];
            for (var entry = 0; entry < node.Requires.Count; entry++)
            {
                var required = node.Requires[entry];
                var requiresField = $"{Field(index)}.requires[{entry.ToString(CultureInfo.InvariantCulture)}]";
                if (!known.Contains(required))
                {
                    scope.Report(requiresField, ContentErrorCodes.UnknownReference, $"nodo '{node.Id.Value}': richiede '{required.Value}', che nell'albero non c'è");
                }
                else if (node.Requires.Take(entry).Contains(required))
                {
                    scope.Report(requiresField, ContentErrorCodes.InvalidValue, $"nodo '{node.Id.Value}': '{required.Value}' è già richiesto");
                }
            }
        }

        ReportCycles(scope, tree);
    }

    // Un ciclo di prerequisiti non si sblocca mai: si dice una volta, sul primo dei suoi nodi nell'ordine del file, con tutto il giro.
    private static void ReportCycles(ValidationScope scope, IReadOnlyList<ClassNodeDef> tree)
    {
        var indexOf = new Dictionary<ClassNodeId, int>();
        for (var index = 0; index < tree.Count; index++)
        {
            indexOf.TryAdd(tree[index].Id, index);
        }

        var state = new int[tree.Count]; // 0 da vedere, 1 sul cammino, 2 finito
        var path = new List<int>();
        var told = new HashSet<string>(StringComparer.Ordinal);
        for (var start = 0; start < tree.Count; start++)
        {
            Visit(start);
        }

        void Visit(int index)
        {
            if (state[index] != 0)
            {
                return;
            }

            state[index] = 1;
            path.Add(index);
            foreach (var required in tree[index].Requires)
            {
                if (!indexOf.TryGetValue(required, out var next))
                {
                    continue;
                }

                if (state[next] == 1)
                {
                    var loop = path.Skip(path.IndexOf(next)).ToList();
                    var first = loop.Min();
                    if (told.Add(string.Join(",", loop.Order())))
                    {
                        var turn = loop.Skip(loop.IndexOf(first)).Concat(loop.Take(loop.IndexOf(first))).Append(first);
                        scope.Report($"{Field(first)}.requires", ContentErrorCodes.Cycle,
                            $"nodo '{tree[first].Id.Value}': {string.Join(" → ", turn.Select(each => tree[each].Id.Value))}");
                    }
                }
                else
                {
                    Visit(next);
                }
            }

            path.RemoveAt(path.Count - 1);
            state[index] = 2;
        }
    }

    private static string Field(int index) => $"tree[{index.ToString(CultureInfo.InvariantCulture)}]";
}
