# Parere di sicurezza: il server dedicato e la partita fissa del relay

Data: 18/12/2026. Autore: Security engineer (security-engineer-1). Card: **SNZ-305** (SD-4 della proposta).
Ambito: **primo parere sulla proposta**, prima del codice. Il verdetto finale, sul codice di SNZ-292
(SD-2), SNZ-295 (SD-11) e sul pacchetto di SNZ-293 (SD-3), arriva prima dell'installazione (SNZ-294).

Letto, sul ramo `docs/snz-288` a `c7187ede`: `docs/proposte/SERVER_DEDICATO.md` (tutto, in particolare
§2, §3, §4.2, §6, §8, §9.4 e S-1 … S-8), `docs/proposte/RELAY.md` §5, §6, §10, `docs/ARCHITETTURA.md`
§2, §6.2, §6.5, §8.2, `relay/README.md`, `relay/Dockerfile`, `relay/relay.esempio.json`,
`relay/Sanzen.Relay/RelayEngine.cs`, `core/Sanzen.Core/Net/Relay/` (HMAC di `OPEN`, chiave del gruppo),
`gioco/src/Net/` (trasporto, `HostedCharacters`). Le decisioni della persona del 18/12 (SNZ-288,
commenti 2543 e 2546): Linux con IPv4 fisso, nessuna porta aperta, si entra solo dal relay, partita
nuova, mondo fermo senza giocatori; l'installazione la fa la persona col pacchetto e le istruzioni.

Scansioni: **nessuna**. Le regole del progetto vietano la rete oltre la macchina (niente `npm audit`,
e `dotnet list package --vulnerable` interroga la rete); il relay e il server non aggiungono
dipendenze NuGet nuove rispetto a oggi. Da rifare, se la persona lo permette, nel verdetto finale.

## 0. In breve

**Verdetto sulla proposta: favorevole, con condizioni.** L'impianto è buono: il server non ascolta
internet, ogni flusso lo comincia lui verso il relay, la chiave del server è separata da quella del
gruppo, `CLAIM` e `RENEW` riusano lo schema di `OPEN` (HMAC-SHA256 su nonce e istante, confronto a tempo
costante, già nel codice di oggi). S-1 … S-8 sono corrette; qui sotto le stringo in quattro punti.

Le condizioni **bloccanti** (senza, niente installazione):

1. **SV-1** In modalità server **niente UPnP** e niente codici di formato 1: oggi il trasporto di base è
   `RelayTransport(EnetUpnpTransport(() => new UpnpPortOpener()))` (`gioco/src/Net/Session.cs`), cioè
   l'ospite prova ad aprire una porta sul router. Sul server contraddirebbe «nessuna porta aperta».
2. **SV-2** **Nessun `memberId` intero nei registri del server**: oggi l'ospite lo scrive per intero a ogni
   ingresso, creazione e uscita (`gioco/src/Net/HostedCharacters.cs`, le righe `GD.Print` con
   `seat.MemberId:D`). Con le iscrizioni chiuse il `memberId` è l'unica cosa che apre un personaggio, e
   i registri si copiano per chiedere aiuto.
3. **SV-3** Il servizio gira con un **utente di sistema proprio**, senza shell, **mai root, mai nel gruppo
   `docker`** né `sudo`, con l'unità systemd indurita di §4.5; il programma non è scrivibile dal suo
   utente.
