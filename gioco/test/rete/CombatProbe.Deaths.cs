using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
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
/// tutti e due vedono il corpo rimasto dov'era. Poi (SNZ-114) Elio torna a portare pozioni e monete e il pavimento del campo base sparisce
/// sotto i suoi piedi, su tutti e due i PC: cade, e quando passa la soglia di <c>death.voidDepth</c> l'ospite lo riporta accanto al suo letto, con
/// un'epoca nuova che il suo PC non respinge. Elio si ritrova lì, in piedi, con ciò che portava, a vita piena e col livello di prima; Fulvia lo
/// vede arrivare.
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
        Check(await WaitUntil(() => Character(Elio)?.Inventory.Any(stack => stack?.ItemId == Coin) == true && IdOf(Elio) is { } id && Fighters.TryGet(id, out _), StepTimeoutSec),
            "Elio combatte e il suo rapporto, con le monete, è arrivato");
        var elio = Fighter(Elio);
        var level = (Character(Elio)!.Level, Character(Elio)!.Experience);
        var carried = Character(Elio)!.Inventory.OfType<Sanzen.Core.Save.ItemStack>().Select(stack => stack.ItemInstanceId).Order().ToList();

        // SNZ-203: KO e rianimazione, prima della morte.
        await KnockOutAndRescue(elio);

        // Un nemico dell'ospite lo mette KO; poi se ne va, perché non tocchi Fulvia. Nessuno lo rianima: finito il tempo del KO (SNZ-203) muore.
        var (species, stage) = _main.Simulation!.Content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First();
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), ElioAt + new Vector3(0f, 0f, -4f), 0f);
        var fallen = Where(Elio);
        Damage.Deal(foe!.Combatant, elio, elio.Health.Max * 10, _main.Simulation.Events.Publish);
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
        Check(elio.Health.Current == elio.Health.Max && (Character(Elio)!.Level, Character(Elio)!.Experience) == level, "a vita piena, col livello e l'esperienza di prima");
        Step("m-rinato", FormatPosition(bed));
        await WaitStep("m-fine-elio");
        await WaitStep("m-fine-fulvia");
        Check(Character(Elio)!.Inventory.All(stack => stack is null) && SavedCorpses.Of(_main.Campaign!).Count == 1, "dopo la rinascita Elio resta vuoto, e il corpo resta");

        // Il pavimento del campo base sparisce sotto Elio: cade, e oltre la soglia l'ospite lo riporta al letto.
        Step("m-vuoto-via");
        await WaitStep("m-vuoto-carico");
        Check(await WaitUntil(() => Character(Elio)?.Inventory.Any(stack => stack?.ItemId == Coin) == true, StepTimeoutSec), "il rapporto di Elio, con le monete, è arrivato di nuovo");
        var carriedAgain = Character(Elio)!.Inventory.OfType<Sanzen.Core.Save.ItemStack>().Select(stack => $"{stack.ItemId.Value}×{stack.Quantity}").Order().ToList();
        MuteCamp(true);
        Step("m-buco");
        var fell = await WaitUntil(() => Where(Elio).Y < -10f, 20);
        MuteCamp(false);
        Check(fell, $"Elio cade nel vuoto ({Where(Elio)})");
        Check(await WaitUntil(() => Where(Elio).DistanceTo(bed) < 1.5f, 20), $"oltre la soglia l'ospite riporta Elio al letto ({Where(Elio)}, letto {bed})");
        await Delay(1.5);
        Check(Where(Elio).DistanceTo(bed) < 1.5f && !elio.Health.IsDead && elio.Health.Current == elio.Health.Max, $"e ci resta, a vita piena ({Where(Elio)}, {elio.Health.Current}/{elio.Health.Max})");
        Check(Character(Elio)!.Inventory.OfType<Sanzen.Core.Save.ItemStack>().Select(stack => $"{stack.ItemId.Value}×{stack.Quantity}").Order().SequenceEqual(carriedAgain)
            && (Character(Elio)!.Level, Character(Elio)!.Experience) == level, "l'ospite tiene l'inventario, il livello e l'esperienza di Elio com'erano");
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
        Step("m-fine-fulvia");
        var home = ParsePosition(await WaitStep("m-vuoto-fine"));
        Check(await WaitUntil(() => !Pawn(Elio).IsDead && Pawn(Elio).GlobalPosition.DistanceTo(home) < 1.5f, 10), $"Fulvia vede Elio tornare dal vuoto accanto al letto ({Pawn(Elio).GlobalPosition}, letto {home})");
        Step("m-vuoto-fine-fulvia");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 30);
    }

    private List<Corpse> Corpses() => [.. Match.Entities.Values.OfType<Corpse>()];
}
