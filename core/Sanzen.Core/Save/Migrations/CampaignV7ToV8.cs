using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 7 alla 8 (SNZ-198): l'inventario diventa una griglia. Le pile dei posti di prima, nel loro ordine, diventano pile
/// senza posto (<c>x</c> e <c>y</c> <c>null</c>): le mette nel primo posto libero dove entrano la lettura, che conosce la griglia e le
/// misure degli oggetti (<see cref="CampaignCodec.Read"/>); quelle che non entrano aspettano a terra al campo base
/// (<c>baseCampGround</c>, che qui nasce vuoto).
/// </summary>
public sealed class CampaignV7ToV8 : IMigration
{
    public int From => 7;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("baseCampGround", new JsonArray());
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters.OfType<JsonObject>())
        {
            if (character["inventory"] is not JsonArray slots)
            {
                continue;
            }

            var placed = new JsonArray();
            foreach (var stack in slots.Where(stack => stack is not null))
            {
                placed.Add(new JsonObject { ["x"] = null, ["y"] = null, ["item"] = stack!.DeepClone() });
            }

            character["inventory"] = placed;
        }
    }
}
