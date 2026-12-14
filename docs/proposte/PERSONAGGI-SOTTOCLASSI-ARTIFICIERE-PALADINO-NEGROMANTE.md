# Sottoclassi — Artificiere, Paladino e Negromante

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** «subito» vuol dire passivo e sanzen fatti con ciò che c'è o in forma provvisoria, la maestria può aspettare (SI-1); al più 2 alleati evocati per giocatore (SI-5); i sistemi e le statistiche prendono i nomi unici della tabella §4, in snake_case (SI-6); i colori mancanti vanno nella card unica della tavolozza (SI-7).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.**
>
> Sviluppa le righe delle sottoclassi della scheda approvata `PERSONAGGI-ARTIFICIERE-PALADINO-NEGROMANTE.md`
> (§2.6, §3.6, §4.6, AR-6, PL-6, NG-4) secondo le regole comuni **SC-1 … SC-8** (`PERSONAGGI-SOTTOCLASSI.md`), che
> qui non si riscrivono. Valgono anche **CI-1 … CI-8** (`PERSONAGGI-CLASSI-INSIEME.md`) e **JI-4**
> (`PERSONAGGI-JOB-INSIEME.md`). Le sei vie sono **Karakuri** e **Polvere Nera** (Artificiere), **Votato** e
> **Giudice** (Paladino), **Signore delle Ossa** e **Mietitore** (Negromante). Le decisioni sono **SAR-n**,
> **SPL-n** e **SNG-n** (§8).
>
> I **numeri sono del Game designer**: quelli scritti qui sono indicativi. Le misure sono in voxel a 1/16 m, nelle
> convenzioni del `.bbmodel` (PA-R9). I colori vengono **solo** da `gioco/asset/modelli/tavolozza.json`, col
> nome della voce.

## 0. Che cosa correggo della scheda della classe, e perché

| # | La scheda della classe diceva | Qui | Perché |
|---|---|---|---|
| 1 | i codici dei «campioni del riferimento» (miccia, fuoco fatuo, pagine, lavanda, scuro, ocra) e tre colori «mancanti» (ottone, rosa pesco, verde acqua) | tutti i colori presi da `tavolozza.json` (§7) | quei codici non sono nella tavolozza del gioco; ottone e verde acqua ci sono già (`casa, ricamo`, `città, vortice 4`) |
| 2 | `arma_tanegashima` a riposo «di traverso sopra lo zaino» | **al fianco** | lo dice CI-5: se la schiena è occupata (lo zaino), l'arma lunga va al fianco |
| 3 | il Mietitore cura «una parte del danno fatto» | una **cura fissa per ogni nemico colpito**, al più tre (SNG-4) | così il drenaggio non cresce con l'arma e non rende inutili le pozioni |
| 4 | SC-7 cita «il grimorio del Signore delle Ossa» come arma della via | l'arma della via è il **kakochō**, un grimorio della **stessa famiglia** `grimoire`: non aggiunge un tag (SNG-2) | il grimorio è già l'arma della classe |
| 5 | la lanterna è «un modulo del grimorio» | è un modulo **delle armi del Negromante**: grimorio, kakochō e falce (SNG-5) | col Mietitore la lanterna pende dalla falce (NG-4); senza questa regola sparirebbe |
| 6 | il Mietitore «aggiunge» *Raccolto* e *Marchio* | *Raccolto* è l'abilità del sanzen, *Marchio* quella della maestria | SC-1: un'abilità alla scelta, una dopo |

## 1. Che cosa vale per tutte e sei

- **Passivo, sanzen, maestria** (SC-1). Il passivo è un `modifier` permanente dalla «fonte» sottoclasse (A-18). Le
  due abilità sono dati in `abilita.json`, nominate da `classi.json` sotto `subclasses` (T-052).
- **Le forme** di questa scheda sono quelle di oggi e di CI-1: `self`, `melee_arc`, `projectile`, `circle`. Ogni
  forma che non è `self` dice il suo `affects` (CI-2). Le abilità di gruppo prendono anche chi le usa (CI-8).
- **Il centro del cerchio**: per AR-2 un `circle` sta su chi usa l'abilità o dove arriva il proiettile. Propongo
  il campo `center`: `self` (se manca) o `impact`. Un proiettile che non tocca niente «arriva» in fondo alla sua
  portata.
- **La maestria** arriva qualche livello dopo la scelta (indicativo: cinque). La fascia prende la nappa nel colore
  del simbolo (SC-5).
- **La scena del sanzen** è quella di SC-3. Qui scrivo solo il gesto di ogni via: la posa del maestro e che cosa
  fa al manichino.

### 1.1 Il tetto degli alleati (per Karakuri e Signore delle Ossa)

Karakuri e Signore delle Ossa usano `summon` (AR-1), come il compagno del Cacciatore, lo shikigami
dell'Evocatore e l'uribō dell'Allevatore. In coop a quattro gli alleati si sommano: serve un tetto unico.

**SAR-1 — Due alleati per giocatore, in tutto.**

- Un giocatore ha **al più due alleati in campo**, da qualunque fonte: abilità di classe, di sottoclasse, oggetti.
  In coop a quattro sono **al più otto**, più i quattro giocatori.
- Quando un'abilità ne chiama uno di troppo, **si spegne il più vecchio chiamato da un'abilità**, con la sua
  animazione. L'uribō, che viene da un oggetto e dura a lungo, non viene mai spento: chi lo ha, ha un posto solo per
  le abilità.
