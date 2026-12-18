# La nuova direzione di Sanzen (18/12/2026)

> Card **SNZ-307**. Fonti: la registrazione della persona e di Sciarmated del 17/12/2026 (una direzione, non un testo
> sacro: `docs/REQUISITI.md` §3.1, DIR-01 … DIR-07) e le quattro decisioni della persona del 18/12/2026, da applicare
> subito (`docs/REQUISITI.md` 0.13, D-86 … D-93). Le domande ancora aperte sono PA-30 … PA-42 (`docs/REQUISITI.md` §9):
> ognuna ha la proposta dell'analista, e le card che ne dipendono lo dicono nella colonna «Aspetta».
>
> **ND-nn è un numero provvisorio**, come DG-nn: la board dà a ogni card nuova il suo SNZ-nn, che lo sostituisce qui e in
> `docs/BACKLOG.md`. Le card **di Sciarmated** sono segnate con **(S)**: SNZ-31, SNZ-32, SNZ-33, SNZ-35, SNZ-141 (la città)
> e SNZ-142; ogni cambio su quelle va concordato con lui nella chat dei coordinatori.

## 1. Che cosa cambia

| Prima (fino al 17/12/2026) | Da adesso (D-86 … D-93) |
|----------------------------|--------------------------|
| Il portale della città porta in una **regione** disegnata a mano, dove si raccolgono risorse e si scova il dungeon | **Niente regioni.** Un **unico dungeon profondo**; il portale sta sull'**altare in cima alla città** e porta direttamente nel dungeon; dal dungeon si torna all'altare (D-86, D-87) |
| La città è un borgo in piano (SNZ-30), da ingrandire su più livelli (SNZ-141) | La città è **verticale, nella parete della montagna**: gradini, ponti, la roccia che divide le zone, l'altare in cima (D-87) |
| Un **campo base condiviso** dal gruppo, costruito insieme, con baule comune e letto | Un **hub personale** per ogni giocatore, **bloccato** all'inizio, che si **sblocca con le monete** delle vendite; prima dello sblocco **non si lavora**, in città si compra e si vende soltanto (D-88) |
| Un **baule condiviso** e, dal 17/12, una **grande cassa** che raccoglie da sola le cose comuni | **Niente grande cassa**: il bottino si **vende quasi tutto**; ognuno ha un **piccolo deposito personale** per le cose di valore (D-89) |
| Le risorse si raccolgono nei nodi della regione | Le risorse si raccolgono **nei piani del dungeon** (RF-132) |
| Il personaggio sale di **livello** con l'esperienza; livello e abilità restano alla morte | **Niente esperienza né livello**: ogni **run** dà **punti alla classe usata**, da spendere nell'**albero della classe** (abilità, potenziamenti, sottoclassi) (D-90) |
| La **classe** si sceglie alla creazione ed è **fissa** | La classe di partenza è un **preset**: prima di ogni run si sceglie fra le **classi sbloccate**; una **sottoclasse** sbloccata resta per sempre ed è una classe con cui partire (D-91) |
| Job esclusivo, struttura al campo base | **Job esclusivo** come prima, ma la postazione sta nell'**hub del giocatore** (D-92) |
| Si comincia, si rinasce e si dorme al campo base | Si comincia **in città**; dove si rinasce e si dorme prima dell'hub: **PA-36** (proposta: la locanda in città) |

Che cosa **non** cambia: la cooperativa 1-4, il combattimento, il dungeon a piani dal seme (10 piani nella MVP, stanze di
riposo ed estrazione, reset settimanale, difficoltà, rientro), la morte che costa tutto ciò che si ha addosso, il corpo e
il recupero, gli oggetti al nemico, l'evoluzione dei goblin, i mercanti e la reputazione, le lavorazioni di Fucina e
Laboratorio, la camera, i dati, i salvataggi.

## 2. Le card esistenti: annullare, cambiare, tenere

Stato della board al 18/12/2026, letto con `task_get`. **Esito**: *Annullare* (la card non serve più), *Cambiare* (si
riscrivono i criteri, qui sotto il testo nuovo), *Tenere* (resta com'è; la nota dice che cosa la segue), *Spostare* (resta,
dopo la MVP). Per le card in test il consiglio è di **chiuderle per ciò che già fanno** e lasciare il resto alle card nuove,
invece di riaprirle.

