# Proposta — Il gioco nuovo arriva agli amici senza passare il file a mano

Stato: **revisione 3, approvata dalla persona il 18/12/2026 (strada T, commento 2666)**; resta come allegato: ciò che
si costruisce lo decide `docs/ARCHITETTURA.md` §12 (A-47; in REQUISITI D-94 e RF-126), che vale dove i due testi differiscono. Data: 18/12/2026. Autore:
Architetto. Card: SNZ-336. Card sorella: SNZ-335 (lo script che aggiorna il server).

**Le decisioni della persona (18/12/2026)**, che questa revisione applica:

- commento **2654**: il gioco si scarica **da GitHub, dalle release del repository privato di oggi**; per
  il resto «tutto come proposto»: firma solo lei (password a memoria o nel suo gestore, copia cifrata della
  chiave su una chiavetta), il gioco **chiede** prima di aggiornarsi, **una** versione vecchia per PC, la
  prima versione passata a mano un'ultima volta, **nessuna revoca** della chiave, **nessun agente tocca la
  chiave** (regola 70), la versione del server visibile a chi ha il codice d'invito;
- commento **2660**: **niente organizzazione**: il repository resta **personale e privato**, e ci accede
  solo chi la persona invita; agli amici va bene vedere codice, storia, release e documenti (dopo il
  controllo della storia, con fork, issue, wiki e Actions chiusi); nessuna revisione degli accessi di oggi.

Pareri di sicurezza: commento **2652** (revisione 1) e commento **2658** (revisione 2, G-1…G-7, Z-1). Le
condizioni che valgono ancora sono in §7. Il parere su questa revisione è il commento **2664** (G-8…G-13; G-13 non
adottata dalla persona, 2666).

## 0. In breve

**Oggi**: a ogni versione nuova la persona passa il gioco per Windows agli amici a mano; chi ha la versione
di prima legge «Versione diversa» e non sa che cosa fare.

**Con la proposta**:

1. La persona, dopo aver aggiornato il server (SNZ-335), mette il gioco Windows **in una release del
   repository privato di oggi**, con un manifesto **firmato da lei**.
2. **Ogni amico riceve dalla persona un suo token di sola lettura**, che apre solo questo repository e solo
   per leggere, e lo incolla nel gioco una volta; il gioco lo tiene cifrato sul suo PC. **Nel gioco non c'è
   nessun token comune.** Con questa via gli amici **non diventano collaboratori**, quindi **non hanno la
   scrittura** sul repository (§3.1, strada T, raccomandata).
3. Al «Versione diversa» il server dice la sua versione; se la release ha proprio quella, il gioco mostra
   **«Aggiorna ora»**, scarica, controlla firma e impronte, si chiude e riparte nella versione nuova.
4. Se qualcosa non torna, non installa niente e lo dice; la versione di prima resta accanto.

**L'altra via** (strada C, §3.2): gli amici **collaboratori** del repository, con un accesso dal loro
account fatto con un'app GitHub della persona. Ma in un repository personale un collaboratore **può anche
scrivere**, e per impedirgli di toccare `develop`, `main` e `pre-dev` serve la **protezione dei rami**, che
sui repository privati di un account gratuito **non c'è** [da verificare: serve GitHub Pro, a pagamento].

**Che cosa fa la persona, una volta per amico** (strada T): crea il suo token e glielo manda (§3.3). **Una
volta l'anno**: un token nuovo per ciascuno. **A ogni versione**: costruisce, firma, aggiorna il server,
carica tre file nella release (§3.5).

**Costi**: 0 € con la strada T. Il lavoro: ≈ 5 card (§8).

Le domande per la persona sono in §9.

## 1. Com'è oggi

- La versione del gioco è `GameVersion.Current` (`core/Sanzen.Core/Common/GameVersion.cs`, oggi `0.1.0`);
  si alza a ogni build data agli amici. Accanto ci sono `protocolVersion` e `contentHash` (ARCHITETTURA
  §6.5).
