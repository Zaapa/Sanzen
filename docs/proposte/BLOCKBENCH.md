# Proposta — Blockbench per i modelli di Sanzen

> **Proposta dell'Architetto, 11/12/2026, approvata dall'utente l'11/12/2026** (decisioni in §8): tutto
> in Blockbench, importatore nostro del `.bbmodel`, texture in PNG separati, prima la prova di §7.
> **Dal 12/12/2026 il contenuto è passato in `docs/ARCHITETTURA.md` 1.4** (§4 regola 1, §5, §7.4, registro
> A-28 … A-31) e in `docs/BACKLOG.md` 1.6 (T-060, T-062 … T-065): dove questo documento dice altro, valgono
> quelli. Qui restano il confronto, le ragioni e l'esito della prova. Ogni sezione passata lo dice in testa.
> `docs/STILE-VOXEL.md` si riscrive a parte. Le decisioni qui sotto sono numerate **P-1 … P-9**.

## 0. Il problema, in breve

Dopo una decina di giri il modello base non soddisfa l'utente. I tre riferimenti
(`docs/fonti/stile/*.webp`) sono personaggi **a parallelepipedi con texture a pixel**, lo stile di
Blockbench e di Minecraft: blocchi a facce piane, una grana di 1 texel ogni 1/16 m, orecchie e accessori
fatti di blocchi anche ruotati, ambienti di cubi texturizzati 16 × 16. Noi invece:

- **scriviamo ogni voxel** da Python (`prova/genera_base.py` → `.voxt`), anche se il base è già pensato
  a scatole (`scatola(...)`): la forma è fatta di blocchi, il file no;
- **giudichiamo con un'anteprima fatta in casa** (`prova/tavola_voxt.py`), che imita una luce e
  un'occlusione che il gioco non ha ancora, quindi ogni giro corregge anche l'anteprima;
- **l'utente non può mettere le mani sul modello**: ogni ritocco passa da una descrizione a parole, un
  giro di agente e un'altra anteprima.

Il terzo punto pesa più del formato: un editor in cui l'utente sposta un blocco col mouse in un minuto,
e in cui l'agente vede lo stesso modello con lo stesso renderer, chiude i giri.

## 1. Le opzioni a confronto

- **(A) Tutto in Blockbench**: personaggi, nemici, moduli, oggetti e pezzi d'ambiente sono `.bbmodel`
  (JSON) nel repository; l'agente li crea e li modifica col server MCP headless e li guarda coi suoi
  render; l'utente li apre e li ritocca in Blockbench desktop; Godot li importa.
- **(B) Restare sui `.voxt`**, migliorando gli strumenti (anteprima, eventualmente MagicaVoxel per
  l'utente con un convertitore `.vox` → `.voxt`, già previsto in §7.4).
- **(C) Ibrido**: personaggi e oggetti animati in Blockbench, ambiente in `.voxt`.

| Criterio | (A) Blockbench | (B) `.voxt` | (C) Ibrido |
|---|---|---|---|
| **Qualità rispetto ai riferimenti** | La stessa tecnica dei riferimenti: blocchi + texture 1 texel = 1/16 m; blocchi ruotati (orecchie a punta, sciarpa, arma) senza scalini | Per le forme allineate alla griglia la resa può essere la stessa; i blocchi ruotati diventano scalinate; nessuna sotto-unità | Come A per i personaggi; l'ambiente dei riferimenti (cubi texturizzati) in `.voxt` costa 4096 voxel per cubo e non guadagna niente |
| **Come l'agente vede il lavoro** | `bbmodel_render` / `bbmodel_contact_sheet`: PNG dal renderer di Blockbench, più viste in un foglio, che l'agente legge con Read; `bbmodel_outline`/`find_elements` per i numeri | L'anteprima nostra, da mantenere e da tarare (oggi è parte del problema) | Due modi di vedere, due strumenti |
| **Come l'utente lo corregge** | Apre il `.bbmodel` in Blockbench, sposta/ridimensiona i blocchi, salva; l'agente legge il diff | A parole, o in MagicaVoxel (senza ossa, pivot né animazioni) col convertitore | A per i personaggi, B per l'ambiente |
| **Ossa, pivot, animazioni condivise** | Gruppi = ossa col loro `origin` (pivot); animazioni per osso nel file; condivise fra specie perché nomi e gerarchia sono gli stessi (§3.4) | Nel file `.montaggio` nostro e nelle tracce `.tres` scritte a mano | Come A |
| **Moduli figli dell'osso (opzione C dell'utente)** | Un `.bbmodel` per modulo; nel base un **locator** `socket_*` sotto l'osso; in Godot `Marker3D` e il modulo istanziato come suo figlio (§5) | Come oggi: `mod_*.voxt` sul socket del montaggio | Come A |
| **Import in Godot** | Importatore nostro `.bbmodel` → scena (§2, raccomandato), senza glTF | T-060 com'è (greedy meshing) | Due importatori |
| **Testabile headless** | Lettura e mesh in `Sanzen.Core` con `dotnet test`; `--import` headless; il render dell'MCP vuole una GPU (la macchina ne ha una, §4) | Sì, tutto in Core | Sì, il doppio del lavoro |
| **Diff in git** | JSON: un blocco cambiato è una riga di `from`/`to`/`origin`; la texture è un PNG piccolo accanto al file (P-4): illeggibile nel diff, leggibile nel render | Strati di simboli: leggibili per un modulo, rumorosi per un corpo (ogni giro riscrive centinaia di righe) | Entrambe le cose |
| **Dipendenze e costi** | 0 €. Blockbench (GPL-3.0, solo strumento), Node ≥ 23.6 per il server headless, il server MCP di terzi | 0 €, niente di nuovo | 0 €, la somma |
| **Rischi** | Plugin di terzi (manutenzione, cambi di formato); `risky_eval` solo sul plugin desktop, che non proponiamo agli agenti (§4); Node e GPU per il render | Il rischio è quello che già vediamo: giri che non convergono | Due formati, due stili da tenere coerenti |

