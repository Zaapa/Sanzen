using System.Globalization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// I piani del dungeon di un bioma (DG-02, SNZ-170, ARCHITETTURA §7.5): quanti sono lo dice la definizione del bioma, nei dati
/// (<see cref="BiomeDef.Floors"/>), e nessun numero di piani sta nel codice. Ogni piano si compone dal seme della settimana e dal suo
/// numero (<see cref="FloorSeed"/>); ognuno tranne l'ultimo porta al piano dopo dal passaggio, l'ultimo ha la stanza del boss. Dall'ingresso
/// del piano 1 si torna davanti al portale della città (ND-01, D-86); dagli altri si esce con l'estrazione (DG-13), che porta lì anche lei.
/// <para>Ogni piano è un luogo, col suo nome (<see cref="PlaceOf"/>): il salvataggio e i messaggi lo dicono come gli altri luoghi, quindi
/// chi esce dal gioco su un piano ci ricompare (D-42). Il nome ha la barra, che i nomi dei <c>.livello</c> non hanno.</para>
/// </summary>
public sealed class DungeonFloors
{
    private const char Separator = '/';
    private const string FloorPrefix = "piano_";

    public DungeonFloors(BiomeDef biome)
    {
        ArgumentNullException.ThrowIfNull(biome);
        Biome = biome;
    }

    public BiomeDef Biome { get; }

    /// <summary>Quanti piani ha il dungeon: quelli della definizione.</summary>
    public int Count => Biome.Floors;

    /// <summary>I numeri dei piani, da 1 all'ultimo.</summary>
    public IEnumerable<int> Numbers => Enumerable.Range(1, Count);

    /// <summary>Se <paramref name="floor"/> è un piano del dungeon.</summary>
    public bool Has(int floor) => floor >= 1 && floor <= Count;

    /// <summary>Se <paramref name="floor"/> è l'ultimo piano: quello del boss, senza passaggio.</summary>
    public bool IsLast(int floor) => floor == Count;

    /// <summary>Il piano a cui porta il passaggio di <paramref name="floor"/>, o <c>null</c> all'ultimo e fuori dal dungeon.</summary>
    public int? After(int floor) => Has(floor) && !IsLast(floor) ? floor + 1 : null;

    /// <summary>Se dall'ingresso di <paramref name="floor"/> si torna davanti al portale della città: solo dal piano 1.</summary>
    public bool ExitsToTown(int floor) => floor == 1 && Has(floor);

    /// <summary>Il nome del luogo del piano <paramref name="floor"/>, come nel salvataggio: <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>.</summary>
    public string PlaceOf(int floor)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(floor, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(floor, Count);
        return string.Create(CultureInfo.InvariantCulture, $"{Biome.Id.Value}{Separator}{FloorPrefix}{floor}");
    }

    /// <summary>Il piano del luogo <paramref name="place"/>, o <c>null</c> se non è un piano di questo dungeon.</summary>
    public int? FloorOf(string place)
    {
        ArgumentNullException.ThrowIfNull(place);
        var prefix = string.Concat(Biome.Id.Value, Separator.ToString(), FloorPrefix);
        if (!place.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var number = place.AsSpan(prefix.Length);
        return number.Length > 0 && number[0] != '0' && number.Length <= 2
            && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var floor) && Has(floor)
            ? floor
            : null;
    }
}
