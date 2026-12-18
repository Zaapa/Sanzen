# Proposta — Il server dedicato: una partita sempre accesa sul server

Stato: **approvata dalla persona il 18/12/2026, con le risposte di §11**. Data: 18/12/2026. Autore:
Architetto. Card: SNZ-288 (proposta), SNZ-290 (SD-0: questa revisione e i documenti vincolanti).

**Le decisioni della persona (18/12/2026)**, che questa revisione applica: il server è **Linux con IPv4
fisso**; quando nessuno è collegato **il mondo si ferma** (§5 A); sul server va **una partita nuova**, non
la copia di quella di oggi (§3.3); si entra **sempre col relay**: **nessuna porta UDP aperta** sul
server, che apre la sua partita su `sanzen-relay` come l'ospite di oggi (§6). Le iscrizioni seguono la
proposta di §4.2 (aperte la prima sera, poi chiuse).

Dalla SD-0 (SNZ-290) sono vincolanti `docs/ARCHITETTURA.md` 1.62 (A-46 al posto di A-03) e
`docs/REQUISITI.md` 0.13 (D-85). Il resto di questa proposta vale come specifica delle card di §10, che
lo rendono codice nell'ordine scritto lì; la forma del relay per la partita sempre accesa (§6.4) è la
card **SD-11**, vincolante quando la sua review la approva.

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

1. **Una prima versione minima, presto** (§10, «Versione 1»): il server tiene una partita nuova, salva
   bene (a intervalli, allo spegnimento, con copie di riserva), e gli amici entrano col codice d'invito
   del server, che passa dal relay. Niente amministrazione dal gioco: arriva dopo.
2. **Ognuno ritrova il suo personaggio** come oggi: è legato al suo PC (il «membro»), non a chi ospita.
3. **Quando non c'è nessuno, il mondo si ferma**: il tempo non scorre, il dungeon non si resetta, i
   nemici non si muovono. È la regola di oggi a gioco chiuso (D-17, D-23), e la teniamo.
4. **Si entra sempre dal relay**, col codice d'invito del server, che **non cambia** fra un riavvio e
   l'altro (la «partita fissa» del relay, SD-11); sul server non si apre nessuna porta. Entra solo chi è
   già membro della partita, più i nuovi quando l'amministratore apre le iscrizioni.
5. **L'ospite di oggi resta**: chi vuole può ancora ospitare dal suo PC, come adesso.
6. **Ogni aggiornamento del gioco va copiato anche sul server**: server e giocatori devono avere la
   stessa versione, o il server rifiuta l'ingresso («Versione diversa»).

**Che cosa fa la persona, una volta**: copia sul server la cartella del pacchetto, crea la chiave del
server e la mette sul server e nel relay, avvia lo script, manda agli amici il codice d'invito. Nessuna
porta da aprire. Le istruzioni passo passo stanno nel pacchetto (§8). Nessun agente entra nel server.

Le risposte della persona alle domande sono in §11.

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
  errore, apertura e rinnovo della partita sul relay; mai la chiave del server, il segreto della partita,
  il codice d'invito (sta in un file suo, §6.1) né il contenuto dei salvataggi;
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
| `campaign` | Quale partita tenere: `"nuova"` per crearne una al primo avvio (dopo, il server scrive qui il suo `campaignId`), o il `campaignId` di una partita già in `dati-server/campaigns/` | `"nuova"` |
| `campaignName` | Il nome della partita nuova | `"Sanzen"` |
| `port` | La porta UDP **locale** del peer ENet, da cui il server parla col relay. **Non si apre nel firewall**: il server manda verso il relay e riceve solo le sue risposte (§6.1) | **27480** (la 27450 è del relay, se stanno sulla stessa macchina) |
| `relayKeyFile` | Il file con la **chiave del server** (§6.4), che apre la partita fissa sul relay | `<cartella>/chiave-server` |
| `relayMatch` | Il numero della partita fissa, lo stesso scritto nella configurazione del relay (§6.4) | — (obbligatorio) |
| `relayAddress` | Indirizzo e porta di controllo del relay a cui il server parla | quelli di `parametri.json`, come per l'ospite di oggi |
| `acceptNewMembers` | Se chi non è ancora membro della partita può entrare e creare un personaggio | `true` al primo avvio, poi la persona lo mette a `false` (§4.2) |
| `autosaveMinutes` | Ogni quanti minuti reali salva, anche se non è cambiato niente | 5 |
| `backupsKept` | Quante copie di riserva tenere (§3.2) | 48 |
| `pauseWhenEmpty` | Il tempo si ferma quando non c'è nessuno (§5) | `true` |

La forma del file la fissa la card SD-2 con la sua `schemaVersion` (§11.5 di ARCHITETTURA); un campo
sbagliato ferma l'avvio con un messaggio chiaro nel registro, invece di partire con valori inventati.

