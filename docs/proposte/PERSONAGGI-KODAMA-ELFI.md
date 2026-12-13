# Scheda doppia — Kodama ed Elfi

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> KD-1 … KD-5 ed EL-1 … EL-5 di §6 sono decisioni). Decima e undicesima razza del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3), in una scheda sola perché sono **le due razze alte del bosco**, come
> Iwabito e Nani lo sono della montagna. Scritta con le decisioni tecniche approvate
> (`docs/proposte/PERSONAGGI-ARCHITETTURA.md`, PA-R1 … PA-R10):
>
> - coordinate nelle **convenzioni del `.bbmodel`** (PA-R9): davanti **−z**, dietro **+z**, sinistro **−x**; misure
>   della **taglia alta** dalla tabella di PERSONAGGI-ARCHITETTURA §9 punto 4 (caviglia 2, ginocchio 11, anca 19,
>   vita 21, collo 31, spalle ±6,5 e 28,5, cima 39);
> - l'anatomia **sta nel modello del corpo** della razza, su ossa loro dove si muove (PA-R3, PA-R8);
> - **niente scala** nelle animazioni (PA-R10).
>
> Tutte e due di taglia **alta** (J-1), corporatura **`alta`**, con le spalle del base. Le decisioni
> sono numerate **KD-1 … KD-5** per i Kodama e **EL-1 … EL-5** per gli Elfi (§6).

## 0. Le due in una riga

> **I Kodama *sono* il bosco; gli Elfi ci abitano, e non tagliano mai un albero vivo.**

| | **Kodama** | **Elfi** |
|---|---|---|
| Materiale | **legno**: corteccia, foglie, un viso liscio come una maschera | **carne**: pelle, capelli lunghi |
| Sagoma | una **chioma di foglie e rametti** dietro la testa, nessun capello; un viso pallido coi **tre buchi** (occhi e bocca) | **orecchie lunghe** che vanno all'indietro ai lati della testa, capelli lunghi, mantello |
| Ritmo | movimenti a scatti, la testa che **si inclina** di lato | movimenti fluidi, eleganti |
| Colore di riconoscimento | **le foglie** (verdi o d'autunno, a scelta) | il **blu del mantello**, col fermaglio d'argento |
| Eco | orientale (gli spiriti degli alberi) | occidentale (gli elfi del fantasy classico) |
| Passivo | **le erbe ricrescono prima** dopo che le hanno raccolte (KD-1) | **si muovono silenziosi**: i nemici li notano più tardi |

Di spalle: il Kodama è una **chioma** su un corpo sottile; l'Elfo è una **testa con due punte** all'indietro e i
capelli lunghi sopra il mantello.

## 1. I passivi, nel gioco di oggi

- **Elfi — «i nemici li notano più tardi»**: funziona già. I nemici hanno una **percezione**: pattugliano,
  vedono, inseguono, rinunciano (il cervello `chaser`, ARCHITETTURA, T-021). Per un Elfo il raggio in cui un
  nemico se ne accorge è più corto (numero del game designer). Non è danno né difesa: aiuta a scegliere quando
  combattere. Vale per l'Elfo, non per il gruppo.
- **Kodama — il catalogo dice «le piante del campo base crescono più in fretta»**: oggi al campo base non si
  coltiva niente (`gioco/dati/strutture.json` è vuoto; i Campi del Contadino verranno). Ma la stessa idea ha un
  appiglio che c'è già: **i nodi di risorse ricrescono dopo qualche giorno** (RF-62). Proposta (KD-1): **«i nodi di
  erbe raccolti da un Kodama ricrescono prima»** (e quelli di legno, quando ci saranno). Quando arriveranno i
  Campi, il passivo si allarga anche a loro.

## 2. Kodama

### 2.1 Chi sono

Gli **spiriti degli alberi vecchi**. Quando un albero vive abbastanza a lungo, ci si sveglia dentro un Kodama;
qualcuno, un giorno, ha deciso di scendere dal tronco e camminare.

- **Carattere**: curiosi come bambini e vecchi come le foreste. Parlano poco: **inclinano la testa** di lato, e
  quando ridono la testa **batte come un sonaglio** (*karakara*, il suono dei kodama del folklore).
- **Coi falegnami**: un Kodama Falegname è uno scandalo per gli altri Kodama, e lui lo sa. Lavora solo legno
  caduto.
- **Il passivo**: dove raccolgono un Kodama, le erbe ricrescono prima (KD-1).

Stanno bene (senza alcun bonus) con Miko, Onmyoji (Evocatore), Arciere (Cacciatore) e Negromante, e coi job di
Alchimista, Contadino e Maestro del tè.

### 2.2 Proporzioni e anatomia

Taglia **alta**, corporatura **`alta`**, spalle del base: un corpo lungo e sottile, come un alberello.

| Parte | Dove | Misura | Note |
|---|---|---|---|
| **Viso a maschera** | la faccia (−z) della testa | 8 × 8 | **liscio e pallido**; tre buchi profondi 1: occhi 2 × 2 alle righe 4-5, bocca 2 × 1 alla riga 1. Dentro i buchi, `k` |
| **Chioma** | sulla cima e dietro la testa, da **(0, 37, +1)** | 8 × 3 × 6, più tre ciuffi 2 × 2 × 2 | foglie a scalini, **della tinta dei capelli** (§2.3); sotto un copricapo **si nasconde**, come la cresta degli Iwabito |
| **Rametti** | tre, che escono dalla chioma | 1 × 4 × 1 | inclinati all'indietro e in fuori |
| **Germogli** | sulle spalle e sugli avambracci, **fuori** dai vestiti | 1 × 1 × 1, due o tre per osso | una fogliolina ciascuno: i vestiti non nascondono che è un albero |
| **Corteccia** | in tutta la texture del corpo | | venature verticali di 1 texel, più scure |
| Mani | come il base | | le dita dipinte come rametti |
| Piedi | come il base | | dipinti come radici; scalzi o con le scarpe comuni |

- **Capelli**: **nessuno**. La chioma è parte del corpo (come la cresta degli Iwabito).
- **Ossa nuove**: nessuna. Si muove la testa, che ha già il suo osso.

### 2.3 Tavolozza

Il colore di riconoscimento sono **le foglie della chioma**, che **seguono la tinta dei capelli**. Le tinte dei
capelli di oggi sono già foglie d'autunno; il verde dell'estate è una **tinta nuova**, solo dei Kodama
(PA-R7: le tinte possono dire per quali razze valgono).

| Kodama | Tinta delle foglie | |
|---|---|---|
| **Estate** *(predefinita)* | `hair_leaf_green` (**nuova**, solo Kodama): #6f9a4e · #5d8641 · #4c7136 · #3c5c2b | il verde pieno |
| **Acero** | `hair_red` | rosso d'autunno |
| **Ginkgo** | `hair_blond` | giallo d'autunno |
| **Castagno** | `hair_chestnut` | arancio d'autunno |
| **Inverno** | `hair_grey` | foglie brinate |

Il verde dell'estate tira al **giallo**, lontano dal verde dei Kappa (che tira all'azzurro, KP-4).

