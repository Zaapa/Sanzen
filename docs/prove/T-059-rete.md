# T-059 — Esito della prova tecnica della rete

Prova del 11/12/2026, una sessione (A-15, `docs/ARCHITETTURA.md` §6.7). Il prodotto è la prova che
gira, `strumenti/test-net` (README, «La prova di rete»), e questo esito. **Questo documento non cambia
l'architettura**: dove la prova suggerisce un cambio, lo propone (ultima sezione); lo decidono
l'architetto e la persona.

## Ambiente

- **Godot 4.8 .NET**, `4.8-stable (official)` (eseguibile console `Godot_v4.8-stable_mono_win64_console.exe`), `--headless`.
- **SDK .NET 10.0.405** (`global.json`), runtime **10.0.16**; `Godot.NET.Sdk/4.8.0`, `net10.0`.
- Windows 11, una sola macchina; tutti i socket su `127.0.0.1` (ospite e client, porta locale
  esplicita), porte 47450-47474, mai la 27450 del gioco.

## Che cosa gira

`gioco/test/rete/net_probe.tscn` (nodo `NetProbe`) in cinque processi: l'ospite e i client c1 (luogo
A, solo codice d'invito), c2 (luogo B, `127.0.0.1:porta` scritto a mano), c3 (`protocolVersion` 2
contro 1) e c4 (`contentHash` diverso). `World` ha due luoghi, `A` e `B` (spostati di 2000 m su X),
ognuno con un `MultiplayerSpawner` a funzione; ogni entità è un `Node3D` con un
`MultiplayerSynchronizer` (radice l'entità, `position` alla nascita e sempre) con un filtro di
visibilità «il peer sta nel luogo dell'entità». L'ospite conduce: ingressi, nascite, spostamento,
sparizione, cambio di luogo di c2, 120 andate e ritorno per client; i client rispondono con ciò che
hanno sotto i luoghi e con tutto ciò che hanno mai ricevuto.

Corse (tutte con codice 0, nessuna riga d'errore del motore):

| Corsa | Parametri | Esito |
|---|---|---|
| 1 | default (`-Upnp finto-ko`, 60 fps) | 19 controlli OK |
| 2 | `-Upnp finto-ok -Porta 47460` | 19 OK; codice d'invito con l'indirizzo pubblico, mappatura tolta a fine prova |
| 3 | `-Fps 240 -Porta 47470` | 19 OK |

## I criteri della card

| Criterio | Esito |
|---|---|
| Un comando, senza finestre, ospite e due client; l'ospite registra 2 collegati | **Sì**: `strumenti/test-net`; «giocatori collegati: 2 (c1 in A, c2 in B); peer della MultiplayerAPI: 2» |
| Codice d'invito che decodificato dà indirizzo e porta d'ascolto; un client entra col solo codice | **Sì**: `SNZ-AEAAAAAAP4AAAANZLI` → `127.0.0.1:47450`, pubblico assente; c1 entra con quello |
| Un client entra con `ip:porta` scritto a mano | **Sì**: c2 con `127.0.0.1:47450` |
| L'ospite tenta UPnP e scrive l'esito; un fallimento non blocca | **Sì, col router finto** (riuscita e fallimento col motivo); il router vero non è stato toccato (vedi UPnP) |
| Client 1 in A e client 2 in B: ognuno riceve solo le entità del proprio luogo, nascita e sparizione comprese | **Sì**: c2 non ha mai ricevuto A_1 (nata e tolta in A), c1 mai nessuna entità di B |
| Client 2 da B ad A: riceve le entità di A, perde quelle di B | **Sì**: dopo il cambio vede `A_2` (con la posizione aggiornata) e `A_3`, `B_1` sparisce, `B_2` (nata dopo) non arriva |
| Andata e ritorno su almeno 100 scambi, media e massimo | **Sì**, 120 per client (tabella sotto) |
| Ingresso con `protocolVersion` e `contentHash`; rifiuti «Versione diversa» e «Dati di gioco diversi», non contati | **Sì**: c3 e c4 rifiutati col motivo giusto, mai fra i peer collegati |

Latenza in locale (RPC affidabile, ospite → client → ospite):

| Tetto di fps | c1 media / massimo / minimo | c2 media / massimo / minimo |
|---|---|---|
| 60 | 16,6 / 16,7 / 14,7 ms | 16,6 / 16,7 / 12,9 ms |
| 240 | 6,9 / 6,9 / 4,8 ms | 6,9 / 9,9 / 6,9 ms |

In locale l'andata e ritorno è **la cadenza dei fotogrammi**, non la rete: la `MultiplayerAPI` legge
e manda i pacchetti una volta per fotogramma, e la risposta torna al fotogramma dopo. A 60 fps vale
circa un fotogramma (16,7 ms).

## I punti [da verificare] della rete

| Punto (`ARCHITETTURA.md`) | Esito |
|---|---|
| §6.4 — l'ospite replica a un client solo le entità del suo luogo (visibilità per peer di `MultiplayerSynchronizer`) | **Confermato.** Un filtro (`add_visibility_filter`) sul sincronizzatore di ogni entità, con `public_visibility` lasciata vera: i filtri valgono in AND con essa. Il cambio di luogo si applica con `update_visibility()` (il modo di default, `VISIBILITY_PROCESS_IDLE`, lo rifà comunque a ogni fotogramma). |
| §6.4 — anche la comparsa/sparizione dei nodi di `MultiplayerSpawner` va filtrata per luogo | **Confermato, e senza codice in più**: lo spawner fa nascere un nodo su un peer solo se il sincronizzatore con radice in quel nodo è visibile a quel peer, e lo toglie quando smette di esserlo (c2 ha perso `B_1` e ricevuto `A_2` al cambio di luogo). **Condizione**: ogni entità che nasce dallo spawner porta il suo `MultiplayerSynchronizer` con radice l'entità e il filtro del luogo; un'entità senza sincronizzatore nascerebbe per tutti (dal comportamento documentato di Godot, non provato qui). |
| §6.2 / §3 — apertura UPnP | **Non verificato col router vero**: nessuna corsa di un agente parla col router di casa. Provati col router finto il percorso di riuscita (indirizzo pubblico nel codice, mappatura tolta alla chiusura) e quello di fallimento (scritto col motivo, il collegamento in locale va avanti). Il codice vero (`UpnpPortOpener`: `discover`, `get_gateway`, `query_external_address`, `add_port_mapping` UDP senza scadenza, `delete_port_mapping`) si prova con `-Upnp vero` nella lista di collaudo della persona. |
| §6.2 — codice d'invito (`SNZ-` + Base32 di indirizzo pubblico, indirizzo locale, porta) | **Confermato**, con una precisazione di formato: 11 byte (1 di versione del formato, 4 + 4 IPv4, 2 di porta) → 18 caratteri dopo `SNZ-`; pubblico assente = `0.0.0.0`. Solo IPv4. |
| §3 — latenza in locale | **Misurata** (tabella sopra): un fotogramma per giro. Con i 20 Hz di stato e i 100 ms di interpolazione di §6.3 il criterio di T-010 («entro mezzo secondo») ha margine; in casa la rete vera aggiunge il suo ritardo, che qui non si misura. |
| §6.5 — ingresso con `protocolVersion` e `contentHash` | **Confermato** con l'autenticazione di `SceneMultiplayer` (vedi proposte). `gameVersion`, `memberId`, `campaignId`, `revision` e «Partita piena» non sono nella prova (sono di T-009). |

**Non verificati in questa sessione** (restano aperti): l'apertura UPnP vera e il gioco fra due case
(lista di collaudo); un client che carica **solo** il luogo del suo personaggio (nella prova ogni
processo ha i nodi di entrambi i luoghi, ognuno col suo spawner); la fisica separata dallo
spostamento di 2000 m; il movimento deciso dal client (A-04); la prova di durata di T-010.

## Che cosa cambia per T-009, T-010, T-011

- **T-009 (ingresso)**: l'ingresso sta bene nell'autenticazione di `SceneMultiplayer`
  (`auth_callback`, `send_auth`, `complete_auth`): finché l'ospite non la completa, il client non è
  un peer collegato (niente RPC, niente repliche, non compare in `get_peers()`), e il motivo del
  rifiuto gli arriva con `send_auth` prima della chiusura. Due trappole viste:
  - **chiudere il peer dentro la callback dell'autenticazione fa cadere il motore** (codice
    `0xC0000005`, alla prima corsa sui client rifiutati): la chiusura va differita
    (`call_deferred`);
  - l'ospite non deve chiudere il peer rifiutato subito dopo `send_auth` (il messaggio andrebbe
    perso): chiude il client quando lo legge, e l'ospite dopo un attimo se non l'ha fatto.
