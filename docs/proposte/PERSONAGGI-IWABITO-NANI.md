# Scheda doppia — Iwabito e Nani

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> IW-1 … IW-5 e NA-1 … NA-5 di §6 sono decisioni). Ottava e nona razza del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3), in una scheda sola perché sono **le due razze basse e montanare**: vanno
> disegnate una accanto all'altra, o diventano una copia dell'altra. Scritta con le decisioni tecniche
> approvate (`docs/proposte/PERSONAGGI-ARCHITETTURA.md`, PA-R1 … PA-R10):
>
> - coordinate nelle **convenzioni del `.bbmodel`** (PA-R9): davanti **−z**, dietro **+z**, sinistro **−x**; misure
>   della **taglia bassa** dalla tabella di PERSONAGGI-ARCHITETTURA §9 punto 4 (caviglia 2, ginocchio 8, anca 13,
>   vita 15, collo 23, spalle ±6,5 e 20,5, cima 31);
> - l'anatomia **sta nel modello del corpo** della razza, su ossa loro dove si muove (PA-R3, PA-R8);
> - **niente scala** nelle animazioni (PA-R10).
>
> Tutte e due di taglia **bassa** (TN-1), corporatura **`bassa`**: i vestiti bassi calzano a entrambe. Le decisioni
> sono numerate **IW-1 … IW-5** per gli Iwabito e **NA-1 … NA-5** per i Nani (§6).

## 0. Le due in una riga

> **I Nani scavano la montagna; gli Iwabito *sono* la montagna.**

| | **Iwabito** | **Nani** |
|---|---|---|
| Materiale | **pietra viva**, con cristalli | **carne**, barba e capelli |
| Sagoma | **spalle di roccia** che sporgono sopra i vestiti, mani di pietra, **cresta di cristalli** in testa, niente capelli | **barba** grande e intrecciata, sopracciglia folte, naso a patata, capelli e **elmi** come tutti |
| Ritmo | lenti, fermi, si muovono poco | svelti, rumorosi, gesticolano |
| Colore di riconoscimento | i **cristalli** (seguono la tinta dei capelli) | gli **anelli d'oro** della barba |
| Eco | orientale (gli spiriti della roccia) | occidentale (i nani del fantasy classico) |
| Passivo | **vedono i filoni di minerale da lontano** | **mastri costruttori**: le strutture del campo base costano meno materiali (NA-1) |

Di spalle: l'Iwabito è un **masso** con due spuntoni sulle spalle e i cristalli sulla testa; il Nano è una
**testa grande con la barba che spunta ai lati** e, spesso, un elmo.

## 1. I passivi, nel gioco di oggi

- **Iwabito — «vedono i filoni di minerale da lontano»**: funziona già. Il gioco ha i **nodi di risorse** da
  raccogliere, minerali compresi, che ricrescono dopo qualche giorno (D-29, RF-62). Un Iwabito li vede da più
  lontano degli altri (la distanza è del game designer).
- **Nani — il passivo del catalogo non ha appigli**: «resistono a veleni e malattie del dungeon fuori dal
  combattimento (miasmi, cibo guasto)». Veleni, malattie e cibo che si guasta **non esistono** nel gioco. Proposta
  (NA-1): **«Mastri costruttori»: le strutture del campo base costano meno materiali.** Le strutture ci sono già
  (`gioco/dati/strutture.json`, D-06), il passivo è di economia della base e non si sovrappone agli altri (i
  Tanuki pagano meno i mercanti, i Kodama fanno crescere le piante). Ripiego: tenere i veleni per quando ci
  saranno.

## 2. Iwabito

### 2.1 Chi sono

La **gente di roccia**: *iwa* è la roccia. Sono nati dalla pietra viva delle montagne, e ne hanno la
pazienza. Vivono secoli; quando sono stanchi si siedono e, per un po', sembrano un masso come un altro.

- **Carattere**: lenti, silenziosi, testardi; **ricordano tutto**, come la pietra ricorda gli strati. Parlano
  poco e mai a vuoto.
- **Coi Nani**: un'amicizia antica e piena di cerimonie. Un Nano che vuole scavare una galleria chiede prima il
  permesso a un Iwabito.
- **Il passivo**: sentono il minerale nella montagna, come si sente un parente.

Stanno bene (senza alcun bonus) con Guerriero (Guardiano), Monaco e Paladino, e coi job di Fabbro,
Ceramista e Incisore di rune.

### 2.2 Proporzioni e anatomia

