# Scheda — Cuoco e Contadino

> **Correzioni da `PERSONAGGI-JOB-INSIEME.md`:** JI-1 (il latte di capra dell'Allevatore è un materiale che entra nei pasti); JI-3 (il Contadino dà anche il **mangime**, crusca di riso, all'Allevatore; ogni materiale ha un ripiego); JI-6 (`socket_cappello_schiena` e `mod_bocca_soffio` comuni).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Seconda scheda dei job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5), sul modello di `PERSONAGGI-FABBRO-ALCHIMISTA.md` (approvata il 14/12/2026).
> Cuoco (`cook`, la **Cucina**) e Contadino (`farmer`, i **Campi**) vengono **dopo la MVP** (RF-11): oggi non hanno
> né una voce in `gioco/dati/job.json` né una card. Li metto in una scheda sola perché sono legati: il Contadino
> coltiva, il Cuoco cucina. Questa scheda dà al Game designer e al Voxel artist la **fantasia** di ogni job, il
> **segno sul corpo**, il **gesto del lavoro**, **l'aspetto di ciò che si produce** e una **proposta di ricette e di
> colture**. I **numeri** sono indicativi: li decide il Game designer. Valgono le regole comuni **JB-1 … JB-6**
> della scheda modello, che qui non riscrivo. Le decisioni sono **CU-1 … CU-7** (Cuoco) e **CO-1 … CO-7**
> (Contadino), in §7.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| I due job | **non ci sono**: `job.json` ha solo `blacksmith` e `alchemist` | `job.json`, RF-11 |
| Strutture e ricette | `strutture.json` e `ricette.json` sono vuoti | SNZ-26, SNZ-27 |
| Cibo e raccolto | **nessuno**: niente semi, riso, carne o pesce; oggetti di oggi: `iron_ore`, `healing_potion`, `iron_sword`, `short_bow`, `leather_armor` | `oggetti.json` |
| Gli effetti | `damage`, `heal`, `modifier` a tempo (in secondi) su `max_health`, `damage`, `damage_reduction` | `ModifierEffectDef`, `StatId` |
| Un oggetto che si usa | porta solo **`heal`** (la pozione); non porta un elenco di effetti | `ItemDef` |
| Il tempo | calendario a giorni con giorno e notte; il tempo scorre solo a partita aperta; ciò che è giornaliero ascolta `DayStarted` | D-23, RF-30, RF-33, ARCHITETTURA |
| Ricrescita | i nodi di risorse ricrescono dopo qualche giorno; i Kodama li fanno ricrescere prima | RF-62, KD-1 |
| Morte | si perde tutto ciò che si ha addosso | D-05 |
| La città | nessun mercante di cibo o di semi (`mercanti.json` vuoto) | SNZ-30 |
| L'acqua | **non c'è** (niente pesca, niente risaie) | KP-1 |
| Il socket del cappello sulla schiena | **c'è già nel disegno**: `socket_cappello_schiena`, che ogni corpo mette dove vuole | PA-R5 |

## 1. Le regole comuni

Valgono **JB-1 … JB-6** (`PERSONAGGI-FABBRO-ALCHIMISTA.md` §1). Per questi due job le leggo così:

- **JB-1**: il Cuoco cresce coi **piatti rari**, il Contadino coi **semi rari**. Nessun livello.
- **JB-2**: i segni sono moduli sui socket. Il cappello di paglia usa `socket_cappello_schiena` (PA-R5): non è
  nell'elenco di JB-2, ma è un socket del **corpo** come gli altri. Propongo di aggiungerlo all'elenco (CO-2).
- **JB-3**: gli attrezzi stanno nella struttura: il coltello sul tagliere, la zappa nel recinto del campo.
- **JB-4**: la Cucina fa **fumo e vapore**; i Campi fanno **polvere e gocce**. In più i Campi mostrano la
  **crescita delle piante**: si vede da lontano che cosa sta maturando (CO-5).
- **JB-5**: la città vende il piatto semplice, il Cuoco quello rifinito. Per il raccolto non serve: un daikon è un
  daikon.

## 2. Cuoco

### 2.1 Chi è

**Chi tiene acceso il fuoco.** Il Cuoco di Sanzen non è un cuoco di palazzo: è chi accende il fornello del campo
base all'alba della spedizione. Prima di partire il gruppo si siede, mangia, e scende nel dungeon più forte.
Nessuno parte a stomaco vuoto.

