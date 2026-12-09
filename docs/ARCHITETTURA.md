# Architettura — Sanzen

> **Versione 1.0** (09/12/2026), progetto BroTeam **SNZ**. Chiude il punto aperto **PA-07** (motore
> di gioco e architettura di rete) di `docs/REQUISITI.md` 0.3, sul backlog `docs/BACKLOG.md` 1.1.
> Le scelte sono dell'utente (09/12/2026): **Godot 4 .NET (C#)**, rete **diretta con UPnP e codice
> d'invito** (Tailscale/ZeroTier come ripiego, 0 €), **prova tecnica sulla rete prima di T-009** (una
> sessione). Le decisioni del registro (§10) sono approvate. Le sigle D-nn, RF-nn, RNF-nn, T-nnn sono
> quelle di requisiti e backlog; le decisioni dell'Architetto sono **A-nn**. Il confronto dei motori e
> dei trasporti scartati sta, in breve, nell'Appendice A.
>
> Nessuno strumento è stato installato né provato per scrivere questo documento: i punti marcati
> **[da verificare]** si confermano in **T-001** o nella **prova tecnica sulla rete** (§6.7).

## 0. Requisiti che guidano l'architettura

1. **Lavoro agentico**: chi sviluppa sono agenti che leggono e scrivono file di testo. Servono formati
   di scene, risorse e progetto leggibili e modificabili da testo, una CLI per build e test **senza
   finestre** (regola «Niente finestre visibili»), test automatici e un compilatore che dia un
   riscontro immediato.
2. **Cooperativa online 1-4 con un giocatore che ospita** (D-24, RF-02), i giocatori in **luoghi
   diversi nello stesso momento** (D-40), la **copia della partita a tutti i presenti** a ogni
   salvataggio (D-34), niente migrazione dell'ospite a caldo (RF-06: se l'ospite cade, si torna al menu).
3. **3D isometrico, voxel come stile** (D-01, D-29): il mondo non si modifica a blocchi, quindi
   **non serve un motore voxel** a chunk; bastano modelli voxel statici, pezzi d'ambiente a griglia e
   poche interazioni mirate (nodi, distruttibili, lotti). Grafica segnaposto (D-33), sostituibile (RNF-03).
4. **PC Windows, tastiera/mouse e controller con cambio a caldo** (D-26, RNF-02, T-004), **IT+EN**
   (RNF-01), **parametri fuori dal codice** (RNF-05).
5. **Costi e licenza**: gioco privato fra amici, forse pubblicato dopo: niente costi ricorrenti nella
   MVP, nessun vincolo di licenza che pesi su una pubblicazione futura.

## 1. Il motore: Godot 4, edizione .NET, con C# (A-01, A-02)

- **Licenza e costi**: MIT, gratuito, nessuna royalty, nessun account da attivare.
- **Testo**: scene (`.tscn`), risorse (`.tres`) e progetto (`project.godot`, `export_presets.cfg`)
  sono testo; i riferimenti fra file sono percorsi `res://` (più gli `uid://` delle versioni recenti,
  anch'essi testo).
- **Senza finestre**: il motore gira con `--headless` (niente finestra, niente audio); test,
  importazione e build si lanciano da riga di comando (§9.6).
- **C# e libreria pura**: le regole di gioco stanno in `Sanzen.Core`, senza riferimenti a Godot, e si
  verificano con `dotnet test` in secondi, rosso prima e verde dopo; il compilatore ferma gli errori
  d'API che con GDScript si vedrebbero solo eseguendo.
- **Rete**: `MultiplayerAPI` integrata (RPC, `MultiplayerSpawner`, `MultiplayerSynchronizer` con
  visibilità per peer) su ENet (UDP), classe `UPNP` integrata; il trasporto è sostituibile sotto
  `MultiplayerPeer` (§6.2).
- **Voxel**: mesh statiche (`ArrayMesh`) generate da un importatore nostro a partire da un formato
  voxel testuale (§7.4). Il modulo `godot_voxel` (terreno a chunk) non serve (D-29).
- **Attenzioni note**: esempi e componenti aggiuntivi spesso in GDScript (si possono usare, il codice
  nostro è C#); i modelli a volte confondono le API di Godot 3 e 4 (lo frenano compilatore e
  convenzioni, §9); niente predizione di rete pronta (per una cooperativa PvE non serve, §6.1).

## 2. Modello di rete

- **Ospite autorevole (listen server)**: l'ospite gioca e insieme simula la partita; gli altri sono
  client. Niente server dedicato, niente lockstep deterministico (A-03).
- **Niente migrazione dell'ospite a caldo**: se l'ospite cade, gli altri tornano al menu (RF-06); il
  cambio di ospite avviene fra due sessioni grazie alla copia condivisa (D-34, §6.5).
- **Trovarsi oltre il NAT** (A-07): **diretto con UPnP** (l'ospite apre la porta UDP sul router, il
  codice d'invito porta indirizzo e porta; 0 €, nessun servizio né account). Dove non funziona (CGNAT,
  UPnP spento) il ripiego documentato è una **rete privata virtuale** gratuita (Tailscale, ZeroTier):
  ognuno entra nella rete del gruppo e si unisce con l'indirizzo virtuale dell'ospite. Steam resta il
  passo naturale per una pubblicazione futura, come secondo trasporto (§6.2, Appendice A).

## 3. Che cosa resta da confermare

- In **T-001**: versione di Godot e dell'SDK .NET (§5), importazione headless (`--import`, o
  `--editor --quit` dove manca) [da verificare], esportazione Windows da riga di comando.
