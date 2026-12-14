# Sottoclassi — Monaco e Onmyoji

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** «subito» vuol dire passivo e sanzen fatti con ciò che c'è o in forma provvisoria, la maestria può aspettare (SI-1); al più 2 alleati evocati per giocatore (SI-5); i sistemi e le statistiche prendono i nomi unici della tabella §4, in snake_case (SI-6); i colori mancanti vanno nella card unica della tavolozza (SI-7).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.**
>
> Questa scheda sviluppa le quattro sottoclassi di `PERSONAGGI-MONACO-ONMYOJI.md` (approvata il 13/12/2026): le
> righe di §2.6 e §3.6, e le decisioni MO-8, MO-9, ON-6 … ON-10. Valgono le regole comuni **SC-1 … SC-8** di
> `PERSONAGGI-SOTTOCLASSI.md`, che qui cito e non riscrivo. Valgono anche **CI-1 … CI-8**
> (`PERSONAGGI-CLASSI-INSIEME.md`), **JI-4** e **JI-6** (`PERSONAGGI-JOB-INSIEME.md`), A-18 e T-052 di
> `docs/ARCHITETTURA.md`.
>
> I **numeri** sono del Game designer: quelli qui sotto sono **indicativi**. Gli ID sono **proposti**. Le misure
> sono in voxel da 1/16 m. Ogni colore è in `gioco/asset/modelli/tavolozza.json`, col suo nome fra parentesi.
> Le decisioni sono **SMO-1 … SMO-9** (Monaco) e **SON-1 … SON-11** (Onmyoji), in §6.

## 0. Che cosa correggo della scheda della classe, e perché

