using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Net;

namespace Sanzen.World;

/// <summary>
/// Gli effetti a cubetti delle abilità di classe e dei loro stati (SNZ-374, docs/ABILITA_CLASSE.md §2.5-§5, <c>asset/ELENCO.md</c> «Le abilità di classe»), su
/// ogni PC. Col gesto di un'abilità parte il suo <see cref="AbilityDef.GestureEffect"/> sul corpo di chi la usa (la scia del turbine), e all'arrivo di un balzo
/// il suo <see cref="AbilityDef.LandingEffect"/> nel mondo, dove tocca terra (l'onda): lo chiamano il personaggio di qui e le pedine degli altri, quando
/// mostrano il gesto (<see cref="Show"/>). A ogni fotogramma, dagli stati che dice chi decide: le fiammelle su chi brucia, il ghiaccio ai piedi e sul corpo di
/// chi è congelato, che sciolto va in pezzi, e il filo dorato fra chi protegge e il compagno protetto. Solo presentazione: le regole sono in Sanzen.Core, e
/// niente passa in rete. I nodi si fanno una volta, in <see cref="_Ready"/>: un fotogramma non crea memoria. Le misure e i file stanno nella scena.
/// </summary>
public partial class AbilityLooks : Node3D
{
    /// <summary>La scena.</summary>
    public const string Scene = "res://scenes/visual/ability_looks.tscn";

    /// <summary>Il nome del nodo nella scena del luogo.</summary>
    public const string NodeName = "AbilityLooks";

    /// <summary>Il gruppo, per chi lo cerca dal corpo.</summary>
    public const string Group = "ability_looks";

    private const string EffectFolder = "res://asset/effetti/";
    private const string EffectExtension = ".tres";

    private static readonly NodePath MatchPath = "../Match";
    private static readonly StringName TempoName = "tempo";

    private readonly Dictionary<string, Effect> _effects = [];
    private Burst[] _bursts = [];
    private MultiMeshInstance3D[] _flames = [];
    private MultiMeshInstance3D[] _threads = [];
    private Node3D[] _ice = [];
    private Frozen[] _wasFrozen = [];
    private Frozen[] _nowFrozen = [];
    private int _wasCount;
    private ShardSwarm _shards = null!;
    private ShardSwarm _dust = null!;
    private ContentDb? _content;
    private double _clock;

    /// <summary>Le fiammelle di chi brucia, in ciclo.</summary>
    [Export]
    public MultiMesh? Flames { get; set; }

    /// <summary>Quanto dura un giro delle fiammelle, in secondi.</summary>
    [Export]
    public float FlamesCycle { get; set; }

    /// <summary>Il filo dorato, lungo un metro verso −Z, in ciclo.</summary>
    [Export]
    public MultiMesh? Thread { get; set; }

    /// <summary>Quanto dura un giro del filo, in secondi.</summary>
    [Export]
    public float ThreadCycle { get; set; }

    /// <summary>A che altezza dai piedi va il filo, da petto a petto, in metri.</summary>
    [Export]
    public float ThreadHeight { get; set; }

    /// <summary>Il ghiaccio ai piedi del congelato.</summary>
    [Export]
    public PackedScene? IceFeet { get; set; }

    /// <summary>La crosta di cristalli sul corpo del congelato.</summary>
    [Export]
    public PackedScene? IceCrust { get; set; }

    /// <summary>La scala dei modelli del ghiaccio su un corpo alto <see cref="BodyHeight"/>.</summary>
    [Export]
    public float IceScale { get; set; }

    /// <summary>Dove sta la crosta sul corpo alto <see cref="BodyHeight"/>, in metri dai piedi: le spalle, la schiena, la testa.</summary>
    [Export]
    public Vector3[] CrustSpots { get; set; } = [];

    /// <summary>L'altezza del corpo per cui sono fatti le fiammelle e il ghiaccio (un personaggio), in metri: un corpo più piccolo li stringe.</summary>
    [Export]
    public float BodyHeight { get; set; }

    /// <summary>Quanto è alto un corpo per l'altezza dei suoi occhi.</summary>
    [Export]
    public float HeightPerEyes { get; set; }

    /// <summary>Quanti dello stesso tipo insieme, al più: fiammelle, ghiacci, fili.</summary>
    [Export]
    public int Most { get; set; }

    /// <summary>Quanti effetti di un gesto o di un arrivo insieme, al più.</summary>
    [Export]
    public int MostBursts { get; set; }

