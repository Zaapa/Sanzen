using Godot;

namespace Sanzen.World;

/// <summary>
/// La luce di un fuoco in un luogo (SNZ-108): trema col passo della sua fiamma, e la fiamma si alza con lei. Ogni fuoco
/// comincia da un punto suo della stessa sequenza, deciso da dove sta.
/// </summary>
public partial class FlickeringLight : OmniLight3D
{
    /// <summary>Gli scatti al secondo, gli stessi di <c>fiamma.tres</c> (lo controlla StyleSamplesCheck).</summary>
    public const float Pace = 4f;

    /// <summary>Il parametro della fiamma.</summary>
    public static readonly StringName Strength = "vigore";

    private static readonly float[] Sequence = [1f, 1.044f, 1.021f, 0.949f, 0.977f, 1.001f, 1.01f, 0.958f, 0.943f, 1.027f, 1.049f, 0.988f, 0.964f, 1.036f, 0.959f, 0.999f];

    private float _at;

    /// <summary>La forza quando non trema.</summary>
    public float Steady { get; init; }

    /// <summary>La fiamma del pezzo, se ne ha una.</summary>
    public MeshInstance3D? Flame { get; init; }

    public override void _Ready() => _at = Mathf.PosMod((Position.X * 3.7f) + (Position.Z * 5.3f), Sequence.Length);

    public override void _Process(double delta)
    {
        _at = (_at + ((float)delta * Pace)) % Sequence.Length;
        var step = (int)_at;
        var strength = Mathf.Lerp(Sequence[step], Sequence[(step + 1) % Sequence.Length], _at - step);
        LightEnergy = Steady * strength;
        Flame?.SetInstanceShaderParameter(Strength, strength);
    }
}
