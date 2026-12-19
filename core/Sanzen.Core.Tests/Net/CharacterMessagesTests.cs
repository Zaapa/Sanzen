using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-011, ARCHITETTURA §6.5 e §11.5: i messaggi del personaggio fra ospite e client (offerta, creazione,
/// rapporto), coi loro numeri di tipo stabili, e la versione del protocollo.
/// </summary>
public sealed class CharacterMessagesTests
{
    private static readonly NetCharacter Character = new(
        Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60"),
        Guid.Parse("6f1c2a4e-0b8d-4c3e-9a51-2d7e8f90ab12"),
        "Aiko",
        "human",
        "warrior",
        "blacksmith",
        [new NetPlacedItem(0, 0, new NetItem(Guid.Parse("a1b2c3d4-e5f6-4789-8abc-def012345678"), "iron_sword", 1, "common"))],
        [new NetWornItem("chest", new NetItem(Guid.Parse("b2c3d4e5-f6a7-4890-9bcd-ef0123456789"), "leather_armor", 1, "common")),
         new NetWornItem("offhand", new NetItem(Guid.Parse("c3d4e5f6-a7b8-4901-8cde-f01234567890"), "wooden_shield", 1, "common"))]);

    [Fact]
    public void TheProtocolVersion_IsFiftyOne_AndAClientOfFiftyIsRefused()
    {
        // SNZ-292 porta la 40, il lavoro a mano (SNZ-275) la 41, gli stati delle abilità (SNZ-298) la 42, l'albero della classe (SNZ-345) la 43, il lavoro a mano
        // dell'alchimista (SNZ-283) la 44, i punti di classe a fine run (SNZ-347) la 45, la bacheca della gilda (SNZ-367) la 46, il bere una pozione (SNZ-383) la 47,
        // il personaggio senza livello né esperienza (SNZ-348) la 48, i passaggi del dungeon chiesti da un client (SNZ-400) la 49, l'estrazione chiesta da un
        // client (SNZ-404) la 50, la classe della run scelta all'altare (SNZ-350) la 51.
        Assert.Equal(51, NetProtocol.Version);
        var host = new HostIdentity("0.1.0", NetProtocol.Version, "impronta");
        var before = new JoinRequest("0.1.0", 50, "impronta", Character.MemberId, "Aiko");

        Assert.Equal(JoinRejection.VersionMismatch, JoinPolicy.Check(before, host, playersInSession: 1));
        Assert.Null(JoinPolicy.Check(before with { ProtocolVersion = NetProtocol.Version }, host, playersInSession: 1));
    }

    [Fact]
    public void TheOffer_CarriesTheCharacter_OrAsksToCreateOne_OrSaysWhyNot()
    {
        var withCharacter = CharacterOffer.Of(Character, new NetPlace("test_play", 4.5f, 0f, -2f), 3);
        var create = CharacterOffer.Create;
        var refused = CharacterOffer.Refused("character_name_empty");

        var read = CharacterOffer.FromBytes(withCharacter.ToBytes());
        Assert.NotNull(read);
        Assert.Equal(Character.CharacterId, read.Character!.CharacterId);
        Assert.Equal(Character.Inventory, read.Character.Inventory);
        Assert.Equal(Character.Equipment, read.Character.Equipment);
        Assert.Equal(new NetPlace("test_play", 4.5f, 0f, -2f), read.Place);
        Assert.Equal(3, read.ProtectionSeconds);
        Assert.True(CharacterOffer.FromBytes(create.ToBytes())!.MustCreate);
        Assert.Equal("character_name_empty", CharacterOffer.FromBytes(refused.ToBytes())!.Refusal);
        Assert.False(CharacterOffer.FromBytes(refused.ToBytes())!.MustCreate);
        Assert.Equal(CharacterOffer.TypeId, withCharacter.ToBytes()[0]);
    }

    [Fact]
    public void TheCreationRequestAndTheReport_GoAndComeBack()
    {
        var request = new CharacterCreateRequest("Aiko", "human", "archer", "alchemist");
        var report = new CharacterReport(Character, 3, [new NetSpill(2, 5)]);

        Assert.Equal(request, CharacterCreateRequest.FromBytes(request.ToBytes()));
        Assert.Equal(Character.CharacterId, CharacterReport.FromBytes(report.ToBytes())!.Character.CharacterId);
        Assert.Equal((3, new NetSpill(2, 5)), (CharacterReport.FromBytes(report.ToBytes())!.Applied, CharacterReport.FromBytes(report.ToBytes())!.Spilled[0]));
        Assert.Null(CharacterReport.FromBytes(request.ToBytes()));
        Assert.Null(CharacterCreateRequest.FromBytes(report.ToBytes()));
    }

    [Fact]
    public void TheTypeNumbers_AreStableAndDistinct()
    {
        Assert.Equal(
            [JoinRequest.TypeId, JoinReply.TypeId, CharacterOffer.TypeId, CharacterCreateRequest.TypeId, CharacterReport.TypeId,
                ItemOffer.TypeId, InventoryUpdate.TypeId, PresentCharacters.TypeId,
                AbilityRequest.TypeId, AbilityRefusal.TypeId, HealthUpdate.TypeId, ProgressUpdate.TypeId, AbilityUsed.TypeId, TimeUpdate.TypeId],
            new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 });
    }

    [Fact]
    public void TheRequestToTakeFromACorpse_GoesAndComesBack_AndAnotherMessageIsNotIt()
    {
        var one = new CorpseTake(42, 1, "coin", 15, false);
        var all = new CorpseTake(43, 0, string.Empty, 0, true);

        Assert.Equal(one, CorpseTake.FromBytes(one.ToBytes()));
        Assert.Equal(all, CorpseTake.FromBytes(all.ToBytes()));
        Assert.Equal(17, CorpseTake.TypeId);
        Assert.Equal(CorpseTake.TypeId, one.ToBytes()[0]);
        Assert.Null(CorpseTake.FromBytes(new ItemOffer(1, "coin", 15, null).ToBytes()));
        Assert.Null(ItemOffer.FromBytes(one.ToBytes()));
    }

    [Fact]
    public void TheCombatMessages_GoAndComeBack()
    {
        var request = new AbilityRequest(7, "arrow_shot", 1.2345678f, -0.3f, 0.45f);
        var refusal = new AbilityRefusal(7, "ability_not_ready");
        var hit = new HealthUpdate(Guid.NewGuid(), 12, 30, Character.CharacterId, 5);
        var healed = new HealthUpdate(Character.CharacterId, 80, 110, null, 0);
        var progress = new ProgressUpdate(Character.CharacterId, 45); // SNZ-273: anche l'esperienza del job
        var used = new AbilityUsed(Character.CharacterId, "arrow_shot", 1.2345678f, -0.3f, 0.45f); // SNZ-20: la mira e la carica, per la freccia degli altri

        Assert.Equal(request, AbilityRequest.FromBytes(request.ToBytes()));
        Assert.True(request.IsFinite);
        Assert.Equal(refusal, AbilityRefusal.FromBytes(refusal.ToBytes()));
        Assert.Equal(hit, HealthUpdate.FromBytes(hit.ToBytes()));
        Assert.Equal(healed, HealthUpdate.FromBytes(healed.ToBytes()));
        var dodged = hit with { Lost = 0, Dodged = true }; // SNZ-113
        Assert.Equal(dodged, HealthUpdate.FromBytes(dodged.ToBytes()));
        var blocked = hit with { Guard = GuardOutcome.Blocked }; // SNZ-190
        var parried = hit with { Lost = 0, Guard = GuardOutcome.Parried };
        Assert.Equal(blocked, HealthUpdate.FromBytes(blocked.ToBytes()));
        Assert.Equal(parried, HealthUpdate.FromBytes(parried.ToBytes()));
        Assert.Null(HealthUpdate.FromBytes((hit with { Guard = (GuardOutcome)7 }).ToBytes()));
        Assert.Equal(progress, ProgressUpdate.FromBytes(progress.ToBytes()));
        Assert.Equal(45, ProgressUpdate.FromBytes(progress.ToBytes())!.JobExperience);
        Assert.Equal(0, ProgressUpdate.FromBytes(new ProgressUpdate(Character.CharacterId).ToBytes())!.JobExperience);
        Assert.Equal(used, AbilityUsed.FromBytes(used.ToBytes()));
        Assert.True(used.IsFinite);
        Assert.Null(AbilityRequest.FromBytes(refusal.ToBytes()));
    }

    // SNZ-203: il KO viaggia con la vita, coi secondi che restano; un KO con della vita, o di secondi che non sono un numero, non si legge.
    // La richiesta di rianimare va e torna, con il suo numero di tipo.
    [Fact]
    public void TheKnockout_TravelsWithTheHealth_AndTheRescueRequestGoesAndComesBack()
    {
        var down = new HealthUpdate(Character.CharacterId, 0, 110, Guid.NewGuid(), 12, Down: 29.5);
        Assert.Equal(down, HealthUpdate.FromBytes(down.ToBytes()));
        Assert.True(down.IsDown);
        Assert.False((down with { Down = 0 }).IsDown);
        Assert.Null(HealthUpdate.FromBytes((down with { Health = 3 }).ToBytes()));
        Assert.Null(HealthUpdate.FromBytes((down with { Down = -1 }).ToBytes()));
        var helped = down with { RescuedBy = Guid.NewGuid() };
        Assert.Equal(helped, HealthUpdate.FromBytes(helped.ToBytes()));
        Assert.Null(HealthUpdate.FromBytes((helped with { Down = 0 }).ToBytes())); // chi non è KO non si rianima
        var json = System.Text.Encoding.UTF8.GetBytes($"{{\"combatantId\":\"{Character.CharacterId:D}\",\"health\":0,\"max\":10,\"hitBy\":null,\"lost\":0,\"dodged\":false,\"guard\":0,\"down\":1e999}}");
        Assert.Null(HealthUpdate.FromBytes([HealthUpdate.TypeId, .. json]));

        var rescue = new RescueRequest(Character.CharacterId, true);
        Assert.Equal(rescue, RescueRequest.FromBytes(rescue.ToBytes()));
        Assert.Equal(19, RescueRequest.TypeId);
        Assert.Null(RescueRequest.FromBytes(down.ToBytes()));
    }

    // SNZ-27: la richiesta di lavorare una ricetta va e torna, col suo numero di tipo; senza ricetta non si legge.
    [Fact]
    public void TheCraftRequestGoesAndComesBack()
    {
        var craft = new CraftRequest("iron_helmet");

        Assert.Equal(craft, CraftRequest.FromBytes(craft.ToBytes()));
        Assert.Equal(21, CraftRequest.TypeId);
        Assert.Null(CraftRequest.FromBytes(new RescueRequest(Character.CharacterId, true).ToBytes()));
        Assert.Null(CraftRequest.FromBytes([CraftRequest.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"recipeId\":\"\"}")]));
        Assert.Null(CraftRequest.FromBytes([CraftRequest.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"recipeId\":null}")]));
    }

    // SNZ-216: prendere dal deposito e il deposito com'è vanno e tornano coi loro numeri di tipo; senza struttura od oggetto non si leggono.
    [Fact]
    public void TheStoreMessagesGoAndComeBack()
    {
        var take = new StoreTake("forge", 7, "iron_helmet", 1);
        var contents = new StoreContents("forge", [new NetPlacedItem(1, 0, new NetItem(Guid.Parse("b2c3d4e5-f6a7-4890-9bcd-ef0123456789"), "iron_helmet", 1, "common"))]);

        Assert.Equal((26, 27), (StoreTake.TypeId, StoreContents.TypeId));
        Assert.Equal(take, StoreTake.FromBytes(take.ToBytes()));
        var back = StoreContents.FromBytes(contents.ToBytes());
        Assert.Equal(contents.StructureId, back!.StructureId);
        Assert.Equal(contents.Items, back.Items);
        Assert.Null(StoreTake.FromBytes(contents.ToBytes()));
        Assert.Null(StoreTake.FromBytes([StoreTake.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"structureId\":\"\",\"slot\":0,\"itemId\":\"x\",\"quantity\":1}")]));
        Assert.Null(StoreContents.FromBytes([StoreContents.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"structureId\":\"forge\",\"items\":null}")]));
    }

    // SNZ-241: le richieste a una cassa e la cassa com'è vanno e tornano, coi loro numeri di tipo; una richiesta senza cassa, con un gesto
    // che non c'è o che prende senza dire che cosa non si legge, e nemmeno una cassa senza griglia o con una pila vuota.
    [Fact]
    public void TheChestMessagesGoAndComeBack()
    {
        var open = new ChestRequest("campo_base/Breakable/19/1/72", ChestAct.Open, 0, string.Empty, 0);
        var put = new ChestRequest("campo_base/Breakable/19/1/72", ChestAct.Put, 3, "coin", 12);
        var contents = new ChestContents("campo_base/Breakable/19/1/72", "crate", 6, 4, [new NetPlacedItem(2, 1, new NetItem(Guid.Parse("b2c3d4e5-f6a7-4890-9bcd-ef0123456789"), "coin", 12, "common"))]);

        Assert.Equal((29, 30), (ChestRequest.TypeId, ChestContents.TypeId));
        Assert.Equal(open, ChestRequest.FromBytes(open.ToBytes()));
        Assert.Equal(put, ChestRequest.FromBytes(put.ToBytes()));
        var back = ChestContents.FromBytes(contents.ToBytes());
        Assert.Equal((contents.Key, contents.GatheringId, contents.Width, contents.Height), (back!.Key, back.GatheringId, back.Width, back.Height));
        Assert.Equal(contents.Items, back.Items);
        Assert.Null(ChestRequest.FromBytes(contents.ToBytes()));
        Assert.Null(ChestRequest.FromBytes((put with { Key = string.Empty }).ToBytes()));
        Assert.Null(ChestRequest.FromBytes((put with { ItemId = string.Empty }).ToBytes()));
        Assert.Null(ChestRequest.FromBytes((put with { Act = (ChestAct)9 }).ToBytes()));
        Assert.Null(ChestContents.FromBytes((contents with { Width = 0 }).ToBytes()));
        Assert.Null(ChestContents.FromBytes([ChestContents.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"key\":\"a\",\"gatheringId\":\"crate\",\"width\":1,\"height\":1,\"items\":null}")]));
    }

    // SNZ-298: gli stati vanno e tornano col loro numero di tipo, e il colpo della bruciatura con la vita; tempi non numerici, negativi o troppo lunghi,
    // cariche fuori misura, o chi protegge senza la protezione non si leggono.
    [Fact]
    public void TheStatusesGoAndComeBack_AndTheBurnTravelsWithTheHealth()
    {
        var protector = Guid.NewGuid();
        var update = new StatusUpdate(Guid.NewGuid(), 2.5, 4, 0, 6, 1.5, 2, 3.5, 4, protector);

        Assert.Equal(38, StatusUpdate.TypeId);
        Assert.Equal(update, StatusUpdate.FromBytes(update.ToBytes()));
        Assert.Null(StatusUpdate.FromBytes((update with { Burn = -1 }).ToBytes()));
        Assert.Null(StatusUpdate.FromBytes((update with { Frozen = 1e9 }).ToBytes()));
        Assert.Null(StatusUpdate.FromBytes((update with { Chill = -1 }).ToBytes()));
        Assert.Null(StatusUpdate.FromBytes((update with { Sheltered = 0 }).ToBytes()));
        Assert.Null(StatusUpdate.FromBytes(new HealthUpdate(Guid.NewGuid(), 1, 2, null, 0).ToBytes()));

        var burn = new HealthUpdate(Guid.NewGuid(), 18, 30, protector, 2, Burn: true);
        Assert.Equal(burn, HealthUpdate.FromBytes(burn.ToBytes()));
        var covered = new HealthUpdate(Guid.NewGuid(), 30, 30, protector, 0, Guard: GuardOutcome.Covered);
        Assert.Equal(covered, HealthUpdate.FromBytes(covered.ToBytes()));
    }

    // SNZ-254: l'avviso della grande cassa va e torna col suo numero di tipo; senza cassa, vuoto, o con un oggetto senza nome o senza
    // quantità non si legge.
    [Fact]
    public void TheDepositNoticeGoesAndComesBack()
    {
        var notice = new DepositNotice("campo_base/GroupChest/37/1/33", [new NetItemCount("iron_ore", 12), new NetItemCount("healing_herb", 3)], [new NetItemCount("healing_potion", 2)]);

        Assert.Equal(31, DepositNotice.TypeId);
        var back = DepositNotice.FromBytes(notice.ToBytes());
        Assert.Equal(notice.Key, back!.Key);
        Assert.Equal(notice.Deposited, back.Deposited);
        Assert.Equal(notice.Left, back.Left);
        Assert.Null(DepositNotice.FromBytes((notice with { Key = string.Empty }).ToBytes()));
        Assert.Null(DepositNotice.FromBytes((notice with { Deposited = [], Left = [] }).ToBytes()));
        Assert.Null(DepositNotice.FromBytes((notice with { Left = [new NetItemCount("healing_potion", 0)] }).ToBytes()));
        Assert.Null(DepositNotice.FromBytes((notice with { Left = [new NetItemCount(string.Empty, 1)] }).ToBytes()));
        Assert.Null(DepositNotice.FromBytes(new ChestRequest("a", ChestAct.Open, 0, string.Empty, 0).ToBytes()));
    }

    // SNZ-26: la richiesta di costruire su un lotto e le strutture del campo base vanno e tornano, coi loro numeri di tipo; una richiesta
    // senza lotto o senza struttura non si legge, e nemmeno un elenco con un buco.
    [Fact]
    public void TheBuildRequestAndTheBaseCamp_GoAndComeBack()
    {
        var build = new BuildRequest("18_38", "forge");
        var camp = new BaseCampUpdate([new NetPlot("18_38", "forge"), new NetPlot("58_58", "laboratory")]);

        Assert.Equal(build, BuildRequest.FromBytes(build.ToBytes()));
        Assert.Equal(camp.Plots, BaseCampUpdate.FromBytes(camp.ToBytes())!.Plots);
        Assert.Empty(BaseCampUpdate.FromBytes(new BaseCampUpdate([]).ToBytes())!.Plots);
        Assert.Equal((24, 25), (BuildRequest.TypeId, BaseCampUpdate.TypeId));
        Assert.Null(BuildRequest.FromBytes(new CraftRequest("iron_helmet").ToBytes()));
        Assert.Null(BuildRequest.FromBytes([BuildRequest.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"plotId\":\"\",\"structureId\":\"forge\"}")]));
        Assert.Null(BuildRequest.FromBytes([BuildRequest.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"plotId\":\"18_38\"}")]));
        Assert.Null(BaseCampUpdate.FromBytes([BaseCampUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"plots\":[null]}")]));
        Assert.Null(BaseCampUpdate.FromBytes([BaseCampUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"plots\":[{\"plotId\":\"18_38\"}]}")]));
    }

    // SNZ-243: la mappa del gruppo nei dungeon va dall'ospite ai client intera; una illeggibile il client la scarta.
    [Fact]
    public void TheDungeonMap_GoesAndComesBack_AndABrokenOneIsNotRead()
    {
        var map = new DungeonMapUpdate([new NetDungeonMap("primo_dungeon", 3, [new NetFloorMap(1, [0, 2, 5]), new NetFloorMap(2, [0])])]);

        var read = DungeonMapUpdate.FromBytes(map.ToBytes())!;

        Assert.Equal(28, DungeonMapUpdate.TypeId);
        Assert.Equal(("primo_dungeon", 3L), (read.Dungeons[0].Dungeon, read.Dungeons[0].Week));
        Assert.Equal([0, 2, 5], read.Dungeons[0].Floors[0].Areas);
        Assert.Equal([0], read.Dungeons[0].Floors[1].Areas);
        Assert.Empty(DungeonMapUpdate.FromBytes(new DungeonMapUpdate([]).ToBytes())!.Dungeons);
        Assert.Null(DungeonMapUpdate.FromBytes(new BaseCampUpdate([]).ToBytes()));
        Assert.Null(DungeonMapUpdate.FromBytes([DungeonMapUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"dungeons\":[{\"dungeon\":\"\",\"week\":1,\"floors\":[]}]}")]));
        Assert.Null(DungeonMapUpdate.FromBytes([DungeonMapUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"dungeons\":[{\"dungeon\":\"d\",\"week\":1,\"floors\":[{\"floor\":1,\"areas\":[-1]}]}]}")]));
        Assert.Null(DungeonMapUpdate.FromBytes([DungeonMapUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"dungeons\":[null]}")]));
    }

    // SNZ-94: senza una vita massima la barra del compagno non si può fare; il client scarta il messaggio.
    [Theory]
    [InlineData(10, 0, false)]
    [InlineData(10, -5, false)]
    [InlineData(-1, 30, false)]
    [InlineData(0, 1, true)]
    public void AHealthWithoutAMaximum_IsNotRead(int health, int max, bool isRead)
    {
        var update = new HealthUpdate(Character.CharacterId, health, max, null, 0);

        Assert.Equal(isRead ? update : null, HealthUpdate.FromBytes(update.ToBytes()));
    }

    [Theory]
    [InlineData("1e99", "0", "1")]
    [InlineData("0", "-1e99", "1")]
    [InlineData("0", "0", "1e99")] // SNZ-20: anche la carica
    public void AnAimOutOfTheNumbers_IsReadButIsNotFinite(string yaw, string pitch, string draw)
    {
        var json = System.Text.Encoding.UTF8.GetBytes($"{{\"number\":1,\"abilityId\":\"basic_strike\",\"yaw\":{yaw},\"pitch\":{pitch},\"draw\":{draw}}}");
        var used = System.Text.Encoding.UTF8.GetBytes($"{{\"characterId\":\"{Character.CharacterId:D}\",\"abilityId\":\"basic_strike\",\"yaw\":{yaw},\"pitch\":{pitch},\"draw\":{draw}}}");

        Assert.False(AbilityRequest.FromBytes([AbilityRequest.TypeId, .. json])!.IsFinite);
        Assert.False(AbilityUsed.FromBytes([AbilityUsed.TypeId, .. used])!.IsFinite);
    }

    // SNZ-20: una richiesta senza la carica è della versione di prima, e non si legge.
    [Fact]
    public void ARequestWithoutTheDraw_IsNotRead()
    {
        var json = System.Text.Encoding.UTF8.GetBytes("{\"number\":1,\"abilityId\":\"arrow_shot\",\"yaw\":0,\"pitch\":0}");

        Assert.Null(AbilityRequest.FromBytes([AbilityRequest.TypeId, .. json]));
    }

    [Fact]
    public void TheItemMessages_GoAndComeBack()
    {
        var give = new ItemOffer(2, "iron_ore", 5, Character.CharacterId);
        var drop = new ItemOffer(0, "iron_sword", 1, null);
        var taken = new InventoryUpdate(4, 2, new NetItem(Guid.NewGuid(), "iron_ore", 3, "common"), true, "companion_full");
        var refused = new InventoryUpdate(0, null, null, true, "give_too_far");
        var present = new PresentCharacters(
        [
            new PresentCharacter(1, Character.CharacterId, "Aiko", true, "warrior"),
            new PresentCharacter(2, Character.MemberId, "Bruna", false, "una classe che non c'è"), // la legge lo stesso: chi veste non le dà pezzi
        ]);

        Assert.Equal(give, ItemOffer.FromBytes(give.ToBytes()));
        Assert.Equal(drop, ItemOffer.FromBytes(drop.ToBytes()));
        Assert.Equal(taken, InventoryUpdate.FromBytes(taken.ToBytes()));
        Assert.Equal(refused, InventoryUpdate.FromBytes(refused.ToBytes()));
        Assert.Equal(present.Characters, PresentCharacters.FromBytes(present.ToBytes())!.Characters);
        Assert.Null(ItemOffer.FromBytes(taken.ToBytes()));
    }

    // SNZ-272: il grado viaggia con la pila, come testo; un messaggio con una pila senza grado non si legge.
    [Fact]
    public void TheGradeTravelsWithThePile_AndAPileWithoutItIsNotRead()
    {
        var update = new InventoryUpdate(5, null, new NetItem(Guid.Parse("a1b2c3d4-e5f6-4789-8abc-def012345678"), "forged_sword", 1, "masterwork"), true, null);
        var bytes = update.ToBytes();
        var json = System.Text.Encoding.UTF8.GetString(bytes, 1, bytes.Length - 1);

        Assert.Equal(update, InventoryUpdate.FromBytes(bytes));
        Assert.Contains("\"grade\":\"masterwork\"", json, StringComparison.Ordinal);
        Assert.Null(InventoryUpdate.FromBytes([InventoryUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes(json.Replace(",\"grade\":\"masterwork\"", string.Empty, StringComparison.Ordinal))]));
    }

    [Fact]
    public void ThePresentCharacters_CarryThePiecesTheyWear()
    {
        var present = new PresentCharacters([new PresentCharacter(1, Character.CharacterId, "Aiko", true, "warrior", null, ["iron_helmet", "wooden_shield"])]);

        var read = Assert.Single(PresentCharacters.FromBytes(present.ToBytes())!.Characters);

        Assert.Equal(["iron_helmet", "wooden_shield"], read.Worn!);
    }

    [Fact]
    public void AFullInventory_FitsInAMessage()
    {
        var full = Character with { Inventory = [.. Enumerable.Range(0, 60).Select(cell => new NetPlacedItem(cell % 10, cell / 10, new NetItem(Guid.NewGuid(), "healing_herb", 99, "common")))] };

        Assert.NotNull(CharacterReport.FromBytes(new CharacterReport(full, 0, []).ToBytes()));
    }
}
