using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// Un pezzo della classe che sta sopra i capelli e li tiene contro la schiena, come la faretra (SNZ-153): un piano, con la faccia in su
/// verso il corpo, che vale solo per le ciocche disegnate fra <see cref="Left"/> e <see cref="Right"/>. Le altre non lo sentono. Sta fra le
/// forme d'appoggio della scena della classe (<see cref="ClassOutfits.HairSupports"/>).
/// </summary>
[GlobalClass]
public partial class HairPress : SpringBoneCollisionPlane3D
{
    /// <summary>Da dove comincia, lungo x, in metri del modello.</summary>
    [Export]
    public float Left { get; set; }

    /// <summary>Dove finisce.</summary>
    [Export]
    public float Right { get; set; }
}
