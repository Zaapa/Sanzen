# Proposta — Il server dedicato: una partita sempre accesa sul server

Stato: **proposta, da approvare dalla persona**. Data: 18/12/2026. Autore: Architetto. Card: SNZ-288.

Questa proposta non cambia niente di vincolante: `docs/ARCHITETTURA.md` (§2, §6, A-03, A-27),
`docs/REQUISITI.md` e il codice restano come sono finché la persona non approva. Dopo l'approvazione le
modifiche le fanno le card di §10, nell'ordine scritto lì.

## 0. In breve (per decidere)

**La domanda**: «basterebbe un file bat eseguibile sul server che mantiene i salvataggi?»

**La risposta**: oggi **no**, perché la partita la tiene sempre **un giocatore**, quello che ospita: il
suo PC calcola il mondo e tiene il salvataggio vero; gli altri ne ricevono una copia. Se lui chiude, la
partita si ferma per tutti. Un file `.bat` sul server oggi aprirebbe solo il menu del gioco.

**Che cosa serve**: insegnare al gioco a fare **l'ospite senza giocatore**. Lo stesso gioco, avviato
con un'opzione, non apre nessuna finestra, non ha un personaggio suo, carica la partita, accoglie gli
amici e salva da solo. Dopo, sì: sul server basta **uno script di avvio** (`.bat` su Windows, `.sh` su
Linux) e una cartella con la partita.

**La proposta, in sei punti**:

1. **Una prima versione minima, presto** (§10, «Versione 1»): il server tiene la partita, salva bene
   (a intervalli, allo spegnimento, con copie di riserva), e gli amici entrano scrivendo l'indirizzo del
   server. Niente amministrazione dal gioco, niente codice nuovo: arrivano dopo.
2. **Ognuno ritrova il suo personaggio** come oggi: è legato al suo PC (il «membro»), non a chi ospita.
3. **Quando non c'è nessuno, il mondo si ferma**: il tempo non scorre, il dungeon non si resetta, i
   nemici non si muovono. È la regola di oggi a gioco chiuso (D-17, D-23), e la teniamo.
4. **Si entra direttamente** all'indirizzo del server, su una porta sua; entra solo chi è già membro
   della partita, più i nuovi quando l'amministratore apre le iscrizioni.
5. **L'ospite di oggi resta**: chi vuole può ancora ospitare dal suo PC, come adesso.
6. **Ogni aggiornamento del gioco va copiato anche sul server**: server e giocatori devono avere la
   stessa versione, o il server rifiuta l'ingresso («Versione diversa»).

**Che cosa fa la persona, una volta**: copia sul server la cartella del pacchetto, ci mette la partita
(una nuova o quella che ha già sul PC), apre una porta nel firewall, avvia lo script. Le istruzioni passo
passo stanno nel pacchetto (§8). Nessun agente entra nel server.

Le cinque domande per la persona sono in §11.

## 1. Com'è oggi

- **Ospite autorevole** (ARCHITETTURA §2, §6.1, A-03): il PC di chi ospita gioca **e** simula: decide
  nemici, danni, morti, oggetti, il tempo, il dungeon; tiene il salvataggio vero
  (`campaigns/<campaignId>/campaign.json`) e lo copia a ogni salvataggio ai presenti (§6.5, A-08).
- **Il personaggio** è legato al `memberId`, un identificativo casuale che ogni PC si crea al primo avvio
  (§6.5, RF-04). Vive nella partita dell'ospite, che lo dà a chi entra e lo salva quando esce (T-011).
- **Si salva** a ogni cambiamento che conta (oggetti, inventario, morte, uscita di un giocatore), al
  cambio di giorno e quando l'ospite chiude (RF-06, `Main.SaveCampaign`, `Main._ExitTree`). **Non** c'è
  un salvataggio a intervalli: se il PC dell'ospite si spegne di colpo resta l'ultimo salvataggio.
