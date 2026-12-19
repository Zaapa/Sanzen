using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Targeting;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.Tests.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-067, dalla scena principale: una partita ospitata sul loopback, così si vede anche ciò che
/// parte verso gli altri. La vista e come gira, la spalla, il puntatore, il mirino e il colpo, i muri della
/// stanza e del corridoio di prova, la dissolvenza, la vista frontale, le opzioni in gioco e la riga di misura.
/// Senza finestra il motore non cattura il puntatore e non disegna: si guarda che cosa chiede
/// <see cref="PointerControl"/> e dove sta la camera.
/// </summary>
public sealed class CameraCheck
{
    private const float Degree = Mathf.Pi / 180f;

    // Il giro della vista frontale, dalla tabella di ARCHITETTURA §7.3, e il fotogramma a cui lo si guarda.
    private const double TurnSeconds = 0.35;
    private const double Frame = 1.0 / 120;

    // Un solo GetNode("…") o GetChildren() a fotogramma costa di più.
    public const long MaxFrameBytes = 300;

    private readonly List<string> _failures = [];
    private readonly Node _host;
    private readonly Main _main;
    private readonly TestPlay _play;
    private readonly PlayerController _player;

    // Se la classe colpisce con l'arma che porta anche senza averne una indossata (SNZ-5): allora niente pugni.
    private bool StrikesWithWeapon => _player.GetNode("Body") is ModularRig { Outfit.Draw.StrikesWithWeapon: true };
    private readonly ThirdPersonCamera _camera;
    private readonly PointerControl _pointer;

    private CameraCheck(Node host, Main main)
    {
        _host = host;
        _main = main;
        _play = (TestPlay)main.World.GetChild(0);
        _player = _play.Player;
        _camera = _play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        _pointer = _play.GetNode<PointerControl>("PointerControl");
    }

    private Vector3 Head => _player.GlobalPosition + (Vector3.Up * _camera.Height);

