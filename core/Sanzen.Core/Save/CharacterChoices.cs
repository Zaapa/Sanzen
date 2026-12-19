using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che la creazione del personaggio offre (T-013, RNF-06): razze, classi e job dei registri, nell'ordine
/// dei file, con le chiavi dei testi ricavate da <see cref="ContentTextKeys"/>. Nessun elenco è scritto nel
/// codice: una classe in più in <c>classi.json</c> (coi suoi testi) compare da sé. Le sottoclassi, cioè le
/// classi con una classe madre (<see cref="ClassDef.Parent"/>, SNZ-346), non si scelgono alla creazione.
/// Dalla SNZ-352 la classe non si sceglie più neanche lei (la persona, 19/12/2026): <see cref="Classes"/> sono le classi base, e il
/// personaggio nasce con la prima, <see cref="StartingClass"/>; la classe della run si sceglie all'altare (SNZ-350).
/// </summary>
public sealed record CharacterChoices(
    IReadOnlyList<CharacterChoice> Races,
    IReadOnlyList<CharacterChoice> Classes,
    IReadOnlyList<CharacterChoice> Jobs)
{
    /// <summary>Si può creare un personaggio solo se c'è almeno una razza, una classe e un job.</summary>
    public bool IsComplete => Races.Count > 0 && Classes.Count > 0 && Jobs.Count > 0;

    /// <summary>
    /// La classe con cui nasce il personaggio (SNZ-352): la prima classe base nell'ordine del file, sbloccata e senza punti come le altre;
    /// <c>null</c> se non ce n'è nessuna.
    /// </summary>
    public string? StartingClass => Classes.Count > 0 ? Classes[0].Id : null;

    public static CharacterChoices From(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return new CharacterChoices(
            Of(content.Races, ContentTextKeys.RaceType, hasDescription: true),
            Of(content.Classes, ContentTextKeys.ClassType, hasDescription: true, definition => definition.Parent is null),
            Of(content.Jobs, ContentTextKeys.JobType, hasDescription: true));
    }

    private static IReadOnlyList<CharacterChoice> Of<TId, TDef>(
        Registry<TId, TDef> registry, string type, bool hasDescription, Func<TDef, bool>? offered = null)
        where TId : struct, IContentId<TId>
        where TDef : IContentDef<TId> =>
        [
            .. registry.All.Where(offered ?? (_ => true)).Select(definition => new CharacterChoice(
                definition.Id.Value,
                ContentTextKeys.NameKey(type, definition.Id.Value),
                hasDescription ? ContentTextKeys.DescriptionKey(type, definition.Id.Value) : null)),
        ];
}
