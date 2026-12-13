# Proposta — Le razze nel gioco: vestiti, copricapi, ossa in più, camera, agganci, scarpe

> **Stato: proposta dell'Architetto, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»: PA-R1 …
> PA-R10 di §10, con le scelte raccomandate: anatomia fissa nel modello del corpo, code dei Kitsunebito su cinque
> ossa, niente coda gonfia). Le decisioni si registrano in `docs/ARCHITETTURA.md` come A-44 e seguenti con la card C0. Risponde ai punti tecnici che le cinque schede
> approvate il 13/12/2026 (`PERSONAGGI-KITSUNEBITO.md`, `-KIJIN.md`, `-TANUKI.md`, `-KAPPA.md`, `-TENGU.md`) e il
> catalogo (`PERSONAGGI.md` §3.1, §8 punti 2 e 6) lasciano all'architetto. Le decisioni K-*, J-*, TN-*, KP-* e TG-*
> **non si rimettono in discussione**: qui si dice come farle, quanto costano e dove una cosa scritta nella scheda
> non si può fare così com'è (§9). Fino alla card C0 non cambia niente: né
> `docs/ARCHITETTURA.md`, né il codice, né i dati, né i modelli. Le decisioni da approvare sono **PA-R1 … PA-R10**
> (§10); le card che ne seguono sono in §11.

## 0. In breve

| # | Punto | Raccomandazione | Costo |
|---|---|---|---|
| 1 | Vestiti e taglie | Ogni vestito lo fa **lo script, in una versione per corporatura**; lo script ricava i gusci **dai cubi del corpo** di quella corporatura, così i busti speciali (Kijin, Tanuki) vengono da sé. I dati dicono quale file va su quale corporatura, e la creazione mostra solo ciò che calza alla razza | 4 card |
| 2 | Copricapi | La razza dice com'è la **cima della testa** (libera, orecchie, corna, corno); ogni oggetto da testa ha una versione per ogni cima, coi **fori fatti dallo script**. Ciò che sta **sotto** un copricapo (foglia, piatto, tokin) si nasconde | 0 ora, 1 con gli oggetti da testa |
| 3 | Ossa in più e animazioni | Le animazioni della razza stanno **nel suo modello**, coi **nomi di quelle comuni**: il gioco le fonde osso per osso (vince la razza) e le mescola come le comuni. Le parti che si muovono (orecchie, arcata, becco di sotto) hanno **un osso loro**. Le espressioni sono uno strato in più, dopo | 1 card ora, 1 dopo |
| 4 | Camera per taglia | **Una camera sola**, uguale per tutte le razze | 0 |
| 5 | Aggancio al fianco | I socket hanno il nome della **funzione** (`socket_schiena`), e **il corpo decide dove stanno**: nei Kappa e nei Tengu sono sul fianco | 0 codice |
| 6 | Scarpe che alzano | **Sì**: la scarpa dice di quanto alza (`lift`), e il corpo si rialza da sé col meccanismo che già lo tiene sulle suole | 1 card piccola |

In più servono tre cose che nessun punto nomina ma che tutti presuppongono (§7): **il corpo che viene dalla razza**
(oggi è `base_body.tscn` per tutti), **i tratti scelti alla creazione nell'aspetto** (corna, segni, volto) e **le
parti che si mostrano e si nascondono** (code col livello, piatto dei Kappa). In tutto **9 card** (C0-C8 di §11, di cui C7 e C8
aspettano i corpi delle razze) e 3 più avanti.

## 1. Che cosa c'è oggi (i fatti che fanno i costi)

- **Un corpo solo.** `player.tscn`, `player_avatar.tscn`, `appearance_picker.tscn`, `ScenePreparation` e `Wardrobe`
  istanziano tutti `base_body.tscn`. `RaceDef` è solo un `id`; in `razze.json` c'è `human`. La razza però viaggia già
  in rete (`NetCharacter.Race`) e nel salvataggio, col livello.
- **I vestiti** (SNZ-121): un vestito è una mesh legata **per nome** alle ossa del corpo, con le pose di legame del
  suo file. Su un corpo con le ossa in altri posti ogni pezzo segue il suo osso ma resta **lungo com'era**: su una
  coscia di 5 il guscio di 6 entra in quello del ginocchio, sugli stessi piani, e sfarfalla. Quindi un vestito del
  base **non calza** né sul basso né sull'alto. I gusci sono scritti a mano in `prova/genera_vestiti.py`, in
  coordinate assolute; le texture le dipinge lo script, a misura.
- **Le animazioni** (SNZ-88): `CharacterAnimator` campiona in Core (`CharacterMotion`) e scrive **ogni osso** a ogni
  fotogramma. Un osso senza tracce resta a riposo. Le animazioni si leggono da `base_animazioni.bbmodel` e si legano
  **per nome**; il ritmo dei passi **si misura** dalle suole del corpo che si anima, quindi una gamba più corta fa da
  sé passi più fitti. Il corpo si rialza sul punto più basso delle suole, **ma non si abbassa mai**.
- **L'importatore rifiuta la scala** nelle animazioni (solo rotazione e posizione).
- **Socket**: in `base.bbmodel` ci sono solo quelli del viso, `socket_cappello`, `busto`, `braccio`, `avambraccio`,
  `coscia`, `stinco`. **Non ci sono** ancora socket per la mano, la schiena o il fianco, né oggetti da testa, né armi
  che si vedono addosso, né moduli `mod_*.bbmodel`: tutto ciò che qui chiamo «regola» si applica quando quelle cose
  arriveranno.