- Ogni abilità ha in più il suo tetto, nei dati (`count`, e al più quanti dello stesso tipo).
- **Si riconoscono di chi sono**: ogni alleato porta una parte nella **tinta del padrone** (la veste della bambola,
  il collarino dell'uribō, il laccio del cappello dello scheletro, SNG-3).
- Gli alleati **non feriscono i compagni** (CI-2) e si spengono quando muore il padrone o si lascia il dungeon.
- Il tetto è un parametro unico del Game designer (indicativo: `maxAlliesPerPlayer: 2`), non una regola per classe.

## 2. Artificiere — Karakuri e Polvere Nera

Maestro: **Bunzō** (Tanuki), nella sua bottega di bambole meccaniche. Colore della fascia (classe, CI-6):
**marrone legno**, proposta `campo base, legno 2` #8a5c39.

**SAR-2 — La via «subito» dell'Artificiere è Polvere Nera** (SC-2). Esce con SNZ-20 (`projectile`) nelle sue
forme provvisorie: *Horokubiya* su un nemico solo, *Doppia carica* senza lo scatto. Il cerchio (`circle`) arriva
con la Luce della soglia del Paladino, la Miko e il Taiko; il secondo tempo (`then`) con il Passo indietro
dell'Arciere. Il Karakuri aspetta `summon`.

### 2.1 Karakuri

**Chi è.** L'Artificiere delle bambole. In città le bambole meccaniche portano il tè agli ospiti, scivolando sul
tatami con la tazza in mano. Il Karakuri ha tolto la tazza e ci ha messo una balestra. Carica la molla, posa la
bambola e lascia che lavori lei.

**La frase del maestro** (SC-4): «Chi carica bene non combatte da solo.»

**Il gesto del maestro.** Bunzō si accovaccia, posa a terra una bambola da tè e le gira la chiave tre volte. La
bambola scivola verso il manichino, si inchina come per offrire la tazza e dal vassoio parte un dardo. Bunzō ride
e si gratta le sopracciglia bruciate.

**Che cosa dà** (SC-1, numeri indicativi):

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `max_health` +10%, permanente: sta indietro, dietro alle sue bambole | — | — |
| **Sanzen: *Bambola da guardia*** (`karakuri_sentry`) | `self` | — | `summon`: `species` `karakuri_doll` (modello `alleato_karakuri`), `count` 1, al più 1 dello stesso tipo, `durationSeconds` 20 | — | 30 s |
| **Maestria: *Carica a fondo*** (`overwind`) | `circle`, raggio 6, `center` `self` | `allies` | `modifier` `damage` +15% per 8 s (con SNZ-115 anche la velocità) | — | 30 s |

- **La bambola** segue il padrone scivolando piano e tira dardi (un `projectile` della sua specie) al nemico che
  il padrone ha colpito per ultimo (AR-1). Vita di un goblin, danno basso. Quando la molla finisce si spegne con
  `wind_down`.
- ***Carica a fondo***: Bunzō insegna a «girare la chiave a tutto». Il cerchio prende il Karakuri, i compagni e
  la bambola, che è un alleato con le statistiche di A-18. Completa l'idea (la bambola lavora meglio) senza
  cambiarla.
- **Provvisorio**: nessuno. Senza `summon` il Karakuri non esce (come diceva la scheda della classe).

**Il simbolo** (SC-6), in `casa, ricamo 2` #e0c07c (ottone) sulla fascia. Un **anello vuoto**: l'ingranaggio.
Gli angoli vuoti sono i vani fra i denti.

```
. # # .
# . . #
# . . #
. # # .
```

**L'arma della via**: nessuna. Il Karakuri usa l'archibugio corto della classe. La sua cosa nuova è la bambola
(`alleato_karakuri`, scheda breve nella scheda della classe, §2.6; quella intera arriva con la card di `summon`).

**Pose ed espressioni.**

- `wind_doll` (sanzen): si accovaccia (anche e ginocchia piegate, il busto in avanti di 30°), la sinistra posa la
  bambola davanti al piede, la destra gira la chiave. L'avambraccio destro ruota intorno al gomito di 90° per tre
  volte. Le ruote dello zaino (`gear_big`, `gear_small`) girano veloci. Poi si rialza.
- `overwind` (maestria): la destra batte due volte sul fianco dello zaino, poi tutte e due le braccia in alto con
  le mani aperte. Le ruote girano al massimo; dal tubo di rame esce uno sbuffo (particelle).
- Espressioni: nel caricare **la lingua fra i denti**, gli occhi stretti sulla chiave; quando la bambola parte,
  **un sorriso** a bocca chiusa.

**I sistemi che chiede**: `summon` (AR-1, col tetto di SAR-1), `circle` con `affects: allies` (AR-2, CI-2).

### 2.2 Polvere Nera

**Chi è.** L'Artificiere della polvere. Ha lasciato le bambole agli altri e tiene due cose: l'**archibugio lungo**
(*tanegashima*) e le **bombe di coccio** (*horokubiya*), i vasetti di terracotta pieni di polvere e chiodi. Spara
poco e forte, e dove cade una bomba non resta in piedi nessuno. Ma solo i nemici: la prima regola della bottega è
che la polvere non tocca gli amici.

**La frase del maestro**: «La polvere non perdona: tienila lontana dagli amici.»

**Il gesto del maestro.** Bunzō accende un coccio con la pipa, lo fa rotolare sul pavimento verso il manichino e
si tappa le orecchie. Il coccio scoppia in uno sbuffo di fumo. Bunzō tossisce, ride e indica gli allievi, che
stanno tutti dietro di lui.

**Che cosa dà**:

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `damage` +5%, permanente | — | — |
| **Sanzen: *Horokubiya*** (`powder_bomb`) | `projectile`, portata 14 m, lento (indicativo 12 m/s), `radius` 0,3 | `enemies` | nessuno: il coccio porta il colpo | `circle`, raggio 2,5, `center` `impact`, `affects: enemies`; `damage` con `scale` 1,4 | 10 s |
| **Maestria: *Doppia carica*** (`double_charge`) | `projectile`, portata 25 m | `enemies` | `damage` con `scale` 2,2 | `self`; `dash` all'indietro di 3 m (il rinculo) | 16 s |

- **CI-2, i compagni**: il cerchio di *Horokubiya* ha `affects: enemies` e non può avere `all`. Il coccio vola
  dritto e **attraversa i compagni** (D-37): non scoppia addosso a un amico. Chi lancia non si ferisce (CI-8 vale
  solo per le abilità di gruppo, non per i danni).
- ***Doppia carica***: due cariche di polvere nella stessa canna. Il colpo è il più forte della classe e il rinculo
  lo spinge indietro: prende distanza, come chiede il ruolo D/C. Lo scatto è `dash` di SNZ-113 (CI-1).
- **Provvisori**: *Horokubiya* senza `circle` è `projectile` + `damage` con `scale` alto su un nemico (la scheda
  della classe); *Doppia carica* senza `then` è solo il colpo.
- **Polvere Nera non è il Sabotatore** (la scheda della classe): il Sabotatore nasconde, Polvere Nera scoppia.

**Il simbolo**, in `dungeon, ferro 2` #2a2b33 (nero carbone) sulla fascia: l'unico simbolo **scuro** della classe.
Una **bomba piena**, con la miccia in alto.

```
. . # .
. # # .
# # # #
. # # .
```

L'anello vuoto del Karakuri e la bomba piena di Polvere Nera: una sagoma vuota e una piena, una chiara e una scura.

**L'arma della via** (SC-7): **`arma_tanegashima`**, famiglia `firearm` (già nei `tags` della classe: non aggiunge
famiglie, ne dà un modello lungo).

