# Scheda — Spadaccino e Shinobi

> **Sottoclassi:** le sottoclassi di questa scheda sono sviluppate in `PERSONAGGI-SOTTOCLASSI-SPADACCINO-SHINOBI.md`, che corregge alcune righe di qui col motivo in §0. Le correzioni valgono (SI-8 di `PERSONAGGI-SOTTOCLASSI-INSIEME.md`).

> **Corretta il 13/12/2026 da `PERSONAGGI-CLASSI-INSIEME.md`** (CI-1 … CI-8, approvate): la forma ad area si chiama `circle`; il socket della lama corta è `socket_fodero`; ogni forma dice su chi agisce (`affects`); il **colore della fascia è della classe** e il simbolo resta della sottoclasse, quindi i colori delle fasce qui sotto valgono come simbolo e tinta di riferimento, non come colore della fascia. Dove questa scheda e la nota non vanno d'accordo, vale la nota.
>
> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»). Seconda scheda delle classi del catalogo
> `docs/proposte/PERSONAGGI.md` (§4), dopo Guerriero e Arciere (`PERSONAGGI-GUERRIERO-ARCIERE.md`, approvata il
> 13/12/2026), di cui segue la forma e le **regole comuni CL-1 … CL-6**. Spadaccino (`swordsman`) e Shinobi
> (`shinobi`) **non sono nella MVP** e non hanno ancora una card: questa scheda dà al Game designer la **fantasia,
> la sagoma e una proposta di abilità**; i **numeri** (danni, ricariche, livelli di sblocco) restano suoi e li
> conferma la persona provando. Coordinate nelle convenzioni del `.bbmodel` (PA-R9). Le decisioni sono numerate
> **SP-1 … SP-7** (Spadaccino) e **SH-1 … SH-8** (Shinobi), in §7; le domande aperte in §8.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le classi | solo `warrior` e `archer`; Spadaccino e Shinobi non ci sono ancora | `classi.json` |
| L'attacco base | `basic_strike`: arco davanti di 1,8 m e 100°, ricarica 0,5 s, un effetto `damage` | `abilita.json` |
| Gli effetti registrati | **`damage`** (con `scale`), **`heal`**, **`modifier`** (una statistica cambia per N secondi) | `Effects/` |
| Le forme del bersaglio | **`self`** e **`melee_arc`**; la forma **`projectile`** la porta SNZ-20 | `TargetShape.cs` |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la **velocità** diventa statistica con SNZ-115 | `StatId.cs` |
| Le armi | `iron_sword` e `short_bow`; nessuna katana, nessuna lama corta | `oggetti.json` |
| Le animazioni comuni | `idle`, `walk`, `walk_left`, `walk_right`, `run`, `attack`, `guard`, `jab_left`, `jab_right`, `crouch_idle`, `crouch_walk`, `slide`, `death` | `base_animazioni.bbmodel` |
| Movimento in arrivo | **dash e schivata** (SNZ-113, in sviluppo), **salto** (SNZ-118), **accovacciarsi** (SNZ-112), **scivolata** (SNZ-119) | card |
| I nemici | hanno una **percezione** (cervello `chaser`: pattugliano, vedono, inseguono, rinunciano) | ARCHITETTURA, T-021 |
| Equipaggiamento | due posti: **arma** e **armatura** | RF-13 |
| Che cosa **non** c'è | furtività o invisibilità, colpi critici, combo, alleati evocati, trappole posate, stati come lo stordimento | — |

Quindi: con gli effetti di oggi (più `projectile` di SNZ-20) si fanno **tre delle quattro abilità** di classe
proposte (§2.4, §3.4). La quarta (il Taglio di passaggio dello Spadaccino) ha una **versione provvisoria** coi dati
di oggi. I sistemi nuovi servono **solo alle sottoclassi**.

## 1. Regole comuni

Valgono **CL-1 … CL-6** di `PERSONAGGI-GUERRIERO-ARCIERE.md` §1, senza cambi: guardia e corsa di classe (CL-1),
famiglia d'armi (CL-2), socket della mano e del fianco (CL-3), prova sul manichino (CL-4), fascia al braccio
sinistro (CL-5), velocità di razza e di classe (CL-6).

