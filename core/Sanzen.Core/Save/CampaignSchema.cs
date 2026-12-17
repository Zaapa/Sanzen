namespace Sanzen.Core.Save;

/// <summary>
/// La versione corrente dello schema del salvataggio della partita (ARCHITETTURA §8.2, §11.5). Ogni
/// cambio dello schema, anche un campo aggiunto, la alza e porta la sua migrazione in
/// <see cref="Migrations.CampaignMigrations"/> e il campione della versione precedente in
/// <c>core/Sanzen.Core.Tests/Save/Campioni/campaign.v&lt;N&gt;.json</c>.
/// </summary>
public static class CampaignSchema
{
    public const int CurrentVersion = 12;
}