| Dove | Prima | Ora | Perché |
|---|---|---|---|
| MO-8, §2.6 | il *tekko* sul socket `mano` | il *tekko* sul **`socket_mano_arma`** | `mano` è un socket **del corpo** per i segni (CI §3, JI-6): ha già gli strati classe +1 e job +2. Il *tekko* è un'arma: si perde morendo e sta dove sta l'arma impugnata |
| MO-8 | il Pugno di Ferro «lascia il bastone» | nei dati **aggiunge** `fist` e **tiene** `staff` | SC-7: una via aggiunge una famiglia d'armi, non la toglie. «Lascia il bastone» resta la fantasia, non una regola |
| §3.7, ON-10 | colori fuori tavolozza (`O` #e39a45, `G` #9ac563, #ce925d, #765240, l'azzurro dei Kappa) | i toni più vicini **della tavolozza** (§4.4) | la tavolozza oggi ha l'arancio della fiamma e l'azzurro del vortice: **ON-10 si chiude** senza colori nuovi |
| §3.8 | occhi dello shikigami in `k` #3d303c, bacchetta #765240 · #674743 | occhi #2b2f3a, bacchetta #8a5c39 · #664229 | `k`, `scuro` e quei bruni non sono in `tavolozza.json` |
| §2.6, MO-8, MO-9 | il pugno in `k` e la spirale in `scuro` | simboli **in chiaro** | SC-6 e CI-6: il simbolo si disegna in chiaro sulla fascia della classe |

## 1. Che cosa c'è e che cosa serve

Oggi le abilità hanno le forme `self` e `melee_arc`; l'architettura dà per la MVP anche `circle` e `projectile`
(§11.3). Gli effetti sono `damage` (con `scale`), `heal` (con `amount`) e `modifier` (`stat`, `kind` `add` o
`multiply`, `value`, `durationSeconds`); l'architettura aggiunge `knockback` e `dash`. La velocità è `moveSpeed`
(SNZ-115). Nei frammenti di dati qui sotto `affects` sta nel `targeting`, come chiede CI-2; dove manca vale
`enemies`.

Il passivo (SC-1) è una voce dei `modifiers` della sottoclasse in `classi.json` (T-052): un `modifier` senza
durata, con la fonte «sottoclasse» di A-18. Un esempio della forma, che T-052 fissa:

```json
{ "id": "wind_way", "chooseLevel": 0, "masteryLevel": 0,
  "modifiers": [ { "stat": "moveSpeed", "kind": "multiply", "value": 0.05 } ],
  "abilities": ["wind_step"], "masteryAbilities": ["wind_whirl"], "addTags": [] }
```

I livelli restano a 0: li sceglie il Game designer.

## 2. Monaco

Il maestro è **Sekishū**, l'Iwabito del tempio di pietra (MO-1). Siede sotto la campana e **non si alza mai**:
i suoi gesti si fanno con le mani e con la campana. La fascia è **ocra** (`campo base, foglie ocra 3` #aa8737,
in ombra `foglie ocra 2` #8e6f2c), il colore della classe (CI-6).

### 2.1 Pugno di Ferro (`iron_fist`)

**Chi è.** Il Monaco che ha capito che l'arma vera è il corpo. Mette un anello di ferro sulle nocche della destra
e va **contro** il colpo invece di schivarlo. Chi lo colpisce da vicino si fa male. È la metà T del Monaco.

**La frase del maestro (SC-4):** «Chi colpisce la montagna si rompe la mano.»

**Il gesto del maestro.** Sekishū chiude il pugno destro e lo posa, piano, sulla pietra della campana. La campana
suona a lungo; la sua mano non si muove. Posa: `upper_arm_r` −70° in x, `forearm_r` −20°, il pugno fermo.

**Le tre cose (SC-1).**

| Che cosa | Nome | Forma e `affects` | Effetti | `then` |
|---|---|---|---|---|
| Passivo | — | — | `modifier` `damageReduction` `add` +1, permanente | — |
| Abilità del sanzen | *Corpo di ferro* (`iron_body`) | `self` | `modifier` `damageReduction` `add` +4 per 5 s; `modifier` **`damageReturn`** `add` 0,3 per 5 s | no |
| Abilità della maestria | *Rintocco della campana* (`bell_toll`) | `melee_arc`, 160°, portata 3 m, `affects: enemies` | `damage` `scale` 0,6; `modifier` `damageReduction` `add` −3 per 6 s | no |

- **Corpo di ferro** è più forte e più corto del Respiro del tempio, e senza cura: il Monaco resta in piedi, non
  torna in piedi. Ricarica indicativa 14 s.
- **Il danno restituito** (CI §2, «restano di una sola classe») lo propongo come **statistica**, `damageReturn`:
  la frazione del colpo subito in mischia che torna a chi l'ha dato, dopo la riduzione. Così basta un
  `modifier`, senza un effetto nuovo; serve solo la regola nel calcolo del danno. Il colpo restituito **non si
  restituisce** a sua volta (niente rimbalzi fra due Pugni di Ferro). Vale solo per i colpi `melee_arc`.
- **Provvisorio**, finché `damageReturn` non c'è: solo il primo `modifier`, come dice già §2.6.
- **Rintocco della campana**: il pugno destro batte a terra e l'onda va **davanti**, larga. Poco danno, ma i
  nemici colpiti **si incrinano**: per qualche secondo subiscono di più, da tutti. È diverso dalla Ventata
  dell'Onmyoji, che fa **fare** meno male, e dal Colpo del palmo, che colpisce **uno solo**. Ricarica 12 s.

**Il simbolo (SC-6).** Il **pugno chiuso**: sagoma **piena e compatta**. In `città, ferro chiaro 4` #b4bac3.

```
. # # .
# # # #
# # # #
# # # .
```

La nappa della maestria (SC-5) è dello stesso grigio ferro.

**L'arma della via (SC-7): il *tekko* (`iron_tekko`, modello `arma_tekko`).** Famiglia **`fist`**, aggiunta ai
`tags` del Monaco.

- **Che cos'è**: una barra di ferro sulle nocche, con una presa dentro il pugno. Solo nella **destra**: il pugno
  di ferro è il destro, il sinistro resta fasciato. Si vede subito, anche nei `jab` alternati.
- **Misure**: barra **4 × 2 × 1** (larga come la mano, alta 2, spessa 1) davanti alle nocche; due **borchie**
  1 × 1 × 1 sulla faccia davanti, alle colonne 1 e 4, nella riga alta: i due bordi sporgono, il centro è liscio.
  La presa 2 × 1 × 1 sta dentro la mano e non si vede.
- **Dove**: `socket_mano_arma`, col pivot al centro della presa. Fuori dalla mano fasciata: le bende (classe,
  +1) e il segno del job (+2) di JI-6 restano sotto; la barra sta **davanti** alle nocche, a +3, e copre solo la
  faccia davanti.
- **Colori**: barra `città, ferro chiaro 3` #939aa5, in ombra `ferro chiaro 2` #757b87; borchie `ferro chiaro 4`
  #b4bac3.
- **Chi lo fa (JI-4)**: è metallo, quindi il **Fabbro**. La città vende un *tekko* grezzo, di base.
- **Senza tekko** (CI-4) il Pugno di Ferro usa tutto lo stesso, con meno danno. Col *tekko* l'attacco base resta
  `jab_left` e `jab_right` alternati: per la famiglia `fist` l'animazione del colpo è quella a mani nude (MO-5).

**Pose ed espressioni.**

- `iron_body`: le braccia si incrociano davanti al petto, i pugni chiusi (`upper_arm_*` −50° in x e 30° verso
  dentro in z, `forearm_*` −90° in x); il `torso` scende in avanti di 5°. Finché dura, ogni tanto tre scaglie
  1 × 1 × 1 `ferro chiaro 3` appaiono attorno alle spalle e spariscono. Quando restituisce un colpo, due
  scintille `dungeon, fiamma 3` #ffcf62 (emissive) saltano dal punto colpito.
- `bell_toll`: le gambe di `crouch_idle` (comune), il `torso` avanti di 30°, il braccio destro scende dritto a
  terra (`upper_arm_r` −20° in x, `forearm_r` 0°), il pugno sul suolo. A terra un'onda di lastre 2 × 1 × 1
  `città, pietra chiara 3` #9c9286 che appaiono a file davanti, una fila dopo l'altra, e spariscono.
- **Espressioni**: in *Corpo di ferro* i **denti stretti** (`mod_bocca_ghigno` chiuso) e le sopracciglia basse;
  nel *Rintocco* la bocca aperta del *kiai*.

**I sistemi che chiede (SC-8).** Il **danno restituito** (CI §2), come statistica `damageReturn`; la famiglia
`fist` (CL-2). La forma `melee_arc` e il `modifier` sul nemico colpito ci sono già (CI §1.1).

### 2.2 Via del Vento (`wind_way`)

**Chi è.** Il Monaco che **non è dove lo cerchi**. Scivola di lato, gira attorno al nemico col bastone e colpisce
mentre l'altro si volta. È la metà D del Monaco, la più veloce.

**La frase del maestro (SC-4):** «Non c'è pugno che prenda il vento.»

**Il gesto del maestro.** Sekishū apre la mano sinistra: sul palmo c'è una foglia secca. Ci soffia sopra; la
foglia gira una volta attorno alla campana e gli torna sul palmo. Posa: `upper_arm_l` −40° in x, `forearm_l`
−70°, il palmo in su; la testa si piega di 10° verso la mano. La foglia è 1 × 1 × 2 in `campo base, foglie
arancio 4` #cf7a35.

**Le tre cose (SC-1).**

| Che cosa | Nome | Forma e `affects` | Effetti | `then` |
|---|---|---|---|---|
| Passivo | — | — | `modifier` `moveSpeed` `multiply` +0,05, permanente | — |
| Abilità del sanzen | *Passo del vento* (`wind_step`) | `self` | **`dash`** di lato, 3 m; `modifier` `damage` `multiply` +0,25 per 4 s | no |
| Abilità della maestria | *Turbine* (`wind_whirl`) | `circle`, raggio 2,4 m attorno a sé, `affects: enemies` | `damage` `scale` 1,3 | no |

- **Passo del vento**: lo **scatto come effetto**, col nome unico **`dash`** (CI §2), lo stesso del Passo
  indietro dell'Arciere e del Taglio di passaggio dello Spadaccino; cambia solo la direzione nei dati
  (`"direction": "strafe"`: il lato verso cui ci si muove; da fermi, a sinistra). Scatto e `modifier` vanno
  **tutti e due a chi lo usa**, quindi non serve `then`. Ricarica indicativa 7 s.
- Se lo scatto di SNZ-113 rende **intoccabili per un attimo**, lo fa anche qui; se no, la via funziona lo stesso:
  non è un sistema in più.
- **Turbine**: il bastone gira attorno al Monaco e colpisce tutti intorno. Si lega al Passo: scatti di lato,
  entri, giri col danno alzato. Ricarica 9 s. **Provvisorio**, finché `circle` non c'è: `melee_arc` a 360°
  (AR-2).
- **Arma della via**: nessuna. Tiene il bastone della classe (`oak_staff`), che nel Turbine si vede meglio.

**Il simbolo (SC-6).** La **spirale del vento**: sagoma **vuota e aperta**, l'opposto del pugno. In `campo base,
fiori bianchi 4` #faf6ee.

```
# # # #
. . . #
. # . #
. # # #
```

La nappa della maestria è dello stesso bianco.

**Pose ed espressioni.**

- `wind_step`: lo spostamento lo fa il gioco; l'animazione inclina il `torso` di 20° verso il lato dello scatto,
  le braccia aperte e basse (`upper_arm_*` 40° in fuori in z), il bastone orizzontale nella destra. Dietro restano
  tre strisce 1 × 1 × 3 `fiori bianchi 4` lungo la traccia, che spariscono. Finché il danno è alzato, un cubetto
  bianco gira attorno a ogni polso.
- `wind_whirl`: il braccio destro alto e di lato (`upper_arm_r` −90° in z), il bastone **orizzontale** gira di
  720° in y attorno alla mano (il pivot è già al centro, MO-6); il `torso` ruota di 30° e torna. A mani nude: le
  due braccia aperte, il `torso` ruota di 90° e torna. A terra un anello di cubetti `fiori bianchi 3` #ece7dc.
- **Espressioni**: nel *Passo* gli **occhi aperti** e un **mezzo sorriso**; nel *Turbine* gli **occhi stretti** e la
  bocca chiusa.

**I sistemi che chiede (SC-8).** Lo **scatto come effetto** (`dash`, CI §2, in comune con Arciere e Spadaccino);
la **velocità** come statistica (SNZ-115), che la classe chiede già (CL-6); la forma `circle` (AR-2), con un
provvisorio di oggi.

### 2.3 La sottoclasse «subito» del Monaco (SC-2)

**Via del Vento.** Usa `dash`, che c'è già nell'elenco degli effetti dell'architettura e che l'Arciere della MVP
chiede; la velocità, che la classe chiede già; `circle`, che ha un provvisorio di oggi. Il Pugno di Ferro aspetta
il danno restituito; se il Game designer vuole le due vie insieme, *Corpo di ferro* parte col suo provvisorio.

## 3. Onmyoji

La maestra è **Tsukiyo**, la Kitsunebito del padiglione delle stelle (ON-1). Insegna di notte; i suoi gesti si
fanno col ventaglio e con le due dita. La fascia è **lavanda**, il colore della classe (CI-6): vedi §5 per la tinta.

### 3.1 Elementalista (`elementalist`)

**Chi è.** L'Onmyoji che conosce l'**ordine** delle cose: il legno nutre il fuoco, il fuoco fa la cenere, la
terra dà il metallo, il metallo raccoglie l'acqua, l'acqua fa crescere il legno. Non sceglie l'elemento: **sa
qual è il prossimo**, e combatte con quello.

**La frase della maestra (SC-4):** «Chi conosce l'ordine sa sempre che cosa viene dopo.»

**Il gesto della maestra.** Tsukiyo apre il ventaglio e ci passa sopra le due dita. Cinque cubetti 1 × 1 × 1,
uno per elemento, girano una volta attorno al ventaglio, nell'ordine, e si spengono uno dopo l'altro. Posa: il
ventaglio aperto davanti al petto (`upper_arm_r` −50° in x, `forearm_r` −60°), la sinistra sopra.

**Cinque elementi con due abilità: la soluzione.** Propongo la **rotazione** di ON-6, e la confermo:

- **la prima abilità è la Ruota**: a ogni uso lancia l'elemento **di turno** e passa al seguente. Cinque effetti,
  un tasto;
- **la seconda li usa tutti insieme**, una volta ogni tanto: è la maestria (sotto).

Perché la rotazione e non le altre due strade:

- **una scelta al campo** dà un elemento solo per spedizione: gli altri quattro non si vedono mai in gioco, e
  serve una schermata nuova;
- **un elemento che cambia col giorno** è bello per un calcolatore dei giorni, ma il giocatore non ci può fare
  niente;
- **la rotazione** è già approvata (ON-6), si legge (il cubetto del prossimo elemento gira attorno alla mano,
  ON-7), e il gioco sta nel **sapere che cosa arriva dopo**. Il sistema è **la catena** di CI §2 (un'abilità che
  cambia se ripremuta), che si fa una volta con la Danzalame. La Danzalame ha una finestra di tempo che riporta
  al primo colpo; la Ruota **no**: tiene il suo posto e riparte dal **legno** a ogni spedizione.

**Le tre cose (SC-1).**

| Che cosa | Nome | Forma e `affects` | Effetti | `then` |
|---|---|---|---|---|
| Passivo | — | — | `modifier` `damage` `multiply` +0,05, permanente | — |
| Abilità del sanzen | *Ruota dei cinque* (`five_phases`) | la **catena** di cinque abilità, una per uso (sotto) | quelli dell'elemento di turno | no |
| Abilità della maestria | *Il giorno propizio* (`auspicious_day`) | `self` | `heal` 10; `modifier` `damageReduction` `add` +2 per 6 s; `modifier` `damage` `multiply` +0,15 per 6 s | sì: `circle`, raggio 3 m attorno a sé, `affects: enemies`; `damage` `scale` 1,5; `modifier` `damage` `multiply` −0,2 per 6 s |

Le cinque voci della Ruota sono abilità normali in `abilita.json`; la Ruota le nomina in ordine e ha **una
ricarica sola** (indicativa 4 s):

| Elemento | ID | Forma e `affects` | Effetti |
|---|---|---|---|
| Legno | `phase_wood` | `self` | `heal` 6 |
| Fuoco | `phase_fire` | `melee_arc` 60°, 4 m, `enemies` (poi `projectile`, SNZ-20) | `damage` `scale` 1,6 |
| Terra | `phase_earth` | `self` | `modifier` `damageReduction` `add` +3 per 5 s |
| Metallo | `phase_metal` | `self` | `modifier` `damage` `multiply` +0,2 per 5 s |
| Acqua | `phase_water` | `melee_arc` 100°, 3 m, `enemies` | `modifier` `damage` `multiply` −0,25 per 5 s (poi `moveSpeed`, SNZ-115) |

```json
{ "id": "five_phases", "sequence": ["phase_wood", "phase_fire", "phase_earth", "phase_metal", "phase_water"],
  "cooldownSeconds": 4 }
```

- **Il giorno propizio** è il giorno in cui tutto è al suo posto: i cinque elementi insieme. Il primo tempo va a
  chi lo usa (legno, terra, metallo), il secondo ai nemici intorno (fuoco e acqua): sono due lati diversi, quindi
  serve **`then`** (CI-3). Non fa avanzare la Ruota. Ricarica lunga, indicativa 40 s.
- **Niente tipi di danno** (ON-6): ogni elemento è un effetto che c'è.

**Provvisorio (SC-2).** Finché la catena e `then` non ci sono, l'Elementalista ha le **due abilità separate** di
§3.6: *Fuoco* (`phase_fire`) al sanzen e *Acqua* (`phase_water`) alla maestria. Quando arriva la catena, Fuoco
diventa la Ruota; quando arriva `then`, Acqua diventa il Giorno propizio.

**Il simbolo (SC-6).** I **cinque punti** in cerchio, nell'ordine della Ruota, in senso orario dal legno: sagoma
**vuota e sparsa**. È l'unico simbolo non tutto chiaro: ogni punto ha il colore del suo elemento (§4.4), come
dice ON-9. Lettere: L legno, F fuoco, T terra, M metallo, A acqua.

```
. F . T
L . . .
. . . M
. A . .
```

**La nappa** (SC-5) è lo stesso modulo di tutti, a **cinque fili** colorati come i punti: solo la texture cambia.

**Arma della via**: nessuna. Il ventaglio della classe basta, e le particelle degli elementi partono dalla mano.

**Pose ed espressioni.**

- `phase_self` (legno, terra, metallo): le due dita della sinistra scendono verso il suolo e risalgono
  (`upper_arm_l` da −40° a 10° in x e ritorno, 0,4 s); il ventaglio resta alto.
- `phase_cast` (fuoco, acqua): il ventaglio spazza avanti, corto (`fan_gust` a metà corsa, il `torso` di 20°).
- `auspicious_day`: il ventaglio aperto sopra la testa (`upper_arm_r` −160° in x), la sinistra con le due dita al
  cielo, la testa in su di 20°. A terra, attorno ai piedi, appaiono insieme le cinque forme di §4.4 in cerchio,
  poi spariscono.
- **Espressioni**: nella Ruota il **mezzo sorriso** della classe; nel fuoco gli **occhi stretti**; nel Giorno
  propizio gli **occhi chiusi**, che si aprono quando parte il secondo tempo.

**I sistemi che chiede (SC-8).** **La catena** (CI §2, con la Danzalame), senza finestra di tempo; **`then`**
(CI-3); la forma **`circle`** con **`affects`** (CI-2, AR-2); `projectile` (SNZ-20) e la velocità (SNZ-115), che la
classe chiede già.

### 3.2 Evocatore di shikigami (`shiki_summoner`)

**Chi è.** L'Onmyoji che **scrive compagni**. Piega un foglio, ci traccia un segno con la bacchetta e lo lancia:
il foglio si apre in una figurina di carta che combatte accanto a lui, poi brucia. Non sta mai da solo, ma
quello che lo accompagna è **finto**, e si vede.

**La frase della maestra (SC-4):** «Un foglio piegato con cura non ti lascia solo.»

**Il gesto della maestra.** Tsukiyo piega un foglio in tre gesti e ci soffia sopra dal palmo. La figurina si
alza, le fa un inchino (si piega di 30° in x) e brucia in tre cubetti arancio. Posa: la sinistra col palmo in su
davanti alla bocca (`upper_arm_l` −60° in x, `forearm_l` −80°), il ventaglio chiuso nella destra (la parte chiusa,
ON-3).

**Le tre cose (SC-1).**

| Che cosa | Nome | Forma e `affects` | Effetti | `then` |
|---|---|---|---|---|
| Passivo | — | — | `modifier` `maxHealth` `multiply` +0,08, permanente | — |
| Abilità del sanzen | *Shikigami di carta* (`paper_shikigami`) | `self` | `summon` `shiki_katashiro`, 15 s, tetto 1 | no |
| Abilità della maestria | *Stormo di carta* (`paper_flock`) | `self` | `summon` `shiki_katashiro`, **3 insieme**, 6 s, tetto 3 | no |

```json
{ "type": "summon", "ally": "shiki_katashiro", "durationSeconds": 15, "max": 1, "count": 1 }
```

- **`summon`** è il sistema degli alleati di **AR-1**, lo stesso del Cacciatore, dei Karakuri e del Signore delle
  Ossa: padrone, segue, attacca il nemico che il padrone ha colpito per ultimo, durata, tetto, si spegne senza
  corpo. Aggiungo **un campo**, `count` (quanti ne escono insieme, 1 se manca): lo chiede lo Stormo. Lo dico qui
  perché è un'aggiunta ad AR-1, piccola.
- **Il passivo è sulla vita**: se l'Evocatore cade, i suoi shikigami si spengono (AR-1). Chi chiama gli spiriti
  deve restare in piedi.
- **Lo Stormo** completa l'idea, non la cambia: lo Shikigami è **uno, a lungo**; lo Stormo sono **tre, per poco**,
  per un momento difficile. Ricariche indicative 18 s e 35 s. Uno shikigami del sanzen già in campo resta: il
  tetto dello Stormo è a parte.
- Più avanti altre forme di carta (la **gru**, *orizuru*, che colpisce da lontano, §3.8 della classe): ognuna con
  la sua scheda e la sua card.

**Lo shikigami (`shiki_katashiro`).** Le misure e le ossa sono di §3.8 della classe (7 × 9 × 1, un osso `body`,
`idle`, `attack`, `death`). Qui correggo i colori e aggiungo un segno del padrone:

- carta `campo base, lino 3` #ebdcc1, in ombra `lino 2` #ddcbad; il bordo `lino 1` #cdb99a;
- occhi 1 × 1 in `regione, roccia scura 1` #2b2f3a; la stella 3 × 3 sul petto in `campo base, fiori rossi 4`
  #a33b48;
- **la punta** (la riga in fondo, 1 voxel) nel **colore primario dei vestiti del padrone** (le quattro `tinta` della
  tavolozza, che il gioco cambia): in gruppo, con due Evocatori, si sa di chi è. È la stessa idea della veste
  dell'automa Karakuri;
- `death`: brucia; tre cubetti `dungeon, fiamma 2` #ffa53a e `fiamma 1` #f07a24 (emissivi) salgono e spariscono.

**Come si distingue dagli altri alleati e dalle ofuda.**

| Figura | Che cosa la fa riconoscere |
|---|---|
| **Shikigami** (Evocatore) | **carta piatta**, spessa 1; bianco lino; a forma di persona **senza gambe**, il corpo a punta; **vola** a 20 voxel da terra; si muove a scatti rigidi; **brucia** in cubetti arancio |
| Scheletro (Signore delle Ossa) | alto **36**, ossa grigie in rilievo, il *jingasa* rotto, verde emissivo negli occhi; **cammina** con le animazioni comuni; si **sbriciola** |
| Automa (Karakuri) | alto **16**, pieno, laccato, la **chiave** sulla schiena; **scivola** a terra; si **ferma** a molla scarica |
| Compagno animale (Cacciatore) | uno *shiba* o un falco: pelo e piume, volumi pieni, **cammina** o vola come un animale |
| Ofuda (Via dei Sigilli) | una striscia **2 × 4 × 1** `casa, cera 2` #ece2c2 lanciata come una freccia: **non ha forma di persona** e non resta in campo |

**L'arma della via (SC-7): la bacchetta (`arma_bacchetta`), famiglia `wand`.** Le misure sono di §3.8 della
classe: lunga **10**, sezione 1 × 1, impugnatura di 3 nel colore primario dei vestiti, in punta un sigillo di carta
1 × 2 × 1 appeso. Pivot sull'impugnatura, sul `socket_mano_arma`; a riposo sul `socket_fianco`.

- **Colori corretti**: legno `campo base, legno 2` #8a5c39, in ombra `legno 1` #664229; il sigillo `lino 3`
  #ebdcc1 con una riga `fiori rossi 4` #a33b48.
- **Chi la fa (JI-4)**: è solo legno, quindi il **Falegname**. La città vende una bacchetta di base.
- La famiglia `wand` si **aggiunge** ai `tags` dell'Onmyoji; il ventaglio resta. Senza bacchetta l'Evocatore
  traccia il segno con le **due dita** (CI-4): stesse abilità, meno danno.

**Il simbolo (SC-6).** La **figurina di carta**: sagoma **piena e verticale**, l'opposto dei cinque punti. In
`campo base, lino 3` #ebdcc1.

```
. # # .
# # # #
. # # .
. # # .
```

La nappa della maestria è dello stesso lino.

**Pose ed espressioni.**

- `idle_shiki`: la bacchetta tenuta **verticale** davanti al viso, come un pennello (`upper_arm_r` −40° in x,
  `forearm_r` −100°); la sinistra con le due dita. Senza bacchetta vale `idle_onmyoji`.
- `summon_shiki`: la destra traccia un quadrato nell'aria (`upper_arm_r` da −60° a −100° in x, poi ±20° in z), la
  sinistra lancia un foglio dalla manica: è il `seal_paper` della classe, che vola un metro e **si scambia** con la
  figurina (niente scala, PA-R10).
- `paper_flock`: le due mani aperte in avanti, a ventaglio (`upper_arm_*` −80° in x e 25° in fuori in z); tre fogli
  escono insieme dalle maniche e si scambiano con tre figurine, in fila.
- **Espressioni**: nell'evocazione gli **occhi socchiusi** e le labbra strette, la concentrazione di chi scrive; a
  riposo il mezzo sorriso della classe. Lo shikigami non ha espressioni: è carta.

**I sistemi che chiede (SC-8).** **`summon`** (AR-1, CI §2), col campo `count`; la famiglia `wand` (CL-2).

### 3.3 La sottoclasse «subito» dell'Onmyoji (SC-2)

**Elementalista**, nella forma provvisoria: *Fuoco* e *Acqua* sono fatte con `melee_arc`, `damage` e `modifier`,
che ci sono già. La Ruota arriva con la catena, il Giorno propizio con `then`. L'Evocatore aspetta `summon`.

## 4. I colori, in una tabella

### 4.1 Le fasce, i simboli e le nappe

| Via | Fascia (della classe, CI-6) | Simbolo e nappa |
|---|---|---|
| Pugno di Ferro | ocra #aa8737 · #8e6f2c | pugno pieno, `città, ferro chiaro 4` #b4bac3 |
| Via del Vento | ocra #aa8737 · #8e6f2c | spirale vuota, `campo base, fiori bianchi 4` #faf6ee |
| Elementalista | lavanda (§5) | cinque punti nei colori di §4.4; nappa a cinque fili |
| Evocatore | lavanda (§5) | figurina piena, `campo base, lino 3` #ebdcc1 |

### 4.2 Pugno di Ferro

| Parte | Colore |
|---|---|
| Barra del *tekko* | `città, ferro chiaro 3` #939aa5, ombra `ferro chiaro 2` #757b87 |
| Borchie e scaglie | `città, ferro chiaro 4` #b4bac3 |
| Scintille del colpo restituito | `dungeon, fiamma 3` #ffcf62 |
| Lastre del Rintocco | `città, pietra chiara 3` #9c9286 |

### 4.3 Via del Vento

| Parte | Colore |
|---|---|
| Strisce del Passo, cubetti ai polsi | `campo base, fiori bianchi 4` #faf6ee |
| Anello del Turbine | `campo base, fiori bianchi 3` #ece7dc |
| Foglia del gesto | `campo base, foglie arancio 4` #cf7a35 |

### 4.4 I cinque elementi (corregge §3.7 della classe)

Le forme restano quelle di §3.7. Cambiano solo i colori che non erano in tavolozza.

| Elemento | Colore | Accento |
|---|---|---|
| Legno | `città, tenda verde 3` #678550 | in cima, emissivo, `città, pozione verde 2` #79c765 (era #9ac563) |
| Fuoco | `dungeon, fiamma 2` #ffa53a, emissivo (era #e39a45) | il cuore `campo base, fiori rossi 4` #a33b48 |
| Terra | `campo base, legno 5` #c39362 (era #ce925d) | di lato `campo base, terra 3` #7d6049 (era #765240) |
| Metallo | `campo base, fiori bianchi 2` #d6d0c6 | `fiori bianchi 1` #b9b3ac |
| Acqua | `città, vortice 4` #8fd9cf, emissivo debole (era l'azzurro dei Kappa) | `città, vortice 3` #3f9aa6 |

### 4.5 Evocatore

| Parte | Colore |
|---|---|
| Carta dello shikigami | `campo base, lino 3` #ebdcc1, ombra `lino 2` #ddcbad, bordo `lino 1` #cdb99a |
| Occhi | `regione, roccia scura 1` #2b2f3a |
| Stella | `campo base, fiori rossi 4` #a33b48 |
| Punta | la `tinta` principale del padrone (#e8e8ec · #d2d2d8 · #babac2 · #a0a0aa, cambiate dal gioco) |
| Fuoco della carta | `dungeon, fiamma 2` #ffa53a, `fiamma 1` #f07a24 |
| Bacchetta | `campo base, legno 2` #8a5c39, ombra `legno 1` #664229 |

## 5. Dubbi e conflitti

1. **La lavanda dell'Onmyoji non è in tavolozza.** CI-6 dice che #978ea1 è «già in tavolozza», ma in
   `tavolozza.json` non c'è. Il tono più vicino senza confondersi col viola glicine del Negromante (#7d5ba0) è
   `dungeon, stipite 5` #8a8491, in ombra `stipite 4` #787380: una lavanda grigia, da crepuscolo.
   **[da decidere: il Voxel artist, come dice CI-6]**. I simboli di §4.1 si leggono su tutte e due.
2. **La scheda della classe usa colori fuori tavolozza** anche fuori dalle sottoclassi (`k` #3d303c, `scuro`
   #473e4a, i bruni del bastone #765240 · #674743, le costole #5b3e40 · #462e31). Qui ho corretto solo ciò che
   tocca le sottoclassi; il resto è una correzione della scheda di classe, per un'altra card.
3. **Il danno restituito come statistica** (`damageReturn`) è una mia proposta di forma: lo decidono l'architetto e
   il Game designer. L'alternativa è un effetto nuovo a tempo, con lo stesso risultato.
4. **`count` in `summon`** è un campo in più su AR-1.
5. **La nappa a cinque fili** dell'Elementalista cambia la texture, non il modulo (SC-5 dice «uguale per tutti»):
   se non va, la nappa prende il fuoco #ffa53a.

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SMO-1** | **Pugno di Ferro** (`iron_fist`): il corpo come arma, va contro il colpo; frase «Chi colpisce la montagna si rompe la mano»; gesto: il pugno posato sulla campana. Passivo `damageReduction` +1 |
| **SMO-2** | *Corpo di ferro*: `self`, `damageReduction` +4 e **`damageReturn`** 0,3 per 5 s. Il danno restituito è una **statistica**, solo in mischia, senza rimbalzi. Provvisorio: solo la riduzione |
| **SMO-3** | *Rintocco della campana* (maestria): `melee_arc` 160°, 3 m, nemici; poco danno e `damageReduction` −3 sui colpiti per 6 s |
| **SMO-4** | Il ***tekko*** (`iron_tekko`, famiglia `fist`) è nella **destra**, sul **`socket_mano_arma`** (corregge MO-8): barra 4 × 2 × 1 davanti alle nocche, due borchie ai bordi, ferro chiaro; lo fa il **Fabbro**. Il Monaco **tiene** `staff` nei `tags` |
| **SMO-5** | **Via del Vento** (`wind_way`): non è dove lo cerchi; frase «Non c'è pugno che prenda il vento»; gesto: la foglia soffiata attorno alla campana. Passivo `moveSpeed` +5 % |
| **SMO-6** | *Passo del vento*: `self`, **`dash`** di lato 3 m (lo scatto di CI §2) + `damage` +25 % per 4 s; niente `then` |
| **SMO-7** | *Turbine* (maestria): `circle` 2,4 m attorno a sé, nemici, `damage` ×1,3; provvisorio `melee_arc` 360° |
| **SMO-8** | Simboli: **pugno pieno** in ferro chiaro #b4bac3 e **spirale vuota** in bianco #faf6ee, sulla fascia ocra della classe; nappe dello stesso colore del simbolo |
| **SMO-9** | **«Subito» del Monaco: Via del Vento** |
| **SON-1** | **Elementalista** (`elementalist`): conosce l'ordine dei cinque; frase «Chi conosce l'ordine sa sempre che cosa viene dopo»; gesto: cinque luci attorno al ventaglio. Passivo `damage` +5 % |
| **SON-2** | Cinque elementi con due abilità: la **rotazione** (conferma ON-6). *Ruota dei cinque* è **la catena** di CI §2, senza finestra di tempo, che riparte dal legno a ogni spedizione; le cinque fasi sono abilità normali, con una ricarica sola |
| **SON-3** | *Il giorno propizio* (maestria): i cinque insieme; `self` (cura, difesa, forza) poi **`then`** `circle` 3 m sui nemici (danno e indebolimento). Non fa girare la Ruota |
| **SON-4** | I colori degli elementi passano a quelli della **tavolozza** (§4.4); l'acqua prende il **vortice** #8fd9cf · #3f9aa6: **ON-10 si chiude** |
| **SON-5** | **Evocatore di shikigami** (`shiki_summoner`): scrive compagni di carta; frase «Un foglio piegato con cura non ti lascia solo»; gesto: la figurina soffiata che fa l'inchino e brucia. Passivo `maxHealth` +8 % |
| **SON-6** | *Shikigami di carta*: `summon` (AR-1) di uno `shiki_katashiro` per 15 s; *Stormo di carta* (maestria): **tre** insieme per 6 s. AR-1 prende il campo **`count`** |
| **SON-7** | Lo shikigami si riconosce come **carta piatta che vola e brucia**; la **punta** ha il colore dei vestiti del padrone; colori corretti alla tavolozza (§4.5) |
| **SON-8** | La **bacchetta** (`wand`, 10 voxel) si aggiunge ai `tags`; legno #8a5c39 · #664229; la fa il **Falegname** |
| **SON-9** | Simboli: **figurina piena e verticale** in lino #ebdcc1 e **cinque punti sparsi** nei colori degli elementi (l'unico simbolo a più colori, come ON-9); la nappa dell'Elementalista a cinque fili |
| **SON-10** | **«Subito» dell'Onmyoji: Elementalista**, nella forma provvisoria *Fuoco* + *Acqua*; la Ruota con la catena, il Giorno propizio con `then` |
| **SON-11** | La fascia **lavanda** dell'Onmyoji non è in tavolozza: propongo `dungeon, stipite 5` #8a8491 · `stipite 4` #787380; decide il Voxel artist (CI-6) |