- Nella **prova tecnica sulla rete** (§6.7): repliche filtrate per luogo (§6.4) [da verificare],
  UPnP e codice d'invito, latenza in locale.

Le installazioni, la variabile `SANZEN_GODOT` e `git init` sono gesti della persona (§4, §5): non
sono stati fatti, e nessuna card li dà per fatti.

## 4. Le regole del repository

Le legge ogni agente all'inizio di ogni card.

1. **Solo formati di testo** sotto `gioco/` e `core/`: `.tscn`, `.tres`, `.cs`, `.json`, `.csv`,
   `.voxt`, `.livello`, `.cfg`, `.md`. **Vietati** `.scn`, `.res` e ogni risorsa binaria salvata
   dall'editor. Le uniche eccezioni binarie ammesse sono audio e font, in `gioco/asset/audio/` e
   `gioco/asset/font/`.
2. **Niente finestre**: il motore si lancia sempre con `--headless`; i test e le build solo dagli
   script di `strumenti/` (§9.6). Le prove che richiedono di vedere il gioco le fa la persona, con la
   lista di collaudo della card.
3. **Le regole di gioco stanno in `core/Sanzen.Core`**, che non fa riferimento a Godot; `gioco/src`
   le usa e le mostra. Una regola scritta in un nodo Godot è un difetto da review.
4. **I numeri stanno in `gioco/dati/parametri.json`** (RNF-05), i testi in `gioco/testi/testi.csv`
   (RNF-01): né numeri di bilanciamento né testi a schermo nel codice.
5. `gioco/.godot/`, `bin/`, `obj/`, `build/` non si versionano (`.gitignore`).
6. La versione di Godot e quella dell'SDK .NET sono fissate in `docs/ARCHITETTURA.md` §5 e in
   `global.json`; cambiarle è una decisione a registro.

Nota: `E:\Documents\Sanzen` non è ancora un repository git. L'inizializzazione è un gesto della
persona, non ancora fatto: nessuna card lo dà per fatto, e il lavoro nei worktree comincia dopo.

## 5. Ambiente di sviluppo (gesti della persona)

Da installare a cura della persona, con il permesso una tantum per T-001 (regola «Niente rete e
niente installazioni»). **Non ancora fatto né chiesto**: T-001 comincia da qui, e un agente che non
trova questi strumenti si ferma e lo dice nel rapporto.

- **Godot 4, edizione .NET**, l'ultima stabile al momento (≥ 4.5) [da verificare], con i **modelli di
  esportazione** Windows della stessa versione.
- **SDK .NET** richiesto da quella versione di Godot (8 o successivo), fissato in `global.json`.
- I **pacchetti NuGet** dei test (xUnit, gdUnit4Net) al primo `dotnet restore`: un download, quindi
  anch'esso col permesso della persona.

Il percorso dell'eseguibile di Godot lo legge `strumenti/` dalla variabile `SANZEN_GODOT`, che la
persona imposta: nessun percorso di macchina nel repository.

## 6. Rete

### 6.1 Ruoli e autorità (A-03, A-04)

