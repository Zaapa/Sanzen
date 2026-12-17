using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della raccolta (SNZ-34), nel campo base vero, da soli: i nodi e i distruttibili dei marcatori ci sono e sono interi; davanti
/// a un ciuffo d'erba l'invito dice «Raccogli» e il nome, e usarlo mette nello zaino l'erba della voce, cambia l'aspetto e toglie
/// l'invito; da lontano non si raccoglie; con lo zaino pieno l'erba resta a terra; una cassa colpita si rompe, e schizza (SNZ-244,
/// <see cref="ShatterCheck"/>); il salvataggio sa che cosa
/// è consumato, e passati i giorni della voce tutto torna intero.
/// </summary>
public sealed class GatheringCheck
{
    private const string Camp = "campo_base";

    private readonly Node _host;
    private readonly List<string> _failures = [];
    private readonly Main _main;

    private GatheringCheck(Node host, Main main) => (_host, _main) = (host, main);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var campaigns = Path.Combine(SaveLocation.FromCommandLine() ?? throw new InvalidOperationException("la prova vuole la cartella dei salvataggi"), CampaignStore.CampaignsDirectory);
        Delete(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = false;
        host.AddChild(main);
        var check = new GatheringCheck(host, main);
        try
        {
            await check.Everything();
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            Delete(campaigns);
        }

        return check._failures;
    }

