using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// I luoghi del gioco, da soli (SNZ-24, livello 2): la partita nuova comincia al campo base, di giorno; su un lotto, e solo lì,
/// «Lotto libero»; dal portone in fondo al campo si va in città e si torna, con <c>interact</c>; le porte della casa comune non
/// portano fuori; chi chiude in città riprende da lì; la luce della fessura c'è di giorno e non di notte.
/// </summary>
public sealed class PlacesCheck
{
    private const float Tolerance = 0.1f;
    private const string Camp = "campo_base";
    private const string Town = "citta";

    private readonly Node _host;
    private readonly PackedScene _mainScene;
    private readonly List<string> _failures = [];
    private Main _main = null!;

    private PlacesCheck(Node host, PackedScene mainScene) => (_host, _mainScene) = (host, mainScene);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private GamePlaces Places => Play.Places!;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var check = new PlacesCheck(host, mainScene);
        var campaigns = Path.Combine(SaveLocation.FromCommandLine() ?? throw new InvalidOperationException("la prova vuole la cartella dei salvataggi"), CampaignStore.CampaignsDirectory);
        Delete(campaigns);
        Localization.SetLanguage("it", persist: false);
        try
        {
            var campaign = await check.ANewGameBeginsAtTheCamp();
            await check.APlotSaysItIsFree();
            await check.TheHouseDoorsGoNowhere();
            await check.TheCrackFollowsTheSun();
            check.NothingIsAllocatedEveryFrame();
            check.ARoughTravelIsRefused();
            await check.OneGoesToTownAndBack();
            await check.Travel(Town);
            check.Close();
            await check.OneResumesInTown(campaign);
            await check.EveryBuildingTrialIsFirstPerson();
            check.Close();
        }
        finally
        {
            Delete(campaigns);
        }