- **T-009 (UPnP)**: `UPNP.discover()` blocca fino al suo timeout (2 s qui): in gioco va su un thread,
  non sul ciclo principale. Va deciso quale indirizzo del codice prova per primo il client (locale o
  pubblico: chi è nella stessa casa dell'ospite può non riuscire a passare dall'indirizzo pubblico se
  il router non fa *hairpin*); la prova non lo misura.
- **T-009 (prove)**: con `create_client` senza porta locale ENet ascolta su tutte le interfacce;
  per restare sul loopback le prove passano la porta locale e `set_bind_ip("127.0.0.1")`, come fa
  `test-net`.
- **T-010 (luoghi)**: ogni entità replicata = un `MultiplayerSynchronizer` con radice l'entità e il
  filtro del luogo; nessun filtro a parte per lo spawner. Il percorso dello spawner del luogo deve
  esistere sul client **prima** che l'ospite gli renda visibili le entità: nel cambio di luogo il
  client crea il luogo, poi l'ospite aggiorna la visibilità (ordine non provato qui).
- **T-011 (uscite)**: alla prima corsa, quando i client chiudevano per primi con le entità in
  replica, l'ospite ha scritto `ERROR: Unable to send packet on channel 0, max channels: 0`
  (`enet_packet_peer.cpp:64`). Con la chiusura fatta dall'ospite non compare più. È probabile che
  sia il sincronizzatore che scrive a un peer che se ne sta andando: da verificare in T-011, dove
  l'uscita di un client è il caso normale.

## Proposte all'architetto (non applicate)

1. §6.5: l'ingresso si fa con l'autenticazione di `SceneMultiplayer`, con la chiusura differita.
2. §6.4: sostituire il «[da verificare]» con la regola «ogni entità che nasce da uno spawner porta il
   suo sincronizzatore con radice l'entità e il filtro del luogo; la comparsa e la sparizione seguono
   la sua visibilità».
3. §6.2: il formato del codice d'invito con il byte di versione (sopra), e l'ordine degli indirizzi
   che prova il client.
4. §9.5 chiama `strumenti/net-test` il livello 3, §9.6 e il README `test-net`: allineare a `test-net`.
5. Il codice puro della prova (`InviteCode`, `JoinRequest`) va in `Sanzen.Core/Net/Protocol` con i
   suoi test di livello 1 in T-009; la prova resta in `gioco/test/rete` e non entra nella build
   esportata.