| Cosa | Chi decide |
|---|---|
| Movimento e orientamento del **proprio** personaggio | Il **client** (lo simula e invia posizione e direzione a 30 Hz); l'ospite controlla la plausibilità (velocità massima del parametro, collisioni grossolane) e in caso contrario lo riporta all'ultima posizione buona |
| Intenzioni del giocatore (attacca, usa abilità, raccogli, interagisci, compra, costruisci, dormi) | Il client **chiede**, l'ospite **decide** e applica |
| Nemici, danni, morti, bottino, oggetti a terra, nodi, distruttibili, baule, lotti, monete, reputazione, tempo di gioco, dungeon | **Ospite** |
| Salvataggio | **Ospite**, poi copia ai presenti (§6.5) |

Fra amici non serve un anticheat: la fiducia sul movimento rende il proprio personaggio reattivo senza
predizione e correzione. Ogni conflitto (due raccolgono lo stesso oggetto, T-010) lo risolve l'ospite
nell'ordine d'arrivo: vince la prima richiesta, la seconda riceve un rifiuto silenzioso.

### 6.2 Trasporto (A-07)

Il gioco usa solo `MultiplayerApi` di Godot; il trasporto si crea in un unico punto,
`gioco/src/Net/Transport/ITransportFactory.cs`, con un'implementazione per la MVP:
`EnetUpnpTransport` (ENet su UDP, porta di default **27450** dal parametro, apertura con `UPNP`).
Steam o un relay si aggiungeranno come altre implementazioni, senza toccare il resto.

**Codice d'invito (T-009)**: «Ospita» mostra un codice copiabile, `SNZ-` seguito dalla codifica Base32
di indirizzo pubblico, indirizzo di rete locale e porta; «Unisciti» accetta il codice **o** un indirizzo
`ip:porta` scritto a mano (serve per la rete privata virtuale). Se UPnP fallisce, «Ospita» lo dice e
rimanda alla pagina del README sulla rete privata virtuale.

### 6.3 Frequenze e repliche

- Fisica e logica dell'ospite a **30 tick/s**; stato delle entità mobili inviato a **20 Hz**,
  interpolato sul client con 100 ms di ritardo; eventi (colpi, morti, raccolte) come RPC affidabili.
- Il criterio di T-010 (vedersi muovere entro mezzo secondo in rete domestica) sta largamente in questi
  numeri.

### 6.4 Luoghi diversi nello stesso momento (D-40, A-05)

- Ogni **luogo** (campo base, città, regione, dungeon) è un sottoalbero `Location` sotto `World`, in
  un **unico** `World3D`, spostato di **2000 m** sull'asse X per indice (campo base 0, città 1,
  regione 2, dungeon 3): le fisiche non si toccano e la precisione dei float resta sotto il millimetro.
- L'ospite **carica e simula solo i luoghi con almeno un giocatore**. Un luogo vuoto vive solo nei
  dati di salvataggio: ciò che deve cambiare col tempo (ricrescita dei nodi, ritorno dei goblin,
  timer di reset) è scritto come **istante di gioco di scadenza** e si applica quando il luogo si
  ricarica (A-06). È anche ciò che rende vero D-17 senza codice in più.
- Un client carica **solo il luogo del suo personaggio**. L'ospite gli replica solo le entità di quel
  luogo (visibilità per peer di `MultiplayerSynchronizer`) [da verificare nella prova tecnica sulla rete: anche la
  comparsa/sparizione dei nodi di `MultiplayerSpawner` va filtrata per luogo].
- Ambiente e luce (cozy/cupo, RNF-04; giorno/notte) li applica ogni macchina in base al luogo del
  **proprio** giocatore: sono solo visivi.

### 6.5 Copia della partita e cambio di ospite (D-34, T-012, A-08)

- Ogni partita ha un `campaignId` (UUID) e una **`revision`** intera che l'ospite incrementa a ogni
  salvataggio. Il criterio «copia più recente» di T-012 confronta prima `revision` e poi, per il
  messaggio, mostra il `gameDay` delle due copie.
- A ogni salvataggio l'ospite serializza la partita (JSON, §8), la comprime (gzip), ne calcola lo
  SHA-256 e la invia a ogni client presente come messaggio affidabile, a blocchi da 32 KB. Il client
  ricompone, verifica l'hash e la scrive con la stessa scrittura atomica dell'ospite (temporaneo, poi
  sostituzione, T-008); la partita compare così nel suo «Continua».
