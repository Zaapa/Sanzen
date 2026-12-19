using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// SNZ-308, le prove del tester, dal gioco vero in città e dall'input vero (l'azione <c>interact</c> davanti al bancone, i tasti, il
/// mouse, il controller), da soli. Prova a rompere la finestra del dialogo: E premuto di nuovo a dialogo aperto non lo riapre da capo
/// e non ne apre un secondo; E due volte di fila lo apre una volta; Esc a metà lo chiude senza aprire il menu in partita, e E lo
/// riapre dal saluto; B chiude; a finestra aperta il personaggio non cammina e l'inventario non si apre, anche dopo un clic del mouse
/// fuori dalla finestra; con la fucina aperta E sul mercante non apre il dialogo; cambiare lingua a finestra aperta traduce; chiuso
/// il dialogo con «Arrivederci» il personaggio torna a camminare.
/// </summary>
public static class DialogueTesterCheck
{
    private const string CampaignName = "Prova SNZ-308 tester";
    private const string Town = "citta";
    private const string Smith = "blacksmith";
    // Quanto lontano dal mercante, verso sud, sta chi ci parla: nella città babilonese (SNZ-363) le botteghe guardano a sud.
    private const float BeforeTheCounter = 2.7f;
    private const float Still = 0.05f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        // Si comincia davanti al portale dell'altare: nella città alta (SNZ-363) il punto di prima, a terra a quota 0, non ha più pavimento,
        // e un punto senza pavimento riporta al campo base (SNZ-114).
        var altar = probe.Levels is { } levels ? new PlaceMap(levels.All, "test_play").AltarOf(Town) : null;
        Stop(host, probe);
        if (altar is not { At: var start })
        {
            failures.Add("dialoghi (tester): la città non ha il portale dell'altare da cui cominciare");
            return Told(failures);
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), new CharacterLocation(Town, start.X, start.Y, start.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Physics(host, 30);
        try
        {
            if (main.Dialogue is not { } screen || main.World.GetChild(0) is not TestPlay play || play.Places is not { Invite: { } invite } places
                || places.Current?.Name != Town)
            {
                failures.Add("dialoghi (tester): con «Continua» in città mancano la finestra, i luoghi o l'invito");
                return Told(failures);
            }

            var smith = invite.Spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant && spot.Marker.Id == Smith);
            if (smith is null)
            {
                failures.Add("dialoghi (tester): in città non c'è il fabbro fra gli inviti");
                return Told(failures);
            }

            var calendar = main.Simulation!.State.Calendar;
            calendar.MoveTo(calendar.Day, 12 * 60);
            var check = new Probe(host, main, play, screen, invite, smith, failures);
            await check.ETwiceOpensOnce();
            await check.EAgainDoesNotRestart();
            await check.OpenKeepsThePlayerAndTheInventoryStill();
            await check.AClickOutsideKeepsTheWindow();
            await check.EscMidwayClosesWithoutTheMenu();
            await check.BCloses();
            await check.TheLanguageChangesWhileOpen();
            await check.ByeLetsThePlayerWalk();
            await check.TheForgeOpenBlocksTheTalk();
        }
        finally
        {
            Stop(host, main);
        }