- All'ingresso l'ospite (o il server) confronta le tre cose (`JoinPolicy`): versione o `protocolVersion`
  diversi → **«Versione diversa»** (`error.join.version_mismatch`). Il rifiuto **non dice quale versione
  ha l'ospite**.
- Il gioco Windows si costruisce con `strumenti/build` (`build/windows`); il pacchetto del server con
  `strumenti/pacchetto-server` (`build/server`, ≈ 420 MB non compressi, .NET compreso). Il gioco Windows
  ha un peso simile [da misurare in AG-2].
- I salvataggi stanno nella cartella dell'utente (`user://`, in `AppData`), non nella cartella del gioco.
- Il repository del gioco è su GitHub, **privato, di un account personale**. Ci scrivono la persona (e
  gli agenti, col suo accesso) e l'altra persona del progetto (regola 68: `pre-dev` e `develop` su origin).

## 2. Che cosa vale comunque: firma, sostituzione, fallimenti

La sicurezza **non sta nel posto ma nella firma**: GitHub, o chi entra in un account, può al più non dare
l'aggiornamento o darne uno che il gioco rifiuta.

### 2.1 La firma della persona

- **Una coppia di chiavi** ECDSA P-256 con SHA-256 (nel .NET: nessun pacchetto nuovo), firma in DER (K-1).
  La **chiave privata** la crea la persona sul suo PC con `strumenti/chiave-rilascio`, cifrata con una
  password sua (K-2, K-3), in una cartella sua fuori da ogni repository; nessun agente la lancia, la legge o
  ne elenca la cartella (P-2, regola 70). La **chiave pubblica** è un file di testo nel repository
  (`gioco/dati/chiave-rilascio.pub`) ed è l'unica che il gioco usa (K-5).
- **Il manifesto** (`aggiornamento.json`, §5) dice versione, `protocolVersion`, `contentHash`, l'impronta
  SHA-256 dello zip e di ogni file dentro. **`aggiornamento.firma`** è la firma dei suoi byte esatti; la fa
  `strumenti/firma-rilascio`, che prima mostra versione, commit, numero dei file e peso (K-4).
- **Prima la firma, poi il resto**, nell'ordine di M-1: tetti, firma, JSON, versioni, percorsi, e solo
  dopo lo scaricamento dello zip.
- **Mai all'indietro**: solo una versione più alta della propria, e uguale a quella del server (M-2).
- **Le build degli agenti non sono firmate**: non possono arrivare agli amici da sole.

### 2.2 Come si sostituisce il gioco (Windows)

1. lo zip si scarica in `aggiornamento/`, dentro la cartella del gioco; si estrae in
   `aggiornamento/<versione>/` controllando ogni percorso (M-3) e ogni impronta;
2. tutto controllato, il gioco avvia **la versione nuova da quella cartella** con l'opzione «installati»,
   e si chiude;
3. la versione nuova ricava la cartella del gioco dalla propria posizione (W-2), ricontrolla firma e
   impronte, aspetta la chiusura della vecchia (W-3), sposta i file vecchi e quelli in più in `precedente/`
   (W-4), mette i suoi al loro posto, riavvia il gioco dal solito posto e si chiude;
4. il gioco riavviato toglie `aggiornamento/`. Tiene **una** versione in `precedente/`.

Nessuna finestra nera e nessuna richiesta di permessi d'amministratore (W-1, W-5). Il collegamento sul
desktop non cambia.

### 2.3 Se fallisce

