using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-126, alle porte vere della piazza campione: al passo, di corsa e accovacciati, rasentando gli stipiti e le
/// ante aperte, il corpo non entra in ciò che si vede pieno, l'ospite non respinge nessuno e nel vano si passa; chi bara e sta in
/// piedi dentro un muro è respinto. Lo stesso scivolando (SNZ-119). Passi della fisica dati a mano, come in <see cref="LoftCheck"/>, di cui usa l'ospite.
/// </summary>
public sealed class JambCheck
{
    private const double Frame = 1.0 / 60;
    private const float Radius = 0.4f;

    // Di quanto si può essere dentro, in metri: il margine del motore e poco altro.
    private const float MostInside = 0.01f;

    // Il mezzo di due vani, uno che guarda a ovest e uno a est.
    private static readonly Vector3[] Doors = [new(211f, 0f, 44f), new(189f, 0f, 26f)];
    private static readonly string[] Gaits = ["move_up", "run,move_up", "crouch,move_up"];

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures;
    private readonly List<(Transform3D Inverse, Vector3 Half)> _boxes = [];
    private List<(Transform3D Inverse, Vector3 Half)> _near = [];

    private JambCheck(Node host, TestPlay play, List<string> failures)
    {
        (_host, _play, _player, _camera, _failures) = (host, play, play.Player, play.Camera, failures);

        // Tutto ciò che ferma i corpi o la camera, pavimenti compresi: ciò che si vede pieno, qualunque cosa fermi.
        foreach (var body in play.FindChildren("*", nameof(StaticBody3D), true, false).Cast<StaticBody3D>())
        {
            foreach (var owner in body.GetShapeOwners().Select(id => (uint)id))
            {
                var inverse = (body.GlobalTransform * body.ShapeOwnerGetTransform(owner)).AffineInverse();
                _boxes.AddRange(Enumerable.Range(0, body.ShapeOwnerGetShapeCount(owner)).Select(index => body.ShapeOwnerGetShape(owner, index))
                    .OfType<BoxShape3D>().Select(box => (inverse, box.Size / 2f)));
            }
        }
    }

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["stipiti: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart with { X = 210f, Y = 0f, Z = 53f }, debugCommands: true);
            var check = new JambCheck(host, (TestPlay)main.World.GetChild(0), failures);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            foreach (var middle in Doors)
            {
                check._near = [.. check._boxes.Where(box => ((box.Inverse * middle).Abs() - box.Half).Max(0f).Length() < 6f)];
                foreach (var gait in Gaits)
                {
                    check.TheBodyStaysOut(middle, gait);
                    check.TheDoorIsPassed(middle, gait);
                }

                check.TheSlideGoesThrough(middle);
            }

            check.WhoCheatsIsNotInAWall();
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

    // Contro i due stipiti e le due ante, da dentro e da fuori, da ogni parte.
    private void TheBodyStaysOut(Vector3 middle, string gait)
    {
        var (tries, rejected, deep, worst, where, refused) = (0, 0, 0, 0f, string.Empty, string.Empty);
        foreach (var side in new[] { -1f, 1f })
        {
            for (var offset = -1.7f; offset <= 1.7f; offset += 0.2f)
            {
                for (var angle = -60f; angle <= 60f; angle += 15f)
                {
                    var from = middle + new Vector3(side * 1.7f, 0f, offset);
                    var heading = (side * 90f) + angle;
                    Place(from, heading, gait);
                    if (Inside() > MostInside)
                    {
                        continue; // lì c'è un muro o un arredo
                    }

                    tries++;
                    var host = new LoftCheck.HostView(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow);
                    Press(gait);
                    for (var step = 1; step <= 60; step++)
                    {
                        Step();
                        host.See(_player.GlobalPosition, step, _player.Rotation.Y, _player.IsLow);
                        var inside = Inside();
                        deep += inside > MostInside ? 1 : 0;
                        if (inside > worst)
                        {
                            (worst, where) = (inside, $"da {from - middle} verso {heading}°, al passo {step} in {_player.GlobalPosition - middle}");
                        }
                    }

                    Release();
                    rejected += host.Rejected > 0 ? 1 : 0;
                    refused = host.Rejected > 0 && refused.Length == 0 ? $"; da {from - middle} verso {heading}° {host.Last}" : refused;
                }
            }
        }

        GD.Print($"[test-game] alla porta in {middle}, «{gait}»: {tries} cammini, dentro al più {worst * 100f:0.0} cm e {deep} passi oltre il margine, {rejected} cammini respinti");
        Expect(tries > 150 && worst <= MostInside && rejected == 0, $"alla porta in {middle}, «{gait}»: in {tries} cammini il corpo entra fino a {worst * 100f:0.0} cm ({deep} passi; {where}) e l'ospite ne respinge {rejected}{refused}");
    }

    // Verso il vano, anche storti e strisciando contro un'anta: si scivola e si arriva di là, senza perdere più di metà del tempo.
    private void TheDoorIsPassed(Vector3 middle, string gait)
    {
        const float Start = 1.7f;
        const float End = 0.9f;
        var speed = gait switch { "move_up" => 5f, "run,move_up" => 8f, _ => 2.5f };
        var (tries, grazing, stopped) = (0, 0, new List<string>());
        foreach (var side in new[] { -1f, 1f })
        {
            for (var offset = -0.5f; offset <= 0.5f; offset += 0.1f)
            {
                for (var angle = -20f; angle <= 20f; angle += 5f)
                {
                    // Dove la mira attraversa il piano del muro: oltre, si va contro lo stipite e non nel vano.
                    var aim = offset + (side * Mathf.Tan(Mathf.DegToRad(angle)) * Start);
                    if (Mathf.Abs(aim) > 0.5f)
                    {
                        continue;
                    }

                    Place(middle + new Vector3(side * Start, 0f, offset), (side * 90f) + angle, gait);
                    Press(gait);
                    var (steps, most, isGrazing) = (0, (int)((Start + End) / speed * 60f * 2f), false);
                    for (; steps < most && (_player.GlobalPosition.X - middle.X) * side > -End; steps++)
                    {
                        Step();
                        isGrazing |= _player.GetSlideCollisionCount() > 0;
                    }

                    Release();
                    (tries, grazing) = (tries + 1, grazing + (isGrazing ? 1 : 0));
                    if (steps == most)
                    {
                        stopped.Add($"da {offset:0.0} m di lato, storti di {angle}°, fermo in {_player.GlobalPosition - middle}");
                    }
                }
            }
        }

        GD.Print($"[test-game] nel vano in {middle}, «{gait}»: {tries} cammini, {grazing} strisciando, {stopped.Count} non passano");
        Expect(grazing > 20 && stopped.Count == 0, $"nel vano in {middle}, «{gait}», di {tries} cammini ({grazing} strisciando) {stopped.Count} non passano: {string.Join(" | ", stopped.Take(5))}");
    }

    // Di corsa e poi scivolando, verso il vano e verso un'anta o uno stipite, dritti e di sbieco.
    private void TheSlideGoesThrough(Vector3 middle)
    {
        const float Start = 3f;
        const float End = 0.9f;
        var (tries, sliding, rejected, worst, stopped, where) = (0, 0, 0, 0f, new List<string>(), string.Empty);
        foreach (var side in new[] { -1f, 1f })
        {
            for (var aim = -1.1f; aim <= 1.15f; aim += 0.1f)
            {
                foreach (var angle in new[] { -45f, -20f, -10f, 0f, 10f, 20f, 45f })
                {
                    Place(middle + new Vector3(side * Start, 0f, aim - (side * Mathf.Tan(Mathf.DegToRad(angle)) * Start)), (side * 90f) + angle, "move_up");
                    for (var step = 0; step < 35; step++)
                    {
                        Step(); // la velocità e l'attesa di prima
                    }

                    if (Inside() > MostInside)
                    {
                        continue;
                    }

                    var host = new LoftCheck.HostView(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow);
                    Press("run,move_up");
                    var (begin, hasSlid, isThrough) = (14 + (tries % 3 * 4), false, false);
                    for (var step = 1; step <= 100; step++)
                    {
                        if (step == begin)
                        {
                            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
                            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
                        }

                        Step();
                        hasSlid |= _player.Impulse == ImpulseKind.Slide;
                        host.See(_player.GlobalPosition, step, _player.Rotation.Y, _player.IsLow, _player.Impulse);
                        worst = Mathf.Max(worst, Inside());
                        isThrough |= (_player.GlobalPosition.X - middle.X) * side < -End;
                    }

                    Release();
                    (tries, sliding, rejected) = (tries + 1, sliding + (hasSlid ? 1 : 0), rejected + (host.Rejected > 0 ? 1 : 0));
                    where = host.Rejected > 0 && where.Length == 0 ? $"; verso {aim:0.0} a {angle}° {host.Last}" : where;
                    if (!isThrough && Mathf.Abs(aim) < 0.51f && Mathf.Abs(angle) < 21f)
                    {
                        stopped.Add($"verso {aim:0.0} a {angle}° fermo in {_player.GlobalPosition - middle}");
                    }
                }
            }
        }

        GD.Print($"[test-game] scivolando nella porta in {middle}: {tries} volte, {sliding} scivolate, dentro al più {worst * 100f:0.0} cm, {rejected} respinte, {stopped.Count} ferme nel vano");
        Expect(sliding > 150 && worst <= MostInside && rejected == 0 && stopped.Count == 0, $"scivolando nella porta in {middle}, di {tries} volte ({sliding} scivolate) il corpo entra fino a {worst * 100f:0.0} cm, l'ospite ne respinge {rejected}{where}, e {stopped.Count} non passano: {string.Join(" | ", stopped.Take(4))}");
    }

    // Dentro un muro pieno, o sotto una lastra più bassa della testa di chi è accovacciato: in piedi, e dicendosi accovacciati, in
    // scivolata, in dash o in salto (SNZ-127). Chi bara va alla velocità che la sua posa ammette, senza fermarsi davanti a niente.
    private void WhoCheatsIsNotInAWall()
    {
        var movement = _player.Parameters!;
        var place = new Vector3(100f, 0f, 100f);
        TestFloor.Add(_play, place);
        var slide = movement.Slide;
        var dash = movement.Dash;
        var up = movement.Jump.SecondsUp(movement.Gravity);
        var cheats = new (string Name, bool IsLow, ImpulseKind Impulse, Func<float, (float Z, float Y)> At)[]
        {
            ("in piedi a 5 m/s", false, ImpulseKind.None, time => (-5f * time, 0f)),
            ("in piedi a 8 m/s", false, ImpulseKind.None, time => (-8f * time, 0f)),
            ("accovacciato", true, ImpulseKind.None, time => (-movement.CrouchSpeed * time, 0f)),
            ("in scivolata", true, ImpulseKind.Slide, time => (-slide.Distance(0f, time) * movement.RunSpeed, 0f)),
            ("in dash", false, ImpulseKind.Dash, time => (-dash.Distance(0f, time) * movement.RunSpeed, 0f)),
            ("in dash, dicendosi bassi", true, ImpulseKind.Dash, time => (-dash.Distance(0f, time) * movement.RunSpeed, 0f)),
            ("in salto", false, ImpulseKind.None, time => (-movement.RunSpeed * time, Arc(movement, up, time))),
            ("in salto, dicendosi bassi", true, ImpulseKind.None, time => (-movement.RunSpeed * time, Arc(movement, up, time))),
        };
        foreach (var (name, at, size) in new[] { ("un muro pieno", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 3f, 1f)), ("una lastra a 1,3 m", new Vector3(0f, 1.8f, 0f), new Vector3(2f, 1f, 1f)), ("un'anta sottile", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 3f, 0.05f)) })
        {
            var body = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = place };
            body.AddChild(new CollisionShape3D { Position = at, Shape = new BoxShape3D { Size = size } });
            _play.AddChild(body);
            foreach (var (how, isLow, impulse, where) in cheats)
            {
                var isJump = how.Contains("salto", StringComparison.Ordinal);
                var host = new LoftCheck.HostView(_play, movement, place + new Vector3(0f, 0f, 1.5f));
                for (var step = 1; step <= 120; step++)
                {
                    var (z, y) = where(step * (float)Frame);
                    host.See(place + new Vector3(0f, y, 1.5f + z), step, 0f, isLow, impulse, isJump && y > 0f, isJump ? (byte)1 : (byte)0);
                }

                Expect(host.Rejected > 0 && host.Good.Z - place.Z > 0f, $"chi bara {how} attraversa {name}: {host.Rejected} rifiuti, l'ultimo posto buono è a {host.Good.Z - place.Z:0.00} m dal mezzo{(host.Rejected == 0 ? "; " + host.Last : string.Empty)}");
            }

