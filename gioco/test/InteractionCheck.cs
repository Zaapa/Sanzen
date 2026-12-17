using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della città e dei mercanti (SNZ-30). Nella città vera, aperta come luogo da provare: i due mercanti stanno ognuno al suo
/// marcatore, ognuno col suo modello (SNZ-5) nell'idle, fermi, non si colpiscono e fermano chi cammina; lontano non c'è nessun
/// invito, davanti al bancone di ognuno c'è il suo, «Parla con» e il suo nome, nella lingua di adesso, e <c>interact</c> lo usa; un compagno vicino al mercante non fa
/// comparire l'invito a chi è lontano, e con una schermata aperta non c'è. La regola della città: i barili della bottega del fabbro
/// si vedono e fermano, il baule (un'interazione finta, registrata solo qui) non si offre; nella stessa bottega da sola sì. Il
/// passaggio a sud ferma chi ci cammina, prima del bordo.
/// </summary>
public static class InteractionCheck
{
    private const string Town = "citta";
    private const string Smithy = "bottega_fabbro";

    // Quanto lontano dal bancone, verso nord, sta chi ci parla: il bancone dei due mercanti guarda a nord.
    private const float BeforeTheCounter = 2.7f;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        var chests = new List<InteractionSpot>();
        var catalog = GameComposition.Interactions(content).Register(new FakeChest(chests));
        var play = await Open(host, testPlayScene, levels, catalog);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            trial.Go(Town);
            await Frames(host, 3);
            failures.AddRange(TheMerchants(trial, content));
            failures.AddRange(await TownCheck.TheMerchantModels(host, Spots(trial).Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant)));
            failures.AddRange(await TheInvitation(host, play, trial));
            failures.AddRange(await TheTownRule(host, play, trial, chests));
        }
        finally
        {
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    private static List<string> TheMerchants(LevelTrial trial, ContentDb content)
    {
        var failures = new List<string>();
        var merchants = Spots(trial).Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant).ToList();
        var ids = merchants.Select(spot => spot.Marker!.Id).Order(StringComparer.Ordinal).ToList();
        if (!ids.SequenceEqual(content.Merchants.All.Select(merchant => merchant.Id.Value).Order(StringComparer.Ordinal)) || ids.Count != 2)
        {
            failures.Add($"città: i mercanti in città sono {string.Join(", ", ids)}, attesi quelli di mercanti.json, il fabbro e l'erborista");
        }

        foreach (var spot in merchants)
        {
            var marker = spot.Marker!;
            var expected = trial.Shown!.Position + new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f);
            var obstacle = spot.GetNodeOrNull<StaticBody3D>("Merchant/Obstacle");
            if (spot.GlobalPosition.DistanceTo(expected) > 0.01f)
            {
                failures.Add($"città: il mercante {marker.Id} non sta al centro della cella del suo marcatore ({spot.GlobalPosition}, atteso {expected})");
                continue;
            }

            if (spot.FindChildren("*", nameof(Hurtbox), true, false).Count > 0 || spot.FindChildren("*", nameof(Area3D), true, false).Count > 0)
            {
                failures.Add($"città: il mercante {marker.Id} si può colpire");
            }

            if (obstacle is not { CollisionLayer: 1u })
            {
                failures.Add($"città: il mercante {marker.Id} non ferma chi cammina, o ferma la camera e i colpi (strati {obstacle?.CollisionLayer})");
            }
        }

        return failures;
    }

    private static async Task<List<string>> TheInvitation(Node host, TestPlay play, LevelTrial trial)
    {
        var failures = new List<string>();
        var invite = trial.Shown!.GetNodeOrNull<InteractionInvite>("InteractionInvite");
        if (invite is null)
        {
            return ["città: il luogo non ha l'invito"];
        }

        // Al punto d'inizio, lontano da tutti e due.
        await PutPlayer(host, play, trial.Arrival!.Value);
        if (invite.Chosen is not null || invite.Label.Visible)
        {
            failures.Add($"città: all'inizio, lontano dai mercanti, c'è l'invito «{invite.Label.Text}»");
        }

        var used = new List<InteractionSpot>();
        foreach (var spot in Spots(trial).Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant))
        {
            spot.Used += used.Add;
            var before = spot.GlobalPosition + new Vector3(0f, 0f, -BeforeTheCounter);
            await PutPlayer(host, play, before);
            var name = TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.MerchantType, spot.Marker!.Id!)).ToString();
            var text = TextTemplate.Fill(TranslationServer.Translate(MerchantInteraction.TalkKey).ToString(), new Dictionary<string, string> { ["name"] = name });
            if (invite.Chosen != spot || !invite.Label.Visible || invite.Label.Text != text || text.Contains("interaction.", StringComparison.Ordinal) || text.Contains("merchant.", StringComparison.Ordinal))
            {
                failures.Add($"città: davanti al bancone di {spot.Marker.Id} l'invito è «{invite.Label.Text}» ({(invite.Label.Visible ? "visibile" : "nascosto")}), atteso «{text}»");
                continue;
            }

            Input.ActionPress(InteractionInvite.Action);
            await Frames(host, 2);
            Input.ActionRelease(InteractionInvite.Action);
            await Frames(host, 1);
            if (used.Count != 1 || used[0] != spot)
            {
                failures.Add($"città: «{InteractionInvite.Action}» davanti a {spot.Marker.Id} non parla con lui ({used.Count} usi)");
            }

            used.Clear();
            spot.Used -= used.Add;
        }

        // In inglese, col nome inglese.
        var locale = TranslationServer.GetLocale();
        TranslationServer.SetLocale("en");
        var blacksmith = Spots(trial).First(spot => spot.Marker?.Id == "blacksmith");
        await PutPlayer(host, play, blacksmith.GlobalPosition + new Vector3(0f, 0f, -BeforeTheCounter));
        if (invite.Label.Text != "Talk to the blacksmith")
        {
            failures.Add($"città: in inglese l'invito è «{invite.Label.Text}»");
        }

        TranslationServer.SetLocale(locale);
        failures.AddRange(await TheList(host, play, trial, invite, blacksmith));

        // Con una schermata aperta non c'è.
        var screen = new Button { Name = "OpenScreen" };
        play.AddChild(screen);
        screen.GrabFocus();
        invite.Refresh();
        if (invite.Label.Visible)
        {
            failures.Add("città: con una schermata aperta c'è l'invito");
        }

        play.RemoveChild(screen);
        screen.Free();

        // In gruppo: un compagno davanti al bancone non fa comparire l'invito a chi è lontano.
        var companion = new Node3D { Name = "Companion" };
        trial.Shown!.AddChild(companion);
        companion.GlobalPosition = blacksmith.GlobalPosition + new Vector3(0f, 0f, -BeforeTheCounter);
        await PutPlayer(host, play, trial.Arrival!.Value);
        if (invite.Chosen is not null)
        {
            failures.Add("città: un compagno vicino al fabbro fa comparire l'invito a chi è lontano");
        }

        companion.QueueFree();
        return failures;
    }

    // SNZ-217: l'invito porta il simbolo del tasto, quello del dispositivo usato per ultimo; con due cose a portata è un elenco di due
    // righe, la rotellina (o la croce) sposta la scelta senza andare oltre, e «interact» usa quella evidenziata. Con una sola, la rotellina passa.
    private static async Task<List<string>> TheList(Node host, TestPlay play, LevelTrial trial, InteractionInvite invite, InteractionSpot blacksmith)
    {
        var failures = new List<string>();
        var viewport = play.GetViewport();
        var witness = new InputWitness { Name = "InputWitness" };
        play.AddChild(witness);
        await PutPlayer(host, play, blacksmith.GlobalPosition + new Vector3(0f, 0f, -BeforeTheCounter));
        if (!Wheel(viewport, witness, MouseButton.WheelDown))
        {
            failures.Add("invito: con una cosa sola a portata la rotellina non arriva al gioco");
        }

        var devices = play.Player.Devices;
        devices.KeyboardMouseUsed();
        invite.Refresh();
        if (KeyOf(invite)?.Text != "E")
        {
            failures.Add($"invito: con mouse e tastiera il tasto accanto all'invito è «{KeyOf(invite)?.Text}», atteso «E»");
        }

        devices.GamepadUsed();
        invite.Refresh();
        if (KeyOf(invite)?.Text != "X")
        {
            failures.Add($"invito: col controller il tasto accanto all'invito è «{KeyOf(invite)?.Text}», atteso «X» (il pulsante a sinistra)");
        }

        devices.KeyboardMouseUsed();

        // Una seconda cosa, accanto al personaggio, a portata insieme al fabbro.
        var extra = InteractionSpot.On("Extra", () => "Prova accanto", () => { });
        trial.Shown!.AddChild(extra);
        extra.GlobalPosition = play.Player.GlobalPosition + new Vector3(0.8f, 0f, 0.6f);
        var nearby = invite.Nearby;
        invite.Nearby = () => [extra];
        var used = new List<InteractionSpot>();
        blacksmith.Used += used.Add;
        extra.Used += used.Add;
        try
        {
            invite.Refresh();
            var rows = invite.FindChildren("Row*", nameof(PanelContainer), true, false).OfType<PanelContainer>().Count(row => row.Visible);
            var first = invite.Chosen;
            var second = first == blacksmith ? extra : blacksmith;
            if (rows != 2 || first is null)
            {
                return [.. failures, $"invito: con il fabbro e un'altra cosa a portata l'elenco ha {rows} righe, attese 2 (scelto {first?.Name})"];
            }

            var passed = Wheel(viewport, witness, MouseButton.WheelDown);
            await Frames(host, 1);
            if (invite.Chosen != second || invite.Label.Text != second.Invitation() || passed)
            {
                failures.Add($"invito: la rotellina in giù non sposta la scelta su {second.Name} (scelto {invite.Chosen?.Name}, «{invite.Label.Text}»), o arriva al gioco ({passed})");
            }

            Input.ActionPress(InteractionInvite.Action);
            await Frames(host, 2);
            Input.ActionRelease(InteractionInvite.Action);
            await Frames(host, 1);
            if (used.Count != 1 || used[0] != second)
            {
                failures.Add($"invito: «{InteractionInvite.Action}» non usa la scelta evidenziata, {second.Name} ({string.Join(", ", used.Select(spot => spot.Name))})");
            }

            Wheel(viewport, witness, MouseButton.WheelUp);
            await Frames(host, 1);
            if (invite.Chosen != first)
            {
                failures.Add($"invito: la rotellina in su non riporta la scelta su {first.Name} ({invite.Chosen?.Name})");
            }

            viewport.PushInput(new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown, Pressed = true });
            viewport.PushInput(new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown, Pressed = false });
            await Frames(host, 1);
            if (invite.Chosen != second || KeyOf(invite)?.Text != "X")
            {
                failures.Add($"invito: la croce in giù non sposta la scelta su {second.Name} col tasto del controller ({invite.Chosen?.Name}, «{KeyOf(invite)?.Text}»)");
            }

            failures.AddRange(await NoAllocations(host, play, trial, invite, extra));
        }
        finally
        {
            blacksmith.Used -= used.Add;
            invite.Nearby = nearby;
            trial.Shown!.RemoveChild(extra);
            extra.Free();
            devices.KeyboardMouseUsed();
            invite.Refresh();
            play.RemoveChild(witness);
            witness.Free();
        }

        return failures;
    }

    // Con l'elenco aperto, lontano dai mercanti e con due cose dal testo fisso, l'invito non alloca a ogni fotogramma (SNZ-217).
    private static async Task<List<string>> NoAllocations(Node host, TestPlay play, LevelTrial trial, InteractionInvite invite, InteractionSpot extra)
    {
        var other = InteractionSpot.On("Other", () => "Prova di fronte", () => { });
        trial.Shown!.AddChild(other);
        try
        {
            await PutPlayer(host, play, trial.Arrival!.Value);
            (extra.GlobalPosition, other.GlobalPosition) = (play.Player.GlobalPosition + new Vector3(0.8f, 0f, 0.6f), play.Player.GlobalPosition + new Vector3(-0.6f, 0f, -0.8f));
            IReadOnlyList<InteractionSpot> both = [extra, other];
            invite.Nearby = () => both;
            await Frames(host, 2);
            var probe = new AllocationProbe();
            play.AddChild(probe);
            await probe.Finished;
            var (rows, frames, steps, bytes) = (invite.ShownRows, probe.Frames, probe.Steps, probe.Bytes);
            play.RemoveChild(probe);
            probe.Free();
            GD.Print($"[test-game] invito con l'elenco: {frames} fotogrammi e {steps} passi allocano {bytes} byte");
            return rows == 2 && bytes < CameraCheck.MaxFrameBytes * (frames + steps)
                ? []
                : [$"invito: con l'elenco aperto ({rows} righe) {frames} fotogrammi e {steps} passi allocano {bytes} byte, al più {CameraCheck.MaxFrameBytes} l'uno"];
        }
        finally
        {
            trial.Shown!.RemoveChild(other);
            other.Free();
        }
    }

    // La rotellina, premuta e lasciata: vero se è arrivata al gioco (a chi la sente fra gli input che nessuno ha preso). Fuori dalla
    // finestra, perché non la prendano i riquadri dell'interfaccia sotto il puntatore.
    private static bool Wheel(Viewport viewport, InputWitness witness, MouseButton button)
    {
        var (at, before) = (new Vector2(-50f, -50f), witness.Wheels);
        viewport.PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = at, GlobalPosition = at, Factor = 1f });
        viewport.PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = at, GlobalPosition = at, Factor = 1f });
        return witness.Wheels != before;
    }

    // Il simbolo del tasto accanto alla scelta, se c'è.
    private static Label? KeyOf(InteractionInvite invite) =>
        invite.FindChildren("Key", nameof(Label), true, false).OfType<Label>().FirstOrDefault(label => label.IsVisibleInTree());

    private static async Task<List<string>> TheTownRule(Node host, TestPlay play, LevelTrial trial, List<InteractionSpot> chests)
    {
        var failures = new List<string>();
        var plan = trial.Level!.Plan;
        var space = play.GetWorld3D().DirectSpaceState;
        var corner = trial.Shown!.Position;

        // I barili della bottega del fabbro ci sono, e fermano.
        var barrels = plan.Pieces.Where(placed => placed.Piece.Breakable).ToList();
        if (barrels.Count == 0 || !trial.Level.Blocks().Any(block => block.Name.ToString().StartsWith("barile_", StringComparison.Ordinal)))
        {
            failures.Add($"città: i barili della bottega del fabbro non si vedono ({barrels.Count} barili)");
        }

        foreach (var barrel in barrels)
        {
            var at = corner + new Vector3(barrel.X, barrel.Y + 0.5f, barrel.Z);
            if (space.IntersectPoint(new PhysicsPointQueryParameters3D { Position = at, CollisionMask = 1u }).Count == 0)
            {
                failures.Add($"città: il barile in {barrel.X} {barrel.Y} {barrel.Z} non ferma chi cammina");
            }
        }

        if (chests.Count != 0 || !plan.Markers.Any(marker => marker.Kind == LevelMarkerKind.Chest))
        {
            failures.Add($"città: il baule della bottega del fabbro si offre ({chests.Count})");
        }

        // Il passaggio a sud, chiuso finché non c'è il viaggio (SNZ-35): chi ci cammina si ferma prima del bordo.
        var exit = plan.Level.Markers.Single(marker => marker.Kind == LevelMarkerKind.Exit);
        foreach (var (x, z) in exit.Cells)
        {
            var from = corner + new Vector3(x + 0.5f, 0.9f, z - 1.5f);
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + new Vector3(0f, 0f, 4f), 1u));
            if (hit.Count == 0 || hit["position"].AsVector3().Z - corner.Z > plan.Level.Depth)
            {
                failures.Add($"città: il passaggio a sud non ferma chi cammina nella cella {x} {z}: si cade dal bordo");
            }
        }

        // La stessa bottega da sola, che non è una città: il baule si offre, come prima.
        trial.Go(Smithy);
        await Frames(host, 2);
        if (chests.Count != 1 || chests[0].Marker?.Kind != LevelMarkerKind.Chest)
        {
            failures.Add($"bottega del fabbro da sola: il baule non si offre ({chests.Count})");
        }

        return failures;
    }

    private static IEnumerable<InteractionSpot> Spots(LevelTrial trial) => trial.Level?.GetChildren().OfType<InteractionSpot>() ?? [];

    private static async Task PutPlayer(Node host, TestPlay play, Vector3 at)
    {
        play.Player.GlobalPosition = at;
        await Frames(host, 2);
        play.Player.GlobalPosition = at;
        play.GetNode<Node3D>("TrialPlace").GetNode<InteractionInvite>("InteractionInvite").Refresh();
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task<TestPlay> Open(Node host, PackedScene scene, LevelLibrary levels, InteractionCatalog catalog)
    {
        var play = scene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = levels;
        play.Interactions = catalog;
        host.AddChild(play);
        await Frames(host, 3);
        return play;
    }

    // Il baule è di un'altra card: questa finta dice solo se il luogo lo offre.
    private sealed class FakeChest(List<InteractionSpot> made) : IInteraction
    {
        public LevelMarkerKind Marker => LevelMarkerKind.Chest;

        public InteractionSpot Create(LevelMarker marker)
        {
            var spot = InteractionSpot.At(marker, () => "baule", () => { });
            made.Add(spot);
            return spot;
        }
    }
}
