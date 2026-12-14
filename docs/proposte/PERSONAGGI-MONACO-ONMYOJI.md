# Scheda — Monaco e Onmyoji

> **Sottoclassi:** le sottoclassi di questa scheda sono sviluppate in `PERSONAGGI-SOTTOCLASSI-MONACO-ONMYOJI.md`, che corregge alcune righe di qui col motivo in §0. Le correzioni valgono (SI-8 di `PERSONAGGI-SOTTOCLASSI-INSIEME.md`).

> **Corretta il 13/12/2026 da `PERSONAGGI-CLASSI-INSIEME.md`** (CI-1 … CI-8, approvate): la forma ad area si chiama `circle`; il socket della lama corta è `socket_fodero`; ogni forma dice su chi agisce (`affects`); il **colore della fascia è della classe** e il simbolo resta della sottoclasse, quindi i colori delle fasce qui sotto valgono come simbolo e tinta di riferimento, non come colore della fascia. Dove questa scheda e la nota non vanno d'accordo, vale la nota.
>
> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»). Scheda doppia di due classi del catalogo
> `docs/proposte/PERSONAGGI.md` (§4): il **Monaco** (`monk`, D/T, pugni fasciati e bastone) e l'**Onmyoji**
> (`onmyoji`, D/C, ventaglio o bacchetta e sigilli). Segue il modello di `PERSONAGGI-GUERRIERO-ARCIERE.md`
> (approvata il 13/12/2026) e le sue regole comuni **CL-1 … CL-6**, che qui non riscrivo. Dà al Game designer la
> **fantasia, la sagoma e una proposta di abilità**; i **numeri** (danni, ricariche, livelli di sblocco) restano
> suoi. Gli ID `monk`, `onmyoji` e quelli delle armi e delle abilità sono **proposti**. Coordinate nelle convenzioni
> del `.bbmodel` (PA-R9). Le decisioni sono numerate **MO-1 … MO-9** (Monaco) e **ON-1 … ON-10** (Onmyoji), in §7.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le classi | solo `warrior` e `archer`; Monaco e Onmyoji non ci sono | `classi.json` |
| L'attacco base | `basic_strike`: arco davanti di 1,8 m e 100°, ricarica 0,5 s, un effetto `damage` | `abilita.json` |
| A mani nude | si colpisce lo stesso: il colpo mostra il **pugno destro** (`jab_right`) e il danno è quello del combattente senza arma | `CombatCheck`, `InventoryScreenCheck` |
| Gli effetti registrati | **`damage`** (con `scale`), **`heal`**, **`modifier`** (una statistica per N secondi) | `Effects/` |
| Le forme del bersaglio | **`self`** e **`melee_arc`**; **`projectile`** arriva con SNZ-20 | `TargetShape.cs` |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la **velocità** diventa una statistica con SNZ-115 | `StatId.cs` |
| Le armi | `iron_sword` e `short_bow`; nessun bastone e nessun ventaglio | `oggetti.json` |
| Le animazioni comuni | `idle`, `walk`, `walk_left`, `walk_right`, `run`, `attack`, `guard`, `jab_left`, `jab_right`, `crouch_idle`, `crouch_walk`, `slide`, `death` | `base_animazioni.bbmodel` |
| Movimento in arrivo | **dash e schivata** (SNZ-113, in sviluppo), **salto** (SNZ-118) | card |
| Non esistono | elementi e tipi di danno, aree a terra, alleati evocati, stati come lo stordimento, il mana | — |

Quindi: le **quattro abilità di base** delle due classi (§2.4, §3.4) si fanno con gli effetti di oggi; due
aspettano solo la forma `projectile` (SNZ-20) e hanno una versione provvisoria. I **cinque elementi**
dell'Elementalista non chiedono tipi di danno: ogni elemento è un **effetto che c'è già**, con un colore e una
forma sua (§3.7). Lo **shikigami** chiede invece un sistema nuovo, l'alleato che combatte, lo stesso del Cacciatore.

## 1. Regole comuni

Valgono **CL-1 … CL-6** di `PERSONAGGI-GUERRIERO-ARCIERE.md` §1: guardia e corsa di classe, famiglie d'armi,
socket `socket_mano_arma` / `socket_mano_secondaria` / `socket_fianco`, sanzen provato sul manichino, fascia al
braccio sinistro, velocità per razza e classe. Questa scheda aggiunge **una regola sola**, che viene dal Monaco ma
vale per tutte le classi (MO-3):

