using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La forma del bersaglio di un'abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro
/// (<c>gioco/src/Gameplay/Targeting</c>), Core applica gli effetti. Nei dati è <c>"self"</c> o
/// <c>"melee_arc"</c> o <c>"projectile"</c> (SNZ-20); <c>circle</c> la aggiunge la card della sua classe (T-019).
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
}
