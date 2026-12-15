using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-110, nella scena di prova con la scala e il soppalco (test_loft.tscn): sul piano si cammina proprio come
/// prima, la scala si sale e si scende senza scatti anche più in fretta di oggi, da un bordo si cade, l'ospite accetta tutto
/// questo e non chi vola; la camera non entra nei gradini né nel solaio; colpi e oggetti restano sul loro piano; ci si
/// rientra dov'era. Si cammina coi tasti simulati, a passi della fisica dati a mano: i numeri non dipendono dal PC.
/// </summary>
public sealed class LoftCheck
{
    /// <summary>La quota del soppalco.</summary>
    internal const float DeckHeight = 4.5f;

    private const float Degree = Mathf.Pi / 180f;
    private const double Frame = 1.0 / 60;

    // Le misure di test_loft.tscn: la scala sale verso +z, 18 gradini da 4/16 × 5/16 di metro, 38,7°: le misure del
    // soppalco del fabbro (SNZ-109), con 4,1 m liberi sotto. Il soppalco non ha ringhiera a est, da z 6,5 a 8,5.
    private const float DeckY = DeckHeight;
    private const float StairBottom = 0.375f;
    private const float StairTop = 6f;
    private const float StairX = -11f;
    private const float StairHalf = 1f;
    private const float Riser = 0.25f;
    private const float Tread = 0.3125f;
    private const float Slab = 0.375f;
    private const float DeckEast = -7f;
    private const float DeckSouth = 12f;
    private static readonly Vector3 OnDeck = new(-9.5f, DeckY, 9f);

    private readonly Node _host;
    private readonly Main _main;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly MovementParameters _parameters;
    private readonly List<string> _failures = [];

