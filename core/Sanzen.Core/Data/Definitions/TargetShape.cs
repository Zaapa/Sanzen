using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La forma del bersaglio di un'abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro
/// (<c>gioco/src/Gameplay/Targeting</c>), Core applica gli effetti. Nei dati è <c>"self"</c> o
/// <c>"melee_arc"</c>; <c>circle</c> e <c>projectile</c> li aggiungono le card delle classi (T-019, T-020).
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<TargetShape>))]
public enum TargetShape
{
    /// <summary>Chi usa l'abilità, e nessun altro.</summary>
    Self,

    /// <summary>Un arco davanti a chi la usa, nella direzione dello sguardo.</summary>
    MeleeArc,
}
