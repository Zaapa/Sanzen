using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-271: le nuvole a voxel, fatte di cubi a partire dai valori di luce.json.
public sealed class CloudFieldTests
{
    private static CloudSettings Settings(int seed = 7, int clouds = 6) => new(20, 0.01, 0.4, 0.2, clouds, 3, 30, 40, 60, 1, seed);

    [Fact]
    public void EveryCloudHasItsCubes_InsideTheField()
    {
        var settings = Settings();
        var cubes = CloudField.Build(settings);
        var clouds = cubes.GroupBy(cube => (cube.CloudX, cube.CloudZ)).ToList();

        Assert.Equal(settings.VoxelClouds, clouds.Count);
        foreach (var cloud in clouds)
        {
            var distance = MathF.Sqrt((cloud.Key.CloudX * cloud.Key.CloudX) + (cloud.Key.CloudZ * cloud.Key.CloudZ));
            Assert.InRange(distance, (CloudField.InnerShare * settings.VoxelRadius) - 0.01, (CloudField.OuterShare * settings.VoxelRadius) + 0.01);
            Assert.True(cloud.Count() >= 8, $"la nuvola in {cloud.Key} ha solo {cloud.Count()} cubi");
            Assert.Single(cloud.Select(cube => cube.CloudBottom).Distinct());
            Assert.All(cloud, cube =>
            {
                Assert.InRange(cube.Y - cube.CloudBottom, -0.01, (CloudField.MaxLayers - 1) * settings.VoxelSize + 0.01);
                Assert.InRange(cube.Y, settings.VoxelHeightMin, settings.VoxelHeightMax + (CloudField.MaxLayers * settings.VoxelSize));
                Assert.Equal(0, Math.Round((cube.X - cube.CloudX) / settings.VoxelSize) - ((cube.X - cube.CloudX) / settings.VoxelSize), 3);
                Assert.Equal(0, Math.Round((cube.Z - cube.CloudZ) / settings.VoxelSize) - ((cube.Z - cube.CloudZ) / settings.VoxelSize), 3);
            });
        }
    }

    [Fact]
    public void TheSameSeed_MakesTheSameSky_AnotherSeedAnother()
    {
        Assert.Equal(CloudField.Build(Settings(3)), CloudField.Build(Settings(3)));
        Assert.NotEqual(CloudField.Build(Settings(3)), CloudField.Build(Settings(4)));
    }

    // Un cubo chiuso da tutti i lati non si vedrebbe: sarebbe solo lavoro in più per la scheda video.
    [Fact]
    public void NoCubeIsHiddenInside()
    {
        var size = Settings().VoxelSize;
        var cubes = CloudField.Build(Settings(clouds: 12)).ToList();
        var taken = cubes.Select(cube => Key(cube.X, cube.Y, cube.Z)).ToHashSet();

        Assert.Equal(cubes.Count, taken.Count);
        Assert.DoesNotContain(cubes, cube => new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) }
            .All(side => taken.Contains(Key(cube.X + (side.Item1 * size), cube.Y + (side.Item2 * size), cube.Z + (side.Item3 * size)))));

        static (long, long, long) Key(double x, double y, double z) => ((long)Math.Round(x * 100), (long)Math.Round(y * 100), (long)Math.Round(z * 100));
    }

    [Fact]
    public void WithoutClouds_ThereAreNoCubes()
    {
        Assert.Empty(CloudField.Build(Settings(clouds: 0)));
    }

    // Le nuvole del file vero costano poco: un MultiMesh solo, e non troppi cubi.
    [Fact]
    public void TheRealClouds_AreAFewHundredCubes()
    {
        var read = DaylightReader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(read.IsSuccess, string.Join("\n", read.Errors));

        Assert.InRange(CloudField.Build(read.Value.Clouds).Count, 50, CloudField.MaxCubes);
    }

    // Le nuvole si muovono col tempo di gioco, che è di tutti: la stessa ora le mette nello stesso punto, comunque ci si arrivi.
    [Fact]
    public void TheSameTime_PutsTheCloudsInTheSamePlace()
    {
        var (one, other) = (Settings(), Settings(seed: 99));
        foreach (var minutes in new[] { 0, 59.5, 60, 1439.9, (1000 * 1440) + 750.25 })
        {
            Assert.Equal(one.PaintedShift(minutes), other.PaintedShift(minutes));
            Assert.Equal(one.VoxelShift(minutes), other.VoxelShift(minutes));
        }

        Assert.NotEqual(one.VoxelShift(10), one.VoxelShift(11));
    }

    // Niente salti: né al cambio d'ora o di giorno, né dopo molti giorni. Dentro il periodo il passo è sempre lo stesso, e al giro si
    // riparte da capo (lo shader è uguale a ogni giro).
    [Theory]
    [InlineData(59)]
    [InlineData(1439)]
    [InlineData((365 * 1440) + 59)]
    [InlineData((1000 * 1440) + 1439)]
    public void TheCloudsNeverJump(long around)
    {
        var settings = Settings();
        const double step = 1.0 / 60;
        var (voxel, painted) = (settings.VoxelSpeed * step, settings.PaintedSpeed * step);
        for (var minutes = around - 1.0; minutes < around + 2; minutes += step)
        {
            Assert.InRange(Torus(settings.VoxelShift(minutes + step) - settings.VoxelShift(minutes), 2 * settings.VoxelRadius), voxel - 0.001, voxel + 0.001);
            var moved = settings.PaintedShift(minutes + step) - settings.PaintedShift(minutes);
            var length = Math.Sqrt(Math.Pow(Torus(moved.X, CloudSettings.PaintedPeriod), 2) + Math.Pow(Torus(moved.Y, CloudSettings.PaintedPeriod), 2));
            Assert.InRange(length, painted - 0.0005, painted + 0.0005);
        }

        static double Torus(double delta, double period) => delta - (period * Math.Round(delta / period));
    }
}
