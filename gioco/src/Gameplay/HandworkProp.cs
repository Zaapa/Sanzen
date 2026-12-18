using Godot;

namespace Sanzen.Gameplay;

/// <summary>Che cosa fa un modello del lavoro a mano messo su una postazione (SNZ-284, i modelli del Laboratorio di SNZ-285).</summary>
public enum HandworkPropRole
{
    /// <summary>Le erbe nel mortaio, foglie.</summary>
    Leaves,

    /// <summary>Le erbe nel mortaio, poltiglia.</summary>
    Mash,

    /// <summary>Le erbe nel mortaio, polvere.</summary>
    Powder,

    /// <summary>Il liquido del calderone, del colore dello stadio; gira mentre si mescola.</summary>
    Liquid,

    /// <summary>Le bolle del calderone: piano nella fascia, forti col fuoco troppo alto, niente col fuoco basso.</summary>
    Bubbles,

    /// <summary>Il vapore del calderone, mentre si scalda.</summary>
    Steam,

    /// <summary>Il becco dell'alambicco, da cui cadono le gocce: c'è per tutto il lavoro.</summary>
    Spout,

    /// <summary>Le gocce torbide, la testa e la coda: sotto il becco.</summary>
    TurbidDrops,

    /// <summary>Le gocce limpide, il cuore, del colore della pozione: sotto il becco.</summary>
    ClearDrops,
}

/// <summary>
/// Un modello messo su un pezzo d'arredo d'una postazione mentre si lavora (SNZ-284): le erbe nel mortaio, il liquido, le bolle e il vapore
/// del calderone, il becco e le gocce dell'alambicco. Sta nella misura del pezzo (in metri, prima del suo giro), alla scala dei modelli del
/// corpo (<see cref="HandworkTools.PropScale"/>). Le misure stanno in <c>handwork_tools.tscn</c>.
/// </summary>
public partial class HandworkProp : Resource
{
    /// <summary>Il pezzo (l'identificatore di <c>pezzi.json</c>).</summary>
    [Export]
    public string Piece { get; set; } = string.Empty;

    /// <summary>Il modello.</summary>
    [Export]
    public PackedScene? Model { get; set; }

    /// <summary>Che cosa fa.</summary>
    [Export]
    public HandworkPropRole Role { get; set; }

    /// <summary>Dove sta, nella misura del pezzo; le gocce, sotto il marcatore del becco (<see cref="HandworkTools.DropSocket"/>).</summary>
    [Export]
    public Vector3 Position { get; set; }
}
