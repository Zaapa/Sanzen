using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// Dove sta riposta un'arma, e come ne esce (ARCHITETTURA §7.4 «Le armi riposte»): si chiama come l'arma, in un altro <see cref="BoneAttachment3D"/>
/// della scena della classe.
/// </summary>
public partial class StowedPlace : Marker3D
{
    /// <summary>Di quanto si sposta per uscire, nelle coordinate del nodo che la tiene, in metri del modello: la spada lungo il fodero, lo scudo via dalla schiena.</summary>
    [Export]
    public Vector3 Way { get; set; }

    /// <summary>Se sta in un <see cref="HangingPiece"/>: verso dove, nelle coordinate dell'osso, il pezzo gira la sua Z mentre l'arma esce, perché il braccio ci arrivi. Zero, sta fermo.</summary>
    [Export]
    public Vector3 LeanTo { get; set; }
}
