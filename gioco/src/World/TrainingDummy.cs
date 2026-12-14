using System;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.World;

/// <summary>
/// Il manichino d'allenamento (SNZ-134): un pezzo di un luogo che si colpisce come un nemico e non muore mai
/// (<see cref="TrainingTarget"/>). A ogni colpo si piega dalla parte da cui arriva e perde qualche filo di paglia, su ogni PC e
/// coi messaggi che ci sono già: solo aspetto. A riposo dondola appena, solo se è sullo schermo e vicino; se no è fermo, senza animazione né fotogrammi suoi.
/// <para>La reazione comincia da <see cref="Hit(Vector3, Vector3)"/>: oggi quando il colpo è deciso, e chi vorrà l'istante del
/// contatto chiama quella.</para>
/// </summary>
public partial class TrainingDummy : Node3D
{
    // Come li chiama il modello, nell'ordine di HitSide. AnimationPlayer non ricomincia l'animazione che sta già andando e non la
    // sfuma in sé stessa: le stesse animazioni hanno due nomi, e i colpi li usano a turno.
    private const string Again = "again";
    private static readonly StringName[] First = ["hit_front", "hit_back", "hit_left", "hit_right"];
    private static readonly StringName[] Second = [$"{Again}/hit_front", $"{Again}/hit_back", $"{Again}/hit_left", $"{Again}/hit_right"];

    private static readonly StringName Sway = "idle";

    private Simulation? _simulation;
    private GameEvents? _events;
    private Func<Guid, Vector3?>? _placeOf;
    private AnimationPlayer _player = null!;
    private CubeSwarm _straw = null!;
    private bool _isAgain;
    private bool _isSwaying;

    /// <summary>In quanto la posa di adesso sfuma nel colpo nuovo, in secondi.</summary>
    [Export]
    public double BlendSeconds { get; set; }

    /// <summary>Entro quanti metri dalla camera dondola, e in quanto ci torna dopo un colpo, in secondi.</summary>
    [Export]
    public float SwayDistance { get; set; }

    [Export]
    public double SwayBlendSeconds { get; set; }

    /// <summary>Quanto è largo il corpo di paglia, dal centro, e a che altezza arriva un colpo, in metri.</summary>
    [Export]
    public float BodyRadius { get; set; }

    [Export]
    public float HitHeight { get; set; }

    /// <summary>Quanti fili volano a ogni colpo, e a che velocità, in metri al secondo.</summary>
    [Export]
    public int Straws { get; set; }

    [Export]
    public float StrawSpeed { get; set; }

    /// <summary>Il combattente di Sanzen.Core; <c>null</c> finché il luogo non entra in partita.</summary>
    public Combatant? Combatant { get; private set; }

    /// <summary>Quanti colpi ha mostrato.</summary>
    public int Hits { get; private set; }

    /// <summary>Da che parte è arrivato l'ultimo colpo.</summary>
    public HitSide LastSide { get; private set; }

    public CubeSwarm Straw => _straw;

    public AnimationPlayer Animation => _player;

    public override void _Ready()
    {
        _player = GetNode<AnimationPlayer>("Model/AnimationPlayer");
        _straw = GetNode<CubeSwarm>("Straw");
        using var known = _player.GetAnimationLibrary("");
        using var again = new AnimationLibrary();
        foreach (var name in First)
        {
            using var clip = known.GetAnimation(name);
            again.AddAnimation(name, clip);
        }

        _player.AddAnimationLibrary(Again, again);
        SetProcess(false);
        var screen = GetNode<VisibleOnScreenNotifier3D>("OnScreen");
        screen.ScreenEntered += () => SetProcess(true);
        screen.ScreenExited += () =>
        {
            SetProcess(false);
            StopSwaying();
        };
    }

