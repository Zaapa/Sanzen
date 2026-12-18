# Le prime abilità di classe — proposta di design (SNZ-289)

Stato: **proposta**, da approvare dalla persona. Niente qui è ancora nei dati né nel codice: i blocchi JSON sono la
forma proposta per le card di sviluppo, non file da copiare oggi. La pagina per la persona, con gli schemi, è
`mockups/proposte/snz-289.html`.

Le parole della persona (18/12/2026): «Pensavo per il guerriero una skill che lo fa saltare verso alleato in range x per
parare i colpi che arrivano e tauntare nemici nelle vicinanze, e la solita skill dove ruota su se stesso e fa danno ad
area. Per l'arciere invece pensavo a frecce di fuoco e di ghiaccio, fuoco applica burn al nemico e prende danni nel tempo
e ghiaccio lo congela per x secondi».

## 0. Da dove si parte (il gioco di oggi)

| Cosa | Com'è oggi | Dove |
|---|---|---|
| Attacco del guerriero | `basic_strike`: arco di 100° a 1,8 m, ricarica 0,5 s, 20 di stamina; tenendo premuto un colpo ogni 0,6 s | `abilita.json`, `combat.heldAttackSeconds` (SNZ-221/234) |
| Scudo e parata | tasto destro o grilletto sinistro: −70 % del danno da davanti (120°), 25 di stamina a colpo, parata perfetta nei primi 0,25 s | `classi.json` `guard` (SNZ-190) |
| Colpo voltato | colpendo il guerriero si volta verso il nemico più vicino davanti entro 3 m; la camera resta libera (l'aggancio di SNZ-267 è tolto) | `combat.strikeTurn*` (SNZ-356) |
| Tiro con l'arco | tenendo l'attacco si mira e si tende (0,8 s per la carica piena, sotto 0,2 non tira); `arrow_shot` 25 di stamina, ricarica 0,3 s; la carica dà la velocità (26-80 m/s), non il danno | `combat.chargeSeconds`, `proiettili.json` (SNZ-163, SNZ-268) |
| Stamina | 100, torna di 20 al secondo (non a scudo alzato); finita, gli attacchi partono più piano (×2) finché non torna piena | `classi.json` `stamina`, `combat.spentSlowdown` (SNZ-246) |
| Nemici | cervello `chaser`: pattuglia, udito, allerta, inseguimento, rinuncia, rancore verso chi colpisce (`grudgeSeconds`), giro attorno al bersaglio, ritirata da feriti | `specie.json` `senses`, `tactics` (SNZ-21, SNZ-223, SNZ-239) |
| Danno | livello 1: 5 (`player.damage`), +2 a livello; goblin 30 di vita, veterano 60, ragno 18, larva 12 | `parametri.json`, `specie.json` |
| Numeri del danno | sopra chi è colpito, uguali per tutti; parola per parata e schivata | SNZ-225 |
| Effetti delle abilità esistenti | `damage` (con `scale`), `heal`, `modifier` a tempo | `Core/Rules/Combat/Effects` |
| Forme dei bersagli | `self`, `melee_arc`, `projectile` (`circle` previsto in §11.3) | `TargetShape` |

**I tasti occupati.** Tastiera: WASD, Spazio (salto), Shift (corsa), Ctrl (accovacciarsi), Q (scatto), E
(interagire), X (armi), Tab (spalla), V (vista frontale), I (inventario), M (mappa), Esc, 1-4 (rombo), clic
sinistro (attacco), clic destro (scudo), rotellina (elenco degli inviti). **Liberi e comodi: R, F** (poi T, G, Z, C).
Controller: A salto, B scatto, X interagire, Y armi, LB spalla, RB vista frontale (tenuto), LT scudo, RT
attacco, L3 corsa, R3 accovacciarsi, croce = rombo, Start menu, Back inventario. **Sul controller non resta
nessun pulsante libero**: serve una combinazione (§1).

## 1. Le regole comuni

### 1.1 I tasti

| | Tastiera | Controller |
|---|---|---|
| Abilità 1 (`ability_1`) | **R** | **LB tenuto + X** |
| Abilità 2 (`ability_2`) | **F** | **LB tenuto + Y** |
| Riservati alle abilità 3 e 4 (dopo) | T, G | LB + A, LB + B |
| Cambio di spalla (oggi LB) | Tab, invariato | **LB premuto e rilasciato senza aver premuto altro** |

- Col dorsale sinistro tenuto, X e Y non interagiscono e non estraggono le armi: sono le abilità. Il cambio di spalla
  scatta al rilascio di LB, solo se nel frattempo non si è usata un'abilità (il ritardo è quello di un tocco).
- Tenendo LB l'HUD ingrandisce le icone delle abilità coi simboli dei pulsanti (§6).
- I tasti si cambiano dalla mappa dei comandi come gli altri (`project.godot`, `ControlScheme.Glyph`).
- Alternativa scartata: LB e RB diretti. Toglierebbe il cambio di spalla e la vista frontale dal controller, o li
  sposterebbe su L3/R3, che sono corsa e accovacciarsi. È la domanda D1.

### 1.2 Costo, ricarica e stamina

- Ogni abilità ha il suo `staminaCost` e il suo `cooldownSeconds` in `abilita.json`, come gli attacchi.
- La ricarica parte quando l'abilità **parte davvero** (il balzo all'atterraggio, la freccia al tiro).
- **Con la stamina finita le abilità non partono** (proposta, domanda D4): l'icona è spenta come la barra
  (`HudStaminaBarSpent`). Gli attacchi base restano «più piano, non fermi» come ha deciso la persona il 17/12.