- **Misure**: lunga **22** voxel (≈ 1,38 m), la fattura del `bajozutsu` (scheda della classe §2.3): cassa 2 × 2 × 17
  col calcio **dritto**, canna 1 × 1 che sporge di **9**, tre fasce di ferro 3 × 1 × 3, la serpentina sull'osso
  `serpentine`.
- **A riposo**: al **fianco destro** (`socket_fianco`, CI-5), **obliqua**: la bocca in basso e indietro a 45°, il
  calcio avanti sotto il gomito. Così non tocca terra (a 45° scende di circa 16 sotto il fianco).
- **La fa il Fabbro** (JI-4: ferro e canna). La città ne vende una di base.
- **Tavolozza**: cassa `campo base, legno 2` #8a5c39 e `legno 1` #664229; canna `città, ferro chiaro 1` #5b606b,
  bocca `dungeon, ferro 2` #2a2b33; fasce e serpentina `casa, ricamo 1` #c9a35a; miccia accesa `dungeon, fiamma 2`
  #ffa53a (emissiva); cordicella nella tinta dei vestiti.
- **La bomba** (`proiettile_horokubiya`, della scheda della classe): coccio 4 × 4 × 4 smussato di 1 in
  `città, terracotta 2` #95593e e `terracotta 3` #ad6c4b, miccia 1 × 2 × 1 in `dungeon, fiamma 2` #ffa53a. Esce
  dai sacchetti dello zaino: nessun modulo nuovo.

**Pose ed espressioni.**

- `throw_bomb` (sanzen): la destra pesca nel sacchetto dello zaino, il braccio destro sale dietro la testa
  (spalla da 0° a −150°) e lancia dall'alto (fino a +30°); la sinistra tiene l'archibugio basso. Il piede sinistro
  avanti.
- `double_charge` (maestria): come `shoot_gun`, ma il rinculo porta il busto indietro di 20° e la radice del corpo
  indietro col `dash`; il calcio sale sulla spalla. Fumo grande dalla bocca (particelle).
- Espressioni: al lancio **bocca aperta** (un grido), all'esplosione **occhi stretti** e viso girato di lato; nella
  *Doppia carica* **i denti stretti**, poi **un occhio chiuso** come nel Colpo di miccia.

**I sistemi che chiede**: `circle` con `center: impact` e `affects: enemies` (AR-2, CI-2), `then` (CI-3), `dash`
(CI-1). Nessuno è solo suo.

## 3. Paladino — Votato e Giudice

Maestra: **Gunnvor** (Nana), nel cortile del santuario dell'Ordine della Chiave. Colore della fascia: **bianco**,
proposta `campo base, fiori bianchi 3` #ece7dc. È l'unica fascia chiara: i suoi simboli sono **più scuri** della
fascia, non chiari.

**SPL-1 — La via «subito» del Paladino è il Giudice** (SC-2). *Sentenza* esce nella forma provvisoria della
scheda della classe (`melee_arc` + `damage` con `scale` alto); *Verdetto* usa `circle`, che il Paladino chiede
già per la Luce della soglia. L'unico pezzo nuovo è il moltiplicatore di grado (`rankScale`, SPL-4), un campo di
`damage` che si aggiunge dopo. Il Votato aspetta l'aggro (`taunt`, PL-2), che arriva col Guardiano.

### 3.1 Votato

**Chi è.** Il Paladino che ha fatto voto di tenere la soglia per gli altri. Non para davanti come il Guardiano: si
mette **in mezzo**, chiama su di sé i nemici di tutti i lati e tiene in piedi chi gli sta intorno. La sua mano
aperta è il segno di chi tende la mano a chi cade.