- **Il limite di un personaggio** (§7.6): **3 000 triangoli e 6 materiali**. Il corpo coi 4 vestiti ne fa già 5;
  ogni modulo montato è un materiale e una chiamata di disegno in più.
- **Le schede misurano con le convenzioni di `STILE-VOXEL.md` §9-§10** (i `.voxt`: modello che guarda +z, `_l` a +x,
  `_sx`/`_dx`, caviglia a 3, spalla a ±6). `base.bbmodel` segue `ARCHITETTURA` §7.4: guarda **−z**, `_l` a **−x**,
  suffissi `_l`/`_r`, locator `socket_*`, caviglia a 2, spalla a (±6,5; 25,5). Le **differenze** delle schede valgono;
  i **numeri assoluti** vanno riletti (§8, PA-R9).

## 2. Punto 1 — Vestiti e taglie

**Il problema.** I vestiti sono fatti sulle misure del base. Taglia bassa (TN-1), alta (J-1) e i busti speciali
(`kijin_torso`, `tanuki_torso`, il guscio dei Kappa, mani e piedi grandi o palmati) cambiano quelle misure, e un
guscio del base non calza più: si buca o sfarfalla.

### 2.1 Le opzioni

**A. Lo script fa ogni vestito in una versione per corporatura, ricavando i gusci dal corpo.** (raccomandata)

Una **corporatura** è il corpo su cui un vestito deve calzare: `media` (il base), `alta` e `bassa` (i manichini delle
regole J-1 e TN-1), e una propria per ogni razza col corpo speciale: `kijin`, `tanuki`, `kappa`, `tengu` (§2.3).
`genera_vestiti.py` smette di scrivere coordinate assolute: legge dal manichino della corporatura **i cubi del corpo
per nome** (`petto`, `addome`, `braccio_l`, `coscia_l`, `giunto_ginocchio_l`…) e ne fa i gusci, «il cubo più 0,5 per
lato» come dice già la guida; collo, orli, falde e decorazioni si scrivono **rispetto al cubo che vestono** («2 sotto
la cima del petto», non «y = 25,5»). Le texture le ridipinge lo script a misura, quindi **un texel resta un'unità**
anche su una coscia di 5 o su un petto di 12. I giunti dei vestiti restano alti quanto quelli del corpo, perché le
taglie cambiano i segmenti, non i giunti.

- *Pro*: i busti speciali vengono quasi da sé (il guscio del petto di un Kijin è il suo petto 12 × 6 × 6 più 0,5); un
  vestito nuovo nello script costa **una volta** per tutte le corporature; le regole di oggi (gusci, giunti,
  sfarfallio, `foglio_vestiti.py --controlla`) si applicano uguali a ogni corporatura.
- *Contro*: va riscritto il cuore di `genera_vestiti.py` (553 righe); **un vestito fatto a mano in Blockbench costa
  una volta per ogni corporatura** che dichiara (oggi fino a 5 file diversi). I vestiti diventano circa 3 volte i
  file di oggi (stima per gli 11 attuali: una trentina di `.bbmodel` e PNG in più, sotto i limiti di 64 px e 32 KB).
- *Costo*: 1 card per i manichini (voxel artist), 1 per lo script nelle tre taglie (developer), 1 per i busti
  speciali quando ci sono i corpi delle razze, 1 per i dati e la creazione (§2.2). **4 card.**

**B. Vestiti propri per ogni razza.**

- *Pro*: massima libertà di disegno; nessuna regola fra razze.
- *Contro*: è A senza la condivisione: 12 razze per una decina di vestiti fanno più di cento file, e Umani,
  Kitsunebito e Tengu, che hanno lo stesso corpo, avrebbero copie uguali. Le scelte alla creazione divergono da una
  razza all'altra senza motivo. Con A i vestiti propri di una razza restano possibili (il perizoma di tigre, la
  cintura da sumo): sono le voci che calzano solo sulla sua corporatura.
- *Costo*: come A per il codice, molto di più per i modelli, per sempre.

**C. Deformare i vestiti a runtime, osso per osso** (stirare o accorciare ogni pezzo dalla misura del base a quella
del corpo, all'avvio, o scalare le ossa).

- *Pro*: un vestito, anche fatto a mano, calza da sé su ogni taglia; nessun file in più.
- *Contro*: un texel non è più un'unità (una coscia da 7 a 5 schiaccia la stoffa del 30 %, un petto da 10 a 12 la
  allarga del 20 %): è contro la regola di fondo dello stile. Le forme nuove **non si ottengono scalando**: la pancia
  del Tanuki sporge davanti e non ha la vita, il petto del Kijin è più profondo. Scalare le ossa in Godot scala anche i
  figli (la testa, che le taglie non cambiano). E il margine di 0,5 dopo la deformazione non è più garantito.
- *Costo*: 1-2 card di Core, ma il risultato non passa il collaudo per i busti speciali: servirebbero comunque
  vestiti a parte. **Scartata.**

**D. Vestiti dipinti sulla texture del corpo** (niente gusci: la stoffa è un colore della pelle).