Taglia **bassa**, corporatura **`bassa`**: il corpo è quello della taglia bassa, con l'anatomia di pietra
**sopra** ai gusci dei vestiti (i vestiti stanno 0,5 fuori dal corpo; la pietra 1,5), così si vede sempre.

| Parte | Dove | Misura | Note |
|---|---|---|---|
| **Spuntoni delle spalle** | sull'osso `upper_arm_*`, in cima | 4 × 2 × 4, con due cristalli 1 × 2 × 1 | massi che sporgono **sopra** la manica: la sagoma a masso |
| **Crosta degli avambracci** | sull'osso `forearm_*`, sul fuori | 1 × 3 × 3 | una placca di pietra che esce dalla manica |
| **Mani di pietra** | `hand_*` | **5 × 4 × 5** | come le mani dei Kijin (J-2): pugni di pietra |
| Piedi | come il base | 3 × 3 × 5 | così le **scarpe comuni** calzano; scalzi o con le scarpe, a scelta |
| **Cresta di cristalli** | sulla cima della testa, a **(0, 31, +1)** | tre cristalli 1 × 3 × 1, 1 × 4 × 1, 1 × 2 × 1 inclinati all'indietro | al posto dei capelli; sotto un copricapo **si nasconde**, come la foglia dei Tanuki (PA-R2) |
| **Arcata** | sopra gli occhi, nel corpo | 8 × 1 × 2 | ferma, pesante: gli occhi stanno in ombra sotto |
| Occhi | righe 4-5 | 2 × 2 | chiari `e`/`D`, la pupilla `k`; **infossati** di 1 sotto l'arcata |
| Naso | righe 2-3 | 4 × 3 × 2 | un blocco, come `mod_naso_croce` |
| Bocca | righe 0-1 | 4 × 1 | una fessura dritta |
| **Crepe** | in tutta la texture | | linee di 1 texel più scure, che passano da un osso all'altro: la pietra |

- **Capelli**: **nessuno**. La testa degli Iwabito ha solo la cresta (come i Kappa hanno solo la frangia,
  PERSONAGGI-ARCHITETTURA §2.3).
- **Ossa nuove**: nessuna. Gli Iwabito si muovono poco, e la pietra non ondeggia.

### 2.3 Tavolozza

Il colore di riconoscimento sono **i cristalli**, che **seguono la tinta dei capelli** (K-2): una tinta da
capelli diventa una pietra preziosa, senza dati nuovi.

| Iwabito | Tinta dei cristalli | La pietra |
|---|---|---|
| **Quarzo fumé** *(predefinito)* | `hair_brown` | |
| **Citrino** | `hair_blond` | |
| **Corniola** | `hair_red` | |
| **Quarzo** | `hair_grey` | |
| **Ossidiana** | `hair_black` | |

Le **pelli di pietra** sono tinte **nuove** in `gioco/dati/tinte.json`, `use: "skin"`, solo degli Iwabito:

| ID | Pietra | Toni proposti |
|---|---|---|
| `skin_stone_granite` *(predefinita)* | **Granito** | #9a9088 · #8b827b · #7b736d · #6a635e |
| `skin_stone_basalt` | **Basalto** | #5e5a5c · #545052 · #494647 · #3e3b3d |
| `skin_stone_sandstone` | **Arenaria** | #b89a78 · #a88b6b · #977c5f · #846c52 |
| `skin_stone_marble` | **Marmo** | #d8d2ca · #cbc4bb · #bcb4aa · #aaa298 |

Grana: macchie **più grandi** di quelle della pelle (3 × 3) e le crepe; niente grana fine.

### 2.4 Espressioni

Gli Iwabito si muovono **poco e piano**: è il loro carattere, e li separa a colpo d'occhio dai Nani.
Parlano con le **palpebre** (nella texture degli occhi), la **bocca** e la **postura**.

| Espressione | Occhi e bocca | Corpo |
|---|---|---|
| **Riposo** | occhi mezzi chiusi, bocca chiusa | immobile; ogni tanto un respiro lento delle spalle |
| **Felice** | occhi aperti, la fessura della bocca che si allarga | un cenno lento del capo |
| **Arrabbiata** | occhi stretti | **i pugni che si chiudono**, un passo avanti pesante |
| **Sorpresa** | occhi del tutto aperti | la testa che si alza piano |
| **Ferita / triste** | occhi chiusi | spalle in avanti, la testa bassa |

### 2.5 Pose

1. **Riposo**: piedi larghi, braccia lungo i fianchi, immobile come un monolite.
2. **Corsa**: pesante, i pugni che oscillano; ogni passo si sente.
3. **Seduta al campo base**: **raggomitolato** con le braccia sulle ginocchia e la testa bassa: da lontano è
   un masso.
