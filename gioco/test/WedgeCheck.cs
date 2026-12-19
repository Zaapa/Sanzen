using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Levels;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-118 e SNZ-113, nei luoghi veri: da nessuna parte si resta incastrati e l'ospite non respinge chi gioca onesto, ma chi bara sì. Prima i
/// posti in cui è successo, poi gli spigoli e i giri a caso con semi fissi, camminando, saltando, scattando e scivolando. <b>Incastrato</b> è
/// chi, provando in sedici direzioni, non si scosta di 30 cm né camminando, né saltando, né scattando. In <c>test-game</c> ce n'è una parte
/// breve; quella intera la fa <c>strumenti/test-incastri</c>. Passi della fisica dati a mano, come in <see cref="LoftCheck"/>, di cui usa l'ospite.
/// </summary>
public sealed class WedgeCheck
{
    /// <summary>Quanto si prova: una corsa ogni <paramref name="Every"/> nei posti, e per ogni seme gli spigoli e i giri di ogni luogo;
    /// e solo ciò che nel nome ha <paramref name="Only"/>; la città (SNZ-363) solo con <paramref name="Town"/>, perché è grande.</summary>
    public sealed record Size(int Every, int Corners, int Walks, IReadOnlyList<int> Seeds, string Only = "", bool Town = true);

    // La prova breve dello smoke lascia la città a strumenti/test-incastri: aprirla e provarla supera il tetto dello smoke.
    public static readonly Size Short = new(Every: 240, Corners: 30, Walks: 3, [118], Town: false);

    private const double Frame = 1.0 / 60;
    private const int DashRest = 70;

    // Chi bara si vede entro questo tempo, in secondi: è quanto dura un salto, e ciò che l'ospite concede a chi cade.
    private const float CheatSeconds = 1.5f;
    private static readonly string[] Keys = ["run", "move_up", "move_down", "move_left", "move_right", "crouch", "jump"];

    // Dove ci si è incastrati, o l'ospite ha respinto: il luogo, il punto, e il rettangolo da cui si parte.
    private static readonly (string Name, string Level, Vector2 Spot, Rect2 From)[] Spots =
    [
        ("muro e cassa", StyleSamples.SquareLevel, new(12.9f, 7.4f), new(10.5f, 7.6f, 2f, 1.6f)),
        ("scaffale e armadio", StyleSamples.SquareLevel, new(44.4f, 33.95f), new(43.4f, 31f, 3.6f, 2f)),
        ("muro e banco, di fronte", StyleSamples.SquareLevel, new(41.7f, 5.4f), new(41.5f, 6.8f, 3f, 1.2f)),
        ("muro e banco, di fianco", StyleSamples.SquareLevel, new(51.6f, 6.5f), new(48.6f, 4.5f, 6f, 4f)),
        ("muro vicino alla cassa", StyleSamples.SquareLevel, new(15.7f, 6.2f), new(13.7f, 4.2f, 5f, 4f)),
        ("muro basso e tenda", StyleSamples.CampLevel, new(21.65f, 3.58f), new(20f, 1.5f, 1.3f, 1.8f)),
    ];

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures;
    private readonly PhysicsShapeQueryParameters3D _body;
    private List<LevelPlace> _places = [];
    private Vector3 _refusedAt;
    private int _tries;
    private LevelPlace? _zone;

    // La sala del boss del primo dungeon (SNZ-40, SNZ-353).
    private const string Town = "citta";
    private const string ThroneRoom = "cr_trono_dei_lumi";

    // SNZ-363: le vie della città, provate una per una (strumenti/test-incastri, la parte «vie-citta»).
    private const string TownWays = "vie di citta";

