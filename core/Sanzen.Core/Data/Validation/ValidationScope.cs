using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Data.Validation;

/// <summary>
/// Dove una definizione scrive i suoi errori di validazione: conosce il file e l'ID della definizione
/// e tutti i registri, per controllare i riferimenti. Gli errori si raccolgono tutti, senza fermarsi.
/// </summary>
public sealed class ValidationScope
{
    private readonly ContentDb _content;
    private readonly List<ContentError> _errors;

    internal ValidationScope(ContentDb content, string file, string entryId, List<ContentError> errors)
    {
        _content = content;
        _errors = errors;
        File = file;
        EntryId = entryId;
    }

    public string File { get; }

    public string EntryId { get; }

    /// <summary>L'ID citato in <paramref name="field"/> deve esistere nel registro del suo tipo.</summary>
    public void RequireReference<TId>(TId id, string field)
        where TId : struct, IContentId<TId>
    {
        if (!_content.Contains(id))
        {
            Report(field, ContentErrorCodes.UnknownReference, $"{id.Value} → {_content.FileOf<TId>()}");
        }
    }

    /// <summary>Se l'ID <paramref name="id"/> esiste nel registro del suo tipo (SNZ-364: per i controlli che vengono dopo il riferimento).</summary>
    public bool Contains<TId>(TId id)
        where TId : struct, IContentId<TId> => _content.Contains(id);

    /// <summary>I biomi coi loro dungeon (SNZ-364: i piani, le specie che ci vivono e i boss che citano le quest).</summary>
    public IReadOnlyList<BiomeDef> Biomes => _content.Biomes.All;

    /// <summary>La struttura <paramref name="id"/>, se c'è (il riferimento mancante lo dice <see cref="RequireReference{TId}"/>).</summary>
    public StructureDef? StructureOf(StructureId id) => _content.Contains(id) ? _content.Structures.Get(id) : null;

    /// <summary>La classe <paramref name="id"/>, se c'è (SNZ-345: per risalire alle classi madri).</summary>
    public ClassDef? ClassOf(ClassId id) => _content.Contains(id) ? _content.Classes.Get(id) : null;

    /// <summary>L'oggetto <paramref name="id"/>, se c'è (SNZ-350: l'equipaggiamento di base di una classe); <c>null</c> se no.</summary>
    public ItemDef? ItemOf(ItemId id) => _content.Contains(id) ? _content.Items.Get(id) : null;

    /// <summary>La tinta citata esiste, ed è di quelle che si danno lì.</summary>
    public void RequireDye(DyeId id, DyeUse use, string field)
    {
        RequireReference(id, field);
        if (_content.Contains(id) && _content.Dyes.Get(id).Use != use)
        {
            Report(field, ContentErrorCodes.InvalidValue, $"{id.Value}: use ≠ {use}");
        }
    }

    /// <summary>
    /// La griglia dell'inventario dei parametri (<c>inventory.width</c> × <c>inventory.height</c>, SNZ-198), per chi deve starci dentro;
    /// <c>null</c> se i parametri non si sono letti (il loro errore c'è già).
    /// </summary>
    public CellSize? InventoryGrid => _content.HasParameters ? new CellSize(_content.Parameters.Inventory.Width, _content.Parameters.Inventory.Height) : null;

    /// <summary>Una probabilità sta fra 0 e 1, estremi compresi.</summary>
    public void RequireProbability(double value, string field)
    {
        if (!(value is >= 0.0 and <= 1.0))
        {
            Report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1]");
        }
    }

    public void Report(string field, string code, string detail) =>
        _errors.Add(new ContentError(File, EntryId, field, code, detail));
}
