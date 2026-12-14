# Scheda — Artificiere, Paladino e Negromante

> **Sottoclassi:** le sottoclassi di questa scheda sono sviluppate in `PERSONAGGI-SOTTOCLASSI-ARTIFICIERE-PALADINO-NEGROMANTE.md`, che corregge alcune righe di qui col motivo in §0. Le correzioni valgono (SI-8 di `PERSONAGGI-SOTTOCLASSI-INSIEME.md`).

> **Corretta il 13/12/2026 da `PERSONAGGI-CLASSI-INSIEME.md`** (CI-1 … CI-8, approvate): la forma ad area si chiama `circle`; il socket della lama corta è `socket_fodero`; ogni forma dice su chi agisce (`affects`); il **colore della fascia è della classe** e il simbolo resta della sottoclasse, quindi i colori delle fasce qui sotto valgono come simbolo e tinta di riferimento, non come colore della fascia. Dove questa scheda e la nota non vanno d'accordo, vale la nota.
>
> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»). Scheda di tre classi del catalogo
> `docs/proposte/PERSONAGGI.md` (§4): **Artificiere** (`artificer`, D/C), **Paladino** (`paladin`, T/S) e
> **Negromante** (`necromancer`, D/C). Sono classi **dopo la MVP**: nessuna card dello sprint le aspetta. Segue il
> modello di `PERSONAGGI-GUERRIERO-ARCIERE.md` e le sue regole comuni **CL-1 … CL-6**, che qui non si riscrivono.
> Dà al Game designer la **fantasia, la sagoma e una proposta di abilità**; i **numeri** (danni, tempi di
> ricarica, durate, livelli di sblocco) restano suoi. Coordinate nelle convenzioni del `.bbmodel` (PA-R9), misure in
> voxel a 1/16 m (STILE-VOXEL §2). Le decisioni sono numerate **AR-1 …** (Artificiere), **PL-1 …** (Paladino) e
> **NG-1 …** (Negromante), in §8. Tre di esse (AR-1, AR-2, PL-2) chiedono **sistemi condivisi** con altre classi:
> sono scritte una volta sola, in §1.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le classi | solo `warrior` e `archer`, tutte e due con `basic_strike`; le tre di questa scheda **non ci sono** | `classi.json` |
| Gli effetti registrati | **`damage`** (con `scale`), **`heal`**, **`modifier`** (una statistica per N secondi) | `Effects/` |
| A chi va un effetto | a **ogni bersaglio della forma**: con `self` a chi usa l'abilità, con `melee_arc` ai nemici dell'arco. Un'abilità **non può** colpire un nemico e curare chi la usa nello stesso colpo | `ModifierEffectHandler.cs`, `HealEffectHandler.cs` |
| Le forme del bersaglio | **`self`** e **`melee_arc`**; **`projectile`** arriva con SNZ-20 | `TargetShape.cs` |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la **velocità** con SNZ-115 | `StatId.cs` |
| Le armi | `iron_sword` (`melee`), `short_bow` (`ranged`); nessuna arma da fuoco, martello, scudo, grimorio | `oggetti.json` |
| Equipaggiamento | **arma** e **armatura**; nessun posto per lo scudo (arriva col **Guardiano**, GA-2) | RF-13 |
| Morte | il corpo resta nel dungeon, si rinasce al campo base; i nemici **evolvono** (Goblin → Veterano → Capo) | D-10, RF-80 |
| Le animazioni comuni | `idle`, `walk`, `walk_left`, `walk_right`, `run`, `attack`, `guard`, `jab_left`, `jab_right`, `crouch_idle`, `crouch_walk`, `slide`, `death` | `base_animazioni.bbmodel` |
| **Non esistono** | alleati evocati, aggro o provocazione, esplosioni ad area, cure agli altri, drenaggio di vita, maledizioni come effetto a sé | — |

Quindi: delle **sedici** abilità proposte, **nove si fanno coi dati di oggi** (o con `projectile` di SNZ-20); le altre
sette chiedono sistemi nuovi, quasi tutti **condivisi** con altre classi (§1, §5). Per ognuna dico la versione provvisoria.

## 1. Regole comuni e sistemi condivisi

Valgono **CL-1 … CL-6** (`PERSONAGGI-GUERRIERO-ARCIERE.md`, §1): guardia e corsa della classe (`idle_<classe>`,
`run_<classe>`), famiglie d'armi, socket `socket_mano_arma` / `socket_mano_secondaria` / `socket_fianco`, prova
delle sottoclassi sul manichino, fascia al braccio sinistro, velocità per razza e classe.

Queste tre classi chiedono sistemi che servono **anche ad altre classi**. Propongo **un sistema per bisogno**,
non uno per classe.

**AR-1 — Un solo sistema degli alleati.** Una figura che combatte per un giocatore: ha un **padrone**, lo segue,
**attacca il nemico che il padrone ha colpito per ultimo** (o il più vicino), ha vita e **durata** proprie e un
**tetto** (quante per giocatore). Quando finisce la durata o la vita, **si spegne** con un'animazione sua, senza
lasciare corpo né oggetti. Lo usano: il **Cacciatore** (compagno animale, GA-8), il **Karakuri** (§2.6), il
**Signore delle Ossa** (§4.6) e più avanti l'**Evocatore di shikigami**. Nei dati: un effetto `summon` che nomina
la figura (una voce di `specie.json` con l'etichetta `ally`), la durata e il tetto. Il resto (la vita, l'attacco) è
quello delle specie di oggi.

