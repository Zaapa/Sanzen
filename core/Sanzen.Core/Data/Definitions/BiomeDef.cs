using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un bioma, da <c>gioco/dati/biomi.json</c> (ARCHITETTURA §8.1). Dal SNZ-39 porta il suo dungeon: chi lo compone,
/// quanti piani e quali specie in quali piani; dal SNZ-186 i suoi temi, ognuno coi suoi piani, il suo gruppo di stanze, i pezzi e
/// l'ambiente. È la definizione del dungeon: dal portale della città si entra nel piano 1, e dal dungeon si torna lì (ND-01, D-86).
/// </summary>
/// <param name="Id">L'ID del bioma.</param>
/// <param name="Composer">Il compositore dei piani, una strategia registrata in <c>SimulationBuilder</c> (§11.3): <c>room_graph</c>.</param>
/// <param name="Floors">Quanti piani ha il dungeon (D-70, D-72); l'ultimo ha la stanza del boss.</param>
/// <param name="Species">Le specie che vi compaiono, ognuna col suo peso e coi piani in cui compare.</param>
/// <param name="Themes">I temi, nell'ordine dei piani: si seguono senza buchi dal piano 1 all'ultimo (SNZ-186).</param>
public sealed record BiomeDef(BiomeId Id, string Composer, int Floors, IReadOnlyList<BiomeSpeciesDef> Species, IReadOnlyList<BiomeThemeDef> Themes)
    : IContentDef<BiomeId>
{
    /// <summary>Il più di piani di un dungeon: i 50 di D-70.</summary>
    public const int MostFloors = 50;

    /// <summary>
    /// Il boss del dungeon (SNZ-40, <c>boss</c>): la specie che sta nella stanza del boss dell'ultimo piano, col suo primo stadio; <c>null</c> se il
    /// dungeon non ne ha uno. Negli altri piani non c'è.
    /// </summary>
    public SpeciesId? Boss { get; init; }

    /// <summary>
    /// Il luogo in cui porta l'uscita che si apre ucciso il boss (SNZ-40, <c>exitTo</c>: la città, D-86), col nome del suo <c>.livello</c>; <c>null</c> se
    /// il dungeon non ne apre una.
    /// </summary>
    public string? ExitTo { get; init; }

    /// <summary>Le specie che possono comparire al piano <paramref name="floor"/>, nell'ordine del file.</summary>
    public IEnumerable<BiomeSpeciesDef> SpeciesOn(int floor) => Species.Where(species => species.IsOn(floor));

    /// <summary>Il tema del piano <paramref name="floor"/>, o <c>null</c> se il piano non è del bioma.</summary>
    public BiomeThemeDef? ThemeOn(int floor) => Themes.FirstOrDefault(theme => theme.IsOn(floor));

    /// <summary>Il tema che viene dopo <paramref name="theme"/>, o <c>null</c> se è l'ultimo.</summary>
    public BiomeThemeDef? ThemeAfter(BiomeThemeDef theme) => Themes.FirstOrDefault(other => other.From == theme.To + 1);

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!ContentIdFormat.IsValid(Composer))
        {
            scope.Report("composer", ContentErrorCodes.InvalidValue, Composer);
        }

        if (Floors is < 1 or > MostFloors)
        {
            scope.Report("floors", ContentErrorCodes.OutOfRange, $"{Floors.ToString(CultureInfo.InvariantCulture)} ∉ [1, {MostFloors}]");
        }

        for (var index = 0; index < Species.Count; index++)
        {
            Species[index].Validate(scope, $"species[{index}]", Floors);
        }

        ValidateThemes(scope);
        if (Boss is { } boss)
        {
            scope.RequireReference(boss, "boss");
        }

        if (ExitTo is { } exit && !ContentIdFormat.IsValid(exit))
        {
            scope.Report("exitTo", ContentErrorCodes.InvalidValue, exit);
        }

        var empty = Enumerable.Range(1, Math.Clamp(Floors, 0, MostFloors)).Where(floor => !SpeciesOn(floor).Any()).ToList();
        if (empty.Count > 0)
        {
            scope.Report("species", ContentErrorCodes.InvalidValue, $"nessuna specie ai piani {string.Join(", ", empty)}");
        }
    }

    /// <summary>Almeno un tema; nomi diversi; i piani di ognuno attaccati a quelli del precedente, dal piano 1 all'ultimo.</summary>
    private void ValidateThemes(ValidationScope scope)
    {
        if (Themes.Count == 0)
        {
            scope.Report("themes", ContentErrorCodes.InvalidValue, "almeno un tema");
            return;
        }

        for (var index = 0; index < Themes.Count; index++)
        {
            Themes[index].Validate(scope, $"themes[{index}]", Floors);
        }

        foreach (var repeated in Themes.GroupBy(theme => theme.Id, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            scope.Report("themes", ContentErrorCodes.InvalidValue, $"il tema {repeated.Key} compare due volte");
        }

        var next = 1;
        foreach (var theme in Themes)
        {
            if (theme.From != next)
            {
                scope.Report("themes", ContentErrorCodes.InvalidValue, $"{theme.Id} comincia al piano {theme.From.ToString(CultureInfo.InvariantCulture)}, atteso {next.ToString(CultureInfo.InvariantCulture)}");
            }

            next = theme.To + 1;
        }

        if (next != Floors + 1)
        {
            scope.Report("themes", ContentErrorCodes.InvalidValue, $"i temi finiscono al piano {(next - 1).ToString(CultureInfo.InvariantCulture)}, il dungeon ne ha {Floors.ToString(CultureInfo.InvariantCulture)}");
        }
    }
}
