# R-1 (SNZ-66) — Esito della prova tecnica del relay

Prova del 12/12/2026, una sessione. Riferimento: la proposta approvata `docs/proposte/RELAY.md` (ramo
`doc-relay`), §3, §5 e §10. Il prodotto è la prova che gira, `prova/relay/prova-relay.ps1`, e questo
esito. **Questo documento non cambia l'architettura né la proposta**: conferma o corregge i suoi punti
[da verificare] coi numeri misurati; le correzioni le porta R-0 nei documenti vincolanti.

## Ambiente

- **Godot 4.8 .NET** (`Godot_v4.8-stable_mono_win64_console.exe`), `--headless`; **SDK .NET 10.0.405**.
- Windows 11, una sola macchina; tutti i socket su `127.0.0.1`, porte 49600-49643, mai la 27450 del
  gioco; nessun router, nessun UPnP (l'apritore della porta è quello finto delle prove).

## Che cosa gira

- **Il relay di prova** (`prova/relay/RelayProva`, console .NET senza pacchetti, fuori da
  `Sanzen.sln`): **non è `sanzen-relay` di R-2**. Inoltra i datagrammi senza leggerli, come RELAY.md
  §3.1: porta client (+20), controllo (+21), una porta propria per client verso l'ospite (+30…+37).
  Messaggi di prova `JOIN`/`BIND`/`POLL` (16-18 byte, cominciano con `SNZ`), una partita e un segreto
  casuali scelti dallo script; niente HMAC né limiti (sono di R-2).
- **I processi del gioco**: la prova di sincronizzazione di T-010 (`res://test/rete/sync_probe.tscn`:
  la scena principale vera, ospite + 3 client coi bot, c3 che entra tardi, i confronti dello stato ogni
  5 s, il salto rifiutato, le raccolte contese, 30 s di corsa a 4) con un trasporto di prova,
  `gioco/test/rete/ProbeTransport.cs`, che avvolge `EnetUpnpTransport` (nessuna modifica a `gioco/src`):
  - client: crea il peer ENet verso la porta client del relay, poi manda `JOIN` con
    `ENetMultiplayerPeer.Host.SocketSend` (il socket ENet);
  - ospite: ogni 200 ms interroga il controllo (`PacketPeerUdp`) e per ogni porta in attesa manda
    `BIND` a `relay:P` con `Host.SocketSend`, dal suo socket ENet;
  - ogni processo misura ogni secondo il traffico ENet (`ENetConnection.PopStatistic`) e
    l'andata-ritorno di ENet verso i peer (`ENetPacketPeer.GetStatistic`).
- Lo script fa due corse con gli stessi processi: **diretta** (come oggi) e **via relay**; dopo il terzo
  `BIND` il relay manda all'ospite 14 datagrammi non ENet. `-Entita 26` aggiunge 26 nemici di prova che
  girano in tondo per tutta la corsa: con le 4 pedine sono ~32 corpi in movimento, la stima di §2.

Corse (tutte con codice 0 in ogni processo, nessuna riga d'errore del motore):

| Corsa | Comando | Esito |
|---|---|---|
| A | `prova/relay/prova-relay.ps1` (2-4 entità + 4 pedine) | diretto e relay: tutti i controlli OK |
| B | `prova/relay/prova-relay.ps1 -Entita 26 -SenzaImport` (28 entità + 4 pedine) | diretto e relay: tutti i controlli OK |
| — | una corsa via relay precedente (A, prima versione) | 1 controllo fallito: «c3 entrato tardi … fermo a 155 ms» (soglia 150 ms) su una pedina; non ripetuto in 3 corse seguenti, vedi «Note» |

## I criteri

| Criterio | Esito | Prova |
|---|---|---|
| Un relay minimo su 127.0.0.1 inoltra fra un ospite e due client headless, una porta per client | **Sì**, anzi tre client | Relay: `JOIN` da `127.0.0.1:49641/49642/49643` → legami sulle porte 49630/49631/49632; tutta la prova di T-010 passa via relay |
| `socket_send` parte dal socket ENet sull'ospite e sul client | **Sì, entrambi** | Client: il primo datagramma ENet arriva dallo stesso `ip:porta` del `JOIN` (la porta locale ENet del client). Ospite: ogni `BIND` arriva da `127.0.0.1:49640`, la porta ENet dell'ospite; l'inoltro funziona proprio perché il relay risponde a quell'indirizzo |
| L'ospite accetta 3 peer dallo stesso IP con porte diverse | **Sì** | «l'ospite ha 3 peer ENet via relay: 127.0.0.1:49630, 127.0.0.1:49631, 127.0.0.1:49632 (1 IP, 3 porte distinte)» |
| Un datagramma non ENet sull'ospite è scartato senza errori | **Sì** | 14 datagrammi (0, 1, 8, 16, 40, 64 e 1200 byte; testo, rumore, un'intestazione con peerID 0xFFF, uno che imita un messaggio del relay), metà dalla porta di un peer vero (49630) e metà da una porta sconosciuta: nessun `ERROR`/`WARNING` nel log dell'ospite, i 3 peer restano, tutti i confronti di stato seguenti passano |
| Banda e andata-ritorno con 4 processi via relay, confrontati col diretto | **Misurati** | Tabelle qui sotto |

## I numeri

Media sui secondi con i 3 client collegati (41-42 s per corsa). «Dati» = carico UDP (ENet compreso);
«in rete» aggiunge 28 byte di intestazione UDP/IPv4 a pacchetto.

**Banda**

| | A diretto | A via relay | B diretto | B via relay |
|---|---|---|---|---|
| Corpi nel luogo | 4 pedine + 2-4 | 4 + 2-4 | 4 + 28 | 4 + 28 |
| Ospite, inviati (dati) | 19,5 KB/s, 188 pacchetti/s | 19,2 KB/s, 166 p/s | 96,8 KB/s, 194 p/s | 96,9 KB/s, 197 p/s |
| Ospite, ricevuti (dati) | 4,9 KB/s | 5,0 KB/s | 5,9 KB/s | 6,1 KB/s |
| Un client, inviati (dati / in rete) | 1,7 / 2,6 KB/s, 34 p/s | 1,7 / 2,6 KB/s | 2,0 / 2,9 KB/s | 2,0 / 3,0 KB/s |
| Un client, ricevuti (dati / in rete) | 6,4 / 8,0 KB/s | 6,2-6,4 / 7,5-8,0 KB/s | 32,2 / 33,9 KB/s | 32,1-32,3 / 33,8-34,2 KB/s |
| Relay: client→ospite (dati) | — | 4,9 KB/s, 101 p/s, 50 byte/pacchetto | — | 6,0 KB/s, 102 p/s, 61 byte/pacchetto |
| Relay: ospite→client (dati) | — | 18,9 KB/s, 163 p/s, 119 byte/pacchetto | — | 95,7 KB/s, 195 p/s, 504 byte/pacchetto |
| **Relay, per verso (in rete)** | — | **31,1 KB/s = 0,25 Mbit/s** | — | **109,8 KB/s = 0,90 Mbit/s** (picco 112 KB/s) |
| Relay, 3 ore, per verso | — | 0,34 GB | — | **1,21 GB** |

Il relay non cambia la banda: ospite e client mandano e ricevono gli stessi byte nei due modi
(differenze entro il rumore fra corse). Ogni corpo in movimento costa a ogni client ≈ **1,0 KB/s**
((32,2 − 6,4) KB/s per ~26 corpi in più), cioè ≈ **50 byte a corpo a invio** a 20 Hz.

**Andata-ritorno e tempi**

| | A diretto | A via relay | B diretto | B via relay |
|---|---|---|---|---|
| Andata-ritorno ENet, ospite (media) | 10,3 ms | 11,4 ms | 10,9 ms | 11,4 ms |
| Andata-ritorno ENet, client (media dei 3) | 10,0-12,0 ms | 12,0-13,0 ms | 11,0-13,0 ms | 9,1-12,0 ms |
| «Lo vedono muoversi» (12 misure: min / mediana / max) | 90 / 105 / 116 ms | 98 / 103 / 113 ms | 95 / 116 / 129 ms | 91 / 101 / 121 ms |
| Tempo d'inoltro nel relay (medio / massimo) | — | 27 µs / 2,0 ms | — | 22 µs / 0,37 ms |
| Dal `JOIN` al primo inoltro verso l'ospite | — | 510-511 ms (3 client) | — | non misurato (riga aggiunta dopo la corsa B) |

Sul loopback l'andata-ritorno di ENet è dominata dal ciclo dei fotogrammi (60 fps: gli ack partono al
servizio successivo), e il relay non la sposta oltre il rumore (≤ 1-2 ms); il «vedersi muovere» resta
dominato dai 100 ms di interpolazione (§6.3) in entrambi i modi. **Il relay in sé aggiunge decine di
microsecondi**: la latenza vera via relay sarà quella del percorso di rete casa → server → casa.