- Con la stamina non finita ma minore del costo l'abilità parte e la finisce, come gli attacchi di oggi.
- Un'abilità ferma l'attacco tenuto (come lo scatto): per riprenderlo si ripreme.
- Non partono da KO, da morti, barcollando, con una schermata aperta, nella stanza di riposo.
- Le abilità ci sono **dal livello 1** per ogni personaggio della classe. Lo sblocco per livello o un albero delle
  abilità sono una card dopo (RF-12, D-22: le abilità restano alla morte).
- Le decide l'ospite, come ogni abilità (§6.1 dell'architettura): il client chiede, l'ospite controlla costo e
  ricarica e annuncia a tutti.

### 1.3 Gli stati: provocato, bruciatura, congelamento

Gli stati stanno sul combattente (`Combatant`), li mette e li toglie l'ospite, e viaggiano verso tutti in un byte di
stato del corpo, come l'icona dell'attenzione (SNZ-222). Uno stato per tipo su ogni bersaglio: **non si accumulano,
si rinnovano**.

| Stato | Chi lo mette | Che cosa fa | Durata | Si rinnova |
|---|---|---|---|---|
| **Provocato** | Balzo del protettore | Il nemico attacca solo il guerriero (§2.4) | 5 s (boss 2,5 s) | Sì, riparte da capo |
| **In fiamme** | Freccia di fuoco | Danno ogni secondo | 5 s | Sì: riparte da capo e tiene il danno più alto |
| **Congelato** | Freccia di ghiaccio | Fermo del tutto: non si muove, non attacca, non schiva | 3 s | No: dopo è temprato |
| **Temprato** | Fine del congelamento | Un'altra freccia di ghiaccio lo rallenta soltanto (−40 % per 3 s) | 6 s | — |
| **Gelo** (solo boss) | Freccia di ghiaccio su un boss | −20 % a passo e ritmo d'attacco per carica, fino a 3; alla terza congelato 1 s, poi temprato 15 s | 4 s per carica | Ogni freccia aggiunge una carica e rinnova |

- **Fuoco e ghiaccio si annullano**: una freccia di fuoco su un congelato lo scongela (e lo mette in fiamme); una di
  ghiaccio su chi brucia spegne il fuoco (e lo congela).
- **Resistenze**: ogni stadio di `specie.json` può avere `statusResist`, la parte di durata che toglie: 0 nessuna,
  0,5 la metà, 1 immune. Per esempio una creatura di fuoco `{ "burn": 1 }`, una di ghiaccio `{ "freeze": 1 }`.
  Oggi tutte le specie avrebbero 0 (nessun campo).
- **Boss**: uno stadio con `"rank": "boss"` non si congela pieno (prende il Gelo, sopra), la provocazione dura la
  metà, la bruciatura fa il danno pieno (è danno, non controllo). Il boss dell'ultimo piano (RF-111) è il Re dei Lumi
  (`goblin_king`, SNZ-40); la spinta del Turbine su di lui la toglie `statusResist.push` (1: non si sposta).

## 2. Guerriero 1 — Balzo del protettore (`guardian_leap`)

