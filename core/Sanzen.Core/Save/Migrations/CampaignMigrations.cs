using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Le migrazioni del salvataggio della partita, una per passo, da 1 alla versione corrente
/// (<see cref="CampaignSchema.CurrentVersion"/>). Una versione nuova aggiunge qui la sua.
/// </summary>
public static class CampaignMigrations
{
    /// <summary>La catena senza i dati: la migrazione dalla 22 non sblocca nodi (SNZ-348).</summary>
    public static MigrationChain Chain { get; } = Create(null);

    /// <summary>
    /// La catena coi dati <paramref name="content"/>, quella della lettura (<see cref="CampaignCodec.Read"/>): dalla 22 alla 23 le abilità che il
    /// personaggio aveva restano sbloccate, come nodi dell'albero della sua classe (SNZ-348).
    /// </summary>
    public static MigrationChain For(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Create(characterClass => AbilityNodes(content, characterClass));
    }

    /// <summary>I nodi dell'albero di <paramref name="characterClass"/> che sbloccano un'abilità dei suoi posti, col loro costo; nessuno per una classe che i dati non hanno.</summary>
    private static IReadOnlyList<(string Node, int Cost)> AbilityNodes(ContentDb content, string characterClass)
    {
        if (!content.Classes.TryGet(new ClassId(characterClass), out var definition))
        {
            return [];
        }

        return [.. definition.Tree
            .Where(node => node.Effect is AbilityNodeEffectDef unlocks && definition.Abilities.Contains(unlocks.Ability))
            .Select(node => (node.Id.Value, node.Cost))];
    }

    private static MigrationChain Create(Func<string, IReadOnlyList<(string Node, int Cost)>>? abilityNodes) =>
        new(CampaignSchema.CurrentVersion, [new CampaignV1ToV2(), new CampaignV2ToV3(), new CampaignV3ToV4(), new CampaignV4ToV5(), new CampaignV5ToV6(), new CampaignV6ToV7(), new CampaignV7ToV8(), new CampaignV8ToV9(), new CampaignV9ToV10(), new CampaignV10ToV11(), new CampaignV11ToV12(), new CampaignV12ToV13(), new CampaignV13ToV14(), new CampaignV14ToV15(), new CampaignV15ToV16(), new CampaignV16ToV17(), new CampaignV17ToV18(), new CampaignV18ToV19(), new CampaignV19ToV20(), new CampaignV20ToV21(), new CampaignV21ToV22(), new CampaignV22ToV23(abilityNodes)]);
}
