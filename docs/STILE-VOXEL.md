# Stile voxel — Sanzen

> **Dal 12/12/2026** i modelli sono in Blockbench e la vista è in terza persona: dove questa guida dice altro,
> valgono `docs/ARCHITETTURA.md` §7.4 e D-53. Per lo stile cambia una cosa: il personaggio si guarda da 1-3 m,
> quasi sempre di spalle, quindi schiena, nuca e dietro delle gambe si curano quanto il viso.

**Versione 1.4 — proposta da approvare.** Guida di stile per chi fa i modelli `.voxt`. Il riferimento
principale **per le misure del corpo** è `docs/fonti/stile/template-misure-riferimento-chatgpt.webp` (il
«Voxel Character Template», §3.1); per lo stile, i moduli e la tavolozza resta
`docs/fonti/stile/base-modulare-riferimento-chatgpt.webp` (un manichino a blocchi e le tavole dei moduli:
forme di testa, orecchie, bocche, nasi, occhi, accessori, busti, braccia, gambe e la tavolozza). Per i mostri vale anche `docs/fonti/stile/goblin-riferimento-chatgpt.webp` (il goblin in 4
viste e 3 scene), per il carattere e i materiali, non per la scala.

Ogni personaggio nasce dal **modello base** (§9): un manichino a blocchi neutro, con lo **scheletro
comune** e le articolazioni, in `gioco/asset/voxel/base_*.voxt`. I tratti del viso, le orecchie, i
cappelli e le varianti di busto, braccia e gambe sono **moduli**, ognuno un **nodo figlio dell'osso** che
lo porta (§10). Anteprime: `mockups/proposte/voxel-base.html` (il template accanto alla nostra tavola del
corpo, nello stesso impaginato, e il confronto ingrandito alla stessa altezza) e `mockups/proposte/voxel-moduli.html` (quote, pose di prova, combinazioni).

Novità della 1.4 (12/12/2026): la nota qui sopra, §2 e §13 seguono la vista in terza persona (D-53).

