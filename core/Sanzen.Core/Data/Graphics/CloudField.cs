namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Le forme delle nuvole a voxel (SNZ-271): ognuna è un'ellisse piatta di cubi, più spessa nel mezzo e con qualche gobba sopra, sparse
/// nell'anello fra <see cref="InnerShare"/> e <see cref="OuterShare"/> di <see cref="CloudSettings.VoxelRadius"/>: lontane, sopra e dietro le
/// vette, e non sulla testa di chi gioca. Il seme decide tutto, quindi ogni volta è lo stesso cielo. I cubi chiusi da tutti
/// i lati non ci sono: non si vedrebbero. Si fanno una volta, quando il luogo si apre.
/// </summary>
public static class CloudField
{
    /// <summary>Al più tanti strati di cubi, uno sull'altro.</summary>
    public const int MaxLayers = 3;

    /// <summary>Al più tanti cubi in tutto: oltre, le nuvole costano più di quanto valgono.</summary>
    public const int MaxCubes = 1500;

    // Le mezze misure di una nuvola, in cubi: lunga lungo il vento, stretta di traverso.
    private const double MinHalfLength = 2.5;
    private const double MaxHalfLength = 5;
    private const double MinHalfWidth = 1.5;
    private const double MaxHalfWidth = 3;

    /// <summary>Il mezzo di una nuvola sta almeno a tanto del raggio dal mezzo del luogo.</summary>
    public const double InnerShare = 0.5;

    /// <summary>E al più a tanto, così l'ellisse intera non esce troppo dal campo.</summary>
    public const double OuterShare = 0.85;

    public static IReadOnlyList<CloudCube> Build(CloudSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var random = new Random(settings.Seed);
        var cubes = new List<CloudCube>();
        var size = settings.VoxelSize;
        for (var cloud = 0; cloud < settings.VoxelClouds; cloud++)
        {
            var angle = random.NextDouble() * Math.Tau;
            var distance = Math.Sqrt(Between(random, InnerShare * InnerShare, OuterShare * OuterShare)) * settings.VoxelRadius;
            var (centerX, centerZ) = (Math.Cos(angle) * distance, Math.Sin(angle) * distance);
            var bottom = settings.VoxelHeightMin + (random.NextDouble() * (settings.VoxelHeightMax - settings.VoxelHeightMin));
            var (halfLength, halfWidth) = (Between(random, MinHalfLength, MaxHalfLength), Between(random, MinHalfWidth, MaxHalfWidth));
            var columns = Columns(random, halfLength, halfWidth);
            foreach (var ((along, across), layers) in columns)
            {
                for (var layer = 0; layer < layers; layer++)
                {
                    if (IsHidden(columns, along, across, layer))
                    {
                        continue;
                    }

                    cubes.Add(new CloudCube((float)(centerX + (along * size)), (float)(bottom + (layer * size)), (float)(centerZ + (across * size)), (float)centerX, (float)centerZ, (float)bottom));
                }
            }
        }

        return cubes.Count > MaxCubes ? cubes.GetRange(0, MaxCubes) : cubes;
    }

    // Per ogni colonna dell'ellisse, quanti cubi ha: uno sul bordo, di più verso il mezzo, e a volte una gobba.
    private static Dictionary<(int Along, int Across), int> Columns(Random random, double halfLength, double halfWidth)
    {
        var columns = new Dictionary<(int, int), int>();
        for (var along = -(int)halfLength; along <= (int)halfLength; along++)
        {
            for (var across = -(int)halfWidth; across <= (int)halfWidth; across++)
            {
                var edge = ((along / halfLength) * (along / halfLength)) + ((across / halfWidth) * (across / halfWidth));
                if (edge > 1)
                {
                    continue;
                }

                var layers = 1 + (int)((1 - edge) * (MaxLayers - 1) * 0.8) + (random.NextDouble() < 0.25 ? 1 : 0);
                columns[(along, across)] = Math.Min(MaxLayers, layers);
            }
        }

        return columns;
    }

    private static bool IsHidden(Dictionary<(int, int), int> columns, int along, int across, int layer) =>
        layer > 0 && layer < Height(columns, along, across) - 1
        && Height(columns, along + 1, across) > layer && Height(columns, along - 1, across) > layer
        && Height(columns, along, across + 1) > layer && Height(columns, along, across - 1) > layer;

    private static int Height(Dictionary<(int, int), int> columns, int along, int across) => columns.TryGetValue((along, across), out var layers) ? layers : 0;

    private static double Between(Random random, double from, double to) => from + (random.NextDouble() * (to - from));
}
