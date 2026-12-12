namespace Sanzen.Core.Models;

/// <summary>
/// Le regolazioni di <see cref="CharacterMotion"/>. Sono presentazione, non bilanciamento: i valori stanno in
/// <c>gioco/scenes/gameplay/character_animator.tscn</c>.
/// </summary>
/// <param name="TurnFromSpeed">In metri al secondo: fin qui le gambe guardano dove guarda il corpo, e di lato si usano le animazioni di lato.</param>
/// <param name="TurnFullSpeed">Da qui in su le gambe si girano del tutto verso dove si va, e si usa la camminata in avanti.</param>
/// <param name="TurnSeconds">Quanto ci mettono a girarsi (il tempo per fare due terzi del giro).</param>
/// <param name="PelvisShare">Quanta parte del giro fa il bacino, da 0 a 1; il resto lo fanno le cosce.</param>
/// <param name="PelvisMaxDegrees">Il giro più largo del bacino. Busto e testa ne disfano 45° in due: oltre, la testa si scosta dalla mira di ciò che avanza.</param>
/// <param name="BlendSeconds">Il passaggio fra un'animazione e l'altra (il tempo per fare due terzi della strada).</param>
/// <param name="MinPace">Il ritmo più lento dei passi: sotto, i passi si accorciano invece di rallentare ancora.</param>
/// <param name="MaxPace">Il ritmo più veloce dei passi.</param>
/// <param name="AttackFadeInSeconds">In quanto l'attacco prende busto, testa e braccia.</param>
/// <param name="AttackFadeOutSeconds">In quanto li lascia, prima della fine.</param>
public sealed record MotionSettings(
    float TurnFromSpeed,
    float TurnFullSpeed,
    float TurnSeconds,
    float PelvisShare,
    float PelvisMaxDegrees,
    float BlendSeconds,
    float MinPace,
    float MaxPace,
    float AttackFadeInSeconds,
    float AttackFadeOutSeconds);
