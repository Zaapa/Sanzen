using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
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
        var baseCamp = campaign.BaseCamp ?? CampaignBaseCamp.Empty;
        var stores = campaign.StructureStores ?? [];
        var built = baseCamp.Plots.Select(plot => plot.StructureId).ToHashSet();
        var plots = baseCamp.Plots.Select(plot => plot with { Store = StoreOf(stores, plot.StructureId) }).ToList();
        return VersionedJson.Write(campaign with
        {
            SchemaVersion = CampaignSchema.CurrentVersion,
            Corpses = Corpses.Of(campaign),
            BaseCampGround = campaign.BaseCampGround ?? [],
            BaseCamp = baseCamp with { Plots = plots },
            SpentSpots = campaign.SpentSpots ?? [],
            StructureStores = stores.Where(store => !built.Contains(store.StructureId)).ToList(),
            DungeonMaps = campaign.DungeonMaps ?? [],
            Chests = campaign.Chests ?? [],
            OpenHandwork = campaign.OpenHandwork ?? [],
            Characters = [.. campaign.Characters.Select(character => character with { Classes = character.Classes ?? [], Quests = character.Quests ?? CampaignQuests.None })],
        });
    }

    /// <summary>
    /// La partita dal testo: <see cref="SaveErrorCodes.SaveNewerVersion"/> se viene da un gioco più
    /// recente, <see cref="SaveErrorCodes.SaveUnreadable"/> se è danneggiata, se ha un giorno o un'ora che non esistono, se un personaggio ha un livello
    /// sotto 1 o un'esperienza negativa, se cita un ID che i registri non hanno, se ha una pila con quantità
    /// non maggiore di 0 (o maggiore di 1 per un oggetto che non si impila), o se indossa più di un oggetto o
    /// uno che non si indossa (un errore per caso, che nomina il suo campo). Un pezzo indossato fuori dal suo posto non è un errore (SNZ-209):
    /// va nel suo, o nella griglia. Un aspetto che non si può portare non è
    /// un errore: vale quello di partenza (SNZ-121). Neanche una pila dell'inventario senza posto, fuori dalla griglia o sopra un'altra
    /// (SNZ-198): va nel primo posto libero dove entra, in ordine di lettura, e se non entra da nessuna parte aspetta a terra al campo
    /// base (<see cref="Campaign.BaseCampGround"/>). Le strutture del campo base (SNZ-26) sono di <c>strutture.json</c>, su lotti col nome, e
    /// né un lotto né una struttura si ripetono. Le pile di un deposito (SNZ-216), che sul disco sta col lotto della sua struttura o, se non è
    /// costruita, in <c>structureStores</c>, vanno nella griglia del deposito della loro struttura come quelle dell'inventario; il deposito di
    /// una struttura che nei dati non ne ha più uno aspetta tutto al campo base. In memoria i depositi stanno tutti in
    /// <see cref="Campaign.StructureStores"/>. Le casse (SNZ-241) sono di <c>raccolta.json</c>, con la chiave, e le loro pile vanno nella griglia
    /// della loro voce come quelle dell'inventario; quelle di una voce che non è più una cassa aspettano al campo base.
    /// </summary>
    public static Result<Campaign> Read(string text, ContentDb content, Action<string>? log = null)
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

        // SNZ-216: i depositi delle strutture non costruite stanno in structureStores, quelli delle costruite col loro lotto.
        RequireNoNull(read.Value.StructureStores ?? [], "structureStores", missing);
        RequireNoNull(read.Value.DungeonMaps ?? [], "dungeonMaps", missing);
        foreach (var (map, index) in (read.Value.DungeonMaps ?? []).Select((map, index) => (map, index)).Where(pair => pair.map is not null))
        {
            if (string.IsNullOrEmpty(map.Dungeon))
            {
                missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"dungeonMaps[{index}].dungeon"));
            }

            RequireNoNull(map.Floors ?? [], $"dungeonMaps[{index}].floors", missing);
        }

        var stores = (read.Value.StructureStores ?? []).Select((store, index) => (Store: store, Field: $"structureStores[{index}]"))
            .Where(pair => pair.Store is not null)
            .Concat((read.Value.BaseCamp?.Plots ?? []).Select((plot, index) => (Plot: plot, Index: index))
                .Where(pair => pair.Plot is { Store: not null })
                .Select(pair => (Store: new StructureStore(pair.Plot.StructureId, pair.Plot.Store!), Field: $"baseCamp.plots[{pair.Index}].store")))
            .ToList();
        foreach (var (store, field) in stores)
        {
            var items = store.Items;
            RequireNoNull(items, Items(field), missing);
            for (var entry = 0; entry < (items?.Count ?? 0); entry++)
            {
                if (items![entry] is { Item: null })
                {
                    missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{Items(field)}[{entry}].item: è null"));
                }
            }
        }

        // SNZ-241: le casse, con la chiave e le pile.
        RequireNoNull(read.Value.Chests ?? [], "chests", missing);
        foreach (var (chest, index) in (read.Value.Chests ?? []).Select((chest, index) => (chest, index)).Where(pair => pair.chest is not null))
        {
            if (string.IsNullOrEmpty(chest.Key))
            {
                missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"chests[{index}].key: è vuota"));
            }

            RequireNoNull(chest.Items, $"chests[{index}].items", missing);
            for (var entry = 0; entry < (chest.Items?.Count ?? 0); entry++)
            {
                if (chest.Items![entry] is { Item: null })
                {
                    missing.Add(new Error(SaveErrorCodes.SaveUnreadable, $"chests[{index}].items[{entry}].item: è null"));
                }
            }
        }

        // SNZ-275: i lavori a mano aperti dopo la colata.
        RequireNoNull(read.Value.OpenHandwork ?? [], "openHandwork", missing);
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

            if (character.JobExperience < 0)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.jobExperience: {character.JobExperience.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
            }

            CheckClasses(content, character.Classes ?? [], $"{field}.classes", unknown);
            CheckQuests(character.Quests ?? CampaignQuests.None, $"{field}.quests", unknown);
            CheckRun(content, character.Run, $"{field}.run", unknown);
            Check(content, character.Race, $"{field}.race", unknown);
            Check(content, character.CharacterClass, $"{field}.characterClass", unknown);
            Check(content, character.Job, $"{field}.job", unknown);
            for (var entry = 0; entry < character.Inventory.Count; entry++)
            {
                CheckStack(content, character.Inventory[entry].Item, $"{field}.inventory[{entry}].item", unknown);
            }

            foreach (var (slot, stack) in character.Equipment.Worn)
            {
                CheckWorn(content, stack, $"{field}.equipment.{EquipmentSlots.Name(slot)}", unknown);
            }
        }

        // SNZ-42: ciò che porta un corpo si rilegge come ciò che porta un personaggio; SNZ-214: quello di un nemico ha la sua specie e il suo stadio.
        var corpses = Corpses.Of(read.Value);
        for (var index = 0; index < corpses.Count; index++)
        {
            CheckEnemy(content, corpses[index].Enemy, $"corpses[{index}].enemy", unknown);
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

        for (var index = 0; index < stores.Count; index++)
        {
            var (store, field) = stores[index];
            if (!field.EndsWith(".store", StringComparison.Ordinal))
            {
                Check(content, store.StructureId, $"{field}.structureId", unknown);
            }

            for (var item = 0; item < store.Items.Count; item++)
            {
                CheckStack(content, store.Items[item].Item, $"{Items(field)}[{item}].item", unknown);
            }
        }

        var chests = read.Value.Chests ?? [];
        for (var index = 0; index < chests.Count; index++)
        {
            Check(content, chests[index].GatheringId, $"chests[{index}].gatheringId", unknown);
            for (var item = 0; item < chests[index].Items.Count; item++)
            {
                CheckStack(content, chests[index].Items[item].Item, $"chests[{index}].items[{item}].item", unknown);
            }
        }

        var open = read.Value.OpenHandwork ?? [];
        for (var index = 0; index < open.Count; index++)
        {
            Check(content, open[index].StructureId, $"openHandwork[{index}].structureId", unknown);
            Check(content, open[index].RecipeId, $"openHandwork[{index}].recipeId", unknown);
        }

        CheckBaseCamp(content, read.Value.BaseCamp ?? CampaignBaseCamp.Empty, unknown);
        if (unknown.Count > 0)
        {
            return Result<Campaign>.Failure(unknown);
        }

        // SNZ-121: un aspetto che manca, rovinato o di un vestito che non c'è più non costa la partita.
        // SNZ-198: neanche una pila senza un posto giusto nella griglia: si rimette a posto, o a terra al campo base.
        var leftOver = new List<ItemStack>(ground);
        var characterGrid = (content.Parameters.Inventory.Width, content.Parameters.Inventory.Height);
        var placedCharacters = characters.Select(character => InOwnSlots(content, character)).Select(character => character with
        {
            Appearance = Appearances.OrStarting(content, character.Appearance),
            Classes = RefundVanishedNodes(content, character, log),
            Quests = WithoutVanishedQuests(content, character, log),
            Inventory = InGrid(content, characterGrid, character.Inventory, leftOver),
        }).ToList();
        return Result<Campaign>.Success(read.Value with
        {
            StructureStores = InStores(content, stores.Select(pair => pair.Store), leftOver),
            Chests = InChests(content, chests, leftOver),
            Time = MorningIfNeverRun(read.Value.Time, content),
            Corpses = corpses,
            Characters = placedCharacters,
            BaseCampGround = leftOver,
            BaseCamp = read.Value.BaseCamp is { } baseCamp ? baseCamp with { Plots = baseCamp.Plots.Select(plot => plot with { Store = null }).ToList() } : CampaignBaseCamp.Empty,
            DungeonMaps = [.. (read.Value.DungeonMaps ?? []).Select(map => map with { Floors = [.. (map.Floors ?? []).Select(floor => floor with { Areas = floor.Areas ?? [] })] })],
            OpenHandwork = open,
        });
    }

    /// <summary>
    /// SNZ-209: ogni pezzo indossato nel posto che dicono i suoi dati. Uno che sta nel posto di un altro (l'elmo che nella versione 11 era
    /// «l'armatura», o un oggetto a cui i dati hanno cambiato posto) va nel suo, se è libero; se no nella griglia, senza un posto, e da lì
    /// dove entra (<see cref="InGrid"/>). Chi è già al suo posto non si sposta.
    /// </summary>
    private static CampaignCharacter InOwnSlots(ContentDb content, CampaignCharacter character)
    {
        var equipment = character.Equipment;
        var astray = equipment.Worn.Where(worn => content.Items.Get(worn.Stack.ItemId).Slot != worn.Slot).ToList();
        if (astray.Count == 0)
        {
            return character;
        }

        var homeless = new List<PlacedStack>();
        equipment = astray.Aggregate(equipment, (current, worn) => current.With(worn.Slot, null));
        foreach (var (_, stack) in astray)
        {
            var own = content.Items.Get(stack.ItemId).Slot!.Value;
            if (equipment[own] is null)
            {
                equipment = equipment.With(own, stack);
            }
            else
            {
                homeless.Add(new PlacedStack(null, null, stack));
            }
        }

        return character with { Equipment = equipment, Inventory = [.. character.Inventory, .. homeless] };
    }

    /// <summary>
    /// Le pile dell'inventario nella griglia dei parametri (SNZ-198): prima, nel loro ordine, quelle che hanno un posto dove entrano;
    /// poi le altre nel primo posto libero dove entrano, in ordine di lettura. Quelle che non entrano vanno in <paramref name="leftOver"/>.
    /// </summary>
    private static List<PlacedStack> InGrid(ContentDb content, (int Width, int Height) bounds, IReadOnlyList<PlacedStack> inventory, List<ItemStack> leftOver)
    {
        var grid = new CellGrid(bounds.Width, bounds.Height);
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

    /// <summary>
    /// I depositi nelle griglie delle loro strutture (SNZ-216), uno per struttura nell'ordine del file (due voci della stessa struttura
    /// diventano una): le pile come quelle dell'inventario (<see cref="InGrid"/>). Il deposito di una struttura che non ne ha più uno va
    /// tutto in <paramref name="leftOver"/>.
    /// </summary>
    private static List<StructureStore> InStores(ContentDb content, IEnumerable<StructureStore> stores, List<ItemStack> leftOver)
    {
        var placed = new List<StructureStore>();
        foreach (var group in stores.GroupBy(store => store.StructureId))
        {
            var items = group.SelectMany(store => store.Items).ToList();
            if (content.Structures.Get(group.Key).Store is not { } size)
            {
                leftOver.AddRange(items.Select(entry => entry.Item));
                continue;
            }

            placed.Add(new StructureStore(group.Key, InGrid(content, (size.Width, size.Height), items, leftOver)));
        }

        return placed;
    }

    /// <summary>
    /// Le casse nelle griglie delle loro voci (SNZ-241), una per chiave nell'ordine del file (due voci della stessa chiave diventano una, con
    /// la voce e la settimana della prima): le pile come quelle dell'inventario (<see cref="InGrid"/>). Le pile di una voce che non è più una
    /// cassa vanno tutte in <paramref name="leftOver"/>.
    /// </summary>
    private static List<CampaignChest> InChests(ContentDb content, IEnumerable<CampaignChest> chests, List<ItemStack> leftOver)
    {
        var placed = new List<CampaignChest>();
        foreach (var group in chests.GroupBy(chest => chest.Key, StringComparer.Ordinal))
        {
            var first = group.First();
            var items = group.SelectMany(chest => chest.Items).ToList();
            if (content.Gatherings.Get(first.GatheringId).Store is not { } size)
            {
                leftOver.AddRange(items.Select(entry => entry.Item));
                continue;
            }

            placed.Add(first with { Items = InGrid(content, (size.Width, size.Height), items, leftOver) });
        }

        return placed;
    }

    /// <summary>SNZ-216: le pile del deposito di <paramref name="structure"/>, da scrivere col suo lotto; <c>null</c> se non ne ha.</summary>
    private static IReadOnlyList<PlacedStack>? StoreOf(IReadOnlyList<StructureStore> stores, StructureId structure)
    {
        var items = stores.Where(store => store.StructureId == structure).SelectMany(store => store.Items).ToList();
        return items.Count == 0 ? null : items;
    }

    /// <summary>Il campo delle pile di un deposito: <c>structureStores[i].items</c>, o <c>baseCamp.plots[i].store</c>.</summary>
    private static string Items(string field) => field.EndsWith(".store", StringComparison.Ordinal) ? field : $"{field}.items";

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
    /// Una pila indossata: l'oggetto nei registri, uno che si indossa (un'arma o un'armatura), e uno solo. Il posto non conta qui: un pezzo
    /// fuori dal suo posto lo rimette a posto la lettura (SNZ-209, <see cref="InOwnSlots"/>).
    /// </summary>
    private static void CheckWorn(ContentDb content, ItemStack stack, string field, List<Error> unknown)
    {
        Check(content, stack.ItemId, $"{field}.itemId", unknown);
        if (content.Items.TryGet(stack.ItemId, out var item) && !item.IsEquipment)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.itemId: '{stack.ItemId.Value}' è {item.Kind}, e non si indossa"));
        }

        if (stack.Quantity != 1)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.quantity: {stack.Quantity}, un oggetto indossato è uno solo"));
        }
    }

    // SNZ-214: la specie del nemico di un corpo, e uno dei suoi stadi.
    private static void CheckEnemy(ContentDb content, CorpseEnemy? enemy, string field, List<Error> unknown)
    {
        if (enemy is null)
        {
            return;
        }

        Check(content, enemy.Species, $"{field}.species", unknown);
        if (content.Species.TryGet(enemy.Species, out var species) && species.StageOf(enemy.Stage) is null)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.stage: la specie '{enemy.Species.Value}' non ha lo stadio '{enemy.Stage.Value}'"));
        }
    }

    /// <summary>
    /// SNZ-345: le classi di un personaggio. Una classe che i dati non hanno, ripetuta o con punti negativi, o un nodo ripetuto o con un costo
    /// non positivo, non li scrive il gioco: la partita è illeggibile. Un nodo che l'albero non ha più sì (gli alberi cambiano con gli
    /// aggiornamenti): lo toglie <see cref="RefundVanishedNodes"/>.
    /// </summary>
    private static void CheckClasses(ContentDb content, IReadOnlyList<CampaignClassStanding> classes, string field, List<Error> unknown)
    {
        for (var index = 0; index < classes.Count; index++)
        {
            var standing = classes[index];
            var at = $"{field}[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (standing is null || standing.Unlocked is null)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}: è null o non ha unlocked"));
                continue;
            }

            if (standing.Points < 0)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}.points: {standing.Points.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
            }

            if (classes.Take(index).Any(each => each?.Class == standing.Class))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}.class: '{standing.Class.Value}' ripetuta"));
            }

            if (!content.Contains(standing.Class))
            {
                Check(content, standing.Class, $"{at}.class", unknown);
                continue;
            }

            // SNZ-351: la configurazione della classe; un'abilità sconosciuta lascia il posto vuoto, non costa la partita.
            if (standing.Slots is { } slots && (slots.Count > ClassDef.AbilitySlotCount || slots.Any(slot => slot is { } ability && string.IsNullOrEmpty(ability.Value))))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}.slots: più di {ClassDef.AbilitySlotCount.ToString(CultureInfo.InvariantCulture)} posti, o un'abilità senza ID"));
            }

            var tree = content.Classes.Get(standing.Class);
            for (var entry = 0; entry < standing.Unlocked.Count; entry++)
            {
                var place = $"{at}.unlocked[{entry.ToString(CultureInfo.InvariantCulture)}]";
                if (standing.Unlocked[entry] is not { } unlocked)
                {
                    unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{place}: è null"));
                    continue;
                }

                var node = unlocked.Node;
                if (unlocked.Cost <= 0)
                {
                    unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{place}.cost: {unlocked.Cost.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)"));
                }

                // Un nodo che l'albero non ha più non costa la partita: lo toglie, col rimborso, RefundVanishedNodes.
                if (standing.Unlocked.Take(entry).Any(each => each?.Node == node))
                {
                    unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{place}: nodo '{node.Value}' ripetuto"));
                }
            }
        }
    }

    /// <summary>
    /// SNZ-345 (commento 2689): le classi del personaggio senza i nodi che l'albero della loro classe non ha più; il costo pagato per ognuno torna
    /// ai punti non spesi di quella classe, e una riga nel registro lo dice. Le altre restano come sono.
    /// </summary>
    private static List<CampaignClassStanding> RefundVanishedNodes(ContentDb content, CampaignCharacter character, Action<string>? log)
    {
        var classes = new List<CampaignClassStanding>();
        foreach (var standing in character.Classes ?? [])
        {
            var tree = content.Classes.Get(standing.Class);
            var vanished = standing.Unlocked.Where(node => tree.NodeOf(node.Node) is null).ToList();
            if (vanished.Count == 0)
            {
                classes.Add(standing);
                continue;
            }

            var refund = (int)Math.Min(vanished.Sum(node => (long)node.Cost) + standing.Points, int.MaxValue);
            foreach (var node in vanished)
            {
                log?.Invoke(string.Create(CultureInfo.InvariantCulture,
                    $"[Sanzen] salvataggio: il personaggio {character.CharacterId:D} aveva il nodo '{node.Node.Value}' di '{standing.Class.Value}', che l'albero non ha più: tolto, i suoi {node.Cost} punti tornano alla classe"));
            }

            classes.Add(standing with { Points = refund, Unlocked = [.. standing.Unlocked.Except(vanished)] });
        }

        return classes;
    }

    /// <summary>SNZ-347: la run aperta di un personaggio, se c'è, è di una classe dei dati e non conta piani o nemici negativi.</summary>
    private static void CheckRun(ContentDb content, CampaignClassRun? run, string field, List<Error> unknown)
    {
        if (run is null)
        {
            return;
        }

        if (run.Class.Value is null)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.class: manca"));
        }
        else
        {
            Check(content, run.Class, $"{field}.class", unknown);
        }

        if (run.Floors < 0)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.floors: {run.Floors.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
        }

        if (run.Kills < 0)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.kills: {run.Kills.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
        }
    }

    /// <summary>
    /// SNZ-366: le quest di un personaggio. Le liste ci sono e non hanno null, un conto non è negativo, una quest non è presa due volte. Un annuncio
    /// che <c>quest.json</c> non ha più non è un errore: lo toglie <see cref="WithoutVanishedQuests"/>.
    /// </summary>
    private static void CheckQuests(CampaignQuests quests, string field, List<Error> unknown)
    {
        if (quests.Board is null || quests.Active is null || quests.Done is null)
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}: board, active e done sono liste"));
            return;
        }

        if (quests.Board.Any(id => id.Value is null) || quests.Done.Any(id => id.Value is null))
        {
            unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}: un annuncio è null"));
        }

        for (var index = 0; index < quests.Active.Count; index++)
        {
            var at = $"{field}.active[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (quests.Active[index] is not { Quest.Value: not null } active)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}: è null o non ha quest"));
                continue;
            }

            if (active.Count < 0)
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}.count: {active.Count.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
            }

            if (quests.Active.Take(index).Any(each => each?.Quest == active.Quest))
            {
                unknown.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{at}: quest '{active.Quest.Value}' ripetuta"));
            }
        }
    }

    /// <summary>
    /// SNZ-366: le quest del personaggio senza gli annunci che <c>quest.json</c> non ha più (gli annunci cambiano con gli aggiornamenti), dalla bacheca,
    /// dalle prese e dalle consegnate, con una riga nel registro per ognuno; il resto resta com'è.
    /// </summary>
    private static CampaignQuests WithoutVanishedQuests(ContentDb content, CampaignCharacter character, Action<string>? log)
    {
        var quests = character.Quests ?? CampaignQuests.None;
        bool Known(QuestId quest)
        {
            if (content.Contains(quest))
            {
                return true;
            }

            log?.Invoke(string.Create(CultureInfo.InvariantCulture,
                $"[Sanzen] salvataggio: il personaggio {character.CharacterId:D} aveva l'annuncio '{quest.Value}', che i dati non hanno più: tolto"));
            return false;
        }

        return quests with
        {
            Board = [.. quests.Board.Where(Known)],
            Active = [.. quests.Active.Where(active => Known(active.Quest))],
            Done = [.. quests.Done.Where(Known)],
        };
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
