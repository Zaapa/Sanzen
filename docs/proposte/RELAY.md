# Proposta — Il server di BroTeam come punto d'incontro e relay delle partite

Stato: **proposta, da approvare dalla persona**. Data: 12/12/2026. Autore: Architetto.

Questa proposta non cambia niente di vincolante: `docs/ARCHITETTURA.md` (§2, §6.2, A-07),
`docs/REQUISITI.md` (D-44, RF-02) e il codice restano come sono finché la persona non approva. Dopo
l'approvazione, le modifiche vincolanti le fanno le card proposte in §9.

## 1. Il problema

Oggi (ARCHITETTURA §2, §6.2, A-07, D-44) l'ospite ascolta con ENet sulla porta **27450 UDP**, tenta
l'apertura della porta col router via UPnP e mostra un codice d'invito `SNZ-…` (formato 1: versione,
IPv4 pubblico, IPv4 di rete locale, porta; `core/Sanzen.Core/Net/Protocol/InviteCode.cs`). «Unisciti»
prova prima l'indirizzo pubblico, poi quello locale (`JoinTarget`), o un `ip:porta` scritto a mano.

Il router della persona **non ha UPnP**, e la persona **non vuole** Tailscale/ZeroTier. Quindi fra case
diverse oggi non ci si collega. La persona ha già un server (quello di produzione di BroTeam) e chiede
di usarlo come punto d'incontro.

Vincoli che restano: chiunque del gruppo ospita (D-24); ospite autorevole, nessun server di gioco
(A-03); costo 0 € in più (D-44); in rete locale il collegamento diretto deve continuare a funzionare;
il trasporto nasce solo in `ITransportFactory` (§6.2).

## 2. I numeri della sincronizzazione (base delle stime)

Dal codice attuale (`MatchSync`, `ReplicatedBody`, §6.3):

- **client → ospite**: `SubmitOwnState` a **30 Hz**, non affidabile (epoca, istante, x, y, z,
  imbardata ≈ 28 byte di dati); con le intestazioni RPC di Godot, ENet e UDP/IP ≈ **80-90 byte a
  pacchetto** → ≈ **2,5 KB/s** (≈ 20 kbit/s) per client.
- **ospite → ogni client**: lo stato dei corpi a **20 Hz** (istante, posizione, imbardata ≈ 24 byte a
  corpo), raggruppati per peer dai `MultiplayerSynchronizer`; con 3 altri giocatori e ~30 entità nel
  luogo ≈ 1 KB a invio → ≈ **20-22 KB/s** (≈ 170 kbit/s) per client; più gli eventi affidabili (pochi)
  e la copia della partita a ogni salvataggio (gzip a blocchi da 32 KB, §6.5: qualche centinaio di KB
  ogni qualche minuto, trascurabile in media).
- **4 giocatori (ospite + 3 client)**, attraverso il relay: entrano ≈ 3 × 21 + 3 × 2,5 ≈ **70 KB/s** ed
  escono altrettanti, ≈ **0,6 Mbit/s per verso**.
- **Per serata di 3 ore**: ≈ 0,75 GB in uscita e altrettanto in entrata. **Per mese** (12 serate) ≈
  **9-10 GB per verso**.

[da verificare] Le entità per luogo crescono col gioco (dungeon pieni di goblin); le stime vanno
misurate nella prova tecnica (§9, card R-1) con 4 processi headless. *Misurato in R-1*
(`docs/prove/relay-prova.md`): ≈ 0,9 Mbit/s per verso con ~32 corpi in movimento, ≈ 1,8 Mbit/s
stimati con ~60 (≈ 15 e ≈ 29 GB al mese per verso): la frase «anche raddoppiate restano sotto
1,5 Mbit/s e 25 GB al mese» non regge.

## 3. Opzione 1 — Relay UDP puro sul server

### 3.1 Come funziona

Un piccolo servizio, **`sanzen-relay`**, inoltra i datagrammi ENet fra l'ospite e i client senza
leggerli. Nessuna porta si apre sui router di casa: tutti escono verso il server, e il NAT di casa fa
passare le risposte.

