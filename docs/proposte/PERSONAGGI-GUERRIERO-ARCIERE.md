# Scheda — Guerriero e Arciere

> **Sottoclassi:** le sottoclassi di questa scheda sono sviluppate in `PERSONAGGI-SOTTOCLASSI-GUERRIERO-ARCIERE.md`, che corregge alcune righe di qui col motivo in §0. Le correzioni valgono (SI-8 di `PERSONAGGI-SOTTOCLASSI-INSIEME.md`).

> **Corretta il 13/12/2026 da `PERSONAGGI-CLASSI-INSIEME.md`** (CI-6, approvata): il **colore della fascia è della classe** (Guerriero rosso, Arciere verde bosco) e il simbolo resta della sottoclasse; i colori delle sottoclassi in §2.6, §3.6 e GA-8 non valgono più come colore della fascia. Valgono anche CI-2 (`affects`), CI-3 (abilità in due tempi: il Passo indietro è scatto + freccia) e CI-4 (le abilità non chiedono l'arma).
>
> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»: CL-1 … CL-6 e GA-1 … GA-8 di §7 sono decisioni). Prima scheda delle classi del catalogo
> `docs/proposte/PERSONAGGI.md` (§4). Guerriero e Arciere sono **le due classi della MVP** (`warrior` e `archer`
> in `gioco/dati/classi.json`, RF-11) e le loro card sono nello sprint attivo: **SNZ-19** (classe da mischia) e
> **SNZ-20** (classe a distanza), che aspettano «nome e abilità» dal Game designer. Questa scheda dà al Game
> designer la **fantasia, la sagoma e una proposta di abilità**; i **numeri** (danni, tempi di ricarica, livelli
> di sblocco) restano suoi e li conferma la persona provando. Fissa anche le **regole comuni a tutte le classi**
> (§1), che le altre nove schede seguiranno. Coordinate nelle convenzioni del `.bbmodel` (PA-R9). Le decisioni
> sono numerate **CL-1 … CL-6** (regole comuni) e **GA-1 … GA-8** (le due classi), in §7.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le due classi | solo `id`, `tags` (`melee` / `ranged`) e l'attacco base: tutte e due usano `basic_strike` | `classi.json` |
| L'attacco base | arco davanti di 1,8 m e 100°, ricarica 0,5 s, un effetto `damage` | `abilita.json` |
| Gli effetti registrati | **`damage`** (con `scale`, il moltiplicatore), **`heal`**, **`modifier`** (una statistica cambia per N secondi) | `Effects/` |
| Le forme del bersaglio | **`self`** e **`melee_arc`**; la forma **`projectile`** la porta SNZ-20 | `TargetShape.cs` |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la **velocità di corsa** diventa una statistica con SNZ-115 | `StatId.cs` |
| Le armi | `iron_sword` (6 di danno, `melee`), `short_bow` (5, `ranged`), nessun modello | `oggetti.json` |
| Le animazioni comuni | `idle`, `walk`, `walk_left`, `walk_right`, `run`, `attack`, `guard`, `jab_left`, `jab_right`, `crouch_idle`, `crouch_walk`, `slide`, `death` | `base_animazioni.bbmodel` |
| Movimento in arrivo | **dash e schivata** (SNZ-113, in sviluppo), **salto** (SNZ-118, in review) | card |
| Equipaggiamento | due posti: **arma** e **armatura**; nessun posto per lo scudo | RF-13 |