    /// <summary>Solo mentre è sullo schermo: dondola se la camera è vicina e non sta reagendo a un colpo.</summary>
    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera || camera.GlobalPosition.DistanceSquaredTo(GlobalPosition) > SwayDistance * SwayDistance)
        {
            StopSwaying();
        }
        else if (!_player.IsPlaying())
        {
            _isSwaying = true;
            _player.Play(Sway, SwayBlendSeconds);
        }
    }

    // Resta nella posa in cui è, e da lì riprende.
    private void StopSwaying()
    {
        if (_isSwaying)
        {
            _isSwaying = false;
            _player.Pause();
        }
    }

    /// <summary>Da ora si colpisce: <paramref name="combatant"/> è il suo, e <paramref name="placeOf"/> dice dove si vede chi colpisce.</summary>
    public void Enter(Combatant combatant, Simulation simulation, GameEvents events, string locationId, Func<Guid, Vector3?> placeOf)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(events);
        (Combatant, _simulation, _events, _placeOf) = (combatant, simulation, events, placeOf);
        var at = GlobalPosition;
        combatant.MoveTo(locationId, new System.Numerics.Vector3(at.X, at.Y, at.Z));
        simulation.State.Combat.Add(combatant);
        GetNode<Hurtbox>("Hurtbox").Combatant = combatant;
        events.CombatantDamaged += OnDamaged;
    }

    public override void _ExitTree()
    {
        if (_events is not null && Combatant is not null)
        {
            _events.CombatantDamaged -= OnDamaged;
            _simulation!.State.Combat.Remove(Combatant.Id);
            _events = null;
        }
    }

    /// <summary>Un colpo di chi sta in <paramref name="from"/>: lo riceve sulla paglia, dalla sua parte.</summary>
    public void Hit(Vector3 from)
    {
        var towards = Flat(from - GlobalPosition);
        Hit(from, GlobalPosition + (towards * BodyRadius) + (Vector3.Up * HitHeight));
    }

    /// <summary>Un colpo di chi sta in <paramref name="from"/>, nel punto <paramref name="at"/>, adesso: la piega e la paglia.</summary>
    public void Hit(Vector3 from, Vector3 at)
    {
        var offset = from - GlobalPosition;
        LastSide = TrainingTarget.SideOf(GlobalRotation.Y, new CoreVector2(offset.X, offset.Z));
        Hits++;
        if (!IsVisibleInTree())
        {
            return; // il luogo di un altro: lì lo vede chi c'è
        }

        _isSwaying = false;
        _isAgain = !_isAgain;
        _player.Play((_isAgain ? Second : First)[(int)LastSide], BlendSeconds);
        Shed(at, Flat(offset));
    }

    private void Shed(Vector3 at, Vector3 outwards)
    {
        var count = Mathf.CeilToInt(Straws * _straw.Share);
        var side = outwards.Cross(Vector3.Up);
        for (var straw = 0; straw < count; straw++)
        {
            var velocity = (outwards * (1f + (0.5f * _straw.Dice()))) + (side * _straw.Dice()) + (Vector3.Up * (0.6f + (0.6f * _straw.Dice())));
            var along = new Vector3(_straw.Dice(), 0.5f * _straw.Dice(), 1.2f + _straw.Dice());
            _straw.Emit(at + (side * (0.12f * _straw.Dice())) + (Vector3.Up * (0.15f * _straw.Dice())), velocity * StrawSpeed, along, 1f + (0.3f * _straw.Dice()));
        }
    }

    // Verso chi colpisce, sul piano; chi gli sta addosso è davanti.
    private Vector3 Flat(Vector3 offset) => offset with { Y = 0f } is var flat && flat.IsZeroApprox() ? -GlobalBasis.Z.Normalized() : flat.Normalized();

    private void OnDamaged(CombatantDamaged damaged)
    {
        if (damaged.TargetId == Combatant?.Id)
        {
            Hit(_placeOf?.Invoke(damaged.SourceId) ?? GlobalPosition);
        }
    }
}
