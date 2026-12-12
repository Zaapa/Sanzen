using System.Linq;
using Godot;

namespace Sanzen.World;

/// <summary>
/// La figura di prova delle giunture (T-062), solo nella scena di prova: un corpo base che piega i gomiti e
/// alza a turno una gamba, una per ciclo, per giudicare a occhio la piega. Non è un'animazione del gioco
/// (T-064): angoli e durata sono valori di prova della scena, e si toglie con lei.
/// </summary>
public partial class BendingFigure : Node3D
{
    // Le ossa di ogni lato, sinistro e destro, trovate una volta sola.
    private (int Forearm, int Thigh, int Shin)[] _sides = [];
    private Skeleton3D _skeleton = null!;
    private double _seconds;

    /// <summary>Quanto dura andare dal riposo alla posa di prova e tornare, in secondi.</summary>
    [Export]
    public double CycleSeconds { get; set; }

    /// <summary>La piega dei gomiti nella posa di prova, in gradi su X.</summary>
    [Export]
    public float ElbowDegrees { get; set; }

    /// <summary>Di quanto si alza la coscia nella posa di prova, in gradi su X.</summary>
    [Export]
    public float ThighDegrees { get; set; }

    /// <summary>La piega del ginocchio della gamba alzata, in gradi su X.</summary>
    [Export]
    public float ShinDegrees { get; set; }

    public override void _Ready()
    {
        _skeleton = GetNode<Skeleton3D>("Model/Skeleton3D");
        _sides = [.. new[] { "l", "r" }.Select(side =>
            (_skeleton.FindBone($"forearm_{side}"), _skeleton.FindBone($"thigh_{side}"), _skeleton.FindBone($"shin_{side}")))];
        ShowPose();
    }

    public override void _Process(double delta)
    {
        // Due cicli, uno per gamba, e si ricomincia.
        _seconds = (_seconds + delta) % (CycleSeconds * _sides.Length);
        ShowPose();
    }

    private void ShowPose()
    {
        var cycles = _seconds / CycleSeconds;
        var raised = (int)cycles % _sides.Length;

        // 0 a riposo, 1 a metà ciclo, senza scatti agli estremi.
        var amount = (float)((1 - Mathf.Cos(cycles * Mathf.Tau)) / 2);
        for (var side = 0; side < _sides.Length; side++)
        {
            var leg = side == raised ? amount : 0f;
            Turn(_sides[side].Forearm, ElbowDegrees * amount);
            Turn(_sides[side].Thigh, ThighDegrees * leg);
            Turn(_sides[side].Shin, ShinDegrees * leg);
        }
    }

    private void Turn(int bone, float degrees)
    {
        var rest = _skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion();
        _skeleton.SetBonePoseRotation(bone, rest * new Quaternion(Vector3.Right, Mathf.DegToRad(degrees)));
    }
}
