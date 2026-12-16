using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-113: Q e B fanno il dash, dove si va o in avanti, per la strada giusta, anche in volo; B che chiude una schermata no. Muri anche
/// sottili, spigoli e personaggi lo fermano, scale e bordi si fanno come camminando, e l'ospite accetta tutto; all'inizio il colpo di un
/// nemico non fa danno e si vede un velo, dopo sì; la camera non scatta; la posa e le scie si vedono, anche a Bassa e sulle pedine. Passi
/// della fisica dati a mano, come in <see cref="LoftCheck"/>.
/// </summary>
public sealed class DashCheck
{
    private const double Frame = 1.0 / 60;
    private const float Way = 4.02f; // (3,05 + 0,3) / 2 della corsa, per 0,3 s

    private static readonly Vector3 Meadow = new(180f, 0f, 100f);
    private static readonly Vector3 Passage = new(180f, 0f, 160f);
    private static readonly string[] Keys = ["run", "move_up", "move_down", "move_left", "move_right", "crouch"];

    private readonly Node _host;
    private readonly Main _main;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures;

    private DashCheck(Node host, Main main, List<string> failures)
    {
        (_host, _main, _play, _failures) = (host, main, (TestPlay)main.World.GetChild(0), failures);
        (_player, _camera) = (_play.Player, _play.Camera);
        TestFloor.Add(_play, Meadow);
        TestFloor.Add(_play, Passage);
        AddSolid(Passage, (new Vector3(-1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(0f, 2.1f, 0f), new Vector3(4f, 1f, 2f)));
    }

    private bool IsDashing => _player.Impulse == ImpulseKind.Dash;

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["dash: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart);
            var check = new DashCheck(host, main, failures);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.TheRealKeysWork();
            check.ItGoesAllTheWay();
            check.CrouchedSlidingAndJumping();
            await check.NothingIsCrossed();
            check.TheStairsAndTheEdge();
            await check.LowEdgesAndLittleSlopes();
            await check.JustLandedOnACrate();
            await check.InTheAir();
            await check.AGapTooWideForAJump();
            await check.InTheAirNothingIsCrossed();
            await check.WhateverHappensInThePlaces();
            check.WhateverHappens();
            await check.BlowsAreDodgedAtTheStart();
            check.DeathAndPuttingBack();
            await check.TheCameraFollowsWithoutJumps();
            await check.ItIsSeen();
            await check.TheOthersSeeIt();
            check.AStepAllocatesNothing();
            LoftCheck.Close(host, main);
            return failures;
        }
        finally
        {
            Release();
            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }
    }