        return check._failures;
    }

    private async Task<Guid> ANewGameBeginsAtTheCamp()
    {
        await Open();
        var content = _main.Simulation!.Content;
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova",
            content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, _main.Places.BaseCamp);
        var created = NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), content), content, Guid.NewGuid(), "Prova luoghi", character, "test", DateTimeOffset.Now).Value;
        _main.EnterCampaign(created, character.CharacterId);
        await Physics(30);

        var level = _main.Levels!.Get(Camp);
        var start = level.Markers.Single(marker => marker.Kind == LevelMarkerKind.Start);
        Near(AtPlace(), new Vector3(start.X + 0.5f, 0f, start.Z + 0.5f), "la partita nuova comincia");
        Expect(Places.Current?.Name == Camp && Places.Level is { Visible: true } && Places.Built.Count == 1, $"la partita nuova è in {Places.Current?.Name}, costruiti {string.Join(", ", Places.Built)}");
        var hour = _main.Simulation.State.Calendar.HourOfDay;
        Expect(hour is > 5 and < 12 && Play.GetNode<DirectionalLight3D>("Sun") is { Visible: true, LightEnergy: > 0.5f }, $"la partita nuova comincia alle {hour}, non di giorno");
        Expect(_main.Campaign!.Characters[0].Location.LocationId == Camp, $"il personaggio nuovo è salvato in {_main.Campaign.Characters[0].Location}");
        return created.CampaignId;
    }

    // SNZ-219: aprendo un edificio come con --luogo, dal gioco vero (coi luoghi), al punto di arrivo la camera è in prima persona. In fondo: il luogo di prova resta costruito, e non deve pesare sulle misure delle altre prove.
    private async Task EveryBuildingTrialIsFirstPerson()
    {
        var trial = Play.GetNode<LevelTrial>("LevelTrial");
        var back = Play.Player.GlobalPosition;
        var buildings = _main.Levels!.All.Where(level => level.Kind == LevelKind.Building && level.File.Contains("edifici", StringComparison.Ordinal)).Select(level => level.Name).Order(StringComparer.Ordinal).ToList();
        Expect(buildings.Contains("fucina"), $"fra gli edifici non c'è la fucina ({string.Join(", ", buildings)})");
        foreach (var building in buildings)
        {
            // Ogni volta da un luogo del gioco, come chi apre il gioco e poi il luogo di prova.
            Play.Player.GlobalPosition = back;
            await Physics(30);
            trial.Go(building);
            await Physics(90);
            Expect(Play.Camera.FirstPersonHere && Play.Camera.IsIndoors && Play.Camera.IsFirstPerson, $"in {building}, aperto col luogo di prova: luogo da prima persona {Play.Camera.FirstPersonHere}, dentro {Play.Camera.IsIndoors}, prima persona {Play.Camera.IsFirstPerson}");
        }

        Play.Player.GlobalPosition = back;
        await Physics(30);
        Expect(Places.Current is not null, "dopo gli edifici non si è tornati su un luogo del gioco");
    }

    // SNZ-26: accanto a un lotto libero l'invito dice «Lotto libero: costruisci» (e, senza invito, la scritta «Lotto libero»).
    private async Task APlotSaysItIsFree()
    {
        var plots = Places.Level!.Plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Plot).ToList();
        Expect(plots.Count >= 4, $"nel campo ci sono {plots.Count} lotti");
        var hint = Places.Level.GetNode<PlotHint>("PlotHint");
        Expect(PlotText() is null, $"all'inizio, lontano dai lotti, si legge già «{PlotText()}»");
        foreach (var plot in plots)
        {
            await Stand(new Vector3(plot.X, 0f, plot.Z + 8.5f));
            Expect(PlotText() == "Lotto libero: costruisci" && !hint.Label.Visible, $"accanto al lotto {plot.X} {plot.Z} non si legge «Lotto libero: costruisci» («{PlotText()}», scritta {hint.Label.Visible})");
        }

        Localization.SetLanguage("en", persist: false);
        await Physics(2);
        Expect(PlotText() == "Free plot: build", $"in inglese si legge «{PlotText()}»");
        Localization.SetLanguage("it", persist: false);
        await Stand(new Vector3(37.5f, 0f, 54.5f));
        Expect(PlotText() is null, $"sulla strada fra i lotti si legge «{PlotText()}»");

        // Il testo dell'invito, se ce n'è uno visibile, o quello della scritta.
        string? PlotText() =>
            Places.Invite is { Label.Visible: true } invite ? invite.Label.Text
            : hint.Label.Visible ? hint.Label.Atr(hint.Label.Text)
            : null;
    }

    // I marcatori «uscita» della casa comune ci sono, ma l'invito non c'è.
    private async Task TheHouseDoorsGoNowhere()
    {
        var plan = Places.Level!.Plan;
        var doors = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit && !plan.Level.Markers.Contains(marker)).ToList();
        Expect(doors.Count == 2, $"la casa comune ha {doors.Count} uscite");
        foreach (var door in doors)
        {
            Places.Invite!.Player = Marker(new Vector3(door.X + 0.5f, 0f, door.Z + 0.5f));
            Places.Invite.Refresh();
            Expect(Places.Invite.Chosen is null, $"alla porta {door.X} {door.Z} della casa comune si legge «{Places.Invite.Label.Text}»");
            Places.Invite.Player.Free();
            Places.Invite.Player = Play.Player;
        }

        await Physics(1);
    }

    private async Task TheCrackFollowsTheSun()
    {
        var cracks = Places.Level!.Openings;
        Expect(cracks.Count == 1, $"le luci che entrano da una fessura sono {cracks.Count}");
        var (light, energy) = cracks[0];
        await At(12.5);
        Expect(light.Visible && Math.Abs(light.LightEnergy - energy) < 0.01f && energy > 1f, $"a mezzogiorno la fessura ha forza {light.LightEnergy}, la sua è {energy}");
        await At(18);
        Expect(light.Visible && light.LightEnergy > 0.5f * energy && light.LightEnergy < 0.9f * energy, $"alle 18 la fessura ha forza {light.LightEnergy}");
        foreach (var hour in new[] { 0.0, 3, 21, 23 })
        {
            await At(hour);
            Expect(!light.Visible && light.LightEnergy == 0f, $"alle {hour} la fessura fa luce ({light.LightEnergy})");
        }

        var daylight = Play.GetNode<DayLight>("DayLight");
        daylight._Process(10);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 1000; frame++)
        {
            daylight._Process(10);
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Expect(bytes == 0, $"mille aggiornamenti della luce allocano {bytes} byte");
        await At(10);
    }

    // ARCHITETTURA §9.2: l'invito, la scritta «Lotto libero» e il passaggio da un luogo all'altro non creano memoria a ogni fotogramma.
    private void NothingIsAllocatedEveryFrame()
    {
        var hint = Places.Level!.GetNode<PlotHint>("PlotHint");
        var invite = Places.Invite!;
        Measure("l'invito", invite.Refresh);
        Measure("«Lotto libero»", hint.Refresh);
        var places = Places;
        Measure("il luogo del personaggio", () => places._PhysicsProcess(0.016));

        void Measure(string what, Action frame)
        {
            frame();
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var count = 0; count < 1000; count++)
            {
                frame();
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            GD.Print($"[test-game] luoghi: {what}, mille fotogrammi allocano {bytes} byte");
            Expect(bytes == 0, $"mille fotogrammi di {what} allocano {bytes} byte");
        }
    }

    // Chi parte da un'uscita e arriva dove si arriva viaggia; con un angolo che non è un numero no.
    private void ARoughTravelIsRefused()
    {
        var exit = Places.Current!.Exits.Single();
        var middle = Places.Map.MiddleOf(exit);
        var from = new BodyState(1, middle.X, middle.Y, middle.Z - 2f, 0f);
        var (point, _) = Places.Map.ArrivalOf(exit);
        Expect(MatchSync.IsTravel(Places, from, new BodyState(2, point.X, point.Y, point.Z, 0f)), "chi parte dall'uscita e arriva non ha viaggiato");
        foreach (var yaw in new[] { float.NaN, float.PositiveInfinity })
        {
            Expect(!MatchSync.IsTravel(Places, from, new BodyState(2, point.X, point.Y, point.Z, yaw)), $"un viaggio con l'angolo {yaw} è ammesso");
        }
    }

    private async Task OneGoesToTownAndBack()
    {
        await Travel(Town);
        Expect(Places.Built.Count == 2 && Places.GetChildren().OfType<LevelPlace>().Count(level => level.Visible) == 1, "in città si vede ancora il campo");
        Expect(Places.Invite!.Spots.Count(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant) == 2, "in città mancano i mercanti");
        var place = _main.SaveCampaign().Value.Characters[0].Location;
        Expect(place.LocationId == Town && place.X is > 0 and < 60, $"in città il personaggio è salvato in {place}");
        await Travel(Camp);
        Expect(Places.Current?.Name == Camp && !Places.Level!.GetNode<PlotHint>("PlotHint").Label.Visible, $"dalla città si arriva in {Places.Current?.Name}");
    }

    private async Task OneResumesInTown(Guid campaign)
    {
        await Open(debugCommands: false);
        _main.ContinueCampaign(campaign);
        await Physics(30);
        Expect(Places.Current?.Name == Town && Places.Built.SequenceEqual([Town]), $"chi ha chiuso in città riprende in {Places.Current?.Name}");
        // Ha chiuso dove era arrivato dal campo: dentro la galleria della città (SNZ-363), qualunque sia il suo lato.
        var back = Places.Current?.Exits.Single().Arrival ?? System.Numerics.Vector3.Zero;
        Near(AtPlace(), new Vector3(back.X, back.Y, back.Z), "chi ha chiuso in città riprende");
    }

    // Va fino in fondo al passaggio, contro ciò che lo chiude, legge l'invito e preme interact. L'uscita può stare su ogni lato:
    // quella del campo guarda a sud, quella della città a ovest (SNZ-363).
    private async Task Travel(string to)
    {
        var exit = Places.Current!.Exits.Single();
        var middle = exit.Middle;
        var inwards = (exit.Arrival - middle) / PlaceExit.ArrivalDistance;
        var before = middle + (3.5f * inwards);
        await Stand(new Vector3(before.X, before.Y, before.Z));
        Expect(Places.Invite!.Chosen is null, $"a 3,5 m dall'uscita di {Places.Current.Name} c'è già l'invito");
        Play.Camera.SetLook(MathF.Atan2(inwards.X, inwards.Z), 0f);
        Input.ActionPress("move_up");
        await Physics(60);
        Input.ActionRelease("move_up");
        await Physics(5);
        var at = AtPlace();
        var into = ((at.X - middle.X) * inwards.X) + ((at.Z - middle.Z) * inwards.Z);
        Expect(at.Y > -0.1f && into > -0.5f && into < 2f, $"camminando contro l'uscita di {Places.Current.Name} si arriva in {at}");
        Places.Invite.Refresh();
        var expected = to == Town ? "Vai in città" : "Torna al campo base";
        Expect(Places.Invite.Label is { Visible: true } label && label.Text == expected, $"all'uscita di {Places.Current.Name} si legge «{Places.Invite.Label.Text}», atteso «{expected}»");
        Input.ActionPress(InteractionInvite.Action);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ActionRelease(InteractionInvite.Action);
        var name = _main.Loading.GetNode<Label>("Place");
        Expect(_main.Loading.Covers && name.Atr(name.Text) == (to == Town ? "Città" : "Campo base"), $"viaggiando la schermata di caricamento dice «{name.Atr(name.Text)}»");
        await Physics(40);
        Expect(Places.Current?.Name == to && !_main.Loading.Covers, $"si va verso {to} e si è in {Places.Current?.Name}");
        if (Places.Current is { } there)
        {
            var arrival = there.Exits.Single().Arrival;
            Near(AtPlace(), new Vector3(arrival.X, arrival.Y, arrival.Z), $"chi va in {to} arriva");
            Expect(Places.Invite!.Chosen is null, $"appena arrivati in {to} c'è già l'invito a tornare");
        }
    }

    private Vector3 AtPlace() => Places.Level is { } level ? level.ToLocal(Play.Player.GlobalPosition) : Vector3.Inf;

    private Node3D Marker(Vector3 at)
    {
        var marker = new Node3D();
        Places.Level!.AddChild(marker);
        marker.Position = at;
        return marker;
    }

    private async Task Stand(Vector3 at)
    {
        Play.Player.PutBack(Places.Level!.ToGlobal(at));
        await Physics(5);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Places.Invite!.Refresh();
        Places.Level.GetNode<PlotHint>("PlotHint").Refresh();
    }

    private async Task At(double hour)
    {
        var minute = (int)(hour * 60);
        _main.Simulation!.State.Calendar.Decide(1, minute, minute);
        Play.GetNode<DayLight>("DayLight")._Process(10);
        await Physics(1);
    }

    private async Task Open(bool debugCommands = true)
    {
        _main = _mainScene.Instantiate<Main>();
        _main.DebugCommandsOverride = debugCommands;
        _host.AddChild(_main);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private void Close()
    {
        _host.RemoveChild(_main);
        _main.Free();
    }

    private async Task Physics(int count)
    {
        for (var step = 0; step < count; step++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Near(Vector3 at, Vector3 expected, string what) => Expect(at.DistanceTo(expected) < Tolerance, $"{what} in {at}, atteso {expected}");

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"luoghi: {failure}");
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
