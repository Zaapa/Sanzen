# Sottoclassi — Miko e Taiko

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** «subito» vuol dire passivo e sanzen fatti con ciò che c'è o in forma provvisoria, la maestria può aspettare (SI-1); al più 2 alleati evocati per giocatore (SI-5); i sistemi e le statistiche prendono i nomi unici della tabella §4, in snake_case (SI-6); i colori mancanti vanno nella card unica della tavolozza (SI-7).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Sviluppa le quattro righe delle sottoclassi della
> scheda `PERSONAGGI-MIKO-TAIKO.md` (approvata: §2.7, §3.9, MK-7, MK-8, TK-7): **Via della Purificazione** e **Via
> dei Sigilli** della Miko (i nomi sono di MK-3), **Ritmo di Guerra** e **Tuono** del Taiko. Segue le regole comuni
> **SC-1 … SC-8** (`PERSONAGGI-SOTTOCLASSI.md`) e i sistemi coi nomi unici di **CI-1 … CI-8**
> (`PERSONAGGI-CLASSI-INSIEME.md`), che qui cito e non riscrivo. I **numeri** sono del Game designer: quelli che
> scrivo sono **indicativi**, per dare la misura (oggi: vita massima 100, una pozione di cura rende 30, la spada di
> ferro fa 6). Le decisioni sono **SMK-1 … SMK-8** (Miko) e **STK-1 … STK-8** (Taiko), in §7. Dove correggo la
> scheda della classe lo dico, col motivo.

## 0. Da dove parto

| Che cosa | Oggi | Fonte |
|---|---|---|
| Gli effetti nel codice | `damage` (con `scale`), `heal` (`amount`), `modifier` (`stat`, `kind` `add`/`multiply`, `value`, `durationSeconds`) | `core/…/Definitions/Effects/` |
| Gli effetti previsti | `knockback` e `dash`, da confermare dal Game designer | ARCHITETTURA §11.3 |
| Le forme | nel codice `self` e `melee_arc`; previste `circle` e `projectile` (SNZ-20) | `TargetShape.cs`, ARCHITETTURA §11.3 |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la velocità con SNZ-115 | `StatId.cs` |
| Le sottoclassi | `classi.json` con `subclasses` (modificatori, abilità, livello di scelta); la sottoclasse è una fonte di modificatori in più | A-18, T-052 |
| Il tè | velocità e ricariche, a tutto il gruppo, per **una spedizione** | JI-1, MT-4 |

Tutte e quattro le vie chiedono **almeno un sistema nuovo**: la scheda della classe lo diceva già (§2.7, §3.9). Per
questo la sottoclasse «subito» di ogni classe (SC-2) ha il passivo e l'abilità del sanzen fatti con ciò che c'è, e
l'abilità della maestria con una **versione provvisoria** che si cambia nei dati quando arriva il sistema (E-1).
Lo dico come dubbio in §6.

## 1. Miko — le due vie

Il maestro è **Suzuha**, il Kodama del santuario della città (MK-4). Il suo viso è una maschera: parla con la
testa e coi gesti del bastone.

### 1.1 Via della Purificazione

**Chi è.** Chi **pulisce il terreno** prima di combattere. Nei santuari di strada si traccia un cerchio di sale e
di carta, e dentro gli spiriti cattivi non entrano. Questa via lo fa in battaglia: posa a terra un cerchio che
cura chi ci resta dentro, e alza intorno ai compagni un velo di luce che prende i colpi al posto loro. È la Miko
che **tiene un posto**, non quella che corre dietro ai feriti.

**La frase del maestro** (SC-4): «Dove il cerchio è pulito, nessuno cade.»

**Il gesto del maestro** (SC-3): Suzuha pianta il puntale del bastone a terra e gira su sé stesso una volta, con la
destra aperta verso il basso; a terra resta il cerchio chiaro. È la stessa animazione dell'abilità, `pure_circle`.

**Il passivo**: un `modifier` permanente, fonte sottoclasse (A-18).

```json
{ "stat": "max_health", "kind": "add", "value": 10 }
```