Quindi: con gli effetti che ci sono già si fanno **tre delle quattro abilità** proposte (§2.4, §3.4). La quarta
(il salto indietro dell'Arciere) **riusa lo scatto di SNZ-113** invece di scrivere un movimento nuovo.

## 1. Regole comuni a tutte le classi

**CL-1 — Una classe si riconosce anche a mani vuote.** Morendo si perde l'arma (RF-80), ed è l'arma a dire la
classe. Ogni classe ha la sua **posa di guardia** (`idle_<classe>`) e il suo modo di **portare le braccia correndo**
(`run_<classe>`). Sono animazioni **della classe**, che toccano solo `torso`, braccia e mani e si fondono sopra le
comuni come il riposo delle razze (PA-R3): le code e le ali restano della razza, le gambe restano comuni. Un
Guerriero appena rinato, disarmato, sta comunque a gambe larghe e spalle basse; un Arciere sta di tre quarti.

**CL-2 — Ogni classe ha una famiglia d'armi**, non solo «mischia» o «distanza». Le armi portano un'etichetta di
famiglia **in più** di `melee`/`ranged`, che restano: `sword` (spade a una mano), `bow` (archi), più avanti
`polearm`, `katana`, `bell`, `firearm` … La classe dice quali famiglie usa in `tags`. Così uno Spadaccino non
prende l'arco, e un Lanciere prende la naginata senza che la prenda ogni Guerriero.

**CL-3 — Due posti nuovi per le armi, coi nomi della funzione** (PA-R5): `socket_mano_arma` sulla mano destra e
`socket_mano_secondaria` sulla sinistra, al centro della presa. Posizione proposta: **(0, −2, 0)** rispetto al
pivot di `hand_*` (il polso), cioè in mezzo al blocco della mano; la conferma l'architetto. A riposo le armi vanno
su `socket_arma_riposo` (già deciso, sulla schiena) o sul nuovo **`socket_fianco`** (fodero, faretra).

**CL-4 — Il sanzen si prova sul manichino.** Al livello della sottoclasse il maestro ti porta nel suo dojo; lì
ogni sottoclasse si **prova per qualche minuto** sul manichino d'allenamento (SNZ-133), poi si sceglie per sempre
(C-1). Non serve un sistema nuovo: è un luogo con un manichino e le abilità prestate per la prova.

**CL-5 — Il segno della sottoclasse.** Dopo il sanzen il maestro dà una **fascia al braccio sinistro**
(`upper_arm_l`, socket `braccio` già esistente) col colore e il simbolo della sottoclasse. È parte del corpo come
il segno del job: **non si perde morendo** e si vede di spalle.

**CL-6 — Le razze toccano la velocità, non il danno.** La regola delle razze era «il passivo non tocca il
combattimento». Con SNZ-115 («la velocità della corsa varierà anche in base alla razza/classe», la persona) la
correggo così: **le razze continuano a non toccare danno e difese; la velocità sì, e la toccano anche le classi**, entro il minimo e il
massimo della card. La direzione per il Game designer: le razze **alte** un po' più veloci, le **basse** un po'
più lente (i Kappa più veloci in acqua, quando ci sarà); il Guerriero un po' più lento, l'Arciere un po' più
veloce. I valori sono suoi.

## 2. Guerriero

### 2.1 Chi è

**Chi sta davanti.** Nelle vallate di Sanzen il Guerriero è chi tiene la porta del villaggio quando escono i
goblin: non un samurai di corte, ma una **guardia di frontiera**, con l'armatura rattoppata e la spada che ha
già cambiato tre impugnature. Fa da muro per il gruppo e restituisce i colpi.

- **Ruolo**: T/D. Nella MVP è l'unica classe che regge: deve **tenere** (difese) e **farsi valere** (danno ad area).
- **Il maestro**: **Kanetsugu**, un vecchio Kijin di guardia alla porta della città; insegna il sanzen del
  Guerriero (§2.6).

### 2.2 La sagoma

**Largo e basso.** Gambe aperte, spalle avanti, spada **bassa davanti** in guardia, punta verso il nemico.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | la spada **sulla schiena** in diagonale (`socket_arma_riposo`), l'elsa sopra la spalla destra |
| In guardia | gambe larghe, peso in avanti, la lama tiene la linea di fronte |
| Accanto a un Arciere | il Guerriero occupa **più spazio di lato**; l'Arciere è stretto e di tre quarti |

**Lo scudo arriva col Guardiano** (§2.6): oggi non c'è un posto dell'equipaggiamento per lo scudo, e aggiungerlo
per tutti i Guerrieri della MVP sarebbe un sistema in più. Il Guerriero della MVP ha **la spada sola**, impugnata a
una mano, con la sinistra libera che **para col braccio** (la `guard` comune).

### 2.3 La spada di ferro: `arma_spada_ferro` (nuovo)

Per `iron_sword`. Una **uchigatana dritta da frontiera**, a metà fra la katana e la spada occidentale: lama dritta,
un solo filo, guardia rotonda (*tsuba*), impugnatura fasciata.

- **Misure**: lunghezza **15** voxel (≈ 94 cm): impugnatura 4, *tsuba* 1 (3 × 3 × 1), lama 10 di sezione 1 × 2.
- **Pivot** al centro dell'impugnatura, sul `socket_mano_arma`; la lama cresce lungo **−y** del pugno (in guardia
  punta avanti).