| Che cosa | Che cosa succede | Che cosa legge l'amico |
|---|---|---|
| Manca l'accesso a GitHub, o GitHub risponde «non autorizzato» | niente si scarica | «Serve il tuo accesso a GitHub» (§3.3) |
| Il token è scaduto o revocato | come sopra; il token vecchio si cancella | «Il tuo accesso a GitHub non vale più: chiedine uno nuovo» |
| GitHub non risponde, o non c'è la release della versione del server | niente si scarica | «Aggiornamento non ancora disponibile: riprova più tardi» |
| Lo scaricamento si interrompe | lo zip a metà resta; al prossimo «Aggiorna ora» si riprende | «Scaricamento interrotto: riprova» |
| La firma non torna | si cancella tutto `aggiornamento/`, niente si avvia | «Aggiornamento non valido: avvisa chi gestisce il server» |
| L'impronta dello zip o di un file non torna, o un percorso è vietato | come sopra | come sopra |
| La versione offerta è più vecchia o uguale, o diversa da quella del server | non si scarica niente | «Versione diversa» come oggi |
| La cartella del gioco non è scrivibile (es. in `Programmi`), o manca spazio (M-4) | niente si scarica | «Non posso aggiornare questa cartella: sposta il gioco in una cartella tua» / «Spazio insufficiente» |
| **Il cambio dei file si interrompe a metà** (il PC si spegne, il gioco viene chiuso, manca la corrente) **(W-3)** | un **file di stato** in `aggiornamento/` dice a che punto era; al riavvio il gioco **finisce il cambio** se i file nuovi sono tutti controllati, se no **rimette com'era** da `precedente/`. Il gioco vecchio si aspetta per PID, col suo handle e un tempo massimo, mai per nome; gli spostamenti sono rinomine sullo stesso disco | «Aggiornamento completato» oppure «Aggiornamento annullato: riprova» |
| Il passo 3 non riesce a spostare un file | rimette `precedente/` com'era e riavvia la versione vecchia | «Aggiornamento non riuscito: riprova» |
| La versione nuova non parte | resta `precedente/` | le istruzioni dicono come rimetterla |

### 2.4 Che cosa non si fa

- **Niente firma Authenticode** (costa ogni anno, contro D-44). I file scaricati dal gioco non portano il
  segno «da internet», quindi SmartScreen non li guarda: il controllo è tutto nella firma (W-6).
- **Niente aggiornamento di nascosto**: il gioco chiede sempre.
- **Niente aggiornamento del server dal gioco**: lo fa la persona, con SNZ-335.
- **Niente token comune** dentro il gioco, nei file del repository o nel pacchetto: chiunque lo
  leggerebbe, e un token che apre il repository a tutti non si revoca senza toglierlo a tutti.

## 3. La via d'accesso alle release del repository privato

Le release di un repository privato **si scaricano solo con un'identità GitHub che può leggere il
repository**. Due fatti decidono la via [entrambi da verificare su GitHub, §3.7]:

- **un token «fine-grained» si crea solo su ciò che è del proprio account** (o di un'organizzazione di cui
  si fa parte): un amico **non può** farsene uno per il repository della persona, anche se è collaboratore;
- **un collaboratore di un repository personale ha anche la scrittura**: può spingere su ogni ramo (anche
  `develop`, `main`, `pre-dev`), creare e cancellare rami, tag e release. Non può cambiare le impostazioni,
  invitare altri né cancellare il repository.

### 3.1 Le vie a confronto

