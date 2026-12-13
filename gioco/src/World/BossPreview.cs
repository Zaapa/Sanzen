using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Gameplay;

namespace Sanzen.World;

/// <summary>
/// Il Re dei Lumi da guardare (SNZ-5), un comando di prova (<see cref="TestPlay.BossKey"/>): fa da solo il giro delle sue mosse e
/// ricomincia. Non è il nemico: non fa danni, non si colpisce e non sta nella rete; il combattimento è di SNZ-40. Le durate le
/// dicono le animazioni, gli istanti qui sotto vengono da <c>gioco/asset/ELENCO.md</c>, «Il Re dei Lumi».
/// <para>Sta nello strato <c>salto</c>, che ferma solo il personaggio: la camera e la mira lo attraversano, e l'ospite, che
/// giudica i passi degli altri, non li ferma contro una figura che loro non vedono.</para>
/// </summary>
public partial class BossPreview : CharacterBody3D
{
    public const string NodeName = "BossPreview";
    public const string FigureScene = "res://scenes/visual/goblin_king.tscn";

    private const string Scene = "res://scenes/world/boss_preview.tscn";
    private const uint Solid = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer | LevelPlace.GuardsLayer;

    // La Giravolta: quando avanza, quanto in fretta, e dove la interrompe l'inciampo.
    private const double SweepFrom = 14 / 15.0;
    private const double SweepTo = 32 / 15.0;
    private const float SweepSpeed = 2.5f;
    private const double StumbleAt = 37 / 15.0;

    // Il passo del ciclo `walk`: a un'altra velocità i piedi pattinano.
    private const float WalkSpeed = 1.32f;
    private const double WalkSeconds = 16 / 15.0;
    private const float TurnSpeed = 3.5f;
    private const float Near = 0.03f;

    // Oltre, qualcosa gli sbarra la strada: al suo posto ci torna d'un colpo.
    private const double MostSecondsHome = 8;

    private const double Pause = 1.5;
    private const double Blend = 0.2;
    private const float Gravity = 20f;

    // Chi se ne va in un altro luogo non se lo porta dietro, e lì non lo ritroverebbe.
    private const float MostAway = 60f;

    // Dove può comparire: davanti, poi sempre più di lato, poi più vicino.
    private static readonly float[] Distances = [6f, 5f, 4f, 3f];
    private static readonly float[] SideDegrees = [0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f];
    private const float EyeHeight = 1.5f;
    private const float GroundDepth = 4f;
    private const float OverGround = 0.15f;
    private const float FlatUp = 0.9f;

    // Quanta strada gli serve libera davanti: il passo e la Giravolta.
    private const float Run = 4.4f;

    private static readonly Move Guard = new("idle", "idle", "idle", Pause);
    private static readonly Move WalkHome = new("walk", "walk", "walk", MostSecondsHome, Way.Home);

    private static readonly Move[] Round =
    [
        Guard, new("walk", "walk", "walk", WalkSeconds, Way.Ahead),
        Guard, new("sweep", "attack_sweep", "attack_sweep", null, Way.Sweep),
        Guard, WalkHome,
        Guard, new("sweep", "attack_sweep", "attack_sweep", StumbleAt, Way.Sweep), new("stumble", "stumble", "stumble", Blend: 0),
        Guard, WalkHome,
        Guard, new("vault", "attack_vault", "attack_vault"),
        Guard, new("edict", "attack_edict", "attack_edict_summon"),

        // Al buio resta sull'ultima posa fino alla riaccensione, che comincia da lì; e così la morte.
        Guard, new("blow_out", "blow_out", "blow_out", Rest: Pause), new("relight", "relight", "relight", Blend: 0),
        Guard, new("hit", "hit", "hit"),
        Guard, new("death", "death", "death", Rest: Pause), new("rise", "death", "death", Blend: 0, Backwards: true),
    ];

    private AnimationPlayer _model = null!;
    private AnimationPlayer _lantern = null!;
    private Node3D _player = null!;
    private Vector3 _home;
    private float _homeYaw;
    private double _seconds;
    private double _length;
    private int _index;

    private enum Way
    {
        Still,
        Ahead,
        Sweep,
        Home,
    }

    /// <summary>La mossa in corso; a schermo è la chiave <c>debug.boss.</c> con questo nome.</summary>
    public string Current => Round[_index].Name;

    /// <summary>I giri finiti.</summary>
    public int Rounds { get; private set; }

    public AnimationPlayer ModelPlayer => _model;

    public AnimationPlayer LanternPlayer => _lantern;

    public Label Line => GetNode<Label>("Overlay/Line");

    /// <summary>
    /// Lo fa comparire nella scena di prova davanti a <paramref name="player"/>, verso <paramref name="yaw"/>, rivolto verso di lui.
    /// <c>null</c> se lì intorno non c'è un punto in cui ci sta.
    /// </summary>
    public static BossPreview? Appear(Node3D place, CharacterBody3D player, float yaw)
    {
        var boss = GameScenes.Instantiate<BossPreview>(Scene);
        var shape = boss.GetNode<CollisionShape3D>("Collision");
        if (Spot(player, yaw, shape) is not { } at)
        {
            boss.Free();
            return null;
        }

        var away = at - player.GlobalPosition;
        (boss._home, boss._homeYaw, boss._player) = (at, Mathf.Atan2(away.X, away.Z), player);
        boss.Name = NodeName;
        boss.Position = at;
        boss.Rotation = Vector3.Up * boss._homeYaw;
        place.AddChild(boss);
        return boss;
    }

