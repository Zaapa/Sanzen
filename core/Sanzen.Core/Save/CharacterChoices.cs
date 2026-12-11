using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che la creazione del personaggio offre (T-013, RNF-06): razze, classi e job dei registri, nell'ordine
/// dei file, con le chiavi dei testi ricavate da <see cref="ContentTextKeys"/>. Nessun elenco è scritto nel
/// codice: una classe in più in <c>classi.json</c> (coi suoi testi) compare da sé.
/// </summary>
public sealed record CharacterChoices(
    IReadOnlyList<CharacterChoice> Races,
    IReadOnlyList<CharacterChoice> Classes,
    IReadOnlyList<CharacterChoice> Jobs)
{
    /// <summary>Si può creare un personaggio solo se c'è almeno una razza, una classe e un job.</summary>
    public bool IsComplete => Races.Count > 0 && Classes.Count > 0 && Jobs.Count > 0;

    public static CharacterChoices From(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return new CharacterChoices(
            Of(content.Races, ContentTextKeys.RaceType, hasDescription: false),
            Of(content.Classes, ContentTextKeys.ClassType, hasDescription: true),
            Of(content.Jobs, ContentTextKeys.JobType, hasDescription: true));
    }

    private static IReadOnlyList<CharacterChoice> Of<TId, TDef>(Registry<TId, TDef> registry, string type, bool hasDescription)
        where TId : struct, IContentId<TId>
        where TDef : IContentDef<TId> =>
        [
            .. registry.All.Select(definition => new CharacterChoice(
                definition.Id.Value,
                ContentTextKeys.NameKey(type, definition.Id.Value),
                hasDescription ? ContentTextKeys.DescriptionKey(type, definition.Id.Value) : null)),
        ];
}