Il punto delicato è che ENet identifica un peer dal suo indirizzo e porta: se tutti i client
arrivassero all'ospite dallo stesso `ip:porta` del relay, il relay dovrebbe leggere dentro ENet per
smistarli (fragile, dipende dagli interni del fork di ENet di Godot). Quindi il relay fa come un TURN
in miniatura: **per ogni client una porta propria verso l'ospite**, presa da un piccolo intervallo
fisso. L'ospite vede i client come `relay:27461`, `relay:27462`, …: peer distinti, nessuna modifica a
ENet.

Porte sul server (proposta, tutte UDP):

| Porta | Chi la usa | Per che cosa |
|---|---|---|
| **27450** | i client | Il traffico ENet dei client verso il relay (stessa porta di default del gioco: chi la conosce non si confonde) |
| **27451** | l'ospite | Il canale di controllo: aprire e chiudere una partita, sapere quali client stanno entrando |
| **27460-27475** | l'ospite | Una porta per client verso l'ospite (16 porte: 4 partite contemporanee × 3 client + margine) |

Il flusso:

1. **Ospita**: l'ospite apre ENet come oggi su 27450 locale; dal canale di controllo (27451) chiede al
   relay una partita, provando di conoscere la **chiave del gruppo** (§5.1). Il relay risponde con un
   **numero di partita** e un **segreto di partita** casuali. L'ospite mostra il codice d'invito
   (formato 2, §5.2).
2. **Unisciti**: il client crea il suo peer ENet verso `relay:27450` e, **dallo stesso socket**, manda
   un pacchetto `JOIN(numero, segreto)` con `ENetConnection.socket_send` (il peer è
   `ENetMultiplayerPeer.Host`). Il relay lega l'indirizzo del client a una porta libera `P` dell'intervallo.
   Il primo pacchetto di connessione ENet che arriva prima del `JOIN` si scarta: ENet lo ritrasmette.
   *Dalla prova R-1, in R-2*: il `JOIN` arriva prima del primo pacchetto ENet; il relay tiene l'ultimo
   datagramma del client arrivato prima del `BIND` e lo consegna al `BIND`, invece di aspettare che ENet
   lo ritrasmetta (≈ 0,5 s). Un `JOIN` ripetuto da un client già legato non si inoltra.