- **Chi lo sceglie**: chi vuole **preparare il gruppo** prima della battaglia, senza combattere meglio lui.
- **In città**: un **banco del cibo** (*yatai*) vende l'onigiri semplice. Il cuoco del banco è il maestro del job,
  quando ci saranno i maestri dei job.

### 2.2 Il segno: la fascia in fronte

Sul catalogo: «fascia bianca in fronte». È la *hachimaki* di chi lavora al fuoco. In voxel:

- **La fascia** `mod_testa_hachimaki` (nuovo), sul socket `cappello`. È un guscio **12 × 2 × 12** che gira attorno
  alla testa all'altezza della fronte, **sopra gli occhi e sotto la cima** (y 6-7 della testa, cioè da −2 a −1 dal
  socket). Sporge di **2**: lo strato dei capelli sta sotto. Sulle teste calve si vede piena.
- **Il nodo dietro**: un blocco 2 × 2 × 1 al centro della nuca, con **due code** 1 × 3 × 1 che scendono storte, una
  più lunga dell'altra. È ciò che si vede **di spalle**, in terza persona.
- **Tavolozza**: bianco stoffa **#ece7dc** (campo base, fiori bianchi 3) per 2 voxel su 3, **#d6d0c6** (fiori
  bianchi 2) per il terzo e per il nodo. Nessun disegno sopra.
- **Le razze**: la testa è la stessa in tutte le taglie (PA §3), quindi un file solo. Le corna dei Kijin e le
  orecchie in cima dei Kitsunebito e dei Tanuki stanno **sopra** la fascia: non la toccano. Le orecchie sul
  fianco (umane, a punta, lunghe) la attraversano: serve un foro. Lo script dei copricapi (PA-R2) oggi guarda
  solo la **cima**: gli chiedo di togliere anche le orecchie sul fianco, una scatola in più.
- **Sotto un copricapo**: la fascia **si nasconde**, come la foglia del Tanuki e il piatto del Kappa (PA §3).
  Restano fuori le due code del nodo, se il copricapo lascia libera la nuca.

### 2.3 Il gesto: `work_cook`

