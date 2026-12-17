using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Building;

namespace Sanzen.Core.Tests.Rules.Building;

// SNZ-230: lavorare e prendere dal deposito vogliono la struttura costruita e chi chiede vicino al suo lotto (a workReach dal bordo).
public class StructureReachTests
{
    private static readonly StructureId Forge = new("forge");
    private static readonly StructureId Lab = new("lab");
    private static readonly LevelMarker Plot = new(LevelMarkerKind.Plot, 18, 0, 38, null, 0, null, 1);
    private static readonly LevelMarker Other = new(LevelMarkerKind.Plot, 58, 0, 38, null, 0, null, 2);

    private static BuiltStructures With(params BuiltStructure[] built)
    {
        var all = new BuiltStructures();
        all.Replace(built);
        return all;
    }

    private static Sanzen.Core.Common.Error? Check(BuiltStructures built, StructureId structure, float x, float z, float reach) =>
        StructureReach.Check(built, structure, homes => Plots.IsNearAny([Plot, Other], homes, x, z, reach));

    [Fact]
    public void ABuiltStructure_WithThePeerOnTheLot_IsReachable() =>
        Assert.Null(Check(With(new BuiltStructure("18_38", Forge)), Forge, 18f, 38f, 4f));

    [Fact]
    public void ANotBuiltStructure_IsRefused_WhereverThePeerStands()
    {
        var error = Check(With(new BuiltStructure("18_38", Forge)), Lab, 18f, 38f, 4f);

        Assert.Equal(BuildingErrorCodes.StructureNotBuilt, error?.Code);
    }

    [Fact]
    public void ABuiltStructure_WithThePeerFarFromItsLot_IsRefused_EvenNextToAnotherLot()
    {
        // Il lotto della Fucina è 18_38; chi sta sull'altro lotto (58_38) è lontano da quello giusto.
        var error = Check(With(new BuiltStructure("18_38", Forge)), Forge, 58f, 38f, 4f);

        Assert.Equal(BuildingErrorCodes.StructureTooFar, error?.Code);
    }

    [Theory]
    [InlineData(31f, 38f, true)] // il bordo est è a 27: 4 m sono 31
    [InlineData(31.5f, 38f, false)]
    public void TheDistanceIsCountedFromTheEdgeOfTheLot(float x, float z, bool reachable) =>
        Assert.Equal(reachable, Check(With(new BuiltStructure("18_38", Forge)), Forge, x, z, 4f) is null);
}
