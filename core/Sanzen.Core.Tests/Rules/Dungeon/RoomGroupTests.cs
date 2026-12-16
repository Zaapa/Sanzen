using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-39: il gruppo di stanze si legge da gruppo.json e dai .livello della sua cartella; un gruppo con cui non si compone un piano lo dice.
public class RoomGroupTests
{
    [Fact]
    public void Read_TakesTheRulesFromTheFile_AndTheExitsAndPointsFromTheLevel()
    {
        var group = SampleRooms.Group;

        var passage = group.Get("passaggio");
        Assert.Equal(RoomRole.Passage, passage.Role);
        Assert.Equal([RoomRole.Entrance], passage.Apart);
        Assert.Equal(SampleRooms.Shapes["sala_grande"], group.Get("sala_grande").Shape);
        Assert.Equal(3, group.Get("sala_grande").Variants);
        Assert.False(group.Get("enigma").Fight);
        Assert.Equal(12, group.Pieces.Count);
        Assert.Empty(group.Problems(SampleRooms.Parameters));
    }

    [Fact]
    public void Read_APieceWithoutItsLevel_IsAnError()
    {
        var result = RoomGroup.Read("gruppo_prova", SampleRooms.GroupJson, name => name == "tesoro" ? null : SampleRooms.Shapes[name], SampleRooms.Parameters);

        Assert.Contains(result.Errors, error => error.Code == DungeonErrorCodes.UnknownRoom && error.Detail.Contains("tesoro.livello", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_AnUnknownField_IsAnError()
    {
        var result = RoomGroup.Read("gruppo_prova", """{ "entries": [ { "id": "ingresso", "role": "entrance", "neighbors": [], "porte": 2 } ] }""", _ => null, SampleRooms.Parameters);

        Assert.Equal(DungeonErrorCodes.InvalidGroup, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void AGroupWithoutBossOrCalmRooms_CannotComposeAFloor()
    {
        var pieces = SampleRooms.Group.Pieces.Where(piece => piece.Role != RoomRole.Boss && !(piece.Role == RoomRole.Room && !piece.Fight));

        var problems = new RoomGroup("gruppo_prova", pieces).Problems(SampleRooms.Parameters);

        Assert.Contains(problems, error => error.Detail.Contains("Boss", StringComparison.Ordinal));
        Assert.Contains(problems, error => error.Detail.Contains("senza combattimento", StringComparison.Ordinal));
    }

    [Fact]
    public void RoomsWithTwoExitsOnly_WhenTheParametersForceADeviation_AreAProblemBeforeComposing()
    {
        // Con 8 stanze e al più 6 sul percorso, almeno una deviazione: una stanza del percorso ne vuole 3 di uscite.
        var pieces = SampleRooms.Group.Pieces.Select(piece => piece.Role == RoomRole.Room
            ? piece with { Shape = piece.Shape with { Exits = [RoomSide.North, RoomSide.South] } }
            : piece);
        var group = new RoomGroup("gruppo_prova", pieces);

        var problems = group.Problems(SampleRooms.Parameters);
        var composed = new RoomGraphComposer(SampleRooms.Parameters).Compose(new FloorSeed(1, 1), SampleRooms.Biome, [group]);

        Assert.Contains(problems, error => error.Code == DungeonErrorCodes.InvalidPiece && error.Detail.Contains("deviazion", StringComparison.Ordinal));
        Assert.DoesNotContain(composed.Errors, error => error.Code == DungeonErrorCodes.NoLayout);
        Assert.Empty(group.Problems(SampleRooms.Parameters with { Rooms = 6, DeviationsMin = 0, DeviationsMax = 0 }));
    }

    [Fact]
    public void TwoPartsThatCannotBeJoined_AreAProblemBeforeComposing()
    {
        // Il premio confina solo con le stanze, che vogliono solo corridoi: né confine diretto né corridoio per tutti e due.
        var pieces = SampleRooms.Group.Pieces.Select(piece => piece.Role == RoomRole.Reward ? piece with { Neighbors = [RoomRole.Room] } : piece);
        var group = new RoomGroup("gruppo_prova", pieces);

        var problems = group.Problems(SampleRooms.Parameters);

        Assert.Contains(problems, error => error.Code == DungeonErrorCodes.InvalidPiece && error.Detail.Contains("Room", StringComparison.Ordinal) && error.Detail.Contains("Reward", StringComparison.Ordinal));
        Assert.DoesNotContain(new RoomGraphComposer(SampleRooms.Parameters).Compose(new FloorSeed(1, 1), SampleRooms.Biome, [group]).Errors, error => error.Code == DungeonErrorCodes.NoLayout);
    }

    [Fact]
    public void TheNarrowGroup_CanCompose() => Assert.Empty(SampleRooms.Narrow.Problems(SampleRooms.Parameters));
}