    private LoftCheck(Node host, Main main, TestPlay play)
    {
        (_host, _main, _play, _player, _camera) = (host, main, play, play.Player, play.Camera);
        _parameters = _player.Parameters!;
    }

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["soppalco: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            var campaignId = Guid.NewGuid();
            var main = await Open(host, mainScene, campaignId, Main.BaseCampStart with { X = OnDeck.X, Y = OnDeck.Y, Z = OnDeck.Z });
            var check = new LoftCheck(host, main, (TestPlay)main.World.GetChild(0));
            check.IsBackOnTheDeck("dal salvataggio");
            await check.TheFlatWalkIsTheSameAsBefore();
            foreach (var speed in new[] { 5f, 8f, 16f })
            {
                check.TheStairsAreSmooth(speed);
                check.TheEdgeIsAFall(speed);
                check.UpTurnAroundAndDown(speed);
            }

            check._player.Parameters = check._parameters;
            check.WhoStopsOnTheEdgeIsNotPushedBack();
            check.AStepAllocatesNothing();
            check.WhoStartsInTheAirComesDown();
            await check.TheSteepestRampWorks();
            check.TheHostRefusesWhoFlies();
            check.TheCameraStaysOutOfStepsAndDeck();
            await check.ABlowStaysOnItsFloor();
            await check.ItemsStayOnTheirFloor();
            await check.OneDiesOnTheStairsAndInTheAir();
            check._player.GlobalPosition = OnDeck;
            await Physics(host, 3);
            Close(host, main);

            var again = await Open(host, mainScene, campaignId, null);
            var back = new LoftCheck(host, again, (TestPlay)again.World.GetChild(0));
            back.IsBackOnTheDeck("uscendo e rientrando");
            Close(host, again);

            // Un salvataggio nel vuoto, com'è successo davvero prima di SNZ-110: a quota del soppalco, sopra la scala.
            var inTheAir = await Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart with { X = -8.5f, Y = DeckY + 0.0013f, Z = 3f });
            var fallen = new LoftCheck(host, inTheAir, (TestPlay)inTheAir.World.GetChild(0));
            await Physics(host, 75);
            fallen.Expect(fallen._player.GlobalPosition.DistanceTo(new Vector3(-8.5f, 0f, 3f)) < 0.02f, $"ripreso da un salvataggio a mezz'aria si resta in {fallen._player.GlobalPosition}");
            Close(host, inTheAir);
            return [.. check._failures, .. back._failures, .. fallen._failures];
        }
        finally
        {
            DeleteDirectory(campaigns);
        }
    }

    // Qui conta la velocità, non l'andatura: si va sempre così. La corsa col suo comando la prova RunCheck.
    private MovementParameters AtOneSpeed(float speed) => _parameters with { MoveSpeed = speed, RunSpeed = speed };

    private void IsBackOnTheDeck(string how) =>
        Expect(_player.GlobalPosition.DistanceTo(OnDeck) < 0.02f, $"{how} il personaggio è in {_player.GlobalPosition}, non sul soppalco in {OnDeck}");

    // Accanto al personaggio cammina un corpo mosso come prima di SNZ-110: fluttuante, senza pavimento né gravità. Stessi
    // tasti, stessi muri e spigoli, anche quelli che non si vedono (SNZ-118), stessi passi: devono stare nello stesso punto, al bit.
    private async Task TheFlatWalkIsTheSameAsBefore()
    {
        var loft = _play.GetNode("TestLoft");
        _play.RemoveChild(loft);
        var before = new CharacterBody3D { MotionMode = CharacterBody3D.MotionModeEnum.Floating, CollisionLayer = 0, CollisionMask = ThirdPersonCamera.BodiesLayer | LevelPlace.GuardsLayer };
        before.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.398f, Height = 1.8f }, Position = new Vector3(0f, 0.9f, 0f) });
        _play.AddChild(before);
        before.AddCollisionExceptionWith(_player);
        await Physics(_host, 2);

        var (walks, steps, different, atWalls, worst) = (0, 0, 0, 0, string.Empty);
        foreach (var start in new[]
        {
            new Vector3(0f, 0f, 3f), new Vector3(-5f, 0f, -1.5f), new Vector3(3f, 0f, 5f), new Vector3(1.5f, 0f, 0f), new Vector3(-10f, 0f, -10f), new Vector3(-10f, 0f, 10f),
            new Vector3(2f, 0f, -8.7f), new Vector3(8.7f, 0f, -8.7f), new Vector3(-2f, 0f, 1.2f), new Vector3(10f, 0f, 10f), new Vector3(8.7f, 0f, -4f),
        })
        {
            for (var heading = 0f; heading < 360f; heading += 7.5f)
            {
                Place(start, heading);
                (before.GlobalPosition, before.Basis) = (_player.GlobalPosition, _player.Basis);
                walks++;
                for (var step = 0; step < 150; step++)
                {
                    // A metà si gira di 50°: gli spigoli si prendono anche così.
                    _camera.SetLook((heading + (step < 75 ? 0f : 50f)) * Degree, 0f);
                    before.Basis = _player.Basis;
                    Step("move_up");
                    var velocity = Movement.Velocity(new CoreVector2(0f, -1f), _camera.LookYaw, _parameters.MoveSpeed);
                    before.Velocity = new Vector3(velocity.X, 0f, velocity.Y);
                    before.MoveAndSlide();
                    before.MoveAndCollide(Vector3.Zero); // esce dagli spigoli in cui il motore lo fa entrare (SNZ-126)
                    steps++;
                    atWalls += before.GetSlideCollisionCount() > 0 ? 1 : 0;
                    if (_player.GlobalPosition != before.GlobalPosition)
                    {
                        different++;
                        worst = worst.Length > 0 ? worst : $"; il primo da {start} verso {heading}°, al passo {step}: {before.GlobalPosition} prima, {_player.GlobalPosition} adesso";
                        break;
                    }
                }
            }
        }

        GD.Print($"[test-game] sul piano, {walks} camminate e {steps} passi, {atWalls} contro un muro o uno spigolo: {different} diverse da prima{worst}");
        Expect(different == 0 && atWalls > 1000, $"sul piano {different} camminate su {walks} sono diverse da prima ({atWalls} passi contro un muro){worst}");
        _play.RemoveChild(before);
        before.Free();
        _play.AddChild(loft);
        await Physics(_host, 2);
    }

    // Su e giù, dritti e di sbieco, anche strisciando lungo il muro: un passo solo non va mai a ritroso, non si ferma e non
    // scappa, e l'ospite, che guarda ogni due passi, accetta tutto.
    private void TheStairsAreSmooth(float speed)
    {
        _player.Parameters = AtOneSpeed(speed);
        var (slowest, fastest, backward, above) = (float.PositiveInfinity, 0f, 0f, 0f);
        foreach (var up in new[] { true, false })
        {
            foreach (var aside in new[] { 0f, 10f, -10f, 25f, -25f })
            {
                // Di sbieco si parte un po' prima, per arrivare al muro o al bordo della scala solo in cima.
                var way = $"a {speed} m/s {(up ? "salendo" : "scendendo")} a {aside}°";
                var from = up ? new Vector3(StairX, 0f, -1.5f) : new Vector3(StairX, DeckY, 7.3f);
                Place(from, (up ? 180f : 0f) + aside);
                var host = new HostView(_play, AtOneSpeed(speed), _player.GlobalPosition);
                var (end, steps) = (up ? 6.5f : -0.5f, 0);
                while ((up ? _player.GlobalPosition.Z < end : _player.GlobalPosition.Z > end) && ++steps < 200)
                {
                    var at = _player.GlobalPosition;
                    Step("move_up");
                    var moved = _player.GlobalPosition - at;
                    var onTheStairs = Mathf.Abs(_player.GlobalPosition.X - StairX) < StairHalf - 0.1f;
                    if (!onTheStairs)
                    {
                        break; // di sbieco, dal lato senza muro si scende di fianco
                    }

                    if (Mathf.Abs(_player.GlobalPosition.X - StairX) < 0.55f)
                    {
                        (slowest, fastest) = (Mathf.Min(slowest, moved.Length() * 60f / speed), Mathf.Max(fastest, moved.Length() * 60f / speed));
                    }

                    backward = Mathf.Max(backward, up ? -moved.Y : moved.Y);
                    above = Mathf.Max(above, _player.GlobalPosition.Y - HeightAt(_player.GlobalPosition.Z));
                    host.See(_player.GlobalPosition, steps);
                }

                Expect(steps < 200, $"{way} non si arriva: {_player.GlobalPosition}");
                Expect(host.Rejected == 0, $"{way} l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
            }
        }

        GD.Print($"[test-game] scala a {speed} m/s: un passo è fra il {slowest * 100:0} % e il {fastest * 100:0} % di uno sul piano; in cima si va oltre di {backward * 100:0.0} cm, e i piedi stanno al più {above * 100:0} cm sopra la rampa");
        Expect(slowest > 0.75f && fastest < 1.25f, $"a {speed} m/s sulla scala un passo va dal {slowest * 100:0} % al {fastest * 100:0} % di uno sul piano");

        // In cima la spinta porta un soffio oltre il piano, per un passo: cresce con la velocità.
        Expect(backward < (speed <= 8f ? 0.02f : 0.1f) && above < (speed <= 8f ? 0.25f : 0.35f), $"a {speed} m/s un passo va a ritroso di {backward:0.000} m, o i piedi stanno {above:0.00} m sopra la rampa");
    }

    // Le finestre in passi erano misurate con la gravità 15: si scalano con la radice, come il tempo di caduta (SNZ-118).
    private float Fall => Mathf.Sqrt(15f / _parameters.Gravity);

    private void TheEdgeIsAFall(float speed)
    {
        _player.Parameters = AtOneSpeed(speed);
        foreach (var heading in new[] { -90f, -70f, -110f })
        {
            Place(new Vector3(DeckEast - 1.5f, DeckY, 7.5f), heading);
            var host = new HostView(_play, _player.Parameters, _player.GlobalPosition);
            var (steps, airborne, back) = (0, 0, false);
            while (_player.GlobalPosition.Y > 0.02f && steps < 200)
            {
                var at = _player.GlobalPosition;
                Step(steps < 45 ? "move_up" : null);
                steps++;
                airborne += _player.GlobalPosition.Y < DeckY - 0.05f ? 1 : 0;
                back |= _player.GlobalPosition.Y > at.Y + 0.01f;
                host.See(_player.GlobalPosition, steps);
            }

            Step();
            Expect(_player.GlobalPosition is { Y: < 0.01f and > -0.01f, X: > DeckEast } && !back && airborne > 40f * Fall && airborne < 60f * Fall,
                $"a {speed} m/s dal bordo verso {heading}° si finisce in {_player.GlobalPosition} in {airborne} passi (risalito: {back})");
            Expect(host.Rejected == 0, $"a {speed} m/s dal bordo l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
        }
    }

    // Il caso della persona: su fino in cima, dietrofront e giù per tutta la scala. E dalla cima, di lato, si cade a terra.
    private void UpTurnAroundAndDown(float speed)
    {
        _player.Parameters = AtOneSpeed(speed);
        Place(new Vector3(StairX, 0f, -1.5f), 180f);
        var steps = 0;
        while (_player.GlobalPosition.Z < StairTop + 0.6f && ++steps < 200)
        {
            Step("move_up");
        }

        Expect(Mathf.Abs(_player.GlobalPosition.Y - DeckY) < 0.02f, $"a {speed} m/s in cima alla scala i piedi sono in {_player.GlobalPosition}");
        _camera.SetLook(0f, 0f);
        var highest = 0f;
        while (_player.GlobalPosition.Z > StairBottom - 1f && ++steps < 400)
        {
            Step("move_up");
            highest = Mathf.Max(highest, _player.GlobalPosition.Y - HeightAt(_player.GlobalPosition.Z));
        }

        Expect(highest < (speed <= 8f ? 0.25f : 0.35f) && Mathf.Abs(_player.GlobalPosition.Y) < 0.02f,
            $"a {speed} m/s, salito e tornato indietro, i piedi arrivano a {highest:0.00} m sopra la rampa, e in fondo sono in {_player.GlobalPosition}");

        Place(new Vector3(StairX, HeightAt(5.3f), 5.3f), -90f);
        for (var step = 0; step < 90; step++)
        {
            Step(step < 30 ? "move_up" : null);
        }

        Expect(Mathf.Abs(_player.GlobalPosition.Y) < 0.02f && _player.GlobalPosition.X > StairX + StairHalf, $"a {speed} m/s dal fianco della scala si finisce in {_player.GlobalPosition}");
    }

    // ARCHITETTURA §9.2: né chi cammina sulla scala, né l'ospite che guarda il terreno sotto un compagno.
    private void AStepAllocatesNothing()
    {
        const int Steps = 40;
        var ground = _play.GetNode<GroundProbe>("Match/GroundProbe");
        long Bytes(Vector3 from)
        {
            Place(from, 180f);
            Input.ActionPress("move_up");
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < Steps; step++)
            {
                _player._PhysicsProcess(Frame);
                ground.Read(from, false, _player.GlobalPosition, _player.IsLow);
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Input.ActionRelease("move_up");
            return bytes;
        }

        Bytes(new Vector3(StairX, HeightAt(1f), 1f));
        var (flat, stairs) = (Bytes(new Vector3(-8.5f, 0f, -3f)), Bytes(new Vector3(StairX, HeightAt(1f), 1f)));
        GD.Print($"[test-game] un passo alloca {flat / (float)Steps:0.0} byte sul piano e {stairs / (float)Steps:0.0} sulla scala");
        Expect(flat == 0 && stairs == 0, $"{Steps} passi allocano {flat} byte sul piano e {stairs} sulla scala");
    }

    // Il corpo si regge col centro fin quasi a 0,3 m oltre un bordo: chi si ferma lì è a terra anche per l'ospite. Un centimetro
    // e un passo alla volta, dal bordo del soppalco e dal fianco della scala.
    private void WhoStopsOnTheEdgeIsNotPushedBack()
    {
        var (stops, onTheBrink, rejected, worst) = (0, 0, 0, string.Empty);
        foreach (var (from, heading, edge) in new[] { (new Vector3(-7.95f, DeckY, 7.5f), -90f, DeckEast), (new Vector3(-7.95f, DeckY, 7.5f), -55f, DeckEast), (new Vector3(StairX, HeightAt(4.5f), 4.5f), -90f, StairX + StairHalf) })
        {
            for (var shift = 0; shift < 9; shift++)
            {
                for (var walk = 8; walk <= 16; walk++)
                {
                    Place(from + new Vector3(shift * 0.01f, 0f, 0f), heading);
                    var host = new HostView(_play, _parameters, _player.GlobalPosition);
                    for (var step = 1; step <= walk + 75; step++)
                    {
                        Step(step <= walk ? "move_up" : null);
                        host.See(_player.GlobalPosition, step);
                    }

                    stops++;
                    onTheBrink += _player.GlobalPosition.Y > 1f && _player.GlobalPosition.X > edge ? 1 : 0;
                    rejected += host.Rejected > 0 ? 1 : 0;
                    worst = worst.Length == 0 && host.Rejected > 0 ? $": {host.Last}" : worst;
                }
            }
        }

        // E contro muri, ringhiere e angoli, che la sonda non deve scambiare per altro.
        foreach (var (from, heading) in new[] { (OnDeck, 45f), (OnDeck, 135f), (OnDeck, 180f), (OnDeck, 90f), (OnDeck, -45f), (OnDeck, -135f), (new Vector3(-9.5f, 0f, 9f), 135f), (new Vector3(-5f, 0f, -1.5f), 0f) })
        {
            Place(from, heading);
            var host = new HostView(_play, _parameters, _player.GlobalPosition);
            for (var step = 1; step <= 90; step++)
            {
                Step("move_up");
                host.See(_player.GlobalPosition, step);
            }

            Expect(host.Rejected == 0, $"contro un muro, da {from} verso {heading}°, l'ospite respinge {host.Rejected} stati: {host.Last}");
        }

        GD.Print($"[test-game] {stops} fermate vicino a un bordo, {onTheBrink} col centro già oltre: {rejected} respinte dall'ospite");
        Expect(rejected == 0 && onTheBrink > 20, $"fermandosi vicino a un bordo, {rejected} volte su {stops} l'ospite respinge ({onTheBrink} col centro oltre il bordo){worst}");
    }

    // Chi si trova a mezz'aria, fermo: sopra la scala e nel vuoto accanto. L'ospite che lo ha lì lo lascia scendere.
    private void WhoStartsInTheAirComesDown()
    {
        foreach (var (at, floor) in new[] { (new Vector3(StairX, DeckY + 0.0013f, 3f), HeightAt(3f)), (new Vector3(-8.5f, DeckY + 0.0013f, 3f), 0f) })
        {
            Place(at, 0f, steps: 0);
            var host = new HostView(_play, _parameters, at);
            for (var step = 1; step <= 90; step++)
            {
                Step();
                host.See(_player.GlobalPosition, step);
            }

            Expect(Mathf.Abs(_player.GlobalPosition.Y - floor) < 0.15f, $"fermo a mezz'aria in {at} si resta in {_player.GlobalPosition}");
            Expect(host.Rejected == 0, $"l'ospite rifiuta {host.Rejected} stati a chi scende da {at}: {host.Last}");
        }
    }

    // Il formato dei luoghi ammette scale fino a 45° (SNZ-108, LevelMeasures.StairSlope): si salgono e si scendono anche quelle.
    private async Task TheSteepestRampWorks()
    {
        Vector3[] points = [new(-1f, 0f, 0f), new(1f, 0f, 0f), new(-1f, 0f, 4f), new(1f, 0f, 4f), new(-1f, 4f, 4f), new(1f, 4f, 4f)];
        var ramp = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = new Vector3(2f, 0f, 5f) };
        ramp.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points } });
        _play.AddChild(ramp);
        await Physics(_host, 2);
        Place(new Vector3(2f, 0f, 4f), 180f);
        for (var step = 0; step < 50; step++)
        {
            Step("move_up");
        }

        var top = _player.GlobalPosition;
        _camera.SetLook(0f, 0f);
        var highest = 0f;
        for (var step = 0; step < 60; step++)
        {
            Step("move_up");
            highest = Mathf.Max(highest, _player.GlobalPosition.Y - Mathf.Max(0f, _player.GlobalPosition.Z - 5f));
        }

        Expect(top.Y is > 2f and < 4f && highest < 0.3f && Mathf.Abs(_player.GlobalPosition.Y) < 0.02f, $"su una rampa di 45° si arriva in {top}, si scende fino a {highest:0.00} m sopra, e si finisce in {_player.GlobalPosition}");
        _play.RemoveChild(ramp);
        ramp.Free();
    }

    // Le stesse bugie che un client potrebbe dire, giudicate sul terreno vero della scena. Nel solaio si può dire di affondare
    // finché il petto è sopra; passare dall'altra parte no.
    private void TheHostRefusesWhoFlies()
    {
        var lies = new (string Name, Vector3 From, Vector3 PerStep, float Most)[]
        {
            ("sale da fermo", new Vector3(0f, 0f, 3f), new Vector3(0f, 0.05f, 0f), MoveAuthority.ClimbSlack + 0.01f),
            ("sale una scala che non c'è", new Vector3(0f, 0f, 3f), new Vector3(0.1f, 0.075f, 0f), MoveAuthority.ClimbSlack + 0.01f),
            ("cammina oltre il bordo, a mezz'aria", new Vector3(-7.5f, DeckY, 7.5f), new Vector3(0.15f, 0f, 0f), MoveAuthority.ClimbSlack + 0.01f),
            ("scende piano come una piuma", new Vector3(-7.5f, DeckY, 7.5f), new Vector3(0.15f, -0.02f, 0f), MoveAuthority.ClimbSlack + 0.01f),
            ("scende attraverso il solaio", OnDeck, new Vector3(0f, -0.1f, 0f), 0.9f),
            ("sale attraverso il solaio", new Vector3(-9.5f, 0f, 9f), new Vector3(0f, 0.15f, 0f), MoveAuthority.ClimbSlack + 0.01f),
        };
        foreach (var (name, from, perStep, most) in lies)
        {
            var host = new HostView(_play, _parameters, from);
            for (var step = 1; step <= 60 && host.Rejected == 0; step++)
            {
                host.See(from + (perStep * step), step * 2);
            }

            Expect(host.Rejected > 0 && Mathf.Abs(host.Good.Y - from.Y) < most, $"l'ospite lascia passare chi {name}: ultimo punto buono {host.Good}");
        }
    }

    // La camera, coi quattro angoli del piano vicino, resta fuori dai gradini disegnati e dal solaio; salendo e scendendo
    // rispetto alla testa non scatta, da 30 a 960 fotogrammi al secondo.
    private void TheCameraStaysOutOfStepsAndDeck()
    {
        foreach (var fps in new[] { 30, 60, 960 })
        {
            var (inside, jump, samples, worst) = (0, 0f, 0, string.Empty);
            foreach (var (from, heading) in new[]
            {
                (new Vector3(StairX, 0f, -1.5f), 180f), (new Vector3(StairX, DeckY, 8f), 0f), (new Vector3(-11.4f, 0f, -1.5f), 180f),
                (new Vector3(-11.4f, DeckY, 8f), 0f), (new Vector3(-9f, 0f, 4f), 180f), (new Vector3(-9f, 0f, 11f), 0f), (new Vector3(-9f, DeckY, 11f), 0f),
            })
            {
                foreach (var pitch in new[] { -60f, -35f, -12f, 10f, 40f })
                {
                    foreach (var key in new[] { "move_up", "move_down" })
                    {
                        // Camminando all'indietro si guarda dall'altra parte.
                        Place(from, key == "move_up" ? heading : heading + 180f, pitch);
                        for (var settle = 0; settle < 120; settle++)
                        {
                            _camera._Process(Frame);
                        }

                        var offset = Offset();
                        for (var step = 0; step < 100; step++)
                        {
                            Step(key);
                            if (fps == 30 && step % 2 == 0)
                            {
                                continue;
                            }

                            for (var frame = 0; frame < Math.Max(1, fps / 60); frame++)
                            {
                                _camera._Process(1.0 / fps);
                                samples++;
                                var now = Offset();
                                var moved = (now - offset).Length() * Math.Min(1f, fps / 60f);
                                offset = now;
                                if (moved > jump)
                                {
                                    (jump, worst) = (moved, $"da {from} a {pitch}° con {key}, passo {step}");
                                }

                                inside += IsInsideStepsOrDeck() ? 1 : 0;
                            }
                        }
                    }
                }
            }

            GD.Print($"[test-game] camera sulla scala a {fps} fotogrammi al secondo: {samples} fotogrammi, {inside} dentro gradini o solaio, lo spostamento più grande rispetto alla testa {jump * 100:0.0} cm in 1/60 s ({worst})");
            Expect(inside == 0, $"a {fps} fotogrammi al secondo la camera entra nei gradini o nel solaio per {inside} fotogrammi su {samples}");
            Expect(jump < 0.2f, $"a {fps} fotogrammi al secondo sulla scala la camera scatta di {jump * 100:0} cm, {worst}");
        }
    }

    private Vector3 Offset() => _camera.GlobalPosition - _player.GlobalPosition;

    private bool IsInsideStepsOrDeck()
    {
        var basis = _camera.GlobalBasis;
        var (high, wide) = (Mathf.Tan(_camera.Fov * Degree / 2f) * _camera.Near, Mathf.Tan(_camera.Fov * Degree / 2f) * _camera.Near * 16f / 9f);
        for (var corner = 0; corner < 5; corner++)
        {
            var at = _camera.GlobalPosition;
            if (corner < 4)
            {
                at += (-basis.Z * _camera.Near) + (basis.X * (corner % 2 == 0 ? wide : -wide)) + (basis.Y * (corner < 2 ? high : -high));
            }

            var inSteps = Mathf.Abs(at.X - StairX) < StairHalf && at.Z is > StairBottom and < StairTop && at.Y < (Mathf.Floor((at.Z - StairBottom) / Tread) + 1f) * Riser;
            var inDeck = at.X is > StairX - StairHalf and < DeckEast && at.Z is > StairTop and < DeckSouth && at.Y is > DeckY - Slab and < DeckY;
            if (inSteps || inDeck)
            {
                return true;
            }
        }

        return false;
    }

    // Il nemico di prova sotto il soppalco e il personaggio sopra, e viceversa; anche sul bordo, dove fra i due petti non c'è
    // più il solaio. Poi vicini, sullo stesso piano e sulla scala: lì si colpisce.
    private async Task ABlowStaysOnItsFloor()
    {
        var dummy = _play.Dummy!;
        var enemy = dummy.Combatant!;
        foreach (var (name, player, target, hits) in new[]
        {
            ("dal soppalco a chi sta sotto", OnDeck, new Vector3(-9.5f, 0f, 8.2f), false),
            ("da sotto a chi sta sul soppalco", new Vector3(-9.5f, 0f, 9f), new Vector3(-9.5f, DeckY, 8.2f), false),
            ("dal bordo a chi sta di sotto", new Vector3(-7.1f, DeckY, 7.5f), new Vector3(-6.2f, 0f, 7.5f), false),
            ("sul soppalco", OnDeck, new Vector3(-9.5f, DeckY, 8f), true),
            ("sulla scala, a chi sta più in basso", new Vector3(StairX, HeightAt(4.5f), 4.5f), new Vector3(StairX, HeightAt(3.4f), 3.4f), true),
        })
        {
            dummy.GlobalPosition = target;
            var toward = target - player;
            Place(player, (Mathf.RadToDeg(Facing.YawOf(new CoreVector2(toward.X, toward.Z), 0f))));
            await Physics(_host, 2);
            enemy.Health.Show(enemy.Health.Max);
            _main.Simulation!.Tick(new SimTick(0, 60));
            var full = enemy.Health.Current;
            var caster = _player.GetNode<AbilityCaster>("AbilityCaster");
            var ability = _main.Simulation.Content.Classes.All.First(definition => definition.BasicAttack is not null).BasicAttack!.Value;
            var used = caster.Cast(ability, new AimDirection(_camera.LookYaw, 0f));
            Expect(used is { IsSuccess: true } && enemy.Health.Current < full == hits, $"{name} il colpo {(hits ? "non arriva" : "arriva")} (vita {full} → {enemy.Health.Current}, {used?.Errors.FirstOrDefault()})");
        }

        dummy.GlobalPosition = new Vector3(-3f, 0f, 0f);
        await Physics(_host, 2);
    }

    // Ciò che si lascia sul soppalco resta lì, e da sotto non si prende; lasciato cadendo, finisce sul pavimento.
    private async Task ItemsStayOnTheirFloor()
    {
        var match = _play.GetNode<MatchSync>("Match");
        var content = _main.Simulation!.Content;
        var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var carried = _main.Inventory!.Carried!;
        foreach (var (name, from, floor) in new[] { ("sul soppalco", OnDeck, DeckY), ("cadendo", new Vector3(-6f, 2f, 11f), 0f) })
        {
            rules.Add(carried.Inventory, content.Items.All.First(item => item.Kind == Core.Data.Definitions.ItemKind.Potion).Id, 1);
            _player.GlobalPosition = from;
            match.Items!.Drop(0);
            var placed = match.Entities.Values.OfType<GroundItem>().ToList();
            Expect(placed.Count == 1 && Mathf.Abs(placed[0].GlobalPosition.Y - floor) < 0.02f, $"{name} l'oggetto lasciato finisce in {placed.FirstOrDefault()?.GlobalPosition}, non a quota {floor}");
            if (placed.Count != 1)
            {
                return;
            }

            var id = match.Entities.First(entity => entity.Value is GroundItem).Key;
            _player.GlobalPosition = placed[0].GlobalPosition + new Vector3(0f, floor > 0f ? -2.2f : 2.2f, 0f);
            match.Items.PickUp(id);
            Expect(match.Entities.ContainsKey(id), $"un oggetto lasciato {name} si raccoglie da un altro piano");
            _player.GlobalPosition = placed[0].GlobalPosition;
            match.Items.PickUp(id);
            Expect(!match.Entities.ContainsKey(id), $"un oggetto lasciato {name} non si raccoglie da accanto");
            rules.Remove(carried.Inventory, 0, 1);
            await Physics(_host, 2);
        }
    }

    // Da morti sulla scala si resta lì, senza scivolare; per aria si finisce a terra, e si resta lì. Tornati in vita si cammina.
    private async Task OneDiesOnTheStairsAndInTheAir()
    {
        var combatant = _play.PlayerCombat.Combatant!;
        foreach (var (name, from, floor) in new[] { ("sulla scala", new Vector3(StairX, HeightAt(4f), 4f), HeightAt(4f)), ("sul soppalco", OnDeck, DeckY), ("cadendo", new Vector3(-6f, 2f, 11f), 0f) })
        {
            Place(from, 180f, steps: name == "cadendo" ? 1 : 5);
            var at = _player.GlobalPosition;
            combatant.Health.Lose(combatant.Health.Current);
            Expect(_player.IsDead, $"{name} il personaggio non muore");
            for (var step = 0; step < 120; step++)
            {
                Step("move_up");
            }

            var there = _player.GlobalPosition;
            Expect(there.DistanceTo(at with { Y = there.Y }) < 0.01f && Mathf.Abs(there.Y - floor) < 0.15f && (floor == 0f || Mathf.Abs(there.Y - at.Y) < 0.01f),
                $"morto {name}, in {at}, il corpo finisce in {there}");
            combatant.Health.Show(combatant.Health.Max);
            for (var step = 0; step < 12; step++)
            {
                Step("move_up");
            }

            Expect(_player.GlobalPosition.DistanceTo(there) > 0.5f, $"tornato in vita {name} non cammina: {_player.GlobalPosition}");
        }

        await Physics(_host, 1);
    }

    // La quota della rampa, o del piano prima e dopo.
    private static float HeightAt(float z) => Mathf.Clamp((z - StairBottom) / (StairTop - StairBottom), 0f, 1f) * DeckY;

    private void Place(Vector3 at, float heading, float pitch = 0f, int steps = 5)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _camera.SetLook(heading * Degree, pitch * Degree);
        for (var step = 0; step < steps; step++)
        {
            Step();
        }
    }

    private void Step(string? key = null)
    {
        if (key is not null)
        {
            Input.ActionPress(key);
        }

        _player._PhysicsProcess(Frame);
        _camera._PhysicsProcess(Frame);
        if (key is not null)
        {
            Input.ActionRelease(key);
        }
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition && _failures.Count < 40)
        {
            _failures.Add($"soppalco: {failure}");
        }
    }

    internal static async Task<Main> Open(Node host, PackedScene mainScene, Guid campaignId, CharacterLocation? last, bool? debugCommands = null)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = debugCommands;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (last is not null)
        {
            var content = main.Simulation!.Content;
            var store = new CampaignStore(SaveLocation.OpenStorage(), content);
            var fighter = content.Classes.All.First(definition => definition.BasicAttack is not null);
            var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova",
                content.Races.All[0].Id, fighter.Id, content.Jobs.All[0].Id, last);
            var created = CharacterCreation.Add(store.Create(campaignId, "Prova soppalco", "test", DateTimeOffset.Now).Value, content, character);
            store.Save(created.Value, DateTimeOffset.Now);
        }

        main.ContinueCampaign(campaignId);
        await Physics(host, 8);
        return main;
    }

    internal static void Close(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static async Task Physics(Node host, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    /// <summary>L'ospite che guarda un client: il terreno della scena e <see cref="MoveAuthority"/>, uno stato ogni due passi.</summary>
    internal sealed class HostView
    {
        private readonly GroundProbe _ground;
        private readonly MoveAuthority _authority;

        public HostView(TestPlay play, MovementParameters movement, Vector3 from, float yaw = 0f, bool isLow = false, byte jumps = 0)
        {
            _ground = play.GetNode<GroundProbe>("Match/GroundProbe");
            _authority = new MoveAuthority(new BodyState(0, from.X, from.Y, from.Z, yaw, isLow, Jumps: jumps), MatchSync.LimitsOf(movement));
            See(from, 0, yaw, isLow, jumps: jumps);
        }

        public int Seen { get; private set; }

        public int Rejected { get; private set; }

        /// <summary>Quante volte chi è in piedi, per l'ospite, lì in piedi non ci sta (SNZ-112).</summary>
        public int Unfit { get; private set; }

        public string Last { get; private set; } = string.Empty;

        public Vector3 Good => new(_authority.LastGood.X, _authority.LastGood.Y, _authority.LastGood.Z);

        /// <summary>Il client ha colpito.</summary>
        public void Strike() => _authority.Strike();

        public void See(Vector3 at, int step, float yaw = 0f, bool isLow = false, ImpulseKind impulse = ImpulseKind.None, bool isAirborne = false, byte jumps = 0)
        {
            if (step % 2 != 0)
            {
                return;
            }

            Seen++;
            var footing = _ground.Read(Good, _authority.LastGood.IsLow, at, isLow);
            Unfit += footing.FitsStanding ? 0 : 1;
            var stamp = 1000 + (long)(step * Frame * 1000);
            if (_authority.Submit(_authority.Epoch, new BodyState(stamp, at.X, at.Y, at.Z, yaw, isLow, impulse, isAirborne, jumps), stamp, true, footing) == MoveVerdict.Rejected)
            {
                Rejected++;
                Last = $"al passo {step} in {at}, basso {isLow}, {impulse}, {footing}";
            }
        }
    }
}
