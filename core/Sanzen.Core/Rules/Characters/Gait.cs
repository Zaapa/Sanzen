namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Come si va (SNZ-111). Quale lo decide <see cref="Movement.GaitOf"/>, quanto va veloce
/// <see cref="MovementParameters.SpeedOf"/>: un'andatura nuova si aggiunge qui e in quei due posti.
/// </summary>
public enum Gait
{
    /// <summary>Si cammina: in ogni direzione.</summary>
    Walk,

    /// <summary>Si corre: in avanti e di lato, mai all'indietro né durante un colpo.</summary>
    Run,

    /// <summary>Si va piano, abbassati (SNZ-112): in ogni direzione.</summary>
    Crouch,

    /// <summary>Al passo con la mappa del dungeon in mano (SNZ-243): alla velocità di chi cammina, e niente corsa.</summary>
    Map,
}
