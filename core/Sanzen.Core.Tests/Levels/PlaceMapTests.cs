using System.Numerics;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-24: i luoghi veri del gioco nel mondo. Si comincia al campo base, dalle uscite si va in città e si torna, e ciò che si
/// salva è il luogo coi metri dal suo angolo.
/// </summary>
public class PlaceMapTests
{
    private const float Reach = 3f;
    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");

    private static readonly LevelLibrary Library = LevelLibrary.Load(
        from path in Directory.EnumerateFiles(Folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
        select (Path.GetRelativePath(Folder, path).Replace('\\', '/'), File.ReadAllText(path)),
        LevelSample.Content).Value;

    private static readonly PlaceMap Map = new(Library.All, "altrove");

    private static PlaceExit ExitOf(string place) => Assert.Single(Map.Find(place)!.Exits);

    [Fact]
    public void ThePlacesOfTheGame_AreTheCampAndTheTown_InTheSameOrderOnEveryPc()
    {
        Assert.Equal(["campo_base", "citta"], Map.All.Select(place => place.Name));
        Assert.Equal(Map.All.Select(place => place.CornerX), new PlaceMap(Library.All.Reverse(), "altrove").All.Select(place => place.CornerX));
        Assert.Equal(("campo_base", new Vector3(37.5f, 0f, 54.5f)), Map.Start);
    }

    [Fact]
    public void APoint_IsSavedFromTheCornerOfItsPlace_AndComesBackTheSame()
    {
        var point = Map.PointOf("citta", new Vector3(30f, 0f, 20f));

        Assert.Equal("citta", Map.NameAt(point.X));
        Assert.Equal(("citta", new Vector3(30f, 0f, 20f)), Map.LocationOf(point));
        Assert.Equal(("altrove", new Vector3(-6f, 0f, 7f)), Map.LocationOf(new Vector3(-6f, 0f, 7f)));
        Assert.Equal(new Vector3(-6f, 0f, 7f), Map.PointOf("altrove", new Vector3(-6f, 0f, 7f)));
    }

    [Theory]
    [InlineData("campo_base", 37f, 0f, 54f, true)]
    [InlineData("campo_base", 77f, 0f, 54f, false)]
    [InlineData("campo_base", 37f, -5f, 54f, false)]
    [InlineData("citta", 97f, 0f, 10f, false)]
    [InlineData("campo_campione", 10f, 0f, 10f, false)]
    [InlineData("luogo_tolto", 10f, 0f, 10f, false)]
    public void OnlyAPointInsideAPlaceThatIsThere_IsGood(string place, float x, float y, float z, bool good) =>
        Assert.Equal(good, Map.Contains(place, new Vector3(x, y, z)));

    // Le due porte della casa comune sono marcatori «uscita» anche loro, e non portano da nessuna parte.
    [Fact]
    public void OnlyTheExitOfThePlaceTravels_NotTheDoorsOfItsBuildings()
    {
        Assert.Equal(3, Library.PlanOf("campo_base").Markers.Count(marker => marker.Kind == LevelMarkerKind.Exit));
        Assert.Equal(("citta", LevelSide.South), (ExitOf("campo_base").To, ExitOf("campo_base").Marker.Side));
        Assert.Equal("campo_base", ExitOf("citta").To);
    }

    // La città babilonese (SNZ-363) si lascia dalla galleria nel fianco ovest: chi arriva guarda a est, dentro la città.
    [Theory]
    [InlineData("campo_base", 0f)]
    [InlineData("citta", -MathF.PI / 2f)]
    public void WhoArrives_StandsOnFreeGround_OutOfReachOfTheWayBack_LookingIn(string place, float yaw)
    {
        var exit = ExitOf(place);
        var at = exit.Arrival;
        var plan = Library.PlanOf(place);

        Assert.True(Vector3.Distance(at, exit.Middle) > Reach);
        Assert.Contains(plan.Boxes, box => (box.Walk || box.Camera) && Covers(box, at, 0f) && MathF.Abs(box.Y1 - at.Y) < 0.01f);
        Assert.DoesNotContain(plan.Boxes, box => (box.Walk || box.Camera) && Covers(box, at, 1f) && box.Y1 > at.Y + 0.01f && box.Y0 < at.Y + 2f);
        Assert.Equal(yaw, exit.ArrivalYaw, 4);
    }

    [Fact]
    public void ATravel_GoesFromAnExit_ToWhereItArrives_AndNowhereElse()
    {
        var exit = ExitOf("campo_base");
        var gate = Map.MiddleOf(exit) - (2f * Vector3.UnitZ);
        var (to, _) = Map.ArrivalOf(exit);

        Assert.Equal("citta", Map.NameAt(to.X));
        Assert.True(Map.IsTravel(gate, to, Reach));
        Assert.True(Map.IsTravel(gate, to + Vector3.UnitX, Reach));
        Assert.True(Map.IsTravel(Map.ArrivalOf(exit).Point + (3f * Vector3.UnitZ), Map.ArrivalOf(ExitOf("citta")).Point, Reach));
        Assert.False(Map.IsTravel(gate - (20f * Vector3.UnitZ), to, Reach));
        Assert.False(Map.IsTravel(gate, to - (10f * Vector3.UnitZ), Reach));
        Assert.False(Map.IsTravel(gate, gate + Vector3.UnitX, Reach));
        Assert.False(Map.IsTravel(gate, to with { Z = float.NaN }, Reach));
        Assert.False(Map.IsTravel(gate with { X = 0f }, to, Reach));
    }

    // ND-01: dal dungeon si torna davanti al portale dell'altare, il marcatore «portale» della città, coi piedi sul pavimento.
    [Fact]
    public void TheWayBackFromTheDungeon_IsInFrontOfTheTownPortal_OnTheFloor()
    {
        var plan = Library.PlanOf("citta");
        var portal = plan.Markers.First(marker => marker.Kind == LevelMarkerKind.Portal); // l'arrivo, davanti all'arco; il secondo è all'altare coi cuscini (SNZ-416)

        var altar = Map.AltarOf("citta");

        Assert.Equal(("citta", new Vector3(portal.X + 0.5f, portal.Layer - 1f, portal.Z + 0.5f)), altar);
        Assert.True(LevelFloors.HasUnder(plan, altar!.Value.At));
        Assert.True(Map.Contains("citta", altar.Value.At));
        Assert.Null(Map.AltarOf("campo_base"));
        Assert.Null(Map.AltarOf("luogo_tolto"));
    }

    [Theory]
    [InlineData(18f, 38f, 18)]
    [InlineData(29f, 38f, 18)]
    [InlineData(37f, 38f, null)]
    [InlineData(47f, 60f, 58)]
    public void ThePlotOneIsOn_OrNextTo_IsTheOneToSay(float x, float z, int? plot) =>
        Assert.Equal(plot, Plots.Near(Library.PlanOf("campo_base").Markers, x, z, Reach)?.X);

    private static bool Covers(LevelBox box, Vector3 at, float around) =>
        box.X0 <= at.X + around && box.X1 >= at.X - around && box.Z0 <= at.Z + around && box.Z1 >= at.Z - around;
}
