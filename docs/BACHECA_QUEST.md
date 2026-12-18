# La bacheca della gilda: le quest — proposta di design (SNZ-359)

> Card **SNZ-359**, area Gameplay, ruolo Game designer. **È una proposta**: niente codice e niente dati cambiati.
> I numeri sono un punto di partenza da bilanciare giocando; le card di sviluppo si aprono solo dopo l'approvazione
> della persona (§7). La pagina da leggere è `mockups/proposte/snz-359.html`.
>
> Fonti: la persona, 18/12/2026 (SNZ-359 e commento 2719 di SNZ-355): «La gilda: Bacheca degli annunci (quest di vario
> tipo da svolgere nel dungeon), Deposito personale, Dojo […] un bancone dove parlare con le segretarie della gilda (non
> definito a cosa porta dialogarci)»; `docs/NUOVA_DIREZIONE.md` (D-86 … D-98); `docs/REQUISITI.md` DIR-02 («la gilda
> (quest con ricompense)»), D-98 («le quest della gilda […] vengono dopo» la MVP).

## 0. Da dove si parte (il gioco di oggi)

Ciò che una quest può già usare, coi file e i numeri veri (ramo `develop` a 6322195c):

| Parte del gioco | Dove | Che cosa offre alle quest |
|---|---|---|
| Il dungeon | `gioco/dati/biomi.json`, `primo_dungeon` | 10 piani (`floors: 10`); tema `roccia_viva` piani 1-5, `cera` piani 6-10; il capo `goblin_king` all'ultimo piano |
| Le specie e dove stanno | `biomi.json` `species` | Larva di Pozzo (`pit_grub`, peso 3, piani 1-4), Ragno di Lume (`lantern_spider`, peso 2, piani 1-4), Goblin (`goblin`, peso 1, piani 5-10) |
| Le statistiche | `gioco/dati/specie.json` | Larva 12 vita, Ragno 18, Goblin 30, Goblin veterano 60 (stadio `veteran`, `evolveAt: 100`), Re dei Lumi 600 (`rank: boss`) |
| Le monete dei nemici | `specie.json` `loot` | Larva 1-2 (60%), Ragno 1-3, Goblin 1-4, Veterano 5-10, Re dei Lumi 40-80 |
| Il bottino delle stanze | `gioco/dati/bottino_piani.json` | Monete per stanza: 3 (piani 1-2), 5 (3-5), 8 (6-8), 12 (9-10); premio del vicolo fino a 40 monete |
| Il piano | `gioco/dati/parametri.json` `dungeon.floor` | 8 stanze, 1 zona segreta (`secretZones: 1`), deviazioni 1-3; probabilità di nemici 0,6 e di bottino 0,3 |
| I ruoli delle stanze | `core/Sanzen.Core/Rules/Dungeon/RoomRole.cs` | Ingresso, stanza, passaggio, **boss**, **vicolo del premio** (`Reward`), **zona segreta** (`Secret`) |
| La mappa | `core/Sanzen.Core/Rules/Dungeon/FloorChart.cs` | Una zona si scrive la prima volta che qualcuno del gruppo ci entra (SNZ-243): sa già quali zone sono state viste |
| Le risorse | `gioco/dati/raccolta.json`, `oggetti.json` | `iron_vein` dà 2 Minerale di ferro, `herb_tuft` 3 Erba medicinale; nel dungeon con ND-12 |
| Le ricette | `gioco/dati/ricette.json` | Fabbro: `forged_sword` (4 ferro), `reinforced_bow` (3), `iron_breastplate` (6), `iron_helmet` (3). Alchimista: `greater_healing_potion` (3 erbe), `vigor_potion` (2 erbe + 1 ferro) |
| I job e i mercanti | `job.json`, `mercanti.json` | Job `blacksmith`, `alchemist`; mercanti `blacksmith`, `herbalist`; la reputazione con un mercante è RF-42 (SNZ-31, in sviluppo) |
| Oggetti che il dungeon non dà | `oggetti.json` | `copper_amulet`, `iron_greaves`, `iron_bracers`, `leather_boots`, `plain_shield` non stanno in `bottino_piani.json` né nei `loot` di `biomi.json`: sono **premi pronti** per la gilda |
| Gli eventi di dominio | `core/Sanzen.Core/Events/` | `EnemyKilled` (dice chi è morto e chi ha colpito, **non la specie**), `PlayerKilled` (con `KillerSpecies`), `PlayerRescued`, `CombatantHealed`, `ItemCrafted` (con `CrafterId`), `DayStarted` |
| Il tempo e il reset | `parametri.json` `time`, `docs/REQUISITI.md` D-59, D-73 | Un giorno di gioco dura **20 minuti reali**, il mattino alle 7; il reset cade all'alba dei giorni 8, 15, 22… (una settimana ≈ 2 ore e 20 minuti reali a partita aperta) |
| Difficoltà e completamento | REQUISITI D-76, D-77, RF-115, RF-116 | Difficoltà 1-5 (6 = ordalia); vinto il boss, un forziere per giocatore una volta a settimana |
| I nemici con gli oggetti | REQUISITI D-39, RF-83 | Il nemico che ha ucciso un giocatore porta i suoi oggetti, riconoscibile, anche dopo il reset |
| La crescita | REQUISITI D-90, D-96; `classi.json` | Solo punti di classe per run (dimezzati alla morte); i nodi dell'albero costano 1-2 punti |

