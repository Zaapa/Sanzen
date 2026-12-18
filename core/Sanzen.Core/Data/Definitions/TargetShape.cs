using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La forma del bersaglio di un'abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro
/// (<c>gioco/src/Gameplay/Targeting</c>), Core applica gli effetti. Nei dati è <c>"self"</c> o
/// <c>"melee_arc"</c> o <c>"projectile"</c> (SNZ-20) o <c>"circle"</c> (SNZ-299) o <c>"ally"</c> (SNZ-300).
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<TargetShape>))]
public enum TargetShape
{
    /// <summary>Chi usa l'abilità, e nessun altro.</summary>
    Self,

    /// <summary>Un arco davanti a chi la usa, nella direzione dello sguardo.</summary>
    MeleeArc,

    /// <summary>
    /// Un proiettile che parte verso la mira e cade per il suo peso (SNZ-20): il bersaglio è chi tocca per primo, quando lo tocca. Il tipo di
    /// proiettile sta in <see cref="TargetingDef.Projectile"/>.
    /// </summary>
    Projectile,

    /// <summary>
    /// Un cerchio attorno a chi la usa, tutto il giro (SNZ-299): chi sta entro <see cref="TargetingDef.Radius"/> metri e fino a
    /// <see cref="TargetingDef.Height"/> metri sopra o sotto il suo petto. La mira non conta.
    /// </summary>
    Circle,

    /// <summary>
    /// Un balzo verso un compagno (SNZ-300, il balzo del protettore): il compagno più vicino al mirino entro <see cref="TargetingDef.Range"/> metri,
    /// e si atterra a <see cref="TargetingDef.LandGap"/> metri da lui; senza compagni, <see cref="TargetingDef.SoloMetres"/> metri in avanti
    /// (<see cref="Rules.Combat.GuardianLeap"/>). Gli effetti arrivano all'atterraggio, l'ultimo colpo dell'abilità, su chi c'è attorno al punto
    /// fin dove arrivano (<see cref="Effects.EffectDef.Reach"/>).
    /// </summary>
    Ally,
}
