namespace Sanzen.Core.Net.Protocol;

/// <summary>A quale richiesta del lavoro a mano risponde <see cref="HandworkAnswer"/> (SNZ-275).</summary>
public enum HandworkStep
{
    /// <summary><see cref="HandworkStart"/>.</summary>
    Start,

    /// <summary><see cref="HandworkPour"/>.</summary>
    Pour,

    /// <summary><see cref="HandworkFinish"/>.</summary>
    Finish,

    /// <summary><see cref="HandworkAbort"/>.</summary>
    Abort,
}
