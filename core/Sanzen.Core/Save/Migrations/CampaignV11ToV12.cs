using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 11 alla 12 (SNZ-209): l'equipaggiamento ha otto posti, <c>head</c>, <c>neck</c>, <c>chest</c>, <c>legs</c>, <c>hands</c>,
/// <c>feet</c>, <c>weapon</c> e <c>offhand</c>. L'arma resta dov'è e l'armatura passa al busto: ciò che si indossava resta indossato. Un pezzo
/// che i dati mettono in un altro posto (un elmo che prima era «l'armatura») lo rimette a posto la lettura, che conosce i dati
/// (<see cref="CampaignCodec.Read"/>).
/// </summary>
public sealed class CampaignV11ToV12 : IMigration
{
    private static readonly string[] Slots = ["head", "neck", "chest", "legs", "hands", "feet", "weapon", "offhand"];

    public int From => 11;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters)
        {
            if (character is not JsonObject fields || fields["equipment"] is not JsonObject equipment)
            {
                continue;
            }

            var weapon = equipment["weapon"]?.DeepClone();
            var armor = equipment["armor"]?.DeepClone();
            var worn = new JsonObject();
            foreach (var slot in Slots)
            {
                worn[slot] = slot switch
                {
                    "weapon" => weapon,
                    "chest" => armor,
                    _ => null,
                };
            }

            fields["equipment"] = worn;
        }
    }
}
