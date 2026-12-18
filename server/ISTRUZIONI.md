# Sanzen: il server dedicato

Questa cartella è il **server di Sanzen per Linux**, versione **@VERSIONE@**: la partita del gruppo resta
sempre accesa sul server, e ognuno entra quando vuole col **codice d'invito**, anche se nessun altro
gioca. Si entra sempre dal **relay**: sul server non si apre nessuna porta.

Le istruzioni sono scritte per chi non fa questo di mestiere. Ogni passo dice che cosa scrivere nel
terminale del server e **che cosa devi vedere** dopo. Se vedi altro, fermati lì: non andare avanti a
tentativi.

Tre regole che valgono sempre:

- **Chiave, segreto e codice d'invito non si mostrano a nessuno.** I comandi qui sotto li creano e li
  copiano da un file all'altro senza farli vedere. Non li scrivi a mano, non li incolli in una chat,
  né con una persona né con un agente o un programma. Solo il codice d'invito va agli amici (passo 11).
- **Nessuno, oltre a te, entra nel server**: né un agente né un programma. I comandi li scrivi tu.
- **Il gioco non si avvia mai come root** né con `sudo`: lo avvia il servizio di sistema, con un utente
  suo che non può fare altro.

## Che cosa c'è nel pacchetto

| File | Che cos'è |
|---|---|
| `Sanzen.x86_64`, `Sanzen.pck`, `data_Sanzen_linuxbsd_x86_64/` | Il gioco, lo stesso dei giocatori, con il suo .NET: sul server non si installa niente |
| `avvia-server.sh` | Avvia il gioco in modalità server (lo usa il servizio di sistema) |
| `togli-amico.sh` | Toglie un amico dalla partita (in fondo, «Togliere un amico dalla partita») |
| `aggiorna-server.sh` | Aggiorna il server a questa versione, e se non va torna da solo a quella di prima («Aggiornare») |
| `torna-indietro.sh` | Torna alla versione di prima con la sua copia della partita («Tornare indietro») |
| `sanzen-server.service` | Il servizio di sistema: fa partire il server all'accensione e lo fa ripartire se cade |
| `server.esempio.json` | Il modello delle impostazioni del server |
| `ISTRUZIONI.md` | Queste istruzioni |
| `SHA256SUMS` | Le impronte dei file, per controllare che il pacchetto sia arrivato intero |

## Prima di cominciare

Ti servono:

- il server Linux (x86_64, con `systemd`) e un utente tuo che può usare `sudo`;
- il **relay della versione 3** già in funzione, quello che conosce la partita fissa del server
  (`relay/README.md` nel repository, «Aggiornare e tornare indietro», «Dalla versione 2 alla 3»). Il
  relay e il server vanno sempre aggiornati insieme (in fondo, «Aggiornare relay e server insieme»);
- il pacchetto `Sanzen-server-@VERSIONE@.tar.gz`, copiato sul server nella tua cartella, come copi di
  solito un file sul server.

I comandi coi file del relay (`/etc/sanzen-relay/`) valgono se il relay sta **sulla stessa macchina** del
server. Se sta su un'altra, guarda il riquadro del passo 5.

## 1. Controllare il pacchetto

Nella cartella dove hai copiato il pacchetto:

```sh
tar -xzf Sanzen-server-@VERSIONE@.tar.gz
cd Sanzen-server-@VERSIONE@
sha256sum -c SHA256SUMS
```

**Che cosa devi vedere**: una riga per file, e tutte finiscono con `OK`. Se una dice `FAILED` o
`No such file`, **fermati**: il pacchetto non è arrivato intero o è stato cambiato. Ricopialo, e non
installarlo finché tutte le righe non dicono `OK`.

## 2. L'utente del servizio

Un utente di sistema solo per il server: niente shell, niente casa, niente gruppi in più.

```sh
sudo useradd --system --home-dir /var/lib/sanzen-server --no-create-home --shell /usr/sbin/nologin sanzen-server
id sanzen-server
```

**Che cosa devi vedere**: `id` dice un solo gruppo, `sanzen-server`. Non aggiungerlo mai ad altri gruppi
(in particolare `docker`, `sudo`, `adm`, `systemd-journal`): `docker` vale quanto root.

## 3. Il programma in /opt

Il programma è di root: l'utente del servizio lo esegue ma non lo può cambiare. Ogni versione ha la sua
cartella, e `attuale` indica quella in uso. Dalla cartella `Sanzen-server-@VERSIONE@` del passo 1:

```sh
sudo install -d -o root -g root -m 0755 /opt/sanzen-server
sudo cp -r . /opt/sanzen-server/@VERSIONE@
sudo chown -R root:root /opt/sanzen-server/@VERSIONE@
sudo chmod -R u=rwX,go=rX /opt/sanzen-server/@VERSIONE@
sudo chmod 0755 /opt/sanzen-server/@VERSIONE@/Sanzen.x86_64 /opt/sanzen-server/@VERSIONE@/avvia-server.sh /opt/sanzen-server/@VERSIONE@/togli-amico.sh /opt/sanzen-server/@VERSIONE@/aggiorna-server.sh /opt/sanzen-server/@VERSIONE@/torna-indietro.sh
sudo ln -sfn /opt/sanzen-server/@VERSIONE@ /opt/sanzen-server/attuale
ls -l /opt/sanzen-server
```

**Che cosa devi vedere**: la cartella `@VERSIONE@` di `root` e la riga
`attuale -> /opt/sanzen-server/@VERSIONE@`.

## 4. La cartella dei dati

La partita, le copie di riserva, le impostazioni, la chiave e il codice d'invito stanno in
`/var/lib/sanzen-server`, che può leggere solo l'utente del servizio:

```sh
sudo install -d -o sanzen-server -g sanzen-server -m 0700 /var/lib/sanzen-server
sudo ls -ld /var/lib/sanzen-server
```

**Che cosa devi vedere**: `drwx------ ... sanzen-server sanzen-server ... /var/lib/sanzen-server`.

## 5. La chiave del server e la partita fissa sul relay

Il server prende sul relay la sua **partita fissa** con una **chiave del server**; chi entra presenta il
**segreto della partita**, che sta dentro il codice d'invito. Chiave e segreto si creano qui, sul server,
con comandi che li scrivono direttamente nei file **senza mostrarli**. Non mostrare questi valori a
nessuno, e non aprire i file per guardarli.

```sh
openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-server > /dev/null
openssl rand -hex 8 | sudo tee /etc/sanzen-relay/segreto-server > /dev/null
sudo chown 1654:1654 /etc/sanzen-relay/chiave-server /etc/sanzen-relay/segreto-server
sudo chmod 0400 /etc/sanzen-relay/chiave-server /etc/sanzen-relay/segreto-server
```