- **Ingresso** (handshake, primo messaggio): il client manda `gameVersion`, `memberId`, nome,
  `campaignId` e `revision` della sua copia (se ce l'ha). L'ospite risponde, nell'ordine: «Versione
  diversa» se `gameVersion` non coincide; «Partita piena» con 4 giocatori (RF-02); se la copia del
  client è più recente, avviso a entrambi (T-012) e attesa della conferma dell'ospite; altrimenti
  accoglie (personaggio esistente o creazione, T-011).
- **Identità del membro**: al primo avvio il gioco genera un `memberId` (UUID) e lo salva nelle
  impostazioni locali; il personaggio è legato al `memberId` (RF-04). Non è un'autenticazione: tra
  amici basta (A-09).

### 6.6 Uscite e cadute

- Un client che esce o cade: l'ospite salva il suo personaggio nello stato attuale (o al campo base
  con ciò che ha addosso, se era nel dungeon: D-42) e lo toglie dal mondo.
- L'ospite che esce: salva e chiude la sessione, i client tornano al menu con «L'ospite ha lasciato la
  partita» (RF-06). Un'uscita improvvisa dell'ospite lascia valida l'ultima copia ricevuta da tutti.

### 6.7 Prova tecnica sulla rete (A-15)

Decisa dall'utente: prima di T-009, una card di prova tecnica di **una sessione** (la scrive
l'analista nel backlog). Contenuto atteso: un ospite e due client headless sulla stessa macchina, due
luoghi, repliche filtrate per luogo, apertura UPnP e codice d'invito, misura della latenza in locale.
Conferma o corregge i punti [da verificare] di §6.2 e §6.4, e il suo esito aggiorna questo documento,
prima che le card di Rete li diano per acquisiti.

## 7. Ossatura del progetto

### 7.1 Albero

```
Sanzen/
├─ docs/                         requisiti, backlog, architettura, fonti
├─ Sanzen.sln                    soluzione .NET: core, test e progetto Godot
├─ global.json                   versione fissata dell'SDK .NET
├─ core/
│  ├─ Sanzen.Core/               regole di gioco pure, senza Godot (§7.2)
│  └─ Sanzen.Core.Tests/         xUnit: livello 1 dei test
├─ gioco/                        progetto Godot (project.godot, Sanzen.csproj, export_presets.cfg)
│  ├─ src/                       C# che dipende da Godot, per area (§7.2)
│  ├─ scenes/                    .tscn: una cartella per area, stessa divisione di src/
│  ├─ dati/                      JSON: parametri e definizioni (§8.1)
│  ├─ testi/testi.csv            traduzioni IT/EN
│  ├─ livelli/                   .livello: campo base, città, regione, stanze (§7.5)
│  ├─ asset/
│  │  ├─ voxel/                  .voxt: modelli e pezzi (§7.4)
│  │  ├─ materiali/              .tres
│  │  ├─ audio/ · font/          binari ammessi (§4)
│  │  └─ ELENCO.md               file → uso (criterio di T-005 e T-006)
│  └─ test/                      livello 2: test col motore headless
├─ strumenti/                    script di build, test, prove di rete (PowerShell + sh)
└─ build/                        uscita delle build (non versionata)
```

### 7.2 Moduli per area

