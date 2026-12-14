using System;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Events;

namespace Sanzen.Gameplay;

/// <summary>
/// Il segnale di un colpo subito (T-018): per un attimo il corpo si copre del materiale del lampo. Lo fa
/// partire <see cref="CombatantDamaged"/> del suo combattente, che arriva da <see cref="GameEvents"/>; il
/// materiale e la durata li dà la scena. Chi invece il colpo l'ha schivato col dash (SNZ-113, <see cref="CombatantDodged"/>) ha per un
/// attimo un velo chiaro, vestiti compresi: discreto, e mai rosso. Solo presentazione.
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

    /// <summary>Il velo di chi ha schivato; senza, non si vede niente.</summary>
    [Export]
    public Material? DodgeMaterial { get; set; }

    /// <summary>Quanto dura il velo, in secondi.</summary>
    [Export]
    public double DodgeSeconds { get; set; }

    /// <summary>Vero mentre il velo della schivata è a schermo.</summary>
    public bool IsVeiled => Mesh?.MaterialOverlay is not null && Mesh.MaterialOverlay == DodgeMaterial;

    /// <summary>Quante schivate ha mostrato da quando è legato al combattente.</summary>
    public int Dodges { get; private set; }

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
        (Hits, Dodges) = (0, 0);
        events.CombatantDamaged += OnCombatantDamaged;
        events.CombatantDodged += OnCombatantDodged;
    }

    /// <summary>Mostra il lampo e lo toglie allo scadere della durata.</summary>
    public void Flash()
    {
        if (Mesh is not { } mesh || FlashMaterial is null || !IsInsideTree())
        {
            return;
        }

        Hits++;
        Veil(mesh, null);
        mesh.MaterialOverlay = FlashMaterial;
        EndAfter(Seconds, mesh);
    }

    /// <summary>Mostra il velo della schivata, e lo toglie allo scadere della durata.</summary>
    public void ShowDodge()
    {
        if (Mesh is not { } mesh || DodgeMaterial is null || !IsInsideTree())
        {
            return;
        }

        Dodges++;
        Veil(mesh, DodgeMaterial);
        EndAfter(DodgeSeconds, mesh);
    }

    /// <summary>Copre il corpo e ciò che indossa, le mesh accanto alla sua sullo stesso scheletro e i pezzi della classe; <c>null</c> scopre.</summary>
    public static void Veil(GeometryInstance3D mesh, Material? material)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        foreach (var part in mesh.GetParent().GetChildren())
        {
            if (part is GeometryInstance3D shown)
            {
                shown.MaterialOverlay = material;
            }
        }

        // I pezzi della classe (SNZ-5) stanno sui socket, non accanto al corpo.
        if (mesh.GetNodeOrNull("../../..") is ModularRig { Outfit: { } outfit })
        {
            foreach (var shape in outfit.Shapes)
            {
                shape.MaterialOverlay = material;
            }
        }
    }

    private void EndAfter(double seconds, GeometryInstance3D mesh)
    {
        var flash = ++_flashes;
        GetTree().CreateTimer(seconds).Timeout += () =>
        {
            // Solo l'ultimo lampo toglie il materiale: due colpi vicini non si accorciano.
            if (flash == _flashes && IsInstanceValid(mesh))
            {
                Veil(mesh, null);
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

    private void OnCombatantDodged(CombatantDodged dodged)
    {
        if (dodged.TargetId == _combatantId)
        {
            ShowDodge();
        }
    }

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.CombatantDamaged -= OnCombatantDamaged;
            _events.CombatantDodged -= OnCombatantDodged;
            _events = null;
        }
    }
}