**Le abilità di una classe non chiedono l'arma.** Morendo si perde l'arma (RF-80): chi rinasce deve poter usare
i suoi tasti anche a mani vuote, solo con meno danno. L'arma cambia l'**aspetto** del colpo e il **danno** (la
statistica `damage`), non quali abilità si hanno.

## 2. Monaco

### 2.1 Chi è

**Chi non ha bisogno di niente.** Il Monaco viene dal tempio di pietra sopra la città: è uno dei custodi che
scendono a valle quando le campane suonano l'allarme. Ha fatto voto di portare poco: un bastone, le bende alle
mani, la ciotola. Combatte **vicino**, colpisce in fretta e **resiste** respirando.

- **Ruolo**: D/T. Fa danno in mischia come un D, e regge meglio di un Arciere, ma meno di un Guerriero.
- **Il maestro**: **Sekishū**, un vecchio Iwabito, custode del tempio di pietra. Siede immobile sotto la campana
  del tempio; insegna il sanzen del Monaco (§2.6). Gli Iwabito «stanno bene col Monaco» nella loro scheda.

### 2.2 La sagoma

**Dritto e raccolto, con una linea accanto.** Il Monaco sta frontale, il busto eretto; la **mano sinistra aperta**
davanti al petto, il palmo di taglio come in preghiera, la **destra chiusa** al fianco o sul bastone. Il bastone a
terra, **verticale**, fa una seconda linea accanto al corpo, alta fino alla bocca.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | il **bastone sulla schiena** in diagonale (`socket_arma_riposo`), lungo: sporge sopra la spalla destra e sotto il fianco sinistro; le **mani bianche** delle bende ai lati |
| In guardia, armato | due verticali: il corpo e il bastone accanto; il palmo sinistro davanti al petto |
| In guardia, disarmato | il palmo sinistro davanti al petto e il pugno destro al fianco: si capisce **Monaco** anche senza bastone (CL-1) |
| Accanto a un Guerriero | il Guerriero è largo e basso, il Monaco è **stretto e alto di busto** |
| Accanto a un Arciere | l'Arciere è di tre quarti, il Monaco è **di fronte** |

### 2.3 Le bende e il bastone

**Le bende delle mani: `mod_mani_fasciate` (nuovo).** Sono il segno della classe, come la fascia del sanzen
(CL-5): **non sono equipaggiamento**, si mettono quando si sceglie la classe e **non si perdono morendo** (MO-2).
Così il Monaco disarmato ha ancora le sue mani bianche, e la sua arma più vera, il corpo, resta riconoscibile.

