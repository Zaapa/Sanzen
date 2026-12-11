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
    /// recente, <see cref="SaveErrorCodes.SaveUnreadable"/> se è danneggiata, cita un ID che i
    /// registri non hanno o ha una pila con quantità non maggiore di 0 (un errore per caso, che nomina
    /// il suo campo).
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
        // vuoto dell'inventario (e, fuori dalle liste, come posto vuoto dell'equipaggiamento).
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
            Check(content, character.Race, $"{field}.race", unknown);
            Check(content, character.CharacterClass, $"{field}.characterClass", unknown);
            Check(content, character.Job, $"{field}.job", unknown);
            for (var slot = 0; slot < character.Inventory.Count; slot++)
            {
                CheckStack(content, character.Inventory[slot], $"{field}.inventory[{slot}]", unknown);
            }

            CheckStack(content, character.Equipment.Weapon, $"{field}.equipment.weapon", unknown);
            CheckStack(content, character.Equipment.Armor, $"{field}.equipment.armor", unknown);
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

    /// <summary>Una pila salvata: l'oggetto nei registri e una quantità maggiore di 0 (una pila vuota non esiste).</summary>
    private static void CheckStack(ContentDb content, ItemStack? stack, string field, List<Error> unknown)
    {
        if (stack is null)
        {
            return;
        }

        Check(content, stack.ItemId, $"{field}.itemId", unknown);
        if (stack.Quantity < 1)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.quantity: {stack.Quantity} non è maggiore di 0"));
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