3. L'ospite, che interroga il controllo ogni secondo, legge «client in arrivo sulla porta `P`» e
   manda **dal suo socket ENet** (di nuovo `socket_send`) un `BIND(numero, segreto, P)` a `relay:P`
   (*in R-2* il `BIND` porta anche il **gettone dell'ospite**, che il relay dà all'apertura insieme a
   numero e segreto e che non sta nel codice d'invito: chi ha solo il codice non può legarsi al posto
   dell'ospite; lo stesso gettone serve per interrogare e chiudere la partita).
   Questo apre il NAT dell'ospite verso `relay:P` (anche i NAT che filtrano per porta) e dice al relay
   dove sta l'ospite. Da qui il relay inoltra: client ↔ `27450` ↔ relay ↔ `P` ↔ ospite.
4. I ping di ENet (ogni ~0,5-1 s) tengono vivi i NAT. Un legame senza traffico per 30 s si chiude.

Il relay **non inoltra mai verso un indirizzo scritto in un pacchetto**: solo fra due capi che si sono
presentati da sé col segreto giusto. È ciò che gli impedisce di diventare un inoltratore aperto o un
riflettore.

[da verificare nella prova tecnica R-1] (a) che `socket_send` di Godot 4.8 parta dal socket di ENet sia
sull'ospite (modo server) sia sul client; (b) che l'ospite ENet accetti 3 peer dallo stesso IP con porte
diverse (dovrebbe: il limite di peer duplicati per IP è alto per default); (c) che un datagramma non ENet
in arrivo sull'ospite sia scartato in silenzio (il relay non risponde mai sui socket ENet, ma va saputo).

### 3.2 Linguaggio e forma del servizio

- **C# su .NET 10**, una console senza dipendenze esterne (`System.Net.Sockets`), lo stesso SDK
  fissato in `global.json`: il team già lo conosce e lo prova con `dotnet test`.
- Nel repository di Sanzen, cartella nuova **`relay/`**: `relay/Sanzen.Relay` (il servizio) e
  `relay/Sanzen.Relay.Tests` (xUnit). Il formato dei messaggi del relay (controllo, `JOIN`, `BIND`) sta
  in `core/Sanzen.Core/Net/Relay/`, puro, usato dal gioco e dal relay: una sola definizione.
- Sul server: un **contenitore Docker** proprio, separato da quelli di BroTeam (immagine `runtime-deps`
  di .NET, binario pubblicato *self-contained* per linux-x64), **oppure**, se il server non usa Docker,
  un servizio systemd con utente proprio. La scelta dipende dalle risposte di §8.
- Risorse: un processo con poche decine di MB di memoria e CPU trascurabile a 70 KB/s; limiti
  imposti al contenitore (128 MB, 0,5 CPU).

### 3.3 Latenza aggiunta

Il percorso passa dal server: casa A → server → casa B invece di A → B. Con un server nello stesso
paese o in un centro dati europeo vicino, **+10-30 ms di andata e ritorno**; l'inoltro in sé è sotto il
millisecondo. Il gioco interpola con 100 ms di ritardo e il criterio di T-010 è mezzo secondo: c'è
margine ampio. [da verificare] Dove sta il server (§8).

### 3.4 Pro, contro, lavoro, rischi

- **Pro**: funziona con ogni NAT, anche CGNAT e NAT simmetrici, e anche col router senza UPnP;
  nessun account, nessun programma da installare per gli amici; comportamento uguale per tutti e
  quindi facile da provare; si prova tutto su 127.0.0.1.
- **Contro**: tutto il traffico passa dal server (banda, §2); +10-30 ms; un servizio in più da
  mantenere sul server di produzione di BroTeam; cambia D-44 e A-03 («nessun server da gestire»).
- **Lavoro**: ≈ **6 card** (§9: R-1 … R-6), più il collaudo fra case.
- **Rischi**: un attacco o una saturazione del relay tocca la stessa linea di BroTeam (§6); le
  ipotesi [da verificare] di §3.1 (mitigate dalla prova tecnica R-1, prima di tutto il resto).

## 4. Opzione 2 — Solo punto d'incontro con NAT punch-through, relay di ripiego

### 4.1 Come funziona

Il server scambia gli indirizzi pubblici (quelli che vede arrivare da ognuno); l'ospite manda col suo
socket ENet (`socket_send`) qualche pacchetto verso l'indirizzo del client per aprire il proprio NAT,
il client si collega diretto. Se dopo 2-3 s non si collegano, si passa al relay dell'opzione 1.

### 4.2 Quanto è affidabile con ENet

- Il punch-through UDP riesce quando almeno un NAT ha *mappatura indipendente dalla destinazione*
  (la maggior parte dei router domestici): per esperienza diffusa, sulle coppie domestiche riesce nella
  grande maggioranza dei casi, ma **non in tutti** (NAT simmetrici, alcuni CGNAT degli operatori
  mobili e in fibra condivisa, firewall aziendali). [da verificare: nessuna misura nostra]
- ENet si presta (Godot documenta `socket_send` proprio per questo), ma va fatto **a mano**: la
  tempistica dei pacchetti di apertura, i tentativi, il passaggio al relay, e un ospite che ha client
  diretti e via relay insieme.
- **Non si prova in locale**: su 127.0.0.1 non ci sono NAT; il comportamento vero si vede solo fra case
  diverse, a mano. Il relay di ripiego serve comunque, quindi l'opzione 2 è l'opzione 1 **più** un
  pezzo difficile da provare.

### 4.3 Pro, contro, lavoro, rischi

- **Pro**: quando riesce, latenza diretta e banda del server quasi nulla.
- **Contro**: tutto il codice dell'opzione 1 più il punch-through; esiti diversi a seconda dei router
  degli amici (un amico entra diretto, un altro no: difficile da spiegare e da diagnosticare).
- **Lavoro**: ≈ 6 card dell'opzione 1 **+ 2** (punch-through, collaudo fra più router).
- **Rischi**: falsi fallimenti difficili da riprodurre; tempo di ingresso più lungo quando si ricade
  sul relay.

Con 4 amici e meno di 1 Mbit/s, il guadagno (banda del server, 10-30 ms) non vale il costo: il
punch-through resta un'**ottimizzazione futura**, aggiungibile dietro `ITransportFactory` senza
cambiare il codice d'invito di §5.2 (il relay può già annunciare l'indirizzo pubblico visto).