Questa scheda aggiunge **due socket di riposo**, coi nomi della funzione (PA-R5), da confermare dall'architetto:

- **`socket_fodero`** — il fodero della lama lunga, sul **fianco sinistro** del `pelvis`, all'altezza della vita
  (19), sporgente di 1 sul fuori, inclinato di circa 30° con l'**elsa avanti e in alto** e la punta del fodero
  dietro e in basso. Non è `socket_fianco` (CL-3), che sta a **destra** e regge faretre e borse.
- **`socket_fodero`** — la lama corta riposta **di traverso dietro la vita** (dietro, +z), orizzontale,
  l'impugnatura verso la mano destra.

Come per gli altri socket di funzione, **il corpo decide dove stanno**: nei Kappa e nei Tengu, che hanno la schiena
occupata, `socket_fodero` scende sul fianco destro (come KP-6 per `socket_arma_riposo`).

## 2. Spadaccino

### 2.1 Chi è

**Chi colpisce una volta sola, e bene.** Lo Spadaccino è chi ha imparato la spada in un dojo, non in una guerra.
Non tiene la porta come il Guerriero: **sceglie un nemico, ci arriva addosso e lo chiude**. Si muove poco, ma
quando si muove è già arrivato.

- **Ruolo**: D, **su un bersaglio solo**. Il Guerriero colpisce tutti quelli davanti e regge; lo Spadaccino
  colpisce **uno**, più forte, e non regge.
- **La maestra**: **Sumire**, un'anziana Umana che tiene il dojo della città, sotto un tetto basso col pavimento di
  legno consumato; insegna il sanzen dello Spadaccino (§2.6). Non alza mai la voce, e non estrae mai la lama per
  prima.

### 2.2 La sagoma

**Dritto e stretto, la lama al centro.** Piedi uno davanti all'altro, busto frontale, **la katana a due mani**
davanti al corpo, punta all'altezza della gola del nemico.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | **niente sulla schiena**: la katana nel fodero sul **fianco sinistro** (`socket_fodero`), la punta del fodero che sporge dietro in diagonale |
| In guardia | busto dritto e frontale, **due mani sull'impugnatura**, la lama che sale in diagonale davanti al petto |
| Accanto a un Guerriero | il Guerriero è **largo e basso**, la spada a una mano; lo Spadaccino è **stretto e dritto**, la lama a due mani al centro |
| Accanto a un Arciere | l'Arciere è di tre quarti e verticale (l'arco); lo Spadaccino è frontale, con una diagonale (la lama) |

**La mano sinistra sta sul fodero** quando la lama è riposta, col pollice sulla *tsuba*: è il segno della classe
anche a mani vuote (CL-1). Quando la katana è in mano, il **fodero vuoto resta al fianco**.

### 2.3 La katana: `arma_katana` (nuovo) e il fodero: `mod_saya` (nuovo)

Una **katana** a lama curva, impugnata a due mani: la famiglia d'armi `katana` (CL-2, già nell'elenco).

- **Misure**: lunghezza **19** voxel (≈ 1,19 m): impugnatura **6** (ci stanno i due pugni, 3 + 3), *tsuba* 1
  (3 × 3 × 1), lama **12** di sezione 1 × 2. Gli ultimi 6 voxel della lama salgono di **1** verso il dorso: è la
  curva.
- **Pivot** sul `socket_mano_arma`, al centro del pugno destro, che sta **sotto la tsuba**; la mano sinistra
  stringe i 3 voxel in fondo. La lama cresce lungo **−y** del pugno, come la spada del Guerriero.
- **Fodero** (`mod_saya`): 2 × 14 × 3, sul `socket_fodero`. È un modulo dell'arma: **sparisce se la katana non
  c'è**. A riposo la katana va sullo stesso socket, con la lama dentro il fodero.