- **Il tempo** lo decide l'ospite (`GameCalendar`, `MatchClock`): un giorno di gioco dura **20 minuti
  reali** (`time.dayLengthRealMinutes`), quindi una **settimana di gioco ≈ 2 ore e 20 minuti reali**. Il
  tempo scorre solo a partita aperta (D-23): a gioco chiuso il mondo è congelato (D-17).
- **Il dungeon** si resetterà all'alba dei giorni 8, 15, 22… (D-59, D-73, card T-041/SNZ-41, ancora da
  fare: oggi il seme della settimana è fisso, `DungeonFloorPlaces.Week`).
- **I luoghi**: l'ospite simula solo i luoghi con almeno un giocatore; un luogo vuoto vive solo nel
  salvataggio, con le scadenze scritte in minuti di gioco (§6.4, A-06).
- **La rete**: fra case diverse si passa dal **relay** sul server di BroTeam (A-27), col codice d'invito
  formato 2 e la chiave del gruppo; in rete locale e con `ip:porta` scritto a mano si va diretti (§6.2).
- **4 giocatori** al più, **ospite compreso** (`NetProtocol.MaxPlayers`, RF-02).

## 2. La modalità server

### 2.1 Che cos'è

Lo **stesso gioco**, lo stesso programma che usano i giocatori (§9), avviato con l'opzione di Godot
`--headless` (niente finestra, niente scheda video, niente audio) e con gli argomenti di Sanzen dopo `--`
(come già fa `--saves-dir`, `Boot/SaveLocation`). In questa modalità:

- **non** mostra il menu e **non** ha un personaggio suo: apre la partita come l'ospite di oggi, con la
  scena senza personaggio (`Main.EnterCampaign(campaign, null)` esiste già);
- è l'**ospite autorevole** come oggi: tutte le regole di §6.1 valgono uguali, con un solo cambio: il
  server **non è un giocatore**, quindi i posti sono **4 giocatori collegati** (oggi 3 più l'ospite);
- scrive il registro (log) su un file e sulla console, una riga per avvio, ingresso, uscita, salvataggio,
  errore; mai la chiave d'ingresso (quando ci sarà) né il contenuto dei salvataggi;
- si ferma pulito quando riceve l'ordine di chiusura (Ctrl+C nella console, la chiusura del servizio di
  sistema, il comando `chiudi` sulla console): salva e poi esce.

### 2.2 Argomenti (dopo `--`)

| Argomento | Che cosa fa | Di base |
|---|---|---|
| `--server` | Accende la modalità server | — (obbligatorio) |
| `--cartella=<percorso>` | Dove stanno partita, copie di riserva, impostazioni del server e registro | la cartella `dati-server` accanto allo script |
| `--config=<file>` | Il file delle impostazioni del server, `server.json` (§2.3) | `<cartella>/server.json` |

Tutto il resto sta in `server.json`, così lo script non cambia mai. Gli argomenti di prova
(F5, F6, F7, `--test-scene`) **non** valgono in modalità server.

### 2.3 Le impostazioni del server (`server.json`)

Un file di testo che la persona apre col Blocco note. Campi proposti:

| Campo | Significato | Di base |
|---|---|---|
| `campaign` | Quale partita tenere: il nome della sua cartella (`campaignId`), o `"nuova"` per crearne una al primo avvio | `"nuova"` |
| `campaignName` | Il nome della partita nuova | `"Sanzen"` |
| `port` | La porta UDP su cui ascolta | **27480** (la 27450 è del relay, se stanno sulla stessa macchina) |
| `publicAddress` | L'indirizzo IPv4 pubblico del server, per scriverlo nel registro e nel codice d'invito | vuoto: il registro dice solo la porta |
| `acceptNewMembers` | Se chi non è ancora membro della partita può entrare e creare un personaggio | `true` al primo avvio, poi la persona lo mette a `false` (§4.2) |
| `autosaveMinutes` | Ogni quanti minuti reali salva, anche se non è cambiato niente | 5 |
| `backupsKept` | Quante copie di riserva tenere (§3.2) | 48 |
| `pauseWhenEmpty` | Il tempo si ferma quando non c'è nessuno (§5) | `true` |

