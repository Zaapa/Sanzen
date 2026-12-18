using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

/// <summary>
/// L'albero della classe nei dati (SNZ-345, RF-139): <c>tree</c> in <c>classi.json</c>, nodi con costo, prerequisiti ed effetto. La
/// validazione all'avvio dice prerequisiti che non esistono, cicli e costi non positivi, col file, la classe, il campo e il nodo.
/// </summary>
public class ClassTreeDefinitionTests
{
    private const string Abilities = """{ "entries": [ { "id": "x_strike", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "effects": [ { "type": "heal", "amount": 1 } ] } ] }""";

    private const string Modifier = """{ "type": "modifier", "stat": "max_health", "kind": "add", "value": 10 }""";

    [Fact]
    public void ATree_IsReadWithCostsPrerequisitesAndTheThreeEffects()
    {
        var db = Load($$"""
            { "entries": [
              { "id": "x_class", "tree": [
                { "id": "x_tough", "cost": 1, "effect": {{Modifier}} },
                { "id": "x_strike_node", "cost": 2, "requires": ["x_tough"], "effect": { "type": "ability", "ability": "x_strike" } },
                { "id": "x_sub_node", "cost": 3, "requires": ["x_tough", "x_strike_node"], "effect": { "type": "subclass", "class": "x_sub" } } ] },
              { "id": "x_sub" } ] }
            """);

        var tree = db.Classes.Get(new ClassId("x_class")).Tree;

        Assert.Equal(["x_tough", "x_strike_node", "x_sub_node"], tree.Select(node => node.Id.Value));
        Assert.Equal([1, 2, 3], tree.Select(node => node.Cost));
        Assert.Equal([new ClassNodeId("x_tough"), new ClassNodeId("x_strike_node")], tree[2].Requires);
        Assert.IsType<ModifierNodeEffectDef>(tree[0].Effect);
        Assert.Equal(new AbilityId("x_strike"), Assert.IsType<AbilityNodeEffectDef>(tree[1].Effect).Ability);
        Assert.Equal(new ClassId("x_sub"), Assert.IsType<SubclassNodeEffectDef>(tree[2].Effect).Class);
        Assert.Empty(db.Classes.Get(new ClassId("x_sub")).Tree);
    }

    [Theory]
    [InlineData("""[ { "id": "x_a", "cost": 1, "requires": ["x_nowhere"], "effect": EFFECT } ]""", "tree[0].requires[0]", ContentErrorCodes.UnknownReference, "x_a")]
    [InlineData("""[ { "id": "x_a", "cost": 0, "effect": EFFECT } ]""", "tree[0].cost", ContentErrorCodes.OutOfRange, "x_a")]
    [InlineData("""[ { "id": "x_a", "cost": -2, "effect": EFFECT } ]""", "tree[0].cost", ContentErrorCodes.OutOfRange, "x_a")]
    [InlineData("""[ { "id": "x_a", "cost": 1, "effect": EFFECT }, { "id": "x_a", "cost": 1, "effect": EFFECT } ]""", "tree[1].id", ContentErrorCodes.DuplicateId, "x_a")]
    [InlineData("""[ { "id": "X-A", "cost": 1, "effect": EFFECT } ]""", "tree[0].id", ContentErrorCodes.InvalidId, "X-A")]
    [InlineData("""[ { "id": "x_a", "cost": 1, "requires": ["x_a"], "effect": EFFECT } ]""", "tree[0].requires", ContentErrorCodes.Cycle, "x_a")]
    [InlineData("""[ { "id": "x_a", "cost": 1, "effect": { "type": "ability", "ability": "x_nowhere" } } ]""", "tree[0].effect.ability", ContentErrorCodes.UnknownReference, "x_nowhere")]
    [InlineData("""[ { "id": "x_a", "cost": 1, "effect": { "type": "subclass", "class": "x_nowhere" } } ]""", "tree[0].effect.class", ContentErrorCodes.UnknownReference, "x_nowhere")]
    [InlineData("""[ { "id": "x_a", "cost": 1, "effect": { "type": "subclass", "class": "x_class" } } ]""", "tree[0].effect.class", ContentErrorCodes.InvalidValue, "x_class")]
    public void AWrongNode_IsAnErrorNamingFileClassFieldAndNode(string tree, string field, string code, string named)
    {
        var errors = LoadErrors($$"""{ "entries": [ { "id": "x_class", "tree": {{tree.Replace("EFFECT", Modifier, StringComparison.Ordinal)}} } ] }""");

        var error = Assert.Single(errors);
        Assert.Equal(("classi.json", "x_class", field, code), (error.File, error.EntryId, error.Field, error.Code));
        Assert.Contains(named, error.Detail, StringComparison.Ordinal);
    }

    // SNZ-345, D5 di SNZ-346: una sottoclasse nomina la sua classe madre, che esiste, non è lei e non torna a lei.
    [Fact]
    public void TheParentClass_IsRead()
    {
        var db = Load("""{ "entries": [ { "id": "x_class" }, { "id": "x_sub", "parent": "x_class" } ] }""");

        Assert.Equal(new ClassId("x_class"), db.Classes.Get(new ClassId("x_sub")).Parent);
        Assert.Null(db.Classes.Get(new ClassId("x_class")).Parent);
    }

