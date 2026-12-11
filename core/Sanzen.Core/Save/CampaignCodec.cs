using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save.Migrations;

namespace Sanzen.Core.Save;

/// <summary>
/// Il testo del salvataggio della partita: la scrittura, e la lettura con versioni, migrazioni e la
/// verifica di ogni ID di contenuto contro i registri (ARCHITETTURA §11.5).
/// </summary>
public static class CampaignCodec
{
    /// <summary>Il testo della partita, sempre alla versione corrente dello schema.</summary>
    public static string Write(Campaign campaign)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        return VersionedJson.Write(campaign with { SchemaVersion = CampaignSchema.CurrentVersion });
    }

    /// <summary>
    /// La partita dal testo: <see cref="SaveErrorCodes.SaveNewerVersion"/> se viene da un gioco più
    /// recente, <see cref="SaveErrorCodes.SaveUnreadable"/> se è danneggiata, se un personaggio ha un livello
    /// sotto 1 o un'esperienza negativa, o se cita un ID che i registri non hanno (un errore per ID, che lo
    /// nomina col suo campo).
    /// </summary>
    public static Result<Campaign> Read(string text, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var read = VersionedJson.Read<Campaign>(text, CampaignMigrations.Chain, SaveErrorCodes.SaveUnreadable, SaveErrorCodes.SaveNewerVersion);
        if (!read.IsSuccess)
        {
            return read;
        }

        // La lettura tipizzata non rifiuta un null dentro una lista: qui è ammesso solo come posto
        // vuoto dell'inventario.
        var missing = new List<Error>();
        RequireNoNull(read.Value.Members, "members", missing);
        RequireNoNull(read.Value.Characters, "characters", missing);
        if (missing.Count > 0)
        {
            return Result<Campaign>.Failure(missing);
        }

        var unknown = new List<Error>();
        var characters = read.Value.Characters;
        for (var index = 0; index < characters.Count; index++)
        {
            var character = characters[index];
            var field = $"characters[{index}]";

            // T-014: un livello sotto 1 o un'esperienza negativa non li scrive il gioco: il file è danneggiato.
            if (character.Level < 1)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.level: {character.Level.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)"));
            }

            if (character.Experience < 0)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.experience: {character.Experience.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
            }

            Check(content, character.Race, $"{field}.race", unknown);
            Check(content, character.CharacterClass, $"{field}.characterClass", unknown);
            Check(content, character.Job, $"{field}.job", unknown);
            for (var slot = 0; slot < character.Inventory.Count; slot++)
            {
                if (character.Inventory[slot] is { } stack)
                {
                    Check(content, stack.ItemId, $"{field}.inventory[{slot}].itemId", unknown);
                }
            }
        }

        return unknown.Count == 0 ? read : Result<Campaign>.Failure(unknown);
    }

    private static void RequireNoNull<T>(IReadOnlyList<T?> list, string field, List<Error> missing)
        where T : class
    {
        for (var index = 0; index < list.Count; index++)
        {
            if (list[index] is null)
            {
                missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}[{index}]: è null"));
            }
        }
    }

    private static void Check<TId>(ContentDb content, TId id, string field, List<Error> unknown)
        where TId : struct, IContentId<TId>
    {
        if (!content.Contains(id))
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}: ID '{id.Value}' sconosciuto in {content.FileOf<TId>()}"));
        }
    }
}
