using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-159: una lampada da tavolo con il vetro acceso fa luce attorno a sé. La persona ne ha vista una, nella cucina della casa
/// comune, che non illuminava né il tavolo né il pavimento: la sua luce stava a metri, in un'altra stanza.
/// </summary>
public class TableLampTests
{
    private const string Lamp = "lampada_tavolo";
    private const float Near = 1f;
    private const float EnoughEnergy = 0.8f;
    private const float EnoughRange = 3f;

    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "edifici");

    public static TheoryData<string> Buildings => [.. Directory.EnumerateFiles(Folder).Select(path => Path.GetFileNameWithoutExtension(path))];

    [Theory]
    [MemberData(nameof(Buildings))]
    public void EveryTableLamp_HasALitLightNextToIt(string name)
    {
        var text = File.ReadAllText(Path.Combine(Folder, name + LevelLibrary.Extension)).ReplaceLineEndings("\n");
        var library = LevelSample.Load(($"{name}.livello", text));
        Assert.Empty(library.Errors);
        var plan = library.Value.PlanOf(name);
        var lights = plan.Pieces.Where(placed => placed.Light is not null).Select(placed => (placed.X, placed.Y, placed.Z, Spec: placed.Light!.Value))
            .Concat(plan.Lights.Select(light => (light.X, light.Y, light.Z, Spec: light.Light))).ToList();

        var dark = plan.Pieces.Where(placed => placed.Piece.Id.Value == Lamp)
            .Where(lamp => !lights.Any(light => Math.Abs(light.X - lamp.X) <= Near && Math.Abs(light.Z - lamp.Z) <= Near && Math.Abs(light.Y - lamp.Y) <= 3.5f
                && light.Spec.Energy >= EnoughEnergy && light.Spec.Range >= EnoughRange))
            .Select(lamp => $"{name}: la lampada da tavolo in {lamp.X} {lamp.Y} {lamp.Z} non ha una luce accesa vicino a sé")
            .ToList();

        Assert.True(dark.Count == 0, string.Join('\n', dark));
    }
}
