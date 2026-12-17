namespace Sanzen.Core.Net.Protocol;

/// <summary>Che cosa chiede un client a una cassa (SNZ-241, <see cref="ChestRequest"/>).</summary>
public enum ChestAct
{
    /// <summary>Aprirla: l'ospite gli dice com'è (<see cref="ChestContents"/>), riempiendola se è nuova.</summary>
    Open,

    /// <summary>Prendere una pila e metterla nello zaino.</summary>
    Take,

    /// <summary>Prendere tutto ciò che entra nello zaino.</summary>
    TakeAll,

    /// <summary>Mettere dentro una pila dello zaino.</summary>
    Put,
}