### 2.4 Gli script di avvio

Il server è **Linux** (decisione del 18/12, §9.1): nel pacchetto (§8) c'è lo script Linux, che entra
nella sua cartella e avvia il gioco con `--headless -- --server --cartella=dati-server`. Uno script
Windows (`avvia-server.bat`) non fa parte della Versione 1.

- `avvia-server.sh` (Linux): si lancia da terminale; per farlo partire da solo e ripartire se cade, il
  pacchetto porta un file di servizio `systemd` (`sanzen-server.service`, utente proprio, niente root)
  che la persona copia e attiva coi comandi scritti nelle istruzioni.
- Lo script **non** si riavvia in un ciclo infinito da sé: se il server cade per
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

### 3.3 La partita del server è nuova

**Decisione del 18/12**: sul server va **una partita nuova**, creata dal server al primo avvio con
`"campaign": "nuova"`; la partita che il gruppo gioca oggi **non** si copia sul server e resta sui PC,
dove si può continuare a ospitarla come adesso (ha un altro `campaignId`, quindi le due non si
confondono). Sul server ognuno crea un personaggio nuovo (§4.1), anche chi oggi ospita.

Portare sul server una partita che esiste già **non è più la strada della Versione 1**: il server sa
comunque aprire un `campaignId` già presente in `dati-server/campaigns/` (lo stesso codice che riapre la
sua partita dopo un riavvio), e quella è l'unica via per **rimettere sul server una copia più recente**
della partita del server stesso (§6.3) o una copia di riserva (§3.2). Le istruzioni (§8) non spiegano
come copiarci la partita di oggi, e la prova di SD-2 non la chiede.

## 4. Personaggi e amministrazione

### 4.1 Chi possiede i personaggi

Niente cambia: **ogni personaggio è del suo membro** (`memberId`, RF-04), non di chi ospita. Il server
non ha un membro suo e non ha personaggi. Chi entra ritrova il suo personaggio dove l'ha lasciato (D-42);
chi è nuovo lo crea (T-011), se il server accoglie nuovi membri (§4.2). Chi oggi ospita, sul server entra
come un client qualunque e, poiché la partita è nuova (§3.3), crea il suo personaggio come gli altri.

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
- Per arrivare all'ingresso serve prima il **codice d'invito** del server: il relay lascia passare solo
  chi porta il segreto della partita fissa (§6.4). Poi il `memberId`, un numero casuale di 128 bit che
  nessuno conosce se non lo si copia, con le iscrizioni chiuse fa da chiave personale. Nessuno dei due è
  un'autenticazione vera (viaggiano in chiaro, come oggi tutto il traffico): fra amici basta (A-09), da
  confermare nel parere di sicurezza (§9.4).

### 4.3 Chi crea la partita e chi la amministra

- **La crea** il server, una volta, al primo avvio con `"campaign": "nuova"` (§3.3).
- **La amministra** chi ha accesso alla macchina del server: oggi solo la persona. Amministrare, nella
  Versione 1, vuol dire: avviare e fermare lo script, cambiare `server.json`, rimettere una copia di
  riserva, aggiornare il pacchetto, cambiare il codice d'invito (§6.4). Tutto a mano, coi passi delle
  istruzioni.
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

| | **A. Si ferma quando è vuoto** (decisa) | B. Scorre sempre | C. Scorre sempre, reset in giorni veri |
|---|---|---|---|
| Tempo | Si ferma all'uscita dell'ultimo, riparte all'ingresso del primo | Scorre a 20 min per giorno anche senza nessuno | Scorre sempre |
| Dungeon | Si resetta ogni 7 giorni **giocati**, come oggi (D-59) | Si resetta ogni 2 h 20 reali: quasi sempre resettato al rientro | Si resetta a un giorno e un'ora reali (es. lunedì alle 6), uguale per tutti |
| Nemici, risorse, corpi | Congelati: si trova tutto come lasciato | Ricrescono e scadono mentre si è via (i corpi spariscono dopo 3 giorni di gioco = 1 ora reale) | Come B |
| Regole che cambiano | Nessuna: D-17 e D-23 restano veri («a partita aperta» diventa «con almeno un giocatore») | D-17 e D-23 cambiano; il server lavora sempre | D-59, D-73, T-041 da riscrivere; un calendario nuovo |
| Lavoro | Piccolo (SD-2) | Piccolo, ma conseguenze di gioco grandi | Grande |

**Decisa: A** (la persona, 18/12: «Sì, si ferma»). È la regola di oggi, non cambia niente del gioco già deciso, e a server vuoto il server
non lavora (consuma quasi niente). I **nemici** non hanno bisogno di una regola nuova: il server simula
solo i luoghi con un giocatore dentro (§6.4), quindi senza nessuno non c'è niente da simulare.

Due dettagli della proposta A:

- **Chi è nel dungeon quando cade il reset** (D-73: l'avviso e i 5 minuti reali per uscire) è un caso che
  succede solo con qualcuno collegato: non cambia.
- **Chi esce dentro il dungeon** ritrova il dungeon com'era, perché il tempo è fermo; se intanto un altro
  ha giocato fino al reset, rientra nel punto salvato e la regola di T-041 decide (oggi: ricompare con la
  protezione di `dungeon.returnProtectionSeconds`). Non serve niente di nuovo.

## 6. La rete

### 6.1 Come si entra: sempre dal relay

**Decisione del 18/12**: si entra **sempre col relay**, e sul server **non si apre nessuna porta**. Il
server apre la sua partita su `sanzen-relay` come l'ospite di oggi (ARCHITETTURA §6.2, `RelayTransport`):
crea il peer ENet sulla porta locale `port`, parla col canale di controllo del relay, lega ogni client in
arrivo con `BIND` e libera i legami con `RELEASE`. Gli amici incollano il codice d'invito in «Unisciti» e
passano dal relay come oggi.

- **Niente porta aperta**: ogni flusso lo comincia il server verso il relay (controllo, `POLL`, `BIND`),
  e il server riceve solo le risposte del relay su quei flussi, come un ospite dietro il router di casa.
  Il firewall del server resta chiuso in ingresso e non chiede nessuna regola nuova. [da verificare in
  SD-1 sul loopback e in SD-6 sul server vero: il firewall lascia passare le risposte UDP dei flussi
  aperti dal server; se il relay sta sulla stessa macchina, vedi §9.3]
- **Il codice d'invito** è di **formato 2** (ARCHITETTURA §6.2), senza formati nuovi: l'indirizzo
  pubblico e la porta client del relay (quelli di `parametri.json`), numero e segreto della **partita
  fissa** (§6.4), e `0.0.0.0` porta `0` come indirizzo di rete locale, così il client va **subito al
  relay** senza tentare il diretto (nessuna interfaccia sta nella sottorete di `0.0.0.0`). Il server lo
  scrive in `dati-server/codice-invito.txt`, leggibile solo dal suo utente, e nel registro scrive solo
  «Codice d'invito in dati-server/codice-invito.txt»; la persona lo manda agli amici una volta.
- **Il codice non cambia** fra un riavvio e l'altro del server o del relay, perché numero e segreto della
  partita fissa stanno nella configurazione del relay (§6.4). Cambia solo quando la persona cambia il
  segreto, per esempio se il codice è finito in mani sbagliate.
- **Il relay di oggi non basta** così com'è: a ogni `OPEN` dà numero e segreto nuovi (il codice
  cambierebbe a ogni riavvio), chiude ogni partita dopo 12 ore (`limits.maxMatchHours`) e lascia 4
  legami per partita, pensati per 3 client più quello che riceve «Partita piena». Che cosa gli serve è
  in §6.4, card **SD-11**.
- **Il diretto non c'è**: il server non ascolta da internet e non scrive codici di formato 1; un
  `ip:porta` scritto a mano verso il server non trova niente.

### 6.2 Chiave del server, chiave del gruppo e versione

- **La chiave del gruppo** (A-27) resta com'è per chi ospita da casa; il server **non la usa e non la
  conosce**. Il server apre la sua partita con una **chiave del server**, sua (§6.4): chi ha la chiave del
  gruppo non può prendere la partita del server, e la chiave del server non apre partite normali.
- **La versione del gioco**: l'ingresso controlla come oggi `gameVersion`, `protocolVersion` e
  `contentHash` (§6.5 di ARCHITETTURA, A-26). Il server è un gioco come gli altri, quindi **va aggiornato
  a ogni rilascio** del gioco: la persona copia il pacchetto nuovo (§8, «Aggiornare»), lasciando
  `dati-server` dov'è. La partita salvata si aggiorna da sola (migrazioni, A-13), come sui PC.
- **La versione del relay** sale a 3 con SD-11 (§6.4, punto 9): come per la 2 (SNZ-74), il relay nuovo e
  il gioco che lo parla si rilasciano insieme.

### 6.3 Che cosa cambia per i giocatori e per l'ospite di oggi

- **Per i giocatori**: niente da installare né configurare, nessuna chiave del gruppo. «Unisciti» col
  codice del server. Un testo nuovo per il rifiuto «iscrizioni chiuse» (§4.2), e il testo «Il server si è
  fermato» al posto di «L'ospite ha lasciato la partita» quando chi chiude è il server (un'informazione in
  più nell'ultimo messaggio; `protocolVersion` sale una volta in SD-2). Se il server è spento, il relay
  non ha la partita fissa e «Unisciti» dice ciò che dice oggi per una partita chiusa
  (`error.join.match_closed`); SD-2 decide se serve un testo suo per il server («Il server non è
  acceso»), che il client riconosce dal codice con l'indirizzo locale `0.0.0.0`.