Le **pelli di legno** sono tinte **nuove** in `gioco/dati/tinte.json`, `use: "skin"`, solo dei Kodama. Il viso a
maschera resta sempre **pallido** (i toni di `cloth_linen`), qualunque sia il legno:

| ID | Legno | Toni proposti |
|---|---|---|
| `skin_wood_birch` *(predefinita)* | **Betulla** | #d9d2c3 · #c9c1b1 · #b6ad9c · #a39a89 |
| `skin_wood_cedar` | **Cedro** | #9b6a4c · #8a5d42 · #784f38 · #66432f |
| `skin_wood_cherry` | **Ciliegio** | #7a4a44 · #6b403b · #5c3632 · #4d2d2a |
| `skin_wood_moss` | **Legno coperto di muschio** | #7f8566 · #70765a · #61664e · #535742 |

### 2.4 Espressioni

Il viso a maschera non cambia. I Kodama parlano con **la testa** (inclinata, che batte) e con la **forma dei
buchi** (nella texture: tondi, a mezzaluna, stretti).

| Espressione | Buchi del viso | Testa e corpo |
|---|---|---|
| **Riposo** | tondi | la testa **inclinata di 15°** di lato |
| **Curiosa** | tondi e grandi | inclinata di **30°**, poi dall'altra parte |
| **Felice** | a mezzaluna | **batte come un sonaglio**: scatti rapidi a destra e a sinistra, di 10° |
| **Arrabbiata** | stretti | dritta e ferma; le braccia aperte come rami |
| **Spaventata** | piccoli | si irrigidisce, le braccia strette al corpo |
| **Ferita / triste** | a mezzaluna rovesciata | la testa giù, le spalle curve: un salice |

### 2.5 Pose

