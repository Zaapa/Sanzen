using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.Tests.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del menu in partita (SNZ-93, RF-103): come si apre e si chiude, col mouse, la tastiera e il solo
/// controller; da soli il gioco si ferma e riprende da lì, ospitando no; uscendo si salva, anche con la X della
/// finestra. La conferma di chi ospita con qualcuno collegato e l'uscita del client sono in strumenti/test-membri e
/// strumenti/test-oggetti.
/// </summary>
public sealed class GameMenuCheck
{
    // Senza finestra lo schermo è di 64 pixel e le voci ci cadono sopra: un clic che le deve mancare le vuole altrove.
    private static readonly Vector2 OutOfTheWay = new(5000f, 0f);

    private readonly List<string> _failures;
    private readonly Node _host;
    private readonly Main _main;
    private readonly string _mode;

    private GameMenuCheck(Node host, Main main, string mode, List<string> failures)
    {
        _host = host;
        _main = main;
        _mode = mode;
        _failures = failures;
    }

    private SceneTree Tree => _host.GetTree();

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private GameMenu Menu => _main.GameMenu!;

    private bool IsOpen => _main.GameMenu is { Visible: true };

    private InventoryScreen Inventory => _main.Inventory!;

    private ThirdPersonCamera Camera => Play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");

    private PointerControl Pointer => Play.GetNode<PointerControl>("PointerControl");

    private Control? Focus => _host.GetViewport().GuiGetFocusOwner();

    private int EnemyHealth => Play.Dummy!.Combatant!.Health.Current;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        if (SaveLocation.FromCommandLine() is not { } root || SyncCheck.PortFromCommandLine() is not { } port)
        {
            return ["menu in partita: la prova non ha la cartella di prova o la porta dopo --"];
        }

        Localization.SetLanguage("it", persist: false);
        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        try
        {
            await With(host, mainScene, campaigns, null, failures, async check =>
            {
                await check.ItOpensAndCloses();
                await check.AnotherScreenComesFirst();
                await check.ItsScreens(invite: false);
                await check.AloneTheGameStops();
                await check.TheFrontViewEndsCleanly();
                await check.TheTriggerIsFollowed();
                await check.AFailedSaveAsks();
                await check.LeavingSavesAndComesBack();
            });
            await With(host, mainScene, campaigns, port, failures, async check =>
            {
                await check.ItsScreens(invite: true);
                await check.HostingNothingStops();
                await check.AHostAloneLeavesWithoutQuestions();
            });
        }
        finally
        {
            host.GetTree().Paused = false;
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task With(Node host, PackedScene mainScene, string campaigns, int? port, List<string> failures, Func<GameMenuCheck, Task> checks)
    {
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        try
        {
            await Frames(host, 1);
            CameraOptions.Use(CameraSettings.Default);
            var content = main.Simulation!.Content;
            var store = new CampaignStore(SaveLocation.OpenStorage(), content);
            var fighter = content.Classes.All.First(definition => definition.BasicAttack is not null);
            var created = CharacterCreation.Add(
                store.Create(Guid.NewGuid(), "Prova SNZ-93", "test", DateTimeOffset.Now).Value,
                content,
                new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, fighter.Id, content.Jobs.All[0].Id, Main.BaseCampStart)).Value;
            store.Save(created, DateTimeOffset.Now);
            var menu = main.Menu!;
            menu.RefreshCampaigns();
            if (port is { } hosted)
            {
                main.Session.Settings = NetworkSettings.Loopback(hosted, hosted + 1);
                main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
                menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
                menu.HostScreen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
                menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
            }
            else
            {
                main.ContinueCampaign(created.CampaignId);
            }

            await Physics(host, 2);
            await checks(new GameMenuCheck(host, main, port is null ? "da soli" : "ospitando", failures));
        }
        finally
        {
            main.Session.Leave();
            host.RemoveChild(main);
            main.Free();
        }
    }

