using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un edificio con un soppalco e la sua scala (SNZ-108). I pezzi sono di prova: una scala larga 2 che sale di 5 m in 6, un
/// parapetto e una finestra trasparente; quelli veri, con le loro misure, li portano le loro card.
/// </summary>
internal static class StairsSample
{
    /// <summary>Le righe oltre alle celle: la scala sale verso ovest, e il parapetto chiude il soppalco e il fianco della scala.</summary>
    public const string Stairs = "scala_prova 5 0 2 90";

    public static ContentDb Content { get; } = Load();

    // 14 × 14 fuori, 12 × 12 dentro, alto 10. Il soppalco, a 5 m, copre le prime 4 celle a ovest (x 1-4); la scala sta a nord.
    public static string House => $"""
        sanzen-livello 1
        nome sala
        tipo edificio
        dimensioni 14 12 14
        legenda
        M muro_legno 0
        s solaio_legno
        v vetrata_prova
        {string.Join('\n', Enumerable.Range(0, 12).Select(Layer))}
        copie
        {Stairs}
        {string.Join('\n', Enumerable.Range(3, 10).Select(z => $"parapetto_prova 4.95 5 {z}.5 0"))}
        {string.Join('\n', Enumerable.Range(5, 6).Select(x => $"parapetto_prova {x}.5 {Rail(x)} 3.05 90"))}
        marcatori
        uscita sud 8 1 13
        baule 2 6 10
        """;

    /// <summary>La stessa sala con un impalcato sottile, a 3 m e 3/16 e sopra 3 m liberi: le misure della scena di prova di SNZ-110.</summary>
    public static string ThinDeck { get; } = string.Join('\n',
    [
        House.ReplaceLineEndings("\n").Split("copie\n")[0].Replace("Mssss........M", "M............M"),
        "copie",
        "scala_bassa_prova 5 0 2 90",
        .. from x in Enumerable.Range(1, 4) from z in Enumerable.Range(1, 12) select $"impalcato_prova {x}.5 3 {z}.5 0",
        .. Enumerable.Range(3, 10).Select(z => $"parapetto_prova 4.95 3.1875 {z}.5 0"),
        .. Enumerable.Range(5, 4).Select(x => $"parapetto_prova {x}.5 {(int)((9.25f - x - 0.5f) * 0.75f)} 3.05 90"),
        "marcatori",
        "uscita sud 8 1 13",
        "baule 2 4 10",
    ]);

    public static LevelPlan Plan(string text) => LevelLibrary.Load([("sala.livello", text)], Content).Value.PlanOf("sala");

    // Il corrimano comincia al metro intero sotto la scala, che nel mezzo della cella sta a (11 − x − 0,5) · 5/6.
    private static int Rail(int x) => (int)((10.5f - x) * 5f / 6f);

    private static string Layer(int layer)
    {
        var rows = Enumerable.Range(0, 14).Select(z => new string(Enumerable.Range(0, 14).Select(x => Cell(layer, x, z)).ToArray()));
        return $"strato {layer}\n{string.Join('\n', rows)}";
    }

    private static char Cell(int layer, int x, int z)
    {
        var wall = x is 0 or 13 || z is 0 or 13;
        return layer switch
        {
            0 or 11 => wall && !(layer == 0 && z == 13 && x is 8 or 9) ? 'M' : 's',
            <= 3 when z == 13 && x is 8 or 9 => '.',
            2 when x == 13 && z is 6 or 7 => 'v',
            5 when !wall && x <= 4 => 's',
            _ => wall ? 'M' : '.',
        };
    }

    private static ContentDb Load()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.EnumerateFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var pieces = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "pezzi.json"));
        data.Write("pezzi.json", pieces.Replace("\"entries\": [", """
            "entries": [
                { "id": "scala_prova", "ramp": [-1, 0, 0, 1, 5, 6] },
                { "id": "scala_ripida_prova", "ramp": [-1, 0, 0, 1, 5, 5] },
                { "id": "scala_bassa_prova", "ramp": [-1, 0, 0, 1, 3.1875, 4.25] },
                { "id": "impalcato_prova", "boxes": [[-0.5, 0, -0.5, 0.5, 0.1875, 0.5]] },
                { "id": "parapetto_prova", "boxes": [[-0.05, 0, -0.5, 0.05, 1.5, 0.5]], "blocksCamera": false },
                { "id": "vetrata_prova", "seeThrough": true, "castsShadow": false },
            """, StringComparison.Ordinal));
        return ContentLoader.Load(data.Source).Value;
    }
}