Poi il **numero della partita fissa**: non è segreto (sta nel codice d'invito), ma sceglilo a caso.
Scrivilo da qualche parte, serve due volte:

```sh
shuf -i 1-4294967295 -n 1
```

Apri la configurazione del relay con `sudo nano /etc/sanzen-relay/relay.json` e controlla la voce
`fixedMatches`: `matchNumber` è il numero di sopra, `secretFile` è `/etc/sanzen-relay/segreto-server`,
`serverKeyFile` è `/etc/sanzen-relay/chiave-server`, `maxLinks` è 4 (come in `relay/relay.esempio.json`).
Salva (Ctrl+O, Invio, Ctrl+X) e riavvia il relay, fuori dalle serate di gioco:

```sh
sudo docker restart sanzen-relay
sudo docker logs --since 5m sanzen-relay
```

**Che cosa devi vedere**: nel registro del relay la riga `avvio:` e nessun errore. Se il relay non parte
(codice 2), ricontrolla i due file e `relay.json` (`relay/README.md`, «La partita fissa del server
dedicato»).

Infine la copia della chiave per il server, da file a file:

```sh
sudo install -o sanzen-server -g sanzen-server -m 0400 /etc/sanzen-relay/chiave-server /var/lib/sanzen-server/chiave-server
sudo ls -l /var/lib/sanzen-server/chiave-server
```

**Che cosa devi vedere**: `-r-------- ... sanzen-server sanzen-server ... chiave-server`. Il server non
parte se la chiave è leggibile da altri.

> **Se il relay sta su un'altra macchina.** I due file del relay li crei sulla macchina del relay, coi
> comandi di sopra. La chiave arriva al server con una copia cifrata, e il file di passaggio si cancella
> subito. Sulla macchina del relay:
>
> ```sh
> sudo install -o "$(id -un)" -m 0400 /etc/sanzen-relay/chiave-server ~/chiave-server.passaggio
> scp ~/chiave-server.passaggio <il tuo utente>@<il server di gioco>:
> rm -f ~/chiave-server.passaggio
> ```
>
> Poi sul server di gioco:
>
> ```sh
> sudo install -o sanzen-server -g sanzen-server -m 0400 ~/chiave-server.passaggio /var/lib/sanzen-server/chiave-server
> rm -f ~/chiave-server.passaggio
> ```

## 6. Le impostazioni del server

```sh
sudo install -o sanzen-server -g sanzen-server -m 0600 /opt/sanzen-server/attuale/server.esempio.json /var/lib/sanzen-server/server.json
sudo nano /var/lib/sanzen-server/server.json
```

Cambia solo due righe:

- `"relayMatch": 0` → al posto di `0` il numero della partita fissa del passo 5;
- `"relayAddress": "IPv4 del relay"` → fra le virgolette l'**indirizzo IPv4 pubblico del relay**, quello
  che usano gli amici da casa (va dentro il codice d'invito). Se il relay sta su questa macchina, è
  l'indirizzo IPv4 fisso del server.

Lascia `"campaign": "nuova"`: al primo avvio il server crea una partita nuova e scrive qui il suo numero.
`"acceptNewMembers": true` vuol dire **iscrizioni aperte**: chi ha il codice può creare un personaggio.
Le chiudi al passo 13. `campaignName` è il nome della partita, se ne vuoi un altro. Il resto non si tocca.
Salva (Ctrl+O, Invio, Ctrl+X).

**Che cosa devi vedere**: niente; se un valore è sbagliato, al passo 9 il registro dice quale.

## 7. L'orologio

Il relay rifiuta il server se il suo orologio sbaglia di più di un minuto.

```sh
timedatectl
```

**Che cosa devi vedere**: `System clock synchronized: yes`. Se dice `no`, sistema prima la
sincronizzazione dell'ora (per esempio `sudo timedatectl set-ntp true`, poi ricontrolla).

## 8. Il servizio di sistema

```sh
sudo install -o root -g root -m 0644 /opt/sanzen-server/attuale/sanzen-server.service /etc/systemd/system/sanzen-server.service
```

Il servizio non lascia al server **nessun indirizzo di rete**, nemmeno quelli di questa macchina: qui ci
sono anche i servizi di BroTeam, e il gioco non deve poterli raggiungere. Gli permetti solo il relay.

Prima guarda gli indirizzi da permettere:

- l'**IPv4 del relay**, lo stesso che hai scritto in `relayAddress` al passo 6;
- se il relay sta **su questa macchina, in Docker**, anche la rete del suo contenitore: il sistema
  manda lì i pacchetti diretti al relay. La leggi con

  ```sh
  sudo docker network inspect sanzen-relay --format '{{range .IPAM.Config}}{{.Subnet}} {{end}}'
  ```

  che scrive una rete come `<a.b.c.d>/16`.

Poi apri le aggiunte del servizio:

```sh
sudo systemctl edit sanzen-server
```

e, nello spazio indicato, scrivi (al posto di `<IPv4 del relay>` e `<rete del contenitore del relay>` i
valori di sopra; se il relay sta su un'altra macchina, la seconda non c'è):

```ini
[Service]
IPAddressAllow=<IPv4 del relay> <rete del contenitore del relay>
```

Mai `localhost`, `127.0.0.1` o `any` in quella riga: aprirebbero al gioco i servizi di questa macchina.

Se BroTeam sta su questa macchina, nello stesso spazio chiudi al server anche le cartelle di BroTeam che
non stanno dentro Docker (dati, configurazione, segreti, copie), una riga per cartella (al posto di
`<cartella di BroTeam>` il percorso vero):

```ini
InaccessiblePaths=-<cartella di BroTeam>
```

Salva ed esci. Poi:

```sh
sudo systemctl daemon-reload
sudo systemctl start sanzen-server
sudo systemctl status sanzen-server --no-pager
```

**Che cosa devi vedere**: `Active: active (running)`.

## 9. Il registro del server

```sh
sudo journalctl -u sanzen-server -n 40 --no-pager
```

**Che cosa devi vedere**, nel giro di un minuto, righe che cominciano con `[Sanzen]`, fra cui:

- `partita nuova … creata, senza personaggi, e scritta in /var/lib/sanzen-server/server.json`;
- `partita … aperta senza personaggio proprio, porta locale 27480 (UDP) …`;
- `partita fissa aperta sul relay`, e una riga che finisce con `aperta sul relay: codice d'invito solo dal
  relay`;
- `codice d'invito (formato 2, solo dal relay) in /var/lib/sanzen-server/codice-invito.txt`;
- `Iscrizioni aperte: chiudile in server.json … quando tutti sono entrati`;
- `mondo fermo: nessun giocatore`.

Se invece c'è `avvio fermato:`, la riga dice perché (un valore di `server.json`, la chiave, i suoi
permessi): sistema quello e riavvia con `sudo systemctl restart sanzen-server`. Le altre righe della
partita fissa dicono da sole che cosa non va: `rifiutata` per la chiave o il numero (passi 5 e 6), per
l'orologio (passo 7) o per un relay da aggiornare (non della versione 3); `persa: il relay non risponde`
se il relay non risponde a `relayAddress` o se `IPAddressAllow` del passo 8 non lo comprende (ricontrolla
gli indirizzi, poi `sudo systemctl edit sanzen-server` e `sudo systemctl restart sanzen-server`). Il
server riprova da solo: se hai sistemato il relay o
l'orologio non serve riavviarlo; se hai cambiato `server.json` o la chiave del server, sì.

Il registro non contiene mai la chiave, il segreto o il codice d'invito. Prima di incollarlo a qualcuno,
però, **controlla lo stesso che non ci sia il codice** (comincia con `SNZ-`).

## 10. Nessuna porta aperta

Il server non apre porte verso internet: manda lui i pacchetti al relay e riceve solo le sue risposte.
Controlla, **senza cambiare niente**:

```sh
sudo ss -ulpn
sudo ufw status verbose
```

**Che cosa devi vedere**: in `ss`, la porta `27480` del programma `Sanzen.x86_64` (è quella da cui parla
col relay). Nel firewall: `Default: deny (incoming)` e **nessuna regola** per `27480`. Se il server non usa
`ufw`, controlla nel firewall che usa (o in quello del fornitore) che l'ingresso non richiesto sia
scartato e che `27480` non sia aperta. Non aprire niente per il gioco.

## 11. Il codice d'invito

```sh
sudo cat /var/lib/sanzen-server/codice-invito.txt
```

**Che cosa devi vedere**: una riga che comincia con `SNZ-`. È il codice per entrare, ed è **sempre lo
stesso**, anche dopo un riavvio del server o del relay, finché non cambi il segreto (sotto, «Cambiare il
codice d'invito»).

Mandalo a ogni amico **in privato**, uno per uno: non in un gruppo, non in un posto pubblico, non a un
agente. Chi ha il codice può arrivare all'ingresso del server finché il segreto non cambia.

## 12. Entrare dal tuo PC

Sul tuo PC, nel gioco della **stessa versione** del server: **Unisciti**, **Incolla** (o incolla il codice
nel campo), **Unisciti**. Poi crei il personaggio: sul server la partita è nuova, quindi tutti, anche chi
ospita da casa, creano un personaggio nuovo. Le partite che avete sui PC restano lì, e si possono
continuare come prima.

**Che cosa devi vedere**: nel gioco, la partita col tuo personaggio nuovo. Nel registro del server (passo
9), una riga `il membro … ha creato il personaggio … (<il nome>, …)` e `il mondo riparte: 1 giocatori`.
Quando esci, `è uscito l'ultimo giocatore: partita salvata` e `mondo fermo`: senza nessuno dentro il tempo
del gioco si ferma.

Se il gioco dice «Questa partita non accoglie nuovi giocatori», le iscrizioni sono chiuse (passo 13). Se
dice «Relay da aggiornare» o «Versione diversa», il gioco, il server e il relay non sono della stessa
versione.

## 13. Chiudere le iscrizioni

Le iscrizioni aperte sono il momento delicato: chiunque abbia il codice può creare un personaggio.
**Chiudile la sera stessa**, appena tutti hanno creato il loro:

```sh
sudo nano /var/lib/sanzen-server/server.json
```

`"acceptNewMembers": true` → `"acceptNewMembers": false`. Salva, poi:

```sh
sudo systemctl restart sanzen-server
sudo journalctl -u sanzen-server -n 20 --no-pager
```

**Che cosa devi vedere**: `iscrizioni chiuse: entra solo chi è già membro della partita`. Chi è già membro
entra come prima; un amico nuovo legge «Questa partita non accoglie nuovi giocatori». Per farne entrare
uno nuovo, riapri le iscrizioni allo stesso modo (`true`) e richiudile dopo.

## 14. Partire all'accensione

```sh
sudo systemctl enable sanzen-server
systemctl is-enabled sanzen-server
```

**Che cosa devi vedere**: `enabled`. Da qui il server parte da solo all'accensione della macchina, e se
cade riparte dopo 10 secondi (al più 5 volte in 10 minuti: poi resta fermo e lo dice il registro).

## 15. Il controllo di sicurezza del servizio

```sh
systemd-analyze security sanzen-server
```

**Che cosa devi vedere**: una tabella e, in fondo, la riga `Overall exposure level for
sanzen-server.service: …`. Manda solo quell'ultima riga a chi coordina il gioco: è il controllo finale
del security engineer.

---

## Ogni giorno

### Fermare, avviare, riavviare

```sh
sudo systemctl stop sanzen-server
sudo systemctl start sanzen-server
sudo systemctl restart sanzen-server
```

Fermarlo è sicuro anche con qualcuno dentro: il server dice ai giocatori che si ferma (leggono «Il server
si è fermato»), salva coi personaggi dove sono e poi esce. Nel registro: `spegnimento (segnale …)` e
`spento: partita salvata (revisione …)`. Se il server non si ferma entro 90 secondi, il sistema lo chiude.

### Leggere il registro

```sh
sudo journalctl -u sanzen-server --since today --no-pager
sudo journalctl -u sanzen-server -f
```

(Il secondo segue le righe nuove; si esce con Ctrl+C, e il server continua.) Una riga per avvio,
ingresso, uscita, salvataggio e partita sul relay; ogni 5 minuti, con qualcuno dentro,
`salvataggio a intervalli: … copia di riserva riserva/…`. Prima di incollare il registro a qualcuno,
**controlla che non ci sia il codice d'invito** (`SNZ-`).

Una riga `ripresa da un altro` vuol dire che qualcun altro ha preso la partita fissa con la chiave del
server: la chiave è uscita, va cambiata (sotto) insieme al segreto.

### Dove stanno le cose

Tutto in `/var/lib/sanzen-server` (per guardarci serve `sudo`):

| Che cosa | Dove |
|---|---|
| La partita | `campaigns/<numero della partita>/campaign.json` |
| Le copie di riserva | `riserva/campaign-<anno><mese><giorno>-<ore><minuti><secondi>.json`: le ultime 48 (4 ore di gioco, una ogni 5 minuti) più una al giorno per 7 giorni |
| Le impostazioni | `server.json` |
| La chiave del server | `chiave-server` (non aprirla) |
| Il codice d'invito | `codice-invito.txt` |
| Il registro di Godot | `godot/` (una copia del registro; quello da leggere è `journalctl`) |

In più, ogni giocatore che entra riceve una copia della partita sul suo PC: se il server si rompe, la
partita non è persa.

Le **copie tue**, fuori dal server, le fai quando vuoi, anche col server acceso. Contengono i nomi e gli
identificativi di tutti i giocatori: tienile dove tieni le cose di casa, non in una cartella condivisa.

Dopo la prima settimana controlla lo spazio libero:

```sh
df -h /var/lib
```

### Rimettere una copia di riserva

Per tornare a com'era la partita a un'ora precisa. Solo una copia della cartella `riserva` del server o
una copia fatta da te: mai una partita ricevuta da altri senza sapere da dove viene.

```sh
sudo systemctl stop sanzen-server
sudo ls /var/lib/sanzen-server/riserva
sudo ls /var/lib/sanzen-server/campaigns
```

Scegli la copia (il nome dice data e ora) e il numero della partita, poi, al posto di `<copia>` e
`<numero della partita>`:

```sh
sudo install -o sanzen-server -g sanzen-server -m 0600 /var/lib/sanzen-server/riserva/<copia> /var/lib/sanzen-server/campaigns/<numero della partita>/campaign.json
sudo systemctl start sanzen-server
sudo journalctl -u sanzen-server -n 20 --no-pager
```

**Che cosa devi vedere**: `partita … ripresa (revisione …, … membri)`. Usa `install` e non `cp`: una copia
fatta da root con `cp` lascia un file che il server non può riscrivere.

---

## Aggiornare

Una versione nuova del gioco vuol dire una versione nuova del server: chi gioca e il server devono avere
la stessa. L'ordine è sempre: **prima il relay** (solo se cambia, «Aggiornare relay e server insieme»),
**poi il server**, **poi i giocatori**.

### Con lo script (il modo di sempre)

Il pacchetto nuovo porta `aggiorna-server.sh`, che fa da solo i passi «A mano» qui sotto: controlla le
impronte del pacchetto, ferma il server, fa la copia datata della partita, mette la versione nuova accanto
alla vecchia, sposta `attuale`, rimette il servizio se è cambiato, avvia il server e aspetta nel registro
`partita fissa aperta sul relay`. Poi tiene le **3** copie della partita più recenti e toglie le altre. Non
scarica niente, non parla col relay e non tocca chiave, segreto e codice d'invito.

1. Copia il pacchetto nuovo sul server ed estrailo in una cartella tua, come al passo 1:

   ```sh
   tar -xzf Sanzen-server-@VERSIONE@.tar.gz
   cd Sanzen-server-@VERSIONE@
   ```

2. Lancia l'aggiornamento:

   ```sh
   sudo ./aggiorna-server.sh
   ```

   **Che cosa devi vedere**, in un paio di minuti: `Copia della partita: /var/backups/sanzen-server/…`,
   `Installata in /opt/sanzen-server/@VERSIONE@ …`, `attuale -> …`, poi
   `Fatto: il server va con @VERSIONE@ ed è aperto sul relay. Il codice d'invito non cambia.`

   Se il server con la versione nuova non scrive `partita fissa aperta sul relay` entro **120 secondi**, o
   un passo non riesce, lo script **torna da solo alla versione di prima**, con la sua copia della partita,
   e lo dice: `AGGIORNAMENTO FALLITO: …` (il motivo), poi `TORNATO INDIETRO: il server va di nuovo con …`.
   La partita che la versione nuova aveva già aperto resta da parte in
   `/var/lib/sanzen-server/campaigns-scartata-<data>`. Leggi il registro (passo 9) e avvisa chi coordina
   il gioco; quella cartella si toglie (`sudo rm -r` sul suo nome) quando chi coordina dice che non serve.
   Se dice `le impronte non tornano` o un altro errore prima di `Fermo il server...`, non ha cambiato
   niente: ricopia il pacchetto. Se dice `NON sono riuscito a tornare indietro da solo`, segui «Tornare
   indietro», «A mano», con la versione e la copia che lo script ha scritto.

   Se il relay risponde lento e ti serve più tempo: `sudo ./aggiorna-server.sh --attesa 300` (secondi, da
   1 a 900).

3. Gli amici aggiornano il gioco sul loro PC.

### A mano (di riserva)

Se lo script non si può usare, gli stessi passi uno per uno.

1. Controlla il pacchetto nuovo come al passo 1, poi ferma il server:

   ```sh
   sudo systemctl stop sanzen-server
   ```

2. Una **copia datata di tutta la partita**, fuori dalle copie di riserva: una versione nuova può portare
   la partita avanti, e la versione vecchia poi non la legge più.

   ```sh
   sudo install -d -o root -g root -m 0700 /var/backups/sanzen-server
   sudo tar -czf "/var/backups/sanzen-server/campaigns-$(date +%Y%m%d-%H%M).tar.gz" -C /var/lib/sanzen-server campaigns
   sudo ls -l /var/backups/sanzen-server
   ```

3. La versione nuova **accanto** alla vecchia: i comandi del passo 3, con la cartella e la versione del
   pacchetto nuovo (la vecchia resta in `/opt/sanzen-server`, per tornare indietro). Il comando `ln`
   sposta `attuale` sulla versione nuova.

4. Il servizio, se è cambiato, di nuovo dal pacchetto, poi l'avvio:

   ```sh
   sudo install -o root -g root -m 0644 /opt/sanzen-server/attuale/sanzen-server.service /etc/systemd/system/sanzen-server.service
   sudo systemctl daemon-reload
   sudo systemctl start sanzen-server
   sudo journalctl -u sanzen-server -n 40 --no-pager
   ```

   **Che cosa devi vedere**: le righe del passo 9 (senza «partita nuova»: la partita è ripresa). Il codice
   d'invito non cambia. Le aggiunte del passo 8 (`IPAddressAllow`, le cartelle di BroTeam) restano: stanno
   in un file loro, che l'aggiornamento non tocca.

5. Gli amici aggiornano il gioco sul loro PC.

6. Dopo una serata giocata bene con la versione nuova, togli le copie vecchie: ne tieni **3**, le più
   recenti. Contengono i nomi e gli identificativi di tutti, e non devono crescere senza fine.

   ```sh
   sudo sh -c 'ls -1t /var/backups/sanzen-server/campaigns-*.tar.gz | tail -n +4 | xargs -r rm -f --'
   sudo ls -l /var/backups/sanzen-server
   ```

   **Che cosa devi vedere**: al più 3 file `campaigns-….tar.gz`.

### Tornare indietro

Se la versione nuova non va: il collegamento alla versione di prima **e** la copia della partita fatta prima
dell'aggiornamento (la partita che la versione nuova ha già aperto non torna indietro da sola).

**Con lo script**, subito dopo un aggiornamento riuscito di `aggiorna-server.sh`, che si ricorda versione e
copia:

```sh
sudo /opt/sanzen-server/attuale/torna-indietro.sh
```

Per tornare a un'altra versione, o con un'altra copia, dai i loro nomi (`ls /opt/sanzen-server` e
`sudo ls /var/backups/sanzen-server`), al posto di `<versione di prima>` e `<copia>`:

```sh
sudo /opt/sanzen-server/attuale/torna-indietro.sh <versione di prima> <copia>
```

**Che cosa devi vedere**: `Fatto: il server è tornato a … con la partita della copia …, ed è aperto sul
relay.` Lo script ferma il server, sposta `attuale`, rimette il servizio di quella versione se è diverso,
mette la partita di adesso da parte in `/var/lib/sanzen-server/campaigns-scartata-<data>`, rimette la copia e
aspetta nel registro `partita fissa aperta sul relay` (anche qui `--attesa <secondi>`). Se dice `non trovo
l'ultimo aggiornamento`, dai tu versione e copia.

**A mano** (di riserva), al posto di `<versione di prima>` e `<copia>` i nomi veri:

```sh
sudo systemctl stop sanzen-server
sudo ln -sfn /opt/sanzen-server/<versione di prima> /opt/sanzen-server/attuale
sudo install -o root -g root -m 0644 /opt/sanzen-server/attuale/sanzen-server.service /etc/systemd/system/sanzen-server.service
sudo systemctl daemon-reload
sudo mv /var/lib/sanzen-server/campaigns "/var/lib/sanzen-server/campaigns-scartata-$(date +%Y%m%d-%H%M)"
sudo tar -xzf /var/backups/sanzen-server/<copia> -C /var/lib/sanzen-server
sudo systemctl start sanzen-server
```

Se il relay era stato aggiornato insieme, torna indietro anche lui (sotto), e gli amici rimettono il gioco
di prima.

### Aggiornare relay e server insieme

Quando cambia la versione del relay (lo dice la nota della versione), relay, server e giochi si
aggiornano **la stessa sera**, in quest'ordine:

1. ferma il server (`sudo systemctl stop sanzen-server`) e fai la copia del punto 2 di «Aggiornare», «A mano»;
2. aggiorna il relay coi passi di `relay/README.md` nel repository, «Costruire l'immagine» e «Aggiornare
   e tornare indietro» (e il paragrafo del passaggio fra le due versioni, se c'è), e controlla la riga
   `avvio:` del suo registro;
3. aggiorna il server (`sudo ./aggiorna-server.sh` di «Aggiornare», o i punti 3 e 4 «A mano»): nel registro
   deve tornare `partita fissa aperta sul relay`;
4. gli amici aggiornano il gioco.

Finché uno dei tre è indietro, il gioco o il server leggono «Relay da aggiornare». Per tornare indietro, al
contrario: il relay alla versione di prima coi passi di `relay/README.md` («Dalla versione 3 alla 2», se è
quel passaggio: prima si tolgono `fixedMatches` e `limits.fixedLeaseHours` da `relay.json`, e allora il
server resta senza partita finché non si torna alla 3), poi il server («Tornare indietro»).

### Il sistema operativo e il .NET

Gli aggiornamenti del sistema operativo li fai tu, a mano, come per il resto della macchina. Dopo un
riavvio della macchina il server riparte da solo (passo 14).

Il .NET e il motore del gioco stanno **dentro il pacchetto**: le loro correzioni di sicurezza arrivano
solo con un pacchetto nuovo, che prepara chi coordina il gioco.

---

## Togliere un amico dalla partita

Se un amico chiede di uscire dalla partita, o non deve più entrare, si tolgono il suo personaggio, il suo
posto fra i membri, i corpi che ha lasciato dove è morto (con gli oggetti che portava) e i suoi lavori a
mano aperti. Lo fa lo script `togli-amico.sh` del pacchetto, a server fermo, dal nome del personaggio
(maiuscole comprese). Prima fa da sé una copia datata della partita in `/var/backups/sanzen-server`; se
il nome non c'è, o c'è due volte, non cambia niente. Serve `python3`, che sul server c'è quasi sempre
(`python3 --version` deve rispondere).

Ferma il server:

```sh
sudo systemctl stop sanzen-server
```

Togli il personaggio (al posto di `<nome del personaggio>` il nome che ha nel gioco):

```sh
sudo /opt/sanzen-server/attuale/togli-amico.sh "<nome del personaggio>"
```

**Che cosa devi vedere**: `Copia della partita: /var/backups/sanzen-server/campaigns-….tar.gz`, poi
`Tolto il personaggio … (… corpi): nella partita restano … personaggi e … membri` e `Fatto.`. Se dice
`Nessun personaggio col nome …`, non è cambiato niente: ricontrolla il nome e rilancia.

Riavvia il server e guarda il registro:

```sh
sudo systemctl start sanzen-server
sudo journalctl -u sanzen-server -n 20 --no-pager
```

**Che cosa devi vedere**: `partita … ripresa (revisione …, … membri)`, con un membro in meno. Se invece
dice che la partita non si legge, rimetti la copia appena fatta come in «Tornare indietro» (senza cambiare
`attuale`) e avvisa chi coordina.

Se le iscrizioni sono chiuse (passo 13), l'amico tolto non rientra più; se sono aperte, rientra come
giocatore nuovo, con un personaggio nuovo. Finché il segreto non cambia ha ancora il codice d'invito: se
non deve più nemmeno arrivare all'ingresso, cambia anche il codice (sotto) e mandalo solo agli altri.

Il suo personaggio resta nelle **copie di riserva** del server finché le copie nuove non le sostituiscono
(le 48 recenti dopo circa 4 ore di gioco, quelle di ogni giorno dopo 7 giorni), nelle copie di
`/var/backups/sanzen-server` finché non le togli (`aggiorna-server.sh` ne tiene 3; a mano, punto 6 di
«Aggiornare»), e nelle copie della partita sui
PC degli amici che hanno giocato. Se ha chiesto di sparire del tutto, togli anche quelle del server, ma
solo **dopo** aver visto nel registro che la partita si apre. A server fermo:

```sh
sudo systemctl stop sanzen-server
sudo find /var/lib/sanzen-server/riserva -name 'campaign-*.json' -delete
sudo find /var/backups/sanzen-server -name 'campaigns-*.tar.gz' -delete
sudo systemctl start sanzen-server
```

## Cambiare il codice d'invito

Se il codice è finito in mani sbagliate, si cambia il segreto della partita. Gli amici dovranno ricevere
il codice nuovo.

```sh
openssl rand -hex 8 | sudo tee /etc/sanzen-relay/segreto-server > /dev/null
sudo chown 1654:1654 /etc/sanzen-relay/segreto-server
sudo chmod 0400 /etc/sanzen-relay/segreto-server
sudo docker restart sanzen-relay
```

Il server non va toccato: entro un minuto riprende la partita da solo e riscrive il codice. Leggilo come
al passo 11 (`sudo cat /var/lib/sanzen-server/codice-invito.txt`) e mandalo di nuovo a ognuno in privato.
Il codice vecchio non apre più.

## Cambiare la chiave del server

Se il registro ha detto `ripresa da un altro`, o se pensi che la chiave sia uscita: chiave nuova nei due
file, poi riavvio del relay e del server. La vecchia non vale più dal riavvio del relay.

```sh
openssl rand -hex 16 | sudo tee /etc/sanzen-relay/chiave-server > /dev/null
sudo chown 1654:1654 /etc/sanzen-relay/chiave-server
sudo chmod 0400 /etc/sanzen-relay/chiave-server
sudo install -o sanzen-server -g sanzen-server -m 0400 /etc/sanzen-relay/chiave-server /var/lib/sanzen-server/chiave-server
sudo docker restart sanzen-relay
sudo systemctl restart sanzen-server
```

Se il motivo è un furto, cambia anche il codice d'invito (sopra), e considera noti a chi l'ha presa i nomi
dei giocatori della partita.

## Spegnere tutto

- **Fermare il server finché non lo riaccendi**: `sudo systemctl disable --now sanzen-server`. Si
  riaccende con `sudo systemctl enable --now sanzen-server`.
- **Chiudere anche l'ingresso dal relay**: togli la voce da `fixedMatches` in
  `/etc/sanzen-relay/relay.json` (resta `"fixedMatches": []`), poi `sudo docker restart sanzen-relay`. La
  partita fissa si chiude subito, e il codice d'invito non porta più da nessuna parte.

La partita resta in `/var/lib/sanzen-server`, e si riprende rifacendo i due gesti al contrario.