    private async Task ItOpensAndCloses()
    {
        FaceTheDummy();
        await Physics(_host, 30);
        var health = EnemyHealth;
        foreach (var (open, close, name) in new (Action, Action, string)[]
                 {
                     (() => Tap(Key.Escape), () => Tap(Key.Escape), "Esc"),
                     (() => Tap(JoyButton.Start), () => Tap(JoyButton.Start), "Start"),
                     (() => Tap(JoyButton.Start), () => Tap(JoyButton.B), "B"),
                     (() => Tap(JoyButton.Start), () => Tap(JoyButton.A), "A su «Riprendi»"),
                 })
        {
            open();
            await Frames(_host, 2);
            Expect(IsOpen && Focus == Menu.ResumeButton && !Pointer.Captured && !Camera.Crosshair.Visible,
                $"aperto per {name}: visibile {IsOpen}, focus su {Focus?.Name}, puntatore del gioco {Pointer.Captured}, mirino {Camera.Crosshair.Visible}");
            close();
            await Frames(_host, 2);
            Expect(!IsOpen && Focus is null && !Tree.Paused && Pointer.Captured && Camera.Crosshair.Visible, $"con {name} non si chiude e non si torna a giocare");
        }

        // B da solo non lo apre; il clic su «Riprendi» non è un colpo, quello dopo sì. Senza finestra lo schermo è
        // di 64 pixel: il pulsante si porta lì, dove lo porta la scala dell'interfaccia disegnata per 1920 × 1080 (SNZ-75).
        Tap(JoyButton.B);
        Expect(!IsOpen, "B apre il menu");

        // Col menu chiuso B fa scattare (SNZ-113): si aspetta la fine, e si torna davanti al nemico.
        await Physics(_host, 30);
        FaceTheDummy();
        await Physics(_host, 30);
        Tap(Key.Escape);
        await Frames(_host, 2);
        var at = new Vector2(32f, 32f);
        Menu.Offset = (_host.GetViewport().GetFinalTransform().AffineInverse() * at) - Menu.ResumeButton.GetGlobalRect().GetCenter();
        await Frames(_host, 2);
        Click(at);
        await Frames(_host, 2);
        Expect(!IsOpen && EnemyHealth == health, $"il clic su «Riprendi» non chiude (aperto: {IsOpen}) o è un colpo ({health} → {EnemyHealth})");
        Click(Vector2.Zero);
        Expect(EnemyHealth < health, "chiuso il menu, il clic dopo non colpisce");
        Menu.Offset = Vector2.Zero;
        SkipCooldowns();
    }

    private async Task AnotherScreenComesFirst()
    {
        foreach (var (close, name) in new (Action, string)[] { (() => Tap(Key.Escape), "Esc"), (() => Tap(JoyButton.Start), "Start") })
        {
            Tap(Key.I);
            await Frames(_host, 2);
            var opened = Inventory.Visible;
            close();
            await Frames(_host, 2);
            Expect(opened && !Inventory.Visible && !IsOpen, $"con l'inventario aperto {name} lascia inventario {Inventory.Visible} e menu {IsOpen}");
        }
    }

