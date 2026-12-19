using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Sim;

// SNZ-351 (ND-09, D-98): l'albero della classe si apre fuori dal dungeon, alla gilda; in un piano del dungeon no. I luoghi sono quelli dei dati veri.
public class ClassTreeAccessTests
{
    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    [Theory]
    [InlineData("primo_dungeon/piano_1")]
    [InlineData("primo_dungeon/piano_3")]
    public void InAFloorOfTheDungeon_TheTreeDoesNotOpen(string floor) => Assert.False(ClassTreeAccess.Opens(Real.Value, floor));

    [Theory]
    [InlineData("citta")]
    [InlineData("campo_base")]
    public void OutsideTheDungeon_TheTreeOpens(string place) => Assert.True(ClassTreeAccess.Opens(Real.Value, place));
}
