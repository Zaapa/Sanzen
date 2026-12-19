namespace Sanzen.Core.Data.Parameters;

/// <summary>Il combattimento (<c>combat</c> in <c>parametri.json</c>, SNZ-92).</summary>
/// <param name="RemoteReachTolerance">
/// Di quanti metri è più lunga la portata della mischia di chi non è l'ospite, che vede i nemici in ritardo
/// (ARCHITETTURA §6.1); 0 o più.
/// </param>
/// <param name="SheatheAfterSeconds">Quanti secondi dopo l'ultimo colpo, dato o preso, si ripone l'arma (<see cref="Rules.Combat.WeaponDraw"/>).</param>
/// <param name="DrawSeconds">Quanti ne dura il gesto di estrarla, e quello di riporla: al più <see cref="MostDrawSeconds"/>.</param>
/// <param name="DrawGripShare">A che punto del gesto la mano arriva all'arma, fra 0 e <paramref name="DrawClearShare"/>.</param>
/// <param name="DrawClearShare">A che punto l'arma è uscita dal suo posto, fra <paramref name="DrawGripShare"/> e 1.</param>
/// <param name="HitStopSeconds">Per quanto un colpo d'arma andato a segno ferma la posa di chi colpisce e di chi è colpito: al più <see cref="MostHitStopSeconds"/>. Si vede e basta.</param>
/// <param name="HeavyHitStopSeconds">E il terzo della fila, il più pesante.</param>
/// <param name="HitCameraDegrees">Di quanto si inclina la camera di chi ha colpito, in gradi; 0 la lascia ferma.</param>
/// <param name="AimingPace">A che parte dell'andatura si cammina mirando con un'arma da tiro (SNZ-20), in (0, 1].</param>
/// <param name="ChargeSeconds">In quanti secondi si carica del tutto un tiro (<see cref="Rules.Combat.ShotCharge"/>): in (0, <see cref="MostChargeSeconds"/>].</param>
/// <param name="LeastCharge">Sotto questa carica, rilasciando, il tiro non parte: in [0, 1).</param>
/// <param name="HeldAttackSeconds">
/// Il ritmo dei colpi tenendo premuto l'attacco (SNZ-221, <see cref="Rules.Combat.HeldAttack"/>): quanti secondi dopo un colpo si chiede il prossimo.
/// In (0, <see cref="MostHeldAttackSeconds"/>].
/// </param>
/// <param name="HeldAttackWindowSeconds">
/// La finestra: per quanti secondi, da quando il colpo dopo è dovuto, lo si richiede se le regole non lo lasciano partire (la ricarica, il barcollare);
/// passata, la sequenza si ferma. In [0, <paramref name="HeldAttackSeconds"/>].
/// </param>
/// <param name="SpentSlowdown">
/// Quanto più piano si attacca con la stamina finita (SNZ-246, <see cref="Rules.Combat.StaminaPool"/>): la ricarica dell'attacco, il ritmo dei colpi
/// tenuti e la carica del tiro durano tante volte tanto. In [1, <see cref="MostSpentSlowdown"/>].
/// </param>
/// <param name="StrikeTurnRange">
/// Fin dove, in metri, chi colpisce da vicino si volta verso il nemico quando colpisce (SNZ-356, <see cref="Rules.Combat.StrikeTurn"/>): maggiore di 0.
/// </param>
/// <param name="StrikeTurnArcDegrees">Quanto è largo, in gradi, il davanti attorno allo sguardo in cui si cerca il nemico verso cui voltarsi: in (0, 360].</param>
/// <param name="StrikeTurnDegreesPerSecond">A che velocità il corpo si volta verso il nemico, in gradi al secondo: maggiore di 0. Si vede e basta.</param>
/// <param name="DrinkSeconds">
/// Quanti secondi dura il bere una pozione (SNZ-383, <see cref="Rules.Combat.Potions"/>): la clip della fialetta alla bocca; intanto si va più piano e non si
/// attacca. In (0, <see cref="MostDrinkSeconds"/>].
/// </param>
/// <param name="DrinkPace">A che parte dell'andatura si va mentre si beve (SNZ-383), in (0, 1].</param>
/// <param name="PotionHealSeconds">
/// In quanti secondi arriva la cura di una pozione, finito di bere (SNZ-383, <see cref="Rules.Combat.PotionMending"/>): un po' per volta, e in tutto quella della
/// pozione. In (0, <see cref="MostPotionHealSeconds"/>].
/// </param>
/// <param name="PotionHealTickSeconds">Ogni quanti secondi arriva un pezzo di quella cura (SNZ-383): in (0, <paramref name="PotionHealSeconds"/>].</param>
/// <param name="StrikeTurnHoldSeconds">
/// Per quanti secondi dopo il colpo il corpo resta voltato verso il nemico, poi torna a guardare dove guarda la camera: in [0, <see cref="MostHeldAttackSeconds"/>].
/// </param>
/// <param name="AbilitySlots">
/// Quanti posti delle abilità ha la run (SNZ-351, la configurazione della classe alla gilda): da 1 a <see cref="Definitions.ClassDef.AbilitySlotCount"/>, i
/// comandi delle abilità (R, F, T, G; LB+X, Y, A, B). Sta nei dati finché la persona non conferma la proposta E1 di SNZ-381.
/// </param>
public sealed record CombatParameters(
    double RemoteReachTolerance, double SheatheAfterSeconds, double DrawSeconds, double DrawGripShare, double DrawClearShare, double HitStopSeconds, double HeavyHitStopSeconds, double HitCameraDegrees,
    double AimingPace, double ChargeSeconds, double LeastCharge, double HeldAttackSeconds, double HeldAttackWindowSeconds, double SpentSlowdown,
    double StrikeTurnRange, double StrikeTurnArcDegrees, double StrikeTurnDegreesPerSecond, double StrikeTurnHoldSeconds,
    int AbilitySlots,
    double DrinkSeconds, double DrinkPace, double PotionHealSeconds, double PotionHealTickSeconds)
{
    /// <summary>Oltre, bere una pozione in combattimento non avrebbe più senso.</summary>
    public const double MostDrinkSeconds = 5;

    /// <summary>Oltre, la cura di una pozione arriverebbe a battaglia finita.</summary>
    public const double MostPotionHealSeconds = 30;

    /// <summary>Oltre, tenere premuto non sembrerebbe più una sequenza.</summary>
    public const double MostHeldAttackSeconds = 2;

    /// <summary>Oltre, senza stamina si starebbe quasi fermi.</summary>
    public const double MostSpentSlowdown = 5;

    /// <summary>Oltre, il tiro si farebbe aspettare troppo.</summary>
    public const double MostChargeSeconds = 5;

    /// <summary>Oltre, il gesto si farebbe aspettare.</summary>
    public const double MostDrawSeconds = 0.8;

    /// <summary>Oltre, non resterebbe il tempo di portarla in guardia.</summary>
    public const double MostDrawClearShare = 0.9;

    /// <summary>Oltre, il colpo dopo sembrerebbe in ritardo.</summary>
    public const double MostHitStopSeconds = 0.1;

    /// <summary>Oltre, la camera darebbe fastidio.</summary>
    public const double MostHitCameraDegrees = 3;
}