4. **SV-4** La **chiave del server** nasce sul server con un comando che non la mostra, sta in due file
   soli (relay `0400` UID 1654, server `0400` utente del servizio), e **non compare mai** nel repository,
   nel pacchetto, nelle istruzioni (nemmeno «d'esempio»), in `server.json`, nei registri.
5. **SV-5** Il **pacchetto si costruisce da una lista chiusa** di file e lo script **fallisce** se ci trova
   chiavi, segreti, codici, salvataggi o impostazioni locali (§4.8); porta le somme SHA-256 che la
   persona controlla prima di installare.
6. **SV-6** Il relay **rifiuta di partire** se la chiave del server coincide con quella del gruppo, e un
   `CLAIM` non valido (numero sconosciuto **o** HMAC sbagliato) **non ha risposta**.

Le altre condizioni sono **Alte** o **Medie**: da fare nelle card nominate, e le ricontrollo nel verdetto
finale; quelle Medie possono restare come card dopo il rilascio se la persona lo accetta.

## 1. Che cosa si difende, e da chi

| Bene | Perché conta |
|---|---|
| La chiave del server | Chi la ha prende la partita fissa (S-7): gli amici entrano nel **suo** server e gli consegnano il loro `memberId` |
| Il segreto della partita fissa (nel codice d'invito) | Fa entrare fino all'ingresso del gioco; è stabile per mesi |
| I `memberId` | Con le iscrizioni chiuse, aprono il personaggio di un amico |
| La partita e le copie di riserva | Mesi di gioco di tutti; contengono nomi e `memberId` di tutti |
| La macchina (se è quella di BroTeam) | Il server di gioco è un processo sempre acceso che legge messaggi di chi ha il codice |

Chi attacca, in ordine di probabilità: **chi ha ricevuto il codice d'invito** da un amico (inoltrato,
finito in una chat); un amico che fa uno scherzo col `memberId` di un altro; chi scansiona internet (non
trova porte: bene); chi sta sul percorso di rete (il traffico è in chiaro, A-09: rischio accettato
oggi e confermato qui per amici); chi ha rubato un registro o una copia di riserva.

## 2. Rilievi sul codice di oggi che toccano il server

| # | Gravità | Dove | Rischio | Rimedio |
|---|---|---|---|---|
| F-1 | **Alto** (bloccante, SV-1) | `gioco/src/Net/Session.cs`, `UpnpPortOpener` | L'ospite di base prova UPnP: in modalità server aprirebbe una porta se trova un router che lo accetta, e scriverebbe codici di formato 1 | SD-2: in modalità server un apri-porte nullo, nessuna richiesta UPnP (nemmeno la scoperta SSDP), solo codici di formato 2 con `0.0.0.0:0`; una prova lo controlla |
| F-2 | **Alto** (bloccante, SV-2) | `gioco/src/Net/HostedCharacters.cs` (5 righe `GD.Print` con `seat.MemberId:D`) | Il `memberId` intero finisce in journald e nei file di registro, letti da chi diagnostica | SD-2: nei registri al più le prime 8 cifre del `memberId`, o il nome del personaggio; una prova legge il registro di `test-sessione` e cerca UUID interi |
| F-3 | **Medio** (decisione della persona, D-1) | ARCHITETTURA §6.5 e §8.2: la copia della partita va a ogni client e contiene `members` con tutti i `memberId` | §4.2 della proposta dice che il `memberId` «nessuno conosce se non lo si copia»: **non è vero**, ogni giocatore ha quelli di tutti nella sua copia. Un amico può entrare come un altro (quando l'altro non è collegato) | Per la Versione 1: rischio fra amici, da accettare esplicitamente (D-1) e da scrivere nella proposta. Dopo: la copia data ai client senza i `memberId` degli altri, o un segreto per membro (card della Versione 2, con SD-8) |
| F-4 | **Medio** | `gioco/project.godot` non tocca `debug/file_logging` | Godot per i desktop scrive di base anche un suo registro in `user://logs/`, nella casa dell'utente: una seconda copia dei registri fuori dalla cartella dei dati | SD-2/SD-3: in modalità server il registro di Godot spento, o `user://` dentro la cartella dei dati (`XDG_DATA_HOME` nell'unità), permessi `0700` |
| F-5 | Basso | `RelayEngine.OnPoll`, `OnClose`, `OnRelease` | Si fidano del solo gettone dell'ospite (64 bit, in chiaro), non dell'indirizzo: chi sta sul percorso può chiudere la partita fissa | Accettato: il server rifà `CLAIM` in 5 s (punto 7) e il gettone vecchio non vale più. Nessun cambiamento richiesto; S-8 conta le riprese |
| F-6 | Basso | `RelayEngine.OnOpen` | A un HMAC sbagliato risponde `BadKey`: per `OPEN` va bene, per `CLAIM` direbbe che quel numero è una partita fissa | SD-11: `CLAIM` sbagliato senza risposta (SV-6); conta come errore dell'indirizzo come scritto in S-3 |

Il resto del relay letto (HMAC verificato **prima** di toccare lo stato, nonce ricordati solo per richieste
firmate e scaduti dopo due volte lo scarto, confronti con `FixedTimeEquals`, legami non legati che
scadono dopo 30 s, indirizzi protetti dal blocco) è adatto a una partita sempre accesa.

## 3. Le condizioni S-1 … S-8 della proposta

| | Giudizio |
|---|---|
| S-1 | **Approvata, con SV-4 e §4.1**: il formato è quello della chiave del gruppo (32 cifre esadecimali da `openssl rand -hex 16`); i permessi sono `0400`, non `0600` (nessuno dei due programmi la riscrive); il server **rifiuta di partire** se il suo file è leggibile da gruppo o altri o non è del suo utente |
| S-2 | **Approvata**: `openssl rand -hex 8`, file `0400` UID 1654; cambiare il segreto è la revoca del codice d'invito, e va nelle istruzioni (passo 8) |
| S-3 | **Approvata, più stretta**: l'HMAC copre anche il **tipo** (`CLAIM` ≠ `RENEW` ≠ `OPEN`), così una firma non vale per un altro messaggio; un `RENEW` porta il gettone corrente e un nonce nuovo; l'HMAC si verifica prima del nonce e prima di ogni stato, come `OPEN` oggi |
| S-4 | **Approvata, più stretta** (SV-6): nessuna risposta anche a un `CLAIM` con numero giusto e HMAC sbagliato |
| S-5 | **Approvata** |
| S-6 | **Approvata**: l'affitto di 12 ore è il tetto oltre il quale una chiave revocata non tiene la partita; la revoca immediata è il riavvio del relay, e le istruzioni lo dicono |
| S-7 | **Approvata**: il `CLAIM` da qualunque indirizzo è il prezzo di un server che può cambiare macchina; la chiave resta l'unica cosa da proteggere |
| S-8 | **Approvata, con §4.3**: anche il server scrive nel suo registro quando **perde** la partita per una ripresa che non ha fatto lui («partita ripresa da un altro: la chiave del server potrebbe essere uscita»), così la persona lo vede da tutte e due le parti |

## 4. Le condizioni, per argomento

Gravità = che cosa vale se manca. **B** = bloccante per l'installazione (SNZ-294).

### 4.1 La chiave del server (SNZ-295, SNZ-293)

- **K-1 (B)** Si crea **sul server**, col comando delle istruzioni, che la scrive direttamente nel file del
  relay senza mostrarla e senza passare dalla cronologia della shell:
  `openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-server > /dev/null`, poi
  `sudo chown 1654:1654 … && sudo chmod 0400 …` (come la chiave del gruppo in `relay/README.md`). La copia
  per il server si fa da file a file:
  `sudo install -o sanzen-server -g sanzen-server -m 0400 /etc/sanzen-relay/chiave-server /var/lib/sanzen-server/chiave-server`.
  Mai `echo <chiave>`, mai copiarla a mano, mai incollarla in una chat, nemmeno con un agente.
- **K-2 (B)** Se relay e server stanno su due macchine diverse, la chiave passa fra loro con una copia
  cifrata (`scp`) fatta dalla persona, e il file temporaneo si cancella; le istruzioni hanno i due casi.
- **K-3 (B)** Il relay rifiuta di partire (codice d'uscita 2, «configurazione o chiave non valide», senza
  il contenuto) se la chiave del server è uguale a quella del gruppo, se un file manca o non è una chiave.
- **K-4 (Alto)** Il server rifiuta di partire se `chiave-server` è leggibile da altri o non è del suo
  utente, con un messaggio che dice il comando per sistemare i permessi.
- **K-5 (Alto)** Cambiare la chiave (istruzioni, passo 8): chiave nuova nei due file, riavvio del relay e
  del server; la vecchia non apre più dal riavvio del relay. Se il motivo è un furto: anche il segreto
  nuovo (S-2), e la persona considera noti i `memberId` (F-3, D-1).
- **K-6 (Medio)** L'orologio del server è sincronizzato (`timedatectl` dice «System clock synchronized:
  yes»): con uno scarto oltre 60 s `CLAIM` e `RENEW` falliscono. Un controllo nelle istruzioni.

