using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Data.Localization;

/// <summary>Una chiave di testo di una definizione: il tipo, l'ID e la chiave nella tabella.</summary>
public sealed record ContentTextKey(string Type, string Id, string Key);

/// <summary>
/// Le chiavi dei testi dei contenuti si ricavano dal tipo e dall'ID, non si scrivono nelle definizioni
/// (ARCHITETTURA §11.2): <c>&lt;tipo&gt;.&lt;id&gt;.name</c> e, dove c'è, <c>&lt;tipo&gt;.&lt;id&gt;.desc</c>.
/// Un tipo nuovo è una riga in <see cref="For"/>; quando una definizione avrà stadi, le loro chiavi
/// (<c>species.goblin.stage.veteran.name</c>) si aggiungono qui.
/// </summary>
public static class ContentTextKeys
{
    public static IReadOnlyList<ContentTextKey> For(ContentDb db)
    {
        var keys = new List<ContentTextKey>();
        Add("item", db.Items, hasDescription: false);
        Add("race", db.Races, hasDescription: false);
        Add("class", db.Classes, hasDescription: false);
        Add("job", db.Jobs, hasDescription: false);
        Add("structure", db.Structures, hasDescription: false);
        Add("recipe", db.Recipes, hasDescription: false);
        Add("merchant", db.Merchants, hasDescription: false);
        Add("species", db.Species, hasDescription: false);
        Add("piece", db.Pieces, hasDescription: false);
        Add("ability", db.Abilities, hasDescription: true);
        Add("biome", db.Biomes, hasDescription: false);
        return keys;

        void Add<TId, TDef>(string type, Registry<TId, TDef> registry, bool hasDescription)
            where TId : struct, IContentId<TId>
            where TDef : IContentDef<TId>
        {
            foreach (var definition in registry.All)
            {
                var id = definition.Id.Value;
                keys.Add(new ContentTextKey(type, id, $"{type}.{id}.name"));
                if (hasDescription)
                {
                    keys.Add(new ContentTextKey(type, id, $"{type}.{id}.desc"));
                }
            }
        }
    }
}
