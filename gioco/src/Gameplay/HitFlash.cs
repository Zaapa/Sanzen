using System;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Events;

namespace Sanzen.Gameplay;

/// <summary>
/// Il segnale di un colpo subito (T-018): per un attimo il corpo si copre del materiale del lampo. Lo fa
/// partire <see cref="CombatantDamaged"/> del suo combattente, che arriva da <see cref="GameEvents"/>; il
/// materiale e la durata li dà la scena. Solo presentazione.
/// </summary>
public partial class HitFlash : Node
{
    private GameEvents? _events;
    private Guid _combatantId;
    private ulong _flashes;

    /// <summary>La mesh che lampeggia.</summary>
    [Export]
    public NodePath MeshPath { get; set; } = new();

    /// <summary>Il materiale che copre la mesh durante il lampo.</summary>
    [Export]
    public Material? FlashMaterial { get; set; }

    /// <summary>Quanto dura il lampo, in secondi.</summary>
    [Export]
    public double Seconds { get; set; }

    /// <summary>Vero mentre il lampo è a schermo.</summary>
    public bool IsFlashing => Mesh?.MaterialOverlay is not null && Mesh.MaterialOverlay == FlashMaterial;

    /// <summary>Quanti colpi ha mostrato da quando è legato al combattente.</summary>
    public int Hits { get; private set; }

    private GeometryInstance3D? Mesh => GetNodeOrNull<GeometryInstance3D>(MeshPath);

    public override void _ExitTree() => Unbind();

    /// <summary>Da ora il lampo segue i colpi subiti da <paramref name="combatantId"/>.</summary>
    public void Bind(GameEvents events, Guid combatantId)
    {
        ArgumentNullException.ThrowIfNull(events);
        Unbind();
        _events = events;
        _combatantId = combatantId;
        Hits = 0;
        events.CombatantDamaged += OnCombatantDamaged;
    }

    /// <summary>Mostra il lampo e lo toglie allo scadere della durata.</summary>
    public void Flash()
    {
        if (Mesh is not { } mesh || FlashMaterial is null || !IsInsideTree())
        {
            return;
        }

        Hits++;
        mesh.MaterialOverlay = FlashMaterial;
        var flash = ++_flashes;
        GetTree().CreateTimer(Seconds).Timeout += () =>
        {
            // Solo l'ultimo lampo toglie il materiale: due colpi vicini non si accorciano.
            if (flash == _flashes && IsInstanceValid(mesh))
            {
                mesh.MaterialOverlay = null;
            }
        };
    }

    private void OnCombatantDamaged(CombatantDamaged damaged)
    {
        if (damaged.TargetId == _combatantId)
        {
            Flash();
            CharacterFace.Of(GetParent())?.Hurt();
        }
    }

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.CombatantDamaged -= OnCombatantDamaged;
            _events = null;
        }
    }
}