    // I percorsi della città (SNZ-363): dal mercato al molo, giù per la scala a zigzag sul contrafforte, e dal mercato alle porte
    // della gilda, della biblioteca, della taverna e dell'alchimista; i punti da raggiungere camminando, uno dopo l'altro (x, quota dei piedi, z),
    // come li scrive prova/genera_citta_babilonese_livello.py.
    private static readonly (string Name, Vector3[] Points)[] TownPaths =
    [
        ("percorso al molo", [
            new(57.5f, 16f, 89.5f), new(57.5f, 16f, 92f), new(69.5f, 12f, 92f), new(69.5f, 12f, 95.5f), new(57.5f, 8f, 95.5f),
            new(57.5f, 8f, 98.5f), new(69.5f, 4f, 98.5f), new(69.5f, 4f, 101.5f), new(57.5f, 0f, 101.5f), new(57.5f, 0f, 106f),
            new(75.5f, 0f, 106.5f), new(79f, 0f, 107.5f), new(83.5f, 0f, 109f), new(83.5f, 0f, 112f),
        ]),
        ("percorso alla gilda", [
            new(44.5f, 16f, 82.5f), new(33.5f, 16f, 82.5f), new(33.5f, 16f, 88.5f), new(22.5f, 20f, 88.5f), new(22.5f, 20f, 85.5f),
            new(22.5f, 20f, 72f), new(18.5f, 20f, 72f),
        ]),
        ("percorso alla biblioteca", [
            new(62.5f, 16f, 78.5f), new(75f, 16f, 78.5f), new(75f, 16f, 86.5f), new(72.5f, 16f, 88.5f), new(83.5f, 20f, 88.5f),
            new(83.5f, 20f, 85.5f), new(77.5f, 20f, 85.5f), new(77.5f, 20f, 67.5f), new(86.5f, 20f, 67.5f),
        ]),
        ("percorso alla taverna", [
            new(46.5f, 16f, 84.5f), new(46.5f, 16f, 83f), new(46.5f, 23f, 67f), new(49.5f, 23f, 64f), new(49.5f, 23f, 56f), new(47.6f, 23f, 56f),
        ]),
        ("percorso all'alchimista", [
            new(46.5f, 16f, 84.5f), new(46.5f, 16f, 83f), new(46.5f, 23f, 67f), new(49.5f, 23f, 64f), new(49.5f, 23f, 55.5f), new(56.6f, 23f, 55.5f),
        ]),
    ];