    public override void _Ready()
    {
        _model = GetNode<AnimationPlayer>("Figure/Model/AnimationPlayer");
        _lantern = GetNode<AnimationPlayer>("Figure/Lantern");
        Begin(0);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (GlobalPosition.DistanceTo(_player.GlobalPosition) > MostAway)
        {
            QueueFree();
            return;
        }

        Step(delta);
    }

    /// <summary>Un passo di fisica del giro.</summary>
    public void Step(double delta)
    {
        var before = _seconds;
        _seconds += delta;
        var isHome = false;
        var along = Vector3.Zero;
        switch (Round[_index].Way)
        {
            case Way.Ahead:
                along = -GlobalBasis.Z * WalkSpeed;
                break;
            case Way.Sweep:
                // Solo la parte del passo che sta fra i due istanti: così sono 3 m giusti.
                along = -GlobalBasis.Z * SweepSpeed * (float)(Mathf.Max(0, Mathf.Min(_seconds, SweepTo) - Mathf.Max(before, SweepFrom)) / delta);
                break;
            case Way.Home:
                isHome = TurnHome((float)delta, out along);
                break;
        }

        Velocity = new Vector3(along.X, IsOnFloor() ? 0f : Velocity.Y - (Gravity * (float)delta), along.Z);
        MoveAndSlide();
        if (isHome || _seconds >= _length)
        {
            if (Round[_index].Way == Way.Home)
            {
                (Position, Rotation) = (_home, Vector3.Up * _homeYaw);
            }

            Begin((_index + 1) % Round.Length);
        }
    }

    // Si gira verso il suo posto, ci va, e si rigira com'era. Vero quando ha finito.
    private bool TurnHome(float delta, out Vector3 along)
    {
        along = Vector3.Zero;
        var way = (_home - Position) with { Y = 0f };
        var isThere = way.Length() < Near;
        var wanted = isThere ? _homeYaw : Mathf.Atan2(-way.X, -way.Z);
        Rotation = Vector3.Up * Mathf.RotateToward(Rotation.Y, wanted, TurnSpeed * delta);
        var isTurned = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, wanted)) < Near;
        if (!isThere && isTurned)
        {
            along = way.Normalized() * Mathf.Min(WalkSpeed, way.Length() / delta);
        }

        return isThere && isTurned;
    }

    private void Begin(int index)
    {
        if (index < _index)
        {
            Rounds++;
        }

        // Le due animazioni partono e si interrompono insieme. La luce cambia colore dal primo istante: non si mescola mai.
        var move = Round[_index = index];
        var speed = move.Backwards ? -1f : 1f;
        _seconds = 0;
        _length = move.Seconds ?? (_model.GetAnimation(move.Model).Length + move.Rest);
        _model.Play(move.Model, move.Blend, speed, move.Backwards);
        _lantern.Play(move.Lantern, 0, speed, move.Backwards);
        if (move.Backwards)
        {
            // Quella della luce può durare di più, per gli ultimi effetti: all'indietro partono dallo stesso istante.
            _lantern.Seek(_model.CurrentAnimationLength);
        }

        Line.Text = $"debug.boss.{move.Name}";
    }

    // Un punto in piano in cui ci sta, che da qui si vede: meglio se ha anche la strada per le sue mosse.
    private static Vector3? Spot(CharacterBody3D player, float yaw, CollisionShape3D body)
    {
        var space = player.GetWorld3D().DirectSpaceState;
        var feet = player.GlobalPosition;
        var eyes = feet + (Vector3.Up * EyeHeight);
        var spots =
            from needsRun in new[] { true, false }
            from distance in Distances
            from side in SideDegrees
            let ahead = Vector3.Forward.Rotated(Vector3.Up, yaw + Mathf.DegToRad(side))
            let over = eyes + (ahead * distance)
            where Hit(eyes, over).Count == 0
            let ground = Hit(over, over + (Vector3.Down * GroundDepth))
            where ground.Count > 0 && ground["normal"].AsVector3().Y > FlatUp
            let at = ground["position"].AsVector3()
            let room = new PhysicsShapeQueryParameters3D
            {
                Shape = body.Shape,
                Transform = new Transform3D(Basis.Identity, at + body.Position + (Vector3.Up * OverGround)),
                CollisionMask = Solid,
                Exclude = [player.GetRid()],
                Motion = ahead * -Mathf.Min(Run, distance),
            }
            where space.IntersectShape(room, 1).Count == 0 && (!needsRun || space.CastMotion(room)[0] >= 1f)
            select (Vector3?)at;
        return spots.FirstOrDefault();

        Godot.Collections.Dictionary Hit(Vector3 from, Vector3 to) =>
            space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, Solid, [player.GetRid()]));
    }

    // Una mossa: le due animazioni, quanto dura (senza, quanto quella del modello più `Rest` fermo sull'ultima posa) e come si sposta.
    private sealed record Move(string Name, string Model, string Lantern, double? Seconds = null, Way Way = Way.Still, double Blend = Blend, double Rest = 0, bool Backwards = false);
}