Chi sta in un posto deve reggere: un po' più di vita, niente di più.

**L'abilità del sanzen — Cerchio puro** (`pure_circle`). Una **zona posata a terra** (CLASSI-INSIEME §2: la stessa
del Cacciatore e del Sabotatore) ai piedi della Miko. Per qualche secondo cura **un poco, a ogni battito**, chi ci
sta dentro, Miko compresa (CI-8). La zona **non segue** nessuno: chi esce non si cura più.

```json
{ "id": "pure_circle",
  "targeting": { "shape": "circle", "range": 3, "affects": "allies" },
  "zone": { "durationSeconds": 6, "tickSeconds": 1 },
  "cooldownSeconds": 20,
  "effects": [ { "type": "heal", "amount": 3 } ] }
```

- **Accanto alle pozioni**: chi resta dentro tutti e 6 i secondi riprende **18**, cioè **meno di due terzi di una
  pozione** (30), e solo se non si muove. La pozione resta la cura d'emergenza, che vale ovunque e subito; il
  Cerchio premia chi combatte **fermo e vicino**.
- `zone` è un nome di lavoro: CLASSI-INSIEME dà al sistema solo il nome italiano («zone posate a terra»). La forma
  nei dati la fissa l'architetto, una volta per le tre vie che la chiedono (SC-8).
- Nessun `then`.

**L'abilità della maestria — Barriera** (`purifying_barrier`). Un velo di luce su chi è intorno, Miko compresa: per
qualche secondo **prende i prossimi colpi** finché non ha consumato i suoi punti, poi si rompe. Non cura: protegge.

```json
{ "id": "purifying_barrier",
  "targeting": { "shape": "circle", "range": 4, "affects": "allies" },
  "cooldownSeconds": 30,
  "effects": [ { "type": "barrier", "amount": 15, "durationSeconds": 8 } ] }
```

- La **barriera** è il sistema di CLASSI-INSIEME §2, di questa via sola: punti che si consumano **prima della
  vita**, dopo la `damage_reduction`. Una barriera nuova non si somma a quella che c'è: la sostituisce, se è più
  grande.
- **Provvisoria** (dalla scheda della classe): `modifier` forte su `damage_reduction` per pochi secondi.
- Nessun `then`.

**Il simbolo** (SC-6): il **campanello**, una sagoma **piena e larga in basso**. `#` è il simbolo, `.` la fascia.

```
.##.
####
####
#..#
```

**L'arma della via** (SC-7): **nessuna**. La via si legge dal cerchio e dal velo, e il bastone dei campanelli
(MK-5) è già l'arma che la dice.

**Le pose e le espressioni.**

- `pure_circle`: il braccio sinistro abbassa il bastone finché il puntale tocca terra davanti al piede sinistro; il
  busto si china di ≈ 15° in avanti; il braccio destro, aperto col palmo in giù, passa all'altezza della vita
  da destra a sinistra intorno alla spalla (mezzo giro). Gira solo il braccio, i piedi restano. Espressione:
  **occhi socchiusi**, bocca chiusa e serena.
