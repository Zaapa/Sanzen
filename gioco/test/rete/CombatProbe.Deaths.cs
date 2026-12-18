using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.World;
using Foe = Sanzen.Gameplay.Enemies.Enemy;
using SavedCorpses = Sanzen.Core.Save.Corpses;

namespace Sanzen.Tests.Net;

/// <summary>
/// La morte in rete (SNZ-42), in una partita a parte: un ospite, Elio dietro la rete lenta e Fulvia. Prima il KO (SNZ-203,
/// <c>CombatProbe.Knockouts.cs</c>): Elio va KO e Fulvia lo rianima. Elio porta pozioni e monete; un nemico dell'ospite lo mette KO, e
/// nessuno lo rianima: finito il tempo del KO muore. L'ospite toglie tutto a Elio e lo mette nel corpo, che nasce per tutti dov'è caduto: Fulvia vede Elio a terra e,
/// finché c'è lui, non vede il corpo, che c'è. Elio si vuota da sé quando l'ospite dice che è morto. Dopo il tempo del parametro l'ospite lo
/// fa rinascere accanto a un letto del campo base, a vita piena: Elio ci si ritrova, vuoto e col livello di prima, Fulvia lo vede lontano, e
/// tutti e due vedono il corpo rimasto dov'era.
/// <para>Poi Fulvia svuota il corpo (SNZ-43). Da lontano non lo ha a portata e l'ospite le dice di no; accanto, ne prende le pozioni, e
/// l'ospite fa rinascere il corpo con un numero nuovo: la stessa richiesta rimandata, o una che chiede più monete di quante ce ne siano, ha
/// «già preso» e niente cambia. Poi prende tutto: il corpo sparisce per tutti e dalla partita dell'ospite, e ciò che portava è di Fulvia,
/// nella partita salvata; Elio resta vuoto. Poi (SNZ-114) Elio torna a portare pozioni e monete e il pavimento del campo base sparisce
/// sotto i suoi piedi, su tutti e due i PC: cade, e quando passa la soglia di <c>death.voidDepth</c> l'ospite lo riporta accanto al suo letto, con
/// un'epoca nuova che il suo PC non respinge. Elio si ritrova lì, in piedi, con ciò che portava, a vita piena e col livello di prima; Fulvia lo
/// vede arrivare.</para>
/// </summary>
public partial class CombatProbe
{
    private const string Elio = "Elio";
    private const string Fulvia = "Fulvia";

    private static readonly Vector3 ElioAt = new(-6f, 0f, -2f);
    private static readonly Vector3 FulviaAt = new(-6f, 0f, 2f);
    private static readonly ItemId Coin = new("coin");