## I punti [da verificare] di RELAY.md

| Dove | Punto | Esito |
|---|---|---|
| §2 | Le stime di banda (client → ospite ≈ 2,5 KB/s, 80-90 byte a pacchetto; ospite → client ≈ 20-22 KB/s con ~30 entità; 4 giocatori ≈ 0,6 Mbit/s per verso; ≈ 0,75 GB a serata, 9-10 GB al mese) | **Corretto in parte.** Client → ospite **confermato**: 2,6-3,0 KB/s in rete a 34 pacchetti/s, 78-89 byte a pacchetto in rete. Ospite → client **più alto**: con ~32 corpi in movimento **≈ 34 KB/s in rete** per client (non 20-22): ≈ 50 byte a corpo a invio, non 24. 4 giocatori via relay: **≈ 0,9 Mbit/s per verso** (non 0,6); **≈ 1,2 GB per serata di 3 ore** e **≈ 14,5 GB al mese** (12 serate) per verso (non 9-10). La frase «anche raddoppiate restano sotto 1,5 Mbit/s e 25 GB al mese» **non regge**: con ~60 corpi in movimento ≈ 1,8 Mbit/s e ≈ 29 GB al mese per verso (stima lineare da 1 KB/s a corpo per client). Restano fuori dalla misura la copia della partita (nessun salvataggio durante la corsa) e gli eventi del gioco vero (la prova usa entità di prova che si muovono sempre: il caso peggiore per i corpi) |
| §3.1 (a) | `socket_send` di Godot 4.8 parte dal socket di ENet sull'ospite (server) e sul client | **Confermato**, entrambi (tabella dei criteri) |
| §3.1 (b) | L'ospite ENet accetta 3 peer dallo stesso IP con porte diverse | **Confermato** (3 peer `127.0.0.1:49630-49632`, nessun limite per IP raggiunto) |
| §3.1 (c) | Un datagramma non ENet sull'ospite è scartato in silenzio | **Confermato**: 14 datagrammi di 7 forme, da un peer noto e da un indirizzo sconosciuto, né errori né avvisi né cadute |
| §3.1 punto 2 | «Il primo pacchetto di connessione ENet che arriva prima del `JOIN` si scarta: ENet lo ritrasmette» | **Corretto nel dettaglio**: il `JOIN` mandato subito dopo `CreateClient` arriva **prima** del primo pacchetto ENet (ENet spedisce al servizio successivo); a essere scartato è il primo pacchetto ENet che arriva **prima del `BIND`**, e ENet lo ritrasmette dopo ~500 ms: l'ingresso via relay costa **≈ +0,5 s** con l'ospite che interroga ogni 200 ms; con l'interrogazione ogni secondo della proposta sarebbe fino a ≈ +1-1,5 s |
| §3.3 | +10-30 ms di andata e ritorno; dove sta il server (§8) | **Resta da verificare** (dipende dal server, §8, e dal collaudo fra case di R-6). Misurato qui: l'inoltro costa 22-27 µs in media, l'andata-ritorno sul loopback non cambia oltre il rumore: l'aggiunta sarà solo il percorso di rete |
| §3.4 | Le ipotesi [da verificare] di §3.1 | **Confermate** (sopra): il rischio tecnico principale dell'opzione 1 è tolto |
| §4.2 | Riuscita del punch-through | **Fuori da R-1** (opzione 2 non scelta, §10): resta senza misura |
| §5.6 | Traffico incluso nel piano del server e prezzo dell'eccedenza | **Resta da verificare** con la persona (§8). Il numero da confrontare cambia: **≈ 15 GB al mese per verso** con ~30 corpi, ≈ 30 GB con ~60 (non ≈ 10) |