        return Told(failures);
    }

    private static List<string> Told(List<string> failures)
    {
        GD.Print(failures.Count == 0 ? "[test-game] dialoghi (tester): riusciti" : $"[test-game] dialoghi (tester): {failures.Count} falliti");
        foreach (var failure in failures)
        {
            GD.Print($"[test-game] dialoghi (tester): {failure}");
        }

        return failures;
    }

    private sealed class Probe(Node host, Main main, TestPlay play, DialogueScreen screen, InteractionInvite invite, InteractionSpot smith, List<string> failures)
    {
        private int Screens => play.GetChildren().OfType<DialogueScreen>().Count();

        private bool FocusInside => screen.GetViewport().GuiGetFocusOwner() is { } owner && screen.IsAncestorOf(owner);

        public async Task ETwiceOpensOnce()
        {
            await StandAtTheSmith();
            await PressInteract();
            await PressInteract();
            Expect(screen.Visible && screen.View?.Node == "greeting" && Screens == 1,
                $"E due volte di fila davanti al fabbro: finestra {(screen.Visible ? "aperta" : "chiusa")} su «{screen.View?.Node}», {Screens} finestre");
            Expect(FocusInside && invite.Label.Visible == false, $"a dialogo aperto il focus è fuori ({FocusInside}) o l'invito si vede ({invite.Label.Visible})");
        }

        public async Task EAgainDoesNotRestart()
        {
            await Pick("forge");
            Expect(screen.View?.Node == "forge", $"«Com'è lavorare qui?» porta a «{screen.View?.Node}»");
            await PressInteract();
            Expect(screen.Visible && screen.View?.Node == "forge" && Screens == 1,
                $"E a dialogo aperto su «forge»: ora su «{screen.View?.Node}», {(screen.Visible ? "aperta" : "chiusa")}, {Screens} finestre");
        }

        public async Task OpenKeepsThePlayerAndTheInventoryStill()
        {
            var at = play.Player.GlobalPosition;
            Input.ActionPress("move_up");
            await Physics(host, 30);
            Input.ActionRelease("move_up");
            await Physics(host, 2);
            Expect(play.Player.GlobalPosition.DistanceTo(at) < Still, $"a dialogo aperto, con «avanti», il personaggio si sposta di {play.Player.GlobalPosition.DistanceTo(at):0.00} m");

            await Send(new InputEventKey { PhysicalKeycode = Key.I, Keycode = Key.I, Pressed = true });
            Expect(main.Inventory is not { Visible: true } && screen.Visible, $"a dialogo aperto I apre l'inventario ({main.Inventory?.Visible}) o chiude il dialogo ({screen.Visible})");
        }

        public async Task AClickOutsideKeepsTheWindow()
        {
            var size = screen.GetViewport().GetVisibleRect().Size;
            var corner = new Vector2(size.X * 0.05f, size.Y * 0.05f);
            await Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = corner, GlobalPosition = corner, Pressed = true });
            var focus = FocusInside;
            var at = play.Player.GlobalPosition;
            Input.ActionPress("move_up");
            await Physics(host, 30);
            Input.ActionRelease("move_up");
            await Physics(host, 2);
            var moved = play.Player.GlobalPosition.DistanceTo(at);
            GD.Print($"[dialoghi tester] clic fuori: finestra {screen.Visible}, focus dentro {focus} ({screen.GetViewport().GuiGetFocusOwner()?.Name}), passi {moved:0.00} m");
            Expect(!screen.Visible || (focus && moved < Still),
                $"un clic fuori dalla finestra (in alto a sinistra) lascia il dialogo aperto senza il focus ({!focus}), e il personaggio cammina di {moved:0.00} m");
            if (screen.Visible && !FocusInside)
            {
                await Send(Escape());
                Expect(main.GameMenu is not { Visible: true } || !screen.Visible,
                    "dopo il clic fuori, Esc apre il menu in partita sopra il dialogo ancora aperto");
                main.GameMenu?.Close();
                await Frames(host, 2);
            }

            screen.Close();
            await Frames(host, 1);
        }

        public async Task EscMidwayClosesWithoutTheMenu()
        {
            await StandAtTheSmith();
            await PressInteract();
            await Pick("forge");
            await Send(Escape());
            Expect(!screen.Visible && screen.View is null && !FocusInside, $"Esc su «forge» lascia la finestra {(screen.Visible ? "aperta" : "chiusa")}");
            Expect(main.GameMenu is not { Visible: true }, "Esc che chiude il dialogo apre anche il menu in partita");
            main.GameMenu?.Close();
            await Frames(host, 2);

            await StandAtTheSmith();
            await PressInteract();
            Expect(screen.Visible && screen.View?.Node == "greeting" && screen.GetViewport().GuiGetFocusOwner() == screen.ChoiceButtons.FirstOrDefault(),
                $"dopo Esc, E riapre su «{screen.View?.Node}» col focus sulla prima scelta ({screen.GetViewport().GuiGetFocusOwner()?.Name})");
        }

        public async Task BCloses()
        {
            if (!screen.Visible)
            {
                await StandAtTheSmith();
                await PressInteract();
            }

            await Send(new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.B, Pressed = true });
            Expect(!screen.Visible, "B del controller non chiude il dialogo");
            Expect(main.GameMenu is not { Visible: true }, "B che chiude il dialogo apre il menu in partita");
        }

        public async Task TheLanguageChangesWhileOpen()
        {
            await StandAtTheSmith();
            await PressInteract();
            var italian = (screen.LineLabel.Text, screen.ChoiceButtons.Select(button => button.Text).ToList());
            Localization.SetLanguage("en", persist: false);
            await Frames(host, 2);
            var english = (screen.LineLabel.Text, screen.ChoiceButtons.Select(button => button.Text).ToList());
            Localization.SetLanguage("it", persist: false);
            await Frames(host, 2);
            Expect(english.Text != italian.Text && !english.Text.StartsWith("dialogue.", StringComparison.Ordinal)
                && english.Item2.Zip(italian.Item2).All(pair => pair.First != pair.Second && !pair.First.StartsWith("dialogue.", StringComparison.Ordinal)),
                $"a finestra aperta, in inglese la battuta è «{english.Text}» e le scelte {string.Join(" | ", english.Item2)}");
            Expect(screen.SpeakerLabel.Text == "il fabbro" && screen.LineLabel.Text == italian.Text, $"tornati all'italiano, chi parla è «{screen.SpeakerLabel.Text}»");
        }

        public async Task ByeLetsThePlayerWalk()
        {
            if (!screen.Visible)
            {
                await StandAtTheSmith();
                await PressInteract();
            }

            // Con la tastiera fino all'ultima scelta, «Arrivederci», e Invio.
            for (var step = 1; step < screen.ChoiceButtons.Count; step++)
            {
                await Send(new InputEventKey { Keycode = Key.Down, PhysicalKeycode = Key.Down, Pressed = true });
            }

            GD.Print($"[dialoghi tester] in fondo alle scelte il focus è su {screen.GetViewport().GuiGetFocusOwner()?.Name}");
            Expect(screen.GetViewport().GuiGetFocusOwner()?.Name == "bye", $"con le frecce in fondo il focus è su «{screen.GetViewport().GuiGetFocusOwner()?.Name}»");
            await Send(new InputEventKey { Keycode = Key.Enter, PhysicalKeycode = Key.Enter, Pressed = true });
            Expect(!screen.Visible && !FocusInside, "«Arrivederci» con Invio non chiude il dialogo");

            play.Camera.SetLook(Mathf.Pi, 0f);
            var at = play.Player.GlobalPosition;
            Input.ActionPress("move_down");
            await Physics(host, 30);
            Input.ActionRelease("move_down");
            await Physics(host, 2);
            Expect(play.Player.GlobalPosition.DistanceTo(at) > 0.3f, $"chiuso il dialogo, il personaggio cammina di {play.Player.GlobalPosition.DistanceTo(at):0.00} m");
        }

        public async Task TheForgeOpenBlocksTheTalk()
        {
            if (main.Crafting is not { } crafting)
            {
                Expect(false, "la scena non ha la schermata della fucina");
                return;
            }

            await StandAtTheSmith();
            crafting.Open(new StructureId("forge"));
            await Frames(host, 2);
            invite.Refresh();
            GD.Print($"[dialoghi tester] fucina aperta {crafting.Visible}, invito su «{invite.Chosen?.Marker?.Id}», visibile {invite.Label.Visible}");
            await PressInteract();
            Expect(crafting.Visible && !screen.Visible && Screens == 1,
                $"con la fucina aperta, E davanti al fabbro: fucina {(crafting.Visible ? "aperta" : "chiusa")}, dialogo {(screen.Visible ? "aperto" : "chiuso")}");
            await Send(Escape());
            Expect(!crafting.Visible && !screen.Visible, "Esc non chiude la fucina, o apre il dialogo");
            main.GameMenu?.Close();
            await Frames(host, 2);
        }

        private async Task StandAtTheSmith()
        {
            play.Player.PutBack(smith.GlobalPosition + new Vector3(0f, 0f, BeforeTheCounter));
            await Physics(host, 5);
            await Frames(host, 1);
            invite.Refresh();
            Expect(screen.Visible || main.Crafting is { Visible: true } || invite.Chosen == smith, $"davanti al bancone del fabbro l'invito è su «{invite.Chosen?.Marker?.Id}»");
        }

        private async Task PressInteract()
        {
            Input.ActionPress(InteractionInvite.Action);
            await Frames(host, 2);
            Input.ActionRelease(InteractionInvite.Action);
            await Frames(host, 2);
        }

        private async Task Pick(string choice)
        {
            screen.ChoiceButtons.FirstOrDefault(button => button.Name == choice)?.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(host, 2);
        }

        private async Task Send(InputEvent pressed)
        {
            Input.ParseInputEvent(pressed);
            await Frames(host, 1);
            var released = (InputEvent)pressed.Duplicate();
            switch (released)
            {
                case InputEventKey key:
                    key.Pressed = false;
                    break;
                case InputEventJoypadButton joy:
                    joy.Pressed = false;
                    break;
                case InputEventMouseButton mouse:
                    mouse.Pressed = false;
                    break;
            }

            Input.ParseInputEvent(released);
            await Frames(host, 2);
        }

        private static InputEventKey Escape() => new() { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true };

        private void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"dialoghi (tester): {failure}");
            }
        }
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task Physics(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }
}
