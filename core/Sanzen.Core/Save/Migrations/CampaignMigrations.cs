namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Le migrazioni del salvataggio della partita, una per passo, da 1 alla versione corrente
/// (<see cref="CampaignSchema.CurrentVersion"/>). Una versione nuova aggiunge qui la sua.
/// </summary>
public static class CampaignMigrations
{
    public static MigrationChain Chain { get; } = new(CampaignSchema.CurrentVersion, [new CampaignV1ToV2(), new CampaignV2ToV3(), new CampaignV3ToV4(), new CampaignV4ToV5(), new CampaignV5ToV6(), new CampaignV6ToV7(), new CampaignV7ToV8(), new CampaignV8ToV9(), new CampaignV9ToV10(), new CampaignV10ToV11(), new CampaignV11ToV12(), new CampaignV12ToV13(), new CampaignV13ToV14(), new CampaignV14ToV15(), new CampaignV15ToV16(), new CampaignV16ToV17(), new CampaignV17ToV18(), new CampaignV18ToV19(), new CampaignV19ToV20(), new CampaignV20ToV21(), new CampaignV21ToV22()]);
}