- `purifying_barrier`: le due mani alzano il bastone **di traverso sopra la testa**, poi lo scuotono una volta; i
  nastri (l'osso `nastri`, MK-5) volano in alto. Espressione: **occhi aperti e fermi**, bocca chiusa.
- Il velo sui compagni e il cerchio a terra sono **particelle e una mesh piatta**, non voxel del personaggio.

**I sistemi che chiede**: la forma `circle` con `affects: allies` (MK-2, CI-2); le **zone posate a terra**; la
**barriera**.

### 1.2 Via dei Sigilli — «subito»

**Chi è.** Chi **chiude le porte**. Gli ofuda sono talismani di carta che si incollano sugli stipiti perché il male
non passi. Questa via li lancia: un foglio di carta ferma un goblin dove sta, e un cerchio di segni scritti gli
toglie la forza. È la Miko che **toglie il pericolo** prima che arrivi: per chi gioca da sola, la risposta quando
la circondano (§2.5 della scheda della classe).

**La frase del maestro** (SC-4): «Un foglio di carta ferma chi non sa leggerlo.»

**Il gesto del maestro** (SC-3): Suzuha tiene un ofuda fra due dita, lo porta davanti alla maschera, inclina la
testa e lo lancia: l'ofuda si attacca al petto del manichino, che resta fermo. Animazione `throw_ofuda`.

**Il passivo**: un `modifier` permanente, fonte sottoclasse.

```json
{ "stat": "damage", "kind": "multiply", "value": 1.05 }
```

È la via che porta il danno alla Miko (§2.5): poco, ma suo.

**L'abilità del sanzen — Aura del sigillo** (`seal_aura`). Un cerchio di segni scritti intorno alla Miko: i
**nemici** dentro fanno meno danno per qualche secondo. Si fa **oggi**, con la forma del gruppo rivolta ai nemici.

```json
{ "id": "seal_aura",
  "targeting": { "shape": "circle", "range": 4, "affects": "enemies" },
  "cooldownSeconds": 15,
  "effects": [ { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.75, "durationSeconds": 6 } ] }
```

- Il `modifier` va già sul nemico colpito (CLASSI-INSIEME §1.1): nessun effetto nuovo.
- Nessun `then`.

**L'abilità della maestria — Ofuda** (`ofuda_seal`). Lancia un talismano dritto davanti: il **primo nemico**
colpito resta **bloccato** per qualche secondo, cioè fermo e senza attacchi.

```json
{ "id": "ofuda_seal",
  "targeting": { "shape": "projectile", "affects": "enemies", "speed": 18, "radius": 0.3 },
  "cooldownSeconds": 12,
  "effects": [ { "type": "damage", "scale": 0.5 },
               { "type": "stun", "durationSeconds": 2 } ] }
```

- Lo **stato «bloccato»** è **lo stesso** del Tuono (MK-8): un sistema solo, §3.
- **Provvisoria**, finché lo stato non c'è: al posto di `stun`, un `modifier` sulla velocità del nemico
  (`multiply`, 0,5, 3 secondi) dopo SNZ-115; prima ancora, sul suo `damage` (0,5, 3 secondi).
- Nessun `then`.

**Correggo l'ordine della scheda della classe.** In §2.7 l'Ofuda viene prima dell'Aura. Qui l'**Aura è l'abilità
del sanzen** e l'Ofuda quella della maestria: così l'abilità che si dà alla scelta si fa con ciò che c'è, e la
via può essere la «subito» della Miko (SC-2). L'idea non cambia (SC-1).

**Il simbolo** (SC-6): l'**ofuda**, una sagoma **stretta e verticale**, l'opposto del campanello pieno e largo.

```
.##.
.##.
.##.
.##.
```

**L'arma della via** (SC-7): **nessuna**. L'ofuda è il **modello del proiettile** (`ofuda`, 2 × 4 × 1, già in
§2.3 della scheda della classe): sta sul `socket_mano_arma` solo nel lancio, non si fa e non si compra. Il bastone
resta nella sinistra.

**Le pose e le espressioni.**

- `seal_aura`: il bastone sale in verticale davanti al viso, il braccio sinistro teso in alto; la destra porta
  **due dita unite** davanti alla bocca (le dita del pugno sono un pezzo solo: è il pugno chiuso con l'indice di
  1 × 2 che il Voxel artist decide se fare come modulo della mano). Espressione: **occhi stretti**, bocca chiusa a
  linea.
- `throw_ofuda`: il braccio destro parte piegato all'altezza dell'orecchio, poi si apre **di piatto** in avanti,
  come chi lancia una carta; il polso scatta alla fine. Il busto ruota di ≈ 20° a sinistra e torna. Espressione:
  **sguardo fisso** sul bersaglio, bocca chiusa.

**I sistemi che chiede**: la forma `circle` con `affects: enemies` (CI-2); `projectile` (SNZ-20); lo **stato
«bloccato»**; per la provvisoria, la velocità (SNZ-115).

### 1.3 Miko: la via «subito» (SC-2)

**La Via dei Sigilli.** Il passivo e l'Aura usano solo `circle` e `affects`, che la classe chiede già (MK-2); l'Ofuda
esce nella versione provvisoria e diventa vera con lo stato «bloccato». La Via della Purificazione arriva con le
zone posate a terra e la barriera.

## 2. Taiko — le due vie

Il maestro è **Dongorō**, il vecchio Tanuki che suona il tamburo grande della città (TK-1).

### 2.1 Ritmo di Guerra — «subito»

**Chi è.** Chi **dà il passo**. Nelle feste di paese il tamburo tiene insieme cento danzatori; in guerra tiene
insieme il gruppo. Questa via non colpisce più forte: fa colpire **meglio gli altri**, a tempo. È il Taiko che si
mette in mezzo e batte, e chi gli sta vicino segue il battito.

**La frase del maestro** (SC-4): «Un tamburo solo fa marciare cento piedi.»

**Il gesto del maestro** (SC-3): Dongorō batte la pancia con le due mani aperte, quattro colpi regolari, e a ogni
colpo il piede destro segna il tempo. Animazione `march_tempo`, coi colpi sulla pancia al posto delle bacchette.

**Il passivo**: un `modifier` permanente, fonte sottoclasse.

```json
{ "stat": "damage", "kind": "multiply", "value": 1.05 }
```

**L'abilità del sanzen — Tempo di marcia** (`march_tempo`). Per pochi secondi chi sta intorno, Taiko compreso
(CI-8), **corre più veloce**: per chiudere la distanza o per uscire da un accerchiamento.

```json
{ "id": "march_tempo",
  "targeting": { "shape": "circle", "range": 6, "affects": "allies" },
  "cooldownSeconds": 20,
  "effects": [ { "type": "modifier", "stat": "move_speed", "kind": "multiply", "value": 1.25, "durationSeconds": 5 } ] }
```

- `move_speed` è un nome di lavoro: la statistica la nomina SNZ-115.
- Nessun `then`.

**L'abilità della maestria — Ritmo** (`war_rhythm`). Il Taiko batte il tempo per qualche secondo: un battito
regolare **che si vede e si sente** (un anello chiaro che parte dal tamburo, un colpo sordo). Chi sta intorno e
**colpisce a tempo** col battito fa un po' più danno con quel colpo, e **allunga** di un secondo i potenziamenti del
Taiko che porta (Battito di guerra, Tempo di marcia), fino a un tetto.

```json
{ "id": "war_rhythm",
  "targeting": { "shape": "circle", "range": 8, "affects": "allies" },
  "cooldownSeconds": 30,
  "effects": [ { "type": "rhythm", "durationSeconds": 10, "beatSeconds": 0.8, "windowSeconds": 0.25,
                 "onBeat": { "damageScale": 1.2, "extendSeconds": 1, "extendMaxSeconds": 4 } } ] }
```

- Il **ritmo** è il sistema di CLASSI-INSIEME §2, di questa via sola. La finestra è **larga** (≈ ¼ di secondo) e si
  giudica sul **tempo dell'input** di chi preme, non sull'arrivo all'ospite: così regge il ritardo della rete. Il
  battito parte da un tick che l'ospite manda a tutti, e ognuno lo vede dal suo orologio. La forma la decide
  l'architetto.
- Il battito **si vede sempre**, non solo si sente: chi gioca senza audio deve poterlo seguire.
- **Provvisoria**, finché il ritmo non c'è: `circle` alleati + `modifier` su `damage` (`multiply`, 1,08, 10
  secondi). Più debole e più lungo del Battito di guerra (TK-6), che resta forte e breve.

