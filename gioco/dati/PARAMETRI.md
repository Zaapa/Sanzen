# Parametri di bilanciamento

I **numeri globali** del gioco stanno in `gioco/dati/parametri.json` (T-002, RNF-05,
`docs/ARCHITETTURA.md` §8.1 e §11.1 E-3). Il Game designer li regola qui, senza toccare il codice: si
cambia il valore, si salva e si **riavvia il gioco** (dall'editor basta rilanciarlo con F5; il gioco
esportato si riesporta con `strumenti/build`, senza ricompilare il codice). Non c'è ricarica a caldo
(§11.7).

> **I valori di oggi sono segnaposto.** Servono a far partire il gioco e le prove; quelli veri li
> fissa il Game designer (PA-09, D-46). Finché non lo fa, nessuna card li tratta come decisi.

## I parametri

Il file è un oggetto con una sezione per area; ogni parametro è **obbligatorio** e si nomina col suo
percorso (`sezione.campo`).

| Percorso | Che cosa regola | Unità | Valori ammessi | Segnaposto | Chi lo usa |
|---|---|---|---|---|---|
| `time.dayLengthRealMinutes` | Durata di un giorno di gioco | minuti reali | intero > 0 | 20 | SNZ-23 (il tempo di gioco) |
| `time.morningHour` | Ora del mattino: ci comincia una partita nuova, e ci si sveglia dopo aver dormito | ora del giorno | intero da 0 a 23 | 7 | SNZ-23 |
| `dungeon.resetGameMinutes` | Timer di reset del dungeon, da quando l'ultimo giocatore ne esce | minuti di gioco | intero > 0 | 720 | T-041 (stato e reset) |
| `dungeon.returnProtectionSeconds` | Per quanto tempo chi rientra in partita dentro un dungeon non subisce danni, da quando ricompare (D-42) | secondi | numero > 0 | 3.0 | T-011 (entrare e uscire); si vedrà coi dungeon (T-041) |
| `dungeon.rest.healthSharePerSecond` | Quanta vita torna ogni secondo a chi sta nella stanza di riposo, in parte della vita massima (0.05 = il 5%) | parte al secondo | numero > 0, al più 1 | 0.05 | SNZ-171 (DG-13, la stanza di riposo) |
| `dungeon.rest.cooldownRate` | Quante volte più in fretta scorrono le ricariche delle abilità nella stanza di riposo | volte | numero ≥ 1 | 3.0 | SNZ-171 |
| `dungeon.rest.confirmSeconds` | Per quanto, dopo il primo uso del punto d'estrazione, il secondo uso conferma l'estrazione | secondi | numero > 0 | 3.0 | SNZ-171 |
| `player.maxHealth` | Vita massima di base del personaggio del giocatore | punti vita | intero > 0 | 100 | i personaggi (oggi il log di avvio, vedi sotto) |
| `player.damage` | Danno di base di un colpo del personaggio, prima di classe, livello ed equipaggiamento | punti danno | intero > 0 | 5 | T-018 (combattimento) |
| `combat.remoteReachTolerance` | Di quanto è più lunga la portata della mischia di chi non ospita, che vede i nemici in ritardo (`docs/ARCHITETTURA.md` §6.1). Provvisorio | metri | numero ≥ 0 | 0.5 | SNZ-92 (combattimento in rete) |
| `combat.sheatheAfterSeconds` | Dopo quanto dall'ultimo colpo dato o preso le armi si ripongono da sole | secondi | numero > 0 | 8 | Armi riposte |
| `combat.drawSeconds` | Quanto dura il gesto di estrarle, e quello di riporle. Non ferma niente, e un colpo non lo aspetta | secondi | > 0, al più 0,8 | 0.65 | L'estrazione della spada |
| `combat.drawGripShare` | A che punto del gesto la mano è sull'arma. È disegnato così nelle animazioni (`prova/genera_spada.py`): si cambiano insieme | parte | > 0 e < `drawClearShare` | 0.3 | L'estrazione della spada |
| `combat.drawClearShare` | A che punto la lama è fuori dal fodero, o l'arma via dalla schiena. Come sopra | parte | al più 0,9 | 0.55 | L'estrazione della spada |
| `combat.hitStopSeconds` | Per quanto un colpo di spada andato a segno ferma la posa di chi colpisce e di chi è colpito. Si vede e basta; 0 lo spegne | secondi | da 0 a 0,1 | 0.05 | I colpi di spada |
| `combat.heavyHitStopSeconds` | Lo stesso, nel terzo colpo della fila | secondi | da 0 a 0,1 | 0.07 | I colpi di spada |
| `combat.hitCameraDegrees` | Di quanto si inclina per un attimo la camera di chi ha colpito (il terzo colpo una volta e mezzo); la mira non si sposta. 0 lo spegne | gradi | da 0 a 3 | 0.8 | I colpi di spada |
| `combat.aimingPace` | A che parte dell'andatura si cammina mirando con un'arma da tiro | parte | > 0, al più 1 | 0.6 | SNZ-20 (il tiro) |
| `combat.chargeSeconds` | In quanto si tende del tutto la corda, da quando la posa è presa: la carica dà la velocità del proiettile | secondi | > 0, al più 5 | 0.8 | SNZ-20 |
| `combat.leastCharge` | Sotto questa carica, rilasciando, il tiro non parte | parte | da 0 a meno di 1 | 0.2 | SNZ-20 |
| `combat.heldAttackSeconds` | Il ritmo dei colpi tenendo premuto l'attacco di mischia: quanto dopo un colpo parte il prossimo. Sotto la ricarica dell'attacco base (`cooldownSeconds` in `abilita.json`) aspetta la ricarica; sopra i `ComboSeconds` delle animazioni (1 s) la fila ricomincia dal primo colpo | secondi | > 0, al più 2 | 0.6 | SNZ-221 (l'attacco tenuto) |
| `combat.spentSlowdown` | Quanto più piano si attacca con la stamina finita (la persona, 17/12: «Più piano, non fermo»): la ricarica dell'attacco, il ritmo dei colpi tenuti, la carica del tiro e l'alzata dello scudo (`guard.raiseSeconds`) durano tante volte tanto, finché la stamina non è tornata piena. Col 2: un colpo tenuto ogni 1,2 s invece di 0,6, una freccia ogni 0,6 s invece di 0,3 | volte | da 1 a 5 | 2.0 | SNZ-246 (la stamina degli attacchi) |
| `combat.heldAttackWindowSeconds` | La finestra: per quanto, da quando il colpo dopo è dovuto, lo si richiede se le regole non lo lasciano partire (la ricarica, chi barcolla); passata, la sequenza si ferma e si ripreme | secondi | da 0 a `heldAttackSeconds` | 0.25 | SNZ-221 |
| `combat.strikeTurnRange` | Fin dove si volta verso il nemico chi colpisce da vicino: a ogni colpo il corpo si volta verso il nemico vivo più vicino davanti, entro questa distanza dai piedi ai piedi, e il colpo va verso di lui; senza nemici colpisce dove guarda. La camera non si muove | metri | > 0 | 3.0 | SNZ-356 (al posto dell'aggancio di SNZ-267) |
| `combat.strikeTurnArcDegrees` | Quanto è largo il «davanti», attorno allo sguardo, in cui si cerca il nemico verso cui voltarsi | gradi | in (0, 360] | 140.0 | SNZ-356 |
| `combat.strikeTurnDegreesPerSecond` | A che velocità il corpo si volta verso il nemico: in fretta ma senza scatti | gradi al secondo | > 0 | 720.0 | SNZ-356 |
| `combat.strikeTurnHoldSeconds` | Per quanto, dopo il colpo, il corpo resta voltato verso il nemico prima di tornare a guardare dove guarda la camera; più del ritmo dei colpi tenuti, così tenendo premuto resta verso il nemico | secondi | in [0, 2] | 0.7 | SNZ-356 |
| `combat.abilitySlots` | Quanti posti delle abilità ha la run: la configurazione della classe alla gilda ci mette le abilità sbloccate. Nei dati finché la persona non conferma la proposta E1 di SNZ-381 | posti | in [1, 4], i comandi R F T G (LB+X Y A B) | 4 | SNZ-351 |
| `progression.shareRadius` | Distanza entro la quale un personaggio, nello stesso luogo, riceve l'esperienza di un nemico ucciso | metri | numero > 0 | 15.0 | T-014 (esperienza e livello) |
| `progression.experiencePerKill` | Esperienza di base di un nemico ucciso: oggi vale per ogni nemico (vedi sotto) | punti esperienza | intero > 0 | 25 | T-014 |
| `progression.levelThresholds` | Esperienza **totale** per raggiungere il livello 2, 3, 4…; il livello massimo è il numero delle soglie più 1 | punti esperienza | almeno una; interi > 0, ognuno maggiore del precedente | 100, 250, 450, 700, 1000, 1350, 1750, 2200, 2700 (livello massimo 10) | T-014 |
| `progression.maxHealthPerLevel` | Vita massima in più per ogni livello oltre il primo | punti vita | intero ≥ 0 | 10 | T-014 |
| `progression.damagePerLevel` | Danno in più per ogni livello oltre il primo | punti danno | intero ≥ 0 | 2 | T-014 (lo userà il danno, T-018) |
| `inventory.slots` | Posti dell'inventario di un personaggio | posti | intero > 0 | 12 | T-015 (inventario) |
| `inventory.maxStack` | Quanti oggetti uguali e impilabili (materiali, pozioni) stanno in un posto | oggetti | intero > 0 | 20 | T-015 (inventario) |
| `inventory.giveDistance` | Entro quale distanza si dà un oggetto a un compagno | metri del mondo | numero > 0 | 3.0 | T-015 (dare a un compagno vicino) |
| `inventory.pickUpDistance` | Entro quale distanza si raccoglie un oggetto da terra | metri del mondo | numero > 0 | 2.5 | T-010, T-015 (oggetti a terra) |
| `inventory.grades.weaponDamage` | Quanto danno aggiunge a un'arma il suo grado: Comune, Buono, Fine, Capolavoro | danno | 4 interi ≥ 0, mai sotto il grado prima | [0, 1, 2, 4] | SNZ-272 (MINIGIOCO_FABBRO §4.1) |
| `inventory.grades.armorDamageReduction` | Quanta riduzione del danno subito aggiunge a un'armatura il suo grado: Comune, Buono, Fine, Capolavoro | riduzione | 4 interi ≥ 0, mai sotto il grado prima | [0, 1, 2, 3] | SNZ-272 (MINIGIOCO_FABBRO §4.1) |
| `inventory.grades.potionPower` | Per quanto si moltiplicano la cura e il valore degli effetti positivi di una pozione del grado: Comune, Buono, Fine, Capolavoro (per eccesso, almeno 1 in più del grado prima; lo applica il grado delle pozioni) | moltiplicatore | 4 numeri ≥ 1, mai sotto il grado prima | [1.0, 1.2, 1.4, 1.6] | SNZ-281 (MINIGIOCO_ALCHIMISTA §6.3) |
| `inventory.grades.potionDuration` | Per quanto si moltiplica la durata degli effetti a tempo di una pozione del grado: Comune, Buono, Fine, Capolavoro | moltiplicatore | 4 numeri ≥ 1, mai sotto il grado prima | [1.0, 1.25, 1.5, 2.0] | SNZ-281 (MINIGIOCO_ALCHIMISTA §6.3) |
| `crafting.gradeExperience` | Quanta esperienza del job dà il lavoro a mano di un oggetto: Comune, Buono, Fine, Capolavoro | esperienza | 4 interi ≥ 0, mai sotto il grado prima | [10, 15, 20, 30] | SNZ-273 (MINIGIOCO_FABBRO §4.3; li usa il lavoro a mano, SNZ-274) |
| `crafting.quickCraftExperience` | Quanta esperienza del job dà una ricetta lavorata col clic («Forgia», «Prepara»), alla Fucina come al Laboratorio, e un lavoro a mano smesso dopo la colata (esce Comune) | esperienza | intero > 0 | 10 | SNZ-273 (MINIGIOCO_FABBRO §4.3) |
| `crafting.gradeMinScores` | Il punteggio del lavoro a mano da cui comincia ogni grado: Comune, Buono, Fine, Capolavoro | punteggio (0-100) | 4 interi: il primo 0 (il Comune è il pavimento), poi sempre più alti, fino a 100 | [0, 50, 75, 92] | SNZ-274 (MINIGIOCO_FABBRO §4.1) |
| `crafting.smeltSavings` | I gradini del risparmio di minerale della fusione: da `minScore` in su si risparmia `share` di ogni ingrediente, arrotondato per eccesso e mai sotto 1 | punteggio, parte | gradini con `minScore` da 1 a 100 e `share` in (0, 0.30], gli uni e le altre sempre più alti | [75 → 0.15, 95 → 0.30] | SNZ-274 (MINIGIOCO_FABBRO §4.2) |
| `crafting.grindSavings` | I gradini del risparmio sugli ingredienti del mortaio dell'alchimista, come quelli della fusione | punteggio, parte | gradini con `minScore` da 1 a 100 e `share` in (0, 0.30], gli uni e le altre sempre più alti | [75 → 0.15, 95 → 0.30] | SNZ-281 (MINIGIOCO_ALCHIMISTA §6.3) |
| `crafting.extraBottleChance` | Quante volte su una un lavoro a mano che imbottiglia (con l'alambicco) dà una boccetta in più, a sorte dal seme dell'ospite: Comune, Buono, Fine, Capolavoro | parte | 4 numeri in [0, 1], mai sotto il grado prima | [0.0, 0.0, 0.5, 1.0] | SNZ-281 (MINIGIOCO_ALCHIMISTA §6.3) |
| `crafting.handwork.stepSeconds` | Il passaggio della camera da una postazione all'altra | secondi | numero > 0 | 1.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.noticeSeconds` | L'avviso all'inizio di ogni fase e fra il mantice e la colata: dice che cosa viene, e intanto i comandi non contano (il momento dopo comincia solo con una pressione nuova) | secondi | numero > 0 | 1.5 | SNZ-338 |
| `crafting.handwork.resultSeconds` | Il riquadro dell'esito alla fine del lavoro | secondi | numero > 0 | 2.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.goodScore` | Quanto vale un gesto «buono» (il perfetto 100, il fuori 0) | punteggio | intero da 1 a 99 | 60 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.bellowsSeconds` | Quanto dura il mantice della fusione | secondi | numero > 0 | 8.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.heatPerPress` | Quanto sale il termometro a ogni pressione del mantice | parte della scala | numero in (0, 1] | 0.12 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.heatLossPerSecond` | Quanto scende da solo il termometro | parte della scala al secondo | numero > 0 | 0.18 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.band` | La fascia giusta del termometro | parte della scala | [da, a] dentro [0, 1], da < a | [0.55, 0.75] | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.pourSeconds` | Quanto si può tenere la colata, al più | secondi | numero > 0 | 3.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.pourPerSecond` | Quanto si riempie lo stampo (1 è la tacca) | parte al secondo | numero > 0 | 0.40 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.pourGood` | Dove lasciare la colata per una colata buona | parte dello stampo | [da, a], 0 ≤ da < a | [0.85, 1.0] | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.pourPerfect` | Dove lasciare la colata per una colata perfetta | parte dello stampo | [da, a] dentro `pourGood` | [0.92, 1.0] | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.bandShare` | Quanto pesa nel punteggio della fusione il tempo nella fascia (il resto è la colata) | parte | numero in [0, 1] | 0.7 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.smelt.weight` | Il peso della fusione nel punteggio del lavoro | peso | intero > 0 | 1 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.hammer.ringSeconds` | Quanto ci mette l'anello a stringersi sul segno | secondi | numero > 0 | 1.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.hammer.pauseSeconds` | La pausa fra due segni della martellatura | secondi | numero > 0 | 0.5 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.hammer.perfect` | Lo scarto di un colpo perfetto, prima o dopo | secondi | numero > 0 | 0.08 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.hammer.good` | Lo scarto di un colpo buono | secondi | numero in (`perfect`, `ringSeconds`] | 0.18 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.hammer.weight` | Il peso della martellatura nel punteggio del lavoro | peso | intero > 0 | 2 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.coolSeconds` | Quanto ci mette il pezzo a raffreddarsi dal rosso al grigio | secondi | numero > 0 | 4.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.strawSeconds` | Il centro della finestra paglia, dall'inizio del raffreddamento | secondi | numero in (0, `coolSeconds`) | 2.5 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.perfectSeconds` | La finestra perfetta dell'immersione, intera, attorno al centro | secondi | numero > 0 | 0.4 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.goodSeconds` | La finestra buona, in più da ogni lato della perfetta | secondi | numero > 0 | 0.5 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.holdSeconds` | Quanto tenere giù il pezzo finché il vapore si ferma (prima, la parte del tenere si dimezza) | secondi | numero > 0 | 1.5 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.timingShare` | Quanto pesa nel punteggio della tempra il momento (il resto è il tenere) | parte | numero in [0, 1] | 0.7 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.quench.weight` | Il peso della tempra nel punteggio del lavoro | peso | intero > 0 | 1 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.sequence.promptSeconds` | Quanto dura la barra di un segno della sequenza | secondi | numero > 0 | 1.0 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.sequence.pauseSeconds` | La pausa fra due segni della sequenza | secondi | numero > 0 | 0.3 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.sequence.perfectShare` | La parte della barra, dall'inizio, in cui il segno è perfetto (dopo è buono) | parte | numero in (0, 1) | 0.5 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.sequence.weight` | Il peso della sequenza nel punteggio del lavoro | peso | intero > 0 | 1 | SNZ-274 (MINIGIOCO_FABBRO §3, §5.3) |
| `crafting.handwork.grind.beatSeconds` | Il tempo fra due battiti del pestello | secondi | numero > 0 | 0.8 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.grind.perfect` | Lo scarto di un battito perfetto, prima o dopo | secondi | numero > 0 | 0.08 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.grind.good` | Lo scarto di un battito buono | secondi | più di `perfect`, sotto metà di `beatSeconds` | 0.18 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.grind.pourSeconds` | Il versamento nel calderone, da solo, alla fine del mortaio | secondi | numero > 0 | 1.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.grind.stages` | Quanti stadi a vista passano le erbe (foglie, poltiglia, polvere) | stadi | intero > 0 | 3 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.grind.weight` | Il peso del mortaio nel punteggio del lavoro | peso | intero > 0 | 1 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.stageSeconds` | Quanto dura uno stadio del calderone | secondi | numero > 0 | 14.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.heatPerPress` | Quanto sale il termometro a ogni pressione (soffietto, ciocco); dalla SNZ-377 non si usa, il fuoco si tiene da sé | parte della scala | numero in (0, 1] | 0.10 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.heatLossPerSecond` | Quanto scende da solo il termometro; dalla SNZ-377 non si usa | parte della scala al secondo | numero > 0 | 0.12 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.bands` | Le fasce di calore degli stadi: `low` dolce, `medium` vivo, `high` forte | parte della scala | tre [da, a] dentro [0, 1], da < a | low [0.30, 0.50], medium [0.50, 0.70], high [0.70, 0.90] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.stirTurnsPerSecond` | La mescolata giusta | giri al secondo | [da, a], 0 < da < a | [0.8, 1.4] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.stirSmoothSeconds` | In quanti secondi, più o meno, la velocità della mescolata segue i giri del mouse, della levetta o dei tasti | secondi | > 0 | 0.75 | SNZ-284 (MINIGIOCO_ALCHIMISTA §2, §8) |
| `crafting.handwork.brew.heatShare` | Quanto pesa nel punteggio del calderone il tempo col calore nella fascia (il resto è la mescolata); dalla SNZ-377 il fuoco si tiene da sé, quindi 0 | parte | numero in [0, 1] | 0.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.colors` | I colori del liquido degli stadi per una pozione senza `brewColors` | colore | 3 × `#rrggbb`, uno per stadio | ["#5a8a3a", "#a0702e", "#c8402e"] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.brew.weight` | Il peso del calderone nel punteggio del lavoro | peso | intero > 0 | 2 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.headSeconds` | Quanto dura la testa (gocce torbide): la sceglie il seme dell'ospite | secondi | [da, a], 0 < da ≤ a | [2.0, 4.0] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.heartSeconds` | Quanto dura il cuore (gocce limpide) | secondi | numero > `cutGood` | 5.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.cutPerfect` | Lo scarto di un taglio perfetto | secondi | numero > 0 | 0.4 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.cutGood` | Lo scarto di un taglio buono | secondi | numero > `cutPerfect` | 1.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.cutTimeout` | Dopo quanto dalla fine del cuore, senza il taglio di fine, la fase va avanti da sola | secondi | numero > `cutGood` | 3.0 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.fillPerSecond` | Quanto si riempie la boccetta (1 è la linea) | parte al secondo | numero > 0 | 0.40 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.fillGood` | Dove lasciare per un riempimento buono | parte della boccetta | [da, a], 0 ≤ da < a | [0.85, 1.0] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.fillPerfect` | Dove lasciare per un riempimento perfetto | parte della boccetta | [da, a] dentro `fillGood` | [0.92, 1.0] | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.cutShare` | Quanto pesa nel punteggio dell'alambicco ognuno dei due tagli (il resto è il riempimento) | parte | numero in [0, 0.5] | 0.35 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `crafting.handwork.distill.weight` | Il peso dell'alambicco nel punteggio del lavoro | peso | intero > 0 | 1 | SNZ-281 (MINIGIOCO_ALCHIMISTA §3, §6.3) |
| `interaction.reach` | Entro quale distanza dal corpo del personaggio compare l'invito di un'interazione (parlare con un mercante; poi il baule, il letto, il portale): basta oltre un bancone | metri del mondo | numero > 0 | 3.0 | SNZ-30 (T-030, la città) |
| `interaction.workReach` | Entro quale distanza dal bordo del lotto si usa una struttura costruita (lavorarci, prendere dal suo deposito): lo controlla l'ospite, non la schermata | metri del mondo | numero > 0 | 4.0 | SNZ-230 |
| `relay.address` | IPv4 del relay delle partite fra case (A-27); vuoto finché il relay non c'è, e allora «Ospita» non lo prova | indirizzo | IPv4 (non 0.0.0.0) o vuoto | vuoto (l'indirizzo lo dà la persona prima di R-6) | R-3 (Ospita via relay) |
| `relay.clientPort` | Porta UDP del relay per i client: va nel codice d'invito di formato 2 | porta | intero da 1 a 65535 | 27450 | R-3 |
| `relay.controlPort` | Porta UDP del canale di controllo del relay, per chi ospita | porta | intero da 1 a 65535, diversa da `clientPort` | 27451 | R-3 |
| `relay.directAttemptSeconds` | Tentativo diretto in rete locale prima del relay, con un codice di formato 2 | secondi | numero > 0 | 2.0 | R-3 (Unisciti) |
| `relay.openTimeoutSeconds` | Entro quanto il relay apre la partita, se no «Ospita» mostra il codice di formato 1 | secondi | numero > 0 | 5.0 | R-3 (Ospita) |
| `relay.pollSeconds` | Ogni quanto chi ospita chiede al relay i client in arrivo | secondi | numero > 0 | 1.0 | R-3 (Ospita) |
| `aggiornamenti.maxManifestBytes` | I byte al più di `aggiornamento.json`: oltre, il manifesto si rifiuta prima di controllarne la firma (`docs/ARCHITETTURA.md` §12.4, M-1) | byte | intero > 0 | 1048576 | SNZ-340 (manifesto e firma); il client in AG-4 |
| `aggiornamenti.maxFiles` | Il numero al più dei file di una versione (M-4) | file | intero > 0 | 4096 | SNZ-340 |
| `aggiornamenti.maxFileBytes` | I byte al più di un file della versione (M-4) | byte | intero > 0, al più `maxTotalBytes` | 1073741824 | SNZ-340 |
| `aggiornamenti.maxTotalBytes` | I byte al più di tutti i file insieme, e dello zip (M-4) | byte | intero > 0 | 2147483648 | SNZ-340 |
| `aggiornamenti.freeSpaceFactor` | Quante volte il totale deve stare nello spazio libero prima di scaricare (M-4) | volte | intero > 0 | 2 | SNZ-340; il controllo dello spazio in AG-4 |
| `enemies.walkShare` | La parte della velocità di corsa (`moveSpeed` dello stadio, `specie.json`) con cui un nemico cammina: pattuglia, va a vedere un rumore, cerca, torna | parte | > 0, al più 1 | 0.45 | SNZ-21 (il Goblin) |
| `enemies.arriveDistance` | Entro quanto da un punto un nemico ci è arrivato | metri | numero > 0 | 0.6 | SNZ-21 |
| `enemies.alertSeconds` | Quanto un nemico resta girato verso un rumore, in allerta, prima di andare a vedere | secondi | numero > 0 | 1.2 | SNZ-21 |
| `enemies.searchSeconds` | Quanto cerca intorno al punto in cui ha perso di vista qualcuno, o ha sentito il rumore, prima di rinunciare e tornare | secondi | numero > 0 | 5.0 | SNZ-21 |
| `enemies.windupSeconds` | Quanto dura il gesto che prepara un attacco, per un'abilità che non ha il suo `windupSeconds`: il colpo arriva alla fine. Ogni attacco vero ha il suo, uguale all'istante del colpo della sua clip in `gioco/asset/ELENCO.md` (SNZ-204) | secondi | numero > 0 | 0.45 | SNZ-21 |
| `enemies.corpseSeconds` | Quanto resta a terra un nemico morto, con l'animazione della morte, prima di sparire; se ha bottino, poi resta il suo corpo da frugare (SNZ-214) | secondi | numero > 0 | 2.5 | SNZ-21 |
| `enemies.lootSpread` | Fin dove cade il bottino di ciò che si rompe; quello dei nemici resta nel corpo (SNZ-214) | metri | da 0 a 200 | 0.8 | SNZ-21 |
| `enemies.corpseDays` | Quanti giorni di gioco resta fuori dal dungeon il corpo di un nemico non frugato; nel dungeon resta fino al reset | giorni | intero ≥ 1 | 3 | SNZ-214 |
| `enemies.fadeSeconds` | In quanto sparisce, sfumando, il corpo di un nemico svuotato | secondi | numero > 0 | 0.6 | SNZ-214 |
| `enemies.attackReach` | La parte della portata della prima abilità dello stadio (`abilita.json`) da cui un nemico attacca: un poco meno, per arrivare davvero | parte | > 0, al più 1 | 0.9 | SNZ-21 |
| `noise.step` | Fin dove si sente chi cammina, da un nemico con l'udito 1 (`senses.hearing` dello stadio) | metri | da 0 a 200 | 4.0 | SNZ-21 |
| `noise.run` | Chi corre | metri | da 0 a 200 | 10.0 | SNZ-21 |
| `noise.dash` | Lo scatto | metri | da 0 a 200 | 9.0 | SNZ-21 |
| `noise.landing` | L'atterraggio di un salto | metri | da 0 a 200 | 8.0 | SNZ-21 |
| `noise.blow` | Un colpo che arriva su qualcuno | metri | da 0 a 200 | 14.0 | SNZ-21 |
| `noise.impact` | Una freccia che si pianta o rimbalza | metri | da 0 a 200 | 9.0 | SNZ-21 |
| `noise.crouchShare` | La parte del rumore dei passi che fa chi è accovacciato (la furtività vera è SNZ-185) | parte | da 0 a 1 | 0.25 | SNZ-21 |
| `noise.wallShare` | La parte di un rumore che passa un muro fra chi lo fa e chi ascolta | parte | da 0 a 1 | 0.4 | SNZ-21 |
| `death.respawnSeconds` | Quanto si resta morti, con la camera sul corpo, prima di rinascere al letto del campo base | secondi | numero > 0 | 10.0 | SNZ-42 (morte, corpo e rinascita) |
| `death.corpseDays` | Per quanti giorni di gioco resta il corpo fuori dal dungeon, se nessuno lo svuota; poi sparisce con ciò che porta | giorni di gioco | intero > 0 | 3 | SNZ-42 |
| `death.bedClearance` | Lo spazio libero attorno al punto in cui si rinasce, accanto al letto: dal centro a ogni lato | metri | numero > 0 | 0.4 | SNZ-42 |
| `death.voidDepth` | Quanto sotto il fondo di un luogo si è caduti nel vuoto: chi è più in basso torna in un punto sicuro del campo base, con inventario, vita ed esperienza com'erano | metri | numero > 0 | 30.0 | SNZ-114 (il ritorno dal vuoto) |
| `knockout.seconds` | Quanto si resta KO a vita zero, se nella partita c'è un compagno in piedi, prima di morire come sempre; da soli non c'è KO | secondi | numero > 0 | 30.0 | SNZ-203 (il KO e la rianimazione) |
| `knockout.rescueSeconds` | Per quanto un compagno tiene premuto il tasto d'interazione per rialzare chi è KO; staccarsi o venire colpiti lo interrompe | secondi | numero > 0 | 3.0 | SNZ-203 |
| `knockout.rescueReach` | Fino a che distanza il compagno rianima: dal centro dell'uno a quello dell'altro | metri | numero > 0 | 1.8 | SNZ-203 |
| `knockout.rescueHealthShare` | La parte della vita massima con cui si rialza chi è rianimato | parte | da 0 (escluso) a 1 | 0.3 | SNZ-203 |
| `knockout.crawlShare` | La parte dell'andatura del passo con cui striscia chi è KO: 0,04 di 5 m/s fa 0,20 m/s, il passo di `ko_crawl` (SNZ-205), a cui le mani non scivolano | parte | da 0 (escluso) a 1 | 0.04 | SNZ-203 |
| `knockout.enemies` | Che cosa fanno i nemici con chi è KO: `ignore` lo lasciano, `engaged` lo finisce solo chi lo stava già colpendo (lo inseguiva e l'aveva a portata), `always` lo finiscono tutti quelli che lo vedono | scelta | `ignore`, `engaged`, `always` | `engaged` | SNZ-203 |
| `toasts.maxLines` | Quante righe al più sta nella pila degli avvisi piccoli, il riassunto («e altri 5 oggetti») compreso | righe | intero ≥ 1 | 5 | SNZ-269 |
| `toasts.seconds` | Quanto resta a schermo un avviso piccolo prima di svanire | secondi | numero > 0 | 4.0 | SNZ-269 |
| `toasts.fadeSeconds` | Quanto dura la dissolvenza alla fine | secondi | da 0 a `toasts.seconds` | 0.6 | SNZ-269 |
| `toasts.staggerSeconds` | Il ritardo fra un avviso e il successivo di uno stesso gruppo: compaiono uno dopo l'altro | secondi | numero ≥ 0 | 0.25 | SNZ-269 |
| `status.temperedSeconds` | Dopo un congelamento, per quanto il nemico è temprato: un'altra freccia di ghiaccio lo rallenta soltanto | secondi | numero > 0 | 6.0 | SNZ-298 (gli stati, docs/ABILITA_CLASSE.md §1.3) |
| `status.temperedSlow` | Quanto toglie al passo e al ritmo d'attacco una freccia di ghiaccio su un temprato | parte | da 0 (escluso) a 1 | 0.4 | SNZ-298 |
| `status.temperedSlowSeconds` | Per quanto dura quel rallentamento | secondi | numero > 0 | 3.0 | SNZ-298 |
| `status.chillSlowPerStack` | Il gelo sul boss (D5): quanto toglie al passo e al ritmo ogni carica; le cariche insieme non oltre 1 | parte | da 0 (escluso) a 1 | 0.2 | SNZ-298 |
| `status.chillMaxStacks` | Le cariche del gelo: all'ultima il boss si congela per `bossFreezeSeconds`, e le cariche ripartono | cariche | intero ≥ 1 | 3 | SNZ-298 |
| `status.chillSeconds` | Quanto dura il gelo, rinnovato da ogni freccia; finito, le cariche tornano a zero | secondi | numero > 0 | 4.0 | SNZ-298 |
| `status.bossFreezeSeconds` | Per quanto si ferma il boss all'ultima carica del gelo | secondi | numero > 0 | 1.0 | SNZ-298 |
| `status.bossTemperedSeconds` | Per quanto il boss resta temprato dopo: il ghiaccio gli dà solo le cariche del gelo, senza fermarlo | secondi | numero > 0 | 15.0 | SNZ-298 |
| `status.bossTauntShare` | La parte della provocazione che vale su un boss | parte | da 0 (escluso) a 1 | 0.5 | SNZ-298 |
| `guild.boardNotices` | Gli annunci normali (`notice` in `quest.json`) sulla bacheca di ogni giocatore: la bacheca è personale (D1 di SNZ-359) | annunci | intero ≥ 1 | 4 | SNZ-364 (i dati), SNZ-366 (le regole della bacheca) |
| `guild.boardBounties` | Le taglie della settimana (`bounty`) sulla bacheca di ogni giocatore | annunci | intero ≥ 0 | 1 | SNZ-364 |
| `guild.boardContracts` | I contratti della settimana (`contract`) sulla bacheca di ogni giocatore | annunci | intero ≥ 0 | 1 | SNZ-364 |
| `guild.activePerPlayer` | Quante quest prese e non consegnate può avere un giocatore insieme | quest | intero ≥ 1 | 3 | SNZ-364 |
| `guild.coinsPerDifficultyLevel` | Quanto cresce il premio in monete per ogni livello di difficoltà del dungeon oltre il primo (0.25 = +25%) | parte | numero ≥ 0 | 0.25 | SNZ-364 |
| `guild.coinItem` | L'oggetto di `oggetti.json` in cui il bancone paga le monete del premio; la validazione all'avvio controlla che ci sia (se `quest.json` ha annunci) | ID | un oggetto dei dati | `coin` | SNZ-367 |
| `guild.deliverPriceShare` | Una quest di raccolta paga almeno questa volta il prezzo di vendita degli oggetti che chiede; si controlla quando gli oggetti avranno un prezzo (ND-14) | volte | numero ≥ 1 | 1.5 | SNZ-364 |
| `classPoints.perFloor` | I punti di classe per ogni piano nuovo raggiunto nella run, scendendo dalla scala al piano dopo | punti | intero ≥ 0 | 1 | SNZ-347 (regola approvata in SNZ-346, ALBERI_CLASSE §3) |
| `classPoints.killsPerPoint` | Ogni quanti nemici abbattuti nella run (da chi gioca o dai compagni entro `progression.shareRadius`) si ha un punto, per difetto | nemici | intero ≥ 1 | 10 | SNZ-347 |
| `classPoints.boss` | I punti del boss vinto nella run | punti | intero ≥ 0 | 5 | SNZ-347 |
| `classPoints.exitBonus` | I punti in più a chi esce vivo dal dungeon, solo se la run ha già dato punti | punti | intero ≥ 0 | 2 | SNZ-347 |
| `classPoints.deathShare` | La parte dei punti della run che resta a chi muore (anche divorato dal reset), per difetto e senza il bonus d'uscita (D-96) | parte | da 0 a 1 | 0.5 | SNZ-347 |

Un parametro nuovo lo porta la card che lo usa: un campo nel record della sua sezione
(`core/Sanzen.Core/Data/Parameters/`), il valore qui sopra e una riga in questa tabella, con unità,
valori ammessi e controllo in `ParametersReader`.

**La camera non sta qui** (D-53, `docs/ARCHITETTURA.md` §7.3): distanza, altezza, campo visivo e
inclinazione sono presentazione e stanno nella scena della camera (T-067); sensibilità, asse invertito e spalla
sono scelte di ogni giocatore, nelle sue opzioni. I numeri di un proiettile (velocità, gravità, misura, durata) sono del
suo tipo, in `proiettili.json`, e l'altezza da cui parte è dell'abilità, in `abilita.json` (SNZ-20, `docs/ARCHITETTURA.md` §7.6).

**La grafica non sta qui** (SNZ-96, `docs/ARCHITETTURA.md` §7.6): i valori di Bassa, Media e Alta e le misure di ombre e
nebbia stanno in `gioco/dati/grafica.json`, che non cambia le regole e non entra nell'impronta dei dati.

**La luce del giorno non sta qui** (SNZ-23, `docs/ARCHITETTURA.md` §7.6): come cambiano con l'ora il sole, il cielo (coi colori, le stelle e le nuvole dipinte, SNZ-271) e la luce
d'ambiente sta in `gioco/dati/luce.json`, anche lui fuori dall'impronta dei dati.

### La crescita del personaggio (`progression`, T-014)

**Valori provvisori, da rivedere col Game designer**: li ha messi T-014 perché la salita di livello si
possa provare. Un nemico ucciso dà `experiencePerKill` a **ogni** personaggio nello stesso luogo entro
`shareRadius` dal punto dell'uccisione; l'esperienza si somma e, superata una soglia, il livello sale
(anche di più livelli insieme, se l'esperienza basta) e compare l'avviso «Livello N». Il livello non
scende mai, nemmeno se le soglie si alzano dopo: un personaggio salvato tiene il suo.

`experiencePerKill` è il valore **di base**, uguale per ogni nemico, finché i nemici non esistono:
quando le specie avranno la loro esperienza nella definizione (T-021, `specie.json`), la darà la
definizione e questo parametro si toglierà, perché un numero sta in un posto solo (sotto).

## Un numero sta in un posto solo

- **Globale** (vale per tutta la partita, non per un contenuto) → `parametri.json`. Esempio: la
  durata del giorno.

  ```json
  { "time": { "dayLengthRealMinutes": 20 } }
  ```

- **Di un contenuto** (una specie, un'abilità, un oggetto…) → nella **definizione di quel contenuto**,
  nel suo file di `gioco/dati/` (§11.2), e **mai** in `parametri.json`. Esempio: la vita del Goblin sta
  nello stadio della specie, in `specie.json`.

  ```json
  { "entries": [ { "id": "goblin", "stages": [
    { "id": "base", "baseStats": { "maxHealth": 30 } } ] } ] }
  ```

  (È la forma di `docs/ARCHITETTURA.md` §11.2; i campi degli stadi li aggiunge alla definizione la card
  della specie, T-021.) Allo stesso modo la ricarica di un'abilità sta in `abilita.json` e il prezzo di un oggetto in
  `oggetti.json`. Nessun numero compare in entrambi i posti.

## Se un parametro manca o non è valido

All'avvio il gioco legge `parametri.json` insieme ai file di definizioni. Se il file manca, non è JSON
valido, o un parametro manca, ha un nome sbagliato, non è un intero o è fuori dai valori ammessi, il
gioco **non entra in partita** e mostra la schermata degli errori nei dati: una riga per errore, con
il file (`parametri.json`), il **percorso del parametro** (per esempio `player.maxHealth`) e il motivo.
Le stesse righe finiscono nel log del motore (`[Sanzen] errore nei dati: …`). Gli errori si vedono
tutti insieme, non uno alla volta.

Senza motore, `strumenti/test-core` carica i dati veri del repository: se `parametri.json` ha un
errore, il test `Load_RealRepositoryData_HasNoErrors` lo nomina nel suo messaggio.

## Dove si vede

Con i dati validi il log di avvio ha la riga
`[Sanzen] parametri: player.maxHealth = <valore>`: cambiando il valore nel file e riavviando, la
riga mostra il valore nuovo. La vita comparirà a schermo con la card del personaggio e dell'interfaccia
che la usa.

## Contenuti provvisori

Come i valori dei parametri, anche questi contenuti sono **segnaposto** da rivedere col Game designer:
li ha messi T-013 perché la creazione del personaggio abbia qualcosa da offrire (RF-11: 1 razza,
2 classi, una da mischia e una a distanza, e i job Fabbro e Alchimista). Gli ID, una volta in
`develop`, non si rinominano (§11.2): il Game designer può cambiare nomi e descrizioni in
`gioco/testi/testi.csv` e aggiungere i campi delle definizioni con le card che li usano.

| File | ID | Nome (IT) | Note |
|---|---|---|---|
| `razze.json` | `human` | Umano | la razza della MVP |
| `classi.json` | `warrior` | Guerriero | da mischia (i `tags` `melee`/`ranged` li aggiunge T-015) |
| `classi.json` | `archer` | Arciere | a distanza |
| `job.json` | `blacksmith` | Fabbro | D-36 |
| `job.json` | `alchemist` | Alchimista | D-36 |

Le descrizioni (`class.<id>.desc`, `job.<id>.desc`) sono provvisorie quanto i nomi.

### Oggetti e tags delle classi (T-015)

Anche questi sono **segnaposto** da rivedere col Game designer: li ha messi T-015 perché l'inventario
abbia qualcosa da mostrare (un materiale e una pozione che si impilano, un'arma da mischia, una a
distanza, un'armatura). Ogni oggetto di `oggetti.json` ha `kind` (`weapon`, `armor`, `potion`,
`resource`, `product`), `stackable` (facoltativo, `false` se manca; armi e armature non si impilano) e
i suoi valori: `damage` per un'arma (quanto aggiunge al danno del personaggio), `damageReduction` per
un'armatura (quanto toglie a ogni colpo subito, senza scendere sotto zero), `heal` per una pozione
(quanta vita rimette, intero ≥ 0; la schermata dell'inventario lo mostra e la pozione di T-018 lo
applica), `classTags` per chi li indossa (basta che la classe abbia uno di quei `tags`; se
manca, la indossano tutte).

| File | ID | Nome (IT) | Valori |
|---|---|---|---|
| `classi.json` | `warrior` | Guerriero | `tags`: `melee` |
| `classi.json` | `archer` | Arciere | `tags`: `ranged` |
| `oggetti.json` | `iron_ore` | Minerale di ferro | risorsa, impilabile |
| `oggetti.json` | `healing_herb` | Erba medicinale | risorsa, impilabile (SNZ-34: dai nodi d'erba; l'icona è il cespo del nodo) |
| `oggetti.json` | `healing_potion` | Pozione di cura | pozione, impilabile, `heal` 30 (la applica T-018) |
| `oggetti.json` | `iron_sword` | Spada di ferro | arma, `damage` 6, `classTags` `melee` |
| `oggetti.json` | `short_bow` | Arco corto | arma, `damage` 5, `classTags` `ranged` |
| `oggetti.json` | `leather_armor` | Armatura di cuoio | armatura, `damageReduction` 2, per tutte le classi |
| `oggetti.json` | `forged_sword` | Spada forgiata | arma, `damage` 9, `classTags` `melee`; dalla Fucina (SNZ-27) |
| `oggetti.json` | `reinforced_bow` | Arco rinforzato | arma, `damage` 8, `classTags` `ranged`; dalla Fucina |
| `oggetti.json` | `iron_breastplate` | Corazza di ferro | armatura, `damageReduction` 4, per tutte le classi; dalla Fucina |
| `oggetti.json` | `iron_helmet` | Elmo di ferro | armatura, `damageReduction` 3, per tutte le classi; dalla Fucina |

### La Fucina (SNZ-27)

Segnaposto anche questi. `strutture.json` ha la struttura `forge` (Fucina; i campi li aggiunge SNZ-26) e `ricette.json` le sue
quattro ricette, tutte del job `blacksmith`, ognuna con `structureId`, `job`, `ingredients` (`itemId`, `quantity` da 1, ogni
oggetto una volta) e `product` (`itemId`, `quantity`): `forged_sword` 4 `iron_ore`, `reinforced_bow` 3, `iron_breastplate` 6,
`iron_helmet` 3. Ogni prodotto supera gli oggetti dello stesso tipo e della stessa classe che nessuna ricetta produce (la prova
`RecipeDefinitionTests`); il confronto col catalogo del fabbro della città arriva con la sua card. Le icone riusano modelli che
c'erano già (`amb_spada`, `mod_arco_corto`, `mod_corazza_guerriero`, `amb_elmo`).

### Il Laboratorio (SNZ-28)

Segnaposto anche questi. `strutture.json` ha la struttura `laboratory` (Laboratorio, il marcatore `struttura` davanti al calderone di
`laboratorio.livello`), con `store` 6 × 4; `ricette.json` le sue due ricette, del job `alchemist`:

| File | Id | Nome | Valori |
|---|---|---|---|
| `oggetti.json` | `healing_herb` | Erba medicinale | risorsa, impilabile (20); lo stesso id della raccolta (SNZ-34) |
| `oggetti.json` | `greater_healing_potion` | Pozione di cura forte | pozione, `heal` 60 (quella della città 30); 3 `healing_herb` |
| `oggetti.json` | `vigor_potion` | Pozione del vigore | pozione, `effects`: `modifier` `damage` `add` 4 per 60 s; 2 `healing_herb` e 1 `iron_ore` |

La prova `RecipeDefinitionTests` controlla che la cura superi quella della città e che l'altra abbia un modificatore a tempo.

### I depositi

Il deposito (SNZ-216): `forge` ha `store` `{ "width": 6, "height": 4 }`, la griglia dove finisce ciò che vi si lavora (una struttura
senza `store` non ha deposito, e le sue ricette non si lavorano). Ogni prodotto ci deve entrare (la prova `RecipeDefinitionTests`).

Nomi e descrizioni (`item.<id>.name`, `item.<id>.desc`) sono in `gioco/testi/testi.csv`.

### La raccolta (`raccolta.json`, SNZ-34)

Segnaposto del developer, da fissare col Game designer. Le regole sono in `docs/ARCHITETTURA.md` §7.5 «La raccolta» e §8.1.

| ID | Marcatore | Pezzi | Dà | Torna dopo |
|---|---|---|---|---|
| `iron_vein` | `nodo_minerale` | `nodo_minerale` (consumato: schiacciato) | `iron_ore` ×2 | 3 giorni |
| `herb_tuft` | `nodo_erba` | `nodo_erba` (consumato: schiacciato) | `healing_herb` ×3 | 2 giorni |
| `crate` | `distruttibile` | `cassa`, non si rompe: si apre (SNZ-241), griglia 6 × 4 | da 2 a 4 voci della tabella del luogo (nel dungeon `room` del piano); fuori dal dungeon vuota | non torna (`days` non conta) |
| `barrel` | `distruttibile` | `barile` → `barile_rotto`, vita 1 | `coin` 1-2 al 40%, `healing_potion` 1 al 15% | 2 giorni |
| `vase` | `distruttibile` | `vaso` → `vaso_rotto`, vita 1 | `coin` 1-2 al 40% | 2 giorni |
| `group_chest` | `grande_cassa` | `grande_cassa` (il modello suo dalla SNZ-258, senza `scale`), si apre (SNZ-254), griglia 10 × 8 | niente da sé: chi arriva nel suo luogo vi lascia gli oggetti `resource`, `potion` e `product` (`deposit.kinds`), tranne le prime 5 pozioni di ogni oggetto (`deposit.keep`, la cintura) e ciò che in `oggetti.json` ha `deposit: false` (`coin`) | non torna (`days` non conta) |

### Le facce (`face`, SNZ-147)

Solo aspetto: nessuna regola del gioco li guarda. Li legge `FaceMotion`, per tutti i personaggi.

| Chiave | Valore | Che cosa fa |
|---|---|---|
| `blinkMinSeconds`, `blinkMaxSeconds` | 3, 6 | Ogni quanto si battono le ciglia: a caso fra i due |
| `blinkSeconds` | 0.12 | Per quanto gli occhi restano chiusi |
| `browSeconds` | 0.12 | In quanto le sopracciglia cambiano posto; occhi e bocca scattano |
| `talkMouthSeconds`, `talkMouths` | 0.1, `neutral` `ajar` `open` | Parlando: ogni quanto cambia la bocca, e fra quali pose |
| `hurtSeconds` | 0.6 | Quanto dura la faccia di dolore |
| `visibleDistance` | 20 | Oltre questi metri dalla camera la faccia sta ferma |
| `maxSeconds` | 60 | La durata più lunga di un'espressione o di un parlato in rete |
| `requestSeconds` | 0.2 | Il tempo minimo fra due richieste dello stesso client |
| `actionLeastSeconds` | 0.3 | Quanto resta almeno la faccia di un'azione, prima di quella di un'altra con la stessa precedenza (SNZ-152) |
| `highFallMeters` | 2 | Da quanti metri sotto il punto più alto chi cade si spaventa; un salto ne fa 1,1 |
| `lowHealthShare` | 0.3 | Fino a quale parte della vita massima si è affaticati |

Quale azione fa quale faccia, e per quanti secondi, è in `azioni_faccia.json`.

### Combattimento e abilità (T-018)

**Valori provvisori, da rivedere col Game designer.** Le statistiche di chi combatte sono
`max_health`, `damage` e `damage_reduction`; quella finale è `(base + Σ add) × (1 + Σ multiply)` sui
modificatori di tutte le fonti. Per il personaggio la base è `player.maxHealth` e `player.damage`, e le fonti
sono la classe (`modifiers` in `classi.json`, oggi vuoti), il livello (`progression.maxHealthPerLevel` e
`damagePerLevel`) e l'equipaggiamento (`damage` dell'arma, `damageReduction` dell'armatura). Un colpo vale
il danno di chi colpisce per lo `scale` dell'effetto, arrotondato, meno la riduzione di chi lo subisce, mai
sotto zero; i colpi non feriscono i compagni (D-37).

Le abilità stanno in `abilita.json`: `targeting` (`shape` `self`, o `melee_arc` con `range` in metri e
`arcDegrees`), `cooldownSeconds` (≥ 0) ed `effects`, ognuno col suo `type` scritto per primo: `damage`
(`scale`, > 0, 1 se manca), `heal` (`amount`, intero > 0), `modifier` (`stat`, `kind` `add`/`multiply`,
`value`, `durationSeconds` > 0). La classe nomina il suo attacco base con `basicAttack`.

| File | ID | Valori |
|---|---|---|
| `abilita.json` | `basic_strike` | `melee_arc`, `range` 1.8, `arcDegrees` 100, `cooldownSeconds` 0.5, un `damage` con `scale` 1 |
| `abilita.json` | `basic_strike`, `arrow_shot` | `staminaCost` 20 il colpo, 25 la freccia (SNZ-246): la stamina che costa usarla a chi ne ha; 0 se manca, al più 10000 |
| `classi.json` | `warrior`, `archer` | `stamina`: `max` 100, `perSecond` 20 (SNZ-246). A zero è finita finché non torna piena: gli attacchi partono più piano (`combat.spentSlowdown`) e non spendono, lo scudo si alza in `guard.raiseSeconds` (0,15) per `combat.spentSlowdown`; torna di `perSecond` al secondo, non a scudo alzato. Lo scudo del guerriero (`guard.staminaPerBlock` 25) spende la stessa |
| `classi.json` | `warrior`, `archer` | `basicAttack`: `basic_strike` (l'arciere avrà il suo proiettile con T-020) |
| `classi.json` | `warrior`, `archer` | `abilities` (SNZ-297): le abilità dei due posti della classe, in ordine di comando (`ability_1`: R, o LB tenuto + X; `ability_2`: F, o LB tenuto + Y), al più 2 e diverse, dal livello 1. Vuote finché non arrivano le abilità vere (docs/ABILITA_CLASSE.md §9, card C, D, E). Ognuna ha in `abilita.json` il suo `staminaCost` e il suo `cooldownSeconds`; senza la stamina che costa, o con la stamina finita, non parte (la persona, 18/12, D4), e lo dice un avviso |
| `classi.json` | `warrior`, `archer` | `visual`: la scena coi pezzi addosso; `showsWeapon` `true` per il guerriero, `false` per l'arciere finché colpisce da vicino (SNZ-5) |
| `oggetti.json` | `healing_potion` | `heal` 30: la cura della pozione, applicata con l'effetto `heal` |

Il nemico di prova della scena di prova non è nei dati: i suoi valori (vita 30, danno 8, l'animazione della
morte di 0,4 secondi) stanno in `scenes/world/test_dummy.tscn`, e l'esperienza che dà è
`progression.experiencePerKill`. I nemici veri sono le specie di `specie.json` (T-021).
