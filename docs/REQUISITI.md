# Requisiti funzionali — Sanzen

> **Versione 0.11** — progetto BroTeam **SNZ**. Fonti: `docs/fonti/chat-chatgpt.md` (sessione di game
> design, GDD fino alla 0.7; i rimandi `[chat §n]` indicano il blocco `=== n ===`), le risposte
> dell'utente alle 10 domande dell'analista (giro 1, `[Q n]`), la conferma dell'utente del 09/12/2026
> delle proposte dell'analista (`[conf. 09/12]`: D-34 … D-42, già PA-01 … PA-06 e PA-10 … PA-12) e la
> scelta dell'utente del 09/12/2026 su motore e rete (D-43 … D-45, già PA-07; il dettaglio tecnico è in
> `docs/ARCHITETTURA.md`) e la scelta dell'utente del 09/12/2026 sui ruoli del team (D-46, già PA-08).
> Dalla 0.6, le decisioni dell'utente del 09/12/2026 sull'estendibilità (D-47 … D-52: approvate le
> decisioni A-16 … A-24 di `docs/ARCHITETTURA.md` §11; niente mod; rifiuto all'ingresso di chi ha dati
> di gioco diversi): RF-08, RNF-06 … RNF-08.
> Dalla 0.7 (12/12/2026, card SNZ-65): la decisione della persona del 12/12/2026 sulla proposta del
> relay (`docs/proposte/RELAY.md` §10) aggiorna D-44 e RF-02.
> Dalla 0.8 (12/12/2026, card SNZ-11): la persona, dopo il collaudo, cambia D-42 e RF-03: chi rientra
> ricomincia dall'ultimo punto in cui era.
> Dalla 0.9 (12/12/2026): la persona, giocata la prova della camera, decide «approvo la terza persona»:
> D-53 supera la vista isometrica di D-01. Nuovi §5.11 (RF-100 … RF-104), RNF-09 e i punti aperti
> PA-13 … PA-15; ritocchi in §1, §7 e RF-01. Il come è in `docs/ARCHITETTURA.md` 1.5 (§7.3, §7.5, §7.6).
> Dalla 0.10 (12/12/2026, card T-067): la persona chiude PA-15 e chiede la vista frontale (D-54, RF-106); dalla SNZ-88 lì si
> colpisce davanti al personaggio.
> Dal 13/12/2026 (card SNZ-23): la persona non vuole ora e giorno a schermo: D-56 e RF-30.
> Dalla 0.11 (15/12/2026): la persona descrive i dungeon: D-57 … D-71 (D-69 chiude PA-16); superate D-15, D-16 e, per i
> dungeon, D-28; superati RF-70, RF-72, RF-73; nuovo §5.12 (RF-110 … RF-123); nuovi punti aperti PA-17 … PA-26; ritocchi in §4, §7, §8.
> Le decisioni dell'utente sono in §3; i punti ancora aperti in §9.

## 1. Visione

**Sanzen** è un roguelite d'azione cooperativo in **3D voxel in terza persona**, con la camera sopra la
spalla del personaggio (D-53), per **1-4 giocatori** che condividono sempre la stessa partita privata. L'ispirazione è **"Stardew Valley con il
focus sui dungeon"**: i giocatori vivono tra una **città** gestita dal gioco e un **campo base** che
costruiscono insieme, e attraverso un **portale** invadono regioni fantasy; in ogni regione c'è un
**dungeon** da scovare e affrontare. Nel dungeon la morte costa tutto ciò che si ha addosso, e i
nemici che uccidono i giocatori **si evolvono e se ne ricordano**, anche dopo il reset.

Il dungeon è il motore economico: ciò che se ne estrae si lavora al campo base (ogni personaggio ha
il suo mestiere, il **job**) e si vende agli NPC della città, per reinvestire in strutture ed
equipaggiamento.

Obiettivo: **prima un gioco privato** per l'utente e i suoi amici; la pubblicazione si valuterà dopo
[Q1]. Gioca su **PC Windows**, con **tastiera e mouse o controller**, in cooperativa **solo online**
[Q5]. Lingue: **italiano e inglese** [Q10].

## 2. Pilastri [chat §4]

1. **Dungeon** per bioma, con nemici che evolvono quando uccidono i giocatori.
2. **Campo base** costruito dai giocatori.
3. **Mondo**: città e regioni esplorabili.
4. **Personaggio**: razze, classi, sottoclassi e job.
5. **Relazioni con gli NPC**.
6. **Automazione** della base e del dungeon.
7. **NPC assoldabili**: lavoratori e mercenari.

La MVP copre 1, 2, 3 e una parte minima di 4 e 5; 6 e 7 vengono dopo (§8).

## 3. Decisioni dell'utente