**Che cosa fa.** Il guerriero balza verso un compagno vicino, atterra fra lui e i nemici, provoca i nemici attorno e
per qualche secondo para lui i colpi diretti al compagno.

| | Valore proposto |
|---|---|
| Tasto | R · LB + X |
| Costo | 30 di stamina |
| Ricarica | 16 s, dall'atterraggio |
| Distanza | compagno entro **12 m** (dai piedi ai piedi), senza muri in mezzo, al più 3 m più in alto |
| Volo | 0,5 s ad arco; atterra a 1,2 m dal compagno, dalla parte del nemico più vicino a lui |
| Provocazione | nemici entro **8 m** dal punto d'atterraggio, per **5 s** |
| Protezione | **4 s** dall'atterraggio, finché il compagno resta entro **4 m** |

### 2.1 Chi sceglie

- Il compagno vivo (anche a terra da KO, per proteggerlo mentre lo si rianima) più vicino al mirino, entro 12 m.
- Finché l'abilità è pronta e un compagno è a portata, sopra di lui c'è un piccolo segno a forma di scudo, **solo per
  il guerriero**: è chi verrà scelto.
- Senza compagni a portata (anche giocando da soli): proposta della domanda D2, **balza in avanti verso la mira fino a
  6 m**, provoca lo stesso, e la protezione vale solo per lui (lo scudo alzato da solo per 4 s).

### 2.2 Il volo

- Durante il volo i colpi lo prendono come sempre (non è una schivata) e non può fare altro.
- Un muro basso lo ferma dove tocca: atterra lì e il resto vale da lì.

### 2.3 La protezione

- Dall'atterraggio, per 4 s, **lo scudo del guerriero è alzato da solo** (non serve tenere il tasto destro) e si
  cammina a passo di scudo (`guard.paceShare` 0,5). La stamina non torna, come a scudo alzato.