La forma del file la fissa la card SD-2 con la sua `schemaVersion` (§11.5 di ARCHITETTURA); un campo
sbagliato ferma l'avvio con un messaggio chiaro nel registro, invece di partire con valori inventati.

### 2.4 Gli script di avvio

Nel pacchetto (§8) ci sono due script, uno per sistema, che fanno la stessa cosa: entrano nella loro
cartella e avviano il gioco con `--headless -- --server --cartella=dati-server`.

- `avvia-server.bat` (Windows): si lancia con un doppio clic; si chiude con Ctrl+C nella sua finestra.
  Per farlo partire da solo all'accensione del server, le istruzioni spiegano l'Utilità di pianificazione
  di Windows (un'attività «all'avvio del computer»).
- `avvia-server.sh` (Linux): si lancia da terminale; per farlo partire da solo e ripartire se cade, il
  pacchetto porta un file di servizio `systemd` (`sanzen-server.service`, utente proprio, niente root)
  che la persona copia e attiva coi comandi scritti nelle istruzioni.
- In tutti e due i casi lo script **non** si riavvia in un ciclo infinito da sé: se il server cade per
  un errore, si ferma e lo scrive nel registro (lo fa ripartire il servizio di sistema, o la persona).

## 3. I salvataggi

### 3.1 Quando si salva

Tutto ciò che salva oggi resta (ogni cambiamento che conta, il cambio di giorno, l'uscita di un
giocatore, i rapporti dei client). In più, in modalità server:

1. **a intervalli**: ogni `autosaveMinutes` minuti reali, se c'è qualcuno collegato o se qualcosa è
   cambiato dall'ultimo salvataggio;
