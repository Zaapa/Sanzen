# sanzen-relay — runbook

Il relay delle partite di Sanzen fra case diverse (decisione A-27, `docs/proposte/RELAY.md` approvata,
`docs/ARCHITETTURA.md` §6.2). Inoltra i datagrammi ENet fra l'ospite e i client senza leggerli; non è
un server di gioco: lo stato della partita resta dell'ospite.

- `Sanzen.Relay/`: la console .NET 10, senza pacchetti esterni; i messaggi sono quelli di
  `core/Sanzen.Core/Net/Relay/` (una sola definizione per il gioco e il relay).
- `Sanzen.Relay.Tests/`: i test xUnit (livello 1 del relay), con `strumenti/test-relay`.
- `relay.esempio.json`: la configurazione d'esempio, **senza chiavi né segreti** (solo i nomi dei file).
- `Dockerfile` (con `Dockerfile.dockerignore`): l'immagine, utente senza privilegi, solo porte UDP.

Il rilascio sul server e ogni aggiornamento li fa il **devops**, con il **permesso della persona per
ogni rilascio** e dopo il parere del security engineer (RELAY.md §5.5 e §6, card R-5 e R-6). I comandi
qui sotto sono per quel momento; nessuno li lancia prima.

## Porte (tutte UDP)