**AR-2 — Una forma `circle`: un cerchio, con chi colpisce.** Un cerchio di raggio dato, centrato **su chi usa
l'abilità** o **dove arriva il proiettile**, con un filtro: **nemici**, **alleati** (i compagni e chi usa
l'abilità) o **tutti**. Lo usano: la **bomba** di Polvere Nera (nemici, dove cade), la **luce** e il **voto** del
Paladino (alleati, intorno a sé), la **Spazzata** del Lanciere (nemici, intorno a sé), e le cure della Miko e i
canti del Taiko. Versione provvisoria per i nemici intorno a sé: `melee_arc` con l'arco a 360°.

**PL-2 — Un solo sistema dell'aggro.** I nemici scelgono chi attaccare con un **peso**: chi li colpisce, chi è
vicino; un effetto `taunt` alza il peso di chi lo usa per qualche secondo. Lo usano la **Provocazione** del
Guardiano (GA-8) e il **Voto** del Paladino Votato (§3.6). Lo stesso sistema, non due.

**Il drenaggio** (NG, §4.6) è un sistema piccolo: un effetto che **cura chi usa l'abilità** di una parte del danno
fatto ai bersagli. Oggi non si fa, perché ogni effetto va ai bersagli della forma (§0).

## 2. Artificiere

### 2.1 Chi è

**Chi ha le mani nere di polvere.** L'Artificiere è l'artigiano che ha messo insieme le due meraviglie del suo
tempo: l'**archibugio a miccia** (*tanegashima*) e le **bambole meccaniche** (*karakuri*), che in città servono
il tè alle feste e che lui ha insegnato a combattere. Porta sulla schiena la sua bottega: uno zaino di legno pieno
di ingranaggi, molle e sacchetti di polvere. Colpisce **forte e lento**, e tiene i nemici dove vuole lui.

- **Ruolo**: D/C. Il colpo base è il più forte e il più lento del gioco; il controllo viene dalla polvere.
- **Il maestro**: **Bunzō**, un vecchio Tanuki che ha la bottega di bambole meccaniche nel quartiere dei mercanti,
  con le sopracciglia bruciate da quarant'anni di prove. Insegna il sanzen dell'Artificiere (§2.6) fra i suoi
  automi, che gli fanno da manichini.

### 2.2 La sagoma

**Una schiena quadrata.** Lo **zaino d'ingranaggi** fa dell'Artificiere l'unica classe con una massa sulla
schiena più larga delle spalle in alto: da dietro è un **rettangolo** con due ruote dentate di lato.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | lo **zaino** (`socket_schiena`) con le due ruote dentate sul fianco destro, e l'**archibugio corto** al fianco destro (`socket_fianco`), canna in giù |
| In guardia | l'archibugio **alla spalla**, il calcio contro la guancia, la canna dritta avanti; il gomito sinistro sotto la canna |
| Accanto a un Arciere | tutti e due di tre quarti, ma l'Artificiere ha la **canna orizzontale** dove l'Arciere ha l'arco verticale, e lo zaino |

**Lo zaino è un modulo dell'arma** (come la faretra dell'Arciere, GA-6): sparisce se l'archibugio non c'è. Morendo
si perde; a mani vuote l'Artificiere si riconosce dalla guardia (CL-1, §2.5).

### 2.3 I modelli

**L'archibugio corto: `arma_bajozutsu` (nuovo).** Il *bajō-zutsu*, l'archibugio corto da cavaliere: la sagoma
giusta per la classe di base, perché l'archibugio **lungo** resta a **Polvere Nera** (§2.6), come lo *yumi* resta
al Tiratore. Famiglia `firearm` (CL-2).

- **Misure**: lungo **14** voxel (≈ 88 cm). Cassa di legno 2 × 2 × 11 col **calcio** in fondo, che scende di 2
  sotto la cassa (la presa a pistola, 2 × 4 × 2); canna 1 × 1 sopra la cassa, che sporge di 3 davanti, con la
  bocca in quasi nero; due fasce di ferro 3 × 1 × 3 intorno a cassa e canna.