    private Combatant Enemy => _play.Dummy!.Combatant!;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var root = SaveLocation.FromCommandLine();
        if (root is null || SyncCheck.PortFromCommandLine() is not { } port)
        {
            return ["camera: la prova non ha la cartella di prova o la porta dopo --"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        Localization.SetLanguage("it", persist: false);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        try
        {
            await Frames(host, 1);
            CameraOptions.Use(CameraSettings.Default);

            // Le misure di ARCHITETTURA §7.6 sono quelle di Alta; senza finestra il gioco parte da Bassa.
            GraphicsOptions.Use(GraphicsOptions.Settings.Choose(GraphicsLevel.High));
            if (main.FindChildren("*", nameof(PointerControl), true, false).Count != 0)
            {
                return ["camera: nel menu c'è chi prende il puntatore"];
            }

            OpenHostedGame(main, port);
            var check = new CameraCheck(host, main);
            await check.TheScenePreparesUnderTheLoadingScreen();
            await Physics(host, 2);
            await check.TheViewStartsBehindTheShoulder();
            await check.MouseAndStickTurnIt();
            await check.WalkingFollowsTheView();
            await check.TheShoulderChangesSmoothly();
            await check.ThePointerBelongsToTheGameOnlyWhilePlaying();
            await check.TheStrikeGoesUnderTheCrosshair();
            await check.AVeryNearEnemyIsHit();
            await check.TheStrikeStopsAtTheWalls();
            await check.AtACornerWhoIsSeenIsHit();
            await check.OnlyWallsStopTheStrike();
            await check.TheAimDoesNotJumpNearAWall();
            await check.OnlyWallsMoveIt();
            await check.ItStaysInsideTheRooms();
            await check.TheBodyFadesWithWhatItWears();
            await check.SlowFramesAreWritten();
            await check.AnOrdinaryFrameLeavesNothingToTheCollector();
            await check.TheFrontView();
            await check.TheOptionsWorkWhilePlaying();
            await check.ThePerformanceLine();
            await check.TheDeadStayWhereTheyFell();
            return check._failures;
        }
        finally
        {
            CameraOptions.Use(CameraSettings.Default);
            main.Session.Leave();
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }
    }

    private static void OpenHostedGame(Main main, int port)
    {
        var content = main.Simulation!.Content;
        // Una classe che colpisce in mischia, senza un'arma in mano se c'è: così si vedono anche i pugni.
        var fighter = content.Classes.All.Where(definition => CombatCheck.IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).First();
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova T-067", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, fighter.Id, content.Jobs.All[0].Id, Main.BaseCampStart)).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.Session.Settings = NetworkSettings.Loopback(port, port + 1);
        main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
        var menu = main.Menu!;
        menu.RefreshCampaigns();
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
    }

    // SNZ-105: ciò che si vedrà più avanti si disegna subito, sotto «Caricamento…», con delle copie. Il corpo del
    // giocatore non si tocca: che dopo sfumi e torni pieno lo guarda TheBodyFadesWithWhatItWears. Davanti alla camera stanno le forme che si vedono: le
    // copie di riserva degli effetti delle abilità (SNZ-374, AbilityLooks) restano nascoste, e non si disegnano.
    private async Task TheScenePreparesUnderTheLoadingScreen()
    {
        var mesh = _player.GetNode<GeometryInstance3D>("Body/Model/Skeleton3D/Mesh");
        var samples = _camera.GetNodeOrNull<Node3D>("Samples");
        var shapes = samples?.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>().ToList() ?? [];
        Expect(_main.Loading.Covers && _main.Loading.GetNode<Label>("Text").Size.X > 0f, "aprendo la partita non c'è la schermata di caricamento");
        Expect(shapes.Any(shape => shape.Transparency is > 0f and < 1f) && shapes.Any(shape => shape.Name.ToString().StartsWith(Wardrobe.NodePrefix, StringComparison.Ordinal) && shape.Transparency is > 0f and < 1f) && shapes.Select(shape => shape.MaterialOverlay).OfType<Material>().Distinct().Count() == 2 && shapes.OfType<Label3D>().Any(label => label.Text.Length > 0) && shapes.OfType<CubeSwarm>().Count(swarm => swarm.Multimesh.VisibleInstanceCount == 1) == 6
            && samples!.IsVisibleInTree() && shapes.Where(shape => shape.IsVisibleInTree()).All(shape => _camera.IsPositionInFrustum(shape.GlobalPosition)),
            $"la scena non si prepara con un corpo che sfuma, uno colpito, uno che ha schivato, una pila a terra, la polvere, le scie e la paglia davanti alla camera ({shapes.Count} forme)");
        for (var frame = 0; frame < 8; frame++)
        {
            Expect(mesh.Transparency <= 0f && mesh.MaterialOverlay is null && mesh.IsVisibleInTree(), $"fotogramma {frame}: la preparazione cambia il corpo del giocatore");
            await Frames(_host, 1);
        }

        Expect(!_main.Loading.Covers && !_camera.HasNode("Samples") && !_play.HasNode(ScenePreparation.NodeName), "dopo la preparazione restano la schermata di caricamento o le copie");
    }

    // SNZ-105: ciò che un fotogramma alloca, e soprattutto gli oggetti Godot da finalizzare, lo paga il GC tutto insieme,
    // con uno scatto. Camminando lungo la parete della stanza, col corpo che sfuma e il segno di un compagno fuori vista.
    // A fotogrammi contati, non a tempo: su un PC carico i passi di fisica per fotogramma sono di più, e si contano a parte.
    private async Task AnOrdinaryFrameLeavesNothingToTheCollector()
    {
        _player.GlobalPosition = new Vector3(8.7f, 0f, -10.7f);
        await Look(Mathf.Pi, 0f);
        var faded = _camera.BodyTransparency;
        var real = _play.Marks.Companions!;
        _play.Marks.Companions = new OneMoreCompanion(real, _player.GlobalPosition + new Vector3(0f, 0f, -20f));
        Input.ActionPress("move_left");
        var probe = new AllocationProbe();
        _play.AddChild(probe);
        await probe.Finished;
        Input.ActionRelease("move_left");
        var marked = _play.Marks.Shown.Any(mark => mark.Kind == MarkKind.CompanionAway);
        _play.Marks.Companions = real;
        GD.Print($"[test-game] in partita {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");
        Expect(faded is > 0f and < 1f && marked && probe.Bytes < MaxFrameBytes * (probe.Frames + probe.Steps),
            $"in partita {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte, al più {MaxFrameBytes} l'uno (corpo trasparente {faded:0.00}, segno del compagno {marked})");
        probe.Free();
    }

    private async Task TheViewStartsBehindTheShoulder()
    {
        await Frames(_host, 2);
        Expect(_host.GetViewport().GetCamera3D() == _camera && _pointer.Captured && _camera.Crosshair.Visible,
            $"entrando in partita non c'è la terza persona col puntatore preso e il mirino");
        Expect(_camera.Projection == Camera3D.ProjectionType.Perspective && Near(_camera.Fov, 60f) && Near(_camera.Near, 0.05f) && Near(_camera.Far, 100f),
            $"la lente è {_camera.Projection}, {_camera.Fov}°, da {_camera.Near} a {_camera.Far} m");

        // La tabella di ARCHITETTURA §7.3: 2,8 m indietro, perno a 1,5 m, 0,55 m di lato, a −12°.
        var basis = Basis.FromEuler(new Vector3(-12f * Degree, 0f, 0f));
        var place = _player.GlobalPosition + new Vector3(0.55f, 1.5f, 0f) + (basis.Z * 2.8f);
        Expect(_camera.GlobalPosition.DistanceTo(place) < 0.01f, $"all'inizio la camera è in {_camera.GlobalPosition}, non sopra la spalla destra in {place}");
        Expect(ProjectSettings.GetSetting("layer_names/3d_physics/layer_1").AsString() == "corpi" && ProjectSettings.GetSetting("layer_names/3d_physics/layer_2").AsString() == "camera",
            "gli strati di collisione non hanno il loro nome");
        Expect(ProjectSettings.GetSetting("rendering/anti_aliasing/quality/msaa_3d").AsInt32() == (int)Viewport.Msaa.Msaa4X, "il progetto non ha l'MSAA 4×");
    }

    private async Task MouseAndStickTurnIt()
    {
        _camera.SetLook(0f, 0f);
        await Mouse(new Vector2(100f, 50f));
        Expect(Same(_camera.LookYaw, -12f * Degree) && Same(_camera.LookPitch, -6f * Degree) && Same(_camera.GlobalRotation.Y, -12f * Degree),
            $"100 × 50 pixel girano di {_camera.LookYaw / Degree:0.0}° e {_camera.LookPitch / Degree:0.0}°, attesi -12 e -6");
        await Mouse(new Vector2(0f, 5000f));
        var lowest = _camera.GlobalRotation.X;
        await Mouse(new Vector2(0f, -5000f));
        Expect(Same(lowest, -65f * Degree) && Same(_camera.GlobalRotation.X, 45f * Degree), $"l'inclinazione va da {lowest / Degree:0.0}° a {_camera.GlobalRotation.X / Degree:0.0}°, attesi -65 e 45");

        // Subito dopo il mouse, la levetta: mezzo secondo a fondo, prima di lato e poi in giù.
        _camera.SetLook(0f, 0f);
        Stick(JoyAxis.RightX, 0.5);
        Stick(JoyAxis.RightY, 0.5);
        Expect(Same(_camera.LookYaw, -100f * Degree) && Same(_camera.LookPitch, -60f * Degree),
            $"la levetta destra a fondo, in mezzo secondo per lato, gira di {_camera.LookYaw / Degree:0.0}° e {_camera.LookPitch / Degree:0.0}°, attesi -100 e -60");
        await Mouse(new Vector2(-100f, 0f));
        Expect(Same(_camera.LookYaw, -88f * Degree), "dopo la levetta il mouse non gira più");
    }

    private async Task WalkingFollowsTheView()
    {
        // Verso ovest: avanti è −X, indietro +X, e il corpo guarda sempre a ovest. Il verso «destra» è di MovementCheck.
        await Look(Mathf.Pi / 2f, -0.5f);
        foreach (var (action, direction) in new[] { ("move_up", Vector3.Left), ("move_down", Vector3.Right) })
        {
            _player.GlobalPosition = new Vector3(-2f, 0f, 6f);
            await Physics(_host, 2);
            var from = _player.GlobalPosition;
            Input.ActionPress(action);
            await Physics(_host, 30);
            Input.ActionRelease(action);
            await Physics(_host, 2);
            var walked = _player.GlobalPosition - from;
            Expect(walked.DistanceTo(direction * _player.Parameters!.MoveSpeed * 0.5f) < 0.5f && Math.Abs(walked.Z) < 0.01f && Same(_player.GlobalRotation.Y, Mathf.Pi / 2f),
                $"guardando a ovest {action} porta a {walked}, col corpo a {_player.GlobalRotation.Y / Degree:0}°");
        }
    }

    private async Task TheShoulderChangesSmoothly()
    {
        await Look(0f, 0f);
        float Side() => _player.ToLocal(_camera.GlobalPosition).X;
        // Sul controller il dorsale toccato cambia spalla al rilascio (SNZ-297: tenuto, è delle abilità).
        foreach (var (change, release, to) in new (InputEvent, InputEvent?, float)[]
                 {
                     (new InputEventKey { PhysicalKeycode = Key.Tab, Keycode = Key.Tab, Pressed = true }, null, -0.55f),
                     (new InputEventJoypadButton { ButtonIndex = JoyButton.LeftShoulder, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.LeftShoulder, Pressed = false }, 0.55f),
                 })
        {
            Push(change);
            if (release is not null)
            {
                Push(release);
            }

            _camera._Process(0.15);
            var half = Side();
            _camera._Process(0.15);
            Expect(Math.Abs(half) < 0.1f && Near(Side(), to, 0.01f), $"cambio di spalla: a metà tempo la camera è a {half:0.00} m, dopo 0,3 s a {Side():0.00}, atteso {to}");
        }
    }

    private async Task ThePointerBelongsToTheGameOnlyWhilePlaying()
    {
        _player.GlobalPosition = _play.Dummy!.GlobalPosition + new Vector3(0f, 0f, 1.3f);
        await Look(0f, 0f);
        SkipCooldowns();
        var health = Enemy.Health.Current;

        async Task IsFree(string when)
        {
            await Frames(_host, 2);
            var look = (_camera.LookYaw, _camera.LookPitch);
            await Mouse(new Vector2(300f, 80f));
            Stick(JoyAxis.RightX, 0.2);
            Expect(!_pointer.Captured && !_camera.Crosshair.Visible && look == (_camera.LookYaw, _camera.LookPitch),
                $"{when}: il puntatore non è libero, il mirino resta o la camera gira");
        }

        async Task IsTaken(string when)
        {
            await Frames(_host, 2);
            Expect(_pointer.Captured && _camera.Crosshair.Visible, $"{when}: il gioco non riprende il puntatore");
            Expect(Enemy.Health.Current == health, $"{when}: è partito un colpo");
        }

        Tap(Key.I);
        await IsFree("inventario aperto");
        Tap(Key.I);
        await IsTaken("inventario chiuso");

        // La creazione del personaggio sopra la scena, come la apre il gioco a chi si unisce; la chiude un clic.
        var layer = new CanvasLayer();
        var creation = GD.Load<PackedScene>("res://scenes/ui/character_creation.tscn").Instantiate<CharacterCreationScreen>();
        creation.ForJoinedGame = true;
        layer.AddChild(creation);
        _play.AddChild(layer);
        creation.FocusFirst();
        creation.Closed += layer.QueueFree;
        await IsFree("creazione del personaggio aperta");

        // Senza finestra lo schermo è di 64 pixel: il pulsante si porta lì. L'interfaccia è disegnata per 1920 × 1080 e scalata
        // (SNZ-75): il punto della finestra, nell'interfaccia, è dove lo porta la trasformazione dello schermo.
        var visible = new Vector2(32f, 32f);
        layer.Offset = (_host.GetViewport().GetFinalTransform().AffineInverse() * visible) - creation.BackButton.GetGlobalRect().GetCenter();
        await Frames(_host, 2);
        await Click(visible);
        Expect(!GodotObject.IsInstanceValid(layer), "il clic su «Indietro» non chiude la creazione del personaggio");
        await IsTaken("creazione del personaggio chiusa con un clic");

        _pointer.Notification((int)Node.NotificationApplicationFocusOut);
        await IsFree("finestra senza fuoco");
        _pointer.Notification((int)Node.NotificationApplicationFocusIn);
        await Click(Vector2.Zero);
        await IsTaken("finestra ripresa con un clic");

        // Passato il clic che ha ripreso la finestra, il clic dopo colpisce.
        await _host.ToSignal(_host.GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
        await Click(Vector2.Zero);
        Expect(Enemy.Health.Current < health, "ripresa la finestra, il clic dopo non colpisce");
    }

    private async Task TheStrikeGoesUnderTheCrosshair()
    {
        var dummy = _play.Dummy!.GlobalPosition;
        var chest = dummy + (Vector3.Up * 0.85f);
        foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
        {
            CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
            _player.GlobalPosition = dummy + new Vector3(0f, 0f, 1.6f);
            await Physics(_host, 2);
            _camera._Process(1);
            await AimAt(chest);
            SkipCooldowns();
            var health = Enemy.Health.Current;
            var before = _player.Rotation.Y;
            ClickAttack();
            Expect(Enemy.Health.Current < health, $"spalla {shoulder}: il nemico sotto il mirino non è colpito");

            // Con la camera di lato il corpo guardava di sbieco; il punto di mira è sulla faccia del nemico.
            var (turnedFrom, turnedTo) = (Mathf.Abs(before) / Degree, Mathf.Abs(_player.Rotation.Y) / Degree);
            Expect(turnedFrom > 10f && turnedTo < turnedFrom / 2f,
                $"spalla {shoulder}: nel colpo il corpo va da {turnedFrom:0.0}° a {turnedTo:0.0}° dal nemico");
        }

        // Un compagno fra il personaggio e il nemico: col suo bersaglio, come quando combatterà (T-068).
        _player.GlobalPosition = dummy + new Vector3(0f, 0f, 5f);
        await Physics(_host, 2);
        await AimAt(chest);
        var alone = _camera.AimPoint();
        var companion = Companion();
        _play.AddChild(companion);
        companion.GlobalPosition = alone.Lerp(_camera.GlobalPosition, 0.3f) with { Y = 0f };
        await Physics(_host, 2);
        var through = _camera.AimPoint();
        Expect(alone.DistanceTo(chest) < 0.7f && through.DistanceTo(alone) < 0.05f,
            $"il punto di mira col nemico in {chest} è {alone}, e con un compagno in mezzo {through}");
        companion.QueueFree();

        // Il pavimento e i muri fermano la mira; nel vuoto il punto è in fondo.
        await Look(Mathf.Pi, -40f * Degree);
        var ground = _camera.AimPoint();
        await Look(Mathf.Pi, 0f);
        var wall = _camera.AimPoint();
        await Look(Mathf.Pi, 40f * Degree);
        var sky = _camera.AimPoint();
        Expect(Near(ground.Y, 0f, 0.01f) && Near(wall.Z, 12f, 0.01f) && Near(sky.DistanceTo(Head), _camera.AimRange, 0.05f),
            $"la mira verso terra finisce in {ground}, verso il muro sud in {wall}, verso il cielo in {sky}");
    }

    // Addosso al nemico il punto di mira è a meno di un metro, e di lato rispetto alla vista: ogni mira che gli sta
    // sopra lo prende lo stesso. Che il mirino gli stia sopra lo dice la geometria, non il raggio della camera.
    private async Task AVeryNearEnemyIsHit()
    {
        var content = _main.Simulation!.Content;
        var strike = content.Abilities.All.First(ability => ability.Targeting.Shape == TargetShape.MeleeArc).Targeting;
        var collision = _play.Dummy!.GetNode<CollisionShape3D>("Hurtbox/Collision");
        var capsule = (CapsuleShape3D)collision.Shape;
        var axis = Vector3.Up * ((capsule.Height / 2f) - capsule.Radius);
        foreach (var distance in new[] { 0.86f, 1f, 1.2f })
        {
            _player.GlobalPosition = _play.Dummy!.GlobalPosition + new Vector3(0f, 0f, distance);
            await Physics(_host, 2);
            foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
            {
                CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
                var (under, turned, missed, worst) = (0, 0, 0, string.Empty);
                for (var turn = -90; turn <= 90; turn += 3)
                {
                    for (var pitch = -60; pitch <= 30; pitch += 10)
                    {
                        _camera.SetLook(turn * Degree, pitch * Degree);
                        _camera._Process(1);
                        _camera._Process(5);
                        var forward = -_camera.GlobalBasis.Z;
                        var from = _camera.GlobalPosition + (forward * _camera.Distance);
                        var nearest = Geometry3D.GetClosestPointsBetweenSegments(
                            from, from + (forward * _camera.AimRange), collision.GlobalPosition - axis, collision.GlobalPosition + axis);
                        if (nearest[0].DistanceTo(nearest[1]) > capsule.Radius - 0.02f)
                        {
                            continue;
                        }

                        under++;
                        turned += Math.Abs(turn) >= 50 ? 1 : 0;
                        if (_player.FaceAim() is not { } aim || !TargetFinder.Find(_player, aim, strike).Contains(Enemy))
                        {
                            missed++;
                            worst = $"vista a {turn}° e {pitch}°, corpo a {_player.Rotation.Y / Degree:0}°";
                        }
                    }
                }

                Expect(turned > 0 && missed == 0, $"nemico a {distance} m, spalla {shoulder}: mancato {missed} volte su {under} mire col mirino sopra ({turned} con la vista girata di 50° o più), per esempio {worst}");
            }
        }

        CameraOptions.Use(CameraSettings.Default);
    }

    // SNZ-101: coi muri veri della stanza e del corridoio (30 cm) in mezzo, e con uno sottile, il colpo non arriva: da
    // ogni mira che prenderebbe il nemico se il muro non ci fosse, dalle due spalle e con V premuto.
    private async Task TheStrikeStopsAtTheWalls()
    {
        var home = _play.Dummy!.GlobalPosition;
        var strike = StrikeTargeting();
        var thin = Wall(new Vector3(3f, 2.7f, 0.05f), new Vector3(0f, 1.35f, 7f));
        foreach (var (name, place, enemy) in new[]
                 {
                     ("muro sud della stanza, da fuori", new Vector3(7f, 0f, -4.95f), new Vector3(7f, 0f, -6.2f)),
                     ("muro sud della stanza, da dentro", new Vector3(10.6f, 0f, -6.2f), new Vector3(10.9f, 0f, -4.9f)),
                     ("muro sud del corridoio", new Vector3(2f, 0f, -8.15f), new Vector3(1.6f, 0f, -6.9f)),
                     ("muro nord del corridoio", new Vector3(2f, 0f, -9.25f), new Vector3(2f, 0f, -10.5f)),
                     ("muro sottile", new Vector3(0f, 0f, 7.45f), new Vector3(0.3f, 0f, 6.5f)),
                 })
        {
            _play.Dummy!.GlobalPosition = enemy;
            _player.GlobalPosition = place;
            var ahead = Mathf.Atan2(place.X - enemy.X, place.Z - enemy.Z);
            foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
            {
                CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
                foreach (var front in new[] { false, true })
                {
                    await Look(ahead, 0f);
                    var (inArc, hit) = (0, 0);
                    for (var turn = -60; turn <= 60; turn += 5)
                    {
                        _camera.SetLook(ahead + (turn * Degree), -0.2f);
                        _camera._Process(1);
                        _camera._Process(5);
                        if (front)
                        {
                            Push(FrontKey(true));
                            _camera._Process(1);
                        }

                        SkipCooldowns();
                        var health = Enemy.Health.Current;
                        var aim = _camera.TakeAim(_player.GlobalPosition)!.Value;
                        _play.PlayerCombat.Attack();
                        inArc += MeleeArc.IsWithinArc(new(place.X, place.Z), aim.Yaw, new(enemy.X, enemy.Z), strike.ArcDegrees) ? 1 : 0;
                        hit += Enemy.Health.Current < health ? 1 : 0;
                        Enemy.Health.Restore(Enemy.Health.Max);
                        if (front)
                        {
                            Push(FrontKey(false));
                            _camera._Process(1);
                        }
                    }

                    Expect(inArc >= 5 && hit == 0, $"{name}, spalla {shoulder}{(front ? ", con V" : string.Empty)}: colpito {hit} volte attraverso il muro su {inArc} mire nell'arco");
                }
            }
        }

        thin.Free();
        CameraOptions.Use(CameraSettings.Default);
        await PutTheDummyAt(home);
    }

    // SNZ-101: attorno agli stipiti della porta della stanza, da una parte all'altra. Che cosa si vede lo dicono raggi
    // fitti, fatti qui: se dal centro del corpo si vede un pezzo del nemico lo si colpisce, se fra i due corpi non passa
    // niente no.
    private async Task AtACornerWhoIsSeenIsHit()
    {
        var home = _play.Dummy!.GlobalPosition;
        var strike = StrikeTargeting();
        var (seen, halfHidden, missed, hidden, through) = (0, 0, 0, 0, 0);
        var (worstMissed, worstThrough) = (string.Empty, string.Empty);
        for (var x = 6.4f; x <= 11f; x += 0.1f)
        {
            var enemy = new Vector3(x, 0f, -6.2f);
            await PutTheDummyAt(enemy);
            for (var from = 7.2f; from <= 10.2f; from += 0.1f)
            {
                var place = new Vector3(from, 0f, -4.95f);
                if (place.DistanceTo(enemy) > strike.Range)
                {
                    continue;
                }

                _player.GlobalPosition = place;
                var hit = TargetFinder.Find(_player, new AimDirection(Mathf.Atan2(place.X - x, place.Z - enemy.Z), 0f), strike).Contains(Enemy);
                if (IsSeen(place, 0f, enemy, 0.35f))
                {
                    seen++;
                    halfHidden += IsSeen(place, 0f, enemy, 0f) ? 0 : 1;
                    (missed, worstMissed) = hit ? (missed, worstMissed) : (missed + 1, $"da {place} a {enemy}");
                }
                else if (!IsSeen(place, 0.5f, enemy, 0.55f))
                {
                    hidden++;
                    (through, worstThrough) = hit ? (through + 1, $"da {place} a {enemy}") : (through, worstThrough);
                }
            }
        }

        Expect(halfHidden > 20 && missed == 0, $"alla porta: mancato {missed} volte su {seen} in cui si vede ({halfHidden} col centro nascosto), per esempio {worstMissed}");
        Expect(hidden > 100 && through == 0, $"alla porta: colpito {through} volte su {hidden} in cui non si vede, per esempio {worstThrough}");
        await PutTheDummyAt(home);
    }

    // SNZ-101: un compagno, un altro nemico, un distruttibile o un muretto sotto il petto non fermano il colpo.
    private async Task OnlyWallsStopTheStrike()
    {
        var dummy = _play.Dummy!.GlobalPosition;
        var strike = StrikeTargeting();
        _player.GlobalPosition = dummy + new Vector3(0f, 0f, 1.7f);
        var low = Wall(new Vector3(3f, 1.2f, 0.3f), Vector3.Zero);
        var breakable = Wall(new Vector3(3f, 2.7f, 0.3f), Vector3.Zero);
        breakable.CollisionLayer = ThirdPersonCamera.BodiesLayer;
        var between = new (string Name, Node3D Node, float Height)[]
        {
            ("un compagno", Companion(), 0f),
            ("un altro nemico", GD.Load<PackedScene>("res://scenes/world/test_dummy.tscn").Instantiate<Node3D>(), 0f),
            ("un distruttibile", breakable, 1.35f),
            ("un muretto di 1,2 m", low, 0.6f),
        };
        foreach (var (name, node, height) in between)
        {
            if (node.GetParent() is null)
            {
                _play.AddChild(node);
            }

            node.GlobalPosition = dummy + new Vector3(0f, height, 0.85f);
            await Physics(_host, 2);
            Expect(TargetFinder.Find(_player, new AimDirection(0f, 0f), strike).Contains(Enemy), $"{name} in mezzo ferma il colpo");
            node.Free();
        }
    }

    private TargetingDef StrikeTargeting() =>
        _main.Simulation!.Content.Abilities.All.First(ability => ability.Targeting.Shape == TargetShape.MeleeArc).Targeting;

    /// <summary>Un muro come quelli della scena: ferma chi cammina e la camera.</summary>
    private StaticBody3D Wall(Vector3 size, Vector3 center)
    {
        var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        _play.AddChild(wall);
        wall.GlobalPosition = center;
        return wall;
    }

    private async Task PutTheDummyAt(Vector3 place)
    {
        _play.Dummy!.GlobalPosition = place;
        await Physics(_host, 2);
    }

    /// <summary>Se a 0,9 m da terra un raggio passa fra i due corpi, larghi per lato come detto.</summary>
    private bool IsSeen(Vector3 from, float fromHalf, Vector3 to, float toHalf)
    {
        var side = (to - from).Normalized().Cross(Vector3.Up);
        var space = _player.GetWorld3D().DirectSpaceState;
        using var query = new PhysicsRayQueryParameters3D { CollisionMask = ThirdPersonCamera.CameraLayer };
        for (var start = -fromHalf; start <= fromHalf; start += 0.05f)
        {
            for (var end = -toHalf; end <= toHalf; end += 0.05f)
            {
                query.From = from + (side * start) + (Vector3.Up * 0.9f);
                query.To = to + (side * end) + (Vector3.Up * 0.9f);
                using var hit = space.IntersectRay(query);
                if (hit.Count == 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // In un angolo della stanza, girando a passi di un grado: il punto di mira scorre sui muri addosso al personaggio,
    // e la direzione del colpo con lui, senza saltare.
    private async Task TheAimDoesNotJumpNearAWall()
    {
        _player.GlobalPosition = new Vector3(11.29f, 0f, -11.29f);
        await Physics(_host, 2);
        foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
        {
            CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
            foreach (var pitch in new[] { -65f, -30f, 0f, 45f })
            {
                float? before = null;
                var (jump, where, aside) = (0f, 0, 0f);
                for (var turn = 0; turn <= 360; turn++)
                {
                    _camera.SetLook(turn * Degree, pitch * Degree);
                    _camera._Process(1);
                    _camera._Process(5);
                    var yaw = _player.FaceAim()!.Value.Yaw;
                    var step = before is { } last ? Math.Abs(Mathf.AngleDifference(last, yaw)) / Degree : 0f;
                    (jump, where) = step > jump ? (step, turn) : (jump, where);
                    aside = Math.Max(aside, Math.Abs(Mathf.AngleDifference(_camera.LookYaw, yaw)) / Degree);
                    before = yaw;
                }

                Expect(jump < 8f && aside < 90f, $"addosso a due muri, spalla {shoulder}, inclinazione {pitch}°: girando di un grado il colpo salta di {jump:0.0}° (a {where}°), e va fino a {aside:0}° di lato");
            }
        }

        CameraOptions.Use(CameraSettings.Default);
    }

    private async Task OnlyWallsMoveIt()
    {
        _player.GlobalPosition = new Vector3(0f, 0f, 5f);
        await Look(0f, 0f);
        var free = _camera.GlobalPosition;
        var between = new Vector3(free.X, 0f, free.Z - 1.4f);
        var breakable = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer };
        breakable.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 4f, 0.5f) } });
        var crossed = new Dictionary<string, Node3D>
        {
            ["un nemico"] = GD.Load<PackedScene>("res://scenes/world/test_dummy.tscn").Instantiate<Node3D>(),
            ["un compagno"] = Companion(),
            ["un oggetto a terra"] = GD.Load<PackedScene>("res://scenes/gameplay/ground_item.tscn").Instantiate<Node3D>(),
            ["un distruttibile"] = breakable,
        };
        foreach (var (name, node) in crossed)
        {
            _play.AddChild(node);
            node.GlobalPosition = between;
            await Physics(_host, 2);
            _camera._Process(1);
            Expect(_camera.GlobalPosition.DistanceTo(free) < 0.01f, $"{name} fra la camera e il personaggio la sposta da {free} a {_camera.GlobalPosition}");
            node.Free();
        }
    }

    private async Task ItStaysInsideTheRooms()
    {
        // La stanza 6 × 6 e il corridoio di 2 m di test_interior.tscn, addosso a ogni muro e in ogni angolo.
        Vector3[] places =
        [
            new(8.7f, 0f, -11.3f), new(11.3f, 0f, -8.7f), new(6.1f, 0f, -10.7f), new(6.75f, 0f, -6.1f),
            new(6.1f, 0f, -11.3f), new(11.3f, 0f, -11.3f), new(11.3f, 0f, -6.1f), new(6.1f, 0f, -6.1f),
            new(2f, 0f, -8.1f), new(2f, 0f, -9.3f), new(4.6f, 0f, -8.1f), new(4.6f, 0f, -9.3f),
        ];
        foreach (var place in places)
        {
            _player.GlobalPosition = place;
            await Physics(_host, 2);
            var (seen, outside, seenTurning, outsideFront, moved) = (0, 0, 0, 0, 0);
            var (worst, worstFront) = (Vector3.Zero, Vector3.Zero);
            foreach (var shoulder in new[] { CameraShoulder.Right, CameraShoulder.Left })
            {
                CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
                foreach (var pitch in new[] { -65f, 0f, 45f })
                {
                    for (var turn = 0; turn < 360; turn += 5)
                    {
                        _camera.SetLook(turn * Degree, pitch * Degree);
                        _camera._Process(1);
                        _camera._Process(5);
                        seen++;
                        var behind = _camera.GlobalTransform;
                        if (!IsInside(behind.Origin))
                        {
                            outside++;
                            worst = behind.Origin;
                        }

                        // Tutto il giro della vista frontale, andata e ritorno, a 60 fotogrammi al secondo.
                        if (turn % 15 != 0)
                        {
                            continue;
                        }

                        foreach (var pressed in new[] { true, false })
                        {
                            Push(FrontKey(pressed));
                            for (var frame = 0; frame < 22; frame++)
                            {
                                _camera._Process(1.0 / 60);
                                seenTurning++;
                                if (!IsInside(_camera.GlobalPosition))
                                {
                                    outsideFront++;
                                    worstFront = _camera.GlobalPosition;
                                }
                            }
                        }

                        _camera._Process(5);
                        moved += IsAt(_camera.GlobalTransform, behind) ? 0 : 1;
                    }
                }
            }

            Expect(outside == 0, $"in {place} la camera esce {outside} volte su {seen}, per esempio in {worst}");
            Expect(outsideFront == 0, $"in {place} girando verso la vista frontale la camera esce {outsideFront} volte su {seenTurning}, per esempio in {worstFront}");
            Expect(moved == 0, $"in {place} dopo la vista frontale la camera non torna com'era {moved} volte");
        }

        CameraOptions.Use(CameraSettings.Default);
    }

    // Dentro, o sulla porta, a 14 cm da ogni faccia: la sfera della camera ne ha 20, e sullo spigolo della porta 14 per verso.
    private static bool IsInside(Vector3 at)
    {
        const float gap = 0.14f;
        var room = at.X > 5.7f + gap && at.X < 11.7f - gap && at.Z > -11.7f + gap && at.Z < -5.7f - gap;
        var corridor = at.X <= 5.7f + gap && at.Z > -9.7f + gap && at.Z < -7.7f - gap;
        var door = at.X > 8.1f + gap && at.X < 9.3f - gap && at.Z >= -5.7f - gap && at.Y < 2.2f - gap;
        return at.Y is > gap and < 2.7f - gap && (room || corridor || door);
    }

    private async Task TheBodyFadesWithWhatItWears()
    {
        // Un modulo montato a partita aperta su un socket, con un pezzo sotto di lui.
        var body = _player.GetNode<Node3D>("Body");
        var socket = body.GetNode("Model").GetNode<Node3D>("%socket_naso");
        var module = new Node3D();
        var moduleMesh = new MeshInstance3D { Mesh = new BoxMesh() };
        module.AddChild(moduleMesh);
        socket.AddChild(module);
        var bodyMesh = body.GetNode<MeshInstance3D>("Model/Skeleton3D/Mesh");
        GeometryInstance3D[] clothes = [.. body.FindChildren($"{Wardrobe.NodePrefix}*", nameof(MeshInstance3D), true, false).Cast<GeometryInstance3D>()];
        Expect(clothes.Length >= 4, $"il personaggio ha addosso {clothes.Length} vestiti"); // SNZ-121
        var companion = Companion();
        _play.AddChild(companion);
        companion.GlobalPosition = new Vector3(2f, 0f, -8.7f);

        // Nel corridoio e contro la parete della stanza; uscendo, il corpo torna pieno.
        foreach (var (where, place) in new[] { ("corridoio", new Vector3(2f, 0f, -9.3f)), ("stanza", new Vector3(8.7f, 0f, -11.3f)) })
        {
            _player.GlobalPosition = place;
            await Physics(_host, 2);
            var (full, partial, hidden) = (0, 0, 0);
            string? wrong = null;
            foreach (var pitch in new[] { -65f, -30f, 0f, 30f })
            {
                for (var turn = 0; turn < 360; turn += 10)
                {
                    _camera.SetLook(turn * Degree, pitch * Degree);
                    _camera._Process(1);
                    var distance = _camera.GlobalPosition.DistanceTo(Head);
                    var expected = Mathf.Clamp((1.3f - distance) / 0.6f, 0f, 1f);
                    full += expected <= 0f ? 1 : 0;
                    hidden += expected >= 1f ? 1 : 0;
                    partial += expected is > 0f and < 1f ? 1 : 0;
                    if (!Near(bodyMesh.Transparency, expected, 0.02f) || !Near(moduleMesh.Transparency, expected, 0.02f) || clothes.Any(cloth => !Near(cloth.Transparency, expected, 0.02f)) || body.Visible != expected < 1f)
                    {
                        wrong ??= $"{where}: a {distance:0.00} m dalla testa il corpo è trasparente {bodyMesh.Transparency:0.00}, il modulo {moduleMesh.Transparency:0.00}, visibile {body.Visible}; atteso {expected:0.00}";
                    }
                }
            }

            Expect(wrong is null, wrong ?? string.Empty);
            Expect(full > 0 && partial > 0 && hidden > 0, $"{where}: la camera non passa da lontana a vicina ({full} pieni, {partial} sfumati, {hidden} spariti)");
            _player.GlobalPosition = new Vector3(-2f, 0f, 6f);
            await Look(0f, 0f);
            Expect(body.Visible && bodyMesh.Transparency <= 0f && clothes.All(cloth => cloth.Transparency <= 0f) && moduleMesh.Transparency <= 0f, $"{where}: uscendo il corpo non torna pieno ({bodyMesh.Transparency:0.00}, visibile {body.Visible})");
        }

        Expect(companion.Visible && companion.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>().All(mesh => mesh.Transparency <= 0f),
            "sfuma anche un altro giocatore");
        companion.Free();
        module.Free();
    }

    // SNZ-105: il registro dei fotogrammi lenti. Un'attesa vera nel fotogramma dopo quello in cui il corpo comincia a
    // sfumare: è lì che il motore disegna la prima volta il corpo trasparente.
    private async Task SlowFramesAreWritten()
    {
        Expect(_play.GetNodeOrNull<SlowFrameLog>(SlowFrameLog.NodeName) is not null, "coi comandi di prova e una cartella di prova non c'è il registro dei fotogrammi lenti");
        var directory = Path.Combine(SaveLocation.FromCommandLine()!, "registro");
        DeleteDirectory(directory);
        _player.GlobalPosition = new Vector3(-2f, 0f, 6f);
        await Look(0f, 0f);
        var log = SlowFrameLog.Create(directory, _camera);
        log.ThresholdMilliseconds = 150; // un PC carico non deve contare
        _play.AddChild(log);
        await Frames(_host, 3);
        Thread.Sleep(200);
        await Frames(_host, 2);

        // In piedi vicino alla parete nord della stanza, guardando a sud: la camera ha la parete subito dietro.
        for (var entering = 0; entering < 2; entering++)
        {
            _player.GlobalPosition = new Vector3(8.7f, 0f, -10.7f);
            await Physics(_host, 2);
            _camera.SetLook(0f, 0f);
            _camera._Process(5);
            await Frames(_host, 2);
            _camera.SetLook(Mathf.Pi, 0f);
            await Frames(_host, 1);
            Thread.Sleep(200);
            await Frames(_host, 2);
        }

        log.Free();
        var lines = File.ReadAllLines(Path.Combine(directory, SlowFrameLog.FileName));
        var slow = lines.Where(line => line.StartsWith("LENTO ", StringComparison.Ordinal)).ToList();
        Expect(lines.Length == 5 && slow.Count == 3 && lines[0].StartsWith("APERTURA ", StringComparison.Ordinal)
            && lines[^1].Contains(" lenti=3 ", StringComparison.Ordinal) && lines[^1].Contains(" sfumature=2 ", StringComparison.Ordinal),
            $"tre fotogrammi lenti, due sfumature: il registro ha scritto\n{string.Join('\n', lines)}");
        Expect(slow.Count == 3 && slow[0].Contains("sfumatura=0 prima-volta-trasparente=no", StringComparison.Ordinal) && slow[0].Contains("trasparenza=0.00", StringComparison.Ordinal)
            && slow[1].Contains("sfumatura=1 prima-volta-trasparente=si", StringComparison.Ordinal)
            && slow[2].Contains("sfumatura=2 prima-volta-trasparente=no", StringComparison.Ordinal)
            && slow.All(line => line.Contains("pipeline[canvas=0 mesh=0 surface=0 draw=0 specialization=0]", StringComparison.Ordinal)),
            $"le righe dei fotogrammi lenti non dicono quando sfuma:\n{string.Join('\n', slow)}");
        DeleteDirectory(directory);
    }

    private async Task TheFrontView()
    {
        // Ciò che parte verso gli altri: l'ultimo stato della pedina dell'ospite.
        var match = _play.GetNode<MatchSync>("Match");
        double SentYaw() => MatchSync.BodyOf(match.Avatars[1]).NetState[4];

        _player.GlobalPosition = _play.Dummy!.GlobalPosition + new Vector3(0f, 0f, 1.3f);
        foreach (var (press, release, name) in new (InputEvent, InputEvent, string)[]
                 {
                     (FrontKey(true), FrontKey(false), "V"),
                     (new InputEventJoypadButton { ButtonIndex = JoyButton.RightShoulder, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.RightShoulder, Pressed = false }, "il dorsale destro (SNZ-220: la croce è del rombo)"),
                 })
        {
            await Look(0.2f, -0.3f);
            var before = _camera.GlobalTransform;
            var sent = SentYaw();
            Expect(Math.Abs(sent - 0.2) < 0.001, $"agli altri va la direzione {sent:0.000}, la camera guarda a 0.200");
            SkipCooldowns();
            Enemy.Health.Restore(Enemy.Health.Max);
            var health = Enemy.Health.Current;

            // Un giro graduale attorno al personaggio: a ogni fotogramma è la vista di sempre, solo girata.
            Push(press);
            var there = Sweep(before, TurnSeconds / 2, wait: 0);
            var half = AngleToBody();
            there = Join(there, Sweep(before, TurnSeconds / 2, there.Offset));
            Expect(there.Wrong is null && there.Biggest is > 2f and < 8f && Near(half, 90f, 5f) && IsAt(_camera.GlobalTransform, HalfTurn(before)),
                $"con {name} la camera non gira attorno al personaggio alla stessa distanza, altezza e inclinazione: a metà è a {half:0}°, alla fine a {AngleToBody():0}°, col passo più grande di {there.Biggest:0.0}°; {there.Wrong}");
            Expect(there.Offset > 0f == _camera.Shoulder > 0, $"con {name} la camera non passa dalla parte della spalla ({there.Offset:0}°)");
            _camera._Process(5);
            Expect(IsAt(_camera.GlobalTransform, HalfTurn(before)), $"tenendo {name} la camera va in {_camera.GlobalPosition}");
            var head = _camera.UnprojectPosition(Head);
            Expect(!_camera.IsPositionBehind(Head) && _host.GetViewport().GetVisibleRect().HasPoint(head) && Near(AngleToBody(), 180f, 0.1f),
                $"con {name} il personaggio non si vede in viso: la testa è in {head}, la camera a {AngleToBody():0.0}° da lui");

            // Il mouse orbita come sempre, e si cammina come prima; il corpo non si gira, nemmeno per gli altri.
            await Mouse(new Vector2(500f, 0f));
            Expect(Near(AngleToBody(), 120f, 0.1f) && Same(_camera.GlobalRotation.X, -0.3f), $"500 pixel nella vista frontale portano la camera a {AngleToBody():0.0}° dal corpo, attesi 120");
            var from = _player.GlobalPosition;
            Input.ActionPress("move_down");
            await Physics(_host, 15);
            Input.ActionRelease("move_down");
            await Physics(_host, 3);
            var walked = _player.GlobalPosition - from;
            Expect(walked.Normalized().Dot(new Vector3(Mathf.Sin(0.2f), 0f, Mathf.Cos(0.2f))) > 0.99f && walked.Length() > 0.5f, $"nella vista frontale «indietro» porta a {walked}");
            Expect(Math.Abs(SentYaw() - sent) < 0.001 && Same(_player.GlobalRotation.Y, (float)sent), $"nella vista frontale agli altri va la direzione {SentYaw():0.000}, prima {sent:0.000}");

            // Niente mirino, ma si colpisce davanti al personaggio, col clic e col grilletto.
            _player.GlobalPosition = from;
            await Physics(_host, 2);
            ClickAttack();
            var clicked = Enemy.Health.Current;
            SkipCooldowns();
            Push(new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 1f });
            Push(new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 0f });
            Expect(_camera.FrontView && !_camera.Crosshair.Visible && clicked < health && Enemy.Health.Current < clicked,
                $"con {name} resta il mirino ({_camera.Crosshair.Visible}) o non si colpisce davanti ({health} → {clicked} col clic → {Enemy.Health.Current} col grilletto)");
            Enemy.Health.Restore(Enemy.Health.Max);
            SkipCooldowns();

            // Al rilascio torna per la stessa strada; finché non è arrivata niente mirino, e si colpisce lo stesso.
            await Mouse(new Vector2(-500f, 0f));
            Push(release);
            var back = Sweep(before, TurnSeconds * 0.8, there.Offset);
            ClickAttack();
            Expect(!_camera.FrontView && !_camera.Crosshair.Visible && Enemy.Health.Current < health, $"lasciando {name}, prima che la camera sia tornata c'è il mirino ({_camera.Crosshair.Visible}) o non si colpisce");
            Enemy.Health.Restore(Enemy.Health.Max);
            SkipCooldowns();
            back = Join(back, Sweep(before, TurnSeconds * 0.3, back.Offset));
            Expect(back.Wrong is null && back.Biggest < 8f && back.Offset == 0f && IsAt(_camera.GlobalTransform, before),
                $"lasciando {name} la camera torna in {_camera.GlobalPosition}, era in {before.Origin}, col passo più grande di {back.Biggest:0.0}°; {back.Wrong}");
            ClickAttack();
            Expect(_camera.Crosshair.Visible && Enemy.Health.Current < health, $"lasciando {name} non si torna a colpire");
            Enemy.Health.Restore(Enemy.Health.Max);
            await Physics(_host, 30);
        }