- **L'ospite di oggi resta possibile**, tutto com'è: «Ospita», il relay, il diretto in rete locale. La
  partita di oggi resta sui PC (§3.3) ed è un'altra partita: ospitarla non tocca quella del server.
  Attenzione invece alle **due copie della partita del server**: ognuno ne riceve una copia a ogni
  salvataggio (A-08), e se qualcuno la ospitasse dal suo PC mentre il server è acceso, le due copie si
  separerebbero. La regola delle istruzioni: la partita del server si gioca sul server; se il server è
  fermo a lungo, chi ha la copia più recente la ospita da casa e, alla fine, la persona rimette quella
  copia sul server (§3.3). Il confronto delle revisioni di T-012 avvisa chi sbaglia.

### 6.4 Il relay per una partita sempre accesa (card SD-11, proposta)

Il server è un ospite che non se ne va mai: al relay servono un **codice stabile**, **niente chiusura
dopo 12 ore** e un **rinnovo** che lo tenga sotto controllo. Che cosa cambia nel relay (cartella `relay/`
e messaggi in `core/Sanzen.Core/Net/Relay/`):

1. **La partita fissa in configurazione.** La configurazione del relay guadagna `fixedMatches`, una lista
   con **al più una** voce nella Versione 1 (una di più ferma l'avvio del relay con un errore chiaro):
   `{ "matchNumber": <32 bit, diverso da 0>, "secretFile": "/etc/sanzen-relay/segreto-server",
   "serverKeyFile": "/etc/sanzen-relay/chiave-server", "maxLinks": 4 }`. Il segreto (64 bit) e la chiave
   del server (128 bit) stanno in due file, come la chiave del gruppo: fuori dal repository, montati in
   sola lettura, letti all'avvio. Le partite aperte con `OPEN` non ricevono mai quel numero.
   `relay.esempio.json` mostra la voce, senza segreti.
2. **`CLAIM`: aprire la partita fissa.** Dal canale di controllo, come `OPEN`: numero, nonce, istante e
   HMAC-SHA256 della chiave del server su tipo, numero, nonce e istante, riempito a 64 byte. Il relay
   controlla che il numero sia in `fixedMatches`, l'istante (scarto `clockSkewSeconds`), l'HMAC e che il
   nonce non sia già stato visto nella finestra dello scarto; risponde come a `OPEN`: numero, segreto
   (dal file) e un gettone dell'ospite nuovo, più la scadenza dell'affitto (punto 5). Da lì `POLL`,
   `BIND`, `RELEASE` e `CLOSE` sono quelli di oggi.
3. **Il codice stabile.** Numero e segreto vengono dalla configurazione: ogni `CLAIM` dà lo stesso
   codice, anche dopo un riavvio del relay (la partita fissa si perde con la memoria del relay, e il
   server la riprende col `CLAIM`).
4. **Riprendere.** Un `CLAIM` valido mentre la partita fissa è già aperta (il server ripartito dopo una
   caduta, prima dei 30 s d'inattività) chiude la vecchia coi suoi legami e dà un gettone nuovo: il
   server non aspetta, e il vecchio gettone non vale più.
5. **Niente chiusura dopo 12 ore, ma un affitto da rinnovare.** `limits.maxMatchHours` non vale per la
   partita fissa. Il `CLAIM` dà un affitto di `limits.fixedLeaseHours` (12, in configurazione); il server
   lo rinnova con **`RENEW`** (numero, gettone, nonce, istante, HMAC della chiave del server) **ogni
   ora**, e il relay risponde con la nuova scadenza senza toccare legami, numero, segreto e gettone.
   Senza un rinnovo valido la partita fissa si chiude alla scadenza, come oggi ogni partita dopo 12 ore:
   una chiave del server cambiata o tolta dalla configurazione spegne la partita al più tardi alla
   scadenza, e subito col riavvio del relay.
6. **L'inattività** resta quella di oggi: 30 s senza traffico dall'ospite. Il server manda `POLL` ogni
   secondo anche a mondo fermo, quindi scatta solo se il server è caduto o isolato.
7. **Il server, dalla sua parte** (lavoro di SD-2): all'avvio fa il `CLAIM`; se il relay non risponde o
   rifiuta, riprova dopo 5 s e poi raddoppiando fino a 60 s, senza smettere, e lo scrive nel registro solo
   quando lo stato cambia (aperta, persa, rifiutata col motivo); rinnova ogni ora; se per 30 s nessun
   `POLL` ha risposta, o il relay dice che la partita non c'è, torna al `CLAIM`. I giocatori collegati in
   quel momento cadono (tornano al menu col messaggio di oggi) e rientrano con lo stesso codice.
8. **I posti.** `maxLinks` 4 per la partita fissa: i 4 giocatori del server, che non è un giocatore. Il
   quinto lo rifiuta il relay, e il client legge «Partita al completo, riprova tra poco» (`ASK`, versione
   2). La partita fissa **non conta** in `maxMatches` né in `maxMatchesPerHostAddress`: le partite da
   casa restano 4.
9. **La versione del protocollo del relay** sale a **3** per `CLAIM`, `RENEW` e le loro risposte; i
   messaggi di oggi non cambiano forma.
10. **Il log del relay**, come RELAY §5.3: `CLAIM` accettato o rifiutato (col motivo), ripresa, rinnovo,
    scadenza, chiusura; mai chiave, segreto, gettone né indirizzi interi.

**Com'è stata fatta (SNZ-295)**, dove la forma precisa più dei punti di sopra (relay/README.md, «Il
protocollo in breve», punto 8; i tipi in `core/Sanzen.Core/Net/Relay/`):

- `CLAIM` e `RENEW` hanno la stessa forma di 64 byte: [intestazione][numero 4][gettone 8, a zero nel
  `CLAIM`][nonce 8][istante 8][HMAC 32]. Il nonce è di **64 bit** (non 128 come in `OPEN`), perché `RENEW`
  porta anche il gettone e la richiesta resta di 64 byte; l'HMAC copre l'intestazione, quindi il tipo.
- Risposte: `CLAIMED` [numero][segreto][gettone][affitto in secondi], 28 byte; `RENEWED` [numero][affitto],
  12 byte. Un rifiuto nuovo, `TakenOver` (7): lo riceve solo chi manda il gettone che la partita fissa
  aveva prima dell'ultima ripresa, e non conta come credenziale sbagliata; così il server distingue
  «ripresa da un altro» (S-8) da «il relay non la ha più».
- Il server manda col `CLAIM` anche la domanda della versione (`PROBE`): se il relay risponde a quella e
  tace al `CLAIM`, il registro dice «rifiutata» (chiave o numero), altrimenti «persa» (R-3). I tempi sono
  in `FixedMatchPlan` (5 s raddoppiando fino a 60 s, `RENEW` ogni ora, 30 s senza risposte).
- `relayMatch` in `server.json` è obbligatorio: senza, il server non parte. Il relay scrive ogni ora la
  riga della partita fissa col contatore delle riprese (R-4); `limits.fixedLeaseHours` va da 2 a 168.

**Le condizioni di sicurezza di SD-11** (le giudica il parere di SD-4, prima che il relay nuovo vada sul
server):

- **S-1** La chiave del server è di **128 bit casuali**, diversa dalla chiave del gruppo. La crea la
  persona sul server (il comando è nelle istruzioni, §8); sta in due file, uno del relay e uno del server,
  leggibili solo dal rispettivo utente (permessi 600; per il relay montato in sola lettura); mai nel
  repository, nel pacchetto, nei log, in `server.json`.
- **S-2** Il segreto della partita fissa è di **64 bit casuali**, in un file del relay; lo crea la
  persona. Cambiarlo (file nuovo e riavvio del relay) è il modo di **revocare il codice d'invito**.
- **S-3** `CLAIM` e `RENEW` sono autenticati con HMAC-SHA256 su tipo, numero, nonce e istante; scarto al
  più `clockSkewSeconds` (60 s); un nonce già visto nella finestra si rifiuta; il confronto dell'HMAC è a
  tempo costante. Un `CLAIM` o un `RENEW` sbagliato conta fra gli errori dell'indirizzo (5 in un minuto,
  poi 10 minuti ignorato), come un `JOIN` sbagliato.