- **La serpentina** (la leva a S che porta la miccia) è un **osso** (`serpentine`), 1 × 3 × 1 sul fianco destro,
  pivot alla base: nel tiro **ruota in avanti** e tocca lo scodellino (1 × 1 × 1). La **miccia** è una riga 1 × 1
  di 2 voxel in cima alla serpentina, con la punta nel **arancio emissivo** (`O` #e39a45).
- **Pivot** al centro della presa, sul `socket_mano_arma`; la canna cresce lungo **−y** del pugno.
- **Tavolozza**: cassa nei bruni del riferimento (#765240, #674743), ferro grigio, serpentina in ottone (§2.7),
  la cordicella della miccia avvolta al calcio nel **colore primario dei vestiti**.

**Lo zaino d'ingranaggi: `mod_zaino_ingranaggi` (nuovo).** Un *oi*, la cassetta da viaggio a spalla dei
venditori ambulanti, trasformato in bottega.

- **Misure**: cassa 10 × 11 × 5 (larga quanto il petto, alta dalla vita a sopra le spalle) su due cinghie di cuoio (`c`/`d`);
  sul fianco destro **due ruote dentate**, una 5 × 5 × 1 e una 3 × 3 × 1, ingranate; in cima un **tubo** 1 × 3 × 1
  di rame piegato all'indietro; sul fianco sinistro tre **sacchetti** di stoffa 2 × 2 × 2.
- **Le ruote sono ossa** (`gear_big`, `gear_small`, pivot al centro, girano intorno a x in versi opposti): nel
  riposo girano piano, nelle abilità veloci. Niente scala (PA-R10).
- **Tavolozza**: legno chiaro, spigoli di ferro, ruote in ottone, sacchetti in fascia di stoffa (`b`/`B`).

### 2.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base: **Colpo di miccia** (`matchlock_shot`) | **un colpo** verso il mirino, lento a ricaricare, forte | `projectile` (SNZ-20) + `damage` con `scale` alto; ricarica lunga | `shoot_gun`: canna alla spalla, la serpentina cala, sbuffo di fumo dalla bocca (particelle), rinculo che porta indietro la spalla destra |
| **Pallettoni** (`scattershot`) | un colpo **corto e largo** che prende tutti i nemici vicini davanti | `melee_arc` corto e largo + `damage` | `shoot_hip`: spara dall'anca, gambe larghe, rinculo forte e mezzo passo indietro |
| **Polvere di lampo** (`flash_powder`) | un pugno di polvere che fa **un lampo**: i nemici davanti **colpiscono meno** per qualche secondo | `melee_arc` corto + `modifier` negativo su `damage` dei nemici colpiti | `throw_powder`: la destra pesca nello zaino dietro la spalla, poi un lancio a ventaglio; lampo chiaro (particelle) |

- **Pallettoni al livello 1**: dà da subito il «danno a più nemici» e un motivo per stare vicini, contro un colpo
  base lento. **Polvere di lampo** più avanti: è il «controllo» della classe senza sistemi nuovi.
- **Nessun effetto nuovo**: `projectile` arriva con SNZ-20; prima, il Colpo di miccia provvisorio è
  `basic_strike`. Il `modifier` sui nemici è lo stesso della Freccia che azzoppa (GA-7).
- **Modificatori della classe** (direzione): `max_health` basso, `damage` alto, velocità **un po' più lenta**
  (lo zaino; CL-6).

### 2.5 Pose ed espressioni

- `idle_artificer` (CL-1): di tre quarti, peso sulla gamba dietro; ogni tanto **soffia sulla miccia** o gira una
  vite col pollice. A mani vuote resta la spalla destra un po' indietro, come chi aspetta il rinculo.
- `run_artificer`: busto piegato avanti sotto il peso, la destra tiene l'archibugio **di traverso sul petto**, la
  sinistra stringe la cinghia dello zaino.
- Espressione nel Colpo di miccia: **un occhio chiuso**, l'altro aperto; dopo il colpo, una **smorfia** al rinculo.
  Nella Polvere di lampo: **occhi stretti**, viso girato di lato.

### 2.6 Le sottoclassi

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Karakuri** | gli **automi**: piccole bambole meccaniche a molla che combattono al tuo posto | *Bambola da guardia* (`karakuri_sentry`) — carica e posa un automa che tira dardi al nemico che hai colpito, finché la molla si scarica | fascia **giallo ottone** con l'**ingranaggio** | il **sistema degli alleati** (AR-1); il modello `alleato_karakuri` |
| **Polvere Nera** | la **polvere**: l'archibugio lungo e le bombe di coccio | *Horokubiya* (`powder_bomb`) — lancia una bomba di coccio che **scoppia dove cade**, e colpisce tutti i nemici nel cerchio | fascia **nero carbone** con la **bomba e la miccia** | la forma **`circle`** al punto d'arrivo (AR-2); l'arma lunga `arma_tanegashima` |

- **Provvisori**: *Horokubiya* senza `circle` è un `projectile` + `damage` con `scale` alto, su un nemico solo. La
  *Bambola da guardia* **non ha** una versione provvisoria che le somigli: il Karakuri esce col sistema degli
  alleati.
- **Polvere Nera non è il Sabotatore** (Shinobi): il Sabotatore **nasconde** (fumo, trappole), Polvere Nera
  **scoppia**.
- **`arma_tanegashima`** (Polvere Nera): l'archibugio lungo, **22** voxel (≈ 1,38 m), stessa fattura del
  `bajozutsu` con la canna che sporge di 9 e il calcio dritto; a riposo **di traverso sopra lo zaino** (vedi il
  dubbio sul socket in §6).
- **La bomba** (`proiettile_horokubiya`): un coccio tondo 4 × 4 × 4 a spigoli smussati di 1, nei bruni, con la
  miccia 1 × 2 × 1 accesa in cima.
- **L'automa** (`alleato_karakuri`, una figura animata: la sua scheda intera arriva con la card del sistema degli
  alleati). In breve: alto **16** (metà del base), testa 6 × 6 × 6 laccata chiara col viso dipinto, una veste a
  campana 8 × 8 × 6 che **nasconde le ruote** (non cammina: scivola, e così non servono gambe né `walk`), braccia
  2 × 5 × 2 con una piccola balestra 4 × 1 × 3, una **chiave** 1 × 4 × 3 sulla schiena. Ossa: `body`, `head`,
  `arm_l`, `arm_r`, `key`. Animazioni: `idle` (la chiave gira), `move` (scivola, la testa ondeggia), `attack`
  (alza la balestra, scatto, rinculo), `wind_down` (la chiave si ferma, la testa cade in avanti: è la sua
  «morte»). La veste è nel **colore primario dei vestiti** di chi l'ha caricata: si capisce di chi è.

### 2.7 I colori

| Parte | Colore | In tavolozza |
|---|---|---|
| Ottone (serpentina, ruote, fascia Karakuri) | giallo ottone, più freddo e chiaro dell'ocra | **manca**: domanda (§6) |
| Miccia accesa | arancio emissivo | `O` #e39a45 |
| Legno della cassa e del coccio | bruni | #765240, #674743 (campioni del riferimento) |
| Cinghie dello zaino | cuoio | `c` #462e31, `d` #5b3e40 |
| Sacchetti | stoffa | `b` #654f59, `B` #54434d |
| Fascia di Polvere Nera | nero carbone | `scuro` #473e4a (campione del riferimento) |

## 3. Paladino

### 3.1 Chi è

**Chi custodisce la soglia.** I Paladini sono arrivati da occidente con i Nani e gli Elfi, come **scorta del loro
lungo viaggio**: un ordine di cavalieri che giura di **guardare le porte**, perché ciò che sta oltre non passi.
In Sanzen hanno trovato le loro porte: gli **ingressi dei dungeon**. Si chiamano **l'Ordine della Chiave**; il
loro segno è una chiave dritta, e ognuno ne porta una al collo. In città hanno preso un vecchio santuario
abbandonato e l'hanno rimesso in piedi; i vicini, che all'inizio li guardavano storto, ora portano loro il riso.

- **Ruolo**: T/S. Regge come il Guerriero, ma con lo **scudo grande**, e **cura** chi gli sta vicino.
- **La maestra**: **Gunnvor**, una Nana dell'Ordine, l'ultima che ricorda il viaggio da occidente. Ha la barba
  intrecciata con gli anelli d'oro di ogni porta che ha tenuto (NA, `PERSONAGGI-IWABITO-NANI.md`). Insegna il
  sanzen del Paladino (§3.6) nel cortile del santuario.

### 3.2 La sagoma

**Un muro verticale.** Lo **scudo grande** a sinistra copre dal ginocchio alla spalla: di fronte il Paladino è
un **rettangolo alto**, dove il Guerriero è largo e basso.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | lo **scudo sulla schiena** (`socket_schiena`), che copre quasi tutto il dorso, e il **martello al fianco** (`socket_fianco`), testa in giù |
| In guardia | busto dritto, lo scudo **avanti a sinistra**, il martello alzato sopra la spalla destra |
| Accanto a un Guerriero | il Guerriero è **largo e basso** con la spada avanti; il Paladino è **dritto e alto** dietro lo scudo |

**L'eco occidentale** sta nell'armatura di base: una **corazza a piastre** sul petto con sopra una **sopravveste
corta** con la chiave ricamata. Il vestito è dell'equipaggiamento; il segno dell'Ordine (la **chiave al collo**,
un ciondolo 1 × 3 × 1 su un laccio) è del corpo della classe, come la fascia (CL-5): non si perde morendo.

**Lo scudo è quello del Guardiano** (PL-1): lo stesso posto dell'equipaggiamento, la stessa famiglia `shield`, lo
stesso socket (`socket_mano_secondaria`). Cambia solo il modello di partenza.

### 3.3 I modelli

**Il martello: `arma_martello_ferro` (nuovo).** Famiglia `hammer` (CL-2). Il Paladino può prendere anche le spade
(`sword`): il catalogo dice «martello o spada».

- **Misure**: lungo **14** voxel (≈ 88 cm): manico 1 × 10 × 1 fasciato per 3 in fondo, testa 3 × 3 × 5 (un lato
  piatto, l'altro a punta di 2), una ghiera 2 × 1 × 2 fra manico e testa.
- **Pivot** al centro della fasciatura, sul `socket_mano_arma`; il manico cresce lungo **−y** del pugno.
- **Tavolozza**: testa in ferro grigio, manico nei bruni, fasciatura nel **colore primario dei vestiti**.

**Lo scudo grande: `scudo_chiave` (nuovo).** Il primo scudo della famiglia `shield`.

- **Misure**: **10 × 16 × 1** (≈ 63 × 100 cm), cioè largo quanto il petto e alto dal ginocchio alla spalla; bordo
  di ferro di 1 tutto intorno (sporge di 1 sul davanti); al centro la **chiave** in rilievo, 2 × 8 × 1, in ottone.
- **Pivot** sulla cinghia del braccio, sul `socket_mano_secondaria`; lo scudo sta **davanti all'avambraccio**, a 2
  dal pugno.
- **Tavolozza**: campo nel **colore primario dei vestiti**, bordo di ferro, chiave in ottone (§2.7).

### 3.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base | un colpo di martello, un po' più lento e più forte del base | `melee_arc` + `damage` con `scale` | `attack_hammer`: martello dall'alto in giù, lo scudo resta avanti |
| **Colpo di scudo** (`shield_bash`) | una spinta con lo scudo, corta e stretta: poco danno, e il nemico colpito **colpisce meno** per qualche secondo | `melee_arc` corto + `damage` + `modifier` negativo su `damage` del bersaglio | `shield_bash`: passo avanti col piede sinistro, lo scudo spinto col peso del corpo |
| **Luce della soglia** (`threshold_light`) | una luce calda intorno: cura un po' **il Paladino e i compagni vicini** | forma `circle` sugli **alleati** (AR-2) + `heal` | `raise_light`: il martello alzato verso il cielo, la chiave al collo brilla; un cerchio di luce a terra (particelle) |

- **Il Colpo di scudo al livello 1**: è «tenere» senza aggro, coi dati di oggi.
- **Luce della soglia, provvisoria**: senza `circle`, è `self` + `heal`, una cura solo per sé. Il «S» del Paladino
  arriva davvero con AR-2.
- **Modificatori della classe** (direzione): `max_health` alto, `damage_reduction` alto (lo scudo), `damage` basso;
  velocità un po' più lenta (CL-6).

### 3.5 Pose ed espressioni

- `idle_paladin` (CL-1): dritto, lo scudo poggiato a terra davanti al piede sinistro; ogni tanto **tocca la
  chiave** al collo. A mani vuote resta dritto, il braccio sinistro piegato davanti come a reggere uno scudo.
- `run_paladin`: scudo **avanti e alto**, il martello tenuto basso e indietro; corsa pesante.
- Espressione nel Colpo di scudo: **mascella serrata**; nella Luce: **occhi chiusi**, viso sereno.

### 3.6 Le sottoclassi

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Votato** | **regge e cura** chi gli sta vicino: si mette fra i nemici e il gruppo | *Voto della soglia* (`threshold_vow`) — per qualche secondo i nemici vicini **attaccano lui**, e lui e i compagni vicini **subiscono meno** | fascia **rosa pesco** con la **mano aperta** | l'**aggro** (PL-2, lo stesso del Guardiano); la forma `circle` sugli alleati (AR-2) |
| **Giudice** | le **punizioni sacre**: fa più male ai nemici più forti | *Sentenza* (`sentence`) — un colpo di martello dall'alto che fa **molto più danno ai Veterani e ai Capi** | fascia **arancio cachi** con la **bilancia** | un `damage` che **guarda il grado del nemico** (un moltiplicatore per Veterano e Capo) |

- **Provvisori**: *Voto* senza aggro è `self` + `modifier` su `damage_reduction` (come Tenere la linea); *Sentenza*
  senza il grado è `melee_arc` + `damage` con `scale` alto e una ricarica lunga.
- **Il Votato non è il Guardiano**: il Guardiano **para** (scudo alzato, solo davanti), il Votato **protegge
  tutti intorno**. Usano lo stesso scudo e la stessa aggro.
- **Il Giudice dà senso all'evoluzione dei nemici**: un nemico che ha preso le cose di un compagno ed è salito di
  grado è proprio il bersaglio del Giudice.

### 3.7 I colori

| Parte | Colore | In tavolozza |
|---|---|---|
| Ferro (martello, bordo, piastre) | grigio acciaio | i toni dell'acciaio della spada (GA-4) |
| Chiave dello scudo e del collo | ottone | come §2.7: **manca** |
| Fascia del Votato | rosa pesco | **manca**: domanda (§6) |
| Fascia del Giudice | arancio cachi | `ocra` #ce925d (campione del riferimento) |

## 4. Negromante

### 4.1 Chi è

**Chi parla coi morti senza averne paura.** In occidente i Negromanti erano cacciati dalle città. Arrivati con i
Nani e gli Elfi, hanno trovato in Sanzen una gente che **una volta l'anno accende le lanterne per riportare a
casa i suoi morti**: qui nessuno li ha cacciati. Li chiamano **i custodi delle lanterne**. I dungeon sono pieni di
morti che non trovano la strada (soldati di guerre dimenticate, viandanti, mostri), e il Negromante li **usa** e
poi li **accompagna** a riposare. La sua **lanterna** brucia di una fiamma verde, il fuoco fatuo, che non scalda.

- **Ruolo**: D/C. Colpisce da lontano con la fiamma e indebolisce chi gli sta davanti; **paga con la sua vita**
  per colpire più forte.
- **Non sente i morti del gruppo**: quella è dei Nekomata (NK-1, NK-8). Il Negromante usa **i morti del dungeon**,
  non i compagni.
- **La maestra**: **Maelis**, un'Elfa che ricorda i nomi di tutti i morti che ha accompagnato e li canta a bassa
  voce (gli Elfi «ricordano le canzoni di chi non c'è più», `PERSONAGGI-KODAMA-ELFI.md`). Insegna il sanzen del
  Negromante (§4.6) nel cimitero della città, fra le lanterne di pietra.

### 4.2 La sagoma

**Una luce al fianco.** La **lanterna** nella sinistra, tenuta bassa e avanti, è la cosa che si vede per prima, di
giorno e di notte. Il grimorio nella destra è piccolo e scuro.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | la **lanterna accesa** che pende dalla sinistra e il **grimorio** appeso al fianco destro con la catena (`socket_fianco`) |
| In guardia | busto un po' curvo, la lanterna **alzata avanti** all'altezza della spalla, il grimorio aperto sulla destra |
| Accanto all'Artificiere | tutti e due curvi; l'Artificiere ha una **massa dietro** (lo zaino), il Negromante una **luce davanti** |

**La lanterna è un modulo del grimorio** (come la faretra): sparisce se il grimorio non c'è. Fuori dal
combattimento la lanterna **resta accesa in mano**: è la guardia della classe, ed è anche una luce.

### 4.3 I modelli

**Il grimorio: `arma_grimorio` (nuovo).** Famiglia `grimoire` (CL-2).

- **Misure**: **5 × 6 × 2**; copertina che sporge di 1 sulle pagine (3 × 5 × 2, color carta); una **fibbia**
  1 × 2 × 1 in ottone; una **catena** di tre anelli 1 × 1 × 1 dal dorso alla cintura (solo a riposo).
- **La copertina davanti è un osso** (`book_cover`, pivot sul dorso, ruota intorno a y): si apre nel lancio.
- **Pivot** al centro del dorso, sul `socket_mano_arma`.
- **Tavolozza**: copertina in cuoio scuro (`c`/`d`), pagine color carta (`e` #cdb9b3), fibbia in ottone.

**La lanterna: `mod_lanterna` (nuovo).** Una lanterna di ferro occidentale, con la fiamma che viene da qui.

- **Misure**: gabbia **3 × 5 × 3** di ferro (gli spigoli pieni, le facce vuote), un tetto a punta 3 × 1 × 3 e un
  anello 1 × 2 × 1 in cima; dentro la **fiamma** 1 × 2 × 1 in **verde emissivo** (`G` #9ac563, `H` #8eb95c in punta).
- **La lanterna è un osso** (`lantern`, pivot sull'anello, sul `socket_mano_secondaria`): **dondola** a pendolo
  quando cammina e corre, e si alza nel lancio. Niente scala: la fiamma «trema» spostandosi di 1, non crescendo.
- **Tavolozza**: ferro scuro (`k` #3d303c dove è cavo), fiamma verde emissiva.

### 4.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base: **Fuoco fatuo** (`wisp_bolt`) | una **fiammella verde** che parte dalla lanterna verso il mirino | `projectile` (SNZ-20) + `damage` | `cast_lantern`: il grimorio si apre, la lanterna avanza di scatto e la fiamma parte |
| **Freddo della tomba** (`grave_chill`) | un soffio gelido corto e largo davanti: poco danno, e i nemici **colpiscono meno** per qualche secondo (con SNZ-115 anche **più lenti**) | `melee_arc` corto e largo + `damage` + `modifier` negativo su `damage` dei nemici; poi sulla velocità | `grave_chill`: la lanterna spazzata a mezzaluna bassa davanti, il fiato che si vede (particelle) |
| **Patto di sangue** (`blood_pact`) | si toglie **un po' di vita** e per qualche secondo **colpisce più forte** | `self` + `damage` (su di sé) + `modifier` su `damage` | `blood_pact`: si stringe il palmo destro sulla fibbia del grimorio, piega la testa; la fiamma diventa più alta per un attimo (si sposta di 1 in su) |

- **Freddo della tomba al livello 1**: il controllo della classe, coi dati di oggi.
- **Patto di sangue** si fa coi dati di oggi (con `self` il `damage` va a chi lo usa). Un dubbio per il Game
  designer: il Patto **non deve poter uccidere** chi lo usa (§6).
- **Il drenaggio non è nella classe di base**: è del Mietitore.
- **Modificatori della classe** (direzione): `max_health` basso, `damage` medio; velocità normale.

### 4.5 Pose ed espressioni

- `idle_necromancer` (CL-1): un po' curvo, la lanterna alzata a guardare nel buio; ogni tanto **gira una pagina**
  col pollice. A mani vuote il braccio sinistro resta piegato avanti, come a reggere una luce.
- `run_necromancer`: corsa curva e leggera, la lanterna tenuta **stretta al petto** perché non sbatta, il
  grimorio sotto il braccio destro.
- Espressione nel Fuoco fatuo: **sguardo fisso**, bocca chiusa; nel Patto di sangue: **occhi chiusi e denti
  stretti**, poi un mezzo **sorriso**.

### 4.6 Le sottoclassi

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Signore delle Ossa** | gli **scheletri** dei soldati dimenticati si alzano e combattono per lui | *Alzati* (`raise_skeleton`) — dalla lanterna esce uno scheletro che combatte per qualche secondo, poi si sbriciola | fascia **verde acqua** (il fuoco fatuo, fra il verde del Lanciere e il blu del Guardiano, più chiaro di tutti e due) col **teschio** | il **sistema degli alleati** (AR-1); il modello `alleato_scheletro` |
| **Mietitore** | la **falce**: prende la vita dei nemici e li maledice | *Raccolto* (`harvest`) — un colpo di falce a mezzaluna che **cura il Negromante** di una parte del danno fatto; *Marchio* (`mark`) — una fiammella che fa sì che il nemico colpito **subisca di più** per qualche secondo | fascia **viola lavanda** con la **falce** | il **drenaggio** (§1); l'arma `arma_falce`. Il *Marchio* si fa già: `projectile` + `modifier` negativo su `damage_reduction` del bersaglio |

- **Provvisori**: *Raccolto* senza drenaggio è `melee_arc` + `damage`, senza cura. *Alzati* non ha una versione
  provvisoria: il Signore delle Ossa esce col sistema degli alleati, come il Karakuri.
- **La maledizione non è un sistema nuovo**: è un `modifier` negativo sul nemico, come la Freccia che azzoppa.
- **Lo scheletro** (`alleato_scheletro`, una figura animata: la sua scheda intera arriva con la card del sistema
  degli alleati). In breve: **le ossa e le misure del base** (36, lo scheletro comune), così usa le **animazioni
  comuni** e costa poco; arti sottili 2 × 2 dentro le giunture 3 × 2 × 3 del base, gabbia del petto a strisce
  alterne piene e vuote, teschio 7 × 7 × 7 con le orbite quasi nere e un punto di **verde emissivo** in ognuna; in
  testa un **cappello da fante di coccio rotto** (*jingasa*), 9 × 2 × 9 con un'intaccatura: l'eco orientale. Si
  spegne con `death`, poi si sbriciola (particelle) senza lasciare corpo.
- **`arma_falce`** (Mietitore, famiglia `scythe`, a due mani): asta **30** (≈ 1,9 m, poco meno di chi la porta),
  sezione 1 × 1, due prese fasciate; lama **12** voxel in tre tratti curvi, sezione 1 × 3, che esce
  perpendicolare in cima. **La lanterna pende dalla cima della falce**, appesa all'attacco della lama: col
  Mietitore la sagoma diventa **una falce alta con una luce in cima**. A riposo la falce va sul `socket_arma_riposo`
  (schiena), lama in alto.

### 4.7 I colori

| Parte | Colore | In tavolozza |
|---|---|---|
| Fiamma della lanterna, occhi dello scheletro | verde emissivo | `G` #9ac563, `H` #8eb95c |
| Copertina del grimorio | cuoio | `c` #462e31, `d` #5b3e40 |
| Pagine, ossa dello scheletro | chiaro | `e` #cdb9b3, `D` #c1ada8; cavità `g` #7a5d5c, orbite `k` #3d303c |
| Fascia del Signore delle Ossa | verde acqua | **manca**: domanda (§6) |
| Fascia del Mietitore | viola lavanda | `lavanda` #978ea1 (campione del riferimento) |

## 5. Che cosa serve, in pratica

**Con i dati di oggi (e SNZ-20 per `projectile`)** si fanno le tre classi di base, salvo la **Luce della soglia**
(provvisoria: cura solo sé):

1. **Game designer**: i numeri delle nove abilità di base e dei modificatori di classe; le tre classi in
   `classi.json`; le famiglie `firearm`, `hammer`, `shield`, `grimoire`, `scythe` (CL-2); le armi di partenza in
   `oggetti.json`.
2. **Voxel artist**: `arma_bajozutsu` (osso `serpentine`), `mod_zaino_ingranaggi` (ossa `gear_*`),
   `arma_martello_ferro`, `scudo_chiave`, `arma_grimorio` (osso `book_cover`), `mod_lanterna` (osso `lantern`), il
   ciondolo della chiave; le animazioni `idle_*` e `run_*` delle tre classi, `shoot_gun`, `shoot_hip`,
   `throw_powder`, `attack_hammer`, `shield_bash`, `raise_light`, `cast_lantern`, `grave_chill`, `blood_pact`.
3. **Architetto**: il socket della seconda cosa sulla schiena (§6); dove sta lo scudo rispetto al
   `socket_mano_secondaria`; la luce della lanterna (se è una luce del motore o solo emissiva).
4. **Developer Godot**: mostrare i moduli che dipendono dall'arma (zaino, lanterna), come la faretra; le ossa
   degli oggetti che si muovono nelle animazioni della classe.

**Dopo, con i sistemi condivisi (§1)**:

| Sistema | Classi che lo aspettano |
|---|---|
| **Alleati** (AR-1, `summon`) | Karakuri, Signore delle Ossa, Cacciatore, Evocatore di shikigami |
| **Forma `circle`** (AR-2) | Polvere Nera, Luce della soglia, Votato, Lanciere, Miko, Taiko |
| **Aggro** (PL-2, `taunt`) | Votato, Guardiano |
| **Posto dello scudo** (PL-1) | Paladino (tutto), Guardiano |
| **Danno per grado del nemico** | Giudice |
| **Drenaggio** | Mietitore |

## 6. Dipendenze e domande

| Che cosa | Aspetta |
|---|---|
| Colpo di miccia, Fuoco fatuo, Marchio, Horokubiya provvisoria | SNZ-20 (`projectile`) |
| Il Paladino intero | il posto dello scudo (la stessa card del Guardiano) |
| Freddo della tomba che rallenta; velocità delle classi | SNZ-115 |
| Prova delle sottoclassi | SNZ-133 (manichino) e SNZ-52 (sottoclassi) |

**Domande** (con la mia proposta):

1. **Tre colori nuovi** per la tavolozza (STILE-VOXEL §4.1): **ottone** (giallo freddo e chiaro, per le parti di
   metallo giallo e la fascia Karakuri), **rosa pesco** (fascia del Votato), **verde acqua** (fascia del Signore
   delle Ossa). Proposta: entrano in tavolozza col primo modello che li usa; i valori li sceglie il Voxel artist
   accanto ai campioni del riferimento.
2. **Due cose sulla schiena**: lo zaino (`socket_schiena`) e l'archibugio lungo di Polvere Nera (o la falce, se un
   Mietitore avesse lo zaino: non succede, le classi sono diverse). Proposta: quando c'è lo zaino, l'arma lunga a
   riposo va **di traverso sopra lo zaino**, su un socket dello zaino (`socket_arma_riposo` del modulo, che vince su
   quello del corpo). Lo decide l'architetto (PA-R5).
3. **Il Patto di sangue non uccide**: proposta, il danno su di sé si ferma a 1 di vita. È una regola del Game
   designer (e forse un parametro del `damage`).
4. **Le fasce sono tante**: con undici classi le sottoclassi sono **ventitré**, e le tinte che si distinguono da
   lontano sono una decina. Proposta: la fascia si distingue per **colore e simbolo insieme**; i colori di questa
   scheda sono scelti fra quelli non ancora usati (rosso, blu, verde, bianco, marrone), ma altre schede scritte
   in parallelo possono averne preso qualcuno: da confrontare quando sono tutte sul tavolo.
5. **Lo scudo del Paladino al Guardiano**: se il Paladino esce **prima** del Guardiano, la card dello scudo viene
   con lui e il Guardiano la riusa (PL-1).

## 7. Che cosa non cambia

Le classi della MVP e le loro abilità, l'inventario a due posti finché non arriva lo scudo, le animazioni comuni,
le regole CL-1 … CL-6. Le abilità sono **dati** (E-1): nessun codice dipende dai loro nomi.

## 8. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **AR-1** | **Un solo sistema degli alleati** (`summon`): padrone, segue, attacca il nemico colpito dal padrone, durata, tetto, si spegne senza corpo. Lo usano Karakuri, Signore delle Ossa, Cacciatore ed Evocatore |
| **AR-2** | **Una forma `circle`**: un cerchio intorno a sé o dove arriva il proiettile, con il filtro nemici / alleati / tutti. Provvisoria per i nemici intorno: `melee_arc` a 360° |
| **AR-3** | **Artificiere**: artigiano dell'archibugio a miccia e delle bambole meccaniche, D/C, schiena quadrata con lo **zaino d'ingranaggi** (modulo dell'arma); maestro **Bunzō** (Tanuki) |
| **AR-4** | L'arma di base è l'archibugio corto **`arma_bajozutsu`** (14 voxel, serpentina su un osso); l'archibugio lungo **`arma_tanegashima`** (22) è di **Polvere Nera** |
| **AR-5** | Abilità: **Colpo di miccia** (base, lento e forte), **Pallettoni** (livello 1, corto e largo), **Polvere di lampo** (i nemici colpiscono meno); nessun effetto nuovo |
| **AR-6** | Sottoclassi: **Karakuri** (*Bambola da guardia*, fascia giallo ottone con l'ingranaggio; aspetta AR-1) e **Polvere Nera** (*Horokubiya*, fascia nero carbone con la bomba; aspetta AR-2) |
| **PL-1** | Lo **scudo del Paladino è quello del Guardiano**: stesso posto dell'equipaggiamento, famiglia `shield`, `socket_mano_secondaria`. Il Paladino esce con lo scudo o non esce |
| **PL-2** | **Un solo sistema dell'aggro** (`taunt`, nemici che scelgono chi attaccare con un peso), condiviso col Guardiano |
| **PL-3** | **Paladino**: l'**Ordine della Chiave**, venuto da occidente come scorta di Nani ed Elfi, custodisce gli ingressi dei dungeon; T/S, un muro verticale dietro lo **scudo grande**; la chiave al collo è del corpo; maestra **Gunnvor** (Nana) |
| **PL-4** | Armi: **`arma_martello_ferro`** (14 voxel, famiglia `hammer`; può prendere anche le spade) e **`scudo_chiave`** (10 × 16 × 1) |
| **PL-5** | Abilità: **Colpo di scudo** (livello 1, il nemico colpisce meno) e **Luce della soglia** (cura sé e i compagni vicini; provvisoria: solo sé) |
| **PL-6** | Sottoclassi: **Votato** (*Voto della soglia*: aggro e meno danno a chi è vicino; fascia rosa pesco con la mano aperta) e **Giudice** (*Sentenza*: più danno ai Veterani e ai Capi; fascia arancio cachi con la bilancia) |
| **NG-1** | **Negromante**: i **custodi delle lanterne**, venuti da occidente, accolti in Sanzen dove i morti si onorano; usano **i morti del dungeon**, non sentono i compagni caduti (quello è dei Nekomata, NK-8); D/C; maestra **Maelis** (Elfa) |
| **NG-2** | La sagoma è **la lanterna accesa** a sinistra (`mod_lanterna`, fiamma verde emissiva, su un osso che dondola), modulo dell'**`arma_grimorio`** (5 × 6 × 2, copertina su un osso) |
| **NG-3** | Abilità: **Fuoco fatuo** (base, `projectile`), **Freddo della tomba** (livello 1, i nemici colpiscono meno, poi anche più lenti), **Patto di sangue** (vita in cambio di danno, non uccide); nessun effetto nuovo |
| **NG-4** | Sottoclassi: **Signore delle Ossa** (*Alzati*: uno scheletro sulle ossa del base, col *jingasa* rotto; fascia verde acqua col teschio; aspetta AR-1) e **Mietitore** (*Raccolto* col drenaggio, *Marchio* coi dati di oggi; la **falce** di 30 voxel con la lanterna appesa in cima; fascia viola lavanda con la falce) |