- **Dove**: sul **polso** (il blocco 4 × 2 × 4 in fondo all'avambraccio) e sulla **mano** (4 × 3 × 4). Due giri di
  benda sul polso e due sulla mano, alti 1, distanti 1, che sporgono di 1 (STILE-VOXEL §5); le **nocche** coperte
  da un giro pieno. L'avambraccio resta libero.
- **Perché lì**: le bruciature del **Fabbro** stanno sugli avambracci e le dita macchiate dell'**Alchimista** in
  punta (PERSONAGGI §5.1): restano visibili. Il **pollice fasciato** del Falegname si confonde con le bende: lì vince
  la benda del Monaco, ed è giusto, perché il segno è lo stesso.
- **Due pezzi**: uno sul socket `avambraccio` (il giro del polso), uno sulla mano. La mano oggi non ha un socket:
  propongo **`mano`**, al pivot di `hand_*`, con la stessa regola degli altri socket del corpo (il guscio si scrive
  nello spazio dell'osso). La conferma l'architetto.
- **Tavolozza**: i toni chiari di `cloth_linen`, #ebdcc1 · #ddcbad, due voxel su tre il primo.

**Il bastone di quercia: `arma_bastone` (nuovo), per un'arma nuova `oak_staff`** (famiglia `staff`, CL-2). È il
*bō*, il bastone lungo dei templi: niente lama, niente ferro tagliente.

- **Misure**: lungo **29** voxel (≈ 1,81 m), sezione **1 × 1**. Ai due capi un **puntale** di 1 voxel; al centro
  una **fasciatura** di 4 voxel.
- **Pivot** al **centro** del bastone, sul `socket_mano_arma`: il bastone si tiene a metà e gira attorno alla mano.
  In guardia è verticale, con un capo a terra.
- **Tavolozza**: legno nei bruni del riferimento, #765240 · #674743; puntali `scuro` #473e4a; fasciatura nel
  **colore primario dei vestiti**, come la spada del Guerriero.
- **Una mano sola sul modello**: il bastone è figlio della mano destra. Nei colpi la sinistra **va vicino** al
  bastone, ma non lo tiene: niente secondo aggancio.

### 2.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base (`monk_strike`) | un colpo **rapido e corto** davanti: ricarica più breve del `basic_strike`, portata un po' più corta | `melee_arc` + `damage` | a mani nude **`jab_left` e `jab_right` alternati** (ci sono); col bastone **`attack_staff`**: una botta dall'alto in diagonale, il bastone ruota attorno alla mano di 120° |
| **Colpo del palmo** (`palm_strike`) | un colpo **stretto e pesante**: arco di circa 40°, danno molto più alto del base, ricarica media. Un nemico solo, ma forte | `melee_arc` stretto + `damage` con `scale` alto | `palm_strike`: il busto (`torso`) ruota indietro di 30° in y, poi avanti di 20°; il braccio sinistro esce dritto (`upper_arm_l` −90° in x), la mano aperta di taglio; la destra torna al fianco |
| **Respiro del tempio** (`temple_breath`) | per qualche secondo il Monaco **si cura un poco** e **subisce meno** | `self` + `heal` + `modifier` su `damage_reduction` | `temple_breath`: i due palmi si uniscono davanti al petto (le braccia `−60°` in x, aperte verso dentro), la testa scende di 10°; un cerchio di polvere chiara ai piedi (le particelle di SNZ-113) |

- **Il Colpo del palmo al livello 1**: dice subito che il Monaco colpisce con il **corpo**. Il Respiro più avanti.
- **Tutte e tre funzionano a mani nude** (MO-3): il bastone cambia solo l'aspetto dell'attacco base e il danno.
- **Il Respiro è ciò che fa il T**: cura **e** riduzione insieme, ma più corti e più deboli di Tenere la linea.
  Il Monaco regge perché **torna in piedi**, non perché è un muro.
- **Modificatori della classe** (direzione): `max_health` fra Arciere e Guerriero; un **piccolo `damage` di classe**,
  che vale anche senza arma: il Monaco perde meno degli altri quando muore e perde il bastone (MO-4). Velocità
  (CL-6): **un po' più veloce** della media.
- **Nessun effetto nuovo** per le tre abilità. Serve una cosa piccola: scegliere l'**animazione del colpo secondo
  l'arma** (a mani nude i pugni, col bastone `attack_staff`); a mani nude il gioco lo fa già (`jab_right`).

### 2.5 Pose ed espressioni

Le animazioni di classe toccano solo `torso`, braccia e mani (CL-1); le gambe sono le comuni.

- `idle_monk`: palmo sinistro davanti al petto (`upper_arm_l` −40° in x e 20° verso dentro in z, `forearm_l`
  −70° in x, la mano di taglio); destra bassa che tiene il bastone verticale, o chiusa a pugno al fianco se non
  c'è. Ogni tanto **chiude gli occhi** e il busto si alza di un soffio (rotazione di 3° del `torso` in x, avanti e
  indietro: niente scala, PA-R10).
- `run_monk`: busto un po' in avanti (10°), le **due braccia indietro** lungo i fianchi; il bastone tenuto
  orizzontale dietro la schiena con la destra.
- `attack_staff`, `palm_strike`, `temple_breath`: in §2.4.
- **Espressioni**: nel Colpo del palmo la **bocca aperta** del grido (*kiai*, `mod_bocca_ghigno` o la bocca
  della razza aperta); nel Respiro **occhi chiusi** e bocca chiusa; a riposo uno sguardo calmo, le sopracciglia
  basse. Le espressioni si animano con le emote (PA-R3, C9).
- **Morendo** il Monaco usa `death` come tutti; il bastone resta col corpo (RF-80), le **bende restano a lui**.

### 2.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Pugno di Ferro** | il corpo a corpo **duro**: niente bastone, i **pugni di ferro**; chi lo colpisce si fa male | *Corpo di ferro* (`iron_body`) — per qualche secondo subisce molto meno, e chi lo colpisce in mischia **riceve una parte del colpo** | fascia **ocra bronzo** (`cloth_ochre` scuro, #aa8737 · #8e6f2c) col **pugno chiuso** in `k` #3d303c | la famiglia d'armi `fist`, con il *tekko* (`arma_tekko`, un anello di ferro 4 × 1 × 2 sulle nocche, sul socket `mano`); il **danno restituito** (nuovo). Provvisorio: `self` + `modifier` su `damage_reduction` più forte del Respiro |
| **Via del Vento** | **schivare** e colpire subito dopo: il Monaco che non c'è dove lo cerchi | *Passo del vento* (`wind_step`) — uno scatto **di lato**, e per qualche secondo i colpi fanno di più | fascia **grigio nuvola** (`hair_grey` medio, #b9b3ac · #aa9e90) con la **spirale del vento** in `scuro` #473e4a | lo scatto di SNZ-113 come effetto (`dash`, lo stesso del Passo indietro dell'Arciere) + `self` + `modifier` su `damage`; se la schivata di SNZ-113 **non rende intoccabili** per un attimo, serve; più velocità di classe (CL-6) |