    [Theory]
    [InlineData("""{ "id": "x_sub", "parent": "x_nowhere" }""", "x_sub", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "x_sub", "parent": "x_sub" }""", "x_sub", ContentErrorCodes.Cycle)]
    [InlineData("""{ "id": "x_sub", "parent": "x_other" }, { "id": "x_other", "parent": "x_sub" }""", "x_sub", ContentErrorCodes.Cycle)]
    public void AWrongParent_IsAnError(string classes, string entry, string code)
    {
        var errors = LoadErrors($$"""{ "entries": [ {{classes}} ] }""");

        Assert.Contains(errors, error => (error.File, error.EntryId, error.Field, error.Code) == ("classi.json", entry, "parent", code));
    }

    [Fact]
    public void ACycle_IsToldOnce_WithTheWholeLoop()
    {
        var errors = LoadErrors($$"""
            { "entries": [ { "id": "x_class", "tree": [
              { "id": "x_root", "cost": 1, "effect": {{Modifier}} },
              { "id": "x_a", "cost": 1, "requires": ["x_root", "x_c"], "effect": {{Modifier}} },
              { "id": "x_b", "cost": 1, "requires": ["x_a"], "effect": {{Modifier}} },
              { "id": "x_c", "cost": 1, "requires": ["x_b"], "effect": {{Modifier}} } ] } ] }
            """);

        var error = Assert.Single(errors);
        Assert.Equal(("tree[1].requires", ContentErrorCodes.Cycle), (error.Field, error.Code));
        Assert.Equal("nodo 'x_a': x_a → x_c → x_b → x_a", error.Detail);
    }

    [Fact]
    public void AnEffectOfAnUnknownType_IsAnError()
    {
        var errors = LoadErrors("""{ "entries": [ { "id": "x_class", "tree": [ { "id": "x_a", "cost": 1, "effect": { "type": "teleport" } } ] } ] }""");

        Assert.Equal("classi.json", Assert.Single(errors).File);
    }

    // E-1: un nodo di prova aggiunto ai dati del gioco, coi suoi testi, c'è senza toccare il codice: si legge, ha le sue chiavi di testo e si
    // sblocca coi punti.
    [Fact]
    public void ANodeAddedToTheGameData_WithItsTexts_WorksWithoutTouchingTheCode()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var classes = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "classi.json"));
        var anchor = "\"tree\": [";
        Assert.Contains(anchor, classes, StringComparison.Ordinal);
        var index = classes.IndexOf(anchor, StringComparison.Ordinal) + anchor.Length;
        data.Write("classi.json", classes.Insert(index, $$""" { "id": "x_probe", "cost": 1, "effect": {{Modifier}} },"""));
        var db = ContentLoader.Load(data.Source);
        Assert.True(db.IsSuccess, string.Join("\n", db.Errors));
        var owner = db.Value.Classes.All.First(characterClass => characterClass.NodeOf(new ClassNodeId("x_probe")) is not null);
        var texts = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))
            + $"class.{owner.Id.Value}.node.x_probe.name,Prova,Probe\nclass.{owner.Id.Value}.node.x_probe.desc,Prova,Probe\n";
        var table = TranslationTable.Parse(texts);
        Assert.True(table.IsSuccess, string.Join("\n", table.Errors));

        Assert.Empty(TranslationCheck.MissingContentTexts(table.Value, db.Value));
        Assert.Contains(ContentTextKeys.ClassNodeNameKey(owner.Id.Value, "x_probe"), ContentTextKeys.For(db.Value).Select(key => key.Key));
        var unlocked = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, owner.Id, 1), owner, new ClassNodeId("x_probe"));
        Assert.True(unlocked.IsSuccess, string.Join("; ", unlocked.Errors));
    }

    // Gli alberi di prova delle due classi base si leggono senza errori e ogni nodo ha i suoi testi.
    [Fact]
    public void TheGameData_HasATreeForEveryBaseClass_WithItsTexts()
    {
        var db = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(db.IsSuccess, string.Join("\n", db.Errors));
        var table = TranslationTable.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))).Value;

        Assert.All(db.Value.Classes.All, characterClass => Assert.NotEmpty(characterClass.Tree));
        Assert.Empty(TranslationCheck.MissingContentTexts(table, db.Value));
    }

    private static Sanzen.Core.Data.Registries.ContentDb Load(string classes)
    {
        var result = Read(classes);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static IReadOnlyList<ContentError> LoadErrors(string classes)
    {
        var result = Read(classes);
        Assert.False(result.IsSuccess);
        return result.Errors.Cast<ContentError>().ToList();
    }

    private static Sanzen.Core.Common.Result<Sanzen.Core.Data.Registries.ContentDb> Read(string classes)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", Abilities)
            .Write("classi.json", classes);
        return ContentLoader.Load(data.Source);
    }
}