- **Tavolozza** (STILE-VOXEL §4.1): lama `chiaro` #b9a8a2, filo `e` #cdb9b3, dorso `scuro` #473e4a; *tsuba* `k`
  #3d303c; fodero laccato `scuro` #473e4a con la bocca in `k` #3d303c; fasciatura dell'impugnatura nel **colore
  primario dei vestiti**, come la spada e l'arco (GA-4, GA-6).

### 2.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base (`katana_strike`) | un **fendente diagonale**: un po' più lungo del `basic_strike` e **più stretto** (circa 60°), un po' più lento, danno un po' più alto | `melee_arc` + `damage` con `scale`: solo dati | `attack_katana`: la lama scende dall'alto a destra al basso a sinistra, a due mani |
| **Taglio di passaggio** (`passing_cut`) | uno **scatto in avanti** di qualche metro: chi sta sulla strada è tagliato, e lo Spadaccino si ritrova dall'altra parte | lo **scatto di SNZ-113** in avanti + il danno **lungo il percorso** (una forma nuova, §4) | `passing_cut`: si abbassa, la lama al fianco; scatta; si rialza dall'altra parte con la lama tesa di lato, di spalle al nemico |
| **Respiro della lama** (`blade_breath`) | rinfodera e respira: per qualche secondo **ogni colpo fa più male** | `self` + `modifier` su `damage` | `blade_breath`: rinfodera piano, la sinistra sulla *tsuba*, il mento basso |

- **Il Taglio di passaggio al livello 1**: è il gesto che dice la classe («ci arriva addosso»).
- **Taglio di passaggio, la versione provvisoria.** Il danno lungo il percorso è una forma nuova. Finché non c'è,
  l'abilità è un **Affondo** (`lunge`): `melee_arc` **lungo e stretto** (portata doppia del base, arco di circa
  30°) + `damage` con `scale` alto, senza movimento. Quando l'effetto `dash` dell'Arciere (GA-7) c'è, l'Affondo
  diventa **scatto in avanti, poi l'arco stretto all'arrivo**; il danno lungo tutto il percorso arriva per ultimo.
  Ogni passo si cambia nei dati.
- **Respiro della lama** è l'opposto di Tenere la linea: il Guerriero alza la **difesa**, lo Spadaccino il
  **danno**, e resta scoperto.
- **Modificatori della classe** (direzione): `max_health` fra il Guerriero e l'Arciere, `damage` un po' più alto
  dei due, nessuna `damage_reduction`; velocità (CL-6) **come la base**.

### 2.5 Pose ed espressioni

- `idle_swordsman` (CL-1): busto dritto, la **sinistra sul fodero** col pollice sulla *tsuba*, la destra lungo il
  fianco; ogni tanto **spinge la tsuba** di un voxel fuori dal fodero e la rimette (il gesto di chi è pronto). Con la
  katana in mano: guardia a due mani, punta avanti.
- `run_swordsman`: la **sinistra tiene fermo il fodero**, la destra porta la katana bassa e indietro, la lama di
  piatto.
- Espressioni: nel fendente **sguardo fermo**, la bocca chiusa; nel Respiro della lama **occhi chiusi**; nel Taglio
  di passaggio **occhi stretti**, senza voltarsi.

### 2.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Ronin** | **un colpo solo**, dal fodero: la lama resta riposta fino all'ultimo, poi esce e torna dentro in un lampo | *Iai* — con la katana nel fodero, si **tiene premuto** per caricare; lasciando, un taglio **enorme** in arco davanti, e la lama torna nel fodero | fascia **ocra** (#ce925d) con la **mezzaluna** | le abilità **a carica** (le stesse del Tiratore, GA-8); la lama **nel fodero** come stato del modello (si vede, non cambia le regole) |
| **Danzalame** | **due lame**, colpi in catena: ogni colpo apre il seguente | *Danza delle due lame* — l'attacco base diventa una **catena di tre colpi** se lo premi a ritmo; il terzo è un doppio taglio a **X** davanti, che fa più male | fascia **lavanda** (#978ea1) con il **vortice** | le **combo** (un'abilità che cambia se ripremuta entro una finestra); la seconda lama `mod_wakizashi` (§2.7) nella sinistra |