Il Pugno di Ferro **lascia il bastone** per i pugni: è la strada di chi ha scoperto che l'arma vera è il corpo. La
Via del Vento lo tiene: il bastone serve a girare attorno ai nemici. Nel dojo di Sekishū le due si provano sul
manichino (CL-4); il maestro sta fermo, e non lo si tocca mai.

## 3. Onmyoji

### 3.1 Chi è

**Chi legge il cielo.** L'Onmyoji è il calcolatore dei giorni: dice ai contadini quando seminare e ai mercanti
quando partire. Ma sa anche **scrivere sigilli** che bruciano, e chiamare gli spiriti di carta. Non sta in prima
fila: **piega** il combattimento, rallenta e indebolisce, e intanto colpisce da lontano.

- **Ruolo**: D/C. Danno da lontano coi sigilli, e controllo: i nemici che tocca **fanno meno male** o vanno più
  piano.
- **La maestra**: **Tsukiyo**, una Kitsunebito che vive nel **padiglione delle stelle** della città, fra mappe del
  cielo e calendari. Insegna il sanzen dell'Onmyoji (§3.6) di notte, alla luce della luna. I Kitsunebito «stanno
  bene con l'Onmyoji» nella loro scheda.

### 3.2 La sagoma

**Dritto, il mento alto, un mezzo disco accanto al viso.** L'Onmyoji tiene il **ventaglio aperto** nella destra,
alzato fino alla guancia; la **sinistra** davanti al petto con **due dita tese** verso l'alto (il segno della «spada
delle dita», con cui si scrivono i sigilli nell'aria).

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | il **ventaglio chiuso** alla cintura, sul fianco destro (`socket_fianco`), come un bastoncino corto; niente sulla schiena |
| In guardia, armato | il mezzo disco chiaro del ventaglio accanto alla testa; le due dita alzate dell'altra mano |
| In guardia, disarmato | il **mento alto** e le **due dita** davanti al petto, la destra aperta: si capisce **Onmyoji** anche senza ventaglio (CL-1) |
| Accanto a un Arciere | tutti e due a distanza; l'Arciere è di tre quarti con la linea verticale dell'arco, l'Onmyoji è **di fronte** con la forma **tonda** del ventaglio in alto |
| Accanto a un Tengu | il ventaglio di piume del Tengu è **appeso alla cintura** e resta lì; quello dell'Onmyoji è **di carta**, a costole, e sta **in mano** (vedi TG-5) |

### 3.3 Il ventaglio di carta: `arma_ventaglio` (nuovo)

Per un'arma nuova `paper_fan`, famiglia **`fan`** (CL-2). La **bacchetta** del catalogo diventa una seconda famiglia,
**`wand`**, che la classe usa, ma che arriva più avanti (§3.6). Il ventaglio è un *sensu* pieghevole: costole di
legno e carta.

- **Aperto** (in mano): un mezzo disco a gradini, largo **15**, alto **8**, spesso **1** voxel; la carta occupa le
  righe 3-8 dal perno, sotto ci sono solo le **costole**. Tre costole scure: i due bordi e il centro.
- **Chiuso** (a riposo): un bastoncino di **1 × 8 × 2**.
- **Una parte per stato**: il modello ha la parte **aperta** e la parte **chiusa**, ognuna su un osso suo che si
  mostra o si nasconde (PA-R8, la stessa cosa delle parti scelte del corpo). Impugnato si vede aperto, a riposo
  chiuso. **Niente scala** per aprirlo (PA-R10): si scambia, con un colpo di polso a coprire il cambio.
