using System.Diagnostics.CodeAnalysis;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Registries;

/// <summary>
/// Le definizioni di un tipo di contenuto, lette da un file di <c>gioco/dati/</c> (ARCHITETTURA §11.2):
/// <see cref="All"/> nell'ordine del file, la ricerca per ID. Non cambia dopo l'avvio.
/// </summary>
public sealed class Registry<TId, TDef> : IRegistry
    where TId : struct, IContentId<TId>
    where TDef : IContentDef<TId>
{
    private readonly Dictionary<TId, TDef> _byId;

    internal Registry(string fileName, IReadOnlyList<TDef> definitions)
    {
        FileName = fileName;
        All = definitions;
        _byId = definitions.ToDictionary(definition => definition.Id);
    }

    public string FileName { get; }

    public IReadOnlyList<TDef> All { get; }

    Type IRegistry.IdType => typeof(TId);

    Type IRegistry.DefinitionType => typeof(TDef);

    public TDef Get(TId id) => TryGet(id, out var definition)
        ? definition
        : throw new KeyNotFoundException($"{FileName}: nessuna definizione con id '{id.Value}'.");

    public bool TryGet(TId id, [MaybeNullWhen(false)] out TDef definition) =>
        _byId.TryGetValue(id, out definition);

    bool IRegistry.Contains(string id) => _byId.ContainsKey(TId.FromValue(id));
}