    private WedgeCheck(Node host, TestPlay play, List<string> failures)
    {
        (_host, _play, _player, _camera, _failures) = (host, play, play.Player, play.Camera, failures);
        // Il posto per il corpo guarda tutto ciò che il personaggio urta (PlayerController.SolidMask), anche ciò che ferma solo la camera:
        // un pavimento in quota (bab_terrazza, SNZ-363) ferma la camera e non chi cammina, e dentro la sua lastra non si parte.
        _body = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.42f, Height = 1.7f }, CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer | LevelPlace.GuardsLayer, Exclude = [_player.GetRid()] };
    }

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene, Size size)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["incastri: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart, debugCommands: true);
            var check = new WedgeCheck(host, (TestPlay)main.World.GetChild(0), failures);
            var samples = check._play.GetNode<StyleSamples>("StyleSamples");
            foreach (var isDungeon in new[] { false, true })
            {
                samples.Go(isDungeon);
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
                check._places = [.. samples.Shown!.GetChildren().OfType<LevelPlace>()];
                if (!isDungeon)
                {
                    check.TheOneOfTheReview();
                    check.NobodyFloatsAgainstAWall();
                    foreach (var (name, level, spot, from) in Spots.Where(spot => Includes(spot.Name)))
                    {
                        check.ThePlaceIsLeft(name, check._places.Single(place => place.Plan.Level.Name == level), spot, from, size.Every);
                    }
                }

                foreach (var place in check._places)
                {
                    foreach (var seed in size.Seeds)
                    {
                        if (Includes($"spigoli di {place.Plan.Level.Name}"))
                        {
                            check.EveryCornerIsLeft(place, seed, size.Corners);
                        }

                        if (Includes($"giri a caso in {place.Plan.Level.Name}"))
                        {
                            check.WhateverHappens(place, seed, size.Walks);
                        }
                    }
                }
            }

            if (Includes("spigoli di campo_base") || Includes("giri a caso in campo_base"))
            {
                var places = check._play.Places!;
                var begin = places.Map.Start!.Value;
                var there = places.Map.PointOf(begin.Place, begin.At);
                check._player.PutBack(new Vector3(there.X, there.Y, there.Z));
                places.Follow();
                for (var wait = 0; wait < 5; wait++)
                {
                    await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
                }

                var camp = places.Level!;
                check._zone = camp;
                foreach (var seed in size.Seeds)
                {
                    if (Includes("spigoli di campo_base"))
                    {
                        check.EveryCornerIsLeft(camp, seed, size.Corners);
                    }

                    if (Includes("giri a caso in campo_base"))
                    {
                        check.WhateverHappens(camp, seed, size.Walks);
                    }
                }
            }

            // SNZ-40: la sala del trono del Re dei Lumi (SNZ-353), aperta da sola come un luogo da provare: 48 × 52 m di arena, il trono e le rientranze.
            // SNZ-363: allo stesso modo la città babilonese, 96 × 138 m a sei quote, coi ponti, le scalinate e le botteghe.
            foreach (var trialPlace in size.Town ? new[] { ThroneRoom, Town } : [ThroneRoom])
            {
                if (Includes($"spigoli di {trialPlace}") || Includes($"giri a caso in {trialPlace}") || (trialPlace == Town && Includes(TownWays)))
                {
                    var trial = check._play.GetNode<LevelTrial>("LevelTrial");
                    trial.Go(trialPlace);
                    for (var wait = 0; wait < 600 && trial.Level?.Plan.Level.Name != trialPlace; wait++)
                    {
                        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
                    }

                    if (trial.Level is not { } opened || opened.Plan.Level.Name != trialPlace)
                    {
                        failures.Add($"incastri: {trialPlace} non si apre");
                    }
                    else
                    {
                        check._zone = opened;
                        foreach (var seed in size.Seeds)
                        {
                            if (Includes($"spigoli di {trialPlace}"))
                            {
                                check.EveryCornerIsLeft(opened, seed, size.Corners);
                            }

                            if (Includes($"giri a caso in {trialPlace}"))
                            {
                                check.WhateverHappens(opened, seed, size.Walks);
                            }
                        }

                        if (trialPlace == Town && Includes(TownWays))
                        {
                            check.TheBridgesAreCrossed(opened);
                            check.TheLowWallsAreJumped(opened);
                            check.TheDockIsReached(opened);
                        }
                    }
                }
            }

            samples.Go(false);
            LoftCheck.Close(host, main);
            // Le sole vie della città (SNZ-363) sono poche corse lunghe: ponti, muretti e percorsi; da sole ne bastano 40.
            var onlyWays = Includes(TownWays) && !Includes($"spigoli di {Town}") && !Includes($"giri a caso in {Town}");
            if (check._tries < (onlyWays ? 40 : 100))
            {
                failures.Add($"incastri: solo {check._tries} prove");
            }

            return failures;

            bool Includes(string name) => name.Contains(size.Only, StringComparison.Ordinal);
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

    // La corsa della review: fra lo scaffale e l'armadio, saltando al passo 3, ci si fermava in (44.399, 0.0008, 33.954).
    private void TheOneOfTheReview()
    {
        var place = _places.Single(place => place.Plan.Level.Name == StyleSamples.SquareLevel);
        var tally = new Tally();
        Try(place, new Vector3(44.84f, 0f, 31f), 171.51677f, new Run("run,move_up", JumpAt: 3), tally);
        Report("la corsa della review", tally, mayNeedAJump: false);
    }

    // Chi bara sta di qualche centimetro dentro un muro, o dentro una scatola che non si vede: non è un pavimento, a nessuna quota. Lì non si
    // resta sospesi, non si sale saltando dal niente e non si passeggia per aria (SNZ-118). Gli onesti li provano le altre corse, con lo stesso ospite.
    private void NobodyFloatsAgainstAWall()
    {
        var place = _places.Single(place => place.Plan.Level.Name == StyleSamples.SquareLevel);
        var walls = place.Plan.Boxes.Where(box => box.Walk && box.Y0 < 0.1f && box.Y1 > 3f);
        var guards = place.Plan.Guards.Where(box => box.Y1 - box.Y0 > 3f);
        foreach (var (what, boxes, above) in new[] { ("un muro", walls, 0f), ("una scatola invisibile", guards, 0.5f) })
        {
            var faces = boxes.SelectMany(box => FacesOf(place, box, above)).Take(12).ToList();
            foreach (var cheat in new[] { "resta sospeso", "sale di salto in salto", "cammina per aria" })
            {
                var (tries, passed, note) = (0, 0, string.Empty);
                foreach (var (face, outward) in faces)
                {
                    foreach (var deep in new[] { 0.03f, 0.06f, 0.15f })
                    {
                        var (seconds, height, host) = Cheat(cheat, face, outward, deep);
                        tries++;
                        if (host.Rejected == 0 || seconds > CheatSeconds)
                        {
                            passed++;
                            note = note.Length > 0 ? note : $"in {face - place.GlobalPosition}, dentro di {deep} m, per {seconds:0.0} s fino a {height:0.0} m da dove è partito; {host.Last}";
                        }
                    }
                }

                GD.Print($"[incastri] chi bara contro {what} {cheat}: {tries} prove, {passed} accettate");
                if (passed > 0 || faces.Count < 3)
                {
                    _failures.Add($"incastri: chi bara contro {what} {cheat} {passed} volte su {tries}, {note}");
                }
            }
        }
    }

    // Le facce larghe abbastanza e con posto davanti: il punto in mezzo, di tanto sopra la base, e da che parte si sta.
    private IEnumerable<(Vector3 Face, Vector3 Outward)> FacesOf(LevelPlace place, LevelBox box, float above)
    {
        var middle = place.GlobalPosition + new Vector3((box.X0 + box.X1) / 2f, Mathf.Max(box.Y0, 0f) + above, (box.Z0 + box.Z1) / 2f);
        var half = new Vector3(box.X1 - box.X0, 0f, box.Z1 - box.Z0) / 2f;
        return new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back }
            .Where(outward => (outward.X != 0f ? half.Z : half.X) > 0.75f)
            .Select(outward => (Face: middle + (half * outward), Outward: outward))
            .Where(face => HasRoom(face.Face + (face.Outward * 0.46f)));
    }

    // Sei secondi di messaggi falsi, finché l'ospite non ne respinge uno: dopo quanto, e fin dove si era saliti.
    private (float Seconds, float Height, LoftCheck.HostView Host) Cheat(string how, Vector3 face, Vector3 outward, float deep)
    {
        const float tick = 2f * (float)Frame;
        var movement = _player.Parameters!;
        var (free, at) = (face + (outward * 0.46f), face + (outward * (BodySpace.BodyRadius - deep)));
        var along = new Vector3(outward.Z, 0f, outward.X);
        var host = new LoftCheck.HostView(_play, movement, free);
        host.See(free.Lerp(at, 0.5f), 2);
        host.See(at, 4);
        var leap = Mathf.Sqrt(2f * movement.Gravity * movement.Jump.Height) * 0.98f;
        var (step, height, speed, jumps, walked) = (4, 0f, leap, (byte)1, 0f);
        while (step < 364 && host.Rejected == 0)
        {
            if (speed <= 0f && how == "sale di salto in salto")
            {
                (speed, jumps) = (leap, (byte)(jumps + 1));
            }

            if (speed > 0f)
            {
                height += (speed * tick) - (movement.Gravity * tick * tick / 2f);
                speed -= movement.Gravity * tick;
            }
            else if (how == "cammina per aria")
            {
                walked += movement.MoveSpeed * 0.5f * tick;
            }

            step += 2;
            host.See(at + (Vector3.Up * height) + (along * Mathf.PingPong(walked, 0.5f)), step, 0f, true, ImpulseKind.None, speed > 0f, jumps);
        }

        return ((step - 4) * (float)Frame, height, host);
    }

    // Da tutto intorno verso il punto, al passo e di corsa, con un salto, uno scatto o tutti e due a ogni momento.
    private void ThePlaceIsLeft(string name, LevelPlace place, Vector2 spot, Rect2 area, int every)
    {
        foreach (var keys in new[] { "move_up", "run,move_up" })
        {
            foreach (var (how, jumps, dashes) in new[] { ("senza", false, false), ("saltando", true, false), ("scattando", false, true), ("saltando e scattando", true, true) })
            {
                var (tally, number) = (new Tally(), 0);
                for (var cell = 0; cell < 24; cell++)
                {
                    var from = area.Position + new Vector2(area.Size.X * (cell % 6) / 5f, area.Size.Y * (cell / 6) / 3f);
                    for (var aim = -3; aim <= 3; aim++)
                    {
                        var way = spot - from;
                        way += way.Orthogonal().Normalized() * aim * 0.1f;
                        for (var at = 0; at <= (jumps || dashes ? 30 : 0); at += 3)
                        {
                            if (number++ % (jumps || dashes ? every : Math.Min(every, 40)) == 0)
                            {
                                Try(place, new Vector3(from.X, 0f, from.Y), HeadingOf(way), new Run(keys, jumps ? at : -1, !dashes ? -1 : jumps ? at + 12 : at), tally);
                            }
                        }
                    }
                }

                Report($"{name}, {(keys == "move_up" ? "al passo" : "di corsa")}, {how}", tally, mayNeedAJump: false);
            }
        }

        // Nel punto, tenendo giù i tasti per cinque secondi: chi trema sospeso l'ospite lo respinge.
        var hung = new Tally();
        for (var cell = 0; cell < 24; cell++)
        {
            for (var at = 0; at <= 30; at += 3)
            {
                var from = area.Position + new Vector2(area.Size.X * (cell % 6) / 5f, area.Size.Y * (cell / 6) / 3f);
                if ((cell * 11 + (at / 3)) % every == 0)
                {
                    Try(place, new Vector3(from.X, 0f, from.Y), HeadingOf(spot - from), new Run("run,move_up", at, Steps: 300), hung);
                }
            }
        }

        Report($"{name}, cinque secondi coi tasti giù", hung, mayNeedAJump: false);
    }

    // Contro gli spigoli di mobili e muri, presi a caso.
    private void EveryCornerIsLeft(LevelPlace place, int seed, int count)
    {
        var (random, plan, tally) = (new Random(seed), place.Plan, new Tally());
        var boxes = plan.Boxes.Where(box => box.Walk).ToList();
        for (var guard = 0; tally.Tries < count && guard < count * 50; guard++)
        {
            var box = boxes[random.Next(boxes.Count)];
            var corner = new Vector3(random.Next(2) == 0 ? box.X0 : box.X1, box.Y0 > 2f && box.Y0 % 1f == 0f ? box.Y0 : 0f, random.Next(2) == 0 ? box.Z0 : box.Z1);
            var from = corner + (new Vector3(1f, 0f, 0f).Rotated(Vector3.Up, random.NextSingle() * Mathf.Tau) * (0.6f + (random.NextSingle() * 2.2f)));
            var aim = new Vector2(corner.X - from.X + random.NextSingle() - 0.5f, corner.Z - from.Z + random.NextSingle() - 0.5f);
            var keys = (random.Next(4) == 0 ? "move_up" : "run,move_up") + (random.Next(5) == 0 ? random.Next(2) == 0 ? ",move_left" : ",move_right" : string.Empty);
            var run = new Run(keys, random.Next(4) > 0 ? random.Next(30) : -1, random.Next(2) == 0 ? random.Next(45) : -1, random.Next(5) == 0 ? 15 + random.Next(15) : -1);
            if (from.X > 0.5f && from.Z > 0.5f && from.X < plan.Level.Width - 0.5f && from.Z < plan.Level.Depth - 0.5f && IsFree(place.GlobalPosition + from))
            {
                Try(place, from, HeadingOf(aim), run, tally);
            }
        }

        Report($"spigoli di {plan.Level.Name}, seme {seed}", tally, mayNeedAJump: true);
    }

    // Giri lunghi a caso, che cominciano dove un altro è passato.
    private void WhateverHappens(LevelPlace place, int seed, int walks)
    {
        var (random, corner, tally) = (new Random(seed), place.GlobalPosition, new Tally());
        var start = place.Plan.Start is { } point ? corner + new Vector3(point.X, point.Y, point.Z) : corner + new Vector3(28f, 0f, 30f);
        var reached = new List<Vector3> { start };
        if (_zone is not null)
        {
            reached.AddRange(place.Plan.Markers.Select(marker => corner + new Vector3(marker.X + 0.5f, 0.02f, marker.Z + 0.5f)).Where(HasRoom));
        }

        for (var walk = 0; walk < walks; walk++)
        {
            Place(reached[random.Next(4) == 0 ? 0 : random.Next(reached.Count)], 0f, 15);
            var (host, step) = (View(), 0);
            var stops = new List<Vector3>();
            for (var change = 0; change < 40; change++)
            {
                Release();
                _camera.SetLook(random.NextSingle() * Mathf.Tau, 0f);
                Press($"{(random.Next(4) > 0 ? "run" : string.Empty)},{(random.Next(5) > 0 ? "move_up" : Keys[random.Next(1, 5)])}");
                var (jumpAt, dashAt, crouchAt, steps) = (random.Next(4) > 0 ? random.Next(12) : -1, random.Next(5) > 0 ? random.Next(45) : -1, random.Next(8) == 0 ? random.Next(30) : -1, 25 + random.Next(35));
                for (var held = 0; held < steps; held++)
                {
                    Act(new Run(string.Empty, jumpAt, dashAt, crouchAt), held);
                    StepAndSee(host, ref step);
                }

                if (_player.IsOnFloor() && !_player.IsAirborne && !_player.IsLow)
                {
                    stops.Add(_player.GlobalPosition);
                }
            }

            Release();
            if (Judge(place, host, step, $"giro {walk}", tally))
            {
                reached.AddRange(stops);
            }
        }

        Report($"giri a caso in {place.Plan.Level.Name}, seme {seed}", tally, mayNeedAJump: true);
    }

    /// <summary>Una corsa: i tasti tenuti giù, e a che passo si salta, si scatta e ci si abbassa (−1: mai).</summary>
    // Su ogni ponte si passa, nei due versi, camminando nel mezzo fra i parapetti: il piano è alla quota delle terrazze.
    private void TheBridgesAreCrossed(LevelPlace place)
    {
        var (tries, stuck) = (0, new List<string>());
        foreach (var bridge in place.Plan.Pieces.Where(piece => piece.Piece.Id.Value is "bab_ponte" or "bab_ponte_largo" && piece.Degrees == 0f))
        {
            var (deck, lane) = (bridge.Y + 3f, bridge.Z + (bridge.Piece.Id.Value == "bab_ponte_largo" ? 1.5f : 0.5f));
            foreach (var (from, to) in new[] { (bridge.X - 1.5f, bridge.X + 5.5f), (bridge.X + 5.5f, bridge.X - 1.5f) })
            {
                tries++;
                Place(place.GlobalPosition + new Vector3(from, deck, lane), HeadingOf(new Vector2(to - from, 0f)), 2);
                Press("run,move_up");
                for (var step = 0; step < 240 && Mathf.Abs(_player.GlobalPosition.X - place.GlobalPosition.X - to) > 0.3f; step++)
                {
                    Step();
                }

                Release();
                var at = _player.GlobalPosition - place.GlobalPosition;
                if (Mathf.Abs(at.X - to) > 0.6f || Mathf.Abs(at.Y - deck) > 0.3f)
                {
                    stuck.Add($"il ponte in {bridge.X} {bridge.Y} {bridge.Z}, da x {from} a {to}: fermo in {at}{Near(place, _player.GlobalPosition)}");
                }
            }
        }

        _tries += tries;
        Ways("ponti", tries, stuck);
    }

    // Un muretto basso (il bordo di una terrazza sopra un salto corto, o del ruscello) si salta di corsa: dal lato alto si finisce
    // dall'altra parte. I muretti sono i bab_muretto di SNZ-382, nel mezzo della cella del bordo; se ne prova uno ogni tanto, per stare nel tempo.
    private void TheLowWallsAreJumped(LevelPlace place)
    {
        var (tries, stuck, space) = (0, new List<string>(), _player.GetWorld3D().DirectSpaceState);
        var walls = place.Plan.Pieces.Where(piece => piece.Piece.Id.Value == "bab_muretto").ToList();
        var every = Math.Max(1, walls.Count / 320);
        foreach (var wall in walls.Where((_, index) => index % every == 0))
        {
            var across = Mathf.IsZeroApprox(wall.Degrees % 180f) ? new Vector3(0f, 0f, 1f) : new Vector3(1f, 0f, 0f);
            var middle = place.GlobalPosition + new Vector3(wall.X, wall.Y, wall.Z);
            var sides = new[] { 1f, -1f }.Select(side => (Side: side, Floor: FloorAt(middle + (across * side * 1.2f))))
                .Where(found => found.Floor is not null).OrderByDescending(found => found.Floor!.Value.Y).ToList();
            if (sides.Count == 0)
            {
                continue;
            }

            var (high, feet) = (sides[0].Side, sides[0].Floor!.Value);
            // Di là si arriva oltre il bordo della cella (il muretto ne sta nel mezzo): 1,7 m dal suo asse, 1,2 dal bordo.
            var beyond = middle - (across * high * 1.7f);
            if (!HasRoom(feet) || !HasRoom(new Vector3(beyond.X, feet.Y + 0.2f, beyond.Z)) || Furnished(beyond - place.GlobalPosition, wall.Y))
            {
                continue;
            }

            tries++;
            Place(feet, HeadingOf(new Vector2(-across.X * high, -across.Z * high)), 2);
            Press("run,move_up");
            for (var step = 0; step < 50; step++)
            {
                if (step == 3)
                {
                    Tap("jump");
                }

                Step();
            }

            Release();
            var past = (_player.GlobalPosition - middle).Dot(across) * -high;
            if (past < 0.5f)
            {
                stuck.Add($"il muretto in {wall.X} {wall.Y} {wall.Z}: da {feet - place.GlobalPosition} si resta di qua ({past:0.00} m oltre)");
            }
        }

        _tries += tries;
        Ways("muretti saltati", tries, stuck);

        // Di là c'è un arredo che ferma (le rastrelliere del dojo contro la terrazza): lì si salta sopra al muretto, non oltre.
        bool Furnished(Vector3 landing, float top) => place.Plan.Pieces.Any(piece => piece.Piece.BlocksWalk && piece.Piece.Id.Value is not ("bab_muretto" or "bab_muretto_angolo")
            && piece.Y < top && Mathf.Abs(piece.X - landing.X) < 1.5f && Mathf.Abs(piece.Z - landing.Z) < 1.5f);

        Vector3? FloorAt(Vector3 start)
        {
            using var down = PhysicsRayQueryParameters3D.Create(start + (Vector3.Up * 1.5f), start + (Vector3.Down * 8f), ThirdPersonCamera.CameraLayer | ThirdPersonCamera.BodiesLayer);
            var hit = space.IntersectRay(down);
            return hit.Count == 0 ? null : new Vector3(start.X, ((Vector3)hit["position"]).Y, start.Z);
        }
    }

    // Dalla piazza al molo a piedi: ogni punto del percorso si raggiunge dal precedente, senza cadere e senza incastrarsi.
    private void TheDockIsReached(LevelPlace place)
    {
        foreach (var (name, points) in TownPaths)
        {
            var stuck = new List<string>();
            Place(place.GlobalPosition + points[0], 0f, 2);
            for (var leg = 1; leg < points.Length && stuck.Count == 0; leg++)
            {
                var target = place.GlobalPosition + points[leg];
                var step = 0;
                for (; step < 600 && new Vector2(_player.GlobalPosition.X - target.X, _player.GlobalPosition.Z - target.Z).Length() > 0.35f; step++)
                {
                    var way = new Vector2(target.X - _player.GlobalPosition.X, target.Z - _player.GlobalPosition.Z);
                    _player.Rotation = new Vector3(0f, Mathf.DegToRad(HeadingOf(way)), 0f);
                    _camera.SetLook(_player.Rotation.Y, 0f);
                    Input.ActionPress("move_up");
                    Step();
                }

                Release();
                if (step >= 600 || _player.GlobalPosition.Y < target.Y - 0.6f)
                {
                    stuck.Add($"verso il punto {leg} ({points[leg]}) fermo in {_player.GlobalPosition - place.GlobalPosition}{Near(place, _player.GlobalPosition)}");
                }
            }

            _tries += points.Length;
            Ways(name, points.Length - 1, stuck);
        }
    }

    private void Ways(string what, int tries, List<string> stuck)
    {
        GD.Print($"[incastri] {TownWays}, {what}: {tries} prove, {stuck.Count} fermi");
        foreach (var note in stuck.Take(6))
        {
            GD.Print($"[incastri]   {note}");
        }

        if (tries == 0 || stuck.Count > 0)
        {
            _failures.Add($"incastri, {TownWays}, {what}: {stuck.Count} fermi su {tries}; {stuck.FirstOrDefault() ?? "nessuna prova"}");
        }
    }

    private sealed record Run(string Keys, int JumpAt = -1, int DashAt = -1, int CrouchAt = -1, int Steps = 110);

    private sealed class Tally
    {
        public int Tries { get; set; }

        /// <summary>Non si esce camminando.</summary>
        public int Walking { get; set; }

        /// <summary>Né saltando, né scattando.</summary>
        public int Forever { get; set; }

        public int Refused { get; set; }

        public List<string> Notes { get; } = [];
    }

    private void Try(LevelPlace place, Vector3 from, float heading, Run run, Tally tally)
    {
        Place(place.GlobalPosition + from, heading, 2);
        if ((_player.GlobalPosition - place.GlobalPosition - from).Length() > 0.02f)
        {
            return; // lì c'è già qualcosa
        }

        var (host, step) = (View(), 0);
        Press(run.Keys);
        for (var at = 0; at < run.Steps; at++)
        {
            Act(run, at);
            StepAndSee(host, ref step);
        }

        Release();
        Judge(place, host, step, $"da {from} verso {heading:0.0}, {run}", tally);
    }

    private void Act(Run run, int at)
    {
        foreach (var (when, action) in new[] { (run.JumpAt, "jump"), (run.DashAt, "dash"), (run.CrouchAt, "crouch") })
        {
            if (when == at)
            {
                Tap(action);
            }
        }
    }

    // Vero se da lì si va via camminando, e l'ospite non ha respinto niente.
    private bool Judge(LevelPlace place, LoftCheck.HostView host, int step, string run, Tally tally)
    {
        for (var still = 0; still < 40; still++)
        {
            StepAndSee(host, ref step);
        }

        tally.Tries++;
        var at = _player.GlobalPosition;
        if (host.Rejected > 0)
        {
            tally.Refused++;
            tally.Notes.Add($"respinto {run}: nel luogo {_refusedAt - place.GlobalPosition}, {host.Last}; vicino {Near(place, _refusedAt)}");
        }

        var how = $"in {at - place.GlobalPosition}, per aria {_player.IsAirborne}, basso {_player.IsLow}, {run}; vicino {Near(place, at)}";
        if (GetsAway(null))
        {
            return host.Rejected == 0;
        }

        tally.Walking++;
        if (GetsAway("jump") || GetsAway("dash"))
        {
            tally.Notes.Add($"solo saltando o scattando {how}");
            return false;
        }

        tally.Forever++;
        tally.Notes.Insert(0, $"INCASTRATO {how}");
        return false;
    }

    // Ciò che ferma i corpi lì accanto, nelle misure del luogo: x, z e quota.
    private static string Near(LevelPlace place, Vector3 at)
    {
        const float reach = 0.5f;
        var local = at - place.GlobalPosition;
        return string.Join(" ", place.Plan.Boxes.Concat(place.Plan.Guards).Where(box => box.Walk && box.X0 < local.X + reach && box.X1 > local.X - reach && box.Z0 < local.Z + reach && box.Z1 > local.Z - reach && box.Y0 < local.Y + 1.8f && box.Y1 > local.Y - reach)
            .Select(box => $"[{box.X0:0.##}..{box.X1:0.##} {box.Z0:0.##}..{box.Z1:0.##} alto {box.Y0:0.##}..{box.Y1:0.##}]"));
    }

    private bool GetsAway(string? action)
    {
        var at = _player.GlobalPosition;
        for (var way = 0; way < 16; way++)
        {
            _camera.SetLook(way * Mathf.Pi / 8f, 0f);
            if (action == "dash")
            {
                Steps(DashRest);
            }

            Press(way % 2 == 0 ? "run,move_up" : "move_up");
            if (action is not null)
            {
                Tap(action);
            }

            Steps(action is null ? 30 : 50);
            Release();
            if (_player.GlobalPosition.DistanceTo(at) > 0.3f && !(action is not null && _player.IsAirborne))
            {
                return true;
            }
        }

        return false;
    }

    // In mezzo a cose basse si può cadere: a caso si può dover saltare per uscirne. Nei posti da cui si esce a piedi, no.
    private void Report(string what, Tally tally, bool mayNeedAJump)
    {
        _tries += tally.Tries;
        GD.Print($"[incastri] {what}: {tally.Tries} prove, {tally.Forever} incastrati, {tally.Walking} non escono camminando, {tally.Refused} respinte");
        foreach (var note in tally.Notes.Take(6))
        {
            GD.Print($"[incastri]   {note}");
        }

        if (tally.Forever > 0 || tally.Refused > 0 || (tally.Walking > 0 && !mayNeedAJump))
        {
            _failures.Add($"incastri, {what}: {tally.Forever} incastrati, {tally.Walking} non escono camminando, {tally.Refused} respinte dall'ospite su {tally.Tries}; {tally.Notes.FirstOrDefault()}");
        }
    }

    private bool IsFree(Vector3 feet)
    {
        using var down = PhysicsRayQueryParameters3D.Create(feet + (Vector3.Up * 0.5f), feet + (Vector3.Down * 0.1f), ThirdPersonCamera.CameraLayer);
        return HasRoom(feet) && _player.GetWorld3D().DirectSpaceState.IntersectRay(down).Count > 0;
    }

    private bool HasRoom(Vector3 feet)
    {
        _body.Transform = new Transform3D(Basis.Identity, feet + (Vector3.Up * 0.95f));
        return _player.GetWorld3D().DirectSpaceState.IntersectShape(_body, 1).Count == 0;
    }

    private static float HeadingOf(Vector2 way) => Mathf.RadToDeg(Mathf.Atan2(-way.X, -way.Y));

    private LoftCheck.HostView View() => new(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow, _player.Jumps);

    private void StepAndSee(LoftCheck.HostView host, ref int step)
    {
        Step();
        var refused = host.Rejected;
        host.See(_player.GlobalPosition, ++step, _player.Rotation.Y, _player.IsLow, _player.Impulse, _player.IsAirborne, _player.Jumps);
        _refusedAt = refused == 0 && host.Rejected > 0 ? _player.GlobalPosition : _refusedAt;
    }

    private void Tap(string action)
    {
        _host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = true });
        _host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    private void Place(Vector3 at, float heading, int steps)
    {
        _player.PutBack(at);
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(_player.Rotation.Y, 0f);
        Steps(steps);
        for (var tries = 0; _player.IsLow && tries < 3; tries++)
        {
            Tap("crouch");
            Steps(3);
            _player.PutBack(at);
            Steps(1);
        }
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

    private static void Press(string keys)
    {
        foreach (var key in keys.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionPress(key);
        }
    }

    private static void Release()
    {
        foreach (var key in Keys)
        {
            Input.ActionRelease(key);
        }
    }
}
