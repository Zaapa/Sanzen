using System.Numerics;
using System.Text.Json.Nodes;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-23: la luce di ogni ora, da gioco/dati/luce.json.
public sealed class DaylightTests
{
    private static readonly DirectoryContentSource RealData = new(RepositoryPaths.GameData);

    [Fact]
    public void BetweenTwoMoments_TheLightChangesLittleByLittle_AlsoAcrossMidnight()
    {
        var light = new Daylight(new DaylightData(0.5, Clouds(),
        [
            Moment(6, -80, 0.2, 0, "#000000", 0, 0, "#ff0000", 2),
            Moment(12, 0, 1, 1, "#ffffff", 1, 1, "#ffffff", 1),
            Moment(22, 40, 0.6, 0.4, "#0000ff", 0, 0.2, "#000000", 3, stars: 1),
        ]));

        Assert.Equal(0.5, light.RefreshSeconds);
        Assert.Equal(new DaylightLook(0, 1, 1, Vector3.One, 1, 1, 1, Sky(Vector3.One, 0)), light.At(12));
        Near(new DaylightLook(-40, 0.6f, 0.5f, new Vector3(0.5f), 0.5f, 0.5f, 1.5f, Sky(new Vector3(1, 0.5f, 0.5f), 0)), light.At(9));

        // Dalle 22 alle 6 sono otto ore: alle 2 si è a metà.
        Near(new DaylightLook(-20, 0.4f, 0.2f, new Vector3(0, 0, 0.5f), 0, 0.1f, 2.5f, Sky(new Vector3(0.5f, 0, 0), 0.5f)), light.At(2));
        Near(light.At(24), light.At(0));
    }

    // SNZ-271: i colori del cielo e delle nuvole passano poco a poco, ognuno per conto suo.
    [Fact]
    public void BetweenTwoMoments_EverySkyColorChangesByItself()
    {
        var light = new Daylight(new DaylightData(1, Clouds(),
        [
            new DaylightMoment(6, 0, 1, 1, "#ffffff", 1, 1, 1, "#ff0000", "#00ff00", "#0000ff", "#ffffff", "#000000", 0),
            new DaylightMoment(18, 0, 1, 1, "#ffffff", 1, 1, 1, "#000000", "#ff0000", "#00ff00", "#0000ff", "#ffffff", 1),
        ]));

        var half = light.At(12).Sky;
        Assert.Equal(new Vector3(0.5f, 0, 0), half.Top);
        Assert.Equal(new Vector3(0.5f, 0.5f, 0), half.Horizon);
        Assert.Equal(new Vector3(0, 0.5f, 0.5f), half.Ground);
        Assert.Equal(new Vector3(0.5f, 0.5f, 1), half.CloudLight);
        Assert.Equal(new Vector3(0.5f), half.CloudShade);
        Assert.Equal(0.5f, half.Stars);
    }

    // SNZ-271: il disco nel cielo è la luna quando il sole non ha il colore del luogo, come per la luce che entra dalle fessure.
    [Fact]
    public void TheDiscInTheSky_IsTheMoonOnlyAtNight()
    {
        var light = Real();

        Assert.All([0.0, 2, 4.5, 20.5, 23], hour => Assert.True(light.At(hour).IsMoon, $"alle {hour} il disco è il sole"));
        Assert.All([7.0, 9, 12.5, 16, 18.5], hour => Assert.False(light.At(hour).IsMoon, $"alle {hour} il disco è la luna"));
    }

    [Fact]
    public void AMomentAlone_IsTheWholeDay()
    {
        var light = new Daylight(new DaylightData(1, Clouds(), [Moment(10, 5, 1, 1, "#ffffff", 1, 1, "#ffffff", 1)]));

        Assert.Equal([5f, 5f, 5f], new[] { 0, 10, 23.5 }.Select(hour => light.At(hour).SunTurn));
    }

