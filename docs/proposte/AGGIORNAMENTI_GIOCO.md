# Proposta — Il gioco nuovo arriva agli amici senza passare il file a mano

Stato: **proposta, da approvare** (nessun codice prima dell'approvazione). Data: 18/12/2026. Autore:
Architetto. Card: SNZ-336. Card sorella: SNZ-335 (lo script che aggiorna il server). Parere di sicurezza:
**da scrivere** (§7), sulla strada raccomandata.

## 0. In breve (per decidere)

**Oggi**: a ogni versione nuova la persona costruisce il gioco per Windows e passa il file agli amici a
mano. Chi ha ancora la versione di prima prova a entrare e legge «Versione diversa», senza sapere che cosa
fare.

**La proposta**: il gioco nuovo **lo prende il gioco stesso, dal server dedicato**, nel momento in cui
oggi legge «Versione diversa»:

1. Il server, oltre alla sua versione, tiene anche **il gioco per Windows della stessa versione**: arriva
   sul server nello stesso pacchetto, con lo script di SNZ-335. Niente posto nuovo, niente porta nuova,
   niente servizio esterno.
2. Quando un amico entra con una versione più vecchia, il server non dice solo «Versione diversa» ma
   anche «c'è la versione X»; il gioco mostra **«Aggiorna ora»**.
3. Il gioco scarica i file nuovi **attraverso il relay**, come fa per giocare, controlla **la firma della
   persona** e **l'impronta di ogni file** prima di usarli, poi si chiude e riparte nella versione nuova.
4. Se qualcosa non torna, non installa niente, lascia il gioco com'era e lo dice. La versione di prima
   resta accanto, per tornare indietro.

**Chi può pubblicare una versione**: solo chi ha la **chiave di firma** della persona, che sta sul suo PC,
protetta da una password, e **mai sul server**. Chi prendesse il server non potrebbe far installare agli
amici un gioco suo: senza la firma, il gioco lo rifiuta.

**Che cosa fa la persona ogni volta**: costruisce il pacchetto (un comando, come oggi), lo **firma**
scrivendo la sua password (un comando), lo copia sul server e lancia lo script di SNZ-335. Gli amici
premono «Aggiorna ora». **Una volta sola, all'inizio**: crea la chiave di firma e ne fa una copia su una
chiavetta; e passa agli amici a mano **l'ultima volta** la prima versione che sa aggiornarsi da sé.

**Costi**: 0 € in più. Il prezzo è il lavoro (≈ 5 card, §8) e il tempo di scaricamento attraverso il relay
(§4.4), da misurare.

Le domande per la persona sono in §9.

## 1. Com'è oggi

- La versione del gioco è `GameVersion.Current` (`core/Sanzen.Core/Common/GameVersion.cs`, oggi `0.1.0`);
  si alza a ogni build data agli amici. Accanto ci sono `protocolVersion` e `contentHash` (ARCHITETTURA
  §6.5).
- All'ingresso l'ospite (o il server) confronta le tre cose (`JoinPolicy`): versione o `protocolVersion`
  diversi → **«Versione diversa»** (`error.join.version_mismatch`). Il rifiuto **non dice quale versione
  ha l'ospite**: il client non sa se è lui a essere indietro o il server.
- Il gioco Windows si costruisce con `strumenti/build` (`build/windows`); il pacchetto del server con
  `strumenti/pacchetto-server` (`build/server`, ≈ 420 MB non compressi, .NET compreso). Il gioco
  Windows ha un peso simile [da misurare in AG-2].
- I salvataggi stanno nella cartella dell'utente (`user://`, in `AppData`), non nella cartella del gioco:
  cambiare i file del gioco non li tocca.
- Il server dedicato è raggiunto **solo dal relay**, senza porte aperte (A-46, SERVER_DEDICATO §6.1); il
  relay dà a ogni partita al più **6 Mbit/s per verso** (`limits.matchMbitPerSecond`).

## 2. Che cosa ogni strada deve avere comunque

Qualunque sia il posto da cui si scarica, la sicurezza **non sta nel posto ma nella firma**. Le parti
comuni, uguali per le tre strade di §3:

### 2.1 La firma della persona

- **Una coppia di chiavi** (ECDSA P-256 con SHA-256, già nel .NET: nessun pacchetto nuovo). La **chiave
  privata** la crea la persona sul suo PC con un comando del repository (`strumenti/chiave-rilascio`),
  cifrata con una password che sceglie lei; non la vede nessun agente, non va nel repository né sul
  server. La **chiave pubblica** è un file di testo nel repository (`gioco/dati/chiave-rilascio.pub`) e
  finisce dentro ogni gioco costruito.
- **Il manifesto**: un file di testo (`aggiornamento.json`) con la versione, il `protocolVersion`, il
  `contentHash`, e l'elenco dei file del gioco Windows con dimensione e **impronta SHA-256** di ognuno.
  Accanto, `aggiornamento.firma`: la firma del manifesto. La fa `strumenti/firma-rilascio`, che chiede
  la password alla persona; un agente non lo lancia (le chiavi sono gesti della persona).
- **Il controllo, prima di tutto**: il gioco scarica prima manifesto e firma, verifica la firma con la
  chiave pubblica che ha dentro, e **solo dopo** scarica i file; ogni file si controlla con la sua
  impronta prima di essere messo al suo posto. Niente si avvia finché tutto non torna.
- **Mai all'indietro**: il gioco accetta solo una versione **più alta** della sua. Chi ha preso il posto
  di scaricamento non può far tornare gli amici a una versione vecchia firmata (che poteva avere un
  difetto).
- **Le build degli agenti non sono firmate**: non possono arrivare agli amici da sole.

### 2.2 Come si sostituisce il gioco (Windows)

Un programma in esecuzione non può sovrascrivere i suoi file. Quindi, in quattro passi:

1. i file nuovi si scaricano in `aggiornamento/<versione>/`, dentro la cartella del gioco; un file a
   metà si riprende da dove si era fermato;
2. tutto controllato (firma e impronte), il gioco avvia **la versione nuova da quella cartella**, con
   un'opzione che le dice «installati», e si chiude;
3. la versione nuova aspetta che la vecchia sia chiusa, sposta i file vecchi in `precedente/`, mette i
   suoi al loro posto, riavvia il gioco dal solito posto e si chiude;
4. il gioco riavviato toglie `aggiornamento/`. Tiene **una** versione in `precedente/`.

Nessuna finestra nera: i passi 2 e 3 sono lo stesso gioco, avviato senza console. Il collegamento sul
desktop non cambia, perché il gioco resta nella stessa cartella.

### 2.3 Se fallisce

| Che cosa | Che cosa succede | Che cosa legge l'amico |
|---|---|---|
| Lo scaricamento si interrompe | i file a metà restano; al prossimo «Aggiorna ora» si riprende | «Scaricamento interrotto: riprova» |
| La firma non torna | si cancella tutto `aggiornamento/`, niente si avvia | «Aggiornamento non valido: avvisa chi gestisce il server» |
| L'impronta di un file non torna | quel file si cancella e si riscarica una volta; poi come sopra | come sopra |
| La versione offerta è più vecchia o uguale | non si scarica niente | «Versione diversa» come oggi |
| La cartella del gioco non è scrivibile (es. in `Programmi`) | niente si scarica | «Non posso aggiornare questa cartella: sposta il gioco in una cartella tua» |
| Il passo 3 non riesce a spostare un file | rimette `precedente/` com'era e riavvia la versione vecchia | «Aggiornamento non riuscito: riprova» |
| La versione nuova non parte | resta `precedente/` | le istruzioni dicono come rimetterla (due spostamenti di cartella) |

### 2.4 Che cosa non si fa

- **Niente firma del codice di Windows** (certificato Authenticode): costa ogni anno (contro D-44). Il
  gioco scarica i file da sé, quindi Windows non li segna «scaricati da internet» e non mostra
  l'avviso di SmartScreen; un antivirus potrebbe guardare con sospetto un programma che riscrive se
  stesso [da verificare nel collaudo di AG-5].
- **Niente aggiornamento di nascosto**: il gioco chiede sempre (§9, domanda 3).
- **Niente aggiornamento del server dal gioco**: il server lo aggiorna la persona, con SNZ-335.

## 3. Le tre strade

### Strada A — Dal server dedicato, attraverso il relay (raccomandata)

**Dove sta la versione nuova**: sul server, nella cartella della versione (`/opt/sanzen-server/<versione>/
client-windows/`), con manifesto e firma. Ci arriva nel pacchetto del server, che lo script del
repository costruisce con dentro anche il gioco Windows; lo installa lo script di SNZ-335. **Server e
gioco per gli amici sono per costruzione la stessa versione.**

**Come se ne accorge il gioco**: al «Versione diversa». Il rifiuto porta da adesso **la versione del
server** e se il server **ha l'aggiornamento**. Se il server è più avanti, il gioco mostra «C'è la
versione X. Aggiorna ora?»; se è il server a essere indietro, «Il server ha una versione più vecchia:
avvisa chi lo gestisce».

**Come si scarica**: nella stessa connessione col server, attraverso il relay, **prima dell'ingresso**.
Una piccola conversazione a parte, «aggiornamento 1», con messaggi a lunghezza fissa: «dammi il
manifesto», «dammi il file N dal byte B», e le risposte a pezzi. **Questo formato non cambia mai**, perché
deve funzionare proprio fra due versioni diverse; se un giorno servisse cambiarlo, si fa
«aggiornamento 2» accanto, e il server tiene anche l'1.

- Si scaricano **solo i file cambiati**: il manifesto ha l'impronta di ogni file, e il gioco tiene quelli
  che ha già uguali (il motore .NET, per esempio, cambia di rado).
- Il server dà al più **uno scaricamento alla volta per legame** e lo tiene **sotto i 4 Mbit/s**, per
  lasciare spazio a chi gioca nella stessa partita (il relay ne dà 6).

**Sicurezza**:

- *Firma*: §2.1. La chiave privata non sta sul server.
- *Chi può pubblicare*: chi ha la chiave e la password (la persona). Chi mette le mani sul server può
  solo **non dare** l'aggiornamento o darne uno che il gioco rifiuta.
- *Se il posto è compromesso* (il server di gioco, o la macchina): niente di installabile senza la firma;
  niente ritorno a versioni vecchie (§2.1). Restano lo stop del servizio (gli amici non aggiornano: si torna
  al file a mano) e il fatto, già detto nel parere del server (SERVER_DEDICATO_SICUREZZA §4.9), che il
  server di gioco sta sulla macchina di BroTeam.
- *Superficie nuova*: il server di gioco **risponde a richieste prima dell'ingresso**, da chiunque abbia
  il codice d'invito. Le richieste sono a lunghezza fissa, nominano un file **per numero** del manifesto
  (mai un percorso), e il server legge solo dalla cartella `client-windows/` della sua versione. Nessuna
  porta nuova: tutto passa dal relay come oggi.

**Che cosa fa la persona ogni volta**: costruisce il pacchetto (`strumenti/pacchetto-server`, che fa anche
il gioco Windows), lo firma (`strumenti/firma-rilascio`, con la password), lo copia sul server e lancia
lo script di SNZ-335. Basta: non c'è un secondo posto da aggiornare.

**Pro**: niente posto nuovo, niente servizio esterno, niente porta; server e gioco sempre allineati; lo
scaricano solo gli amici che hanno il codice d'invito; il momento in cui serve («Versione diversa») è
proprio quello in cui il gioco parla col server.

**Contro**: lento attraverso il relay (§4.4); occupa un legame del relay mentre scarica; il server di gioco
ha una parte nuova da scrivere e da far giudicare; il pacchetto del server pesa il doppio; se il server è
spento, non si aggiorna.

### Strada B — Da GitHub, nelle «release» di un repository

**Dove sta**: nelle release di un repository GitHub, un posto che la persona usa già. L'indirizzo
`…/releases/latest/download/aggiornamento.json` non cambia mai e porta sempre all'ultima.

**Come se ne accorge**: all'avvio, nel menu (una lettura piccola del manifesto), e al «Versione diversa».

**Come si scarica**: con HTTPS, veloce (pochi minuti al più anche per centinaia di MB, secondo la linea
dell'amico), e ripreso se si interrompe.

**Sicurezza**: firma uguale (§2.1). *Chi può pubblicare*: chi ha l'account GitHub della persona può
caricare file, ma senza la chiave di firma il gioco li rifiuta. *Se il posto è compromesso*: come per A.
Il server della persona non c'entra: **nessuna superficie nuova** sulla macchina di BroTeam.

**Il nodo**: se il repository di oggi è privato [da confermare dalla persona], gli amici non possono scaricare da un repository privato
senza un token, che **non si mette mai dentro un gioco** (lo leggerebbe chiunque). Serve quindi un
**repository pubblico** apposta, con solo le release: chiunque al mondo potrebbe scaricare il gioco (e,
con poco sforzo, leggerne il codice C#).

**Che cosa fa la persona ogni volta**: quello di A, **più** caricare manifesto, firma e file nella release
(trascinandoli nella pagina, o un comando che lo script le stampa). E **dopo** aver aggiornato il server,
o gli amici aggiornano prima del server e leggono di nuovo «Versione diversa».

**Pro**: veloce; niente carico sulla linea di BroTeam; il server di gioco non cambia; il gioco sa
dell'aggiornamento anche senza provare a entrare.

**Contro**: il gioco diventa pubblico; dipende da un servizio esterno; un gesto in più a ogni versione, e
due posti da tenere allineati.

### Strada C — Da BroTeam, come file sul sito (Caddy, porta 443)

**Dove sta**: in una cartella servita da Caddy, il proxy di BroTeam, sotto un indirizzo come
`https://<dominio>/sanzen/`. Nessuna porta nuova: la 443 c'è già.

**Sicurezza**: firma uguale. *Superficie nuova*: tocca la configurazione di **produzione di BroTeam**
(il `Caddyfile`), che oggi non sa niente di Sanzen; RELAY §5.5 aveva deciso che i due non dipendono l'uno
dall'altro. *Se il posto è compromesso*: come per A.

**Il nodo**: BroTeam oggi **non ha un dominio** e si entra col tunnel SSH (la guida di deploy di BroTeam); senza
dominio non c'è un certificato HTTPS valido per gli amici [un certificato per indirizzo IP è da
verificare]. Il dominio è una spesa che decide la persona.

**Che cosa fa la persona ogni volta**: quello di A, più copiare i file nella cartella servita da Caddy.

**Pro**: veloce, niente servizio esterno, il gioco non diventa pubblico (si può tenere un indirizzo non
elencato, ma non è un segreto).

**Contro**: lega Sanzen al rilascio di BroTeam; serve il dominio; un secondo posto da tenere allineato.

## 4. A confronto

### 4.1 In una tabella

| | A — dal server, via relay | B — GitHub pubblico | C — Caddy di BroTeam |
|---|---|---|---|
| Porte nuove | nessuna | nessuna | nessuna (la 443 c'è) |
| Servizio esterno | no | sì (GitHub) | no |
| Il gioco diventa pubblico | no | **sì** | no (indirizzo non elencato) |
| Server e gioco allineati | **sempre** | a mano | a mano |
| Gesti in più a ogni versione | **firmare** | firmare + caricare | firmare + copiare |
| Velocità | lenta (§4.4) | **veloce** | **veloce** |
| Superficie nuova sulla macchina di BroTeam | il server di gioco risponde prima dell'ingresso | **nessuna** | il `Caddyfile` di produzione |
| Serve prima | niente | un repository pubblico | il dominio |
| Lavoro | ≈ 5 card | ≈ 4 card | ≈ 4 card, più una di BroTeam |

### 4.2 Che cosa resta uguale per tutte

La firma (§2.1), la sostituzione (§2.2), i fallimenti (§2.3), «mai all'indietro», l'ultima consegna a mano
della prima versione che sa aggiornarsi.

### 4.3 Perché A

La persona ha sempre scelto ciò che sta in casa: il relay suo al posto di una rete privata esterna, nessuna
porta aperta, 0 €. A non chiede niente di nuovo fuori da quello che c'è, non rende pubblico il gioco e
**non lascia mai server e gioco su versioni diverse**, che è proprio il problema di oggi. La lentezza è il
suo prezzo, e si paga una volta per versione.

**Se la misura di AG-2 dice che uno scaricamento tipico supera i 10 minuti** anche coi soli file cambiati,
la proposta torna alla persona con B al posto di A: le parti di §2 restano le stesse, cambia solo da dove
si scarica (AG-3 diventa la lettura di un indirizzo HTTPS).

### 4.4 Quanto è lenta A (stime, da misurare)

A 4 Mbit/s si scaricano ≈ 30 MB al minuto. Il gioco Windows intero (≈ 150-250 MB compresso, [da misurare])
vuol dire **5-8 minuti** per un amico; con i soli file cambiati (di solito il `.pck` dei dati e il codice
del gioco) [da misurare] meno. Se i quattro aggiornano insieme, il relay dà 6 Mbit/s a tutta la partita:
la prima volta, dopo una versione grande, si arriva a **20-30 minuti** per l'ultimo. Il traffico mensile del
server cresce di ≈ 1 GB per versione.

## 5. Il formato, per le card

- **`aggiornamento.json`**: `{ "formato": 1, "gameVersion": "0.2.0", "protocolVersion": 18, "contentHash":
  "…", "file": [ { "percorso": "Sanzen.exe", "byte": 123, "sha256": "…" }, … ] }`. I percorsi sono
  relativi, senza `..`, con `/`; il gioco rifiuta il manifesto che ne ha uno diverso.
- **`aggiornamento.firma`**: la firma ECDSA P-256 / SHA-256 dei byte esatti di `aggiornamento.json`, in
  base64, una riga.
- **Le versioni** si confrontano come numeri (`0.10.0` è dopo `0.9.0`): `GameVersion.Current` resta
  `MAGGIORE.MINORE.CORREZIONE`.
- **Il rifiuto per versione** porta `serverGameVersion` e `aggiornamento: true|false` (strada A). Questo
  campo e la conversazione «aggiornamento 1» stanno fuori dal `protocolVersion` e non cambiano più.
- Il codice che legge manifesto e firma e confronta le versioni sta in `core/Sanzen.Core` (senza Godot),
  coi test; il gioco lo usa (regola 3 del repository).

## 6. La prima volta e la chiave

1. La persona crea la chiave (`strumenti/chiave-rilascio`, una password sua) e ne copia **il file
   cifrato** su una chiavetta. La chiave pubblica entra nel repository con una card.
2. Si costruisce la prima versione che sa aggiornarsi; la persona la firma, la mette sul server con
   SNZ-335 e **la passa agli amici a mano un'ultima volta**, dicendo di tenerla in una cartella loro (non
   in `Programmi`).
3. Dalla versione dopo, «Aggiorna ora».

**Se la chiave si perde**: si crea una chiave nuova e la prima versione che la porta si passa di nuovo a
mano. **Se la chiave è rubata** (file e password): lo stesso, subito, e la persona avvisa gli amici di non
premere «Aggiorna ora» finché non hanno la versione nuova a mano.

## 7. Il parere del security engineer

**Da scrivere** sulla strada raccomandata (A), prima dell'approvazione della persona, in
`docs/proposte/AGGIORNAMENTI_GIOCO_SICUREZZA.md`. I punti da giudicare:

1. la firma (algoritmo, dove sta la chiave, password, copia di riserva, che cosa si fa se è rubata);
2. «mai all'indietro» e il manifesto (percorsi, dimensioni, ordine dei controlli);
3. la conversazione «aggiornamento 1» del server: richieste prima dell'ingresso, limiti, file per numero,
   sola lettura, sulla macchina di BroTeam (SERVER_DEDICATO_SICUREZZA §4.9);
4. la sostituzione dei file su Windows (cartella scrivibile, `precedente/`, niente console);
5. che cosa non deve finire nel pacchetto (la chiave privata, la password).

## 8. Le card proposte (da aprire dopo l'approvazione)

| Card | Ruolo | Che cosa |
|---|---|---|
| **AG-0** | Architetto | ARCHITETTURA: la sezione degli aggiornamenti, la decisione a registro, il rifiuto per versione col campo nuovo |
| **AG-1** | Developer (core) | manifesto, firma, confronto delle versioni e controllo dei percorsi in `Sanzen.Core`, coi test (un manifesto firmato di prova, con una chiave di prova del repository, diversa da quella vera) |
| **AG-2** | Devops | `strumenti/chiave-rilascio`, `strumenti/firma-rilascio` (gesti della persona); il pacchetto del server con dentro il gioco Windows e il manifesto; **la misura** del peso e del tempo di §4.4; le istruzioni (`server/ISTRUZIONI.md`, «Aggiornare»); con SNZ-335 |
| **AG-3** | Developer Godot (rete) | il server: il rifiuto con la sua versione, la conversazione «aggiornamento 1», un legame alla volta, il tetto di banda; la prova sul loopback col relay di prova |
| **AG-4** | Developer Godot | il client: «Aggiorna ora», lo scaricamento ripreso, i controlli, la sostituzione di §2.2, i testi di §2.3 in `testi.csv`; il collaudo della persona con due versioni vere |

Prima di AG-3 e AG-4: il parere di §7. La consegna a mano dell'ultima volta (§6) è un gesto della persona,
dopo AG-4.

## 9. Le domande per la persona

1. **Da dove si scarica?** Proposta: **dal server, attraverso il relay** (A), con il ritorno a GitHub (B)
   solo se la misura dice più di 10 minuti per uno scaricamento tipico.
2. **Chi firma le versioni?** Proposta: **solo tu**, con una chiave sul tuo PC protetta da una password, e
   una copia cifrata su una chiavetta. Nessun agente la tocca.
3. **Il gioco aggiorna da solo o chiede?** Proposta: **chiede** («Aggiorna ora» al «Versione diversa»),
   niente scaricamenti di nascosto.
4. **Quante versioni vecchie tiene ogni PC?** Proposta: **una**, in `precedente/`, per tornare indietro a
   mano.
5. **Va bene passare agli amici a mano un'ultima volta la prima versione che si aggiorna da sé, in una
   cartella loro (non in `Programmi`)?** Proposta: **sì**, la sera in cui si aggiorna anche il server.
