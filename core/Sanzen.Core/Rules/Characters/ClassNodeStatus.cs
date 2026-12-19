using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>Com'è un nodo dell'albero per un personaggio (SNZ-351): quello che la schermata dell'albero fa distinguere a colpo d'occhio.</summary>
public enum ClassNodeState
{
    /// <summary>Già sbloccato: fa il suo effetto.</summary>
    Unlocked,

    /// <summary>Si può sbloccare adesso: i nodi richiesti sono sbloccati e i punti bastano.</summary>
    Available,

    /// <summary>Non si può sbloccare adesso: il motivo è in <see cref="ClassNodeStatus.Reason"/>.</summary>
    Locked,
}

/// <summary>
/// Lo stato di un nodo per un personaggio (SNZ-351), da <see cref="ClassTrees.StatusOf"/>; per un nodo bloccato <paramref name="Reason"/> è il no che
/// darebbe lo sblocco (<see cref="ClassTreeErrorCodes"/>, col nodo nel dettaglio), per gli altri <c>null</c>.
/// </summary>
public readonly record struct ClassNodeStatus(ClassNodeState State, Error? Reason);