## Che cosa cambia per R-2 (servizio `sanzen-relay`)

1. **Limite di banda per partita** (§5.1, 4 Mbit/s per verso): è ≈ 4,4 volte la misura con ~30 corpi
   (non ≈ 6) e ≈ 2,2 volte con ~60. Tiene, ma la frase «≈ 6 volte la stima» va corretta; se i dungeon
   pieni superano i 60 corpi in movimento nello stesso luogo, 6 Mbit/s.
2. **Il primo pacchetto prima del `BIND`**: per non far pagare ~0,5 s (o più) a ogni ingresso, il relay
   tiene l'ultimo datagramma arrivato da un client legato e non ancora collegato e lo consegna al
   `BIND`; o il controllo avvisa l'ospite subito (non a interrogazione ogni secondo). Un `JOIN` ripetuto
   da un client già legato non va inoltrato all'ospite (la prova ne manda due).
3. **Formato dei messaggi del relay**: i primi due byte di ogni messaggio che può arrivare a un socket ENet
   vanno scelti in modo che il loro peerID ENet (i 12 bit bassi) sia più alto del numero di peer
   dell'ospite e diverso da 0xFFF: `SN` (peerID 846) va bene; ENet li scarta prima di leggerli.
4. Su Windows (le prove a più processi girano lì) i socket UDP del relay vogliono `SIO_UDP_CONNRESET`
   spento, se no un ICMP «porta irraggiungibile» fa fallire la ricezione (`RelayProva/Relay.cs`, `Open`).