1. **Riposo**: dritto, sottile, la testa inclinata; ogni tanto uno scatto della testa.
2. **Corsa**: a scatti, le braccia rigide come rami.
3. **Seduta al campo base**: in piedi, **fermo come un albero**, le braccia un po' alzate (un Kodama non si siede).
4. **Emote del sonaglio**: la testa che batte, e il suono *karakara*.
5. **Il saluto**: un inchino rigido dalla vita, come un albero piegato dal vento.
6. **Morte**: si piega all'indietro come un tronco che cade, e resta lungo per terra.

### 2.6 Vestito di base

Una voce di `vestiti.json` con la corporatura `alta`: una **veste semplice di fibra** chiusa da una corda,
come quella dei custodi dei santuari, con le braccia scoperte (i germogli si vedono anche con le maniche).

## 3. Elfi

### 3.1 Chi sono

Gli **elfi** del fantasy classico, arrivati da occidente con i Nani, dalle foreste che loro chiamano più
vecchie del mondo. Nei boschi del mondo di Sanzen sono **ospiti dei Kodama**, che li tollerano per una ragione:
un Elfo non taglia mai un albero vivo.

- **Carattere**: lenti a fidarsi, precisi, un po' malinconici; cantano mentre lavorano. Vivono a lungo e ricordano
  le canzoni di chi non c'è più.
- **Coi Nani**: un viaggio insieme da lontano, e cent'anni di battute gli uni sugli altri.
- **Il passivo**: si muovono silenziosi; i nemici li notano più tardi.

Stanno bene (senza alcun bonus) con Arciere (Tiratore), Shinobi, Onmyoji (Elementalista) e Spadaccino
(Danzalame), e coi job di Falegname (solo legno caduto), Alchimista e Incisore di rune.

### 3.2 Proporzioni e anatomia

Taglia **alta**, corporatura **`alta`**, spalle del base: alti e sottili, senza sostituzioni.

| Parte | Dove | Misura | Note |
|---|---|---|---|
| **Orecchie lunghe** | ossa `ear_l`, `ear_r` (le stesse delle razze con orecchie), sui **fianchi** della testa a **(∓4, 34, +0,5)** | 2 × 7 × 3, a scalini verso la punta | vanno **all'indietro e in su di 30°**: la punta resta sotto la cima della testa (≈ 37,5) |
| Occhi | righe 4-5 | 2 × 2 | a mandorla: l'angolo esterno più alto di 1; chiari (`e`/`D`) con l'iride della tinta degli occhi scelta |
| Naso | righe 2-3 | 2 × 2 × 1 | dritto e sottile |
| Bocca | righe 0-1 | 4 × 1 | sottile |
| Mani e piedi | come il base | | scarpe comuni |

- **Capelli**: **tutti** quelli della corporatura `alta`, compresi i lunghi. Una razza dai capelli lunghi è il
  posto giusto per le capigliature più ricche.
- **Copricapi**: le orecchie stanno **sui fianchi**, non sulla cima: non entrano in nessuna delle cime di oggi
  (`libera`, `orecchie`, `corna`, `corno`, `corna_drago`). Serve una **sesta cima**, `orecchie_lati`, con i fori sui
  fianchi del copricapo (PA-R2). Per gli oggetti fatti dallo script non costa nulla (EL-4).
- **Ossa nuove**: nessuna; `ear_*` sono già decise.

### 3.3 Tavolozza

Il colore di riconoscimento è **il blu del mantello**, col **fermaglio a foglia d'argento** che lo chiude.

| Parte | Colore |
|---|---|
| Pelle | le tinte `skin_*` comuni |
| Capelli | le sei tinte dei capelli |
| Mantello | i toni di `cloth_blue`, il più scuro sul bordo |
| Fermaglio | argento: i toni chiari di `hair_grey` |

### 3.4 Espressioni

Gli Elfi si muovono **fluidi** e con misura. Parlano con le **orecchie** (meno dei Kitsunebito, ma si
vedono) e col viso.

| Espressione | Viso | Orecchie |
|---|---|---|
| **Riposo** | sereno | a 30° |
| **Attenta** | occhi aperti | **si alzano** a 45° |
| **Felice** | un sorriso appena accennato | a 35° |
| **Arrabbiata** | occhi stretti, bocca dritta | **indietro**, a 10° |
| **Triste** | occhi bassi | **cadono** a −10°, verso il basso |

### 3.5 Pose

