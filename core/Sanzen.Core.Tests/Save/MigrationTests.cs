using System.Text.Json.Nodes;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;

namespace Sanzen.Core.Tests.Save;

/// <summary>T-008: le versioni dello schema e le migrazioni, su un documento di prova alla versione 3.</summary>
public sealed class MigrationTests
{
    private const string Unreadable = "test_unreadable";
    private const string Newer = "test_newer";

    private sealed record TestDocument(int SchemaVersion, string Title, int Pages);

    /// <summary>v1 → v2: <c>name</c> diventa <c>title</c>.</summary>
    private sealed class RenameNameToTitle(List<int> applied) : IMigration
    {
        public int From => 1;

        public void Apply(JsonObject root)
        {
            applied.Add(From);
            var name = root["name"]!.DeepClone();
            root.Remove("name");
            root["title"] = name;
        }
    }

    /// <summary>v2 → v3: arriva <c>pages</c>, col suo default.</summary>
    private sealed class AddPages(List<int> applied) : IMigration
    {
        public int From => 2;

        public void Apply(JsonObject root)
        {
            applied.Add(From);
            root["pages"] = 0;
        }
    }

    private static MigrationChain Chain(List<int> applied) => new(3, [new AddPages(applied), new RenameNameToTitle(applied)]);

    [Fact]
    public void AnOlderDocumentPassesEveryStepInOrder()
    {
        var applied = new List<int>();

        var read = VersionedJson.Read<TestDocument>("""{ "schemaVersion": 1, "name": "Valle" }""", Chain(applied), Unreadable, Newer);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(new TestDocument(3, "Valle", 0), read.Value);
        Assert.Equal([1, 2], applied);
    }

    [Fact]
    public void AMiddleVersionStartsFromItsStep()
    {
        var applied = new List<int>();

        var read = VersionedJson.Read<TestDocument>("""{ "schemaVersion": 2, "title": "Valle" }""", Chain(applied), Unreadable, Newer);

        Assert.Equal(new TestDocument(3, "Valle", 0), read.Value);
        Assert.Equal([2], applied);
    }

    [Fact]
    public void TheCurrentVersionIsReadWithoutMigrations()
    {
        var applied = new List<int>();

        var read = VersionedJson.Read<TestDocument>("""{ "schemaVersion": 3, "title": "Valle", "pages": 9 }""", Chain(applied), Unreadable, Newer);

        Assert.Equal(new TestDocument(3, "Valle", 9), read.Value);
        Assert.Empty(applied);
    }

    [Fact]
    public void ANewerVersionIsRefused()
    {
        var read = VersionedJson.Read<TestDocument>("""{ "schemaVersion": 4, "title": "Valle", "pages": 9, "cover": "red" }""", Chain([]), Unreadable, Newer);

        Assert.Equal(Newer, Assert.Single(read.Errors).Code);
    }

    [Fact]
    public void AMigrationThatFailsOnADamagedDocumentGivesUnreadable()
    {
        var read = VersionedJson.Read<TestDocument>("""{ "schemaVersion": 1, "title": "senza name" }""", Chain([]), Unreadable, Newer);

        Assert.Equal(Unreadable, Assert.Single(read.Errors).Code);
    }

    [Fact]
    public void AChainWithAGapOrADuplicateIsADefect()
    {
        Assert.Throws<ArgumentException>(() => new MigrationChain(3, [new RenameNameToTitle([])]));
        Assert.Throws<ArgumentException>(() => new MigrationChain(2, [new RenameNameToTitle([]), new RenameNameToTitle([])]));
        Assert.Throws<ArgumentException>(() => new MigrationChain(2, [new AddPages([])]));
    }

    [Fact]
    public void TheGameChainsCoverEveryStep()
    {
        Assert.Equal(CampaignSchema.CurrentVersion, CampaignMigrations.Chain.CurrentVersion);
        Assert.Equal(SettingsSchema.CurrentVersion, SettingsMigrations.Chain.CurrentVersion);
    }
}
