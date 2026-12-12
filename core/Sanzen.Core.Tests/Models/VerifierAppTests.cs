using System.Text;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;
using Sanzen.VerificaModelli;

namespace Sanzen.Core.Tests.Models;

/// <summary>Il programma <c>strumenti/verifica_modelli</c> sui file veri: uscita, codice e <c>--correggi</c> (T-063).</summary>
public sealed class VerifierAppTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("sanzen-verifica-");
    private readonly string _folder;

    public VerifierAppTests()
    {
        _folder = _root.CreateSubdirectory("modelli").FullName;
        foreach (var name in new[] { "base.bbmodel", "base.png", "tavolozza.json" })
        {
            File.Copy(Path.Combine(RepositoryPaths.Models, name), InFolder(name));
        }
    }

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void Run_GoodFolder_ExitsWithZero() => Assert.Equal((0, 1), (Run(out var lines), lines.Length));

    [Fact]
    public void Run_Problem_IsALineWithTheFileAndExitsWithOne()
    {
        File.Copy(InFolder("base.png"), InFolder("orfano.png"));

        Assert.Equal(1, Run(out var lines));
        Assert.StartsWith("orfano.png: file: ", lines[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Run_OnlyTheGivenFile_AlsoOutsideTheModelsFolder()
    {
        File.Copy(InFolder("base.png"), InFolder("orfano.png"));
        var elsewhere = _root.CreateSubdirectory("altrove").FullName;
        File.Copy(InFolder("base.bbmodel"), Path.Combine(elsewhere, "goblin.bbmodel"));

        Assert.Equal(0, Run(out _, InFolder("base.bbmodel")));
        Assert.Equal(1, Run(out var lines, Path.Combine(elsewhere, "goblin.bbmodel")));
        Assert.StartsWith("goblin.bbmodel: base.png: ", lines[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Run_MissingFileOrUnknownOption_IsNotAPass()
    {
        Assert.Equal(1, Run(out _, InFolder("manca.bbmodel")));
        Assert.Equal(VerifierApp.BadUsage, Run(out _, "--corregi"));
    }

    [Fact]
    public void Run_Correct_RewritesTheModelLeavesThePngAndThenPasses()
    {
        var text = File.ReadAllText(InFolder("base.bbmodel"));
        File.WriteAllText(InFolder("base.bbmodel"), text.Replace("\n", "", StringComparison.Ordinal).Replace("\t", "", StringComparison.Ordinal));
        var png = File.ReadAllBytes(InFolder("base.png"));
        Assert.Equal(1, Run(out _));

        Assert.Equal(0, Run(out var lines, "--correggi"));

        Assert.Equal("base.bbmodel: corretto", lines[0]);
        Assert.Equal(text, File.ReadAllText(InFolder("base.bbmodel")));
        Assert.Equal(png, File.ReadAllBytes(InFolder("base.png")));
        Assert.Equal(0, Run(out lines, "--correggi"));
        Assert.Single(lines);
    }

    [Fact]
    public void Run_CorrectOnAFileThatIsNotUtf8_LeavesItAsItWas()
    {
        var latin = Encoding.Latin1.GetBytes(File.ReadAllText(InFolder("base.bbmodel")).Replace("claude-code", "perché", StringComparison.Ordinal));
        File.WriteAllBytes(InFolder("base.bbmodel"), latin);

        Assert.Equal(1, Run(out var lines, "--correggi"));

        Assert.StartsWith("base.bbmodel: file: ", lines[0], StringComparison.Ordinal);
        Assert.Equal(latin, File.ReadAllBytes(InFolder("base.bbmodel")));
    }

    [Fact]
    public void Run_CorrectThatCannotReplaceTheFile_LeavesTheOriginalAndNoTemporary()
    {
        var text = File.ReadAllText(InFolder("base.bbmodel")).Replace("\t", "", StringComparison.Ordinal);
        File.WriteAllText(InFolder("base.bbmodel"), text);
        var files = Directory.GetFiles(_folder);

        // Un programma che tiene aperto il file lo lascia scrivere, ma non sostituire.
        using (File.Open(InFolder("base.bbmodel"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            Assert.Equal(VerifierApp.BadUsage, Run(out var lines, "--correggi"));
            Assert.StartsWith("verifica_modelli: base.bbmodel: ", Assert.Single(lines), StringComparison.Ordinal);
        }

        Assert.Equal(text, File.ReadAllText(InFolder("base.bbmodel")));
        Assert.Equal(files, Directory.GetFiles(_folder));
    }

    [Fact]
    public void Replace_WriteThatStopsHalfway_LeavesTheOriginalAndNoTemporary()
    {
        var path = InFolder("base.bbmodel");
        var before = File.ReadAllBytes(path);
        var files = Directory.GetFiles(_folder);

        Assert.Throws<IOException>(() => AtomicFile.Replace(path, [1, 2, 3, 4], (target, content) =>
        {
            File.WriteAllBytes(target, content[..2]);
            throw new IOException("disco pieno");
        }));

        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Equal(files, Directory.GetFiles(_folder));
    }

    private string InFolder(string name) => Path.Combine(_folder, name);

    private int Run(out string[] lines, params string[] arguments)
    {
        var output = new StringWriter();
        var code = VerifierApp.Run(arguments, _folder, output);
        lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        return code;
    }
}
