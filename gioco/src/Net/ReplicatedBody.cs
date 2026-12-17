using System;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Il componente di rete di un'entità mobile (T-010, ARCHITETTURA §6.3): sta sotto la radice
/// dell'entità, accanto al suo <see cref="MultiplayerSynchronizer"/>, che replica <see cref="NetState"/>
/// (istante, posizione, imbardata, se il corpo è basso, lo slancio, se è per aria, se ha l'arma estratta) a 20 Hz ai peer a cui il filtro la rende visibile; lo stesso filtro
/// decide anche se l'entità nasce o sparisce per quel peer (T-059). Quattro modi:
/// <list type="bullet">
/// <item><see cref="BodyMode.Source"/>, sull'ospite: la radice la muove la logica dell'ospite (o segue il
/// personaggio locale, <see cref="FollowTarget"/>), e il componente pubblica a ogni passo della fisica;</item>
/// <item><see cref="BodyMode.Fed"/>, sull'ospite: gli stati arrivano da fuori (il personaggio di un client,
/// già controllato) con <see cref="Feed"/>, e l'ospite lo mostra come un client;</item>
/// <item><see cref="BodyMode.Remote"/>, sul client: gli stati ricevuti vanno in un
/// <see cref="InterpolationBuffer"/> e la radice si mostra 100 ms indietro, interpolata.</item>
/// <item><see cref="BodyMode.Still"/>, su tutti: l'entità non si muove, e il sincronizzatore serve solo al
/// filtro di chi la vede; la posizione arriva con la nascita.</item>
/// </list>
/// Un'entità che porta un segno (<see cref="IShownMark"/>: l'icona dell'attenzione di un nemico, SNZ-234) ha in più <see cref="NetMark"/>, un byte
/// che lo stesso sincronizzatore manda solo quando cambia, al più a 20 Hz, e con la nascita a chi la vede comparire.
/// Gli stati pubblicati restano nel registro (<see cref="History"/>): una prova controlla così che ciò che
/// ha un client sia proprio ciò che l'ospite ha deciso. Nessuna regola qui: solo stato e presentazione.
/// </summary>
public partial class ReplicatedBody : Node
{
    public const string NodeName = "NetBody";
    public const string SyncName = "NetSync";
    private const int StateLength = 12;

    private readonly InterpolationBuffer _history = new();
    private readonly PlaybackClock _clock = new();
    private double[] _netState = [];
    private byte _netMark;

    /// <summary>Lo stato replicato: istante (ms dell'ospite), x, y, z, imbardata, 1 se è accovacciato (SNZ-112), il numero dello slancio (SNZ-119), 1 se è per aria, quanti salti ha fatto (SNZ-118), 1 se ha l'arma estratta e 1 se tiene lo scudo alzato (SNZ-190).</summary>
    [Export]
    public double[] NetState
    {
        get => _netState;
        set
        {
            _netState = value ?? [];
            if (Mode == BodyMode.Remote)
            {
                Receive(_netState);
            }
        }
    }

    /// <summary>Il segno dell'entità (<see cref="IShownMark"/>), in un byte: si replica solo quando cambia (SNZ-234).</summary>
    [Export]
    public byte NetMark
    {
        get => _netMark;
        set
        {
            _netMark = value;
            if (Mode == BodyMode.Remote && GetParent() is IShownMark shown)
            {
                shown.Mark = value;
            }
        }
    }

    public BodyMode Mode { get; set; } = BodyMode.Remote;

    /// <summary>In <see cref="BodyMode.Source"/>: il nodo che la radice copia prima di pubblicare (il personaggio locale dell'ospite).</summary>
    public Node3D? FollowTarget { get; set; }

    /// <summary>Gli stati pubblicati (ospite) o ricevuti (client), del passato recente.</summary>
    public InterpolationBuffer History => _history;

    private Node3D Root => GetParent<Node3D>();

    /// <summary>L'orologio delle prove e dell'ospite: millisecondi da quando il processo è partito.</summary>
    public static long Now => (long)Time.GetTicksMsec();

    /// <summary>
    /// Mette sotto <paramref name="root"/> il componente e il suo sincronizzatore, col filtro di
    /// visibilità per peer <paramref name="visibleTo"/> (usato solo dall'ospite).
    /// </summary>
    public static ReplicatedBody Attach(Node3D root, Func<int, bool> visibleTo, BodyMode mode)
    {
        var body = new ReplicatedBody { Name = NodeName, Mode = mode };
        root.AddChild(body);

        var config = new SceneReplicationConfig();
        var state = new NodePath($"{NodeName}:{PropertyName.NetState}");
        config.AddProperty(state);
        config.PropertySetSpawn(state, true);
        config.PropertySetReplicationMode(state, mode == BodyMode.Still ? SceneReplicationConfig.ReplicationMode.Never : SceneReplicationConfig.ReplicationMode.Always);
        if (root is IShownMark)
        {
            // Il segno: con la nascita, poi solo quando cambia (SNZ-234).
            var mark = new NodePath($"{NodeName}:{PropertyName.NetMark}");
            config.AddProperty(mark);
            config.PropertySetSpawn(mark, true);
            config.PropertySetReplicationMode(mark, mode == BodyMode.Still ? SceneReplicationConfig.ReplicationMode.Never : SceneReplicationConfig.ReplicationMode.OnChange);
        }

        var sync = new MultiplayerSynchronizer
        {
            Name = SyncName,
            RootPath = new NodePath(".."),
            ReplicationConfig = config,
            ReplicationInterval = NetTiming.StateIntervalSec,
            DeltaInterval = NetTiming.StateIntervalSec,
        };
        sync.AddVisibilityFilter(Callable.From<int, bool>(peer => visibleTo(peer)));
        root.AddChild(sync);
        return body;
    }