| Via | Come | Pro | Contro e rischi |
|---|---|---|---|
| **T — un token per amico, fatto dalla persona (raccomandata)** | la persona crea, dal suo account, **un token fine-grained per ogni amico**: solo il repository del gioco, solo «Contents: read», scadenza un anno, col nome dell'amico; glielo manda (§3.3); l'amico lo incolla nel gioco | gli amici **non sono collaboratori**: nessuna scrittura, niente da proteggere; nessun account GitHub per gli amici; ogni token si revoca da solo; 0 € | ogni token legge **a nome della persona** (nei registri di GitHub risulta lei); la persona passa un segreto a ogni amico una volta l'anno; gli amici leggono il repository solo attraverso il gioco (o a mano con il token), non dalla pagina web |
| C — collaboratori con un'app GitHub, accesso dal loro account | la persona crea un'**app GitHub** sua (con «Contents: read» e il **flusso del dispositivo** acceso) e la installa sul solo repository del gioco; gli amici sono **collaboratori**; al «Aggiorna ora» il gioco mostra un codice, l'amico lo scrive su github.com/login/device e approva; il gioco riceve un token di **8 ore** che legge solo ciò che l'app e l'amico possono leggere insieme | ogni amico entra **col suo account**; il token del gioco dura poche ore e **non si salva** (si chiede un codice a ogni aggiornamento, che è raro); vedono il repository anche dalla pagina web, come la persona ha accettato | **i collaboratori hanno la scrittura** (§3.4): serve la protezione dei rami, che per un repository privato personale chiede **GitHub Pro** [da verificare], a pagamento (contro D-44); anche con la protezione, possono creare rami, tag e release; la persona crea e tiene un'app GitHub; più lavoro nel gioco (il flusso del dispositivo) |
| C' — collaboratori con un token classico | l'amico crea un token classico (`ghp_…`) con lo scope `repo` | nessuna app da creare | **scartata**: lo scope `repo` apre **tutti** i repository privati dell'amico, anche in scrittura; il parere 2658 chiede di rifiutare `ghp_` |
| C'' — collaboratori con GitHub CLI | il gioco usa il token di `gh` installato dall'amico | nessuna app da creare | **scartata**: `gh` va installato, e il suo token ha lo scope `repo` (come C') |
| C''' — un'app OAuth classica | come C, con un'app OAuth | — | **scartata**: per leggere un repository privato chiede lo scope `repo` (tutti i repository dell'amico, in scrittura) |

**Raccomandata: T.** Toglie alla radice il problema della scrittura, non chiede GitHub Pro, non chiede agli
amici un account GitHub, e i suoi rischi (il token a nome della persona, il passaggio del token) sono
piccoli e chiusi (§3.6). La persona aveva chiesto che entri «solo chi invito»: con T entra solo chi ha
ricevuto da lei un token, e lei li vede e li revoca uno per uno.

### 3.2 Se si sceglie C: gli amici collaboratori

Solo per la strada C, prima del primo invito:

- **protezione dei rami** (con GitHub Pro [da verificare]), con una regola o un «ruleset» su `main`,
  `develop` e `pre-dev`: niente push diretti se non dalla persona e dall'altra persona del progetto (nei
  repository personali «chi può spingere» non si sceglie [da verificare]: allora **richiesta di una pull
  request con l'approvazione di un proprietario del codice**, `CODEOWNERS` con la persona e l'altra
  persona, e il permesso di scavalcare solo agli amministratori, cioè alla persona); niente forzature né
  cancellazioni; la stessa regola sui rami `*` contro forzature e cancellazioni, così i rami degli agenti
  su origin non si riscrivono;
- **protezione dei tag `v*`**: solo la persona crea le release (§3.5); il gioco accetta comunque solo una
  release creata e caricata dall'account della persona (G-8);
- **Actions spente** sul repository e **nessun segreto** nelle impostazioni del repository: un
  collaboratore che spinge un flusso di lavoro su un ramo suo li leggerebbe;
- **issue, wiki e progetti spenti**; i fork del repository privato spenti [da verificare che l'impostazione
  esista per un account personale];
- **la verifica in due passi** chiesta a ogni amico, che non si può imporre fuori da un'organizzazione:
  è una richiesta, scritta nelle istruzioni;
- **un controllo in casa**: prima di unire in `pre-dev` qualcosa preso da origin, chi coordina guarda che
  nessun commit venga da un account di un amico (`git log` dei commit nuovi), perché la firma della
  persona su una build fatta da codice cambiato da altri porterebbe quel codice a tutti (parere 2652,
  punto 1).

Senza GitHub Pro la protezione non c'è, e un amico (o chi gli ruba l'accesso) **può scrivere in `develop`**:
per questo la strada C senza Pro è sconsigliata.

### 3.3 Il token di ogni amico (strada T)

- **Lo crea la persona**, dalle impostazioni del suo account (Developer settings → Fine-grained tokens):
  nome «Sanzen – ‹amico›», scadenza **un anno**, accesso **solo al repository del gioco**, permessi
  **«Contents: read-only»** (GitHub aggiunge «Metadata: read»), niente altro.
- **Lo manda all'amico** per un canale privato fra loro due (non in un gruppo, non in un documento
  condiviso), e l'amico lo incolla nel gioco al primo «Aggiorna ora». La persona non lo tiene: se serve, ne
  fa uno nuovo.
- **Il gioco lo salva** in `user://`, cifrato con DPAPI dell'utente di Windows (G-1), e lo usa solo verso
  `api.github.com` (G-2, G-3). Accetta solo token che cominciano per `github_pat_`.
- **Una volta l'anno** il token scade: il gioco dice «Il tuo accesso a GitHub non vale più: chiedine uno
  nuovo», e la persona ne crea un altro. Il nome col nome dell'amico le dice quale scade.

**Che cosa fa la persona per ogni amico**: una volta l'anno, crea il token e glielo manda (≈ 2 minuti).

### 3.4 Che cosa vede chi ha accesso

- **Con un token di T**: tutto ciò che «Contents: read» legge, cioè tutti i rami (anche quelli degli agenti
  in corso e `pre-dev`), i tag, la storia e le release vecchie; con «Metadata: read» anche l'elenco dei
  collaboratori. Non la pagina web, non issue né wiki.
- **Da collaboratore (C)**: in più la pagina web, le pull request anche chiuse, e (se non spente) issue,
  wiki, registri e artefatti di Actions.
- In tutti e due i casi: il codice intero e i documenti, compresi quelli sulla macchina di BroTeam
  (`server/`, `docs/proposte/SERVER_DEDICATO_SICUREZZA.md`), che non contengono segreti ma descrivono le
  difese; la persona l'ha accettato (2660). Chi legge si tiene il codice per sempre.

Quindi, **prima del primo token o invito**, la card **AG-5** controlla che in tutto ciò che si legge non
ci siano segreti (chiavi, password, token, `settings.json`, la chiave del gruppo, la chiave del server, il
segreto della partita fissa) né dati personali: la storia di tutti i rami e tag, le release vecchie coi
loro file, e, per la strada C, anche issue, pull request, wiki e Actions (G-6). Se qualcosa c'è, si cambia
**alla fonte** (chiave nuova): riscrivere la storia non toglie le copie già fatte.

### 3.5 Che cosa fa la persona a ogni versione

1. aggiorna il server col pacchetto nuovo (SNZ-335);
2. lancia `strumenti/firma-rilascio` sullo zip Windows costruito da `strumenti/build` (scrive la password);
3. crea la release `v<versione>` nel repository e vi carica **tre file**: lo zip, `aggiornamento.json`,
   `aggiornamento.firma` (trascinandoli nella pagina, o col comando `gh release create` che lo script le
   stampa già scritto; `gh` lo usa solo lei, regola 55). **Dopo** il server: il gioco propone
   l'aggiornamento solo quando la release ha la versione che il server dice (M-2), quindi l'ordine sbagliato
   non fa danni, ritarda soltanto.

### 3.6 Come il gioco se ne accorge e scarica, e se un token finisce fuori

- Al «Versione diversa» il rifiuto porta la **versione del server** (`serverGameVersion`), controllata nella
  forma prima di usarla (G-7). Se è più alta della propria, il gioco chiede a `api.github.com` la release
  `v<serverGameVersion>` del repository fisso nel gioco e, se c'è ed è della persona (G-8), mostra
  **«C'è la versione X. Aggiorna ora?»**; se il server è più indietro, «Il server ha una versione più
  vecchia: avvisa chi lo gestisce».
- Prima manifesto e firma (piccoli), controllati (M-1); poi lo zip, coi rimandi seguiti a mano e senza il
  token (G-3), ripreso con `Range` chiedendo un indirizzo nuovo; poi Z-1 e la sostituzione di §2.2.

**Se un token di T finisce fuori**: chi lo trova **legge il repository** (§3.4) finché il token vale, a nome
della persona. Non può scrivere, né creare release, né toccare altri repository, né far installare niente
agli amici (la firma). Che cosa si fa: la persona **cancella quel token** dalle impostazioni del suo account
(vale subito e solo per quell'amico), ne crea uno nuovo e glielo manda. Se insieme al token è uscito altro
dal PC dell'amico, si tratta come una lettura del codice avvenuta (le chiavi trovate da AG-5 si cambiano
alla fonte).

**Se l'accesso di un amico finisce fuori nella strada C**: chi lo prende **scrive** dove l'amico scrive;
senza protezione dei rami, anche in `develop`. Per questo C chiede §3.2.

### 3.7 Che cosa resta da verificare su GitHub

Da verificare dalla persona, sulle pagine di GitHub, prima dell'approvazione (gli agenti non usano la rete):

1. un **token fine-grained della persona** può essere limitato al solo repository del gioco con «Contents:
   read-only» e una scadenza di un anno, e **scarica i file delle release** di un repository privato
   (strada T);
2. un amico **non può** creare un token fine-grained per un repository personale altrui (lo dice la
   coordinazione, 2660);
3. un **collaboratore** di un repository personale ha la scrittura e può creare e cancellare release;
4. la **protezione dei rami** e i ruleset su un repository **privato** di un account **gratuito**: ci sono o
   chiedono GitHub Pro; e se nei repository personali si può scegliere chi spinge;
5. (solo C) un'**app GitHub** privata della persona può essere autorizzata col flusso del dispositivo da
   un altro utente (l'amico), e il token che ne viene legge solo il repository dove l'app è installata;
6. le impostazioni per spegnere fork, issue, wiki e Actions su un repository privato personale;
7. l'API delle release dice chi ha creato la release e chi ha caricato ogni file (`author`, `uploader`),
   per G-8.

## 4. A confronto con le strade di prima

| | T (raccomandata) | C (collaboratori + app) | A — dal server, via relay | C di prima — Caddy di BroTeam |
|---|---|---|---|---|
| Decisione della persona | GitHub privato | GitHub privato | no (2654) | no |
| Superficie nuova sulla macchina di BroTeam | nessuna | nessuna | il server risponde prima dell'ingresso | il `Caddyfile` di produzione |
| Gli amici possono scrivere nel repository | **no** | sì, salvo la protezione (Pro) | no | no |
| Account GitHub per gli amici | no | sì | no | no |
| Gesti della persona per amico | un token l'anno | invito, e la protezione una volta | nessuno | nessuno |
| Gesti a ogni versione | firmare + release | firmare + release | firmare | firmare + copiare |
| Costo | 0 € | GitHub Pro [da verificare] | 0 € | dominio |

Le condizioni S-1…S-7 del parere 2652 erano della strada A e **non valgono più**.

## 5. Il formato, per le card

- **`aggiornamento.json`**: `{ "formato": 1, "gameVersion": "0.2.0", "protocolVersion": 18, "contentHash":
  "…", "zip": { "nome": "Sanzen-windows-0.2.0.zip", "byte": 123, "sha256": "…" }, "file": [ { "percorso":
  "Sanzen.exe", "byte": 123, "sha256": "…" }, … ] }`. I percorsi seguono M-3; i tetti M-4; il
  `.console.exe` di Godot non c'è (W-5). Lo zip contiene esattamente i file elencati, né uno di più (Z-1).
- **`aggiornamento.firma`**: la firma ECDSA P-256 / SHA-256 in DER dei byte esatti di
  `aggiornamento.json`, in base64, una riga (K-1).
- **Le versioni** si confrontano come numeri (`0.10.0` è dopo `0.9.0`), soli interi con un tetto (M-2).
  Il tag della release è `v` più la versione.
- **Il rifiuto per versione** porta `serverGameVersion`. Questo campo sta fuori dal `protocolVersion` e non
  cambia più, perché deve leggersi fra due versioni diverse.
- **Il repository** (proprietario e nome) e **l'account della persona** che pubblica (G-8) sono dati fissi
  del gioco in `gioco/dati/parametri.json`, accanto alla chiave pubblica; non sono segreti.
- Il codice che legge manifesto e firma, confronta le versioni e controlla i percorsi sta in
  `core/Sanzen.Core` (senza Godot), coi test (regola 3 del repository).

## 6. La prima volta

1. La card AG-5 controlla ciò che gli amici potranno leggere (§3.4); la persona spegne fork, issue, wiki e
   Actions se ancora accesi, e toglie ogni segreto dalle impostazioni di Actions.
2. La persona crea la chiave di firma (`strumenti/chiave-rilascio`) e ne copia il file cifrato su una
   chiavetta; la password a memoria o nel suo gestore, mai in un file né sulla chiavetta.
3. Si costruisce la prima versione che sa aggiornarsi; la persona la firma, aggiorna il server e la **passa
   agli amici a mano un'ultima volta**, da tenere in una cartella loro (non in `Programmi`), insieme al
   token di ciascuno (strada T).
4. Dalla versione dopo, «Aggiorna ora».

**Se la chiave di firma si perde o è rubata**: chiave nuova e prima versione che la porta di nuovo a mano;
se è rubata, la persona avvisa gli amici di non premere «Aggiorna ora» finché non hanno la versione nuova
(nessuna revoca, decisione del 18/12).

## 7. La sicurezza

### 7.1 I pareri

- Commento **2652** (revisione 1): favorevole alla strada A con condizioni; i rischi che restano anche qui:
  la firma garantisce da dove viene la build, non che cosa contiene (la catena di costruzione); chiave e
  password rubate insieme bloccano gli amici su una versione falsa finché non si ripassa il gioco a mano.
- Commento **2658** (revisione 2): favorevole alle release del repository privato con condizioni (G-1…G-7,
  Z-1); il rischio passa dall'installare al leggere.

### 7.2 Le condizioni che valgono ancora

- **K-1…K-6** (la chiave; AG-0, AG-2): tutte; K-6 anche per i file della release.
- **M-1…M-5** (il manifesto; AG-1, AG-4): tutte; M-2 col confronto con `serverGameVersion`, M-3 anche sui
  nomi dentro lo zip.
- **W-1…W-6** (Windows; AG-4): tutte; W-3 sta nella tabella di §2.3.
- **P-1, P-2** (che cosa non va nel pacchetto; AG-2): tutte; P-1 anche per i file della release e per ciò
  che controlla AG-5. P-2 è la regola 70.
- **Dal parere 2658**:
  - **G-1** il token solo in `user://`, cifrato con DPAPI chiamando direttamente `CryptProtectData` di
    Windows (nessun pacchetto nuovo; il pacchetto NuGet solo col permesso della persona, regola 55); se
    DPAPI fallisce non si salva e si chiede ogni volta, mai in chiaro; fuori dalle copie di riserva e dalla
    copia della partita; mai nei registri, negli errori, nelle intestazioni stampate; la casella si svuota
    dopo il salvataggio; si accetta solo `github_pat_…`, e `ghp_`, `gho_` e gli altri si rifiutano
    spiegando perché; un tasto lo toglie. Il limite si scrive: un programma che gira come l'amico lo legge;
  - **G-2** solo `api.github.com` in HTTPS col certificato controllato dal sistema, nessuna opzione per
    spegnerlo; il repository fisso nel gioco; nessun indirizzo dal server, dal manifesto o dalla riga di
    comando; User-Agent generico, senza nomi;
  - **G-3** `AllowAutoRedirect=false`: il gioco legge `Location`, accetta solo HTTPS verso un elenco chiuso
    di domini dei file di GitHub, e fa la richiesta **senza** `Authorization`; un test con un rimando finto
    lo prova; per riprendere si chiede a `api.github.com` un indirizzo nuovo;
  - **G-4** le risposte di GitHub si leggono con tetti; i nomi dei file della release non decidono niente,
    contano solo quelli del manifesto firmato;
  - **G-6** il controllo di AG-5 (§3.4), prima del primo token o invito e a campione dopo ogni release;
  - **G-7** `serverGameVersion` si controlla nella forma (soli numeri e punti, col tetto di M-2) prima di
    metterlo nell'indirizzo del tag;
  - **Z-1** lo zip si apre solo dopo il controllo della sua impronta; si estraggono solo le voci con un nome
    identico a uno del manifesto, e una voce in più fa rifiutare tutto; ci si ferma alla dimensione
    dichiarata di ogni file; attributi e percorsi dello zip si ignorano; ogni file si ricontrolla.
  - **G-5** (l'organizzazione) **cade**: niente organizzazione (2660). Al suo posto G-9 qui sotto.

### 7.3 Le condizioni proposte per questa revisione (da far giudicare)

- **G-8** Il gioco accetta una release solo se l'ha creata l'account della persona (`author.login`) e se
  manifesto, firma e zip li ha caricati lei (`uploader.login`), con l'account fisso nel gioco (§5). Non
  sostituisce la firma: evita che una release finta di un collaboratore (strada C) o di chi ne ha preso
  l'accesso blocchi gli amici con un «Aggiornamento non valido».
- **G-9** (strada T) I token degli amici: uno per amico, col suo nome; solo il repository del gioco; solo
  «Contents: read-only»; scadenza un anno, non «senza scadenza»; passati per un canale privato a due; la
  persona non ne tiene copia; un token che si sospetta uscito si cancella subito. Le istruzioni per la
  persona (AG-2) li hanno passo passo, con «che cosa devi vedere».
- **G-10** (strada C, se scelta) La protezione di §3.2 prima del primo invito, controllata dalla persona
  con la lista di AG-2; senza GitHub Pro, la strada C non parte.
- **G-11** Sul repository: Actions spente e nessun segreto nelle sue impostazioni; fork, issue, wiki e
  progetti spenti (2660).

Il security engineer dà il parere su §3 e su G-8…G-11 **prima** dell'approvazione della persona, nella card.

## 8. Le card proposte (da aprire dopo l'approvazione)

| Card | Ruolo | Che cosa |
|---|---|---|
| **AG-0** | Architetto | ARCHITETTURA: la sezione degli aggiornamenti, la decisione a registro, il rifiuto con `serverGameVersion`, K-1 per iscritto |
| **AG-1** | Developer (core) | manifesto, firma, versioni, percorsi e tetti in `Sanzen.Core`, coi test e una chiave di prova solo nei test (M-1…M-5, K-5, K-6, G-7) |
| **AG-2** | Devops | `strumenti/chiave-rilascio` e `strumenti/firma-rilascio` (gesti della persona, K-2…K-4, P-2); lo zip Windows col manifesto e il controllo P-1; il comando della release stampato già scritto; le istruzioni per la persona: i token degli amici (G-9), le impostazioni del repository (G-11), e per la strada C la protezione (G-10); le istruzioni per gli amici; la misura del peso; con SNZ-335 |
| **AG-3** | Developer Godot (rete) | il rifiuto per versione con `serverGameVersion`, sull'ospite e sul server, e il client che lo legge; `protocolVersion` non cambia per questo campo |
| **AG-4** | Developer Godot | il client: il token (G-1) e le chiamate a GitHub (G-2…G-4, G-8), oppure per la strada C il flusso del dispositivo senza token salvato; «Aggiorna ora», lo scaricamento ripreso, Z-1, la sostituzione di §2.2 con W-1…W-6, i testi di §2.3 in `testi.csv`; il collaudo della persona con due versioni vere e un token vero |
| **AG-5** | Security engineer | il controllo di ciò che gli amici potranno leggere (§3.4, G-6, P-1) prima del primo token o invito; poi la review di sicurezza di AG-2 e AG-4 |

Prima di tutto: le verifiche di §3.7 (la persona), il parere su §7.3 e l'approvazione. AG-5 prima dei token.
La consegna a mano dell'ultima volta (§6) è un gesto della persona, dopo AG-4.

## 9. Le domande per la persona

1. **Come entrano gli amici: un token di sola lettura per ognuno, fatto da te e mandato a lui (T), o
   collaboratori del repository, con un'app GitHub e la protezione dei rami (C, che chiede GitHub Pro
   [da verificare])?** Proposta: **T**: gli amici non possono scrivere, niente costi, niente account
   GitHub per loro.
2. **I token degli amici scadono dopo un anno, e tu ne fai uno nuovo quando il gioco lo dice?** Proposta:
   **sì**, un anno, col nome dell'amico nel nome del token.
3. **Fai tu le verifiche di §3.7 su GitHub prima di approvare (sono pagine delle impostazioni, nessun
   cambiamento)?** Proposta: **sì**, le prime quattro; la 5 solo se scegli C.