    [Fact]
    public void AskingForTheLight_CreatesNoMemory()
    {
        var light = Real();
        light.At(1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var hour = 0.0; hour < 24; hour += 0.01)
        {
            light.At(hour);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void InTheRealFile_AroundNoonThePlaceHasItsOwnLight()
    {
        var noon = Real().At(12.5);

        Assert.Equal(new DaylightLook(0, 1, 1, Vector3.One, 1, 1, 1, default), noon with { Sky = default });
        Assert.Equal(0f, noon.Sky.Stars);
    }

    // SNZ-271: di notte le stelle, di giorno no; e il cielo della notte è scuro, quello del giorno chiaro.
    [Fact]
    public void InTheRealFile_StarsOnlyAtNight_AndTheNightSkyIsDark()
    {
        var light = Real();
        var noon = light.At(12.5).Sky;

        Assert.All([22.0, 0, 2, 4], hour => Assert.True(light.At(hour).Sky.Stars > 0.8f, $"alle {hour} non si vedono le stelle"));
        Assert.All([7.0, 9, 12.5, 16, 18], hour => Assert.Equal(0f, light.At(hour).Sky.Stars));
        Assert.True(Brightness(Linear(light.At(0).Sky.Top)) < Brightness(Linear(noon.Top)) * 0.2f, "a mezzanotte il cielo è chiaro come di giorno");
        Assert.True(Brightness(Linear(light.At(0).Sky.CloudLight)) < Brightness(Linear(noon.CloudLight)) * 0.3f, "a mezzanotte le nuvole sono chiare come di giorno");
    }

    [Fact]
    public void InTheRealFile_NothingJumps_AndTheSunMovesToTheOtherSideOnlyWhenItIsOff()
    {
        var light = Real();
        var before = light.At(0);
        for (var minute = 1; minute <= 1440; minute++)
        {
            var now = light.At(minute % 1440 / 60.0);
            Assert.True(Math.Abs(now.SunEnergy - before.SunEnergy) < 0.02f, $"al minuto {minute} la forza passa da {before.SunEnergy} a {now.SunEnergy}");
            Assert.True(Vector3.Distance(now.Sky.Top, before.Sky.Top) < 0.02f && Math.Abs(now.AmbientEnergy - before.AmbientEnergy) < 0.05f, $"al minuto {minute} il cielo salta da {before.Sky.Top} a {now.Sky.Top}");
            Assert.True(Vector3.Distance(now.Sky.Horizon, before.Sky.Horizon) < 0.03f && Vector3.Distance(now.Sky.CloudLight, before.Sky.CloudLight) < 0.03f && Math.Abs(now.Sky.Stars - before.Sky.Stars) < 0.02f,
                $"al minuto {minute} l'orizzonte, le nuvole o le stelle saltano: da {before.Sky} a {now.Sky}");
            Assert.True(Math.Abs(now.SunTurn - before.SunTurn) < 0.5f || (now.SunEnergy == 0 && before.SunEnergy == 0), $"al minuto {minute} il sole si sposta acceso da {before.SunTurn}° a {now.SunTurn}°");

            // Un sole spento lascerebbe nel cielo un disco nero.
            Assert.True(now.SunEnergy > 0 || now.SunGlow == 0, $"al minuto {minute} il sole è spento ma il suo alone si vede");
            before = now;
        }
    }

    // La notte resta giocabile, buia come l'ha scelta la persona (13/12/2026, il quarto di cinque livelli): quanta luce arriva su un terreno piatto, in confronto al pieno giorno dello stesso luogo. Il colore
    // del sole è quello di gioco/scenes/world/ambienti/autunno.tscn; quello del cielo, da cui viene la luce d'ambiente, è nel file (SNZ-271).
    [Fact]
    public void InTheRealFile_AtNightTheGroundIsDarkButReadable()
    {
        var light = Real();
        var day = GroundLight(light.At(12.5));

        for (var minute = 0; minute < 1440; minute += 5)
        {
            var now = GroundLight(light.At(minute / 60.0));
            Assert.True(now >= day * 0.12f, $"alle {minute / 60}:{minute % 60:00} sul terreno arriva {now:0.000}, di giorno {day:0.000}");
        }

        foreach (var hour in new[] { 22.0, 0, 2, 4 })
        {
            Assert.InRange(GroundLight(light.At(hour)) / day, 0.12f, 0.2f);
        }
    }

    // Fra il giorno e la notte la luce cala e basta: niente buca al crepuscolo, quando il sole è spento e la luna non c'è ancora.
    [Theory]
    [InlineData(18 * 60, 21 * 60)]
    [InlineData(7 * 60, (4 * 60) + 30)]
    public void InTheRealFile_FromDayToNight_TheGroundOnlyGetsDarker(int fromDay, int toNight)
    {
        const float visibleRise = 0.005f;
        var light = Real();
        var day = GroundLight(light.At(12.5));
        var night = GroundLight(light.At(toNight / 60.0)) / day;
        var darkest = float.MaxValue;
        for (var step = 0; step <= Math.Abs(toNight - fromDay) / 5; step++)
        {
            var minute = fromDay + (step * 5 * Math.Sign(toNight - fromDay));
            var now = GroundLight(light.At(minute / 60.0)) / day;
            Assert.True(now >= night - 0.0005f, $"alle {minute / 60}:{minute % 60:00} sul terreno arriva {now:0.000} del giorno, meno della notte ({night:0.000})");
            Assert.True(now <= darkest + visibleRise, $"alle {minute / 60}:{minute % 60:00} la luce risale da {darkest:0.000} a {now:0.000}");
            darkest = Math.Min(darkest, now);
        }
    }

    [Fact]
    public void ChangingTheLight_DoesNotChangeTheContentHash()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var before = ContentLoader.Load(data.Source).Value.ContentHash;

        data.Write(DaylightReader.FileName, "{}");

        Assert.Equal(before, ContentLoader.Load(data.Source).Value.ContentHash);
    }

    [Theory]
    [InlineData("hour", "24", ContentErrorCodes.OutOfRange)]
    [InlineData("hour", "3", ContentErrorCodes.OutOfRange)]
    [InlineData("sunTurn", "200", ContentErrorCodes.OutOfRange)]
    [InlineData("sunHeight", "0", ContentErrorCodes.OutOfRange)]
    [InlineData("sunEnergy", "-1", ContentErrorCodes.OutOfRange)]
    [InlineData("sunColor", "\"blu\"", ContentErrorCodes.InvalidValue)]
    [InlineData("sunColor", "null", ContentErrorCodes.InvalidValue)]
    [InlineData("placeColor", "1.5", ContentErrorCodes.OutOfRange)]
    [InlineData("sunGlow", "-0.1", ContentErrorCodes.OutOfRange)]
    [InlineData("skyTop", "\"#12345\"", ContentErrorCodes.InvalidValue)]
    [InlineData("skyHorizon", "\"rosa\"", ContentErrorCodes.InvalidValue)]
    [InlineData("skyGround", "null", ContentErrorCodes.InvalidValue)]
    [InlineData("cloudLight", "\"#gggggg\"", ContentErrorCodes.InvalidValue)]
    [InlineData("cloudShade", "\"#1234567\"", ContentErrorCodes.InvalidValue)]
    [InlineData("stars", "1.5", ContentErrorCodes.OutOfRange)]
    [InlineData("sky", "\"#ffffff\"", ContentErrorCodes.UnknownField)]
    [InlineData("ambientEnergy", "-1", ContentErrorCodes.OutOfRange)]
    [InlineData("moon", "1", ContentErrorCodes.UnknownField)]
    public void AWrongMoment_IsAnErrorNamingItsPath(string field, string value, string code)
    {
        var error = Assert.Single(Errors(root => root["moments"]!.AsArray()[^1]![field] = JsonNode.Parse(value)));

        Assert.Equal((DaylightReader.FileName, code), (error.File, error.Code));
        Assert.EndsWith($"].{field}", error.Field, StringComparison.Ordinal);
    }

    // SNZ-271: le nuvole, dipinte e a voxel.
    [Theory]
    [InlineData("windDegrees", "400", ContentErrorCodes.OutOfRange)]
    [InlineData("paintedSpeed", "-0.1", ContentErrorCodes.OutOfRange)]
    [InlineData("paintedCover", "1.5", ContentErrorCodes.OutOfRange)]
    [InlineData("paintedSoftness", "0", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelClouds", "-1", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelSize", "0", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelHeightMin", "-5", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelHeightMax", "1", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelRadius", "0", ContentErrorCodes.OutOfRange)]
    [InlineData("voxelSpeed", "-1", ContentErrorCodes.OutOfRange)]
    [InlineData("rain", "1", ContentErrorCodes.UnknownField)]
    public void WrongClouds_AreAnErrorNamingTheirPath(string field, string value, string code)
    {
        var error = Assert.Single(Errors(root => root["clouds"]![field] = JsonNode.Parse(value)));

        Assert.Equal((DaylightReader.FileName, code), (error.File, error.Code));
        Assert.Equal($"clouds.{field}", error.Field);
    }

    [Fact]
    public void TheRealFile_HasItsClouds()
    {
        var clouds = Real().Clouds;

        Assert.True(clouds.VoxelClouds > 0 && clouds.PaintedCover > 0, "il cielo vero non ha nuvole");
    }

    [Fact]
    public void ABrokenFile_IsAnError()
    {
        Assert.Equal("refreshSeconds", Assert.Single(Errors(root => root["refreshSeconds"] = 0)).Field);
        Assert.Equal("moments", Assert.Single(Errors(root => root["moments"] = new JsonArray())).Field);
        Assert.Equal(ContentErrorCodes.InvalidValue, Assert.Single(Errors(root => root["moments"]!.AsArray()[0] = null)).Code);
        Assert.Equal(ContentErrorCodes.MissingField, Assert.Single(Errors(root => root.Remove("moments"))).Code);
        Assert.Equal(ContentErrorCodes.MissingField, Assert.Single(Errors(root => root.Remove("clouds"))).Code);

        using var empty = new TestDataDirectory();
        Assert.Equal(ContentErrorCodes.MissingFile, Assert.IsType<ContentError>(Assert.Single(DaylightReader.Load(empty.Source).Errors)).Code);
    }

    private static Daylight Real()
    {
        var read = DaylightReader.Load(RealData);
        Assert.True(read.IsSuccess, string.Join("\n", read.Errors));
        return read.Value;
    }

    private static float GroundLight(DaylightLook look)
    {
        const float placeHeight = 28;
        var height = MathF.Sin(MathF.Min(89, placeHeight * look.SunHeight) * MathF.PI / 180);
        var sun = Vector3.Lerp(Vector3.One, new Vector3(1, 0.79f, 0.55f), look.PlaceColor) * look.SunColor;
        var sky = look.Sky.Top;
        return Brightness((Linear(sun) * 1.25f * look.SunEnergy * height) + (Linear(sky) * 0.75f * look.AmbientEnergy));
    }

    private static float Brightness(Vector3 linear) => Vector3.Dot(linear, new Vector3(0.2126f, 0.7152f, 0.0722f));

    private static Vector3 Linear(Vector3 color) => new(MathF.Pow(color.X, 2.2f), MathF.Pow(color.Y, 2.2f), MathF.Pow(color.Z, 2.2f));

    private static void Near(DaylightLook expected, DaylightLook actual)
    {
        foreach (var (wanted, got) in new[]
        {
            (expected.SunTurn, actual.SunTurn), (expected.SunHeight, actual.SunHeight), (expected.SunEnergy, actual.SunEnergy), (expected.PlaceColor, actual.PlaceColor),
            (expected.SunGlow, actual.SunGlow), (expected.AmbientEnergy, actual.AmbientEnergy), (Vector3.Distance(expected.SunColor, actual.SunColor), 0f), (Vector3.Distance(expected.Sky.Top, actual.Sky.Top), 0f),
            (Vector3.Distance(expected.Sky.Horizon, actual.Sky.Horizon), 0f), (expected.Sky.Stars, actual.Sky.Stars),
        })
        {
            Assert.Equal(wanted, got, 0.001f);
        }
    }

    // Un momento coi colori del cielo tutti uguali a quello di sopra.
    private static DaylightMoment Moment(double hour, double sunTurn, double sunHeight, double sunEnergy, string sunColor, double placeColor, double sunGlow, string sky, double ambientEnergy, double stars = 0) =>
        new(hour, sunTurn, sunHeight, sunEnergy, sunColor, placeColor, sunGlow, ambientEnergy, sky, sky, sky, sky, sky, stars);

    private static SkyLook Sky(Vector3 color, float stars) => new(color, color, color, color, color, stars);

    private static CloudSettings Clouds() => new(0, 0.01, 0.4, 0.2, 0, 3, 30, 40, 60, 1, 1);

    private static List<ContentError> Errors(Action<JsonObject> change)
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, DaylightReader.FileName)))!.AsObject();
        change(root);
        using var data = new TestDataDirectory().Write(DaylightReader.FileName, root.ToJsonString());
        return [.. DaylightReader.Load(data.Source).Errors.Cast<ContentError>()];
    }

    // SNZ-24: la luce che entra da una fessura è quella del sole, non quella della luna.
    [Fact]
    public void TheLightOfTheDay_IsTheSunsAtNoon_AndNothingAtNight()
    {
        var light = DaylightReader.Load(new DirectoryContentSource(Path.Combine(RepositoryPaths.Root, "gioco", "dati"))).Value;

        Assert.Equal(1f, light.At(12.5).DayEnergy);
        Assert.InRange(light.At(18.5).DayEnergy, 0.1f, 0.75f);
        Assert.All([0.0, 2, 4.5, 5, 19.5, 20.25, 21, 23.9], hour => Assert.Equal(0f, light.At(hour).DayEnergy));
        Assert.True(light.At(2).SunEnergy > 0f, "di notte c'è la luna");
    }
}