## 5. Per la scelta raccomandata (opzione 1)

### 5.1 Autenticazione minima

- **Chiave del gruppo** (128 bit casuali), per **aprire** una partita: il relay la tiene in un file
  di configurazione suo (montato in sola lettura, fuori dal repository); ogni amico la inserisce
  **una volta** nelle opzioni del gioco (salvata nelle impostazioni locali, `user://`, mai nel
  repository né nei log). La richiesta d'apertura porta un HMAC-SHA256 della chiave su un nonce e un
  istante (scarto massimo 60 s): la chiave non viaggia. Senza chiave nessuno può usare il relay per
  sé. Si cambia sostituendo il file sul server e ridistribuendola.
- **Segreto di partita** (64 bit casuali), nel codice d'invito: serve per **entrare**. Chi non ha la
  chiave del gruppo può entrare se ha il codice (un amico occasionale), non aprire partite.
- **Limiti**, tutti in configurazione del relay:
  - al più **4 partite** contemporanee in tutto e **1 per chiave del gruppo per indirizzo** dell'ospite;
  - al più **3 client** per partita (il quinto giocatore lo rifiuta comunque l'ospite con «Partita
    piena»; il relay ne lascia passare uno in più per ricevere quel messaggio: 4 legami);
  - **banda per partita** al più **6 Mbit/s** per verso, contati coi byte UDP/IP (≈ 6,7 volte la misura
    di R-1, 0,9 Mbit/s con 4 giocatori e ~32 corpi in movimento, e ≈ 3,3 volte la stima con ~60;
    ricalcolato in R-2 da 4 Mbit/s, che era ≈ 4,4 volte la misura e non «≈ 6 volte la stima»); oltre, si
    scarta;
  - **durata**: una partita si chiude dopo **30 s senza traffico** o dopo **12 ore**;
  - **controllo**: al più 5 richieste al secondo per indirizzo; `JOIN` col segreto sbagliato: dopo 5
    in un minuto quell'indirizzo è ignorato per 10 minuti;
  - **nessuna amplificazione**: ogni risposta del relay è più corta della richiesta che la causa (le
    richieste si riempiono fino a 64 byte); a un pacchetto non valido non si risponde.
- Il traffico ENet resta **in chiaro**, come oggi: il relay non lo legge, ma chi controlla il server o
  la rete in mezzo potrebbe. Fra amici è accettabile; il segreto di partita viaggia in chiaro anch'esso
  (un attaccante sul percorso potrebbe entrare: rischio accettato, da confermare col security engineer).

### 5.2 Codice d'invito e «Unisciti»

**Formato 2** (il byte di versione esiste già, `FormatVersion`), Base32 come oggi:

`[versione 2][IPv4 del relay 4][porta client del relay 2][numero di partita 4][segreto 8][IPv4 di rete locale dell'ospite 4][porta locale 2]` = 25 byte → `SNZ-` + 40 caratteri.

- Il codice è lungo ma si copia e incolla come oggi; contiene l'indirizzo del relay, quindi chi entra
  **non** deve configurare nulla (la chiave del gruppo serve solo a chi ospita).
- **Il formato 1 resta valido**: un codice di versione 1 (ospite con UPnP riuscito o in rete locale) si
  collega diretto come oggi. «Unisciti» continua ad accettare `ip:porta` scritto a mano.
- **Ordine dei tentativi** (formato 2): se il client ha un'interfaccia nella stessa sottorete /24
  dell'indirizzo locale dell'ospite, prova **prima il diretto** con un tempo breve (2 s), poi il relay;
  altrimenti va **subito al relay**. Così in casa si gioca diretto, fuori casa via relay, senza
  aspettare 6 s di tentativo inutile.
- **Ospita**: se il gioco ha la chiave del gruppo e l'indirizzo del relay, apre la partita sul relay e
  mostra il codice di formato 2; intanto tenta UPnP come oggi, che diventa superfluo ma innocuo. Se il
  relay non risponde entro 5 s, mostra il codice di formato 1 e un messaggio («Relay non raggiungibile:
  funziona solo in rete locale o con la porta aperta»). Testi nuovi in `testi.csv`.
