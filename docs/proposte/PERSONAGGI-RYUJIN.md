# Scheda — Ryujin

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> RY-1 … RY-8 di §10 sono decisioni; il passivo aspetta il clima dei biomi). Settima scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3). Scritta con le decisioni tecniche approvate
> (`docs/proposte/PERSONAGGI-ARCHITETTURA.md`, PA-R1 … PA-R10):
>
> - coordinate nelle **convenzioni del `.bbmodel`** (PA-R9): davanti **−z**, dietro **+z**, sinistro **−x**; ossa
>   `_l` / `_r`; misure della **taglia alta** dalla tabella di PERSONAGGI-ARCHITETTURA §9 punto 4 (caviglia 2,
>   ginocchio 11, anca 19, vita 21, collo 31, spalle ±6,5 e 28,5, cima 39);
> - corna, coda e scaglie **stanno nel modello del corpo** della razza, su ossa loro dove si muovono (PA-R3, PA-R8);
> - **niente scala** nelle animazioni (PA-R10).
>
> Taglia **alta** (J-1), corporatura `alta`. Le decisioni sono numerate **RY-1 … RY-8** (§10).

## 0. Il passivo, nel gioco di oggi

Il passivo dei Ryujin è **«resistono al caldo e al freddo dei biomi»**. Oggi il gioco **non ha il clima**:
`gioco/dati/biomi.json` è vuoto, e requisiti e architettura non parlano di caldo, freddo o danni
dell'ambiente. Nella chat d'origine ci sono solo idee di biomi (vulcano, deserto).

È lo stesso caso dei Kappa con l'acqua (KP-1). Due strade:

- **A (consigliata)**: il passivo **resta**, e i Ryujin escono **quando ci sono i biomi col clima** (un
  vulcano che scotta, una montagna che gela). Il passivo è chiaro, utile e non tocca il combattimento.
  **[da decidere: utente, level designer, game designer]** se e quando i biomi avranno un clima.
- **B (ripiego, se li si vuole prima)**: **«Il tesoro del drago»**: trovano più monete nel dungeon. Funziona con
  l'economia di oggi, ma fa coppia con i Tanuki (che pagano meno): due razze dell'economia rischiano di sembrare
  le migliori per tutti.

## 1. Chi sono

La **gente-drago**: discendenti del **Re Drago del mare**, vengono dalle scogliere e dalle sorgenti di
montagna, e prima ancora da terre lontane di ghiacci e di vulcani. Il loro sangue regge il caldo e il freddo.

- **Carattere**: pazienti, solenni, fieri della loro stirpe. Ci mettono molto ad arrabbiarsi e molto a
  smettere. Sono **collezionisti**: di conchiglie, di spade, di storie. Ogni Ryujin ha il suo piccolo tesoro.
- **La perla di fuoco**: nell'arte orientale il drago insegue una **perla avvolta dalle fiamme**. Ogni Ryujin
  ne porta una al collo, ereditata: è il suo colore di riconoscimento (§5).
- **Il passivo**: resistono al caldo e al freddo dei biomi (RY-1).

Stanno bene (senza alcun bonus) con Onmyoji (gli elementi), Guerriero (Lanciere), Paladino e Miko, e coi
job di Incisore di rune e Fabbro.

## 2. La sagoma in una riga

**Alto e dritto, con corna ramificate che vanno all'indietro, due baffi lunghi che pendono dal muso e una
coda lunga e bassa che quasi tocca terra.** Di spalle si leggono le corna a ramo sopra la testa e la coda
orizzontale dietro le gambe.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | corna a ramo che si aprono dietro la testa, i due baffi che scendono sotto il mento |
| Sagoma di spalle, a un colore | le corna a «V» sopra la testa, la coda lunga e bassa fra le caviglie e il ginocchio |
| Sagoma di fianco | le corna inclinate all'indietro, la coda che si allunga dietro e si alza solo in punta |
| Accanto a un **Kijin** | Kijin: corna **a cono in avanti**, spalle **larghe**, nessuna coda, pelle colorata. Ryujin: corna **a ramo all'indietro**, spalle del base, **coda lunga**, scaglie |
| Accanto a un **Kitsunebito** e ai **Nekomata** | le loro code **salgono**; quella del Ryujin **resta bassa** |

## 3. Proporzioni

**Taglia alta** (J-1): 39 di altezza, 1,83 m in scena. Spalle e busto **del base** (non è un Kijin):
corporatura **`alta`**, la stessa di Elfi e Kodama. Con le corna la cima arriva a **43** (2,02 m), sotto i 3 m
delle porte.

### 3.1 Testa e viso