- **Ronin e Berserker** non si pestano: il Berserker colpisce **tanto** e cresce; il Ronin colpisce **una volta**,
  dopo un'attesa.
- **Danzalame e Berserker** neanche: nel Berserker il danno **si accumula** coi colpi (un numero che sale); nella
  Danzalame cambia **il colpo** (una sequenza di gesti diversi). Danzalame e Lanciere: il Lanciere spazza a 360°, la
  Danzalame chiude **davanti**.

### 2.7 La seconda lama della Danzalame: `mod_wakizashi` (nuovo)

- **Misure**: lunghezza **13** voxel: impugnatura 4, *tsuba* 1 (3 × 3 × 1), lama 8 di sezione 1 × 2, curva di 1
  negli ultimi 4.
- Sul `socket_mano_secondaria`; a riposo sul `socket_fodero`, **sopra** la katana (le due lame al fianco, come si
  portavano). È un modulo dell'arma che si mostra **solo** a chi ha scelto la Danzalame.
- Con la seconda lama la **katana passa a una mano**: le animazioni della Danzalame (`dance_1`, `dance_2`,
  `dance_3`) tengono una lama per mano.
- **Tavolozza**: come la katana.

## 3. Shinobi

### 3.1 Chi è

**Chi arriva da dove non guardi.** Lo Shinobi è chi il villaggio paga quando la porta non basta: entra di lato,
**toglie la vista** al nemico e lo finisce prima che capisca. Non è un eroe e non vuole esserlo.

- **Ruolo**: D/C. D da vicino e un po' da lontano (i kunai), C perché **indebolisce** i nemici (la polvere negli
  occhi).
- **Il maestro**: **Kagerō**, un Nekomata che di giorno serve il tè in città e di notte allena gli allievi in una
  stanza senza finestre dietro la casa del tè; insegna il sanzen dello Shinobi (§3.6). Il manichino del suo dojo
  (CL-4) è appeso, e gira.

**Lo Shinobi non è furtivo.** La furtività è **solo** dell'Assassino (§3.6). Lo Shinobi di classe si fa vedere come
tutti: si distingue per **come combatte**, non perché non lo vedono. Così non si pesta col passivo degli Elfi (§3.7).

### 3.2 La sagoma

**Basso e in avanti.** Busto piegato in avanti, spalle avanti, **la lama corta impugnata al rovescio** lungo
l'avambraccio destro, la mano sinistra aperta davanti.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | la **lama corta di traverso dietro la vita** (`socket_fodero`), orizzontale; la **borsa dei kunai** sul fianco destro (`socket_fianco`), con tre anelli che sporgono |
| In guardia | busto avanti, la lama **lungo l'avambraccio** (punta verso il gomito), la sinistra aperta all'altezza del petto |
| Accanto a uno Spadaccino | lo Spadaccino è dritto con una diagonale lunga; lo Shinobi è **piegato** e la lama **non sporge** dalla sagoma del braccio |
| Accanto a un Guerriero | il Guerriero è largo; lo Shinobi è stretto e **più basso di spalle** |

**Le gambe restano comuni** (CL-1): la sagoma bassa la fanno il **busto piegato** e le **spalle avanti**, non le
ginocchia. Per stare davvero basso, lo Shinobi si accovaccia come tutti (`crouch_idle`, `crouch_walk`, SNZ-112).

### 3.3 La lama corta: `arma_lama_corta` (nuovo), il kunai e la borsa: `mod_borsa_kunai` (nuovo)

La famiglia d'armi nuova è **`knife`** (lame corte e kunai, CL-2); lo Shinobi la usa, lo Spadaccino no.

- **Lama corta**: lunghezza **11** voxel (≈ 69 cm): impugnatura 3 (un pugno), *tsuba* **quadrata** 3 × 3 × 1, lama
  **7 dritta** di sezione 1 × 2. Pivot al centro del pugno sul `socket_mano_arma`; impugnata **al rovescio**: la lama
  cresce lungo **+y** del pugno, verso il gomito.