    /// <summary>Sull'ospite: pubblica lo stato attuale della radice.</summary>
    public void PublishCurrent()
    {
        var root = Root;
        var avatar = root as PlayerAvatar;
        if (root is IShownMark shown)
        {
            _netMark = shown.Mark;
        }

        Publish(new BodyState(Now, root.Position.X, root.Position.Y, root.Position.Z, root.Rotation.Y, avatar?.IsLow ?? false, avatar?.Impulse ?? ImpulseKind.None, avatar?.IsAirborne ?? false, avatar?.Jumps ?? (root as IShownGestures)?.Gestures ?? 0, avatar?.IsWeaponDrawn ?? false, avatar?.IsGuarding ?? false, avatar?.IsReadingMap ?? false));
    }

    /// <summary>Sull'ospite, in <see cref="BodyMode.Fed"/>: uno stato accettato, che diventa quello di tutti.</summary>
    public void Feed(BodyState state) => Publish(state with { Stamp = Now });

    public override void _PhysicsProcess(double delta)
    {
        if (Mode != BodyMode.Source)
        {
            return;
        }

        var root = Root;
        if (FollowTarget is { } target && IsInstanceValid(target))
        {
            root.Position = target.GlobalPosition;
            root.Rotation = new Vector3(0f, target.GlobalRotation.Y, 0f);
            if (root is PlayerAvatar avatar && target is PlayerController player)
            {
                avatar.IsLow = player.IsLow;
                avatar.Impulse = player.Impulse;
                (avatar.IsAirborne, avatar.Jumps, avatar.IsWeaponDrawn, avatar.IsGuarding, avatar.IsReadingMap) = (player.IsAirborne, player.Jumps, player.Animator.IsWeaponDrawn, player.Combat.IsGuarding, player.ReadsMap);
            }
        }

        PublishCurrent();
    }

    public override void _Process(double delta)
    {
        if (Mode is BodyMode.Source or BodyMode.Still || _clock.RenderStamp(Now) is not { } stamp || _history.Sample(stamp) is not { } shown)
        {
            return;
        }

        Show(shown);
    }

    private void Publish(BodyState state)
    {
        if (!_history.Add(state))
        {
            // Due passi nello stesso millisecondo: vale il primo.
            return;
        }

        _netState = [state.Stamp, state.X, state.Y, state.Z, state.Yaw, state.IsLow ? 1 : 0, (int)state.Impulse, state.IsAirborne ? 1 : 0, state.Jumps, state.IsDrawn ? 1 : 0, state.IsGuarding ? 1 : 0, state.IsReadingMap ? 1 : 0];
        if (Mode == BodyMode.Fed)
        {
            _clock.Observe(state.Stamp, state.Stamp);
        }
    }

    private void Receive(double[] values)
    {
        if (values.Length != StateLength)
        {
            return;
        }

        var first = _history.Count == 0;
        var state = new BodyState((long)values[0], (float)values[1], (float)values[2], (float)values[3], (float)values[4], values[5] > 0, (ImpulseKind)(int)values[6], values[7] > 0, (byte)(int)values[8], values[9] > 0, values[10] > 0, values[11] > 0);
        if (!_history.Add(state))
        {
            return;
        }

        _clock.Observe(state.Stamp, Now);
        if (first && GetParent() is Node3D)
        {
            // Lo stato della nascita: l'entità compare subito dove deve.
            Show(state);
        }
    }

    private void Show(BodyState state)
    {
        var root = Root;
        root.Position = new Vector3(state.X, state.Y, state.Z);
        root.Rotation = new Vector3(0f, state.Yaw, 0f);
        if (root is PlayerAvatar avatar)
        {
            avatar.IsLow = state.IsLow;
            avatar.Impulse = state.Impulse;
            (avatar.IsAirborne, avatar.Jumps, avatar.IsWeaponDrawn, avatar.IsGuarding, avatar.IsReadingMap) = (state.IsAirborne, state.Jumps, state.IsDrawn, state.IsGuarding, state.IsReadingMap);
        }
        else if (root is IShownGestures shown)
        {
            // Un nemico (SNZ-21): il posto dei salti porta i suoi gesti.
            shown.Gestures = state.Jumps;
        }
    }
}
