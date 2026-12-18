using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.4 (M-3, W-5): i percorsi del manifesto.
public class UpdatePathsTests
{
    [Theory]
    [InlineData("Sanzen.exe")]
    [InlineData("Sanzen.pck")]
    [InlineData("data_Sanzen_windows_x86_64/Sanzen.dll")]
    [InlineData("a/b/c.txt")]
    [InlineData("CONSOLE.txt")]
    [InlineData("aggiornamento.txt")]
    [InlineData("data/precedente/x.txt")]
    [InlineData("COM10.txt")]
    public void Problem_OfAnAllowedPath_IsNone(string path)
    {
        Assert.Null(UpdatePaths.Problem(path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/Sanzen.exe")]
    [InlineData("a//b")]
    [InlineData("a/")]
    [InlineData("..")]
    [InlineData("../Sanzen.exe")]
    [InlineData("a/../b")]
    [InlineData(".")]
    [InlineData("a/./b")]
    [InlineData("a\\b")]
    [InlineData("C:/Windows/x.dll")]
    [InlineData("c:x")]
    [InlineData("Sanzen.exe:stream")]
    [InlineData("CON")]
    [InlineData("con.txt")]
    [InlineData("a/NUL")]
    [InlineData("Nul.tar.gz")]
    [InlineData("PRN")]
    [InlineData("aux.dll")]
    [InlineData("Com1.dll")]
    [InlineData("COM9")]
    [InlineData("lpt1")]
    [InlineData("LPT9.txt")]
    [InlineData("COM¹")]
    [InlineData("a./b")]
    [InlineData("a /b")]
    [InlineData("file.")]
    [InlineData("file ")]
    [InlineData("aggiornamento/x.dll")]
    [InlineData("Aggiornamento/x.dll")]
    [InlineData("precedente/Sanzen.exe")]
    [InlineData("PRECEDENTE")]
    [InlineData("Sanzen.console.exe")]
    [InlineData("sub/Sanzen.CONSOLE.EXE")]
    [InlineData("a?b")]
    [InlineData("a*b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    [InlineData("a\"b")]
    [InlineData("a\u0001b")]
    [InlineData("a\u007fb")]
    public void Problem_OfAForbiddenPath_IsSaid(string path)
    {
        Assert.NotNull(UpdatePaths.Problem(path));
    }

    [Fact]
    public void Check_AllowedPaths_HaveNoProblems()
    {
        Assert.Empty(UpdatePaths.Check(["Sanzen.exe", "Sanzen.pck", "data/a.dll", "data/b.dll"]));
    }

    [Fact]
    public void Check_TwoPathsEqualButForCase_AreAProblem()
    {
        var problem = Assert.Single(UpdatePaths.Check(["data/Lib.dll", "Sanzen.exe", "DATA/lib.dll"]));

        Assert.Contains("DATA/lib.dll", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Check_AFileThatIsAlsoAFolder_IsAProblem()
    {
        Assert.Single(UpdatePaths.Check(["data", "Data/lib.dll"]));
    }

    [Fact]
    public void Check_AForbiddenPath_IsNamed()
    {
        var problem = Assert.Single(UpdatePaths.Check(["Sanzen.exe", "../x.dll"]));

        Assert.Contains("../x.dll", problem, StringComparison.Ordinal);
    }
}