| Parte | Dove (nel modello del corpo) | Misura | Note |
|---|---|---|---|
| Testa | come il base, da 31 a 39 | 8 × 8 × 8 | il cubo neutro |
| Occhi | sulla faccia (−z), righe 4-5 | 2 × 2 | ambra con la pupilla `O` arancio **emissiva** al centro-basso; due scaglie scure sopra, come sopracciglia |
| Naso | righe 2-3 | 4 × 2 × 2 | largo e piatto, due narici `k`: un muso appena accennato |
| Bocca | righe 0-1 | 6 × 2 | chiusa, dritta; due zanne `W` piccole agli angoli |
| Scaglie del viso | tempie e guance, nella texture | a gruppi di 2 × 2 | nel colore delle scaglie (§5) |

### 3.2 Le corna (nel modello del corpo)

- **Dove**: sulla cima, **dietro** la metà della testa, a **(∓2, 39, +1)**; inclinate **di 35° all'indietro** (+z) e
  10° in fuori.
- **Forma a ramo**: un fusto 1 × 1 a scalini lungo 6, con **due punte** 1 × 1 × 2 che escono in avanti e in su a
  metà e in cima. Spesse 1 voxel: sottili, al contrario dei coni dei Kijin.
- **Due forme** alla creazione, come le corna dei Kijin (un tratto, PA-R8): **a ramo** *(predefinita)* e **lisce**
  (un fusto curvo senza punte, lungo 5).
- **Colori**: avorio (`cloth_linen`), le punte nel tono più chiaro di `hair_grey`.
- **Copricapi**: la cima dei Ryujin è diversa da quella dei Kijin (corna **dietro**, non sulla fronte). Serve una
  **quinta cima**, `corna_drago`, oltre a `libera`, `orecchie`, `corna`, `corno` (PA-R2). Per gli oggetti fatti
  dallo script non costa nulla; uno fatto a mano costa una versione in più (RY-6).

### 3.3 I baffi del drago: ossa `barbel_l`, `barbel_r` (nuove, figlie di `head`)

- **Pivot**: ai lati del naso, a **(∓2, 33, −4)**.
- **Forma**: 1 × 1 × 6, che scendono in avanti e in giù, con la punta che si piega in fuori.
- Hanno un osso perché **ondeggiano**: piano a riposo, di più correndo (PA-R3). Sono la parte che fa «drago»
  vista di fronte, e nella vista frontale (D-54) si vedono bene.

### 3.4 La coda: osso `tail_1` (figlio di `pelvis`)

Lo stesso osso delle altre razze con una coda, col pivot dietro al bacino della taglia alta: **(0, 20, +2)**.

| Pezzo | Misura (l × a × p) | Note |
|---|---|---|
| radice | 4 × 4 × 4 | esce dal bacino |
| tratto | 3 × 3 × 5 | |
| tratto | 2 × 2 × 5 | |
| ciuffo | 1 × 3 × 3 | in punta, il ciuffo di pelo del drago |

- **Lunghezza** 17, **inclinata di 35° in giù**: scende dietro e corre quasi parallela al suolo, con il ciuffo a
  ≈ 5 da terra e la punta che si alza di 15°. Dalla camera sopra la spalla **non copre niente**: sta tutta sotto la
  vita.
- **Le scaglie**: sul dorso della coda una fila di creste 1 × 1 ogni 2 voxel, nel colore delle scaglie.
- **Corporatura**: la coda parte bassa e lontana dai capelli lunghi; se il foglio dei vestiti trova un tocco con
  le falde lunghe, i Ryujin avranno la loro corporatura `ryujin`, che rimanda ad `alta` per il resto.

## 4. Il corpo e il vestito di base

- **Pelle** fra le tinte `skin_*` di `gioco/dati/tinte.json`, come gli Umani.
- **Scaglie** su avambracci, collo, tempie e fianchi delle cosce, dipinte nella texture del corpo; dove c'è un
  vestito sopra, le copre lui. Le scaglie **seguono la tinta dei capelli**, come il pelo e le piume (K-2,
  PERSONAGGI-ARCHITETTURA §8.4).
- **Vestiti**: tutti quelli della corporatura `alta`. Il vestito di base proposto, una voce di `vestiti.json`
  come per le altre razze: **haori lungo** a maniche larghe col **motivo a onde** (*seigaiha*, il disegno a
  scaglie d'onda del mare) nei toni di `cloth_blue`, sopra una veste chiara e un *hakama* (pantalone largo a
  pieghe) scuro.
- **L'oggetto di sempre**: la **perla di fuoco** al collo, 2 × 2 × 2, in una piccola gabbia di metallo su un
  cordino. È una **parte del corpo della razza**, come la zucca dei Tanuki e la campanella dei Nekomata; la sua
  luce è emissiva.
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze.

## 5. Tavolozza

Il colore saturo di riconoscimento (STILE-VOXEL §6) è **l'arancio della perla di fuoco**, emissivo. Il
resto è freddo e calmo: blu delle onde, avorio delle corna, le scaglie del colore scelto.

