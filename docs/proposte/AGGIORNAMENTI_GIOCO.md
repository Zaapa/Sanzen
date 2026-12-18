# Proposta — Il gioco nuovo arriva agli amici senza passare il file a mano

Stato: **revisione 2, da approvare** (nessun codice prima dell'approvazione). Data: 18/12/2026. Autore:
Architetto. Card: SNZ-336. Card sorella: SNZ-335 (lo script che aggiorna il server).

**Le decisioni della persona (18/12/2026, commento 2654 della card)**, che questa revisione applica: il
gioco si scarica **da GitHub, dalle release del repository privato di oggi** (non dal server attraverso il
relay, non da un repository pubblico apposta); per il resto **«tutto come proposto»**: firma solo lei
(password a memoria o nel suo gestore di password, copia cifrata della chiave su una chiavetta), il gioco
**chiede** prima di aggiornarsi, **una** versione vecchia per PC, la prima versione passata a mano
un'ultima volta in una cartella degli amici, **nessuna revoca** della chiave (se è rubata si ripassa il
gioco a mano), **nessun agente tocca la chiave** (regola 70), la versione del server visibile a chi ha il
codice d'invito.

Parere di sicurezza: **commento 2652 della card** (security engineer), scritto sulla revisione 1
(strada A); le sue condizioni che valgono ancora sono in §7. **Il parere sulla variante del repository
privato (§3) è ancora da dare**: §7.3 dice che cosa giudicare.

## 0. In breve

**Oggi**: a ogni versione nuova la persona passa il gioco per Windows agli amici a mano; chi ha la versione
di prima legge «Versione diversa» e non sa che cosa fare.

**Con la proposta**:

1. La persona, dopo aver aggiornato il server (SNZ-335), mette il gioco Windows **in una release del
   repository GitHub privato di oggi**, con un manifesto **firmato da lei**.
2. Ogni amico ha un **account GitHub suo** con **accesso in sola lettura** al repository, e un **token
   personale suo**, che vale solo per quel repository e solo per leggere. Lo incolla nel gioco una volta;
   il gioco lo tiene cifrato sul suo PC. **Nel gioco non c'è nessun token comune.**
3. Al «Versione diversa» il server dice la sua versione; se la release ha proprio quella, il gioco mostra
   **«Aggiorna ora»**, scarica, controlla firma e impronte, si chiude e riparte nella versione nuova.
4. Se qualcosa non torna, non installa niente e lo dice; la versione di prima resta accanto.

**Che cosa fa la persona, una volta per amico**: lo aggiunge in sola lettura al repository (§3.2).
**A ogni versione**: costruisce, firma, aggiorna il server, carica tre file nella release (§3.4).

**Costi**: 0 € [da verificare: un'organizzazione GitHub gratuita basta per il ruolo «sola lettura», §3.2].
Il lavoro: ≈ 5 card (§8).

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
- Il repository del gioco è su GitHub, **privato** (la persona, 18/12).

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
| Manca il token, o GitHub risponde «non autorizzato» | niente si scarica | «Serve il tuo token di GitHub» (con la casella per incollarlo) |
| Il token è scaduto o revocato | come sopra; il token vecchio si cancella | «Il tuo token non vale più: fanne uno nuovo» |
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

## 3. La strada scelta: le release del repository privato

### 3.1 Il problema

Le release di un repository privato **si scaricano solo con un'identità GitHub che ha accesso al
repository**. Le strade possibili:

| | Come | Perché sì o no |
|---|---|---|
| **B1 — token personale per amico (raccomandata)** | ogni amico ha accesso in sola lettura e crea un suo token «fine-grained», limitato al repository e alla lettura, e lo incolla nel gioco | niente da registrare per la persona; ogni token è di un amico solo e si toglie da solo; il gesto dell'amico è una volta l'anno |
| B2 — accesso con GitHub dal gioco (un'«app» GitHub, accesso col codice del dispositivo) | il gioco mostra un codice, l'amico lo scrive su github.com e approva; il gioco riceve un token che vale 8 ore e si rinnova | più comodo per l'amico e token più corti, ma la persona deve creare e installare un'app GitHub e il gioco deve gestire rinnovi e scadenze: più lavoro. Resta possibile dopo, senza cambiare il resto |
| B3 — un token solo, della persona, dentro il gioco o passato a mano | — | **scartata**: è il token comune che la decisione esclude; chi lo trova legge il repository a nome della persona |
| B4 — una copia dei file su un altro servizio con link | — | **scartata**: un link condiviso è un token comune con un altro nome |

### 3.2 Come si dà l'accesso agli amici

- **Sola lettura serve un'organizzazione.** In un repository di un account personale, chi viene aggiunto
  come collaboratore **può anche scrivere** (spingere codice, creare release) [da verificare sulla pagina
  di GitHub al momento di farlo]. Il ruolo **«Read»** esiste nelle **organizzazioni**, anche gratuite.
  Proposta: la persona crea un'organizzazione gratuita e vi **trasferisce il repository di oggi**, che resta
  privato e lo stesso (GitHub tiene il rimando dal vecchio indirizzo; il `remote` dei worktree va
  aggiornato con una card del devops). L'alternativa, gli amici collaboratori con scrittura, è nella
  domanda 1 di §9.
- Nell'organizzazione: ogni amico è membro col ruolo **Read** sul solo repository del gioco; i **fork dei
  repository privati spenti**; l'**accesso dei token fine-grained acceso**, con l'**approvazione della
  persona** per ogni token e la **durata massima** di 366 giorni; la **verifica in due passi obbligatoria**
  per i membri.
- **Il token dell'amico**: fine-grained, proprietario della risorsa l'organizzazione, **solo il repository
  del gioco**, permesso **«Contents: read-only»** (e il «Metadata: read» che GitHub aggiunge da sé), durata
  **un anno**. Le istruzioni per l'amico, passo passo con «che cosa devi vedere», stanno nel gioco (un
  testo) e in `docs/` (AG-2).

**Che cosa fa la persona per ogni amico, una volta**: lo invita nell'organizzazione (l'amico ha bisogno di
un account GitHub, con la verifica in due passi), gli dà Read sul repository, e approva la richiesta del
suo token quando arriva. Una volta l'anno approva il token nuovo.