- **Pivot** sul **perno** (il punto in basso dove le costole si uniscono), sul `socket_mano_arma`; il ventaglio
  cresce lungo −y del pugno, come la lama della spada.
- **Il segno sulla carta**: una **stella a cinque punte** di 5 × 5, in `k` #3d303c, al centro del mezzo disco. È
  il segno dell'Onmyoji, e torna nei sigilli e negli elementi.
- **Tavolozza**: carta `cloth_linen` chiaro, #ebdcc1 · #ddcbad; costole e bastoncino chiuso nei bruni scuri
  #5b3e40 · #462e31 (i toni del cuoio); il perno in `scuro` #473e4a.

**Il sigillo di carta** (il proiettile, `seal_paper`): una striscia di **1 × 4 × 1**, in `cloth_linen`, con una
riga di 1 in `cloth_red` #a33b48 in cima (il segno scritto). Nel tiro esce **dalla manica sinistra**, fra le due
dita: non viene dal ventaglio, e quindi c'è anche a mani nude (MO-3). Vola dritto, girando su sé stesso, e quando
colpisce **brucia**: tre cubetti arancio `O` #e39a45 (emissivo) che salgono e spariscono.

**I sigilli dell'Onmyoji non sono le ofuda della Miko**: i suoi si **lanciano e bruciano** colpendo; quelli della
Sigillatrice si **attaccano** e tengono. La forma aiuta: striscia corta e bianca con la riga rossa per l'Onmyoji;
la scheda della Miko sceglierà la sua.

### 3.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base (`seal_throw`) | **un sigillo** verso il mirino, che si ferma sui muri | `projectile` (SNZ-20) + `damage`. **Provvisorio**, finché SNZ-20 non c'è: il `basic_strike` di oggi, col ventaglio | `cast_seal`: le due dita della sinistra tirano un colpo secco in avanti (`upper_arm_l` da −30° a −90° in x, rapido); il ventaglio resta alto |
| **Ventata** (`fan_gust`) | un colpo di ventaglio **largo**, davanti, a qualche metro: poco danno, ma i nemici colpiti **fanno meno male** per qualche secondo | `melee_arc` largo (circa 120°, più lungo del base) + `damage` basso + `modifier` su **`damage`, in negativo**, sui nemici colpiti. Con SNZ-115 il `modifier` può passare alla **velocità** (rallentare): si cambia nei dati | `fan_gust`: il ventaglio parte dalla spalla sinistra e spazza a destra in orizzontale, il `torso` ruota di 40° in y; una scia di cubetti `cloth_linen` |
| **Sigillo che scoppia** (`seal_burst`) | un sigillo grande, lento a ricaricare, che fa **molto danno** al primo nemico colpito | `projectile` + `damage` con `scale` alto. **Aspetta SNZ-20**: prima, nessuna seconda abilità | `seal_burst`: le due mani si uniscono davanti al viso (il ventaglio chiuso fra le dita, si scambia la parte), poi la sinistra spinge avanti; il sigillo è il `seal_paper` con tre righe rosse |

- **La Ventata al livello 1**: si fa coi dati di oggi, è il C della classe, e la distanza la dà il ventaglio.
- **Il modificatore sul nemico** è quello della Freccia che azzoppa (GA-7): un `modifier` che vale per chi è
  colpito. Se oggi il `modifier` si applica solo a chi usa l'abilità, è la stessa cosa che serve all'Arciere.
- **Modificatori della classe** (direzione): `max_health` basso, come l'Arciere; `damage` uguale. Velocità (CL-6):
  nella media.
- **Senza ventaglio** l'Onmyoji tira sigilli e fa la Ventata col **palmo aperto** (la stessa animazione, la mano
  vuota): meno danno, stesse abilità (MO-3).

### 3.5 Pose ed espressioni

- `idle_onmyoji`: ventaglio aperto alla guancia destra (`upper_arm_r` −20° in x, `forearm_r` −110° in x),
  sinistra con le due dita alzate davanti al petto. Ogni tanto **chiude e riapre il ventaglio** (lo scambio delle
  due parti) e guarda in alto, verso il cielo.
- `run_onmyoji`: busto dritto, la destra stretta al petto col ventaglio **chiuso** (si mostra la parte chiusa), la
  sinistra che oscilla.
- `cast_seal`, `fan_gust`, `seal_burst`: in §3.4.
- **Espressioni**: dietro il ventaglio un **mezzo sorriso** (la bocca della razza, gli angoli in su); nel Sigillo
  che scoppia gli **occhi stretti**; nella Ventata gli **occhi aperti** e la bocca chiusa.