2. **allo spegnimento**: prima di uscire, con tutti i personaggi ancora dentro, ognuno dove il server
   l'ha visto l'ultima volta (come la chiusura dell'ospite di oggi, §6.6);
3. **quando l'ultimo giocatore esce**: così il mondo fermo (§5) è anche salvato.

La scrittura resta quella di oggi, **atomica** (prima un file temporaneo, poi lo scambio, `AtomicFile`):
uno spegnimento a metà non rovina la partita, al più perde gli ultimi minuti.

### 3.2 Le copie di riserva

A ogni salvataggio a intervalli il server tiene anche una copia datata in `dati-server/riserva/`, e
cancella la più vecchia oltre `backupsKept` (48 copie da 5 minuti = le ultime 4 ore; più una copia al
giorno per 7 giorni). Per tornare indietro la persona ferma il server, copia una riserva al posto di
`campaign.json` e lo riavvia: le istruzioni lo spiegano.

In più resta la **copia sui PC dei giocatori** (A-08): ogni giocatore presente riceve la partita a ogni
salvataggio. Se il server si rompe, la partita non è persa: chiunque l'abbia giocata di recente la ha nel
suo «Continua».

### 3.3 Mettere sul server una partita che esiste già

La persona può portare sul server **la partita che gioca oggi**: copia la cartella
`%APPDATA%\Sanzen\campaigns\<campaignId>\` dal suo PC in `dati-server/campaigns/` e scrive quel
`campaignId` in `server.json`. I personaggi di tutti restano, compreso il suo, che diventa un personaggio
come gli altri (§4.1).

## 4. Personaggi e amministrazione

### 4.1 Chi possiede i personaggi

Niente cambia: **ogni personaggio è del suo membro** (`memberId`, RF-04), non di chi ospita. Il server
non ha un membro suo e non ha personaggi. Chi entra ritrova il suo personaggio dove l'ha lasciato (D-42);
chi è nuovo lo crea (T-011), se il server accoglie nuovi membri (§4.2). Chi oggi ospita, sul server entra
come un client qualunque, col suo personaggio.

Il `memberId` vive nelle impostazioni del PC (`settings.json`): **chi cambia PC o reinstalla il gioco lo
perde**, e con lui l'accesso al personaggio. È così anche oggi; sul server pesa di più perché la partita
dura. Rimedio della Versione 1: le istruzioni dicono a ogni amico di tenere una copia di `settings.json`.
Una funzione per spostare un personaggio su un nuovo `memberId` è una card della Versione 2 (SD-8).

### 4.2 Chi entra

- **Membri della partita** (quelli in `members` del salvataggio): entrano sempre.
- **Nuovi**: entrano solo se `acceptNewMembers` è `true`. La proposta: la persona lo lascia acceso la
  prima sera, finché tutti gli amici hanno creato il personaggio, poi lo spegne. Chi arriva dopo, senza
  essere membro, legge «Questa partita non accoglie nuovi giocatori» (testo nuovo, codice di rifiuto
  nuovo nell'ingresso, §6.5).
- Il `memberId` è un numero casuale di 128 bit che nessuno conosce se non lo si copia: con le iscrizioni
  chiuse fa da chiave personale. Non è un'autenticazione vera (viaggia in chiaro, come oggi tutto il
  traffico): fra amici basta (A-09), da confermare col security engineer (§9.4).

### 4.3 Chi crea la partita e chi la amministra

- **La crea** la persona, una volta: o con `"campaign": "nuova"` al primo avvio, o portando quella che ha
  (§3.3).
- **La amministra** chi ha accesso alla macchina del server: oggi solo la persona. Amministrare, nella
  Versione 1, vuol dire: avviare e fermare lo script, cambiare `server.json`, rimettere una copia di
  riserva, aggiornare il pacchetto. Tutto a mano, coi passi delle istruzioni.
- **Versione 2** (SD-7): pochi comandi sulla console del server (`chi` = chi è collegato, `salva`,
  `chiudi`, `iscrizioni si|no`) e, se la persona lo vuole, un **amministratore in gioco**: un membro
  indicato in `server.json` che dal menu può salvare, chiudere le iscrizioni e allontanare un giocatore.
- **Le scelte che oggi fa «chi ospita»** (i luoghi di prova F6/F7, §6.4; la conferma quando un client
  porta una copia più recente, T-012) sul server non hanno nessuno che le faccia: i luoghi di prova sono
  spenti; la copia del server **vince sempre** (il client che ne ha una più recente legge un avviso ed
  entra lo stesso nella partita del server; la sua copia resta sul suo PC).

## 5. Il mondo quando non c'è nessuno

Il punto da decidere. Una settimana di gioco dura **2 ore e 20 minuti reali**: se il tempo scorresse
anche a server vuoto, in un giorno reale passerebbero **72 giorni di gioco e 10 reset del dungeon**.

| | **A. Si ferma quando è vuoto** (proposta) | B. Scorre sempre | C. Scorre sempre, reset in giorni veri |
|---|---|---|---|
| Tempo | Si ferma all'uscita dell'ultimo, riparte all'ingresso del primo | Scorre a 20 min per giorno anche senza nessuno | Scorre sempre |
| Dungeon | Si resetta ogni 7 giorni **giocati**, come oggi (D-59) | Si resetta ogni 2 h 20 reali: quasi sempre resettato al rientro | Si resetta a un giorno e un'ora reali (es. lunedì alle 6), uguale per tutti |
| Nemici, risorse, corpi | Congelati: si trova tutto come lasciato | Ricrescono e scadono mentre si è via (i corpi spariscono dopo 3 giorni di gioco = 1 ora reale) | Come B |
| Regole che cambiano | Nessuna: D-17 e D-23 restano veri («a partita aperta» diventa «con almeno un giocatore») | D-17 e D-23 cambiano; il server lavora sempre | D-59, D-73, T-041 da riscrivere; un calendario nuovo |
| Lavoro | Piccolo (SD-2) | Piccolo, ma conseguenze di gioco grandi | Grande |

**Proposta: A.** È la regola di oggi, non cambia niente del gioco già deciso, e a server vuoto il server
non lavora (consuma quasi niente). I **nemici** non hanno bisogno di una regola nuova: il server simula
solo i luoghi con un giocatore dentro (§6.4), quindi senza nessuno non c'è niente da simulare.

Due dettagli della proposta A:

- **Chi è nel dungeon quando cade il reset** (D-73: l'avviso e i 5 minuti reali per uscire) è un caso che
  succede solo con qualcuno collegato: non cambia.
- **Chi esce dentro il dungeon** ritrova il dungeon com'era, perché il tempo è fermo; se intanto un altro
  ha giocato fino al reset, rientra nel punto salvato e la regola di T-041 decide (oggi: ricompare con la
  protezione di `dungeon.returnProtectionSeconds`). Non serve niente di nuovo.

## 6. La rete

### 6.1 Come si entra

| | **Diretto** (proposta per la Versione 1) | Via relay |
|---|---|---|
| Come | Il server ascolta su una sua porta UDP (27480) all'indirizzo pubblico del server; gli amici scrivono `indirizzo:27480` in «Unisciti» (si può già, §6.2) o incollano il codice d'invito | Il server apre la partita sul relay, sulla stessa macchina, con la chiave del gruppo, e mostra un codice formato 2 |
| Porte da aprire | **Una** porta UDP nuova sul firewall del server | Nessuna nuova (quelle del relay ci sono) |
| Il codice | **Sempre lo stesso** (indirizzo e porta non cambiano) | **Cambia a ogni riavvio** del server, e il relay chiude ogni partita dopo 12 ore (RELAY §5.1): andrebbe riaperta e il codice ridistribuito |
| Lavoro | Quasi niente lato client | Il relay va cambiato (partite senza scadenza, 4 client invece di 3) e serve un modo per un codice fisso |
| Funziona da ogni casa | Sì: il server ha un IP pubblico, i giocatori escono e basta, nessun router di casa da toccare | Sì |

**Proposta: diretto.** Il relay serve quando l'ospite sta in una casa dietro un router; un server con un
indirizzo pubblico non ne ha bisogno. Il relay resta per chi ospita da casa (§6.3).

**Il codice d'invito del server**: il server scrive nel registro un codice **formato 1** (§6.2 di
ARCHITETTURA) con `publicAddress` e la porta; la persona lo manda agli amici una volta. Niente formato
nuovo nella Versione 1. Nella Versione 2 (SD-9), se la persona vuole una **chiave d'ingresso** del server
(una parola d'ordine dentro il codice, per non dipendere solo dal `memberId`), un **formato 3** la porta:
indirizzo, porta e un segreto di 64 bit che il server controlla all'ingresso.

### 6.2 Chiave del gruppo e versione

- **La chiave del gruppo** (A-27) serve solo per aprire partite sul relay: col diretto il server non la
  usa e non la conosce. Resta come oggi per chi ospita da casa.
- **La versione**: l'ingresso controlla come oggi `gameVersion`, `protocolVersion` e `contentHash`
  (§6.5, A-26). Il server è un gioco come gli altri, quindi **va aggiornato a ogni rilascio** del gioco:
  la persona copia il pacchetto nuovo (§8, «Aggiornare»), lasciando `dati-server` dov'è. La partita
  salvata si aggiorna da sola (migrazioni, A-13), come sui PC.

### 6.3 Che cosa cambia per i giocatori e per l'ospite di oggi

- **Per i giocatori**: niente da installare né configurare. «Unisciti» col codice del server, o
  `indirizzo:porta`. Un testo nuovo per il rifiuto «iscrizioni chiuse» (§4.2), e il testo «Il server si è
  fermato» al posto di «L'ospite ha lasciato la partita» quando chi chiude è il server (un'informazione in
  più nell'ultimo messaggio; `protocolVersion` sale una volta in SD-2).
- **L'ospite di oggi resta possibile**, tutto com'è: «Ospita», il relay, il diretto in rete locale.
  Attenzione alle **due copie**: se qualcuno ospita la stessa partita dal suo PC mentre il server è
  acceso, le due copie si separano. La regola delle istruzioni: con il server acceso si gioca sul server;
  se il server è fermo a lungo, chi ha la copia più recente ospita da casa e, alla fine, la persona
  rimette quella copia sul server (§3.3). Il confronto delle revisioni di T-012 avvisa chi sbaglia.

## 7. Che cosa va cambiato nell'architettura

- **A-03 cambia** (decisione nuova, numero provvisorio **A-46**): «Ospite autorevole: un giocatore che
  ospita (listen server) **oppure il gioco in modalità server, senza finestra e senza personaggio, su una
  macchina sempre accesa**. Le regole d'autorità (§6.1) sono le stesse; niente migrazione a caldo».
- §2 e §6.6: l'uscita del server; §6.4: i luoghi caricati sono solo quelli dei giocatori (il server non
  è in nessun luogo); §6.5: i posti (4 client), il rifiuto «iscrizioni chiuse», la copia del server che
  vince; §8.2: il salvataggio a intervalli e le riserve; §7.1: la cartella `server/` del pacchetto.
- REQUISITI (l'analista): D-24 (chi ospita, anche il server), RF-02 (4 giocatori collegati al server),
  RF-06 (salvataggio a intervalli e allo spegnimento), D-23 («a partita aperta» = «con almeno un
  giocatore collegato»).
- **Rischi tecnici da provare prima** (SD-1): oggi alcune regole guardano «il terreno dell'ospite», cioè
  il luogo dove sta il suo personaggio (§6.1, «In verticale»; §6.4); senza personaggio il server deve
  tenere costruiti i luoghi dei giocatori e solo quelli. E con `--headless` le animazioni che muovono le
  armi e le zone colpite (§7.4) devono girare come con la finestra [da verificare in SD-1].

## 8. Il pacchetto e le istruzioni per la persona

Agli agenti sono vietati Docker e SSH, e il server lo tocca solo la persona: quindi il prodotto è un
**pacchetto da copiare**, che la persona mette sul server da sé.

Contenuto (una cartella `Sanzen-server-<versione>`, anche in uno `.zip`):

- il gioco esportato per il sistema del server (§9.1);
- `avvia-server.bat` e `avvia-server.sh`; `sanzen-server.service` per Linux;
- `server.esempio.json`, da copiare in `dati-server/server.json`;
- **`ISTRUZIONI.md`**: i passi, scritti per chi non è tecnico, ognuno con «che cosa devi vedere» dopo:
  1. copiare la cartella sul server;
  2. creare `dati-server` e `server.json` (partita nuova o portata dal PC, §3.3);
  3. aprire **la sola porta UDP 27480** nel firewall del server (e in quello del fornitore, se c'è), con
     il comando esatto per Windows e per Linux (`ufw`);
  4. avviare lo script e leggere nel registro «Server pronto sulla porta 27480» e il codice d'invito;
  5. entrare dal proprio PC con quel codice, creare o ritrovare il personaggio;
  6. chiudere le iscrizioni quando tutti sono entrati;
  7. farlo partire all'accensione (servizio di sistema o Utilità di pianificazione);
  8. fermarlo, aggiornarlo, rimettere una copia di riserva, spegnerlo del tutto (l'interruttore: fermare
     il servizio e richiudere la porta).

Il pacchetto lo costruisce uno script del repository (`strumenti/pacchetto-server`, SD-3), sulla macchina
di sviluppo, senza rete.

## 9. Sistema, build, risorse, sicurezza

### 9.1 Windows o Linux

Il server di BroTeam è probabilmente **Linux** (RELAY §8, S1: ipotesi da confermare). Il gioco oggi si
esporta solo per **Windows** (`gioco/export_presets.cfg`, `strumenti/build`).

- **Server Linux**: serve un'esportazione **Linux x86_64** (un preset nuovo, SD-3). Godot .NET la fa dalla
  stessa macchina Windows, se i **modelli d'esportazione** installati comprendono Linux [da verificare:
  è un gesto della persona se mancano, §5 di ARCHITETTURA]. Il .NET va dentro il pacchetto: sul server
  non si installa niente.
- **Server Windows**: si usa l'esportazione di oggi, ed è la strada più corta per la Versione 1.

Le due strade sono previste; la Versione 1 si fa prima su quella del server vero (domanda 1, §11).

### 9.2 La build

Lo stesso gioco dei giocatori (così `gameVersion`, `protocolVersion` e `contentHash` coincidono per
costruzione), avviato con `--headless`. Un'esportazione «server dedicato» di Godot, che toglie trame e
suoni per un pacchetto più piccolo, è un'ottimizzazione possibile dopo [da verificare che non cambi il
`contentHash`]: non nella Versione 1.

### 9.3 Risorse previste (stime, da misurare in SD-1)

| Risorsa | Stima |
|---|---|
| Memoria | 400-800 MB col gioco senza finestra e i luoghi caricati |
| CPU | Meno di un core con 4 giocatori; quasi zero a server vuoto (tempo fermo, nessun luogo da simulare) |
| Disco | Il pacchetto, 1-2 GB; la partita, pochi MB; le copie di riserva, qualche centinaio di MB al più |
| Rete | ≈ 1 Mbit/s in uscita con 4 giocatori (la misura di R-1 per una partita intera: 0,9 Mbit/s) |

Con BroTeam e il relay sulla stessa macchina: da confrontare con la memoria e la CPU libere (RELAY §8,
S10).

### 9.4 Sicurezza (da far giudicare al security engineer, SD-4)

- **Che cosa si apre**: una sola porta UDP (27480) verso il gioco. Nessuna porta TCP, nessuna pagina di
  gestione. Il gioco legge i pacchetti con ENet e i messaggi del protocollo, che oggi leggono già da
  internet (diretto e relay): ma un server **sempre acceso** con un indirizzo fisso è esposto molto più a
  lungo di un ospite che gioca la sera.
- **Chi può entrare**: chi conosce indirizzo e porta, ha il gioco della stessa versione **ed** è membro
  della partita (o le iscrizioni sono aperte). Il traffico è in chiaro come oggi: chi controlla la rete in
  mezzo potrebbe leggere un `memberId`. Fra amici è accettato oggi (A-09, RELAY §5.1); da confermare.
- **Isolamento** sul server di produzione di BroTeam (come il relay, RELAY §6): utente proprio senza
  privilegi, nessun accesso ai file, ai segreti e al database di BroTeam; limiti di memoria e CPU (nel
  servizio `systemd`); il registro senza indirizzi interi né segreti.
- **Se un giorno lo si vuole spegnere subito**: fermare il servizio e chiudere la porta (passo 8 delle
  istruzioni).
- Il parere del security engineer arriva **prima** che la persona apra la porta (SD-4 prima di SD-5).

## 10. Le card proposte (da creare solo dopo l'approvazione)

Numeri provvisori SD-nn. Il security engineer e il devops non sono oggi nella squadra di SNZ: chi
coordina decide se aggiungerli; l'installazione sul server la fa comunque **la persona**, coi passi di §8.

**Versione 1: la partita sempre accesa, presto.**

| # | Titolo | Ruolo | Dipende da | Criteri principali |
|---|---|---|---|---|
| SD-0 | Il server dedicato nei documenti vincolanti | Architetto, poi Analista | approvazione | A-46 al posto di A-03; ARCHITETTURA §2, §6.4-§6.6, §7.1, §8.2 come §7; REQUISITI D-23, D-24, RF-02, RF-06; nessun codice |
| SD-1 | Prova tecnica: ospite senza personaggio e senza finestra (una sessione) | Developer rete | SD-0 | Sul loopback, il gioco con `--headless` apre una partita senza personaggio; due client headless entrano, si muovono, combattono un nemico di prova, cambiano luogo; si misurano memoria, CPU e banda; l'esito conferma o corregge i [da verificare] di §7, §9 |
| SD-2 | Modalità server | Developer rete | SD-1 | Argomenti e `server.json` di §2; 4 client; salvataggio a intervalli, allo spegnimento e all'uscita dell'ultimo, copie di riserva (§3); tempo fermo a server vuoto (§5 A); iscrizioni chiuse col rifiuto nuovo; la copia del server vince; testi nuovi in `testi.csv`; prova di livello 3 a più processi come `test-sessione` (avvio, ingresso, riavvio che ritrova i personaggi, spegnimento che salva, vecchia partita portata sul server) |
| SD-3 | Il pacchetto del server | Developer rete | SD-2 (e la risposta 1) | Preset d'esportazione del sistema scelto; `strumenti/pacchetto-server` (.ps1 e .sh) costruisce la cartella di §8 senza rete; `avvia-server.bat`, `avvia-server.sh`, `sanzen-server.service`, `server.esempio.json`, `ISTRUZIONI.md`; una prova avvia il pacchetto in locale e ci entra |
| SD-4 | Parere di sicurezza sul server dedicato | Security engineer | SD-2, SD-3 | Giudica §9.4, il servizio, le istruzioni; scrive le condizioni per aprire la porta |
| SD-5 | Review di SD-2 e SD-3 | Code reviewer C#/Godot | SD-2, SD-3 | Contro questa proposta approvata e ARCHITETTURA aggiornata da SD-0 |
| SD-6 | Installazione e collaudo sul server | **La persona** (con le istruzioni), poi Tester di gioco | SD-4, SD-5 | La persona segue ISTRUZIONI.md; collaudo da due case: entrare, giocare 30 minuti, uscire e rientrare ritrovando tutto, spegnere e riaccendere il server, «Versione diversa» con un gioco vecchio, iscrizioni chiuse |

Ordine: SD-0 → SD-1 → SD-2 → SD-3 → (SD-4, SD-5 insieme) → SD-6. SD-1 è corta apposta: se smentisce
un'ipotesi, si corregge la proposta prima di SD-2.

**Versione 2: dopo, quando la Versione 1 gira.**

| # | Titolo | Ruolo | Dipende da |
|---|---|---|---|
| SD-7 | Amministrazione: comandi della console e amministratore in gioco (§4.3) | Developer rete | SD-6 |
| SD-8 | Spostare un personaggio su un nuovo PC (`memberId` nuovo), deciso dall'amministratore | Developer rete | SD-7 |
| SD-9 | Chiave d'ingresso del server nel codice d'invito formato 3 (§6.1), se la persona la vuole | Developer rete, poi Security engineer | SD-6 |
| SD-10 | Esportazione «server dedicato» più leggera (§9.2) | Developer rete | SD-6 |

Il reset settimanale del dungeon resta la sua card (T-041/SNZ-41) e non aspetta il server: con la proposta
A del §5 funziona uguale sul server e su un PC.

## 11. Le domande per la persona (con la proposta)

1. **Il server è Windows o Linux?** (e ha un indirizzo IPv4 pubblico fisso?) Proposta: **Linux con IPv4
   fisso**, come le ipotesi del relay; la Versione 1 si fa per quel sistema, e lo script dell'altro c'è
   comunque. *(Windows / Linux)*
2. **Quando nessuno gioca, il mondo si ferma?** Proposta: **sì, si ferma** (A di §5): il dungeon si
   resetta ogni 7 giorni giocati e si ritrova tutto come lasciato. *(A: si ferma / B: scorre sempre /
   C: reset in giorni veri)*
3. **Gli amici entrano direttamente all'indirizzo del server, aprendo una porta UDP (27480) sul suo
   firewall?** Proposta: **sì, diretto**: il codice resta sempre lo stesso; il relay resta per chi ospita
   da casa. *(Diretto / Via relay)*
4. **Sul server ci va la partita che giocate oggi o una nuova?** Proposta: **quella di oggi**, copiata
   dal tuo PC (§3.3), così ognuno ritrova il suo personaggio. *(Quella di oggi / Nuova)*
5. **Chi non è ancora nella partita può entrare?** Proposta: **solo finché lo permetti tu**: iscrizioni
   aperte la prima sera, poi chiuse in `server.json`; la chiave d'ingresso nel codice (SD-9) dopo, solo
   se la vuoi. *(Sì, così / Sempre aperte / Chiave d'ingresso subito)*