- `JoinTarget` diventa una lista di **destinazioni** (diretta o via relay), non solo di `IPEndPoint`;
  `Session.Join` sceglie il trasporto per ogni destinazione. `ITransportFactory` guadagna
  un'implementazione `RelayTransport` (ENet + `JOIN`/`BIND`) accanto a `EnetUpnpTransport`; l'ospite usa
  sempre lo stesso peer ENet per i client diretti e per quelli via relay.
- L'indirizzo del relay e la porta stanno in `parametri.json` (RNF-05) come default; la chiave del
  gruppo **no**, sta nelle impostazioni locali.
- Il relay ha un proprio **numero di versione del protocollo**: se non coincide, «Ospita» e «Unisciti»
  dicono «Relay da aggiornare» invece di un errore generico.

### 5.3 Che cosa si registra nei log

Solo righe di servizio, su stdout (le raccoglie Docker o journald, con rotazione):

- avvio e arresto, versione, porte, limiti in vigore;
- partita aperta/chiusa: **numero di partita**, durata, numero di client, byte e pacchetti per verso,
  motivo della chiusura (inattività, durata massima, ospite uscito);
- rifiuti **aggregati per minuto** (quanti `JOIN` col segreto sbagliato, quanti pacchetti scartati per
  limite di banda, quante richieste di controllo non valide), mai una riga per pacchetto;
- **indirizzi IP**: mai interi. Al più il prefisso /24 (o un hash con sale giornaliero) quando un
  indirizzo viene bloccato, per poter diagnosticare. Nessun nome, `memberId`, `campaignId`, chiave o
  segreto: il relay non li conosce o non li scrive.

### 5.4 Come si prova in locale

- **Livello 1** (`relay/Sanzen.Relay.Tests` e `core/Sanzen.Core.Tests`, `dotnet test`): il codec dei
  messaggi, il codice d'invito formato 2 (e che il formato 1 decodifichi come prima), l'HMAC, la tabella
  delle partite e dei legami, ogni limite (con un orologio finto), l'assenza di amplificazione; rosso
  prima, verde dopo.
- **Livello 3** (`strumenti/test-net`, ARCHITETTURA §9.5; il brief parlava di livello 2, ma le prove a
  più processi headless da noi sono il livello 3): lo script avvia il **relay vero** come processo su
  `127.0.0.1` con porte di prova (es. 37450/37451/37460-37467) e una chiave di prova generata al volo,
  poi un ospite e due/tre client Godot `--headless` che entrano **col codice di formato 2**. Verifica:
  ingresso via relay, «Partita piena» al quinto, segreto sbagliato rifiutato, chiave sbagliata
  all'apertura rifiutata, un client in «rete locale» (loopback, formato 2 con indirizzo locale) entra
  diretto, la partita si chiude per inattività, e misura banda e andata-ritorno attraverso il relay.
- Il NAT non esiste sul loopback: il comportamento con i router veri si giudica nel **collaudo fra
  case** della persona (card R-6), con una lista.
- Nessun processo di prova usa le porte del gioco né si apre alla rete (come `NetworkSettings.Loopback`).

### 5.5 Rilascio e aggiornamento sul server

- Li fa il **devops**, con l'approvazione esplicita della persona per ogni rilascio, e dopo il parere
  del **security engineer** (§6). Nessun agente accede al server senza quel permesso.