- Il Cuoco sta **al tagliere**, sul bancone (`amb_bancone`, c'è già), col fornello (*kamado*) alla sua destra.
- **Primo tempo**: prende il **coltello** con la destra e **taglia** tre volte, colpi corti e veloci; la sinistra
  tiene fermo il pezzo con le dita piegate.
- **Secondo tempo**: si gira verso il fornello, prende le **bacchette lunghe** e **gira** nella pentola, in piccoli
  cerchi. La pentola fa **vapore**, il fornello **fumo** dal comignolo (JB-4).
- **Quando il piatto è pronto**: **assaggia** dalla punta delle bacchette, annuisce una volta, poi **porge il
  piatto con due mani** con un piccolo inchino.
- **Modelli nuovi**: `amb_kamado` (fornello d'argilla a due fuochi, con la pentola di ferro sopra),
  `amb_tagliere` (6 × 1 × 4), `amb_coltello_cucina` (8: lama 5 × 1 × 2, manico 3) e `amb_bacchette_lunghe`
  (10 × 1 × 1, due). Coltello e bacchette stanno sul tagliere quando nessuno lavora.

### 2.4 Che cosa fa: le ricette (proposta per il Game designer)

Il Cuoco fa **pasti**: un piatto che si mangia **prima** della spedizione e vale **per tutta la spedizione**. Tutti
usano il `modifier` di oggi, su `max_health`, `damage_reduction` e `damage`. I valori sono indicativi (la vita di
base è 100, `leather_armor` toglie 2 al danno, `iron_sword` ne fa 6).

| Ricetta | Che cosa fa (indicativo) | Con che cosa si fa | Aspetto (JB-5: diverso da quello della città) |
|---|---|---|---|
| **Onigiri del viandante** | `max_health` +15 | riso (Contadino o città), sale (città) | **due** triangoli di riso (#ece2c2, #d8cba6) con la fascia d'alga (#2e3b2b), avvolti in una **foglia di bambù** (#5f6e45, #78804e) legata con lo spago (#cdb99a). In città: un triangolo solo, nudo |
| **Zuppa di miso e daikon** | `damage_reduction` +1 | daikon (Contadino o città), pasta di miso (città) | **ciotola laccata col coperchio**, nera fuori (#2e3440) e rossa dentro (#8a3634), 3 × 2 × 3. In città: ciotola di legno (#9f6e45) senza coperchio |
| **Spiedini alla brace** | `damage` +1 | carne (dai mostri, **dopo**), daikon | tre stecchi di bambù (#c39362) con i pezzi bruniti (#874835, #5a2f26), su un piattino. In città non si vende |
| **Bentō della spedizione** | `max_health` +10 **e** `damage_reduction` +1 | riso, daikon, miso, più un ingrediente raro (JB-1) | scatola laccata a due piani (#2e3440, #8a3634) avvolta in un **fazzoletto** (*furoshiki*) nel **colore primario dei vestiti** di chi l'ha cucinato. Solo del Cuoco |

- **Due ricette subito, due dopo.** Onigiri e zuppa si fanno coi raccolti del Contadino o con ciò che la città
  vende. Gli spiedini aspettano la **carne** dai mostri; il bentō aspetta un **ingrediente raro** (proposta: un
  fungo dei nodi della regione, che il Game designer sceglie).
- **Il nastro delle pozioni non serve qui**: un piatto si riconosce dalla forma (triangolo, ciotola, stecchi,
  scatola). Ognuno ha **una forma diversa** proprio per questo.
- **Il pesce** (che il catalogo nomina) arriva solo con l'acqua (KP-1). Allora i Nekomata avranno un piatto loro.

### 2.5 Pasto, tè e pozione: tre cose diverse

Il pasto del Cuoco, il tè del Maestro del tè e la pozione dell'Alchimista danno tutti un aiuto. Non devono
pestarsi i piedi. Propongo questa divisione (CU-3):

| | **Pasto** (Cuoco) | **Tè** (Maestro del tè) | **Pozione** (Alchimista) |
|---|---|---|---|
| Per chi | **chi lo mangia**, uno solo | **tutto il gruppo** presente, con una tazza a testa | chi la beve |
| Dove | **fuori dal dungeon**: al campo base o in città | nella **Casa del tè** | **ovunque**, anche in combattimento |
| Quanto dura | **una spedizione** | da decidere con la sua scheda | **poco**, o subito (la cura) |
| Che cosa tocca | il **corpo**: vita massima, difesa, un poco di danno | **mai** vita massima e difesa; il resto lo propone la sua scheda (ricariche, velocità, rapporti con gli NPC) | la cura subito, la forza per poco |
| Quanti insieme | **un pasto alla volta**: il nuovo prende il posto del vecchio | si somma al pasto | si somma |

- **Il pasto non cura.** La cura è dell'Alchimista (Decotto di cura, FA-7).
- **Il pasto non si mangia nel dungeon.** Il piatto si può portare (lo si perde morendo, D-05), ma si mangia solo
  fuori. Nel dungeon si beve, non si mangia.
- **Il danno**: gli Spiedini (+1 per tutta la spedizione) e il Tonico del bue (FA-7, di più ma per poco) toccano
  la stessa statistica. Restano diversi per durata e per dove si usano. Se si sommano lo decide il Game
  designer; la mia proposta è **sì**.
- **Il gesto di mangiare** sarà comune a tutti, come quello di bere (FA §3.5): chi ha il job non mangia meglio,
  cucina meglio.

### 2.6 Pose ed espressioni

- Mentre taglia: **sopracciglia basse e bocca stretta**, concentrato. Al vapore, **chiude un occhio**.
- All'assaggio: **occhi chiusi** e un **sorriso**; poi il cenno del capo.
- Nessuna posa in combattimento: il job non tocca la classe (C-3 del catalogo).

## 3. Contadino

### 3.1 Chi è

**Chi lavora la terra del campo base.** Il Contadino di Sanzen semina **prima** di partire e raccoglie **al
ritorno**: è l'unico job che lavora anche mentre il gruppo è nel dungeon. Coltiva per gli altri: riso e daikon
per il Cuoco, erbe per l'Alchimista, foglie di tè per il Maestro del tè.

- **Chi lo sceglie**: chi vuole **dare da lavorare agli altri** e tenere il ritmo dei giorni. In un gruppo senza
  Cuoco, Alchimista o Maestro del tè vende il raccolto in città.
- **In città**: un **negozio di semi** (o il banco del cibo, se basta un mercante) vende i semi comuni e il raccolto
  semplice. Il venditore è il maestro del job, quando ci saranno.

### 3.2 Il segno: il cappello di paglia sulla schiena

Sul catalogo: «cappello di paglia appeso alla schiena». È il *kasa* conico, portato dietro quando non serve. In
voxel, **due moduli**:

- **Il cappello** `mod_cappello_paglia` (nuovo), su `socket_cappello_schiena` (PA-R5). Un cono basso visto da
  dietro: un disco ottagonale **10 × 10** (largo quanto il petto) con la punta verso l'esterno, a gradini: anello
  esterno 10 × 10 × 1, poi 6 × 6 × 1, punta 2 × 2 × 1. **Profondo 3** in tutto.
- **Il cordino** `mod_busto_cordino` (nuovo), sul socket `busto`: un cordino largo 1 che scende dal collo a «V»
  sul petto e fa un nodo piccolo (2 × 1 × 1) sotto la gola. Così il segno si legge **anche di fronte**, e anche
  quando qualcosa copre la schiena.
- **Tavolozza**: paglia **#cfb25c** (campo base, steli 5) per 2 voxel su 3 e **#b69a49** (steli 4) per il terzo;
  gli **anelli dell'intreccio** e il bordo in **#948640** (steli 3); il cordino in **#653f28** (casa, cuoio 2) con
  il nodo in **#4d2f1e** (cuoio 1).
- **Dove sta nelle razze**: lo dicono già le loro schede. Sopra il bordo del guscio nei Kappa, fra le ali al collo
  nei Tengu, sopra la coda nei Tanuki (PA-R5). Nel corpo base: alle scapole, il centro a metà del petto.
- **Con qualcosa sulla schiena** (tamburo del Taiko, zaino dell'Artificiere, scudo del Paladino su `socket_schiena`;
  l'arma lunga su `socket_arma_riposo`): il cappello sta **sotto**, contro la schiena, e l'oggetto lo copre. Ne
  spuntano i bordi, e resta il cordino sul petto. Va provato nel foglio dei manichini (C2): se un socket della
  schiena sta a meno di 3 dal dorso, il cappello scende ai lombi (CO-3).

### 3.3 Il gesto: `work_farm`

- Il Contadino sta **in piedi su una parcella** dei Campi. La zappa (*kuwa*) è appoggiata al recinto di bambù, il
  secchio (*oke*) col mestolo (*hishaku*) a un angolo.
- **Semina**: prende la **zappa** con due mani, la alza sopra la spalla e **zappa tre volte** in avanti. A ogni
  colpo, **polvere di terra** (JB-4). Poi prende il mestolo dal secchio e **annaffia** con un gesto ad arco:
  **gocce**.
- **Raccolta**: si china, **tira su** il raccolto con due mani, si raddrizza e si **asciuga la fronte**
  con l'avambraccio.
- **Modelli nuovi**: `amb_zappa` (12: manico 1 × 10 × 1, lama 3 × 1 × 2 ad angolo), `amb_secchio` (4 × 4 × 4,
  doghe di legno con due cerchi) e `amb_hishaku` (9, bambù, con la coppa 2 × 2 × 2). Diverso dal mestolo
  dell'Alchimista (FA-6): quello è di legno pieno e senza coppa.
- **Annaffiare è solo un gesto**: nella prima versione le piante **non chiedono acqua ogni giorno**. Niente
  faccende da fare quando non si gioca (CO-6).

### 3.4 Che cosa fa: le colture (proposta per il Game designer)

Il Contadino **semina un seme** in una parcella e, dopo **qualche giorno di gioco**, raccoglie. Ogni raccolto
rende anche **qualche seme**, per ripiantare. I giorni sono indicativi.

| Coltura | Per chi | Giorni (indicativo) | Aspetto della pianta matura |
|---|---|---|---|
| **Riso di montagna** | Cuoco (onigiri, bentō) | 4 | ciuffo alto 6 di steli (#74733a, #948640) con le spighe piegate (#cfb25c, #e8d084). Riso **di terra asciutta**: non chiede la risaia, che vorrebbe l'acqua |
| **Daikon** | Cuoco (zuppa, spiedini, bentō) | 2 | rosetta di foglie larghe (#3b7a41, #4f9a4e) e la **spalla bianca** della radice che esce dalla terra (#ece7dc) |
| **Yomogi coltivato** | Alchimista (Decotto di cura) | 2 | cespuglio basso di foglie frastagliate (#4f9a4e) col rovescio grigio-verde (#758f52) |
| **Cespuglio del tè** | Maestro del tè | 5 la prima volta, poi ogni 2 | cespuglio squadrato di foglie scure e lucide (#2c5b34, #3b7a41) coi germogli chiari in cima (#b6dc45). **Non si toglie**: si pianta una volta e si coglie più volte |

- **Lo yomogi è lo stesso oggetto** dello yomogi selvatico (FA-8): l'Alchimista non cambia ricetta. Il campo ne dà
  **di più e senza cercarlo**.
- **Ogni raccolto ha un ripiego** (D-36): il riso e il daikon si comprano in città, lo yomogi e il tè si trovano
  nei nodi della regione. Nessun job **dipende** dal Contadino: con lui va **meglio** (CO-4).
- **I semi**: quelli comuni in città, quelli rari (JB-1) nella regione o nel dungeon. Proposta per dopo: semi
  che danno un raccolto **di qualità**, per i piatti e le pozioni più forti.
- **Il cetriolo** dei Kappa (la loro scheda lo nomina) può essere la quinta coltura, quando servirà.

### 3.5 La crescita nel tempo: il sistema nuovo

Questo è ciò che il Contadino chiede di nuovo al gioco. Le altre strutture trasformano **subito** i materiali
(SNZ-27); i Campi **aspettano i giorni**.

- **A (consigliata) — Crescita a giorni.** Una parcella ricorda il seme e il giorno della semina. A ogni nuovo
  giorno (`DayStarted`) la pianta passa allo **stadio** dopo: **germoglio, pianta, matura**. Matura, si
  raccoglie. Il tempo scorre solo a partita aperta (D-23), e la parcella va nel salvataggio. È lo stesso tipo di
  timer della ricrescita dei nodi (RF-62).
- **B (ripiego) — I Campi come le altre strutture.** Seme dentro, raccolto fuori, subito. Costa quasi niente, ma
  il Contadino perde ciò che lo distingue: il ritmo «semino prima, raccolgo al ritorno». **Sconsigliata.**

### 3.6 Pose ed espressioni

- Mentre zappa: **guance gonfie**, il fiato trattenuto; a ogni colpo la bocca si apre un poco.
- Alla raccolta: **sorriso largo e occhi a mezzaluna**, il raccolto alzato all'altezza del petto.
- Nessuna posa in combattimento (C-3).

## 4. I legami con gli altri job e con le razze

| Da | A | Che cosa | Nota |
|---|---|---|---|
| Contadino | Cuoco | riso, daikon | il ripiego è la città |
| Contadino | Alchimista | yomogi | il ripiego sono i nodi della regione (FA-8) |
| Contadino | Maestro del tè | foglie di tè | il ripiego sono i nodi; la sua scheda dirà quante ricette ne chiedono |
| Allevatore | Cuoco | uova (dopo) | una ricetta in più quando ci sarà la Stalla |
| Mostri | Cuoco e Conciatore | carne e pelli | dalla stessa caccia, materiali diversi: nessuno toglie niente all'altro |
| Kodama | Contadino | le colture di un Kodama crescono prima | lo dice già KD-1 («quando arriveranno i Campi») |
| Nani | Cuoco e Contadino | Cucina e Campi costano meno materiali | NA-1, nessun cambio |

**I conflitti che vedo, e come li risolvo:**

1. **Pasto e tè**: risolto in §2.5. Il pasto è **di uno, del corpo, fuori dal dungeon, per una spedizione**; il tè è
   **del gruppo** e non tocca vita massima e difesa. Si sommano. Va scritto anche nella scheda del Maestro del tè.
2. **Pasto e pozione**: il pasto non cura e non si mangia nel dungeon. Il danno si tocca in tutti e due, ma per
   tempi diversi (§2.5).
3. **La schiena**: il cappello di paglia divide la schiena con tamburo, zaino, scudo e arma a riposo (§3.2, CO-3).
4. **La testa**: la fascia del Cuoco sta sul socket `cappello` coi capelli, e si nasconde sotto i copricapi (§2.2).

## 5. Che cosa serve, in pratica

1. **Game designer**: i numeri dei quattro pasti e delle quattro colture; gli oggetti nuovi in `oggetti.json`
   (riso, daikon, sale, pasta di miso, i semi, i quattro piatti, poi carne e un ingrediente raro); dove si
   trovano i semi; i mercanti di cibo e di semi in città.
2. **Voxel artist**: la fascia col nodo, il cappello e il cordino (§2.2, §3.2); i piatti nelle due versioni, della
   città e del job (JB-5); il kamado, il tagliere, il coltello, le bacchette; la zappa, il secchio, il mestolo;
   le **tre fasi** di ogni coltura (germoglio, pianta, matura); il recinto e le parcelle dei Campi. Il cappello e
   la schiena vanno provati nel foglio dei manichini (C2).
3. **Developer Godot**, in quattro cose nuove:
   - un **oggetto che porta degli effetti** (`modifier`, non solo `heal`). È **lo stesso bisogno** del Tonico del
     bue (FA-7): si fa una volta sola;
   - un **effetto che dura una spedizione**: finisce quando si esce dal dungeon o si muore. Ripiego: un
     `modifier` in secondi, lungo quanto una spedizione media (il Game designer sceglie il numero);
   - **un pasto alla volta** (il nuovo prende il posto del vecchio), e **niente pasti nel dungeon**;
   - la **crescita a giorni** delle parcelle, nel salvataggio (§3.5, A).
4. **Architetto**: aggiungere `socket_cappello_schiena` all'elenco dei socket dei segni (JB-2), e dire se due
   moduli sullo stesso socket `cappello` (capelli e fascia) vanno già bene; il foro per le orecchie sul fianco
   nello script dei copricapi (PA-R2).

## 6. Che cosa non cambia

Le regole dei job esclusivi (D-27, D-36): solo il Cuoco usa la Cucina e solo il Contadino semina e raccoglie. La
schermata di lavorazione comune (SNZ-29) per la Cucina. Gli ID di oggi e le ricette dell'Alchimista (lo yomogi
resta lo stesso oggetto). I passivi delle razze (KD-1, NA-1). La MVP (RF-11): questi job vengono dopo.

## 7. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **CU-1** | **Cuoco**: chi tiene acceso il fuoco e prepara il gruppo prima di partire; segno: la **fascia bianca** in fronte (*hachimaki*) sul socket `cappello`, col **nodo e due code** dietro; sotto un copricapo si nasconde |
| **CU-2** | Il gesto del Cuoco: **taglia** tre volte al tagliere, **gira** con le bacchette nella pentola del kamado (fumo e vapore), **assaggia** e **porge** il piatto con due mani |
| **CU-3** | **Pasto, tè e pozione sono diversi** (§2.5): il pasto è di chi lo mangia, tocca il corpo (vita massima, difesa, poco danno), si mangia **fuori dal dungeon** e vale **una spedizione**; il tè è del gruppo e non tocca vita massima e difesa; la pozione si beve ovunque e dura poco |
| **CU-4** | **Un pasto alla volta**: il nuovo prende il posto del vecchio. Pasto, tè e pozioni si sommano |
| **CU-5** | Il pasto **non cura**: la cura resta dell'Alchimista |
| **CU-6** | Ricette: **Onigiri del viandante** (`max_health`), **Zuppa di miso e daikon** (`damage_reduction`) subito; **Spiedini alla brace** (`damage`, con la carne) e **Bentō della spedizione** (tutti e due, con un ingrediente raro) dopo. Numeri del Game designer |
| **CU-7** | Ogni piatto ha **una forma sua** (triangolo, ciotola, stecchi, scatola); la versione del job è rifinita (foglia di bambù, lacca, furoshiki nel colore dei vestiti), quella della città è semplice |
| **CO-1** | **Contadino**: chi semina prima di partire e raccoglie al ritorno; segno: il **cappello di paglia** sulla schiena e il **cordino** sul petto, che si vede anche di fronte |
| **CO-2** | Il cappello usa `socket_cappello_schiena` (PA-R5), che entra nell'elenco dei socket dei segni di JB-2 |
| **CO-3** | Con qualcosa sulla schiena il cappello sta **sotto** e ne spuntano i bordi; se un socket della schiena è a meno di 3 dal dorso, il cappello scende ai lombi. Si decide nel foglio dei manichini (C2) |
| **CO-4** | Colture: **riso di montagna**, **daikon**, **yomogi coltivato** (lo stesso oggetto di FA-8), **cespuglio del tè** (si coglie più volte). **Ogni raccolto ha un ripiego** in città o nella regione: nessun job dipende dal Contadino |
| **CO-5** | I Campi **crescono a giorni** (§3.5, A): germoglio, pianta, matura, ogni stadio col suo modello; la crescita si vede dal campo base |
| **CO-6** | Il gesto del Contadino: **zappa** tre volte (polvere), **annaffia** col mestolo (gocce), alla raccolta **tira su** e si asciuga la fronte. Annaffiare è solo un gesto: le piante non chiedono acqua ogni giorno |
| **CO-7** | Ogni raccolto rende anche **semi**; i semi comuni si comprano in città, quelli rari si trovano nella regione e nel dungeon |
