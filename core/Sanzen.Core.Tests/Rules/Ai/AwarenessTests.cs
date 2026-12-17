using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-222: l'icona sopra i nemici che stanno per notarci. Calmi non ce l'hanno; sentito un rumore si riempie, in allerta e poi andando a
// vedere, senza arrivare piena; quando ci hanno scoperti è piena, con l'altro segno; cercando si svuota, e tornando al posto sparisce. Si vede
// entro la distanza dei parametri, e sta in un byte per viaggiare con lo stato del nemico.
public class AwarenessTests
{
    private static readonly EnemyAwarenessParameters Icon = new(AlertFill: 0.4, InvestigateFill: 0.8, ShowDistance: 20);
    private static readonly EnemyParameters Enemies = new(WalkShare: 0.5, ArriveDistance: 0.5, AlertSeconds: 1, SearchSeconds: 4, WindupSeconds: 0.5, CorpseSeconds: 2, LootSpread: 1, AttackReach: 0.9, CorpseDays: 3, FadeSeconds: 0.6, Awareness: Icon);
    private static readonly NoiseParameters Sounds = new(Step: 4, Run: 10, Dash: 9, Landing: 8, Blow: 14, Impact: 9, CrouchShare: 0.25, WallShare: 0.5);
    private static readonly EnemySenses Senses = new(SightDistance: 10, SightDegrees: 120, Hearing: 1, GiveUpDistance: 20, AlertRadius: 8, GrudgeSeconds: 6);
    private static readonly Guid Hero = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ChaserBrain _brain = new(Enemies, Sounds);

    [Theory]
    [InlineData(AiMode.Idle)]
    [InlineData(AiMode.Patrol)]
    [InlineData(AiMode.Return)]
    public void Of_ACalmEnemy_HasNoIcon(AiMode mode) => Assert.Equal(Awareness.None, Awareness.Of(new AiMemory(mode, Seconds: 1), Enemies));

    [Fact]
    public void Of_AnEnemyThatHearsANoise_FillsWhileItListensAndGoesToLook_WithoutGettingFull()
    {
        // Sente un rumore alle spalle, dietro l'angolo: si gira e ascolta, poi va a vedere; nessuno da vedere.
        var memory = AiMemory.Start;
        var heard = _brain.Decide(new AiPerception([], [new HeardNoise(new Vector3(0, 0, 6), 10, IsBehindWall: false)], 0.1), Me(memory));
        memory = heard.Memory;
        var fills = new List<double> { Awareness.Of(memory, Enemies).Fill };
        Assert.Equal(AwarenessSign.Noticing, Awareness.Of(memory, Enemies).Sign);
        for (var step = 0; step < 20 && memory.Mode is AiMode.Alert or AiMode.Investigate; step++)
        {
            memory = _brain.Decide(new AiPerception([], [], 0.1), Me(memory, at: Vector3.Zero)).Memory;
            var icon = Awareness.Of(memory, Enemies);
            if (memory.Mode is AiMode.Alert or AiMode.Investigate)
            {
                Assert.Equal(AwarenessSign.Noticing, icon.Sign);
                fills.Add(icon.Fill);
            }
        }

        Assert.True(fills.Zip(fills.Skip(1)).All(pair => pair.Second > pair.First), $"non cresce: {string.Join(", ", fills)}");
        Assert.InRange(fills[^1], Icon.AlertFill, Icon.InvestigateFill);
    }

    [Fact]
    public void Of_AnAlertJustBegun_IsEmpty_AndAtItsEndHasTheAlertFill()
    {
        Assert.Equal(new Awareness(AwarenessSign.Noticing, 0), Awareness.Of(new AiMemory(AiMode.Alert, Seconds: Enemies.AlertSeconds), Enemies));
        Assert.Equal(Icon.AlertFill / 2, Awareness.Of(new AiMemory(AiMode.Alert, Seconds: Enemies.AlertSeconds / 2), Enemies).Fill, 6);
        Assert.Equal(Icon.AlertFill, Awareness.Of(new AiMemory(AiMode.Investigate, Seconds: Enemies.SearchSeconds), Enemies).Fill, 6);
        Assert.Equal(Icon.InvestigateFill, Awareness.Of(new AiMemory(AiMode.Investigate, Seconds: 0), Enemies).Fill, 6);
    }

    [Fact]
    public void Of_AnEnemyThatSeesUs_IsFullWithTheAlarm()
    {
        var spotted = _brain.Decide(new AiPerception([new SensedPlayer(Hero, new Vector3(0, 0, -6), IsInClearView: true)], [], 0.1), Me(AiMemory.Start));

        Assert.Equal(new Awareness(AwarenessSign.Alarmed, 1), Awareness.Of(spotted.Memory, Enemies));
    }

    [Fact]
    public void Of_AnEnemyThatLostUs_EmptiesWhileItSearches_ThenHasNoIcon()
    {
        var search = new AiMemory(AiMode.Search, Seconds: Enemies.SearchSeconds);
        Assert.Equal(new Awareness(AwarenessSign.Searching, 1), Awareness.Of(search, Enemies));
        Assert.Equal(new Awareness(AwarenessSign.Searching, 0.25), Awareness.Of(search with { Seconds = 1 }, Enemies));

        var memory = search with { Seconds = 0.05 };
        memory = _brain.Decide(new AiPerception([], [], 0.1), Me(memory, at: new Vector3(5, 0, 0))).Memory;

        Assert.Equal(AiMode.Return, memory.Mode);
        Assert.Equal(Awareness.None, Awareness.Of(memory, Enemies));
    }

    [Theory]
    [InlineData(AwarenessSign.Noticing, 19.9, true)]
    [InlineData(AwarenessSign.Alarmed, 20.1, false)]
    [InlineData(AwarenessSign.None, 2, false)]
    public void IsShownAt_OnlyAnIconWithinTheDistance(AwarenessSign sign, double distance, bool shown) =>
        Assert.Equal(shown, new Awareness(sign, 0.5).IsShownAt(distance, Icon));

    [Theory]
    [InlineData(AwarenessSign.None, 0)]
    [InlineData(AwarenessSign.Noticing, 0.37)]
    [InlineData(AwarenessSign.Alarmed, 1)]
    [InlineData(AwarenessSign.Searching, 0.81)]
    public void Pack_TravelsInAByte_WithTheSignAndTheFillTo64Steps(AwarenessSign sign, double fill)
    {
        var back = Awareness.Unpack(new Awareness(sign, fill).Pack());

        Assert.Equal(sign, back.Sign);
        Assert.Equal(fill, back.Fill, 1.0 / 63);
    }

    private static EnemySelf Me(AiMemory memory, Vector3? at = null) => new(at ?? Vector3.Zero, 0, Vector3.Zero, [], Senses, AttackRange: 1.7, memory);
}
