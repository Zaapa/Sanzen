using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 21 alla 22 (SNZ-351): ogni classe di un personaggio può avere la sua configurazione, le abilità scelte per i posti della run
/// (<c>slots</c>); prima non si sceglievano, quindi nessuna classe ne ha una (<c>null</c>: i posti sono le abilità della classe).
/// </summary>
public sealed class CampaignV21ToV22 : IMigration
{
    public int From => 21;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            foreach (var standing in character!["classes"]?.AsArray() ?? [])
            {
                standing!.AsObject().TryAdd("slots", null);
            }
        }
    }
}