    private async Task Everything()
    {
        await Process(1);
        var content = _main.Simulation!.Content;
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id,
            content.Classes.All.First(definition => definition.ShowsWeapon && definition.BasicAttack is not null).Id, content.Jobs.All[0].Id, _main.Places.BaseCamp);
        var created = NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), content), content, Guid.NewGuid(), "Prova raccolta", character, "test", DateTimeOffset.Now).Value;
        _main.EnterCampaign(created, character.CharacterId);
        await Physics(30);

        var looks = _main.Gathering.Looks.Values.Where(look => look.Place == Camp).OrderBy(look => look.Key, StringComparer.Ordinal).ToList();
        var kinds = string.Join(", ", looks.GroupBy(look => look.Kind).Select(group => $"{group.Key} {group.Count()}"));
        Expect(looks.Count(look => look.Kind == GatheringKind.OreNode) == 1 && looks.Count(look => look.Kind == GatheringKind.HerbNode) == 2
            && looks.Count(look => look.Kind == GatheringKind.Breakable) == 3, $"nel campo base ci sono {kinds}, attesi un nodo di minerale, due d'erba e tre distruttibili");
        Expect(looks.All(look => look.Definition is not null && look.IsWhole), $"non tutti interi all'arrivo: {string.Join(", ", looks.Where(look => !look.IsWhole).Select(look => look.Key))}");
        var herbs = looks.Where(look => look.Kind == GatheringKind.HerbNode).ToList();
        var crate = looks.FirstOrDefault(look => look.Kind == GatheringKind.Breakable);
        if (herbs.Count != 2 || crate is null)
        {
            return;
        }

        var day = _main.Simulation.State.Calendar.Day;
        await Gathers(herbs[0], day);
        await TooFarGathersNothing(herbs[1]);
        await FullBackpackLeavesItOnTheGround(herbs[1]);
        await ACrateStruckBreaks(crate);
        _failures.AddRange(ShatterCheck.Run(Play.GetNode<ShatterBursts>(ShatterBursts.NodeName), crate, [.. looks.Where(look => look.Kind == GatheringKind.Breakable)]));

        // Passati i giorni della voce più lunga, tutto torna intero, e il salvataggio non ricorda più niente.
        var calendar = _main.Simulation.State.Calendar;
        var days = content.Gatherings.All.Max(definition => definition.Days);
        calendar.Decide(day + days, calendar.MinuteOfDay, calendar.TotalGameMinutes + (days * 1440L));
        await Physics(10);
        Expect(looks.All(look => look.IsWhole), $"dopo {days} giorni non sono tornati: {string.Join(", ", looks.Where(look => !look.IsWhole).Select(look => look.Key))}");
        Expect(_main.Campaign?.SpentSpots is { Count: 0 }, $"dopo {days} giorni la partita ricorda ancora {_main.Campaign?.SpentSpots?.Count} consumati");
    }

    // Davanti al ciuffo: l'invito, l'erba nello zaino, l'aspetto consumato, niente più invito, e il salvataggio che lo sa.
    private async Task Gathers(GatheringLook herb, int day)
    {
        var spot = (InteractionSpot)herb.GetParent();
        var invite = Play.Places!.Invite!;
        Face(herb, 1.6f);
        await Physics(4);
        invite.Refresh();
        var text = invite.Label.Text;
        Expect(invite.Chosen == spot && text.Length > 0 && !text.Contains("interaction.", StringComparison.Ordinal) && !text.Contains("item.", StringComparison.Ordinal),
            $"davanti al ciuffo l'invito è «{text}» per {invite.Chosen?.Name}");
        var whole = herb.GetChildren().OfType<Node3D>().Where(child => child.Visible).Select(child => child.Name.ToString()).ToList();
        spot.Use();
        await Physics(4);
        var saved = _main.SaveCampaign().Value;
        var herbs = saved.Characters[0].Inventory.Where(placed => placed.Item.ItemId.Value == "healing_herb").Sum(placed => placed.Item.Quantity);
        var expected = herb.Definition!.Loot[0].Count[0];
        Expect(herbs == expected, $"raccolto il ciuffo nello zaino ci sono {herbs} erbe, attese {expected}");
        Expect(!herb.IsWhole, "raccolto, il ciuffo è ancora intero");
        var spent = herb.GetChildren().OfType<Node3D>().Where(child => child.Visible).Select(child => child.Name.ToString()).ToList();
        Expect(!spent.SequenceEqual(whole), $"raccolto, il ciuffo non cambia aspetto ({string.Join(", ", spent)})");
        invite.Refresh();
        Expect(invite.Chosen != spot, "raccolto, il ciuffo invita ancora");
        Expect(saved.SpentSpots is { } spots && spots.Contains(new CampaignSpentSpot(herb.Key, day + herb.Definition.Days)),
            $"il salvataggio non sa che il ciuffo torna il giorno {day + herb.Definition.Days}: {string.Join(", ", saved.SpentSpots?.Select(spot => $"{spot.Key} {spot.ReadyDay}") ?? [])}");
    }

    private async Task TooFarGathersNothing(GatheringLook herb)
    {
        Face(herb, 8f);
        await Physics(4);
        _main.Gathering.Use(herb.Key);
        await Physics(4);
        Expect(herb.IsWhole, "da 8 m il ciuffo si raccoglie");
    }

    private async Task FullBackpackLeavesItOnTheGround(GatheringLook herb)
    {
        var content = _main.Simulation!.Content;
        var carried = _main.Inventory?.Carried;
        Expect(carried is not null, "senza zaino");
        if (carried is null)
        {
            return;
        }

        InventoryTestFill.Fill(new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid), content, carried.Inventory);
        var before = GroundHerbs();
        Face(herb, 1.6f);
        await Physics(4);
        _main.Gathering.Use(herb.Key);
        await Physics(6);
        Expect(!herb.IsWhole, "con lo zaino pieno il ciuffo non si raccoglie");
        Expect(GroundHerbs() == before + herb.Definition!.Loot[0].Count[0], $"con lo zaino pieno a terra ci sono {GroundHerbs() - before} erbe in più");
    }

    private async Task ACrateStruckBreaks(GatheringLook crate)
    {
        var mark = _main.Gathering.MarkOf(crate.Key);
        Expect(mark?.Combatant is not null, "la cassa non si colpisce");
        Face(crate, 1.2f);
        await Physics(4);
        await Process(1);
        _main.Simulation!.State.Combat.Tick(10);
        Expect(Play.PlayerCombat.Attack() is { IsSuccess: true }, "davanti alla cassa l'attacco non parte");
        for (var frame = 0; frame < 120 && crate.IsWhole; frame++)
        {
            await Physics(1);
        }

        Expect(!crate.IsWhole, "colpita, la cassa non si rompe");
        Expect(_main.Simulation.State.Combat.All.All(fighter => fighter.Id != mark?.Combatant?.Id), "rotta, la cassa combatte ancora");
    }

    // Il personaggio a distance metri dal posto, a sud, girato verso di lui.
    private void Face(GatheringLook look, float distance)
    {
        Play.Player.PutBack(look.GlobalPosition + (Vector3.Back * distance));
        Play.Camera.SetLook(0f, 0f);
    }

    // Le pile a terra sono entità della partita: un tipo di C# non si cerca per nome fra i nodi.
    private int GroundHerbs() => Play.GetNode<MatchSync>("Match").Entities.Values.OfType<GroundItem>()
        .Where(item => item.Pile?.ItemId.Value == "healing_herb").Sum(item => item.Pile!.Quantity);

    private async Task Physics(int count)
    {
        for (var step = 0; step < count; step++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private async Task Process(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"raccolta: {failure}");
        }
    }

    private static void Delete(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
