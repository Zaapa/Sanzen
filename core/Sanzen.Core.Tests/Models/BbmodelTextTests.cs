using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>La forma canonica dei <c>.bbmodel</c> e <c>--correggi</c> (ARCHITETTURA §7.4, A-31; T-063).</summary>
public sealed class BbmodelTextTests
{
    // BLOCKBENCH.md §9, «JSON»: i campi che solo uno dei due programmi scrive, e che la correzione lascia.
    private static readonly string[] OnlyTheServer = ["ai_used", "ai_agents", "rescale", "light_emission", "animations"];
    private static readonly string[] OnlyTheDesktop = ["export", "scope", "multi_file_ruleset"];

    [Fact]
    public void Format_PutsOneEntryPerLineKeysInOrderAndNumbersAsWritten()
    {
        var text = BbmodelText.Format("""{ "b": [1.50, -0, 1e3], "a": { "z": {}, "Z": [], "è": "perché \u00e8 \"così\"" } , "c": null }""");

        Assert.Equal(
            "{\n\t\"a\": {\n\t\t\"Z\": [],\n\t\t\"z\": {},\n\t\t\"è\": \"perché \\u00e8 \\\"così\\\"\"\n\t},\n"
            + "\t\"b\": [\n\t\t1.50,\n\t\t-0,\n\t\t1e3\n\t],\n\t\"c\": null\n}",
            text);
        Assert.Equal(text, BbmodelText.Format(text));
    }

    [Fact]
    public void Correct_ServerAndDesktopSaves_BecomeTheSameText()
    {
        string server = Sample("salvato_server.bbmodel"), desktop = Sample("salvato_desktop.bbmodel");
        Assert.NotEqual(BbmodelText.Format(server), BbmodelText.Format(desktop));

        string fromServer = Correct(server), fromDesktop = Correct(desktop);

        Assert.All(OnlyTheServer, field => Assert.DoesNotContain($"\"{field}\":", fromDesktop, StringComparison.Ordinal));
        Assert.All(OnlyTheDesktop, field => Assert.DoesNotContain($"\"{field}\":", fromServer, StringComparison.Ordinal));
        Assert.Equal(Without(fromServer, OnlyTheServer), Without(fromDesktop, OnlyTheDesktop));
        Assert.Equal(fromServer, Correct(fromServer));
        Assert.Equal(fromDesktop, Correct(fromDesktop));
    }

    [Fact]
    public void Correct_RemovesWhatMustNotEnterAndNothingElse()
    {
        var sample = ModelSample.Valid();
        var expected = BbmodelText.Format(sample.ToString());
        sample.Texture["source"] = "data:image/png;base64,AAAA";
        sample.Texture["relative_path"] = "..\\altro/campione.png";
        sample.Root["groups"]![0]!["_static"] = new JsonObject();
        sample.Root["groups"]![0]!["children"] = new JsonArray("u1");
        sample.Root["groups"]![0]!["selected"] = true;
        sample.Root["groups"]![0]!["isOpen"] = true;
        sample.Outliner[0]!["isOpen"] = true;

        var corrected = JsonNode.Parse(Correct(sample.ToString()))!;

        Assert.False(corrected["textures"]![0]!.AsObject().ContainsKey("path"));
        corrected["textures"]![0]!["path"] = "";
        Assert.Equal(expected, BbmodelText.Format(corrected.ToJsonString()));
    }

    [Fact]
    public void Correct_LeavesGeometryNamesAndUuidsAlone()
    {
        var text = Sample("salvato_desktop.bbmodel");

        var before = BlockModelReader.Read("a.bbmodel", text).Value;
        var after = BlockModelReader.Read("a.bbmodel", Correct(text)).Value;

        Assert.Equal(before.Bones, after.Bones);
        Assert.Equal(before.Locators, after.Locators);
        Assert.Equal(before.Cubes.Select(cube => (cube.Name, cube.From, cube.To, cube.Origin, cube.Rotation)), after.Cubes.Select(cube => (cube.Name, cube.From, cube.To, cube.Origin, cube.Rotation)));
        Assert.Equal(before.Cubes.SelectMany(cube => cube.Faces), after.Cubes.SelectMany(cube => cube.Faces));
        Assert.All(
            JsonNode.Parse(text)!["elements"]!.AsArray(),
            element => Assert.Contains(element!["uuid"]!.GetValue<string>(), Correct(text), StringComparison.Ordinal));
    }

    [Fact]
    public void Correct_BrokenJson_IsAnError()
    {
        Assert.False(BbmodelText.Correct("rotto.bbmodel", "{ \"meta\": ").IsSuccess);
    }

    [Theory]
    [InlineData("""{ "name": "\ud800" }""")]
    [InlineData("""{ "\ud800": 1 }""")]
    public void Correct_UnpairedSurrogate_IsAnError(string text)
    {
        Assert.IsType<ModelError>(Assert.Single(BbmodelText.Correct("rotto.bbmodel", text).Errors));
    }

    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Models", "Campioni", name));

    private static string Correct(string text) => BbmodelText.Correct("campione.bbmodel", text).Value;

    private static string Without(string text, string[] fields)
    {
        var root = JsonNode.Parse(text)!;
        Remove(root);
        return BbmodelText.Format(root.ToJsonString());

        void Remove(JsonNode? node)
        {
            if (node is JsonObject fieldsOf)
            {
                foreach (var field in fields)
                {
                    fieldsOf.Remove(field);
                }

                foreach (var (_, child) in fieldsOf)
                {
                    Remove(child);
                }
            }
            else if (node is JsonArray items)
            {
                foreach (var item in items)
                {
                    Remove(item);
                }
            }
        }
    }
}