    /// <summary>
    /// Per quanti secondi resta acceso il nodo di un effetto di un gesto o di un arrivo: quanto dura il più lungo (l'onda). Un cubetto già spento non si
    /// vede, e il motore senza grafica delle prove non sa dire quanto vive.
    /// </summary>
    [Export]
    public float BurstSeconds { get; set; }

    /// <summary>Lo spazio in cui stanno i cubetti di un effetto, attorno al suo nodo, per non tagliarlo fuori dalla camera.</summary>
    [Export]
    public Aabb Bounds { get; set; }

    /// <summary>I pezzi del ghiaccio che si rompe, su un corpo alto <see cref="BodyHeight"/>.</summary>
    [Export]
    public int ShatterPieces { get; set; }

    /// <summary>I cubetti di polvere di brina del ghiaccio che si rompe.</summary>
    [Export]
    public int ShatterDust { get; set; }

    /// <summary>Quanto durano i pezzi, in secondi; la polvere la metà.</summary>
    [Export]
    public float ShatterSeconds { get; set; }

    /// <summary>A che forza schizzano i pezzi, in metri al secondo.</summary>
    [Export]
    public float ShatterSpeed { get; set; }

    /// <summary>Il lato di un pezzo, in metri; la polvere è la metà.</summary>
    [Export]
    public float ShatterSize { get; set; }

    /// <summary>I colori dei pezzi, quelli più usati dei modelli del ghiaccio.</summary>
    [Export]
    public Color[] IceColors { get; set; } = [];

    /// <summary>Il colore della polvere di brina.</summary>
    [Export]
    public Color FrostDust { get; set; }

    /// <summary>I nemici del luogo.</summary>
    public EnemyPack? Pack { get; set; }

    /// <summary>Il personaggio di questo PC.</summary>
    public PlayerController? Player { get; set; }

    /// <summary>Chi l'ha in scena: quello del luogo di <paramref name="node"/>; <c>null</c> se non c'è.</summary>
    public static AbilityLooks? Of(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Group) as AbilityLooks : null;

    public override void _Ready()
    {
        AddToGroup(Group);
        _flames = Copies("Flames", Flames);
        _threads = Copies("Threads", Thread);
        _bursts = new Burst[MostBursts];
        var bursts = Container("Bursts");
        for (var index = 0; index < _bursts.Length; index++)
        {
            _bursts[index].Node = Copy(bursts, null);
        }

        var ice = Container("Ice");
        _ice = new Node3D[Most];
        for (var index = 0; index < _ice.Length; index++)
        {
            var block = new Node3D { Visible = false };
            if (IceFeet?.Instantiate<Node3D>() is { } feet)
            {
                feet.Scale = Vector3.One * IceScale;
                block.AddChild(feet);
            }

            for (var spot = 0; spot < CrustSpots.Length; spot++)
            {
                if (IceCrust?.Instantiate<Node3D>() is { } crust)
                {
                    (crust.Position, crust.Scale) = (CrustSpots[spot], Vector3.One * IceScale);
                    block.AddChild(crust);
                }
            }

            ice.AddChild(block);
            _ice[index] = block;
        }

        (_wasFrozen, _nowFrozen) = (new Frozen[Most], new Frozen[Most]);
        (_shards, _dust) = (GetNode<ShardSwarm>("Shards"), GetNode<ShardSwarm>("Dust"));
    }

    /// <summary>I dati: gli effetti dei gesti e degli arrivi si leggono adesso, sotto «Caricamento…», e non quando partono.</summary>
    public void Bind(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
        foreach (var ability in content.Abilities.All)
        {
            EffectOf(ability.GestureEffect);
            EffectOf(ability.LandingEffect);
        }
    }

    /// <summary>
    /// <paramref name="body"/> mostra il gesto di <paramref name="abilityId"/>: il suo effetto parte adesso sul corpo, e quello dell'arrivo, se è un balzo, alla
    /// fine del balzo in <paramref name="landing"/>. Senza, l'arrivo lo dice l'<see cref="AbilityCaster"/> del corpo: quello deciso qui, o per la pedina di
    /// un altro il balzo visto da qui, con la mira che ha detto l'ospite.
    /// </summary>
    public void Show(Node3D body, AbilityId abilityId, Vector3? landing = null)
    {
        if (_content is null || !_content.Abilities.TryGet(abilityId, out var ability))
        {
            return;
        }

        if (EffectOf(ability.GestureEffect) is { } gesture)
        {
            Start(gesture, body, 0, landing, follows: true, ability);
        }

        if (EffectOf(ability.LandingEffect) is { } wave)
        {
            Start(wave, body, ability.DurationSeconds, landing, follows: false, ability);
        }
    }

