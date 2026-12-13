# Scheda — Tengu

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> TG-1 … TG-8 di §10 sono decisioni; TG-6 dipende dall'architetto). Quinta scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3): l'ultima razza con un pezzo di corpo nuovo, **le ali**. Taglia
> **media** (il base). Riusa le regole già approvate: ossa in più come figlie (STILE-VOXEL §10.4, come la
> coda dei Kitsunebito), capsula uguale per tutti (J-6), oggetti in mano della stessa misura (TN-7),
> oggetti da schiena al fianco (KP-6). Misure in voxel da 1/16 m. Dove la guida o
> `docs/ARCHITETTURA.md` §7.4 dicono altro, valgono loro. Le decisioni sono numerate
> **TG-1 … TG-8** (§10).

> **Corretta il 13/12/2026** dalle decisioni approvate dell'architetto (`PERSONAGGI-ARCHITETTURA.md`, PA-R1 …
> PA-R10): orecchie e coda stanno nel modello del corpo della razza, su ossa loro (PA-R3, PA-R8); niente scala
> nelle animazioni (PA-R10); le misure si rileggono nelle convenzioni del `.bbmodel` (PA-R9).

## 0. Il passivo, nel gioco di oggi

Il passivo dei Tengu è **«planano nelle cadute»**. Nel gioco di oggi (ARCHITETTURA, SNZ-110) **non si
salta**, ma **da un bordo si cade, senza danno**, e negli edifici ci sono soppalchi con le scale. Quindi:

- il passivo **ha senso già adesso**, ma in piccolo: dal bordo di un soppalco un Tengu non cade, scende
  piano e **va lontano in orizzontale**, invece di finire sotto il bordo;
- non è un vantaggio di danno, perché la caduta non fa danno a nessuno.

Proposta (TG-1): la planata è **automatica** quando un Tengu cade da più di un'altezza minima (numero del
game designer): caduta più lenta, velocità in avanti mantenuta. Nessun tasto nuovo.

**Avviso per il catalogo**: lo stesso fatto **svuota il passivo dei Nekomata** («niente danno da
caduta»): oggi nessuno prende danno cadendo. Va ripensato quando faremo la loro scheda.

## 1. Chi sono

La **gente-corvo delle montagne**: eremiti, spadaccini, guardiani dei sentieri alti. Vivono fra i cedri
e le cascate, dove gli altri non salgono.

- **Carattere**: **orgogliosi**, a volte superbi, ma con un senso preciso della giustizia: puniscono chi
  si dà arie e insegnano a chi sa abbassare la testa. Per la leggenda un Tengu ha insegnato la spada a un
  ragazzo che nessuno voleva allenare.
- **Il sanzen**: siedono in meditazione per ore sulle rocce. In città molti maestri delle classi
  (PERSONAGGI §2) sono Tengu.
- **Il passivo**: planano nelle cadute (TG-1).
- **Il ventaglio di piume** è il loro segno: lo portano alla cintura, e serve alle emote (§7).

Stanno bene (senza alcun bonus) con Spadaccino, Monaco, Onmyoji e Arciere, e coi job di Maestro del tè e
Incisore di rune.

## 2. La sagoma in una riga

**Il corpo del base, due ali chiuse sulla schiena che scendono fino a metà coscia, un piccolo
copricapo nero sulla fronte e un becco (o un naso lungo) che sporge dal viso.** Di spalle si leggono le
ali: due lame di piume dalle scapole in giù.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | il copricapo piccolo sulla fronte, il becco o il naso, i bordi delle ali che spuntano dietro le spalle |
| Sagoma di spalle, a un colore | due ali chiuse a «V» rovesciata, dalle scapole a metà coscia |
| Sagoma di fianco | il becco o il naso davanti, le ali dietro come un mantello rigido |
| Accanto a un **Kappa** | Kappa: becco **piatto e chiaro**, guscio tondo, bassi. Tengu: becco **a uncino e scuro**, ali, taglia media |
| Accanto a un **Kitsunebito** | Kitsunebito: coda e orecchie, niente dietro le spalle. Tengu: ali dalle scapole, niente coda |

## 3. Proporzioni

**Taglia media**: il corpo è il base (36), senza segmenti cambiati. Con le *geta* a dente alto (§4) la
cima arriva a **38**.

### 3.1 Due volti alla creazione

Il folklore ha due Tengu, e li teniamo tutti e due come **forme del viso** da scegliere (TG-2):