**La frase della maestra**: «Chi mi sta vicino torna a casa.»

**Il gesto della maestra.** Gunnvor pianta lo scudo a terra, si mette fra il manichino e l'allievo e gli tende
la mano sinistra aperta, all'indietro, senza voltarsi. Poi lo tira dietro lo scudo.

**Che cosa dà**:

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `max_health` +10%, permanente | — | — |
| **Sanzen: *Voto della soglia*** (`threshold_vow`) | `circle`, raggio 5, `center` `self` | `allies` | `modifier` `damage_reduction` +20% per 6 s | `circle`, raggio 6, `center` `self`, `affects: enemies`; `taunt` per 6 s | 20 s |
| **Maestria: *Mano aperta*** (`open_hand`) | `melee_arc`, portata 3, arco 120° | `allies` | `heal` grande (indicativo: un terzo della vita); `modifier` `damage_reduction` +10% per 4 s | — | 25 s |

- **Il Votato non è il Guardiano** (SPL-2): lo stesso sistema dell'aggro (`taunt`, PL-2) e lo stesso scudo
  (PL-1), ma un altro modo di tenere. Il Guardiano **para davanti** (*Scudo alzato*) e provoca chi ha di fronte;
  il Votato **non para**, provoca **tutto intorno** e dà difesa e cure a chi gli sta vicino. Il passivo è diverso:
  al Guardiano `damage_reduction`, al Votato `max_health`.
- ***Mano aperta*** cura forte chi gli sta davanti, compreso lui (CI-8). La Luce della soglia (classe) cura poco
  tutti intorno: una è larga e piccola, l'altra stretta e grande.
- **Provvisorio**: *Voto* senza aggro è `self` + `modifier` su `damage_reduction` (la scheda della classe).
  *Mano aperta* chiede solo `affects` (CI-2), che arriva col `circle`.

**Il simbolo**, in `campo base, foglie rosse 6` #d98b5d (rosa pesco) sulla fascia bianca. Una **mano aperta,
piena e verticale**: due dita e il pollice, il palmo, il polso.

```
# . # .
# # # #
# # # #
. # # .
```

**L'arma della via**: nessuna. Il Votato usa lo scudo e il martello della classe.

**Pose ed espressioni.**