**Raccomandazione: (A), tutto in Blockbench.** Il gioco non ha ancora una riga di codice per i
modelli (T-060 è «Da fare»): cambiare formato adesso costa i soli asset di prova, e lo stile dei
riferimenti è esattamente quello che Blockbench produce. (C) ha senso solo se l'ambiente fosse fatto di
voxel liberi; i riferimenti mostrano cubi texturizzati, e il mondo non si modifica a blocchi (D-29): un
pezzo d'ambiente è un `.bbmodel` di pochi cubi. (B) resta la via di ripiego se la prova di §7 fallisce
(niente render, o l'utente non trova Blockbench più comodo).

La licenza: Blockbench e il plugin sono GPL-3.0, ma sono **strumenti**; né loro né il loro codice
entrano nel gioco, e i modelli che produciamo sono nostri. Nessun peso su una pubblicazione futura.

## 2. L'export verso Godot, ripetibile e senza mano umana

> **Passata** in ARCHITETTURA §7.4 (A-28, A-30). Cambiati: `Skeleton3D` invece di un `Node3D` per osso; il plugin sta
> in `gioco/addons/sanzen_modelli`; la texture la importa Godot.

Il server headless non esporta glTF; Blockbench desktop sì, ma è una finestra in mano all'utente.

| Via | Ripetibile senza persona | Dipendenze | Giudizio |
|---|---|---|---|
| **Blockbench desktop via MCP** (plugin HTTP, export glTF) | No: vuole Blockbench aperto, un progetto alla volta; non gira headless né in una build | Plugin desktop senza autenticazione, `risky_eval` | Scartata |
| **`bb-render`** (CLI esterna opzionale) | Sì | Un altro pacchetto Node di terzi, maturità [da verificare]; il glTF va poi generato prima di `--import` | Scartata come catena; va bene come controllo occasionale |
| **Convertitore nostro `.bbmodel` → glTF** (script in `strumenti/`) | Sì | Nessuna; ma un passo di build prima di `--import`, e un `.gltf` generato (base64 o `.bin`) da non versionare | Possibile, due salti al posto di uno |
| **Importatore Godot diretto del `.bbmodel`** (C#, come il `VoxtImporter` previsto) | Sì: `--import` headless lo esegue come ogni altra risorsa | Nessuna | **Raccomandata** |

**P-1 — Importatore diretto `.bbmodel` → scena Godot**, al posto del `VoxtImporter` di T-060, con la
stessa divisione:

- `Sanzen.Core/Models/` (puro, `dotnet test`): legge il JSON con lettura severa sul **sottoinsieme
  ammesso** (§3.2), costruisce per ogni cubo le facce con le UV (array di vertici, normali, UV, indici)
  e la gerarchia dei gruppi; legge locator e animazioni. Gli errori nominano file, elemento (nome o
  uuid) e motivo; un file sbagliato non ferma gli altri.
- `gioco/src/Tools/BbmodelImporter` (plugin editor C#, `EditorImportPlugin`): produce una
  `PackedScene` — un `Node3D` per gruppo (osso) col nome del gruppo e la posizione del pivot, una
  `MeshInstance3D` per osso coi suoi cubi, un `Marker3D` per locator, un `AnimationPlayer` con una
  `AnimationLibrary` se il file ha animazioni. Texture decodificata dal lato Godot (`Image`), filtro
  **nearest**, materiale standard (non unshaded) perché la luce la fa il motore.
- Niente glTF nella catena, niente file generati nel repository (l'importato sta in `gioco/.godot/`).

Il formato `.bbmodel` non ha una specifica formale: il lettore accetta solo le `meta.format_version`
provate e rifiuta le altre con un errore chiaro; un aggiornamento di Blockbench che cambia formato è
una card che allarga il lettore, con un file campione. Assi, unità e ordine delle rotazioni (Blockbench
usa gli Euler di three.js) [da verificare] nella prova (§7), con un file campione aperto anche in
Blockbench desktop.

## 3. Il formato nel repository

### 3.1 Dove stanno i file

> **Passata** in ARCHITETTURA §7.4.

```
gioco/asset/
├─ modelli/                  .bbmodel (sostituisce voxel/)
│  ├─ base.bbmodel           scheletro comune, corpo neutro, locator dei socket
│  ├─ base_animazioni.bbmodel  le animazioni condivise (fermo, cammina, attacca, allarme, muore)
│  ├─ mod_*.bbmodel          un modulo per file, origine sul socket
│  ├─ <specie>_*.bbmodel     teste, mani, piedi sostitutivi di una specie
│  └─ amb_*.bbmodel          pezzi d'ambiente e oggetti (cella di 16 unità = 1 m)
└─ ELENCO.md                 file → uso (T-005, T-006)
```

### 3.2 Il sottoinsieme ammesso (lo controlla l'importatore e `strumenti/verifica_modelli`)

> **Passata** in ARCHITETTURA §7.4 e BACKLOG T-063. Cambiati: i controlli sono divisi fra importatore e verificatore
> (A-31); `mirror_uv` per ora è rifiutato.

- Formato **Generic Model** (`meta.model_format` `free`), rotazioni libere sui tre assi.
- **1 unità di Blockbench = 1/16 m = 1 texel** (P-2): ogni faccia porta una regione di texture grande
  quanto la faccia in unità (niente texture stirate). Consigliate le **UV a scatola** (`box_uv`), che lo
  garantiscono da sole; le UV per faccia sono ammesse se rispettano la stessa densità.
- **Dimensioni dei cubi intere; posizioni, pivot e locator a multipli di 0,5** (P-3).
- Elementi: cubi (`from`, `to`, `origin`, `rotation`, `faces`, `box_uv`/`uv_offset`, `mirror_uv`),
  gruppi (`origin`, `rotation`, figli), locator. **Rifiutati**: mesh libere, `inflate` ≠ 0, più di una
  texture per faccia, texture animate, elementi senza gruppo (ogni cubo sta in un osso).
- Animazioni: canali di rotazione e posizione per gruppo, interpolazione lineare e a gradino; la
  `catmullrom` e la scala [da verificare], rifiutate finché non servono.
- Nomi: ossa come STILE §9.1 (inglese, `_l`/`_r`); locator `socket_<nome>`; un nome unico per file.
- I campi `meta` sconosciuti si ignorano (fra questi `ai_used`/`ai_agents` del server MCP, che restano:
  dicono il vero e non costano niente).

### 3.3 Le texture: PNG separati (P-4, decisione dell'utente dell'11/12/2026)

> **Passata** in ARCHITETTURA §4 e §7.4 (A-29). Cambiato: l'importatore ignora `source` e `path` invece di rifiutarli; li
> ferma `verifica_modelli`.

L'utente ha scelto i **PNG separati** («PNG separati»): niente texture in base64 dentro il `.bbmodel`.

**Dove e come si chiamano**

- Il PNG sta **nella stessa cartella** del `.bbmodel` che lo usa (`gioco/asset/modelli/`), col nome del
  modello: `base.png` per `base.bbmodel`; più texture dello stesso modello hanno un suffisso
  (`goblin_testa_pelle.png`); la texture emissiva finisce in `_emissivo` (P-8). Nomi in `snake_case`
  ASCII, come i modelli.
- Una texture **usata da più modelli** (es. l'argilla dei moduli) ha un nome suo senza modello
  (`argilla.png`) e sta nella stessa cartella: i riferimenti restano un nome di file, senza cartelle.
- Ogni PNG è citato da almeno un `.bbmodel`, e ogni texture citata esiste: niente orfani.

**Come il `.bbmodel` li cita**

- Nella voce della texture vale **solo `relative_path`**, col nome del file (`"base.png"`). Il percorso
  assoluto (`path`) e il contenuto incorporato (`source`) **non entrano nel repository**: un percorso di
  macchina rompe la regola «nessun percorso di macchina», il base64 è il doppione del PNG.
- Blockbench desktop e il server MCP potrebbero scrivere comunque `path` e `source` salvando [da
  verificare nella prova, §7 punto 5]. Per questo `strumenti/verifica_modelli` **fallisce** se trova
  `source` o un `path` non vuoto, o un `relative_path` con una cartella; con `--correggi` li toglie e
  lascia il solo nome. Si passa prima di ogni commit (regola P-5).
- L'importatore (P-1) legge la texture dal file accanto al `.bbmodel` (bytes del PNG → `Image`) e
  rifiuta un `.bbmodel` con `source` o con un riferimento che non trova, nominando file e texture.

**Limiti dei PNG**

- PNG a 8 bit per canale, RGB o RGBA, senza metadati inutili; lati **al più 256 px** (il base sta in
  ~64 × 64, un pezzo d'ambiente in 16 × 16 per faccia), **al più 32 KB** per file.
- Colori pieni (alfa 0 o 255): niente semitrasparenze; colori della tavolozza comune (STILE §4.1),
  che il verificatore controlla come faceva per i `.voxt`.
- Il controllo dei limiti è in `strumenti/verifica_modelli`, che nomina file e motivo.

**Git**

- In `.gitattributes`: `*.png binary` e `*.bbmodel text eol=lf` (il JSON con gli a capo stabili, come gli
  altri file di testo).
- Un cambio di texture nel diff è un binario: chi rivede guarda il render (`bbmodel_contact_sheet`)
  prima e dopo, che il rapporto della card allega da `mockups/proposte/` o dallo scratchpad.
- I file `.import` che Godot scrive accanto ai PNG sono testo; se si versionano lo fissa T-060 [da
  verificare].

**La nuova eccezione della regola §4.1 di ARCHITETTURA** (testo da aggiungere dopo la prova, quando si
riscrive ARCHITETTURA):

> Le uniche eccezioni binarie ammesse sono audio e font, in `gioco/asset/audio/` e `gioco/asset/font/`,
> e le **texture PNG dei modelli**, in `gioco/asset/modelli/`, accanto al `.bbmodel` che le cita per nome
> (`relative_path`, senza cartelle): al più 256 × 256 px e 32 KB per file, colori pieni della tavolozza
> comune, nessun PNG non citato. Il `.bbmodel` non incorpora texture (`source`) né percorsi assoluti
> (`path`); lo controlla `strumenti/verifica_modelli`. `.gitattributes`: `*.png binary`.

Fra i formati di testo della stessa regola entra `.bbmodel`.

### 3.4 Lo scheletro e le animazioni condivise

> **Passata** in ARCHITETTURA §7.4 (A-30) e BACKLOG T-064. Cambiato: `Skeleton3D`, non `Node3D` annidati.

- Lo **scheletro comune** di STILE §9.1 (nomi, padri, pivot) diventa la gerarchia dei gruppi di
  `base.bbmodel`. Ogni specie lo ripete con gli stessi nomi e la stessa gerarchia; può cambiare le
  posizioni dei pivot (le lunghezze), non i nomi.
- In Godot l'osso è un **`Node3D` annidato** (risponde alla domanda aperta 3 di STILE §14: opzione A,
  niente `Skeleton3D`): le parti sono rigide, non serve skinning.
- Le animazioni stanno **una volta sola** in `base_animazioni.bbmodel`; l'importatore ne fa una
  `AnimationLibrary` con tracce sui percorsi dei nodi (`pelvis/torso/upper_arm_l`…), che ogni scena
  `visual` usa. Una specie con un'animazione sua la aggiunge in un suo file, con lo stesso schema.
- Ossa in più (coda, ali) sono gruppi figli aggiunti dalla specie; le animazioni comuni le ignorano.

## 4. Che cosa installa l'utente, e come

> **Passata** in ARCHITETTURA §5, senza percorsi di macchina.

Oggi la macchina ha **Node 14.21.3** attivo (nvm4w) e una **AMD Radeon RX 6600** (più l'adattatore
virtuale di Parsec). Il server headless vuole Node ≥ 23.6 e una GPU per il render (WebGPU; su Windows
via D3D12 [da verificare] sulla RX 6600). Gli agenti non cambiano la versione di Node attiva: la
installa l'utente, accanto.

1. **Blockbench desktop**, ultima stabile, gratuita: per aprire e ritoccare i modelli a mano. **Senza
   il plugin MCP**: l'utente non ne ha bisogno, e così non esistono né il server HTTP senza
   autenticazione né `risky_eval`.
2. **Node 24 LTS accanto al 14**, senza attivarlo: `nvm install 24` **senza** `nvm use`, o lo zip
   portatile in una cartella sua (es. `E:\Strumenti\node24`). Il 14 resta quello di sistema.
3. **Il server MCP a una versione fissata**, non con `npx -y github:…` (che a ogni avvio prende l'ultimo
   commit di un terzo): `git clone` del repository `jasonjgardner/blockbench-mcp-plugin` in
   `E:\Strumenti\blockbench-mcp`, `git checkout` dell'ultima etichetta v1.9.x, `npm ci` col Node 24. È
   l'unico scaricamento; un aggiornamento si fa allo stesso modo, apposta.
4. **La registrazione in Claude Code, fuori dal repository** (niente percorsi di macchina in Sanzen):
   un server stdio, comando = il `node.exe` del 24, argomenti = il punto d'ingresso headless del
   pacchetto [da verificare nel suo README] e `--root E:\Documents\Sanzen-wt` (gli agenti scrivono solo
   nei worktree; l'albero principale resta fuori). Ascolta solo su stdio: niente porte aperte.

Impostazioni sicure: nessun plugin desktop (quindi nessun `risky_eval`, nessuna porta 3000);
`--root` sui worktree; versione fissata. Se un giorno si volesse anche il plugin desktop: `risky_eval`
spento, acceso solo quando serve, e mai insieme ad altri servizi locali sulla porta 3000.

**Regola del progetto proposta** (la decide chi coordina, P-5):

> **Blockbench MCP.** Lo usa chi fa i modelli (lettura anche chi li rivede), solo col server headless
> registrato dall'utente, solo su file del proprio worktree. Niente plugin desktop, niente
> `risky_eval`. Un `.bbmodel` che l'utente ha aperto in Blockbench non si tocca finché lui non dice di
> averlo salvato e chiuso. I render vanno nello scratchpad o in `mockups/proposte/`, mai in `gioco/`.
> Prima del commit ogni modello passa `strumenti/verifica_modelli` (§3.2). Se il server non parte o il
> render fallisce, ci si ferma e lo si dice nel rapporto: niente anteprime fatte in casa al posto suo.

## 5. Le scelte di stile aperte, tradotte

> **Passata** in ARCHITETTURA §7.4 (scala, socket) e BACKLOG T-065 (moduli, tinta, emissivo).

| Scelta | In Blockbench (proposta) |
|---|---|
| **Scala 1/16 per tutto** (decisa) | 1 unità = 1/16 m = 1 texel, per personaggi, moduli, oggetti e ambiente (P-2). Il base resta alto 36 e la scena `visual` lo scala a 0,75 come deciso; la cella d'ambiente è 16 unità. |
| **Moduli come nodi figli dell'osso** (decisa, opzione C) | Un `.bbmodel` per modulo, col gruppo radice nell'origine = punto del socket; nel base un locator `socket_<nome>` sotto l'osso, alle posizioni di STILE §10.1. In Godot il `Marker3D` del socket riceve il modulo come figlio. **P-6**: un solo componente `ModularRig` (lista socket → scena del modulo) monta i moduli sia nelle scene `visual` sia in gioco (cambio di elmo o cappello): lo stesso codice per i due usi. Le facce di un modulo non stanno sullo stesso piano dell'osso (la regola dei gusci che sporgono di 1 resta). |
| **Mezzo voxel nelle posizioni** | Naturale: Blockbench lavora in numeri decimali. Regola P-3: dimensioni intere (texel interi), posizioni e pivot a multipli di 0,5; in Godot 0,5/16 m. |
| **Specchio dei lati** | Sparisce come concetto di file: i due lati sono cubi veri (Blockbench ha la modellazione a specchio, `mirror_uv` per la texture). L'importatore non ribalta niente. |
| **Tinta della specie** | **P-7**: mappa di colori esatti applicata alla texture al caricamento (`tinta #a5857f #789550`, i 4 toni dell'argilla), nessuno shader; i moduli di pelle usano gli stessi toni del base. |
| **Scacchiera morbida** | Dipinta nella texture (macchie 2 × 2 texel a ±7 %), generata da uno script come oggi, o a mano dall'utente in Blockbench. |
| **Emissivo** (aperta in STILE §14) | **P-8**: una texture il cui nome finisce in `_emissivo` dà un materiale emissivo (occhi come cubi a parte). |
| **Occlusione** (aperta in STILE §14) | Non più per vertice nell'importatore (non c'è greedy meshing): SSAO del motore, da decidere quando si vede il gioco. |

## 6. Impatto su backlog, formati e documenti

> **Passata** in BACKLOG 1.6 e ARCHITETTURA 1.4; resta da riscrivere STILE-VOXEL.

**Che cosa cambia** (le card le riscrive l'Analista dopo l'approvazione):

- **T-060** diventa «Importatore dei modelli Blockbench (`.bbmodel` → scena)»: stessi criteri di
  forma (documento del sottoinsieme con un esempio, file campione, scala 16 × 1 × 16 → 1 m × 1/16 m × 1 m
  col pivot nell'origine, errori con file/elemento/motivo, `strumenti/import` headless, test di livello
  2 sull'AABB, nessun binario nel repository); al posto del greedy meshing: un cubo 4 × 4 × 4 in `box_uv`
  dà 6 facce con UV di 4 × 4 texel; gruppi → `Node3D` annidati coi pivot; locator → `Marker3D`; un file
  con animazioni → `AnimationLibrary` con le tracce sui percorsi delle ossa; rifiuto di ciò che è fuori
  dal sottoinsieme.
- **T-005**: modelli in `.bbmodel`; animazioni fermo/cammina/attacca/muore dalla libreria comune (più
  quelle proprie di una specie); moduli montati da `ModularRig`; il resto dei criteri non cambia.
- **T-006**: pezzi d'ambiente in `amb_*.bbmodel` (un cubo texturizzato per il terreno, pochi cubi per
  porte, alberi, botteghe); l'aspetto «rotto» è un secondo modello; la tavolozza scura del dungeon è nelle
  texture. La `MeshLibrary` del `GridMap` si costruisce a runtime dalle scene importate (§7.5 resta).
- **T-024, T-030, T-033, T-038, T-034**: solo il nome della dipendenza (T-060) e «pezzi voxel» →
  «pezzi»; nessun criterio cambia.
- **Nuova card di prova, prima di tutto** (§7).
- **`.voxt`**: ritirato prima di nascere (nessun lettore esiste). I file vanno in
  `gioco/asset/voxel/archivio/` come gli altri archivi; il convertitore `.vox` → `.voxt` di §7.4 cade.
- **STILE-VOXEL** → **STILE-MODELLI** (o la stessa guida rinominata): restano misure, scheletro,
  proporzioni, socket, moduli, tavolozza, animazioni; cambiano §4.2 (la scacchiera è nella texture), §8
  (niente AO per vertice), §9.3 (le «sfere» dei giunti diventano blocchi che entrano nel padre), §10.3
  (il montaggio di prova diventa uno script che fonde base e moduli in un `.bbmodel` temporaneo da
  rendere, nello scratchpad), §12 (regole dei file di §3.2), §13.
- **ARCHITETTURA**: §4.1 (`.bbmodel` fra i formati di testo e l'eccezione dei PNG, testo in §3.3), §5 (Node 24
  e Blockbench come gesti della persona, il server MCP fuori dal repository), §7.1 (`asset/modelli/`),
  §7.2 (`Sanzen.Core/Models`, `Tools/BbmodelImporter`, `ModularRig`), §7.4 riscritta, registro: A-10
  superata, A-11 riletta («1 unità Blockbench = 1 texel = 1/16 m»), nuove A-27 … dalle P approvate.

**Che cosa si salva**: le misure del base (STILE §3, §9.2: ogni osso è già descritto come somma di
scatole, e `genera_base.py` le costruisce con `scatola(...)`: si traducono 1:1 in cubi), lo scheletro e i
pivot (§9.1), le pose di prova (§9.4), i tempi delle animazioni (§11), i socket (§10.1), l'elenco dei
moduli e le loro misure (§10.2), la tavolozza (§4.1), i riferimenti, e tutte le decisioni dell'utente
(1/16, 36 di altezza con la scena a 0,75, opzione C). Si perdono il formato `.voxt`, l'anteprima e il
montaggio fatti in casa (in archivio).

## 7. Prima di riscrivere tutto: una prova di una sessione (P-9)

Come la prova sulla rete (A-15), una card corta, del voxel artist, dopo i gesti dell'utente di §4:

1. il server headless parte col Node 24 e `--root` sul worktree;
2. `base.bbmodel` dalle misure di STILE 1.5 (scatole → cubi, gruppi = ossa, locator dei socket), con
   una texture d'argilla a scacchiera in un PNG separato, `base.png` (§3.3);
3. `bbmodel_contact_sheet` produce le viste in PNG su questa GPU; l'agente le mette accanto al template;
4. l'utente apre lo stesso file in Blockbench desktop, lo trova uguale, ci ritocca un blocco e salva;
   l'agente legge il diff;
5. si annotano le risposte ai **[da verificare]**: punto d'ingresso del server, formato del JSON salvato
   (indentato o compatto), assi e ordine delle rotazioni, `box_uv` nel file, se Blockbench e il server
   scrivono `source` e `path` delle texture e se `strumenti/verifica_modelli --correggi` basta (§3.3).

Se il punto 3 o il 4 fallisce, si torna qui con i fatti prima di toccare il backlog.

## 8. Decisioni

Stato: **approvata** = scelta dell'utente dell'11/12/2026 (fra virgolette la sua risposta); **proposta** =
dell'Architetto, non ancora chiesta, si conferma con la riscrittura di ARCHITETTURA dopo la prova.

| # | Decisione | Stato | Motivo |
|---|---|---|---|
| P-1 | Importatore Godot diretto `.bbmodel` → scena (Core + `EditorImportPlugin`), niente glTF | **Approvata** 11/12/2026 («Importatore nostro del .bbmodel») | Un salto solo, headless, testabile con `dotnet test`; nessun file generato |
| P-2 | Tutti i modelli in `.bbmodel`, ambiente compreso; 1 unità = 1 texel = 1/16 m | **Approvata** 11/12/2026 («Sì, tutto Blockbench», opzione A) | È la tecnica dei riferimenti; una sola catena per personaggi e ambiente |
| P-3 | Dimensioni intere, posizioni e pivot a multipli di 0,5 | Recepita dall'Architetto il 12/12/2026: ARCHITETTURA §7.4, BACKLOG T-063 | Texel interi, e il mezzo voxel delle cosce e delle braccia larghe 3 |
| P-4 | Texture in **PNG separati** accanto al `.bbmodel`, citati per nome (`relative_path`), senza `source` né `path`; nuova eccezione binaria in §4.1 coi limiti di §3.3; `*.png binary` | **Approvata** 11/12/2026 («PNG separati») | Niente base64 nel modello; i limiti tengono il binario piccolo e controllato |
| P-5 | MCP solo headless, versione fissata, `--root` sui worktree, registrato fuori dal repo; niente plugin desktop; regola di progetto | Recepita dall'Architetto il 12/12/2026: ARCHITETTURA §5 | Niente porte, niente `risky_eval`, niente aggiornamenti non voluti |
| P-6 | Ossa come `Node3D` annidati; moduli montati sui `Marker3D` dei socket da un solo `ModularRig` | Recepita dall'Architetto il 12/12/2026 **in parte**: `Skeleton3D` al posto dei `Node3D` (A-30); `ModularRig` in T-065 (proposta) | Opzione C dell'utente, stesso codice per scene e gioco |
| P-7 | Tinta della specie come mappa di colori esatti sulla texture, al caricamento | BACKLOG T-065 (proposta) | Il `tinta` di oggi, senza shader |
| P-8 | Emissivo per texture `_emissivo`; occlusione al motore | BACKLOG T-065 (proposta) | Chiude le domande 1-2 di STILE §14 col nuovo formato |
| P-9 | Una prova di una sessione (§7), dopo le installazioni dell'utente (§4), prima di riscrivere ARCHITETTURA, STILE e BACKLOG | **Approvata** 11/12/2026 («Sì, prima la prova») | Il render su questa GPU e il giro utente↔agente sono la ragione del cambio: si verificano prima |

## 9. Esito della prova (P-9), 11/12/2026

Prova fuori card del Voxel artist sul ramo `prova-blockbench`: corpo base in `modelli/prova/base.bbmodel` (15 ossa, 25 cubi di cui 6 `giunto_*`, 16 locator) con `modelli/prova/base.png` (64×64), costruito in 15 giri col server headless e confrontato col template; render in `mockups/proposte/blockbench-base-*.png`. Il punto 3 e il punto 4 di §7 sono riusciti: si può riscrivere ARCHITETTURA, STILE e BACKLOG.

**Giudizio dell'utente.** Bocciati nei giri il ginocchio a manicotto (ora strato sottile tra coscia e stinco), il polsino largo (ora gomito e polso come strati sottili), il bacino a cintura (ora 9×2×4 a filo con le cosce) e la grana a puntini (ora piastrelle 2×2 calme coi colori campionati dal template: «texture va bene»). Le giunture piegate le vuole flessibili in Godot («prepariamoci per Godot, è la soluzione migliore»). Nel ritocco in Blockbench desktop ha spostato `stinco_l` di 2 verso l'esterno; prima del commit lo stinco è tornato al suo posto e lo script di correzione ha tolto `source` e lo stato dell'editor dei gruppi.

- **Ingresso del server.** `E:\Strumenti\blockbench-mcp-avvia.cmd` avvia `bin/blockbench-mcp-headless.mjs` con Node 24, che lancia il server su Bun (v1.9.3). I render girano in Node 24 con WebGPU (Dawn). Il server scrive render temporanei, contact sheet e pagine «launcher» in `E:\Temp\blockbench-mcp-headless`, fuori dalla radice consentita. A ogni scrittura propone link `web_app`/`geometry_url`, che non si usano: chiediamo un'opzione tipo `--no-web-links` e una cartella temporanea dentro il worktree.
- **JSON.** Il server salva con tab, LF, una voce per riga, senza a capo finale, e mette `ai_used: true` e `ai_agents` alla radice. Blockbench desktop risalva:
  - tutto su una riga, con l'ordine delle chiavi cambiato;
  - toglie `ai_used`, `ai_agents`, `rescale`, `light_emission` e `animations` vuoto;
  - aggiunge `export`, `scope`, `multi_file_ruleset` e lo stato dell'editor nei gruppi (`selected`, `isOpen`, `_static`, `children`).

  I diff vanno fatti sul JSON normalizzato, non sul testo.
- **Assi e rotazioni.**
  - Destrorso, y in alto, il fronte del modello guarda −Z (la vista «front» lo inquadra da −Z). Quindi il lato sinistro `_l` sta a −x, al contrario di STILE-VOXEL, che dice +z davanti: i segni x/z delle pose si invertono.
  - Una rotazione +X porta +y verso +z. L'ordine è Rz·Ry·Rx (three.js 'ZYX).
  - I keyframe hanno lo stesso segno delle rotazioni dei gruppi.
- **box_uv.** Sta in `meta` e su ogni cubo. Il desktop lo conserva, insieme a `uv_offset` e agli uuid.
- **source/path.**
  - Dopo `bbmodel_add_texture` il file incorpora `source` in base64; le scritture successive del server non lo rimettono.
  - Il desktop invece, al salvataggio, rimette `source` (PNG RGBA, stessi pixel), toglie `path` e conserva `relative_path`. Non riscrive `base.png`.
  - `--correggi` (togliere `source`, `path` vuoto) basta per la texture. Non toglie lo stato dell'editor nei gruppi: conviene che lo ripulisca anch'esso.
- **Render sulla GPU.** Funziona; ogni render richiede da 1.0 a 1.8 s. Il server non riporta quale scheda usa: che sia la RX 6600 non è verificato.
- **Giro utente↔agente.** Funziona: l'agente scrive, l'utente apre, ritocca e salva nel desktop, l'agente rilegge, valida e renderizza senza problemi.
  - Il desktop conserva nomi, uuid, ossa, pivot, locator e UV.
  - I campi sconosciuti su cubi e gruppi vanno con ogni probabilità persi: le convenzioni stanno nei nomi.
  - Regola: l'agente non scrive finché l'utente non ha chiuso il file.
- **Giunture e Godot (decisione dell'utente).** Le giunture flessibili le fa l'importatore Godot. Nel modello sono cubi `giunto_<nome>_<lato>`:
  - stanno nell'osso figlio, centrati sul pivot, più stretti dei pezzi di 0.5 per lato, con texture scura;
  - a riposo se ne vede una fascia di 1;
  - in Blockbench e bb-render restano rigidi.

  L'importatore deve:
  - legare la parte alta all'osso padre (il genitore del gruppo che contiene il cubo) e la bassa all'osso figlio;
  - suddividere il cubo lungo l'asse dell'osso, con 4 fette consigliate;
  - usare pesi lineari da 100% padre a 100% figlio, al massimo 2 ossa per vertice.

  Da decidere: l'asse con cubo o osso ruotati a riposo, le giunture di busto e collo, i giunti con due ossa figlie.

  **Deciso il 12/12/2026** (ARCHITETTURA §7.4, A-30): l'asse è la Y locale del cubo, comunque sia ruotato; l'estremità
  del figlio è quella dalla parte dei suoi cubi (non «la bassa»: un collo sale); busto e collo restano rigidi;
  ogni osso figlio ha il suo giunto col padre.

  **Cambiato con la T-071** (12/12/2026, ARCHITETTURA §7.4): il giunto è a filo coi pezzi, con la loro stessa texture,
  e non più stretto e scuro.
- **verifica_modelli** (non esiste ancora). Il controllo di compenetrazione del server segnala ogni `giunto_*` dentro il pezzo padre (6 avvisi da 1.5 unità sul corpo base): i `giunto_*` vanno esclusi da quel controllo.
- **Altri fatti emersi.**
  - I locator non si spostano con `update_node`: si tolgono e si rimettono.
  - Un cubo con lo stesso nome del suo gruppo rende ambiguo `parent`: nomi diversi per cubi e ossa.
  - Le dimensioni dei cubi devono essere intere; posizioni e pivot sono a passi di 0.5.