| # | Tema | Decisione | Fonte |
|---|------|-----------|-------|
| D-01 | Genere e vista (vista cambiata il 12/12/2026) | Roguelite / dungeon crawler d'azione, 3D voxel. La vista **isometrica** è superata: vale la terza persona di D-53 | [chat §2]; la vista, D-53 |
| D-02 | Giocatori | Da 1 a 4, cooperativi | [chat §2], [Q4] |
| D-03 | Cooperativa | Una partita privata, sempre condivisa fra i membri del gruppo | [chat §6] |
| D-04 | Combattimento | Azione in tempo reale con abilità e tempi di ricarica (cooldown) | [chat §6] |
| D-05 | Morte | Si perde tutto ciò che si ha addosso, **equipaggiamento compreso** | [chat §6] |
| D-06 | Due hub | **Città**: NPC e luoghi gestiti dal gioco, i giocatori non vi costruiscono. **Campo base**: i giocatori vi costruiscono le strutture dei job e della raccolta | [chat §8] |
| D-07 | Job | I job hanno una struttura fisica al campo base | [chat §8] |
| D-08 | Economia | Si vende agli NPC della città: si guadagnano **monete** e **reputazione con quel singolo NPC** | [chat §8] |
| D-09 | Regioni | Biomi fantasy raggiunti tramite **portale**; ogni bioma contiene un dungeon che va **prima scovato**, poi il gruppo decide quando affrontarlo | [chat §8] |
| D-10 | Oggetti persi | I compagni possono recuperarli dal corpo e scappare; i nemici che hanno ucciso possono appropriarsene | [chat §8] |
| D-11 | Blocco del morto | Un giocatore morto non rientra nello stesso dungeon finché il dungeon non viene resettato | [chat §8] |
| D-12 | Campo base | Condiviso da tutti i membri | [chat §10] |
| D-13 | Regioni persistenti | Una regione non si rigenera a ogni ingresso | [chat §10] |
| D-14 | Persistenza del dungeon | Si conserva la scoperta; si rigenera ciò che serve a una nuova spedizione | [chat §10] |
| D-15 | Reset (**superata il 15/12/2026 da D-59**) | **A tempo**: il dungeon resta com'è stato lasciato per un periodo, poi si resetta | [chat §12] |
| D-16 | Avvio del timer (**superata il 15/12/2026 da D-59**: il reset non parte più all'uscita dell'ultimo) | Quando **tutti** i giocatori sono usciti dal dungeon | [chat §14] |
| D-17 | A gioco chiuso | Il dungeon resta **completamente congelato** | [chat §14] |
| D-18 | Cause dell'evoluzione | Morti dei giocatori, vittorie dei nemici, tempo trascorso | [chat §14] |
| D-19 | Livelli dell'evoluzione | Il singolo nemico, la sua specie (i tratti passano ai nuovi esemplari dopo il reset) e il dungeon (memoria che orienta le spedizioni future) | [chat §16] |
| D-20 | Percorsi evolutivi | Ogni specie ha un albero di stadi prestabilito (es. Goblin → Veterano → Capo); le mutazioni si scelgono dalla storia del dungeon | [chat §18] |
| D-21 | Nome | Il gioco si chiama **Sanzen** | [Q1] |
| D-22 | Dopo la morte | Si conservano **livelli e abilità**; si rinasce **al campo base**; gli oggetti non recuperati restano **al nemico che ha ucciso, anche dopo il reset** | [Q2] |
| D-23 | Tempo | **Calendario** a giorni con giorno/notte, **senza stagioni** nella MVP; timer di reset ed evoluzione si misurano in **tempo di gioco**, che scorre solo a partita aperta | [Q3] |
| D-24 | Chi ospita | **Qualunque membro** del gruppo può ospitare la partita; si gioca con chi c'è, **anche da soli** | [Q4] |
| D-25 | Proprietà | **Inventario, livelli e abilità individuali** per personaggio; base e strutture condivise | [Q4] |
| D-26 | Piattaforma | PC Windows; tastiera e mouse e controller; cooperativa solo online | [Q5] |
| D-27 | Job esclusivi | Ogni personaggio ha **un job**, e **solo chi ha quel job** usa le strutture di quel job | [Q6] |
| D-28 | Costruzione del mondo (**per i dungeon superata il 15/12/2026 da D-58**; per le regioni vale ancora) | Regioni **disegnate a mano**; dungeon **ricomposti a ogni reset** da stanze disegnate a mano | [Q7] |
| D-29 | Il voxel | Stile grafico **con interazioni mirate**: nodi di risorse da raccogliere, alcuni oggetti distruttibili, costruzione a lotti al campo base. Il mondo non è modificabile a blocchi | [Q8] |
| D-30 | MVP | "Un giro completo" (§7) | [Q9] |
| D-31 | Evoluzione visibile | **Ibrida**: gli stadi evolutivi cambiano l'aspetto; le mutazioni minori possono restare nascoste | [Q10] |
| D-32 | Tono | **Cozy** negli hub (città, campo base), **cupo** nei dungeon | [Q10] |
| D-33 | Grafica e audio della MVP | **Segnaposto** | [Q10] |
| D-34 | Cambio di ospite (già PA-01) | A ogni salvataggio la copia della partita va a tutti i membri presenti; chi ospita usa la propria copia; se chi entra ne ha una più recente, il gioco lo dice a entrambi prima di procedere | conferma dell'utente del 09/12/2026 |
| D-35 | Classe (già PA-02) | La classe si sceglie alla creazione ed è fissa | conferma dell'utente del 09/12/2026 |
| D-36 | Job nella MVP e gioco da soli (già PA-03) | 2 job: Fabbro e Alchimista; due personaggi possono avere lo stesso job; chi non ha un job compra in città la versione di base dei suoi prodotti; dopo la MVP un NPC assunto può lavorare nelle strutture dei job mancanti | conferma dell'utente del 09/12/2026 |
| D-37 | Fuoco amico (già PA-04) | Non c'è | conferma dell'utente del 09/12/2026 |
| D-38 | Fine della giornata (già PA-05) | La giornata si chiude quando dormono tutti i presenti; senza sonno il tempo continua; niente stamina nella MVP | conferma dell'utente del 09/12/2026 |
| D-39 | Oggetti al nemico (già PA-06) | Passano al nemico uccisore quando tutti i giocatori sono usciti dal dungeon; se l'uccisore è già morto, restano sul corpo e si perdono al reset | conferma dell'utente del 09/12/2026 |
| D-40 | Luoghi diversi (già PA-10) | Ogni giocatore viaggia per conto suo: i giocatori possono stare in luoghi diversi | conferma dell'utente del 09/12/2026 |
| D-41 | Reputazione e monete (già PA-11) | La reputazione con un mercante è del gruppo; le monete sono del personaggio e si perdono alla morte come il resto | conferma dell'utente del 09/12/2026 |
| D-42 | Rientrare in partita (già PA-12; cambiata il 12/12/2026) | Chi rientra compare **nell'ultimo punto in cui era**, in qualunque luogo, con ciò che aveva addosso; se è in un **dungeon**, per qualche secondo **non subisce danni** (parametro). Vale per tutti: chi si unisce, l'ospite e chi gioca da solo. Solo il personaggio nuovo comincia al campo base; ci torna anche chi ha un ultimo punto non più valido (scelta prudente di chi sviluppa, non della persona) | decisione della persona del 12/12/2026: «preferirei che a prescindere ti ricolleghi nell'ultimo punto, se sei in un dungeon al rientro hai qualche secondo di invulnerabilità»; sostituisce la conferma del 09/12/2026 (rientro al campo base) |
| D-43 | Motore (già PA-07) | **Godot 4, edizione .NET, con C#** | scelta dell'utente del 09/12/2026 |
| D-44 | Rete (già PA-07; aggiornata il 12/12/2026) | **Fra case diverse** il collegamento passa per un **relay** sul server di BroTeam, che inoltra i dati della partita senza leggerli: nessuna porta da aprire sul router, nessun programma né account per gli amici. Chi ospita apre la partita con la **chiave del gruppo** (inserita una volta nelle opzioni) e mostra un **codice d'invito** che gli amici usano per entrare. **In rete locale** si gioca diretto; dove il router apre la porta in automatico (UPnP) il diretto resta possibile; l'indirizzo dell'ospite scritto a mano resta accettato. Il relay è **sempre acceso**, coi suoi limiti e un interruttore per spegnerlo; lo mette e lo aggiorna il devops, **con un permesso della persona per ogni rilascio**. Tailscale e ZeroTier **non** sono più il ripiego consigliato; niente inoltro manuale della porta nel frattempo; il punch-through non si fa ora. **Costo 0 € in più** (il server c'è già). Dettaglio in `docs/proposte/RELAY.md` e `docs/ARCHITETTURA.md` (A-27) | scelta dell'utente del 09/12/2026; aggiornata dalla decisione della persona del 12/12/2026 sulla proposta del relay: «Sì, approvo», «Il devops, con permesso», «No, aspetto il relay»; punch-through: non ora |
| D-45 | Prova tecnica sulla rete | Prima di "Ospitare e unirsi a una partita" (T-009) si fa una **prova tecnica della rete** a tempo, al più una sessione (T-059) | scelta dell'utente del 09/12/2026 |
| D-46 | Ruoli del team (già PA-08) | Restano **PM, analista, architetto, documentatore**. Si aggiungono ruoli specializzati: **Developer Godot (C#)** — gameplay e UI in Godot/C#, `Sanzen.Core` testato con `dotnet test`, anche strumenti e build; **Developer rete** — Godot MultiplayerAPI, UPnP, prove con più processi headless; **Game designer** — regole, dati di gioco in JSON, bilanciamento (PA-09 passa a lui); **Level designer** — regioni e stanze (`.livello`); **Voxel artist** — modelli e animazioni voxel (`.voxt`); **Code reviewer C#/Godot** e **Tester di gioco** (prove headless più liste di collaudo a occhio per l'utente), al posto dei generici tarati su Angular/FastAPI. **Vincolo**: questi ruoli non esistono ancora né nel plugin né nell'app BroTeam; i loro nomi tecnici li fisserà quella modifica | scelta dell'utente del 09/12/2026 |
| D-47 | Contenuti nei dati (A-16, A-17) | Razze, classi, job, abilità, oggetti, strutture, ricette, mercanti, specie con i loro stadi e biomi sono **definizioni nei file di dati** del gioco, lette all'avvio in registri e controllate tutte insieme. Il codice **non decide mai sull'identificativo** di un contenuto: aggiungere un contenuto è aggiungere dati, modelli e testi | approvazione dell'utente del 09/12/2026 |
| D-48 | Nucleo componibile (A-18 … A-21) | Personaggi, nemici e NPC condividono gli stessi componenti di combattimento; i comportamenti diversi (effetti delle abilità, cervelli dei nemici, composizione del dungeon, interazioni) sono **strategie scelte per nome** dai dati; le parti del gioco reagiscono a **eventi di dominio** invece di chiamarsi fra loro; ogni registrazione sta in **un punto solo** | approvazione dell'utente del 09/12/2026 |
| D-49 | Posto dei luoghi (A-22) | Il posto di un luogo nel mondo lo assegna l'ospite quando lo carica: un bioma o un dungeon in più non richiede posti fissi | approvazione dell'utente del 09/12/2026 |
| D-50 | Versioni dei salvataggi (A-23) | Ogni cambio del salvataggio alza la sua versione e porta la conversione dalla versione prima, provata su un file campione; un salvataggio fatto da una versione **più recente** del gioco si rifiuta con un messaggio | approvazione dell'utente del 09/12/2026 |
| D-51 | Stessa versione, stessi dati (A-24) | All'ingresso in una partita online il gioco confronta versione del protocollo e impronta dei dati di gioco (`protocolVersion`, `contentHash`); nessuna compatibilità fra versioni diverse. Un giocatore con **dati di gioco diversi** da quelli dell'ospite **viene rifiutato** con «Dati di gioco diversi» | decisione dell'utente del 09/12/2026 |
| D-52 | Niente mod | Per ora niente mod né contenuti caricati da cartelle esterne: i dati stanno nel gioco e viaggiano con lui | decisione dell'utente del 09/12/2026 |
| D-53 | Vista in terza persona | La camera sta **dietro e sopra la spalla** del personaggio, con un tasto che **cambia spalla**; la gira il giocatore, col mouse o con la levetta destra, e al centro dello schermo c'è un mirino. Sostituisce la vista isometrica di D-01, che si toglie del tutto | decisione della persona del 12/12/2026, dopo aver giocato la prova (ramo `prova-camera`): «approvo la terza persona» |
| D-54 | Dove guarda il corpo, e vista frontale | Il corpo guarda **sempre verso il mirino**, cioè dove guarda la camera (già PA-15). Un tasto **tenuto premuto** porta la camera davanti al personaggio, per vederlo in viso, girando senza avvicinarsi né cambiare altezza (SNZ-91); al rilascio torna dietro la spalla. Intanto si colpisce comunque davanti al personaggio (SNZ-88) | decisione della persona del 12/12/2026: «Per quanto riguarda la telecamera prevediamo semplicemente un tasto che ci gira la telecamera verso il fronte del player, per il resto l'omino guarda e si muove verso puntatore»; dopo averla provata: «Il movimento che fa la telecamera quando teniamo premuto V non mi piace molto, inoltre zoomma sul character chiudendo appunto la visione. consiglio di tenere la telecamente alla stessa alezza di sempre semplicemente è rivolta verso dietro»; dopo il cambio immediato: «mi andava bene l'animazione che ruotava, semplicemente non andava bene l'altezza e lo zoom. ora come ora il cambio camera è troppo istantaneo»; sui colpi (SNZ-88): «quando siamo in telecamera diversa cliccando V dobbiamo comunque poter attaccare verso avanti» |
| D-55 | Il portale sta in città | Ai dungeon si va dalla città: il portale della città porta nella regione, dove il dungeon va scovato (D-09). Dal campo base si va solo in città | decisione dell'utente del 13/12/2026: «Il portale, nel campo base non esiste, noi accediamo ai dungeon dalla città» |
| D-56 | Ora e giorno mai a schermo | In gioco né l'ora né il giorno sono scritti a schermo: il tempo che passa si capisce dalla **luce**. Li dice solo un **orologio**, un oggetto nel mondo da consultare (una card a parte, dopo SNZ-23). La schermata «Continua» mostra ancora il giorno della partita salvata | decisione della persona del 13/12/2026: «non voglio che sia scritto e a vista l'orario ne il calendario, se si consulta un orologio a livello di oggetto in mappa possiamo saperlo» |
| D-57 | Vista nel dungeon | Nel dungeon la camera è **sempre in terza persona** (D-53). La prima persona dentro gli edifici (SNZ-161, dietro un flag spento) non vale nel dungeon | la persona, 15/12/2026: «Si per il dungeon è giusto che sia in terza persona» |
| D-58 | Dungeon dal seme | Le stanze del dungeon sono **generate proceduralmente da un seme**. Supera D-28 per i dungeon (le regioni restano disegnate a mano). Che cosa il seme genera lo dice D-69 | la persona, 15/12/2026: «per i dungeon pensavo a stanze generate proceduralmente con un seed» |
| D-59 | Reset settimanale | Il dungeon si resetta **ogni settimana di gioco**. Fino al reset si può **rientrare** e provare a completarlo. Supera D-15 e D-16. Che cos'è la settimana, chi è dentro al reset e che cosa resta: PA-18, PA-19 | la persona, 15/12/2026: «( è possibile rientrare nel dungeon e provare a completarlo prima che si resetti ) i reset avvengono ogni settimana di game» |
| D-60 | Difficoltà che cresce | Se **non è completato** entro il reset, il dungeon **aumenta di difficoltà** (quanto e come: PA-21) | la persona, 15/12/2026: «Se non completato entro reset il dungeon aumenta di difficoltà» |
| D-61 | Ricompense del completamento | Completare il dungeon dà **laute ricompense** (che cosa vuol dire «completare» e che cosa si riceve: PA-22) | la persona, 15/12/2026: «Al completamento fornisce laute ricompense» |
| D-62 | Stanze di tipi diversi | Il dungeon mescola stanze **platform**, **puzzle**, **zone segrete** a cui si accede con **magie specifiche** (PA-23), **trappole** e **loot nascosti** | la persona, 15/12/2026: «Ci saranno misti di stanze platformer, puzzle, magie specifiche per accedere a zone segrete, trappole, loot nascosti» |
| D-63 | Mappa del dungeon | Nel dungeon i giocatori hanno una **mappa che si scrive man mano** che il dungeon viene esplorato | la persona, 15/12/2026: «I giocatori all'interno del dungeon avranno una mappa che verrà scritta man mano che il dungeon viene esplorato» |
| D-64 | Furtività | Alcune zone si possono affrontare **di nascosto**, se i nemici non si accorgono dei giocatori | la persona, 15/12/2026: «Alcune zone possono essere affrontate in modo stealth se i nemici non si accorgono della presenza dei player» |
| D-65 | Piani | Ogni dungeon ha **più piani**, e ogni piano ha il modo di **raggiungere il piano successivo** (quanti: PA-17) | la persona, 15/12/2026: «Ogni dungeon ha x piani, ogni piano ha il modo di raggiungere il piano successivo» |
| D-66 | Temi | **Ogni 5 piani** il dungeon **cambia tema**; nei piani intermedi il cambiamento è **graduale** (come: PA-17) | la persona, 15/12/2026: «Ogni 5 piani il dungeon cambia di tema, nei piani intermedi il cambiamento avviene gradualmente» |
| D-67 | Misure grandi | Corridoi e stanze **molto grandi**, per ospitare i combattimenti (quanto: PA-24) | la persona, 15/12/2026: «I corridoi e le stanze devono essere molto grandi per ospitare eventuali fight, punti di riposo» |
| D-68 | Punti di riposo | Nel dungeon ci sono **punti di riposo** (che cosa danno: PA-25) | la stessa frase di D-67 |
| D-69 | Che cosa genera il seme (chiude PA-16) | Stanze, corridoi e zone speciali sono **disegnati a mano**; il seme li **assembla con un senso**: un percorso principale dall'ingresso al passaggio (o al boss) con deviazioni, regole di adiacenza fra i pezzi e un ritmo fra combattimento, puzzle, platform e riposo (le regole sono in T-039). La forma dei pezzi non si genera | la persona, 15/12/2026: «Si, pensavo che possiamo disegnare un tot di stanze corridoi e zone particolari e assemblarle proceduralmente con un "senso"» |
| D-70 | Quanti piani (chiude in parte PA-17) | Un dungeon ha **da 20 a 50 piani**; il numero sta nella definizione di ogni dungeon | la persona, 15/12/2026: «Un dungeon puo avere dai 20 ai 50 piani» |
| D-71 | Rientro al piano lasciato (rettificata il 15/12/2026) | Chi è uscito **rientra nel piano che aveva lasciato**, senza arrotondamenti. Di chi è il piano di rientro, dove si arriva, che cosa succede alla morte e al reset: PA-26. *Versione di prima, **superata il 15/12/2026**: si rientrava nel piano lasciato arrotondato per difetto al multiplo di 5 (43 → 40, 46 → 45), dalla frase «i player una volta usciti possono rientrare nel piano che avevano lasciato a multiplo di 5 per difetto, quindi 43 = 40 , 46 = 45».* | la persona, 15/12/2026: «rettifico, si torna semplicemente dove si era lasciato nessun multiplo di 5 in difetto» |

## 4. Glossario

- **Partita**: il mondo condiviso del gruppo (città, campo base, regioni, dungeon, personaggi).
- **Membro**: un giocatore che ha un personaggio nella partita.
- **Ospite**: il membro che, in una sessione, tiene aperta la partita e accoglie gli altri.
- **Sessione**: il tempo in cui la partita è aperta da un ospite.
- **Addosso**: l'equipaggiamento indossato più l'inventario del personaggio.
- **Spedizione**: il tempo fra il primo ingresso nel dungeon e l'uscita di tutti i giocatori.
- **Reset**: dal 15/12/2026, la ricomposizione del dungeon da un **seme nuovo**, una volta per **settimana di gioco** (D-59). *Fino alla 0.10: la ricomposizione allo scadere del timer, superata.*
- **Settimana di gioco**: 7 giorni del calendario (proposta, PA-18).
- **Seme**: il numero da cui si ricava, sempre uguale, la composizione dei piani di una settimana (D-58, PA-16).
- **Piano**: un livello del dungeon, composto di stanze e corridoi; si scende al piano dopo da un passaggio (D-65).
- **Tema**: l'aspetto e i pezzi di un gruppo di 5 piani (D-66).
- **Completamento**: il dungeon è completato quando il gruppo vince il boss dell'ultimo piano (proposta, PA-22).
- **Livello di difficoltà**: un numero del dungeon che sale a ogni reset senza completamento (D-60, PA-21).
- **Punto di riposo**: un luogo sicuro dentro il dungeon (D-68, PA-25).
- **Memoria evolutiva**: ciò che il dungeon conserva dopo il reset (stadi, nemici portatori di oggetti, mutazioni).

## 5. Requisiti funzionali

### 5.1 Partita, sessione e cooperativa

- RF-01 Il menu principale permette: nuova partita, continua una partita, ospita, unisciti, opzioni (lingua, controlli, camera), esci.
- RF-02 Un membro ospita una partita e gli altri si uniscono **online**, fino a 4 giocatori in tutto. Un quinto viene rifiutato con un messaggio. Gli amici entrano col **codice d'invito** che l'ospite mostra, anche da case diverse e senza configurare nulla (il collegamento passa per il relay del gruppo, D-44); in rete locale si collegano diretti. Per ospitare via relay serve la chiave del gruppo nelle opzioni; se il relay non risponde, l'ospite vede un messaggio e un codice che funziona solo in rete locale o con la porta aperta. Resta accettato l'indirizzo dell'ospite scritto a mano.
- RF-03 Si gioca con chi c'è: da 1 a 4. Un giocatore può unirsi o uscire durante la sessione; uscendo, il suo personaggio è salvato com'è e dov'è, e rientrando ricomincia **dall'ultimo punto in cui era** (D-42); se è in un dungeon, per qualche secondo non subisce danni. Il personaggio nuovo comincia al campo base.
- RF-04 Ogni membro ritrova sempre **il proprio** personaggio; non può usare quello di un altro.
- RF-05 Qualunque membro può ospitare la partita (D-34): a ogni salvataggio la copia della partita va a tutti i membri presenti; chi ospita usa la propria copia; se un membro si unisce con una copia più recente di quella dell'ospite, il gioco lo dice a entrambi prima di procedere.
- RF-06 La partita si salva da sola a ogni cambio di giorno e quando l'ospite esce; se l'ospite si disconnette, gli altri tornano al menu con un messaggio.
- RF-07 La difficoltà dei nemici si adatta al numero di giocatori presenti, così che si possa giocare da soli **(valori da bilanciare)**.
- RF-08 All'ingresso in una partita online, chi ha una versione del gioco diversa da quella dell'ospite è rifiutato con «Versione diversa»; chi ha la stessa versione ma **dati di gioco diversi** è rifiutato con «Dati di gioco diversi» (D-51). In entrambi i casi resta nel menu e la partita dell'ospite non cambia.

### 5.2 Personaggio

- RF-10 Alla creazione il membro sceglie nome, razza, classe e job. Classe e job sono **fissi** (D-27, D-35).
- RF-11 MVP: **1 razza**, **2 classi** (una da mischia, una a distanza) e **2 job**: Fabbro e Alchimista (D-36). Niente sottoclassi nella MVP.
- RF-12 Il personaggio guadagna esperienza combattendo e sale di livello; il livello aumenta le statistiche. Livello e abilità **si conservano alla morte**.
- RF-13 Inventario individuale con numero di posti limitato ed equipaggiamento (arma, armatura). Gli oggetti si possono passare a un compagno o lasciare a terra.

### 5.3 Combattimento

- RF-20 Attacco base e **abilità con tempo di ricarica**: ogni classe ha almeno 2 abilità nella MVP.
- RF-21 Giocatori e nemici hanno punti vita; a zero, muoiono. Il fuoco amico non c'è (D-37).
- RF-22 Le pozioni curano; si usano da un tasto rapido.

### 5.4 Tempo

- RF-30 Calendario a giorni numerati, con ora del giorno e ciclo giorno/notte. Niente stagioni nella MVP. Giorno e ora **non si
  leggono mai a schermo**: il tempo si capisce dalla luce, e lo dice con precisione solo un orologio consultato nel mondo (D-56).
- RF-31 Il tempo di gioco scorre solo a partita aperta; a partita chiusa tutto è fermo.
- RF-32 La giornata si chiude quando tutti i giocatori presenti dormono al campo base: il gioco passa al prossimo mattino che viene e salva; chi va a dormire dopo mezzanotte si sveglia la mattina dello stesso giorno (la persona, 13/12/2026: «Sì, stesso giorno»); senza sonno il tempo continua. Niente stamina nella MVP (D-38).
- RF-33 La durata di un giorno di gioco in minuti reali e i timer sono **parametri regolabili**.

### 5.5 Città

- RF-40 La città è un luogo fisso, gestito dal gioco; i giocatori non vi costruiscono.
- RF-41 MVP: 2 mercanti, un **fabbro** e un **erborista**, che comprano le risorse e i prodotti dei giocatori e vendono equipaggiamento e pozioni **di base**.
- RF-42 Vendere a un mercante dà **monete** e **reputazione con quel mercante**; la reputazione sale a soglie, e a ogni soglia il mercante paga di più o vende oggetti nuovi **(soglie e premi da bilanciare)**.
- RF-43 I prodotti dei job dei giocatori sono migliori di quelli in vendita in città: la città è il ripiego di chi non ha quel job (D-36).

### 5.6 Campo base

- RF-50 Il campo base è condiviso; ha dei **lotti** su cui costruire le strutture.
- RF-51 Una struttura si costruisce con monete e materiali; qualunque membro può pagarla, la struttura è di tutti.
- RF-52 MVP: **Fucina** (job Fabbro: armi e armature dai minerali) e **Laboratorio** (job Alchimista: pozioni dalle erbe). Solo chi ha il job della struttura può usarla; gli altri vedono il messaggio "Serve il job …".
- RF-53 Un **baule condiviso** al campo base conserva gli oggetti al sicuro: è l'unico modo di non perderli in spedizione.
- RF-54 Il letto: ci si dorme per chiudere la giornata (RF-32); vi si rinasce dopo la morte.

### 5.7 Regione e portale

- RF-60 In città un **portale** porta nella regione; dalla regione si torna in città dal portale. Fra campo base e città si viaggia da un punto di passaggio. Nel campo base non c'è nessun portale (D-55).
- RF-61 MVP: **1 regione** fantasy, disegnata a mano e persistente, con nodi di risorse, un accampamento di goblin e l'ingresso del dungeon nascosto.
- RF-62 I nodi di risorse (minerali, erbe) si raccolgono e ricrescono dopo un numero di giorni **(da bilanciare)**. Alcuni oggetti del paesaggio sono distruttibili.
- RF-63 L'ingresso del dungeon va **scoperto** avvicinandosi: da lì in poi è segnato sulla mappa della regione, per sempre.

### 5.8 Dungeon

- RF-70 *(Superato il 15/12/2026 da RF-111 e RF-112.)* Il dungeon è composto da stanze disegnate a mano, scelte e collegate a ogni reset; termina con la stanza del boss.
- RF-71 Si esce dal dungeon dall'ingresso o, dopo il boss, da un'uscita che si apre; ciò che si ha addosso all'uscita è salvo. Dal 15/12/2026: il boss è quello dell'ultimo piano (RF-111); si esce dall'ingresso di ogni piano (proposta, PA-17) e dai punti di riposo (PA-25).
- RF-72 *(Superato il 15/12/2026 da RF-113.)* Quando l'ultimo giocatore esce, parte il **timer di reset** (in tempo di gioco). Durante il timer il dungeon resta com'è stato lasciato: rientrando si ritrovano i nemici uccisi assenti e i corpi dove erano.
- RF-73 *(Superato il 15/12/2026 da RF-114.)* Allo scadere: nuova composizione delle stanze, nemici ordinari, loot e boss rigenerati; la **memoria evolutiva** resta (§5.10).
- RF-74 Un giocatore morto non può rientrare nel dungeon fino al reset: all'ingresso compare il messaggio con il tempo che manca. Con il reset settimanale il blocco può durare fino a 7 giorni di gioco: PA-20 propone di accorciarlo.

### 5.9 Morte e recupero

- RF-80 Alla morte il personaggio lascia un **corpo** con tutto ciò che aveva addosso e rinasce al letto del campo base, con livello e abilità.
- RF-81 I compagni ancora vivi possono prendere gli oggetti dal corpo e portarli fuori.
- RF-82 Quando tutti i giocatori escono dal dungeon (o muoiono), gli oggetti rimasti sul corpo passano al **nemico che ha ucciso** quel giocatore (D-39).
- RF-83 Il nemico che porta oggetti di un giocatore **resta nel dungeon anche dopo il reset**, riconoscibile, finché qualcuno non lo uccide; ucciso, lascia cadere quegli oggetti.
- RF-84 Se il nemico uccisore è stato ucciso prima di ricevere gli oggetti, questi restano sul corpo fino al reset, poi si perdono (D-39).

### 5.10 Evoluzione dei nemici

- RF-90 MVP: **1 specie**, il Goblin, con **2 stadi**: Goblin e Goblin Veterano. Lo stadio si vede dall'aspetto.
- RF-91 Un goblin che uccide un giocatore guadagna esperienza evolutiva; oltre una soglia diventa Veterano (statistiche più alte, un'abilità in più).
- RF-92 Il dungeon conserva una **memoria della specie**: dopo il reset, il numero di Veterani generati cresce con i Veterani della spedizione precedente **(regola da bilanciare)**, entro un tetto.
- RF-93 Dopo la MVP: mutazioni scelte dalla storia del dungeon (visibili o nascoste), terzo stadio (Capo), evoluzione per vittorie e per tempo trascorso, evoluzione del boss.

### 5.11 Vista, mira e menu in partita (D-53)

- RF-100 La camera è in terza persona, sopra la spalla. Si gira col mouse o con la levetta destra e un tasto la porta sull'altra spalla. Non entra nei muri né nei soffitti: si avvicina, e quando è a ridosso del personaggio questo sfuma, così non copre la vista.
- RF-101 Al centro dello schermo c'è un mirino: attacchi e abilità vanno verso ciò che sta sotto il mirino. In mischia conta solo la direzione in orizzontale; a distanza anche l'altezza. Da soli e in cooperativa il colpo si comporta allo stesso modo, e ciò che ha colpito lo decide l'ospite.
- RF-102 Nelle opzioni si regolano la sensibilità del mouse e quella della levetta, l'asse verticale invertito e la spalla di partenza; le scelte restano alla riapertura.
- RF-103 Un menu in partita, da un tasto e da un pulsante del controller, restituisce il puntatore e permette di riprendere, aprire le opzioni, rivedere il codice d'invito (chi ospita) e uscire salvando. Da soli il gioco si ferma; con una partita aperta agli altri continua.
- RF-104 Ciò che la camera non inquadra si segnala a schermo: i compagni dello stesso luogo fuori dalla vista (direzione e distanza), la direzione da cui arriva un colpo subito, e un nemico che sta per colpire da fuori schermo.
- RF-105 Nelle opzioni si regola la grafica: tre livelli pronti (Bassa, Media, Alta) e le singole voci. Al primo avvio il gioco sceglie da sé il livello di partenza; le scelte valgono subito, restano alla riapertura e sono di ciascun PC, anche in cooperativa (persona, 12/12/2026: «prevediamo settings di grafica per sistemare le prestazioni, non so dirti quale computer è meno potente ne da quale base partire»).
- RF-106 Tenendo premuto un tasto, o un comando del controller, la camera di sempre guarda all'indietro: fa con dolcezza mezzo giro attorno al personaggio, sempre alla stessa distanza, altezza e inclinazione, e lo mostra in viso con ciò che ha alle spalle (D-54); al rilascio torna allo stesso modo com'era. Intanto il personaggio non si gira e cammina come prima; il mirino non c'è, ma si colpisce comunque davanti al personaggio, dove si colpirebbe senza il tasto, e gli altri giocatori non vedono cambiamenti.

### 5.12 Il dungeon a piani (dal 15/12/2026, D-57 … D-71)

Dove una regola dipende da un punto aperto, vale la proposta dell'analista finché la persona non risponde.

- RF-110 Nel dungeon la camera è sempre in terza persona, anche dove stanze e corridoi hanno tetto e muri tutt'intorno e anche se la prima persona degli edifici è accesa (D-57).
- RF-111 Un dungeon ha **da 20 a 50 piani**, quanti ne dice la sua definizione nei dati (D-70). Ogni piano, tranne l'ultimo, ha un **passaggio al piano dopo**; l'ultimo finisce con la stanza del boss. Dall'ingresso di ogni piano si esce nella regione (proposta, PA-17).
- RF-112 Ogni piano si compone dal **seme della settimana** e dal suo numero, assemblando con un senso stanze, corridoi e zone speciali disegnati a mano (D-58, D-69): con lo stesso seme il dungeon è identico per tutti e a ogni rientro; con un seme diverso cambiano i pezzi scelti, il loro ordine e ciò che contengono.
- RF-123 Chi è uscito dal dungeon rientra nel piano che aveva lasciato (D-71), all'ingresso di quel piano (proposta, PA-26). Al reset si riparte dal piano 1. *(Fino alla rettifica del 15/12/2026: arrotondato per difetto al multiplo di 5, superato.)*
- RF-113 Il dungeon si resetta una volta per **settimana di gioco** (D-59, PA-18). Fra un reset e l'altro si rientra quante volte si vuole e il dungeon resta com'è stato lasciato (PA-19). All'ingresso un cartello dice quanto manca al reset, il livello di difficoltà e se il dungeon è già completato.
- RF-114 Al reset: seme nuovo, quindi piani nuovi; nemici ordinari, bottino, trappole, segreti, boss e mappa da capo. Restano la scoperta dell'ingresso, la **memoria evolutiva** (§5.10), i nemici portatori di oggetti (RF-83) e il livello di difficoltà (PA-19).
- RF-115 Vinto il boss dell'ultimo piano il dungeon è **completato** e dà la sua ricompensa, una volta per settimana (D-61, PA-22).
- RF-116 Un reset senza completamento alza il **livello di difficoltà** del dungeon, entro un tetto; il livello rende più forti i nemici e più ricche le ricompense (D-60, PA-21).
- RF-117 Ogni 5 piani cambia il **tema**; nei piani di mezzo i pezzi del tema dopo compaiono in misura crescente (D-66, PA-17).
- RF-118 I piani mescolano stanze di combattimento, **platform**, **puzzle**, **trappole**, **loot nascosto** e **zone segrete** che si aprono con una **magia** specifica (D-62, PA-23).
- RF-119 Nel dungeon si apre una **mappa** del piano in cui si è, che mostra solo ciò che il gruppo ha già visto (D-63).
- RF-120 Un nemico che non si è accorto dei giocatori non attacca; si accorge di loro vedendoli o sentendoli, e chi lo coglie alle spalle gli fa più danno (D-64).
- RF-121 Stanze e corridoi del dungeon sono molto più grandi delle misure minime di oggi (D-67, PA-24).
- RF-122 Nei piani ci sono **punti di riposo** (D-68, PA-25).

## 6. Requisiti trasversali

- RNF-01 Tutti i testi a schermo esistono in italiano e in inglese; la lingua si cambia dalle opzioni.
- RNF-02 Tutto il gioco si comanda sia da tastiera e mouse sia da controller.
- RNF-03 La grafica della MVP è segnaposto voxel; i modelli si possono sostituire senza cambiare il gioco.
- RNF-04 Tono: cozy negli hub, cupo nei dungeon (luce, colori, musica quando ci sarà).
- RNF-05 I numeri del bilanciamento (vite, danni, prezzi, timer, soglie) stanno in parametri modificabili senza toccare il codice. Ogni numero sta **in un posto solo**: quelli globali nei parametri, quelli di un contenuto nella sua definizione (D-47).
- RNF-06 Estendibilità (D-47, D-48): una razza, una classe, un job, un'abilità con effetti già esistenti, una specie, uno stadio o un bioma in più si aggiungono con dati, modelli e testi, **senza modificare il codice esistente** (le liste di controllo sono in `docs/ARCHITETTURA.md` §11.6). Le liste a schermo (razze, classi, job, strutture, ricette, merce) si costruiscono dai dati. Un errore nei dati si vede all'avvio, con file, contenuto, campo e motivo, non in partita.
- RNF-07 Salvataggi e aggiornamenti (D-50): una partita salvata con una versione precedente del gioco si apre dopo l'aggiornamento; una salvata con una versione più recente si rifiuta con «Salvataggio di una versione più recente del gioco». Lo stesso vale per le impostazioni locali.
- RNF-08 In una sessione online tutti giocano con la stessa versione e gli stessi dati di gioco (D-51, RF-08). Niente mod né contenuti da cartelle esterne (D-52).
- RNF-09 Prestazioni (D-53): con 4 giocatori e 20 nemici nello stesso luogo il gioco tiene **60 fotogrammi al secondo a 1920 × 1080** sul PC di riferimento (PA-13) col livello di grafica **Alta**, all'aperto e al chiuso; su PC più deboli ci si arriva abbassando la grafica (RF-105). I limiti di geometria e di luci con cui ci si arriva sono in `docs/ARCHITETTURA.md` §7.6.

## 7. MVP — "un giro completo"

**Cosa potrà fare l'utente con la sola MVP**: da 1 a 4 amici, online, creano i personaggi, partono
dal campo base, vanno in città, attraversano il portale, esplorano la regione raccogliendo risorse e scovano il
dungeon; lo affrontano, rischiano di perdere tutto e recuperano i compagni caduti; tornano, lavorano
le risorse alla fucina e al laboratorio, vendono in città e costruiscono. Al ritorno nel dungeon
ritrovano i goblin evoluti e quelli che portano il loro equipaggiamento. Il dungeon scende per 20
piani (chi esce rientra nel piano che aveva lasciato), è lo stesso per tutta la settimana di gioco (si rientra e si riprova) e, completato, ripaga bene.

Dentro la MVP: partita condivisa e cooperativa online 1-4; creazione del personaggio (1 razza,
2 classi, 2 job); combattimento con cooldown; calendario e giorno/notte; città con 2 mercanti,
monete e reputazione; campo base con fucina, laboratorio, baule e letto; 1 regione con portale,
risorse e scoperta del dungeon; 1 dungeon generato dal seme della settimana, di 20 piani tutti del primo tema
(proposta, PA-17), col rientro al piano lasciato, con stanze e corridoi grandi e il boss in fondo, la ricompensa del completamento e il reset
settimanale (dal 15/12/2026, al posto delle stanze ricomposte e del timer di reset); morte,
corpo, recupero, blocco del morto, oggetti al nemico; goblin a 2 stadi con memoria della specie;
italiano e inglese; tastiera e controller; camera in terza persona con mirino, menu in partita e
indicatori di ciò che è fuori schermo (§5.11); grafica segnaposto; contenuti nei dati, salvataggi con
versione e controllo di versione e dati all'ingresso (RNF-06 … RNF-08).

## 8. Dopo la MVP

Sottoclassi, altre razze, classi e job; NPC assoldabili (lavoratori e mercenari) — anche come
risposta per chi gioca da solo con i job esclusivi; automazione della base; gilda e spedizioni
automatiche; relazioni profonde con gli NPC (dialoghi, regali, routine); agricoltura e allevamento;
stagioni; altri biomi e dungeon; nel dungeon (15/12/2026): il cambio di tema ogni 5 piani, la difficoltà che
cresce, le stanze platform, puzzle, con trappole, loot nascosto e zone segrete con le magie, la mappa del dungeon,
la furtività, i punti di riposo e la terza persona garantita col flag della prima persona acceso; mutazioni ed evoluzione per vittorie e tempo; evoluzione del boss;
audio; grafica definitiva; pubblicazione. Mod e contenuti da cartelle esterne restano esclusi
finché l'utente non decide altrimenti (D-52).

## 9. Punti aperti

PA-01 … PA-06 e PA-10 … PA-12 sono state confermate dall'utente il 09/12/2026: ora sono le decisioni D-34 … D-42 (§3).
PA-07 (motore di gioco e architettura di rete) è chiuso dalla scelta dell'utente del 09/12/2026: decisioni D-43 … D-45 (§3); motore, modello di rete e prova tecnica sono descritti in `docs/ARCHITETTURA.md` (§3, §6, §6.7).
PA-15 (dove guarda il corpo mentre si cammina) è chiuso dalla decisione della persona del 12/12/2026: D-54 (§3).
PA-08 (ruoli del team per il videogioco) è chiuso dalla scelta dell'utente del 09/12/2026: decisione D-46 (§3); la corrispondenza fra aree del backlog e ruoli è in testa a `docs/BACKLOG.md`.

| # | Punto | Proposta dell'analista |
|---|-------|------------------------|
| PA-09 | Valori di bilanciamento | Durata del giorno, timer di reset (proposta ChatGPT: 15/30/60/120 minuti per tipo di dungeon), soglie di reputazione e di evoluzione: li fissa il **Game designer** (D-46) |
| PA-13 | PC di riferimento per le prestazioni (RNF-09) | **Deciso** il 12/12/2026: «prevediamo settings di grafica per sistemare le prestazioni, non so dirti quale computer è meno potente ne da quale base partire». Riferimento: il PC della persona (Ryzen 7 5800X, Radeon RX 6600), col livello Alta. Il PC meno potente non si conosce: lo coprono le impostazioni di grafica (RF-105, T-072) |
| PA-14 | Salto e dislivelli | **Niente** nella MVP: il personaggio cammina su un solo piano, come oggi, e rilievi e gradini sono solo scenario. Salto, scale e pendenze sarebbero una card a parte dopo la MVP. **Cambiato dalla persona il 12/12/2026**: negli edifici ci sono soppalchi con scale, e da un bordo si cade senza danni (SNZ-108 il formato e il controllo, SNZ-110 il movimento, SNZ-109 gli edifici). **E il 13/12/2026**: si salta (SNZ-118), con Spazio o il pulsante in basso del controller: circa 1,1 m, più lontano correndo, senza danni e senza consumare niente; muri, tetti, ringhiere e bordi dei luoghi restano chiusi |
| PA-16 | Che cosa genera il seme (D-58) | **Deciso il 15/12/2026: D-69**, come la proposta. *Proposta di allora:* Le stanze restano **disegnate a mano** (come moduli); il seme sceglie quali usare, le gira, le collega e decide che cosa c'è dentro (nemici, bottino, trappole, segreti, varianti degli arredi). La forma di stanze e corridoi **non** si genera dal nulla: costa molto di più e si controlla male (misure, prestazioni, camera) |
| PA-17 | Il dungeon della MVP, l'uscita e come cambia il tema (D-65, D-66, D-70) | Il numero dei piani è deciso (D-70: da 20 a 50). Il primo dungeon ne ha **20**; **nella MVP tutti del primo tema** (i temi dopo vengono dopo la MVP), col boss solo al piano 20. Si esce dall'**ingresso di ogni piano**, che è anche il punto d'arrivo del rientro (D-71). Il tema: il piano 1 è tutto del tema A, il piano 6 tutto del tema B, e nei piani 2-5 i pezzi del tema B sono il 20, 40, 60, 80% (parametro). I due temi li sceglie la persona fra le proposte del designer |
| PA-18 | Settimana di gioco e momento del reset (D-59, SNZ-23) | Una settimana sono **7 giorni del calendario**, contati dal giorno 1 della partita; il reset cade all'**alba** (ora del parametro) dei giorni 8, 15, 22…, uguale per tutti i dungeon. Se in quel momento qualcuno è dentro, il reset **aspetta** che il dungeon si svuoti (cartello «Reset in sospeso»): nessuno viene espulso |
| PA-19 | Che cosa resta fra un ingresso e l'altro e dopo il reset (D-14, D-19, D-22) | **Nella stessa settimana** il dungeon resta come lasciato: nemici uccisi assenti, bottino preso, porte, puzzle e segreti aperti, mappa e corpi. **Al reset** tutto si rifà dal seme nuovo; restano la scoperta dell'ingresso, la memoria della specie, i Veterani vivi e i portatori di oggetti (che ricompaiono allo stesso numero di piano) e il livello di difficoltà |
| PA-20 | Blocco del morto (D-11) con il reset settimanale | Oggi un morto resta fuori fino al reset: fino a 7 giorni di gioco, e da soli non si potrebbe più «provare a completarlo». Proposta: il blocco dura **fino al mattino dopo** (parametro, in giorni), e cambia D-11. In alternativa resta fino al reset |
| PA-21 | Quanto cresce la difficoltà (D-60) | **+1 livello** per ogni reset senza completamento, fino a un tetto (parametro, proposta 5); il completamento lo riporta **giù di uno**. Ogni livello alza vita e danno dei nemici e il loro numero (parametri) e anche le ricompense. Non tocca la memoria della specie, che resta un conto a parte |
| PA-22 | Completamento e ricompense (D-61) | «Completato» = vinto il boss dell'ultimo piano. Si apre la **stanza del tesoro**: un forziere **per ogni giocatore** che era nel dungeon in quel momento, col bottino proprio, più ricco col livello di difficoltà; **una volta per settimana**. Fino al reset il dungeon resta «Completato»: si rientra, ma il boss non torna e il premio non si ridà |
| PA-23 | Le magie delle zone segrete (D-62) | Non legarle alla classe, che è fissa (D-35): sono **pergamene** che chiunque usa, per ora due, **fuoco** (brucia rovi e ragnatele) e **luce** (mostra muri falsi e rune); si trovano nel dungeon e si comprano dall'erborista. Dopo la MVP |
| PA-24 | Quanto grandi (D-67) | Nel dungeon: corridoi **almeno 8 m**, stanze **almeno 16 m** di lato (consigliato 20-24), stanza del boss **almeno 32 m**, soffitto **almeno 6 m** (boss 10), passaggi 4 × 4 m. L'architetto conferma che reggono i 60 fotogrammi (RNF-09) e aggiorna A-34 |
| PA-25 | Che cosa fa un punto di riposo (D-68) | Una stanza **sicura**: i nemici non entrano e non ci si combatte; vita e abilità si ricaricano piano; da lì si **esce** dal dungeon. Uno ogni 2 piani (parametro). Il rientro lo decide D-71 (il piano lasciato), non il punto di riposo. Dopo la MVP |
| PA-26 | Il rientro al piano lasciato: di chi, alla morte e al reset (D-71) | **Per giocatore**: ognuno ha il suo piano di rientro, l'ultimo piano da cui è uscito, e arriva **all'ingresso** di quel piano; all'ingresso del dungeon sceglie fra quel piano e il piano 1, così chi è rimasto indietro può ripartire con un compagno nuovo. Chi **muore** ha come piano di rientro quello in cui è morto (quando potrà rientrare, PA-20). **Al reset** tutti ripartono dal piano 1, perché i piani sono nuovi |