### 3.3 Che cosa vede chi ha accesso

Chi ha Read sul repository vede **tutto il repository**: il codice intero e la sua **storia**, i documenti
(`docs/`, compresi requisiti, architettura, proposte e istruzioni del server), le card scritte nei
documenti, le release; può clonarlo e tenerne una copia per sempre, anche dopo che gli si toglie l'accesso.
Quindi, **prima di dare il primo accesso**: una card (AG-5) controlla che **nella storia** non ci siano
segreti (chiavi, password, token, `settings.json`, la chiave del gruppo, la chiave del server, il segreto
della partita fissa) né dati personali, con gli stessi criteri di P-1; se qualcosa c'è, si cambia **alla
fonte** (chiave nuova), perché riscrivere la storia non toglie le copie già fatte. L'indirizzo del relay
è già dentro il gioco che gli amici hanno: non cambia niente.

### 3.4 Che cosa fa la persona a ogni versione

1. aggiorna il server col pacchetto nuovo (SNZ-335);
2. lancia `strumenti/firma-rilascio` sullo zip Windows costruito da `strumenti/build` (scrive la password);
3. crea la release `v<versione>` nel repository e vi carica **tre file**: lo zip, `aggiornamento.json`,
   `aggiornamento.firma` (trascinandoli nella pagina, o col comando `gh release create` che lo script le
   stampa già scritto). **Dopo** il server: il gioco propone l'aggiornamento solo quando la release ha la
   versione che il server dice (M-2), quindi l'ordine sbagliato non fa danni, ritarda soltanto.

### 3.5 Come il gioco se ne accorge e scarica

- Al «Versione diversa» il rifiuto porta la **versione del server** (`serverGameVersion`). Se è più alta
  della propria, il gioco chiede a GitHub la release `v<serverGameVersion>` e, se c'è, mostra
  **«C'è la versione X. Aggiorna ora?»**; se il server è più indietro, «Il server ha una versione più
  vecchia: avvisa chi lo gestisce».
- Le chiamate vanno **solo** a `api.github.com` con HTTPS: la release per tag, poi ogni file della release
  con `Accept: application/octet-stream`; GitHub risponde con un rimando a un indirizzo temporaneo su un
  altro dominio, **senza** il token (G-3).
- Si scaricano prima manifesto e firma (piccoli), si controllano (M-1), poi lo zip, ripreso con `Range` se
  si interrompe.

### 3.6 Se un token di un amico finisce fuori

Chi lo trova può, finché il token vale: **leggere il repository** (il codice, la storia, i documenti) e
**scaricare le release**. Non può scrivere, né creare release, né toccare altri repository, né far
installare niente agli amici (la firma). Il danno è **la lettura del codice**, la stessa di §3.3.

Che cosa si fa, in quest'ordine, appena qualcuno lo sospetta:

1. **la persona** revoca il token dall'organizzazione (Impostazioni → token personali → revoca), o toglie
   l'amico dall'organizzazione: ogni suo token perde l'accesso subito;