- **S-4** Nessuna amplificazione: richieste riempite a 64 byte, risposte più corte; a un pacchetto non
  valido non si risponde, e un `CLAIM` per un numero che non è in configurazione è un pacchetto non
  valido (nessun indizio su quali numeri esistano).
- **S-5** Per la partita fissa valgono i limiti di oggi: banda 6 Mbit/s per verso, 4 legami, 5 richieste
  al secondo per indirizzo, blocco dopo 5 `JOIN` sbagliati. Al più una partita fissa nella Versione 1.
- **S-6** La partita fissa vive solo finché è rinnovata (affitto di 12 ore); togliere la voce da
  `fixedMatches` e riavviare il relay la spegne subito; l'interruttore del relay (relay/README.md,
  «Fermare») spegne anche lei.
- **S-7** Il relay non legge il traffico ENet e non lega la partita fissa a un indirizzo: il `CLAIM` vale
  da qualunque indirizzo che abbia la chiave (il server può cambiare macchina). Per questo la chiave del
  server è la sola cosa da proteggere, e S-1 la tiene in due file soli.
- **S-8** Ogni ripresa (punto 4) si scrive nel log del relay con un contatore: un furto della chiave si
  vede come riprese che la persona non ha fatto, e si chiude con S-1 (chiave nuova) e S-2 (codice nuovo).