Il numero che conta per il bilancio: con i dati di oggi un piano dei primi due rende **circa 25-35 monete** (5 stanze
con nemici × 2-3 nemici × 1-2 monete, più 2-3 stanze di bottino da 3 e i distruttibili); un piano della cera ne rende
**60-100**. I prezzi di vendita del bottino non ci sono ancora (ND-14, PA-34): i premi qui sotto vanno ritoccati con loro.

## 1. Come funziona la bacheca

| Domanda | Proposta |
|---|---|
| **Dove sta** | Nella gilda (terrazza +9 della pianta SNZ-355), sulla parete accanto al **bancone delle segretarie**. Si legge con E |
| **Che cosa si fa al bancone** | È la risposta al «non definito» della persona: le segretarie **ricevono le consegne e pagano le ricompense**; più avanti danno le **quest a catena** (§3, tipo 17). Alla bacheca si prende, al bancone si chiude |
| **Quanti annunci** | **6** annunci (parametro): 4 annunci normali (★ … ★★★), 1 **taglia della settimana** (un Veterano o il capo), 1 **contratto della settimana** (il capo, o il dungeon da completare). Dopo la prima versione: +2 **annunci del giorno**, brevi |
| **Di chi è** | La bacheca è **una sola per la partita**: tutti vedono gli stessi annunci, scelti dal **seme della settimana** (come i piani, RF-112). Ogni giocatore **prende e consegna per sé** |
| **Quante attive** | **3 per giocatore** (parametro), di qualunque fascia. Una quest si può finire **una volta per giocatore per settimana** |
| **Come si prende** | Alla bacheca si sceglie l'annuncio e si conferma: entra nel **diario delle quest** (un riquadro piccolo nell'HUD, con il conto «Larve 3/8»). Solo in città; nel dungeon il diario si legge ma non si prende niente |
| **Come si finisce** | Quando il conto è pieno compare «Quest pronta: torna alla gilda». La ricompensa si ritira **al bancone**, fuori dal dungeon. Monete e oggetti arrivano in città, quindi la morte non li tocca prima di essere spesi |
| **Quando si rinnova** | Al **reset settimanale** cambiano tutti gli annunci (seme nuovo). Le quest prese e non consegnate **scadono** al reset, senza penalità. Un annuncio finito da tutti i giocatori presenti viene sostituito il mattino dopo da un altro della stessa fascia, così la bacheca non resta vuota |
| **Si rinuncia?** | Sì, alla bacheca, senza penalità; nella stessa settimana si può riprendere, ma il conto riparte da zero |
| **Col gruppo** | Le quest non si condividono da sole: ognuno prende la sua. Ma **il conto è del gruppo per ciò che succede nel dungeon**: un'uccisione, un piano raggiunto, il capo vinto contano per **ogni membro del gruppo che ha la stessa quest ed è nello stesso piano**. Le consegne di oggetti restano personali (gli oggetti si passano a mano, come oggi) |
| **Se si muore** | Il **conto resta** (la quest non sta sul corpo); gli **oggetti della quest** sono nello zaino, quindi restano sul corpo come il resto (RF-80) e si recuperano allo stesso modo; una quest **«senza morire»** fallisce e torna sulla bacheca |
| **Divorati dal reset** | Come la morte; in più le quest settimanali scadono comunque al reset |
| **Se si esce senza finire** | Niente si perde: il conto resta e la run dopo continua. La quest si può finire in più run |
| **Chi decide** | L'**ospite**: presa, conto, consegna e premio (ARCHITETTURA §6.1, «il client chiede, l'ospite decide») |
| **Che cosa dà** | **Monete** sempre; **oggetti** (pozioni, i 5 pezzi che il dungeon non dà); **punti di classe** solo taglie e capo (domanda D2); **rango della gilda** dopo la prima versione (D6) |
| **Difficoltà** | Da ★ a ★★★★, scritta sull'annuncio. Il premio in monete cresce col **livello di difficoltà del dungeon** (RF-116): +25% per livello oltre il primo (parametro) |