| Forma | Becco o naso | Occhi | Note |
|---|---|---|---|
| **Karasu** (corvo) *(predefinita)* | `mod_becco_tengu` (nuovo), 4 × 3 × 4 a uncino, sui socket `naso` e `bocca` insieme: la punta piega in giù di 1 | `mod_occhio_orbita`: orbita scura e pupilla arancio emissiva, lo sguardo del rapace | la bocca è il becco: niente `mod_bocca_*` |
| **Yamabushi** (eremita) | `mod_naso_tengu` (nuovo), **2 × 2 × 5**, dritto, sul socket `naso` | `mod_occhio_chiaro` | `mod_bocca_chiusa` con gli angoli in giù: l'aria severa; le guance più rosse nella texture |

Il naso lungo sporge di 5: dalla camera sopra la spalla si vede di profilo, ed è il bello.

### 3.2 Le ali: ossa `wing_l` e `wing_r` (nuove, figlie di `torso`)

STILE-VOXEL §10.4 lo permette, come la coda dei Kitsunebito.

- **Pivot**: dietro al petto, all'altezza delle scapole: **(±2, 6, −2,5)** dal pivot del `torso`. La
  destra è lo specchio della sinistra.
- **Forma**, due pezzi per ala:

  | Pezzo | Misura (l × a × p) | Note |
  |---|---|---|
  | copritrici (la spalla dell'ala) | 2 × 4 × 5 | il tratto corto in alto |
  | remiganti (le penne lunghe) | 2 × 9 × 4 | in fondo **a scalini**: tre punte di penna, la più lunga dietro |

- **Chiuse** (sempre, fuori dalla planata): scendono **all'indietro di 15° e verso l'esterno di 5°**,
  con le punte a metà coscia (≈ 14 da terra). L'ala sinistra sta mezzo voxel più indietro della destra,
  così dove si toccano non sfarfallano.
- **Aperte** (solo nella planata e in due emote): ruotate di **70° in fuori e 30° all'indietro**,
  spalancate a freccia: ≈ 32 voxel da punta a punta, **1,5 m** in scena.
- **Le animazioni comuni non le toccano**: hanno la loro animazione (chiuse che respirano, aperte nella
  planata), come la coda (lo stesso punto aperto per l'architetto).

### 3.3 Che cosa si porta sulla schiena

Come i Kappa (KP-6): la schiena è delle ali, quindi faretra, tamburo, zaino e armi a riposo **vanno al
fianco**. Il punto d'aggancio al fianco chiesto per i Kappa serve anche qui.

Il vestito «sopra» resta com'è: **le ali stanno fuori** dal guscio del vestito, attaccate sopra la
stoffa. Un mantello, se un giorno ci sarà, sui Tengu non si mette.

## 4. Il corpo e il vestito di base

- **Pelle** fra le tinte `skin_*` di `gioco/dati/tinte.json`, come gli Umani.
- **Piume**: ali e capelli **seguono la tinta dei capelli** (K-2). I capelli sono un ciuffo di piume che
  va all'indietro.
- **Vestito di base**, quello dell'eremita di montagna (*yamabushi*):
  - il **tokin**, un copricapo nero piccolo e a più facce, **sulla fronte**: 3 × 2 × 3, è il segno più
    riconoscibile del viso;
  - la veste corta con la **stola a pompon**: sei pompon 2 × 2 × 2 su una fascia sul petto, nel colore di
    riconoscimento (§5);
  - braghe larghe strette al ginocchio e bende agli stinchi;
  - le **geta a un dente** (*ippon-ba*): un sandalo di legno con un dente solo, alto 2, sotto il piede.
    Alzano il personaggio di 2 (TG-6). **[da decidere: architetto]** se le scarpe possono alzare il corpo;
    se costa troppo, il dente resta basso e dipinto.
- **L'oggetto di sempre**: il **ventaglio di piume** alla cintura, 1 × 6 × 4, sull'osso `pelvis`. Non
  si perde morendo, come la zucca dei Tanuki (TN-5). Non è l'arma dell'Onmyoji: quello si tiene in mano,
  questo resta appeso.
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze. Il cappello di paglia
  del Contadino va **fra le ali**, appeso al collo.

## 5. Tavolozza

Il colore saturo di riconoscimento (STILE-VOXEL §6) è **l'oro dei pompon**. Il resto è scuro e
spento: piume nere, veste chiara e grigia.

| Parte | Colore | Da dove |
|---|---|---|
| Piume (ali, capelli) | **segue la tinta dei capelli** | `hair_*` |
| Punte delle remiganti | il tono più basso della tinta | |
| Becco (Karasu) | `k` #3d303c, la punta più chiara #473e4a | tavolozza comune |
| Tokin | `k` #3d303c | tavolozza comune |
| Pompon | i toni di `cloth_ochre` (#d5b55c · #c19d45) | |
| Veste | i toni di `cloth_linen` e `cloth_blue`, spenti | |
| Ventaglio | piume della tinta, manico in `cloth_brown` | |

Le quattro **varianti di piume** con le tinte che ci sono già:

| Tengu | Tinta delle piume |
|---|---|
| **Corvo** *(predefinito)* | `hair_black` |
| **Nibbio** | `hair_brown` |
| **Cenere** | `hair_grey` |
| **Fulvo** | `hair_chestnut` |

## 6. Espressioni

I Tengu parlano con **le ali**, che di spalle si vedono benissimo, e col becco o le sopracciglia.

| Espressione | Viso | Ali |
|---|---|---|
| **Riposo** (fiero) | occhi fermi; Karasu: becco chiuso; Yamabushi: bocca in giù | chiuse, respirano piano |
| **Soddisfatta** | occhi socchiusi | si sollevano di 5° e si riassestano |
| **Arrabbiata** | occhi stretti; Karasu: becco aperto di 20° | **si gonfiano**: aperte di 20° in fuori e alzate (niente scala, PA-R10) |
| **Sorpresa** | occhi grandi | **mezze aperte** di colpo (35°), poi si richiudono |
| **Spaventata** | occhi grandi, becco chiuso | strette al corpo, abbassate |
| **Ferita / triste** | occhi socchiusi | **cadenti**, le punte che toccano quasi terra |

## 7. Pose

Le pose di prova del base (STILE-VOXEL §9.4) valgono anche qui; in più, per il voxel artist:

1. **Riposo**: dritto, **braccia conserte**, il mento un po' alto.
2. **Corsa**: busto in avanti, ali strette e abbassate.
3. **Planata** (TG-1): braccia indietro, ali aperte a freccia, il corpo inclinato di 20° in avanti.
4. **Seduta al campo base**: **in meditazione**, a gambe incrociate, le mani sulle ginocchia, le ali
   chiuse e ferme (il *zazen*: l'immagine che dà il nome al gioco).
5. **Emote del ventaglio**: un colpo di ventaglio, una folata (particella) che solleva foglie.
6. **Il saluto**: **un cenno del capo**, mai un inchino profondo (il contrario dei Kappa).
7. **Morte**: cade in avanti in ginocchio, poi a terra con **le ali aperte** a coprire il corpo.

## 8. Capsula, camera, oggetti

- **Capsula uguale per tutte le razze** (J-6): le ali chiuse restano dentro la capsula dei colpi; aperte
  ne escono, ma solo planando, quando non si combatte.
- **Oggetti in mano alla stessa misura** (TN-7); quelli da schiena al fianco (KP-6).
- **Camera**: le ali chiuse non coprono la vista. Aperte, la destra potrebbe entrare nell'inquadratura
  sopra la spalla: per questo si aprono **a freccia, all'indietro**, e non dritte di lato. Rientra nel
  punto J-8 per l'architetto.

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| ossa `wing_l` / `wing_r` con le ali | voxel artist | nuove, figlie di `torso` |
| animazione delle ali (respiro, planata, espressioni) | voxel artist | nuova, sopra le comuni |
| `mod_becco_tengu`, `mod_naso_tengu` | voxel artist | nuovi |
| tokin, stola a pompon, geta a un dente, ventaglio | voxel artist | nuovi, nel vestito di base |
| `mod_occhio_orbita`, `mod_occhio_chiaro`, `mod_bocca_chiusa` | — | esistenti |
| punto d'aggancio al fianco | architetto e voxel artist | già chiesto coi Kappa (KP-6) |
| scarpe che alzano il corpo (le geta) | architetto | da decidere (TG-6) |
| planata automatica | game designer e developer | effetto nuovo |
| razza `tengu` in `gioco/dati/razze.json` | developer / game designer | nuova voce |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| TG-1 | La **planata è automatica** cadendo da un'altezza minima: più lenta e con la velocità in avanti. Nessun tasto nuovo |
| TG-2 | Due volti alla creazione: **Karasu** col becco a uncino (predefinito) e **Yamabushi** col naso lungo |
| TG-3 | **Ali** su due ossa nuove figlie del busto; chiuse sempre, aperte **a freccia** solo planando e in due emote |
| TG-4 | Piume e capelli **seguono la tinta dei capelli**: corvo (predefinito), nibbio, cenere, fulvo |
| TG-5 | Vestito dell'eremita: **tokin** sulla fronte, **pompon d'oro** (il colore di riconoscimento), braghe e bende; il **ventaglio** alla cintura non si perde morendo |
| TG-6 | Le **geta a un dente** alzano il Tengu di 2, se l'architetto lo permette; se no, dente basso e dipinto |
| TG-7 | Il saluto dei Tengu è **un cenno del capo**, la loro seduta è **in meditazione** |
| TG-8 | Il passivo dei **Nekomata** («niente danno da caduta») è da ripensare, perché oggi cadendo non si prende danno |