5. La forma provata (legame per `ip:porta` del client, porta per client, inoltro solo fra i due capi che
   si sono presentati) funziona senza modifiche a ENet: il codice di prova è un punto di partenza per la
   tabella dei legami, non da copiare com'è (niente limiti né HMAC né log ridotti).

## Che cosa cambia per R-3 (codice d'invito formato 2 e «Unisciti» via relay)

1. `RelayTransport` può avere la forma di `ProbeTransport`: `CreateClient` di ENet e subito dopo
   `JOIN` con `ENetMultiplayerPeer.Host.SocketSend`; `CreateHost` di ENet più il canale di controllo.
2. **L'ospite ha bisogno di un passo per fotogramma** (interrogare il controllo, mandare i `BIND`):
   `ITransportFactory` oggi non ne ha uno (nella prova lo chiama la scena di prova). R-3 lo aggiunge
   (un metodo di poll del trasporto chiamato da `Session`, o un nodo del trasporto) e decide la cadenza:
   ≤ 250 ms se il relay non consegna da sé il primo pacchetto (punto 2 di R-2).
3. Il **tempo d'ingresso via relay** è ≈ 0,5 s più del diretto: sta largo nei 6 s di tentativo di
   `Session`, e nell'ordine dei tentativi di §5.2 (2 s per il diretto, poi il relay).
4. `Session` crea l'ospite con 8 posti ENet (`MaxPlayers` + 4 di margine): via relay tutti i client hanno
   lo stesso IP e il limite di ENet per IP non interviene (confermato con 3).
5. La versione del protocollo e il codice d'invito **non sono toccati** da R-1.

## Note

- Una corsa via relay (la prima completa, con la stessa configurazione della corsa A) ha avuto un
  solo controllo fallito: subito dopo l'ingresso di c3, l'ultimo stato di una pedina visto da c1 e c3
  era vecchio di 155 ms all'istante del confronto (soglia 150 ms), in un momento in cui partiva il
  quarto processo Godot sulla stessa macchina. Le 3 corse via relay seguenti (A due volte e B) e le
  corse dirette sono passate intere; il tempo d'inoltro del relay resta sotto i 4 ms anche nel caso
  peggiore. Lo leggo come la stessa soglia stretta della prova di T-010 sotto carico della macchina, non
  come un effetto del relay; se si ripete in `strumenti/test-sync` (senza relay) vale una card a parte.
- **Rosso prima, verde dopo**: senza l'inoltro i client non entrano. La prima corsa via relay, con un
  difetto del relay di prova (si chiudeva per «inattività» subito dopo il `BIND`), è finita con i tre
  client «127.0.0.1:49620 non risponde entro 6 s» e l'ospite fallito; corretto il relay, la stessa corsa
  passa.
- Le suite del repository restano verdi con le modifiche di prova (`test-core` 466/466, `format`,
  `test-game`, `test-net`, `test-sync`, `build` con 0 avvisi).

## Come si ripete

```
SANZEN_GODOT=… powershell -NoProfile -File prova/relay/prova-relay.ps1 [-PortaBase 49600] [-DurataSec 30] [-Entita 26] [-Modo Entrambi|Diretto|Relay]
```

Le righe da leggere sono quelle che lo script ristampa alla fine: `[relay-prova] JOIN/BIND/primo
inoltro/MISURA` e `[test-sync] … misura:` di ogni processo; i log interi in `build/log/prova-relay-*.log`.
