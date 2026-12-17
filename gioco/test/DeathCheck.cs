using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della morte (SNZ-42), dalla scena principale coi dati veri e i comandi di prova, da soli: il personaggio, con pozioni, monete e
/// un'arma indosso, va nella stanza del dungeon di prova (F6) e un nemico lo uccide. La stanza sta nella scena di prova (luogo <c>test_play</c>, che
/// non è un dungeon): per le regole della morte è la regione. Resta il corpo, dov'è caduto, con tutto ciò che aveva; la partita salvata lo dice,
/// col personaggio vuoto, livello ed esperienza com'erano, e già al letto (chi esce da morto rientra rinato). Prima del tempo del parametro resta
/// morto; dopo rinasce a vita piena accanto a un letto del campo base, vuoto, e ci resta in piedi. La stanza resta com'è, col nemico vivo e il
/// corpo. Il corpo non si vede finché il personaggio è lì a terra, poi sì. Rinato, il proprio corpo si svuota (SNZ-43) solo da vicino: dal
/// campo base non si prende niente; tornato accanto al corpo lo vede fra quelli a portata, l'unico invito dice «Fruga il corpo di Prova» ed E
/// apre la sua lista, col focus sulla prima pila; ne prende le pozioni, che il corpo non porta più
/// (rinasce con un numero nuovo, e la partita salvata lo dice), e una seconda richiesta sullo stesso corpo trova «già preso». Lontano dal
/// corpo lascia le pozioni a terra: l'invito dice di raccoglierle ed E le raccoglie. Dopo i giorni del
/// parametro il corpo, con ciò che gli resta, sparisce, anche dalla partita salvata, come fuori dal dungeon. Che nel dungeon il corpo resti lo prova il livello 1 (<c>CorpsesTests</c>): un dungeon vero non c'è ancora (SNZ-41).
/// </summary>
public static class DeathCheck
{
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Coin = new("coin");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("morte: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await DieInTheDungeon(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task DieInTheDungeon(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"morte: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterClass = content.Classes.All.Where(definition => CombatCheck.IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).First();
        var weapon = content.Items.All.First(item => item.Kind == ItemKind.Weapon && item.ClassTags.All(characterClass.Tags.Contains));
        var characterId = Guid.NewGuid();
        var created = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-42", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 3f))).Value;
        var carried = created.Characters[0] with
        {
            Inventory = [new PlacedStack(0, 0, new ItemStack(Guid.NewGuid(), Potion, 2)), new PlacedStack(2, 0, new ItemStack(Guid.NewGuid(), Coin, 15))],
            Equipment = new CampaignEquipment(Weapon: new ItemStack(Guid.NewGuid(), weapon.Id, 1)),
            Level = 2,
            Experience = 130,
        };
        var campaign = created with { Characters = [carried] };
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        // Nella stanza del dungeon di prova (per la morte, regione), con un nemico che lo uccide.
        var samples = play.GetNode<StyleSamples>("StyleSamples");
        samples.Go(dungeon: true);
        await Physics(host, 5);
        var room = samples.Shown;
        Expect(room?.Name == "SampleDungeon", $"F6 non apre il dungeon di prova ({room?.Name})");
        var deathAt = play.Player.GlobalPosition;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First();
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), deathAt + new Vector3(0f, 0f, -3f), 0f);
        await Physics(host, 2);
        if (foe is null)
        {
            Expect(false, "il nemico non nasce nel dungeon di prova");
            return;
        }

        foe.Patrol = [];
        var bed = main.BedOf(characterId);
        Expect(bed.LocationId != "test_play" && main.PointOf(bed).DistanceTo(play.Player.GlobalPosition) > 100f, $"il letto ({bed}) non è del campo base");
        Damage.Deal(foe.Combatant, hero, hero.Health.Max * 10, main.Simulation.Events.Publish);
        await Physics(host, 3);

        // Morto: il corpo dov'è caduto, ma finché lui è lì a terra non si vede; addosso niente; la partita salvata lo dice.
        var corpses = Corpses(play);
        Expect(hero.Health.IsDead && play.Player.IsDead, $"a vita zero non muore ({hero.Health.Current})");
        Expect(corpses.Count == 1 && corpses[0].GlobalPosition.DistanceTo(deathAt) < 1f && corpses[0].Look.CharacterId == characterId,
            $"nessun corpo dove è caduto ({corpses.Count} corpi, a {string.Join(", ", corpses.Select(corpse => corpse.GlobalPosition.DistanceTo(deathAt)))} m)");
        Expect(corpses.All(corpse => !corpse.Visible), "il corpo si vede mentre il personaggio è ancora a terra");
        var inMemory = play.Play!.Carried!;
        Expect(inMemory.Inventory.Slots.All(pile => pile is null) && inMemory.Equipment.Weapon is null, "da morto ha ancora qualcosa addosso");
        var saved = store.Load(campaign.CampaignId);
        if (!saved.IsSuccess)
        {
            Expect(false, $"la partita salvata non si rilegge: {string.Join("; ", saved.Errors)}");
            return;
        }

        var dead = saved.Value.Characters.Single();
        var corpse = Sanzen.Core.Save.Corpses.Of(saved.Value).SingleOrDefault();
        Expect(dead.Inventory.Count == 0 && dead.Equipment == CampaignEquipment.Empty && (dead.Level, dead.Experience) == (2, 130),
            $"salvato da morto: inventario {dead.Inventory.Count} pile, arma {dead.Equipment.Weapon?.ItemId}, livello {dead.Level}, esperienza {dead.Experience}");
        Expect(corpse is not null && corpse.Items.Select(stack => stack.ItemInstanceId).Order().SequenceEqual(carried.Inventory.Select(placed => placed.Item).Append(carried.Equipment.Weapon!).Select(stack => stack.ItemInstanceId).Order()),
            $"il corpo salvato non porta pozioni, monete e arma: {string.Join(", ", corpse?.Items.Select(stack => $"{stack.ItemId}×{stack.Quantity}") ?? [])}");
        Expect(dead.Location == bed, $"chi esce da morto non rientra al letto: salvato in {dead.Location}");

        // Prima del tempo del parametro resta morto; poi rinasce al letto, a vita piena e vuoto, e ci resta in piedi.
        var seconds = content.Parameters.Death.RespawnSeconds;
        main.Simulation.Tick(new SimTick(0, seconds - 0.5));
        await Physics(host, 2);
        Expect(hero.Health.IsDead, "rinasce prima del tempo del parametro");
        main.Simulation.Tick(new SimTick(0, 1));
        await Physics(host, 90);
        var spot = main.PointOf(bed);
        Expect(!hero.Health.IsDead && hero.Health.Current == hero.Health.Max && !play.Player.IsDead, $"dopo il tempo non rinasce a vita piena ({hero.Health.Current}/{hero.Health.Max})");
        Expect(play.Player.GlobalPosition.DistanceTo(spot) < 0.6f && play.Places?.Current?.Level.Kind == LevelKind.BaseCamp,
            $"non rinasce accanto al letto: è in {play.Player.GlobalPosition}, il letto in {spot}, luogo {play.Places?.Current?.Name}");
        Expect(inMemory.Inventory.Slots.All(pile => pile is null) && inMemory.Equipment.Weapon is null, "rinato, ha qualcosa addosso");
        var progress = main.Simulation.State.Progression.ProgressOf(characterId);
        Expect((progress.Level, progress.Experience) == (2, 130), $"rinato, livello {progress.Level} ed esperienza {progress.Experience} cambiati");

        // La stanza resta com'è, col nemico vivo e il corpo, che adesso si vede.
        corpses = Corpses(play);
        Expect(GodotObject.IsInstanceValid(room) && room!.IsInsideTree() && samples.Shown == room, "il dungeon di prova non c'è più");
        Expect(GodotObject.IsInstanceValid(foe) && foe.IsInsideTree() && !foe.Combatant.Health.IsDead, "il nemico del dungeon non c'è più");
        Expect(corpses.Count == 1 && corpses[0].Visible && corpses[0].GlobalPosition.DistanceTo(deathAt) < 1f, $"rinato, il corpo non resta nel dungeon o non si vede ({corpses.Count})");

        // SNZ-43: dal campo base il proprio corpo non si svuota; accanto sì, una pila alla volta, e la stessa non si prende due volte.
        var items = play.GetNode<Sanzen.Net.MatchSync>("Match").Items!;
        var answers = new List<string?>();
        items.Answered += answers.Add;
        var first = play.GetNode<Sanzen.Net.MatchSync>("Match").Entities.FirstOrDefault(entity => entity.Value is Corpse).Key;
        items.TakeFromCorpse(first, 0);
        Expect(items.CorpsesInReach().Count == 0 && answers.SequenceEqual([Sanzen.Core.Rules.Inventory.InventoryErrorCodes.PickUpTooFar]) && inMemory.Inventory.Slots.All(pile => pile is null),
            $"dal campo base il corpo è a portata o se ne prende ({items.CorpsesInReach().Count} a portata, risposte {string.Join(", ", answers)})");
        play.Player.GlobalPosition = corpses[0].GlobalPosition + new Vector3(0.6f, 0.05f, 0f);
        await Physics(host, 3);
        var reach = items.CorpsesInReach();
        Expect(reach.Count == 1 && reach[0].Id == first && reach[0].Name == "Prova" && reach[0].Items.Count == 3 && reach[0].Items[0].ItemId == Potion,
            $"accanto al corpo non lo si vede fra quelli a portata ({string.Join("; ", reach.Select(corpse => $"{corpse.Id} {corpse.Name} {corpse.Items.Count}"))})");

        // SNZ-43: accanto al corpo l'invito dice che E lo apre, ed E apre la lista dei suoi oggetti, col focus sul primo.
        var screen = main.Inventory!;
        var bodyText = Fill("interaction.corpse", "Prova");
        var (invite, shown) = Invite(play);
        Expect(invite is not null && shown == bodyText && !bodyText.Contains("interaction.", StringComparison.Ordinal), $"accanto al corpo l'invito è «{shown}», atteso «{bodyText}»");
        await PressInteract(host);
        Expect(screen.Visible && screen.Loot.Visible && screen.Loot.Grid.Tiles.Count == 3 && screen.Loot.Shown?.SlotOf(0) is { } firstCell
            && screen.GetViewport().GuiGetFocusOwner() == screen.Loot.Grid.Cells[firstCell] && invite?.Chosen is null,
            $"E accanto al corpo non apre la sua griglia ({(screen.Visible ? "aperta" : "chiusa")}, {screen.Loot.Grid.Tiles.Count} pile, focus su {screen.GetViewport().GuiGetFocusOwner()?.Name})");
        screen.Toggle();
        answers.Clear();
        items.TakeFromCorpse(first, 0);
        await Physics(host, 2);
        var looted = store.Load(campaign.CampaignId);
        var left = looted.IsSuccess ? Sanzen.Core.Save.Corpses.Of(looted.Value).SingleOrDefault() : null;
        Expect(answers.SequenceEqual([null]) && inMemory.Inventory.Slots.Any(pile => pile?.ItemId == Potion && pile.Quantity == 2)
            && left?.Items.Count == 2 && left.Items.All(stack => stack.ItemId != Potion) && looted.Value.Characters.Single().Inventory.Any(placed => placed.Item.ItemId == Potion),
            $"prese le pozioni: risposte {string.Join(", ", answers)}, addosso {string.Join(", ", inMemory.Inventory.Slots.OfType<object>())}, al corpo salvato {left?.Items.Count} pile");
        var after = items.CorpsesInReach();
        Expect(Corpses(play).Count == 1 && after.Count == 1 && after[0].Id != first && after[0].Items.Count == 2, $"il corpo non rinasce col numero nuovo e due pile ({string.Join("; ", after.Select(corpse => $"{corpse.Id} {corpse.Items.Count}"))})");
        answers.Clear();
        items.TakeFromCorpse(first, 0);
        Expect(answers.SequenceEqual([Sanzen.Core.Rules.Death.CorpseErrorCodes.Changed]) && inMemory.Inventory.Slots.OfType<object>().Count() == 1,
            $"la stessa richiesta due volte passa ({string.Join(", ", answers)})");
        items.Answered -= answers.Add;

        // SNZ-43: lontano dal corpo, accanto a una pila a terra, l'invito dice che E la raccoglie, ed E la raccoglie.
        play.Player.GlobalPosition = Corpses(play)[0].GlobalPosition + new Vector3(3.5f, 0.05f, 0f);
        await Physics(host, 3);
        var potion = inMemory.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == Potion);
        items.Drop(potion);
        await Physics(host, 3);
        var ground = items.GroundInReach();
        var pileText = ground.Count == 1 ? Fill("interaction.pick_up", ItemText.Of(ground[0].Pile)) : "?";
        (invite, shown) = Invite(play);
        Expect(items.CorpsesInReach().Count == 0 && ground.Count == 1 && inMemory.Inventory.Slots.All(pile => pile?.ItemId != Potion) && shown == pileText
            && !pileText.Contains("interaction.", StringComparison.Ordinal), $"accanto alla pila ({ground.Count} a terra) l'invito è «{shown}», atteso «{pileText}»");
        // SNZ-245: il nome della pila si legge solo a portata d'interazione, non da lontano.
        var lying = play.GetNode<Sanzen.Net.MatchSync>("Match").Entities.Values.OfType<GroundItem>().Single();
        Expect(lying.Label.Visible && lying.Label.Text == ItemText.Of(ground[0].Pile), $"accanto alla pila il suo nome non si legge ({lying.Label.Visible}, «{lying.Label.Text}»)");
        var here = play.Player.GlobalPosition;
        play.Player.GlobalPosition = here + new Vector3((float)content.Parameters.Inventory.PickUpDistance + 6f, 0f, 0f);
        await Physics(host, 3);
        Invite(play);
        Expect(!lying.Label.Visible, "da lontano il nome della pila si legge");
        play.Player.GlobalPosition = here;
        await Physics(host, 3);
        Invite(play);
        Expect(lying.Label.Visible, "tornati accanto alla pila il nome non si legge");
        await PressInteract(host);
        await Physics(host, 3);
        Expect(items.GroundInReach().Count == 0 && inMemory.Inventory.Slots.Any(pile => pile?.ItemId == Potion && pile.Quantity == 2) && !screen.Visible,
            $"E accanto alla pila non la raccoglie ({items.GroundInReach().Count} a terra, addosso {string.Join(", ", inMemory.Inventory.Slots.OfType<object>())})");

        // SNZ-43 con SNZ-203: da KO, accanto al corpo e a una pila, l'invito di E non c'è, e raccogliere e frugare hanno un no senza parole.
        play.Player.GlobalPosition = Corpses(play)[0].GlobalPosition + new Vector3(0.6f, 0.05f, 0f);
        await Physics(host, 3);
        items.Drop(inMemory.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == Potion));
        await Physics(host, 3);
        var nearby = items.GroundInReach();
        var body = items.CorpsesInReach();
        (invite, _) = Invite(play);
        Expect(nearby.Count == 1 && body.Count == 1 && invite is not null, $"in piedi accanto al corpo e alla pila non c'è l'invito ({nearby.Count} pile, {body.Count} corpi)");
        var knockout = content.Parameters.Knockout;
        var friend = PlayerCombatants.Create(Guid.NewGuid(), content.Classes.All[0], 1, Sanzen.Core.Rules.Inventory.EquipmentBonus.None, content.Parameters);
        main.Simulation.State.Combat.Add(friend);
        Knockouts.Allow(main.Simulation.State.Combat, knockout);
        var striker = new Combatant(Guid.NewGuid(), CombatTeam.Enemies, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 1 }));
        Damage.Deal(striker, hero, hero.Health.Max * 10, main.Simulation.Events.Publish);
        await Physics(host, 3);
        (invite, shown) = Invite(play);
        Expect(hero.Health.IsDown && !hero.Health.IsDead && invite is null, $"da KO (KO {hero.Health.IsDown}) accanto al corpo e alla pila c'è l'invito: {shown}");
        Expect(items.GroundInReach().Count == 0 && items.CorpsesInReach().Count == 0,
            $"da KO la pila e il corpo sono fra quelli a portata ({items.GroundInReach().Count} pile, {items.CorpsesInReach().Count} corpi)");
        answers.Clear();
        items.Answered += answers.Add;
        items.PickUp(nearby[0].Id);
        await Physics(host, 2);
        items.TakeFromCorpse(body[0].Id, 0);
        await Physics(host, 2);
        items.TakeFromCorpse(body[0].Id, null);
        await Physics(host, 2);
        items.Answered -= answers.Add;
        Expect(answers.Count == 3 && answers.All(answer => answer is null) && inMemory.Inventory.Slots.All(pile => pile?.ItemId != Potion)
            && play.GetNode<Sanzen.Net.MatchSync>("Match").Entities.ContainsKey(nearby[0].Id)
            && play.GetNode<Sanzen.Net.MatchSync>("Match").Entities.GetValueOrDefault(body[0].Id) is Corpse still && still.Items.Count == body[0].Items.Count,
            $"da KO raccoglie o fruga (risposte {string.Join(", ", answers.Select(answer => answer ?? "-"))}, {items.GroundInReach().Count} pile a terra, addosso {string.Join(", ", inMemory.Inventory.Slots.OfType<object>())})");

        // Il compagno delle regole lo rianima, e se ne va.
        friend.MoveTo(hero.LocationId, hero.Position);
        Expect(main.Simulation.State.Knockouts.Hold(friend, hero, knockout) is null, "il compagno accanto non può rianimare");
        main.Simulation.State.Knockouts.Step(knockout.RescueSeconds + 0.5, main.Simulation.State.Combat, knockout, main.Simulation.Events.Publish);
        main.Simulation.State.Combat.Remove(friend.Id);
        await Physics(host, 3);
        Expect(!hero.Health.IsDown && !hero.Health.IsDead && !play.Player.IsDown && items.GroundInReach().Count == 1 && items.CorpsesInReach().Count == 1,
            $"rianimato non si rialza o non vede più la pila e il corpo (KO {hero.Health.IsDown}, morto {hero.Health.IsDead}, {items.GroundInReach().Count} pile, {items.CorpsesInReach().Count} corpi)");

        // Dopo i giorni del parametro, il corpo sparisce, anche dalla partita salvata.
        var calendar = main.Simulation.State.Calendar;
        var days = content.Parameters.Death.CorpseDays;
        calendar.Advance(((days - 1) * GameCalendar.MinutesPerDay) + 1, main.Simulation.Events.Publish);
        await Physics(host, 2);
        Expect(Corpses(play).Count == 1, $"il corpo sparisce prima di {days} giorni");
        calendar.Advance(GameCalendar.MinutesPerDay, main.Simulation.Events.Publish);
        await Physics(host, 2);
        var expired = store.Load(campaign.CampaignId);
        Expect(Corpses(play).Count == 0 && expired.IsSuccess && Sanzen.Core.Save.Corpses.Of(expired.Value).Count == 0,
            $"dopo {days} giorni il corpo resta ({Corpses(play).Count} nel mondo, {(expired.IsSuccess ? Sanzen.Core.Save.Corpses.Of(expired.Value).Count : -1)} salvati)");
    }

    // L'invito che c'è adesso, fra tutti quelli della partita, e il suo testo; uno solo alla volta.
    private static (InteractionInvite? Invite, string Text) Invite(TestPlay play)
    {
        var invites = play.FindChildren("*", nameof(CanvasLayer), true, false).OfType<InteractionInvite>().ToList();
        invites.ForEach(invite => invite.Refresh());
        var chosen = invites.Where(invite => invite.Chosen is not null && invite.Label.Visible).ToList();
        return chosen.Count == 1 ? (chosen[0], chosen[0].Label.Text) : (null, $"{chosen.Count} inviti: {string.Join(" | ", chosen.Select(invite => invite.Label.Text))}");
    }

    private static string Fill(string key, string name) =>
        TextTemplate.Fill(TranslationServer.Translate(key).ToString(), new Dictionary<string, string> { ["name"] = name });

    private static async Task PressInteract(Node host)
    {
        Input.ActionPress(InteractionInvite.Action);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ActionRelease(InteractionInvite.Action);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static List<Corpse> Corpses(TestPlay play) => [.. play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<Corpse>()];

    private static async Task Physics(Node host, int count)
    {
        for (var step = 0; step < count; step++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
