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
        var light = new Daylight(new DaylightData(0.5,
        [
            new DaylightMoment(6, -80, 0.2, 0, "#000000", 0, 0, "#ff0000", 2),
            new DaylightMoment(12, 0, 1, 1, "#ffffff", 1, 1, "#ffffff", 1),
            new DaylightMoment(22, 40, 0.6, 0.4, "#0000ff", 0, 0.2, "#000000", 3),
        ]));

        Assert.Equal(0.5, light.RefreshSeconds);
        Assert.Equal(new DaylightLook(0, 1, 1, Vector3.One, 1, 1, Vector3.One, 1), light.At(12));
        Near(new DaylightLook(-40, 0.6f, 0.5f, new Vector3(0.5f), 0.5f, 0.5f, new Vector3(1, 0.5f, 0.5f), 1.5f), light.At(9));

        // Dalle 22 alle 6 sono otto ore: alle 2 si è a metà.
        Near(new DaylightLook(-20, 0.4f, 0.2f, new Vector3(0, 0, 0.5f), 0, 0.1f, new Vector3(0.5f, 0, 0), 2.5f), light.At(2));
        Near(light.At(24), light.At(0));
    }

    [Fact]
    public void AMomentAlone_IsTheWholeDay()
    {
        var light = new Daylight(new DaylightData(1, [new DaylightMoment(10, 5, 1, 1, "#ffffff", 1, 1, "#ffffff", 1)]));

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
        Assert.Equal(new DaylightLook(0, 1, 1, Vector3.One, 1, 1, Vector3.One, 1), Real().At(12.5));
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
            Assert.True(Vector3.Distance(now.Sky, before.Sky) < 0.02f && Math.Abs(now.AmbientEnergy - before.AmbientEnergy) < 0.05f, $"al minuto {minute} il cielo salta da {before.Sky} a {now.Sky}");
            Assert.True(Math.Abs(now.SunTurn - before.SunTurn) < 0.5f || (now.SunEnergy == 0 && before.SunEnergy == 0), $"al minuto {minute} il sole si sposta acceso da {before.SunTurn}° a {now.SunTurn}°");

            // Un sole spento lascerebbe nel cielo un disco nero.
            Assert.True(now.SunEnergy > 0 || now.SunGlow == 0, $"al minuto {minute} il sole è spento ma il suo alone si vede");
            before = now;
        }
    }

    // La notte resta giocabile, buia come l'ha scelta la persona (13/12/2026, il quarto di cinque livelli): quanta luce arriva su un terreno piatto, in confronto al pieno giorno dello stesso luogo. I colori
    // del cielo e del sole sono quelli di gioco/scenes/world/ambienti/autunno.tscn.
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
    [InlineData("sky", "\"#12345\"", ContentErrorCodes.InvalidValue)]
    [InlineData("ambientEnergy", "-1", ContentErrorCodes.OutOfRange)]
    [InlineData("moon", "1", ContentErrorCodes.UnknownField)]
    public void AWrongMoment_IsAnErrorNamingItsPath(string field, string value, string code)
    {
        var error = Assert.Single(Errors(root => root["moments"]!.AsArray()[^1]![field] = JsonNode.Parse(value)));

        Assert.Equal((DaylightReader.FileName, code), (error.File, error.Code));
        Assert.EndsWith($"].{field}", error.Field, StringComparison.Ordinal);
    }

    [Fact]
    public void ABrokenFile_IsAnError()
    {
        Assert.Equal("refreshSeconds", Assert.Single(Errors(root => root["refreshSeconds"] = 0)).Field);
        Assert.Equal("moments", Assert.Single(Errors(root => root["moments"] = new JsonArray())).Field);
        Assert.Equal(ContentErrorCodes.InvalidValue, Assert.Single(Errors(root => root["moments"]!.AsArray()[0] = null)).Code);
        Assert.Equal(ContentErrorCodes.MissingField, Assert.Single(Errors(root => root.Remove("moments"))).Code);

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
        var sky = new Vector3(0.36f, 0.43f, 0.56f) * look.Sky;
        return Brightness((Linear(sun) * 1.25f * look.SunEnergy * height) + (Linear(sky) * 0.75f * look.AmbientEnergy));
    }

    private static float Brightness(Vector3 linear) => Vector3.Dot(linear, new Vector3(0.2126f, 0.7152f, 0.0722f));

    private static Vector3 Linear(Vector3 color) => new(MathF.Pow(color.X, 2.2f), MathF.Pow(color.Y, 2.2f), MathF.Pow(color.Z, 2.2f));

    private static void Near(DaylightLook expected, DaylightLook actual)
    {
        foreach (var (wanted, got) in new[]
        {
            (expected.SunTurn, actual.SunTurn), (expected.SunHeight, actual.SunHeight), (expected.SunEnergy, actual.SunEnergy), (expected.PlaceColor, actual.PlaceColor),
            (expected.SunGlow, actual.SunGlow), (expected.AmbientEnergy, actual.AmbientEnergy), (Vector3.Distance(expected.SunColor, actual.SunColor), 0f), (Vector3.Distance(expected.Sky, actual.Sky), 0f),
        })
        {
            Assert.Equal(wanted, got, 0.001f);
        }
    }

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
