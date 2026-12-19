using System.Linq;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;

namespace Sanzen.Tests;

/// <summary>
/// Le prove delle abilità vogliono le due abilità della classe nei loro posti (SNZ-348, ND-05): la seconda la sblocca un nodo dell'albero. Qui
/// ogni personaggio della partita ha sbloccati i nodi della sua classe che sbloccano un'abilità, come un personaggio che li ha comprati.
/// </summary>
internal static class UnlockedAbilities
{
    public static Campaign Of(Campaign campaign, ContentDb content) =>
        campaign with { Characters = [.. campaign.Characters.Select(character => With(character, content))] };

    public static CampaignCharacter With(CampaignCharacter character, ContentDb content)
    {
        var definition = content.Classes.Get(character.CharacterClass);
        var nodes = definition.Tree.Where(node => node.Effect is AbilityNodeEffectDef).Select(node => new CampaignUnlockedNode(node.Id, node.Cost)).ToList();
        return character with { Classes = [.. (character.Classes ?? []).Where(standing => standing.Class != definition.Id), new CampaignClassStanding(definition.Id, 0, nodes)] };
    }
}