    /// <summary>
    /// Per la preparazione di un luogo: le fiammelle, un ghiaccio e un pezzo fermi dove sta il nodo, così il primo disegno non è mentre si gioca. Non
    /// mostra più niente da sé, e chi cerca gli effetti del luogo non lo trova.
    /// </summary>
    public void ShowSample()
    {
        RemoveFromGroup(Group);
        SetProcess(false);
        var at = GlobalPosition;
        Place(_flames[0], at, 1f, FlamesCycle / 2f);
        (_ice[0].Visible, _ice[0].GlobalTransform) = (true, new Transform3D(Basis.Identity, at));
        _shards.ShowSample(IceColors.Length > 0 ? IceColors[0] : FrostDust);
        _dust.ShowSample(FrostDust);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        ShowBursts(delta);
        var (flames, ice, frozen) = (0, 0, 0);
        if (Pack is { } pack && IsInstanceValid(pack))
        {
            var enemies = pack.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (!IsInstanceValid(enemy) || enemy.IsDying || enemy.Combatant?.Statuses is not { } statuses || (!statuses.IsBurning && !statuses.IsFrozen))
                {
                    continue;
                }

                var (at, size) = (enemy.GlobalPosition, SizeOf(enemy));
                if (statuses.IsBurning && flames < _flames.Length)
                {
                    Place(_flames[flames++], at, size, Cycle(FlamesCycle));
                }

                if (statuses.IsFrozen && ice < _ice.Length)
                {
                    var block = _ice[ice++];
                    (block.Visible, block.GlobalTransform) = (true, new Transform3D(Basis.FromScale(Vector3.One * size), at));
                    _nowFrozen[frozen++] = new Frozen(enemy.Combatant.Id, at, size);
                }
            }
        }

        Hide(_flames, flames);
        for (; ice < _ice.Length; ice++)
        {
            _ice[ice].Visible = false;
        }