**Correggo la scheda della classe.** In §3.9 «Ritmo» è **passiva**. Qui è **un'abilità attiva**, quella della
maestria: per SC-1 il passivo di una sottoclasse è un `modifier` e basta, e un battito che suona sempre stancherebbe
in coop. Acceso dal Taiko, dura dieci secondi e si sente solo quando serve. I tasti restano cinque (SC-1).

**Il Ritmo di Guerra e il tè non si pestano i piedi (STK-2).** Il tè del Maestro del tè dà **velocità e
ricariche**, piccole, a tutto il gruppo, per **una spedizione** (JI-1, MT-4). Il Ritmo di Guerra:

| | Tè | Ritmo di Guerra |
|---|---|---|
| Quanto dura | una spedizione | **secondi** (5 il Tempo di marcia, 10 il Ritmo) |
| Dove vale | ovunque | **vicino al Taiko**, nel cerchio |
| Che cosa tocca | velocità, ricariche | **danno**; la velocità solo come **scatto** di 5 secondi |
| Quando conta | sempre | **in combattimento**: il Ritmo premia solo chi **colpisce** a tempo |

- Il Ritmo di Guerra **non tocca mai le ricariche**: restano del tè.
- Tè e Tempo di marcia **si sommano** come tutte le fonti (A-18): il tè è il passo di tutta la giornata, la
  marcia è la corsa di un momento.