- Ogni colpo di un nemico che prenderebbe il compagno protetto, se il compagno è entro 4 m dal guerriero, **lo prende
  il guerriero come un colpo parato**: −70 % (`guard.reduction`), **da qualunque lato**, e **senza costo** di stamina
  (l'ha già pagata il balzo). Vale per i colpi da vicino e per i proiettili.
- I colpi diretti al guerriero seguono le regole dello scudo di sempre: da davanti −70 % e la stamina del colpo
  parato; la parata perfetta vale nei primi 0,25 s dall'atterraggio, come uno scudo appena alzato.
- Finisce prima se il guerriero attacca, scatta, usa l'altra abilità, va KO o il compagno si allontana oltre 4 m.

### 2.4 La provocazione (che cosa fa l'IA)

All'atterraggio ogni nemico entro 8 m (senza muri in mezzo) è **provocato per 5 s**:

1. **Bersaglio fisso**: insegue e attacca solo il guerriero, chiunque altro lo colpisca. Sa dov'è anche senza vederlo
   (non rinuncia, non cerca).
2. **Niente tattica**: non si ritira da ferito (`retreatChance`), non si tiene a distanza in svantaggio
   (`retreatMetres`), non gira verso la schiena (`flankDegrees`). Mentre il suo attacco si ricarica gli sta davanti, a
   `ringMetres`. La schivata (`dodgeChance`) resta.
3. **Chi era calmo** (fermo o di pattuglia) entra subito in inseguimento verso il guerriero, ma non avvisa i vicini.
4. **Dopo**: finiti i 5 s gli resta il rancore di sempre verso il guerriero (`senses.grudgeSeconds`), poi sceglie
   come prima.
5. **Finisce prima** se il guerriero va KO o muore, o se il nemico è congelato (resta fermo; il tempo della
   provocazione intanto passa).
6. Un nemico già provocato e provocato di nuovo riparte da 5 s. Boss: 2,5 s; `statusResist.taunt` la accorcia.

### 2.5 Come si vede

- **Chi lo usa**: il guerriero si accuccia e salta con lo scudo davanti (clip `leap_guard`); atterrando, un colpo
  sordo e un'onda color brace sul terreno larga quanto gli 8 m della provocazione.
- **Gli altri**: vedono il salto e l'onda; per 4 s un **filo di luce dorata** fra il guerriero e il compagno protetto,
  e sul compagno un'aura a forma di scudo. Il compagno vede in più, sotto la sua vita, un'icona «protetto» col tempo
  che si svuota.
- **I nemici provocati**: al posto dell'icona dell'attenzione (SNZ-222) un segno rosso a forma di scudo con un arco che
  si svuota nei 5 s; si girano di scatto verso il guerriero. Lo vedono tutti entro `awareness.showDistance`.
- I colpi presi al posto del compagno mostrano sul guerriero il numero del danno ridotto e, sul compagno, la parola
  «Protetto» (un tipo nuovo di `DamageNumber`, come «Parata»).

## 3. Guerriero 2 — Turbine (`whirlwind`)

**Che cosa fa.** Il guerriero ruota su se stesso con la spada tesa e colpisce tutti i nemici attorno, due volte.

| | Valore proposto |
|---|---|
| Tasto | F · LB + Y |
| Costo | 40 di stamina |
| Ricarica | 10 s |
| Durata | 1,0 s (due giri) |
| Area | cerchio di **3 m** attorno al guerriero, 360°, alto 1,5 m sopra e sotto il petto |
| Danno | due colpi, a 0,35 s e a 0,8 s, ciascuno **0,9 volte** il danno dell'attacco (1,8 in tutto per nemico) |
| Spinta | il secondo colpo spinge via di **1 m** |
| Andatura | si muove a metà passo; niente scudo e niente corsa durante il giro |

- Colpisce nemici e oggetti distruttibili, mai i compagni (come la mischia di oggi). Un muro in mezzo ferma il colpo
  come per `melee_arc` (lo strato `camera`).
- Lo scatto lo interrompe (i colpi che restano non partono). Con lo scudo alzato, premere l'abilità lo abbassa e
  gira.
- Al livello 1: 2 colpi da 5 (4,5 arrotondato) = 10 per nemico; un goblin (30) ne vuole tre, ma tre goblin insieme
  prendono 10 ciascuno.

**Come si vede.** Chi lo usa e gli altri: la clip `whirlwind` (due giri, spada orizzontale), una scia circolare color
acciaio larga 3 m e un anello di polvere a terra; i numeri del danno di sempre su ogni nemico colpito, due volte. Il
fendente ha il suo suono, più lungo di un colpo.

## 4. Arciere 1 — Freccia di fuoco (`fire_arrow`)

**Che cosa fa.** La prossima freccia brucia: colpisce come una freccia normale e il nemico prende danno ogni secondo.

| | Valore proposto |
|---|---|
| Tasto | R · LB + X (incocca; ripremere torna alla freccia normale) |
| Costo | 35 di stamina al tiro (al posto dei 25 della freccia normale) |
| Ricarica | 8 s, dal tiro |
| Distanza | quella dell'arco di oggi (stessa velocità e caduta) |
| Danno all'impatto | quello della freccia normale (scala 1) |
| Bruciatura | **5 s**, un colpo al secondo da **0,4 volte** il danno dell'arciere (5 colpi = 2 volte in tutto) |
| Accumulo | nessuno: una nuova freccia riparte da 5 s e tiene il danno più alto |

- Al livello 1: 5 all'impatto + 2 al secondo per 5 s = 15. Ogni livello aggiunge 2 al danno, quindi la bruciatura
  cresce con lui.
- I colpi della bruciatura non estraggono le armi di nessuno, non fanno barcollare e non fanno schivare: sono danno
  e basta, ma contano come colpi per il rancore (il nemico insegue l'arciere).
- Chi brucia e viene colpito da una freccia di ghiaccio smette di bruciare (§1.3).

**Come si vede.** La freccia incoccata ha la punta in fiamme (lo vede chi tira; gli altri la vedranno quando la posa
dell'arciere viaggerà in rete, oggi «Resta» in §7.6). In volo lascia una scia di braci, per tutti. Il nemico che
brucia ha fiammelle arancioni voxel sul corpo e un tremolio arancio; ogni secondo un **numero piccolo arancione**
(un tipo nuovo del numero del danno). Sopra di lui, accanto all'icona dell'attenzione, l'icona della fiamma con
l'arco che si svuota. Tutti lo vedono uguale, perché lo stato viene dall'ospite.

## 5. Arciere 2 — Freccia di ghiaccio (`frost_arrow`)

**Che cosa fa.** La prossima freccia congela: il nemico colpito resta fermo, come una statua, per qualche secondo.

| | Valore proposto |
|---|---|
| Tasto | F · LB + Y (incocca; ripremere torna alla freccia normale) |
| Costo | 40 di stamina al tiro |
| Ricarica | 12 s, dal tiro |
| Distanza | quella dell'arco di oggi |
| Danno all'impatto | 0,8 volte la freccia normale |
| Congelamento | **3 s**: non si muove, non attacca (un colpo in preparazione si annulla), non schiva |
| Dopo | **temprato per 6 s**: un'altra freccia di ghiaccio lo rallenta soltanto, −40 % per 3 s |
| Boss | niente congelamento: una carica di **Gelo** per freccia (−20 % a passo e ritmo, 4 s, fino a 3); alla terza, congelato 1 s e temprato 15 s |

- Il congelato prende i colpi come sempre; i colpi non lo liberano. Lo libera la freccia di fuoco (§1.3).
- Il congelato resta dov'è anche a metà di un balzo (`lunge`): si ferma lì.
- Gli stati del nemico (allerta, inseguimento) restano: tornato libero riprende da dove era.

**Come si vede.** La freccia incoccata ha la punta di cristallo azzurro; in volo una scia di brina. Il nemico
congelato si tinge di azzurro chiaro, gli crescono cubetti di ghiaccio ai piedi e sul corpo, la sua animazione si
ferma; allo scongelamento il ghiaccio schizza in pezzi (lo stesso modo dei distruttibili, SNZ-244). Sopra di lui
l'icona del fiocco con l'arco che si svuota; temprato, il fiocco è grigio. Sul boss la tinta cresce con le cariche e
sotto il fiocco ci sono da 1 a 3 puntini.

## 6. Come si sceglie la freccia speciale

- **Si incocca col tasto dell'abilità** (R o F, LB + X o LB + Y): la freccia sull'arco diventa quella speciale e
  l'icona dell'abilità si illumina. Poi si tira come oggi: tenendo l'attacco si mira e si tende, rilasciando si tira.
- **Un tiro solo** (proposta, domanda D3): dopo il tiro la freccia torna normale e parte la ricarica.
- Ripremendo lo stesso tasto si torna alla freccia normale, senza costo; premendo l'altro si passa all'altra freccia.
- Si può incoccare anche mentre si tende: la carica resta.
- **La carica non cambia**: la freccia speciale si tende come quella normale, in 0,8 s, e sotto 0,2 non parte (resta
  incoccata, senza costo). La carica dà la velocità; la bruciatura e il congelamento sono pieni a qualunque carica.
- **La stamina** la spende il tiro: il costo della freccia speciale al posto dei 25. Con la stamina finita non si
  incocca (D4); una freccia già incoccata quando la stamina finisce torna normale.
- Riponendo l'arco (X o Y) la freccia speciale torna nella faretra.
- Non è un selettore a ruota: con due frecce due tasti sono più veloci, e il rombo 1-4 resta alle pozioni.

## 7. L'HUD

- **Due icone delle abilità** in una riga subito sopra la barra della vita e della stamina, allineata a sinistra con lei (SNZ-379), col simbolo del tasto (`ControlScheme.Glyph`: R e F,
  o LB+X e LB+Y). In ricarica: l'icona si scurisce dal basso e mostra i secondi che mancano. Non usabile (stamina
  finita, nessun compagno per il balzo con la regola di D2 spenta): grigia.
- **Freccia incoccata**: l'icona ha il bordo acceso del suo colore (arancio o azzurro).
- Tenendo LB col controller le due icone si ingrandiscono, per vedere quale pulsante è quale.
- **Sopra i nemici**: accanto all'icona dell'attenzione le icone degli stati (fiamma, fiocco, scudo rosso), ognuna
  col suo arco che si svuota, entro `awareness.showDistance`.
- **Sul compagno protetto**: l'icona «protetto» sotto la sua vita.
- Tutti gli stili nel tema «Forgia» (SNZ-75), i testi in `testi.csv`: `ability.<id>.name` e `.desc`, IT ed EN.

## 8. I numeri per i dati (forma proposta)

**`classi.json`** — un campo nuovo `abilities`, le abilità della classe in ordine di tasto:

```json
{ "id": "warrior", …, "abilities": ["guardian_leap", "whirlwind"] },
{ "id": "archer",  …, "abilities": ["fire_arrow", "frost_arrow"] }
```

**`abilita.json`** — quattro voci nuove (gli effetti `taunt`, `guard_ally`, `knockback`, `burn`, `freeze` e le forme `ally` e `circle` sono codice nuovo: card C, D, E):

```json
{ "id": "guardian_leap", "targeting": { "shape": "ally", "range": 12, "maxRise": 3, "landGap": 1.2, "soloMetres": 6 },
  "cooldownSeconds": 16, "staminaCost": 30, "leapSeconds": 0.5,
  "effects": [ { "type": "taunt", "radius": 8, "seconds": 5 },
               { "type": "guard_ally", "seconds": 4, "keepMetres": 4 } ] },
{ "id": "whirlwind", "targeting": { "shape": "circle", "radius": 3.0, "height": 1.5 },
  "cooldownSeconds": 10, "staminaCost": 40, "durationSeconds": 1.0, "pulses": [0.35, 0.8], "paceShare": 0.5,
  "effects": [ { "type": "damage", "scale": 0.9 }, { "type": "knockback", "metres": 1.0, "lastPulse": true } ] },
{ "id": "fire_arrow", "targeting": { "shape": "projectile", "projectile": "fire_arrow", "launchHeight": 1.5 },
  "cooldownSeconds": 8, "staminaCost": 35, "nocks": true,
  "effects": [ { "type": "damage" }, { "type": "burn", "seconds": 5, "tickSeconds": 1, "scalePerTick": 0.4 } ] },
{ "id": "frost_arrow", "targeting": { "shape": "projectile", "projectile": "frost_arrow", "launchHeight": 1.5 },
  "cooldownSeconds": 12, "staminaCost": 40, "nocks": true,
  "effects": [ { "type": "damage", "scale": 0.8 }, { "type": "freeze", "seconds": 3 } ] }
```

Nel gioco (SNZ-374) il balzo segue la sua clip `leap_guard`: `"liftSeconds": 0.2, "durationSeconds": 0.7, "pulses": [0.7]` (a terra
finché la clip si stacca, 0,5 s di volo, l'arrivo quando tocca terra); gli effetti a cubetti li nominano `gestureEffect` (`abilita_turbine` sul
turbine) e `landingEffect` (`abilita_onda` sul balzo).

**`proiettili.json`** — `fire_arrow` e `frost_arrow`, uguali ad `arrow` tranne `visual`.

**`specie.json`** — per stadio, facoltativi: `rank` (`"normal"` se manca, `"boss"`) e `statusResist`
(`burn`, `freeze`, `taunt`, `push`, da 0 a 1; 0 se manca; `push` toglie quella parte della spinta, SNZ-40).

**`parametri.json`** — un gruppo nuovo `status`:

| Campo | Valore | Che cosa |
|---|---|---|
| `status.temperedSeconds` | 6 | Dopo un congelamento, per quanto il nemico è temprato |
| `status.temperedSlow` | 0.4 | Quanto lo rallenta una freccia di ghiaccio da temprato |
| `status.temperedSlowSeconds` | 3 | Per quanto |
| `status.chillSlowPerStack` | 0.2 | Il Gelo sul boss, per carica |
| `status.chillMaxStacks` | 3 | Le cariche che lo congelano |
| `status.chillSeconds` | 4 | Quanto dura una carica |
| `status.bossFreezeSeconds` | 1.0 | Il congelamento del boss alla terza carica |
| `status.bossTemperedSeconds` | 15 | Il boss temprato dopo |
| `status.bossTauntShare` | 0.5 | La parte della provocazione che vale sul boss |

Tutti i valori sono **provvisori**: si fissano giocando (lista di collaudo, §10).

## 9. Le card di sviluppo proposte (da creare solo dopo l'approvazione)

| # | Card | Ruolo | Dipende da | Parti |
|---|---|---|---|---|
| A | Le abilità della classe: `abilities` in `classi.json`, due posti abilità con ricarica, i comandi `ability_1` e `ability_2` (R e F; LB + X e LB + Y, il cambio di spalla al rilascio di LB), la regola della stamina finita, la richiesta all'ospite | Developer Godot | approvazione | regole, rete, comandi |
| B | Gli stati sul combattente: provocato, in fiamme, congelato, temprato, gelo, protetto; `statusResist` e `rank` in `specie.json`; il gruppo `status` in `parametri.json`; il byte degli stati in rete; il numero del danno «bruciatura» e la parola «Protetto» | Developer Godot | approvazione | regole, rete, dati |
| C | Turbine: la forma `circle`, i colpi a impulsi, l'effetto `knockback`, l'andatura durante il giro | Developer Godot | A | regole, rete |
| D | Balzo del protettore: la forma `ally` e la scelta del compagno, il volo, `taunt` nel cervello `chaser`, `guard_ally` in `Damage`, il filo e il segno sul compagno | Developer Godot | A, B | regole, IA, rete |
| E | Le frecce speciali: incoccare (`nocks`), i proiettili `fire_arrow` e `frost_arrow`, gli effetti `burn` e `freeze` | Developer Godot | A, B | regole, rete |
| F | L'HUD delle abilità: icone, tasto, ricarica, freccia incoccata, icone degli stati sopra i nemici, «protetto» sul compagno | Developer Godot | A, B | interfaccia |
| G | Modelli e animazioni: clip `leap_guard` e `whirlwind` del guerriero, la posa dell'arciere che incocca; le frecce `fire_arrow` e `frost_arrow`; gli effetti (onda di provocazione, filo dorato, scia del turbine, fiammelle, ghiaccio e i suoi pezzi); le 4 icone delle abilità e le 3 degli stati | Voxel artist (il «character designer» che chiede la persona) | approvazione; in parallelo ad A-F | modelli ed effetti |
| H | I valori nei dati, i testi IT/EN, la lista di collaudo e la prima taratura giocando | Game designer | C, D, E, F | dati, testi |

Si può cominciare in parallelo da A, B e G; C, D, E e F dopo A (D, E, F anche dopo B); H per ultima.

## 10. Lista di collaudo (per quando ci saranno)

| Passi | Si deve vedere | Sarebbe un difetto |
|---|---|---|
| In due, guerriero a 10 m dal compagno con 3 goblin addosso a lui: R | Il guerriero vola sopra, atterra fra compagno e goblin, i goblin si girano verso di lui, filo dorato per 4 s | Atterra dietro il compagno, o un goblin continua a colpire il compagno |
| Durante i 4 s un goblin colpisce il compagno di spalle | Danno ridotto sul guerriero, «Protetto» sul compagno, nessuna stamina spesa | Il compagno perde vita, o la stamina scende |
| Da soli, R senza compagni | (Con D2 come proposto) balzo in avanti di 6 m e provocazione | Non succede niente e la stamina scende |
| Turbine in mezzo a 3 goblin e una cassa | Due numeri su ogni goblin, la cassa si rompe, spinta al secondo giro | Un goblin dentro i 3 m senza numero, o il compagno colpito |
| Arciere: R, tiro a un goblin | Punta in fiamme, scia di braci, 5 numeri arancioni in 5 s | La bruciatura continua dopo 5 s, o due bruciature insieme |
| Freccia di ghiaccio su un goblin che sta per colpire | Il colpo non parte, goblin azzurro fermo 3 s, poi pezzi di ghiaccio | Il goblin si muove o colpisce congelato |
| Seconda freccia di ghiaccio entro 6 s | Solo rallentato, fiocco grigio | Di nuovo congelato pieno |
| Fuoco su un congelato | Si scongela e brucia | Resta congelato e brucia insieme |
| Controller: tocco di LB; poi LB + X | Il tocco cambia spalla; LB + X usa l'abilità senza cambiare spalla né interagire | Cambia spalla anche con l'abilità, o apre un baule |
| Ritmo: un combattimento contro 5 goblin | Le abilità servono ma non bastano da sole; la stamina conta | Si vince solo a turbini, o le abilità non si usano mai |

## 11. Le domande per la persona

| # | Domanda | Proposta |
|---|---|---|
| D1 | Sul controller i pulsanti sono tutti occupati: va bene **LB tenuto + X / Y** per le abilità, con LB toccato da solo che resta il cambio di spalla? | Sì, così. L'alternativa è LB e RB diretti, spostando il cambio di spalla e la vista frontale |
| D2 | Il balzo del protettore **senza compagni a portata** (anche da soli) che cosa fa? | Balza in avanti verso la mira fino a 6 m e provoca lo stesso; protegge solo se stesso |
| D3 | La freccia speciale vale **per un tiro solo** o resta finché non la si cambia? | Un tiro solo, poi torna normale e parte la ricarica |
| D4 | Con la **stamina finita** le abilità partono più piano come gli attacchi o non partono? | Non partono (l'icona è spenta); gli attacchi base restano «più piano, non fermi» |
| D5 | Il **boss** si congela come gli altri? | No: la freccia di ghiaccio lo rallenta (Gelo, fino a 3 cariche) e alla terza lo congela per 1 s, poi per 15 s solo rallentato |