4. **Emote del sonno di pietra**: si siede raggomitolato e resta fermo; gli altri vedono una roccia coi
   cristalli.
5. **Il saluto**: un pugno di pietra appoggiato sul petto, un cenno lento.
6. **Morte**: cade su un ginocchio e resta così, come una statua; poi si accascia.

### 2.6 Vestito di base

Una voce di `vestiti.json` con la corporatura `bassa`: **kimono corto senza maniche** (così si vedono le
braccia di pietra) chiuso da una corda spessa, braghe strette ai polpacci. Gli spuntoni delle spalle e la
crosta degli avambracci stanno **fuori** dal vestito (§2.2).

## 3. Nani

### 3.1 Chi sono

I **nani** del fantasy classico, arrivati da oltre le montagne d'occidente. Costruiscono ponti, gallerie e
case che durano più di chi le ha costruite, e brindano a ogni pietra posata.

- **Carattere**: svelti, rumorosi, generosi coi loro, diffidenti coi forestieri finché non hanno diviso un
  boccale. Hanno un'opinione su ogni muro.
- **Coi Iwabito**: li rispettano come anziani. Prima di scavare, chiedono.
- **Il passivo**: sanno costruire con poco (NA-1).
- **La barba** è il loro orgoglio: la intrecciano e ci mettono un **anello d'oro** per ogni opera finita.

Stanno bene (senza alcun bonus) con Guerriero (Berserker e Guardiano), Artificiere (Polvere Nera) e Paladino,
e coi job di Fabbro, Falegname e Cuoco.

### 3.2 Proporzioni e anatomia

Taglia **bassa**, corporatura **`bassa`**: il corpo della taglia bassa **così com'è**, con le spalle larghe del
base (±6,5) su un corpo di 31: già tozzo, senza sostituzioni.

| Parte | Dove | Misura | Note |
|---|---|---|---|
| **Barba** | sull'osso `jaw` (nuovo), dal mento in giù | dipende dalla forma (§3.3) | parte del corpo, **segue la tinta dei capelli** (PERSONAGGI-ARCHITETTURA §8.4) |
| **Sopracciglia** | sull'osso `brow` (lo stesso dei Kijin) | 8 × 2 × 1, folte | della tinta dei capelli; si muovono per le espressioni |
| Occhi | righe 4-5 | 2 × 2 | `mod_occhio_chiaro`, piccoli sotto le sopracciglia |
| Naso | righe 2-4 | **4 × 3 × 3**, tondo | il **naso a patata**, un po' più rosso della pelle |
| Bocca | righe 0-1 | | nascosta dalla barba; si vede solo quando la barba si apre (`jaw`) |
| Mani e piedi | come il base | | grandi sul corpo basso; scarpe comuni |

- **Capelli**: quelli comuni della corporatura `bassa` (PERSONAGGI-ARCHITETTURA §2.3). **Elmi e cappelli
  calzano** senza fori: la cima è `libera` (PA-R2). L'elmo del nano è un'immagine da tenere.
- **Ossa nuove**: `jaw` (la barba che si muove quando parla e ride) e `brow` (le sopracciglia).

### 3.3 Le barbe (un tratto, PA-R8)

| Forma | Misura | Note |
|---|---|---|
| **Lunga intrecciata** *(predefinita)* | 8 × 8 × 3, che si chiude in una treccia 2 × 3 × 2 con l'anello d'oro | arriva al petto basso |
| **Due trecce** | due trecce 2 × 7 × 2 dai lati del mento, un anello ciascuna | |
| **Squadrata** | 8 × 4 × 3 | corta e larga, come un blocco |
| **Nessuna** | — | restano le sopracciglia e i baffi corti 6 × 1 × 1 |

Da dietro la barba **spunta ai lati del collo**: è la sagoma del Nano anche di spalle.

### 3.4 Tavolozza

Il colore di riconoscimento sono **gli anelli d'oro** della barba (i toni di `cloth_ochre`, #d5b55c · #c19d45).

| Parte | Colore |
|---|---|
| Pelle | le tinte `skin_*` comuni, come gli Umani |
| Barba, sopracciglia, capelli | **la tinta dei capelli**, tutte le sei (nero, bruno, castano, biondo, rosso, grigio) |
| Naso e guance | un tono più rosso della pelle, nella texture |
| Anelli della barba | i toni di `cloth_ochre` |

### 3.5 Espressioni

I Nani si muovono **tanto**: gesticolano, ridono con tutto il corpo.

