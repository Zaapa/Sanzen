# Elenco degli asset

File → uso (criterio di T-005 e T-006, `docs/ARCHITETTURA.md` §7.1 e §11.6).

## Modelli Blockbench (`gioco/asset/modelli/`)

Il formato e i nomi sono in `docs/ARCHITETTURA.md` §7.4.

| File | Uso |
|---|---|
| `tavolozza.json` | I colori ammessi nelle texture dei modelli, ognuno col nome; li controlla `strumenti/verifica_modelli` (T-063). |
| `base.bbmodel` · `base.png` | Corpo comune dei personaggi: 15 ossa, 25 cubi (6 `giunto_*`, a filo coi pezzi dalla T-071), 16 socket; alto 36 unità. Lo monta a scala 0,75 `gioco/scenes/visual/base_body.tscn`, mostrato dal giocatore locale (`player.tscn`) e dalle pedine degli altri (`player_avatar.tscn`). |
| `base_animazioni.bbmodel` | Animazioni provvisorie del corpo comune (SNZ-88): lo scheletro di `base.bbmodel`, nessun cubo. `idle` (2,4 s, ciclo), `walk`, `walk_left`, `walk_right` (0,8 s, ciclo; un ciclo copre 3,75 m in avanti e 1,875 m di lato nella misura del modello, 2,81 m e 1,41 m a scala 0,75), `run` (0,8 s, ciclo, 5,63 m nella misura del modello, 4,22 m a scala 0,75; la scrive `prova/genera_corsa.py`, SNZ-111), `crouch_idle` (2,4 s, ciclo) e `crouch_walk` (0,8 s, ciclo, 1,55 m a scala 0,75), accovacciati (le scrive `prova/genera_accovacciata.py`, SNZ-112), `slide` (0,8 s, si ferma sull'ultima posa; la scivolata, la scrive `prova/genera_scivolata.py`, SNZ-119), `jump` e `leap` (0,8 s, il volo dallo stacco ai piedi che cercano terra: il salto da fermi e quello in corsa, con la gamba sinistra davanti; il punto lo dice la velocità verticale) e `land` (0,4 s, l'atterraggio), che si fermano sull'ultima posa (le scrive `prova/genera_salto.py`, SNZ-118), `dash` e `dash_back` (0,4 s, si fermano sull'ultima posa; nel gioco durano quanto il dash, la gamba sinistra davanti; le scrive `prova/genera_scatto.py`, SNZ-113), `draw_hip_back` e `draw_back` (0,67 s, si fermano sull'ultima posa; solo busto, testa e braccia: i gesti con cui si estrae l'arma, dal fianco e dalla schiena o solo dalla schiena), `bow_ready` (0,8 s: la mano verso la faretra e la freccia sotto il mento, il corpo che si mette di fianco col braccio dell'arco teso), `bow_draw` (0,8 s: la corda fin sotto il mento, accanto alla mascella, il gioco la ferma al punto della carica) e `bow_release` (0,7 s: scocca e torna alla posa da cui comincia `bow_ready`), che si fermano sull'ultima posa, e `bow_hold` (2,4 s, ciclo: la corda tesa, col respiro), il tiro con l'arco: bacino e gambe di fianco a 64°, busto a 76°, l'arco lo mette dritto nella mano il gioco (le scrive `prova/genera_arco.py`, SNZ-163), `shield_raise` (0,133 s: lo scudo è pronto all'ultimo campione, a 0,133 s), `shield_block` (0,4 s: il colpo parato, lo scudo cede indietro col busto fino a 0,067 s e a 0,4 s è di nuovo in guardia), `shield_parry` (0,3 s: la parata perfetta, la spinta in avanti di 2 unità ha il culmine a 0,1 s, a 0,3 s si è in guardia) e `shield_lower` (0,267 s, fino alla posa di `idle` al primo campione), che si fermano sull'ultima posa, e `shield_hold` (1,2 s, ciclo: la guardia col respiro), la parata con lo scudo del guerriero: solo busto, testa e braccia, sopra il passo, da fermi e camminando; lo scudo grande dritto davanti al petto, con la faccia al bersaglio e il bordo sotto gli occhi, l'avambraccio quasi orizzontale davanti alla spalla sinistra, la spada nella destra avanti e alta, pronta al contrattacco (le scrive `prova/genera_scudo.py`, SNZ-191), `attack`, `attack_2` (0,8 s, la lama arriva a 0,17 e 0,15 s), `attack_3` (0,93 s, a 0,25 s) e `attack_draw` (0,8 s, a 0,18 s), una volta, tutto il corpo: i tre colpi di spada in fila e il fendente che la estrae (gesti e colpi li scrive `prova/genera_spada.py`), `guard` (1,2 s, ciclo, la guardia a mani nude), `jab_right` e `jab_left` (0,4333 s, una volta, speculari, colpo a 0,1333 s a 0,79 m davanti al centro del corpo; cominciano e finiscono nella posa di `guard`), `death` (1,2 s, resta a terra). |
| `base_animazioni.bbmodel`: il KO (SNZ-205) | Le clip di chi è KO e di chi lo rianima, nello scheletro comune (le scrive `prova/genera_ko.py`, che con `--misure` stampa pieghe, quote da terra e questi istanti). Chi è KO sta bocconi sugli avambracci, la testa alta, le gambe distese all'indietro lungo il terreno, appena divaricate (14°), i piedi con la punta in giù (SNZ-211: prima erano «a rana», con gli stinchi piegati in su, e strisciando un piede saliva a 0,5 m); la clip resta sul posto col bacino a z = 0 e la testa verso −z, il centro del busto 0,30 m davanti al bacino e la schiena al più a 0,52 m da terra (11 unità). `ko_fall` (1,1 s, si ferma sull'ultima posa): le gambe cedono, **le ginocchia battono a terra a 0,467 s**, si cade in avanti, **mani e avambracci a terra a 0,733 s**, e all'ultimo campione è la posa con cui comincia `ko_idle`. `ko_idle` (1,2 s, ciclo): a terra fermo, il fiato corto, due respiri (il petto su a 0,2 e a 0,8 s). `ko_crawl` (1,6 s, ciclo): striscia sui gomiti, un braccio per volta con la gamba dalla stessa parte che si piega di lato (il ginocchio a 40°, il piede sempre vicino a terra: le giunture delle gambe restano sotto 0,32 m); la mano sinistra prende terra a 0 s e tira fino a 0,8 s, la destra da 0,8 a 1,6 s. **Un ciclo fa 6,9 unità, 0,32 m a scala 0,75: 0,20 m/s** perché la mano a terra non scivoli; la strada la fa il gioco. `ko_rise` (1,6 s, si ferma sull'ultima posa), chi viene rianimato: parte dalla posa distesa di `ko_idle`, a quattro zampe a 0,533 s, in ginocchio col busto su a 0,867 s (il piede sinistro passa avanti), **in piedi nella posa di `idle` a 1,6 s**; nel passo il bacino sale al più di 0,9 unità sopra la posa in piedi. `revive` (1,2 s, ciclo), chi rianima: in ginocchio sul destro, chinato, le mani sulla schiena del compagno che premono due volte per ciclo (giù a 0,3 e a 0,9 s, di 1 unità); i palmi a 0,47 m davanti al proprio bacino e a 0,45 m da terra, cioè sulla schiena di chi è in `ko_idle`: chi rianima si mette di fronte al busto del compagno, col bacino a circa 0,47 m dal centro del busto. Tutto entro BendLimits. Il corpo non va sotto terra; i pezzi delle classi indossati (corazza, schiniere, bracciali, tracolla, sciarpa) e i vestiti entrano al più 0,5 unità (2,3 cm), lo scudo e l'arco riposti sulla schiena restano a 5,6 unità e più; il corpo non poggia sempre a terra: un pezzo indossato di una classe (le ginocchiere del guerriero) lo tiene fino a 0,9 unità (4 cm) sopra; le punte delle barbe lunghe (`due_punte`, `intrecciata`) toccano terra per 0,9 unità (4,3 cm). Le armi in mano andrebbero sotto terra (lo scudo 2,1 unità, l'arco 5,8): a terra si tengono riposte. |
| `base_animazioni.bbmodel`: le abilità (SNZ-303) | Le clip delle prime abilità di classe (docs/ABILITA_CLASSE.md), sul posto come i colpi: il corpo lo sposta il codice. Le scrive `prova/genera_abilita.py` (`--misure` stampa pieghe, quote dei piedi, compenetrazioni e i passaggi della lama). `leap_guard` (1,0 s, si ferma sull'ultima posa), il Balzo del protettore: si accuccia dietro lo scudo alzato fino a 0,167 s, **si stacca a 0,2 s**, vola raccolto con lo scudo davanti e più alto della guardia (i piedi salgono al più di 2,6 unità: l'arco lo fa il codice), **tocca terra a 0,7 s** (0,5 s di volo), si schiaccia sull'impatto fino a 0,8 s e a 1,0 s è in guardia con lo scudo alzato, la posa di `shield_hold` sopra le gambe larghe: la protezione continua con lo scudo alzato. Il codice muove il corpo da 0,2 a 0,7 s; l'onda (`abilita_onda`, sotto) parte a 0,7 s dove tocca. `whirlwind` (1,0 s, si ferma sull'ultima posa), il Turbine: si carica girando a destra (0,1 s), poi il bacino, e con lui tutto il corpo, fa due giri interi verso la sinistra (da −32° a 712°, quasi a passo costante da 0,2 a 0,8 s) con la spada tesa in orizzontale a destra, il filo in avanti, e lo scudo stretto al petto; a 1,0 s guarda di nuovo avanti con la spada pronta. **La lama passa davanti a 0,23 s e a 0,60 s**; la punta arriva a 1,57 m dal centro. I piedi non scivolano: restano piantati mentre il corpo gira e lo seguono a passi, a turno, uno ogni 90° di giro (si alzano al più di 1,6 unità); camminando, le gambe non vanno mischiate col passo. `bow_nock` (0,6 s, si ferma sull'ultima posa), l'arciere incocca la freccia speciale: comincia e finisce nella posa in cui finisce `bow_ready` (di fianco, la freccia sotto il mento); la mano destra torna alla faretra (a 0,23 s), sfila la freccia (0,31 s) e la rimette sulla corda; corpo e braccio dell'arco fermi. È una clip `bow_`, coi limiti di piega del tiro. Tutto entro BendLimits; nel balzo il pugno dello scudo non entra più nella coscia (lo scudo resta 3,5 unità più su e 2 più avanti della guardia dall'accucciata all'impatto) e a 1,0 s si torna alla posa del primo campione; lo spallaccio sinistro entra nel petto di 0,18 unità; nel turbine i pugni stanno bassi e larghi e lo spallaccio destro resta fuori dalla testa (il braccio entra nel petto di 0,57 solo nella posa di partenza, quella della guardia). La punta arriva a 1,57 m. |

### Vestiti e capelli (SNZ-120)

La prima serie. Li scrive `prova/genera_vestiti.py`, con la guida di `docs/ARCHITETTURA.md` §7.4; `prova/foglio_vestiti.py` li disegna addosso
al corpo e cerca la pelle che spunta. Accanto a ogni `.bbmodel` il suo PNG. Li mostra `Wardrobe`, da `gioco/dati/vestiti.json`; i colori sono in
`gioco/dati/tinte.json`. Fra parentesi l'ID.

| File | Triangoli | Uso |
|---|---|---|
| `abito_capelli_corti` | 130 | Corti e spettinati (`hair_short`): una calotta e sei ciuffi girati ognuno per conto suo. |
| `abito_capelli_lunghi` | 166 | Lunghi e sciolti (`hair_long`). Dalla nuca scendono continui sulla schiena fino alla vita, si stringono e finiscono sfrangiati (`hair_back_1` … `_3`). |
| `abito_capelli_treccia` | 142 | Tirati indietro, con la treccia e il nastro rosso (`hair_braid`); la treccia cade (`hair_back_1` … `_4`). Un'altra scelta, `hair_none`, non ha modello. |
| `abito_capelli_caschetto` | 72 | Dritti e tagliati pari sopra le spalle, con la frangia piena (`hair_bob`, SNZ-145 come i sei che seguono). |
| `abito_capelli_ricci` | 180 | Una nuvola di ricci larga quasi quanto le spalle (`hair_curls`): non le tocca. |
| `abito_capelli_coda` | 118 | Coda alta e larga, col laccio rosso (`hair_ponytail`): fa l'arco e cade (`hair_back_1` … `_4`). |
| `abito_capelli_chignon` | 118 | Crocchia tonda in cima alla testa, col nastro rosso alla base (`hair_bun`). Il più alto: arriva a y = 42,5. |
| `abito_capelli_trecce` | 226 | La riga in mezzo e due trecce dietro le spalle, coi nastri rossi (`hair_two_braids`); cadono (`hair_left_*`, `hair_right_*`). |
| `abito_capelli_dreadlock` | 166 | Cordoni di lunghezze diverse con qualche anello d'oro (`hair_dreadlocks`); quelli sulla schiena cadono, ognuno per conto suo (`hair_back1_*` … `hair_back4_*`). |
| `abito_capelli_cresta` | 106 | Tempie rasate e cresta a ventaglio fino alla nuca (`hair_mohawk`). |
| `abito_capelli_rasati` | 82 | Un velo a filo della testa, con l'attaccatura squadrata e le basette (`hair_buzz`). |
| `abito_capelli_ciuffo` | 130 | Lati rasati e un ciuffo pieno buttato da una parte (`hair_quiff`). |
| `abito_capelli_indietro` | 106 | Lisci, pettinati all'indietro, a punta sulla nuca (`hair_swept_back`). |
| `abito_capelli_mossi` | 154 | Mossi e spettinati, di media lunghezza: coprono le orecchie (`hair_wavy`). |
| `abito_capelli_mezza_coda` | 130 | Un codino corto legato col cuoio e il resto sciolto fino alle spalle (`hair_half_up`); le tre ciocche in fondo cadono (`hair_left_*`, `hair_back_*`, `hair_right_*`). |
| `abito_capelli_corona` | 84 | Niente in cima, folti ai lati e sulla nuca (`hair_horseshoe`). |
| `abito_sopra_camicia` | 272 | Camicia da contadino (`shirt`): colletto aperto, lacci, maniche gonfie al polso, infilata nella cintura. |
| `abito_sopra_tunica` | 294 | Tunica (`tunic`) a maniche corte sul lino, cintura, scarsella davanti, orli ricamati. La falda in vita è ferma, i teli seguono le cosce. |
| `abito_sopra_gilet` | 200 | Gilet di cuoio (`vest`) aperto sulla camicia di lino con le maniche rimboccate, bracciali. Il gomito resta nudo apposta. |
| `abito_sopra_farsetto` | 236 | Farsetto imbottito a rombi (`doublet`, SNZ-164), abbottonato davanti, maniche lunghe coi polsi rivoltati e una falda corta ferma sul bacino. |
| `abito_sopra_casacca` | 248 | Casacca incrociata davanti (`wrap_coat`, SNZ-164), maniche a campana fin sotto il gomito, fusciacca annodata coi due capi sul davanti. |
| `abito_sotto_pantaloni` | 180 | Pantaloni lunghi (`trousers`), con una toppa di cuoio sul ginocchio. |
| `abito_sotto_corti` | 204 | Brache corte e gonfie, e le gambe fasciate di lino (`shorts`). |
| `abito_sotto_gonnellino` | 216 | Gonnellino a pieghe sulle calzebraghe di lana (`kilt`): ogni coscia porta la sua metà. |
| `abito_sotto_grembiule` | 216 | Pantaloni lisci e grembiule di cuoio da bottega (`apron`, SNZ-164): la pettorina ferma sul bacino, i due teli con la tasca seguono le cosce. |
| `abito_sotto_sbuffi` | 204 | Calzoni a sbuffo fin sopra il ginocchio, a strisce aperte sul lino, e le calze tinte più scure (`puffed_breeches`, SNZ-164). |
| `abito_scarpe_basse` | 68 | Scarpe basse a punta, con la fibbia e il calzino (`low_shoes`). |
| `abito_scarpe_stivali` | 144 | Stivali fin sotto il ginocchio, col risvolto (`boots`). |
| `abito_scarpe_sandali` | 156 | Sandali di cuoio, due cinghie sul piede e due lacci attorno allo stinco, sulle calze di lana tinte (`sandals`, SNZ-164). |
| `abito_scarpe_scarponcini` | 168 | Scarponcini alla caviglia, punta rinforzata, lacci di lino e collo imbottito (`ankle_boots`, SNZ-164). |

### Nemici (SNZ-5)

Li disegna `prova/genera_goblin.py`, con gli attrezzi di `prova/creature.py`; con `--misure` ne controlla ingombri, pieghe, passi e istanti senza
scrivere. Hanno le 15 ossa comuni coi pivot loro (gambe corte, braccia lunghe, testa in avanti) e tre in più: `ear_l`, `ear_r` e `weapon`, figlia
di `hand_r`. Le animazioni sono nel loro file: con quelle di `base_animazioni.bbmodel` i piedi affonderebbero, perché la gamba è lunga 9 o 11 unità
e non 15, e il corpo starebbe dritto. Accanto a ogni `.bbmodel` il suo PNG. Occhi, bocca e sopracciglia sono del modulo della faccia (sotto, «Facce»), sul
`socket_bocca` della testa: il muso ha solo i fianchi della bocca. Guardano −Z. Misure a scala 0,75.