        await TheTurnCanBeReversed();
        await TheFrontViewStrikesAhead();
        await TheFrontViewAimsLikeTheNormalOne();
        await TheBodyEndsItsTurnInTheFrontView(SentYaw);
        await TheReturnKeepsThePitchLimits();

        // Una schermata aperta, o il fuoco perso, la chiudono anche col tasto ancora giù.
        Push(FrontKey(true));
        var began = _camera.FrontView;
        Tap(Key.I);
        await Frames(_host, 2);
        var withScreen = _camera.FrontView;
        Tap(Key.I);
        await Frames(_host, 2);
        Expect(began && !withScreen && !_camera.FrontView, "aprendo l'inventario la vista frontale non finisce");
        Push(FrontKey(false));
        Push(FrontKey(true));
        began = _camera.FrontView;
        _pointer.Notification((int)Node.NotificationApplicationFocusOut);
        await Frames(_host, 2);
        _pointer.Notification((int)Node.NotificationApplicationFocusIn);
        await Frames(_host, 2);
        Expect(began && !_camera.FrontView, "perdendo il fuoco la vista frontale non finisce");
        Push(FrontKey(false));
    }

    // V lasciato e ripremuto a metà giro: la camera riparte da dov'è.
    private async Task TheTurnCanBeReversed()
    {
        await Look(0.2f, -0.3f);
        var before = _camera.GlobalTransform;
        Push(FrontKey(true));
        var first = Sweep(before, 0.2, wait: 0);
        Push(FrontKey(false));
        var second = Sweep(before, 0.1, first.Offset);
        Push(FrontKey(true));
        var third = Sweep(before, TurnSeconds, second.Offset);
        Push(FrontKey(false));
        var last = Sweep(before, TurnSeconds * 1.1, third.Offset);
        var (one, two, three) = (Math.Abs(first.Offset), Math.Abs(second.Offset), Math.Abs(third.Offset));
        var all = Join(Join(first, second), Join(third, last));
        Expect(all.Wrong is null && all.Biggest < 8f && one is > 60f and < 150f && two > 5f && two < one - 20f && Near(three, 180f, 0.1f) && IsAt(_camera.GlobalTransform, before),
            $"invertendo il giro a metà la camera passa per {one:0}°, {two:0}°, {three:0}° e {Math.Abs(last.Offset):0}°, col passo più grande di {all.Biggest:0.0}°; {all.Wrong}");
    }

    // SNZ-88: con V si colpisce dove guarda il corpo, a ogni punto del giro, e mai verso il centro della vista girata.
    private async Task TheFrontViewStrikesAhead()
    {
        foreach (var (ahead, armed) in new[] { (true, false), (true, true), (false, false) })
        {
            var place = _play.Dummy!.GlobalPosition + new Vector3(0f, 0f, 1.3f);
            _player.GlobalPosition = place;
            await Look(ahead ? 0f : Mathf.Pi, -0.2f);
            var turn = _player.Rotation.Y;
            foreach (var (when, act) in new (string, Action)[]
                     {
                         ("a metà andata", () => { Push(FrontKey(true)); _camera._Process(TurnSeconds / 2); }),
                         ("a giro finito", () => _camera._Process(1)),
                         ("dopo aver orbitato", () => { Push(new InputEventMouseMotion { ScreenRelative = new Vector2(700f, 200f), Relative = new Vector2(700f, 200f) }); _camera._Process(1); }),
                         ("a metà ritorno", () => { Push(FrontKey(false)); _camera._Process(TurnSeconds / 2); }),
                     })
            {
                act();
                SkipCooldowns();
                var health = Enemy.Health.Current;
                _player.Animator.IsArmed = armed;
                ClickAttack();
                var hit = _player.Animator.Motion!.Hit;
                Expect(Enemy.Health.Current < health == ahead && (armed || StrikesWithWeapon ? hit?.StartsWith("attack", StringComparison.Ordinal) == true : hit is "jab_right" or "jab_left") && !_camera.Crosshair.Visible,
                    $"vista frontale {when}, nemico {(ahead ? "davanti" : "dietro")}: vita {health} → {Enemy.Health.Current}, animazione «{hit}», mirino {_camera.Crosshair.Visible}");
                Expect(Same(_player.Rotation.Y, turn), $"vista frontale {when}: col colpo il corpo gira da {turn / Degree:0}° a {_player.Rotation.Y / Degree:0}°");
                Enemy.Health.Restore(Enemy.Health.Max);
            }

            _camera._Process(1);
        }

        await Physics(_host, 30);
    }

    // Girando di colpo e premendo V subito, il corpo è ancora a metà: finisce il giro, e poi orbitando resta fermo.
    private async Task TheBodyEndsItsTurnInTheFrontView(Func<double> sentYaw)
    {
        foreach (var steps in new[] { 3, 8 })
        {
            await Look(0f, 0f);
            _camera.SetLook(171f * Degree, 0f);

            // Solo i passi: Physics aspetta anche due fotogrammi, che sotto carico ne contengono altri e il giro finisce.
            for (var step = 0; step < steps; step++)
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            }

            var began = _player.Rotation.Y;
            Push(FrontKey(true));
            await Physics(_host, 30);
            var ended = _player.Rotation.Y;
            await Mouse(new Vector2(500f, 0f));
            await Physics(_host, 10);
            var aim = _camera.TakeAim(_player.GlobalPosition)!.Value.Yaw;
            Expect(began < 150f * Degree && Same(ended, 171f * Degree) && Same(_player.Rotation.Y, ended) && Math.Abs(sentYaw() - ended) < 0.01
                && Math.Abs(Mathf.AngleDifference(aim, _player.Rotation.Y)) < 15f * Degree,
                $"V dopo {steps} passi di un giro di 171°: il corpo va da {began / Degree:0}° a {ended / Degree:0}° e orbitando a {_player.Rotation.Y / Degree:0}°, agli altri {sentYaw() / Degree:0}°, il colpo a {aim / Degree:0}°");
            Push(FrontKey(false));
            _camera._Process(1);
        }

        await Look(0f, 0f);
    }

    // La mira nella vista frontale è quella che si ha lasciandola, anche col nemico addosso e con la spalla contro un
    // muro, dove la camera girata ha più o meno posto di quella dietro la spalla.
    private async Task TheFrontViewAimsLikeTheNormalOne()
    {
        var dummy = _play.Dummy!.GlobalPosition;
        foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
        {
            CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
            foreach (var (place, yaw) in new[]
                     {
                         (dummy + new Vector3(0f, 0f, 0.86f), 0.3f), (dummy + new Vector3(0f, 0f, 1.6f), 0f),
                         (new Vector3(11.6f, 0f, 0f), 0f), (new Vector3(11.6f, 0f, 0f), Mathf.Pi),
                     })
            {
                _player.GlobalPosition = place;
                await Look(yaw, -0.2f);
                Push(FrontKey(true));
                _camera._Process(TurnSeconds / 2);
                _camera._Process(5);
                var half = _camera.TakeAim(_player.GlobalPosition);
                _camera._Process(1);
                Push(new InputEventMouseMotion { ScreenRelative = new Vector2(400f, 300f), Relative = new Vector2(400f, 300f) });
                _camera._Process(5);
                var held = _camera.TakeAim(_player.GlobalPosition);
                var point = _camera.AimPoint();
                Push(FrontKey(false));
                _camera._Process(1);
                _camera._Process(5);
                var (normal, normalPoint) = (_camera.TakeAim(_player.GlobalPosition), _camera.AimPoint());
                Expect(half == normal && held == normal && normal is not null && point.DistanceTo(normalPoint) < 0.001f,
                    $"spalla {shoulder}, da {place} verso {yaw:0.0}: la mira nella vista frontale è {half} e {held} (punto {point}), quella normale {normal} ({normalPoint})");
                await Physics(_host, 20);
            }
        }

        CameraOptions.Use(CameraSettings.Default);
        await Look(0f, 0f);
    }

    // Orbitando fino al limite, e col mouse che continua mentre la camera torna, l'inclinazione non lo supera.
    private async Task TheReturnKeepsThePitchLimits()
    {
        foreach (var (pixels, limit) in new[] { (20f, -65f), (-20f, 45f) })
        {
            await Look(0.2f, 0f);
            Push(FrontKey(true));
            _camera._Process(5);
            await Mouse(new Vector2(0f, pixels * 100f));
            var reached = _camera.GlobalRotation.X / Degree;
            Push(FrontKey(false));
            var (farthest, upright) = (reached, true);
            for (var frame = 0; frame < 45; frame++)
            {
                Push(new InputEventMouseMotion { ScreenRelative = new Vector2(0f, pixels), Relative = new Vector2(0f, pixels) });
                _camera._Process(Frame);
                var pitch = _camera.GlobalRotation.X / Degree;
                farthest = limit < 0f ? Math.Min(farthest, pitch) : Math.Max(farthest, pitch);
                upright &= _camera.GlobalBasis.Y.Y > 0f;
            }

            Expect(Near(reached, limit, 0.1f) && Near(farthest, limit, 0.1f) && upright,
                $"tornando dalla vista frontale col mouse in moto l'inclinazione arriva a {farthest:0.0}°, il limite è {limit}° (dritta: {upright})");
        }
    }

    /// <summary>
    /// Segue la camera fotogramma per fotogramma, partendo da <paramref name="wait"/> gradi dalla vista
    /// <paramref name="view"/>: di quanto è girata attorno al personaggio, il passo più grande, e il primo fotogramma
    /// in cui non è quella vista soltanto girata (un'altra distanza, altezza o inclinazione, un altro scarto di lato).
    /// </summary>
    private (float Offset, float Biggest, string? Wrong) Sweep(Transform3D view, double seconds, float wait)
    {
        var (offset, biggest) = (wait, 0f);
        string? wrong = null;
        for (var time = 0.0; time < seconds - 1e-6; time += Frame)
        {
            _camera._Process(Frame);
            var now = Mathf.AngleDifference(view.Basis.GetEuler().Y, _camera.GlobalRotation.Y) / Degree;
            var step = Mathf.Wrap(now - offset, -180f, 180f);
            biggest = Math.Max(biggest, Math.Abs(step));
            offset = Math.Abs(offset + step) < 0.01f ? 0f : offset + step;
            if (!IsAt(_camera.GlobalTransform, Turned(view, offset * Degree)))
            {
                wrong ??= $"a {offset:0}° è in {_camera.GlobalPosition}, attesa in {Turned(view, offset * Degree).Origin}";
            }
        }

        return (offset, biggest, wrong);
    }

    private static (float Offset, float Biggest, string? Wrong) Join((float Offset, float Biggest, string? Wrong) first, (float Offset, float Biggest, string? Wrong) then) =>
        (then.Offset, Math.Max(first.Biggest, then.Biggest), first.Wrong ?? then.Wrong);

    private async Task TheOptionsWorkWhilePlaying()
    {
        _camera._Process(5);
        await Look(0f, 0f);
        CameraOptions.Use(new CameraSettings(2, 0.5, true, CameraShoulder.Left));
        await Mouse(new Vector2(100f, 50f));
        Expect(Same(_camera.LookYaw, -24f * Degree) && Same(_camera.LookPitch, 12f * Degree),
            $"col mouse a 2 e l'asse invertito 100 × 50 pixel girano di {_camera.LookYaw / Degree:0.0}° e {_camera.LookPitch / Degree:0.0}°, attesi -24 e 12");
        Expect(_camera.Shoulder == -1, "la spalla di partenza scelta in gioco non vale subito");
        _camera.SetLook(0f, 0f);
        Stick(JoyAxis.RightX, 0.5);
        Stick(JoyAxis.RightY, 0.5);
        Expect(Same(_camera.LookYaw, -50f * Degree) && Same(_camera.LookPitch, 30f * Degree),
            $"con la levetta a 0,5 e l'asse invertito in mezzo secondo per lato si gira di {_camera.LookYaw / Degree:0.0}° e {_camera.LookPitch / Degree:0.0}°, attesi -50 e 30");
        CameraOptions.Use(CameraSettings.Default);
    }

    private async Task ThePerformanceLine()
    {
        var before = _play.Performance?.Visible;
        Push(new InputEventKey { PhysicalKeycode = TestPlay.PerformanceKey, Pressed = true });
        await Frames(_host, 2);
        var text = _play.Performance?.Line.Text ?? string.Empty;
        Expect(before == false && _play.Performance!.Visible && text.Contains("primitive", StringComparison.Ordinal) && !text.Contains('{', StringComparison.Ordinal),
            $"coi comandi di prova {TestPlay.PerformanceKey} non mostra la riga di misura (prima {before}, «{text}»)");
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"camera: {failure}");
        }
    }

    /// <summary>Gira la vista e aspetta che camera e corpo ci arrivino.</summary>
    private async Task Look(float yaw, float pitch)
    {
        _camera.SetLook(yaw, pitch);
        await Physics(_host, 30);
        _camera._Process(5);
    }

    /// <summary>Porta il mirino su <paramref name="target"/>: la camera è di lato, quindi ci si arriva per passi.</summary>
    private async Task AimAt(Vector3 target)
    {
        for (var step = 0; step < 12; step++)
        {
            var from = _camera.GlobalPosition - (_camera.GlobalBasis.Z * _camera.Distance);
            var to = target - from;
            _camera.SetLook(Mathf.Atan2(-to.X, -to.Z), Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
            _camera._Process(1);
        }

        await Physics(_host, 30);
    }

    /// <summary>La levetta destra a fondo per <paramref name="seconds"/> secondi, lungo un asse.</summary>
    private void Stick(JoyAxis axis, double seconds)
    {
        Push(new InputEventJoypadMotion { Axis = axis, AxisValue = 1f });
        _camera._Process(seconds);
        Push(new InputEventJoypadMotion { Axis = axis, AxisValue = 0f });
    }

    /// <summary>Un altro giocatore, col bersaglio di un combattente dei giocatori.</summary>
    /// <summary>I compagni veri, chiesti come sempre, e uno finto in un punto.</summary>
    private sealed class OneMoreCompanion(ICompanionSight real, Vector3 at) : ICompanionSight
    {
        private readonly CompanionInSight _companion = new(Guid.NewGuid(), "Aiko", at, 30, 120);

        public void AddTo(List<CompanionInSight> companions)
        {
            real.AddTo(companions);
            companions.Add(_companion);
        }
    }

    private static Node3D Companion()
    {
        var companion = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn").Instantiate<Node3D>();
        companion.GetNode<Hurtbox>("Hurtbox").Combatant =
            new Combatant(Guid.NewGuid(), CombatTeam.Players, new Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 10 }));
        return companion;
    }

    // SNZ-88: a vita zero il personaggio sta dov'è caduto e la camera gli gira attorno. Per ultima: alla fine torna in
    // vita entrando di nuovo in partita, con un combattente nuovo.
    private async Task TheDeadStayWhereTheyFell()
    {
        _player.GlobalPosition = new Vector3(-2f, 0f, 6f);
        await Look(0.3f, -0.2f);
        var match = _play.GetNode<MatchSync>("Match");
        double SentYaw() => MatchSync.BodyOf(match.Avatars[1]).NetState[4];
        var items = new ItemRules(_main.Simulation!.Content.Items, _main.Simulation.Content.Parameters.Inventory, Guid.NewGuid);
        var carried = _main.Inventory!.Carried!;

        Push(FrontKey(true));
        var player = _play.PlayerCombat.Combatant!;
        Input.ActionPress("move_up");
        await Physics(_host, 10);
        Damage.Deal(Enemy, player, player.Health.Current, _main.Simulation.Events.Publish);
        await Physics(_host, 2);
        _camera._Process(1);
        var (place, turn, sent) = (_player.GlobalPosition, _player.GlobalRotation.Y, SentYaw());
        var view = _camera.GlobalPosition;
        Expect(!_camera.FrontView, "da morti resta la vista frontale");

        // Ciò che aveva addosso è passato al corpo (SNZ-42); un oggetto ricevuto da morti si tiene, ma non si lascia a terra.
        items.Add(carried.Inventory, _main.Simulation.Content.Items.All[0].Id, 1);
        var slot = Enumerable.Range(0, carried.Inventory.Slots.Count).First(index => carried.Inventory.Slots[index] is not null);

        // Movimento ancora giù, mouse di lato, V, clic: si muove solo la camera. Le ricariche passano, la rinascita (SNZ-42) non ancora.
        Push(FrontKey(false));
        Push(FrontKey(true));
        await Mouse(new Vector2(400f, 0f));
        _main.Simulation.Tick(new SimTick(0, _main.Simulation.Content.Parameters.Death.RespawnSeconds / 2));
        var use = _play.PlayerCombat.Attack();
        ClickAttack();
        await Physics(_host, 30);
        Expect(_player.GlobalPosition.DistanceTo(place) < 0.001f && Same(_player.GlobalRotation.Y, turn) && Math.Abs(SentYaw() - sent) < 0.001,
            $"da morto il personaggio va da {place} a {_player.GlobalPosition} e gira da {turn / Degree:0}° a {_player.GlobalRotation.Y / Degree:0}°; agli altri va {SentYaw() / Degree:0}°");
        Expect(_camera.GlobalPosition.DistanceTo(view) > 0.5f && Math.Abs(_camera.GlobalPosition.DistanceTo(Head) - view.DistanceTo(Head)) < 0.1f,
            $"da morti la camera non gira attorno al corpo: da {view} a {_camera.GlobalPosition}");
        Expect(!_camera.Crosshair.Visible && !_camera.FrontView && use is null && !_play.PlayerCombat.CanDrinkPotion && !_player.Animator.Motion!.IsAttacking,
            "da morti c'è il mirino, la vista frontale, il colpo o la pozione");
        _main.Inventory.Exchange!.Drop(slot);
        await Frames(_host, 2);
        Expect(carried.Inventory.Slots[slot] is not null && _main.Inventory.Exchange.GroundInReach().Count == 0, "da morti si lascia a terra un oggetto");
        Expect(_main.Simulation.State.Deaths.IsWaiting(player.Id), "il personaggio è già rinato mentre la prova lo guarda da morto");

        // Di nuovo in vita, qui, tutto riprende col tasto del movimento ancora giù (la rinascita al letto è di DeathCheck).
        Push(FrontKey(false));
        _main.Simulation.State.Deaths.Forget(player.Id);
        _main.Simulation.State.Combat.Remove(player.Id);
        _play.Bind(_play.Play!);
        await Physics(_host, 30);
        Input.ActionRelease("move_up");
        await Physics(_host, 30);
        Expect(_player.GlobalPosition.DistanceTo(place) > 1f && Same(_player.GlobalRotation.Y, _camera.LookYaw) && _camera.Crosshair.Visible && !_player.Animator.IsDead,
            $"tornato in vita il personaggio va da {place} a {_player.GlobalPosition}, il mirino è {_camera.Crosshair.Visible}");
        _main.Inventory.Exchange.Drop(slot);
        await Frames(_host, 2);
        Expect(carried.Inventory.Slots[slot] is null, "tornato in vita non si lascia a terra un oggetto");
    }

    private Transform3D HalfTurn(Transform3D view) => Turned(view, Mathf.Pi);

    // La vista dietro la spalla, girata attorno al personaggio.
    private Transform3D Turned(Transform3D view, float angle)
    {
        var around = new Basis(Vector3.Up, angle);
        return new Transform3D(around * view.Basis, _player.GlobalPosition + (around * (view.Origin - _player.GlobalPosition)));
    }

    private static bool IsAt(Transform3D view, Transform3D expected) =>
        view.Origin.DistanceTo(expected.Origin) < 0.01f && view.Basis.Z.AngleTo(expected.Basis.Z) < 0.1f * Degree;

    // Di quanti gradi la camera guarda in un verso diverso dal personaggio: 180 è in faccia.
    private float AngleToBody() => FacingOf(_camera).AngleTo(FacingOf(_player)) / Degree;

    private static Vector3 FacingOf(Node3D node) => ((-node.GlobalBasis.Z) with { Y = 0f }).Normalized();

    private void SkipCooldowns() => _main.Simulation!.Tick(new SimTick(0, 60));

    private static bool Near(float value, float expected, float tolerance = 0.001f) => Math.Abs(value - expected) <= tolerance;

    private static bool Same(float angle, float expected) => Math.Abs(Mathf.AngleDifference(angle, expected)) < 0.01f;

    private static InputEventKey FrontKey(bool pressed) => new() { PhysicalKeycode = Key.V, Keycode = Key.V, Pressed = pressed };

    private static void Tap(Key key)
    {
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private async Task Mouse(Vector2 pixels)
    {
        Push(new InputEventMouseMotion { ScreenRelative = pixels, Relative = pixels });
        await Frames(_host, 2);
    }

    private async Task Click(Vector2 at)
    {
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at });
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
        await Frames(_host, 2);
    }

    // Un clic del tasto sinistro, premuto e rilasciato: tenuto, i colpi proseguirebbero da soli (SNZ-221).
    private static void ClickAttack()
    {
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false });
    }

    /// <summary>L'evento arriva subito, dalla strada di quelli veri: cambia anche lo stato delle azioni (le levette).</summary>
    private static void Push(InputEvent inputEvent)
    {
        Input.ParseInputEvent(inputEvent);
        Input.FlushBufferedEvents();
    }

    // Il segnale process_frame arriva prima dei _Process dei nodi: con due, quelli del primo sono passati.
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