- **Tavolozza**: lama in grigio acciaio coi toni della tavolozza, filo di un tono più chiaro; *tsuba* scura;
  fasciatura dell'impugnatura nel **colore primario dei vestiti** (la tinta scelta: ogni Guerriero ha la sua spada).

### 2.4 Le abilità (proposta per il Game designer, SNZ-19)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base | il colpo di oggi | `basic_strike` | `attack` (c'è) |
| **Fendente largo** (`wide_slash`) | un colpo a **mezzaluna larga** davanti: arco di circa **200°** e un po' più lungo del base; colpisce **tutti** i nemici nell'arco, danno un po' più alto del base | `melee_arc` + `damage` con `scale` | `attack_wide`: spada portata dietro la spalla sinistra, poi una spazzata orizzontale piena, il busto ruota |
| **Tenere la linea** (`hold_the_line`) | per qualche secondo il Guerriero **subisce molto meno** da ogni colpo | `self` + `modifier` su `damage_reduction` | `hold_line`: piedi piantati, spada di piatto davanti al petto, mento basso; un'onda di polvere ai piedi (le particelle di SNZ-113) |

- **Il primo al livello 1, il secondo più avanti** (la card vuole almeno uno al livello 1).
- Il **Fendente** soddisfa «almeno una colpisce più nemici vicini insieme»; **Tenere la linea** è ciò che rende il
  Guerriero un tank senza sistemi nuovi (niente aggro: quella arriva col Guardiano).
- **Modificatori della classe** (direzione per il Game designer): `max_health` più alto, `damage_reduction` +1.
- **Nessun effetto nuovo**: SNZ-19 si chiude con i dati di oggi.

### 2.5 Pose ed espressioni

- `idle_warrior` (CL-1): gambe larghe, spada bassa avanti; ogni tanto **ruota il polso** e fa girare la lama.
- `run_warrior`: spada tenuta **bassa e indietro**, braccio sinistro che pompa.
- Espressione nel Fendente: **denti stretti**; in Tenere la linea: **occhi socchiusi**.

### 2.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Berserker** | più colpisce, più fa male: la furia sale coi colpi e cala da ferma | *Ira* — per qualche secondo ogni colpo andato a segno alza il danno, fino a un tetto | fascia **rossa** con la fiamma | un modificatore che **si accumula** (oggi un `modifier` vale una volta) |
| **Guardiano** | lo **scudo** e la protezione degli altri | *Scudo alzato* — para i colpi da davanti; *Provocazione* — i nemici vicini lo prendono di mira | fascia **blu** con lo scudo | il posto dello scudo nell'equipaggiamento; i nemici che **scelgono chi attaccare** |
| **Lanciere** | la **naginata**: portata lunga e spazzate | *Spazzata* — un colpo circolare a 360° con la portata dell'asta | fascia **verde** con le due lame incrociate | la famiglia `polearm`; la portata più lunga c'è già (`WithMeleeReach`) |

## 3. Arciere

### 3.1 Chi è

**Chi vede prima.** L'Arciere è il cacciatore delle colline, quello che porta la selvaggina al mercato e che il
villaggio manda avanti a guardare la strada. Non sta in prima fila: **colpisce, si sposta, colpisce di nuovo**.

- **Ruolo**: D. Nella MVP è il danno da lontano, e deve sapere **prendere distanza** (lo chiede SNZ-20).
- **La maestra**: **Hayame**, una Tengu che vive sulla torre di guardia della città; insegna il sanzen
  dell'Arciere (§3.6), dall'alto.

### 3.2 La sagoma

**Stretto e di tre quarti.** L'Arciere sta sempre un po' di fianco al bersaglio, la spalla sinistra avanti, come
si tira con l'arco.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | l'**arco in diagonale** sulla schiena (`socket_arma_riposo`) e la **faretra al fianco destro** (`socket_fianco`), con le penne bianche che sporgono |
| In guardia | di tre quarti, l'arco **verticale** nella mano sinistra, la destra vicino alla faretra |
| Accanto a un Guerriero | più **stretto**; la sagoma verticale dell'arco contro quella orizzontale della spada |

**L'arco si tiene nella sinistra** (`socket_mano_secondaria`) e la **destra tende** la corda: è l'unica classe
della MVP che usa la mano secondaria.

### 3.3 L'arco corto: `arma_hankyu` (nuovo) e la faretra: `mod_faretra` (nuovo)