| File | Scena (`visual`) | Triangoli | Uso |
|---|---|---|---|
| `goblin` | `goblin.tscn` (`goblin`) | 984 | Il Goblin: alto 1,29 m nella posa di guardia, gobbo, orecchie lunghe (1,3 m da punta a punta), occhi gialli accesi, sciarpa rossa, fagotto e una lama di sega legata a un manico. `idle` (1,6 s, ciclo), `walk` (0,6 s, ciclo di 1,27 m, saltellante), `attack` (1 s, una volta: alza la lama fino a 0,27 s, la tiene alta, **colpisce a 0,567 s** a 1,5 m davanti a sé, torna in guardia), `death` (1,2 s: cade di schiena e si affloscia, ogni arto a terra; la lama gli cade di mano). |
| `goblin_veteran` | `goblin_veteran.tscn` (`goblin_veteran`) | 972 | Il Goblin Veterano: alto 1,57 m col pennacchio, più largo e dritto, la pelle spenta e le cicatrici, un occhio solo e acceso, l'orecchio destro mozzo; elmo col pennacchio rosso, spallaccio a sinistra, piastra, gambale, mantello a brandelli e un'ascia da guerra tenuta in alto. `idle` (2 s, ciclo, di tre quarti), `walk` (0,8 s, ciclo di 1,13 m, pesante), `attack` (1,5 s, una volta: alza l'ascia fino a 0,53 s, la tiene, **colpisce a 0,833 s** a 1,7 m davanti a sé, l'ascia resta piantata a terra fino a 1,07 s), `death` (1,6 s: cede sulle ginocchia e crolla in avanti, lungo disteso; l'ascia gli cade accanto). |
| `goblin_king` | `goblin_king.tscn` (`goblin_king`) | 1470 | Il Re dei Lumi, il boss (`prova/genera_re.py`): vedi «Il Re dei Lumi» sotto. |

**Gli arti che si possono staccare.** Il modello intero non ha niente di rosso: ogni punto di taglio ha due socket, e il taglio è un tappo che ci si
monta (`ModularRig.Mount`) solo quando l'arto manca. `socket_taglio_*` sta sul corpo, `socket_arto_*` sull'arto; tutti e due con +Y verso fuori dal
taglio. Con l'osso se ne vanno i suoi figli: con `head` le orecchie, col braccio o l'avambraccio destro anche `weapon`.

| Osso che si stacca | Punto di taglio | Socket sul corpo | Tappo: Goblin · Veterano | Socket sull'arto | Tappo: Goblin · Veterano |
|---|---|---|---|---|---|
| `head` | il collo | `socket_taglio_testa` (`torso`) | `grande` · `grande` | `socket_arto_testa` | `grande` · `grande` |
| `upper_arm_l`, `_r` | la spalla, sul fianco del petto | `socket_taglio_spalla_l`, `_r` (`torso`) | `piccolo` · `grande` | `socket_arto_spalla_l`, `_r` | `piccolo` · `grande` |
| `forearm_l`, `_r` | appena sopra il gomito | `socket_taglio_gomito_l`, `_r` (`upper_arm_*`) | `giunto_piccolo` · `giunto_grande` | `socket_arto_gomito_l`, `_r` | `piccolo` · `grande` |
| `shin_l`, `_r` | appena sopra il ginocchio | `socket_taglio_ginocchio_l`, `_r` (`thigh_*`) | `giunto_piccolo` · `giunto_grande` | `socket_arto_ginocchio_l`, `_r` | `piccolo` · `grande` |
| `ear_l`, `ear_r` (solo il Goblin) | il fianco del cranio | `socket_taglio_orecchio_l`, `_r` (`head`) | `orecchio` | `socket_arto_orecchio_l`, `_r` | `orecchio` |

| Tappo | Triangoli | Misura |
|---|---|---|
| `mod_taglio_piccolo` · `mod_taglio_grande` | 10 | 3 × 2 × 3 · 4 × 2 × 4. Rosso scuro in due toni, in cima il centro chiaro; la base, sull'origine, non si disegna. |
| `mod_taglio_giunto_piccolo` · `mod_taglio_giunto_grande` | 10 | 3 × 3 × 3 · 4 × 3 × 4. Più alti: coprono la punta che `giunto_gomito_*` o `giunto_ginocchio_*` lascia sul corpo se l'osso dell'arto si riduce a zero. |
| `mod_taglio_orecchio` | 10 | 3 × 1 × 2. |

Sull'arto staccato la cima del giunto resta pesata sull'osso padre: lì il padre deve restare nella posa di riposo, coi suoi cubi nascosti.

### Le specie dei piani 1-4 (SNZ-167)

Scelte dalla persona il 16/12/2026 fra le proposte di SNZ-166 (i modelli di prova dei due giri sono stati tolti). Li disegna `prova/genera_bestie.py`
(poi `strumenti/verifica_modelli --correggi`); con `--misure` ne controlla ingombri, pieghe, pavimento, cicli e l'istante del colpo senza scrivere.
Accanto a ogni `.bbmodel` il suo PNG, e per il ragno `_emissivo.png` con le uova. Guardano −Z. Misure a scala 0,75, come il Goblin; le scene
`visual` sono `lantern_spider.tscn` e `pit_grub.tscn` (SNZ-175). Nel ragno il nodo `Glow`, un `AnimationPlayer` con `idle`, `walk`, `attack` e `death` come
il modello, fa pulsare le uova (un materiale della scena al posto di quello importato, come la lanterna del Re) e la luce `Light` sull'addome, le fa
divampare al morso e le spegne in tre battiti nella morte. Il balzo della larva in avanti lo fa il gioco, coi tratti di `lunge` in `abilita.json`.

| File | Triangoli | Uso |
|---|---|---|
| `lantern_spider` | 492 | Il Ragno di Lume: otto zampe a segmenti netti di ferro e pelliccia, in una gabbia larga 1,5 m e alta 0,73; addome di legno scuro coi gruppi di uova accese color fiamma, zanne color cera. Scheletro comune: le zampe 1 sono le braccia (`upper_arm`, `forearm`, `hand`), le 4 le gambe (`thigh`, `shin`, `foot`); in più `leg_2_a/b/c_l`/`_r` (dal busto), `leg_3_a/b/c_l`/`_r` (dal bacino), `abdomen`, `fang_l`/`_r`. `idle` (1,8 s, ciclo: le zampe si spostano a turno, l'addome respira), `walk` (0,5 s, ciclo di 0,77 m, quattro zampe per volta), `attack` (0,9 s, una volta: si alza sulle zampe di dietro fino a 0,47 s con le zanne aperte, **morde a 0,5 s** a 0,68 m davanti al centro, torna in posa a 0,9 s), `hit` (0,3 s), `death` (1,2 s: raccoglie le zampe, si rovescia sul fianco e resta sul dorso con le zampe chiuse). |
| `pit_grub` | 336 | La Larva di Pozzo: un verme color cera di cinque segmenti tondi che si restringono verso la coda, coi solchi scuri fra l'uno e l'altro, le pieghe sul dorso, una cresta per segmento come una vertebra e la punta della coda; davanti la bocca tonda rosso scuro con la corona di denti. Lunga 1,17 m e alta 0,45 m distesa. Senza braccia né gambe: il bacino è il segmento di mezzo, e in più `seg_2`, `seg_1` (la testa), `jaw`, `seg_4`, `seg_5`. `idle` (2 s, ciclo), `walk` (0,8 s, ciclo: la gobba che passa dalla coda alla testa; senza piedi, la strada di un ciclo non si misura e la velocità la dà il gioco), `attack` (1 s, una volta, il balzo: si acquatta e raccoglie la coda fino a 0,3 s, scatta in alto con la bocca aperta fino a 0,43 s, **morde a 0,467 s** con la bocca fra 1,38 e 1,72 m d'altezza (la testa di un personaggio), 0,5 m davanti alla radice, resta in alto fino a 0,53 s, ricade a terra a 0,8 s e torna in posa a 1 s. In su la porta la clip, che arriva a 1,77 m; **in avanti no**: la radice resta a z = 0 e la sposta il gioco (SNZ-175). La clip presuppone 3 m in tutto: 2,5 m da 0,3 a 0,467 s (15 m/s) e 0,5 m da 0,467 a 0,8 s, poi fermo; così il morso cade su un bersaglio a circa 3 m), `hit` (0,3 s), `death` (1 s: si gira sul fianco e si arrotola a C). |

### Il Re dei Lumi (SNZ-5)

Il boss del primo dungeon, `goblin_king`: alto 2,6 m nella posa di guardia, lungo e curvo, la corona di candele accese, il mantello di tende e un
lampione per scettro. Lo disegna `prova/genera_re.py`, con gli attacchi in `prova/mosse_re.py` (`--misure` lo controlla; `--guarda CARTELLA` scrive le copie da aprire in Blockbench) sulla
figura di `prova/genera_boss.py`. Ossa in più delle 15: `ear_l`, `ear_r`, `weapon` (il lampione, figlia di `hand_r`), `crown` (figlia di `head`), `cloak`
(figlia di `torso`), `flames` e `blaze` (figlie di `crown`: le fiamme, e le lingue nascoste nella cera). Tre texture, tre materiali: la sua,
`_emissivo` per gli occhi, `_luce_emissivo` per il vetro e le fiamme.

| Animazione | Durata | Che cosa succede |
|---|---|---|
| `idle` | 2,4 s, ciclo | Respira e si guarda attorno; il lampione è piantato a terra. |
| `walk` | 1,07 s, ciclo di 1,41 m (1,3 m/s) | Impettito, il lampione in mano come uno scettro. |
| `hit` | 0,5 s | Scatta indietro (il colmo a 0,1 s) e torna in guardia. |
| `attack_sweep`, la Giravolta | 3,33 s | Prepara per 0,93 s: si avvolge, la lanterna alta a destra, la mano sinistra che indica. **Colpisce da 0,933 a 2,133 s**, con l'osso `weapon` (la punta è `socket_lanterna`): due giri interi verso la sua sinistra, uno ogni 0,6 s circa, la lanterna a 3,5 m dal centro e a 1,4-1,7 m da terra (da 1,1 s in poi). **Avanza di 3 m**, dritto davanti a sé, da 0,933 a 2,133 s, a velocità costante (2,5 m/s): l'animazione resta sul posto e il corpo lo sposta il codice; così i piedi, che girano uno alla volta sulla pianta, non scivolano. Se non lo si sposta, o lo si sposta a un'altra velocità, pattinano. Poi il lampione lo trascina ancora un po' (2,47 s), resta piegato e scoperto fino a 2,9 s, e torna in guardia. |
| `attack_vault`, il Salto del lampione | 2,93 s | Carica il lampione dietro la spalla, lo **pianta a 0,8 s** e si schiaccia; si tira su di forza, **si stacca da terra a 1,03 s** e porta il lampione con sé. In cima il bacino è **a 4 m** e i piedi a 2,6, quasi fermo da 1,4 a 1,7 s, col mantello aperto e la corona che divampa; poi piomba giù in un quinto di secondo. **Batte a 1,9 s**: è un istante solo, e l'anello parte da dove si trova `socket_puntale` (osso `weapon`), 0,5 m a destra e 1,1 m davanti ai suoi piedi. Si schiaccia, rimbalza (2,1 s) e resta scoperto da 2 a 2,7 s. **Altezza massima 6,53 m** (la corona e il lampione, a 1,53 s): la stanza del boss vuole un soffitto di almeno 7 m; sotto, lo attraversa. |
| `attack_edict`, l'Editto | 2,67 s | Chiama i goblin. Alza il lampione e lo **pianta a 0,567 s** (`weapon`); la mano sinistra sale e le candele divampano fino a 1,2 s. **L'effetto comincia a 1,3 s**, quando `hand_l` cala a indicare davanti: è un istante solo. Da 1,5 a 2,2 s è piegato e scoperto. |
| `blow_out`, il buio | 2,67 s, resta spento | Si toglie la corona, se la porta davanti, prende fiato fino a 1,1 s e soffia: **le candele si spengono a 1,23 s**. Alza la testa e **a 1,8 s spegne anche il lampione**: da lì è buio, e gli occhi restano accesi. Si rimette la corona (2,13 s) e finisce in guardia, con le candele spente. Per farlo sparire, da 1,8 s in poi. |
| `relight`, la riaccensione | 1,13 s | Comincia come `blow_out` finisce: in guardia, spento. Sta fermo; **a 0,2 s si riaccende il lampione**, poi schiocca le dita e **a 0,5 s divampa la corona**. Finisce come `idle`: l'attacco può partire subito. |
| `stumble`, l'inciampo | 2,33 s | Prosegue la Giravolta **dal suo istante 2,467 s**: si ferma lì `attack_sweep` e si fa partire questa, senza mescolare. Pesta il mantello e lo strappo lo tira indietro (0,23 s), la corona gli cade sugli occhi (0,47 s), barcolla a destra (0,77 s) e a sinistra (1,07 s), annaspa, se la rimette a posto (1,8 s) e torna in guardia. Scoperto per tutta la durata. |
| `death` | 1,53 s, resta | Lascia il lampione a 0,17 s e cade all'indietro tutto d'un pezzo, lungo disteso sul mantello (a terra a 0,83 s). Il lampione cade accanto, a terra a 0,97 s. Le candele si spengono entro 0,47 s. |

**Il colore della luce dice l'attacco.** In `goblin_king.tscn` il vetro e le fiamme hanno un materiale della scena, uno per ogni copia, e il nodo
`Lantern`, un `AnimationPlayer`, ne cambia il colore insieme alla sola luce vera, `LanternLight`, dentro la lanterna, e muove gli effetti (`Effects`, sotto). Chi fa partire un attacco fa
partire insieme, e interrompe insieme, l'animazione di `Model/AnimationPlayer` e quella di `Lantern`; dopo, `Lantern` torna a `idle`, che parte da sola. Anche
`walk` e `hit` hanno la loro, ambra come `idle`, per i loro effetti. `Lantern` parte sempre senza mescolare (`customBlend` 0). Il colore c'è dal primo istante della preparazione.

| Che cosa fa | `Model/AnimationPlayer` | `Lantern` | Colore | Torna ambra | Come si distingue senza il colore |
|---|---|---|---|---|---|
| riposo | `idle`, `walk`, `hit` | `idle`, `walk`, `hit` | ambra | — | quasi fermo |
| Giravolta | `attack_sweep` | `attack_sweep` | rosso acceso | da 2,47 a 2,9 s | più scuro, cresce senza tremare; pieno mentre gira |
| Salto del lampione | `attack_vault` | `attack_vault` | azzurro, bianco quando batte (1,9-2,05 s) | da 2,3 a 2,6 s | divampa a strappi, e diventa la cosa più chiara della stanza |
| Editto, i goblin in aiuto | `attack_edict` | `attack_edict_summon` | verde | da 1,6 a 2,1 s | due onde lente, quasi buio a 0,85 s |
| buio | `blow_out` | `blow_out` | ambra, poi spento del tutto a 1,8 s | — | si spegne e resta spento |
| riaccensione | `relight` | `relight_sweep`, `relight_vault`, `relight_summon`, secondo l'attacco che segue; `relight` se non ne segue nessuno | rosso, azzurro, verde; ambra | resta del suo colore: l'attacco comincia dallo stesso | un lampo del lampione, poi uno della corona |
| inciampo | `stumble` | `stumble` | il rosso di dove la Giravolta si ferma, poi ambra | da 0,25 a 0,42 s | sfarfalla come se stesse per spegnersi |
| morte | `death` | `death` | ambra, poi spento | si spegne da 0,97 a 1,3 s | — |

Il Salto è azzurro e non arancio perché l'arancio sta troppo vicino all'ambra e al rosso, e chi è daltonico non lo separerebbe da nessuno dei due. Finita
`blow_out`, si resta su quella posa fino a `relight`: `idle` ha le fiamme alzate, che al buio si vedrebbero nere.

**Gli effetti a cubetti.** Il nodo `Effects` è un `MultiMeshInstance3D` solo: una chiamata di disegno, niente ombre, niente trasparenze e nessuna luce vera
in più. Ogni traccia di `Lantern` gli dà il suo MultiMesh (`gioco/asset/effetti/re_<traccia>.tres`) e l'istante (`tempo`); lo shader
`gioco/asset/materiali/cubetti_mossa.tres` mette ogni cubetto dove deve stare in quell'istante. Non nasce e non resta niente: cambiata la mossa, o tolto il
boss, non c'è più un cubetto. Scintille, scie e fiammelle fanno luce da sé; polvere, pietre e fumo prendono quella del luogo. Con la distanza visibile
corta sono gli stessi. Li scrive `prova/effetti_re.py`, che `prova/genera_re.py` chiama insieme al modello e legge i punti dalle pose: cambiata una mossa,
la seguono. L'anello azzurro del Salto è solo aspetto, 3,5 m in un secondo circa: quello che fa danni è del codice (SNZ-40). Durante la Giravolta i cubetti
restano dove nascono se il corpo avanza dei suoi 3 m.

| Traccia di `Lantern` | Cubetti, al più insieme (nel MultiMesh) | Che cosa si vede |
|---|---|---|
| `idle` | 14 (34) | Lucciole ambra che salgono dal lampione e dalle candele. |
| `walk` | 14 (17) | Le stesse, e polvere a ogni passo. |
| `hit` | 28 (28) | Scintille dal petto, dove è colpito. |
| `attack_sweep` | 139 (564) | Lo sbuffo del colore che cambia; la scia rossa della lanterna con le scintille; l'aria chiara dal mantello; polvere ai piedi. |
| `attack_vault` | 305 (456) | Lo sbuffo azzurro; polvere dove pianta e dove si stacca; la scia in salita e, più fitta, in caduta; la vampata della corona in cima; battendo, schegge, polvere e fiammelle ad anello. |
| `attack_edict_summon` | 121 (206) | Lo sbuffo verde; due nastri che salgono attorno al lampione; a 1,3 s lo scoppio dalla lanterna e dalla mano. |
| `blow_out` | 57 (90) | Le scintille soffiate via, e un filo di fumo da ogni candela e poi dal lampione. |
| `relight` | 63 (67) | Un lampo di scintille dal lampione (0,2 s) e uno dalla corona (0,5 s); `relight_sweep`, `relight_vault` e `relight_summon` uguali, del loro colore. |
| `stumble` | 51 (133) | Polvere ai piedi che inciampano, scintille dalla corona a ogni scossone. |
| `death` | 97 (129) | Fumo dalle candele, polvere dove cade, le ultime scintille del lampione e il suo fumo. Dura 3 s, più della caduta: finito, non resta niente. |

**Che cosa si stacca.** Gli stessi punti di taglio e gli stessi socket del Goblin, orecchie comprese: tappi `grande`, `giunto_grande` sul corpo al gomito
e al ginocchio, `orecchio`. La corona (`crown`, con le sue fiamme) e il lampione (`weapon`) si staccano intere, senza tappo: sono ossa loro.
`socket_corona` (`head`) dice dove poggia la corona, `socket_lanterna` (`weapon`) dov'è la luce, `socket_puntale` (`weapon`) il piede del palo: se il lampione si stacca, la luce va con lui.

**Il Campanaro**, l'altra proposta di boss, non è nel gioco: sta in `prova/genera_boss.py` (`campanaro`), con la figura, le pose «fermo» e «sta per colpire»
e i suoi attacchi descritti in testa al file. È pronto da completare per un altro dungeon.

### Mercanti della città (SNZ-5)

Li disegna `prova/genera_mercanti.py`, con gli stessi attrezzi dei nemici; `--misure` controlla senza scrivere. Corpi interi, coi vestiti nel modello: i
vestiti e le tinte di `Wardrobe` non ci vanno sopra. Hanno le 15 ossa comuni coi pivot loro e in più `weapon`, figlia di `hand_r`. Le animazioni sono nel
loro file, non in `base_animazioni.bbmodel`; la scena fa partire `idle` da sé. Il `visual` è l'ID del mercante in `mercanti.json`. Occhi, bocca,
sopracciglia e baffi sono del modulo della faccia (sotto, «Facce»), sul `socket_bocca` della testa. Guardano −Z. Misure a scala 0,75.

| File | Scena (`visual`) | Triangoli | Uso |
|---|---|---|---|
| `blacksmith` | `blacksmith.tscn` (`blacksmith`) | 908 | Il fabbro della città: cinquant'anni, alto 1,69 m e largo 1,08, calvo, barba rossa a due trecce con qualche ciocca grigia, occhialoni di rame sulla fronte, grembiule di cuoio con le bretelle incrociate sulla schiena, guanti, tenaglie alla cinta e la mazza in spalla. `idle` (4,8 s, ciclo: si fa saltare la mazza sulla spalla, poi si liscia la barba), `walk` (0,9 s, ciclo di 0,98 m), `attack` (1,5 s, una volta: la mazza sale sopra la testa e **colpisce a 0,667 s** a 1,7 m davanti a sé), `death` (1,4 s: cade di schiena, la mazza gli finisce accanto). |
| `herbalist` | `herbalist.tscn` (`herbalist`) | 894 | L'erborista della città: settant'anni, piccola e curva, 1,36 m alla testa e 1,66 col cappello; capelli bianchi a crocchia, cappello di paglia a falda larga (0,7 m) coi fiori, scialle verde sul vestito viola, grembiule chiaro, la gerla piena d'erbe sulla schiena, un mazzetto nella mano sinistra e il bastone nella destra. `idle` (4,4 s, ciclo: porta il mazzetto al naso e lo annusa due volte, col bastone piantato), `walk` (0,9 s, ciclo di 0,66 m, col bastone che poggia insieme al piede sinistro), `attack` (1,33 s, una volta: **colpisce a 0,6 s** a 1,5 m), `death` (1,4 s: cade in avanti, la gerla sopra, il bastone di lato). |
| `guild_secretary` | `guild_secretary.tscn` | 794 | La segretaria della gilda (SNZ-369, la scrive `prova/genera_segretaria.py`; la faccia `prova/genera_facce.py`): trent'anni, 1,63 m, nello stile fantasy degli altri personaggi: la veste lunga grigio ardesia, la camicia chiara, il gilet di cuoio con lo stemma d'oro della gilda, la fascia rossa in vita, i capelli castani a crocchia col nastro rosso, la pelle uniforme; senza `walk`, `attack` né `death`. `idle` (6 s, ciclo): scrive con la penna (l'osso `weapon`), a colpetti, sul registro tenuto basso davanti al petto, poi da 3,2 a 5,5 s alza la testa verso chi arriva, annuisce e torna a scrivere; mani e avambracci restano sotto la base del collo. Il registro sta fra 0,79 e 0,81 m, 0,375 m davanti a lei: l'origine va **0,8 m dietro l'asse di `amb_bab_bancone`**, guardando il bancone (−Z), così né i piedi né il registro entrano nella pietra. |

### Equipaggiamento delle classi (SNZ-5)

Lo disegna `prova/genera_classi.py`; `--misure` controlla senza scrivere, in tutte le animazioni di `base_animazioni.bbmodel`; con
`prova/compenetrati.py` cerca anche i pezzi che si attraversano in vista, fra loro, coi vestiti e coi capelli (`--abiti` per i vestiti di un'altra
cartella: i pezzi sono fatti su quelli a filo di SNZ-120). Il personaggio resta
`base` con capelli, vestiti e tinte scelti: la classe sono moduli sopra, montati sui socket del corpo (`ModularRig`), e le armi, in mano o riposte. I pezzi di una
classe dividono una texture sola (`classe_guerriero.png`, `classe_arciere.png`) e coprono ogni vestito di SNZ-120; col corpo e i vestiti più pesanti si sta
sotto 1450 triangoli e a 6 texture. Le animazioni sono quelle comuni. Il `visual` è quello della classe in `classi.json`: il gioco prende i pezzi da queste
scene (`ClassOutfits`).

| Scena (`visual`) | Triangoli | Com'è |
|---|---|---|
| `warrior.tscn` (`warrior`) | 280 | Il guerriero, largo 1,36 m: spallacci d'acciaio con la seconda lama rossa, mezza corazza con la gorgiera e la banda rossa sulla schiena, scudo grande rosso a sinistra (SNZ-191), bracciale, schinieri, spada col fodero. |
| `archer.tscn` (`archer`) | 296 | L'arciere, snello: faretra piena dietro la spalla destra, tracolla a gradini che gira sul fianco, sciarpa verde, spallaccio e parabraccio di cuoio a sinistra, arco corto. |

| File | Triangoli | Socket | Uso |
|---|---|---|---|
| `mod_corazza_guerriero` | 30 | `socket_busto` | Le due piastre, e la gorgiera solo dietro, bassa per i capelli: davanti l'acciaio sta sotto il mento, per le barbe (SNZ-153). |
| `mod_spallaccio_guerriero_l` · `_r` | 24 | `socket_braccio_l` · `_r` | Gli spallacci, tutti fuori dal busto: cominciano a 7,5 unità dal mezzo. |
| `mod_scudo_guerriero` | 54 | in `forearm_l`, riposto su `torso` | Lo scudo grande (SNZ-191): 14 unità lungo l'avambraccio per 17 (66 per 80 cm), con l'avambraccio in mezzo (spostato avanti di 1) e la cima dove l'aveva quello piccolo, dritto e parallelo al fianco. Riposto, capovolto sulla schiena fra le scapole, con la cima sotto la nuca, e appoggiato alla corazza. |
| `mod_bracciale_guerriero` | 12 | `socket_avambraccio_r` | Il bracciale destro. |
| `mod_schiniere_guerriero` | 24 | `socket_stinco_l` e `_r` | Schiniere e ginocchiera: lo stesso file sulle due gambe. |
| `mod_spada_ferro` | 52 | in `hand_r`, riposta su `pelvis` | La spada di ferro (`iron_sword`): origine nel pugno, punta verso −Z. |
| `mod_fodero_guerriero` | 36 | su `pelvis` | Il fodero al fianco sinistro: origine alla bocca, puntale verso −Z; la scena lo stringe a tre quarti. |
| `mod_faretra_arciere` | 180 | `socket_busto` | Faretra appoggiata alla schiena, tracolla e sciarpa; i capelli lunghi le cadono sopra (SNZ-153). |
| `mod_spallaccio_arciere` | 12 | `socket_braccio_l` | Lo spallaccio di cuoio. |
| `mod_bracciale_arciere` | 12 | `socket_avambraccio_l` | Il parabraccio. |
| `mod_arco_corto` | 80 | in `hand_l`, riposto su `torso` | Il legno dell'arco corto (`short_bow`): la metà di sotto è più corta, così in scivolata non entra a terra. Alle pieghe i tratti si sporgono l'uno nell'altro, senza spazi né gradini (SNZ-160: lo controlla `spazi_arco` in `genera_classi.py`), e le vene del legno continuano da un tratto all'altro. Si monta con la corda da `scenes/visual/short_bow.tscn`, che parte dalle due punte. Si piega quando si carica (SNZ-163): l'impugnatura sta in `pezzo`, e ogni flettente è due ossa in fila, `flesso_alto_1` → `flesso_alto_2` e `flesso_basso_1` → `flesso_basso_2`, coi perni sul dorso delle giunte; a riposo non girano, e fino a 15° ciascuna le giunte restano chiuse (`piega_arco` in `genera_classi.py`). |
| `mod_corda_arco` | 12 | in `short_bow.tscn` | La corda: nel file è larga un'unità, la scena la stringe a un quarto (1,2 cm). |

Il corpo non ha un socket nella mano: le due scene vi attaccano l'arma con un `BoneAttachment3D`, 2,5 unità sotto il polso, girata di (0, −9,5, 0) gradi la
spada e di (−28, 20, 60) l'arco. Dove stanno riposte le armi lo calcola `genera_classi.py` (`riponi`), che ne stampa le trasformate per le scene.

### Il bottino di cera del Re dei Lumi (SNZ-393)

La spada, l'arco e la corazza di cera, i pezzi unici del boss (SNZ-392). Li scrive `prova/genera_cera.py`, nelle unità e coi punti d'attacco dei
pezzi delle classi: dividono `bottino_cera.png` (64 × 64: ambra, cera rossa, colature chiare e stoppino, i colori «cera del re, …» in tavolozza) e
`bottino_cera_emissivo.png` (16 × 16, le fiammelle, coi colori «dungeon, fiamma»).

| File | Triangoli | Socket | Uso |
|---|---|---|---|
| `mod_spada_cera` | 156 | in `hand_r`, come `mod_spada_ferro` | La spada di cera: origine nel pugno, punta verso −Z, lunga quanto la spada di ferro e larga due nella lama, così entra nello stesso fodero. Lama d'ambra con le gocce rosse e le colature chiare sui due fili; la guardia è un candeliere di cera rossa con una candela accesa a ogni capo; impugnatura di stoppino avvolto, pomo a sigillo di ceralacca. Riposta, le due candele della guardia escono ai lati della bocca del fodero. |
| `mod_arco_cera` | 132 | in `hand_l`, come `mod_arco_corto` | L'arco di cera: gli stessi tratti e le stesse ossa di `mod_arco_corto` (`flesso_alto_1` → `_2`, `flesso_basso_1` → `_2`), d'ambra coi corni di cera rossa e l'impugnatura di stoppino; tre colature sul dorso, girate col loro tratto, e in cima, oltre il corno, una candela con la fiammella. Si piega come l'arco corto e le giunte restano chiuse (lo ricontrolla il generatore). La corda è `mod_corda_arco`, con la trasformazione di `short_bow.tscn`. |
| `mod_corazza_cera` | 164 | `socket_busto` | La corazza di cera: l'involucro della corazza di cuoio di SNZ-236 (busto, petto, vita, cintura), busto d'ambra con la fiamma rossa e oro sul petto, petto di cera rossa che cola davanti (quattro colature) e dietro (due), cintura di stoppino intrecciato col sigillo di ceralacca per fibbia, e due mozziconi di candela accesi sulle spalle, dietro la nuca. |

### Le abilità di classe (SNZ-303)

Le scrive `prova/genera_abilita.py`, insieme alle clip (sopra) e agli effetti; `--misure` controlla senza scrivere. Il disegno delle abilità è in
`docs/ABILITA_CLASSE.md`. Misure a scala 0,75, come il corpo; il davanti è −Z. In volo le frecce le mostrano `scenes/visual/fire_arrow.tscn` e `frost_arrow.tscn` (i `visual` di
`proiettili.json`): scala 0,375 in X e Y e 0,75 in Z, così l'asta è di 2,3 cm e la freccia lunga 1,08 m, come `arrow.tscn`. Render delle clip in
`mockups/proposte/snz-303/clip-pose.png` (quattro pose per clip, cinque nel turbine con la partenza, tutte alla stessa scala, dal renderer delle icone).

| File | Triangoli | Uso |
|---|---|---|
| `mod_freccia_fuoco` (`.png`, `_emissivo.png`) | 156 | La freccia di fuoco, incoccata e in volo: lunga 23 unità (1,08 m, come `scenes/visual/arrow.tscn`), l'origine sulla cocca e la punta verso −Z; l'asta di un'unità, le penne chiare con la fascia rossa. Dietro la punta di ferro una stoppa che brucia e cinque fiammelle che salgono (fanno luce da sé). |
| `mod_freccia_ghiaccio` (`.png`, `_emissivo.png`) | 120 | La freccia di ghiaccio: la stessa asta, le penne con la fascia azzurra; la punta è un cristallo azzurro girato di 45° attorno all'asta, che fa luce da sé, con tre schegge di brina che tornano indietro. |
| `mod_ghiaccio_piedi` | 132 | Il ghiaccio che cresce ai piedi del congelato: undici blocchi da 2 a 7 unità, ognuno girato del suo, in un anello largo 14 (0,66 m) attorno ai piedi; più alti davanti e di lato. Origine a terra al centro; nessuna faccia sotto. Per un corpo più piccolo (il goblin) la scena lo stringe. |
| `mod_ghiaccio_scaglie` | 48 | La crosta di cristalli da mettere sul corpo del congelato (spalle, schiena, testa): una base di 4 × 4 e tre punte fino a 6 unità; l'origine al centro della base, le punte verso +Y. |

**Le icone delle abilità e degli stati** (`icona_*.bbmodel`, ognuna col suo PNG): figure piatte di 29 × 29 unità, spesse una, viste di fronte (da −Z),
fatte per essere disegnate da `strumenti/icone` come quelle degli oggetti, con la sua luce e il suo contorno: a 64 px un'unità è 2 px. La faccia
davanti porta il disegno cella per cella, coi colori della tavolozza. `strumenti/icone` le disegna in
`gioco/asset/icone/abilita/<nome>.png` (64 × 64, senza `icona_`: `whirlwind.png`, `stato_burn.png`), e `ItemIconTests` vuole che siano quelle di adesso. Render in `mockups/proposte/snz-303/icone.png`. Le icone dei nodi degli alberi delle classi e gli stemmi (SNZ-380) hanno il nome del nodo (`warrior_tough.png`), dell'abilità se il nodo ne sblocca una (`rage.png`, `hunter_breath.png`, come `guardian_leap.png` e `frost_arrow.png`) o `stemma_<classe>.png`; foglio in `mockups/proposte/snz-380/foglio.png`.

| File | Che cosa si vede |
|---|---|
| `icona_guardian_leap` | Il Balzo del protettore: lo scudo rosso del guerriero col bordo e la banda d'acciaio e l'umbone; un arco dorato che salta da sinistra e scende sullo scudo, con la punta; sotto, l'onda color brace. |
| `icona_whirlwind` | Il Turbine: la spada di traverso dentro due archi d'oro che girano in senso antiorario, ognuno con la sua punta larga; la lama passa nei due vuoti. D'oro come la freccia del balzo: il movimento. |
| `icona_fire_arrow` | La freccia di fuoco: la freccia di traverso verso l'alto a destra, la punta in una fiammata arancione che brucia all'indietro, e qualche brace. |
| `icona_frost_arrow` | La freccia di ghiaccio: la stessa freccia con la punta di cristallo azzurro e quattro scintille di brina. |
| `icona_stato_burn` | In fiamme: una fiamma con due lingue di lato, dal rosso cupo al bianco caldo. |
| `icona_stato_freeze` | Congelato: un fiocco di neve a sei braccia, azzurro. Temprato è lo stesso, grigio: lo spegne chi lo disegna. |
| `icona_stato_taunt` | Provocato: lo scudo rosso, col bordo scuro e il segno d'acciaio di una V e un punto. |
| `icona_warrior_tough` | Tempra (SNZ-380, nodo `warrior_tough`): il cuore rosso della vita chiuso in un bordo d'acciaio con le borchie. |
| `icona_warrior_tough2` | Tempra del veterano (`warrior_tough2`): lo stesso cuore d'acciaio, col segno del secondo grado in basso a destra: una placca scura col bordo d'oro e «II» d'oro. |
| `icona_warrior_edge` | Filo della lama (`warrior_edge`): la spada di traverso, la guardia d'oro, il filo bianco e una stella di luce sulla lama. |
| `icona_warrior_hide` | Pelle d'acciaio (`warrior_hide`): la corazza d'acciaio vista di fronte, gli spallacci, la cintura d'oro e le borchie; chiara a sinistra, scura a destra. |
| `icona_warrior_berserker` | Il nodo della sottoclasse Berserkr (`warrior_berserker`): due asce incrociate, coi manici di legno, dentro un anello d'oro. |
| `icona_archer_vigor` | Vigore (`archer_vigor`): il cuore rosso della vita, con un rametto verde che cresce dal basso a sinistra. |
| `icona_archer_eye` | Occhio fermo (`archer_eye`): un occhio a mandorla, l'iride verde e la pupilla, fra le quattro tacche d'oro di un mirino. |
| `icona_archer_eye2` | Occhio del falco (`archer_eye2`): lo stesso occhio col segno «II» del secondo grado, come la Tempra del veterano. |
| `icona_archer_leather` | Cuoio conciato (`archer_leather`): il corpetto di cuoio di fronte, la scollatura a V coi lacci chiari, la cintura e le cuciture. |
| `icona_archer_hunter` | Il nodo della sottoclasse Cacciatore (`archer_hunter`): la testa di cervo con le corna chiare dentro un anello d'oro. |
| `icona_rage` | Furia (abilità `rage`, nodo `berserker_rage`): l'elmo d'acciaio con le corna e gli occhi rossi dentro una fiammata a cinque lingue. |
| `icona_berserker_thirst` | Sete di battaglia (`berserker_thirst`): l'ascia col filo insanguinato e tre gocce che cadono. |
| `icona_berserker_scars` | Cicatrici (`berserker_scars`): il cuore rosso con tre cicatrici rosa cucite, in diagonale. |
| `icona_hunter_breath` | Respiro del cacciatore (abilità e nodo `hunter_breath`): tre volute di vento chiaro, due foglie portate dal soffio e una scintilla d'oro. |
| `icona_hunter_hand` | Mano ferma (`hunter_hand`): un pugno di cuoio che stringe una freccia di traverso, la punta in alto a destra e le penne in basso. |
| `icona_hunter_stride` | Passo leggero (`hunter_stride`): uno stivale di cuoio con un'ala chiara al tallone. |
| `icona_stemma_warrior` | Lo stemma del Guerriero: lo scudo col bordo d'oro, il campo rosso e la spada d'acciaio con la punta in su. |
| `icona_stemma_archer` | Lo stemma dell'Arciere: lo scudo col bordo d'oro, il campo verde, l'arco teso e la freccia. |
| `icona_stemma_berserker` | Lo stemma del Berserkr: lo scudo col bordo d'oro, il campo di ferro scuro, due asce incrociate e una goccia rossa. |
| `icona_stemma_hunter` | Lo stemma del Cacciatore: lo scudo col bordo d'oro, il campo verde scuro e la testa di cervo con le corna. |

**Gli effetti a cubetti** (`gioco/asset/effetti/abilita_*.tres`): un MultiMesh per effetto, coi cubetti già scritti (dove, quando, per quanto, verso
dove), per lo shader `asset/materiali/cubetti_mossa.tres` e il `tempo` dato da un'animazione, come quelli del Re dei Lumi (sopra). Il nodo che li
mostra non è scalato: i numeri sono in metri. Nessuno usa `resta` (la strada della Giravolta).

| File | Durata | Cubetti, al più insieme | Che cosa si vede, e dove va |
|---|---|---|---|
| `abilita_onda` | 1,2 s | 282 (282) | L'atterraggio del balzo, da far partire **nel mondo, dove tocca** (a 0,7 s di `leap_guard`): un colpo sordo di polvere e sassolini, e l'onda color brace che corre sul terreno fino a 8 m in 0,9 s (la provocazione), con una seconda, arancione, fino a 4 m. Fa luce da sé. |
| `abilita_turbine` | 1,0 s | 547 (192) | Con la clip `whirlwind`, nel nodo del personaggio e insieme a lei: la scia color acciaio della punta e di metà lama (fa luce da sé), una folata d'aria che arriva a 3 m a ogni passaggio davanti (0,23 e 0,60 s) e la polvere che gira ai piedi. |
| `abilita_filo` | 1,0 s, ciclo | 104 (60) | Il filo di luce dorata fra il guerriero e il compagno protetto: lungo 1 m da (0, 0, 0) a (0, 0, −1). La scena lo mette all'altezza del petto, lo gira verso il compagno e lo allunga in Z quanto la distanza: i cubetti restano grandi uguali. Il filo fermo e due lampi chiari al secondo, dal guerriero al compagno. |
| `abilita_fiammelle` | 1,0 s, ciclo | 63 (21) | Le fiammelle di chi brucia: attorno a un corpo alto 1,6 m e largo 0,6 (un personaggio), salgono e si spengono in 0,3-0,5 s, più fitte in basso; la scena le adatta al corpo del nemico. Fanno luce da sé. |

Li mostra `World/AbilityLooks` (SNZ-374, `scenes/visual/ability_looks.tscn`): `abilita_turbine` e `abilita_onda` dai campi `gestureEffect` e
`landingEffect` di `abilita.json`, le fiammelle, il filo e il ghiaccio (`mod_ghiaccio_piedi` ai piedi, `mod_ghiaccio_scaglie` su spalle, schiena e
testa) dagli stati; il ghiaccio sciolto va in 10 pezzi e 12 cubetti di brina coi colori qui sotto.

Ciò che resta al codice, coi colori di qui: la scia di braci della freccia di fuoco in volo e quella di brina della freccia di ghiaccio
(`World/CubeSwarm`: braci `#f58a2c` `#ffa53a` `#ffc65a`, che fanno luce; brina `#c8ecff` `#eceff0` `#f8f6f1`); i pezzi del ghiaccio che si
rompe allo scongelamento li mostra `AbilityLooks` dalla SNZ-374 (i colori più usati dei due modelli del ghiaccio, `#c8ecff` `#4a9bd0` `#eceff0`:
10 pezzi e 12 cubetti di polvere, 0,8 s, 3 m/s, pezzi di 0,08 m); restano la tinta azzurra del congelato e l'aura a scudo sul compagno.

### La pergamena della mappa (SNZ-243)

La scrive `prova/genera_pergamena.py`, modello e clip insieme; `--misure` stampa prese, pieghe e dove sta la mappa, senza scrivere. Render in
`mockups/proposte/snz-243/pergamena/`. Misure a scala 0,75.

| File | Triangoli | Uso |
|---|---|---|
| `mod_pergamena_mappa` (`.png`, `_disegno.png`) | 132 | La pergamena aperta: due rulli di legno coi pomi scuri e la carta arrotolata attorno, e il foglio fra i due. Si tiene per i manici in basso. Tre ossa: `pezzo` (il rullo destro, origine nel pugno sull'asse del rullo), `foglio` (perno sul bordo destro, x = −1) e `rullo_l` (asse a x = −14). Il dietro del foglio (−Z), che vedono gli altri, ha il disegno sbiadito. **L'area della mappa** è la faccia +Z del cubo `carta`, la sola con la seconda texture (`mod_pergamena_mappa_disegno.png`, 12 × 8 texel, la carta chiara e piatta): la superficie si chiama come il PNG e il gioco ne cambia il materiale. 12 × 8 unità (0,56 × 0,38 m), x da −13 a −1, y da 1,5 a 9,5; UV da 0 a 1 su tutta la faccia, (0, 0) in alto a sinistra per chi legge, u verso la mano destra (+X), v verso le mani (−Y). `socket_mappa` (in `foglio`) è il centro, (−7; 5,5; 0,5), con +Z fuori dalla faccia, +Y verso la cima e +X a destra. Si chiude da codice: il foglio scala in X di `s` e `rullo_l` va avanti in X di 12·(1 − s) unità; s = 0, arrotolata, i rulli si toccano. |
| `base_animazioni.bbmodel`: la mappa | — | Solo busto, testa e braccia, come lo scudo: le gambe restano quelle del passo. `map_hold` (2,4 s, ciclo): le braccia ferme, i pugni a ±7 unità, a 22,5 da terra e 9 davanti (±0,33 m, 1,05 m e 0,42 m), la pergamena inclinata di 40° con la cima via da chi legge; il busto dritto e fermo, la testa china di 25° che scorre la mappa (±4°). Il centro della mappa sta a 0,42 m dagli occhi della prima persona, 44° sotto l'orizzonte, con la faccia a 4° dallo sguardo. `map_draw` (0,667 s, si ferma sull'ultima posa): la destra va al fianco, **la pergamena arrotolata compare a 0,167 s**, sale davanti al petto (0,4 s) dove la prende la sinistra, e **le mani la aprono da 0,4 a 0,667 s**: s = smoothstep((t − 0,4)/0,267). `map_stow` (0,667 s, si ferma sull'ultima posa) è `map_draw` al contrario: si chiude da 0 a 0,267 s, sparisce a 0,5 s, a 0,667 s si è nella posa di `idle`. Tutto entro BendLimits (la mano destra a 59°). |

La pergamena si monta sulla mano destra con un `BoneAttachment3D` su `hand_r`, come la spada: 2,5 unità sotto il perno della mano, con
`Transform3D(0.986286, 0.165048, 0, 0, 0, 1, 0.165048, -0.986286, 0, 0, -0.15625, 0)` nella misura del modello; il rullo sinistro va
nella mano sinistra da sé, nelle tre clip.

### Il lavoro a mano nella Fucina (SNZ-277)

Li usa il gioco dal lavoro a mano di SNZ-276: `scenes/gameplay/handwork_body.tscn` monta martello e pinza con le trasformazioni qui sotto e
sceglie il pezzo dello stadio, `CharacterAnimator.ForgeAnimations` legge le clip di `base_fucina`, `handwork_screen.tscn` porta gli sguardi
della prima persona.

Da `docs/MINIGIOCO_FABBRO.md` §9 riga 6. Li scrive `prova/genera_fucina.py`, modelli e clip insieme; `--misure` stampa prese, pieghe, dove
batte il martello e che cosa vede la prima persona, senza scrivere. `prova/guarda_fucina.py` monta le pose ferme in `build/da-guardare/fucina/`;
i render per la persona, fatti da Blockbench senza finestra, in `mockups/proposte/snz-277/` (`01`-`14` dagli occhi, `20`-`27` da fuori, `30`-`32`
pezzi, attrezzi ed effetti). Misure nelle unità del corpo, a scala 0,75. Nessuno di questi modelli è ancora usato dal gioco: li monta la card
dell'interfaccia del lavoro a mano (§9 riga 5).

| File | Uso |
|---|---|
| `mod_martello_fabbro` (`.png`) | Il martello, nella destra: manico di legno, testa d'acciaio a due bocche (batte da −Y o da +Y). Origine nel pugno, che stringe il manico in fondo (ne sporge 1 unità); la testa verso −Z, a 9,5 unità (0,45 m); `socket_bocca` sulla bocca di −Y. |
| `mod_pinza_fabbro` (`.png`) | La pinza, nella sinistra: due manici, il perno, due ganasce. Origine nel pugno, ganasce verso −Z; `socket_pezzo` fra le ganasce, a 7 unità. |
| `mod_pezzo_<spada\|arco\|corazza\|elmo>_<grezzo\|rovente\|paglia\|temprato>` (16 modelli) | Il pezzo nei quattro stadi: **grezzo** (il lingotto colato, rosso scuro con la crosta), **rovente** (sbozzato, arancio), **paglia** (la forma finita, giallo paglia: la finestra della tempra), **temprato** (la forma finita, acciaio grigio coi bordi bruniti). Grezzo, rovente e paglia hanno solo la texture `_emissivo` (fanno luce da sé), il temprato `.png`. Si monta su `socket_pezzo` senza giri: l'origine è dove lo stringono le ganasce, il pezzo va verso −Z, steso (largo in X, spesso in Y). `socket_colpo`: dove batte il martello, a 4 unità dalle ganasce nei due stadi della martellatura, a 2,5 (il ribattino) nei due finiti. Spada: lingotto → barra → lama col codolo. Arco: i rinforzi, tondino → lamina → lamina coi riccioli. Corazza: lingotto → piastra → piastra con gli orli, lo scollo e la costola. Elmo: lingotto → disco bombato → calotta sulla falda, con la cresta. |
| `mod_crogiolo_colata` (`.png`, `_emissivo.png`) | Il crogiolo, nella pinza: argilla, il metallo fuso che fa luce, il becco a +X (`socket_becco`): si versa girando la pinza. |
| `mod_getto_colata` (`_emissivo.png`) | Il filo di metallo che cade, dall'origine in giù per 9 unità: si mette su `socket_becco`, dritto, mentre si versa. |
| `mod_scintille_fucina` (`_emissivo.png`) | 10 scintille, un osso ciascuna (`scintilla_1` … `_10`). Clip: `burst` (0,4 s, il colpo perfetto: tutte, in alto e attorno), `burst_small` (0,3 s, il colpo buono: 5, più basse; le altre restano 3 unità sotto l'origine) e `stream` (0,4 s, la mola: un getto verso −Z). Si fermano sull'ultima posa, sotto la superficie battuta: il gioco le nasconde a fine clip. Origine sul punto battuto. |
| `mod_vapore_tempra` (`.png`) | 6 sbuffi, un osso ciascuno; `steam` (1,5 s, in ciclo): salgono di 14 unità e ripartono a turno. Origine sul pelo dell'acqua; quando il vapore si ferma il gioco lo nasconde. |
| `base_fucina.bbmodel` | Lo scheletro di `base_animazioni` senza cubi, con le pose del lavoro: solo busto, testa e braccia, come la mappa. `forge_bellows` (0,4 s, una volta: le due mani tirano giù la punta della leva del mantice e la lasciano), `forge_pour` (1 s, si ferma: la pinza col crogiolo in due mani, che gira di 95°), `forge_hammer` (0,5 s, si ferma in alto: **il colpo a 0,1 s**, il rimbalzo, e di nuovo su), `forge_quench` (0,6 s, si ferma: dal pezzo davanti agli occhi, per guardarne il colore, giù nell'acqua) e `forge_quench_lift` (lo stesso al contrario), `forge_grind` (0,5 s: un tratto della lama di traverso sulla cima della mola, da sinistra a destra), `forge_rivet` (0,4 s, si ferma: un colpo piccolo sul ribattino a 0,067 s), `forge_string` (0,43 s: la destra tira la corda dalla presa alla punta dell'arco, steso di traverso nella sinistra). Tutto entro BendLimits. Stanno in un file a sé perché le prove (`ModelAnimationTests`, `AnimationCheck`) vogliono l'elenco esatto delle clip di `base_animazioni`. |

Si montano con un `BoneAttachment3D`, 2,5 unità sotto il perno della mano come la spada. Il martello su `hand_r` col manico quasi in linea
con l'avambraccio (2° di scarto, la testa lontana dalla mano):
`Transform3D(1, 0, 0, 0, 0.0348995, 0.999391, 0, -0.999391, 0.0348995, 0, -0.15625, 0)` (gradi (−88; 0; 0)); nelle due battute il polso
resta quasi dritto e il colpo lo danno gomito e spalla (manico e avambraccio a 10° nel colpo della martellata, a 16° in quello del ribattino).
La pinza, col davanti abbassato verso le dita (si lavora davanti al petto, e così il polso resta entro i suoi 60°), su `hand_l` con `Transform3D(0.986286, -0.142935, 0.0825238, 0, 0.5, 0.866025, -0.165048, -0.854148, 0.493143, 0, -0.15625, 0)`
(gradi (−60; 9,5; 0)); l'arco di `forge_string` come lo tiene l'arciere. In `forge_bellows`, `forge_grind` e `forge_string` il martello non c'è.

Dove stanno le postazioni rispetto al corpo, perché le mani ci arrivino: il punto battuto a 0,75 m davanti, a 0,98 m da terra (la tavola
dell'incudine a 0,94); la punta della leva del mantice a 0,49 m davanti e 1,24 m da terra; la cima della mola a 0,49 m davanti, 0,14 m a
destra, 1,13 m da terra. La camera ferma che tiene in vista mani e pezzo, dagli occhi della prima persona (in giù, verso destra): mantice 66°,
−2°; colata 62°, −10°; martellata 66°, 3°; tempra 69°, 11°; mola 60°, 21°; ribattini 67°, −12°; incordatura 60°, 56°. Il martello alzato esce
dall'inquadratura in alto, e rientra col colpo.

### Il lavoro a mano nel Laboratorio (SNZ-285)

Da `docs/MINIGIOCO_ALCHIMISTA.md` §10 riga 5. Li scrive `prova/genera_alchimia.py`, modelli e clip insieme, con i conti di
`prova/genera_fucina.py`; `--misure` stampa prese, pieghe, dove batte il pestello, dove gira il mestolo, dove sta la bocca della boccetta e che
cosa vede la prima persona, senza scrivere. `prova/guarda_alchimia.py` monta le pose ferme in `build/da-guardare/laboratorio/`, coi toni «tinta»
già colorati per guardarli. Misure nelle unità del corpo, a scala 0,75. Li monta il lavoro a mano del Laboratorio (SNZ-284): gli attrezzi in
mano in `scenes/gameplay/handwork_body.tscn`, le erbe, il liquido, le bolle, il vapore, il becco e le gocce sulle postazioni in
`scenes/gameplay/handwork_tools.tscn` (`HandworkProp`, a scala 0,75), le pose in `character_animator.tscn`.

Il liquido del calderone, le bolle, le gocce limpide e il liquido della boccetta sono dipinti coi quattro toni **tinta** (`#a0a0aa`,
`#babac2`, `#d2d2d8`, `#e8e8ec`): il gioco li cambia col colore della pozione (`brewColors`), come fa coi vestiti (`BrewTint`: il più chiaro
diventa il colore dello stadio, gli altri lo scuriscono quanto sono più scuri).

| File | Uso |
|---|---|
| `mod_pestello_alchimista` (`.png`) | Il pestello di bosso, nella destra: pomo, fusto, testa. Origine nel pugno, la testa verso −Z; `socket_punta` a 5 unità. |
| `mod_mestolo_alchimista` (`.png`) | Il mestolo di legno, nella destra: manico lungo, coppa. Origine nel pugno, la coppa verso −Z; `socket_coppa` a 12,5 unità. |
| `mod_soffietto_alchimista` (`.png`) | Il soffietto, nella sinistra: i due manici nel pugno, le tavole, il cuoio, il becco di rame verso −Z (`socket_becco`, a 9 unità). Ossa `fermo`, `mantice`, `asse_su`; clip `puff` (0,3 s, una volta: la tavola di sopra si chiude in 0,1 s e si riapre). |
| `mod_boccetta_<vuota\|mezza\|piena>` (`.png`) | La boccetta di vetro, nella destra, nel palmo accanto al pugno (verso −X): vuota, piena per due terzi, piena e col tappo. La bocca verso −Z (`socket_bocca`). La piena ha le ossa `vetro` e `tappo`, e la clip `cork` (0,2 s, una volta: il tappo scende di 2,5 unità sulla bocca). |
| `mod_erbe_mortaio_<foglie\|poltiglia\|polvere>` (`.png`) | Le erbe nel mortaio nei tre stadi: un mucchio di foglie, la poltiglia coi grumi e due brandelli, la polvere col suo mucchietto. Origine al centro della bocca di `amb_mortaio`, dentro 7 unità; `socket_colpo` dove batte il pestello. |
| `mod_liquido_calderone` (`_emissivo.png`) | Il liquido sul brodo di `amb_calderone` (origine al centro della sua cima), largo 17: fa luce da sé. Osso `gorgo` con otto ricci di schiuma; clip `swirl` (1 s, in ciclo: un quarto di giro, la figura torna uguale), mentre si mescola. |
| `mod_bolle_calderone` (`_emissivo.png`) | 8 bolle, un osso ciascuna, sotto il pelo; clip `boil` (1,2 s, in ciclo: 5 bolle, piano) e `boil_strong` (0,6 s, in ciclo: tutte, alte: il fuoco troppo forte). |
| `mod_vapore_calderone` (`.png`) | 8 sbuffi, un osso ciascuno; `steam` (2,4 s, in ciclo): salgono di 18 unità e si allargano. Origine come il liquido. |
| `mod_becco_alambicco` (`.png`) | Il becco di rame che esce dal tubo di `amb_alambicco` verso chi lavora e piega in giù: senza, il tubo copre la boccetta dagli occhi. Origine al centro della fine del tubo (14,5; 15,5; 0 nelle unità del pezzo), −Z il davanti dell'alambicco; `socket_goccia`. |
| `mod_gocce_torbide` (`.png`) e `mod_gocce_limpide` (`_emissivo.png`) | Tre gocce sotto `socket_goccia`: torbide (color fondale) o limpide (tinta, fanno luce). Clip `drip` (0,6 s, in ciclo: una goccia ogni 0,2 s, cade di 3 unità). |
| `base_laboratorio.bbmodel` | Lo scheletro di `base_animazioni` senza cubi, con le pose del lavoro: solo busto, testa e braccia. `alch_grind` (0,8 s, in ciclo: il pestello su e giù nel mortaio, **il colpo a 0,4 s**; in alto il polso porta la lama quasi in piano e la testa si stacca dalle erbe di 2,5 unità, SNZ-378; la sinistra tiene il bordo del mortaio), `alch_stir` (1 s, in ciclo: la coppa del mestolo fa un giro nel calderone, raggio 4,5, sotto il pelo; la sinistra tiene il soffietto puntato sotto il calderone), `alch_blow` (0,3 s, una volta, solo il braccio sinistro: la spinta sul soffietto, sopra `alch_stir`), `alch_distill_place` (0,4 s, si ferma: la boccetta sotto il becco, la bocca 2 unità più giù) e `alch_distill_remove` (lo stesso al contrario), `alch_cork` (0,6 s, si ferma: la boccetta davanti al petto, la sinistra mette il tappo). Tutto entro BendLimits. |

Si montano con un `BoneAttachment3D`, 2,5 unità sotto il perno della mano come la spada. Pestello e mestolo su `hand_r` come un pugnale
tenuto all'ingiù (la punta esce dal lato del mignolo): `Transform3D(-0.986286, 0, 0.165048, 0, 1, 0, -0.165048, 0, -0.986286, 0, -0.15625, 0)`
(gradi (0; 170,5; 0)). La boccetta su `hand_r` dritta: `Transform3D(0.986286, 0, -0.165048, 0, 1, 0, 0.165048, 0, 0.986286, 0, -0.15625, 0)`
(gradi (0; −9,5; 0)). Il soffietto su `hand_l` come la pinza del fabbro: `Transform3D(0.986286, -0.142935, 0.0825238, 0, 0.5, 0.866025, -0.165048, -0.854148, 0.493143, 0, -0.15625, 0)`
(gradi (−60; 9,5; 0)). In `alch_grind` e `alch_cork` la sinistra non tiene niente; in `alch_distill_*` resta lungo il fianco.

Dove stanno le postazioni rispetto al corpo, perché le mani ci arrivino: la bocca del mortaio a 0,59 m davanti e 1,25 m da terra (sul banco,
0,05 m a destra); la cima del brodo del calderone a 0,75 m davanti e 0,97 m da terra; la fine del tubo dell'alambicco, girato col davanti
verso chi lavora, a 0,70 m davanti, 0,14 m a destra, 0,97 m da terra, e la punta del becco a 0,45 m davanti e 1,02 m da terra. Il gioco
nasconde ciò che questi modelli rimpiazzano: `pestello` di `amb_mortaio`; `brodo`, `bolla_1`, `bolla_2` e `mestolo` di `amb_calderone`;
`boccia_a`, `boccia_b`, `boccia_c` di `amb_alambicco`. La camera ferma che tiene in vista mani e lavoro, dagli occhi della prima persona (in
giù, verso destra): mortaio 51°, 16°; calderone 60°, −15°; alambicco 74°, 32°; tappo 61°, 2°.

### Barbe e baffi (SNZ-151)

Li scrive `prova/genera_vestiti.py`; `prova/guarda_barbe.py` li controlla con ogni faccia, capigliatura e animazione, e li monta addosso in
`build/da-guardare/`. Come stanno insieme ai capelli è in `docs/ARCHITETTURA.md` §7.4, «Barbe e baffi». Nel gioco sono la parte `beard` di `vestiti.json`.
Tutti citano `abito_capelli_barbe.png`, la cui metà usata (le righe da 40 a 63) è uguale in ogni texture di capelli.

| File | Triangoli | Uso |
|---|---|---|
| `abito_capelli_barba_corta` | 108 | Curata, a filo della mascella. |
| `abito_capelli_barba_piena` | 132 | Folta e tonda, più larga della testa. |
| `abito_capelli_barba_lunga` | 156 | Cade fino in fondo al petto e si stringe a punta, coi baffi lunghi; sotto il mento cade (`hair_beard_1` … `_3`). |
| `abito_capelli_barba_intrecciata` | 216 | Una treccia grossa con gli anelli d'oro e due treccine corte ai lati; la treccia cade (`hair_beard_1` … `_3`). |
| `abito_capelli_barba_due_punte` | 144 | Divisa in due punte che si aprono in fuori. |
| `abito_capelli_barba_pizzetto` | 36 | Solo sul mento, a punta, coi baffetti. |
| `abito_capelli_baffi_folti` | 84 | Spioventi ai lati della bocca, fin sotto la mascella. |
| `abito_capelli_baffi_insu` | 84 | Sottili, escono dal viso e le punte si arricciano in su. |

### Facce (SNZ-146)

Un modulo per forma degli occhi, sul `socket_bocca` del corpo; ognuno ha tutte le espressioni, le bocche e le pose delle altre. Li scrive
`prova/genera_facce.py`; come si usano è in `docs/ARCHITETTURA.md` §7.4, «La faccia». Accanto a ogni `.bbmodel` il suo PNG.

| File | Triangoli | Uso |
|---|---|---|
| `mod_faccia_grandi` | 82 | Occhi grandi e squadrati, la palpebra dritta. |
| `mod_faccia_tondi` | 82 | Occhi tondi e alti, la palpebra ad arco. |
| `mod_faccia_mandorla` | 82 | Occhi bassi e allungati, la punta in su verso la tempia. |
| `mod_faccia_bottone` | 82 | Occhi scuri e piccoli, senza bianco; il colore è una riga sotto la pupilla. |

Mercanti e goblin (SNZ-150) hanno ognuno il suo, con le stesse pose e le misure della loro testa; la scena `visual` lo monta da sé
(`ModularRig.Modules`). I goblin hanno anche `_emissivo.png`, per gli occhi accesi.

| File | Triangoli | Uso |
|---|---|---|
| `mod_faccia_fabbro` | 100 | Gli occhi piccoli sotto gli occhialoni, le sopracciglia e i baffi rossi del fabbro, la bocca sulla barba sotto i baffi. |
| `mod_faccia_erborista` | 80 | Gli occhi fra le borse, le sopracciglia bianche, la bocca sottile color terracotta fra le gote. |
| `mod_faccia_segretaria` | 80 | Gli occhi della segretaria della gilda, le sopracciglia castane sotto la frangia, la bocca sottile rossa (SNZ-369). |
| `mod_faccia_goblin` | 96 | Gli occhi gialli accesi, le arcate di pelle, la fessura coi denti storti sul muso. |
| `mod_faccia_veterano` | 48 | L'occhio acceso che gli resta (l'altro è una cicatrice del modello), la fessura coi denti; niente sopracciglia, sotto l'elmo. |

### Pezzi d'ambiente (SNZ-6, stile approvato il 12/12/2026)

Accanto a ogni `.bbmodel` il suo PNG. I generatori, in Python senza librerie, sono sette e si lanciano in
quest'ordine: `prova/genera_ambienti.py` (terreno, natura, dungeon e la tavolozza), `prova/genera_edifici.py` (città, regione,
distruttibili), `prova/genera_arredi.py` (gli interni e l'esterno delle botteghe), `prova/genera_mestieri.py` (gli arredi dei mestieri), `prova/genera_cucina.py` (i pezzi della cucina), `prova/genera_grande_cassa.py` (la grande cassa del gruppo), `prova/genera_campioni.py` (gli edifici e la piazza campione in `gioco/livelli/`, e le scene della Fucina e del camino); poi `strumenti/verifica_modelli --correggi`. Una cella è 16 unità, 1 m.
Che cosa ferma, l'ombra e la luce di ogni pezzo stanno in `gioco/dati/pezzi.json` (`docs/ARCHITETTURA.md` §7.5): un pezzo nuovo si scrive anche lì.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_terreno_erba` · `amb_terreno_terra` · `amb_sentiero` | 12 | Campo base: cella di terreno d'autunno, di terra con sassi, di ciottoli. Si cammina sulla faccia di sopra; si girano di 90° a caso. |
| `amb_erba_alta` | 140 | Campo base: un ciuffo alto fino a 1 m. Si disegna a blocchi (`PieceBlock`) col materiale `materiali/erba_vento.tres`, che lo muove. |
| `amb_fiore_viola` · `amb_fiore_bianco` · `amb_fiore_rosso` | 108 | Campo base: una piantina con due corolle, alta mezzo metro, da mettere rada dove l'erba è bassa. Si disegna come l'erba, con lo stesso shader (`materiali/stelo_vento.tres`). Solo da vedere: non si raccoglie. |
| `amb_foglia` | 12 | Campo base: la foglia che cade (`materiali/foglia_cade.tres`). |
| `amb_foglie_a_terra` · `amb_ciottoli` | 100 · 70 | Campo base: da spargere sul terreno, alti al più 12 cm, senza collisione. |
| `amb_albero_arancio` · `amb_albero_rosso` · `amb_albero_ocra` | 408 | Campo base: tre alberi d'autunno alti circa 4,7 m, per chiudere il bordo. La chioma esce dalla cella, il tronco no. Corteccia e chioma hanno due texture, perché il vento muove solo la seconda: si istanzia `scenes/visual/amb_albero_*.tscn`. |
| `amb_roccia` | 120 | Campo base: masso con erba in cima, alto 1,4 m e largo 1,8. |
| `amb_cassa` · `amb_cassa_rotto` | 156 · 216 | Cassa distruttibile, intera e rotta. |
| `amb_grande_cassa` | 480 | Campo base: la grande cassa del gruppo (SNZ-258, il pezzo `grande_cassa`), cassa da magazzino di 1,5 × 1 m, alta 1,125 m col coperchio: il telaio e le assi della cassa, le due fasce coi chiodi, gli angolari e le maniglie di ferro, il lucchetto d'ottone. Il davanti, col lucchetto, a −Z. La scrive `prova/genera_grande_cassa.py`. |
| `amb_letto` | 144 | Campo base: il letto, due celle, la testata a −Z. |
| `amb_torcia_palo` | 168 | Torcia all'aperto, alta 2,4 m. La fiamma è emissiva; la luce va in `socket_luce`. |
| `amb_torcia` | 168 | Torcia da muro: il muro sta dalla parte di +Z della sua cella. La luce va in `socket_luce`. |
| `amb_pavimento_pietra_scura` · `amb_muro_pietra_scura` · `amb_soffitto_pietra_scura` | 12 | Dungeon: celle piene, che combaciano girate come si vuole. |
| `amb_stipite_pietra_scura` | 36 | Dungeon: un lato della porta, alto 3 m, il vano dalla parte di +X. L'altro lato è girato di 180°. |
| `amb_architrave_pietra_scura` | 36 | Dungeon: sopra la porta di 2 × 3 m, largo 4 celle; l'origine è nella prima. |
| `amb_muro_intonaco` · `amb_muro_legno` · `amb_muro_pietra_chiara` | 12 | Città e campo base: celle piene di muro; intonaco, travi per spigoli e vani, pietra per la base delle case e le mura. Quattro impilate chiudono un bordo. |
| `amb_solaio_legno` | 12 | Città e campo base: pavimento (a y = −1) e soffitto (a y = 4) degli interni, assi sopra e sotto. |
| `amb_porta_telaio` · `amb_porta_anta` | 36 · 48 | Città e campo base: porta di 2 × 3 m. Il telaio ha l'origine nella prima delle due celle; l'anta ce l'ha sul cardine, a x = −5/16 m e 21/16 m dal telaio, la seconda girata di 180°. Aperte si girano di 90°. |
| `amb_tetto` · `amb_tetto_colmo` | 48 · 24 | Città e campo base: cella di falda piena, che sale di 1 m verso +Z, coi fianchi d'intonaco; e la fila in cima. |
| `amb_palizzata` | 104 | Bordo all'aperto: una cella, alta 4,3 m. |
| `amb_baule` | 108 | Campo base: il baule, il davanti a −Z. |
| `amb_lotto_vuoto` | 276 | Campo base: cinque celle per cinque da costruire, con paletti e corda. Il terreno sotto va messo a parte. |
| `amb_portale` | 228 | Arco di pietra col passaggio di 2 × 3 m, alto 4,3 m. Si istanzia `scenes/visual/amb_portale.tscn`, col velo che gira. |
| `amb_fuoco` | 60 | La fiamma delle torce da sola, per braci e bracieri. Si istanzia `scenes/visual/amb_fuoco.tscn`. |
| `amb_nodo_minerale` | 144 | Regione: minerale da raccogliere, roccia scura e cristalli azzurri che fanno luce. I sassi da guardare (`amb_roccia`) sono chiari e senza cristalli. |
| `amb_nodo_erba` | 216 | Regione: erba da raccogliere, cespo verde vivo coi germogli accesi. Erba alta e fiori da guardare non hanno quel verde né luce. |
| `amb_barile` · `amb_barile_rotto` | 48 · 144 | Barile distruttibile, intero e rotto. |
| `amb_vaso` · `amb_vaso_rotto` | 72 · 132 | Vaso distruttibile, intero e rotto. |

### La città grande (SNZ-157)

I pezzi della pianta della città grande (SNZ-141, `docs/proposte/CITTA-GRANDE-PIANTA.md` §7). Li scrive `prova/genera_citta.py`, che si lancia
dopo gli altri generatori (ne usa gli attrezzi) e si rilancia uguale: modelli e PNG, i colori «città grande, …» in `tavolozza.json`, le loro
righe in `gioco/dati/pezzi.json` (dopo `torcia_palo`) e la scena della fontana; poi `strumenti/verifica_modelli --correggi`. Con le misure
della pianta stampa quelle che ha fatto. Case e torre hanno il fronte a +Z (a sud, a 0 gradi) e l'origine a metà del fronte.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_fontana` | 456 | La fontana della piazza della Gilda: vasca ottagonale di 5 × 5 m, bordo alto 0,625 m e largo 0,5, colonna larga 1,25 m, tazza con l'orlo a 2,625 m, l'acqua che cade in quattro fili. L'origine è nel mezzo. Si istanzia `scenes/visual/amb_fontana.tscn`, che dà al pelo dell'acqua (vasca e tazza) `acqua_laghetto.tres`. Sul bordo si sale; dentro si cammina nell'acqua; la colonna ferma. |
| `amb_casa_schiera_6` · `amb_casa_schiera_7` · `amb_casa_schiera_8` | 1272 · 1296 · 1608 | Case chiuse a schiera, fronte di 6, 7 e 8 m, profonde 5,5 m: due piani, gronda a 5,5 m, colmo a 7,125, 7,375 e 7,875 m (il comignolo 0,6 m più su). Zoccolo di pietra, travi a vista, finestre chiuse con le persiane, un uscio finto sul fronte; il retro ha le stesse finestre, così due case schiena contro schiena fanno la fila nord, profonda 11 m. Intonaco ocra e tegole rosse; rosa e ardesia; chiaro e tegole verdi. I fianchi sono intonaco: accostate si chiudono. Una scatola intera. |
| `amb_torre_guardia` | 1008 | La torre di guardia chiusa, 8 × 8 m, colmo a 10 m: zoccolo a scarpa, pietra, cornice, feritoie, porta finta, beccatelli e tetto a piramide d'ardesia, che sporge di 0,5 m. Una scatola intera. |
| `amb_bacheca_incarichi` | 144 | La bacheca della Gilda, 2 × 0,3125 × 2,1875 m, contro il muro a +Z: ritti, tavolato, tettuccio e sei avvisi. Due celle verso +X, l'origine nella prima. |
| `amb_insegna_gilda` | 156 | Come le altre insegne: lo scudo rosso con la spada e due spade incrociate, dai due lati; il muro sta a +Z. |
| `amb_stendardo_gilda` | 96 | Stendardo di 1 × 4 m da appendere alla facciata, il muro a +Z: drappo rosso col bordo d'oro e lo stemma, la coda a due punte, l'asta in cima. L'origine è alla punta più bassa. |
| `amb_portone_gilda` · `amb_portone_gilda_anta` | 48 · 60 | Il portone della Gilda: il telaio di un vano di 3 celle per 3,5 m (stipiti di pietra larghi 4 voxel dentro il vano, come `amb_porta_telaio`: la luce è 2,5 × 3,5 m) con l'architrave che chiude la mezza cella sopra; l'origine nella prima cella. L'anta ha l'origine sul cardine e va verso +X per 1,25 m: i cardini stanno a x = −4/16 e 36/16 m dal telaio, la seconda girata di 180°; aperte, 90° in più. |
| `amb_scalinata_larga` | 192 | Scalinata larga 5 m che sale di 3 m in 6 verso −Z: 16 alzate di 3/16 m e pedate di 6/16 (26,6°). L'origine è nella cella in cima più a ovest, come `amb_scala`. I gradini sono disegnati; la collisione è la rampa di `pezzi.json`. |
| `amb_rampa_strada` | 384 | Un modulo di strada in salita: 5 × 6 m, sale di 1 m verso −Z (1:6, 9,5°), lastricato col cordolo ai lati. Tre in fila, ognuno 1 m più su, fanno R1 o R2. Origine come la scalinata; la collisione è la rampa. |
| `amb_muro_ala` · `amb_muro_ala_rampa` | 384 · 192 | Il fianco della scalinata e quello di un modulo di rampa: muro di pietre grosse spesso 0,5 m e lungo 6, sul mezzo della sua cella in x, che supera di 1 m il piano su cui si cammina (in cima a 4 e a 2 m), con la cimasa. Si posa con la stessa origine in z e alla stessa quota della sua scala, 0,75 m a ovest dell'origine e 4,75 m a est. Sotto i moduli di rampa più alti la base la fanno i `contenimento`. Ferma chi cammina, a tratti di 1 m. |
| `amb_contenimento` · `amb_contenimento_cima` | 24 · 36 | Una cella del ciglio fra due quote, di pietre grosse a corsi di mezzo metro, più calde delle mura: la faccia a vista è a −Z, con una risega di un voxel alla base (la scarpa). La cima ha la lastra di coronamento che sporge di 2 voxel. Ferma come una cella piena; si gira coi `giri`. |
| `amb_parapetto` · `amb_parapetto_lungo` · `amb_parapetto_angolo` | 24 · 24 · 72 | Parapetto alto 1 m e spesso 0,375, lungo X sul mezzo della cella, pietra delle mura con la cimasa: 1 m, 2 m (verso +X, l'origine nella prima cella) e l'angolo, un pilastrino col cappello che unisce un tratto da −X e uno da +Z. Ferma chi cammina, non la camera. |
| `amb_lanterna_strada` | 144 | Palo di ferro alto 3 m su un dado di pietra, con la lanterna a quattro vetri accesi sopra. La luce, calda, forza 1,6 e portata 7, senza ombra, va in `socket_luce` a 3,25 m; il pezzo si smette di disegnare a 18 m. |

### La città babilonese (SNZ-357)

La prima serie di pezzi della città sulla montagna (SNZ-310, SNZ-355): pietra color sabbia, mattonelle blu smaltate coi decori d'oro, tanto
verde e l'acqua. Li scrive `prova/genera_babilonia.py`, che si rilancia uguale: modelli e PNG, i colori «città babilonese, …» in fondo a
`tavolozza.json`, le righe in `gioco/dati/pezzi.json` (id `bab_*`, dopo `lanterna_strada`), le scene e i materiali qui sotto; poi
`strumenti/verifica_modelli --correggi`. Le texture sono più pulite di quelle di prima: tinte quasi piatte a fasce, fughe nette, niente sporco.
**Una texture sola per tutti**, `amb_babilonia.png` (256 × 256): la pietra si disegna con un materiale, il verde con due (`babilonia_piante.tres`,
`babilonia_palme.tres`) sulla stessa texture; l'acqua ha `amb_babilonia_acqua.png`, le fiamme `amb_babilonia_emissivo.png`. Chi si posa contro un
muro ha il muro a +Z; i pezzi larghi più celle hanno l'origine nella prima e vanno verso +X. Un pavimento, e il ruscello, stanno da 0 a 1 m.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_bab_muro` · `amb_bab_muro_fascia` · `amb_bab_muro_basso` | 12 · 60 · 12 | Una cella di muro di pietre squadrate a corsi di mezzo metro: alta 3 m (una quota), la stessa col davanti (−Z) decorato dalla fascia blu con le rosette d'oro a 2,1-2,6 m e la cornice in cima, e 1 m. Fermano come celle piene. |
| `amb_bab_terrazza` · `amb_bab_terrazza_bordo` · `amb_bab_terrazza_angolo` | 12 · 48 · 96 | Il pavimento lastricato di una terrazza, e il suo bordo verso il vuoto (−Z; l'angolo anche −X) con la fascia blu e la cornice che sporge di un voxel. Si cammina sopra. |
| `amb_bab_merli` | 60 | I merli a gradini su un muro o una terrazza, uno per cella, con la borchia d'oro. Fermano chi cammina, non la camera. |
| `amb_bab_gradini` · `amb_bab_gradini_fianco` | 48 · 96 | Gradini larghi 3 m che salgono di 1 m in 2 verso −Z (26,6°): tre in fila, ognuno 1 m più su, fanno una quota. Origine nella cella in cima più a ovest, collisione nella rampa. Il fianco è un muretto di mezzo metro, 10 voxel sopra ogni gradino, con la cimasa blu: si posa accanto, con la stessa origine in z. |
| `amb_bab_parapetto` · `amb_bab_parapetto_angolo` | 36 · 108 | Parapetto alto 1 m e spesso 6 voxel con la fascia blu dai due lati e la cimasa chiara; l'angolo ha il pilastrino col pomo d'oro (un tratto da −X, uno da +Z). Fermano chi cammina, non la camera. |
| `amb_bab_colonna` | 96 | Colonna alta 3 m: base a gradini, due anelli blu, collarino d'oro, capitello con le rosette e l'abaco. |
| `amb_bab_portale` | 672 | Il portale grande, 4 celle per 5,5 m, vano di 2 × 3 m: piloni coi riquadri blu orlati d'oro e le rosette, l'architrave col disco alato d'oro (ispirato, non copiato), la cornice e i merli. Il vano è aperto. |
| `amb_bab_porta` | 108 | La porta di una bottega, 3 celle per 3,75 m, vano di 1,5 × 2,5 m: spigoli blu, la fascia di rosette fra due fili d'oro sull'architrave, la cornice. |
| `amb_bab_ponte` | 468 | Ponte ad arco lungo 5 m (verso +X) e largo 2, il piano a 3 m (una quota sopra il ruscello): spalle di 1 m, arco di 3 m a scalini, la fascia blu sul bordo e i parapetti. Sotto l'arco si passa. |
| `amb_bab_tenda` · `amb_bab_tenda_righe` | 120 · 120 | La tenda di una bottega, 3 celle, sporge 2 m: il telo scende a gradini da 2,75 a 2,25 m, la balza, due pali di legno coi pomi d'oro. Rossa, o a righe rosse e oro. Fermano solo i pali. |
| `amb_bab_braciere` · `amb_bab_braciere_grande` | 132 · 240 | Il braciere su un pilastrino con la coppa di bronzo e una fiamma; quello grande su un dado di pietra con la fascia di rosette e tre fiamme. Si istanzia la scena; la luce, calda e che trema, sta in `pezzi.json`. |
| `amb_bab_anfora` · `amb_bab_vasi` · `amb_bab_vaso_fiori` | 120 · 72 · 120 | L'anfora di terracotta con la fascia blu (1,25 m), tre vasi bassi in una cella e il vaso largo coi fiori rosa (scena, mosso dal vento). |
| `amb_bab_rampicante` · `amb_bab_rampicante_corto` · `amb_bab_rampicante_fiori` | 264 · 156 · 492 | Rampicanti che pendono da un muro alto 3 m (il muro a +Z): tralci fino a 2,5 m, fino a 1,4 m, e due celle coi fiori rosa fino a 2,6 m. Solo aspetto. |
| `amb_bab_palma` · `amb_bab_palma_alta` · `amb_bab_palma_bassa` | 540 · 660 · 372 | Palme di 4,6 e 6,8 m col tronco ad anelli che si piega, la chioma di fronde e i datteri; la palma nana, un ciuffo di fronde da un ceppo. Si istanzia la scena, mossa dal vento. |
| `amb_bab_felce` · `amb_bab_felce_grande` | 264 · 336 | Felci di 1 e di 1,8 m di diametro. Scena, mosse dal vento. |
| `amb_bab_cespuglio_fiori` · `amb_bab_cespuglio_fiori_basso` · `amb_bab_cespuglio_verde` | 132 · 108 · 48 | Cespugli fioriti rosa (0,9 e 0,6 m) e uno solo verde (0,75 m), perché il verde non sia tutto uguale. Scena, mossi dal vento. |
| `amb_bab_ruscello` · `amb_bab_cascata` | 48 · 180 | Il ruscello largo 2 m (due celle) che scorre verso −Z, al posto di due celle di pavimento, col pelo a 13/16 m; la cascata di una quota (3 m) in tre veli con la schiuma, una cella di profondità: si posa al posto del pavimento di sotto, e il ruscello di sopra va nella cella a +Z, 3 strati più su. Si istanzia la scena, con l'acqua che scorre. |

**Gli arredi degli interni** (SNZ-373): la gilda, la biblioteca, la taverna, il molo del pescatore, l'altare e i negozi. Stesso
generatore, stessa texture e stesso stile pulito; i colori nuovi (noce, ferro, cera, carta, ametista, corda, paglia) sono in fondo a
`tavolozza.json` con gli altri «città babilonese, …». Le misure sono quelle degli arredi di SNZ-109: il piano dei tavoli a 0,75 m, i
banconi a 0,875 m, gli scaffali a 2,4 m. Si vedono fino a 30 m; le cose minute (libri, boccali, cuscini, la rete a terra) fino a 22 m,
e non fermano. Chi sta contro un muro ha il muro a +Z, e i pezzi di più celle vanno verso +X dalla prima.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_bab_tavolo` · `amb_bab_tavolo_lungo` | 120 · 120 | Tavolo di noce, una cella o due: gambe coi piedi di bronzo, il fregio di mattonelle blu, il piano d'assi orlato d'oro a 0,75 m. |
| `amb_bab_sedia` · `amb_bab_sgabello` · `amb_bab_panca` | 120 · 72 · 48 | La sedia col cuscino rosso e lo schienale blu (verso +Z) con la cimasa d'oro; lo sgabello col cuscino blu; la panca di due celle. |
| `amb_bab_bancone` · `amb_bab_bancone_legno` | 60 · 96 | Banconi di tre celle, il davanti a −Z, il piano a 0,875 m: di pietra con la fascia di rosette (segretarie, bibliotecaria), e di legno con le paraste (l'oste). |
| `amb_bab_scaffale` · `amb_bab_scaffale_libri` · `amb_bab_scaffale_vasi` | 96 · 240 · 432 | Scaffale di noce contro il muro, due celle e 2,4 m, tre ripiani: vuoto, pieno di libri, pieno di vasi e giare. |
| `amb_bab_libri` · `amb_bab_pergamene` · `amb_bab_leggio` | 72 · 144 · 84 | Una pila di libri con uno aperto (da tavolo, non ferma); la giara coi rotoli; il leggio col libro aperto, inclinato verso −Z. |
| `amb_bab_bacheca` | 348 | La bacheca della gilda appesa al muro (SNZ-369), due celle (2,25 m con la tettoia), fra 0,7 e 2,7 m: le assi di noce nel telaio, la mensola, la testata di rosette col medaglione d'oro a rombo, la tettoia blu col filo d'oro. Otto fogli chiari e grandi (fino a 0,5 × 0,6 m) coi chiodi d'oro, che sul legno scuro si leggono da lontano; due coi sigilli rossi delle taglie, due col nastro blu. Solo aspetto. |
| `amb_bab_baule` · `amb_bab_baule_grande` | 132 · 144 | Bauli di noce col davanti a −Z, i riquadri di rosette, le cinghie di bronzo e la serratura d'oro, grandi come `amb_baule` e `amb_grande_cassa`. Il coperchio sono i cubi `coperchio_*`, incernierati dietro. Si aprono come il baule: col marcatore `baule` nella stessa cella (§7.5, «Le casse»). |
| `amb_bab_cassa` · `amb_bab_casse_pesce` | 156 · 144 | La cassa d'assi coi listelli di noce (deposito, molo); le cassette del pescatore piene di pesci. |
| `amb_bab_botte` · `amb_bab_botti` · `amb_bab_boccali` | 60 · 228 · 144 | La botte in piedi; tre botti coricate sulla culla, due celle, con le spine sul davanti; i boccali con la brocca sul vassoio (da tavolo, non fermano). |
| `amb_bab_tappeto` · `amb_bab_tappeto_blu` · `amb_bab_cuscini` | 12 · 12 · 72 | Il tappeto rosso col medaglione (verso +X e +Z, quasi 3 × 2 m), la corsia blu (verso +X), i cuscini da terra. Si cammina sopra. |
| `amb_bab_candelabro` · `amb_bab_candele` | 204 · 120 | Il candelabro di bronzo con tre candele (1,85 m) e tre candele su un piattino: si istanzia la scena, con le fiamme mosse da `fiamma.tres`; la luce, calda e che trema, sta in `pezzi.json`. |
| `amb_bab_rastrelliera` · `amb_bab_manichino` | 300 · 120 | Il dojo: la rastrelliera contro il muro, due celle, con tre lance e due spade; il manichino di paglia sul palo, con le braccia e la benda rossa (1,9 m). |
| `amb_bab_vetrina` · `amb_bab_banco_negozio` | 216 · 156 | I negozi, due celle: la vetrina col vetro sopra la merce (anelli, cristalli, un vasetto, un pugnale) e il banco di pietra con la bilancia, un rotolo di stoffa e i vasetti. |
| `amb_bab_rete` · `amb_bab_rete_mucchio` | 252 · 120 | Il pescatore: la rete appesa al muro a tre pioli, due celle, con le maglie vere e i galleggianti; la rete ammucchiata a terra con la corda. |
| `amb_bab_altare` · `amb_bab_cristalli` · `amb_bab_stele` | 240 · 132 · 168 | L'altare mistico: il blocco di due celle col riquadro blu e le rosette e il grappolo d'ametista sopra; il piedistallo dei cristalli; la stele di 2,5 m con la stella d'oro. Altare e cristalli hanno una luce viola ferma in `pezzi.json`. |

**I pavimenti e l'arredo urbano** (SNZ-376): le strade, le piazze e gli interni hanno finalmente un pavimento loro. Stesso generatore,
stessa texture e stesso stile pulito. Un pavimento è una cella piena come `amb_bab_terrazza` (da 0 a 1 m, i fianchi di pietre a
corsi): si posa al suo posto, nello stesso strato, e si calpesta alla stessa quota. La faccia sopra si ripete in tondo, quindi due
celle vicine dello stesso pavimento non hanno giunte; il lato decorato (cordolo, fascia) è −Z, e si gira coi `giri`. Le toppe nuove
stanno a destra dell'atlante, che passa da 208 a 224 di larghezza: i pezzi di prima hanno le stesse UV. Il colore nuovo
(alabastro) è in fondo a `tavolozza.json`. Panchine e fontane si posano sopra un pavimento, come gli arredi.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_bab_lastricato` · `amb_bab_lastricato_bordo` · `amb_bab_lastricato_consumato` · `amb_bab_lastricato_scolo` | 12 · 12 · 12 · 12 | Il lastricato chiaro delle strade, setti a file sfalsate; col cordolo a filo e la cunetta sul lato −Z (non fa inciampare); consumato, coi setti opachi, una buca col ciuffo d'erba e una crepa; con lo scolo, la grata di bronzo nel mezzo. |
| `amb_bab_mosaico` · `amb_bab_mosaico_fascia` | 12 · 12 | Il mosaico di mattonelle blu col puntino d'oro ogni mezzo metro, per piazze e altare; con la fascia di rosette d'oro sul lato −Z, per orlarli. |
| `amb_bab_pietra_levigata` | 12 | Lastre di alabastro di mezzo metro a scacchi di due toni, col lucido: gilda e biblioteca. |
| `amb_bab_assi` | 12 | Le assi di legno lungo X coi giunti sfalsati e i chiodi: taverna e negozi. |
| `amb_bab_passaggio` | 36 | Il passaggio alla stessa quota fra la terrazza (−Z) e la strada (+Z): lastricato della terrazza, soglia di pietre lunghe, selciato, ognuno al punto giusto della sua toppa. |
| `amb_bab_gradini_strada` | 48 | La scala di una strada larga una cella, coi gradini di `amb_bab_gradini` (1 m in 2 verso −Z) e le pedate di lastricato; origine nella cella in cima, collisione nella rampa. |
| `amb_bab_molo` | 60 | Una cella del molo: le tavole grigie lungo Z da 0,75 a 1 m (si calpesta alla quota delle terrazze), due travi di noce e due pali che scendono 1 m sotto la base. Ferma solo con le tavole. |
| `amb_bab_panchina` · `amb_bab_panchina_schienale` | 36 · 60 | Panchine di pietra di due celle (verso +X), la seduta a 0,5 m sui piedi con la fascia di rosette; quella con lo schienale lo ha a +Z, con la fascia blu davanti e la cimasa (1,25 m). |
| `amb_bab_fontana` · `amb_bab_fontana_muro` | 312 · 252 | La fontana da piazza, 3 × 3 celle (origine nella prima, verso +X e +Z): vasca alta 0,75 m con la fascia blu e la cimasa, il fusto con l'anello blu, la tazza di mattonelle orlata d'oro che trabocca in quattro veli e il getto fino a 2,6 m. La fontana a muro, una cella (muro a +Z): la lastra col riquadro blu orlato d'oro e la fascia di rosette, la bocca d'oro e il filo d'acqua nella vaschetta. Si istanzia la scena: l'acqua è quella del ruscello (`babilonia_acqua.tres`). |

**La montagna e i giardini pensili** (SNZ-382): i pezzi della città sulla montagna approvata il 18/12/2026 (sagoma di SNZ-363),
e il verde nuovo. Stesso generatore e stesso stile pulito. Le toppe nuove (prato, terra d'aiuola, intonaco, ombra, quattro fiori)
stanno a destra dell'atlante, che passa da 224 a 256 di larghezza: i pezzi di prima hanno le stesse UV. La roccia del monte ha la
sua texture, `amb_babilonia_roccia.png` (256 × 256, arenaria ocra a strati morbidi, il sopra, il sotto e l'erba delle cenge):
la grana va da un cubo all'altro su facce fino a 8 m, che nell'atlante non ci stanno; ogni pezzo di roccia resta una superficie
sola. I colori nuovi (roccia, prato, fiori gialli, bianchi, rossi, lilla) sono in fondo a `tavolozza.json`. Chi sta contro la
parete o il monte lo ha a +Z; i pezzi di più celle hanno l'origine nella prima e vanno verso +X.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_bab_roccia` | 40 | Una cella di roccia da legenda, al posto di `contenimento`: la cella piena con tre balze sui fianchi −Z e −X (si gira coi `giri`). Ferma come una cella piena. |
| `amb_bab_roccia_parete` · `_b` · `_c` | 400 · 496 · 492 | La parete del monte, 8 × 8 m, profonda 4: la faccia a −Z che arretra dalla linea (z = 0) a strati e a chiazze, con le cenge erbose e gli sbalzi; scatola `[-4, 0, 0, 4, 8, 4]`. Ai capi, in cima e a piede il profilo è lo stesso nelle tre: si accostano in larghezza e si impilano in altezza senza giunte. Il retro non si disegna. |
| `amb_bab_roccia_angolo_fuori` · `amb_bab_roccia_angolo_dentro` | 330 · 402 | Gli angoli, 4 × 8 × 4 m, scatola `[-2, 0, 0, 2, 8, 4]`. Lo spigolo ha le facce a −Z e a −X, smussato: a est continua una parete con la linea a z = 0, a nord una girata con la linea a x = −2 m. Il rientrante ha la faccia a −Z che a est continua in una parete; a ovest, dove la linea gira verso −Z (la roccia a x < −2 m), riempie la piega di roccia arrotondata fino a 1,5 m davanti, con una scatola in più `[-2, 0, -0.5, -1.5, 8, 0]`. |
| `amb_bab_roccia_cima` | 284 | La chiusura irregolare in cima a una parete, 8 × 3 × 4 m: a piede la faccia delle pareti, poi punte e gobbe fra 1 e 2,5 m che si ritirano salendo. Da sola fa una cresta bassa sul bordo. Ferma, metro per metro, fino alla punta più bassa di quel metro. |
| `amb_bab_cresta_a` · `amb_bab_cresta_b` | 750 · 728 | Le creste di roccia nuda (niente bosco né neve), larghe 40 m, alte 42 e 40, da 4 m dietro la linea: si posano sopra i 31 m. Un'unità vale 25 cm, come crinale e vette; si istanzia la scena (`materiali/vetta.tres` sulla texture della roccia). Solo da vedere, senza ombra. |
| `amb_bab_pilastro` · `amb_bab_pilastro_base` · `amb_bab_pilastro_capitello` | 22 · 30 · 32 | Il pilastro delle piazze sospese: il fusto di 1 × 5 × 1 m con l'anello blu, che si impila senza giunte; il plinto di 1,5 × 1 × 1,5 m col filo blu; il capitello di 1,5 × 0,5 × 1,5 m col collarino d'oro, la fascia di rosette e l'abaco. Pilastri da 10-15 m: base, due o tre fusti, capitello. Non fermano la camera. |
| `amb_bab_arco` | 640 | L'arco fra due pilastri sotto la piazza: interasse 6 m (luce 5), alto 2,5 m, profondo 1. Origine sull'asse del pilastro di sinistra, verso +X; da 0,5 m (la cima del capitello) a 3 m, a filo con la base della cella sopra. Arco ribassato con la ghiera di mattonelle e la fascia di rosette in cima, davanti e dietro. Fermano solo i rinfianchi. |
| `amb_bab_mensola` | 128 | La mensola a costola contro la parete (a +Z): larga 1 m, alta 3, sporge 4 m verso −Z; la lastra in cima a filo con la base della cella sopra, il filo blu sui fianchi e il pendente d'oro in punta. |
| `amb_bab_soletta` · `amb_bab_soletta_mosaico` · `amb_bab_soletta_bordo` | 12 · 12 · 50 | La lastra della piazza a sbalzo, una cella: sopra come `amb_bab_lastricato` (o `amb_bab_mosaico`), il sotto a conci perché dal basso si vede. Il bordo (−Z, come `amb_bab_terrazza_bordo`) ha la fascia di rosette, la cornice e, sotto, il gocciolatoio col filo d'oro. Si calpestano in cima. |
| `amb_bab_facciata_portale` | 142 | La facciata scavata con il portale, 4 × 6 m, spessa 1 (la roccia a +Z): il vano di 2 × 3,5 m, attraversabile, con gli stipiti e l'architrave blu orlati d'oro, il riquadro con le rosette e la cornice. Ferma come `amb_bab_porta`. |
| `amb_bab_facciata_finestre` | 168 | La facciata con due finestre di 1 × 1,5 m, 4 × 3 m: il fondo d'ombra, la cornice blu, il davanzale e la rosetta. Ferma come un muro, anche la camera. |
| `amb_bab_facciata_loggia` | 612 | La loggia di una sala sul vuoto, 6 × 4 m: tre aperture ad arco su due colonne coi capitelli d'oro, la ghiera blu, il parapetto di 1 m in ogni apertura, la fascia di rosette e la cornice. La camera passa dalle aperture. |
| `amb_bab_muretto` · `amb_bab_muretto_angolo` · `amb_bab_muretto_angolo_dentro` · `amb_bab_muretto_fine` · `amb_bab_muretto_t` | 28 · 50 · 50 · 28 · 50 | Il muretto basso, alto 0,625 m e spesso 0,5 sul mezzo della cella (pietre, il filo blu, la cimasa che sporge): si salta e ferma la camera. Angoli e T hanno i bracci a −X e a −Z a filo del dritto, e si chiudono senza sovrapporsi; tutti hanno la sezione, l'altezza e la cimasa del dritto, senza pilastrini, e il filo blu gira continuo sullo spigolo (mattonelle a passi di 4 voxel, ritaglio fisso). L'angolo è una L di due dritti; quello rientrante è la stessa L (il muretto sta sul mezzo della cella), col suo nome per il livello; la testata arriva da −X e finisce 4 voxel oltre il mezzo, con la cimasa che gira sulla testa; la T ha il dritto lungo X e il braccio da −Z. |
| `amb_bab_parapetto_angolo_dentro` · `amb_bab_parapetto_fine` | 50 · 52 | I pezzi che mancavano a `amb_bab_parapetto`: l'angolo rientrante coi bracci di `amb_bab_parapetto_angolo` (da −X e da +Z) senza pilastrino, e il capo, il tratto da −X che finisce nel pilastrino col pomo d'oro. |
| `amb_bab_ponte_largo` | 336 | Il ponte ad arco largo 4 m (verso +Z), lungo 5 come `amb_bab_ponte` (spalle di 1 m, arco di 3), il piano a 3 m e i parapetti solo sui due lati lunghi: al posto di due ponti affiancati col muretto nel mezzo. Scatole come `amb_bab_ponte`. |
| `amb_bab_soffitto` | 12 | Il tetto piano di un edificio: sopra come `amb_bab_terrazza`, sotto l'intonaco chiaro a lacunari col filo blu e la borchia d'oro, che dall'interno si vede. |
| `amb_bab_gradini_pieno` · `amb_bab_pieno` | 42 · 12 | I gradini di `amb_bab_gradini` (3 m, salgono di 1 m in 2 verso −Z) con i fianchi, il retro e il sotto chiusi a conci; la cella piena di conci, che si vede da ogni lato. Per il pieno sotto scale e piazze dove non c'è roccia: niente vuoti né gradini sospesi. |
| `amb_bab_prato` | 10 | Una cella di prato, al posto di `amb_terreno_erba`: il prato pulito a ciuffi che si ripete senza giunte, e sui fianchi la frangia d'erba sulla terra. Si calpesta in cima. |
| `amb_bab_aiuola` · `amb_bab_aiuola_bordo` · `amb_bab_aiuola_angolo` | 10 · 24 · 34 | La terra d'aiuola a zolle, una cella al posto del pavimento; col cordolo di pietra e il filo blu (2 voxel sopra il pavimento) sul lato −Z, o su −Z e −X. Le piante si posano sopra. |
| `amb_bab_alberello` · `amb_bab_alberello_fiorito` | 192 · 216 | Gli alberelli dei giardini: il melograno di 2,6 m, fusto di noce a tre rami, la chioma tonda e i frutti rossi; quello a ombrello di 2,7 m, il fusto piegato e la chioma larga coi fiori bianchi. Si istanzia la scena, mossa dal vento. |
| `amb_bab_cipresso` | 120 | Il cipresso di 4,5 m, colonna di palchi scuri che si stringono verso la punta. Scena, mossa dal vento. |
| `amb_bab_siepe` | 30 | Un metro di siepe potata, alta 0,9 m e spessa 0,6, sul mezzo della cella: si affianca lungo X senza giunte. |
| `amb_bab_ricadente` · `amb_bab_ricadente_fiori` · `amb_bab_cascata_verde` | 228 · 648 · 828 | Il verde che ricade dai bordi: si posa sulla cella del bordo (il vuoto a −Z), copre la cornice e i tralci scendono lungo la faccia. Una cella con tralci fino a 2,5 m; due celle coi fiori rosa fino a 2,6 m; due celle di tenda fitta di foglie chiare fino a 3 m. Solo aspetto. |
| `amb_bab_cespuglio_giallo` · `amb_bab_cespuglio_bianco` · `amb_bab_cespuglio_rosso` · `amb_bab_cespuglio_lilla` | 120 · 120 · 132 · 108 | Cespugli fioriti di quattro colori, da 0,6 a 1 m, accanto a quelli rosa di prima. Scena, mossi dal vento. |

### Le botteghe dei mestieri e l'androne (SNZ-158)

Le botteghe sono edifici nello stile approvato di SNZ-109, montati coi suoi pezzi a cella, uno per mestiere, in
`gioco/livelli/edifici/`: `citta_fabbro`, `citta_alchimista`, `citta_erborista`, `citta_bottega` (la generica) e `citta_bottega_chiusa`
(sfitta: il banco senza merce, senza mantovana né luci), sulla piccola di 14 × 14 m (interno 12 × 12, porta di 4 m), e `citta_taverna`
sulla grande di 21 × 14 (interno 19 × 12, porta di 5 m). Ognuno ha dentro il banco, il mercante, gli arredi, le vetrine, le due insegne
e le luci: in città si cambia la bottega di un lotto cambiando il nome nella sua riga di `edifici`. Dal rifacimento approvato dalla
persona il 17/12 la stanza è chiusa da un soffitto d'assi a 4,125 m (`amb_soppalco` coi travetti lungo Z) con quattro travi maestre a
vista (`amb_trave` a 3,75 m), così l'intonaco arriva alle travi e il tetto non si vede da dentro; gli arredi del mestiere stanno
ammassati contro i muri (sui fianchi al più 0,9 m, sul fondo al più 1,15, fra il banco e i fianchi restano 2 m) e la luce è calda: le
lanterne appese alle travi, la forgia del fabbro e il focolare della taverna. Le misure sono quelle della pianta
di SNZ-141, revisione 2 (§12): la porta alta 4 m e senza gradino, il banco a 7 m dalla porta, il tetto che sporge di 1 m sullo sporto e
sul retro e non di lato. Li scrive `prova/genera_botteghe.py`, che si rilancia uguale, col luogo di prova
`gioco/livelli/prova/botteghe_campione.livello`, che li ricopia in fila coi fronti a sud (un edificio non ne contiene altri). I pezzi
qui sotto sono solo quelli che a SNZ-109 mancano, coi suoi materiali e le sue grane.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_vetrina_fabbro` · `_erborista` · `_alchimista` · `_taverna` · `_bottega` | 168 · 132 · 168 · 156 · 84 | La merce dietro il vetro di `amb_finestra`, nello stesso posto e con gli stessi gradi: spade, elmo e ferro di cavallo; vasi d'erbe e un mazzo; ampolle colorate e una candela; boccali, bottiglia e pane; rotoli di stoffa e un cesto (la bottega generica). Sta sul davanzale, nel vano del muro: non ferma. |
| `amb_insegna_bottega_fabbro` · `_erborista` · `_alchimista` · `_taverna` · `_bottega` · `_vuota` | 288 · 528 · 432 · 768 · 480 · 72 | L'insegna del mestiere: la tavola appesa al braccio di `amb_insegna_fabbro`, col muro a +Z, e il segno di 9 × 9 dai due lati, senza scritte: martello e incudine, rametto nel vaso, ampolla, boccale, bilancia; la vuota è della bottega chiusa. Si posa sul pilastro a est della porta, col bordo basso a 3 m. Non ferma. |
| `amb_insegna_porta_fabbro` · `_erborista` · `_alchimista` · `_taverna` · `_bottega` · `_vuota` | 156 · 276 · 228 · 396 · 252 · 48 | La tavola dell'insegna sopra la porta (§12): 3 × 0,8 m col muro a +Z, cornice scura, fondo chiaro, due staffe di ferro e lo stesso segno di 9 × 9 verso la strada. Nel mezzo della porta, a 4 m, sul giro di legno sotto il tetto. Non ferma. |
| `amb_tendina_porta` | 84 | La mantovana della porta, una cella di vano: il bastone sotto l'architrave a 4 m e una fascia di stoffa rossa piena fino a 3,375 m, con la banda ricamata e gli smerli fino a 3,31. Sta sul filo di fuori del muro: da dentro si vede in fondo al vano, come una tenda, e non sopra la testa. Nel mezzo di ogni cella della porta, a terra. Non ferma. |
| `amb_tettoia_dehors` | 120 | La tettoia dei tavoli fuori della taverna, 5 × 6 m: quattro pali, due correnti e la falda di tegole, bassa a −X (libera fino a 3,25 m) e alta a +X. Origine nel mezzo; fermano i pali. |
| `amb_arco_androne` | 120 | Una bocca dell'androne sotto il Belvedere: il vano di 5 × 4 m in un muro di pietra chiara largo 7, spesso 1 e alto 6, con gli stipiti di legno e l'architrave di trave scura. La faccia a vista è a −Z, come `amb_contenimento`; l'origine nel mezzo del vano, a terra, a metà del muro. Fermano i piedritti e il muro sopra il vano. |
| `amb_lanterna_appesa` | 132 | Una lanterna di ferro coi vetri accesi (`_emissivo.png`), alta 1 m con la catena: l'origine sotto il piatto. Si appende a una trave maestra delle botteghe a 2,95 m, con la catena che finisce dentro la trave: sopra la testa di chi salta. La luce, calda (`#ffb066`), forza 1,4, portata 6,5, che trema e senza ombra, sta in `pezzi.json`; si spegne a 14 m. Non ferma. |
| `amb_botti` | 264 | Tre botti coricate a piramide sul loro cavalletto, i fondi verso la sala e la spina in quelle sotto: due celle verso +X, il muro a +Z, alte 1,8 m e profonde 0,875. Ferma come un mobile. |
| `amb_merce_ammassata` | 108 | La merce di una bottega ammassata contro il muro (+Z), due celle verso +X: due casse una sull'altra, un sacco legato, tre rotoli di stoffa in piedi e un barilotto. Alta 1,125 m, profonda 0,875. Ferma come un mobile. |
| `amb_giare` | 108 | Tre giare di cotto con le erbe che spuntano, contro il muro (+Z), una cella: alte 0,94 m con le erbe, profonde 0,94. Ferma come un mobile. |
| `amb_tenda_retro` | 72 | La tenda del retrobottega (secondo giro del 17/12), per il vano di 4 m nel tramezzo dietro il mercante: il bastone a 3,75 m, la balza sopra i 3,25 e i due teli raccolti ai lati coi lacci; in mezzo restano 3 m. L'origine nella prima cella, verso +X. Non ferma. |
| `amb_palchetto` | 120 | Il palco del magazzino: assi appese al soffitto con due tiranti di ferro e due mensole al muro (+Z), profondo 1,25 m e lungo due celle verso +X; posato a 3 m, il piano è a 3,125, e sopra casse, un sacco e un barilotto fino a 3,625, sotto la trave. Non ferma: sta sopra la testa di chi salta. |
| `amb_scala_pioli` | 120 | Una scala a pioli dritta contro il muro (+Z), alta 3,125 m, accanto ad `amb_palchetto`: larga 0,75. Non ferma. |
| `amb_scaffale_alto_ferri` | 444 | Uno scaffale di due celle verso +X, contro il muro (+Z), profondo 0,5 m e alto fino al soffitto delle botteghe (4,125 m): sei ripiani pieni di ferri, attrezzi, cuoio e rame. Ferma come un mobile. |
| `amb_scaffale_alto_vasi` | 444 | Lo stesso scaffale, pieno di vasi di cotto, erbe, fiori e cera. |
| `amb_scaffale_alto_libri` | 444 | Lo stesso scaffale, pieno di libri, bocce viola e verdi, cera e oro. |
| `amb_scaffale_alto_merce` | 468 | Lo stesso scaffale, pieno di stoffe, tela, lino e cotto. |
| `amb_scaffale_alto_dispensa` | 444 | Lo stesso scaffale, pieno di cotto, pane, cera, rame e tela. |
| `amb_vetrata_ambra` | 96 | I vetri colorati del lunotto di una finestra di due celle, accesi (`_emissivo.png`): si posano sull'origine di `amb_finestra`, come `amb_finestra_vetro`, appena dentro il vetro e sotto l'architrave (da 1,94 a 2,125 m sopra il davanzale della cella), a piombo. La luce del giorno che passa, calda (`#ffcf8a`), forza 1,5, portata 6, senza ombra, sta in `pezzi.json` (`daylight`: di notte è spenta); si spegne a 14 m. Non ferma. |
| `amb_vetrata_verde` | 96 | La stessa, coi vetri verdi (l'erborista). |
| `amb_vetrata_viola` | 96 | La stessa, coi vetri viola (l'alchimista). |
| `amb_cartello` | 36 | Una lavagnetta dei prezzi appesa al muro (+Z), una cella: la cornice e l'ardesia coi segni di gesso, senza scritte; l'orlo di sotto a y = 0. Non ferma. |
| `amb_mappa` | 36 | Una mappa delle terre attorno, di pergamena fra due bastoni, appesa al muro (+Z): larga 1,5 m e alta 1, la costa e tre città. Non ferma. |
| `amb_trofeo` | 144 | Un trofeo di caccia al muro (+Z): la tavola scura, la testa di cervo, le corna. L'origine sotto la tavola. Non ferma. |
| `amb_paglia` | 156 | Paglia (o segatura) sparsa sulle assi, due celle per due verso +X e +Z: ciuffi alti un voxel. Non ferma. |
| `amb_assi_rappezzo` | 36 | Un rappezzo del pavimento: tre assi nuove, due chiare e una scura, lunghe due celle verso +X, un voxel sopra le vecchie. Non ferma. |
| `amb_gatto` | 96 | Un gatto rosso che dorme acciambellato, lungo 0,6 m: la testa sulle zampe a −X, la coda attorno. Non ferma. |
| `amb_pentola_fumante` | 84 | Una pentola di rame su un fornelletto di braci accese (`_emissivo.png`), col vapore fermo sopra il coperchio, da posare su un piano: alta 0,94 m. Non ferma. |
| `amb_fogli` | 60 | Fogli sparsi, il calamaio e la penna, da posare su un banco: alti due voxel. Non ferma. |

### La conca: montagna, cascata, laghetto e fuoco (SNZ-136)

Li scrivono `prova/genera_conca.py`, `prova/genera_roccia.py` (le masse di roccia e la loro grana) e `prova/genera_conca_luogo.py`: si lancia il primo. Fanno modelli, righe
di `pezzi.json`, scene e il luogo di prova `conca_campione`, dove sono montati tutti; poi `strumenti/verifica_modelli --correggi`. Come si montano è in
`docs/ARCHITETTURA.md` §7.5, «La conca». Aspettano il giudizio della persona.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_montagna_a` · `amb_montagna_b` · `amb_montagna_c` | 1096 · 1300 · 1036 | Parete dritta, 8 m, alta 11-14: strati inclinati e spezzati, gradoni con erba, pini e cespugli, massi al piede. Dividono la texture `amb_montagna.png`, che passa da un pezzo all'altro senza salti. |
| `amb_montagna_corta` | 506 | La stessa, 4 m. |
| `amb_montagna_angolo_dentro` · `amb_montagna_angolo_fuori` | 1560 · 562 | L'angolo della conca, 4 m per lato, arrotondato; lo sperone, un quadrato di 4 m. |
| `amb_montagna_passaggio` · `amb_montagna_porta` | 2012 · 224 | L'arco verso la città, 16 m, col vano di 6 × 4,5 m; il portone di tronchi che lo chiude, nello stesso posto. |
| `amb_crinale_a` · `amb_crinale_b` | 670 · 546 | La seconda fascia, alta 36 e 28 m, larga 36: bosco d'autunno ai piedi. Solo da vedere. Texture `amb_crinale.png`. |
| `amb_vetta_alta` · `amb_vetta_larga` | 1634 · 1680 | Le vette innevate, alte 56 e 46 m, larghe 56. Solo da vedere. Texture `amb_vetta.png`. Crinale e vette: un'unità vale 25 cm, e si istanzia la scena. |
| `amb_cascata` · `amb_cascata_stretta` · `amb_cascata_acqua` | 2066 · 924 · 618 | La parete con le tre balze, 16 m o 8, e l'acqua che ci scende con la schiuma e gli spruzzi. Si istanziano le scene `amb_cascata.tscn` e `amb_cascata_stretta.tscn`. |
| `amb_laghetto` · `amb_laghetto_riva` · `amb_laghetto_riva_sassi` · `amb_laghetto_angolo` · `amb_laghetto_punta` | 4 · 52 · 84 · 52 · 44 | Celle d'acqua bassa, al posto del terreno: fondo a −0,44 m, pelo a −0,12. Si istanzia la scena, col pelo che si muove. Texture `amb_laghetto.png` e `amb_laghetto_acqua.png`. |
| `amb_pontile` | 252 | Un pontile piano di assi, 3 × 4 m, coi pali. |
| `amb_sassi_laghetto` · `amb_canne` · `amb_ninfee` | 66 · 180 · 110 | Massi, canne con le spighe (mosse dal vento) e foglie col fiore. Si posano a quota 0, anche in acqua. |
| `amb_pino` · `amb_pino_medio` · `amb_pino_alto` | 240 · 288 · 336 | Pini snelli, alti 6, 10 e 14 m. |
| `amb_cespuglio` | 62 | Un cespuglio d'autunno alto 1,2 m. |
| `amb_fuoco_campo` | 290 | Il fuoco da campo: sassi, cenere, ceppi e braci accese. Si istanzia la scena, con tre fiamme, le scintille a cubetti e una luce che trema. |

### Gli interni nella roccia (SNZ-136)

Li scrivono `prova/genera_grotta.py` e `prova/genera_grotta_luogo.py`: si lancia il primo, poi `strumenti/verifica_modelli --correggi`. Come si montano è in
`docs/ARCHITETTURA.md` §7.5, «Gli interni nella roccia»; montati, `--luogo=grotta_campione`. La texture è `amb_montagna.png`, e il legno è in `amb_grotta_legno.png`. Si istanzia la scena, che ha
lo shader; `amb_montagna_*` e `amb_grotta_trave` non ne hanno. Aspettano il giudizio della persona.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_grotta_parete_a` · `amb_grotta_parete_b` · `amb_grotta_parete_media` · `amb_grotta_parete_corta` | 384 · 304 · 162 · 134 | Parete di una stanza, 4, 4, 2 e 1 m, alta 4 fino al soffitto: strati inclinati e chiazze entro 0,38 m. |
| `amb_grotta_angolo_dentro` · `amb_grotta_angolo_fuori` | 296 · 78 | L'angolo smussato di una stanza, e lo spigolo che sporge. |
| `amb_grotta_pavimento` · `amb_grotta_soffitto` | 2 · 410 | Una cella spianata; una lastra di 4 × 4 m, a 4 m da terra. |
| `amb_grotta_arco` | 706 | Il passaggio di 2 × 3 m con ritti, architrave e soglia di legno, in 4 m di parete. |
| `amb_grotta_fenditura` | 324 | Chiude il vano di un arco e lascia una spaccatura da cui entra la luce del giorno. |
| `amb_grotta_puntello` · `amb_grotta_trave` | 90 · 36 | Il palo con la mensola e il saettone, contro la parete; la trave di 4 m sotto il soffitto. |
| `amb_grotta_sassi` | 70 | Sassi bassi al piede di una parete: non fermano. |
| `amb_grotta_sorgente` | 808 | La sorgente calda, 6 × 4 m: scalini nella roccia, acqua di 5 × 3,4 m e vapore. Texture sue `amb_grotta_acqua.png` e `amb_grotta_vapore.png`. |
| `amb_montagna_sbocco` | 1010 | Un modulo della prima fascia, 8 m, coi vani per l'uscita e per la fenditura. |
| `amb_montagna_giunto` | 466 | Il costone che abbraccia lo spigolo di una casa, dove entra nella montagna. |
| `amb_scintille` | 192 | Le scintille del fuoco da campo: 16 cubetti, texture `amb_scintille_emissivo.png`. Non è un pezzo: sta nella scena del fuoco. |

### I temi del primo dungeon: Roccia viva e Cera (SNZ-187)

Li scrive `prova/genera_temi_dungeon.py`, poi `strumenti/verifica_modelli --correggi`. Si posano nelle gallerie della grotta (qui sopra) con le stesse
regole: un pezzo da parete ha l'origine sulla linea, la roccia a +Z e il davanti a −Z; il dietro entra nella roccia fino a 6 unità, così riempie dove la
parete arretra. Le stalagmiti e la parete incrostata sono roccia della grotta (`amb_montagna.png`, si istanzia la scena con lo shader); gli altri hanno
texture loro, coi colori «roccia viva, …» e «tema cera, …», più scuri degli hub. Luce, ciò che ferma e fin dove si vedono sono in `pezzi.json`.
La persona ha approvato la direzione dei primi otto (16/12/2026); gli altri undici sono la seconda parte, approvata anche lei; le pareti alte, le stalattiti lunghe, la colata alta e la discesa sono
quelle che chiedono le stanze di SNZ-38. Le luci sono poche e deboli, perché nelle
gallerie restino punti bui: i funghi piccoli fanno luce solo coi cappelli, e un pezzo con più fiamme ha una luce sola.

| Pezzo | Triangoli | Celle (x × z, alto) | Uso |
|---|---|---|---|
| `amb_muschio_parete` | 230 | 2 × 1, 2 m | Roccia viva. Muschio a cuscini su 2 m di parete, folto in basso, e la frangia sul pavimento. Non ferma. |
| `amb_funghi_grappolo` | 260 | 2 × 1, 0,75 m | Roccia viva. Otto funghi su un cuscino di muschio; i cappelli in `amb_funghi_grappolo_emissivo.png`, la luce azzurra (0,9, 4,5 m) in `pezzi.json`. Non ferma. |
| `amb_radici_pendenti` | 352 | 2 × 1, da 4 m a 1,6 m | Roccia viva. Tre fasci che escono dalla roccia sotto il soffitto e sei radici che pendono, l'ultima fino a 1,6 m da terra. Non ferma. |
| `amb_stalagmiti` | 110 | 1 × 1, 2,4 m | Roccia viva. Tre stalagmiti a piani; la scatola della grande è alta 1 m (una più alta farebbe un pavimento). |
| `amb_cera_colata_parete` | 272 | 2 × 1, 3,9 m | Cera. La fascia sotto il soffitto, nove lingue con la goccia, il piede e la pozza. Non ferma. |
| `amb_candele_gruppo` | 444 | 2 × 1, 1,6 m | Cera. Sei candele grandi nella loro pozza; fiamme in `amb_candele_gruppo_emissivo.png`, la luce che trema (1,4, 6 m) in `pezzi.json`. |
| `amb_cera_mucchio` | 330 | 2 × 1, 0,75 m | Cera. Cera sciolta a strati con tre mozziconi spenti e uno caduto. Non ferma. |
| `amb_grotta_parete_cera` | 884 | 4 × 1, 4 m (5 con la roccia sopra) | Cera. La roccia di `amb_grotta_parete_a` con la crosta di cera che ne segue la faccia (`amb_grotta_parete_cera.png`); ferma come lei. |
| `amb_muschio_terra` | 230 | 2,5 × 2, 0,19 m | Roccia viva. Muschio a terra: un tappeto basso con cuscini a due piani nel mezzo. Non ferma. |
| `amb_funghi_piccoli` | 168 | 1 × 0,75, 0,31 m | Roccia viva. Sei funghi piccoli su due ciuffi di muschio; i cappelli in `amb_funghi_piccoli_emissivo.png`, senza una luce in `pezzi.json`. Non ferma. |
| `amb_pozza` | 444 | 2,75 × 2,25, 0,25 m | Roccia viva. Acqua ferma (i colori «roccia viva, acqua») a un'unità da terra, chiusa da un orlo di muschio a due altezze, con cinque ciottoli. Non ferma. |
| `amb_massi` | 40 | 1,4 × 1, 1 m | Roccia viva. Tre massi della roccia della grotta, girati; il grande con la spalla arriva a 1 m. Fermano chi cammina (due scatole, al più 1 m), non la camera. |
| `amb_stalattiti` | 150 | 1,3 × 1, da 4,5 m a 2,5 m | Roccia viva. Quattro stalattiti a piani che escono dalla lastra del soffitto di 4 m; la più lunga arriva a 2,5 m da terra. Roccia della grotta. Non ferma. |
| `amb_radici_roccia` | 266 | 2 × 1,3, 2,3 m | Roccia viva. Sei radici che escono dalla parete con un nodo, piegano a terra e corrono sul pavimento, con una barba di lato. Pezzo da parete. Non ferma. |
| `amb_cera_gocce` | 268 | 1,1 × 0,85, 0,6 m | Roccia viva, piano 5. Tre gocce di cera rapprese e tre mozziconi, uno acceso: fiamma in `amb_cera_gocce_emissivo.png`, una luce che trema, debole (0,5, 3 m). Non ferma. |
| `amb_cera_colata_terra` | 306 | 3,4 × 2,4, 0,19 m | Cera. La colata sul pavimento: una pozza a lobi, gli strati rappresi a due piani e tre rivoli. Non ferma. |
| `amb_candela_grande` | 138 | 1,25 × 1, 2,1 m | Cera. Una candela sola alta 1,9 m con le colature, la gonna di cera e la pozza; la luce che trema (0,8, 4,5 m). Ferma al fusto (1 m). |
| `amb_candelabro_cera` | 404 | 1,3 × 1,1, 2,1 m | Cera. Un candelabro tutto di cera: il fusto di candele fuse, due bracci in croce con una candela per capo e una in cima; tre fiamme, una luce che trema (1, 5 m). Ferma al fusto (1 m). |
| `amb_grotta_parete_nicchie` | 724 | 4 × 1, 4 m (5 con la roccia sopra) | Cera. La roccia di `amb_grotta_parete_b` con due nicchie fonde 6 unità, a 1 e 1,5 m: candele (tre fiamme), il velo di cera e le colate dal bordo (`amb_grotta_parete_nicchie.png`); una luce che trema (0,7, 4 m) nella prima. Ferma come le pareti. |
| `amb_grotta_parete_alta_a` · `_b` · `_media` · `_corta` | 442 · 338 · 188 · 122 | 4 · 4 · 2 · 1 × 1, 7 m | Le pareti della grotta per le stanze di 6 m (SNZ-38): la stessa roccia di `amb_grotta_parete_*`, stirata fino alla cima della lastra del soffitto posata a 2 m; sopra i 5,5 m la faccia esce di 2 unità. Fermano fino a 7 m. |
| `amb_grotta_angolo_dentro_alto` · `amb_grotta_angolo_fuori_alto` | 308 · 78 | 7 m | Gli angoli della grotta alti 7 m, con lo stesso profilo delle pareti alte dove si toccano. |
| `amb_grotta_arco_alto` | 944 | 4 × 1, 7 m | L'arco della grotta (vano di 2 × 3 m, le travi) con la roccia sopra fino a 7 m. |
| `amb_grotta_parete_arena_a` · `_b` · `_media` · `_corta` | 512 · 388 · 192 · 144 | 4 · 4 · 2 · 1 × 1, 11 m | Le pareti dell'arena di 10 m, fino alla cima della lastra posata a 6 m. Fermano fino a 11 m. |
| `amb_grotta_angolo_dentro_arena` · `amb_grotta_angolo_fuori_arena` · `amb_grotta_arco_arena` | 334 · 78 · 1198 | 11 m | Angoli e arco dell'arena. |
| `amb_grotta_parete_cera_alta` · `amb_grotta_parete_nicchie_alta` | 1142 · 756 | 4 × 1, 7 m | Cera. Le pareti incrostata e con le nicchie, alte 7 m: la crosta arriva sotto il soffitto di 6 m, le nicchie restano a 1 e 1,5 m. |
| `amb_stalattiti_lunghe` | 180 | 1,5 × 1, da 6,5 m a 2,9 m | Roccia viva. Le stalattiti per il soffitto di 6 m (escono dalla lastra posata a 2 m); la più lunga arriva a 2,9 m da terra. Non ferma. |
| `amb_cera_colata_parete_alta` | 272 | 2 × 1, 5,9 m | Cera. La colata a parete per il soffitto di 6 m: la fascia sotto il soffitto e lingue più lunghe. Non ferma. |
| `amb_grotta_discesa` | 148 | 4 × 4, giù 4 m | La discesa al piano dopo, al posto del pavimento sul marcatore `portale`: un pozzo largo 2 m con dieci gradini che scendono di 2,5 m verso +Z, fino a un ripiano sotto un architrave di roccia, dove è buio. La rampa (`ramp`) e le scatole del pozzo in `pezzi.json`. |

### La sala del trono del Re dei Lumi (SNZ-354)

Li scrive `prova/genera_trono_cera.py` (con gli attrezzi e i colori di `prova/genera_temi_dungeon.py`), poi `strumenti/verifica_modelli --correggi`. Sono i
pezzi della sala di SNZ-353 (`cr_trono_dei_lumi`), nei colori «tema cera, …», con le fiamme coi toni «dungeon, fiamma» e la grata coi toni «ferro»:
nessun colore nuovo. Il trono si posa come la sedia, girato di 180° con la schiena contro la roccia; la grata nello stesso posto e con gli stessi gradi
di `grotta_arco_arena`; le colate dal soffitto hanno l'origine sul fondo della lastra (nella sala di 10 m si posano a y 10). Luce, ciò che ferma e fin
dove si vedono sono in `pezzi.json`; il trono non ha una luce sua, perché la sala ha già le sue nel gruppo del Buio.

| Pezzo | Triangoli | Celle (x × z, alto) | Uso |
|---|---|---|---|
| `amb_trono_cera` | 756 | 2,9 × 2,3 con la pozza, 3,4 m | Il trono di cera: la pedana a strati nella pozza, il sedile coi braccioli, lo schienale alto fra due pilastri, la corona a tre punte e il lume (un disco di cera con la fiamma) nel mezzo dello schienale; cinque candele accese (sui pomi, sui pilastri, in cima alla corona) e colate da ogni bordo. Fiamme in `amb_trono_cera_emissivo.png`. Ferma fino a 1 m, 2 × 1,7 m. |
| `amb_cancello_arena` | 430 | 2,1 × 0,3, 3,1 m | La grata chiusa dell'arco dell'arena: otto sbarre di ferro con la punta e due traverse con la cera colata. Sbarra il vano di 2 × 3 m, dentro la roccia dell'arco (da 0,375 a 0,5 m dietro la linea). Ferma; la camera no. |
| `amb_cancello_arena_aperto` | 176 | 1,9 × 0,1, da 3,25 a 2,75 m | La stessa grata sollevata nella roccia: si vedono solo le punte sotto l'architrave, a 2,75 m da terra. Non ferma. |
| `amb_cera_stalattiti_corte` · `amb_cera_stalattiti` · `amb_cera_stalattiti_lunghe` | 124 · 202 · 290 | 1,2 × 0,7 · 1,5 × 1,2 · 1,9 × 1,6 | Colate di cera che pendono dal soffitto, a piani che si stringono con la goccia in fondo: tre, quattro e cinque colate, la più lunga a 1,3 · 2,8 · 5 m sotto il soffitto; in cima entrano mezzo metro nella lastra. Non fermano. |

### Le zone selvagge di Roccia viva (SNZ-242)

Li scrive `prova/genera_temi_selvaggi.py` (con gli attrezzi e i colori di `prova/genera_temi_dungeon.py`), poi `strumenti/verifica_modelli --correggi`.
Stesse regole dei pezzi di SNZ-187: un pezzo da parete ha l'origine sulla linea, la roccia a +Z e il davanti a −Z. Frane e cunicoli sono roccia della
grotta (`amb_montagna.png`, si istanzia la scena con lo shader); gli altri hanno texture loro, coi colori «roccia viva, tela / uova / terra smossa /
guscio». **Le ragnatele** sono veli spessi un'unità (il lettore non vuole cubi piatti) di cui si disegnano solo le due facce larghe, con una texture
RGBA a ritaglio: alfa 0 o 255, mai semitrasparenza vera; dove la tela è fitta, i fili sono a retino, un texel sì e uno no. Quelle d'angolo e di
soffitto sono disegnate per il soffitto di 6 m delle stanze di Roccia viva: per uno più basso si abbassa la y della copia. **Il cunicolo**: in piedi il
personaggio è alto 1,8 m, accovacciato 1,45 e largo 0,8; le scatole lasciano libero 1,5 m di larghezza e 1,625 m d'altezza, e la roccia che si vede
sta tutta fuori dalle scatole (soffitto mosso fra 1,625 e 1,875 m, fianchi fra 0,75 e 1 m dall'asse). Alle bocche il profilo è sempre lo stesso: i
pezzi si accostano bocca a bocca, e una bocca si apre in una parete come un arco.

| Pezzo | Triangoli | Celle (x × z, alto) | Uso |
|---|---|---|---|
| `amb_ragnatela_parete` | 8 | 2 × 0,1, da 1 a 3 m | Una tela tonda con gli strappi e i fili legati alla roccia, e un ciuffo di tela fitta più in basso. Nell'unità davanti alla linea. Non ferma. |
| `amb_ragnatela_angolo` | 28 | 1,5 × 1,5, da 6 m a 4,4 m | Nell'angolo dentro (l'origine dove le linee si incontrano, la roccia a +X e +Z, come `amb_grotta_angolo_dentro`): una falda stesa sotto la lastra, a gradini in pianta, un velo di traverso da parete a parete che pende in mezzo e uno piccolo più giù. Non ferma. |
| `amb_ragnatela_soffitto` | 120 | 2,5 × 2, da 6 m a 5,2 m | Tre falde stese a gradini che pendono nel mezzo, cinque fili corti e due prede avvolte. Non ferma. |
| `amb_ragnatela_tesa` | 4 | 2,25 × 0,1, da 1,25 a 2,9 m | Tesa fra due pareti, attraverso un passaggio di 2 m (il vano di un arco): tonda nel mezzo, legata ai lati e in alto, entra due unità nella roccia. Si passa attraverso. |
| `amb_nido_ragno` | 378 | 2,5 × 1,3, 2,75 m | Contro la parete: un tappeto di tela fitta, nove sacche di uova avvolte (due appese alla roccia), due falde di tela fitta di sbieco dal pavimento alla parete. Ferma il mucchio delle sacche (0,9 m). I punti di nascita sono marcatori del livello. |
| `amb_nido_larva` | 1196 | 3,4 × 2,9, 0,6 m | Una buca scura (il fondo, il pavimento non si scava) con la terra smossa attorno, l'orlo fino a 30 cm, zolle girate, cinque gusci rotti e uno grande aperto sull'orlo. Non ferma. |
| `amb_radici_terra` | 354 | 2,3 × 2,2, 0,2 m | Radici sul pavimento: quattro grosse che si torcono e si assottigliano, coi rami sottili e un tratto staccato da terra. Non fermano. |
| `amb_frana_piccola` | 100 | 1,5 × 1, 0,55 m | Dieci massi girati della roccia della grotta. Fermano i due grandi (al più 0,5 m); i sassi si attraversano. |
| `amb_frana_media` | 516 | 3,2 × 2,5, 1,2 m | Un mucchio di roccia a gradini e otto massi mezzi sepolti al piede. Ferma fino a 1 m dove il mucchio è alto. |
| `amb_frana_grande` | 758 | 3,5 × 3,25, 3,2 m | Contro la parete: la roccia crollata sale fino a 3,2 m sulla linea, coi massi grandi sul pendio e i sassi al piede. Dove il mucchio passa 1,6 m ferma come una parete (fino a 7 m), più in basso fino a 1 m. |
| `amb_cunicolo_dritto` | 1786 | 4 × 4, 7 m | Un blocco di roccia alto fino alla cima della lastra delle stanze di 6 m, forato da −Z a +Z da un cunicolo largo 1,5 m e alto 1,625 m: si passa solo accovacciati. Ferma i fianchi, il soffitto e il resto del blocco. |
| `amb_cunicolo_curva` | 1670 | 4 × 4, 7 m | Lo stesso blocco col cunicolo in curva da +Z (sud) a +X (est), attorno all'angolo (2, 2) m; le scatole dei fianchi seguono la curva a passi di 12,5 cm. |

I render per la persona sono in `mockups/proposte/snz-242/pezzi/` (i due `_tagliato` mostrano il cunicolo con la roccia tolta sopra 1,25 m).

### Il manichino d'allenamento (SNZ-133)

Lo disegna `prova/genera_manichino.py`, animazioni comprese; con `--misure` ne controlla ingombri, distanze e angoli senza scrivere.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_manichino_allenamento` | 648 | Bersaglio da colpire: ceppo, palo, paglia legata, testa di sacco e un tondo dipinto sul petto. Guarda −Z, alto 1,84 m; la base sta in 0,51 m di raggio, la traversa esce fino a 0,63. Non è un arredo fermo: ha tre ossa, `base`, `sway` (perno all'uscita del palo, a 5 unità da terra) e `dummy_head`, e un `AnimationPlayer` con `idle` (4 s, ciclo) e `hit_front`, `hit_back`, `hit_left`, `hit_right` (0,533 s, una volta). Il nome dice da che parte arriva il colpo: la sinistra è la sua, −X. Non è `amb_manichino`, il sostegno delle armature. In un luogo si mette col pezzo `manichino_allenamento`, la scena `scenes/visual/amb_manichino_allenamento.tscn` con la paglia di `straw_bits.tscn` (SNZ-134); in gioco l'`idle` va solo se è sullo schermo, entro 20 m. |

### Arredi ed edifici in cui si entra (SNZ-109)

Li disegnano `prova/genera_arredi.py` e, quelli dei mestieri, `prova/genera_mestieri.py`; quelli della cucina `prova/genera_cucina.py`. Un edificio non è un modello: è un file di
`gioco/livelli/edifici/`, con celle e arredi, scritto da `prova/genera_campioni.py`. Un arredo contro un muro ha il muro a +Z e il davanti a −Z.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_tavolo` · `amb_panca` | 72 · 48 | Due celle di lunghezza, verso +X. |
| `amb_sedia` · `amb_sgabello` · `amb_comodino` | 108 · 60 · 96 | Una cella; lo schienale e il dietro a +Z. |
| `amb_scaffale` · `amb_armadio` | 300 · 84 | Due celle, alti 2,4 m, pieno il primo: contro il muro. |
| `amb_bancone` | 48 | Una cella di bancone, che si affianca; il cliente sta a −Z. |
| `amb_tappeto_rosso` · `amb_tappeto_blu` · `amb_pelle` | 36 · 36 · 72 | A terra, alti un voxel: tre celle per due, e una pelliccia. |
| `amb_arazzo` · `amb_quadro` | 60 · 24 | Da appendere: l'altezza la dà chi li posa. |
| `amb_lampada_tavolo` · `amb_lampada_soffitto` · `amb_candela` | 108 · 240 · 36 | Vetri e fiamme emissivi; la luce va in `socket_luce`. Quella da soffitto ha la catena che finisce 2 m sopra la sua origine. |
| `amb_camino` | 132 | Tre celle, con la cappa fino a 5 m. Si istanzia `scenes/visual/amb_camino.tscn`, col fuoco delle torce e la luce con l'ombra. |
| `amb_tazza` · `amb_libri` · `amb_pane` | 36 · 60 · 72 | Da posare sui mobili, senza collisione. |
| `amb_sacchi` · `amb_secchio` · `amb_legna` | 108 · 72 · 108 | A terra; la legna contro il muro. |
| `amb_incudine` · `amb_mola` · `amb_vasca` | 96 · 144 · 144 | Il lavoro del fabbro: incudine sul ceppo, mola a pedale, vasca della tempra (due celle). |
| `amb_rastrelliera` · `amb_botte_lance` · `amb_manichino` | 228 · 120 · 168 | Armi e armature in mostra; la rastrelliera è larga due celle. |
| `amb_scudo` · `amb_attrezzi` | 108 · 132 | Da appendere: lo scudo con due spade, la tavola degli attrezzi (due celle). |
| `amb_lingotti` · `amb_elmo` · `amb_spada` | 72 · 48 · 48 | Da posare sul banco, senza collisione. |
| `amb_minerale_ferro` · `amb_pozione_cura` · `amb_armatura_cuoio` · `amb_moneta` | 84 · 72 · 132 · 144 | Gli oggetti dell'inventario senza un'arma da cui nascere (SNZ-200, li scrive `prova/genera_oggetti.py`): ne fanno le icone `iron_ore`, `healing_potion`, `leather_armor` e `coin`. Il sasso di roccia scura con le vene azzurre del nodo e la ruggine; la boccetta col liquido rosso, il collo di vetro e il tappo di sughero; il corpetto di cuoio con spallacci, cintura e falda sul palo di un manichino basso; una pila di tre monete d'oro e una ritta davanti. Il davanti guarda −Z. |
| `amb_chiodo_arrugginito` · `amb_frammento_osso` · `amb_bottiglia_incrinata` · `amb_corda_sfilacciata` · `amb_pane_ammuffito` · `amb_coccio` · `amb_straccio` · `amb_bottone` · `amb_coda_ratto` · `amb_mozzicone` · `amb_rotolo_cuoio` · `amb_sigillo_cera` · `amb_olio_lanterna` · `amb_rocchetto_seta` · `amb_lingotto_ferro` · `amb_statuetta_bronzo` · `amb_sacchetto_spezie` · `amb_mappa_antica` · `amb_cucchiaio_argento` · `amb_scheggia_cristallo` · `amb_anello_argento` · `amb_ciondolo_ambra` · `amb_idolo_giada` · `amb_calice_oro` · `amb_zaffiro` · `amb_rubino` · `amb_lingotto_oro` · `amb_corona_antica` · `amb_pugnale_ferro` · `amb_mazza_legno` · `amb_cuffia_imbottita` · `amb_guanti_stoffa` · `amb_brocchiero_legno` · `amb_amuleto_osso` | 36 · 60 · 48 · 144 · 24 · 72 · 84 · 60 · 72 · 120 · 60 · 84 · 72 · 144 · 24 · 96 · 60 · 24 · 72 · 60 · 72 · 144 · 72 · 204 · 156 · 228 · 24 · 144 · 60 · 120 · 72 · 84 · 168 · 180 | Gli oggetti di bottino di SNZ-390 (SNZ-391, li scrive `prova/genera_bottino.py`): il ciarpame (chiodo, osso, bottiglia incrinata, corda, pane ammuffito, coccio, straccio, bottone, coda di ratto, mozzicone), la merce di scambio (rotolo di cuoio, sigillo di ceralacca, orcio d'olio, rocchetto di seta, lingotto di ferro, statuetta di bronzo, sacchetto di spezie, mappa, cucchiaio d'argento, scheggia di cristallo), i preziosi (anello, ciondolo d'ambra, idolo di giada, calice, zaffiro, rubino, lingotto d'oro, corona) e le armi e armature comuni (pugnale, mazza, cuffia, guanto, brocchiero, amuleto d'osso). Piccoli, posati a terra, per le icone; il davanti guarda −Z. |
| `amb_tetto_ardesia` · `amb_tetto_ardesia_colmo` · `amb_tetto_verde` · `amb_tetto_verde_colmo` | 48 · 24 · 48 · 24 | Falda bassa, una cella per due, sottile, con le assi a vista da sotto: sale di 1 m in 2 m verso +Z; e la fila in cima. |
| `amb_tetto_bruno` · `amb_tetto_bruno_colmo` | 48 · 24 | La stessa falda in scandole annerite dal fumo: la Fucina. |
| `amb_tetto_rosso` · `amb_tetto_viola` · `amb_tetto_viola_colmo` | 48 · 48 · 24 | Falda ripida, a 45°: una cella per due, sale di 2 m in 2 m verso +Z, piena ai lati, quindi senza timpano. La rossa ha in cima `amb_tetto_colmo`. |
| `amb_vetrata` · `amb_vetrata_vetro` | 24 · 4 | Una cella di vetrata, da accostare in ogni verso, l'esterno a −Z: un montante e una traversa di un voxel, e il vetro, da posare insieme. |
| `amb_timpano_legno` · `amb_capriata` | 36 · 144 | Chiude fra il muro e la falda, negli stessi posti della falda; la capriata è lunga 12 m, con l'origine a metà sull'orlo del muro e la catena rialzata di 1,6 m (`CATENA`): sotto ci passa la camera. |
| `amb_mezza_capriata` | 60 | La metà verso −X, per una falda sola che finisce contro il muro sotto il colmo. |
| `amb_finestra` · `amb_finestra_alta` | 84 · 96 | Apertura vera, due celle per due di muro, l'esterno a −Z. Posata a 1 m dal pavimento il vano va da 1 a 2,1 m; in quella alta comincia mezzo metro più su, per un piano a quota e mezzo. |
| `amb_finestra_vetro` | 4 | Il vetro, da posare con ogni finestra (0,5 m più su in quella alta) col materiale `materiali/vetro.tres`. La collisione è quella del muro, senza buco. |
| `amb_soppalco` · `amb_ringhiera` | 24 · 60 | Solaio spesso 6 voxel, si cammina sulla faccia di sopra; una cella di ringhiera alta 1 m, lungo X. |
| `amb_colonna` | 60 | Regge l'orlo del soppalco: alta 4,125 m, zoccolo di pietra e due saette, con la mensola lungo X. |
| `amb_scala` | 432 | La scala di un soppalco: larga 2 m, 18 gradini, 4,5 m in su e 5,6 in avanti, verso −Z, col corrimano a +X. L'origine è nella cella in cima, quella con x minore. La collisione è la rampa di `pezzi.json`; il corrimano la ha in `scala_parapetto`, che non si vede e si posa con lei. |
| `amb_letto_grande` · `amb_specchio` | 168 · 84 | La camera: letto largo 1,6 m con la testata a −Z; specchio in piedi col dietro a +Z. |
| `amb_camino_canna` · `amb_catena` | 12 · 72 | La cappa di `amb_camino` che sale, a passi di 1,375 m; 1,1 m di catena per le lampade. |
| `amb_comignolo` | 84 | La canna sopra il tetto, alta 2 m; sotto si continua con `amb_muro_pietra_chiara`. |
| `amb_pilastro_legno` · `amb_trave` | 12 · 12 | Una cella di palo e una di trave a vista, in alto nella cella, lungo X. |
| `amb_speziale` · `amb_semenzaio` · `amb_tenda` | 240 · 240 · 108 | L'erborista: il mobile a cassettini coi barattoli, il banco dei germogli, la tenda tirata da un lato (bastone a 3,3 m, sopra la camera). Due celle ciascuno. |
| `amb_tramezzo` | 72 | Una cella di parete di assi sottile, alta 4 m, sul mezzo della cella, lungo X: divide le stanze. |
| `amb_serra_volta` · `amb_serra_volta_vetro` | 192 · 32 | Una campata della volta di una serra, larga 3,5 m: telaio e vetri, da posare insieme. È un quarto di volta, da un muretto alto 1 m (l'esterno a −Z) fin contro un muro a 6,5 m, dove arriva a 6,25 m; la forma è in `quota()` di `prova/genera_mestieri.py`, coi listelli di un voxel. La collisione sta in `serra_corpo`, che non si vede e si posa una volta sola, a metà di 14 m. |
| `amb_serra_arco` · `amb_serra_testa` · `amb_serra_testa_vetro` | 96 · 84 · 84 | L'arco che regge la volta, fra due campate e ai capi; la vetrata che la chiude sul davanti e sul retro, sotto il suo arco, col telaio a parte. |
| `amb_pergola` | 120 | Una cella di pergolato col fogliame, da posare a 3 m da terra o più, su travi e pilastri. |
| `amb_pianta_vaso` · `amb_pianta_alta` · `amb_cesto` | 108 · 120 · 96 | Il cespo fiorito, l'alberello da serra alto 2,4 m, il cesto delle erbe. |
| `amb_mazzi_erbe` · `amb_fioriera` · `amb_edera` | 180 · 180 · 168 | Da appendere: i mazzi a seccare (due celle), la cassetta di fiori sotto una finestra di fuori (due celle), il rampicante su una cella di muro alta due. |
| `amb_mortaio` · `amb_bilancia` · `amb_ampolle` | 60 · 96 · 120 | Da posare sui banchi, senza collisione; le ampolle sono accese. |
| `amb_forgia` · `amb_forgia_canna` | 204 · 24 | La Fucina: focolare di tre celle per due, le braci a 1 m, la cappa fino a 5 m; la canna la continua in su per 2,25 m. Si istanzia `scenes/visual/amb_forgia.tscn`, col fuoco e la luce. |
| `amb_camino_grande` | 120 | Il camino della Fucina, due celle per due, alto 4,5 m: si infila nel colmo, sopra la forgia. |
| `amb_mantice` · `amb_banco_lavoro` · `amb_scaffale_lingotti` | 156 · 204 · 360 | Il mantice col becco a +X, il banco con la morsa, lo scaffale di lingotti e minerale: due celle ciascuno. |
| `amb_carrello` · `amb_carbone` · `amb_crogiolo` · `amb_branda` | 180 · 120 · 96 · 120 | Il carrello del minerale, la cassa del carbone, il metallo fuso acceso, il giaciglio di chi guarda il fuoco. |
| `amb_alambicco` · `amb_calderone` | 132 · 144 | Il Laboratorio: fornello, rame e boccia accesa (due celle); il paiolo verde acceso sulle braci, col mestolo appoggiato. Niente locator (SNZ-378): la luce verde è il pezzo `luce_verde`, e così il calderone resta una mesh sola, di cui il lavoro a mano prende la copia e nasconde brodo, bolle e mestolo. |
| `amb_scaffale_pozioni` · `amb_libreria` · `amb_banco_alchimia` | 624 · 204 · 48 | Bocce accese in fila, i libri, il piano di pietra coi cassettini: due celle ciascuno. |
| `amb_leggio` · `amb_astrolabio` | 72 · 324 | Il libro aperto, chi legge sta a −Z; la sfera armillare d'ottone alta 1,4 m. |
| `amb_banderuola` · `amb_carta_stelle` · `amb_tappeto_viola` | 120 · 36 · 36 | Il Laboratorio: la luna d'ottone sul colmo, la carta del cielo da appendere (due celle), il tappeto. |
| `amb_credenza` · `amb_attaccapanni` | 228 · 132 | La casa: la credenza coi piatti (due celle); i pioli col mantello, da appendere. |
| `amb_tavola_apparecchiata` · `amb_pentole` | 240 · 120 | Tovaglia, quattro posti e zuppiera, sopra `amb_tavolo`; la stecca con padelle e paiolo, da appendere (due celle). |
| `amb_stufa` | 384 | La cucina (SNZ-138): stufa in muratura di cotto, due celle, profonda 7/8 m al piano e 1 m col canovaccio (il davanti a −Z). Il fuoco acceso dietro la grata nella prima cella, il forno nella seconda, la sbarra d'ottone col canovaccio; il piano di pietra a 0,94 m con la piastra di ghisa (14 × 10 voxel); la nicchia di maiolica bianca e blu fra due spalle; la mensola a 2,06 m e la cappa d'intonaco annerita sull'orlo, con la canna fino a 4 m. Ferma fino a 1 m e, contro il muro, la nicchia e la cappa fino a 4 m: nessuna scatola riempie la cella in pianta, così la cella resta aria della stanza per il controllo dei luoghi. La luce del fuoco è in `pezzi.json`, in `socket_luce`. |
| `amb_lavello` · `amb_paiolo` | 312 · 228 | Il lavello, due celle: conca di pietra con l'orlo a 1,125 m e la pompa verde (alta 1,94 m) nella prima, la tendina a quadretti sotto; nella seconda il piano di legno a 0,94 m con lo scolapiatti, l'anta sotto. Profondo 7/8 m, ferma fino a 1,125 m. Il paiolo di rame col manico ad arco e la minestra, largo 11/16 m e alto 7/8, da posare sulla piastra della stufa (y = 1 m dalla sua base), senza collisione. |
| `amb_mensola_stoviglie` · `amb_tagliere` | 324 · 168 | Da appendere, due celle, profonda 7/16 m: due assi fra i fianchi, i piatti in piedi sopra, scodelle, brocca e barattoli sotto, tre tazze ai ganci; dal fondo (y = 0) alla cima 1,31 m. Il tagliere col coltello, le carote, il cavolo e la cipolla, 15 × 8 voxel, alto 1/4 m, da posare sul banco. Tutti e due senza collisione. |
| `amb_insegna_fabbro` · `amb_insegna_erborista` | 108 · 132 | Appese a un braccio, l'incudine e il mortaio con le foglie disegnati sui due lati; il muro sta a +Z. |
| `amb_insegna_fucina` · `amb_insegna_laboratorio` · `amb_insegna_casa` | 144 · 132 · 180 | Come le altre due: il martello sul fuoco, la boccia viola, la casetta col cuore. |

**Ciò che si muove** (SNZ-6). Shader in `gioco/asset/materiali/`, scene in `gioco/scenes/visual/`:

| File | Che cosa muove |
|---|---|
| `vento.tres` | Il vento, uno solo: direzione e ritmo. Lo includono gli shader di erba, chiome e foglie. |
| `stelo_vento.tres` (`erba_vento.tres` è il materiale dell'erba), in `amb_erba_alta` e `amb_fiore_*` | Erba alta e fiori. |
| `chioma_vento.tres`, nelle tre scene `amb_albero_*` | Le chiome; il tronco resta fermo. |
| `fiamma.tres`, in `amb_torcia`, `amb_torcia_palo` e `amb_fuoco` | La fiamma a scatti: il ritmo è `SCATTI`, lì dentro; dopo averlo cambiato si rilancia `prova/genera_campioni.py`, che dà lo stesso passo alla luce, e si cambia `FlickeringLight.Pace`. Il parametro `vigore` lo dà la luce. |
| `scintille.tscn`, dentro torce e `amb_fuoco` | 7 cubetti che salgono: particelle. |
| `scintille.tres`, in `amb_scintille`, dentro `amb_fuoco_campo` | 16 cubetti del modello che salgono a scatti (SNZ-136), coi colori pieni: niente particelle, non possono vedersi neri. Le fiamme sono `amb_fiamma.tscn`, `amb_fuoco` senza particelle. |
| `roccia_interna.tres`, sugli `amb_grotta_*` di roccia | Non si muove: posa la texture della montagna dal posto nel mondo, così fra i pezzi non ci sono giunte. `sopra` e `sotto` schiariscono il pavimento e scuriscono il soffitto. |
| `acqua_calda.tres`, in `amb_grotta_sorgente` | Come `acqua_laghetto.tres`, più lenta e con le bolle. |
| `vapore.tres`, in `amb_grotta_sorgente` | 32 cubi appena visibili che salgono e svaniscono, mossi dai vertici. `denso` è quanto si vede, `alto` fin dove sale. |
| `cascata.tres`, in `amb_cascata_acqua` | L'acqua che cade (SNZ-136): la texture scorre a scatti, a fasce, ognuna col suo passo. Opaca. |
| `schiuma.tres`, in `amb_cascata_acqua` | La schiuma sobbalza a cubi interi, a scatti; 32 spruzzi saltano e ricadono. Solo vertici, niente particelle: nel gioco si vedevano nere. Resta chiara anche in ombra. |
| `vetta.tres`, su crinale e vette | Le disegna quattro volte più grandi, dietro a ogni altra cosa e con la loro foschia: il taglio della camera e la nebbia del luogo non le toccano. |
| `acqua_laghetto.tres`, sulle cinque celle `amb_laghetto*` | Il pelo del laghetto: quadretti che cambiano tono piano, senza giunture fra le celle. `velo` è quanto copre il fondo. È la sola trasparenza. |
| `cielo.tres`, il cielo di `test_play.tscn` e di `ambienti/autunno.tscn` (SNZ-271) | Shader di cielo: colore in alto, all'orizzonte e sotto, nuvole dipinte che scorrono col vento, stelle e disco del sole o della luna. I colori dell'ora e le nuvole li dà `World/DayLight` da `dati/luce.json`. |
| `sword_trail.tscn` e `sword_shards.tscn`, in `strike_effects.tscn` | La scia della lama e le schegge di un colpo di spada andato a segno: li muove `World/CubeSwarm`, i valori sono nelle scene. |
| `foot_dust.tscn`, `wind_trails.tscn` e `dash_wind.tscn`, in `run_effects.tscn` | La polvere dai piedi, le scie d'aria di chi corre (SNZ-111) e il vento di chi scatta (SNZ-113): li muove `World/CubeSwarm`, i valori sono nelle scene. |
| `cubetti_mossa.tres`, sulle copie di `gioco/asset/effetti/cubetto.tres` | Gli effetti del Re dei Lumi («Gli effetti a cubetti», sopra): i cubetti di una mossa, all'istante che dà l'animazione. |
| `vortice.tres`, in `amb_portale` | Il velo a spirale del portale, a scatti, e le rune che pulsano. |
| `vetro.tres`, su `amb_finestra_vetro` e `amb_vetrata_vetro` | Non si muove: entro 6 m dalla camera (`da`) il vetro non si vede, da 11 m in su (`a`) da fuori è scuro e appena caldo: quanto, lo dice `spento`. Scarta i pixel a retino, senza trasparenza. |
| `vetro_serra.tres`, su `amb_serra_volta_vetro` e `amb_serra_testa_vetro` | Non si muove e non cambia con la distanza: si vede sempre dentro, con un velo chiaro e continuo, senza strisce né puntini. `riflesso` è il colore, `velo` e `taglio` quanto se ne vede, di fronte e di taglio. Il velo si somma a ciò che sta dietro: le lastre non hanno un ordine da sbagliare. |
| `foglia_cade.tres`, sulle copie di `amb_foglia` | Foglie che cadono dalle chiome e restano un momento a terra: 48 in Alta, 36 in Media, nessuna in Bassa. |
| `acqua_laghetto.tres`, anche sul pelo di `amb_fontana` (SNZ-157) | Lo stesso del laghetto, dato dalla scena `amb_fontana.tscn` alla seconda texture del modello, `amb_fontana_acqua.png`. |
| `babilonia_piante.tres`, `babilonia_palme.tres` e `babilonia_acqua.tres` (SNZ-357) | Materiali già pronti sulle texture della città babilonese: `stelo_vento.tres` per il verde basso (alto 1 m, ampiezza 0,1) e per le palme (6 m, 0,3), `cascata.tres` per ruscello e cascata. Le scene `amb_bab_*` li dividono: le piante si disegnano col materiale stesso. |

## Caratteri (`gioco/asset/font/`, SNZ-194, SNZ-75)

Da Google Fonts, licenza SIL OFL 1.1 (il testo accanto a ogni carattere, `OFL.txt`), scaricati col permesso della persona del
16/12/2026. Li usa il tema «Forgia» del gioco (`gioco/scenes/ui/forgia/tema.tres`, SNZ-75).

| File | Uso |
|---|---|
| `cinzel/Cinzel.ttf` (variabile, peso) | titoli e intestazioni |
| `alegreya_sans/AlegreyaSans-Regular.ttf`, `AlegreyaSans-Bold.ttf` | testo, tasti, HUD |
| `jetbrains_mono/JetBrainsMono.ttf` (variabile, peso) | il codice d'invito |
| `pixelify_sans/PixelifySans.ttf` (variabile, peso) | per ora nessuno (era di «Blocco», SNZ-194) |

## Icone degli oggetti (`gioco/asset/icone/`)

Generate, non si ritoccano a mano: le scrive `strumenti/icone` (SNZ-199, `docs/ARCHITETTURA.md` §7.4, «Le icone degli oggetti») dal
modello che ogni voce di `gioco/dati/oggetti.json` nomina in `model`, di tre quarti, con la stessa luce, fondo trasparente e contorno
scuro, 64 px per cella. Si rilancia dopo un modello o un oggetto cambiato, poi `strumenti/import` (le `.import` si versionano);
`test-core` dice quale icona non è più quella del suo modello. Le mostra la schermata dell'inventario. Il foglio con tutte, per
guardarle, va in `build/da-guardare/icone/foglio.png`.

| File | Oggetto | Da |
|---|---|---|
| `iron_ore.png` | Minerale di ferro, 1 × 1 | `amb_minerale_ferro.bbmodel` |
| `healing_potion.png` | Pozione di cura, 1 × 1 | `amb_pozione_cura.bbmodel` |
| `iron_sword.png` | Spada di ferro, 1 × 1 | `mod_spada_ferro.bbmodel` |
| `short_bow.png` | Arco corto, 1 × 1 | `mod_arco_corto.bbmodel` (il legno, senza la corda) |
| `leather_armor.png` | Armatura di cuoio, 1 × 1 | `amb_armatura_cuoio.bbmodel` |
| `coin.png` | Moneta, 1 × 1 | `amb_moneta.bbmodel` |
| `rusty_nail.png` | `rusty_nail`, 1 × 1 | `amb_chiodo_arrugginito.bbmodel` |
| `bone_fragment.png` | `bone_fragment`, 1 × 1 | `amb_frammento_osso.bbmodel` |
| `cracked_bottle.png` | `cracked_bottle`, 1 × 1 | `amb_bottiglia_incrinata.bbmodel` |
| `frayed_rope.png` | `frayed_rope`, 1 × 1 | `amb_corda_sfilacciata.bbmodel` |
| `moldy_bread.png` | `moldy_bread`, 1 × 1 | `amb_pane_ammuffito.bbmodel` |
| `chipped_pottery.png` | `chipped_pottery`, 1 × 1 | `amb_coccio.bbmodel` |
| `tattered_cloth.png` | `tattered_cloth`, 1 × 1 | `amb_straccio.bbmodel` |
| `dull_button.png` | `dull_button`, 1 × 1 | `amb_bottone.bbmodel` |
| `rat_tail.png` | `rat_tail`, 1 × 1 | `amb_coda_ratto.bbmodel` |
| `stub_candle.png` | `stub_candle`, 1 × 1 | `amb_mozzicone.bbmodel` |
| `leather_roll.png` | `leather_roll`, 1 × 1 | `amb_rotolo_cuoio.bbmodel` |
| `wax_seal.png` | `wax_seal`, 1 × 1 | `amb_sigillo_cera.bbmodel` |
| `lantern_oil.png` | `lantern_oil`, 1 × 1 | `amb_olio_lanterna.bbmodel` |
| `silk_spool.png` | `silk_spool`, 1 × 1 | `amb_rocchetto_seta.bbmodel` |
| `iron_ingot.png` | `iron_ingot`, 1 × 1 | `amb_lingotto_ferro.bbmodel` |
| `bronze_figurine.png` | `bronze_figurine`, 1 × 1 | `amb_statuetta_bronzo.bbmodel` |
| `spice_pouch.png` | `spice_pouch`, 1 × 1 | `amb_sacchetto_spezie.bbmodel` |
| `old_map.png` | `old_map`, 1 × 1 | `amb_mappa_antica.bbmodel` |
| `silver_spoon.png` | `silver_spoon`, 1 × 1 | `amb_cucchiaio_argento.bbmodel` |
| `crystal_shard.png` | `crystal_shard`, 1 × 1 | `amb_scheggia_cristallo.bbmodel` |
| `silver_ring.png` | `silver_ring`, 1 × 1 | `amb_anello_argento.bbmodel` |
| `amber_pendant.png` | `amber_pendant`, 1 × 1 | `amb_ciondolo_ambra.bbmodel` |
| `jade_idol.png` | `jade_idol`, 1 × 1 | `amb_idolo_giada.bbmodel` |
| `golden_goblet.png` | `golden_goblet`, 1 × 1 | `amb_calice_oro.bbmodel` |
| `sapphire.png` | `sapphire`, 1 × 1 | `amb_zaffiro.bbmodel` |
| `ruby.png` | `ruby`, 1 × 1 | `amb_rubino.bbmodel` |
| `gold_bar.png` | `gold_bar`, 1 × 1 | `amb_lingotto_oro.bbmodel` |
| `ancient_crown.png` | `ancient_crown`, 1 × 1 | `amb_corona_antica.bbmodel` |
| `iron_dagger.png` | `iron_dagger`, 1 × 1 | `amb_pugnale_ferro.bbmodel` |
| `wooden_club.png` | `wooden_club`, 1 × 2 | `amb_mazza_legno.bbmodel` |
| `padded_cap.png` | `padded_cap`, 1 × 1 | `amb_cuffia_imbottita.bbmodel` |
| `cloth_gloves.png` | `cloth_gloves`, 1 × 1 | `amb_guanti_stoffa.bbmodel` |
| `wooden_buckler.png` | `wooden_buckler`, 1 × 1 | `amb_brocchiero_legno.bbmodel` |
| `bone_charm.png` | `bone_charm`, 1 × 1 | `amb_amuleto_osso.bbmodel` |

## Archivio voxel (`gioco/asset/voxel/`)

I `.voxt` sono ritirati (§7.4): nessun codice li legge. Le sezioni sul modello base, sui moduli e sui modelli
voxel, qui sotto, li descrivono com'erano: ogni modello era un insieme di parti rigide montate nella scena
`gioco/scenes/visual/<visual>.tscn`, dove `<visual>` è il nome citato dal campo `visual` delle definizioni.
I modelli seguono la guida di stile `docs/STILE-VOXEL.md` (1.3: 1 voxel = 1/16 m per tutto, base alto 36,
decisioni dell'utente). Ogni personaggio deriva dal modello base (`base_*.voxt`, scheletro comune di STILE-VOXEL §9);
i moduli (`mod_*.voxt`) sono nodi figli dell'osso che li porta, montati sul socket (§10, opzione C).

## Scene `visual`

`base_body.tscn` (T-060): il corpo base, `base.bbmodel` a scala 0,75, con `ModularRig` alla radice (T-065) e nessun modulo. Non è ancora il `visual` di una
definizione. `goblin.tscn` e `goblin_veteran.tscn` (SNZ-5) sono i due stadi del Goblin, montati allo stesso modo; quelli della 0.1 restano in archivio.
Le scene dei goblin e dei mercanti hanno il nodo `Face` e il loro modulo della faccia in `Modules` (SNZ-150, «Facce»).
`goblin_king.tscn` (SNZ-5) è il boss: in più ha la luce della lanterna e il nodo `Lantern`, che ne cambia il colore (sopra, «Il Re dei Lumi»).

Le `amb_*.tscn` sono pezzi che si muovono, o col loro vetro (sopra). Fucina e Laboratorio non sono modelli: sono gli edifici `fucina.livello`
e `laboratorio.livello` (SNZ-109).

## Modello base e moduli (non sono un `visual`)

Lo scheletro comune: le 15 ossa di STILE-VOXEL §9.1, con 9 file. Montaggio di prova
`prova/montaggi/base.montaggio`; combinazioni `prova/montaggi/umano.montaggio` e
`prova/montaggi/goblin_base.montaggio`. Anteprime `mockups/proposte/voxel-base.html` (tavola accanto al
riferimento) e `mockups/proposte/voxel-moduli.html` (quote, pose, combinazioni). Tutti i file qui sotto
sono generati da `prova/genera_base.py`.

## Modelli voxel (`gioco/asset/voxel/`)

| File | Uso |
|---|---|
| `base_foot.voxt` | Modello base: piede a blocco (foot), 3 × 3 × 5, sporge di 2 in avanti, il tallone in linea con la gamba; pivot alla caviglia; lato sinistro, il destro a specchio. |
| `base_forearm.voxt` | Modello base: avambraccio (forearm), 3 × 5 × 3 con l'ingrossamento del polso 4 × 2 × 4 in fondo (più largo di 1 sul fuori e davanti); pivot al gomito; lato sinistro, il destro a specchio. |
| `base_hand.voxt` | Modello base: mano a blocco (hand), 4 × 3 × 4, in linea col blocco del polso, che continua; pivot al polso; lato sinistro, il destro a specchio. |
| `base_head.voxt` | Modello base: testa (head), cubo 8 × 8 × 8 a facce piane, senza tratti (i tratti sono moduli, §10); pivot sopra il collo. |
| `base_pelvis.voxt` | Modello base: bacino (pelvis), radice dello scheletro: blocco 10 × 2 × 4 che scende fino all'attacco delle cosce, i fianchi più larghi della vita; pivot fra le anche, alla sua base. |
| `base_shin.voxt` | Modello base: gamba (shin), 3 × 7 × 3 allineata alla coscia, con l'ingrossamento del ginocchio 4 × 2 × 4 in cima (più largo di 1 sul fuori e davanti); pivot al ginocchio; lato sinistro, il destro a specchio. |
| `base_thigh.voxt` | Modello base: coscia (thigh), 3 × 7 × 3; pivot all'anca; sopra il pivot solo il nucleo del giunto, dentro il bacino; lato sinistro, il destro a specchio. |
| `base_torso.voxt` | Modello base: busto (torso) a strati, vita 6 × 1 × 4, addome 8 × 2 × 5, petto 10 × 5 × 5 a spalle squadrate, più largo della testa, e collo 4 × 1 × 4; pivot alla vita. |
| `base_upper_arm.voxt` | Modello base: braccio (upper_arm), 3 × 6 × 3, al lato del petto con la cima in piano con lui; pivot alla spalla, 2 strati sotto la cima; lato sinistro, il destro a specchio. |
| `mod_avambraccio_bende.voxt` | Variante di avambraccio: due giri di benda alti 1; nodo figlio di forearm, pivot al gomito. |
| `mod_bocca_chiusa.voxt` | Modulo bocca: labbro 6 × 1 con gli angoli in su e la fessura scura sotto; pivot al centro in x, base, dietro. |
| `mod_bocca_ghigno.voxt` | Modulo bocca: ghigno 6 × 3, aperta coi denti in alto e gli angoli che salgono. |
| `mod_bocca_lingua.voxt` | Modulo bocca: aperta con la lingua rossa larga 2 che esce di 3 e pende. |
| `mod_bocca_mento.voxt` | Modulo bocca: mento a blocco 4 × 2 che sporge di 2. |
| `mod_bocca_zanne_giu.voxt` | Modulo bocca: labbro 6 × 1 e due zanne 1 × 2 che scendono agli angoli, lunghe 3, sotto il mento (vampiri, bestie); pivot alla base del labbro. |
| `mod_bocca_zanne_su.voxt` | Modulo bocca: mascella 6 × 1 che sporge di 2 e due zanne 1 × 3 che salgono agli angoli (goblin, orchi). |
| `mod_braccio_cinghie.voxt` | Variante di braccio: due cinghie di cuoio alte 1 sul braccio; nodo figlio di upper_arm, pivot alla spalla. |
| `mod_busto_cinghia.voxt` | Variante di busto: cinghia a tracolla larga 2, dalla spalla sinistra all'anca destra, davanti e dietro; nodo figlio di torso, pivot alla vita. |
| `mod_busto_fasce.voxt` | Variante di busto: fascia alta 2 sul petto basso e collare attorno al collo; nodo figlio di torso, pivot alla vita. |
| `mod_coscia_braghe.voxt` | Variante di coscia: braghe di stoffa bruna che coprono la coscia per 5 strati, fino sopra il ginocchio; nodo figlio di thigh, pivot all'anca. |
| `mod_coscia_fascia.voxt` | Variante di coscia: fascia scura alta 3 in cima alla coscia; nodo figlio di thigh, pivot all'anca. |
| `mod_naso_croce.voxt` | Modulo naso: a croce, 4 × 3, il centro sporge di 2. |
| `mod_naso_piccolo.voxt` | Modulo naso: piccolo, base 4 × 1 e punta 2 × 2 che sporge di 2; pivot al centro in x, base, dietro. |
| `mod_naso_suino.voxt` | Modulo naso: grugno 4 × 2 che sporge di 2, con due narici scure. |
| `mod_naso_uncino.voxt` | Modulo naso: a uncino, 2 × 4, piega in giù e sporge di 3 (goblin). |
| `mod_occhio_chiaro.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, chiaro, a quadratini, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_occhio_giallo.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, giallo luminoso, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_occhio_orbita.voxt` | Modulo occhio: orbita scura 2 × 2 con la pupilla arancio luminosa verso il naso; sinistro, il destro a specchio. |
| `mod_occhio_verde.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, verde luminoso, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_orecchio_lungo.voxt` | Modulo orecchio: lungo, spesso 3, esce di 7, sale di 6 e va indietro di 2 (elfi). |
| `mod_orecchio_punta.voxt` | Modulo orecchio: a punta, larga 6 all'attacco, spessa 3 (2 in punta), esce di 8 e sale di 6, interno in cavità (goblin); sinistro, il destro a specchio; pivot al lato interno, base, centro in z. |
| `mod_orecchio_tondo.voxt` | Modulo orecchio: tondo a blocco 2 × 4 × 4 con la cavità (bestie). |
| `mod_orecchio_umano.voxt` | Modulo orecchio: umano, 2 × 4 × 3, il bordo attorno alla cavità. |
| `mod_stinco_bende.voxt` | Variante di gamba: due giri di benda scura alti 1 sullo stinco; nodo figlio di shin, pivot al ginocchio. |
| `mod_testa_cresta.voxt` | Forma di testa: cranio con l'arcata che sporge di 1, la cima smussata, una cresta 2 × 2 e le tempie a blocco (bestie, orchi); sostituisce head. |
| `mod_testa_guance.voxt` | Forma di testa: il cubo 8 × 8 × 8 con le guance, due blocchi 1 × 2 × 2 ai lati in basso; sostituisce head; pivot alla base del collo. |
| `mod_testa_muso.voxt` | Forma di testa: il cubo con il muso, una mascella 6 × 3 che sporge di 2 e due nocche ai lati (goblin, orchi, bestie); sostituisce head. |

## Archivio (`gioco/asset/voxel/archivio/`)

Messi da parte con la 0.6, non in uso e non letti dalla verifica: il modello base e i moduli a 1/32 m
della 0.5 (`base_*`, `mod_*`), il Goblin (`goblin_gamba`, `goblin_braccio`, `goblin_corpo`, `goblin_testa`,
`goblin_lama`) e il Goblin Veterano (`goblin_veteran_corpo`, `goblin_veteran_testa`,
`goblin_veteran_spallaccio`, `goblin_veteran_ascia`) della 0.1. I loro montaggi sono in
`prova/montaggi/archivio/`, i generatori in `prova/archivio/`.