**Le prove di SD-11**: livello 1 del relay (codec di `CLAIM` e `RENEW`, HMAC, nonce ripetuto, istante
fuori scarto, ripresa col gettone vecchio che non vale più, affitto scaduto e rinnovato col tempo finto,
numero sconosciuto senza risposta, la partita fissa fuori da `maxMatches`, configurazione con due voci
rifiutata) e livello 3 (`strumenti/test-net`: il relay vero sul loopback con chiave e segreto di prova
generati al volo, un ospite di prova che fa `CLAIM`, due client che entrano col codice, riavvio del relay
e ripresa con lo stesso codice). Il rilascio del relay sul server segue la decisione del 12/12 (RELAY
§10: «Il devops, con permesso»); il devops non è nella squadra di SNZ, quindi chi coordina decide chi lo
prepara, e il gesto sul server resta della persona.

## 7. Che cosa va cambiato nell'architettura

Fatto da SD-0 (SNZ-290) in `docs/ARCHITETTURA.md` 1.62 e `docs/REQUISITI.md` 0.13:

- **A-03 è sostituita da A-46**: «Ospite autorevole: un giocatore che ospita (listen server) **oppure il
  gioco in modalità server, senza finestra e senza personaggio, su una macchina Linux sempre accesa, che
  apre la sua partita sul relay** (la partita fissa, §6.4). Le regole d'autorità (§6.1 di ARCHITETTURA)
  sono le stesse; niente migrazione a caldo».
- §2 e §6.6: l'uscita del server; §6.4: i luoghi caricati sono solo quelli dei giocatori (il server non è
  in nessun luogo) e il tempo fermo a server vuoto; §6.5: i posti (4 client), il rifiuto «iscrizioni
  chiuse», la copia del server che vince; §6.2: la partita fissa del relay (rimando a §6.4 di questa
  proposta, vincolante con SD-11); §8.2: il salvataggio a intervalli e le riserve; §7.1: la cartella
  `server/` del pacchetto.
- REQUISITI: D-23 («a partita aperta» = «con almeno un giocatore collegato» sul server), D-24 (chi ospita,
  anche il server), RF-02 (4 giocatori collegati al server, sempre dal relay), RF-06 (salvataggio a
  intervalli e allo spegnimento), e la decisione nuova **D-85** con le risposte del 18/12.
- **Rischi tecnici da provare prima** (SD-1): oggi alcune regole guardano «il terreno dell'ospite», cioè
  il luogo dove sta il suo personaggio (§6.1, «In verticale»; §6.4); senza personaggio il server deve
  tenere costruiti i luoghi dei giocatori e solo quelli. E con `--headless` le animazioni che muovono le
  armi e le zone colpite (§7.4) devono girare come con la finestra [da verificare in SD-1].

## 8. Il pacchetto e le istruzioni per la persona

Agli agenti sono vietati Docker e SSH, e il server lo tocca solo la persona: quindi il prodotto è un
**pacchetto da copiare**, che la persona mette sul server da sé.

Contenuto (una cartella `Sanzen-server-<versione>`, anche in un `.tar.gz`):

- il gioco esportato per **Linux x86_64** (§9.1);
- `avvia-server.sh` e `sanzen-server.service`;
- `server.esempio.json`, da copiare in `dati-server/server.json`;
- **`ISTRUZIONI.md`**: i passi, scritti per chi non è tecnico, ognuno con «che cosa devi vedere» dopo:
  1. copiare la cartella sul server, in una cartella dell'utente del servizio;
  2. creare `dati-server` e `server.json` dall'esempio, con `"campaign": "nuova"` (§3.3) e il numero
     della partita fissa in `relayMatch`;
  3. **nessuna porta da aprire**: il firewall del server resta com'è. Si creano invece, coi comandi
     esatti, la **chiave del server** (128 bit) e il **segreto della partita fissa** (64 bit); la chiave va
     in `dati-server/chiave-server` (permessi 600) e, col segreto, nei file del relay; la voce
     `fixedMatches` va nella configurazione del relay, che si riavvia (il relay dev'essere già quello di
     SD-11, §6.4);
  4. avviare lo script e leggere nel registro «Partita aperta sul relay» e «Codice d'invito in
     dati-server/codice-invito.txt»;
  5. entrare dal proprio PC con quel codice e creare il personaggio;
  6. chiudere le iscrizioni quando tutti sono entrati;
  7. farlo partire all'accensione (il servizio `systemd`);
  8. fermarlo, aggiornarlo, rimettere una copia di riserva, **cambiare il codice d'invito** (segreto nuovo
     e riavvio del relay, S-2), spegnerlo del tutto (l'interruttore: fermare il servizio e togliere la
     partita fissa dalla configurazione del relay).

Il pacchetto lo costruisce uno script del repository (`strumenti/pacchetto-server`, SD-3), sulla macchina
di sviluppo, senza rete.