    private async Task RunDeathHost()
    {
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        await WalkTo(HostAside);
        Step("m-aperta");
        await WaitStep("m-elio-pronto");
        await WaitStep("m-fulvia-pronta");
        Check(await WaitUntil(() => Character(Elio)?.Inventory.Any(stack => stack.Item.ItemId == Coin) == true && IdOf(Elio) is { } id && Fighters.TryGet(id, out _), StepTimeoutSec),
            "Elio combatte e il suo rapporto, con le monete, è arrivato");
        var elio = Fighter(Elio);
        var level = (Character(Elio)!.JobExperience, ClassBooks.Of(Character(Elio)!.Classes));
        var carried = Character(Elio)!.Inventory.Select(placed => placed.Item).Select(stack => stack.ItemInstanceId).Order().ToList();

        // SNZ-203: KO e rianimazione, prima della morte.
        await KnockOutAndRescue(elio);

        // Un nemico dell'ospite lo mette KO; poi se ne va, perché non tocchi Fulvia. Nessuno lo rianima: finito il tempo del KO (SNZ-203) muore.
        var (species, stage) = _main.Simulation!.Content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First();
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), ElioAt + new Vector3(0f, 0f, -4f), 0f);
        var fallen = Where(Elio);
        foe!.Roll = () => 1; // non schiva il colpo che lo toglie di mezzo (SNZ-223)
        Play!.Enemies.Roll = () => 1; // e se ne va senza bottino, quindi senza il suo corpo (SNZ-214): qui i corpi sono di Elio
        Damage.Deal(foe.Combatant, elio, elio.Health.Max * 10, _main.Simulation.Events.Publish);
        Damage.Deal(Own, foe.Combatant, foe.Combatant.Health.Max * 10, _main.Simulation.Events.Publish);
        await RunOutTheKnockout(elio);
        await WaitUntil(() => elio.Health.IsDead && Match.Entities.Values.OfType<Corpse>().Any(), BlowSeconds + 3);
        var corpse = Match.Entities.Values.OfType<Corpse>().SingleOrDefault();
        var saved = SavedCorpses.Of(_main.Campaign!).SingleOrDefault();
        Check(elio.Health.IsDead && corpse is not null && corpse.GlobalPosition.DistanceTo(fallen) < 1f, $"Elio muore e il corpo nasce dov'è caduto ({corpse?.GlobalPosition}, {fallen})");
        Check(Character(Elio)!.Inventory.All(stack => stack is null) && saved?.Items.Select(stack => stack.ItemInstanceId).Order().SequenceEqual(carried) == true,
            $"l'ospite gli toglie tutto e lo mette nel corpo ({saved?.Items.Count} pile su {carried.Count})");
        Step("m-morto", FormatPosition(fallen));

        // Rinasce dopo il tempo del parametro, accanto al letto del campo base, a vita piena, col livello di prima.
        var seconds = _main.Simulation.Content.Parameters.Death.RespawnSeconds;
        var bed = _main.PointOf(_main.BedOf(elio.Id));
        await Delay(seconds - 1);
        Check(elio.Health.IsDead, "Elio non rinasce prima del tempo");
        Check(await WaitUntil(() => !elio.Health.IsDead && Where(Elio).DistanceTo(bed) < 1f, 6),
            $"Elio rinasce al letto ({Where(Elio)}, letto {bed}), a vita {elio.Health.Current}/{elio.Health.Max}");
        Check(elio.Health.Current == elio.Health.Max && Grown(Elio).Equals(level), "a vita piena, con la crescita di prima");
        Step("m-rinato", FormatPosition(bed));
        await KnockOutFulviaByTheCorpse();
        await WaitStep("m-fine-elio");
        await WaitStep("m-fine-fulvia");
        var fulvia = Character(Fulvia)!.Inventory.Select(placed => placed.Item).ToList();
        Check(Character(Elio)!.Inventory.All(stack => stack is null) && SavedCorpses.Of(_main.Campaign!).Count == 0 && Match.Entities.Values.OfType<Corpse>().Count() == 0,
            $"svuotato da Fulvia, il corpo non c'è più, né nel mondo né nella partita ({SavedCorpses.Of(_main.Campaign!).Count}); Elio resta vuoto");
        Check(carried.All(id => fulvia.Any(stack => stack.ItemInstanceId == id)) && fulvia.Count == carried.Count,
            $"ciò che Elio portava è di Fulvia, nella partita dell'ospite ({string.Join(", ", fulvia.Select(stack => $"{stack.ItemId.Value}×{stack.Quantity}"))})");

        // Il pavimento del campo base sparisce sotto Elio: cade, e oltre la soglia l'ospite lo riporta al letto.
        Step("m-vuoto-via");
        await WaitStep("m-vuoto-carico");
        Check(await WaitUntil(() => Character(Elio)?.Inventory.Any(stack => stack.Item.ItemId == Coin) == true, StepTimeoutSec), "il rapporto di Elio, con le monete, è arrivato di nuovo");
        var carriedAgain = Character(Elio)!.Inventory.Select(placed => placed.Item).Select(stack => $"{stack.ItemId.Value}×{stack.Quantity}").Order().ToList();
        MuteCamp(true);
        Step("m-buco");
        var fell = await WaitUntil(() => Where(Elio).Y < -10f, 20);
        MuteCamp(false);
        Check(fell, $"Elio cade nel vuoto ({Where(Elio)})");
        Check(await WaitUntil(() => Where(Elio).DistanceTo(bed) < 1.5f, 20), $"oltre la soglia l'ospite riporta Elio al letto ({Where(Elio)}, letto {bed})");
        await Delay(1.5);
        Check(Where(Elio).DistanceTo(bed) < 1.5f && !elio.Health.IsDead && elio.Health.Current == elio.Health.Max, $"e ci resta, a vita piena ({Where(Elio)}, {elio.Health.Current}/{elio.Health.Max})");
        Check(Character(Elio)!.Inventory.Select(placed => placed.Item).Select(stack => $"{stack.ItemId.Value}×{stack.Quantity}").Order().SequenceEqual(carriedAgain)
            && Grown(Elio).Equals(level), "l'ospite tiene l'inventario e la crescita di Elio com'erano");
        Step("m-vuoto-fine", FormatPosition(bed));
        await WaitStep("m-vuoto-fine-elio");
        await WaitStep("m-vuoto-fine-fulvia");
        _main.Session.Leave();
        await Delay(0.5);
    }

    private async Task RunElio()
    {
        await Enter(Elio);
        Carry((Potion, 2), (Coin, 15));
        await WalkTo(ElioAt);
        var level = Progress(Elio);
        Step("m-elio-pronto");
        await KnockedOutAndRescued();
        var fallen = ParsePosition(await WaitStep("m-morto"));

        // Muore quando lo dice l'ospite, e si vuota da sé; il suo corpo c'è, ma finché lui è lì non si vede.
        Check(await WaitUntil(() => Play!.Player.IsDead, 5), "l'ospite dice che Elio è morto");
        Check(await WaitUntil(() => Mine.Slots.All(pile => pile is null), 3), $"Elio si vuota ({Mine.Slots.Count(pile => pile is not null)} pile)");
        Check(await WaitUntil(() => Corpses().Any(corpse => corpse.GlobalPosition.DistanceTo(fallen) < 1f && !corpse.Visible), 5),
            $"il corpo c'è e non si vede ({string.Join(", ", Corpses().Select(corpse => $"{corpse.GlobalPosition} {corpse.Visible}"))})");

        // Rinasce dove dice l'ospite: accanto al letto, a vita piena, vuoto, col livello di prima; il corpo è rimasto ed ora si vede.
        var bed = ParsePosition(await WaitStep("m-rinato"));
        Check(await WaitUntil(() => !Play!.Player.IsDead && Play.Player.GlobalPosition.DistanceTo(bed) < 1f, 10),
            $"Elio rinasce accanto al letto ({Play!.Player.GlobalPosition}, letto {bed})");
        await Delay(1);
        Check(Play.Player.GlobalPosition.DistanceTo(bed) < 1.5f && Own.Health.Current == Own.Health.Max, $"e ci resta, a vita piena ({Play.Player.GlobalPosition}, {Own.Health.Current}/{Own.Health.Max})");
        Check(Mine.Slots.All(pile => pile is null) && Play.Play!.Carried!.Equipment.Weapon is null && Progress(Elio) == level, $"vuoto, col livello di prima ({Progress(Elio)})");
        Check(Corpses().Any(corpse => corpse.GlobalPosition.DistanceTo(fallen) < 1f && corpse.Visible), "il corpo è rimasto dov'era, e si vede");
        Step("m-corpo-visto");
        await WaitStep("m-svuotato");
        Check(await WaitUntil(() => Corpses().Count == 0, 5) && Mine.Slots.All(pile => pile is null), $"svuotato da Fulvia, il corpo sparisce anche per Elio ({Corpses().Count}), che resta vuoto");
        Step("m-fine-elio");

        // Vuoto sotto i piedi: cade, e quando l'ospite lo dice è di nuovo accanto al letto, con ciò che portava.
        await WaitStep("m-vuoto-via");
        Carry((Potion, 2), (Coin, 15));
        var piles = Mine.Slots.Where(pile => pile is not null).Select(pile => $"{pile!.ItemId.Value}×{pile.Quantity}").Order().ToList();
        Step("m-vuoto-carico");
        await WaitStep("m-buco");
        MuteCamp(true);
        var fell = await WaitUntil(() => Play!.Player.GlobalPosition.Y < -10f, 20);
        MuteCamp(false);
        Check(fell, $"Elio cade nel vuoto ({Play!.Player.GlobalPosition})");
        Check(await WaitUntil(() => Play.Player.GlobalPosition.DistanceTo(bed) < 1.5f && Play.Player.GlobalPosition.Y > -1f, 20), $"l'ospite lo riporta accanto al letto ({Play.Player.GlobalPosition}, letto {bed})");
        await Delay(1.5);
        Check(Play.Player.GlobalPosition.DistanceTo(bed) < 1.5f && Own.Health.Current == Own.Health.Max && !Play.Player.IsDead, $"e ci resta, a vita piena ({Play.Player.GlobalPosition}, {Own.Health.Current}/{Own.Health.Max})");
        Check(Mine.Slots.Where(pile => pile is not null).Select(pile => $"{pile!.ItemId.Value}×{pile.Quantity}").Order().SequenceEqual(piles) && Progress(Elio) == level, $"con le sue pozioni, le sue monete e il livello di prima ({Progress(Elio)})");
        await WaitStep("m-vuoto-fine");
        Step("m-vuoto-fine-elio");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 30);
    }

    // Il pavimento del campo base come lo vede questo PC: spento o com'era. Il campo base lo costruiscono tutti, l'ospite compreso.
    private readonly List<(CollisionObject3D Body, uint Layer)> _muted = [];

    private void MuteCamp(bool on)
    {
        if (!on)
        {
            foreach (var (body, layer) in _muted)
            {
                body.CollisionLayer = layer;
            }

            _muted.Clear();
            return;
        }

        foreach (var place in Play!.Places!.GetChildren().OfType<LevelPlace>().Where(place => place.Plan.Level.Kind == LevelKind.BaseCamp))
        {
            foreach (var body in place.FindChildren("*", nameof(CollisionObject3D), true, false).OfType<CollisionObject3D>())
            {
                _muted.Add((body, body.CollisionLayer));
                body.CollisionLayer = 0;
            }
        }
    }

    private async Task RunFulvia()
    {
        await Enter(Fulvia);
        await WalkTo(FulviaAt);
        Step("m-fulvia-pronta");
        await RescueElio();
        var fallen = ParsePosition(await WaitStep("m-morto"));
        Check(await WaitUntil(() => Lies(Elio), 5), "Fulvia vede Elio a terra");
        Check(await WaitUntil(() => Corpses().Any(corpse => corpse.GlobalPosition.DistanceTo(fallen) < 1f && !corpse.Visible), 5), "il corpo c'è, e finché Elio è lì non si vede");
        var bed = ParsePosition(await WaitStep("m-rinato"));
        Check(await WaitUntil(() => !Pawn(Elio).IsDead && Pawn(Elio).GlobalPosition.DistanceTo(bed) < 1.5f, 10), $"Fulvia vede Elio rinato al letto ({Pawn(Elio).GlobalPosition}, letto {bed})");
        Check(await WaitUntil(() => Corpses().Any(corpse => corpse.GlobalPosition.DistanceTo(fallen) < 1f && corpse.Visible), 5), "e vede il corpo rimasto dov'era");
        await WaitStep("m-corpo-visto"); // Fulvia lo svuota solo dopo che Elio ha visto il suo corpo rimasto.
        await LootElio(fallen);
        Step("m-svuotato");
        Step("m-fine-fulvia");
        var home = ParsePosition(await WaitStep("m-vuoto-fine"));
        Check(await WaitUntil(() => !Pawn(Elio).IsDead && Pawn(Elio).GlobalPosition.DistanceTo(home) < 1.5f, 10), $"Fulvia vede Elio tornare dal vuoto accanto al letto ({Pawn(Elio).GlobalPosition}, letto {home})");
        Step("m-vuoto-fine-fulvia");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 30);
    }

    // SNZ-43: da lontano no; accanto una pila, poi la stessa richiesta e una che chiede troppo hanno «già preso»; poi tutto, e il corpo sparisce.
    private async Task LootElio(Vector3 fallen)
    {
        var items = Match.Items!;
        var answers = new List<string?>();
        items.Answered += answers.Add;
        var first = Match.Entities.First(entity => entity.Value is Corpse).Key;
        var count = ((Corpse)Match.Entities[first]).Items.Count;
        items.TakeFromCorpse(first, 0);
        await WaitUntil(() => answers.Count > 0, 5);
        Check(items.CorpsesInReach().Count == 0 && answers.SequenceEqual([InventoryErrorCodes.PickUpTooFar]) && Mine.Slots.All(pile => pile is null),
            $"da lontano il corpo non è a portata e l'ospite dice di no ({string.Join(", ", answers)})");

        await WalkTo(fallen + new Vector3(1.2f, 0f, 0f));
        Check(await WaitUntil(() => items.CorpsesInReach() is [{ Name: Elio } corpse] && corpse.Id == first && corpse.Items.Count == count && corpse.Items[0].ItemId == Potion, 3),
            $"accanto, Fulvia vede il corpo di Elio con {count} pile ({string.Join("; ", items.CorpsesInReach().Select(corpse => $"{corpse.Id} {corpse.Name} {corpse.Items.Count}"))})");
        await AskWhileDown(first, answers);
        answers.Clear();
        items.TakeFromCorpse(first, 0);
        Check(await WaitUntil(() => answers.Count > 0 && Mine.Slots.Any(pile => pile?.ItemId == Potion && pile.Quantity == 2), 5) && answers.SequenceEqual([null]),
            $"prende le pozioni ({string.Join(", ", answers)}; addosso {Mine.Slots.Count(pile => pile is not null)} pile)");
        Check(await WaitUntil(() => items.CorpsesInReach() is [var after] && after.Id != first && after.Items.Count == count - 1, 5),
            "il corpo rinasce per lei con un numero nuovo, senza le pozioni");
        var second = items.CorpsesInReach()[0];

        answers.Clear();
        Match.RequestCorpseTake(new CorpseTake(first, 0, Potion.Value, 2, false));
        Match.RequestCorpseTake(new CorpseTake(second.Id, second.Items.ToList().FindIndex(pile => pile.ItemId == Coin), Coin.Value, 99, false));
        await WaitUntil(() => answers.Count >= 2, 5);
        await Delay(0.3);
        Check(answers.SequenceEqual([CorpseErrorCodes.Changed, CorpseErrorCodes.Changed]) && Mine.Slots.Count(pile => pile is not null) == 1,
            $"la stessa richiesta due volte, e più monete di quante il corpo ne porta, hanno «già preso» ({string.Join(", ", answers)}); niente cambia");

        answers.Clear();
        items.TakeFromCorpse(second.Id, null);
        Check(await WaitUntil(() => answers.Count > 0 && Corpses().Count == 0, 5) && answers.SequenceEqual([null]),
            $"prende tutto e il corpo sparisce ({string.Join(", ", answers)}, {Corpses().Count} corpi)");
        Check(Mine.Slots.Any(pile => pile?.ItemId == Coin && pile.Quantity == 15) && Mine.Slots.Count(pile => pile is not null) == count,
            $"e ciò che portava è suo ({string.Join(", ", Mine.Slots.OfType<ItemPile>().Select(pile => $"{pile.ItemId.Value}×{pile.Quantity}"))})");
        items.Answered -= answers.Add;
    }

    private List<Corpse> Corpses() => [.. Match.Entities.Values.OfType<Corpse>()];

    // SNZ-43 con SNZ-203, sull'ospite: Fulvia, accanto al corpo di Elio e a una pila a terra, va KO. Da KO chiede di raccogliere e di frugare, e
    // l'ospite non cambia niente; poi l'ospite la rianima, e lei svuota il corpo come prima.
    private async Task KnockOutFulviaByTheCorpse()
    {
        var simulation = _main.Simulation!;
        var parameters = simulation.Content.Parameters.Knockout;
        await WaitStep("m-fulvia-accanto");
        var fulvia = Fighter(Fulvia);
        var at = Where(Fulvia);
        var pile = Match.SpawnEntity(GroundItem.Kind, Match.FloorUnder(at + new Vector3(0f, 0f, 0.8f)), 0f, true, CharacterWire.PileToText(new ItemPile(Guid.NewGuid(), Coin, 3)));
        var saved = SavedCorpses.Of(_main.Campaign!).Single().Items.Count;
        Damage.Deal(Striker(), fulvia, fulvia.Health.Max * 10, simulation.Events.Publish);
        Check(await WaitUntil(() => fulvia.Health.IsDown, BlowSeconds + 3) && !fulvia.Health.IsDead, "accanto al corpo di Elio, Fulvia va KO");
        Step("m-fulvia-ko", pile.ToString(CultureInfo.InvariantCulture));
        await WaitStep("m-fulvia-ko-chiesto");
        var left = SavedCorpses.Of(_main.Campaign!).SingleOrDefault()?.Items.Count;
        Check(Character(Fulvia)!.Inventory.Count == 0 && left == saved && Match.Entities.ContainsKey(pile),
            $"da KO Fulvia non raccoglie e non fruga, sull'ospite: addosso {Character(Fulvia)!.Inventory.Count} pile, al corpo {left} su {saved}, la pila {(Match.Entities.ContainsKey(pile) ? "a terra" : "sparita")}");

        // La rianima un compagno delle sole regole, accanto a lei, sull'orologio delle regole; poi se ne va.
        var content = simulation.Content;
        var friend = PlayerCombatants.Create(Guid.NewGuid(), content.Classes.All[0], EquipmentBonus.None, content.Parameters);
        Fighters.Add(friend);
        friend.MoveTo(fulvia.LocationId, fulvia.Position);
        var why = simulation.State.Knockouts.Hold(friend, fulvia, parameters);
        simulation.State.Knockouts.Step(parameters.RescueSeconds + 0.5, Fighters, parameters, simulation.Events.Publish);
        Fighters.Remove(friend.Id);
        Check(why is null && await WaitUntil(() => !fulvia.Health.IsDown && !fulvia.Health.IsDead, 3), $"un compagno accanto rialza Fulvia ({why ?? "sì"})");
        Step("m-fulvia-rialzata");
    }

    // SNZ-43 con SNZ-203, su Fulvia: accanto al corpo l'invito c'è; da KO no, e le richieste di raccogliere e di frugare hanno un no senza
    // parole, una per volta, e niente cambia.
    private async Task AskWhileDown(int corpseId, List<string?> answers)
    {
        var items = Match.Items!;
        var invite = Play!.GetNodeOrNull<InteractionInvite>(Sanzen.Boot.Main.ItemsInviteName);
        invite?.Refresh();
        Check(invite?.Chosen is not null, "accanto al corpo, in piedi, l'invito di E c'è");
        Step("m-fulvia-accanto");
        var pile = int.Parse(await WaitStep("m-fulvia-ko"), CultureInfo.InvariantCulture);
        Check(await WaitUntil(() => Own.Health.IsDown && Match.Entities.ContainsKey(pile), 5), "Fulvia è KO, con una pila a terra accanto");
        invite!.Refresh();
        Check(invite.Chosen is null && !invite.Label.Visible && items.GroundInReach().Count == 0 && items.CorpsesInReach().Count == 0,
            $"da KO l'invito di E per la pila e il corpo non c'è, né sono a portata («{invite.Chosen?.Invitation()}», {items.GroundInReach().Count} pile, {items.CorpsesInReach().Count} corpi)");
        answers.Clear();
        items.PickUp(pile);
        await WaitUntil(() => answers.Count == 1, 5);
        items.TakeFromCorpse(corpseId, 0);
        await WaitUntil(() => answers.Count == 2, 5);
        items.TakeFromCorpse(corpseId, null);
        await WaitUntil(() => answers.Count == 3, 5);
        await Delay(0.3);
        Check(answers.Count == 3 && answers.All(answer => answer is null) && Mine.Slots.All(slot => slot is null) && Match.Entities.ContainsKey(pile) && Match.Entities.ContainsKey(corpseId),
            $"da KO raccogliere e frugare hanno un no senza parole e niente cambia (risposte {string.Join(", ", answers.Select(answer => answer ?? "-"))}, addosso {Mine.Slots.Count(slot => slot is not null)} pile)");
        Step("m-fulvia-ko-chiesto");
        await WaitStep("m-fulvia-rialzata");
        Check(await WaitUntil(() => !Own.Health.IsDown, 5), "rialzata dall'ospite, Fulvia torna in piedi");
    }

    // SNZ-348: la crescita salvata di un personaggio, senza livello né esperienza: l'esperienza del job e le classi, confrontate per valore.
    private (int JobExperience, ClassBook Classes) Grown(string name) => (Character(name)!.JobExperience, ClassBooks.Of(Character(name)!.Classes));
}