    private void TheRealKeysWork()
    {
        var (b, bUp) = (new InputEventJoypadButton { ButtonIndex = JoyButton.B, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.B });
        var (q, qUp) = (new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.Q, Pressed = true }, new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.Q });
        foreach (var (name, press, release) in new (string, InputEvent, InputEvent)[] { ("Q", q, qUp), ("B del controller", b, bUp) })
        {
            Place(Meadow);
            Send(press);
            Step();
            var dashes = IsDashing;
            Send(release);
            Steps(90);
            var moved = _player.GlobalPosition - Meadow;
            Expect(dashes && Near(moved.Z, -Way, 0.1f) && Near(moved.X, 0f, 0.01f), $"con {name} da fermi: scatta {dashes}, e va di {moved}");
        }

        // Con l'inventario aperto si cammina (SNZ-81): Q scatta. B chiude l'inventario, e quella pressione non è anche un dash.
        Place(Meadow);
        Send(new InputEventKey { PhysicalKeycode = Key.I, Keycode = Key.I, Pressed = true });
        Send(new InputEventKey { PhysicalKeycode = Key.I, Keycode = Key.I });
        Steps(2);
        Send(q);
        Send(qUp);
        Steps(90);
        var isOpen = _host.GetViewport().GuiGetFocusOwner() is not null;
        var dashed = _player.GlobalPosition - Meadow;
        Expect(isOpen && Near(dashed.Z, -Way, 0.1f), $"con l'inventario aperto Q non scatta (aperto {isOpen}, va di {dashed})");
        var before = _player.GlobalPosition;
        Send(b);
        Steps(10);
        Send(bUp);
        Steps(90);
        var isClosed = _host.GetViewport().GuiGetFocusOwner() is null;
        Expect(isClosed && _player.GlobalPosition.DistanceTo(before) < 0.01f, $"B che chiude l'inventario (chiuso {isClosed}) sposta il personaggio di {_player.GlobalPosition - before}");

        static void Send(InputEvent @event)
        {
            Input.ParseInputEvent(@event);
            Input.FlushBufferedEvents();
        }
    }

    // Da fermi, al passo e di corsa, da ogni parte: la strada è quella, subito in fretta e poi sempre più piano.
    private void ItGoesAllTheWay()
    {
        foreach (var (keys, way) in new[]
        {
            (string.Empty, Vector3.Forward), ("move_up", Vector3.Forward), ("run,move_up", Vector3.Forward), ("move_down", Vector3.Back),
            ("move_left", Vector3.Left), ("run,move_right", Vector3.Right), ("move_up,move_left", new Vector3(-1f, 0f, -1f).Normalized()),
        })
        {
            Place(Meadow);
            Press(keys);
            var (host, step) = (View(), 0);
            StepAndSee(host, ref step, 30);
            var from = _player.GlobalPosition;
            Dash();
            var speeds = new List<float>();
            do
            {
                var at = _player.GlobalPosition;
                StepAndSee(host, ref step, 1);
                speeds.Add(_player.GlobalPosition.DistanceTo(at) * 60f);
            }
            while (IsDashing && speeds.Count < 60);
            var moved = _player.GlobalPosition - from;
            StepAndSee(host, ref step, 60);
            var isBraking = speeds.Zip(speeds.Skip(1)).All(pair => pair.Second < pair.First + 0.05f);
            Expect(speeds.Count == 18 && Near(moved.Length(), Way, 0.06f) && moved.Normalized().Dot(way) > 0.999f, $"con «{keys}» il dash dura {speeds.Count} passi e va di {moved}");
            Expect(speeds[0] is > 23f and < 24.6f && speeds[^1] < 3.2f && isBraking, $"con «{keys}» va da {speeds[0]:0.0} a {speeds[^1]:0.0} m/s, frenando sempre: {isBraking}");
            Accepted(host, $"scattando con «{keys}»");
            Release();
        }

        // Finito, si cammina e dopo un poco si corre; e uno nuovo aspetta.
        Steps(80);
        Place(Meadow + new Vector3(0f, 0f, 15f));
        Press("run,move_up");
        Steps(30);
        var (dashes, fastest) = (0, 0f);
        for (var after = 0; after < 120; after++)
        {
            var (was, at) = (IsDashing, _player.GlobalPosition);
            Dash();
            Step();
            dashes += IsDashing && !was ? 1 : 0;
            fastest = after is > 18 and < 45 ? Mathf.Max(fastest, _player.GlobalPosition.DistanceTo(at) * 60f) : fastest;
        }

        Release();
        Expect(dashes == 2 && fastest < 5.1f, $"in due secondi si scatta {dashes} volte, e appena finito si va a {fastest:0.0} m/s");
        Steps(80);
    }

    private void CrouchedSlidingAndJumping()
    {
        // Accovacciati ci si rialza; sotto l'architrave, dove in piedi non ci si sta, niente.
        Place(Meadow);
        Crouch();
        Steps(20);
        var low = _player.IsLow;
        Dash();
        Step();
        Expect(low && IsDashing && !_player.IsLow, $"da accovacciati ({low}) scatta {IsDashing}, basso {_player.IsLow}");
        Steps(90);
        Place(Passage + new Vector3(0f, 0f, 2f));
        Crouch();
        Steps(5);
        Press("move_up");
        Steps(48);
        Release();
        Steps(5);
        var at = _player.GlobalPosition;
        Dash();
        Steps(20);
        Expect(Mathf.Abs(at.Z - Passage.Z) < 0.8f && !IsDashing && _player.IsLow && _player.GlobalPosition.DistanceTo(at) < 0.01f, $"sotto l'architrave, in {at - Passage}, scattando si va in {_player.GlobalPosition - Passage}, basso {_player.IsLow}");
        Press("move_up");
        Steps(90);
        Release();
        StandUp();

        // Scivolando: finisce la scivolata, anche dall'altra parte.
        Place(Meadow);
        var (host, step) = (View(), 0);
        Press("run,move_up");
        StepAndSee(host, ref step, 30);
        Crouch();
        StepAndSee(host, ref step, 12);
        var slid = _player.Impulse == ImpulseKind.Slide;
        Release();
        Press("move_down");
        Dash();
        at = _player.GlobalPosition;
        StepAndSee(host, ref step, 25);
        Expect(slid && !_player.IsLow && _player.GlobalPosition.Z > at.Z + 3.5f, $"dalla scivolata ({slid}) il dash va di {_player.GlobalPosition - at}, basso {_player.IsLow}");
        StepAndSee(host, ref step, 60);
        Accepted(host, "scattando da una scivolata");
        Release();
        Steps(30);

        // Durante il dash non si salta, nemmeno in volo.
        Place(Meadow);
        Jump();
        Steps(10);
        var jumpsBefore = _player.Jumps;
        Dash();
        Steps(3);
        Jump();
        Steps(7);
        var inTheAir = IsDashing && _player.Jumps == jumpsBefore;
        Steps(80);
        var jumps = _player.Jumps;
        Dash();
        Steps(3);
        Jump();
        Steps(8);
        Expect(inTheAir && IsDashing && _player.Jumps == jumps, $"per aria scatta senza saltare ancora {inTheAir}; scattando ({IsDashing}) salta {_player.Jumps - jumps} volte");
        Steps(90);
    }

    // Dritti, di striscio, in un angolo, contro uno spigolo, un muro sottile come una porta e un personaggio: mai dentro, mai di là.
    private async Task NothingIsCrossed()
    {
        var solids = AddSolid(Meadow, (new Vector3(0f, 2f, -5f), new Vector3(12f, 4f, 0.08f)), (new Vector3(4f, 2f, -1f), new Vector3(0.08f, 4f, 8f)), (new Vector3(-3f, 2f, -1.5f), new Vector3(1f, 4f, 1f)));
        var someone = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer, Position = new Vector3(0f, 0.9f, -2f) };
        someone.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.8f } });
        solids.AddChild(someone);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var inside = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.36f, Height = 1.7f }, CollisionMask = ThirdPersonCamera.BodiesLayer, Exclude = [_player.GetRid()] };
        var (rejected, dashes, stopped, worst) = (0, 0, 0, string.Empty);
        for (var side = -2f; side <= 3f; side += 1f)
        {
            for (var heading = -90f; heading <= 90f; heading += 7.5f)
            {
                Place(Meadow + new Vector3(side, 0f, 0.5f), heading, steps: 1);
                var (host, step, length, sunk) = (View(), 0, 0, 0);
                Dash();
                for (var after = 0; after < 30; after++)
                {
                    StepAndSee(host, ref step, 1);
                    length += IsDashing ? 1 : 0;
                    inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.92f));
                    sunk = _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1).Count > 0 ? sunk + 1 : 0;
                    var place = _player.GlobalPosition - Meadow;
                    var isBeyond = place.Z < -4.5f || (place.X > 3.6f && place.Z < 3f);
                    worst = worst.Length == 0 && (sunk > 1 || isBeyond || Mathf.Abs(place.Y) > 0.02f) ? $"da {side} m verso {heading}°, al passo {after}, in {place}, dentro {sunk}" : worst;
                }

                dashes += length > 0 ? 1 : 0;
                stopped += length is > 0 and < 17 ? 1 : 0;
                rejected += host.Rejected;
                worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
                Steps(62);
            }
        }

        _play.RemoveChild(solids);
        solids.Free();
        GD.Print($"[test-game] scattando contro muri sottili, spigoli e un personaggio: {dashes} dash, {stopped} fermati prima, {rejected} stati rifiutati");
        Expect(worst.Length == 0 && rejected == 0 && dashes > 100 && stopped > 10, $"contro i muri {dashes} dash, {stopped} fermati prima, {rejected} stati rifiutati; {worst}");

        // Un passaggio basso, in piedi: non ci si entra.
        for (var aside = -0.8f; aside <= 0.8f; aside += 0.4f)
        {
            Place(Passage + new Vector3(aside, 0f, 3f));
            Dash();
            Steps(30);
            Expect(_player.GlobalPosition.Z > Passage.Z + 1f && !_player.IsLow, $"scattando contro il passaggio basso si finisce in {_player.GlobalPosition - Passage}, basso {_player.IsLow}");
            Steps(62);
        }
    }

    private void TheStairsAndTheEdge()
    {
        foreach (var (name, from, heading, dashAt) in new (string, Vector3, float, Func<Vector3, bool>)[]
        {
            ("verso la salita", new Vector3(-11f, 0f, -4f), 180f, at => at.Z > -1.5f),
            ("a metà salita", new Vector3(-11f, 0f, -4f), 180f, at => at.Y > 1f),
            ("in cima", new Vector3(-11f, 0f, -4f), 180f, at => at.Y > LoftCheck.DeckHeight - 0.8f),
            ("verso la discesa", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Z < 7.5f),
            ("a metà discesa", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Y < LoftCheck.DeckHeight - 1f),
            ("in fondo", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Y < 0.7f),
            ("dal bordo", new Vector3(-11f, LoftCheck.DeckHeight, 7.5f), -90f, at => at.X > -10.5f),
        })
        {
            Place(from, heading);
            var host = View();
            var (step, dashed, wrong, aloft, airborne) = (0, 0, 0f, 0, 0);
            Press("run,move_up");
            while (!dashAt(_player.GlobalPosition) && step < 200)
            {
                StepAndSee(host, ref step, 1);
            }

            Expect(step < 200, $"{name} non si arriva dove scattare, fermi in {_player.GlobalPosition}");
            Dash();
            for (var after = 0; after < 75; after++)
            {
                var was = _player.GlobalPosition;
                StepAndSee(host, ref step, 1);
                var rose = _player.GlobalPosition.Y - was.Y;
                dashed += IsDashing ? 1 : 0;
                wrong = Mathf.Max(wrong, name.Contains("salita", StringComparison.Ordinal) || name == "in cima" ? -rose : rose);
                airborne = _player.IsAirborne ? airborne + 1 : 0;
                aloft = Math.Max(aloft, airborne);
            }

            Release();
            var isEdge = name == "dal bordo";
            Expect(dashed is >= 16 and <= 18 && (!isEdge || _player.GlobalPosition.Y < 0.01f), $"scattando {name}: {dashed} passi, fino a {_player.GlobalPosition}");
            Expect(wrong < 0.06f && (isEdge || aloft == 0), $"scattando {name} la quota va a ritroso di {wrong:0.000} m, e si sta per aria per {aloft} passi");
            Accepted(host, $"scattando {name}");
            Steps(60);
        }
    }

    // Giù da un bordo basso si cade, come di corsa, da qualunque punto si parta; giù da una rampa corta si resta coi piedi a terra.
    private async Task LowEdgesAndLittleSlopes()
    {
        foreach (var height in new[] { 0.25f, 0.4f, 0.5f })
        {
            foreach (var slope in new[] { 0f, height * 1.2f })
            {
                var block = AddSolid(Meadow, (new Vector3(0f, height / 2f, 0f), new Vector3(3f, height, 3f)));
                if (slope > 0f)
                {
                    block.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [new(-1.5f, height, -1.5f), new(1.5f, height, -1.5f), new(-1.5f, 0f, -1.5f), new(1.5f, 0f, -1.5f), new(-1.5f, 0f, -1.5f - slope), new(1.5f, 0f, -1.5f - slope)] } });
                }

                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
                var (sudden, aloft, most, rejected) = (0, 0, 0f, 0);
                for (var start = 1.3f; start > -1.2f; start -= 0.06f)
                {
                    Place(Meadow + new Vector3(0f, height, start));
                    var (host, step, worst) = (View(), 0, 0f);
                    Dash();
                    for (var after = 0; after < 40; after++)
                    {
                        var from = _player.GlobalPosition.Y;
                        StepAndSee(host, ref step, 1);
                        worst = Mathf.Max(worst, from - _player.GlobalPosition.Y);
                        aloft += _player.IsAirborne ? 1 : 0;
                    }

                    sudden += worst > 0.2f ? 1 : 0;
                    most = Mathf.Max(most, worst);
                    rejected += host.Rejected;
                    Steps(62);
                }

                var name = slope > 0f ? "una rampa corta" : "un bordo";
                GD.Print($"[test-game] scattando giù da {name} di {height} m: di colpo {sudden} volte su 42, al più {most:0.00} m in un passo, per aria {aloft} passi, {rejected} stati rifiutati");
                Expect(rejected == 0 && (slope > 0f ? aloft == 0 : sudden == 0), $"scattando giù da {name} di {height} m si scende di colpo {sudden} volte, al più {most:0.00} m, si sta per aria per {aloft} passi e l'ospite rifiuta {rejected} stati");
                _play.RemoveChild(block);
                block.Free();
            }
        }
    }

    // Si salta su una cassa, si scatta appena toccata o poco dopo e si esce dall'altro bordo: l'ospite accetta tutto.
    private async Task JustLandedOnACrate()
    {
        foreach (var height in new[] { 0.75f, 1f })
        {
            var crate = AddSolid(Meadow, (new Vector3(0f, height / 2f, -0.5f), new Vector3(3f, height, 1f)));
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var (tries, landings, rejected, last) = (0, 0, 0, string.Empty);
            foreach (var wait in new[] { 0, 5 })
            {
                foreach (var keys in new[] { "run,move_up", "move_up" })
                {
                    for (var turn = 0; turn < 30; turn++)
                    {
                        Place(Meadow + new Vector3(0f, 0f, 3.5f));
                        Steps(65);
                        var (host, step, hasJumped, landedAt) = (View(), turn % 2, false, -1);
                        Press(keys);
                        for (var after = 0; after < 110; after++)
                        {
                            if (!hasJumped && _player.GlobalPosition.Z - Meadow.Z < 0.5f + (turn * 0.07f))
                            {
                                Jump();
                                hasJumped = true;
                            }

                            landedAt = landedAt < 0 && hasJumped && !_player.IsAirborne && _player.GlobalPosition.Y > height - 0.1f ? after : landedAt;
                            if (landedAt >= 0 && after == landedAt + wait)
                            {
                                Dash();
                            }

                            StepAndSee(host, ref step, 1);
                        }

                        Release();
                        tries++;
                        landings += landedAt >= 0 ? 1 : 0;
                        rejected += host.Rejected > 0 ? 1 : 0;
                        last = host.Rejected > 0 ? host.Last : last;
                    }
                }
            }

            _play.RemoveChild(crate);
            crate.Free();
            GD.Print($"[test-game] scattando da una cassa di {height} m appena toccata: {tries} prove, {landings} saliti, {rejected} respinti");
            Expect(landings > 40 && rejected == 0, $"scattando da una cassa di {height} m, {landings} saliti su {tries}, {rejected} respinti: {last}");
        }
    }

    // In volo si scatta salendo, in cima, scendendo e cadendo da un bordo: la strada di sempre, alla stessa quota, poi si cade. Un altro
    // scatto, o un salto, no, finché non si tocca terra; e da lì per mezzo secondo si va al passo.
    private async Task InTheAir()
    {
        const float high = 12f; // l'attesa di un secondo finisce prima della caduta
        var block = AddSolid(Meadow, (new Vector3(0f, high / 2f, 8f), new Vector3(6f, high, 8f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var (name, delay) in new[] { ("salendo", 8), ("in cima", 23), ("scendendo", 36), ("cadendo dal bordo", 20) })
        {
            var isFall = name.StartsWith("cadendo", StringComparison.Ordinal);
            Place(Meadow + new Vector3(0f, high, 8f), steps: 80);
            var (host, step) = (View(), 0);
            Press("run,move_up");
            while (_player.GlobalPosition.Z - Meadow.Z > (isFall ? 3.6f : 4.1f) || (isFall && !_player.IsAirborne))
            {
                StepAndSee(host, ref step, 1);
            }

            if (!isFall)
            {
                Jump();
            }

            StepAndSee(host, ref step, delay);
            var (from, jumps, dodges) = (_player.GlobalPosition, _player.Jumps, 0);
            Dash();
            var (length, wrong, again, fastest, slowest) = (0, 0f, 0, 0f, float.MaxValue);
            StepAndSee(host, ref step, 1);
            while (IsDashing && length < 60)
            {
                length++;
                wrong = Mathf.Max(wrong, Mathf.Abs(_player.GlobalPosition.Y - from.Y));
                dodges += _player.Combat.Combatant!.DodgeSecondsLeft > 0 ? 1 : 0;
                StepAndSee(host, ref step, 1);
            }

            wrong = Mathf.Max(wrong, Mathf.Abs(_player.GlobalPosition.Y - from.Y));
            var way = from.Z - _player.GlobalPosition.Z;
            while (_player.IsAirborne && step < 400)
            {
                var at = _player.GlobalPosition;
                if (_player.GlobalPosition.Y > 2.5f)
                {
                    Dash();
                    Jump();
                }

                StepAndSee(host, ref step, 1);
                again += IsDashing ? 1 : 0;
                var speed = ((_player.GlobalPosition - at) with { Y = 0f }).Length() * 60f;
                (fastest, slowest) = (Mathf.Max(fastest, speed), _player.IsAirborne ? Mathf.Min(slowest, speed) : slowest);
            }

            StepAndSee(host, ref step, 14);
            var before = _player.GlobalPosition;
            StepAndSee(host, ref step, 12);
            var walking = before.DistanceTo(_player.GlobalPosition) * 5f;
            Release();
            Expect(length == 17 && Near(way, Way, 0.06f) && wrong < 0.01f && dodges > 0, $"scattando in volo, {name}: {length + 1} passi, {way:0.00} m, la quota cambia di {wrong:0.000} m, si schiva {dodges > 0}");
            Expect(again == 0 && _player.Jumps == jumps && Near(fastest, 8f, 0.2f) && Near(slowest, 8f, 0.2f) && Near(walking, 5f, 0.1f), $"dopo lo scatto in volo, {name}: si scatta ancora {again} passi e si salta {_player.Jumps - jumps} volte; in aria fra {slowest:0.0} e {fastest:0.0} m/s, a terra {walking:0.0}");
            Accepted(host, $"scattando in volo, {name}");
            Steps(90);
        }

        _play.RemoveChild(block);
        block.Free();
        GD.Print($"[test-game] sul piano, di corsa: col salto {Leap(-1):0.0} m, con lo scatto in volo al più {Enumerable.Range(2, 42).Max(Leap):0.0}");

        // Quanti metri in pianta da dove ci si stacca a dove si tocca terra, scattando dopo tanti passi.
        float Leap(int dashAt)
        {
            Place(Meadow + new Vector3(0f, 0f, 15f));
            Press("run,move_up");
            Steps(80);
            var from = _player.GlobalPosition;
            Jump();
            Step();
            for (var step = 0; _player.IsAirborne && step < 200; step++)
            {
                if (step == dashAt)
                {
                    Dash();
                }

                Step();
            }

            Release();
            return from.DistanceTo(_player.GlobalPosition);
        }
    }

    // Un vuoto di 9 metri, fra due blocchi: col salto di corsa, da qualunque punto, si cade giù; con lo scatto in volo si passa.
    private async Task AGapTooWideForAJump()
    {
        const float high = 3f;
        const float gap = 9f;
        var blocks = AddSolid(Meadow, (new Vector3(0f, high / 2f, 8f), new Vector3(6f, high, 8f)), (new Vector3(0f, high / 2f, 4f - gap - 5f), new Vector3(6f, high, 10f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var dashes in new[] { false, true })
        {
            var (over, rejected, last) = (0, 0, string.Empty);
            for (var early = 0f; early < 1f; early += 0.1f)
            {
                Place(Meadow + new Vector3(0f, high, 11f), steps: 80);
                var (host, step) = (View(), 0);
                Press("run,move_up");
                while (_player.GlobalPosition.Z - Meadow.Z > 3.95f + early)
                {
                    StepAndSee(host, ref step, 1);
                }

                Jump();
                StepAndSee(host, ref step, 32);
                if (dashes)
                {
                    Dash();
                }

                StepAndSee(host, ref step, 60);
                Release();
                over += _player.GlobalPosition.Y > high - 0.05f ? 1 : 0;
                (rejected, last) = (rejected + host.Rejected, host.Rejected > 0 ? host.Last : last);
            }

            GD.Print($"[test-game] un vuoto di {gap} m, di corsa {(dashes ? "col salto e lo scatto" : "col salto")}: passato {over} volte su 10");
            Expect((dashes ? over >= 5 : over == 0) && rejected == 0, $"un vuoto di {gap} m {(dashes ? "col salto e lo scatto" : "col salto")} si passa {over} volte su 10, {rejected} stati rifiutati: {last}");
        }

        _play.RemoveChild(blocks);
        blocks.Free();
    }

    // Contro un muro, sotto un soffitto, contro il bordo di un solaio e di una cassa, in ogni momento del volo: mai dentro, mai di là, e la quota
    // non sale se non di quanto il corpo, che è tondo, scavalca uno spigolo.
    private async Task InTheAirNothingIsCrossed()
    {
        var solids = AddSolid(Meadow, (new Vector3(0f, 3f, -5f), new Vector3(12f, 6f, 0.08f)), (new Vector3(-4f, 2.7f, -2f), new Vector3(4f, 0.4f, 4f)), (new Vector3(1.5f, 0.5f, -2f), new Vector3(2f, 1f, 1f)), (new Vector3(4.5f, 2.5f, -2f), new Vector3(1f, 0.25f, 3f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var inside = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.68f }, CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Exclude = [_player.GetRid()] };
        var (dashes, rejected, sunk, deep, rose, worst) = (0, 0, 0, 0, 0f, string.Empty);
        for (var side = -5f; side <= 5f; side += 0.5f)
        {
            for (var wait = 2; wait < 44; wait += 4)
            {
                foreach (var heading in new[] { 0f, 35f, -35f })
                {
                    Place(Meadow + new Vector3(side, 0f, 1.5f), heading, steps: 64);
                    var (host, step) = (View(), 0);
                    Press("move_up");
                    Jump();
                    StepAndSee(host, ref step, wait);
                    var (from, was) = (_player.GlobalPosition.Y, false);
                    Dash();
                    for (var after = 0; after < 50; after++)
                    {
                        StepAndSee(host, ref step, 1);
                        was |= IsDashing;
                        rose = IsDashing && _player.IsAirborne ? Mathf.Max(rose, _player.GlobalPosition.Y - from) : rose;
                        inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.93f));
                        var isIn = _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1).Count > 0;
                        deep = isIn ? deep + 1 : 0; // per un passo solo il motore può sbagliare, come a terra
                        sunk += deep == 2 ? 1 : 0;
                        worst = worst.Length == 0 && (deep == 2 || (_player.GlobalPosition.Z - Meadow.Z < -4.6f && Mathf.Abs(_player.GlobalPosition.X - Meadow.X) < 5.5f)) ? $"{(deep == 2 ? "dentro" : "di là")}, da {side} m verso {heading}° dopo {wait} passi, in {_player.GlobalPosition - Meadow}" : worst;
                    }

                    Release();
                    dashes += was ? 1 : 0;
                    rejected += host.Rejected;
                    worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
                }
            }
        }

        _play.RemoveChild(solids);
        solids.Free();
        GD.Print($"[test-game] scattando in volo contro muri, soffitti e spigoli: {dashes} dash, {rejected} stati rifiutati, {sunk} volte dentro, la quota sale al più di {rose * 100f:0} cm");
        Expect(dashes > 600 && rejected == 0 && sunk == 0 && rose < 0.13f && worst.Length == 0, $"in volo contro i muri {dashes} dash, {rejected} rifiutati, {sunk} volte dentro, su di {rose:0.00} m; {worst}");
    }

    // Nel campo, nella piazza e nel dungeon, saltando e scattando a caso: non si esce da nessun luogo, non si entra nella pietra, l'ospite
    // accetta tutto e alla fine ci si muove ancora. Si riparte da dove si è già arrivati.
    private async Task WhateverHappensInThePlaces()
    {
        const int walks = 40;
        var samples = _play.GetNode<StyleSamples>("StyleSamples");
        foreach (var name in new[] { StyleSamples.CampLevel, StyleSamples.SquareLevel, StyleSamples.DungeonLevel })
        {
            samples.Go(name == StyleSamples.DungeonLevel);
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var places = samples.Shown!.GetChildren().OfType<LevelPlace>().ToList();
            var place = places.Single(place => place.Plan.Level.Name == name);
            var (corner, start) = (place.GlobalPosition, place.Plan.Start);

            // Dal campo si passa nella piazza, e indietro.
            var bounds = places.Select(place => (place.GlobalPosition, place.Plan.Boxes)).Select(one => new Rect2(
                one.GlobalPosition.X + one.Boxes.Min(box => box.X0), one.GlobalPosition.Z + one.Boxes.Min(box => box.Z0),
                one.Boxes.Max(box => box.X1) - one.Boxes.Min(box => box.X0), one.Boxes.Max(box => box.Z1) - one.Boxes.Min(box => box.Z0))).ToList();
            var first = start is { } point ? corner + new Vector3(point.X, point.Y, point.Z) : corner + new Vector3(28f, 0f, 30f);
            var random = new Random(1130);
            var (reached, inside) = (new List<Vector3> { first }, new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.34f, Height = 1.35f }, CollisionMask = ThirdPersonCamera.BodiesLayer, Exclude = [_player.GetRid()] });
            var (jumps, flights, seen, rejected, stuck, sunk, worst) = (0, 0, 0, 0, 0, 0, string.Empty);
            for (var walk = 0; walk < walks; walk++)
            {
                Place(reached[random.Next(4) == 0 ? 0 : random.Next(reached.Count)]);
                StandUp();
                var (host, step, was, count, deep, stops) = (View(), 0, false, _player.Jumps, 0, new List<Vector3>());
                for (var change = 0; change < 40; change++)
                {
                    Release();
                    _camera.SetLook(random.NextSingle() * Mathf.Tau, 0f);
                    Press($"{(random.Next(4) > 0 ? "run" : string.Empty)},{(random.Next(5) > 0 ? "move_up" : Keys[random.Next(1, 5)])}");
                    var (jumpAt, dashAt, crouchAt, steps) = (random.Next(4) > 0 ? random.Next(12) : -1, random.Next(5) > 0 ? random.Next(45) : -1, random.Next(8) == 0 ? random.Next(30) : -1, 25 + random.Next(35));
                    for (var held = 0; held < steps; held++)
                    {
                        if (held == jumpAt)
                        {
                            Jump();
                        }

                        if (held == dashAt)
                        {
                            Dash();
                        }

                        if (held == crouchAt)
                        {
                            Crouch();
                        }

                        StepAndSee(host, ref step, 1);
                        flights += IsDashing && !was && _player.IsAirborne ? 1 : 0;
                        was = IsDashing;
                        var at = _player.GlobalPosition;
                        inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.72f));
                        deep = _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1).Count > 0 ? deep + 1 : 0;
                        sunk += deep == 4 ? 1 : 0;
                        var isOut = at.Y < -0.05f || !bounds.Any(bound => bound.HasPoint(new Vector2(at.X, at.Z)));
                        worst = worst.Length == 0 && (isOut || deep == 4) ? $"giro {walk}, {(isOut ? "si esce" : "nella pietra")} in {at - corner}" : worst;
                    }

                    if (_player.IsOnFloor() && !_player.IsAirborne && !_player.IsLow)
                    {
                        stops.Add(_player.GlobalPosition);
                    }
                }

                Release();
                seen += host.Seen;
                rejected += host.Rejected;
                jumps += (byte)(_player.Jumps - count);
                worst = host.Rejected > 0 && worst.Length == 0 ? $"giro {walk}, {host.Last}, nel luogo {_player.GlobalPosition - corner}" : worst;
                Steps(90);
                var end = _player.GlobalPosition;
                if (Moves())
                {
                    reached.AddRange(stops);
                }
                else
                {
                    stuck++;
                    worst = worst.Length == 0 ? $"giro {walk}, bloccato in {end - corner}" : worst;
                }
            }

            GD.Print($"[test-game] saltando e scattando a caso in {name}: {walks} giri, {jumps} salti, {flights} scatti in volo, {seen} stati, {rejected} rifiutati, {stuck} bloccati, {sunk} volte nella pietra");
            Expect(flights > walks * 3 && rejected == 0 && stuck == 0 && worst.Length == 0, $"in {name} {flights} scatti in volo, {rejected} stati rifiutati su {seen}, {stuck} bloccati; {worst}");
        }

        samples.Go(false);
        Place(Meadow);

        // Camminando, se no saltando (in mezzo a cose basse ci si può cadere), e se no accovacciati.
        bool Moves()
        {
            for (var turn = 0; turn < 48; turn++)
            {
                if (turn == 32)
                {
                    Crouch();
                }

                var from = _player.GlobalPosition;
                _camera.SetLook(turn * Mathf.Pi / 8f, 0f);
                if (turn is >= 16 and < 32)
                {
                    Jump();
                }

                Press("move_up");
                Steps(turn is >= 16 and < 32 ? 60 : 25);
                Release();
                if (_player.GlobalPosition.DistanceTo(from) > 0.3f)
                {
                    return true;
                }
            }

            return false;
        }
    }

    // Comandi e sguardi a caso, con dash, scivolate e salti, attorno al passaggio, alla scala e sul soppalco: l'ospite accetta tutto, non si
    // esce dal luogo e non si è mai in piedi sotto l'architrave.
    private void WhateverHappens()
    {
        var random = new Random(113);
        var (dashes, seen, rejected, worst) = (0, 0, 0, string.Empty);
        for (var walk = 0; walk < 60; walk++)
        {
            var isPassage = walk % 3 == 2;
            var middle = isPassage ? Passage : walk % 3 == 0 ? new Vector3(-10f, 0f, 4f) : new Vector3(-9f, 0f, 9f);
            Place(isPassage ? Passage + new Vector3(0f, 0f, 5f) : walk % 3 == 0 ? new Vector3(-9f, 0f, -2f) : new Vector3(-9f, LoftCheck.DeckHeight, 9f));
            var (host, step, was) = (View(), 0, false);
            for (var change = 0; change < 40; change++)
            {
                Release();
                var away = _player.GlobalPosition - middle;
                _camera.SetLook(random.Next(4) > 0 ? Mathf.Atan2(away.X, away.Z) : random.Next(24) * Mathf.Pi / 12f, 0f);
                Press($"{(random.Next(3) > 0 ? "run" : string.Empty)},{(random.Next(4) > 0 ? "move_up" : Keys[random.Next(1, 5)])}{(random.Next(4) == 0 ? ",move_left" : string.Empty)}");
                var (dashAt, jumpAt, crouchAt, steps) = (random.Next(4) > 0 ? random.Next(20) : -1, random.Next(5) == 0 ? random.Next(25) : -1, random.Next(5) == 0 ? random.Next(25) : -1, 10 + random.Next(30));
                for (var held = 0; held < steps; held++)
                {
                    if (held == dashAt)
                    {
                        Dash();
                    }

                    if (held == jumpAt)
                    {
                        Jump();
                    }

                    if (held == crouchAt)
                    {
                        Crouch();
                    }

                    StepAndSee(host, ref step, 1);
                    dashes += IsDashing && !was ? 1 : 0;
                    was = IsDashing;
                    var (at, place) = (_player.GlobalPosition, _player.GlobalPosition - Passage);
                    worst = worst.Length == 0 && !_player.IsLow && place.Y < 1f && Mathf.Abs(place.X) < 1.4f && Mathf.Abs(place.Z) < 1f ? $"in piedi sotto l'architrave in {place}" : worst;
                    worst = worst.Length == 0 && !isPassage && (Mathf.Abs(at.X) > 11.95f || Mathf.Abs(at.Z) > 11.95f || at.Y < -0.05f) ? $"si esce in {at}" : worst;
                }
            }

            Release();
            seen += host.Seen;
            rejected += host.Rejected;
            worst = host.Rejected > 0 && worst.Length == 0 ? $"giro {walk}, {host.Last}" : worst;
            Place(Meadow);
            StandUp();
        }

        GD.Print($"[test-game] scattando a caso: {dashes} dash, {seen} stati, {rejected} rifiutati");
        Expect(dashes > 450 && rejected == 0 && worst.Length == 0, $"scattando a caso: {dashes} dash, {rejected} stati rifiutati su {seen}; {worst}");
    }

    // Il tempo della schivata lo conta la simulazione, coi suoi passi: qui si fa passare a mano.
    private async Task BlowsAreDodgedAtTheStart()
    {
        var health = _player.Combat.Combatant!.Health;
        var flash = _play.PlayerHitFlash;
        Place(Meadow);
        health.Show(health.Max);
        var (hits, dodges) = (flash.Hits, flash.Dodges);
        Dash();
        Step();
        var strikes = _play.PlayerCombat.Attack() is not null;
        _play.DummyHitsPlayer();
        var (safe, isVeiled) = (health.Current, flash.IsVeiled);
        await Seconds(0.4);
        var isClear = !flash.IsVeiled && !flash.IsFlashing;
        Expect(safe == health.Max && isVeiled && isClear && flash.Dodges == dodges + 1 && flash.Hits == hits, $"all'inizio del dash il colpo toglie {health.Max - safe}, il velo si vede {isVeiled} e poi se ne va {isClear}, schivate {flash.Dodges - dodges}, colpi {flash.Hits - hits}");
        Expect(!strikes, "scattando si colpisce");

        Steps(90);
        Dash();
        Step();
        _main.Simulation!.Tick(new SimTick(0, 0.16));
        _play.DummyHitsPlayer();
        Expect(IsDashing && health.Current < health.Max && flash.Hits == hits + 1, $"nel resto del dash ({IsDashing}) il colpo lascia {health.Current}/{health.Max}");
        health.Show(health.Max);
        Steps(90);

        // Durante un colpo si può scattare: il colpo è già dato.
        _main.Simulation.Tick(new SimTick(0, 60));
        var blow = _play.PlayerCombat.Attack();
        Steps(2);
        Dash();
        Step();
        Expect(blow is { IsSuccess: true } && IsDashing, $"durante un colpo ({blow is { IsSuccess: true }}) scatta {IsDashing}");
        Steps(90);
    }

    private void DeathAndPuttingBack()
    {
        var health = _player.Combat.Combatant!.Health;
        Place(Meadow);
        Dash();
        Steps(5);
        health.Lose(health.Max * 2);
        Step();
        var at = _player.GlobalPosition;
        Steps(20);
        var fallen = _player.IsDead && !IsDashing && _player.GlobalPosition.IsEqualApprox(at);
        health.Show(health.Max);
        Steps(70);
        Expect(fallen && !IsDashing, $"morto scattando resta lì: {fallen}; tornato in vita scatta {IsDashing}");

        Place(Meadow);
        Dash();
        Steps(5);
        _player.PutBack(Meadow);
        var isStopped = !IsDashing;
        Steps(10);
        Expect(isStopped && !IsDashing && _player.GlobalPosition.DistanceTo(Meadow) < 0.02f, $"riportato indietro scatta {IsDashing}, in {_player.GlobalPosition - Meadow}");
        Steps(70);

        // E se tiene premuto avanti riparte dal passo, non dalla velocità del dash.
        Dash();
        Steps(5);
        _player.PutBack(Meadow);
        Press("run,move_up");
        Step();
        Release();
        Expect(_player.GlobalPosition.DistanceTo(Meadow) < 0.1f, $"riportato indietro a metà dash, al primo passo va di {_player.GlobalPosition - Meadow}");
        Steps(90);
    }

    // Da ogni parte, sul prato, contro un muro, accanto a uno, verso il passaggio basso e sulle scale: di quanto cambia il passo della
    // camera da un fotogramma all'altro, e se sta nella pietra. Il corpo, quando parte, lo cambia di 400 mm.
    private async Task TheCameraFollowsWithoutJumps()
    {
        var wall = AddSolid(Meadow + new Vector3(0f, 0f, -20f), (new Vector3(0f, 2f, 0f), new Vector3(8f, 4f, 0.3f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var query = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.1f }, CollisionMask = ThirdPersonCamera.CameraLayer };
        var space = _player.GetWorld3D().DirectSpaceState;
        var atTheWall = Meadow + new Vector3(0f, 0f, -20f);
        foreach (var (name, from, heading, keys, most) in new (string, Vector3, float, string, float)[]
        {
            ("sul prato", Meadow + new Vector3(0f, 0f, 10f), 0f, string.Empty, 0.11f),
            ("di corsa", Meadow + new Vector3(0f, 0f, 15f), 0f, "run,move_up", 0.11f),
            ("all'indietro", Meadow, 0f, "move_down", 0.11f),
            ("di lato", Meadow, 0f, "move_right", 0.11f),
            ("contro un muro", atTheWall + new Vector3(0f, 0f, 4f), 0f, string.Empty, 0.2f),
            ("di spalle a un muro", atTheWall + new Vector3(0f, 0f, 3.5f), 180f, "move_down", 0.3f),
            ("lungo un muro", atTheWall + new Vector3(-3f, 0f, 0.8f), -90f, string.Empty, 0.2f),
            ("verso il passaggio basso", Passage + new Vector3(0.2f, 0f, 4f), 0f, string.Empty, 0.2f),
            ("salendo", new Vector3(-11f, 0f, -2.5f), 180f, "run,move_up", 0.25f),
            ("scendendo", new Vector3(-11f, LoftCheck.DeckHeight, 9.5f), 0f, "run,move_up", 0.25f),
        })
        {
            Place(from, heading);
            Show(60);
            Press(keys);
            var (before, velocity, jump, buried, when) = (_camera.GlobalPosition, Vector3.Zero, 0f, 0, 0);
            for (var frame = 0; frame < 90; frame++)
            {
                if (frame == 15)
                {
                    Dash();
                }

                Show(1);
                var moved = _camera.GlobalPosition - before;
                before = _camera.GlobalPosition;
                if (frame > 12 && (moved - velocity).Length() > jump)
                {
                    (jump, when) = ((moved - velocity).Length(), frame);
                }

                velocity = moved;
                query.Transform = new Transform3D(Basis.Identity, _camera.GlobalPosition);
                buried += space.IntersectShape(query, 1).Count > 0 && _camera.GlobalPosition.Y > 0.15f ? 1 : 0;
            }

            Release();
            GD.Print($"[test-game] scattando {name} la camera cambia passo al più di {jump * 1000f:0} mm in un fotogramma, al {when}; nella pietra per {buried}");
            Expect(jump < most && buried == 0, $"scattando {name} la camera scatta di {jump:0.000} m al fotogramma {when}, e sta nella pietra in {buried}");
        }

        _play.RemoveChild(wall);
        wall.Free();
        Place(Meadow);
        Show(80);
    }

    // Ai fotogrammi veri, in tutte le qualità: la posa, le scie che svaniscono, e niente memoria.
    private async Task ItIsSeen()
    {
        var motion = _player.Animator.Motion!;
        var effects = _player.GetNode<RunEffects>("RunEffects");
        var before = GraphicsOptions.Settings;
        var seen = new List<string>();
        foreach (var level in new[] { GraphicsLevel.High, GraphicsLevel.Medium, GraphicsLevel.Low })
        {
            GraphicsOptions.Use(before.Choose(level));
            Place(Meadow, steps: 1);
            await Seconds(0.3);
            Dash();
            var (pose, trails, dust) = (0f, 0, 0);
            for (var time = 0.0; time < 0.35; time += _host.GetProcessDeltaTime())
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                (pose, trails, dust) = (Mathf.Max(pose, motion.DashWeight), Math.Max(trails, effects.DashWind.Count), Math.Max(dust, effects.Dust.Count));
            }

            await Seconds(0.65);
            var left = effects.DashWind.Count;
            seen.Add($"{level}: {trails} scie, {dust} cubetti");
            Expect(pose == 1f && motion.DashWeight == 0f, $"a schermo il dash conta {pose:0.00}, e alla fine {motion.DashWeight:0.00}");
            Expect(trails >= (level == GraphicsLevel.Low ? 5 : 8) && trails <= 24 && dust > 0 && left == 0, $"scattando a {level} ci sono {trails} scie e {dust} cubetti, e dopo un secondo {left}");
            await Seconds(0.4);
        }

        GraphicsOptions.Use(before);
        GD.Print($"[test-game] vento di chi scatta, {string.Join("; ", seen)}");
        Place(Meadow, steps: 1);
        await Seconds(0.2);
        Dash();
        var probe = new AllocationProbe();
        _play.AddChild(probe);
        await probe.Finished;
        probe.Free();
        Expect(probe.Bytes < CameraCheck.MaxFrameBytes * (probe.Frames + probe.Steps), $"scattando {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    // La pedina di un compagno fa lo stesso movimento, con la posa e le scie.
    private async Task TheOthersSeeIt()
    {
        var avatar = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn").Instantiate<PlayerAvatar>();
        avatar.CrouchDrop = 0.35f;
        avatar.Animator.SetSpeeds(_player.Parameters!);
        _play.AddChild(avatar);
        avatar.GlobalPosition = Meadow + new Vector3(3f, 0f, 0f);
        await Seconds(0.2);
        var motion = avatar.Animator.Motion!;
        var wind = avatar.GetNode<RunEffects>("RunEffects").DashWind;
        var dash = _player.Parameters!.Dash;
        var (pose, trails, time) = (0f, 0, 0f);
        avatar.Impulse = ImpulseKind.Dash;
        while (time < dash.Seconds)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var delta = (float)_host.GetProcessDeltaTime();
            avatar.Position += Vector3.Forward * (dash.Distance(time, time + delta) * _player.Parameters.RunSpeed);
            time += delta;
            (pose, trails) = (Mathf.Max(pose, motion.DashWeight), Math.Max(trails, wind.Count));
        }

        avatar.Impulse = ImpulseKind.None;
        await Seconds(0.8);
        Expect(pose == 1f && trails >= 5 && motion.DashWeight == 0f && wind.Count == 0, $"la pedina che scatta conta {pose:0.00}, con {trails} scie, e finita {motion.DashWeight:0.00} con {wind.Count}");
        _play.RemoveChild(avatar);
        avatar.Free();
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void AStepAllocatesNothing()
    {
        Measure();
        var (allocated, dashed) = Measure();
        Expect(allocated == 0 && dashed > 15, $"{dashed} passi di dash allocano {allocated} byte");

        (long Bytes, int Dashed) Measure()
        {
            Place(Meadow);
            Press("run,move_up");
            Steps(20);
            Dash();
            var dashed = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < 40; step++)
            {
                _player._PhysicsProcess(Frame);
                dashed += IsDashing ? 1 : 0;
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Release();
            Steps(70);
            return (bytes, dashed);
        }
    }

    private StaticBody3D AddSolid(Vector3 at, params (Vector3 At, Vector3 Size)[] boxes)
    {
        var body = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = at };
        foreach (var box in boxes)
        {
            body.AddChild(new CollisionShape3D { Position = box.At, Shape = new BoxShape3D { Size = box.Size } });
        }

        _play.AddChild(body);
        return body;
    }

    private LoftCheck.HostView View() => new(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow, _player.Jumps);

    private void StepAndSee(LoftCheck.HostView host, ref int step, int count)
    {
        for (var one = 0; one < count; one++)
        {
            Step();
            host.See(_player.GlobalPosition, ++step, _player.Rotation.Y, _player.IsLow, _player.Impulse, _player.IsAirborne, _player.Jumps);
        }
    }

    private void Accepted(LoftCheck.HostView host, string how) => Expect(host.Rejected == 0, $"{how} l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");

    private void Dash() => Tap("dash");

    private void Jump() => Tap("jump");

    private void Crouch() => Tap("crouch");

    private void Tap(string action)
    {
        _host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = true });
        _host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    // Comunque fosse, all'aperto e fermo, con l'attesa finita.
    private void StandUp()
    {
        Steps(80);
        if (_player.IsLow)
        {
            Crouch();
            Steps(5);
        }

        Expect(!_player.IsLow, $"in {_player.GlobalPosition} non ci si rialza");
    }

    private void Place(Vector3 at, float heading = 0f, int steps = 15)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(Mathf.DegToRad(heading), 0f);
        Steps(steps);
    }

    private void Step()
    {
        _player._PhysicsProcess(Frame);
        _camera._PhysicsProcess(Frame);
    }

    private void Steps(int count)
    {
        for (var step = 0; step < count; step++)
        {
            Step();
        }
    }

    private void Show(int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            Step();
            _camera._Process(Frame);
        }
    }

    private static void Press(string actions)
    {
        foreach (var action in actions.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionPress(action);
        }
    }

    private static void Release()
    {
        foreach (var action in Keys)
        {
            Input.ActionRelease(action);
        }
    }

    private static bool Near(float value, float expected, float within) => Mathf.Abs(value - expected) < within;

    private void Expect(bool condition, string failure)
    {
        if (!condition && _failures.Count < 40)
        {
            _failures.Add($"dash: {failure}");
        }
    }

    private async Task Seconds(double seconds) => await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
