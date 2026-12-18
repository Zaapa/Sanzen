using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Data.Localization;

/// <summary>Una chiave di testo di una definizione: il tipo, l'ID e la chiave nella tabella.</summary>
public sealed record ContentTextKey(string Type, string Id, string Key);

/// <summary>
/// Le chiavi dei testi dei contenuti si ricavano dal tipo e dall'ID, non si scrivono nelle definizioni
/// (ARCHITETTURA §11.2): <c>&lt;tipo&gt;.&lt;id&gt;.name</c> e, dove c'è, <c>&lt;tipo&gt;.&lt;id&gt;.desc</c>.
/// Un tipo nuovo è una riga in <see cref="For"/>; gli stadi delle specie hanno il loro nome
/// (<c>species.&lt;specie&gt;.stage.&lt;stadio&gt;.name</c>, SNZ-21), e i nodi degli alberi delle classi i loro
/// (<c>class.&lt;classe&gt;.node.&lt;nodo&gt;.name</c> e <c>.desc</c>, SNZ-345). Razze (SNZ-195), classi e job hanno la descrizione che
/// mostra la creazione del personaggio (T-013), gli oggetti quella dell'inventario (T-015, T-016).
/// </summary>
public static class ContentTextKeys
{
    public const string ItemType = "item";
    public const string RaceType = "race";
    public const string ClassType = "class";
    public const string JobType = "job";
    public const string WearableType = "wearable";
    public const string DyeType = "dye";
    public const string EyesType = "eyes";
    public const string MerchantType = "merchant";
    public const string RecipeCategoryType = "recipe_category";
    public const string QuestType = "quest";
    public const string AbilityType = "ability";

    /// <summary>La chiave del nome di un contenuto: <c>&lt;tipo&gt;.&lt;id&gt;.name</c>.</summary>
    public static string NameKey(string type, string id) => $"{type}.{id}.name";

    /// <summary>La chiave della descrizione di un contenuto: <c>&lt;tipo&gt;.&lt;id&gt;.desc</c>.</summary>
    public static string DescriptionKey(string type, string id) => $"{type}.{id}.desc";

    /// <summary>La chiave del nome di uno stadio di una specie: <c>species.&lt;specie&gt;.stage.&lt;stadio&gt;.name</c>.</summary>
    public static string StageNameKey(string species, string stage) => $"species.{species}.stage.{stage}.name";

    /// <summary>Il tipo dei testi dei nodi degli alberi delle classi (SNZ-345).</summary>
    public const string ClassNodeType = "class_node";

    /// <summary>La chiave del nome di un nodo dell'albero di una classe (SNZ-345): <c>class.&lt;classe&gt;.node.&lt;nodo&gt;.name</c>.</summary>
    public static string ClassNodeNameKey(string characterClass, string node) => $"class.{characterClass}.node.{node}.name";

    /// <summary>La chiave della descrizione di un nodo dell'albero di una classe (SNZ-345): <c>class.&lt;classe&gt;.node.&lt;nodo&gt;.desc</c>.</summary>
    public static string ClassNodeDescriptionKey(string characterClass, string node) => $"class.{characterClass}.node.{node}.desc";

    public static IReadOnlyList<ContentTextKey> For(ContentDb db)
    {
        var keys = new List<ContentTextKey>();
        Add(ItemType, db.Items, hasDescription: true);
        Add(RaceType, db.Races, hasDescription: true);
        Add(ClassType, db.Classes, hasDescription: true);
        Add(JobType, db.Jobs, hasDescription: true);
        Add("structure", db.Structures, hasDescription: false);
        Add("recipe", db.Recipes, hasDescription: false);
        Add(MerchantType, db.Merchants, hasDescription: false);
        Add("species", db.Species, hasDescription: false);
        Add(AbilityType, db.Abilities, hasDescription: true);
        Add("biome", db.Biomes, hasDescription: false);
        Add(WearableType, db.Wearables, hasDescription: false);
        Add(DyeType, db.Dyes, hasDescription: false);
        Add(EyesType, db.Eyes, hasDescription: false);
        Add(QuestType, db.Quests, hasDescription: true); // SNZ-364: il titolo e il testo dell'annuncio sulla bacheca.
        // SNZ-253: le categorie delle ricette, le schede della lavorazione, una volta sola anche se più strutture le nominano.
        foreach (var category in db.Structures.All.SelectMany(structure => structure.Categories).Distinct(StringComparer.Ordinal))
        {
            keys.Add(new ContentTextKey(RecipeCategoryType, category, NameKey(RecipeCategoryType, category)));
        }

        // SNZ-308: la battuta di ogni nodo e il testo di ogni sua scelta.
        foreach (var dialogue in db.Dialogues.All)
        {
            var npc = dialogue.Id.Value;
            foreach (var node in dialogue.Nodes)
            {
                keys.Add(new ContentTextKey(DialogueTextKeys.Type, npc, DialogueTextKeys.LineKey(npc, node.Id)));
                keys.AddRange(node.Choices.Select(choice => new ContentTextKey(DialogueTextKeys.Type, npc, DialogueTextKeys.ChoiceKey(npc, node.Id, choice.Id))));
            }
        }

        foreach (var species in db.Species.All)
        {
            foreach (var stage in species.Stages)
            {
                keys.Add(new ContentTextKey("species", species.Id.Value, StageNameKey(species.Id.Value, stage.Id.Value)));
            }
        }

        // SNZ-345: ogni nodo dell'albero di una classe ha il suo nome e la sua descrizione.
        foreach (var characterClass in db.Classes.All)
        {
            foreach (var node in characterClass.Tree)
            {
                keys.Add(new ContentTextKey(ClassNodeType, $"{characterClass.Id.Value}.{node.Id.Value}", ClassNodeNameKey(characterClass.Id.Value, node.Id.Value)));
                keys.Add(new ContentTextKey(ClassNodeType, $"{characterClass.Id.Value}.{node.Id.Value}", ClassNodeDescriptionKey(characterClass.Id.Value, node.Id.Value)));
            }
        }

        return keys;

        void Add<TId, TDef>(string type, Registry<TId, TDef> registry, bool hasDescription)
            where TId : struct, IContentId<TId>
            where TDef : IContentDef<TId>
        {
            foreach (var definition in registry.All)
            {
                var id = definition.Id.Value;
                keys.Add(new ContentTextKey(type, id, NameKey(type, id)));
                if (hasDescription)
                {
                    keys.Add(new ContentTextKey(type, id, DescriptionKey(type, id)));
                }
            }
        }
    }
}