## 9. Sistema, build, risorse, sicurezza

### 9.1 Linux

**Decisione del 18/12**: il server è **Linux con IPv4 fisso**. Il gioco oggi si esporta solo per
**Windows** (`gioco/export_presets.cfg`, `strumenti/build`): serve un'esportazione **Linux x86_64** (un
preset nuovo, SD-3). Godot .NET la fa dalla stessa macchina Windows, se i **modelli d'esportazione**
installati comprendono Linux [da verificare in SD-1: è un gesto della persona se mancano, §5 di
ARCHITETTURA]. Il .NET va dentro il pacchetto: sul server non si installa niente. Un pacchetto Windows
non fa parte della Versione 1.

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
S10). Col relay sempre in mezzo, la banda di gioco passa due volte per quella macchina (dal client al
relay e dal relay al server): sul loopback non pesa sulla linea. Se server e relay stanno sulla stessa
macchina, `relayAddress` può essere `127.0.0.1` o l'indirizzo pubblico, mentre il codice d'invito porta
sempre l'indirizzo pubblico del relay [da verificare in SD-6 quale dei due attraversa il contenitore del
relay].

### 9.4 Sicurezza (da far giudicare nel parere di SD-4)

- **Che cosa si apre: niente.** Sul server nessuna porta in ingresso, né UDP né TCP, e nessuna pagina di
  gestione: il server manda solo verso il relay (§6.1). Il traffico di gioco arriva al server solo
  attraverso i legami del relay, cioè da chi ha presentato il segreto della partita fissa. Resta esposto,
  a chi ha il codice, ciò che è esposto oggi con un ospite (ENet e i messaggi del protocollo), ma per
  molto più tempo, perché il server è sempre acceso.
- **Chi può entrare**: chi ha il codice d'invito (segreto di 64 bit), il gioco della stessa versione **ed**
  è membro della partita (o le iscrizioni sono aperte). Il traffico è in chiaro come oggi: chi controlla
  la rete in mezzo potrebbe leggere il segreto e un `memberId`. Fra amici è accettato oggi (A-09, RELAY
  §5.1); da confermare.
- **La chiave del server e la partita fissa**: le condizioni S-1 … S-8 di §6.4.
- **Isolamento** del server di gioco, come il relay (RELAY §6): utente proprio senza privilegi, nessun
  accesso ai file, ai segreti e al database di BroTeam se sta su quella macchina; limiti di memoria e CPU
  nel servizio `systemd`; il registro senza indirizzi interi né segreti, e il codice d'invito solo nel suo
  file (§6.1).
- **Se un giorno lo si vuole spegnere subito**: fermare il servizio, o togliere la partita fissa dal relay
  (passo 8 delle istruzioni).
- Il parere arriva **prima** che il relay di SD-11 vada sul server e prima dell'installazione (SD-4 prima
  di SD-6). Il security engineer non è nella squadra di SNZ: chi coordina decide chi dà il parere.

## 10. Le card proposte

Numeri provvisori SD-nn; le card le crea chi coordina. Il security engineer e il devops non sono oggi
nella squadra di SNZ: chi coordina decide se aggiungerli o a chi dare il loro lavoro; l'installazione sul
server la fa comunque **la persona**, coi passi di §8.

**Versione 1: la partita sempre accesa, presto.**

