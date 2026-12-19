using System.Numerics;
using System.Text.Json.Nodes;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Rules.Combat;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-348 (ND-05, D-90, RF-137): il personaggio non ha più livello né esperienza. Un nemico ucciso non cambia la crescita di nessuno; vita e
// danno vengono dalla classe della run, dai potenziamenti del suo albero e dall'equipaggiamento; un'abilità della classe che l'albero sblocca
// con un nodo si usa solo col nodo sbloccato (la prima abilità, senza nodo, c'è da subito); nei parametri non restano soglie né aumenti.
public class NoCharacterLevelTests
{
    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    private static readonly AbilityId Strike = new("x_strike");
    private static readonly AbilityId Leap = new("x_leap");
    private static readonly ClassNodeId LeapNode = new("x_leap_node");
    private static readonly ClassNodeId Tough = new("x_tough");

    // La classe di prova: due abilità nei posti, la seconda sbloccata da un nodo dell'albero; un nodo dà 20 di vita.
    private static readonly ClassDef Fighter = new(new ClassId("x_fighter"))
    {
        Abilities = [Strike, Leap],
        Tree =
        [
            new ClassNodeDef(LeapNode, 3, new AbilityNodeEffectDef(Leap)),
            new ClassNodeDef(Tough, 2, new ModifierNodeEffectDef(StatId.MaxHealth, ModifierKind.Add, 20)),
        ],
    };

    [Fact]
    public void AKill_ChangesNobodysProgress()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var content = ContentLoader.Load(data.Source);
        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var simulation = SimulationBuilder.CreateStandard(content.Value).Build();
        var progression = simulation.State.Progression;
        progression.Track(Aiko, CharacterProgress.Start);
        progression.MoveTo(Aiko, new CharacterPlace("region_valley", Vector3.Zero));

        simulation.Events.Publish(new EnemyKilled("region_valley", Vector3.Zero));

        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Aiko));
    }

    [Fact]
    public void LifeAndDamage_ComeFromTheClassTheTreeAndTheEquipment_WithAndWithoutANodeThatGivesLife()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 2), Fighter, Tough).Value;

        var without = PlayerCombatants.Create(Aiko, Fighter, new EquipmentBonus(6, 2), parameters);
        var with = PlayerCombatants.Create(Aiko, Fighter, new EquipmentBonus(6, 2), parameters, book);

        Assert.Equal(parameters.Player.MaxHealth, without.Health.Max);
        Assert.Equal(parameters.Player.MaxHealth + 20, with.Health.Max);
        Assert.Equal(parameters.Player.Damage + 6, with.Stats.Value(StatId.Damage));
        Assert.Equal(2, with.Stats.Value(StatId.DamageReduction));
    }

    [Fact]
    public void TheAbilityOfANode_IsInItsPlaceOnlyOnceTheNodeIsUnlocked_AndTheOtherFromTheStart()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var points = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 3);

        var fresh = PlayerCombatants.Create(Aiko, Fighter, EquipmentBonus.None, parameters, points);
        Assert.Equal(Strike, fresh.Abilities.InSlot(0));
        Assert.Null(fresh.Abilities.InSlot(1));
        Assert.DoesNotContain(Leap, fresh.Abilities.Abilities);

        PlayerCombatants.Refresh(fresh, EquipmentBonus.None, Fighter, ClassTrees.Unlock(points, Fighter, LeapNode).Value, abilitySlots: parameters.Combat.AbilitySlots);

        Assert.Equal(Strike, fresh.Abilities.InSlot(0));
        Assert.Equal(Leap, fresh.Abilities.InSlot(1));
    }

    // Con la configurazione della classe (SNZ-351): l'abilità che aspetta il suo nodo non si offre e non si sceglie, finché il nodo non c'è.
    [Fact]
    public void TheLoadout_OffersTheAbilityOfANode_OnlyOnceTheNodeIsUnlocked()
    {
        var slots = CombatTestContent.Content.Parameters.Combat.AbilitySlots;
        var points = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 3);
        var unlocked = ClassTrees.Unlock(points, Fighter, LeapNode).Value;

        Assert.Equal([Strike], ClassLoadouts.Available(points, Fighter));
        Assert.Null(ClassLoadouts.InSlot(points, Fighter, 1));
        Assert.Equal(ClassLoadoutErrorCodes.NotUnlocked, ClassLoadouts.Assign(points, Fighter, 0, Leap, slots).Errors[0].Code);
        Assert.Equal([Strike, Leap], ClassLoadouts.Available(unlocked, Fighter));
        Assert.Equal(Leap, ClassLoadouts.InSlot(unlocked, Fighter, 1));
    }

    [Fact]
    public void TheGameParameters_HaveNoThresholdsNorRaisesPerLevel()
    {
        var progression = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "parametri.json")))!["progression"]?.AsObject();

        var keys = progression?.Select(pair => pair.Key).ToList() ?? [];
        Assert.DoesNotContain("levelThresholds", keys);
        Assert.DoesNotContain("experiencePerKill", keys);
        Assert.DoesNotContain("maxHealthPerLevel", keys);
        Assert.DoesNotContain("damagePerLevel", keys);
    }
}