### 1.1 I premi base (da bilanciare con ND-14)

| Stelle | Per chi | Monete | Altro |
|---|---|---|---|
| ★ | Piani 1-3, una run | 25 | — |
| ★★ | Piani 3-6, una o due run | 50 | a volte 1 pozione (`healing_potion` ×2) |
| ★★★ | Piani 6-9, un gruppo o una run lunga | 100 | 1 pezzo che il dungeon non dà (`iron_greaves`, `iron_bracers`, `leather_boots`, `copper_amulet`, `plain_shield`) o `greater_healing_potion` ×2; le taglie anche **1 punto di classe** |
| ★★★★ | Il capo, o il dungeon completato | 250 | 1 punto di classe e `greater_healing_potion` ×2 |

**Regola della raccolta**: una quest che chiede oggetti paga almeno **1,5 volte** il loro prezzo di vendita (parametro),
altrimenti conviene venderli al mercante.

**I punti di classe** vanno alla **classe con cui si è fatta la run in cui la quest si è chiusa** (D-90: la crescita è per
classe); se la quest si chiude in città, alla classe dell'ultima run.

## 2. In breve: che cosa entra nella prima versione

| Fascia | Tipi | Perché |
|---|---|---|
| **Prima versione** | 1 Caccia · 5 Raccolta · 8 Profondità · 4 Capo (Re dei Lumi, come taglia/contratto della settimana) | Usano solo specie, oggetti, piani e boss che ci sono; serve poco codice nuovo (la specie in `EnemyKilled`, il piano raggiunto) |
| **Subito dopo** | 2 Veterani · 9 Stanze speciali · 15 Pulizia · 6 Consegna a un mercante · 7 Lavorazione (fabbro, alchimista) | Pochi pezzi nuovi: lo stadio nell'evento, la stanza vista, i nemici rimasti, la reputazione (SNZ-31), l'hub con la postazione (ND-19) |
| **Dopo** | 3 Taglia sul portatore · 10 Cartografia · 11 Recupero · 13 A tempo · 14 Senza morire/cure · 16 Gruppo · 17 Catena · 18 Settimanali del reset · 19 Ordalia · 20 Classe · 21 Bottino · 22 Primi passi · 7 Pescatore e chef | Chiedono regole nuove (oggetti della quest, timer, condizioni della run), NPC o job che non ci sono |
| **Lontano** | 12 Scorta e salvataggio | Serve un alleato guidato dall'IA nel dungeon: un sistema intero |

## 3. Il catalogo dei tipi

Per ognuno: **chiede**, **esempio**, **conto** (come si conta, e chi lo decide), **c'è già / manca**, **premio**,
**difficoltà**. «Manca» è il lavoro di sviluppo; le card sono in §7.

### 1. Caccia — uccidi N di una specie · **prima versione**
- **Chiede**: uccidere N nemici di una specie, in qualunque piano.
- **Esempio**: «Larve nelle fondamenta: uccidi 8 Larve di Pozzo» (★, piani 1-4); «Ragni di Lume: 6» (★); «Goblin: 10» (★★, piani 5-10).
- **Conto**: ogni nemico di quella specie ucciso da un membro del gruppo nello stesso piano (§1).
- **C'è già**: le specie e i loro piani (`biomi.json`), l'evento `EnemyKilled` con `EnemyId` e `KillerId`. **Manca**: la specie (e lo stadio) nell'evento, come già fa `PlayerKilled` con `KillerSpecies`.
- **Premio**: 25 / 50 monete. **Difficoltà**: ★-★★.