- **Kunai**: lungo **6** voxel: un anello 2 × 2 × 1 in cima, impugnatura fasciata 2, lama a foglia 3 (larga 2 alla
  base, 1 in punta). In volo è il proiettile di SNZ-20; nel modello sta sul `socket_mano_secondaria` per
  l'animazione di lancio.
- **Borsa dei kunai** (`mod_borsa_kunai`): 3 × 4 × 2 sul `socket_fianco` destro, con **tre anelli** che sporgono di 1
  in cima. Modulo dell'arma: **sparisce se la lama non c'è** (come la faretra, GA-6).
- **Tavolozza** (STILE-VOXEL §4.1): lama **brunita**, `scuro` #473e4a con il filo `chiaro` #b9a8a2 (non brilla);
  *tsuba* e kunai `k` #3d303c; fasce dei kunai `b` #654f59; borsa in cuoio `c` #462e31 e `d` #5b3e40;
  fasciatura dell'impugnatura nel **colore primario dei vestiti**.

### 3.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base (`quick_strike`) | un **taglio rapido** da vicino: portata più corta del `basic_strike`, ricarica più corta, danno per colpo più basso | `melee_arc` + `damage` con `scale` basso: solo dati | `attack_reverse`: taglio al rovescio, il braccio destro che spazza da dentro a fuori; si alterna con `jab_left` (la sinistra che spinge) |
| **Kunai** (`kunai_throw`) | **un kunai** verso il mirino: poco danno, ricarica corta, si ferma sui muri | forma `projectile` (SNZ-20) + `damage` | `throw_kunai`: la sinistra pesca dalla borsa e lancia di polso, senza fermarsi |
| **Metsubushi** (`metsubushi`) | una **manciata di polvere** davanti, a breve distanza: i nemici colpiti **fanno meno danno** per qualche secondo | `melee_arc` corto + `modifier` su `damage` (in meno) **sul nemico colpito**, come la Freccia che azzoppa mette il suo sul nemico | `metsubushi`: la sinistra a pugno sotto il mento, poi si apre verso il nemico; una nube grigia (le particelle di SNZ-113) |

- **Il Kunai al livello 1**: dà allo Shinobi un colpo **da lontano corto**, che nessun'altra classe da mischia ha.
- **Metsubushi** è il «C» della classe, con gli effetti di oggi: **nessun effetto nuovo**, se il `modifier` si può
  mettere su un nemico (lo chiede già la Freccia che azzoppa). Se no, si aspetta la stessa cosa che aspetta
  l'Arciere.
- **Il Kunai aspetta SNZ-20** (`projectile`). Prima di SNZ-20, la versione provvisoria è **Lama rapida**
  (`double_cut`): `melee_arc` corto + `damage` con `scale` alto e ricarica media.
- **Modificatori della classe** (direzione): `max_health` **il più basso** dei quattro, `damage` come la base;
  velocità (CL-6) **la più alta** delle classi.

### 3.5 Pose ed espressioni

- `idle_shinobi` (CL-1): busto piegato in avanti, la lama al rovescio lungo l'avambraccio; ogni tanto **gira la
  testa** a guardare dietro, poi torna avanti. A mani vuote: le due mani aperte davanti al petto.
- `run_shinobi`: busto **molto in avanti**, le **braccia tese indietro**, la lama lungo il braccio destro.
- Espressioni: in guardia **occhi stretti**; nel Metsubushi **bocca chiusa a punta** (soffia, PA-R10: senza
  gonfiare); nel lancio del Kunai lo sguardo **segue il kunai**.

### 3.6 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Assassino** | **sparire** e colpire **alle spalle** | *Velo d'ombra* — per qualche secondo i nemici **non lo vedono**, anche quelli che già lo inseguono; si rompe al primo colpo. *Colpo alle spalle* — un colpo che fa **molto** più male se arriva da dietro al nemico | fascia **scura** (#473e4a) con l'**occhio chiuso** in chiaro | la **furtività** (la percezione dei nemici che ignora chi è velato); il **danno che dipende dal lato** da cui si colpisce |
| **Sabotatore** | il campo di battaglia lo **prepara lui**: fumo, chiodi, kunai a ventaglio | *Fumogeno* — una nube a terra: i nemici dentro **perdono di vista** chi ci sta. *Makibishi* — chiodi sparsi a terra: chi ci passa **rallenta**. *Ventaglio di kunai* — tre kunai insieme, a ventaglio | fascia **arancio** con la **nuvola** (colore da aggiungere, §8) | le **zone posate** a terra che durano (le stesse delle trappole del Cacciatore, GA-8); più proiettili da un'abilità; la velocità come statistica (SNZ-115) |