| Espressione | Sopracciglia (`brow`) | Barba (`jaw`) | Corpo |
|---|---|---|---|
| **Riposo** | dritte | ferma | pugni sui fianchi |
| **Felice** (la risata) | su di 15° | **si apre e sobbalza** | la pancia che trema di risate, la testa all'indietro |
| **Arrabbiata** | **giù di 25°** al centro | chiusa, in avanti | un dito puntato |
| **Sorpresa** | su di 25° | aperta | un passo indietro |
| **Sospettosa** | una su e una giù (le due metà si muovono insieme: giù di 10° di lato) | chiusa | braccia conserte |
| **Ferita / triste** | giù di 10° ai lati | ferma | spalle in giù |

### 3.6 Pose

1. **Riposo**: piedi larghi, pugni sui fianchi, il mento alto.
2. **Corsa**: passi corti e decisi, le braccia che pompano.
3. **Seduta al campo base**: su un ceppo (o per terra), un boccale in mano.
4. **Emote del brindisi**: alza il boccale, beve, si pulisce la barba col dorso della mano.
5. **Il saluto**: un colpo di pugno sul petto e un mezzo inchino.
6. **Morte**: cade all'indietro, rigido come un tronco.

### 3.7 Vestito di base

Una voce di `vestiti.json` con la corporatura `bassa`: **tunica** di lana a maniche lunghe, **cintura larga**
con la fibbia grande, braghe e **stivali** (le scarpe comuni). L'eco occidentale sta qui: nessun kimono.

## 4. Capsula, camera, oggetti (per tutte e due)

- **Capsula uguale per tutte le razze** (J-6), **camera unica** (PA-R4), **oggetti in mano della stessa misura**
  (TN-7). La schiena è libera per entrambi: gli oggetti da schiena restano sulla schiena. Sugli Iwabito gli
  spuntoni delle spalle possono toccare una faretra: si guarda nel foglio dei vestiti.

## 5. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| `iwabito.bbmodel`: corpo basso con spuntoni, crosta, mani di pietra, cresta, arcata, crepe | voxel artist | nuovo; nessun osso nuovo |
| `nani.bbmodel`: corpo basso con barba (quattro forme), sopracciglia, naso | voxel artist | nuovo; ossa `jaw` e `brow` |
| animazioni di riposo ed espressioni | voxel artist | nuove, nei modelli (PA-R3) |
| tinte `skin_stone_*` in `gioco/dati/tinte.json` | game designer o developer | 4 voci nuove |
| i due vestiti di base | lo script dei vestiti | 2 voci nuove di `vestiti.json`, corporatura `bassa` |
| razze `iwabito` e `dwarf` in `gioco/dati/razze.json` (`visual`, `build: bassa`) | developer / game designer | 2 voci nuove |
| passivo «vedono i filoni da lontano» | game designer e developer | effetto nuovo, sui nodi di risorse che ci sono già |
| passivo «mastri costruttori» | game designer e developer | effetto nuovo, sul costo delle strutture che ci sono già |
| testi it/en | chi scrive i testi | nuovi |

Le due razze **non aspettano nessun sistema**: i loro passivi lavorano su nodi e strutture che il gioco ha già.

## 6. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| IW-1 | Iwabito di **taglia bassa**, corporatura `bassa`, con **anatomia di pietra fuori dai vestiti**: spuntoni sulle spalle, crosta sugli avambracci, mani di pietra 5 × 4 × 5 |
| IW-2 | **Niente capelli**: una **cresta di cristalli** che si nasconde sotto i copricapi |
| IW-3 | I **cristalli seguono la tinta dei capelli** (quarzo fumé, citrino, corniola, quarzo, ossidiana) e sono il colore di riconoscimento |
| IW-4 | Quattro **pelli di pietra** solo loro: granito (predefinita), basalto, arenaria, marmo |
| IW-5 | Si muovono **poco e piano**; la loro emote è il **sonno di pietra** |
| NA-1 | Il passivo dei Nani diventa **«mastri costruttori»: le strutture del campo base costano meno materiali**. Ripiego: tenere i veleni per quando ci saranno |
| NA-2 | Nani di **taglia bassa**, corporatura `bassa`, **senza sostituzioni**: capelli, elmi e scarpe comuni calzano |
| NA-3 | **Quattro barbe** alla creazione: lunga intrecciata (predefinita), due trecce, squadrata, nessuna; la barba sta sull'osso `jaw`, le sopracciglia su `brow` |
| NA-4 | Gli **anelli d'oro** della barba sono il colore di riconoscimento |
| NA-5 | Vestito di base **occidentale** (tunica, cintura, stivali); si muovono **tanto**, al contrario degli Iwabito |
