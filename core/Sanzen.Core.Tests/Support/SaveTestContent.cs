using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// I contenuti che citano i salvataggi di prova: una razza (con la vita), una classe (con due abilità nei posti, SNZ-348, e il suo albero di tre nodi, SNZ-345: il primo sblocca la seconda abilità), un job, gli
/// oggetti, due strutture (SNZ-26), una ricetta (SNZ-275) e tre annunci della bacheca (SNZ-366), letti dal disco come nel gioco.
/// </summary>
public static class SaveTestContent
{
    public static ContentCatalog Catalog { get; } = new(
    [
        new ContentFile<ItemId, ItemDef>("oggetti.json"),
        new ContentFile<RaceId, TestRaceDef>("razze.json"),
        new ContentFile<AbilityId, AbilityDef>("abilita.json"),
        new ContentFile<ClassId, ClassDef>("classi.json"),
        new ContentFile<JobId, JobDef>("job.json"),
        new ContentFile<WearableId, WearableDef>("vestiti.json"),
        new ContentFile<DyeId, DyeDef>("tinte.json"),
        new ContentFile<EyesId, EyesDef>("occhi.json"),
        new ContentFile<StructureId, StructureDef>("strutture.json"),
        new ContentFile<PieceId, PieceDef>("pezzi.json"),
        new ContentFile<GatheringId, GatheringDef>("raccolta.json"),
        new ContentFile<RecipeId, RecipeDef>("ricette.json"),
        new ContentFile<QuestId, TestQuestDef>("quest.json"),
    ]);

    public static ContentDb Load(int humanMaxHealth = 100)
    {
        using var data = Data(humanMaxHealth);
        return ContentLoader.Load(data.Source, Catalog).Value;
    }

    /// <summary>I file di questi contenuti, da cambiare.</summary>
    public static TestDataDirectory Data(int humanMaxHealth = 100) =>
        new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_sword", "kind": "weapon", "slot": "weapon", "height": 2 }, { "id": "healing_herb", "kind": "resource", "maxStack": 20 }, { "id": "leather_armor", "kind": "armor", "slot": "chest", "width": 2, "height": 2 }, { "id": "iron_helmet", "kind": "armor", "slot": "head" }, { "id": "iron_boots", "kind": "armor", "slot": "feet" } ] }""")
            .Write("razze.json", $$"""{ "entries": [ { "id": "human", "maxHealth": {{humanMaxHealth}} } ] }""")
            .Write("abilita.json", """
                { "entries": [
                  { "id": "battle_cry", "targeting": { "shape": "self" }, "cooldownSeconds": 5, "effects": [ { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.5, "durationSeconds": 3 } ] },
                  { "id": "war_leap", "targeting": { "shape": "self" }, "cooldownSeconds": 5, "effects": [ { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.5, "durationSeconds": 3 } ] } ] }
                """)
            .Write("classi.json", """{ "entries": [ { "id": "warrior", "abilities": ["battle_cry", "war_leap"], "tree": [ { "id": "warrior_leap", "cost": 3, "effect": { "type": "ability", "ability": "war_leap" } }, { "id": "tough_skin", "cost": 1, "effect": { "type": "modifier", "stat": "max_health", "kind": "add", "value": 10 } }, { "id": "iron_will", "cost": 2, "requires": ["tough_skin"], "effect": { "type": "modifier", "stat": "damage", "kind": "add", "value": 1 } } ] } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "blacksmith" } ] }""")
            .Write("vestiti.json", """
                { "entries": [
                  { "id": "hair_short", "part": "hair", "model": "m", "dye": "hair_brown" }, { "id": "hair_long", "part": "hair", "model": "m", "dye": "hair_black" },
                  { "id": "shirt", "part": "top", "model": "m", "dye": "cloth_linen" }, { "id": "tunic", "part": "top", "model": "m", "dye": "cloth_red" },
                  { "id": "trousers", "part": "bottom", "model": "m", "dye": "cloth_blue" }, { "id": "shorts", "part": "bottom", "model": "m", "dye": "cloth_red" },
                  { "id": "low_shoes", "part": "shoes", "model": "m", "dye": "cloth_linen" },
                  { "id": "beard_none", "part": "beard", "model": null, "dye": "hair_brown" }, { "id": "beard_full", "part": "beard", "model": "m", "dye": "hair_brown" } ] }
                """)
            .Write("strutture.json", """
                { "entries": [
                  { "id": "test_forge", "job": "blacksmith", "cost": [ { "itemId": "healing_herb", "quantity": 1 } ], "visual": "test_forge", "store": { "width": 3, "height": 2 }, "categories": [ "armor" ] },
                  { "id": "test_lab", "job": "blacksmith", "cost": [ { "itemId": "healing_herb", "quantity": 2 } ], "visual": "test_lab" } ] }
                """)
            .Write("ricette.json", """{ "entries": [ { "id": "test_helmet", "structureId": "test_forge", "job": "blacksmith", "category": "armor", "ingredients": [ { "itemId": "healing_herb", "quantity": 1 } ], "product": { "itemId": "iron_helmet", "quantity": 1 } } ] }""")
            .Write("quest.json", """{ "entries": [ { "id": "test_hunt" }, { "id": "test_delivery" }, { "id": "test_depth" } ] }""")
            .Write("pezzi.json", """{ "entries": [ { "id": "cassa" }, { "id": "barile" } ] }""")
            .Write("raccolta.json", """
                { "entries": [
                  { "id": "test_crate", "kind": "chest", "piece": "cassa", "days": 1, "loot": [], "store": { "width": 3, "height": 2 }, "draws": [1, 2] },
                  { "id": "test_barrel", "kind": "breakable", "piece": "barile", "days": 1, "health": 1, "loot": [] } ] }
                """)
            .Write("occhi.json", """{ "entries": [ { "id": "eyes_large", "model": "m" }, { "id": "eyes_button", "model": "n" } ] }""")
            .Write("tinte.json", """
                { "entries": [
                  { "id": "skin_clay", "use": "skin", "tones": ["#d29e8e", "#cb9989", "#bf9081", "#b98b7d"] }, { "id": "skin_dark", "use": "skin", "tones": ["#604737", "#5a4436", "#4f3a2e", "#4a362b"] },
                  { "id": "hair_brown", "use": "hair", "tones": ["#715542", "#604737", "#4f3a2e", "#3a2a22"] }, { "id": "hair_black", "use": "hair", "tones": ["#3a3b45", "#2a2b33", "#25252e", "#1b1c22"] },
                  { "id": "cloth_linen", "use": "cloth", "tones": ["#ebdcc1", "#ddcbad", "#cdb99a", "#b09a7d"] }, { "id": "cloth_blue", "use": "cloth", "tones": ["#567b84", "#466a74", "#3a5a64", "#2f4a53"] },
                  { "id": "cloth_red", "use": "cloth", "tones": ["#a33b48", "#832839", "#651c2c", "#4a1522"] },
                  { "id": "eyes_green", "use": "eyes", "tones": ["#74b95f", "#3b7a41"] }, { "id": "eyes_blue", "use": "eyes", "tones": ["#7cc3ea", "#2f6fa8"] } ] }
                """);
}