- **Sabotatore e Cacciatore**: la Tagliola del Cacciatore **blocca un** nemico; i Makibishi **rallentano tutti**
  quelli che passano. Lo stesso sistema (gli oggetti posati), due usi.
- **Gli oggetti del Sabotatore**: fumogeno, una sfera 2 × 2 × 2 `k` #3d303c con una miccia di 1; makibishi, tanti
  voxel 1 × 1 × 1 `k` sparsi a terra. Si portano nella **borsa dei kunai**: niente posto nuovo
  nell'equipaggiamento.

### 3.7 Shinobi, Assassino ed Elfi

| | Elfo (passivo di razza, EL-1) | Assassino (sottoclasse) |
|---|---|---|
| Quando vale | **sempre** | **pochi secondi**, a comando, con una ricarica |
| Che cosa fa | i nemici **si accorgono** di lui più tardi | i nemici **non lo vedono**, anche quelli che lo **inseguono già** |
| In combattimento | non cambia niente: è il primo sguardo | rompe un inseguimento e apre il **Colpo alle spalle** |

Lo Shinobi senza sottoclasse non ha niente di tutto questo (§3.1). Un Elfo Assassino somma le due cose, ed è giusto
così: è la sua strada.

## 4. Che cosa serve, in pratica

**Per le due classi (quando entrano, dopo la MVP):**

1. **Game designer**: le classi `swordsman` e `shinobi` in `classi.json` coi `tags` delle famiglie (`katana`,
   `knife`); le armi nuove in `oggetti.json`; i numeri delle sei abilità e dei modificatori; le versioni
   provvisorie (Affondo, Lama rapida).
2. **Voxel artist**: `arma_katana`, `mod_saya`, `arma_lama_corta`, il kunai, `mod_borsa_kunai`; le animazioni
   `idle_swordsman`, `run_swordsman`, `attack_katana`, `passing_cut` (e `lunge` per la provvisoria),
   `blade_breath`, `idle_shinobi`, `run_shinobi`, `attack_reverse`, `throw_kunai`, `metsubushi`.
3. **Architetto**: conferma di `socket_fodero` e `socket_fodero` (§1) e di dove stanno nei corpi delle razze
   con la schiena occupata.
4. **Developer Godot**: la **lama al rovescio** (la lama corta cresce verso il gomito: basta il modello, ma va
   provato con le armi impugnate); per il Taglio di passaggio finale, la forma che colpisce **lungo il percorso**
   dello scatto.

**Dopo, con le sottoclassi**: le abilità a carica (Ronin, insieme al Tiratore), le combo (Danzalame), la furtività
e il danno da dietro (Assassino), le zone posate e i proiettili multipli (Sabotatore, insieme al Cacciatore),
`mod_wakizashi`, le fasce.

## 5. Dipendenze

| Che cosa | Aspetta |
|---|---|
| Kunai | SNZ-20 (`projectile`); fino ad allora Lama rapida |
| Taglio di passaggio | SNZ-113 e l'effetto `dash` dell'Arciere (GA-7) per lo scatto; una forma nuova per il danno lungo il percorso; fino ad allora Affondo |
| Metsubushi | il `modifier` sul nemico colpito (lo stesso della Freccia che azzoppa) |
| Velocità di Spadaccino e Shinobi | SNZ-115 |
| Ronin | le abilità a carica (con il Tiratore) |
| Danzalame | le combo; `mod_wakizashi` |
| Assassino | la furtività, sulla percezione dei nemici (T-021); il danno che dipende dal lato |
| Sabotatore | le zone posate (con il Cacciatore); i proiettili multipli; SNZ-115 per i Makibishi |
| Prova delle sottoclassi | SNZ-133 (manichino) e SNZ-52 (sottoclassi) |