| Parte | Colore | Da dove |
|---|---|---|
| Scaglie (corpo, coda, creste) | **seguono la tinta dei capelli** | `hair_*` |
| Corna | i toni di `cloth_linen`, le punte nel tono più chiaro di `hair_grey` | |
| Baffi e ciuffo della coda | il tono più chiaro della tinta delle scaglie | |
| Occhi | ambra `E` #f1c669 · `F` #e6b25a, pupilla `O` #e39a45 **emissiva** | tavolozza comune |
| Perla di fuoco | `O` #e39a45 e `E` #f1c669, **emissivi**; la gabbia in `cloth_brown` | tavolozza comune |
| Haori a onde | i toni di `cloth_blue` | |

Le quattro **varianti di scaglie** con le tinte che ci sono già, che corrispondono ai draghi classici:

| Ryujin | Tinta delle scaglie |
|---|---|
| **Oro** *(predefinito)* | `hair_blond` |
| **Rosso** | `hair_red` |
| **Nero** | `hair_black` |
| **Argento** | `hair_grey` |

Il drago **verde** e quello **azzurro** chiederebbero tinte dei capelli nuove: si aggiungono quando servono,
con le due righe di dati.

## 6. Espressioni

I Ryujin si muovono poco: la calma è il loro carattere. Parlano con **la coda, i baffi e gli occhi**.

| Espressione | Occhi e bocca | Baffi | Coda |
|---|---|---|---|
| **Riposo** (solenne) | occhi fermi, bocca dritta | ondeggiano piano | ferma, la punta che si muove appena |
| **Compiaciuta** | occhi socchiusi | si alzano di 10° | un'onda lenta dalla radice alla punta |
| **Arrabbiata** | occhi stretti, bocca aperta con le zanne | **rigidi in avanti** | si alza di 30° e **sferza** a destra e a sinistra |
| **Sorpresa** | occhi grandi | indietro di 20° | si irrigidisce, dritta dietro |
| **Ferita / triste** | occhi socchiusi | pendono | posata a terra |

## 7. Pose

Le pose di prova del base valgono anche qui, con le misure alte; in più, per il voxel artist:

1. **Riposo**: dritto, **le mani nelle maniche** dell'haori, la coda che si muove appena.
2. **Corsa**: falcata lunga, la coda dritta dietro come un contrappeso.
3. **Seduta al campo base**: in ginocchio sui talloni (*seiza*), la coda avvolta di lato.
4. **Emote della perla**: prende la perla nel palmo e la guarda; la luce si fa più forte.
5. **Il saluto**: inchino lento con una mano sul petto, sopra la perla.
6. **Morte**: cade su un ginocchio, poi di lato; la coda si posa per ultima, la luce della perla si abbassa.

Emote, seduta e saluto aspettano il sistema delle emote, come per le altre razze.

## 8. Capsula, camera, oggetti

- **Capsula uguale per tutte le razze** (J-6). La coda esce dietro, bassa.
- **Camera unica** (PA-R4): corna e coda non coprono la vista; la coda sta sotto la vita.
- **Oggetti in mano alla stessa misura** (TN-7). La schiena è libera: la coda parte bassa, quindi faretra e
  tamburo restano **sulla schiena**.

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| `ryujin.bbmodel`: il corpo alto con corna (due forme), baffi, coda, scaglie e perla | voxel artist | nuovo; `tail_1` già deciso, `barbel_l` / `barbel_r` nuove |
| animazione di riposo e delle espressioni di coda e baffi | voxel artist | nuova, nel modello (PA-R3) |
| la cima `corna_drago` per i copricapi | lo script dei copricapi, quando ci saranno | nuova voce, nessun costo per gli oggetti fatti dallo script |
| il vestito di base (*haori* a onde, veste, *hakama*) | lo script dei vestiti | nuova voce di `vestiti.json`, corporatura `alta` |
| razza `ryujin` in `gioco/dati/razze.json` (`visual`, `build: alta`) | developer / game designer | nuova voce |
| il clima dei biomi, per il passivo | utente, level designer, game designer | **non esiste ancora** (RY-1) |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| RY-1 | Il passivo resta **il caldo e il freddo dei biomi**, e i Ryujin escono **quando i biomi hanno un clima**. Ripiego, se li si vuole prima: «il tesoro del drago», più monete nel dungeon |
| RY-2 | **Taglia alta** con spalle del base, corporatura `alta`: i vestiti alti calzano |
| RY-3 | **Corna a ramo all'indietro**, sottili, con due forme alla creazione: a ramo (predefinita) e lisce |
| RY-4 | **Due baffi del drago** su ossa loro, che ondeggiano |
| RY-5 | **Coda lunga e bassa** (17), che corre quasi parallela al suolo, con il ciuffo in punta e le creste |
| RY-6 | Una **quinta cima** dei copricapi, `corna_drago` |
| RY-7 | Le **scaglie seguono la tinta dei capelli**: oro (predefinito), rosso, nero, argento; verde e azzurro quando ci saranno le tinte |
| RY-8 | La **perla di fuoco** al collo, arancio emissiva, è il colore di riconoscimento e una parte del corpo |