`short_bow` diventa lo **hankyu**, il mezzo arco giapponese da caccia: l'arco giusto per la MVP, perché il catalogo
riserva l'**arco lungo** (*yumi*, più alto di chi lo porta) al **Tiratore** (§3.6). Così l'Arciere cresce anche
nella sagoma.

- **Hankyu**: alto **22** voxel (≈ 1,38 m), sezione 1 × 1, curvo a tre tratti (le punte piegano in avanti di 1);
  impugnatura fasciata di 3 **un po' sotto la metà** (come negli archi giapponesi), col pivot lì, sul
  `socket_mano_secondaria`. La **corda** è una riga di voxel di 1 × 1 color carta; nella tensione la corda **è un
  osso** (`bowstring`, figlio dell'arco) che la mano tira indietro: niente scala (PA-R10).
- **Tavolozza**: legno scuro laccato, fasciature nel **colore primario dei vestiti**, come la spada.
- **Faretra** (`mod_faretra`, *ebira* a cesto aperto): 3 × 8 × 3 sul `socket_fianco` destro, con cinque penne
  bianche (1 × 2) che escono di 2 in cima. È un modulo dell'arma: **sparisce se l'arco non c'è**.
- **La freccia** in volo (il proiettile di SNZ-20): un'asta di 6 voxel 1 × 1 con la penna bianca; nel modello sta
  sul `socket_mano_arma` per l'animazione di tiro.

### 3.4 Le abilità (proposta per il Game designer, SNZ-20)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base | **una freccia** verso il mirino, che si ferma sui muri | forma `projectile` (SNZ-20) + `damage` | `shoot`: tende e scocca, rapido |
| **Passo indietro** (`back_step`) | un **balzo all'indietro** di qualche metro, e scocca una freccia mentre atterra | lo **scatto di SNZ-113** all'indietro + una freccia `projectile` | `back_step`: si piega, salta indietro di tre quarti, tira in aria |
| **Freccia che azzoppa** (`hobbling_arrow`) | una freccia che fa poco danno ma **rallenta** il nemico colpito per qualche secondo | `projectile` + `damage` + `modifier` sulla **velocità** (la statistica di SNZ-115) | `shoot_heavy`: tende più a lungo, lo sguardo stretto |

- **Il Passo indietro al livello 1**: è ciò che serve per «prendere distanza» (SNZ-20), e il tasto della classe
  si capisce da subito.
- **La Freccia che azzoppa aspetta SNZ-115** (velocità come statistica). Se SNZ-20 arriva prima, la seconda
  abilità provvisoria è **Freccia pesante** (`heavy_arrow`): `projectile` + `damage` con `scale` alto e una
  ricarica lunga; poi la si cambia nei dati, senza codice.
- **Modificatori della classe** (direzione): `max_health` più basso del Guerriero, `damage` uguale; il vantaggio
  dell'Arciere è la **distanza**, non il numero.
- **Effetti nuovi**: lo scatto all'indietro è un effetto nuovo (`dash`, come dice la card), ma **chiama il
  movimento di SNZ-113** invece di scriverne un altro.

### 3.5 Pose ed espressioni

- `idle_archer` (CL-1): di tre quarti, l'arco verticale a sinistra, ogni tanto **controlla la penna** di una
  freccia o guarda lontano con la mano sopra gli occhi.
- `run_archer`: arco tenuto **basso e di lato**, la destra sulla faretra perché le frecce non saltino fuori.
- Espressione nel tiro: **un occhio socchiuso**; nel Passo indietro: **sorpresa** a occhi aperti.

### 3.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Tiratore** | il **colpo caricato**: più tieni tesa la corda, più fa male; e il *yumi*, l'arco lungo | *Tiro teso* — si tiene premuto per caricare, fino a un colpo critico che **trapassa** i nemici in fila | fascia **bianca** con il bersaglio | le abilità **a carica** (tenere premuto); il colpo che **trapassa**; l'arco lungo `arma_yumi` (36 voxel, più alto di chi lo porta) |
| **Cacciatore** | le **trappole** e un **compagno animale** (un cane da caccia *shiba* o un falco) | *Tagliola* — una trappola a terra che blocca il primo nemico che la pesta; *Compagno* — l'animale attacca chi tu colpisci | fascia **marrone** con l'impronta | gli oggetti **posati** che aspettano un nemico; un **alleato** che combatte (lo stesso che servirà agli Evocatori e ai Karakuri) |

## 4. Che cosa serve, in pratica

**Per la MVP (SNZ-19, SNZ-20):**

1. **Game designer**: i numeri delle quattro abilità e dei modificatori di classe; le etichette `sword` e `bow`
   (CL-2) nelle armi e nelle classi.
2. **Voxel artist**: `arma_spada_ferro`, `arma_hankyu` (con l'osso `bowstring`), `mod_faretra`, la freccia; le
   animazioni `idle_warrior`, `run_warrior`, `attack_wide`, `hold_line`, `idle_archer`, `run_archer`, `shoot`,
   `back_step`, `shoot_heavy`.
3. **Architetto**: conferma dei socket `socket_mano_arma`, `socket_mano_secondaria`, `socket_fianco` (CL-3) e di
   come le animazioni di classe si fondono con quelle di razza (CL-1).
4. **Developer Godot**: la forma `projectile` e l'effetto `dash` come già nelle card; mostrare l'arma impugnata.

**Dopo la MVP**: il dojo del maestro col manichino (CL-4), le fasce (CL-5), le sei sottoclassi coi sistemi che
chiedono (accumulo, scudo e aggro, carica, trappole, alleati).

## 5. Dipendenze

| Che cosa | Aspetta |
|---|---|
| Passo indietro | SNZ-113 (dash e schivata) |
| Freccia che azzoppa | SNZ-115 (velocità come statistica); fino ad allora Freccia pesante |
| Velocità di Guerriero e Arciere | SNZ-115 |
| Prova delle sottoclassi | SNZ-133 (manichino) e SNZ-52 (sottoclassi) |

## 6. Che cosa non cambia

L'attacco base del Guerriero, gli ID `warrior`, `archer`, `iron_sword`, `short_bow`, l'inventario a due posti, le
animazioni comuni. Le abilità sono **dati** (E-1): nessun codice dipende dai loro nomi.

## 7. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **CL-1** | Ogni classe ha la sua **guardia** e la sua **corsa** (`idle_<classe>`, `run_<classe>`), solo busto e braccia, fuse sopra le comuni: la classe si riconosce anche disarmata |
| **CL-2** | Le armi hanno una **famiglia** (`sword`, `bow`, …) oltre a `melee`/`ranged`; la classe dice quali famiglie usa |
| **CL-3** | Socket nuovi coi nomi della funzione: `socket_mano_arma` (destra), `socket_mano_secondaria` (sinistra), `socket_fianco`; posizione proposta (0, −2, 0) dal polso, da confermare |
| **CL-4** | Il sanzen si **prova sul manichino** nel dojo del maestro, poi si sceglie per sempre |
| **CL-5** | Dopo il sanzen una **fascia al braccio sinistro** col colore e il simbolo della sottoclasse; non si perde morendo |
| **CL-6** | Razze e classi possono cambiare la **velocità** (SNZ-115); le razze continuano a non toccare danno e difese. Direzione: alte e Arciere un po' più veloci, basse e Guerriero un po' più lenti |
| **GA-1** | **Guerriero**: guardia di frontiera, T/D, largo e basso, spada sulla schiena; maestro Kanetsugu (Kijin) |
| **GA-2** | Nella MVP il Guerriero ha la **spada sola**; lo scudo arriva col **Guardiano** |
| **GA-3** | Abilità del Guerriero: **Fendente largo** (arco di ~200°, più nemici) e **Tenere la linea** (`damage_reduction` a tempo); nessun effetto nuovo |
| **GA-4** | `iron_sword` è una **uchigatana dritta** di 15 voxel, fasciata nel colore dei vestiti |
| **GA-5** | **Arciere**: cacciatore delle colline, D, stretto e di tre quarti, arco nella **sinistra**; maestra Hayame (Tengu) |
| **GA-6** | `short_bow` è lo **hankyu** (22 voxel), con la corda su un osso e la **faretra al fianco**; lo *yumi* lungo è del **Tiratore** |
| **GA-7** | Abilità dell'Arciere: **Passo indietro** (riusa lo scatto di SNZ-113) e **Freccia che azzoppa** (rallenta, dopo SNZ-115; prima Freccia pesante) |
| **GA-8** | Sottoclassi: Berserker (furia che si accumula), Guardiano (scudo e provocazione), Lanciere (naginata); Tiratore (colpo caricato e *yumi*), Cacciatore (trappole e compagno animale) |