        Melt(frozen);
        Hide(_threads, ShowThreads());
    }

    // Chi era congelato e adesso non lo è più: il suo ghiaccio va in pezzi dove stava.
    private void Melt(int frozen)
    {
        for (var was = 0; was < _wasCount; was++)
        {
            var still = false;
            for (var now = 0; now < frozen && !still; now++)
            {
                still = _nowFrozen[now].Id == _wasFrozen[was].Id;
            }

            if (!still)
            {
                Shatter(_wasFrozen[was].At, _wasFrozen[was].Size);
            }
        }

        (_wasFrozen, _nowFrozen, _wasCount) = (_nowFrozen, _wasFrozen, frozen);
    }

    private void Shatter(Vector3 at, float size)
    {
        if (IceColors.Length == 0)
        {
            return;
        }

        var (height, wide) = (BodyHeight * size, BodyHeight * size * 0.25f);
        for (var left = Mathf.RoundToInt(ShatterPieces * _shards.Share); left > 0; left--)
        {
            var away = new Vector3(_shards.Dice(), 0f, _shards.Dice());
            away = away.IsZeroApprox() ? Vector3.Forward : away.Normalized();
            var from = at + (away * wide * Mathf.Abs(_shards.Dice())) + (Vector3.Up * height * 0.5f * (_shards.Dice() + 1f));
            var velocity = (away * ShatterSpeed * (0.6f + (0.4f * _shards.Dice()))) + (Vector3.Up * ShatterSpeed * (0.75f + (0.25f * _shards.Dice())));
            var color = IceColors[Mathf.Clamp((int)((_shards.Dice() + 1f) / 2f * IceColors.Length), 0, IceColors.Length - 1)];
            _shards.Emit(from, velocity, at.Y, Vector3.One * ShatterSize * (0.85f + (0.15f * _shards.Dice())), color, ShatterSeconds * (0.85f + (0.15f * _shards.Dice())));
        }

        for (var left = Mathf.RoundToInt(ShatterDust * _dust.Share); left > 0; left--)
        {
            var away = new Vector3(_dust.Dice(), 0f, _dust.Dice());
            away = away.IsZeroApprox() ? Vector3.Forward : away.Normalized();
            var from = at + (away * wide * Mathf.Abs(_dust.Dice())) + (Vector3.Up * height * 0.25f * (_dust.Dice() + 1f));
            var velocity = (away * ShatterSpeed * 0.3f * (0.6f + (0.4f * _dust.Dice()))) + (Vector3.Up * ShatterSpeed * 0.15f * (1f + _dust.Dice()));
            _dust.Emit(from, velocity, at.Y, Vector3.One * ShatterSize * 0.5f, FrostDust, ShatterSeconds * 0.5f * (0.85f + (0.15f * _dust.Dice())));
        }
    }

    // Il filo fra chi protegge e il compagno protetto: dal petto dell'uno a quello dell'altro.
    private int ShowThreads()
    {
        if (Player is not { } player || !IsInstanceValid(player) || GetNodeOrNull<MatchSync>(MatchPath) is not { } match)
        {
            return 0;
        }

        var (shown, own, present) = (0, player.Combat.Combatant, match.Present);
        for (var index = 0; index < present.Count && shown < _threads.Length; index++)
        {
            var id = present[index].CharacterId;
            var statuses = own?.Id == id ? own.Statuses : match.Combat?.StatusesOf(id);
            if (statuses is not { IsSheltered: true, ShelteredBy: { } guardian } || guardian == id
                || BodyOf(match, player, id) is not { } sheltered || BodyOf(match, player, guardian) is not { } warding)
            {
                continue;
            }

            var (from, to) = (warding.GlobalPosition + (Vector3.Up * ThreadHeight), sheltered.GlobalPosition + (Vector3.Up * ThreadHeight));
            var way = to - from;
            var length = way.Length();
            if (((way with { Y = 0f }).Length()) < 0.05f)
            {
                continue;
            }

            var look = Basis.LookingAt(way / length, Vector3.Up);
            var thread = _threads[shown++];
            (thread.Visible, thread.GlobalTransform) = (true, new Transform3D(new Basis(look.Column0, look.Column1, look.Column2 * length), from));
            thread.SetInstanceShaderParameter(TempoName, Cycle(ThreadCycle));
        }

        return shown;
    }

    // Il corpo di un personaggio presente: quello di qui, o la sua pedina.
    private static Node3D? BodyOf(MatchSync match, PlayerController player, Guid id)
    {
        if (player.Combat.Combatant?.Id == id)
        {
            return player;
        }

        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            if (present[index].CharacterId == id && match.Avatars.TryGetValue(present[index].Peer, out var pawn) && pawn.Visible)
            {
                return pawn;
            }
        }

        return null;
    }

    // Gli effetti dei gesti e degli arrivi: dove sono, quanto sono andati avanti, e quando finiscono.
    private void ShowBursts(double delta)
    {
        for (var index = 0; index < _bursts.Length; index++)
        {
            ref var burst = ref _bursts[index];
            if (burst.Effect is null)
            {
                continue;
            }

            if (burst.Waits && !Resolve(ref burst))
            {
                (burst.Effect, burst.Body, burst.Node.Visible) = (null, null, false);
                continue;
            }

            burst.Elapsed += delta;
            var tempo = burst.Elapsed - burst.Delay;
            var body = burst.Body is { } owner && IsInstanceValid(owner) ? owner : null;
            if (tempo >= BurstSeconds || (burst.Follows && body is null))
            {
                (burst.Effect, burst.Body, burst.Node.Visible) = (null, null, false);
                continue;
            }

            if (tempo < 0)
            {
                burst.Node.Visible = false;
                continue;
            }

            var at = burst.Follows ? body!.GlobalPosition : burst.At;
            var yaw = burst.Follows ? body!.GlobalRotation.Y : burst.Yaw;
            (burst.Node.Visible, burst.Node.GlobalTransform) = (true, new Transform3D(new Basis(Vector3.Up, yaw), at));
            burst.Node.SetInstanceShaderParameter(TempoName, (float)tempo);
        }
    }

    private void Start(Effect effect, Node3D body, double delay, Vector3? landing, bool follows, AbilityDef ability)
    {
        var free = -1;
        for (var index = 0; index < _bursts.Length && free < 0; index++)
        {
            free = _bursts[index].Effect is null ? index : -1;
        }

        if (free < 0)
        {
            return;
        }

        ref var burst = ref _bursts[free];
        (burst.Effect, burst.Body, burst.Ability, burst.Elapsed, burst.Delay, burst.Follows) = (effect, body, ability, 0, delay, follows);
        (burst.At, burst.Yaw, burst.Waits) = (landing ?? body.GlobalPosition, body.GlobalRotation.Y, !follows && landing is null);
        burst.Node.Multimesh = effect.Copies;
        burst.Node.Visible = false;
    }

    // L'arrivo di un balzo che non è deciso qui, al primo fotogramma dopo il gesto, quando la mira dell'ospite è arrivata e la pedina è ancora dove è
    // partita: quello deciso qui per la pedina di un client, o il balzo visto da qui. Falso se non si sa.
    private bool Resolve(ref Burst burst)
    {
        burst.Waits = false;
        if (burst.Body is not { } body || !IsInstanceValid(body) || body.GetNodeOrNull<AbilityCaster>("AbilityCaster") is not { } caster || burst.Ability is not { } ability)
        {
            return false;
        }

        if (caster.Caster is not null && caster.Landing is { } decided)
        {
            burst.At = decided;
            return true;
        }

        if (caster.ShownAim is not { } aim || GetNodeOrNull<MatchSync>(MatchPath) is not { } match || GetTree().GetFirstNodeInGroup(LeapScout.Group) is not LeapScout scout)
        {
            return false;
        }

        var leaper = Guid.Empty;
        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            if (match.Avatars.TryGetValue(present[index].Peer, out var pawn) && pawn == body)
            {
                leaper = present[index].CharacterId;
            }
        }

        var landing = scout.Plan(leaper, body.GlobalPosition, aim.Yaw, ability.Targeting).Landing;
        burst.At = new Vector3(landing.X, landing.Y, landing.Z);
        return true;
    }

    private float SizeOf(Enemy enemy) => BodyHeight > 0 ? Mathf.Clamp((enemy.Eyes.Y - enemy.GlobalPosition.Y) * HeightPerEyes / BodyHeight, 0.25f, 4f) : 1f;

    private float Cycle(float seconds) => seconds > 0 ? (float)(_clock % seconds) : 0f;

    private static void Place(MultiMeshInstance3D copy, Vector3 at, float size, float tempo)
    {
        (copy.Visible, copy.GlobalTransform) = (true, new Transform3D(Basis.FromScale(Vector3.One * size), at));
        copy.SetInstanceShaderParameter(TempoName, tempo);
    }

    private static void Hide(MultiMeshInstance3D[] copies, int from)
    {
        for (var index = from; index < copies.Length; index++)
        {
            copies[index].Visible = false;
        }
    }

    private MultiMeshInstance3D[] Copies(string name, MultiMesh? copies)
    {
        var container = Container(name);
        var made = new MultiMeshInstance3D[Most];
        for (var index = 0; index < made.Length; index++)
        {
            made[index] = Copy(container, copies);
        }

        return made;
    }

    private Node3D Container(string name)
    {
        var container = new Node3D { Name = name };
        AddChild(container);
        return container;
    }

    private MultiMeshInstance3D Copy(Node3D container, MultiMesh? copies)
    {
        var copy = new MultiMeshInstance3D
        {
            Multimesh = copies,
            CustomAabb = Bounds,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled,
            TopLevel = true,
            Visible = false,
        };
        container.AddChild(copy);
        copy.SetInstanceShaderParameter(TempoName, -1f);
        return copy;
    }

    // Un effetto dei dati, letto una volta.
    private Effect? EffectOf(string? name)
    {
        if (name is null)
        {
            return null;
        }

        if (_effects.TryGetValue(name, out var known))
        {
            return known;
        }

        var path = EffectFolder + name + EffectExtension;
        Effect? effect = null;
        if (ResourceLoader.Exists(path) && ResourceLoader.Load(path) is MultiMesh copies)
        {
            effect = new Effect(copies);
        }
        else
        {
            GD.PushWarning($"[Sanzen] effetti delle abilità: {path} non c'è");
        }

        _effects[name] = effect!;
        return effect;
    }

    private sealed record Effect(MultiMesh Copies);

    private readonly record struct Frozen(Guid Id, Vector3 At, float Size);

    private struct Burst
    {
        public MultiMeshInstance3D Node;
        public Effect? Effect;
        public Node3D? Body;
        public AbilityDef? Ability;
        public double Elapsed;
        public double Delay;
        public bool Follows;
        public bool Waits;
        public Vector3 At;
        public float Yaw;
    }
}
