using System.Globalization;
using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 22 alla 23 (SNZ-348, ND-05; D-96, PA-37 b): il personaggio non ha più livello né esperienza. Ogni livello oltre il primo
/// diventa 1 punto della classe che il personaggio aveva (<c>characterClass</c>), accanto ai punti che quella classe aveva già in
/// <c>classes</c>; un livello sotto 1 è un file danneggiato, come prima. Le abilità che il personaggio aveva restano sbloccate: prima le aveva
/// tutte dal livello 1, quindi i nodi dell'albero della sua classe che sbloccano un'abilità dei suoi posti diventano sbloccati, col costo dei
/// dati come pagato e senza togliere punti. Quei nodi li dice <c>abilityNodes</c> (la classe come testo → i nodi col loro costo), che conosce i
/// dati; senza, nessun nodo.
/// </summary>
public sealed class CampaignV22ToV23(Func<string, IReadOnlyList<(string Node, int Cost)>>? abilityNodes = null) : IMigration
{
    public int From => 22;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var node in root["characters"]!.AsArray())
        {
            var character = node!.AsObject();
            var level = character["level"]!.GetValue<int>();
            if (level < 1)
            {
                throw new InvalidDataException($"level: {level.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }

            character.Remove("level");
            character.Remove("experience");
            var characterClass = character["characterClass"]!.GetValue<string>();
            var nodes = abilityNodes?.Invoke(characterClass) ?? [];
            if (level == 1 && nodes.Count == 0)
            {
                continue;
            }

            var classes = character["classes"]!.AsArray();
            var standing = classes.OfType<JsonObject>().FirstOrDefault(each => each["class"]?.GetValue<string>() == characterClass);
            if (standing is null)
            {
                standing = new JsonObject { ["class"] = characterClass, ["points"] = 0, ["unlocked"] = new JsonArray(), ["slots"] = null };
                classes.Add(standing);
            }

            standing["points"] = (int)Math.Min((long)standing["points"]!.GetValue<int>() + (level - 1), int.MaxValue);
            var unlocked = standing["unlocked"]!.AsArray();
            foreach (var (id, cost) in nodes)
            {
                if (!unlocked.OfType<JsonObject>().Any(each => each["node"]?.GetValue<string>() == id))
                {
                    unlocked.Add(new JsonObject { ["node"] = id, ["cost"] = cost });
                }
            }
        }
    }
}