- Prodotto del rilascio: l'immagine (o il binario) costruita da un tag del repository, un file di
  configurazione d'esempio senza chiavi, un **runbook** in `relay/README.md`: avviare, fermare
  (**l'interruttore**: un comando che spegne il relay subito), cambiare la chiave del gruppo, leggere i
  log, aggiornare, tornare alla versione precedente.
- Gli aggiornamenti sono rari: servono solo quando cambia il protocollo del relay, non a ogni build del
  gioco (il relay non guarda `protocolVersion` né `contentHash`, che restano dell'ospite).
- Il relay non dipende da BroTeam e BroTeam non dipende dal relay: si rilasciano e si fermano
  separatamente.

### 5.6 Costi

**0 € in più**, se il piano del server include il traffico (≈ 10 GB al mese per verso, §2: i VPS
comuni ne includono da centinaia di GB a qualche TB). [da verificare] il traffico incluso e il prezzo
dell'eccedenza (§8). Il costo vero è il **lavoro** (≈ 6 card) e la **manutenzione** di un servizio in
più sul server di produzione.

## 6. Sicurezza: è il server di produzione di BroTeam

**Serve il parere del security engineer prima del rilascio** (card R-5): questa sezione è la proposta
da giudicare, non il giudizio.

Isolamento proposto:

- **Contenitore separato** (o unità systemd separata), su una **rete Docker propria**, non quella di
  BroTeam; nessun volume condiviso; nessuna variabile d'ambiente né file di segreti di BroTeam; nessun
  accesso al database né al proxy inverso di BroTeam (il relay non usa HTTP).
- **Utente senza privilegi** (non root, UID dedicato), filesystem in **sola lettura**, `cap_drop: ALL`,
  `no-new-privileges`, limiti di memoria, CPU e processi; le porte sono sopra 1024, nessuna capacità
  di rete speciale.
- **Porte dedicate**, solo UDP: 27450, 27451, 27460-27475. Il firewall del server (e quello del
  fornitore, se c'è) apre **solo quelle**; nessuna porta TCP nuova; nessuna porta di gestione esposta.
- Il file della chiave del gruppo leggibile solo dall'utente del relay.

Se il relay viene attaccato o saturato:

- **Un attacco ai limiti del relay** (troppe partite, segreti a tentativi, controllo a raffica) lo
  fermano i limiti di §5.1: costa al relay poca CPU e nessuna risposta.
- **Una saturazione della linea** (un flood UDP verso le porte del relay) **non la ferma il relay**:
  i pacchetti arrivano comunque alla scheda di rete del server, e la linea è la stessa di BroTeam.
  BroTeam può rallentare o diventare irraggiungibile finché il flood dura. Mitigazioni: la protezione
  DDoS del fornitore (se c'è, §8); il firewall del fornitore che può chiudere le porte del relay a monte;
  l'interruttore per spegnere il relay; tenere le porte del relay **chiuse nel firewall fuori dalle
  sessioni di gioco** se la persona lo preferisce (al prezzo di un gesto in più).
- **Una falla nel relay** (un difetto nel codice che legge i pacchetti): il contenitore isolato limita
  il danno al contenitore; il codice legge solo messaggi a lunghezza fissa, senza deserializzatori
  generici.
- Il rischio **reputazionale e di servizio**: un relay su un server di produzione aumenta la superficie
  esposta di BroTeam. Se il security engineer lo giudica inaccettabile, l'alternativa coerente è una
  **macchina separata** (un VPS piccolo, a pagamento: contro D-44) o la porta aperta a mano (§7).

## 7. Alternative a confronto (una riga ciascuna)

| Alternativa | Perché il server proprio è o non è preferibile |
|---|---|
| **Porta aperta a mano sul router** (inoltro della porta 27450 UDP) | 0 € e **zero codice**, ma ogni amico che vuole ospitare (D-24) deve configurare il suo router, e non funziona dietro CGNAT; **da chiedere comunque**: un router senza UPnP spesso permette l'inoltro manuale |
| **Epic Online Services** (P2P con relay di Epic) | Gratuito e con relay incluso, ma richiede un account sviluppatore, l'SDK nativo integrato in C#, un trasporto nuovo al posto di ENet (un `MultiplayerPeerExtension`) e il login dei giocatori (anche solo per dispositivo): molto più lavoro del relay |
| **Steam** (Steamworks, 100 $ per l'app) | La rete migliore (relay di Valve, inviti dalla lista amici), ma costa e richiede che tutti abbiano l'app su Steam: è il passo per la pubblicazione (A-07), non per ora |
| **Rete privata virtuale** (Tailscale, ZeroTier, o WireGuard sul server) | Scartata dalla persona; WireGuard sul server sarebbe lo stesso gesto per gli amici |
| **Server proprio come relay** (questa proposta) | Funziona con ogni router, nessun account né programma per gli amici, 0 € in più; il prezzo è il lavoro e il rischio sul server di produzione (§6) |

## 8. Che cosa serve sapere del server (dalla persona)

Nessuna di queste informazioni è stata cercata sul server: le chiede questa proposta.

| # | Domanda | Ipotesi di default |
|---|---|---|
| S1 | Sistema operativo e versione | Linux, Ubuntu 22.04 o 24.04, x86_64 |
| S2 | Fornitore e piano (VPS, dedicato, casa) e **dove sta** il centro dati | VPS in un centro dati europeo (es. Hetzner, OVH, Contabo), 2 vCPU, 4 GB |
| S3 | **Indirizzo IPv4 pubblico fisso** (e IPv6) | Sì, un IPv4 fisso; IPv6 presente ma non usato |
| S4 | BroTeam gira con **Docker / docker compose**? | Sì, con compose, e un proxy inverso (nginx, Caddy o Traefik) davanti |
| S5 | **Firewall**: quale (ufw, iptables, firewall del fornitore) e quali porte sono aperte oggi | ufw attivo con 22, 80, 443 TCP; nessuna porta UDP aperta |
| S6 | **Traffico incluso** al mese e prezzo dell'eccedenza; velocità della linea | ≥ 1 TB incluso, linea ≥ 100 Mbit/s |
| S7 | Il fornitore ha una **protezione DDoS** di base? | Sì, quella di base inclusa |
| S8 | Le **condizioni d'uso** del fornitore ammettono un relay di gioco privato | Sì (è traffico proprio, non un servizio pubblico) |
| S9 | **Chi fa il deploy oggi** e come (a mano via SSH, script, CI) | La persona, a mano via SSH o con uno script; nessuna CI verso il server |
| S10 | Memoria e CPU libere con BroTeam acceso | Ampiamente sufficienti per 128 MB e 0,5 CPU |
| S11 | Il relay deve stare **sempre acceso** o solo durante le serate di gioco | Sempre acceso, coi limiti di §5.1, e l'interruttore documentato |
| S12 | Un **nome di dominio** per il server (da mettere nel codice al posto dell'IP) | No: si usa l'IPv4 fisso (il codice d'invito porta un IPv4) |

## 9. Raccomandazione, decisioni, card

### 9.1 Raccomandazione

**Opzione 1, relay UDP puro sul server**, in un contenitore isolato, con chiave del gruppo per aprire
le partite, segreto di partita nel codice d'invito (formato 2), il formato 1 e il collegamento diretto
in rete locale invariati. Prima di scrivere il servizio, **una prova tecnica di una sessione** (R-1)
conferma le tre ipotesi su ENet di §3.1. Il punch-through dell'opzione 2 resta un'ottimizzazione futura,
non pianificata. Il rilascio aspetta il parere del security engineer e l'approvazione della persona.

### 9.2 Decisioni da far prendere alla persona (domande chiuse, con la proposta)

1. **Si usa il server di BroTeam come relay delle partite (opzione 1)?** Proposta: **sì**, alle
   condizioni di §6. *(Sì / No / Sì ma su una macchina separata)*
2. **D-44 cambia** da «collegamento diretto, ripiego rete privata virtuale» a «collegamento via relay
   sul server del gruppo, diretto in rete locale e con UPnP quando c'è»? Proposta: **sì**; Tailscale e
   ZeroTier escono dalla documentazione come ripiego consigliato, l'`ip:porta` scritto a mano resta.
3. **Chiave del gruppo per aprire le partite**, inserita una volta nelle opzioni da chi ospita?
   Proposta: **sì** (senza, il relay è aperto a chiunque conosca l'indirizzo).
4. **Relay sempre acceso** o porte aperte solo durante le serate? Proposta: **sempre acceso**, coi
   limiti e l'interruttore.
5. **Punch-through (opzione 2)**: lo si mette ora? Proposta: **no**, card futura di priorità Bassa se
   la banda o la latenza daranno fastidio.
6. **Prima, una prova a costo zero**: la persona verifica se il suo router permette l'**inoltro manuale**
   della porta 27450 UDP? Proposta: **sì**, come ripiego in attesa del relay; non cambia la
   raccomandazione, perché anche gli altri amici devono poter ospitare (D-24).
7. **Chi ha l'accesso al server per il rilascio**: il devops, con un permesso della persona per ogni
   rilascio? Proposta: **sì**, mai un accesso permanente agli agenti.

### 9.3 Card proposte (da scrivere dopo l'approvazione)

Ruoli: «Developer rete», «Code reviewer C#/Godot», «Tester di gioco» e «Architetto» esistono; **devops
e security engineer non sono nella squadra di SNZ** e vanno aggiunti (lo decide chi coordina).

| # | Titolo | Area | Ruolo | Criteri principali |
|---|---|---|---|---|
| R-0 | Il relay nei documenti vincolanti | Documentazione | Architetto, poi Analista | ARCHITETTURA §2, §6.2 (formato 2 del codice d'invito, `RelayTransport`), §7.1 (`relay/`), §9.5, decisione A-27 a registro; REQUISITI D-44 e RF-02 aggiornati secondo le risposte di §9.2; nessuna modifica di codice |
| R-1 | Prova tecnica del relay (al più una sessione) | Strumenti/Rete | Developer rete | Un relay minimo su 127.0.0.1 inoltra fra un ospite e due client headless con porte per client; `socket_send` parte dal socket ENet su ospite e client; l'ospite accetta 3 peer dallo stesso IP con porte diverse; un datagramma non ENet sull'ospite è scartato senza errori; misura banda e andata-ritorno con 4 processi; l'esito scritto conferma o corregge ogni [da verificare] di questa proposta |
| R-2 | Servizio `sanzen-relay` | Rete (server) | Developer rete | Console .NET 10 in `relay/`; messaggi in `core/Sanzen.Core/Net/Relay/`; apertura con HMAC della chiave del gruppo; `JOIN`/`BIND`; ogni limite di §5.1 con una prova xUnit rossa prima; nessuna risposta più lunga della richiesta; log solo come §5.3 (una prova controlla che nessun IP intero compaia); configurazione da file, nessuna chiave nel repository; Dockerfile e runbook in `relay/README.md` |
| R-3 | Codice d'invito formato 2 e «Unisciti» via relay | Rete | Developer rete | `InviteCode` formato 2 (codifica, decodifica, forma canonica) e formato 1 invariato (le prove esistenti restano verdi); `JoinTarget` con destinazioni dirette o via relay e l'ordine di §5.2; `RelayTransport` dietro `ITransportFactory`; «Ospita» mostra il formato 2 se il relay risponde, il formato 1 col messaggio se no; chiave del gruppo e indirizzo del relay nelle opzioni/parametri; testi in `testi.csv`; prova di livello 3 col relay vero su 127.0.0.1 (§5.4) |
| R-4 | Review di R-2 e R-3 | Rete | Code reviewer C#/Godot | Contro questa proposta approvata e ARCHITETTURA aggiornata da R-0 |
| R-5 | Parere di sicurezza sul relay nel server di BroTeam | Sicurezza | Security engineer | Giudica §5.1, §5.3, §6 e il Dockerfile/runbook di R-2; elenca le condizioni per il rilascio; senza il suo via libera R-6 non parte |
| R-6 | Rilascio del relay sul server e collaudo fra case | Rilascio | Devops, poi la persona | Con l'approvazione della persona: contenitore isolato come §6, firewall con le sole porte UDP del relay, chiave del gruppo generata e consegnata alla persona, interruttore provato; collaudo della persona da due case diverse (lista: entrare col codice, giocare 30 minuti in 3-4, «Partita piena», chiave sbagliata, ospite che esce), con la misura della banda dai log del relay |

Ordine: R-0 → R-1 → (R-2, R-3 in parallelo) → R-4 → R-5 → R-6. Futura, non pianificata: punch-through
(opzione 2), priorità Bassa.

## 10. Decisioni della persona (12/12/2026)

- Relay UDP puro sul server di BroTeam (opzione 1), in un contenitore isolato, con chiave del gruppo per aprire le partite, sempre acceso coi limiti di §5.1 e un interruttore; Tailscale/ZeroTier escono dal ripiego consigliato (D-44 da aggiornare in R-0): «Sì, approvo».
- Il relay sul server lo mette e lo aggiorna il devops, con un permesso della persona per ogni rilascio: «Il devops, con permesso».
- Nessun inoltro manuale della porta sul router di casa nel frattempo: «No, aspetto il relay».
- Punch-through (opzione 2): non ora.
- Le informazioni sul server (§8, S1-S12) le dà la persona prima di R-6; fino ad allora valgono le ipotesi di default, da confermare.
- Limite di banda per partita: 6 Mbit/s per verso invece di 4, sulla misura della prova R-1 (0,9 Mbit/s con 4 giocatori): «Sì, 6 Mbit/s».