**Il simbolo** (SC-6): **due bacchette incrociate**, una sagoma **a croce, simmetrica e vuota ai lati**.

```
#..#
.##.
.##.
#..#
```

**L'arma della via** (SC-7): **nessuna**. Le bacchette e il tamburo (TK-2) sono già l'arma della via; un'arma
diversa toglierebbe il tamburo, che è un modulo dell'arma e sparisce senza di lei.

**Le pose e le espressioni.**

- `march_tempo`: le bacchette battono **fra loro davanti al petto**, quattro colpi veloci («ka-ka-ka-ka»): gli
  avambracci ruotano intorno ai gomiti, i gomiti restano alti; le ginocchia segnano il tempo (la coscia sale di
  ≈ 20° a ogni colpo, alternata). Espressione: **bocca aperta**, che conta il tempo.
- `war_rhythm`: riusa `drum_beat` (TK-6), con un colpo solo più largo; poi, per la durata, la testa **batte il
  tempo** (≈ 8° avanti e indietro a ogni battito) sopra le animazioni del corpo. Espressione: **sorriso largo**,
  occhi aperti.
- Le animazioni nuove **non battono la pelle del tamburo**, tranne `war_rhythm`, che riusa `drum_beat`: così Kappa
  e Tengu, col tamburo al fianco, **non chiedono versioni nuove** (TK-4).

**I sistemi che chiede**: la forma `circle` con `affects: allies` (MK-2); la velocità (SNZ-115); il **ritmo**.

### 2.2 Tuono

**Chi è.** Chi fa **tremare la terra**. Nelle valli si dice che il tuono sia un tamburo grande battuto sopra le
nuvole. Questa via ne ruba un colpo: un'onda che **respinge** i goblin davanti e un rombo che li lascia **storditi**.
È il Taiko che si mette **davanti**: apre spazio ai compagni e tiene lontani quelli che arrivano.

**La frase del maestro** (SC-4): «Batti una volta sola, e che lo senta la valle.»

**Il gesto del maestro** (SC-3): Dongorō alza le due mani sopra la testa, le abbassa di colpo e batte a terra col
piede: la polvere si alza in un anello e il manichino oscilla all'indietro. Animazione `rumble`.

**Il passivo**: un `modifier` permanente, fonte sottoclasse.

```json
{ "stat": "damage_reduction", "kind": "add", "value": 1 }
```

Chi sta davanti con i piedi piantati regge un colpo in più.

**L'abilità del sanzen — Colpo di tuono** (`thunder_strike`). Un'onda **a cono** davanti: fa male e **respinge** i
nemici che prende.

```json
{ "id": "thunder_strike",
  "targeting": { "shape": "melee_arc", "range": 4, "arcDegrees": 70, "affects": "enemies" },
  "cooldownSeconds": 10,
  "effects": [ { "type": "damage", "scale": 1.3 },
               { "type": "knockback", "distance": 3 } ] }
```

- La **spinta** è il sistema di CLASSI-INSIEME §2, di questa via sola. Il nome nei dati è **`knockback`**, quello che
  ARCHITETTURA §11.3 ha già fra gli effetti previsti: non ne invento un altro.
- **Provvisoria** (dalla scheda della classe): lo stesso cono con il solo `damage`, più alto.
- Nessun `then`.