| Porta | Chi la usa | Per che cosa |
|---|---|---|
| 27450 | i client | traffico ENet dei client verso il relay, e il loro `JOIN` |
| 27451 | l'ospite | canale di controllo: `OPEN`, `POLL`, `CLOSE`, `RELEASE`; `CLAIM` e `RENEW` dal server dedicato; `PROBE` (la versione) da chiunque e `ASK` dai client |
| 27460-27475 | l'ospite | una porta per client verso l'ospite (`BIND`, poi l'inoltro) |

Nessuna porta TCP, nessuna porta di gestione. Il firewall del server apre solo queste.

## Configurazione

Il relay legge un file JSON (default `/etc/sanzen-relay/relay.json`, o `--config <file>`); si parte
da `relay.esempio.json`. Un campo sconosciuto è un errore: il relay non parte (codice 2).

| Campo | Default | Che cosa |
|---|---|---|
| `enabled` | `true` | **l'interruttore**: `false` e il relay non apre nessuna porta |
| `listenAddress` | `0.0.0.0` | IPv4 d'ascolto (nel contenitore `0.0.0.0`; nelle prove `127.0.0.1`) |
| `clientPort`, `controlPort` | 27450, 27451 | |
| `linkPortFirst`, `linkPortLast` | 27460, 27475 | porte di legame, comprese |
| `groupKeyFile` | — | il file della chiave del gruppo (sotto) |
| `fixedMatches` | `[]` | al più **una** partita fissa del server dedicato (sotto): `matchNumber` (da 1 a 4294967295), `secretFile`, `serverKeyFile`, `maxLinks` (4) |
| `limits.maxMatches` | 4 | partite aperte insieme |
| `limits.maxMatchesPerHostAddress` | 1 | partite per IP dell'ospite: una nuova apertura chiude la vecchia |
| `limits.maxLinksPerMatch` | 4 | client per partita (3 più uno che riceve «Partita piena» dall'ospite) |
| `limits.matchMbitPerSecond` | 6 | banda per partita e per verso, coi byte UDP/IP; oltre si scarta |
| `limits.idleSeconds` | 30 | partita senza traffico dall'ospite, o legame senza traffico, chiusi |
| `limits.maxMatchHours` | 12 | durata massima di una partita aperta con `OPEN` (non della partita fissa) |
| `limits.requestsPerSecond` | 5 | richieste di controllo al secondo per IP; oltre, nessuna risposta |
| `limits.failuresBeforeBlock`, `failureWindowSeconds`, `blockMinutes` | 5, 60, 10 | credenziali sbagliate (segreto, chiave, gettone) prima di ignorare l'IP, finestra, durata del blocco |
| `limits.clockSkewSeconds` | 60 | scarto massimo dell'istante di `OPEN`, `CLAIM` e `RENEW` |
| `limits.fixedLeaseHours` | 12 | affitto della partita fissa (da 2 a 168 h): ogni `CLAIM` e `RENEW` lo fa ripartire; senza rinnovo si chiude alla scadenza |

La banda: la prova R-1 (`docs/prove/relay-prova.md`) ha misurato **0,9 Mbit/s per verso** con 4
giocatori e ~32 corpi in movimento, ≈ 1,8 Mbit/s stimati con ~60. Il limite di 6 Mbit/s è ≈ 6,7 volte
la misura e ≈ 3,3 volte la stima con ~60 corpi; quattro partite al limite fanno 24 Mbit/s per verso.

### La chiave del gruppo

128 bit casuali, scritti come **32 cifre esadecimali** in un file a parte, leggibile solo dal relay;
**mai nel repository**, mai in un log, mai in un messaggio (l'apertura porta solo un HMAC). Sul server:

```sh
sudo install -d -o root -g root -m 0755 /etc/sanzen-relay
openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-gruppo > /dev/null
sudo chown 1654:1654 /etc/sanzen-relay/chiave-gruppo && sudo chmod 0400 /etc/sanzen-relay/chiave-gruppo
sudo cp relay/relay.esempio.json /etc/sanzen-relay/relay.json   # poi si ritocca se serve
```

L'esempio ha la voce della partita fissa del server dedicato (`fixedMatches`): o si creano i suoi due
file (sotto, «La partita fissa del server dedicato»), o si scrive `"fixedMatches": []`; se no il relay
non parte (codice 2).

La chiave si consegna alla persona per un canale privato (non una chat condivisa); ogni amico che
ospita la scrive una volta nelle opzioni del gioco. Chi entra soltanto non ne ha bisogno.

### La partita fissa del server dedicato

Il server dedicato (docs/proposte/SERVER_DEDICATO.md §6.4) non usa la chiave del gruppo: prende la sua
partita, la **partita fissa**, con una **chiave del server** propria. Numero e segreto della partita stanno
nella configurazione del relay, quindi il **codice d'invito del server non cambia** fra un riavvio e
l'altro del server o del relay. Due file, come la chiave del gruppo, creati **sul server** con comandi che
non li mostrano (mai `echo`, mai copiati a mano, mai in una chat):

```sh
openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-server > /dev/null
openssl rand -hex 8 | sudo tee /etc/sanzen-relay/segreto-server > /dev/null
sudo chown 1654:1654 /etc/sanzen-relay/chiave-server /etc/sanzen-relay/segreto-server
sudo chmod 0400 /etc/sanzen-relay/chiave-server /etc/sanzen-relay/segreto-server
```

Il numero (`matchNumber`, da 1 a 4294967295) non è segreto, perché sta nel codice d'invito, ma conviene
sceglierne uno a caso invece di tenere quello dell'esempio, per esempio con
`shuf -i 1-4294967295 -n 1`.

La copia della chiave per il server si fa da file a file (`sudo install -o sanzen-server -g sanzen-server
-m 0400 /etc/sanzen-relay/chiave-server /var/lib/sanzen-server/chiave-server`); il server la nomina in
`relayKeyFile` e mette lo stesso `matchNumber` in `relayMatch` del suo `server.json`. Il relay **non
parte** (codice 2, senza il contenuto dei file) se un file manca o non è una chiave, se c'è più di una
partita fissa, o se la chiave del server è uguale a quella del gruppo. Senza server dedicato si toglie la
voce da `fixedMatches` (`"fixedMatches": []`).

Come vive: il server la prende con `CLAIM` e la rinnova con `RENEW` ogni ora; l'affitto è di
`limits.fixedLeaseHours` (12) e si chiude solo senza rinnovo, o per 30 s senza traffico dal server come
ogni partita. Ha i suoi `maxLinks` legami (i 4 giocatori; il quinto legge «Partita al completo») e **non
conta** in `maxMatches` né in `maxMatchesPerHostAddress`: le partite da casa restano 4, e nessuna partita
aperta con `OPEN` riceve il suo numero. Un `CLAIM` mentre è già aperta la **riprende** (il server
ripartito): chiude la vecchia coi suoi legami e il gettone vecchio non vale più.

- **Revocare il codice d'invito** (finito in mani sbagliate): segreto nuovo col comando di sopra, poi
  `docker restart sanzen-relay`. Il server riprende la partita da solo e riscrive `codice-invito.txt` col
  codice nuovo, da mandare agli amici.
- **Cambiare la chiave del server** (riprese che nessuno ha fatto, sotto): chiave nuova nei due file
  (sopra), riavvio del relay e del server; la vecchia non apre più dal riavvio del relay. Se il motivo è un
  furto, anche il segreto nuovo.
- **Spegnere la partita fissa**: togliere la voce da `fixedMatches` e `docker restart sanzen-relay`: si
  chiude subito. L'interruttore (`"enabled": false`, «Fermare») spegne anche lei.

## Costruire l'immagine

Dalla radice del repository, da un tag:

```sh
git checkout <tag>
docker build -f relay/Dockerfile -t sanzen-relay:<tag> .
```

L'immagine finale è `runtime-deps` di .NET con il solo binario self-contained (linux-x64), utente
`app` (UID 1654), nessuna porta TCP. La costruzione scarica le immagini di .NET e i pacchetti: è un
gesto del devops sul server o sulla sua macchina, col permesso della persona.

## Avviare

```sh
docker network create sanzen-relay          # rete propria, non quella di BroTeam (una volta)
docker run -d --name sanzen-relay \
  --restart unless-stopped \
  --network sanzen-relay \
  --read-only --tmpfs /tmp:size=16m,noexec,nosuid \
  --cap-drop ALL --security-opt no-new-privileges:true \
  --memory 128m --cpus 0.5 --pids-limit 64 \
  --log-driver json-file --log-opt max-size=10m --log-opt max-file=5 \
  -p 27450-27451:27450-27451/udp -p 27460-27475:27460-27475/udp \
  -v /etc/sanzen-relay:/etc/sanzen-relay:ro \
  sanzen-relay:<tag>
```

Nessun volume, variabile o segreto di BroTeam; nessun accesso al suo database o al suo proxy.
All'avvio il log scrive una riga `avvio:` con versione del protocollo, porte e limiti in vigore.

Da verificare al primo rilascio (R-6): il relay deve vedere gli indirizzi veri dei client, non quello
del ponte di Docker (lo si vede dalla riga di chiusura: `client 3` con tre amici, e i legami distinti).
Se il proxy di Docker li nasconde, la via è `--network host` con le stesse porte, da concordare col
security engineer.

## Fermare: l'interruttore

- **Subito**: `docker stop sanzen-relay`. Chiude le partite in corso (riga `chiusa (arresto del
  relay)`), poi `arresto`; con `--restart unless-stopped` **resta fermo** anche dopo un riavvio del
  server, finché non si lancia `docker start sanzen-relay`.
- **Spento da configurazione**: `"enabled": false` in `/etc/sanzen-relay/relay.json`, poi
  `docker restart sanzen-relay`. Il processo resta vivo ma **non apre nessuna porta** (riga `relay
  spento dalla configurazione`). Si riaccende rimettendo `true` e riavviando.
- In più, se serve chiudere a monte: il firewall del server (o quello del fornitore) chiude le porte
  di sopra.

## Cambiare la chiave del gruppo

1. `openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-gruppo > /dev/null` (permessi come sopra).
2. `docker restart sanzen-relay` — chiude le partite in corso: farlo fuori dalle serate di gioco.
3. Consegnare la chiave nuova alla persona e agli amici che ospitano; quella vecchia non apre più.

## Leggere i log

`docker logs --since 2h sanzen-relay` (stdout, ruotato da Docker). Solo righe di servizio
(RELAY.md §5.3):

- `avvio: …` e `arresto`;
- `partita <numero> aperta (partite aperte N)`;
- `partita <numero> chiusa (<motivo>): durata h:mm:ss, client N, client->ospite B byte in P pacchetti,
  ospite->client …` — motivi: inattività, durata massima, ospite uscito, riaperta dallo stesso
  indirizzo, arresto del relay. La banda di una serata si legge da qui;
- `partita fissa <numero> aperta col CLAIM (affitto 12 h, legami 4)`, `… rinnovata (…)` una volta
  all'ora, `… ripresa con un CLAIM (riprese dall'avvio N)`, e la chiusura con `affitto scaduto` o
  `ripresa con un CLAIM`; **ogni ora** `partita fissa <numero>: aperta|chiusa, …, riprese dall'avvio N`.
  Una ripresa che il server non ha fatto (lui la scrive come «ripresa da un altro») vuol dire che la
  chiave del server è uscita: va cambiata (sopra). Con un relay lento il server può riprendere da sé la
  partita con un suo `CLAIM` ripetuto (una ripresa nel log del relay, a pochi secondi dall'apertura):
  il server lo riconosce e scrive «un CLAIM di questo server arrivato in ritardo», non «ripresa da un
  altro»;
- `rifiuti: …`, **una riga al minuto** al più, coi conteggi (JOIN col segreto sbagliato, chiavi
  sbagliate, richieste oltre il limite, pacchetti scartati per banda, mittenti sconosciuti…);
- `indirizzo a.b.c.x bloccato per 10 min: …` — l'unico punto in cui compare un indirizzo, e solo
  col prefisso /24.

Mai un IP intero, un nome, la chiave, il segreto o il gettone di una partita (un test lo controlla).

## Aggiornare e tornare indietro

Gli aggiornamenti servono solo quando cambia il relay (non a ogni build del gioco).

1. Costruire `sanzen-relay:<tag nuovo>` (sopra) e **tenere** l'immagine in uso.
2. `docker stop sanzen-relay && docker rm sanzen-relay`, poi `docker run …` col tag nuovo.
3. Controllare la riga `avvio:` nei log.
4. **Tornare indietro**: `docker stop sanzen-relay && docker rm sanzen-relay`, poi `docker run …` col
   tag precedente. La chiave del gruppo non cambia; la configurazione sì, se il tag precedente parla
   un'altra versione del protocollo (sotto): un relay rifiuta i campi che non conosce e non parte
   (codice 2), per tutti, anche per chi ospita da casa.

Se cambia la versione del protocollo del relay (`RelayWire.ProtocolVersion`), i giochi di prima
dicono «Relay da aggiornare»: il relay va aggiornato insieme alla versione del gioco che lo usa.

**Dalla versione 2 alla 3** (SNZ-295, la partita fissa): il relay nuovo e il gioco che lo parla si
rilasciano insieme; prima di avviarlo si creano i due file della partita fissa (sopra) e si aggiunge
`fixedMatches` (e, se si vuole, `limits.fixedLeaseHours`) a `/etc/sanzen-relay/relay.json`, o si scrive
`"fixedMatches": []` finché il server dedicato non c'è. La configurazione di prima, senza
`fixedMatches`, resta valida.

**Dalla versione 3 alla 2** (tornare indietro): il relay della versione 2 non conosce `fixedMatches` né
`limits.fixedLeaseHours` e **non parte** se li trova in `/etc/sanzen-relay/relay.json`, nemmeno con
`"fixedMatches": []`. Prima del `docker run` col tag precedente si **tolgono tutti e due** da relay.json
(i file `chiave-server` e `segreto-server` possono restare dove sono: il relay 2 non li legge). Si torna
indietro **insieme al gioco**: il gioco della versione 3 col relay 2 legge «Relay da aggiornare», e il
server dedicato resta senza partita (scrive «rifiutata: relay da aggiornare») finché il relay non torna
alla 3.

## Codici d'uscita

0 arresto normale (anche dopo `docker stop`); 2 configurazione o chiave non valide (la riga dice
perché, mai il contenuto della chiave); 3 porte che non si aprono (occupate).

## Il protocollo in breve

Ogni messaggio comincia con `S`, `N`, il tipo, la versione del protocollo del relay (per ENet un
peerID 846, che nessun ospite ha: un socket ENet li scarta). Le richieste sono **di 64 byte**, le
risposte più corte; a un pacchetto non valido il relay non risponde. Le forme sono nei tipi di
`core/Sanzen.Core/Net/Relay/`.

1. **Ospita**: l'ospite manda dal canale di controllo `OPEN` (nonce, istante, HMAC-SHA256 della chiave
   del gruppo); il relay risponde `numero di partita`, `segreto di partita` (vanno nel codice
   d'invito) e `gettone dell'ospite` (resta all'ospite), o un rifiuto (`BadKey`, `ClockSkew`, `Full`,
   `VersionMismatch`).
2. **Unisciti**: il client crea il peer ENet verso la porta client e manda dal socket ENet `JOIN`
   (numero, segreto). Il relay gli dà una porta di legame e tiene l'ultimo datagramma che il client
   manda prima del `BIND` (la connessione ENet).
3. L'ospite manda `POLL` (numero, gettone) e riceve le porte in attesa; per ognuna manda dal socket
   ENet un `BIND` (numero, segreto, gettone, porta) a `relay:porta`. Il relay consegna subito il
   datagramma tenuto e da lì inoltra nei due versi. Un `JOIN` ripetuto non si inoltra.
4. **Chiudere**: `CLOSE` (numero, gettone), o 30 s senza traffico dall'ospite (`POLL` compresi).
5. `PROBE` dice la versione del relay a chiunque, per «Relay da aggiornare».
6. **Liberare un legame** (versione 2, SNZ-74): quando il client legato su una porta non c'è più
   (uscito, caduto, rifiutato dall'ospite, o mai arrivato entro 3 s dal `BIND`), l'ospite manda
   `RELEASE` (numero, gettone, porta) e il relay libera subito quel legame, invece di tenerlo fino ai
   30 s d'inattività; risponde `RELEASED` (numero, porta). Senza il gettone giusto non si stacca
   nessuno (e conta come credenziale sbagliata); un legame ancora in attesa del `BIND` o di un'altra
   partita non si tocca.
7. **Partita al completo** (versione 2): il `JOIN` non ha risposta, e un socket ENet non legge i
   messaggi del relay. Il relay ricorda per 10 s gli indirizzi a cui ha rifiutato un `JOIN` perché la
   partita aveva tutti i legami; il client che un secondo dopo il `JOIN` non è ancora collegato manda,
   una volta, `ASK` (numero, segreto) dal socket del `PROBE`, e il relay risponde col rifiuto
   `MatchFull` solo se partita, segreto e indirizzo tornano; altrimenti tace (nessun oracolo sul
   segreto, e un `ASK` sbagliato non blocca l'indirizzo). Il gioco dice «Partita al completo, riprova
   tra poco».

8. **La partita fissa** (versione 3, SNZ-295): il server dedicato manda `CLAIM` (numero, nonce di 64
   bit, istante, HMAC-SHA256 della chiave del server su tipo, numero, gettone a zero, nonce e istante) e
   riceve `CLAIMED` (numero, segreto, gettone nuovo, affitto in secondi). Ogni ora `RENEW` (numero,
   gettone, nonce, istante, HMAC) e `RENEWED` (numero, affitto). L'HMAC si controlla prima di tutto, e
   copre il tipo: una firma di `CLAIM` non vale per `RENEW` né per `OPEN`. A un `CLAIM` o `RENEW` con un
   numero che non è una partita fissa, o con l'HMAC sbagliato, il relay **non risponde** e lo conta fra
   le credenziali sbagliate; a un nonce già visto non risponde; fuori dallo scarto risponde `ClockSkew`.
   Dopo una ripresa, `POLL`, `RENEW`, `RELEASE` e `CLOSE` col gettone vecchio ricevono `TakenOver` (non
   contano come credenziali sbagliate): il server scrive «ripresa da un altro» e richiede la partita dopo
   5 s. `POLL`, `BIND`, `RELEASE`, `CLOSE`, `JOIN` e `ASK` sono quelli di sempre.

Rispetto alla forma di RELAY.md §3.1, il `BIND` porta anche il **gettone dell'ospite** (chi ha solo il
codice d'invito non può legarsi al posto dell'ospite) e il primo datagramma prima del `BIND` non si
scarta più ma si consegna al `BIND` (indicazione della prova R-1).

## Provare in locale

- `strumenti/test-relay` (PowerShell o Git Bash): tutti i test del relay; le prove coi socket veri
  ascoltano solo su `127.0.0.1`, porte 49950-49984.
- Il relay vero come processo, per le prove col gioco (R-3): una configurazione con
  `"listenAddress": "127.0.0.1"`, porte di prova (mai 27450) e una chiave di prova generata al volo
  in un file sotto `build/`, poi
  `dotnet run --project relay/Sanzen.Relay --no-restore -- --config <file>`; si ferma con Ctrl+C o
  chiudendo il processo per PID.
