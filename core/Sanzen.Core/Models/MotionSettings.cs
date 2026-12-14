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
/// <param name="CrouchSeconds">In quanto ci si abbassa e ci si rialza (SNZ-112), partendo e arrivando piano.</param>
/// <param name="SlideInSeconds">In quanto ci si butta nella scivolata (SNZ-119), partendo e arrivando piano.</param>
/// <param name="SlideOutSeconds">E in quanto se ne esce, in piedi o accovacciati.</param>
/// <param name="DashInSeconds">In quanto scattando si prende la posa dell'affondo (SNZ-113), e le gambe si girano verso dove si va.</param>
/// <param name="DashOutSeconds">E in quanto la si lascia.</param>
/// <param name="AirInSeconds">In quanto saltando o cadendo si prende la posa del volo (SNZ-118).</param>
/// <param name="AirOutSeconds">E in quanto la si lascia toccando terra.</param>
/// <param name="RunAboveShare">Da qui in su si vede la corsa: 0 è la velocità a cui quel personaggio cammina, 1 quella a cui corre. Basso, perché chi corre su una scala in orizzontale va più piano.</param>
/// <param name="WalkBelowShare">Correndo, sotto questa parte si torna alla camminata.</param>
/// <param name="MinPace">Il ritmo più lento dei passi: sotto, i passi si accorciano invece di rallentare ancora.</param>
/// <param name="MaxPace">Il ritmo più veloce dei passi.</param>
/// <param name="AttackFadeInSeconds">In quanto un colpo prende il corpo, anche da un altro colpo.</param>
/// <param name="AttackFadeOutSeconds">In quanto il colpo con l'arma lo lascia, prima della fine.</param>
/// <param name="ComboSeconds">Entro quanto dall'ultimo colpo con l'arma il prossimo è quello che gli segue; dopo si riparte dal primo.</param>
/// <param name="GuardSeconds">Per quanto si resta in guardia dopo un pugno; finita, si riparte dal destro.</param>
/// <param name="GuardFadeOutSeconds">In quanto dalla guardia si torna a stare fermi o a camminare.</param>
/// <param name="JabPelvisShare">Quanta parte del giro del bacino di un pugno resta camminando, da 0 a 1.</param>
public sealed record MotionSettings(
    float TurnFromSpeed,
    float TurnFullSpeed,
    float TurnSeconds,
    float PelvisShare,
    float PelvisMaxDegrees,
    float BlendSeconds,
    float CrouchSeconds,
    float SlideInSeconds,
    float SlideOutSeconds,
    float DashInSeconds,
    float DashOutSeconds,
    float AirInSeconds,
    float AirOutSeconds,
    float RunAboveShare,
    float WalkBelowShare,
    float MinPace,
    float MaxPace,
    float AttackFadeInSeconds,
    float AttackFadeOutSeconds,
    float ComboSeconds,
    float GuardSeconds,
    float GuardFadeOutSeconds,
    float JabPelvisShare);