### 3.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Elementalista** | i **cinque elementi**, uno dopo l'altro, nel ciclo che si genera: legno, fuoco, terra, metallo, acqua | *Ruota dei cinque* (`five_phases`) — ogni uso lancia **l'elemento che segue**, ognuno col suo effetto (§3.7); il prossimo si vede sulla mano | fascia **nero d'inchiostro** (`scuro` #473e4a · `k` #3d303c) con **cinque punti** 1 × 1 nei colori degli elementi | un'**abilità che cambia a ogni uso** (una sequenza nei dati); niente tipi di danno: ogni elemento è un effetto che c'è. Provvisorio: **due** abilità separate, *Fuoco* e *Acqua* |
| **Evocatore di shikigami** | gli **spiriti di carta**: una figura di carta che combatte accanto | *Shikigami di carta* (`paper_shikigami`) — una figura di carta vola accanto per qualche tempo e colpisce **il nemico che colpisci tu**, poi brucia; usa la **bacchetta** (`wand`) | fascia **lavanda del crepuscolo** (#978ea1, dal riferimento, con lo scuro `scuro` #473e4a) con la **figurina di carta** in `cloth_linen` | un **alleato** che combatte (lo stesso del Cacciatore, dei Karakuri e del Signore delle Ossa); la famiglia `wand` e la bacchetta (§3.8) |

### 3.7 I cinque elementi, leggibili in voxel

Ogni elemento ha **una forma**, **un colore** e **un effetto che c'è già**. Le forme sono particelle a cubetti
(quelle di SNZ-113), che **appaiono e spariscono**, senza crescere né rimpicciolire. Il **prossimo elemento** della
Ruota gira come un cubetto del suo colore attorno alla mano sinistra.

| Elemento | Forma | Colore | Effetto | Con che cosa si fa |
|---|---|---|---|---|
| **Legno** | tre **punte** verticali che salgono da terra, 1 × 3 l'una, con una foglia 1 × 2 | verde `cloth_green` #678550, il verde `G` #9ac563 emissivo in cima | si **cura** un poco | `self` + `heal` |
| **Fuoco** | una **fiamma a gradini** (3 × 1, 2 × 1, 1 × 1 uno sopra l'altro) che vola davanti | arancio `O` #e39a45 emissivo, il cuore rosso `cloth_red` #a33b48 | **danno** davanti | `melee_arc` (poi `projectile`) + `damage` con `scale` |
| **Terra** | **lastre** squadrate 3 × 1 × 3 che salgono attorno ai piedi | ocra del riferimento #ce925d, il bruno #765240 di lato | **subisce meno** | `self` + `modifier` su `damage_reduction` |
| **Metallo** | **schegge** 1 × 1 × 3 a raggiera attorno alla mano | grigio chiaro `hair_grey` #d6d0c6 · #b9b3ac | **colpisce di più** per qualche secondo | `self` + `modifier` su `damage` |
| **Acqua** | **gocce** 1 × 2 × 1 che cadono ad arco davanti | l'azzurro dell'acqua dei Kappa, #9fd3dc · #86c2cc, emissivo debole | i nemici **fanno meno male** (poi: vanno più piano, SNZ-115) | `melee_arc` + `modifier` su `damage` (poi velocità) |

- Gli elementi **non si combattono fra loro** e i nemici **non ne sono deboli**: niente tipi di danno. È una
  rotazione di cinque effetti, e il gioco sta nel sapere **che cosa arriva dopo**.
- **I colori sono quelli della tavolozza**: l'unico che non è nel `tinte.json` di oggi è l'azzurro dell'acqua, che
  la scheda dei Kappa ha già proposto come colore nuovo. **[da decidere: la persona]** se l'acqua usa quello, o il
  blu dei vestiti `cloth_blue` #567b84 (meno leggibile, ma c'è già).

### 3.8 Lo shikigami di carta e la bacchetta

**Lo shikigami: `shiki_katashiro` (nuovo).** Una **figurina di carta** a forma di persona, piatta, che vola. È la
forma più semplice e più leggibile: si capisce che è **carta**, e che è **finta**.

- **Misure**: larga **7**, alta **9**, spessa **1**. Testa 3 × 3; corpo a trapezio, 5 in alto e 3 in basso, alto
  5; braccia 1 × 3 tese di lato; niente gambe: il corpo finisce a punta, alto 1.
- **Il viso**: due occhi 1 × 1 in `k` #3d303c; niente bocca.
- **Sul petto**: la stella dell'Onmyoji di 3 × 3 in `cloth_red` #a33b48.
- **Tavolozza**: `cloth_linen` #ebdcc1 · #ddcbad; il bordo di un tono più scuro, #cdb99a.
- **Un osso solo**, `body`, col pivot al centro: lo shikigami è una **parte rigida**. Vola a 20 voxel da terra,
  accanto alla spalla dell'Onmyoji.
- **Animazioni**: `idle` — sale e scende di 1 voxel e oscilla di 10° in z; `attack` — si piega di 60° in avanti
  in x e **scatta** verso il nemico (lo spostamento lo fa il gioco), poi torna; `death` — brucia: si inclina di 90°,
  e tre cubetti arancio `O` salgono dove c'era. Nessuna espressione: è carta.
- Con i livelli, più avanti, altre forme di carta (un **uccello di carta** per colpire da lontano): ognuna avrà la
  sua scheda, con la card che la porta. Questa è la forma base.

**La bacchetta: `arma_bacchetta` (nuovo), famiglia `wand`.** La bacchetta di legno dell'Evocatore, con cui si
scrivono i sigilli che chiamano gli spiriti: lunga **10** voxel, sezione 1 × 1, con un'**impugnatura** di 3
fasciata nel colore primario dei vestiti e in punta un **sigillo** 1 × 2 × 1 di carta appeso. Pivot sull'impugnatura,
sul `socket_mano_arma`; a riposo sul `socket_fianco`, come il ventaglio chiuso. Legno nei bruni #765240 · #674743.

## 4. Che cosa serve, in pratica

**Per far entrare le due classi:**

1. **Game designer**: le voci `monk` e `onmyoji` in `classi.json`; i numeri delle sei abilità e dei modificatori
   di classe; le armi `oak_staff` (famiglia `staff`) e `paper_fan` (famiglia `fan`) con le loro etichette (CL-2).
2. **Voxel artist**: `mod_mani_fasciate`, `arma_bastone`, `arma_ventaglio` (parte aperta e parte chiusa),
   `seal_paper`; le animazioni `idle_monk`, `run_monk`, `attack_staff`, `palm_strike`, `temple_breath`,
   `idle_onmyoji`, `run_onmyoji`, `cast_seal`, `fan_gust`, `seal_burst`.
3. **Architetto**: il socket **`mano`** sul pivot di `hand_*` (MO-2); come l'arma mostra una parte o l'altra
   secondo lo stato, impugnata o a riposo (ON-3); come il **segno della classe** (le bende) entra nell'aspetto senza
   essere equipaggiamento.
4. **Developer Godot**: l'**animazione del colpo secondo l'arma** (MO-5); il `modifier` che vale **per il
   nemico colpito** (ON-5), se oggi non c'è; la forma `projectile` come già in SNZ-20.

**Dopo la MVP**: i dojo dei due maestri col manichino (CL-4), le quattro fasce (CL-5), e i sistemi delle
sottoclassi: il **danno restituito** (Pugno di Ferro), lo **scatto come effetto** (Via del Vento, con l'Arciere),
l'**abilità a sequenza** (Elementalista), l'**alleato che combatte** (Evocatore, col Cacciatore).

## 5. Dipendenze

| Che cosa | Aspetta |
|---|---|
| Attacco base e Sigillo che scoppia dell'Onmyoji | SNZ-20 (`projectile`); fino ad allora il `basic_strike` e nessuna seconda abilità |
| Ventata che rallenta | SNZ-115 (velocità come statistica); fino ad allora indebolisce |
| Velocità di Monaco e Onmyoji | SNZ-115 |
| Particelle del Respiro e degli elementi | le particelle di SNZ-113 |
| Passo del vento (Via del Vento) | SNZ-113 (dash), e l'effetto `dash` dell'Arciere |
| Le espressioni | C9, lo strato delle espressioni con le emote |
| Le bende che non si perdono | C5 (le parti che si mostrano e i tratti nell'aspetto) |
| Prova delle sottoclassi | SNZ-133 (manichino) e SNZ-52 (sottoclassi) |
| Shikigami | un sistema nuovo: l'alleato che combatte (nessuna card ancora) |
| Ruota dei cinque | un sistema nuovo: l'abilità a sequenza (nessuna card ancora) |
| Corpo di ferro | un sistema nuovo: il danno restituito (nessuna card ancora) |

## 6. Che cosa non cambia

Le classi della MVP e le loro decisioni (GA-1 … GA-8), l'inventario a due posti, le animazioni comuni, `jab_left`
e `jab_right` come sono. Le abilità sono **dati** (E-1): nessun codice dipende dai loro nomi. Il ventaglio di piume
dei Tengu (TG-5) resta loro e resta alla cintura.

## 7. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **MO-1** | **Monaco**: custode del tempio di pietra, D/T, dritto e raccolto, palmo sinistro davanti al petto, bastone verticale accanto; maestro **Sekishū** (Iwabito) |
| **MO-2** | Le **bende delle mani** (`mod_mani_fasciate`, polso e mano, `cloth_linen`) sono il **segno della classe**: non sono equipaggiamento e **non si perdono morendo**; socket nuovo **`mano`** al pivot di `hand_*` |
| **MO-3** | Regola per tutte le classi: **le abilità non chiedono l'arma**; l'arma cambia l'aspetto del colpo e il danno |
| **MO-4** | Il Monaco ha un piccolo **`damage` di classe** che vale anche a mani nude: perde meno degli altri quando muore e perde il bastone |
| **MO-5** | Attacco base **rapido e corto**: a mani nude `jab_left` e `jab_right` alternati, col bastone `attack_staff`; l'animazione si sceglie secondo l'arma |
| **MO-6** | Il bastone `oak_staff` (famiglia `staff`) è un *bō* di **29** voxel, sezione 1 × 1, tenuto **al centro**, puntali scuri e fasciatura nel colore dei vestiti |
| **MO-7** | Abilità: **Colpo del palmo** (stretto e pesante, livello 1) e **Respiro del tempio** (`heal` + `damage_reduction`); nessun effetto nuovo |
| **MO-8** | **Pugno di Ferro**: lascia il bastone per il *tekko* (famiglia `fist`), *Corpo di ferro* col danno restituito; fascia **ocra bronzo** (#aa8737 · #8e6f2c) col pugno |
| **MO-9** | **Via del Vento**: *Passo del vento*, scatto di lato e poi colpi più forti; fascia **grigio nuvola** (#b9b3ac · #aa9e90) con la spirale |
| **ON-1** | **Onmyoji**: calcolatore dei giorni e scrittore di sigilli, D/C, dritto e a mento alto, ventaglio alla guancia, **due dita** alzate; maestra **Tsukiyo** (Kitsunebito) |
| **ON-2** | Arma della classe il **ventaglio di carta** `paper_fan` (famiglia `fan`), 15 × 8 × 1 aperto, con la **stella a cinque punte**; la **bacchetta** (`wand`) arriva con l'Evocatore |
| **ON-3** | Il ventaglio ha una parte **aperta** (in mano) e una **chiusa** (a riposo al fianco), su ossa che si mostrano o si nascondono; niente scala |
| **ON-4** | Il **sigillo** è una striscia di carta 1 × 4 con la riga rossa, lanciata dalla manica sinistra: c'è anche senza ventaglio; brucia colpendo. È diverso dalle ofuda della Miko |
| **ON-5** | Abilità: **Ventata** (arco largo, i nemici colpiti fanno meno male, livello 1; poi rallenta con SNZ-115) e **Sigillo che scoppia** (proiettile pesante, dopo SNZ-20) |
| **ON-6** | **Elementalista**: la *Ruota dei cinque*, una rotazione legno → fuoco → terra → metallo → acqua, ogni elemento un **effetto che c'è** (cura, danno, difesa, forza, indebolire); **niente tipi di danno** |
| **ON-7** | I cinque elementi si leggono da **forma e colore** (§3.7): punte verdi, fiamma arancio a gradini, lastre ocra, schegge grigio chiaro, gocce azzurre; particelle che appaiono e spariscono |
| **ON-8** | **Evocatore**: lo shikigami è una **figurina di carta** (`shiki_katashiro`, 7 × 9 × 1, un osso) che colpisce il nemico che colpisci tu; usa l'**alleato** in comune col Cacciatore |
| **ON-9** | Fasce: **Elementalista nero d'inchiostro** (#473e4a · #3d303c) coi cinque punti colorati; **Evocatore lavanda del crepuscolo** (#978ea1) con la figurina |
| **ON-10** | L'acqua usa l'**azzurro dei Kappa** (#9fd3dc · #86c2cc), se la persona lo conferma; altrimenti `cloth_blue` |
