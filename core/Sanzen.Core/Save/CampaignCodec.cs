using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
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
        return VersionedJson.Write(campaign with { SchemaVersion = CampaignSchema.CurrentVersion, Corpses = Corpses.Of(campaign), BaseCampGround = campaign.BaseCampGround ?? [], BaseCamp = campaign.BaseCamp ?? CampaignBaseCamp.Empty, SpentSpots = campaign.SpentSpots ?? [] });
    }

    /// <summary>
    /// La partita dal testo: <see cref="SaveErrorCodes.SaveNewerVersion"/> se viene da un gioco più
    /// recente, <see cref="SaveErrorCodes.SaveUnreadable"/> se è danneggiata, se ha un giorno o un'ora che non esistono, se un personaggio ha un livello
    /// sotto 1 o un'esperienza negativa, se cita un ID che i registri non hanno, se ha una pila con quantità
    /// non maggiore di 0 (o maggiore di 1 per un oggetto che non si impila), o se indossa più di un oggetto o
    /// uno che non è del tipo del suo posto (un errore per caso, che nomina il suo campo). Un aspetto che non si può portare non è
    /// un errore: vale quello di partenza (SNZ-121). Neanche una pila dell'inventario senza posto, fuori dalla griglia o sopra un'altra
    /// (SNZ-198): va nel primo posto libero dove entra, in ordine di lettura, e se non entra da nessuna parte aspetta a terra al campo
    /// base (<see cref="Campaign.BaseCampGround"/>). Le strutture del campo base (SNZ-26) sono di <c>strutture.json</c>, su lotti col nome, e
    /// né un lotto né una struttura si ripetono.
    /// </summary>
    public static Result<Campaign> Read(string text, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var read = VersionedJson.Read<Campaign>(text, CampaignMigrations.Chain, SaveErrorCodes.SaveUnreadable, SaveErrorCodes.SaveNewerVersion, DropBrokenAppearanceText);
        if (!read.IsSuccess)
        {
            return read;
        }

        // La lettura tipizzata non rifiuta un null dentro una lista, né un campo che manca: fuori dalle liste un null è ammesso
        // solo come posto vuoto dell'equipaggiamento, e come posizione di una pila della griglia (SNZ-198).
        var missing = new List<Error>();
        RequireNoNull(read.Value.Members, "members", missing);
        RequireNoNull(read.Value.Characters, "characters", missing);
        RequireNoNull(read.Value.BaseCampGround ?? [], "baseCampGround", missing);
        RequireNoNull(read.Value.BaseCamp?.Plots ?? [], "baseCamp.plots", missing);
        RequireNoNull(read.Value.SpentSpots ?? [], "spentSpots", missing);
        foreach (var (spot, index) in (read.Value.SpentSpots ?? []).Select((spot, index) => (spot, index)).Where(pair => pair.spot is { Key: null }))
        {
            missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"spentSpots[{index}].key: è null"));
        }
        foreach (var (character, index) in read.Value.Characters.Select((character, index) => (character, index)).Where(pair => pair.character is not null))
        {
            RequireNoNull(character.Inventory, $"characters[{index}].inventory", missing);
            for (var entry = 0; entry < character.Inventory.Count; entry++)
            {
                if (character.Inventory[entry] is { Item: null })
                {
                    missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"characters[{index}].inventory[{entry}].item: è null"));
                }
            }
        }

        RequireNoNull(Corpses.Of(read.Value), "corpses", missing);
        foreach (var (corpse, index) in Corpses.Of(read.Value).Select((corpse, index) => (corpse, index)).Where(pair => pair.corpse is not null))
        {
            RequireNoNull(corpse.Items, $"corpses[{index}].items", missing);
        }

        if (missing.Count > 0)
        {
            return Result<Campaign>.Failure(missing);
        }

        var unknown = new List<Error>();
        CheckTime(read.Value.Time, unknown);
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
            for (var entry = 0; entry < character.Inventory.Count; entry++)
            {
                CheckStack(content, character.Inventory[entry].Item, $"{field}.inventory[{entry}].item", unknown);
            }

            CheckWorn(content, character.Equipment.Weapon, ItemKind.Weapon, $"{field}.equipment.weapon", unknown);
            CheckWorn(content, character.Equipment.Armor, ItemKind.Armor, $"{field}.equipment.armor", unknown);
        }

        // SNZ-42: ciò che porta un corpo si rilegge come ciò che porta un personaggio.
        var corpses = Corpses.Of(read.Value);
        for (var index = 0; index < corpses.Count; index++)
        {
            for (var item = 0; item < corpses[index].Items.Count; item++)
            {
                CheckStack(content, corpses[index].Items[item], $"corpses[{index}].items[{item}]", unknown);
            }
        }

        var ground = read.Value.BaseCampGround ?? [];
        for (var item = 0; item < ground.Count; item++)
        {
            CheckStack(content, ground[item], $"baseCampGround[{item}]", unknown);
        }

        CheckBaseCamp(content, read.Value.BaseCamp ?? CampaignBaseCamp.Empty, unknown);
        if (unknown.Count > 0)
        {
            return Result<Campaign>.Failure(unknown);
        }

        // SNZ-121: un aspetto che manca, rovinato o di un vestito che non c'è più non costa la partita.
        // SNZ-198: neanche una pila senza un posto giusto nella griglia: si rimette a posto, o a terra al campo base.
        var leftOver = new List<ItemStack>(ground);
        return Result<Campaign>.Success(read.Value with
        {
            Time = MorningIfNeverRun(read.Value.Time, content),
            Corpses = corpses,
            Characters = [.. characters.Select(character => character with
            {
                Appearance = Appearances.OrStarting(content, character.Appearance),
                Inventory = InGrid(content, character.Inventory, leftOver),
            })],
            BaseCampGround = leftOver,
            BaseCamp = read.Value.BaseCamp ?? CampaignBaseCamp.Empty,
        });
    }

    /// <summary>
    /// Le pile dell'inventario nella griglia dei parametri (SNZ-198): prima, nel loro ordine, quelle che hanno un posto dove entrano;
    /// poi le altre nel primo posto libero dove entrano, in ordine di lettura. Quelle che non entrano vanno in <paramref name="leftOver"/>.
    /// </summary>
    private static List<PlacedStack> InGrid(ContentDb content, IReadOnlyList<PlacedStack> inventory, List<ItemStack> leftOver)
    {
        var grid = new CellGrid(content.Parameters.Inventory.Width, content.Parameters.Inventory.Height);
        var placed = new List<PlacedStack>();
        var homeless = new List<ItemStack>();
        foreach (var entry in inventory)
        {
            var size = content.Items.Get(entry.Item.ItemId).Size;
            if (entry is { X: { } x, Y: { } y } && x >= 0 && x < grid.Width && y >= 0 && y < grid.Height && grid.IsFree(grid.CellOf(x, y), size))
            {
                grid.Mark(grid.CellOf(x, y), size);
                placed.Add(entry);
            }
            else
            {
                homeless.Add(entry.Item);
            }
        }

        foreach (var stack in homeless)
        {
            var size = content.Items.Get(stack.ItemId).Size;
            if (grid.FirstFree(size) is { } cell)
            {
                grid.Mark(cell, size);
                var (x, y) = grid.PositionOf(cell);
                placed.Add(new PlacedStack(x, y, stack));
            }
            else
            {
                leftOver.Add(stack);
            }
        }

        return placed;
    }

    /// <summary>SNZ-26: ogni struttura costruita è nei dati e su un lotto col nome; un lotto ha una struttura sola, e una struttura sta su un lotto solo.</summary>
    private static void CheckBaseCamp(ContentDb content, CampaignBaseCamp baseCamp, List<Error> unknown)
    {
        for (var index = 0; index < baseCamp.Plots.Count; index++)
        {
            var (plot, field) = (baseCamp.Plots[index], $"baseCamp.plots[{index}]");
            if (string.IsNullOrWhiteSpace(plot.PlotId))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.plotId: un lotto senza nome"));
            }
            else if (baseCamp.Plots.Take(index).Any(earlier => earlier.PlotId == plot.PlotId))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.plotId: sul lotto '{plot.PlotId}' c'è già una struttura"));
            }

            Check(content, plot.StructureId, $"{field}.structureId", unknown);
            if (baseCamp.Plots.Take(index).Any(earlier => earlier.StructureId == plot.StructureId))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.structureId: '{plot.StructureId.Value}' è già costruita"));
            }
        }
    }

    // SNZ-23: prima che il tempo scorresse ogni partita si salvava alla prima mezzanotte, e riaprirebbe al buio. Oggi una partita nuova
    // comincia al mattino, quindi a quell'ora non ce n'è nessun'altra.
    private static CampaignTime MorningIfNeverRun(CampaignTime time, ContentDb content) =>
        time == CampaignTime.Start ? CampaignTime.FirstMorning(content.Parameters.Time.MorningHour) : time;

    /// <summary>SNZ-23: un giorno e un minuto che esistono (<see cref="GameTimeLimits"/>) e il tempo trascorso fin lì; altro non lo scrive il gioco.</summary>
    private static void CheckTime(CampaignTime time, List<Error> unknown)
    {
        var dayExists = time.GameDay is >= 1 and <= GameTimeLimits.MaxDay;
        var minuteExists = time.MinuteOfDay is >= 0 and < GameTimeLimits.MinutesPerDay;
        Require(dayExists, "gameDay", time.GameDay, $"[1, {GameTimeLimits.MaxDay}]");
        Require(minuteExists, "minuteOfDay", time.MinuteOfDay, $"[0, {GameTimeLimits.MinutesPerDay})");
        if (dayExists && minuteExists)
        {
            var elapsed = GameTimeLimits.ElapsedAt(time.GameDay, time.MinuteOfDay);
            Require(time.TotalGameMinutes == elapsed, "totalGameMinutes", time.TotalGameMinutes, $"{{{elapsed}}}");
        }

        void Require(bool allowed, string field, long value, string range)
        {
            if (!allowed)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"time.{field}: {value.ToString(CultureInfo.InvariantCulture)} ∉ {range}"));
            }
        }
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
        else if (stack.Quantity > 1 && content.Items.TryGet(stack.ItemId, out var item) && !item.Stackable)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.quantity: {stack.Quantity}, ma '{stack.ItemId.Value}' non si impila"));
        }
    }

    /// <summary>
    /// Una pila indossata: l'oggetto nei registri, del tipo del suo posto (un'arma nel posto dell'arma,
    /// un'armatura in quello dell'armatura), e uno solo.
    /// </summary>
    private static void CheckWorn(ContentDb content, ItemStack? stack, ItemKind kind, string field, List<Error> unknown)
    {
        if (stack is null)
        {
            return;
        }

        Check(content, stack.ItemId, $"{field}.itemId", unknown);
        if (content.Items.TryGet(stack.ItemId, out var item) && item.Kind != kind)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.itemId: '{stack.ItemId.Value}' è {item.Kind}, il posto vuole {kind}"));
        }

        if (stack.Quantity != 1)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.quantity: {stack.Quantity}, un oggetto indossato è uno solo"));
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

    // Un testo Unicode spezzato nell'aspetto non rende illeggibile il salvataggio: il campo vale come se non ci fosse.
    private static void DropBrokenAppearanceText(JsonObject root)
    {
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters)
        {
            if (character?["appearance"] is not JsonObject appearance)
            {
                continue;
            }

            foreach (var (name, value) in appearance.ToList())
            {
                if (value is JsonValue text && text.GetValueKind() == JsonValueKind.String && !IsReadable(text))
                {
                    appearance[name] = null;
                }
            }
        }
    }

    private static bool IsReadable(JsonValue text)
    {
        try
        {
            return text.GetValue<string>() is not null;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