## 6. Che cosa non cambia

Le regole comuni CL-1 … CL-6, l'attacco base del Guerriero, le classi della MVP, l'inventario a due posti, le
animazioni comuni. Le abilità sono **dati** (E-1): nessun codice dipende dai loro nomi.

## 7. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **SP-1** | **Spadaccino**: chi ha imparato la spada in un dojo, D **su un bersaglio solo**, dritto e stretto, katana **a due mani**; maestra Sumire (Umana) |
| **SP-2** | Socket nuovo **`socket_fodero`** sul fianco sinistro, elsa avanti; il **fodero vuoto resta al fianco** quando la katana è in mano; la sinistra sul fodero è il segno della classe disarmata |
| **SP-3** | `arma_katana` di **19** voxel (impugnatura 6, lama 12 curva di 1), `mod_saya` 2 × 14 × 3; famiglia `katana` |
| **SP-4** | Attacco base **più stretto e più lungo** del `basic_strike` (`katana_strike`), solo dati |
| **SP-5** | Abilità: **Taglio di passaggio** (scatto in avanti che taglia; prima Affondo) e **Respiro della lama** (`modifier` su `damage`) |
| **SP-6** | Sottoclassi: **Ronin** (Iai, colpo caricato dal fodero; fascia ocra, mezzaluna) e **Danzalame** (catena di tre colpi con due lame; fascia lavanda, vortice) |
| **SP-7** | `mod_wakizashi` di 13 voxel nella sinistra, solo per la Danzalame; con lei la katana passa a una mano |
| **SH-1** | **Shinobi**: chi entra di lato e toglie la vista, D/C, basso e in avanti, lama corta **al rovescio**; maestro Kagerō (Nekomata) |
| **SH-2** | Lo Shinobi di classe **non è furtivo**: la furtività è solo dell'Assassino, e dura pochi secondi, a comando (distinta dal passivo degli Elfi, §3.7) |
| **SH-3** | Socket nuovo **`socket_fodero`** dietro la vita, orizzontale; la borsa dei kunai sul `socket_fianco` destro |
| **SH-4** | `arma_lama_corta` di **11** voxel con *tsuba* quadrata, lama brunita; kunai di 6; `mod_borsa_kunai`; famiglia nuova **`knife`** |
| **SH-5** | Attacco base **più corto e più rapido** (`quick_strike`), solo dati |
| **SH-6** | Abilità: **Kunai** (proiettile, dopo SNZ-20; prima Lama rapida) e **Metsubushi** (meno danno ai nemici colpiti, `modifier` sul nemico) |
| **SH-7** | Sottoclassi: **Assassino** (Velo d'ombra e Colpo alle spalle; fascia scura, occhio chiuso) e **Sabotatore** (Fumogeno, Makibishi, Ventaglio di kunai; fascia arancio, nuvola) |
| **SH-8** | Gli oggetti del Sabotatore stanno **nella borsa dei kunai**: niente posto nuovo nell'equipaggiamento |

## 8. Domande aperte

1. **L'arancio della fascia del Sabotatore non c'è nella tavolozza** (STILE-VOXEL §4.1): c'è solo l'arancio
   emissivo della pupilla `O` #e39a45, che è degli occhi. Proposta: un arancio **non emissivo** nuovo, che entra
   prima in §4.1. Se la persona non vuole un colore nuovo: **grigio fumo** (`chiaro` #b9a8a2), purché non si
   confonda col bianco del Tiratore.
2. **I socket di riposo**: due nuovi (`socket_fodero`, `socket_fodero`) o uno solo? Proposta: due, perché il
   fodero al fianco sinistro e la lama dietro la vita sono **la sagoma** delle due classi di spalle.
3. **Il maestro dello Spadaccino**: Umana (proposta, perché i Tengu sono già maestri di molti). La leggenda dei
   Tengu che insegnano la spada (`PERSONAGGI-TENGU.md`) resta: Sumire può averla imparata da un Tengu.