- `vow` (sanzen): pianta lo scudo a terra (il braccio sinistro scende, il bordo dello scudo tocca il suolo davanti
  al piede sinistro), alza il martello sopra la testa con la destra; la chiave al collo si alza di 1 e brilla. Un
  cerchio caldo a terra (particelle in `città, vetro acceso 2` #f5c56b).
- `open_hand` (maestria): lo scudo si apre di lato (spalla sinistra +40° in fuori), il braccio destro si stende
  avanti all'altezza della spalla col palmo in avanti; il martello pende dalla mano, testa in giù.
- Espressioni: nel Voto **la bocca aperta**, un richiamo ai nemici, le sopracciglia basse; nella Mano aperta
  **il viso sereno**, gli occhi aperti verso chi cura.

**I sistemi che chiede**: `taunt` (PL-2, lo stesso del Guardiano), `circle` con `affects: allies` e `enemies`
(AR-2, CI-2), `then` (CI-3).

### 3.2 Giudice

**Chi è.** Il Paladino che giudica. Nei dungeon i nemici **salgono di grado** quando prendono le cose dei
caduti (Goblin, Veterano, Capo: RF-80). Per l'Ordine questo è un furto ai morti. Il Giudice cerca proprio
loro: più un nemico è salito, più forte lo colpisce.

**La frase della maestra**: «Più in alto sale, più forte cade.»

**Il gesto della maestra.** Gunnvor tiene il martello in orizzontale su due dita, come il giogo di una bilancia.
Sul manichino c'è l'elmo di un Goblin Capo. Lei lo guarda, toglie le dita e cala il martello dall'alto.

**Che cosa dà**:

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `damage` +5%, permanente | — | — |
| **Sanzen: *Sentenza*** (`sentence`) | `melee_arc`, portata 2,2, arco 70° | `enemies` | `damage` con `scale` 1,6 e `rankScale` (Veterano ×1,5, Capo ×2) | — | 12 s |
| **Maestria: *Verdetto*** (`verdict`) | `circle`, raggio 3,5, `center` `self` | `enemies` | `damage` con `scale` 0,8 e lo stesso `rankScale`; `modifier` `damage` −20% per 5 s | — | 18 s |

- ***Sentenza*** è un colpo solo e pesante; ***Verdetto*** porta il giudizio a tutti quelli intorno e li
  indebolisce. Il Giudice resta un tank: colpisce chi è salito di grado, non diventa un D.
- **Provvisorio**: *Sentenza* e *Verdetto* senza `rankScale` hanno solo lo `scale`.

**Il simbolo**, in `campo base, foglie ocra 2` #8e6f2c (cachi scuro) sulla fascia bianca. Una **bilancia
orizzontale e vuota in basso**: il fulcro, il giogo, i due fili.

```
. # # .
# # # #
# . . #
# . . #
```

La mano del Votato è piena e verticale; la bilancia del Giudice è larga e vuota sotto.

**L'arma della via**: nessuna. Il Giudice usa il martello della classe (o la spada).

**Pose ed espressioni.**

- `sentence` (sanzen): le due mani sul manico, il martello sale sopra la testa (spalle −160°), un piccolo salto
  (radice +4) e cala dritto; lo scudo resta sulla schiena del braccio sinistro, di piatto. Un lampo in
  `città, oro 3` #f3cd74 sul colpo (particelle).
- `verdict` (maestria): un ginocchio a terra (il destro), il martello batte il suolo davanti; un anello di luce
  in `città, oro 3` #f3cd74 si allarga a terra.
- Espressioni: prima del colpo **gli occhi fissi e la bocca chiusa**, nessun sorriso; nel Verdetto **gli occhi
  chiusi** un attimo, poi aperti.

**I sistemi che chiede**: il **danno secondo il grado** (`rankScale`, solo suo, SPL-4); `circle` con
`affects: enemies` (AR-2).

## 4. Negromante — Signore delle Ossa e Mietitore

Maestra: **Maelis** (Elfa), nel cimitero della città, fra le lanterne di pietra. Colore della fascia: **viola
glicine** `campo base, fiori viola 3` #7d5ba0 (CI-6).

**SNG-1 — La via «subito» del Negromante è il Mietitore** (SC-2). *Marchio* si fa coi dati di oggi
(`projectile` + `modifier`). *Raccolto* esce nella forma provvisoria della scheda della classe (`melee_arc` +
`damage`, senza cura); la cura arriva con `then` (CI-3), lo stesso del Passo indietro e del Patto di sangue, e
con un campo nuovo (`repeatPerHit`, SNG-4). Il Signore delle Ossa aspetta `summon`.

### 4.1 Signore delle Ossa

**Chi è.** Il custode delle lanterne che chiama i soldati senza nome. Nei dungeon ci sono i fanti di guerre
dimenticate, ancora col loro cappello di coccio. Lui li chiama per nome, uno alla volta, da un registro dei morti
(*kakochō*); loro combattono un'ultima volta e poi si sbriciolano, liberi.

**La frase della maestra**: «Chi ricorda i morti non resta mai solo.»

**Il gesto della maestra.** Maelis apre il registro e canta un nome a bassa voce. Alza la lanterna sopra una
tomba di pietra: dalla terra sale uno scheletro col cappello rotto, si inchina a lei, colpisce il manichino una
volta e si sbriciola.

**Che cosa dà**:

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `damage_reduction` +5%, permanente: le ossa gli fanno da muro | — | — |
| **Sanzen: *Alzati*** (`raise_skeleton`) | `self` | — | `summon`: `species` `skeleton_soldier` (modello `alleato_scheletro`), `count` 1, `durationSeconds` 15 | — | 25 s |
| **Maestria: *Schiera dei senza nome*** (`raise_rank`) | `self` | — | `summon`: la stessa specie, `count` 2, `durationSeconds` 10 | — | 40 s |

- **Il tetto** è SAR-1: al più due scheletri; *Schiera* spegne il più vecchio se serve. Chi ha l'uribō ne alza uno.
- **Lo scheletro** segue e attacca il nemico colpito dal padrone (AR-1); usa le animazioni comuni (scheda della
  classe, §4.6). Si spegne con `death`, poi si sbriciola senza corpo.
- **Provvisorio**: nessuno. Senza `summon` il Signore delle Ossa non esce.

**Il simbolo**, in `città, vortice 4` #8fd9cf (verde acqua, il fuoco fatuo) sulla fascia viola. Un **teschio
pieno**: la calotta, le orbite in un buio solo, la mascella.

```
. # # .
# # # #
# . . #
. # # .
```

**L'arma della via** (SC-7, SNG-2): **`arma_kakocho`**, il registro dei morti dei templi, piegato a fisarmonica
(*orihon*). Famiglia `grimoire`, già della classe: **non aggiunge un tag**. Cambia l'aspetto e il danno, come
vuole SC-7; l'abilità si usa anche col grimorio di base o a mani vuote (CI-4).

- **Misure**: chiuso **4 × 7 × 2**: due copertine di legno laccato 4 × 7 × 1 e, in mezzo, la striscia delle
  pagine. Sulla copertina davanti una **targhetta** 2 × 4 × 1 in rilievo.
- **Le ossa**: `book_cover` (come il grimorio: pivot sul dorso, si apre) e `fold`, la striscia delle pagine,
  **4 × 12 × 1**, pivot sul bordo basso del libro: nel lancio **cade in giù di 90°** e pende aperta, come un
  registro srotolato. È una parte rigida: non si piega a pezzi.
- **Pivot** al centro del dorso, sul `socket_mano_arma`, come il grimorio. A riposo al fianco destro
  (`socket_fianco`) con la catena del grimorio.
- **Lo fa il Falegname** (JI-4: copertine di legno; le pagine sono carta, che non è un materiale di nessun job).
  La città ne vende uno di base.
- **Tavolozza**: copertine `dungeon, legno scuro 1` #3a2a22, targhetta `casa, ricamo 1` #c9a35a, pagine
  `casa, cera 2` #ece2c2 con i nomi in punti `dungeon, ferro 1` #1b1c22.

**SNG-3 — Lo scheletro porta la tinta del padrone.** Al modello `alleato_scheletro` (scheda della classe) si
aggiunge il **laccio del cappello**: due righe 1 × 3 × 1, una per lato, dalla tesa del *jingasa* sotto la
mandibola, nella tinta dei vestiti del padrone (la voce `tinta, principale` #d2d2d8, colorata come la veste della
bambola). Senza, in coop due Signori delle Ossa non distinguono i propri scheletri.
Colori dello scheletro da `tavolozza.json`: ossa `casa, cera 1` #d8cba6 e `cera 2` #ece2c2, orbite
`dungeon, soffitto 1` #1d1d25 col punto `città, pozione verde 2` #79c765 (emissivo), cappello
`città, terracotta 1` #7c4a35.

**Pose ed espressioni.**

- `raise_dead` (sanzen): il braccio sinistro alza la lanterna sopra la testa (spalla −160°), la destra tiene il
  registro aperto con la striscia `fold` che pende; la testa si piega su un lato, come chi ascolta. Lo scheletro
  sale da terra con un'animazione sua nuova, `rise` (la radice da −36 a 0 in mezzo secondo, le braccia avanti).
- `raise_rank` (maestria): la lanterna fa un giro intero davanti al corpo (spalla sinistra, un cerchio
  verticale), poi si ferma alta. Due `rise` insieme, ai due lati.
- Espressioni: nel chiamare **la bocca socchiusa** (canta), gli occhi bassi sul registro; quando lo scheletro si
  sbriciola, **un mezzo inchino** della testa e gli occhi chiusi.

**I sistemi che chiede**: `summon` (AR-1, col tetto di SAR-1); un'animazione `rise` per l'alleato.

### 4.2 Mietitore

**Chi è.** Il custode delle lanterne che miete. La falce è quella del riso, cresciuta fino all'altezza di un
uomo; in cima pende la lanterna. Il Mietitore prende un po' di vita a ogni nemico che falcia e segna chi deve
cadere per primo. Non è il Signore delle Ossa: non chiama nessuno, fa da solo.

**La frase della maestra**: «Quello che mieti ti tiene in piedi.»

**Il gesto della maestra.** Maelis fa passare la falce bassa sull'erba alta fra le tombe: l'erba cade in un
arco, la lanterna in cima alla falce si alza di colpo. Lei respira a fondo, come dopo una corsa, e sorride.

**Che cosa dà**:

| | Forma | `affects` | Effetti | `then` | Ricarica |
|---|---|---|---|---|---|
| **Passivo** | — | — | `modifier` `max_health` +10%, permanente: combatte vicino, con la falce | — | — |
| **Sanzen: *Raccolto*** (`harvest`) | `melee_arc`, portata 2,6, arco 160° | `enemies` | `damage` con `scale` 1,1 | `self`; `heal` piccolo e fisso (indicativo: 4% della vita massima), con `repeatPerHit`: una volta per nemico colpito, **al più 3**; nessun nemico, nessuna cura | 8 s |
| **Maestria: *Marchio*** (`mark`) | `projectile`, portata 18 m | `enemies` | `modifier` `damage_reduction` −15% per 6 s (il nemico subisce di più) | — | 12 s |

**SNG-4 — Il drenaggio non rende inutili le pozioni.**

- **La cura è fissa**, non una parte del danno: non cresce con l'arma, coi pasti o con le rune. Correggo così la
  scheda della classe (§0, riga 3).
- **Ha un tetto per colpo** (tre nemici) e una **ricarica**: al massimo circa il 12% della vita ogni 8 secondi,
  e solo se il Mietitore è **in mezzo ai nemici**.
- **Cura solo lui**: non è una cura di gruppo e non toglie il posto alla Miko o al Votato.
- **Una pozione** cura molto, subito e anche lontano dai nemici. Il drenaggio tiene in piedi in una mischia
  lunga, non salva da un colpo grosso: le due cose servono in momenti diversi.
- **Il campo nuovo**: `repeatPerHit` (con il suo massimo) sul secondo tempo. È il solo pezzo del drenaggio che
  non c'è già in `then` (CI-3) e `heal`.

- ***Marchio*** si fa coi dati di oggi: la maledizione è un `modifier` negativo sul nemico (CI §1.1).
- **Provvisorio**: *Raccolto* senza `then` è solo il colpo (la scheda della classe).

**Il simbolo**, in `città, pozione viola 3` #c9a4f2 (lavanda chiara) sulla fascia viola. Una **falce in
diagonale, vuota**: la lama in alto che cade a sinistra, l'asta che scende in obliquo.

```
# # # .
# . . #
. . # .
. # . .
```

Il teschio è pieno e dritto; la falce è vuota e storta.

**L'arma della via** (SC-7, SNG-5): **`arma_falce`**, famiglia **`scythe`**, che il Mietitore **aggiunge** ai
`tags` del Negromante. Le misure sono quelle della scheda della classe (§4.6): asta **30**, sezione 1 × 1, due
prese fasciate; lama **12** in tre tratti curvi, sezione 1 × 3, perpendicolare in cima.

- **Pivot** sulla presa bassa, sul `socket_mano_arma`; la mano sinistra sulla presa alta (a due mani).
- **La lanterna** (SNG-5) pende dall'attacco della lama: **è un modulo delle armi del Negromante**, non solo del
  grimorio. In combattimento è in cima alla falce; **a riposo** la falce va sul `socket_arma_riposo` (schiena,
  lama in alto) e la lanterna sul **`socket_fianco`**, libero perché il grimorio non c'è.
- **La fa il Fabbro** (JI-4: la lama). La città ne vende una di base.
- **Tavolozza**: asta `dungeon, legno scuro 2` #4a362b, prese `casa, cuoio 2` #653f28, lama `città, ferro chiaro 3`
  #939aa5 e filo `ferro chiaro 4` #b4bac3 (finché non c'è il grigio acciaio di CI-7).

**Pose ed espressioni.**

- `idle_scythe`: la guardia del Negromante con la falce. Busto un po' curvo, la falce **dritta** davanti alla
  spalla destra, lama in alto e in avanti; la lanterna dondola in cima (l'osso `lantern` della classe).
- `harvest` (sanzen): torsione del busto a destra (−60° intorno all'asse verticale), poi la falce passa **bassa**
  da destra a sinistra (160°), le gambe larghe e piegate. Dai nemici colpiti salgono fiammelle in
  `città, pozione verde 2` #79c765 verso la lanterna (particelle).
- `mark` (maestria): le due mani spingono la falce avanti, la lanterna in punta; la fiamma salta di 1 in alto e
  parte il fuoco fatuo.
- Espressioni: nel Raccolto **la bocca aperta** in un respiro, poi **un sorriso** stanco quando la cura arriva;
  nel Marchio **lo sguardo fisso** sul bersaglio, un occhio un po' più stretto.

**I sistemi che chiede**: il **drenaggio** come `then` (CI-3) + `heal` con `repeatPerHit` (SNG-4); la famiglia
`scythe`. *Marchio* nessuno.

## 5. I sistemi, in breve

| Sistema (nome di CLASSI-INSIEME) | Chi lo chiede qui | È nuovo? |
|---|---|---|
| `summon` (AR-1) | Karakuri, Signore delle Ossa | condiviso (con Cacciatore, Evocatore, uribō); qui il **tetto** SAR-1 |
| `circle` (AR-2) | Polvere Nera, Karakuri, Votato, Giudice | condiviso; qui il campo **`center`** (`self`/`impact`), che AR-2 descrive senza nome |
| `affects` (CI-2) | tutte le forme non `self` | condiviso |
| `then` (CI-3) | Polvere Nera, Votato, Mietitore | condiviso |
| `dash` (CI-1) | Polvere Nera (*Doppia carica*) | condiviso (SNZ-113) |
| `taunt` (PL-2) | Votato | condiviso col Guardiano |
| Danno per grado | Giudice | solo suo: il campo **`rankScale`** di `damage` (SPL-4) |
| Drenaggio | Mietitore | solo suo: il campo **`repeatPerHit`** di `then` (SNG-4) |
| Animazione `rise` | lo scheletro | modello, non sistema |

Tre nomi sono nuovi e li dichiaro (SC-8): `center`, `rankScale`, `repeatPerHit`. Il tetto degli alleati è un
parametro (`maxAlliesPerPlayer`), non un sistema.

## 6. Che cosa serve, in pratica

1. **Game designer**: i numeri delle dodici abilità e dei sei passivi; il livello della maestria; il tetto di
   SAR-1; la vita e il danno di `karakuri_doll` e `skeleton_soldier` in `specie.json`; le sottoclassi in
   `classi.json` (`subclasses`); le armi `arma_tanegashima`, `arma_kakocho`, `arma_falce` in `oggetti.json`, con le
   ricette di Fabbro e Falegname.
2. **Voxel artist**: `arma_tanegashima`, `arma_kakocho` (ossa `book_cover`, `fold`), `arma_falce` (con l'attacco
   della lanterna), il laccio di `alleato_scheletro`; le animazioni `wind_doll`, `overwind`, `throw_bomb`,
   `double_charge`, `vow`, `open_hand`, `sentence`, `verdict`, `raise_dead`, `raise_rank`, `idle_scythe`,
   `harvest`, `mark` e `rise` dello scheletro; i sei simboli 4 × 4 e la nappa (SC-5).
3. **Architetto**: i campi `center`, `rankScale`, `repeatPerHit`; il tetto degli alleati; la lanterna come modulo
   di più armi (SNG-5).
4. **Developer Godot**: il cambio di socket della lanterna fra falce e fianco; la tinta del padrone sugli alleati.

## 7. I colori

Tutti da `gioco/asset/modelli/tavolozza.json`.

| Parte | Voce | Colore |
|---|---|---|
| Fascia dell'Artificiere (proposta) | `campo base, legno 2` | #8a5c39 |
| Simbolo e nappa del Karakuri (ottone) | `casa, ricamo 2` | #e0c07c |
| Simbolo e nappa di Polvere Nera (nero carbone) | `dungeon, ferro 2` | #2a2b33 |
| Fascia del Paladino (proposta) | `campo base, fiori bianchi 3` | #ece7dc |
| Simbolo e nappa del Votato (rosa pesco) | `campo base, foglie rosse 6` | #d98b5d |
| Simbolo e nappa del Giudice (cachi scuro) | `campo base, foglie ocra 2` | #8e6f2c |
| Fascia del Negromante (CI-6) | `campo base, fiori viola 3` | #7d5ba0 |
| Simbolo e nappa del Signore delle Ossa (verde acqua) | `città, vortice 4` | #8fd9cf |
| Simbolo e nappa del Mietitore (lavanda) | `città, pozione viola 3` | #c9a4f2 |
| Ottone delle armi | `casa, ricamo 1` | #c9a35a |
| Miccia accesa (emissiva) | `dungeon, fiamma 2` | #ffa53a |
| Legno dell'archibugio | `campo base, legno 2` · `legno 1` | #8a5c39 · #664229 |
| Canna, bocca | `città, ferro chiaro 1` · `dungeon, ferro 2` | #5b606b · #2a2b33 |
| Coccio della bomba | `città, terracotta 2` · `terracotta 3` | #95593e · #ad6c4b |
| Copertine del kakochō, pagine, nomi | `dungeon, legno scuro 1` · `casa, cera 2` · `dungeon, ferro 1` | #3a2a22 · #ece2c2 · #1b1c22 |
| Ossa dello scheletro, orbite, cappello | `casa, cera 1` · `cera 2` · `dungeon, soffitto 1` · `città, terracotta 1` | #d8cba6 · #ece2c2 · #1d1d25 · #7c4a35 |
| Fuoco fatuo (emissivo) | `città, pozione verde 2` | #79c765 |
| Asta e prese della falce | `dungeon, legno scuro 2` · `casa, cuoio 2` | #4a362b · #653f28 |
| Lama della falce (in attesa di CI-7) | `città, ferro chiaro 3` · `ferro chiaro 4` | #939aa5 · #b4bac3 |
| Luce del Voto; lampo e anello del Giudice | `città, vetro acceso 2` · `città, oro 3` | #f5c56b · #f3cd74 |
| Tinta del padrone (laccio, veste) | `tinta, principale` | #d2d2d8 |

## 8. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SAR-1** | **Tetto degli alleati**: al più **due per giocatore**, da ogni fonte (otto in coop a quattro). Uno di troppo spegne il più vecchio chiamato da un'abilità; l'uribō non si spegne mai. Ogni alleato porta la tinta del padrone e non ferisce i compagni |
| **SAR-2** | La via «subito» dell'Artificiere è **Polvere Nera**; il Karakuri esce con `summon` |
| **SAR-3** | **Karakuri**: passivo `max_health`; *Bambola da guardia* (`summon` di `karakuri_doll`, una sola); maestria *Carica a fondo* (`circle` sugli alleati, più `damage`, bambola compresa). Frase «Chi carica bene non combatte da solo». Simbolo: anello vuoto in ottone |
| **SAR-4** | **Polvere Nera**: passivo `damage`; *Horokubiya* (`projectile` e poi `circle` con `center: impact`, solo nemici); maestria *Doppia carica* (colpo forte e `dash` all'indietro). Frase «La polvere non perdona: tienila lontana dagli amici». Simbolo: bomba piena in nero carbone |
| **SAR-5** | **`arma_tanegashima`** (22 voxel, famiglia `firearm`, del Fabbro) a riposo **al fianco destro, obliqua** (CI-5), non sopra lo zaino |
| **SPL-1** | La via «subito» del Paladino è il **Giudice**; il Votato esce con `taunt` |
| **SPL-2** | **Votato**: passivo `max_health`; *Voto della soglia* (`circle` alleati con `damage_reduction`, poi `circle` nemici con `taunt`); maestria *Mano aperta* (cura forte davanti). **Provoca tutto intorno e non para**; il Guardiano para davanti. Stesso `taunt`, stesso scudo. Frase «Chi mi sta vicino torna a casa». Simbolo: mano aperta piena |
| **SPL-3** | **Giudice**: passivo `damage`; *Sentenza* (colpo pesante col grado del nemico); maestria *Verdetto* (cerchio, grado e nemici indeboliti). Frase «Più in alto sale, più forte cade». Simbolo: bilancia vuota in basso |
| **SPL-4** | Il **danno per grado** è un campo di `damage`, **`rankScale`** (Veterano, Capo), solo del Giudice |
| **SPL-5** | La fascia bianca del Paladino ha i simboli **più scuri** della fascia |
| **SNG-1** | La via «subito» del Negromante è il **Mietitore**; il Signore delle Ossa esce con `summon` |
| **SNG-2** | **Signore delle Ossa**: passivo `damage_reduction`; *Alzati* (uno scheletro); maestria *Schiera dei senza nome* (due, più brevi), nel tetto di SAR-1. Frase «Chi ricorda i morti non resta mai solo». Simbolo: teschio pieno. Arma della via **`arma_kakocho`** (4 × 7 × 2, striscia `fold` 4 × 12 × 1, del Falegname), famiglia `grimoire`: **non aggiunge un tag** |
| **SNG-3** | Lo scheletro porta un **laccio del cappello** nella tinta del padrone; sale con l'animazione `rise` |
| **SNG-4** | **Mietitore**: passivo `max_health`; *Raccolto* con il **drenaggio fisso** (`then` + `heal`, una volta per nemico colpito, al più tre, campo `repeatPerHit`); maestria *Marchio* (coi dati di oggi). Frase «Quello che mieti ti tiene in piedi». Simbolo: falce vuota in diagonale. Il drenaggio non cresce col danno e cura solo lui |
| **SNG-5** | La **lanterna è un modulo delle armi del Negromante** (grimorio, kakochō, falce): in cima alla falce in combattimento, sul `socket_fianco` a riposo. La falce (`scythe`, del Fabbro) aggiunge la famiglia ai `tags` |

## 9. Dubbi

1. **SC-2 e il Giudice**: `rankScale` è un campo nuovo, anche se piccolo. Se il Game designer lo conta come un
   sistema, nessuna via del Paladino è «subito» in senso stretto; il Giudice resta la più vicina, perché esce
   intero nella forma provvisoria.
2. **SC-2 per Polvere Nera e Mietitore**: escono nella forma provvisoria con SNZ-20; `circle`, `then` e `dash`
   arrivano con altre classi (Paladino, Miko, Taiko, Arciere), non con l'Artificiere o il Negromante.
3. **Il tetto di SAR-1 e l'uribō**: JOB-INSIEME (§10.3) e la scheda dell'Allevatore lasciano aperto «due animali
   per giocatore». SAR-1 li ammette (uribō e compagno del Cacciatore stanno nei due posti).
4. **Gli scheletri sono alti 36**, come un eroe: in coop con due Signori delle Ossa sono quattro figure piene in
   più. Il laccio e il fuoco verde negli occhi aiutano; se non basta, la scheda intera dello scheletro (card di
   `summon`) può farlo più curvo o più basso.
5. **Il colore della fascia** di Artificiere e Paladino è una mia proposta dentro le tinte di CI-6 («marrone
   legno», «bianco»): lo fissa il Voxel artist.