### 4.2 Il codice d'invito stabile (SNZ-295, SNZ-292)

- **C-1 (Alto)** `codice-invito.txt` sta nella cartella dei dati, `0600` del servizio; il registro dice solo
  dove sta (come la proposta).
- **C-2 (Alto)** Le istruzioni dicono di mandarlo a ogni amico **in privato**, non in un gruppo né in un
  posto pubblico, e che chi lo ha può arrivare all'ingresso finché il segreto non cambia.
- **C-3 (Alto)** Le iscrizioni aperte sono la finestra pericolosa: con il codice e `acceptNewMembers` a
  `true` chiunque crea un personaggio. SD-2 scrive nel registro, a ogni avvio e ogni ora finché sono
  aperte, «Iscrizioni aperte: chiudile in server.json quando tutti sono entrati», e una riga per ogni
  membro nuovo (nome del personaggio, non `memberId`); le istruzioni dicono di chiuderle la sera stessa.
- **C-4 (Medio)** Revoca del codice: segreto nuovo e riavvio del relay (S-2); il server non deve fare
  niente, e al `CLAIM` seguente riscrive `codice-invito.txt` col segreto nuovo. Una prova di SD-11 o
  SD-2 lo mostra.

### 4.3 Il rinnovo sul relay (SNZ-295, SNZ-292)