2. l'amico ne crea uno nuovo e la persona lo approva;
3. se il token è uscito dal PC dell'amico insieme ad altro (il PC compromesso), la persona lo tratta come
   una lettura del codice avvenuta: niente da cambiare nel gioco, ma le chiavi che fossero finite nella
   storia (§3.3) si cambiano alla fonte.

Il token sul PC dell'amico sta in `user://`, **cifrato con DPAPI** dell'utente di Windows (G-1): un altro
utente del PC o una copia del file su un altro PC non lo legge; un programma cattivo che gira come l'amico
sì, ed è il limite di ogni segreto su un PC.

## 4. A confronto con le strade della revisione 1

| | B privata (scelta) | A — dal server, via relay | B pubblica | C — Caddy di BroTeam |
|---|---|---|---|---|
| Decisione della persona | **sì** | no | no | no (sconsigliata nel parere) |
| Superficie nuova sulla macchina di BroTeam | **nessuna** | il server risponde prima dell'ingresso | nessuna | il `Caddyfile` di produzione |
| Il gioco diventa pubblico | no | no | sì | no |
| Chi può leggere il codice | gli amici col loro accesso | nessuno | chiunque (dal binario) | nessuno |
| Gesti per amico | account, accesso, token (una volta l'anno) | nessuno | nessuno | nessuno |
| Gesti a ogni versione | firmare + release | firmare | firmare + release | firmare + copiare |
| Velocità | veloce | lenta | veloce | veloce |

Le condizioni S-1…S-7 del parere erano della strada A e **non valgono più**: il server di gioco non serve
file. Del server resta solo il campo `serverGameVersion` nel rifiuto.

## 5. Il formato, per le card

- **`aggiornamento.json`**: `{ "formato": 1, "gameVersion": "0.2.0", "protocolVersion": 18, "contentHash":
  "…", "zip": { "nome": "Sanzen-windows-0.2.0.zip", "byte": 123, "sha256": "…" }, "file": [ { "percorso":
  "Sanzen.exe", "byte": 123, "sha256": "…" }, … ] }`. I percorsi seguono M-3; i tetti M-4; il
  `.console.exe` di Godot non c'è (W-5). Lo zip contiene esattamente i file elencati, né uno di più.
- **`aggiornamento.firma`**: la firma ECDSA P-256 / SHA-256 in DER dei byte esatti di
  `aggiornamento.json`, in base64, una riga (K-1).
- **Le versioni** si confrontano come numeri (`0.10.0` è dopo `0.9.0`), soli interi con un tetto (M-2).
  Il tag della release è `v` più la versione.
- **Il rifiuto per versione** porta `serverGameVersion`. Questo campo sta fuori dal `protocolVersion` e non
  cambia più, perché deve leggersi fra due versioni diverse.
- **Il repository** (proprietario e nome) è un dato del gioco in `gioco/dati/parametri.json`, accanto alla
  chiave pubblica; non è un segreto.
- Il codice che legge manifesto e firma, confronta le versioni e controlla i percorsi sta in
  `core/Sanzen.Core` (senza Godot), coi test (regola 3 del repository).

## 6. La prima volta

1. La persona crea l'organizzazione, vi trasferisce il repository e fa le impostazioni di §3.2.
2. La card AG-5 controlla la storia (§3.3); solo dopo la persona invita gli amici.
3. La persona crea la chiave (`strumenti/chiave-rilascio`) e ne copia il file cifrato su una chiavetta;
   la password a memoria o nel suo gestore di password, mai in un file né sulla chiavetta.
4. Si costruisce la prima versione che sa aggiornarsi; la persona la firma, aggiorna il server e la **passa
   agli amici a mano un'ultima volta**, da tenere in una cartella loro (non in `Programmi`). Ogni amico
   crea il token e lo incolla al primo «Aggiorna ora».

**Se la chiave si perde o è rubata**: chiave nuova e prima versione che la porta di nuovo a mano; se è
rubata, la persona avvisa gli amici di non premere «Aggiorna ora» finché non hanno la versione nuova
(nessuna revoca, decisione del 18/12).

## 7. La sicurezza

### 7.1 Il parere sulla revisione 1

Commento **2652** della card (security engineer): favorevole alla strada A con condizioni, B come ripiego,
C sconsigliata. I rischi che restano anche qui: la firma garantisce da dove viene la build, non che cosa
contiene (la catena di costruzione); chiave e password rubate insieme bloccano gli amici su una versione
falsa finché non si ripassa il gioco a mano.

### 7.2 Le condizioni che valgono ancora

- **K-1…K-6** (la chiave; AG-0, AG-2): tutte. K-6 vale anche per il repository: il pacchetto e la release
  falliscono se la chiave pubblica nel gioco è quella di prova.
- **M-1…M-5** (il manifesto; AG-1, AG-4): tutte; M-2 col confronto con `serverGameVersion`, M-3 anche sui
  nomi dentro lo zip, M-5 non serve più (si scarica lo zip intero) ma resta per i file «già uguali» se un
  giorno si scaricano file singoli.
- **W-1…W-6** (Windows; AG-4): tutte; W-3 sta nella tabella di §2.3.
- **P-1, P-2** (che cosa non va nel pacchetto; AG-2): tutte, e P-1 vale anche per i tre file della release
  e per la storia del repository (§3.3, AG-5). P-2 è la regola 70.
- **S-1…S-7**: non valgono più (§4).

### 7.3 Le condizioni proposte per la variante (da far giudicare)

- **G-1** Il token dell'amico sta solo in `user://`, cifrato con DPAPI (utente corrente); non entra nei
  registri, nei messaggi d'errore, nei salvataggi, nella copia della partita né nella riga di comando; la
  casella che lo riceve non lo mostra dopo averlo salvato; c'è un tasto per toglierlo.
- **G-2** Il gioco parla solo con `api.github.com` in HTTPS, col certificato controllato dal sistema;
  nessun indirizzo viene dal server di gioco, dal manifesto o dalla riga di comando.
- **G-3** Il token va solo nelle richieste a `api.github.com`, mai nei rimandi verso altri domini (il
  client HTTP del .NET toglie l'intestazione `Authorization` nei rimandi: lo prova un test di AG-4 con un
  rimando finto).
- **G-4** Le risposte di GitHub si leggono con tetti (dimensione del JSON della release, numero dei file);
  i nomi dei file nella release non decidono niente: contano solo quelli del manifesto firmato.
- **G-5** L'organizzazione: Read per gli amici, fork privati spenti, token fine-grained con approvazione e
  durata massima, verifica in due passi obbligatoria; la persona è l'unica proprietaria. Lo controlla la
  persona con la lista di AG-2.
- **G-6** Prima del primo accesso, la storia del repository è controllata (AG-5).

Il security engineer dà il parere su §3 e su G-1…G-6 **prima** dell'approvazione della persona, nella card.

## 8. Le card proposte (da aprire dopo l'approvazione)

| Card | Ruolo | Che cosa |
|---|---|---|
| **AG-0** | Architetto | ARCHITETTURA: la sezione degli aggiornamenti, la decisione a registro, il rifiuto con `serverGameVersion`, K-1 per iscritto |
| **AG-1** | Developer (core) | manifesto, firma, versioni, percorsi e tetti in `Sanzen.Core`, coi test e una chiave di prova solo nei test (M-1…M-5, K-5, K-6) |
| **AG-2** | Devops | `strumenti/chiave-rilascio` e `strumenti/firma-rilascio` (gesti della persona, K-2…K-4, P-2); lo zip Windows col manifesto e il controllo P-1; il comando della release stampato già scritto; le istruzioni per la persona (organizzazione, accessi, release, G-5) e per gli amici (account, token); il trasferimento del repository e il `remote` dei worktree; la misura del peso; con SNZ-335 |
| **AG-3** | Developer Godot (rete) | il rifiuto per versione con `serverGameVersion`, sull'ospite e sul server, e il client che lo legge; `protocolVersion` non cambia per questo campo |
| **AG-4** | Developer Godot | il client: il token (G-1), le chiamate a GitHub (G-2…G-4), «Aggiorna ora», lo scaricamento ripreso, i controlli, la sostituzione di §2.2 con W-1…W-6, i testi di §2.3 in `testi.csv`; il collaudo della persona con due versioni vere e un token vero |
| **AG-5** | Security engineer | il controllo della storia del repository prima del primo accesso degli amici (§3.3, G-6, P-1); poi la review di sicurezza di AG-2 e AG-4 |

Prima di tutto: il parere di §7.3 e l'approvazione. AG-5 (il controllo della storia) prima degli inviti.
La consegna a mano dell'ultima volta (§6) è un gesto della persona, dopo AG-4.

## 9. Le domande per la persona

1. **Sola lettura per gli amici: un'organizzazione gratuita con dentro il repository di oggi, o gli amici
   collaboratori del repository personale (che possono anche scrivere)?** Proposta:
   **l'organizzazione**, col ruolo Read; il repository resta lo stesso e privato.
2. **Il token di ogni amico: fine-grained, solo lettura, solo questo repository, approvato da te, che
   scade dopo un anno?** Proposta: **sì**; l'accesso col codice del dispositivo (B2) solo se gli amici lo
   trovano scomodo.
3. **Va bene che gli amici, entrando nel repository, vedano tutto il codice, la storia e i documenti, e
   possano tenerne una copia?** Proposta: **sì**, dopo il controllo della storia (AG-5), coi fork spenti.