Novità della 1.3 (rifiniture finali approvate dall'utente, solo il corpo):

- **Mano 4 × 3 × 4** che continua il blocco del polso 4 × 2 × 4: il polso non sembra un bracciale.
- **Bacino 10 × 2 × 4** che scende fino all'attacco delle cosce: si legge come fianchi, senza alette.
- **Grana solo a macchie** di 2 × 2 × 2 voxel a ±7 %, senza variazione per voxel: tre toni dell'argilla.

Novità della 1.2 (correzioni approvate dall'utente, sempre solo il corpo):

- **Busto più pieno, a strati** come il riquadro «Torso» (§9.2): petto 10 × 5 × 5 a spalle squadrate, un
  po' più largo della testa, con le braccia attaccate ai lati (larghezza totale 16); sotto, addome 8, vita
  6 (il gradino più stretto) e bacino che sporge appena ai lati (10 sopra, 8 sopra le cosce).
- **Ginocchio e polso integrati**: un blocco 4 × 2 × 4 che contiene l'arto 3 × 3, più largo di 1 sul fuori
  e sul davanti, in linea sul dentro (le gambe accostate non si toccano); niente strisce né fessure.
- **Grana come il template** (§4.2): macchie di 2 voxel a ±5 % e, dentro, un tono per voxel a ±4 %: nove
  toni dell'argilla.

Novità della 1.1 (scelta dell'utente: «Sì, arti 3×3»; sempre solo il corpo):

- **Arti 3 × 3** e più lunghi in proporzione (§9.2): braccio 3 × 6 × 3, avambraccio 3 × 5 × 3, mano
  3 × 3 × 3; coscia e gamba 3 × 7 × 3, piede 3 × 3 × 5. Larghezza con le braccia 14.
- **Simmetria degli arti larghi 3**: i file sono del lato sinistro (celle da −1 a 2 attorno al pivot) e il
  destro li monta a specchio; le cosce si montano **a mezzo voxel** (x ±1,5), così fra le due resta
  **1 voxel**. Il montaggio accetta ora posizioni intere o a mezzo voxel (§10.3). **[da recepire:
  architetto]** la posizione a mezzo voxel di una parte nella scena (0,5/16 m).
- **Ginocchio e polsino come il template**: coscia e gamba allineate, col blocco del ginocchio 3 × 2 × 1 che
  sporge di 1 davanti in cima alla gamba; un polsino 3 × 1 × 5 in fondo all'avambraccio; niente fessure.
- **Busto 11** (17 → 28): bacino 8 × 2, vita 6 × 2, petto 8 × 6 × 5, spalline e collo 1; anca a 17,
  ginocchio a 10, caviglia a 3, gomito a 21, punta delle dita a 13.
- **Toni** a macchie di 2 voxel a **±6,5 %** (§4.2).

Novità della 1.0: **il corpo dal «Voxel Character Template»** (1 blocco del template = 2 voxel nostri).
Questo giro tocca solo il corpo del base; i moduli restano come nella 0.9 e si rifanno dopo (decisione
dell'utente: «prima il modello del personaggio, le decorazioni dopo»).

- **Proporzioni del template × 2** (§3.1): testa 8, busto 10 (bacino «a slip» 2, vita 2, petto 5, collo 1),
  gambe 18; alto 36.
- **Sezioni 4 × 4** per braccio, avambraccio, coscia e gamba (niente più profondità 5); mano 4 × 4 × 4,
  piede 4 × 4 × 6. Braccio e avambraccio lunghi 5, coscia e gamba lunghe 7; il gomito si legge
  dall'avambraccio sfalsato di 1 in avanti, il ginocchio dalla gamba arretrata di 1 (§9.2).
- **Spalline leggere** sopra le spalle ai lati del collo; bacino più largo in basso (10) sopra le cosce.
- **Vista principale** come il «Full Body Overview»: tre quarti a 15°, gamba avanti, braccia appena
  staccate (5°) e appena piegate; quote disegnate sul modello (§9.3).
- **Toni** a macchie di 2 voxel a ±4,5 % (§4.2).
- I moduli del corpo (cinghie, bende, braghe) sono ancora fatti per le sezioni della 0.9 e su quelle 4 × 4
  non calzano: si rifanno con le decorazioni.

Novità della 0.9, dalla seconda lettura del confronto ingrandito (sostituisce la 0.8 dove le contraddice):

- **Niente blocchi-spalla**: il petto è largo quanto la testa (8) e le braccia (4) si attaccano subito ai
  suoi lati, con la cima in piano col petto: larghezza totale 16 (§9.2).
- **Braccia più lunghe e quasi verticali**: aperte di 9°, braccio e avambraccio lunghi 5 tutti e due, la
  mano 4 × 2 × 5 appena accennata, quasi la continuazione dell'avambraccio (§9.2).
- **Bacino a blocco** 8 × 2 × 4 da cui partono **due gambe parallele**: niente apertura a V e niente
  blocchetto all'inforcatura; nella `falcata` una gamba va avanti e l'altra indietro (§9.3).
- **Piedi più corti e più alti**: 5 × 3 × 6 (§9.2).
- **Toni**: scacchiera ±3 % a macchie di 2 voxel (§4.2); nella resa le facce in alto sono nettamente più
  chiare, e una parte ruotata non si fa più occlusione da sola (§8).

Novità della 0.8, dopo il confronto ingrandito col «Base Model» del riferimento («ci siamo quasi»):

- **Corpo a due blocchi**: petto 8 × 7 × 5 sopra un addome più stretto (vita e bacino 6 × 4), con la linea
  di vita leggibile; collo 4 × 1 visibile; spalle a blocco 4 × 2 × 5 oltre la larghezza della testa (§9.2).
- **Braccia a sezione 4 × 5**, aperte di 14°, braccio e avambraccio sfalsati al gomito (l'avambraccio è
  più sottile dietro e piegato in avanti) e la **mano a blocco distinto** 5 × 3 × 5 (§9.2).
- **Gambe**: cosce 4 × 5, gamba 4 × 4 arretrata di 1 sul davanti (il ginocchio è il cambio di blocco),
  2 voxel fra le gambe, gambe più lunghe (17) e **piedi** 5 × 3 × 7 che sporgono di 3 (§9.2).
- **Le parti non simmetriche attorno al pivot** (mano, piede, nucleo dell'anca) sono scritte per il lato
  sinistro e montate **a specchio** per il destro, come occhi e orecchie (`parte … specchio`, §10.3, §12).
- Le **fessure fra spalla e braccio** sono chiuse: il braccio sale di uno strato pieno dentro il blocco
  della spalla (§9.3).
- **Tavola**: il base in **falcata** come il manichino del riferimento, la posa neutra a parte, e un
  **confronto ingrandito** riferimento/nostro alla stessa altezza; moduli alla scala più grande che entra
  nel riquadro, coi pixel per voxel accanto al titolo; orecchie più spesse (§10.2).
- **Resa più contrastata**: fianchi in ombra più scuri, occlusione più forte, scacchiera ±5 % (§4.2, §8).

Novità della 0.7, dopo la scelta dell'utente («Sì, 36 voxel») e la revisione del render 0.6:

- **Base alto 36** (4,5 teste): petto 8, bacino 4, gambe 15; la scena lo scala (§2).
- **Spalle a blocco nel busto** (§9.2): la cima delle spalle resta in piano e il braccio si apre sotto di
  lei, così le due braccia si innestano allo stesso modo nella spalla.
- **Gamba a blocco continuo**: niente rotula a lastra, coscia e gamba della stessa sezione (§9.2).
- **Gomito leggibile**: l'avambraccio è piegato di 10° in avanti e aperto di 4° nella posa neutra, con la
  sfera del gomito ridotta a uno strato 2 × 2, così all'articolazione non sporge niente (§9.3).
- **Moduli con più volume**: zanne lunghe 3, orecchio a punta spesso 3 all'attacco; nuove **braghe**
  (`mod_coscia_braghe`) fra le varianti delle gambe (§10.2).

Novità della 0.6, dopo la revisione dell'utente dell'11/12/2026 («non somiglia al riferimento»):

- **Scala 1/16 m per tutto** (§2): annulla il 1/32 dei personaggi della 0.2-0.5.
- **Misure prese dal riferimento** (§3) e modello base rifatto con quelle proporzioni: testa cubica 8,
  spalle a blocco che sporgono di lato, braccia e gambe 4 × 4, gambe separate, piedi a blocco (§9).
- **Moduli come nodi figli** (opzione C, decisione dell'utente, §10): niente fusione nei modelli.
- **Tavolozza del riferimento** (§4) con la **scacchiera morbida** per voxel nei file (§4.2).
- **Anteprima resa come il riferimento** (§8): niente contorni, luce morbida dall'alto, sfondo blu notte.
- Il base e i moduli a 1/32 e i goblin della 0.1 sono in `gioco/asset/voxel/archivio/`, i loro montaggi
  in `prova/montaggi/archivio/` e i generatori in `prova/archivio/`: messi da parte, non cancellati.

Le regole del formato restano quelle di `docs/ARCHITETTURA.md` §7.4; ciò che qui tocca il formato, la
scena o il motore è segnato **[da recepire: architetto]**.

## 1. In una frase

Personaggi **a blocchi**, come un manichino di legno: testa cubica grande, spalle squadrate, arti a
sezione quadrata, **facce piane** con una **lieve scacchiera di toni** voxel per voxel, colori spenti e
caldi; la luce del motore è morbida e viene dall'alto, le ombre tirano al blu. Brillano solo gli occhi.

## 2. Scala e risoluzione — decisione dell'utente, da recepire in ARCHITETTURA §7.4

- **1 voxel = 1/16 m per tutto**: personaggi, mostri, oggetti tenuti in mano e ambiente. È la scala che
  §7.4 già dice; la riga `scala 32` proposta nella 0.2 non serve più.
- **Base alto 36 voxel, testa 8 voxel di lato** (decisione dell'utente dell'11/12/2026, «Sì, 36
  voxel», che sostituisce il «~28-32»): 4,5 teste, vicino alle 4,8 misurate sul riferimento. A 1/16 sono
  2,25 m: la scena del `visual` lo **scala a 0,75** (1,69 m) senza cambiare i file; le celle
  d'ambiente restano a 1/16. **[da recepire: architetto]** il fattore della scena.
- Ogni dimensione di questa guida è **in voxel a 1/16 m**.

## 3. Le misure del riferimento

### 3.1 Il template delle misure → voxel nostri (base 1.0)

Il template scrive le misure in «blocchi»; i numeri sono in parte incoerenti (è un'immagine generata), quindi
contano anche i blocchetti visibili. La lettura: **1 blocco del template = 2 voxel nostri**, così il suo
18/4 coincide col nostro 36/8 (4,5 teste). Le altezze contate sul «Full Body Overview» (15 px a voxel).

| Parte | Template (scritto) | Template (contato, in voxel) | Base 1.1 (voxel a 1/16 m) |
|---|---|---|---|
| Altezza | 18 blocchi (≈ 1,8 m) | 36 | **36** (1,69 m in scena a 0,75) |
| Testa | 4 × 4 × 4 | ~8 | **8 × 8 × 8** |
| Busto | 5 alto × 4 largo; petto con spalline, vita più stretta, bacino «a slip» | spalle a ~27,5, inforcatura a ~16,5, petto ~1,2 teste | **11** (17 → 28) a strati: bacino 10 × 2, vita 6 × 1, addome 8 × 2, petto 10 × 5 × 5, collo 4 × 1 |
| Sezione degli arti | 2 × 2 | ~3 | **3 × 3** |
| Braccio · avambraccio · mano | 4×2×2 · 4×2×2 · 2×2×2 | gomito ~21, polso ~16, dita ~13 | **3 × 6 × 3 · 3 × 5 × 3 (polso 4 × 2 × 4) · 4 × 3 × 4**: gomito 21, polso 16, dita 13 |
| Coscia · gamba · piede | 4×2×2 · 4×2×2 · 2×3×3 | ginocchio ~9-10, caviglia ~3 | **3 × 7 × 3 · 3 × 7 × 3 (ginocchio 4 × 2 × 4) · 3 × 3 × 5**: anca 17, ginocchio 10, caviglia 3 |
| Fra le gambe | — | ~1 | **1** (cosce a x ±1,5) |
| Larghezza | 6 blocchi (≈ 1,6 m) | ~14-16 con le braccia | **16** con le braccia (petto 10), 7 alle gambe |

Scarti voluti: il template scrive gli arti 2 × 2 (4 × 4 voxel), ma contati sono ~3: l'utente ha scelto
3 × 3. Il piede è un blocco 3 × 3 × 5 senza collo del piede, come quello contato.

### 3.2 Il primo riferimento (base modulare)

## 3. Le misure del riferimento

Misurate contando i blocchi visibili nell'immagine (1536 × 1024): la faccia della testa del manichino è
larga ~185 px su 8 blocchi, cioè ~23 px a voxel; nelle tavole dei moduli una testa è larga ~95 px, cioè
~12 px a voxel. Le misure sono in voxel con la testa di 8.

| Parte | Nel riferimento | Nel base 0.9 (36 voxel; per la 1.0 vale §3.1) |
|---|---|---|
| Altezza totale | **~38** (885 px dalla cima della faccia a terra): **4,8 teste** | **36**: 4,5 teste (decisione dell'utente, §2) |
| Testa | cubo **8 × 8 × 8**, spigoli vivi, facce piane, nessun tratto | 8 × 8 × 8 |
| Collo | **4 × 1 × 4**, visibile fra testa e spalle | 4 × 1 × 4 |
| Petto | **8 largo × 8 alto × ~4 profondo**, largo quanto la testa, più largo della vita | 8 × 7 × 5 |
| Vita e bacino | vita ~6-7, una linea; bacino «a slip» largo quanto l'addome, da cui partono le gambe | vita 6 × 1 × 4 e bacino 8 × 2 × 4 |
| Spalle | niente blocchi-spalla: le braccia sono **attaccate ai lati del petto**, la cima in piano con lui; larghezza ~16 | braccia da x 4 a 8, cima a 27 col petto; larghezza 16 |
| Braccio | sezione **~4-4,5**, quasi verticali (~8-10°); braccio e avambraccio di lunghezza simile, mano appena accennata | sezione 4 × 5, aperte di 9°; braccio 5, avambraccio 5 (4 × 4), mano 2 (4 × 5) |
| Punta delle dita | appena sotto l'**inforcatura** (~1-2) | 15 (inforcatura 17; 14,7 misurata con le braccia aperte) |
| Gambe | **~17** dall'inforcatura a terra: coscia ~6, stinco ~7 un po' più stretto, piede ~3 | 17: coscia 7, gamba 7 arretrata di 1, piede 3 |
| Sezione delle gambe | **~4,5** | coscia 4 × 5, gamba 4 × 4 |
| Fra le gambe | **~1,5**, gambe quasi parallele | 2 (anche a ±3), parallele |
| Piedi | blocchi **~5 × 3 × 5-6**, più grandi della gamba | 5 × 3 × 6, sporge di 2 in avanti |
| **Occhi** | **2 × 2**, quadratini a 4 toni (chiari, gialli, verdi); uno è un'orbita scura con la pupilla arancio | 2 × 2 × 1, sporgono di 1 |
| **Bocche** | 6-7 larghe × 2-3 alte, con labbro e angoli in su; zanne 1 × 2 in su o in giù; una con la lingua rossa | 6 × 2-3 |
| **Nasi** | 3-4 larghi × 2-3 alti; un grugno 5 × 3 con 2 narici; uno a uncino | 4 × 2, 4 × 3, 2 × 4 |
| **Orecchie** | chunky: a punta larghe alla base (~6) e lunghe ~8; ovali; a blocco; tonde | da 2 × 4 × 3 a 8 × 8 × 3 |
| **Forme di testa** | cubo; cubo con le guance; cubo col muso in basso; cranio con la cresta | le 4, §10.2 |
| **Busti, braccia, gambe** | 4 varianti ognuno: liscio, cinghia a tracolla, fasce e bende scure in rilievo di 1, braghe | busto 2, braccia 2, gambe 3 (fascia, braghe, bende), §10.2 |

Con la testa di 8 il riferimento misura ~38 voxel (4,8 teste); il base 0.9 ne ha 36 (4,5 teste), come ha
scelto l'utente: le gambe sono lunghe quanto nel riferimento (17), il petto è 1 voxel più basso.
Le larghezze, lette sul confronto ingrandito di `voxel-base.html`: petto largo quanto la testa, braccia
di circa mezza testa ai suoi lati, 2 teste in tutto.

## 4. Tavolozza e uso del colore

### 4.1 La tavolozza comune

Presa dal riferimento (i 12 campioni della «Color Palette» e i colori del manichino e dei moduli). Un
simbolo vale **lo stesso colore in tutti i file** (lo controlla `python prova/anteprima_voxt.py
verifica`); un file elenca solo i simboli che usa. Un colore nuovo entra qui prima che in un file.

| Materiale | Simboli e colori | Note |
|---|---|---|
| Argilla (base e moduli) | `i` #a5857f · macchie `j` #997c76 (−7 %), `I` #b18e88 (+7 %) · `g` #7a5d5c cavità |
| Quasi nero | `k` #3d303c | orbite, pupille, narici |
| Bocca | `K` #573a3d interno · `w` #e7cfbe punta delle zanne · `W` #cbb3a2 zanne | |
| Lingua | `T` #90454c · `R` #7a343f in ombra | l'unico rosso del viso |
| Occhi | `e` #cdb9b3 · `D` #c1ada8 chiari · `E` #f1c669 · `F` #e6b25a gialli · `G` #9ac563 · `H` #8eb95c verdi · `O` #e39a45 pupilla arancio | gialli, verdi e arancio sono **emissivi** |
| Cinghie di cuoio | `c` #462e31 · `d` #5b3e40 | la tracolla, le cinghie del braccio |
| Fasce di stoffa | `b` #654f59 · `B` #54434d | grigio-viola, come le fasce delle braccia del riferimento |
| Bende scure | `t` #40313d · `u` #4a3238 | gambe |

Campioni del riferimento per le specie e i materiali che verranno (si ritinge l'argilla con `tinta`,
§10.3): verde #789550, verde spento #67774e, oliva #7b7561, bruni #765240 · #674743 · #5b3e40, rosso
#7a343f, ocra #ce925d, lavanda #978ea1, scuro #473e4a, chiaro #b9a8a2. I colori della 0.5 (goblin)
restano solo nei file d'archivio, che la verifica non legge.

### 4.2 La scacchiera morbida

- La pelle ha la **grana del template**: macchie di 2 × 2 × 2 voxel, una su quattro più scura e una su
  quattro più chiara (±7 %), con un tono solo dentro la macchia; scelte con un hash della posizione così che
  non si formino righe. Si vede da vicino come nel template e da lontano resta un colore solo.
- I toni di cavità (`g`) e il quasi nero (`k`) si mettono a mano, solo dove c'è un incavo.
- Fasce, cinghie e bende hanno 2 toni, 2 voxel su 3 il primo.
- Niente sfumature lisce, niente nero `#000000` né bianco `#ffffff`, **niente contorni dipinti**: le
  linee fra i blocchi vengono dalla luce e dall'occlusione del motore (§8).

## 5. Materiali

| Materiale | Forma e regole |
|---|---|
| Argilla, pelle | blocchi pieni a facce piane, spigoli vivi; nessun bozzo |
| Cuoio | cinghie larghe 2 che sporgono di 1 (la tracolla), toni `c`/`d` |
| Stoffa | fasce alte 1-3 che girano attorno al blocco e sporgono di 1, angoli smussati |
| Bende | giri alti 1, distanti 1, sporgono di 1 |
| Osso | zanne 1 × 3 e denti, `W` alla base e `w` in punta |

## 6. Silhouette e leggibilità

- **La prova della sagoma**: di fronte, in un colore solo, si legge la testa cubica, le braccia
  ai lati del petto, le gambe separate e i piedi.
- I moduli che fanno la specie (orecchie, muso, cresta) cambiano la sagoma della testa; occhi, naso e
  bocca si leggono dal colore.
- **Contrasto di valore**: l'argilla è media, cinghie e bende scure; i punti chiari sono pochi (occhi,
  zanne). Ogni personaggio ha **un solo colore saturo di riconoscimento**.

## 7. Dettagli del viso

| Dettaglio | Misura | Posizione sulla testa cubica (righe dal basso, 0-7) |
|---|---|---|
| Occhi | 2 × 2, sporgono di 1 | righe 4-5, colonne 1-2 dal centro |
| Naso | al più 4 largo e 3 alto; dalla riga 4 in su al più 2 largo | dalla riga 2 |
| Bocca | 6 largo, al più 2 righe sulla faccia (zanne e lingua possono scendere sotto il mento) | righe 0-1 (gli angoli e le zanne di lato fino alla 2) |
| Orecchie | sul fianco, dalla riga 3 | |

Con queste regole **ogni naso sta con ogni bocca e ogni occhio** senza sovrapporsi: la prova è montare le
24 coppie naso-bocca sulla testa cubica e contare i voxel in comune fra i nodi (0).

## 8. Luce e ambiente: che cosa è del modello e che cosa del motore

| Effetto del riferimento | Dove si fa | Stato |
|---|---|---|
| Colore di base e scacchiera morbida | **`.voxt`** (colori per vertice) | si fa ora |
| Luce morbida dall'alto: cima nettamente più chiara (×1,15), davanti ×0,92, fianco in ombra ×0,5 e più blu | **motore**: luce direzionale e ambiente fredda | [da recepire: architetto] |
| Occlusione ai bordi e negli angoli, anche fra un osso e l'altro | **motore**: AO per vertice nell'importatore, o SSAO | [da recepire: architetto] |
| Occhi che brillano (appena) | **motore**: canale emissivo; nel `.voxt` un colore è emissivo se il nome contiene `(emissivo)` | [da recepire: architetto] |
| Ombra morbida a terra, sfondo blu notte | **motore** e livello | fuori dai modelli |

L'anteprima (`prova/tavola_voxt.py`) imita la colonna «motore»: raster senza contorni, luce morbida
dall'alto, ombre fredde, occlusione interpolata sulle facce e calcolata anche fra le parti, un bagliore
appena accennato sugli emissivi, sfondo #22222b. Colori misurati sul nostro render (faccia davanti
#977a7e, cima #c09a99, fianco #53444f) contro il manichino del riferimento (#a38481, #b79b98, #66505a):
il contrasto è più forte del riferimento misurato, perché a occhio il nostro sembrava piatto.
L'occlusione si calcola fra parti diverse, mai di una parte su sé stessa. È un'imitazione: il giudizio finale si dà nel gioco.

## 9. Il modello base e lo scheletro comune

Il modello base è un manichino **neutro**, in argilla, senza vestiti né tratti. File:
`gioco/asset/voxel/base_*.voxt`. Montaggio di prova: `prova/montaggi/base.montaggio`. Generatore:
`python prova/genera_base.py` (scrive il base e i moduli: si cambia lì e si rigenera).

### 9.1 Lo scheletro comune

Un osso è una parte rigida; il suo pivot è il **centro dell'articolazione** che lo lega al padre. I nomi
sono in inglese e valgono per tutti i personaggi e le specie, e quindi per le animazioni condivise. `_l`
è il lato sinistro del modello (+x), `_r` il destro (−x). Il modello guarda +z.

| Osso | Padre | File | Pivot | Posizione del pivot nel padre |
|---|---|---|---|---|
| `pelvis` | — (radice) | `base_pelvis` | centro fra le anche | (0, 17, 0) dal suolo |
| `torso` | `pelvis` | `base_torso` | vita | (0, 2, 0) |
| `head` | `torso` | `base_head` | sopra il collo | (0, 9, 0) |
| `upper_arm_l` / `_r` | `torso` | `base_upper_arm` | spalla, al lato del petto | (±6, 6, 0) |
| `forearm_l` / `_r` | `upper_arm_*` | `base_forearm` | gomito | (0, −4, 0) |
| `hand_l` / `_r` | `forearm_*` | `base_hand` | polso | (0, −5, 0) |
| `thigh_l` / `_r` | `pelvis` | `base_thigh` | anca | (±1,5, 0, 0) |
| `shin_l` / `_r` | `thigh_*` | `base_shin` | ginocchio | (0, −7, 0) |
| `foot_l` / `_r` | `shin_*` | `base_foot` | caviglia | (0, −7, 0) |

Le ossa di un lato e dell'altro usano lo **stesso file**: scritto per il lato sinistro, il destro lo monta
**a specchio** in x attorno al pivot (come occhi e orecchie). Nella 1.1 gli arti sono larghi 3: le celle vanno da
−1 a 2 attorno al pivot (il centro è a mezzo voxel dal pivot) e il destro è lo specchio del sinistro; le
cosce si montano a x ±1,5 perché fra le due resti 1 voxel. **[da recepire: architetto]**
lo specchio di una parte nella scena (una mesh ribaltata dall'importatore, non una scala negativa).

### 9.2 Proporzioni del base

| Misura | Voxel (1/16 m) |
|---|---|
| Altezza | **36** (2,25 m, 1,69 m con la scena a 0,75): 4,5 teste |
| Altezze dal suolo | caviglia 3 · ginocchio 10 · anca e inforcatura 17 · bacino 17-19 · vita 19-20 · addome 20-22 · petto 22-27 · gomito 21 · spalla (pivot) 25 · cima del petto e delle braccia 27 · collo 27-28 · testa 28-36 · polso 16 · punta delle dita 13 |
| Larghezze | testa 8 · petto 10 · addome 8 · vita 6 · bacino 10 · con le braccia 16 · gambe da x 0,5 a 3,5 (7 in tutto, 1 fra le gambe) |

| Osso | Blocchi (largo × alto × profondo) |
|---|---|
| `head` | cubo 8 × 8 × 8 |
| `torso` | vita 6 × 1 × 4 · addome 8 × 2 × 5 · petto 10 × 5 × 5 a spalle squadrate (sporge di 1 sul davanti) · collo 4 × 1 × 4 |
| `pelvis` | 10 × 2 × 4, fino all'attacco delle cosce (i fianchi) |
| `upper_arm` · `forearm` · `hand` | 3 × 6 × 3 (2 strati sopra il pivot) · 3 × 5 × 3 col polso 4 × 2 × 4 in fondo · 4 × 3 × 4, che continua il polso |
| `thigh` · `shin` · `foot` | 3 × 7 × 3 · 3 × 7 × 3 col ginocchio 4 × 2 × 4 in cima · 3 × 3 × 5 (sporge di 2 in avanti) |

Regole, da tenere in ogni personaggio derivato:

- **La testa è un cubo** a facce piane, larga quanto il petto: le facce sono il posto dei moduli (§10).
- **Il corpo è a strati**: petto largo a spalle squadrate, addome, la vita più stretta, il bacino largo
  10 (i fianchi) da cui partono le gambe.
- **Niente blocchi-spalla**: le braccia si attaccano ai lati del petto, con la cima in piano con lui.
- **Arti 3 × 3, coscia e gamba lunghe uguali e allineate**; il ginocchio e il polso sono un blocco 4 × 2 × 4
  che contiene l'arto (più largo di 1 sul fuori e sul davanti, in linea sul dentro); la mano è un blocco 4 × 3 × 4 che continua il polso.
- **Le gambe sono accostate e parallele**: anche a ±1,5, 1 voxel fra le cosce; i piedi sporgono in avanti.
- Punta delle dita a metà coscia (13, 5 sotto l'inforcatura), come nel template.

### 9.3 Le giunture

- **Una sfera su ogni pivot, dentro i blocchi.** Oltre il pivot il figlio porta solo il **nucleo** del
  giunto (un blocchetto di 2-3 voxel di lato), che nella posa neutra sta dentro il padre: ruotando, fra le
  due parti non si apre un buco e non sporge niente.
- **La spalla**: il braccio sale di 2 strati sopra il pivot, in piano col petto; aprendosi, il suo lato
  interno entra nel petto e fra i due non si apre una fessura. Il nucleo dell'anca resta dentro il bacino.
- **Posa neutra**: braccia appena staccate (4°), avambracci piegati in avanti di 6°, gambe parallele. Nei file gli arti sono dritti lungo la griglia; gli angoli li mette la scena.
- **Posa della vista principale, `falcata`**: come il «Full Body Overview» del template, gamba destra
  avanti e sinistra indietro, braccia appena staccate (6°) e appena piegate, bacino e busto che ruotano di
  qualche grado; camera di tre quarti a 15°, con le quote (36; 8 + 11 + 17; 16) disegnate sul modello. La
  posa neutra è a parte, accanto, nel confronto ingrandito e nel riquadro delle viste.

### 9.4 Le pose di prova

Il montaggio dichiara la gerarchia, la posa neutra e le pose di prova; `voxel-moduli.html` le disegna.
Rotazioni in gradi attorno al pivot, nello spazio del padre, prima x, poi y, poi z; su x il negativo
porta l'arto in avanti, su z il positivo apre il braccio sinistro.

| Posa | Rotazioni | Che cosa prova |
|---|---|---|
| `falcata` | bacino, busto e testa ruotati in y; gamba destra avanti di 16°, sinistra indietro di 12°, parallele; braccia aperte di 6° e appena in avanti/indietro | la posa della tavola (§9.3) |
| `gomito_90_braccio_alzato` | `upper_arm_l 0 0 150`, `forearm_r -90 0 0` | spalla al limite, gomito piegato |
| `ginocchio_piegato` | `thigh_r -80`, `shin_r 100`, `foot_r -20` su x; braccia ±30 in avanti e indietro | anca, ginocchio, caviglia |
| `busto_e_collo` | `torso 20 30 0`, `head -15 -30 0`, braccio destro in avanti | vita e collo su due assi |

### 9.5 Facce piane

Il riferimento è fatto di **blocchi a facce piane e spigoli vivi**: niente smussi, niente bozzi, niente
gradini dentro un osso; la forma viene dal cambio di blocco fra un osso e l'altro (collo, spalle, punta
del piede, vita). La lista di controllo `python prova/anteprima_voxt.py piani base_` resta valida: 0 gradini.

## 10. Il sistema modulare: socket e moduli

Un personaggio si compone: il base dà il corpo e la testa, i **moduli** danno i tratti, le orecchie, il
cappello e le varianti di busto, braccia e gambe. Un modulo è un file `mod_*.voxt` piccolo.

**Decisione dell'utente (opzione C, 11/12/2026)**: ogni modulo resta un **pezzo separato, nodo figlio
dell'osso** che lo porta, col pivot sul socket. Niente fusione nei modelli: un modulo si cambia in gioco
(un elmo, un cappello, le bende) senza toccare l'osso. **[da recepire: architetto]** in ARCHITETTURA
§7.4 e nella scena `visual`: un nodo (`MeshInstance3D`) per modulo, figlio del nodo dell'osso, alla
posizione del socket; le animazioni muovono solo le ossa.

### 10.1 I punti di aggancio (socket)

Il socket è un punto della griglia, rispetto al pivot dell'osso. Il **pivot del modulo** va sul socket:
per il viso è il **centro in x, la base in y e il dietro in z** (il modulo cresce in avanti dalla
faccia); per le orecchie il **lato interno, la base e il centro in z** (cresce in fuori). Occhi e
orecchie si scrivono per il lato sinistro; il destro è lo stesso file **a specchio** in x.

Sulla testa cubica (8 × 8 × 8, pivot alla base del collo, faccia davanti a z = 4):

| Socket | Osso | Posizione | Che cosa ci va |
|---|---|---|---|
| `occhio_sx` / `occhio_dx` | `head` | (±2, 4, 4) | occhio 2 × 2 |
| `naso` | `head` | (0, 2, 4) | naso (§7) |
| `bocca` | `head` | (0, 0, 4) | bocca (§7) |
| `orecchio_sx` / `orecchio_dx` | `head` | (±4, 3, 0) | orecchio, sul fianco |
| `cappello` | `head` | (0, 8, 0) | cappello, capelli, elmo, sopra la cima |
| `busto` | `torso` | (0, 0, 0) | cinghie e fasce del busto |
| `braccio` · `avambraccio` | `upper_arm_*` · `forearm_*` | (0, 0, 0) | cinghie, bende |
| `coscia` · `stinco` | `thigh_*` · `shin_*` | (0, 0, 0) | fasce, bende |

I socket del corpo sono il pivot dell'osso: un guscio si scrive nello spazio dell'osso. Una forma di
testa diversa dichiara i suoi socket: `mod_testa_muso` naso (0, 3, 4), bocca (0, 0, 6), orecchie
(±4, 4, 0); `mod_testa_cresta` orecchie (±5, 2, 0).

### 10.2 I moduli

Le misure sono quelle del file (le forme di testa contano anche lo strato della sfera del collo).

| Socket | Modulo | Misura | Note |
|---|---|---|---|
| testa (osso) | `base_head` | 8 × 9 × 8 | il cubo neutro |
| testa (osso) | `mod_testa_guance` | 10 × 9 × 8 | il cubo con due guance 1 × 2 × 2 |
| testa (osso) | `mod_testa_muso` | 10 × 9 × 10 | mascella 6 × 3 che sporge di 2 e due nocche ai lati (goblin, orchi) |
| testa (osso) | `mod_testa_cresta` | 10 × 11 × 9 | arcata, cima smussata, cresta 2 × 2, tempie a blocco (bestie) |
| occhi | `mod_occhio_chiaro` · `_giallo` · `_verde` | 2 × 2 × 1 | a 2 toni in diagonale; giallo e verde emissivi |
| occhi | `mod_occhio_orbita` | 2 × 2 × 1 | orbita scura con la pupilla arancio emissiva |
| naso | `mod_naso_piccolo` · `_croce` · `_suino` · `_uncino` | 4 × 2 × 2 · 4 × 3 × 2 · 4 × 2 × 2 · 2 × 4 × 3 | il grugno con due narici `k` |
| bocca | `mod_bocca_chiusa` · `_zanne_giu` · `_zanne_su` · `_ghigno` · `_lingua` · `_mento` | 6 × 4 al più | labbro profondo 2 con gli angoli in su; zanne 1 × 3; lingua rossa che esce di 3 |
| orecchie | `mod_orecchio_punta` · `_umano` · `_lungo` · `_tondo` | 8 × 8 × 3 · 2 × 4 × 3 · 7 × 10 × 5 · 2 × 4 × 4 | punta larga 6 e spessa 3 (goblin); lungo spesso 3 che sale indietro (elfi) |
| busto | `mod_busto_cinghia` · `mod_busto_fasce` | 8 × 9 × 7 · 10 × 9 × 7 | tracolla di cuoio; fascia sul petto basso e collare |
| braccia | `mod_braccio_cinghie` · `mod_avambraccio_bende` | 6 × 3 × 7 · 6 × 3 × 6 | due cinghie sul braccio; due giri di benda sull'avambraccio |
| gambe | `mod_coscia_fascia` · `mod_coscia_braghe` · `mod_stinco_bende` | 6 × 3 × 7 · 6 × 5 × 7 · 6 × 6 × 6 | fascia scura alta 3 in cima alla coscia; braghe brune che coprono la coscia fino sopra il ginocchio; due giri di benda sullo stinco |

Regole: un modulo usa la tavolozza comune e la stessa fattura del base (facce piane, scacchiera); i
colori di pelle di un modulo sono quelli del base (`i`, `j`, `I`, `g`), così la tinta della specie li
prende tutti. I gusci di busto, braccia e gambe **girano attorno all'osso e sporgono di 1**: non hanno
facce sulla superficie dell'osso (due facce sullo stesso piano in due nodi farebbero sfarfallio).

### 10.3 Combinare: il montaggio di prova

Nel montaggio di prova (`prova/montaggi/*.montaggio`, solo per l'anteprima) una combinazione si scrive
partendo dal base; ogni `modulo` diventa una parte figlia, di nome `<osso>.<socket>`; `specchio` dopo
una `parte` o un `modulo` lo monta ribaltato in x (il lato destro); la posizione di una `parte` è intera o
a mezzo voxel (`parte thigh_l base_thigh 1.5 0 0 padre pelvis`):

```
includi base.montaggio
montaggio goblin_base
sostituisci head mod_testa_muso
socket head bocca 0 0 6
modulo head occhio_sx mod_occhio_giallo
modulo head occhio_dx mod_occhio_giallo specchio
modulo upper_arm_l braccio mod_braccio_cinghie
tinta #a5857f #789550
```

`tinta` ritinge un colore in tutte le parti (la pelle della specie). Esempi in `voxel-moduli.html`:
`umano` e `goblin_base`; nella tavola di `voxel-base.html` le teste composte umano, goblin, elfo e bestia.

### 10.4 Derivare un personaggio o una specie dal base

| | Che cosa | Regola |
|---|---|---|
| **Resta** | lo scheletro: nomi, gerarchia, assi, una sfera su ogni pivot | le animazioni condivise funzionano senza ritocchi |
| **Si scala** | le lunghezze dei segmenti (le posizioni dei pivot nel padre) | per segmento; posizioni intere o a mezzo voxel |
| **Si sostituisce** | `head` con una forma di testa; `hand`, `foot` | |
| **Si aggiunge** | moduli sui socket, nodi figli; ciò che si muove da solo (arma, mantello) come parte figlia di un osso | |
| **Non si fa** | togliere o rinominare ossa, spostare un pivot fuori dall'articolazione, fondere un modulo nell'osso | una specie con ossa in più (coda, ali) le aggiunge come figlie |

Il Goblin e il Goblin Veterano (SNZ-5, `prova/genera_goblin.py`) nascono da qui: gambe corte, braccia lunghe, testa grande
portata in avanti, come nel loro riferimento; in più le ossa `ear_l`, `ear_r` e `weapon`. Le pelli sono in `tavolozza.json`:
#789550 il Goblin, #6b7a4c il Veterano, con un tono più chiaro e due più scuri. Il Re dei Lumi (`prova/genera_re.py`) ha la pelle più gialla, #8f9a5c,
e in più `crown`, `cloak`, `flames` e `blaze`. `goblin_base` è solo la prova dei moduli sul base.

## 11. Pose e animazioni

Parti rigide montate in una scena (§7.4): niente deformazioni. Le animazioni si scrivono **sulle ossa
dello scheletro comune** (§9.1), così valgono per ogni specie; i moduli seguono l'osso perché ne sono
figli. Tempi di riferimento (dal riferimento del goblin):

| Animazione | Durata | Movimento |
|---|---|---|
| fermo | 1,6 s in ciclo | corpo e testa su e giù di 1 voxel, testa ±4°, braccia ±5° |
| cammina | 0,6 s in ciclo | gambe ±25°, braccia ±20° in opposizione, corpo su e giù di 1, in avanti di 8° |
| attacca | 0,5 s | carica: braccio a −130° e corpo indietro di 10° (0,2 s); colpo: braccio a +40° e corpo avanti di 15° (0,1 s); ritorno (0,2 s) |
| allarme | 0,4 s | balzo di 2 voxel, braccia aperte di 30°, testa indietro di 10° |
| muore | 0,8 s | corpo indietro fino a −90° col pivot all'anca, testa a −20° |

## 12. Regole di fattura dei file

- Una parte per osso dello scheletro comune (§9.1), un file per modulo (§10). Le ossa e i moduli dei due
  lati sono un file solo, scritto per il lato sinistro e montato a specchio per il destro.
- Il pivot sta **sull'articolazione** o sul socket, su uno spigolo della griglia: con una larghezza dispari
  la parte non è centrata sul pivot, e lo specchio la tiene uguale ai due lati.
- L'interno può essere pieno: l'importatore toglie le facce nascoste.
- Ogni modello nuovo o cambiato nell'aspetto si guarda nell'anteprima accanto al riferimento
  (`python prova/tavola_voxt.py base mockups/proposte/voxel-base.html` e `python prova/tavola_voxt.py
  pose mockups/proposte/voxel-moduli.html`) e si pubblica come proposta.

## 13. Che cosa del riferimento non si ottiene solo coi `.voxt`

- La luce morbida, le ombre fredde, l'occlusione fra i blocchi, l'ombra a terra: del motore (§8).
- La **prospettiva** leggera del riferimento: l'anteprima è ortogonale, mentre la camera del gioco è prospettica (D-53),
  più vicina al riferimento.
- Le **proporzioni** a 4,8 teste: con la testa di 8 chiedono ~38 voxel; la decisione è 36, 4,5 teste (§2).

## 14. Domande aperte e decisioni

Decise dall'utente (11/12/2026):

- **Scala**: 1/16 m per tutto, testa 8 (§2) — annulla il 1/32 della 0.2.
- **Altezza del base**: 36 voxel, 4,5 teste, scena scalata («Sì, 36 voxel», §2).
- **Moduli**: opzione C, nodi figli dell'osso sul socket (§10) — l'architetto la recepisce in §7.4.
- **Si parte dal modello base**; i goblin della 0.1 e il base a 1/32 sono in archivio.

Aperte, per l'architetto:

1. **Emissivo** (architetto): (A) un colore è emissivo se il nome in tavolozza contiene `(emissivo)`; (B)
   una riga `emissivo E F` nel `.voxt`; (C) niente emissivo. Raccomandata A.
2. **Occlusione** (architetto): (A) AO per vertice calcolata dall'importatore, anche fra osso e moduli;
   (B) SSAO del motore. Raccomandata A.
3. **Scheletro in Godot** (architetto): (A) nodi `Node3D` annidati coi nomi di §9.1, i moduli come figli,
   le animazioni su quei percorsi condivise con una `AnimationLibrary`; (B) `Skeleton3D` con
   `BoneAttachment3D`. Con l'opzione C, la A è la più semplice.