### 2. Veterani — uccidi N nemici di uno stadio · subito dopo
- **Chiede**: uccidere esemplari evoluti.
- **Esempio**: «Gli anziani del clan: uccidi 2 Goblin veterani» (★★★). Rallenta la memoria della specie (RF-92): meno Veterani vivi, meno Veterani dopo il reset.
- **Conto**: come la caccia, con lo stadio.
- **C'è già**: lo stadio `veteran` (`specie.json`, `evolveAt: 100`). **Manca**: lo stadio nell'evento; i Veterani esistono solo se un goblin ha ucciso qualcuno, quindi l'annuncio compare **solo se nel dungeon ce n'è almeno uno** (lo sa la memoria della specie).
- **Premio**: 100 monete + 1 pezzo raro + 1 punto di classe (è una taglia). **Difficoltà**: ★★★.

### 3. Taglia sul portatore — il nemico che ha ucciso un avventuriero · dopo
- **Chiede**: uccidere un nemico preciso, quello che porta gli oggetti di un giocatore morto (RF-83).
- **Esempio**: «Taglia: il goblin con la corazza di ferro, piano 7. Riporta ciò che porta» (★★★).
- **Conto**: l'uccisione di quell'`EnemyId`. Gli oggetti cadono come oggi (RF-83) e chi li raccoglie li tiene (o li rende al compagno).
- **C'è già**: i portatori restano anche dopo il reset (D-39, D-74). **Manca**: una regola che crea l'annuncio quando un portatore esiste, e il suo piano sull'annuncio.
- **Premio**: 100 monete + 1 punto di classe. **Difficoltà**: ★★★.

### 4. Capo — il Re dei Lumi · **prima versione**
- **Chiede**: vincere il boss dell'ultimo piano.
- **Esempio**: «Contratto della settimana: spegni il Re dei Lumi» (★★★★, piano 10).
- **Conto**: il boss vinto con il giocatore presente nella stanza del boss (vale per tutto il gruppo presente).
- **C'è già**: `goblin_king` con 600 vita e le sue quattro mosse (`specie.json`), il completamento con un forziere per giocatore (RF-115). **Manca**: un evento «boss vinto» o «dungeon completato» che la quest ascolta.
- **Premio**: 250 monete + 1 punto di classe + `greater_healing_potion` ×2, in più del forziere. Una volta a settimana. **Difficoltà**: ★★★★.

### 5. Raccolta — porta N materiali · **prima versione**
- **Chiede**: consegnare al bancone N oggetti di un tipo.
- **Esempio**: «La gilda ripara le armi: porta 8 Minerale di ferro» (★, = 4 vene); «Scorte per l'infermeria: 9 Erba medicinale» (★, = 3 ciuffi); «15 Minerale di ferro» (★★).
- **Conto**: alla consegna, il bancone toglie gli oggetti dallo zaino. Gli oggetti si possono avere da qualunque fonte (anche da un compagno).
- **C'è già**: `iron_ore` e `healing_herb` (`oggetti.json`), i nodi (`raccolta.json`) e il bottino; i nodi nei piani con ND-12. **Manca**: la consegna al bancone.
- **Premio**: 25 / 50 monete, almeno 1,5 × il prezzo di vendita. **Difficoltà**: ★-★★.

### 6. Consegna a un mercante — una commissione per un NPC · subito dopo
- **Chiede**: portare oggetti non alla gilda ma a un mercante della città, che li ha chiesti in bacheca.
- **Esempio**: «L'erborista cerca 6 Erba medicinale» (★); «Il fabbro vuole 5 Minerale di ferro» (★).
- **Conto**: alla consegna al mercante (nella sua finestra del negozio, una riga «Consegna per la gilda»).
- **C'è già**: i mercanti `blacksmith` e `herbalist` (`mercanti.json`). **Manca**: la reputazione col mercante (RF-42, SNZ-31) e la riga di consegna nel negozio (SNZ-32).
- **Premio**: 25 monete + **reputazione con quel mercante** (che è del gruppo, D-41). **Difficoltà**: ★.