    // Tutto col solo controller: croce e A per andare, B o Start per tornare.
    private async Task ItsScreens(bool invite)
    {
        Tap(JoyButton.Start);
        await Frames(_host, 2);
        var buttons = new[] { Menu.ResumeButton, Menu.OptionsButton, Menu.InviteButton, Menu.ReturnButton, Menu.QuitButton }.Where(button => button.Visible).ToList();
        Expect(Menu.InviteButton.Visible == invite, $"il codice d'invito {(invite ? "manca" : "c'è")}");
        var reached = new List<Control?> { Focus };
        for (var step = 1; step < buttons.Count; step++)
        {
            Tap(JoyButton.DpadDown);
            reached.Add(Focus);
        }

        Expect(reached.SequenceEqual(buttons), $"con la croce si passa da {string.Join(", ", reached.Select(control => control?.Name))}");
        Expect(buttons.All(button => !button.Atr(button.Text).Contains("menu.", StringComparison.Ordinal)), "una voce mostra la chiave del testo");

        Menu.OptionsButton.GrabFocus();
        Tap(JoyButton.A);
        await Frames(_host, 2);
        var size = Menu.Panel.GetCombinedMinimumSize();
        Expect(Menu.OptionsScreen?.IsVisibleInTree() == true && !Menu.Home.Visible && Focus is not null && Menu.OptionsScreen.IsAncestorOf(Focus), "«Opzioni» non apre le Opzioni");
        Expect(size.X <= 1920f && size.Y <= 1080f, $"le Opzioni chiedono {size} pixel, lo schermo ne ha 1920 × 1080");
        Tap(JoyButton.B);
        Expect(IsOpen && Menu.Home.Visible && Focus == Menu.OptionsButton, "da «Opzioni» con B non si torna al menu in partita");
        Tap(JoyButton.A);
        Tap(JoyButton.Start);
        Expect(IsOpen && Menu.Home.Visible && Focus == Menu.OptionsButton, "da «Opzioni» con Start non si torna al menu in partita");

        if (invite)
        {
            var copied = string.Empty;
            Menu.CopyToClipboard = text => copied = text;
            Tap(JoyButton.DpadDown);
            Tap(JoyButton.A);
            await Frames(_host, 2);
            var code = _main.Session.Invite!.Encode();
            Expect(Menu.Invite.IsVisibleInTree() && Menu.InviteCode.Text == code, $"il codice mostrato è «{Menu.InviteCode.Text}», quello della partita «{code}»");
            Tap(JoyButton.A);
            Expect(copied == code && Menu.Copied.Visible, $"«Copia» copia «{copied}»");
            Tap(JoyButton.B);
            Expect(Menu.Home.Visible && Focus == Menu.InviteButton, "dal codice d'invito con B non si torna al menu in partita");
        }

        Tap(JoyButton.Start);
        await Frames(_host, 2);
        Expect(!IsOpen, "Start non chiude il menu");
    }

    private async Task AloneTheGameStops()
    {
        FaceTheDummy();
        await Physics(_host, 30);
        SkipCooldowns();
        var own = Play.PlayerCombat.Combatant!;
        var strike = Play.Play!.Carried!.CharacterClass.BasicAttack!.Value;
        own.Protect(60);
        Click(Vector2.Zero);
        Tap(Key.Escape);
        Menu.Offset = OutOfTheWay;
        var before = (own.ProtectedSeconds, Cooldown: own.Abilities.RemainingCooldown(strike), Play.Player.GlobalPosition, Camera.LookYaw, EnemyHealth);
        Input.ActionPress("move_down");
        Tap(Key.I);
        Push(new InputEventMouseMotion { ScreenRelative = new Vector2(300f, 80f), Relative = new Vector2(300f, 80f) });
        Click(Vector2.Zero);
        await Wait(0.4);
        var during = (own.ProtectedSeconds, Cooldown: own.Abilities.RemainingCooldown(strike), Play.Player.GlobalPosition, Camera.LookYaw, EnemyHealth);
        Expect(Tree.Paused && before.Cooldown > 0 && during == before && !Inventory.Visible, $"aperto il menu il gioco non si ferma, o un tasto muove, gira o colpisce: {before} → {during}");
        Input.ActionRelease("move_down");
        Tap(Key.Escape);
        await Wait(0.4);
        var after = (own.ProtectedSeconds, Cooldown: own.Abilities.RemainingCooldown(strike));
        Menu.Offset = Vector2.Zero;
        Expect(!Tree.Paused && after.ProtectedSeconds < before.ProtectedSeconds - 0.2 && after.ProtectedSeconds > before.ProtectedSeconds - 1 && after.Cooldown < before.Cooldown,
            $"chiuso il menu il gioco non riprende da dov'era: {before} → {after}");
        SkipCooldowns();
    }

    private async Task HostingNothingStops()
    {
        SkipCooldowns();
        var own = Play.PlayerCombat.Combatant!;
        own.Protect(0.2);
        Tap(Key.Escape);
        Menu.Offset = OutOfTheWay;
        var at = Play.Player.GlobalPosition;
        var yaw = Camera.LookYaw;
        Input.ActionPress("move_down");
        Tap(Key.I);
        Tap(JoyButton.Back);
        Push(new InputEventMouseMotion { ScreenRelative = new Vector2(300f, 80f), Relative = new Vector2(300f, 80f) });
        await Wait(0.4);
        var enemy = EnemyHealth;
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false });
        Play.DummyHitsPlayer();
        Input.ActionRelease("move_down");
        Expect(IsOpen && !Tree.Paused && own.ProtectedSeconds <= 0 && own.Health.Current < own.Health.Max,
            $"ospitando, anche da solo, il menu ferma il gioco: pausa {Tree.Paused}, protezione {own.ProtectedSeconds}, vita {own.Health.Current}/{own.Health.Max}");
        Expect(Play.Player.GlobalPosition == at && Camera.LookYaw == yaw && EnemyHealth == enemy && !Inventory.Visible,
            $"ospitando, col menu aperto un tasto muove, gira, colpisce o apre l'inventario ({Inventory.Visible}): {at} → {Play.Player.GlobalPosition}");
        Tap(Key.Escape);
        await Frames(_host, 2);
        Expect(!IsOpen && Pointer.Captured, "ospitando il menu non si chiude");
        Menu.Offset = Vector2.Zero;
    }

    private async Task TheFrontViewEndsCleanly()
    {
        FaceTheDummy();
        await Wait(0.6);
        var before = Camera.GlobalTransform;
        Push(Front(true));
        await Wait(0.15);
        var turning = Camera.GlobalTransform;
        Tap(Key.Escape);
        await Wait(0.6);
        Push(Front(false));
        Tap(Key.Escape);
        await Frames(_host, 2);
        Expect(turning.Origin.DistanceTo(before.Origin) > 0.1f && !Camera.FrontView && Camera.CanAim && Camera.GlobalPosition.DistanceTo(before.Origin) < 0.01f,
            $"aperto il menu a metà della vista frontale, poi la camera è in {Camera.GlobalPosition}, era in {before.Origin}; vista frontale {Camera.FrontView}, mirino {Camera.CanAim}");
    }

    // Il grilletto tenuto mentre il menu si apre e si chiude: lasciato col gioco fermo, la pressione dopo colpisce;
    // premuto col gioco fermo, chiudendo non colpisce.
    private async Task TheTriggerIsFollowed()
    {
        FaceTheDummy();
        await Physics(_host, 30);
        SkipCooldowns();
        Push(Trigger(1f));
        Tap(Key.Escape);
        Push(Trigger(0f));
        Tap(Key.Escape);
        await Frames(_host, 2);
        SkipCooldowns();
        var health = EnemyHealth;
        Push(Trigger(1f));
        Expect(EnemyHealth < health, "lasciato il grilletto a menu aperto, la pressione dopo non colpisce");
        Push(Trigger(0f));

        Tap(Key.Escape);
        Push(Trigger(0.9f));
        Tap(Key.Escape);
        await Frames(_host, 2);
        SkipCooldowns();
        health = EnemyHealth;
        Push(Trigger(1f));
        Expect(EnemyHealth == health, "il grilletto premuto a menu aperto colpisce appena si chiude");
        Push(Trigger(0f));
    }

    private async Task AFailedSaveAsks()
    {
        var quit = false;
        _main.QuitOverride = () => quit = true;
        Tap(Key.Escape);
        await Frames(_host, 2);
        var save = Menu.Save;
        Menu.Save = () => SaveErrorCodes.SaveWriteFailed;
        Press(Menu.QuitButton);
        Expect(!quit && Menu.Confirm.IsVisibleInTree() && Focus == Menu.StayButton && Menu.ConfirmText.Text.StartsWith("Salvataggio non riuscito", StringComparison.Ordinal),
            $"se il salvataggio non riesce si esce lo stesso ({quit}) o non si dice perché: «{Menu.ConfirmText.Text}»");
        Press(Menu.StayButton);
        Expect(Menu.Home.Visible && Focus == Menu.QuitButton, "«Indietro» non torna al menu in partita");
        Press(Menu.QuitButton);
        Press(Menu.ConfirmButton);
        Expect(quit, "confermando non si esce");
        Menu.Save = save;
        _main.QuitOverride = null;
        Menu.Close();
        await Frames(_host, 2);
    }

    private async Task LeavingSavesAndComesBack()
    {
        var campaignId = _main.Campaign!.CampaignId;
        var quit = false;
        _main.QuitOverride = () => quit = true;

        // Le tre uscite salvano allo stesso modo: ognuna da un punto diverso, col menu aperto e il gioco fermo.
        var exits = new (Action Leave, string Name)[]
        {
            (() => Press(Menu.QuitButton), "«Esci dal gioco»"),
            (() => _main.Notification((int)Node.NotificationWMCloseRequest), "la X della finestra"),
            (() => Press(Menu.ReturnButton), "«Torna al menu principale»"),
        };
        var at = Vector3.Zero;
        for (var index = 0; index < exits.Length; index++)
        {
            at = new Vector3(-7f + index, 0f, 4f);
            Play.Player.GlobalPosition = at;
            await Physics(_host, 2);
            Tap(Key.Escape);
            await Frames(_host, 2);
            exits[index].Leave();
            Expect(SavedPlace(campaignId).DistanceTo(at) < 0.05f, $"{exits[index].Name} salva il personaggio in {SavedPlace(campaignId)}, era in {at}");
            Expect(quit == (index < 2), $"{exits[index].Name}: il gioco si chiude {quit}");
            quit = false;
            _main.GameMenu?.Close();
            await Frames(_host, 2);
        }

        Expect(_main.World.GetChildCount() == 0 && _main.Menu is { ContinueButton.Disabled: false } && !Tree.Paused && Input.MouseMode == Input.MouseModeEnum.Visible,
            $"«Torna al menu principale» non porta al menu, o lascia il gioco fermo ({Tree.Paused})");

        // Si riprende da lì, e si gioca.
        _main.ContinueCampaign(campaignId);
        await Physics(_host, 2);
        Expect(_main.World.GetChildCount() == 1 && Play.Player.GlobalPosition.DistanceTo(at) < 0.05f && Pointer.Captured && Play.Player.CanProcess(),
            $"dopo «Torna al menu principale», «Continua» riprende in {Play.Player.GlobalPosition}, non in {at}");
        _main.QuitOverride = null;
    }

    private async Task AHostAloneLeavesWithoutQuestions()
    {
        var campaignId = _main.Campaign!.CampaignId;
        var at = new Vector3(-6f, 0f, 5f);
        Play.Player.GlobalPosition = at;
        await Physics(_host, 2);
        Tap(Key.Escape);
        await Frames(_host, 2);
        Press(Menu.ReturnButton);
        await Frames(_host, 2);
        Expect(_main.World.GetChildCount() == 0 && _main.Menu is not null && _main.Session.State == SessionState.Idle && SavedPlace(campaignId).DistanceTo(at) < 0.05f,
            $"senza nessuno collegato «Torna al menu principale» non chiude la partita (stato {_main.Session.State}) o non salva ({SavedPlace(campaignId)})");
    }

    private Vector3 SavedPlace(Guid campaignId)
    {
        var place = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaignId).Value.Characters[0].Location;
        return new Vector3(place.X, place.Y, place.Z);
    }

    private void FaceTheDummy()
    {
        Play.Player.GlobalPosition = Play.Dummy!.GlobalPosition + new Vector3(0f, 0f, 1.3f);
        Camera.SetLook(0f, 0f);
    }

    private void SkipCooldowns() => _main.Simulation!.Tick(new SimTick(0, 2));

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"menu in partita, {_mode}: {failure}");
        }
    }

    private static void Press(Button button) => button.EmitSignal(BaseButton.SignalName.Pressed);

    private static InputEventKey Front(bool pressed) => new() { PhysicalKeycode = Key.V, Keycode = Key.V, Pressed = pressed };

    private static InputEventJoypadMotion Trigger(float value) => new() { Axis = JoyAxis.TriggerRight, AxisValue = value };

    private static void Tap(Key key)
    {
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private static void Tap(JoyButton button)
    {
        Push(new InputEventJoypadButton { ButtonIndex = button, Pressed = true });
        Push(new InputEventJoypadButton { ButtonIndex = button, Pressed = false });
    }

    private static void Click(Vector2 at)
    {
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at });
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
    }

    private static void Push(InputEvent inputEvent)
    {
        Input.ParseInputEvent(inputEvent);
        Input.FlushBufferedEvents();
    }

    private async Task Wait(double seconds)
    {
        await _host.ToSignal(Tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        await Frames(_host, 2);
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

        await Frames(host, 2);
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
