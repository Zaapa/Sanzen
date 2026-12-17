using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>I cunicoli (SNZ-249): il controllo dei luoghi cammina anche accovacciato, e un soffitto basso dentro un cunicolo non è un difetto.</summary>
public class LevelCrouchTests
{
    private static readonly string Tunnel = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "prova", "cunicolo_campione.livello")).ReplaceLineEndings("\n");

    private static IEnumerable<string> Codes(string text, LevelMeasures? measures = null) =>
        LevelCheck.Check(LevelSample.Plan(text.Replace("nome cunicolo_campione", "nome sala")), measures).Select(problem => problem.Code);

    [Fact]
    public void ALongTunnel_WithLootBeyondIt_Passes() => Assert.Empty(Codes(Tunnel));

    [Theory]
    [InlineData("una frana nel cunicolo", "copie\n", "copie\nmuro_pietra_scura 4.5 0 14.5 0\nmuro_pietra_scura 5.5 0 14.5 0\n")]
    [InlineData("un sasso basso nel cunicolo", "copie\n", "copie\nlimite 4.5 1.2 14.5 0\nlimite 5.5 1.2 14.5 0\n")]
    public void LootBeyondATunnelThatIsBlocked_IsStopped(string defect, string from, string to)
    {
        var text = Tunnel.Replace(from, to);

        Assert.NotEqual(Tunnel, text);
        Assert.False(string.IsNullOrEmpty(defect));
        Assert.Contains(LevelRuleCodes.Unreachable, Codes(text));
    }

    [Fact]
    public void ATunnelThatIsLowerThanTheCrouch_IsNotWalked() =>
        Assert.Contains(LevelRuleCodes.Unreachable, Codes(Tunnel, new LevelMeasures { CrouchHeight = 1.7f }));

    [Fact]
    public void TheCrouchHeight_IsTheOneOfTheData()
    {
        var player = Sanzen.Core.Rules.Characters.MovementParameters.FromJson(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, Sanzen.Core.Rules.Characters.MovementParameters.ProvisionalFile))).Value;

        Assert.Equal((player.StandHeight, player.CrouchHeight), (new LevelMeasures().StandHeight, new LevelMeasures().CrouchHeight));
    }
}
