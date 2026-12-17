using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Building;

/// <summary>
/// Le strutture che il gruppo ha costruito sui lotti del campo base (SNZ-26), nell'ordine in cui sono nate: sono del gruppo, non di chi
/// le ha pagate. Le tiene chi decide (si salvano con la partita) e, sui client, la copia che l'ospite dice.
/// </summary>
public sealed class BuiltStructures
{
    private readonly List<BuiltStructure> _built = [];

    /// <summary>Le strutture costruite, nell'ordine in cui sono nate.</summary>
    public IReadOnlyList<BuiltStructure> All => _built;

    /// <summary>Se la struttura è già costruita, su qualunque lotto.</summary>
    public bool IsBuilt(StructureId structure) => _built.Exists(built => built.StructureId == structure);

    /// <summary>Se sul lotto non c'è ancora niente.</summary>
    public bool IsFree(string plotId) => On(plotId) is null;

    /// <summary>La struttura sul lotto, o <c>null</c>.</summary>
    public StructureId? On(string plotId) => _built.Find(built => built.PlotId == plotId)?.StructureId;

    /// <summary>Prende le strutture dette dal salvataggio o dall'ospite, al posto di quelle di prima.</summary>
    public void Replace(IEnumerable<BuiltStructure> built)
    {
        ArgumentNullException.ThrowIfNull(built);
        var all = built.ToList();
        _built.Clear();
        _built.AddRange(all);
    }

    internal void Add(BuiltStructure built) => _built.Add(built);
}