| # | Titolo | Ruolo | Dipende da | Criteri principali |
|---|---|---|---|---|
| SD-0 | Il server dedicato nei documenti vincolanti (**SNZ-290**) | Architetto, poi Analista | approvazione | A-46 al posto di A-03; ARCHITETTURA §2, §6.2, §6.4-§6.6, §7.1, §8.2 come §7; REQUISITI D-23, D-24, RF-02, RF-06 e D-85; nessun codice |
| SD-1 | Prova tecnica: ospite senza personaggio e senza finestra (una sessione) | Developer rete | SD-0 | Sul loopback, il gioco con `--headless` apre una partita senza personaggio; due client headless entrano, si muovono, combattono un nemico di prova, cambiano luogo; si misurano memoria, CPU e banda; l'esportazione Linux si fa dalla macchina di sviluppo; l'esito conferma o corregge i [da verificare] di §6.1, §7, §9 |
| SD-11 | Il relay per una partita sempre accesa: partita fissa, `CLAIM`, `RENEW` (§6.4) | Developer rete | SD-0 | I punti 1-10 e le condizioni S-1 … S-8 di §6.4; versione del protocollo del relay 3; `relay.esempio.json` e relay/README.md (la partita fissa, cambiare chiave e segreto, spegnerla); le prove di livello 1 e 3 di §6.4; le prove del relay di oggi restano verdi |
| SD-2 | Modalità server | Developer rete | SD-1, SD-11 | Argomenti e `server.json` di §2; 4 client; la partita fissa sul relay: `CLAIM`, rinnovo ogni ora, ripresa e tentativi di §6.4 punto 7, codice di formato 2 con `0.0.0.0:0` in `codice-invito.txt`; **nessuna porta in ascolto per internet**: il server comincia ogni flusso verso il relay; partita nuova al primo avvio (§3.3); salvataggio a intervalli, allo spegnimento e all'uscita dell'ultimo, copie di riserva (§3); tempo fermo a server vuoto (§5 A); iscrizioni chiuse col rifiuto nuovo; la copia del server vince; testi nuovi in `testi.csv`; prova di livello 3 a più processi col relay vero sul loopback, come `test-sessione` (avvio, ingresso col codice, riavvio del server che ritrova i personaggi e ridà lo stesso codice, riavvio del relay e ripresa, spegnimento che salva) |
| SD-3 | Il pacchetto del server | Developer rete | SD-2 | Preset d'esportazione Linux x86_64; `strumenti/pacchetto-server` (.ps1 e .sh) costruisce la cartella di §8 senza rete; `avvia-server.sh`, `sanzen-server.service`, `server.esempio.json`, `ISTRUZIONI.md` coi passi di §8; una prova avvia il pacchetto in locale (dove si può) e ci entra col codice |
| SD-4 | Parere di sicurezza sul server dedicato e sulla partita fissa | Security engineer (o chi decide chi coordina) | SD-11, SD-2, SD-3 | Giudica §9.4, S-1 … S-8, il servizio e le istruzioni; scrive le condizioni per mettere il relay nuovo e il server in linea |
| SD-5 | Review di SD-11, SD-2 e SD-3 | Code reviewer C#/Godot | SD-11, SD-2, SD-3 | Contro questa proposta e ARCHITETTURA aggiornata da SD-0 |
| SD-6 | Installazione e collaudo sul server | **La persona** (con le istruzioni), poi Tester di gioco | SD-4, SD-5 | Il relay di SD-11 sul server (rilascio col permesso della persona); la persona segue ISTRUZIONI.md; collaudo da due case: entrare col codice, giocare 30 minuti, uscire e rientrare ritrovando tutto, spegnere e riaccendere il server (stesso codice), riavviare il relay (stesso codice), «Versione diversa» con un gioco vecchio, iscrizioni chiuse, nessuna porta aperta sul server |

Ordine: SD-0 → (SD-1, SD-11 insieme) → SD-2 → SD-3 → (SD-4, SD-5 insieme) → SD-6. SD-1 è corta apposta:
se smentisce un'ipotesi, si corregge la proposta prima di SD-2.

**Versione 2: dopo, quando la Versione 1 gira.**

| # | Titolo | Ruolo | Dipende da |
|---|---|---|---|
| SD-7 | Amministrazione: comandi della console e amministratore in gioco (§4.3) | Developer rete | SD-6 |
| SD-8 | Spostare un personaggio su un nuovo PC (`memberId` nuovo), deciso dall'amministratore | Developer rete | SD-7 |
| ~~SD-9~~ | **Tolta** (18/12): la chiave d'ingresso nel codice di formato 3 serviva al diretto. Col relay sempre, il segreto della partita fissa fa già da chiave d'ingresso (§4.2), e si cambia col file del segreto (S-2) | — | — |
| SD-10 | Esportazione «server dedicato» più leggera (§9.2) | Developer rete | SD-6 |

Il reset settimanale del dungeon resta la sua card (T-041/SNZ-41) e non aspetta il server: con la scelta
A del §5 funziona uguale sul server e su un PC.

## 11. Le domande per la persona e le risposte (18/12/2026)

1. **Il server è Windows o Linux?** Risposta: **«Linux con IPv4 fisso»**. Si fa la Versione 1 solo per
   Linux (§2.4, §8, §9.1).
2. **Quando nessuno gioca, il mondo si ferma?** Risposta: **«Sì, si ferma»** (A di §5): il dungeon si
   resetta ogni 7 giorni giocati e si ritrova tutto come lasciato.
3. **Gli amici entrano direttamente o via relay?** La proposta era il diretto, con una porta UDP aperta.
   Risposta: **«Sempre col relay»**: niente porta aperta sul server, si entra col codice d'invito tramite
   `sanzen-relay`, e il server apre la partita sul relay come un ospite di oggi (§6.1). Ne vengono la
   partita fissa del relay (§6.4, SD-11) e la cancellazione di SD-9.
4. **Sul server la partita di oggi o una nuova?** La proposta era quella di oggi. Risposta: **«Una
   nuova»** (§3.3): ognuno crea un personaggio nuovo sul server; la partita di oggi resta sui PC.
5. **Chi non è ancora nella partita può entrare?** Lasciata alla proposta: **iscrizioni aperte la prima
   sera, poi chiuse** in `server.json` (§4.2).
