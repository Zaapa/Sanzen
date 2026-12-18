using Godot;

namespace Sanzen.Gameplay;

/// <summary>Come si muove una parte di un pezzo d'arredo nel lavoro a mano (SNZ-334).</summary>
public enum HandworkPartMotion
{
    /// <summary>Non si vede mentre si lavora: l'attrezzo appoggiato che chi lavora ha già in mano (il martello sull'incudine).</summary>
    Hide,

    /// <summary>Gira attorno all'asse mentre si lavora alla postazione (la mola): <see cref="HandworkPart.Amount"/> gradi al secondo.</summary>
    Spin,

    /// <summary>A ogni gesto si schiaccia lungo l'asse e torna (il mantice): <see cref="HandworkPart.Amount"/> è la parte che si schiaccia.</summary>
    Pump,

    /// <summary>A ogni immersione ondeggia lungo l'asse e si calma (l'acqua): <see cref="HandworkPart.Amount"/> metri.</summary>
    Ripple,
}

/// <summary>
/// Una parte di un pezzo d'arredo che nel lavoro a mano si muove o si nasconde (SNZ-334): i triangoli della mesh del pezzo che stanno tutti
/// dentro <see cref="Box"/>, nella misura del pezzo (in metri, prima del suo giro). I modelli d'arredo sono una mesh sola: la parte si ritaglia
/// da lì, senza un modello nuovo. Le misure stanno in <c>handwork_tools.tscn</c>.
/// </summary>
public partial class HandworkPart : Resource
{
    /// <summary>Il pezzo (l'identificatore di <c>pezzi.json</c>).</summary>
    [Export]
    public string Piece { get; set; } = string.Empty;

    /// <summary>Dove sta la parte, nella misura del pezzo: ne fanno parte i triangoli coi tre vertici dentro.</summary>
    [Export]
    public Aabb Box { get; set; }

    /// <summary>Come si muove.</summary>
    [Export]
    public HandworkPartMotion Motion { get; set; }

    /// <summary>Il perno del movimento, nella misura del pezzo.</summary>
    [Export]
    public Vector3 Pivot { get; set; }

    /// <summary>L'asse del movimento, nella misura del pezzo.</summary>
    [Export]
    public Vector3 Axis { get; set; } = Vector3.Up;

    /// <summary>Quanto: gradi al secondo, la parte che si schiaccia o i metri dell'onda, secondo <see cref="Motion"/>.</summary>
    [Export]
    public float Amount { get; set; }

    /// <summary>In quanti secondi: la mola prende o perde la corsa, il mantice si schiaccia e torna, l'onda si calma.</summary>
    [Export]
    public float Seconds { get; set; }

    /// <summary>Quanto dura un'onda dell'acqua, in secondi.</summary>
    [Export]
    public float Period { get; set; }
}