| Area (backlog) | In `core/Sanzen.Core/` (puro) | In `gioco/src/` (Godot) |
|---|---|---|
| **Strumenti** | `Data/` caricamento e validazione di parametri e definizioni (T-002); `Save/` modello, serializzazione, migrazioni, scrittura atomica (T-008) | `Boot/` avvio, lettura impostazioni, errori di parametri a schermo; importatore voxel `Tools/VoxtImporter` (plugin editor C#) |
| **Gameplay** | `Rules/` personaggio, statistiche, inventario, combattimento (calcolo danni e cooldown), economia, costruzione, lavorazione, tempo e calendario, dungeon (composizione col seme, timer, reset), morte e corpi, evoluzione; `Sim/GameState` lo stato vivo della partita | `Gameplay/` nodi di giocatori, nemici (IA e animazione), proiettili, interazioni; traducono input e fisica in chiamate a `Rules/` |
| **Mondo** | `Levels/` lettura del formato `.livello` e dei marcatori, grafo delle stanze | `World/` costruzione dei luoghi da `.livello` in `GridMap`, `World`, `Location`, camera isometrica |
| **Rete** | `Net/Protocol` messaggi (record C#) e loro serializzazione, handshake, confronto di revisioni | `Net/` sessione, trasporto (§6.2), RPC, sincronizzatori, copia della partita |
| **UI** | — (nessuna regola) | `UI/` menu, opzioni, creazione personaggio, inventario, negozio, lavorazione, mappa, HUD; focus per controller |
| **Asset** | `Voxel/` lettura `.voxt` e generazione della mesh (greedy meshing) come array di vertici | `asset/` e `Tools/VoxtImporter` che produce `ArrayMesh` |
| **Audio** | — | `Audio/` bus Musica ed Effetti (dopo la MVP, T-054) |

Dipendenze ammesse: `gioco/src` → `Sanzen.Core`; mai il contrario. Dentro `gioco/src`, `UI` legge lo
stato e manda intenzioni, non modifica lo stato da sé.

### 7.3 Scena principale e flusso

`Main.tscn` contiene `Boot` (carica impostazioni, parametri e testi), `Session` (rete), `World`
(luoghi) e `UiRoot` (schermate). Il menu (T-007) non usa la rete; «Nuova partita» e «Continua»
avviano comunque una sessione ENet da ospite **senza porte aperte** (si gioca da soli con lo stesso
codice della cooperativa: T-009, «anche da soli»); «Ospita» la apre agli altri.

Camera: `Camera3D` ortogonale, rotazione (-35,264°, 45°, 0), che segue il giocatore locale (T-004).
Input: azioni della `InputMap` definite in `project.godot`, ognuna con tasto e comando del controller;
il dispositivo attivo è l'ultimo usato (cambio a caldo, T-004).

### 7.4 Il voxel: formato testuale `.voxt` (A-10)

Un modello voxel è un file di testo che un agente scrive e legge, sul modello del ritratto di BroTeam:

```text
sanzen-voxt 1
nome goblin_corpo
dimensioni 12 14 8          // x (larghezza), y (altezza), z (profondità), in voxel
pivot 6 0 4                 // punto d'appoggio, in voxel
tavolozza
g #5a8f3c pelle
G #3f6b2a pelle in ombra
s #6b4a2b stracci
strato 0                    // y = 0, poi z righe di x simboli; '.' è vuoto
....gg....gg
...
strato 1
...
```

- Negli esempi di §7.4 e §7.5 ciò che segue `//` è una spiegazione e non fa parte del formato; la
  sintassi esatta (commenti, errori di lettura) la fissa la card che scrive il lettore.
- **Scala**: 1 voxel = **1/16 m** (A-11); un pezzo d'ambiente occupa una cella di griglia di 1 m
  (16×16 voxel di base). Personaggi alti ~26 voxel (~1,6 m).
- L'importatore (`Tools/VoxtImporter`, con la logica in `Sanzen.Core/Voxel`) genera una mesh con
  **greedy meshing** e colori per vertice, un solo materiale per tavolozza; la collisione dei pezzi
  d'ambiente è un box per cella, non la mesh.
- **Animazioni segnaposto** (T-005: fermo, cammina, attacca, muore): un modello è un insieme di
  **parti rigide** (`goblin_testa.voxt`, `goblin_corpo.voxt`, …) montate in un `.tscn` con un
  `AnimationPlayer` (tracce di posizione e rotazione in `.tres`, testo).
- **Aspetto "rotto"** e nodi esauriti (T-006, T-034): un secondo `.voxt` per lo stato, scambiato dal
  nodo Godot.
- Per un artista umano più avanti: un convertitore `.vox` (MagicaVoxel) → `.voxt` in `strumenti/`,
  così la sorgente del repository resta testo.

### 7.5 Luoghi e stanze: formato `.livello` (A-12)

Ogni luogo e ogni stanza del dungeon è un file di testo a strati, letto a runtime da `Sanzen.Core/Levels`
e costruito in un `GridMap` (celle di 1 m) con la `MeshLibrary` dei pezzi:

```text
sanzen-livello 1
nome stanza_cripta_01
tipo stanza                 // campo_base | citta | regione | stanza_ingresso | stanza | stanza_boss
dimensioni 16 3 16          // x, strati (y), z, in celle
legenda
# pavimento_pietra_scura
M muro_pietra_scura
. vuoto
strato 0
################
...
strato 1
M..............M
...
marcatori
uscita nord 8 0 0
nemico 5 1 7
bottino 10 1 3
distruttibile 3 1 12
```

I marcatori nominano i punti funzionali (uscite N/S/E/O di T-038; nemici, bottino, distruttibili;
portale, ingresso del dungeon, nodi, lotti, letto, baule, mercanti). Gli identificatori dei pezzi sono
quelli di `gioco/dati/pezzi.json` e di `asset/ELENCO.md`. Un controllo in `Sanzen.Core.Tests`
verifica per ogni `.livello` che simboli e marcatori siano noti e, per la regione, che ogni marcatore
sia raggiungibile dal portale (criterio di T-033) con una visita in ampiezza sulle celle calpestabili.

## 8. Modello dei dati

### 8.1 Dati statici (in `gioco/dati/`, JSON, chiavi camelCase, identificatori snake_case)

| File | Contenuto |
|---|---|
| `parametri.json` | Tutti i numeri di bilanciamento (RNF-05, T-002): durata del giorno, timer di reset, vite, danni, cooldown, prezzi, soglie, giorni di ricrescita, porta di rete. Un parametro mancante o non valido: messaggio all'avvio col suo percorso (es. `player.maxHealth`) |
| `oggetti.json` | Definizioni degli oggetti: id, tipo (arma, armatura, pozione, risorsa, prodotto), impilabile, valori |
| `classi.json`, `razze.json`, `job.json` | Classi con abilità, razza MVP, job con struttura |
| `strutture.json`, `ricette.json` | Strutture costruibili (costo, job), ricette di Fucina e Laboratorio |
| `mercanti.json` | Mercanti, cataloghi, soglie e premi di reputazione |
| `specie.json` | Specie, stadi, soglie evolutive, regola della memoria della specie |
| `pezzi.json` | Pezzi d'ambiente: id, file `.voxt`, calpestabile, distruttibile |

### 8.2 Salvataggio della partita (A-08, A-13)

Un file per partita: `user://campaigns/<campaignId>/campaign.json` (con `use_custom_user_dir`, in
`%APPDATA%\Sanzen`), scritto in modo atomico (T-008). Impostazioni locali a parte, in
`user://settings.json` (`memberId`, nome, lingua). Schema (le liste sono array di oggetti):

```text
Campaign
  schemaVersion: int            versione dello schema, con migrazioni in Core/Save/Migrations
  campaignId: uuid · name: string · revision: int · savedAt: ISO-8601 · gameVersion: string
  time: { gameDay: int, minuteOfDay: int, totalGameMinutes: long }        (T-023)
  members:    [ { memberId, displayName } ]
  characters: [ { characterId, memberId, name, race, characterClass, job,
                  level, experience, coins,
                  inventory: [ItemStack|null] (posti fissi), equipment: { weapon, armor },
                  location: { locationId, x, y, z },
                  dungeonLocks: [ { dungeonId, untilResetIndex } ] } ]       (T-044)
  baseCamp:   { plots: [ { plotId, structureId|null } ], sharedChest: [ItemStack] }  (T-025, T-026)
  town:       { reputation: [ { merchantId, points } ] }                      (D-41)
  regions:    [ { regionId, dungeonDiscovered: bool,
                  nodes:      [ { nodeId, depletedUntilMinute|null } ],
                  breakables: [ { breakableId, brokenUntilMinute|null } ],
                  camps:      [ { spawnId, deadUntilMinute|null } ],
                  corpses:    [Corpse], groundItems: [GroundItem] } ]
  dungeons:   [ { dungeonId, regionId, seed: int, resetIndex: int,
                  layout: [ { roomId, gridX, gridZ, exits: [ "N"|"S"|"E"|"W" ] } ],
                  state: "fresh"|"occupied"|"awaiting_reset",
                  resetRemainingMinutes: int|null,                          (T-041)
                  enemies: [ { enemyId, species, stage, evolutionXp, alive, roomId, x, y, z,
                               carriedLoot: [ { fromCharacterId, items: [ItemStack] } ] } ],
                  lootTaken: [ spawnPointId ], brokenBreakables: [ breakableId ],
                  corpses: [Corpse], groundItems: [GroundItem],
                  speciesMemory: [ { species, veteransLastExpedition: int } ] } ]  (T-047)
ItemStack  = { itemInstanceId, itemId, quantity }
Corpse     = { corpseId, characterId, killerEnemyId|null, items: [ItemStack], coins, x, y, z,
               expiresAtMinute|null }
GroundItem = { itemStack: ItemStack, x, y, z }
```

Regole: gli istanti futuri sono in **minuti di gioco totali** (`totalGameMinutes`), che scorrono solo a
partita aperta (D-23, D-17); i portatori di bottino (T-045) sono i nemici con `carriedLoot` non vuoto e
sopravvivono al reset; l'identità di un oggetto (`itemInstanceId`) serve ai conflitti di raccolta.
Ogni card che aggiunge dati aggiunge qui i suoi campi, aggiorna questo schema e, se cambia un campo
esistente, scrive la migrazione e alza `schemaVersion`.

## 9. Convenzioni di codice

### 9.1 Lingua

**Codice, dati e chiavi in inglese**; commenti, documenti, messaggi di commit in italiano (A-14).
Le API di Godot e .NET sono in inglese e i modelli sbagliano meno; il glossario lega i due mondi:

| Italiano | Codice | Italiano | Codice |
|---|---|---|---|
| Partita | `Campaign` | Luogo | `Location` |
| Membro / Ospite | `Member` / `Host` | Campo base / Città / Regione | `BaseCamp` / `Town` / `Region` |
| Sessione | `Session` | Stanza / Lotto / Struttura | `Room` / `Plot` / `Structure` |
| Personaggio / Classe / Razza | `Character` / `CharacterClass` / `Race` | Fucina / Laboratorio | `Forge` / `Laboratory` |
| Addosso | `Carried` | Baule condiviso | `SharedChest` |
| Spedizione | `Expedition` | Corpo | `Corpse` |
| Memoria evolutiva | `EvolutionMemory` | Portatore | `LootCarrier` |
| Nodo di risorse / Distruttibile | `ResourceNode` / `Breakable` | Mercante / Reputazione / Monete | `Merchant` / `Reputation` / `Coins` |
| Specie / Stadio | `Species` / `Stage` | Giorno di gioco / Tempo di gioco | `GameDay` / `GameTime` |

### 9.2 C#

- Convenzioni .NET: `PascalCase` per tipi, metodi, proprietà; `_camelCase` per i campi privati;
  namespace a livello di file (`namespace Sanzen.Core.Rules;`); un tipo per file, il file col nome del tipo.
- `<Nullable>enable</Nullable>` e `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in tutti i
  progetti; `dotnet format --verify-no-changes` nella verifica di ogni card.
- **Core deterministico**: niente `DateTime.Now`, niente `Random` globale, niente stato statico
  mutabile; il tempo arriva da `IGameClock`, il caso da un `Rng` con seme passato esplicitamente
  (la composizione del dungeon si ripete dal `seed`, T-039).
- Errori: un esito atteso (inventario pieno, job sbagliato, monete insufficienti) è un risultato
  `Result`/`Result<T>` con un codice (`InventoryFull`, `JobRequired`…) che la UI traduce con la chiave
  `error.<codice>`; un'eccezione è solo un difetto.
- Godot: i nodi C# sono `partial` e sottili; segnali Godot solo verso la UI, eventi C# dentro Core.
  RPC solo nelle classi di `gioco/src/Net`.

### 9.3 Scene e risorse

- Nomi di file `snake_case` (`goblin_veteran.tscn`), nomi di nodo `PascalCase`.
- Una scena per entità o schermata; niente scene oltre ~200 righe di testo: si scompongono.
- Chi modifica un `.tscn` a mano verifica che il progetto si importi in headless senza errori
  (`strumenti/import`), che è parte della verifica della card.

### 9.4 Testi

`gioco/testi/testi.csv` con colonne `keys,it,en`; chiavi `area.schermata.voce` (`menu.main.host`,
`error.inventory_full`). Una chiave mancante si vede come chiave (T-003), e un test controlla che ogni
chiave abbia entrambe le lingue.

### 9.5 Test

| Livello | Dove | Come si lancia | Per che cosa |
|---|---|---|---|
| 1 | `core/Sanzen.Core.Tests` | `dotnet test` | Ogni regola di gioco, salvataggio e migrazioni, formati `.voxt`/`.livello`, parametri |
| 2 | `gioco/test` | Godot `--headless` con gdUnit4Net (o runner nostro) | Scene che si caricano, input simulato, costruzione dei luoghi, UI navigabile col solo controller |
| 3 | `strumenti/net-test` | 1 ospite + 1-3 client headless sulla stessa macchina, bot che giocano | Ingresso, partita piena, repliche, conflitti, copia del salvataggio, e la prova di durata di T-010 con confronto periodico dell'hash dello stato fra le macchine |

Ogni card di Gameplay porta test di livello 1 (rosso prima, verde dopo); le card di Rete un test di
livello 3; ciò che si giudica solo a occhio (aspetto, tono, leggibilità) va nella lista di collaudo
manuale della card, per la persona.

### 9.6 Comandi (in `strumenti/`, uno script per verbo)

`build` (esportazione Windows in `build/`), `test-core`, `test-game`, `test-net`, `import`, `format`.
Ogni script lancia Godot solo con `--headless`, legge il percorso da `SANZEN_GODOT`, termina col codice
d'uscita del test e scrive l'uscita lunga in un file sotto `build/log/`.

## 10. Registro delle decisioni

Tutte del 09/12/2026, **approvate**: fonte, la scelta dell'utente del 09/12/2026 (motore Godot 4 .NET,
rete diretta con UPnP e codice d'invito, prova tecnica sulla rete prima di T-009).

| # | Decisione | Motivo |
|---|---|---|
| A-01 | Motore: **Godot 4, edizione .NET** | Formati testuali leggibili, CLI headless, editor, MIT senza account né costi |
| A-02 | Linguaggio **C#**; regole in una libreria pura `Sanzen.Core` | Il compilatore e `dotnet test` danno agli agenti un riscontro rapido senza motore |
| A-03 | **Ospite autorevole** (listen server), niente migrazione a caldo | È ciò che chiedono D-24 e RF-06; nessun server da gestire |
| A-04 | Movimento del proprio personaggio deciso dal client, con controllo di plausibilità; tutto il resto dall'ospite | Reattività senza predizione; fra amici basta |
| A-05 | Luoghi in un unico `World3D`, a 2000 m l'uno dall'altro; repliche filtrate per luogo | D-40 con il minimo di macchinario |
| A-06 | Si simulano solo i luoghi occupati; i cambi a tempo sono istanti di scadenza in minuti di gioco | Meno carico sull'ospite; D-17 vero per costruzione |
| A-07 | Trasporto MVP: ENet diretto + UPnP con codice d'invito, ripiego rete privata virtuale; Steam dopo, dietro `ITransportFactory` | Costo zero e gioco privato; pubblicare non richiede di rifare la rete |
| A-08 | Copia della partita: JSON compresso, `revision` crescente, hash, scrittura atomica sul client | D-34 e T-012 con un solo formato di salvataggio |
| A-09 | Identità del membro: `memberId` generato al primo avvio, senza autenticazione | RF-04 fra amici, nessun account |
| A-10 | Voxel in formato testuale `.voxt`, mesh generata dall'importatore con greedy meshing | Gli agenti scrivono gli asset come testo; nessun motore voxel (D-29) |
| A-11 | Scala: 1 voxel = 1/16 m, griglia d'ambiente di 1 m | Coerenza fra pezzi, personaggi e collisioni |
| A-12 | Luoghi e stanze in formato testuale `.livello`, costruiti a runtime in `GridMap` | Livelli leggibili, verificabili da test, nessun editor obbligatorio |
| A-13 | Salvataggio JSON con `schemaVersion` e migrazioni in Core | Leggibile, diffabile, testabile; regge le card che aggiungono dati |
| A-14 | Codice in inglese, documenti e commenti in italiano, con glossario | API e modelli in inglese; dominio e team in italiano |
| A-15 | Prova tecnica sulla rete, di una sessione, prima di T-009 | Conferma i punti [da verificare] della rete prima che le card li diano per acquisiti |

## Appendice A — Alternative scartate (09/12/2026)

Per non rimetterle in discussione per sbaglio; il confronto completo è nella versione 0.1.

| Alternativa | Perché no |
|---|---|
| **Unity 6** (C#) | Scene e prefab YAML con riferimenti `fileID`/`guid` legati ai `.meta`, fragili da modificare a mano; licenza proprietaria con attivazione via account anche in batchmode; installazione pesante e test lenti. Rete completa (Netcode, Unity Relay), ma non serve per una cooperativa 1-4 |
| **Bevy** (Rust) | Tutto codice e ottimo da testare, ma API che si rompono ogni pochi mesi e che i modelli conoscono in modo datato; niente editor; rete, UI e localizzazione da comporre con crate esterni |
| **Unreal Engine 5** | Blueprint, livelli e asset binari (`.uasset`, `.umap`), illeggibili per un agente; installazione enorme; royalty oltre 1 M$ |
| **GDScript** al posto di C# | Nessun compilatore che fermi gli errori d'API prima dell'esecuzione; la logica non si prova fuori dal motore |
| **Steam** come trasporto della MVP | 100 $ una tantum e un account Steamworks con dati fiscali; resta il trasporto per una pubblicazione futura, dietro `ITransportFactory` |
| **Epic Online Services** | Gratuito con relay, ma account sviluppatore e un SDK da integrare: più lavoro del bisogno |
| **Relay proprio** (es. *noray*) | Circa 5 €/mese e un server da tenere acceso |