- *Pro*: calzano su ogni corpo che ha la stessa disposizione della texture.
- *Contro*: si perde il volume (l'orlo, la falda, il gilet che sporge), e ogni combinazione di corpo, pelle e
  vestiti sarebbe una texture da comporre all'avvio. **Scartata.**

### 2.2 Come la creazione filtra per razza (i dati)

La forma esatta la fissa la card (C4 in §11); il senso è questo, e resta tutto nei dati (D-47, RNF-06, E-1):

- **`razze.json`**: ogni razza dice il suo corpo e la sua corporatura, per esempio
  `{ "id": "kijin", "visual": "kijin_body", "build": "kijin" }`. Una razza nuova col corpo di una taglia comune
  (un Elfo, alto) è `"build": "alta"` e **non tocca `vestiti.json`**.
- **`vestiti.json`**: `model` diventa `models`, la corporatura → il file. Più corporature possono usare lo stesso file
  (i capelli che stanno solo sulla testa calzano su tutti, perché **la testa è la stessa in ogni taglia**; le scarpe su
  ogni corporatura col piede del base). `models: null` vuol dire «niente addosso», per tutte. Facoltativo `races`, per
  una voce riservata a certe razze anche dove la corporatura è di altri.

  ```json
  { "id": "shirt", "part": "top", "dye": "cloth_linen", "models": {
      "media": "abito_sopra_camicia", "tengu": "abito_sopra_camicia",
      "alta": "abito_sopra_camicia_alta", "kijin": "abito_sopra_camicia_kijin",
      "bassa": "abito_sopra_camicia_bassa", "tanuki": "abito_sopra_camicia_tanuki" } }
  ```

- **`tinte.json`**: facoltativo `races`. Una razza ha le pelli che la nominano; se nessuna la nomina, quelle senza
  `races`. Così i Kijin hanno solo `skin_oni_*` (J-4) e i Kappa solo `skin_kappa_*` (KP-4), e gli altri le pelli comuni.
- **Che cosa si vede alla creazione**: di ogni parte le voci che hanno un file per la corporatura della razza (e la
  ammettono, se hanno `races`); la **prima** è quella di partenza, come oggi. Cambiando razza le scelte che calzano
  ancora restano, le altre diventano quelle di partenza della nuova razza.
- **Un aspetto che non calza** (salvato, arrivato da un client) diventa quello di partenza **di quella razza**:
  `Appearances.OrStarting` prende anche la razza. L'aspetto dei vestiti non cambia forma, quindi per questa parte
  niente versione nuova del salvataggio.
- **All'avvio** si controlla che ogni corporatura usata da una razza abbia almeno una voce per parte e che ogni file
  citato esista (come oggi per `visual`).

### 2.3 Le corporature delle cinque razze

| Corporatura | Chi | Sopra | Sotto | Scarpe | Capelli |
|---|---|---|---|---|---|
| `media` | Umani, Kitsunebito | i file di oggi | i file di oggi | quelle di oggi | tutti |
| `tengu` | Tengu | quelli di `media` (le ali stanno fuori, TG-3) | `media` | `media`, più le geta (§7 punto 6) | solo quelli **sulla testa**: i capelli lunghi e la treccia toccano le ali |
| `alta` | (Elfi, Kodama, Ryujin) | `_alta` | `_alta` | `media` | testa: tutti; lunghi: `_alta` |
| `kijin` | Kijin | `_kijin` (petto 12, spalle a ±7) | quelli di `alta` | **proprie**: il piede è 4 × 3 × 6 (J-2) | testa: tutti; lunghi: `_kijin`; la criniera (sotto) |
| `bassa` | (Nani, Iwabito) | `_bassa` | `_bassa` | `media` | testa: tutti; lunghi: `_bassa` |
| `tanuki` | Tanuki | `_tanuki` (pancia, niente vita, spalle a ±5) | `_tanuki` (bacino profondo 5) | `media` | testa: tutti; lunghi: `_tanuki` |
| `kappa` | Kappa | **nessuno** di quelli comuni (KP-8): solo le bretelle di corda, sue | quelli di `bassa` | **nessuna**: piedi palmati, scalzi | solo la frangia (sotto) |

- Se il foglio dei vestiti trova la coda del Kitsunebito dentro i capelli lunghi, anche lui avrà la sua corporatura
  (`kitsunebito`, che rimanda a `media` per tutto il resto), come i Tengu.
- **Le capigliature della razza sono vestiti della parte `hair`**, riservati: la criniera del Kijin (J-3, §3.5) e la
  frangia del Kappa (KP-3). Così seguono la tinta dei capelli senza nessun codice in più, e sotto un copricapo valgono
  le regole dei capelli di tutti.
- **I vestiti di base delle schede** (perizoma e *happi* dei Kijin, *haori* e fascia dei Tanuki, *mawashi* dei Kappa,
  veste e stola a pompon dei Tengu) sono voci di `vestiti.json` con la sola corporatura della razza, fatte dallo
  script come gli altri. La zucca, il taccuino, il cetriolo e il ventaglio, che non si tolgono mai, sono **parti del
  corpo della razza** (§7).

**Raccomandazione (PA-R1, PA-R7): A, con i dati di §2.2.** Regola da scrivere nella guida: *un vestito si fa nello
script; chi ne fa uno a mano lo consegna in ogni corporatura che dichiara, o lo dichiara solo per quelle che fa.*

## 3. Punto 2 — Copricapi

**Il problema.** Orecchie in cima (K-5, Tanuki §3.4) e corna (J-3) devono restare fuori da cappelli ed elmi; nei
Kappa il copricapo copre frangia e piatto (KP-5). Un oggetto da testa deve sapere che cosa c'è sulla cima.

La testa è **uguale in tutte le taglie** (8 × 8 × 8; il Tanuki ha le guance, ai lati e in basso): la taglia non
conta, conta solo la cima.

### 3.1 Le opzioni

**A. La razza dice com'è la cima; ogni oggetto da testa ha una versione per ogni cima, coi fori fatti dallo script.**
(raccomandata)

- Le **cime** sono poche: `libera` (Umani, Kappa, Tengu e tutti quelli senza niente che spunta), `orecchie`
  (Kitsunebito e Tanuki: un foro solo che basta per tutti e due, da ±1 a oltre il bordo, perché le orecchie stanno a
  ±2,5 e a ±3), `corna` (due corna dei Kijin, corte o lunghe) e `corno` (un corno solo). La cima la dice la razza, o
  la scelta fatta alla creazione quando cambia la cima (le tre forme di corna, J-3).
- Lo script dei vestiti fa ogni oggetto da testa in tutte e quattro le versioni, **togliendo dai gusci** le zone delle
  orecchie o delle corna (scatole scritte una volta nello script, prese dai corpi delle razze). Un test (o il foglio)
  controlla che nessuna parte che «passa» di una razza tocchi la versione della sua cima.
- **Ciò che sta sotto**: le parti della razza che un copricapo copre (la foglia del Tanuki, il piatto del Kappa, il
  tokin del Tengu) si **nascondono** quando un oggetto da testa è addosso (§7, «le parti che si mostrano»). La
  frangia del Kappa e la criniera del Kijin sono capelli (§2.3): valgono le regole dei capelli sotto un copricapo, che
  deciderà la card degli oggetti da testa per tutti.
- *Pro*: tutte le razze possono portare ogni elmo, ed è giusto, perché un elmo è equipaggiamento e la razza non deve
  toccare il combattimento (PERSONAGGI §1). Le forme restano libere: un elmo chiuso per gli Umani, lo stesso con due
  fori per i Kitsunebito.
- *Contro*: 4 file per ogni oggetto da testa; uno fatto a mano costa quattro volte (o dichiara solo le cime che ha, e
  le razze con le altre non lo vedono fra le scelte: per l'equipaggiamento non va bene, quindi l'equipaggiamento da
  testa si fa nello script).
- *Costo*: **0 card adesso** (non ci sono oggetti da testa); **circa 1 card in più** dentro quella che li porterà.

**B. Una sola versione, ma ogni oggetto da testa lascia libera la cima** (fasce, cerchietti, *kabuto* aperti, cappelli
portati indietro).

- *Pro*: un file per oggetto, nessuna regola di razza.
- *Contro*: niente elmi chiusi né cappelli a cupola per nessuno, nemmeno per gli Umani. Va bene come **eccezione**: un
  oggetto che lascia libera la cima lo dichiara (`"fitsAllHeads": true`) e vale per tutte le cime.

**C. Il copricapo nasconde orecchie e corna.** È contro K-5 e J-3. **Scartata.**

**D. Oggetti da testa per razza.** Un elmo trovato nel dungeon non andrebbe bene a tutti: tocca l'equipaggiamento.
**Scartata.**

**Raccomandazione (PA-R2): A, con B come eccezione dichiarata.** Si scrive adesso nell'architettura, si fa con la card
che porta gli oggetti da testa.

## 4. Punto 3 — Ossa in più e le loro animazioni

**Il problema.** Code (`tail_*`, figlie di `pelvis`) e ali (`wing_l`/`wing_r`, figlie di `torso`) non le muovono le
animazioni comuni; hanno la loro animazione di riposo, quella della corsa e della morte, e delle espressioni da
sovrapporre. Lo stesso vale per le parti del viso che si muovono: orecchie, arcata dei Kijin, becco di sotto dei Kappa.

### 4.1 Le opzioni

**A. Le animazioni della razza, coi nomi di quelle comuni, fuse osso per osso.** (raccomandata)

- Il **modello del corpo della razza** (`kijin.bbmodel`, `tengu.bbmodel`…) ha le sue animazioni, come la guida già
  permette («una specie può averne di proprie nel suo file»). Un'animazione della razza che si chiama come una comune
  (`idle`, `walk`, `run`, `crouch_idle`, `slide`, `death`…) **si fonde** con quella: per ogni osso vale la traccia della
  razza se c'è, se no quella comune. Quindi la coda che ondeggia sta nell'`idle` della razza, quella distesa nel `run`,
  quella che si posa nella `death`: **il gioco le mescola con gli stessi pesi** delle comuni, e le dissolvenze fra
  passo, corsa, accovacciata e morte valgono anche per la coda e per le ali, senza una riga di codice per razza.
- **La stessa durata della comune**, o è un errore che nomina l'animazione: così coda e gambe restano in fase.
  L'oscillazione «di ±8° in 2 s» della scheda diventa quindi di 2,4 s, la durata di `idle`.
- **Una razza può anche ritoccare le ossa comuni** (il «peso su una gamba» del Kitsunebito, le braccia conserte del
  Tengu): la traccia della razza vince anche lì. Il ritmo dei passi si misura comunque sul corpo che si anima, quindi
  resta giusto.
- Le animazioni **nuove** della razza (la planata dei Tengu, le espressioni, le emote) restano nel file e si chiamano
  per nome da chi le vuole: la planata da un'indicazione generica «sta planando» (TG-1), le espressioni dallo strato
  di §4.2.
- *Pro*: tutto in `Sanzen.Core`, provato con `dotnet test`; chi anima lavora in Blockbench come oggi; una razza nuova
  è un modello con le sue animazioni.
- *Contro*: la regola della stessa durata; l'animatore deve rifare `idle`, `walk`, `run`, `crouch_idle`,
  `crouch_walk`, `slide` e `death` per la coda e le ali (solo quelle ossa).
- *Costo*: **1 card** (Core e `CharacterAnimator`), più le animazioni in ogni card di razza.

**B. `AnimationTree` di Godot con miscele e filtri.**
- *Contro*: il gioco non usa `AnimationPlayer` né `AnimationTree` mentre si gioca: `CharacterAnimator` scrive ogni
  osso da Core. Un albero accanto scriverebbe sulle stesse ossa (chi vince dipende dall'ordine), porterebbe le regole
  fuori da Core e fuori dai test, e andrebbe tenuto in fase a mano con le andature. **Scartata.**

**C. Un `AnimationPlayer` separato per le ossa della razza.**
- *Contro*: `CharacterAnimator` riporta a riposo anche quelle ossa a ogni fotogramma, quindi andrebbe escluso a mano;
  non sa dello stato (passo, corsa, morte) senza codice in più. **Scartata.**

**D. Movimento calcolato in codice** (un'onda per la coda).
- *Contro*: numeri e forme nel codice, non nei dati e non nelle mani di chi anima; una razza nuova vorrebbe codice.
  **Scartata** (si potrà aggiungere più avanti un «inseguimento morbido» generico, se servirà).

### 4.2 Le espressioni

Uno **strato in più sopra la posa**: un'animazione d'espressione (`expr_angry`, `expr_happy`…) si somma alle rotazioni
(non le sostituisce), con una dissolvenza d'entrata e d'uscita, e tocca solo le ossa che ha. Si fa **con la card che
progetterà le emote**, perché oggi nessuno sa quando un personaggio è «felice»: senza chi la chiama, l'espressione
non serve. Costo: **1 card, dopo.** Fino ad allora le espressioni delle schede restano scritte e si animano nei file.

### 4.3 Le parti che si muovono hanno un osso

Un modulo montato su un socket è fermo sul suo osso: per muoversi da solo gli serve **un osso suo**, figlio di
`head`, col pivot dove la scheda mette il socket:

| Razza | Ossa nuove (nomi in inglese) | Al posto di |
|---|---|---|
| Kitsunebito, Tanuki | `ear_l`, `ear_r` | `orecchio_alto_*`, col pivot alla base |
| Kijin | `brow` | il pivot dell'arcata |
| Kappa | `jaw` | il becco di sotto (il becco diventa due pezzi: di sopra sulla testa, di sotto su `jaw`) |
| Kitsunebito | `tail_1`, `tail_2_l`, `tail_2_r`, `tail_3_l`, `tail_3_r` | `tail_1 … tail_3`: vedi §9, punto 3 |
| Tanuki | `tail_1` | |
| Tengu | `wing_l`, `wing_r` | |

- Le ossa in più non hanno giunti (sono parti rigide) e hanno il limite di piega di ogni giuntura, 90°: ci stanno
  tutte le pose delle schede (le orecchie a −60°, le ali aperte di 70° e 30°).
- **I vestiti non cambiano**: «niente ossa in più» resta vero per i vestiti, che si legano solo alle 15 ossa comuni;
  le ossa della razza sono solo del corpo.

**Raccomandazione (PA-R3): A, più le ossa di §4.3; lo strato delle espressioni con le emote.**

## 5. Punto 4 — Camera per taglia (J-8)

**Il problema.** Con altezze di 1,45, 1,69 e 1,83 m in scena e il dorso largo dei Kijin, la camera sopra la spalla
vede di più o di meno secondo la razza.

**A. Una camera sola per tutti** (perno a 1,5 m dai piedi, scarto di lato 0,55 m, come oggi). (raccomandata)
- Il perno è all'altezza degli occhi del base, appena sopra la testa di un Tanuki (1,45 m) e al mento di un Kijin
  (1,83 m). Con l'inclinazione di partenza la camera sta a circa 2,1 m: sopra anche le corna lunghe (1,97 m). Il Kijin
  coi bracci è largo 0,42 m dall'asse contro 0,38 del base: dietro la spalla di 0,55 m occupa poco più schermo.
- *Pro*: tutti vedono lo stesso mondo da dietro un muretto, e la mira parte dallo stesso punto: la razza non tocca il
  combattimento, come per la capsula (J-6). Nessun codice.
- *Contro*: il Kijin copre un po' più schermo; il Tanuki si vede un po' dall'alto.
- *Costo*: **0 card**; un controllo nel collaudo della prima razza alta e della prima bassa.

**B. Il perno alla taglia** (un `cameraHeight` nella razza, o ricavato dall'osso della testa).
- *Pro*: l'inquadratura è la stessa rispetto alla testa.
- *Contro*: chi ha il perno più alto vede sopra i muretti e i bordi dei soppalchi un po' di più: un piccolo vantaggio
  d'esplorazione e di mira legato alla razza. *Costo*: mezza card.

**C. Lo scarto di lato alla larghezza.** Stesso difetto di B, per poco.

**Raccomandazione (PA-R4): A.** Se il collaudo trova che il Kijin copre il bersaglio, si ritocca **per tutti** lo scarto
di lato (un valore della scena), non per razza.

## 6. Punto 5 — Aggancio al fianco (KP-6)

**Il problema.** Kappa (guscio) e Tengu (ali) non portano niente sulla schiena: faretra, tamburo, zaino e armi a
riposo vanno al fianco. Serve un punto d'aggancio diverso per razza.

**A. I socket hanno il nome della funzione, e il corpo decide dove sono.** (raccomandata)
- I socket degli oggetti portati si chiamano per **che cosa reggono**, non per dove stanno: `socket_schiena` (faretra,
  tamburo, zaino), `socket_arma_riposo` (l'arma riposta), `socket_cappello_schiena` (il cappello di paglia del
  Contadino). Ogni **modello del corpo** li mette dove vuole: il base sulla schiena; i Kappa e i Tengu
  `socket_schiena` e `socket_arma_riposo` **sul fianco**, nel gruppo `pelvis`, con la rotazione del locator che
  raddrizza l'oggetto; il cappello di paglia sopra il bordo del guscio (Kappa), fra le ali al collo (Tengu), sopra la
  coda (Tanuki), come dicono le schede.
- L'importatore e `ModularRig.Mount` trovano già un socket per nome, in qualunque osso: **nessun codice e nessun dato
  in più**.
- *Contro*: un oggetto grande (il tamburo, lo zaino) disegnato per la schiena può toccare la coscia che cammina:
  lo si guarda nel foglio (§11, C2) e, se serve, il socket si sposta più in fuori. Gli oggetti sono della stessa
  misura per tutti (TN-7): il tamburo al fianco di un Kappa sarà grande, ed è voluto.
- *Costo*: **0 card di codice**; i locator nei manichini (C2) e in ogni corpo di razza.

**B. Una tabella per razza che rinomina i socket** (`"socket_schiena" → "socket_fianco_r"`). Funziona, ma è un dato in
più che dice ciò che il modello dice già. **Scartata.**

**Raccomandazione (PA-R5): A.**

## 7. Punto 6 — Scarpe che alzano il corpo (TG-6)

**Il problema.** Le geta a un dente dei Tengu alzano il personaggio di 2 voxel (9 cm in scena).

**A. La scarpa dice di quanto alza** (`"lift": 2`, in unità, 0 se manca). (raccomandata)
- Il gioco abbassa di tanto **le suole del corpo** quando calcola il punto più basso (`Soles`). Il meccanismo che c'è
  già, «il corpo si rialza sul punto più basso», alza allora il corpo di 2 quando sta in piedi; quando è **a terra
  morto** i piedi sono in aria e il corpo non resta sospeso. La polvere dei passi parte dal dente, perché il punto
  d'appoggio è già quello abbassato. La capsula non cambia (J-6), la camera nemmeno.
- Il modello delle geta scende di 2 sotto il piede, nel gruppo `foot_*`.
- *Contro*: nella spinta del passo il dente può entrare di poco nel pavimento (si guarda nel foglio).
- *Costo*: **1 card piccola** (Core, `Wardrobe` che passa il valore, dati, test). Vale per ogni scarpa futura con la suola
  alta.

**B. Uno scarto della radice per razza.** Resterebbe anche da morti e da scalzi. **Scartata.**

**C. Dente basso e dipinto** (l'alternativa approvata). *Costo*: 0.

**Raccomandazione (PA-R6): A**, da fare prima della card del modello dei Tengu; se il Tengu arriva prima, C intanto.

## 8. Le fondazioni comuni (servono a tutti i punti)

**8.1 Il corpo viene dalla razza (PA-R8).** `RaceDef` prende `visual` (la scena `res://scenes/visual/<visual>.tscn`,
radice `ModularRig`) e `build` (§2.2). Il giocatore, le pedine degli altri, l'anteprima della creazione e
`ScenePreparation` istanziano il corpo della razza al posto di `base_body.tscn`; `Wardrobe.Prepare` prepara le tinte di
ogni corpo. Nessun `if` sulla razza (E-1).

**8.2 L'anatomia fissa sta nel modello del corpo, i moduli solo per ciò che si sceglie o cambia (PA-R8).** Con 6
materiali per personaggio e 5 già usati da corpo e vestiti, orecchie, coda, ali, guscio, becco e arcata come moduli
separati porterebbero un Kitsunebito a 8-10 chiamate di disegno. Le parti che una razza **ha sempre** si modellano
quindi nel suo `.bbmodel` (`<specie>.bbmodel`, come vuole la guida), con la stessa texture del corpo: **una chiamata
sola**. Restano separate, e si cambiano in gioco, le cose dell'equipaggiamento (elmi, armi), come voleva l'opzione C
dell'11/12/2026. *Questo legge in modo stretto la frase del catalogo «solo moduli» (PERSONAGGI §3.1): chiedo
all'utente di confermarlo.*

**8.3 Le parti che si mostrano e si nascondono (PA-R8).** Per ciò che si sceglie o cambia senza un modulo in più: una
parte sta su un osso suo e, quando non c'è, l'osso **si scala a zero** (i cubi rigidi spariscono, una chiamata sola).
Un meccanismo, nei dati della razza, per quattro casi:

| Caso | Esempio | Chi decide |
|---|---|---|
| un tratto scelto alla creazione | le tre forme di corna (J-3), i segni rossi (K-4), il volto Karasu o Yamabushi (TG-2) | l'aspetto del personaggio |
| la crescita | le code col livello e alla sottoclasse (K-3) | livello e sottoclasse, che viaggiano già o viaggeranno col personaggio |
| un copricapo addosso | foglia, piatto, tokin (§3) | l'oggetto da testa |
| la vita | il piatto pieno o vuoto dei Kappa (KP-7) | la vita del combattente, visibile anche agli altri |

I tratti scelti entrano in `CharacterAppearance` (un elenco «tratto → scelta» della razza): **salvataggio alla versione
5**, con la migrazione che mette i tratti di partenza, e **`protocolVersion` più uno**, perché l'aspetto viaggia.

**8.4 Il pelo segue la tinta dei capelli (K-2, TN-4, TG-4).** Il corpo della razza dipinge il pelo e le piume coi
quattro toni chiave dei vestiti; la tinta del corpo diventa pelle **più** capelli (due mappe di colori che non si
toccano). Le copie tinte di un corpo sono quindi pelli × tinte dei capelli (fino a 5 × 6 = 30 per razza): con texture
di 128 px sono circa 2 MB per razza, preparate all'avvio come oggi.

## 9. Che cosa delle schede costa troppo o non si fa come scritto

1. **La scala nelle espressioni non c'è.** La coda «gonfia» (scala 1,15 e 1,2), le guance del Tanuki (testa a 1,1) e
   le ali «a scala 1,1» non passano dall'importatore, che rifiuta la scala, e una testa scalata trascina vestiti e
   moduli. Proposta (PA-R10): niente scala; la coda spaventata si dice con la posa (bassa, rigida), le ali con
   l'apertura. Se l'utente vuole la coda gonfia, è una seconda coda più grossa nascosta (§8.3), 30 triangoli in più.
2. **La pancia del Tanuki che si muove** (in fuori, in dentro, che vibra) vorrebbe un osso per la pancia e vestiti
   che non la coprono. Costa più di quanto rende: **la pancia sta ferma**, l'espressione la fanno la coda e la posa.
3. **Le code dei Kitsunebito: tre ossa sullo stesso pivot non bastano** per le disposizioni della scheda (una al
   centro; due a ±20°; tre a ±30° e al centro): servono **cinque ossa** (`tail_1`, `tail_2_l/_r`, `tail_3_l/_r`),
   tre visibili al massimo. In alternativa, tre ossa e ±25° sia con due sia con tre code.
4. **Coordinate e nomi da rileggere** (PA-R9). Nelle schede «dietro» è −z e il sinistro è +x (STILE-VOXEL); nel
   `.bbmodel` dietro è **+z** e il sinistro **−x**. I socket diventano `socket_orecchio_alto_l/_r`, `socket_corno_l/_r`,
   `socket_corno_centro`. Le misure assolute vanno prese da `base.bbmodel`, applicando le **differenze** delle schede:

   | Pivot (y dal suolo) | `base.bbmodel` | bassa (TN-1) | alta (J-1) |
   |---|---|---|---|
   | caviglia (`foot`) | 2 | 2 | 2 |
   | ginocchio (`shin`) | 10 | 8 | 11 |
   | anca (`pelvis`, `thigh`) | 17 | 13 | 19 |
   | vita (`torso`) | 19 | 15 | 21 |
   | collo (`head`) | 28 | 23 | 31 |
   | spalla (`upper_arm`) | 25,5 | 20,5 | 28,5 |
   | gomito (`forearm`) | 22 | 18 | 24 |
   | polso (`hand`) | 17 | 14 | 19 |
   | punta delle dita · cima della testa | 13 · 36 | 10 · 31 | 15 · 39 |

   Spalle in x: ±6,5 nel base; Kijin **±7,5**, Tanuki **±5,5** (la differenza di ±1 delle schede). Esempi: la coda dei
   Kitsunebito ha il pivot a (0, 18, **+2**); le corna a (±2, 36, **−2**); le ali dei Tengu a (±2, 25, **+2,5**).
5. **Taglia alta da accovacciati.** Con le gambe più lunghe e la stessa discesa del bacino, nelle pose da accovacciati
   e nella scivolata i piedi di un corpo alto restano **sollevati di circa 4 cm** (stima: il corpo si rialza da sé ma
   non si abbassa). Nella bassa il problema non c'è. Lo misura la card dei manichini; se si vede, una card piccola
   fa posare il corpo anche verso il basso quando nessun piede è in volo.
6. **Il limite di 6 materiali** decide che l'anatomia stia nel corpo (§8.2). Fatte come moduli separati, come dicono
   le tabelle «Che cosa serve» delle schede, le razze lo supererebbero.
7. **Capelli lunghi e treccia** non ci sono per Kappa e Tengu (toccano guscio e ali); scarpe comuni **né per Kijin né
   per Kappa** (piedi diversi): hanno le loro, o scalzi, come le schede già dicono.
8. **Oggetti grandi al fianco** (tamburo, zaino) possono toccare la coscia camminando (§6): si guarda nel foglio.
9. **Ciò che aspetta un sistema che non c'è.** Le emote (fuoco di volpe, teiera dei Tanuki che sostituisce tutto il
   corpo per 2 s, sumo, brindisi), le pose sedute e i saluti aspettano un sistema delle emote; la planata aspetta TG-1;
   il piatto dei Kappa la vita degli altri a schermo; i Kappa aspettano l'acqua (KP-1). Non costano niente adesso, ma
   non si vedono finché quei sistemi non ci sono. «Ogni tanto un'orecchia che scatta» (Kitsunebito) si fa dentro
   l'`idle` della razza, a ogni giro, finché non c'è lo strato delle espressioni.
10. **Un vestito fatto a mano costa una volta per corporatura** (fino a 5 file), un oggetto da testa quattro volte.
    Il prezzo si paga solo se si esce dallo script.

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione | Punto |
|---|---|---|
| PA-R1 | I vestiti si fanno **nello script, una versione per corporatura** (`media`, `alta`, `bassa`, e una per ogni razza col corpo speciale); lo script ricava i gusci **dai cubi del corpo** di quella corporatura. Niente deformazione a runtime. Un vestito fatto a mano si consegna in ogni corporatura che dichiara | 1 |
| PA-R2 | Copricapi: la razza (o il tratto scelto) dice la **cima** (`libera`, `orecchie`, `corna`, `corno`); ogni oggetto da testa ha una versione per cima, coi fori fatti dallo script; ciò che sta **sotto** (foglia, piatto, tokin) si nasconde. Eccezione: un oggetto che lascia libera la cima vale per tutte | 2 |
| PA-R3 | Le animazioni della razza stanno **nel suo modello**: quelle coi nomi delle comuni si fondono osso per osso (vince la razza) e hanno la stessa durata; le altre (planata, espressioni, emote) si chiamano per nome. Le parti che si muovono hanno **un osso loro** (`ear_*`, `brow`, `jaw`, `tail_*`, `wing_*`). Lo strato delle espressioni si fa con le emote | 3 |
| PA-R4 | **Una camera sola** per tutte le razze (J-8); se serve, si ritocca per tutti | 4 |
| PA-R5 | I socket degli oggetti portati hanno il **nome della funzione** (`socket_schiena`, `socket_arma_riposo`, `socket_cappello_schiena`) e **il corpo decide dove sono**: nei Kappa e nei Tengu al fianco (KP-6) | 5 |
| PA-R6 | Una scarpa può **alzare il corpo** (`lift`, in unità): le geta dei Tengu alzano di 2 (TG-6) | 6 |
| PA-R7 | La creazione mostra **solo ciò che calza** alla razza: `vestiti.json` con `models` per corporatura e `races` facoltativo, `tinte.json` con `races` facoltativo; un aspetto che non calza diventa quello di partenza di quella razza | 1 |
| PA-R8 | **Il corpo viene dalla razza** (`visual`, `build` in `razze.json`); l'**anatomia fissa sta nel modello del corpo**, i moduli solo per l'equipaggiamento; **le parti scelte o che cambiano** stanno su ossa che si mostrano o si nascondono; i **tratti** entrano nell'aspetto (salvataggio 5, protocollo +1); il pelo segue la tinta dei capelli | tutti |
| PA-R9 | Le misure delle schede si leggono nelle **convenzioni del `.bbmodel`** (dietro +z, sinistro −x, `_l`/`_r`, `socket_*`), applicando le **differenze** a `base.bbmodel` (tabella di §9, punto 4) | tutti |
| PA-R10 | **Niente scala** nelle animazioni, nemmeno nelle espressioni: la coda gonfia e le guance gonfie si dicono con la posa; la pancia del Tanuki sta ferma; le code dei Kitsunebito su cinque ossa | 3 |

Approvate, le registro in `docs/ARCHITETTURA.md` (§7.4, §8.1, §10, A-44 e seguenti) con una card mia.

## 11. Le card che ne seguono

| # | Card | Area | Chi | Dipende da |
|---|---|---|---|---|
| C0 | Recepire PA-R1 … PA-R10 in ARCHITETTURA (§7.4, §8.1, registro) e in STILE-VOXEL §10.4 | documenti | architetto | l'approvazione |
| C1 | **Il corpo dalla razza**: `visual` e `build` in `RaceDef`; giocatore, pedine, anteprima, `ScenePreparation` e test col corpo della razza; `Wardrobe` prepara ogni corpo | Core, Gameplay, UI | developer | C0 |
| C2 | **I manichini delle taglie**: `base_alta.bbmodel` e `base_bassa.bbmodel` con J-1 e TN-1 (tabella di §9); i socket di funzione (`socket_schiena`, `socket_arma_riposo`, `socket_cappello_schiena`) nei tre manichini; foglio delle animazioni comuni sulle tre taglie, con la misura dei piedi sollevati | modelli | voxel artist | C0 |
| C3 | **I vestiti per corporatura nello script**: `genera_vestiti.py` legge i cubi del manichino; scrive `media`, `alta`, `bassa`; `foglio_vestiti.py --controlla` e i test dei gusci per ogni corporatura | strumenti, modelli | developer | C2, C4 |
| C4 | **L'aspetto secondo la razza**: `models` e `races` in `vestiti.json`, `races` in `tinte.json`, partenza e `OrStarting` per razza, scelte filtrate alla creazione, cambio di razza | Core, UI, dati | developer | C1 |
| C5 | **Le parti che si mostrano e i tratti di razza**: ossa scalate a zero dai dati (tratto, crescita, copricapo, vita); tratti in `CharacterAppearance`, salvataggio 5 con migrazione, `protocolVersion` +1; tinta del pelo dai capelli | Core, Gameplay, Save, Net | developer | C1, C4 |
| C6 | **Le animazioni della razza sopra le comuni**: fusione per nome, osso per osso, controllo della durata; ossa in più con limite 90°; un modello di prova con una coda; code e ali che sfumano col corpo | Core, Gameplay | developer | C1 |
| C7 | **I busti speciali**: vestiti `_kijin` e `_tanuki` nello script, le voci riservate (criniera, frangia, vestiti di base delle razze), le esclusioni di Kappa e Tengu | strumenti, modelli, dati | developer con voxel artist | C3, i corpi di Kijin e Tanuki |
| C8 | **Le scarpe che alzano**: `lift` nei vestiti, suole abbassate in `Soles`, test; le geta dei Tengu | Core, dati | developer | C4; prima del corpo dei Tengu |
| — | **I corpi delle razze** (una card per razza: modello con anatomia, ossa in più, animazioni coi nomi delle comuni, socket di funzione) | modelli | voxel artist | C2; si vedono in gioco con C1, C5, C6 |
| C9 *(dopo)* | **Lo strato delle espressioni** | Core, Gameplay | developer | C6 e il disegno delle emote (game designer) |
| C10 *(dopo)* | **Copricapi**: le quattro cime nello script e le parti «sotto» nascoste | strumenti, Core | developer con voxel artist | C5 e la card che porta gli oggetti da testa |
| C11 *(se serve)* | **Il corpo si posa anche verso il basso** da accovacciati e scivolando | Core | developer | la misura di C2 |

Ordine consigliato: C0, poi **C1 e C2 insieme** (non si toccano), poi C4, poi C3, C5 e C6 in parallelo; C7 e C8
quando ci sono i corpi delle razze. In tutto **9 card** (C0-C8) e **3 più avanti** (C9-C11), oltre alle card dei corpi
delle razze, che le schede prevedevano già.
