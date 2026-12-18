using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 15 alla 16 (SNZ-272): ogni pila salvata ha il suo grado (<c>grade</c>), e quelle di prima sono Comuni. Le pile stanno in
/// molti posti (inventario, equipaggiamento, corpi, terra del campo base, depositi, casse): la migrazione le cerca tutte, un oggetto JSON con
/// <c>itemInstanceId</c> e <c>itemId</c> per volta.
/// </summary>
public sealed class CampaignV15ToV16 : IMigration
{
    /// <summary>Il grado delle pile di prima.</summary>
    public const string CommonGrade = "common";

    public int From => 15;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Grade(root);
    }

    private static void Grade(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject item when item.ContainsKey("itemInstanceId") && item.ContainsKey("itemId"):
                item.TryAdd("grade", CommonGrade);
                break;
            case JsonObject other:
                foreach (var (_, value) in other)
                {
                    Grade(value);
                }

                break;
            case JsonArray list:
                foreach (var value in list)
                {
                    Grade(value);
                }

                break;
        }
    }
}