1. **Riposo**: peso su una gamba, una mano sul fermaglio del mantello.
2. **Corsa**: leggera, passi lunghi, il mantello che vola.
3. **Seduta al campo base**: su una roccia, un ginocchio alzato, il mento sulla mano.
4. **Emote del canto**: gli occhi chiusi, una mano sul petto; una nota (particella).
5. **Il saluto**: una mano sul cuore e un piccolo inchino.
6. **Morte**: si inginocchia e si piega piano in avanti, il mantello che la copre.

### 3.6 Vestito di base

Una voce di `vestiti.json` con la corporatura `alta`: **tunica lunga** con la cintura, braghe, stivali morbidi, e
il **mantello** blu col fermaglio. L'eco occidentale sta qui, come per i Nani.

Il mantello: nella guida dei vestiti non c'è una parte «mantello», e un mantello che si muove chiederebbe ossa
che i vestiti non hanno. Proposta (EL-5): è un **mantello corto, fino a metà schiena**, fatto come guscio rigido
della parte «sopra» sull'osso `torso`: non svolazza, ma si vede. Nella posa della corsa «il mantello che vola»
resta un desiderio per quando i vestiti potranno muoversi.

## 4. Capsula, camera, oggetti (per tutte e due)

- **Capsula uguale per tutte le razze** (J-6), **camera unica** (PA-R4), **oggetti in mano della stessa misura**
  (TN-7).
- **Schiena**: sui Kodama è libera; sugli Elfi c'è il mantello corto, e la faretra **ci sta sopra** (il mantello è
  un guscio, la faretra si aggancia fuori). Da guardare nel foglio dei vestiti.

## 5. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| `kodama.bbmodel`: corpo alto con viso a maschera, chioma, rametti, germogli, corteccia | voxel artist | nuovo; nessun osso nuovo |
| `elfi.bbmodel`: corpo alto con le orecchie lunghe | voxel artist | nuovo; ossa `ear_*` già decise |
| animazioni di riposo ed espressioni | voxel artist | nuove, nei modelli (PA-R3) |
| tinta `hair_leaf_green` (solo Kodama) e tinte `skin_wood_*` in `gioco/dati/tinte.json` | game designer o developer | 5 voci nuove |
| la cima `orecchie_lati` per i copricapi | lo script dei copricapi, quando ci saranno | nuova voce |
| i due vestiti di base, col mantello corto | lo script dei vestiti | 2 voci nuove di `vestiti.json`, corporatura `alta` |
| razze `kodama` ed `elf` in `gioco/dati/razze.json` (`visual`, `build: alta`) | developer / game designer | 2 voci nuove |
| passivo «le erbe ricrescono prima» | game designer e developer | effetto nuovo, sui nodi che ci sono già |
| passivo «i nemici li notano più tardi» | game designer e developer | effetto nuovo, sulla percezione dei nemici che c'è già |
| il suono *karakara* | chi fa i suoni, quando ci saranno | nuovo |
| testi it/en | chi scrive i testi | nuovi |

Le due razze **non aspettano nessun sistema**: i loro passivi lavorano su nodi e percezione che il gioco ha già.

## 6. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| KD-1 | Il passivo dei Kodama diventa **«i nodi di erbe raccolti da un Kodama ricrescono prima»** (e il legno, e i Campi, quando ci saranno) |
| KD-2 | Kodama di **taglia alta**, corporatura `alta`, col **viso a maschera** pallido coi tre buchi, **nessun capello**, la **chioma** che si nasconde sotto i copricapi |
| KD-3 | Le **foglie seguono la tinta dei capelli**: estate (nuova tinta, predefinita), acero, ginkgo, castagno, inverno |
| KD-4 | Quattro **pelli di legno** solo loro: betulla (predefinita), cedro, ciliegio, muschio |
| KD-5 | Si muovono **a scatti** e parlano con la testa: inclinata, e **a sonaglio** quando ridono |
| EL-1 | Il passivo degli Elfi resta **«i nemici li notano più tardi»**, sulla percezione che c'è già |
| EL-2 | Elfi di **taglia alta**, corporatura `alta`, **senza sostituzioni**, tutti i capelli |
| EL-3 | **Orecchie lunghe** sui fianchi, all'indietro e in su di 30°, sulle ossa `ear_*`; si muovono per le espressioni |
| EL-4 | Una **sesta cima** dei copricapi, `orecchie_lati` |
| EL-5 | Il **mantello blu** corto e rigido col fermaglio d'argento è il colore di riconoscimento; il mantello che svolazza resta un desiderio |