            _play.RemoveChild(body);
            body.Free();
        }
    }

    // La quota di chi salta: sale per quanto dice la forma e ricade.
    private static float Arc(MovementParameters movement, float up, float time)
    {
        var from = (time - up) / up;
        return Mathf.Max(0f, movement.Jump.Height * (1f - (from * from)));
    }

    // Di quanto la capsula, vista dall'alto all'altezza del petto, è dentro una scatola.
    private float Inside()
    {
        var most = 0f;
        foreach (var (inverse, half) in _near)
        {
            var at = (inverse * (_player.GlobalPosition + (Vector3.Up * 0.7f))).Abs() - half;
            if (at.Y < 0f && at.X < Radius && at.Z < Radius)
            {
                most = Mathf.Max(most, Radius - (at.X < 0f && at.Z < 0f ? Mathf.Max(at.X, at.Z) : new Vector2(Mathf.Max(at.X, 0f), Mathf.Max(at.Z, 0f)).Length()));
            }
        }

        return most;
    }

    private void Place(Vector3 at, float heading, string gait)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(Mathf.DegToRad(heading), 0f);
        Step();
        if (_player.IsLow != gait.StartsWith("crouch", StringComparison.Ordinal))
        {
            _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = Key.Ctrl, Keycode = Key.Ctrl, Pressed = true });
            _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = Key.Ctrl, Keycode = Key.Ctrl });

            // Chi si abbassa di corsa rallenta: qui si parte già lenti.
            for (var step = 0; step < 30; step++)
            {
                Step();
            }
        }

        Step();
    }

    private void Step()
    {
        _player._PhysicsProcess(Frame);
        _camera._PhysicsProcess(Frame);
    }

    // Il tasto per accovacciarsi si preme una volta sola, in Place.
    private static void Press(string gait)
    {
        foreach (var action in gait.Split(',').Where(action => action != "crouch"))
        {
            Input.ActionPress(action);
        }
    }

    private static void Release()
    {
        Input.ActionRelease("move_up");
        Input.ActionRelease("run");
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"stipiti: {failure}");
        }
    }
}