**L'abilità della maestria — Rombo** (`rumble`). Un rombo intorno al Taiko: i nemici vicini restano **bloccati** per
un attimo.

```json
{ "id": "rumble",
  "targeting": { "shape": "circle", "range": 3.5, "affects": "enemies" },
  "cooldownSeconds": 18,
  "effects": [ { "type": "damage", "scale": 0.5 },
               { "type": "stun", "durationSeconds": 1.5 } ] }
```

- Lo **stato «bloccato»** è lo stesso dell'Ofuda (§3): «stordito» e «bloccato» sono un sistema solo (MK-8).
- **Provvisoria** (dalla scheda della classe): `modifier` negativo su `damage` dei nemici nel cerchio.
- Nessun `then`.

**Il simbolo** (SC-6): il **fulmine**, una sagoma **obliqua e piena**, con una sola direzione: l'opposto della
croce simmetrica del Ritmo di Guerra.

```
..##
.##.
####
##..
```

**L'arma della via** (SC-7): **nessuna**, per lo stesso motivo del Ritmo di Guerra: senza bacchette non c'è
tamburo.

**Le pose e le espressioni.**

- `thunder_strike`: le due bacchette si alzano **incrociate sopra la testa**, poi il Taiko fa un passo avanti col
  piede sinistro e le spinge **in avanti, parallele**, all'altezza del petto: le braccia ruotano intorno alle spalle
  da ≈ −160° a −80°. Il busto si piega di ≈ 15° in avanti. Espressione: **denti stretti** (come l'Onda, TK-6).
- `rumble`: il piede destro sale e batte a terra; insieme le due bacchette scendono **a terra**, ai lati del
  piede, il busto piegato di ≈ 30°. Espressione: **bocca spalancata** in un grido, occhi stretti.
- Nessuna delle due batte il tamburo (STK-5): servono uguali su tutti i corpi.

**I sistemi che chiede**: la **spinta** (`knockback`); lo **stato «bloccato»**; la forma `circle` con `affects:
enemies` (CI-2).

### 2.3 Taiko: la via «subito» (SC-2)

**Il Ritmo di Guerra.** Il passivo e il Tempo di marcia usano `circle` e la velocità, che la classe chiede già
(MK-2, TK-8); il Ritmo esce nella versione provvisoria e diventa vero col suo sistema. Il Tuono arriva con la spinta
e lo stato «bloccato», **insieme all'Ofuda** della Miko.

## 3. Lo stato «bloccato», un sistema per due

Lo chiedono l'Ofuda (Via dei Sigilli) e il Rombo (Tuono). È **uno solo** (MK-8, CI-1).

- **Che cosa fa**: il nemico resta fermo e non attacca per la durata. Continua a subire i colpi.
- **Il nome nei dati**: propongo **`stun`**, con `durationSeconds`. CLASSI-INSIEME gli dà solo il nome italiano;
  lo scrivo come proposta, non lo do per deciso (SC-8).
- **Due blocchi di fila**: un blocco che arriva mentre il nemico è bloccato, o subito dopo, **dura la metà**. In
  quattro, una Miko dei Sigilli e un Taiko del Tuono non devono poter tenere fermo un nemico per sempre.
- **I nemici grossi** (il Goblin Capo, T-049) restano bloccati **meno**: il quanto lo decide il Game designer.
- **Come si vede**: il nemico si ferma nella sua posa; sopra la testa gira un anello di **quattro strisce di carta**
  chiara, `campo base, fiori bianchi 3` #ece7dc. Un segno solo, uguale per l'Ofuda e per il Rombo. In più,
  l'Ofuda resta **attaccato al petto** del nemico finché il blocco dura.

## 4. Colori e fasce

Il **colore della fascia è della classe** (CI-6) e il **simbolo** è della via, in chiaro (SC-6). La **nappa** della
maestria ha il colore del simbolo (SC-5).

| Classe | Fascia | In ombra | Via | Simbolo e nappa |
|---|---|---|---|---|
| Miko | `città, oro 2` #dcab48 | `città, oro 1` #b5832c | Via della Purificazione | `campo base, fiori bianchi 4` #faf6ee |
| | | | Via dei Sigilli | `città, pozione viola 3` #c9a4f2 |
| Taiko | `campo base, foglie arancio 4` #cf7a35 | `campo base, foglie arancio 3` #b8622c | Ritmo di Guerra | `dungeon, fiamma 4` #fff0b4 |
| | | | Tuono | `città, vortice 4` #8fd9cf |

**Correggo i colori del simbolo** della scheda della classe. Il campanello in bruno (#664229) e le bacchette scure
(#3a2a22) non sono «in chiaro», come chiede SC-6, e sulle fasce di classe non si leggerebbero. Il lilla della Via
dei Sigilli e il turchese chiaro del Tuono ricordano le tinte che la scheda dava alle due vie (viola glicine,
turchese tempesta), che dopo CI-6 non sono più colori di fascia.

Altri colori:

| Oggetto | Colore |
|---|---|
| L'anello del blocco (§3) | `campo base, fiori bianchi 3` #ece7dc |
| Il cerchio a terra del Cerchio puro | `città, oro 3` #f3cd74 |
| Il velo della Barriera | `città, vetro acceso 3` #ffe0a0 |
| I segni dell'Aura del sigillo, a terra | `città, pozione viola 2` #9a6bd6 |
| L'anello del battito del Ritmo | `dungeon, fiamma 3` #ffcf62 |
| L'onda del Colpo di tuono, la polvere del Rombo | `città, vortice 4` #8fd9cf; la polvere `campo base, roccia 4` #aa9e90 |
| L'ofuda | come nella scheda della classe (§4): `casa, cera 2` #ece2c2, `dungeon, ferro 2` #2a2b33, `casa, tappeto 3` #8c3d45 |

## 5. Che cosa serve, in pratica

| Chi | Che cosa |
|---|---|
| **Game designer** | le quattro voci di `subclasses` in `classi.json` (passivo, due abilità, livello della scelta e della maestria); le otto abilità in `abilita.json`; i numeri; quanto dura il blocco sui nemici grossi |
| **Architetto** | la forma dei dati delle **zone posate a terra** (con Cacciatore e Sabotatore), della **barriera**, del **ritmo** (il battito e la finestra in rete) e dello stato **«bloccato»** (`stun`, col dimezzamento); la conferma di `knockback` |
| **Developer Godot** | i quattro sistemi qui sopra e la spinta; la forma `circle` con `affects` (MK-2), se non è già arrivata |
| **Voxel artist** | il simbolo sulle due fasce di classe (§4), con la nappa nei quattro colori; le animazioni `pure_circle`, `purifying_barrier`, `seal_aura`, `throw_ofuda`, `march_tempo`, `war_rhythm` (la testa a tempo), `thunder_strike`, `rumble`; i segni a terra e l'anello del blocco come particelle |

**Ordine.** Subito, con T-052: **Via dei Sigilli** e **Ritmo di Guerra**, con le maestrie provvisorie. Poi: lo stato
«bloccato» (Ofuda vero e **Tuono**), le zone posate e la barriera (**Purificazione**), il ritmo (Ritmo vero).

## 6. Dubbi

1. **SC-2 alla lettera non si può.** Ogni via di Miko e Taiko chiede almeno un sistema nuovo (lo diceva già la
   scheda della classe). La mia lettura: «subito» vuol dire **passivo e abilità del sanzen con ciò che c'è**, e la
   maestria in **versione provvisoria** fino al suo sistema. Se non va bene, l'alternativa è rinviare le maestrie
   delle vie «subito» finché il sistema non c'è.
2. **La nappa e le vie dello stesso colore.** Per SC-5 la nappa ha il colore del simbolo: ho scelto simboli di tinte
   diverse (bianco e lilla, giallo chiaro e turchese) perché le nappe si distinguano anche di spalle.
3. **Il catalogo** (`PERSONAGGI.md` §4) chiama ancora le vie della Miko «Purificatrice» e «Sigillatrice»: MK-3 le ha
   rinominate. Va corretto: non è un file di questa scheda.
4. **Le due dita della Via dei Sigilli** (`seal_aura`) chiedono un dito che le mani di oggi non hanno: se il modulo
   non si fa, la posa resta col pugno chiuso davanti alla bocca.

## 7. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SMK-1** | La **Via dei Sigilli** è la via «subito» della Miko (SC-2): l'Aura si fa oggi, l'Ofuda esce provvisorio (rallenta) e diventa vero con lo stato «bloccato» |
| **SMK-2** | **Via della Purificazione**: passivo `max_health` (+10 indicativo); sanzen **Cerchio puro**, una zona posata a terra che cura a battiti chi ci sta dentro; maestria **Barriera**, punti che si consumano prima della vita. Frase: «Dove il cerchio è pulito, nessuno cade.» |
| **SMK-3** | **Le cure non tolgono il posto alle pozioni**: il Cerchio puro rende al massimo meno di due terzi di una pozione, solo a chi resta fermo dentro; la Barriera non cura |
| **SMK-4** | **Via dei Sigilli**: passivo `damage` (×1,05 indicativo); sanzen **Aura del sigillo** (`circle`, `affects: enemies`, `damage` dei nemici giù); maestria **Ofuda** (`projectile` + blocco). Corregge l'ordine di §2.7. Frase: «Un foglio di carta ferma chi non sa leggerlo.» |
| **SMK-5** | Lo **stato «bloccato»** è uno solo con il Tuono: nome proposto `stun`; un secondo blocco di fila dura la metà; i nemici grossi meno; un anello di quattro strisce di carta sopra la testa |
| **SMK-6** | Simboli: **campanello**, pieno e largo in basso, in #faf6ee; **ofuda**, stretto e verticale, in #c9a4f2. Corregge i simboli scuri di §2.7 (SC-6: in chiaro) |
| **SMK-7** | **Nessuna arma della via** per la Miko: il bastone dei campanelli basta; l'ofuda è il modello del proiettile, non un oggetto |
| **SMK-8** | Il sanzen di **Suzuha**: il giro col bastone piantato (`pure_circle`) e l'ofuda lanciato sul manichino (`throw_ofuda`) |
| **STK-1** | Il **Ritmo di Guerra** è la via «subito» del Taiko (SC-2): il Tempo di marcia si fa con `circle` e la velocità; il Ritmo esce provvisorio (`damage` piccolo e lungo) e diventa vero col sistema del ritmo |
| **STK-2** | **Il Ritmo di Guerra non è il tè**: dura secondi e non una spedizione, vale vicino al Taiko, tocca il **danno** e la velocità solo come scatto di 5 secondi, **mai le ricariche**; il Ritmo premia solo chi colpisce. Si somma al tè (A-18) |
| **STK-3** | **Ritmo** diventa l'abilità attiva della maestria (10 secondi di battito), non un passivo: corregge §3.9 per SC-1. Finestra larga, giudicata sul tempo dell'input; il battito si vede oltre che sentirsi |
| **STK-4** | **Tuono**: passivo `damage_reduction` (+1 indicativo); sanzen **Colpo di tuono**, cono con `damage` e spinta (`knockback`, il nome di ARCHITETTURA §11.3); maestria **Rombo**, `circle` sui nemici con blocco. Frase: «Batti una volta sola, e che lo senta la valle.» |
| **STK-5** | Le animazioni nuove del Taiko **non battono il tamburo** (tranne `war_rhythm`, che riusa `drum_beat`): Kappa e Tengu non chiedono versioni nuove (TK-4) |
| **STK-6** | Simboli: **bacchette incrociate**, a croce e simmetriche, in #fff0b4; **fulmine**, obliquo e pieno, in #8fd9cf. Corregge le bacchette scure di §3.9 |
| **STK-7** | **Nessuna arma della via** per il Taiko: senza bacchette non c'è tamburo (TK-2) |
| **STK-8** | Il sanzen di **Dongorō**: quattro colpi sulla pancia a tempo (`march_tempo`) e il piede che fa tremare la terra (`rumble`). Frase del Ritmo: «Un tamburo solo fa marciare cento piedi.» |
