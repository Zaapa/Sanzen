using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Save;

namespace Sanzen.Tests;

/// <summary>
/// T-008 col motore: i salvataggi nella cartella data da <see cref="SaveLocation"/> (quella di prova,
/// passata da strumenti/test-game). Una partita nuova compare nell'elenco, si salva e si ricarica
/// uguale con un archivio nuovo, e un file danneggiato accanto non impedisce di caricarla.
/// </summary>
public static class SaveCheck
{
    /// <param name="dataDirectory">La cartella dei dati del gioco, da cui si prende <c>parametri.json</c>.</param>
    public static List<string> Run(string dataDirectory)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            // Senza la cartella di prova non si scrive niente: user:// potrebbe essere quella della persona.
            failures.Add($"salvataggi: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
        try
        {
            RoundTrip(new DiskSaveStorage(folder), dataDirectory, failures);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        return failures;
    }

    private static void RoundTrip(DiskSaveStorage storage, string dataDirectory, List<string> failures)
    {
        var content = ContentLoader.Load(MemoryContentSource.WithEmptyFiles(dataDirectory, new Dictionary<string, string>
        {
            ["oggetti.json"] = """{ "entries": [ { "id": "iron_sword", "kind": "weapon", "slot": "weapon" }, { "id": "leather_armor", "kind": "armor", "slot": "chest" } ] }""",
            ["razze.json"] = """{ "entries": [ { "id": "human" } ] }""",
            ["classi.json"] = """{ "entries": [ { "id": "warrior" } ] }""",
            ["job.json"] = """{ "entries": [ { "id": "blacksmith" } ] }""",
            ["strutture.json"] = """{ "entries": [] }""",
            ["mercanti.json"] = """{ "entries": [ { "id": "blacksmith" }, { "id": "herbalist" } ] }""",
        })).Value;
        var now = DateTimeOffset.Now;
        var created = new CampaignStore(storage, content).Create(Guid.NewGuid(), "Prova T-008", "test", now);
        if (!created.IsSuccess)
        {
            failures.Add($"salvataggi: la partita nuova non si crea ({created.Errors[0]})");
            return;
        }

        var listed = new CampaignStore(storage, content).List();
        if (!listed.Any(entry => entry.Campaign?.Name == "Prova T-008"))
        {
            failures.Add("salvataggi: la partita nuova non compare nell'elenco");
        }

        var member = Guid.NewGuid();
        var location = new CharacterLocation("base_camp", 1.5f, 0f, -2.25f);
        var played = created.Value with
        {
            Time = new CampaignTime(5, 30, 5790),
            Members = [new CampaignMember(member, "Prova")],
            Characters =
            [
                new CampaignCharacter(Guid.NewGuid(), member, "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"),
                    [new PlacedStack(1, 0, new ItemStack(Guid.NewGuid(), new ItemId("iron_sword"), 1))],
                    new CampaignEquipment(Chest: new ItemStack(Guid.NewGuid(), new ItemId("leather_armor"), 1)), location, Level: 1, Experience: 0),
            ],
        };
        var saved = new CampaignStore(storage, content).Save(played, now.AddMinutes(1));
        if (!saved.IsSuccess)
        {
            failures.Add($"salvataggi: la partita non si salva ({saved.Errors[0]})");
            return;
        }

        storage.WriteAllText(CampaignStore.PathOf(Guid.NewGuid()), "{ rotto");

        var reloaded = new CampaignStore(storage, content).Load(played.CampaignId);
        if (!reloaded.IsSuccess)
        {
            failures.Add($"salvataggi: la partita salvata non si ricarica ({reloaded.Errors[0]})");
            return;
        }

        var character = reloaded.Value.Characters.Single();
        if (reloaded.Value.Time.GameDay != 5 || character.Location != location
            || !character.Inventory.SequenceEqual(played.Characters[0].Inventory)
            || character.Equipment != played.Characters[0].Equipment)
        {
            failures.Add("salvataggi: dopo il ricaricamento giorno, posizione, inventario o equipaggiamento sono diversi");
        }

        var entries = new CampaignStore(storage, content).List();
        if (entries.Count != 2 || entries.Count(entry => entry.Error?.Code == SaveErrorCodes.SaveUnreadable) != 1)
        {
            failures.Add("salvataggi: il file danneggiato non compare come «non leggibile» accanto alla partita buona");
        }
    }
}