### 7. Lavorazione — quest dei job · subito dopo (fabbro, alchimista); dopo (pescatore, chef)
- **Chiede**: fabbricare e consegnare un prodotto del proprio job. L'annuncio lo vede e lo prende **solo chi ha quel job**.
- **Esempio**: Fabbro: «La guardia della gilda vuole 2 Elmo di ferro» (★★, 6 ferro, `iron_helmet`). Alchimista: «3 Pozione del vigore per la spedizione» (★★, `vigor_potion`: 6 erbe + 3 ferro). Pescatore: «5 pesci per la taverna» (dopo SNZ-362). Chef: «un piatto per la segretaria» (dopo SNZ-361).
- **Conto**: alla consegna al bancone; vale solo un prodotto fatto dal giocatore stesso (l'evento `ItemCrafted` ha `CrafterId`), così non si compra.
- **C'è già**: ricette, minigiochi di fucina e laboratorio (`ricette.json`, `docs/MINIGIOCO_FABBRO.md`, `docs/MINIGIOCO_ALCHIMISTA.md`). **Manca**: la postazione nell'hub (ND-19), quindi l'hub sbloccato; il segno «fatto da» sull'oggetto.
- **Premio**: 50 monete, più dei materiali spesi. **Difficoltà**: ★★ (è una quest di città, non di combattimento).

### 8. Profondità — raggiungi il piano N · **prima versione**
- **Chiede**: arrivare a un piano.
- **Esempio**: «Fin dove arriva la roccia viva? Scendi al piano 3» (★); «La cera: raggiungi il piano 6» (★★); «Piano 9» (★★★).
- **Conto**: si conta **scendendo dalla scala** in un piano uguale o più profondo di N, dopo aver preso la quest. Il rientro diretto (RF-123) non conta da solo: basta però scendere di un piano da lì.
- **C'è già**: i piani e il piano di rientro di ogni giocatore (RF-123). **Manca**: un evento «piano raggiunto».
- **Premio**: 25 / 50 / 100 monete. **Difficoltà**: ★-★★★.

### 9. Stanze speciali — trova la zona segreta o il vicolo del premio · subito dopo
- **Chiede**: entrare in N stanze di un ruolo speciale.
- **Esempio**: «Le fenditure: trova 2 zone segrete» (★★; 1 per piano, `secretZones: 1`); «Svuota 3 vicoli del premio» (★★).
- **Conto**: la prima entrata del giocatore (o del gruppo) in una zona di quel ruolo.
- **C'è già**: `RoomRole.Secret` e `RoomRole.Reward`; la mappa sa già quando una zona è vista (`FloorChart`). **Manca**: un evento «zona scoperta» col ruolo.
- **Premio**: 50 monete. **Difficoltà**: ★★.

### 10. Cartografia — esplora un piano intero · dopo
- **Chiede**: vedere tutte le zone di un piano.
- **Esempio**: «La gilda compra mappe: esplora tutto il piano 4» (★★).
- **Conto**: tutte le zone del piano scritte sulla mappa del gruppo.
- **C'è già**: la mappa per zone (`FloorChart`, SNZ-243). **Manca**: il conto delle zone viste su quelle del piano.
- **Premio**: 50 monete. **Difficoltà**: ★★.

### 11. Recupero — un oggetto perduto · dopo
- **Chiede**: trovare un oggetto della quest nel dungeon e riportarlo in città con l'estrazione.
- **Esempio**: «Il medaglione di un avventuriero è rimasto al piano 4» (★★).
- **Conto**: la consegna al bancone. Se si muore, l'oggetto resta sul corpo come il resto.
- **C'è già**: i punti di bottino nelle stanze, il seme. **Manca**: gli **oggetti della quest** (non vendibili, ND-13), messi dal seme in una stanza del piano solo per chi ha la quest.
- **Premio**: 50 monete. **Difficoltà**: ★★.

### 12. Scorta e salvataggio — accompagna un NPC · lontano
- **Chiede**: trovare un avventuriero ferito e portarlo vivo a una stanza di estrazione.
- **Esempio**: «Un esploratore è bloccato al piano 5» (★★★).
- **Conto**: l'NPC arriva vivo all'estrazione.
- **C'è già**: niente di simile; `PlayerRescued` riguarda i giocatori. **Manca**: un alleato con l'IA che segue, viene attaccato e si salva: un sistema intero.
- **Premio**: 100 monete. **Difficoltà**: ★★★.

### 13. A tempo — fai qualcosa entro N minuti · dopo
- **Chiede**: un obiettivo entro un tempo reale della run.
- **Esempio**: «Corsa delle lanterne: dal piano 1 al piano 3 in 8 minuti» (★★★).
- **Conto**: il tempo parte all'ingresso dall'altare; il conto alla rovescia sta nel diario.
- **C'è già**: niente. **Manca**: il tempo della run e la condizione.
- **Premio**: 100 monete. **Difficoltà**: ★★★.

### 14. Senza morire o senza cure · dopo
- **Chiede**: un obiettivo con una condizione sulla run.
- **Esempio**: «Piano 5 ed estrazione senza bere pozioni» (★★★); «Piano 8 senza essere atterrati» (★★★).
- **Conto**: la condizione si controlla per tutta la run; se si rompe la quest fallisce e torna in bacheca.
- **C'è già**: `CombatantHealed`, `PlayerDowned`, `PlayerKilled`. **Manca**: la run come oggetto con le sue condizioni (ND-04 la fa nascere).
- **Premio**: 100 monete + 1 pezzo raro. **Difficoltà**: ★★★.

### 15. Pulizia — svuota un piano · subito dopo
- **Chiede**: non lasciare nemici vivi in un piano.
- **Esempio**: «Il piano 2 deve essere sicuro per i nuovi» (★★).
- **Conto**: nella stessa settimana il dungeon resta come lasciato (D-74), quindi si può finire in più run; vale quando nel piano non resta nessun nemico.
- **C'è già**: la persistenza dei nemici uccisi nella settimana. **Manca**: il conto dei nemici rimasti in un piano.
- **Premio**: 50 monete. **Difficoltà**: ★★.

### 16. Di gruppo — una spedizione insieme · dopo
- **Chiede**: un obiettivo che si fa solo con almeno 2 giocatori presenti.
- **Esempio**: «Spedizione: in tre al piano 8» (★★★); «Rialzate 3 compagni atterrati» (★★).
- **Conto**: l'obiettivo vale se nel momento giusto nel piano ci sono almeno N giocatori del gruppo; `PlayerRescued` per i rialzi.
- **C'è già**: il gruppo fino a 4 (RF-02), `PlayerRescued`. **Manca**: la condizione «quanti siamo».
- **Premio**: 100 monete a ognuno. **Difficoltà**: ★★-★★★. Da solo non si prende (l'annuncio lo dice).

### 17. A catena — una storia in più passi · dopo
- **Chiede**: 3-5 quest in fila, date dalle segretarie al bancone; la seguente si apre quando si consegna la prima.
- **Esempio**: «I lumi spenti»: (1) uccidi 6 Ragni di Lume e porta le loro lanterne; (2) raggiungi il piano 6, dove comincia la cera; (3) trova la zona segreta del piano 8; (4) spegni il Re dei Lumi. Racconta da dove viene il capo che spegne le luci (la mossa `darkness` di `specie.json`).
- **Conto**: ogni passo è un tipo già visto.
- **C'è già**: i tipi semplici, una volta fatti. **Manca**: la catena (passo e storia salvati per giocatore), i testi.
- **Premio**: a ogni passo il suo; alla fine 2 punti di classe e un pezzo unico. **Difficoltà**: ★★ → ★★★★. Non scade al reset.

### 18. Settimanali del reset · dopo
- **Chiede**: un obiettivo sul dungeon intero della settimana.
- **Esempio**: «Completa il dungeon prima del reset» (★★★★); «Abbassa la difficoltà: completa con il dungeon al livello 3 o più».
- **Conto**: il completamento (RF-115) entro il reset.
- **C'è già**: reset, difficoltà, completamento (D-59, D-76, D-77). **Manca**: l'evento del completamento (come il tipo 4).
- **Premio**: 250 monete, cresce col livello. **Difficoltà**: ★★★★.

### 19. Ordalia — difendi la città · dopo
- **Chiede**: quando la difficoltà arriva a 6 e i mostri escono (D-76), la bacheca mostra un annuncio speciale.
- **Esempio**: «Ordalia: abbatti il capo dell'invasione».
- **Conto**: il capo dell'invasione vinto.
- **C'è già**: la regola dell'ordalia (D-76, D-83). **Manca**: tutta l'ordalia; la zona invasa è PA-40.
- **Premio**: alto, a tutti i presenti. **Difficoltà**: ★★★★.

### 20. Classe — prova una classe o un'abilità · dopo
- **Chiede**: fare qualcosa con una classe o un'abilità.
- **Esempio**: «Con l'Arciere, uccidi 10 nemici con la Freccia di fuoco» (★★); «Una run fino al piano 4 con una sottoclasse».
- **Conto**: l'uccisione con quell'abilità, la classe della run (ND-08).
- **C'è già**: le abilità (`classi.json`, `docs/ABILITA_CLASSE.md`). **Manca**: l'abilità nell'evento dell'uccisione.
- **Premio**: 50 monete + 1 punto **a quella classe**. **Difficoltà**: ★★. Aiuta a provare le classi nuove.

### 21. Bottino — riporta valore · dopo
- **Chiede**: uscire con l'estrazione portando un certo bottino.
- **Esempio**: «Riporta in città 3 oggetti dai vicoli del premio in una run» (★★).
- **Conto**: all'uscita dal dungeon, ciò che si ha addosso.
- **C'è già**: estrazione e bottino. **Manca**: la provenienza dell'oggetto.
- **Premio**: 50 monete. **Difficoltà**: ★★.

### 22. Primi passi — la gilda insegna · dopo
- **Chiede**: le prime cose da fare, una volta sola per personaggio.
- **Esempio**: «Iscriviti alla gilda» → «Scendi al piano 1 e torna con l'estrazione» → «Vendi il bottino al fabbro» → «Metti un oggetto nel deposito».
- **Conto**: tipi già visti più gesti di città.
- **C'è già**: tutto, quando ci saranno deposito e negozio. **Manca**: la catena (tipo 17).
- **Premio**: piccolo (10-25 monete), una pozione. **Difficoltà**: ★.

## 4. La prima versione, in concreto

- **Tipi**: Caccia (1), Raccolta (5), Profondità (8), Capo (4).
- **Bacheca**: 6 annunci per settimana, scelti dal seme fra un elenco di **16 annunci** scritti nei dati: 4 di caccia, 4 di
  raccolta, 4 di profondità, 2 taglie, 2 contratti. Finché i Veterani non hanno il loro tipo, le taglie della prima
  versione sono cacce grosse ★★★ («Goblin: 15», «Goblin: 10 nei piani 8-10»); i contratti sono «Spegni il Re dei Lumi»
  (★★★★) e «Raggiungi il piano 10» (★★★).
- **Regole**: §1 per intero, senza annunci del giorno e senza rango della gilda.
- **Premi**: §1.1; nessun punto di classe tranne il capo, se la persona risponde sì a D2.

## 5. I dati (forma proposta, la decide il Developer Godot)

Un file nuovo, `gioco/dati/quest.json`, e un blocco `guild` in `parametri.json`. È una proposta: lo schema è codice.

```json
{ "entries": [
  { "id": "hunt_pit_grub", "kind": "hunt", "band": "notice", "stars": 1,
    "goal": { "speciesId": "pit_grub", "count": 8 }, "floors": [1, 4],
    "reward": { "coins": 25 } },
  { "id": "gather_iron", "kind": "deliver", "band": "notice", "stars": 1,
    "goal": { "itemId": "iron_ore", "count": 8 }, "reward": { "coins": 25 } },
  { "id": "depth_6", "kind": "reach_floor", "band": "notice", "stars": 2,
    "goal": { "floor": 6 }, "reward": { "coins": 50, "items": [ { "itemId": "healing_potion", "count": 2 } ] } },
  { "id": "king_of_lights", "kind": "defeat_boss", "band": "contract", "stars": 4,
    "goal": { "speciesId": "goblin_king" },
    "reward": { "coins": 250, "classPoints": 1, "items": [ { "itemId": "greater_healing_potion", "count": 2 } ] } }
] }
```

| Parametro proposto (`parametri.json`, `guild`) | Valore | Che cosa fa |
|---|---|---|
| `boardNotices` | 4 | Annunci normali in bacheca |
| `boardBounties` | 1 | Taglie della settimana |
| `boardContracts` | 1 | Contratti della settimana |
| `activePerPlayer` | 3 | Quest attive per giocatore |
| `coinsPerDifficultyLevel` | 0.25 | Premio in monete in più per ogni livello di difficoltà del dungeon oltre il primo |
| `deliverPriceShare` | 1.5 | Una quest di raccolta paga almeno questa volta il prezzo di vendita |

I nomi e le descrizioni degli annunci stanno in `gioco/testi/testi.csv` (`quest.‹id›.name`, `quest.‹id›.desc`), in
italiano e in inglese (RNF-01). Nessun ramo del codice sugli ID delle quest (E-1): un annuncio nuovo nei dati compare
senza toccare il codice.

## 6. La lista di collaudo (per quando ci sarà)

1. Alla gilda, leggi la bacheca: 6 annunci con stelle e premio. Difetto: meno di 6, o testi in inglese con la lingua italiana.
2. Prendi «Larve: 8»: compare nel diario «Larve di Pozzo 0/8». Prendine altre 2, poi una quarta: la quarta è rifiutata con il motivo.
3. Scendi e uccidi larve: il conto sale; uccidi un ragno: non sale. In due, con la stessa quest, le uccisioni del compagno nello stesso piano contano per tutti e due.
4. Muori al piano 2 con 5/8: rinato, il diario dice ancora 5/8.
5. Finisci il conto: «Quest pronta: torna alla gilda». Al bancone ritira il premio: le monete salgono di 25 (al livello di difficoltà 1).
6. Prendi «8 Minerale di ferro» con 6 nello zaino: il bancone non accetta; con 8, li toglie e paga.
7. Aspetta il reset con una quest presa e non finita: è scaduta, e la bacheca ha annunci nuovi.
8. Giudica: i premi valgono la fatica rispetto a vendere? Un annuncio ★ si chiude in una run dei primi piani?

## 7. Le card da aprire dopo l'approvazione

| # | Titolo | Ruolo | Che cosa |
|---|---|---|---|
| Q-1 | Le quest nei dati e la loro validazione | Developer Godot (C#) | `quest.json` e il blocco `guild` dei parametri; la validazione all'avvio (specie, oggetti, piani che esistono; premi positivi) |
| Q-2 | Gli eventi che le quest ascoltano | Developer Godot (C#) | La specie e lo stadio in `EnemyKilled`; «piano raggiunto»; «boss vinto / dungeon completato». Prove di livello 1 viste rosse prima |
| Q-3 | Le regole della bacheca | Developer Godot (C#) | In `Sanzen.Core`: gli annunci dal seme della settimana, prendere, contare (anche per il gruppo nello stesso piano), consegnare, scadere al reset, il salvataggio delle quest di ogni giocatore |
| Q-4 | La bacheca in rete | Developer rete | Presa, consegna e conto chiesti dal client e decisi dall'ospite; il diario uguale su ogni PC; prova con due giocatori |
| Q-5 | La schermata della bacheca, il bancone e il diario nell'HUD | Developer Godot (C#) | Si apre con E; mouse e controller; testi it/en; il diario piccolo nell'HUD; la consegna al bancone |
| Q-6 | Il modello della bacheca (e della segretaria) | Voxel artist | Una bacheca di legno con i fogli appesi che si vedono da lontano; la segretaria come NPC dietro il bancone |
| Q-7 | La bacheca nella gilda | Level designer | La bacheca e il bancone nella gilda della città (SNZ-355), con l'invito |
| Q-8 | I 16 annunci della prima versione | Game designer | I dati e i testi di §4, coi premi bilanciati dopo ND-14 |

Le card dei tipi «subito dopo» e «dopo» si aprono una per tipo quando la prima versione è in gioco.

## 8. Le domande per la persona

| # | Domanda | Proposta |
|---|---|---|
| D1 | La bacheca è **una sola per tutti** i giocatori della partita (stessi annunci, ognuno prende per sé) o **ognuno ha la sua**? | Una sola, dal seme della settimana: si parla degli stessi annunci e si fanno insieme |
| D2 | Le quest danno **punti di classe**, oltre alle monete? | Solo le taglie e il capo, 1 punto; la crescita resta soprattutto nelle run (D-90) |
| D3 | In gruppo, un'uccisione o un piano raggiunto contano **per tutti** quelli che hanno la stessa quest e sono nello stesso piano? | Sì per caccia, profondità e capo; le consegne di oggetti restano personali |
| D4 | Gli annunci si rinnovano **solo al reset settimanale**, e quelli non consegnati scadono? | Sì; dopo la prima versione si aggiungono 2 annunci del giorno, brevi |
| D5 | Le **segretarie del bancone** pagano le ricompense e danno le quest a catena? | Sì: alla bacheca si prende, al bancone si chiude e si ascolta la storia |
| D6 | Un **rango della gilda** (reputazione con la gilda) che sblocca annunci più difficili e premi migliori: subito o dopo? | Dopo: nella prima versione la difficoltà segue i piani e le stelle |