- **R-1 (B)** `CLAIM` e `RENEW` come S-3 (più stretta, §3); la ripresa invalida subito il gettone vecchio;
  il numero della partita fissa non esce mai da `OPEN`. Prove di livello 1 rosse prima: firma per un
  altro tipo rifiutata, `RENEW` col gettone vecchio rifiutato, nonce ripetuto rifiutato, `CLAIM` sbagliato
  senza risposta.
- **R-2 (Alto)** Il server rinnova ogni ora e, se un `RENEW` fallisce, riprova come il `CLAIM` (5 s, poi
  raddoppiando fino a 60 s); i tentativi non generano più di una richiesta ogni 5 s, così non si fa
  bloccare dal relay per troppi errori.
- **R-3 (Alto)** Il server distingue nel registro «partita persa» (relay irraggiungibile), «rifiutata»
  (chiave o orologio) e «ripresa da un altro» (S-8 dalla sua parte), una riga al cambio di stato.
- **R-4 (Medio)** Il relay scrive il contatore delle riprese anche nella riga di ogni ora; la persona sa
  dalle istruzioni che riprese che non ha fatto lei vogliono dire chiave da cambiare (K-5).

### 4.4 Salvataggi e copie di riserva (SNZ-292, SNZ-293)

- **B-1 (Alto)** I dati stanno fuori dalla cartella del programma: `/var/lib/sanzen-server` (o la
  `StateDirectory` dell'unità), cartella `0700`, file `0600` (`UMask=0077`), dell'utente del servizio.
  `--cartella` nell'unità la punta lì (§2.2 lo permette già).
- **B-2 (B)** In modalità server la copia del client **non entra mai**: né la conferma di T-012 né un'altra
  via importano una partita mandata da un client (la proposta lo dice, «vince la copia del server»; una
  prova lo controlla con un client che porta una `revision` più alta).
- **B-3 (Alto)** Rimettere una copia di riserva (istruzioni): servizio fermo, copia **dalla cartella
  `riserva` del server o da una copia fatta dalla persona**, con
  `sudo install -o sanzen-server -g sanzen-server -m 0600 …` (un `cp` da root lascia un file che il
  server non può riscrivere), poi riavvio. Non si rimette una partita ricevuta da altri senza sapere da
  dove viene.
- **B-4 (Medio)** Copie fuori dal server: le fa la persona, se vuole, ferma o no la partita (le scritture
  sono atomiche); le copie contengono nomi e `memberId` di tutti, quindi stanno dove sta la chiave di
  casa, non in una cartella condivisa. Tempi di conservazione: D-3.
- **B-5 (Medio)** Prima di ogni aggiornamento, una copia datata di tutta `campaigns/` fuori da `riserva/`:
  le migrazioni (A-13) portano la partita avanti e una versione vecchia non la legge più.

### 4.5 L'utente e il servizio di sistema (SNZ-293)

- **U-1 (B)** Utente di sistema `sanzen-server`: `useradd --system --no-create-home --shell /usr/sbin/nologin`;
  nessun gruppo in più (mai `docker`, che vale root; mai `sudo`, `adm`, `systemd-journal`).
- **U-2 (B)** Il programma in `/opt/sanzen-server/<versione>`, di root, `0755`/`0644`: l'utente del servizio
  lo esegue e non lo modifica. Un collegamento `/opt/sanzen-server/attuale` alla versione in uso.
- **U-3 (B)** `sanzen-server.service` porta almeno:
  `User=`/`Group=sanzen-server`, `NoNewPrivileges=yes`, `ProtectSystem=strict`, `ProtectHome=yes`,
  `ReadWritePaths=/var/lib/sanzen-server` (o `StateDirectory=sanzen-server` con `StateDirectoryMode=0700`),
  `PrivateTmp=yes`, `PrivateDevices=yes`, `ProtectKernelTunables=yes`, `ProtectKernelModules=yes`,
  `ProtectKernelLogs=yes`, `ProtectControlGroups=yes`, `ProtectClock=yes`, `ProtectHostname=yes`,
  `RestrictSUIDSGID=yes`, `RestrictNamespaces=yes`, `RestrictRealtime=yes`, `LockPersonality=yes`,
  `SystemCallArchitectures=native`, `CapabilityBoundingSet=` vuoto, `AmbientCapabilities=` vuoto,
  `RestrictAddressFamilies=AF_INET AF_INET6 AF_UNIX` (più `AF_NETLINK` solo se SD-1 mostra che .NET lo
  chiede), `UMask=0077`, `Environment=DOTNET_EnableDiagnostics=0` (niente canale di diagnostica in `/tmp`,
  come il relay), `Environment=XDG_DATA_HOME=/var/lib/sanzen-server/godot` (F-4).
  **Non** `MemoryDenyWriteExecute=yes`: il JIT di .NET ne ha bisogno, e il servizio non partirebbe.
- **U-4 (Alto)** Limiti dalle misure di SD-1: `MemoryMax` circa il doppio della memoria misurata con 4
  giocatori, `CPUQuota` e `TasksMax` con margine; `Restart=on-failure`, `RestartSec=10`,
  `StartLimitIntervalSec=600`, `StartLimitBurst=5` (niente cicli infiniti, come chiede §2.4).
- **U-5 (Alto)** `TimeoutStopSec` abbastanza lungo per salvare (almeno 60 s) e una prova che
  `systemctl stop` (SIGTERM) **salva** prima di uscire (criterio di SNZ-292: «anche con segnale di
  sistema»).
- **U-6 (Medio)** Uscita solo verso il relay: `IPAddressDeny=any` e `IPAddressAllow=` l'indirizzo del relay
  (e `127.0.0.0/8` se sta sulla stessa macchina). Blocca anche ogni UPnP o scoperta residua. Da provare in
  SD-6: se il relay è nel contenitore sulla stessa macchina, l'indirizzo da permettere è quello che il
  server usa davvero in `relayAddress`.
- **U-7 (Alto)** Il peer ENet del server ascolta sulla sua porta locale (27480) per ricevere le risposte del
  relay: «nessuna porta aperta» vale perché il firewall scarta l'ingresso non richiesto. Le istruzioni
  fanno **verificare**, senza cambiare niente: `sudo ss -ulpn` (la 27480 è del server) e lo stato del
  firewall (politica d'ingresso «deny/drop», nessuna regola per 27480). Se il relay sta sulla stessa
  macchina, SD-2 permette `bindAddress` in `server.json` per legarsi a `127.0.0.1` o all'indirizzo del
  ponte del contenitore, da decidere in SD-6.
- **U-8 (Verifica finale)** Nell'installazione la persona esegue `systemd-analyze security sanzen-server`
  e riporta solo il punteggio finale: lo giudico nel verdetto.

### 4.6 Aggiornamenti (SNZ-293)

- **A-1 (B)** Il pacchetto porta `SHA256SUMS` fatto dallo script di costruzione; le istruzioni fanno
  `sha256sum -c SHA256SUMS` sul server prima di installare, e si fermano se qualcosa non torna.
- **A-2 (Alto)** Aggiornare = servizio fermo, copia di B-5, versione nuova in una cartella nuova accanto
  alla vecchia, collegamento `attuale` spostato, avvio, controllo del registro. Tornare indietro = il
  collegamento alla versione di prima **e** la copia di B-5 (la partita migrata non torna indietro da sola).
- **A-3 (Alto)** Il .NET e Godot stanno dentro il pacchetto: le loro correzioni di sicurezza arrivano solo
  con un pacchetto nuovo. Chi tiene il gioco (il ruolo che coordina) apre una card di pacchetto quando
  esce una correzione di sicurezza del runtime .NET o di Godot che tocca la rete.
- **A-4 (Medio)** Il sistema operativo si aggiorna da sé per le correzioni di sicurezza (es.
  `unattended-upgrades` sulle distribuzioni Debian/Ubuntu): è una scelta della persona (D-4).
- **A-5 (Alto)** Il relay nuovo (SD-11) e il gioco che lo parla vanno insieme (versione del protocollo 3):
  prima il relay, poi il server, poi i giocatori, come le istruzioni scriveranno; il rilascio del relay
  segue RELAY §10 (con il permesso della persona).

### 4.7 Registri (SNZ-292, SNZ-295)

- **L-1 (B)** Mai nei registri del server e del relay: la chiave del server o del gruppo, il segreto della
  partita, il codice d'invito, il gettone dell'ospite, un `memberId` intero (SV-2), il contenuto dei
  salvataggi, un indirizzo IP intero. Le eccezioni scritte nel registro non riportano messaggi che
  contengono questi valori. Una prova, come quella del relay di oggi (`relay/README.md`: «un test lo
  controlla»), legge i registri di `test-sessione`/`test-net` con chiave, segreto e `memberId` noti e li
  cerca.
- **L-2 (Alto)** Un posto solo: lo standard output va a journald (con la sua rotazione); se c'è anche un
  file di registro nella cartella dei dati, ha una rotazione (dimensione massima e numero di file) e
  permessi `0600`; il registro di Godot come F-4.
- **L-3 (Medio)** Il server non vede gli indirizzi dei giocatori (passano tutti dal relay): non deve
  cercare di registrarli, né quelli del relay per intero.
- **L-4 (Alto)** Le istruzioni, dove spiegano come leggere il registro (`journalctl -u sanzen-server`),
  dicono che prima di incollarlo a qualcuno si controlla che non ci sia il codice d'invito.

### 4.8 Che cosa non deve mai finire nel pacchetto o nelle istruzioni (SNZ-293)

**Nel pacchetto** (lo script costruisce da una **lista chiusa** e alla fine **cerca e fallisce** se trova):

- file di chiavi, segreti e codici (`chiave*`, `segreto*`, `codice-invito*`), anche di prova (quelli
  generati da `test-net` restano nelle loro cartelle temporanee);
- testi di 32 o 16 cifre esadecimali isolate nei file di testo (una chiave o un segreto «d'esempio»);
- `settings.json` o ogni contenuto di `user://` della macchina di sviluppo (il `memberId` e la chiave del
  gruppo di chi costruisce), salvataggi (`campaigns/`, `riserva/`), `dati-server/`;
- file `.env`, variabili o indirizzi del canale di BroTeam, percorsi personali (`C:/Users/…`), file di
  registro;
- un `server.json` vero: solo `server.esempio.json`, con `relayMatch` da riempire e nessun segreto.

**Nelle istruzioni** (`ISTRUZIONI.md`), mai:

- una chiave, un segreto o un codice d'invito scritti, nemmeno finti in forma valida: al loro posto il
  comando che li crea;
- l'indirizzo, il nome della macchina, l'utente o i dati di accesso del server della persona;
- comandi che aprono: `ufw disable`, `iptables -F`, regole per aprire 27480 o altre porte, `chmod 777`,
  `chmod -R a+rwx`, `curl … | sh`, avviare il gioco con `sudo` o come root, `usermod -aG docker`,
  `echo` di una chiave;
- l'invito a dare a un agente l'accesso al server, o a incollare chiave, segreto o codice in una chat,
  con persone o con agenti.

Ogni passo che tocca un segreto dice «non mostrare questo valore a nessuno»; il passo che mostra il codice
d'invito (`sudo cat /var/lib/sanzen-server/codice-invito.txt`) dice a chi mandarlo e come (C-2).

### 4.9 Se il server sta sulla macchina di BroTeam

La proposta (§9.3) lo prevede possibile. Il server di gioco è un processo lungo che legge messaggi di
chiunque abbia il codice, scritto senza la cura «a lunghezza fissa» del relay (JSON dei messaggi del
gioco): una falla lì è più probabile che nel relay.

- **I-1 (B, se stessa macchina)** Oltre a U-1 … U-3: `InaccessiblePaths=` sulle cartelle di BroTeam (dati,
  configurazione, segreti, volumi del database e delle copie), e nessun accesso al socket di Docker.
- **I-2 (Alto, se stessa macchina)** Le copie di riserva di BroTeam non devono dipendere dallo spazio
  disco del server di gioco: `riserva/` ha il tetto di `backupsKept`, e le istruzioni dicono di
  controllare lo spazio libero (`df -h`) dopo la prima settimana.
- Una macchina separata resta la scelta più sicura (D-2).

## 5. Decisioni per la persona

- **D-1** Il `memberId` è nella copia della partita di **ogni** giocatore (F-3): nella Versione 1 un amico
  può entrare come un altro. Proposta: **accettarlo fra amici** e farlo diventare una card della Versione 2
  (copia ai client senza i `memberId` degli altri, o un segreto per membro).
- **D-2** Il server di gioco sta sulla **stessa macchina di BroTeam** o su un'altra? Proposta: un'altra, se
  il costo lo permette; se no, la stessa con I-1 e I-2.
- **D-3** Per quanto si tengono le copie di riserva (proposta: le 48 da 5 minuti più 7 giornaliere della
  proposta, nient'altro sul server) e come si toglie un amico che chiede di non esserci più (proposta:
  nella Versione 1 a mano, servizio fermo, con un passo delle istruzioni; dalla Versione 2 un comando).
  I dati personali sono pochi: nomi scelti dai giocatori e `memberId`.
- **D-4** Aggiornamenti automatici di sicurezza del sistema operativo sul server: proposta **sì**.
- **D-5** Il traffico di gioco resta in chiaro (A-09, RELAY §5.1): chi sta sul percorso può leggere
  segreto e `memberId`. Proposta: **confermare** per una partita fra amici.

## 6. Che cosa guardo nel verdetto finale (prima di SNZ-294)

Il codice di SNZ-295 contro §3 e R-1 … R-4, K-3; quello di SNZ-292 contro SV-1, SV-2, B-2, C-1, C-3,
K-4, L-1, U-5; il pacchetto e `ISTRUZIONI.md` di SNZ-293 contro §4.5, §4.6, §4.8 (anche costruendo il
pacchetto in una cartella temporanea e cercandoci dentro); le risposte a D-1 … D-5. Poi, nell'installazione,
il punteggio di U-8 e le verifiche di U-7 riportate dalla persona.

## Storia

- 18/12/2026, SNZ-305: primo parere sulla proposta (`c7187ede`). Verdetto: favorevole con condizioni;
  6 bloccanti (SV-1 … SV-6), condizioni per SNZ-292, SNZ-293, SNZ-295 scritte anche sulle card.