| Card | Titolo | Stato | Esito | Che cosa e perché |
|------|--------|-------|-------|-------------------|
| SNZ-33 **(S)** | La regione: disegno della mappa | in sviluppo | **Annullare** | D-86: le regioni spariscono. I pezzi e i nodi già fatti si riusano nei piani del dungeon (ND-12) |
| SNZ-36 | Scoperta del dungeon e persistenza della regione | da fare | **Annullare** | D-86: non c'è un ingresso da scovare né una regione da conservare |
| SNZ-37 | Mappa della regione | da fare | **Annullare** | D-86. La mappa del dungeon (DG-05) resta |
| SNZ-35 **(S)** | Viaggiare fra campo base, città e regione | in sviluppo | **Cambiare** | Il viaggio ora è città ↔ dungeon (dall'altare) e città ↔ campo base, poi hub. Criteri nuovi in §2.1. Togliere la dipendenza da SNZ-33 |
| SNZ-141 **(S)** | La città grande, su più livelli | da fare | **Cambiare** | È la città di Sciarmated: diventa la **città verticale nella roccia con l'altare in cima** (D-87). Criteri nuovi in §2.2. Entra nella MVP |
| SNZ-142 **(S)** | Un po' di vita in città | in sviluppo | **Tenere** | Nessun criterio cambia; gli abitanti dovranno muoversi anche su gradini e ponti della città verticale quando SNZ-141 ci sarà |
| SNZ-31 **(S)** | Compravendita, monete e reputazione | in sviluppo | **Tenere** (Cambiare se passa PA-38) | Se la persona approva PA-38, il primo criterio diventa: «Le monete sono un conto del personaggio, non stanno nello zaino, e nessuna morte le toglie». Che ogni oggetto del bottino abbia un compratore è ND-13 e ND-14 |
| SNZ-32 **(S)** | Schermata del negozio | da fare | **Tenere** | Serve uguale: si vende quasi tutto |
| SNZ-30 | La città e i due mercanti | in test | **Tenere** | Si chiude col collaudo; il portale cambia meta con SNZ-35 e ND-01 |
| SNZ-24 | Il campo base | in test | **Tenere** (chiuderla per il luogo) | Chiuderla per il luogo disegnato, **senza** il criterio «Una nuova partita comincia al campo base» (passa a ND-15). La trasformazione in hub personale è ND-18 |
| SNZ-136 | Montagna, cascata e laghetto: i pezzi per il campo base | in test | **Tenere** | I pezzi servono all'hub e anche alla parete della città verticale |
| SNZ-25 | Il baule condiviso | da fare | **Annullare** | D-89: niente deposito del gruppo |
| SNZ-254 | La grande cassa del campo base | in test | **Annullare** | D-89: «niente grande cassa». Se il ramo non è ancora in pre-dev, **non unirlo**; se c'è già, la grande cassa e il prelievo di fucina e laboratorio dalla cassa si tolgono con SNZ-255 cambiata (§2.3) |
| SNZ-258 | Il modello voxel della grande cassa | in test | **Annullare** | Segue SNZ-254. Il modello, se finito, può restare nell'elenco degli asset come arredo |
| SNZ-255 | Le casse personali nelle stanze dei giocatori | da fare | **Cambiare** | Diventa **il deposito personale** (D-89). Criteri nuovi in §2.3 |
| SNZ-241 | Le casse si aprono e hanno il loro inventario | in test | **Tenere** | Le casse del dungeon restano. Il criterio «al campo base le casse restano come deposito vuoto» perde senso con D-89: nell'hub le casse sono solo arredo (ND-18) |
| SNZ-26 | Costruire le strutture sui lotti | in test | **Tenere** | Si chiude com'è; ND-19 porta i lotti nell'hub del proprietario |
| SNZ-27 | La Fucina (job Fabbro) | in test | **Tenere** | La lavorazione non cambia; la postazione va nell'hub (ND-19) |
| SNZ-28 | Il Laboratorio (job Alchimista) | in test | **Tenere** | Come SNZ-27 |
| SNZ-29 | Schermata di lavorazione | da fare | **Tenere** | Non cambia |
| SNZ-34 | Raccolta delle risorse e oggetti distruttibili | in test | **Tenere** | Il meccanismo resta; i nodi vanno nei piani del dungeon con ND-12 |
| SNZ-13 | Creazione del personaggio | chiusa | **Tenere** (chiusa) | Il cambio (la classe non è più fissa) è ND-11 |
| SNZ-14 | Esperienza, livello e statistiche | chiusa | **Tenere** (chiusa, superata) | D-90: ND-05 toglie esperienza e livello |
| SNZ-17 | HUD | da fare | **Cambiare** | Al posto di esperienza e livello: la classe della run e i suoi punti. Criteri nuovi in §2.4 |
| SNZ-19 | Classe da mischia | da fare | **Cambiare** | Le abilità non si sbloccano più a un livello ma nell'albero (ND-03). Criterio nuovo in §2.5 |
| SNZ-20 | Classe a distanza | chiusa | **Tenere** (chiusa) | Lo sblocco a livello lo converte ND-05 |
| SNZ-52 | Sottoclassi | da fare, dopo la MVP | **Annullare** | Sostituita da ND-03, ND-06 e ND-07: la sottoclasse si sblocca nell'albero e diventa una classe di partenza, non è più una scelta definitiva a un livello |
| SNZ-42 | Morte, corpo e rinascita | in test | **Tenere** | Si chiude com'è; il letto della rinascita (ND-15) e «livello ed esperienza intatti» (ND-05) li sistemano le card nuove; la morte nella regione non succede più |
| SNZ-41 | Stato del dungeon, seme e reset settimanale | in sviluppo | **Tenere** | «Rinasce al letto del campo base» segue ND-15; «la scoperta dell'ingresso» resta senza effetto |
| SNZ-44 | Blocco del morto | da fare | **Tenere** | Non cambia |
| SNZ-21 | Il Goblin: comportamento e bottino | in test | **Tenere** | L'accampamento della regione non c'è più: i goblin stanno nei piani 5-10 (D-72) |
| SNZ-23 | Calendario, giorno/notte e sonno | chiusa | **Tenere** (chiusa) | Dove si dorme prima dell'hub: ND-15 |
| SNZ-139 | Pescare nel laghetto del campo base | da fare, senza sprint | **Spostare** | Dopo la MVP, col pescatore e il laghetto dell'hub (PA-32) |
| SNZ-51 | NPC assunto in una struttura di job | dopo la MVP | **Spostare** | Resta dopo la MVP; quando si scrive, i materiali non vengono più dal baule del gruppo |
| SNZ-56 | Automazione della base | dopo la MVP | **Spostare** | La «base» ora è l'hub di ciascuno |
| SNZ-57 | Gilda e spedizioni automatiche | dopo la MVP | **Spostare** | La gilda ora sta in città (DIR-02); le quest della gilda saranno una card a parte |
| DG-23 | L'ordalia | dopo la MVP | **Cambiare** dopo PA-40 | La zona invasa era la regione: la proposta è la terrazza dell'altare |

### 2.1 SNZ-35 **(S)** — criteri nuovi

Titolo nuovo: **«Viaggiare fra città, dungeon e campo base»**. Dipendenze: SNZ-10, SNZ-24, SNZ-30 (tolta SNZ-33).

- Dal portale della città si arriva all'ingresso del dungeon (col piano di rientro di SNZ-173); dall'ingresso del piano 1, dall'estrazione e dall'uscita dopo il boss si torna davanti al portale della città. Nessun passaggio porta in una regione.
- Dal passaggio della città si arriva al campo base, e viceversa (finché il campo base non diventa l'hub personale, ND-16 e ND-17).
- Ogni giocatore viaggia da solo: due giocatori possono stare uno in città e uno nel dungeon, e ciascuno vede i compagni del suo luogo.
- Durante il caricamento compare una schermata con il nome del luogo di arrivo.
- Il posto di un luogo nel mondo non è fisso nel codice (A-22, D-49, `docs/ARCHITETTURA.md` §6.4): l'ospite lo assegna quando carica il luogo, il primo libero da 0, e lo libera quando il luogo si svuota; i client lo ricevono col luogo. Un test di livello 1 carica e scarica luoghi in ordini diversi e verifica che due luoghi caricati insieme non abbiano mai lo stesso posto e che un posto liberato si riusi.
- Il posto non sta nel salvataggio né nei dati di gioco.

### 2.2 SNZ-141 **(S)** — criteri nuovi

Titolo nuovo: **«La città verticale nella roccia, con l'altare del portale in cima»**. MVP: Sì. La persona, 13/12/2026
(«me l'aspettavo più grande … non voglio qualcosa di piatto») e 18/12/2026 (D-87); la registrazione del 17/12/2026, [04:57].

- Prima di costruire c'è una pianta disegnata, con misure, quote e almeno una sezione della parete, approvata dalla persona.
- La città è costruita nella parete di una montagna e cresce in verticale: quartieri a quote diverse collegati da gradini, scale, ponti e rampe; la parete di roccia divide le zone. Dall'alto si guarda giù su una parte della città.
- In cima c'è l'**altare col portale del dungeon** (il modello di ND-02), raggiungibile a piedi dal basso; il portale è l'unica via per il dungeon.
- Ogni quota si raggiunge a piedi, senza bisogno di saltare; da nessun bordo si cade fuori dalla mappa, e chi cade da un livello all'altro non resta incastrato.
- È molto più grande di oggi: si attraversa scoprendo strade, vicoli e slarghi, e dall'ingresso non si vede tutta.
- Ci sono diverse case, di forme e altezze diverse; la maggior parte non è accessibile, e si capisce: porta chiusa, luci alle finestre, camino.
- C'è la **gilda degli avventurieri**: l'edificio più importante della città, riconoscibile da lontano per sagoma e insegna; dentro, il posto per l'albero della classe e per il deposito (PA-42, PA-35).
- C'è la **locanda** con almeno 4 letti (PA-36).
- Restano le due botteghe coi mercanti, la bella fontana con l'acqua che si muove e lo spazio per l'orologio grande; al posto del passaggio verso il campo base c'è l'**accesso all'hub personale**.
- La pianta segna i posti liberi per i luoghi di dopo la MVP: biblioteca, pescatore, chef, mercante casuale (DIR-02).
- Gli edifici in cui si entra sono vivibili: passaggi larghi, posto per la camera. I bordi sono chiusi e da dentro non si vede il vuoto.
- I fotogrammi al secondo restano vicini a quelli del campo base nelle tre qualità grafiche.

### 2.3 SNZ-255 — criteri nuovi

Titolo nuovo: **«Il deposito personale»**. Aspetta: PA-35 (dove sta). La persona, 18/12/2026: niente grande cassa, «un
piccolo deposito singolo per giocatore per le cose di valore».

- Ogni giocatore ha un deposito suo, piccolo: una griglia come quella dello zaino, con i posti del parametro (proposta: 8). Si apre con E dal punto deciso in PA-35 (proposta: in città, alla gilda, e anche da casa nell'hub sbloccato: lo stesso deposito).
- Solo il proprietario lo apre e ci mette o prende; agli altri l'invito dice che è di un altro.
- Il contenuto non si perde per nessuna morte, né divorati dal reset, né al reset; resta nel salvataggio, legato al giocatore. Un giocatore nuovo che si unisce ha il suo deposito vuoto.
- Se è pieno, ciò che non entra resta nello zaino e compare «Deposito pieno».
- Non ci sono la grande cassa di SNZ-254 né il deposito automatico all'arrivo: se sono già in develop, questa card li toglie, e Fucina e Laboratorio tornano a prendere i materiali dallo zaino.
- Decide l'ospite; prova del motore e prova di rete (un altro giocatore non può aprirlo) viste rosse prima. La persona prova e approva.

### 2.4 SNZ-17 — criteri che cambiano

- Il primo criterio diventa: «Si vedono: vita, la classe della run e i suoi punti non spesi, le abilità con il tempo di ricarica che scorre, le pozioni sul tasto rapido col loro numero, le monete.» (Esperienza e livello non ci sono più, D-90.)
- Nell'ultimo criterio «il banner "Livello N" sostituisce LevelNotice» diventa: «il banner dei punti a fine run ("‹Classe›: +N punti", ND-04) e quello di "Sottoclasse sbloccata" (ND-07) usano lo stesso banner».

### 2.5 SNZ-19 — criterio che cambia

- Il terzo criterio diventa: «La prima abilità è usabile dall'inizio; la seconda è un nodo dell'albero della classe (ND-03) e si sblocca coi punti, non a un livello; ciò che è sbloccato resta dopo la morte.»

## 3. Le card nuove, pronte da creare

In ordine di creazione (le dipendenze stanno sopra). **Aspetta**: la risposta della persona che serve prima di cominciare
il lavoro (la card si crea subito; i criteri sono scritti sulla proposta dell'analista, e cambiano se la risposta è un'altra).
Le aree e i ruoli sono quelli di `docs/BACKLOG.md` («Area → ruolo»). Il testo intero di ogni card è anche in
`docs/BACKLOG.md`, sezione «La nuova direzione», alla scheda `### ND-nn`.

**Card create il 18/12/2026** (colonna #, dopo la freccia): ND-03 → SNZ-345, ND-06 → SNZ-346, ND-04 → SNZ-347,
ND-05 → SNZ-348, ND-07 → SNZ-349, ND-08 e ND-10 → SNZ-350 (una card sola), ND-09 → SNZ-351, ND-11 → SNZ-352. Lo stesso
giorno la persona ha risposto a PA-31, PA-37, PA-39 e PA-42 (D-95 … D-98 di `docs/REQUISITI.md`): i loro «Aspetta» sono
sciolti e i criteri qui sotto dicono la risposta, non più la proposta.

| # | Titolo | Area | Ruolo | Priorità | MVP | Dipendenze | Aspetta | Descrizione | Criteri di accettazione |
|---|--------|------|-------|----------|-----|------------|---------|-------------|-------------------------|
| ND-01 | Il dungeon senza regione: si entra e si esce dall'altare | Gameplay | Developer Godot (C#) | Alta | Sì | SNZ-35 (cambiata), SNZ-39 | — | D-86, D-87, RF-130. La regione esce dal gioco: dai dati, dai luoghi e dalle uscite del dungeon, che oggi portano nella regione | • Nei dati di gioco non c'è più nessuna regione: il dungeon ha la sua definizione (piani, gruppi di stanze, specie per piano, bottino) senza passare da una regione, e la validazione all'avvio non trova errori.<br>• Dall'ingresso del piano 1, dall'estrazione da una stanza di riposo e dall'uscita dopo il boss si arriva davanti al portale della città, non più in una regione.<br>• Nessun passaggio, portale o menu porta in una regione; cercando il luogo «regione» nei sorgenti C# fuori dai test e nei dati non si trova niente, salvo la conversione dei salvataggi.<br>• Una partita salvata prima di questa card si apre (D-50): chi era nella regione si ritrova davanti al portale della città.<br>• Prova del motore (estrazione e uscita dal piano 1 → città) e prova di livello 1 della conversione, viste rosse prima. |
| ND-02 | L'altare col portale del dungeon | Asset | Voxel artist | Media | Sì | — | — | D-87: in cima alla città verticale c'è l'altare col portale del dungeon. Serve a SNZ-141 | • Un modello voxel dell'altare col portale, nello stile del gioco e con la sua tavolozza, che da lontano si riconosce come la meta in cima alla città.<br>• Il portale ha un effetto che si muove (luce o vortice), leggero: resta fluido nelle tre qualità grafiche.<br>• Il dato del portale della città usa il modello nuovo; collisione e invito restano giusti; controlli dei livelli verdi.<br>• `strumenti/verifica_modelli` verde, elenco degli asset aggiornato.<br>• Render per la persona (nello scratchpad o in `mockups/proposte/`), che approva. |
| ND-03 → SNZ-345 | L'albero della classe: nodi, punti e sblocchi | Gameplay | Developer Godot (C#) | Alta | Sì | SNZ-19 (cambiata), SNZ-20 | — | D-90, RF-139: ogni classe ha nei dati un albero di nodi da sbloccare coi suoi punti. Qui le regole e i dati; il contenuto degli alberi è ND-06, la schermata ND-09 | • Ogni classe ha nei dati il suo albero: nodi con un costo in punti, i prerequisiti (altri nodi) e un effetto: sblocca un'abilità, applica un potenziamento (un modificatore già registrato) o sblocca una sottoclasse.<br>• La validazione all'avvio segnala un nodo con un prerequisito che non esiste, un ciclo di prerequisiti o un costo non positivo, con file, nodo e motivo.<br>• Ogni personaggio ha, per ogni classe, i suoi punti non spesi e i nodi sbloccati; restano dopo il salvataggio, dopo la morte e dopo il reset.<br>• Con punti sufficienti e prerequisiti sbloccati, sbloccare un nodo toglie il costo dai punti di quella classe e lo segna sbloccato; altrimenti è rifiutato con il motivo («Punti insufficienti», «Serve prima: ‹nodo›») e niente cambia.<br>• I punti di una classe si spendono solo nel suo albero; un potenziamento vale nelle run fatte con quella classe e non con le altre.<br>• Decide l'ospite; prova di livello 1 sulle regole e prova di rete (lo sblocco chiesto da un client), viste rosse prima.<br>• Nessun ramo del codice sugli ID di classi o nodi (E-1): un nodo di prova aggiunto ai dati, coi suoi testi, compare senza toccare il codice. |
| ND-04 → SNZ-347 | I punti di classe a fine run | Gameplay | Developer Godot (C#) | Alta | Sì | ND-03, SNZ-41, DG-13 | — (PA-37 (a) deciso: D-96) | D-90, RF-138: ogni run dà punti alla classe con cui si è fatta | • Quando un giocatore esce dal dungeon (estrazione, uscita dal piano 1, uscita dopo il boss) la sua run finisce e riceve i punti della classe con cui l'ha fatta, secondo la regola dei parametri (che cosa conta lo fissa il Game designer); compare «‹Classe›: +N punti».<br>• I punti vanno solo a quella classe; le altre non cambiano.<br>• Una run finita con la morte, anche divorati dal reset, dà i punti dimezzati (D-96: la metà, parametro, arrotondata per difetto).<br>• Ogni giocatore riceve i suoi: due giocatori nella stessa spedizione con classi diverse ricevono ognuno i punti della sua.<br>• Chi esce dalla partita a metà run e rientra (RF-03) continua la stessa run; i punti arrivano una volta sola.<br>• La fine della run pubblica un evento di dominio, a cui i punti reagiscono.<br>• Prova di livello 1 sulla regola, prova del motore (estrazione → punti) e prova di rete con due giocatori, viste rosse prima. |
| ND-05 → SNZ-348 | Niente più esperienza e livello del personaggio | Gameplay | Developer Godot (C#) | Alta | Sì | ND-03, ND-04 | — (PA-37 (b) deciso: D-96) | D-90, RF-137: tutta la crescita è per i punti di classe; esperienza e livello di SNZ-14 escono dal gioco | • Uccidere un nemico non dà esperienza, e non compare più nessun avviso «Livello N».<br>• Il personaggio non ha più livello né esperienza: vita massima, danno e le altre statistiche vengono dalla classe della run, dai potenziamenti sbloccati nel suo albero e dall'equipaggiamento. Un test di livello 1 lo verifica con e senza un nodo che dà vita.<br>• Le abilità sbloccate a un livello (SNZ-19, SNZ-20) diventano nodi dell'albero: la prima già sbloccata, la seconda da sbloccare.<br>• Nei parametri non restano soglie di esperienza né aumenti per livello.<br>• Un salvataggio di prima si apre (D-50): esperienza e livello spariscono e diventano punti della classe che il personaggio aveva, come dice D-96: 1 punto per ogni livello oltre il primo; le abilità già sbloccate restano sbloccate. Prova su un file campione.<br>• Nessun testo a schermo parla del livello del personaggio (il livello di difficoltà del dungeon resta). |
| ND-06 → SNZ-346 | Gli alberi delle due classi base | — (Esegue: `game-designer`) | Game designer | Alta | Sì | ND-03 | — (PA-31 deciso: D-95) | D-90, D-91, D-95: il contenuto degli alberi della MVP | • Ognuna delle 2 classi base, Guerriero e Arciere, ha un albero di 6-8 nodi: le 2 abilità di oggi (la prima già sbloccata), almeno 2 potenziamenti e 1 sottoclasse, con effetti già registrati.<br>• Ogni sottoclasse è una classe nei dati, con la classe madre, l'equipaggiamento base, le sue abilità e un suo albero di almeno 3 nodi.<br>• Costi dei nodi e regola dei punti per run stanno nei dati e nei parametri; una tabella dice in quante run si sblocca la sottoclasse, e la persona la approva.<br>• Nomi e descrizioni dei nodi in italiano e in inglese.<br>• La validazione all'avvio non trova errori. |
| ND-07 → SNZ-349 | La sottoclasse sbloccata diventa una classe con cui partire | Gameplay | Developer Godot (C#) | Alta | Sì | ND-03, ND-06 | — | D-91: una sottoclasse sbloccata resta per sempre e si può scegliere per la run dopo | • Sbloccando il nodo di una sottoclasse, la sottoclasse diventa una classe sbloccata del personaggio, per sempre; compare «Sottoclasse sbloccata: ‹nome›».<br>• Con la sottoclasse si gioca con le sue abilità e il suo equipaggiamento base, e i punti di quelle run vanno al suo albero.<br>• Prima dello sblocco non si può scegliere; dopo sì, anche dopo la morte, il reset e il salvataggio.<br>• Nessun ramo del codice sulla sottoclasse: è una classe dei dati.<br>• Prova di livello 1 e prova di rete, viste rosse prima. |
| ND-08 → SNZ-350 | La scelta della classe prima di ogni run | Gameplay | Developer Godot (C#) | Alta | Sì | ND-01, ND-07 | — (PA-39 deciso: D-97) | D-91, RF-140: la classe si sceglie all'altare, prima di attraversare il portale | • Prima di entrare nel dungeon dal portale il giocatore sceglie la classe della run fra le sue classi sbloccate; quella della run di prima è già proposta.<br>• La run si fa con quella classe: abilità, statistiche e potenziamenti del suo albero; durante la run la classe non cambia.<br>• Le abilità delle altre classi non si usano; l'equipaggiamento resta addosso.<br>• Equipaggiamento base (D-97): chi non ha addosso un'arma adatta alla classe scelta riceve gratis l'arma e l'armatura base della classe; chi ha di meglio lo tiene.<br>• Dopo l'uscita si può scegliere di nuovo.<br>• Decide l'ospite; prova di livello 1, prova del motore e prova di rete, viste rosse prima. |
| ND-09 → SNZ-351 | La schermata dell'albero della classe | UI | Developer Godot (C#) | Alta | Sì | ND-03 | — (PA-42 deciso: D-98) | RF-139, DIR-02: «in città ti sistemi la classe». Si apre alla gilda (D-98) | • Si apre con E alla gilda (D-98); nel dungeon non si apre.<br>• Mostra le classi sbloccate del personaggio; per ognuna l'albero coi nodi, il costo, i prerequisiti e i punti non spesi; nodi sbloccati, disponibili e bloccati si distinguono a colpo d'occhio.<br>• Scegliendo un nodo disponibile e confermando, il nodo si sblocca (ND-03) e la schermata si aggiorna; un nodo non disponibile mostra il motivo.<br>• Si usa con mouse e con controller; testi in italiano e in inglese.<br>• Si costruisce dai dati: la stessa schermata serve ogni classe, senza rami del codice sulla classe. |
| ND-10 → SNZ-350 (con ND-08) | La schermata della scelta della classe all'altare | UI | Developer Godot (C#) | Alta | Sì | ND-08 | — | D-91: la scelta di ND-08 a schermo | • Avvicinandosi al portale compare l'invito; con E si apre la scelta: le classi sbloccate con il nome, una riga di descrizione e le abilità sbloccate; la classe dell'ultima run è evidenziata.<br>• Confermando si entra nel dungeon (poi la scelta del piano di rientro, SNZ-173); annullando si resta all'altare.<br>• Si usa con mouse e con controller; testi in italiano e in inglese; l'elenco si costruisce dai dati. |
| ND-11 → SNZ-352 | Creazione del personaggio: la classe di partenza non è più fissa | UI | Developer Godot (C#) | Media | Sì | ND-08 | — | RF-141: alla creazione si sceglie la classe di partenza, che poi si cambia all'altare; il job resta fisso | • La schermata di SNZ-13 chiede nome, razza, job e classe di partenza (solo fra le classi base; le sottoclassi non compaiono).<br>• Sotto la classe c'è la riga «La classe si cambia prima di ogni run»; sotto il job «Il job non si cambia».<br>• La classe scelta è la prima classe sbloccata del personaggio, con 0 punti.<br>• Il criterio di SNZ-13 «Dopo la creazione classe e job non si cambiano più» vale solo per il job. |
| ND-12 | Le risorse nei piani del dungeon | Gameplay | Developer Godot (C#) | Alta | Sì | ND-01, SNZ-34, SNZ-39 | — | D-86, RF-132: senza regione, minerali ed erbe si raccolgono nel dungeon | • La composizione di ogni piano mette nodi di minerale e di erba e oggetti distruttibili nei punti segnati nelle stanze (con il level designer), nel numero dei dati del piano; con lo stesso seme, gli stessi nodi.<br>• Si raccolgono come in SNZ-34; un nodo raccolto resta esaurito fino al reset (nel dungeon non ricresce a giorni).<br>• Al reset nodi e distruttibili tornano, col seme nuovo.<br>• Tutti i giocatori vedono lo stesso stato dei nodi.<br>• Prova di livello 1 e prova del motore (raccolta, rientro nella stessa settimana, reset), viste rosse prima. |
| ND-13 | Il controllo che tutto il bottino si possa vendere | Strumenti | Developer Godot (C#) | Media | Sì | — | — | D-89, RF-133: si vende quasi tutto, quindi ogni oggetto del dungeon deve avere un compratore | • All'avvio la validazione dei dati segnala ogni oggetto che può comparire nel dungeon (bottino dei piani, dei nemici, dei nodi) che nessun mercante compra e che non è marcato non vendibile, con file, oggetto e motivo.<br>• Un oggetto marcato non vendibile non compare in nessuna lista «Vendi».<br>• Prova: un oggetto di prova nel bottino, senza compratore, fa fallire la validazione; vista rossa prima. |
| ND-14 | Chi compra il bottino e a quanto | — (Esegue: `game-designer`) | Game designer | Media | Sì | ND-12, ND-13 | PA-34 | D-88, D-89: il bottino si vende, e con le monete si sblocca l'hub | • Ogni oggetto del bottino del dungeon ha almeno un compratore fra fabbro ed erborista (o è marcato non vendibile) e un prezzo nella sua definizione; la validazione di ND-13 è verde.<br>• Una tabella dice in quante run di vendite si paga il prezzo dell'hub (PA-34) e la persona la approva. |
| ND-15 | Cominciare, rinascere e dormire in città | Gameplay | Developer Godot (C#) | Alta | Sì | SNZ-42, SNZ-23 | PA-36 | RF-131, PA-36: senza campo base condiviso, prima dell'hub si comincia, si rinasce e si dorme in città (proposta: la locanda) | • Una partita nuova e un personaggio nuovo cominciano in città, alla locanda, di giorno.<br>• Alla morte, e da divorati dal reset, chi non ha l'hub rinasce al letto della locanda; chi ce l'ha, al letto del suo hub.<br>• Si dorme al letto della locanda o dell'hub; la giornata si chiude quando tutti i presenti dormono, ognuno nel suo letto (RF-32).<br>• La locanda ha almeno 4 letti: il level designer la mette nella città di oggi, e SNZ-141 la riprende.<br>• Prova del motore e prova di rete, viste rosse prima. |
| ND-16 | L'hub personale: un luogo per ogni giocatore | Gameplay | Developer Godot (C#), con la rete | Alta | Sì | SNZ-35 (cambiata) | PA-33 | D-88, RF-134: l'hub non è più del gruppo: ogni giocatore ha il suo | • Ogni giocatore ha un hub suo: un luogo a sé, caricato dall'ospite per lui, con il suo stato (letto, lotto, postazione) nel salvataggio, legato al giocatore.<br>• Due giocatori nei rispettivi hub stanno in due luoghi diversi e non si vedono.<br>• (PA-33, proposta) Un compagno entra nell'hub di un altro solo quando il proprietario è dentro, e non usa le sue postazioni né il suo deposito.<br>• Un giocatore nuovo che si unisce alla partita ha il suo hub, bloccato.<br>• Città, dungeon e 4 hub caricati insieme hanno posti diversi (A-22); prova di livello 1.<br>• Prova di rete con due giocatori ognuno nel suo hub, vista rossa prima. |
| ND-17 | Sbloccare l'hub con le monete | Gameplay | Developer Godot (C#) | Alta | Sì | ND-16, SNZ-31 | PA-34 | D-88, RF-134: l'hub si paga con le monete delle vendite; prima non si lavora | • All'accesso dell'hub in città, chi non l'ha ancora sbloccato vede «Hub: ‹prezzo› monete»; con monete sufficienti conferma e lo sblocca: le monete si tolgono a lui solo, e si entra.<br>• Senza abbastanza monete compare «Monete insufficienti: ne servono ‹prezzo›» e niente cambia.<br>• Il prezzo è un parametro.<br>• Prima dello sblocco non si entra nell'hub e nessuna postazione dei job si usa; in città si compra e si vende come sempre.<br>• Lo sblocco è del solo giocatore e resta nel salvataggio.<br>• Decide l'ospite; prova di livello 1, prova del motore e prova di rete, viste rosse prima. |
| ND-18 | Il campo base diventa l'hub personale | Mondo | Level designer | Alta | Sì | SNZ-24, ND-16 | PA-33, PA-34 | D-88, PA-33: il luogo di SNZ-24 diventa il modello dell'hub di ciascuno | • Prima di costruire c'è una pianta approvata dalla persona.<br>• Conca, cascata e laghetto di SNZ-24 restano; la casa comune diventa la casa del giocatore, con un letto e il posto del deposito (se PA-35 lo apre anche da casa).<br>• C'è un lotto per la postazione del job (ND-19) e lo spazio libero per campo e cucina di dopo la MVP (DIR-03).<br>• Non ci sono la grande cassa né un baule del gruppo; le casse rimaste sono arredo.<br>• Il passaggio nella roccia porta all'accesso dell'hub in città.<br>• I controlli dei livelli sono verdi; i fotogrammi al secondo restano quelli di SNZ-24. |
| ND-19 | La postazione del job nell'hub | Gameplay | Developer Godot (C#) | Alta | Sì | ND-17, ND-18, SNZ-26, SNZ-27, SNZ-28 | PA-34 | D-88, D-92, RF-135: nell'hub il proprietario costruisce la postazione del suo job | • Nell'hub sbloccato il proprietario costruisce sul lotto, con monete e materiali come in SNZ-26, la postazione del suo job: la scelta offre solo quella (Fucina per il Fabbro, Laboratorio per l'Alchimista).<br>• Nell'hub di un altro non si costruisce niente.<br>• La postazione è del proprietario e resta nel salvataggio; usarla segue SNZ-27 e SNZ-28.<br>• Le lavorazioni prendono i materiali dallo zaino (e dal deposito, se PA-35 lo apre anche da casa).<br>• Prova di livello 1 e prova di rete, viste rosse prima. |

## 4. Da scrivere dopo le risposte (non sono card)

Dopo la MVP, quando la persona risponde a PA-30, PA-32, PA-40, PA-41 e PA-42: le razze della registrazione (una card per
razza); la classe del mago con bastoni e tomi; la gilda con le quest e le ricompense; la biblioteca; il pescatore e il
job del pescatore col laghetto dell'hub (SNZ-139); lo chef e la cucina dell'hub; il campo da coltivare; il mercante casuale
di ogni giorno; l'ordalia sulla terrazza dell'altare (DG-23); i piani oltre il decimo; le fogne come secondo dungeon.

## 5. La MVP nuova, in una riga

Città verticale con altare e portale, 2 mercanti, locanda, gilda con albero e deposito; un dungeon di 10 piani con le
risorse dentro; run a estrazione con la classe scelta all'altare, punti di classe e sottoclassi; il bottino che si vende;
l'hub personale sbloccato con le monete, con la postazione del job. L'elenco delle card è in `docs/BACKLOG.md`, «Riepilogo».
