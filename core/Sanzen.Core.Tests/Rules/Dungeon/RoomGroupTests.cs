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
        Assert.Empty(group.Problems());
    }

    [Fact]
    public void Read_APieceWithoutItsLevel_IsAnError()
    {
        var result = RoomGroup.Read("gruppo_prova", SampleRooms.GroupJson, name => name == "tesoro" ? null : SampleRooms.Shapes[name]);

        Assert.Contains(result.Errors, error => error.Code == DungeonErrorCodes.UnknownRoom && error.Detail.Contains("tesoro.livello", StringComparison.Ordinal));
    }

    [Fact]
    public void Read_AnUnknownField_IsAnError()
    {
        var result = RoomGroup.Read("gruppo_prova", """{ "entries": [ { "id": "ingresso", "role": "entrance", "neighbors": [], "porte": 2 } ] }""", _ => null);

        Assert.Equal(DungeonErrorCodes.InvalidGroup, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void AGroupWithoutBossOrCalmRooms_CannotComposeAFloor()
    {
        var pieces = SampleRooms.Group.Pieces.Where(piece => piece.Role != RoomRole.Boss && !(piece.Role == RoomRole.Room && !piece.Fight));

        var problems = new RoomGroup("gruppo_prova", pieces).Problems();

        Assert.Contains(problems, error => error.Detail.Contains("Boss", StringComparison.Ordinal));
        Assert.Contains(problems, error => error.Detail.Contains("senza combattimento", StringComparison.Ordinal));
    }
}
