# Requisiti funzionali — Sanzen

> **Versione 0.14** — progetto BroTeam **SNZ**. Fonti: `docs/fonti/chat-chatgpt.md` (sessione di game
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
> Dalla 0.12 (16/12/2026): le risposte della persona chiudono PA-17 … PA-25 (D-72 … D-81; D-75 cambia D-11); nuovi RF-124,
> RF-125 e i punti aperti PA-27 … PA-29, chiusi lo stesso giorno da D-82 … D-84; la MVP ha 10 piani e la stanza di riposo in ogni piano.
> Dalla 0.13 (18/12/2026, card SNZ-290): la persona approva il **server dedicato** (`docs/proposte/SERVER_DEDICATO.md`, §11): D-85;
> ritocchi a D-23, D-24, RF-02 e RF-06. Il come è in `docs/ARCHITETTURA.md` 1.62 (A-46 al posto di A-03).
> Dalla 0.13 di SNZ-307 (18/12/2026, scritta accanto a quella di SNZ-290, con lo stesso numero) — **la nuova direzione**:
> dalla registrazione della persona e di Sciarmated del 17/12/2026 e dalle quattro decisioni della persona del 18/12/2026
> (regioni eliminate e un unico dungeon profondo col portale sull'altare in cima alla città verticale; hub personale da
> sbloccare con le monete; niente grande cassa ma un piccolo deposito personale; crescita solo a punti di classe, job
> esclusivo; «Subito»): D-86 … D-93; la direzione della registrazione in §3.1 (DIR-01 … DIR-07); superate D-06, D-09, D-12,
> D-13, D-22 e D-25 (per i livelli), D-28 (per le regioni), D-35, D-55 (per la meta del portale); nuovo §5.13
> (RF-130 … RF-141); superati RF-10, RF-12, RF-50, RF-53, RF-60 … RF-63; MVP riscritta (§7); nuovi punti aperti
> PA-30 … PA-42. Lo stesso giorno le risposte della persona chiudono PA-31, PA-37, PA-39 e PA-42 (D-95 … D-98; D-94 è di
> SNZ-339). Che cosa cambia nel backlog e quali card nascono (ND-03 … ND-11 sono SNZ-345 … SNZ-352): `docs/NUOVA_DIREZIONE.md`.
> Dalla 0.14 (18/12/2026, card SNZ-339; **viene dopo la 0.13 di SNZ-307**, «Un unico dungeon», D-86 … D-93, e va unita dopo di
> lei: in caso di conflitto restano tutte e due le righe e la testata passa a 0.14): la persona approva gli **aggiornamenti dal gioco** (`docs/proposte/AGGIORNAMENTI_GIOCO.md`,
> revisione 3, strada T): D-94, RF-126; ritocco a RF-08. Il come è in `docs/ARCHITETTURA.md` 1.65 (§12, A-47).
> Le decisioni dell'utente sono in §3; i punti ancora aperti in §9.

## 1. Visione

**Sanzen** è un roguelite d'azione cooperativo **a estrazione** in **3D voxel in terza persona**, con la camera sopra la
spalla del personaggio (D-53), per **1-4 giocatori** che condividono sempre la stessa partita privata. L'ispirazione è **"Stardew Valley con il
focus sui dungeon"**. Dal 18/12/2026 (D-86 … D-93): i giocatori vivono in una **città degli avventurieri** costruita in
verticale nella parete di una montagna; in cima, sull'**altare**, c'è il **portale** dell'**unico dungeon**, profondo. Ogni
**run** scende di piano in piano, raccoglie bottino e risorse e finisce con l'**estrazione** (o con la morte, che costa tutto
ciò che si ha addosso). I nemici che uccidono i giocatori **si evolvono e se ne ricordano**, anche dopo il reset.

Il dungeon è il motore economico: il bottino **si vende quasi tutto** in città, e con le monete ogni giocatore **sblocca il
suo hub personale**, dove con il suo mestiere, il **job**, porta armi e armature a una potenza più alta. Le cose di valore
stanno in un **piccolo deposito personale**. La crescita del personaggio è **solo a punti di classe**: ogni run ne dà alla
classe usata, che si spendono nell'albero della classe; le sottoclassi sbloccate diventano classi con cui partire.

*Fino alla 0.12: i giocatori vivevano fra la città e un **campo base** costruito insieme e attraverso il portale invadevano
regioni fantasy, ognuna col suo dungeon da scovare; superato il 18/12/2026.*

Obiettivo: **prima un gioco privato** per l'utente e i suoi amici; la pubblicazione si valuterà dopo
[Q1]. Gioca su **PC Windows**, con **tastiera e mouse o controller**, in cooperativa **solo online**
[Q5]. Lingue: **italiano e inglese** [Q10].

## 2. Pilastri [chat §4]

1. **Dungeon**: dal 18/12/2026 uno solo, profondo (D-86), con nemici che evolvono quando uccidono i giocatori.
2. **Hub personale** di ogni giocatore, da sbloccare (D-88). *Fino alla 0.12: campo base costruito dai giocatori.*
3. **Mondo**: la città verticale (D-87). *Fino alla 0.12: città e regioni esplorabili.*
4. **Personaggio**: razze, classi a punti con l'albero e le sottoclassi (D-90, D-91), job.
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
| D-06 | Due hub (**superata il 18/12/2026 da D-88**: il campo base del gruppo diventa l'hub personale di ogni giocatore; per la città vale ancora) | **Città**: NPC e luoghi gestiti dal gioco, i giocatori non vi costruiscono. **Campo base**: i giocatori vi costruiscono le strutture dei job e della raccolta | [chat §8] |
| D-07 | Job (dal 18/12/2026 la struttura sta nell'**hub personale**, D-88) | I job hanno una struttura fisica al campo base | [chat §8] |
| D-08 | Economia | Si vende agli NPC della città: si guadagnano **monete** e **reputazione con quel singolo NPC** | [chat §8] |
| D-09 | Regioni (**superata il 18/12/2026 da D-86**: niente regioni, un unico dungeon, che non va scovato) | Biomi fantasy raggiunti tramite **portale**; ogni bioma contiene un dungeon che va **prima scovato**, poi il gruppo decide quando affrontarlo | [chat §8] |
| D-10 | Oggetti persi | I compagni possono recuperarli dal corpo e scappare; i nemici che hanno ucciso possono appropriarsene | [chat §8] |
| D-11 | Blocco del morto (**durata superata il 16/12/2026 da D-75**: fino al mattino dopo, non fino al reset) | Un giocatore morto non rientra nello stesso dungeon finché il dungeon non viene resettato | [chat §8] |
| D-12 | Campo base (**superata il 18/12/2026 da D-88**: l'hub è di ogni giocatore) | Condiviso da tutti i membri | [chat §10] |
| D-13 | Regioni persistenti (**superata il 18/12/2026 da D-86**: le regioni non ci sono più) | Una regione non si rigenera a ogni ingresso | [chat §10] |
| D-14 | Persistenza del dungeon | Si conserva la scoperta; si rigenera ciò che serve a una nuova spedizione | [chat §10] |
| D-15 | Reset (**superata il 15/12/2026 da D-59**) | **A tempo**: il dungeon resta com'è stato lasciato per un periodo, poi si resetta | [chat §12] |
| D-16 | Avvio del timer (**superata il 15/12/2026 da D-59**: il reset non parte più all'uscita dell'ultimo) | Quando **tutti** i giocatori sono usciti dal dungeon | [chat §14] |
| D-17 | A gioco chiuso | Il dungeon resta **completamente congelato** | [chat §14] |
| D-18 | Cause dell'evoluzione | Morti dei giocatori, vittorie dei nemici, tempo trascorso | [chat §14] |
| D-19 | Livelli dell'evoluzione | Il singolo nemico, la sua specie (i tratti passano ai nuovi esemplari dopo il reset) e il dungeon (memoria che orienta le spedizioni future) | [chat §16] |
| D-20 | Percorsi evolutivi | Ogni specie ha un albero di stadi prestabilito (es. Goblin → Veterano → Capo); le mutazioni si scelgono dalla storia del dungeon | [chat §18] |
| D-21 | Nome | Il gioco si chiama **Sanzen** | [Q1] |
| D-22 | Dopo la morte (**per i livelli superata il 18/12/2026 da D-90**: si conservano i punti di classe e l'albero; dove si rinasce: PA-36) | Si conservano **livelli e abilità**; si rinasce **al campo base**; gli oggetti non recuperati restano **al nemico che ha ucciso, anche dopo il reset** | [Q2] |
| D-23 | Tempo | **Calendario** a giorni con giorno/notte, **senza stagioni** nella MVP; timer di reset ed evoluzione si misurano in **tempo di gioco**, che scorre solo a partita aperta; sul server dedicato (D-85) «a partita aperta» vuol dire «con almeno un giocatore collegato» | [Q3]; D-85 |
| D-24 | Chi ospita | **Qualunque membro** del gruppo può ospitare la partita; si gioca con chi c'è, **anche da soli**. Dal 18/12/2026 una partita può anche stare sul **server dedicato** (D-85), che la ospita senza essere un giocatore | [Q4]; D-85 |
| D-25 | Proprietà (**superata il 18/12/2026 da D-88 e D-90**: individuali anche l'hub, il deposito e i punti di classe; niente livelli; nulla di condiviso fuori dalla reputazione, D-41) | **Inventario, livelli e abilità individuali** per personaggio; base e strutture condivise | [Q4] |
| D-26 | Piattaforma | PC Windows; tastiera e mouse e controller; cooperativa solo online | [Q5] |
| D-27 | Job esclusivi | Ogni personaggio ha **un job**, e **solo chi ha quel job** usa le strutture di quel job | [Q6] |
| D-28 | Costruzione del mondo (**per i dungeon superata il 15/12/2026 da D-58**; **per le regioni superata il 18/12/2026 da D-86**, che le toglie) | Regioni **disegnate a mano**; dungeon **ricomposti a ogni reset** da stanze disegnate a mano | [Q7] |
| D-29 | Il voxel | Stile grafico **con interazioni mirate**: nodi di risorse da raccogliere, alcuni oggetti distruttibili, costruzione a lotti al campo base. Il mondo non è modificabile a blocchi | [Q8] |
| D-30 | MVP | "Un giro completo" (§7) | [Q9] |
| D-31 | Evoluzione visibile | **Ibrida**: gli stadi evolutivi cambiano l'aspetto; le mutazioni minori possono restare nascoste | [Q10] |
| D-32 | Tono | **Cozy** negli hub (città, campo base), **cupo** nei dungeon | [Q10] |
| D-33 | Grafica e audio della MVP | **Segnaposto** | [Q10] |
| D-34 | Cambio di ospite (già PA-01) | A ogni salvataggio la copia della partita va a tutti i membri presenti; chi ospita usa la propria copia; se chi entra ne ha una più recente, il gioco lo dice a entrambi prima di procedere | conferma dell'utente del 09/12/2026 |
| D-35 | Classe (già PA-02; **superata il 18/12/2026 da D-91**: la classe si sceglie a ogni run) | La classe si sceglie alla creazione ed è fissa | conferma dell'utente del 09/12/2026 |
| D-36 | Job nella MVP e gioco da soli (già PA-03) | 2 job: Fabbro e Alchimista; due personaggi possono avere lo stesso job; chi non ha un job compra in città la versione di base dei suoi prodotti; dopo la MVP un NPC assunto può lavorare nelle strutture dei job mancanti | conferma dell'utente del 09/12/2026 |
| D-37 | Fuoco amico (già PA-04) | Non c'è | conferma dell'utente del 09/12/2026 |
| D-38 | Fine della giornata (già PA-05) | La giornata si chiude quando dormono tutti i presenti; senza sonno il tempo continua; niente stamina nella MVP | conferma dell'utente del 09/12/2026 |
| D-39 | Oggetti al nemico (già PA-06) | Passano al nemico uccisore quando tutti i giocatori sono usciti dal dungeon; se l'uccisore è già morto, restano sul corpo e si perdono al reset | conferma dell'utente del 09/12/2026 |
| D-40 | Luoghi diversi (già PA-10) | Ogni giocatore viaggia per conto suo: i giocatori possono stare in luoghi diversi | conferma dell'utente del 09/12/2026 |
| D-41 | Reputazione e monete (già PA-11; dal 18/12/2026 le monete sbloccano l'hub, D-88: se si perdono ancora alla morte è PA-38) | La reputazione con un mercante è del gruppo; le monete sono del personaggio e si perdono alla morte come il resto | conferma dell'utente del 09/12/2026 |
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
| D-55 | Il portale sta in città (**per la meta superata il 18/12/2026 da D-87**: il portale sta sull'altare in cima alla città e porta nel dungeon) | Ai dungeon si va dalla città: il portale della città porta nella regione, dove il dungeon va scovato (D-09). Dal campo base si va solo in città | decisione dell'utente del 13/12/2026: «Il portale, nel campo base non esiste, noi accediamo ai dungeon dalla città» |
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
| D-72 | La prima versione del dungeon (chiude PA-17) | Il primo dungeon ha **10 piani**, tutti dello **stesso tema**, con **nemici diversi** secondo il piano: i **goblin dal piano 5 al 10**, e per i primi piani servono **specie nuove**. D-70 (da 20 a 50 piani) resta per i dungeon che verranno; i temi di D-66 vengono dopo | la persona, 16/12/2026: «facciamo 10 piani essendo una prima versione, con lo stesso tema ma nemici differenti. i goblin li mostriamo dal 5 al 10, dobbiamo trovare dei nemici per i primi 5 piani» |
| D-73 | Chi è dentro al reset (chiude PA-18) | Settimana e ora del reset come la proposta di PA-18. Se all'ora del reset qualcuno è nel dungeon, riceve a schermo l'avviso di **uscire al più presto o il dungeon lo divora**; se non esce in tempo **perde tutto** ciò che ha addosso. Il reset **non aspetta** più che il dungeon si svuoti. Quanto tempo ha e che cosa vuol dire «perde tutto»: D-82 | la persona, 16/12/2026: «riceve a schermo una notifica che dice di dover uscire al più presto altrimenti verrà divorato dal dungeon e perde tutto» |
| D-74 | Che cosa resta (chiude PA-19) | Come la proposta di PA-19: nella settimana il dungeon resta come lasciato; al reset si rifà tutto dal seme nuovo e restano scoperta, memoria della specie, Veterani, portatori di oggetti e livello di difficoltà | la persona, 16/12/2026: «Si esatto» |
| D-75 | Blocco del morto fino al mattino (chiude PA-20) | Chi muore nel dungeon non vi rientra **fino al mattino dopo** (parametro, in giorni), non più fino al reset. Cambia D-11 | la persona, 16/12/2026: «Si va bene» |
| D-76 | Difficoltà e ordalia (chiude PA-21) | Il livello di difficoltà va **da 1 a 5**, come la proposta di PA-21 (+1 a ogni reset senza completamento, −1 col completamento); **il 5 è la difficoltà massima**. Un reset senza completamento al livello 5 porta al **6**, l'**ordalia**: i mostri **escono dal dungeon e invadono una zona**. Quale zona e come finisce: D-83 | la persona, 16/12/2026: «Fino a 6, 5 è la massima difficoltà 6 entra in una fase chiamata "ordalia" i mostri escono dal dungeon e invadono zona x» |
| D-77 | Completamento e ricompense (chiude PA-22) | Come la proposta di PA-22: vinto il boss dell'ultimo piano, un forziere per ogni giocatore presente, una volta a settimana | la persona, 16/12/2026: «si» |
| D-78 | Misure da provare (chiude PA-24) | Niente misure fisse ora: **più tipologie di stanze** (piccola, media, grande, arena del boss), con valori **provvisori** nei dati, e **proposte da provare in gioco**: la persona sceglie provando | la persona, 16/12/2026: «non so dirti esattamente per le misure, prevediamo magari diverse tipologie di stanze e proposte da vedere stesso in game» |
| D-79 | La magia è un oggetto (chiude PA-23) | Le magie delle zone segrete sono, per ora, **oggetti** (le pergamene della proposta di PA-23), che chiunque usa | la persona, 16/12/2026: «Si, al momento va bene un item» |
| D-80 | La stanza di riposo (chiude PA-25) | In **ogni piano** c'è una **stanza speciale** di riposo, come la proposta di PA-25: sicura, ci si recupera e ci si prepara a proseguire, e da lì si fa l'**estrazione** (si esce dal dungeon) | la persona, 16/12/2026: «Il punto di riposo mi piace la tua proposta quindi si, prevediamo una stanza speciale in ogni piano dalla quale puoi fare l'estrazione o prepararti per proseguire» |
| D-81 | Rientro (risponde in parte a PA-26) | Chi esce rientra **dove aveva lasciato**: per giocatore, nella stanza di riposo del piano da cui ha fatto l'estrazione. Morte e gioco insieme a chi è più indietro: D-84 | la persona, 16/12/2026: «Esci e rientri dove avevi lasciato» |
| D-82 | Il reset con qualcuno dentro (chiude PA-27; dal 18/12/2026 il letto del campo base e «livello e abilità» cambiano: PA-36, D-90) | Dall'avviso ci sono **5 minuti reali** (parametro) per uscire, con un conto alla rovescia a schermo. Chi resta dentro è «divorato»: ciò che ha addosso **si perde per sempre**, senza corpo da recuperare e senza passare al nemico (D-39 qui non vale); rinasce al letto del campo base con livello e abilità (D-22), senza blocco del morto perché il dungeon è nuovo | la persona, 16/12/2026, alle proposte di PA-27, PA-28 e PA-29: «Sì, tutte e tre» |
| D-83 | L'ordalia (chiude PA-28; **la zona è da rifare dal 18/12/2026**: la regione non c'è più, D-86; PA-40) | La zona invasa è la **regione del dungeon**: i mostri vi girano e attaccano chi passa, e i nodi di risorse vicini all'ingresso non si raccolgono. L'ordalia finisce quando il gruppo vince il **capo dell'invasione**, che compare nella regione, o completa il dungeon; allora il livello torna a 5. Durante l'ordalia il dungeon si affronta al livello massimo | la stessa risposta di D-82 |
| D-84 | Il rientro alla morte e dal piano 1 (chiude PA-29) | Chi **muore** rientra, finito il blocco, nella stanza di riposo del piano in cui è morto. All'ingresso si può sempre scegliere di **ripartire dal piano 1**, per giocare con chi è più indietro; il proprio punto di rientro resta finché non si fa un'altra estrazione | la stessa risposta di D-82 |
| D-85 | Il server dedicato (18/12/2026) | Una partita può stare **sempre accesa** su un server: il gioco in modalità server, senza giocatore, su una macchina **Linux con IPv4 fisso**. Quando **nessuno è collegato il mondo si ferma** (tempo, dungeon, nemici: come a gioco chiuso, D-17). Sul server va **una partita nuova**, non quella di oggi. Si entra **sempre col relay** (D-44), col codice d'invito del server: sul server non si apre nessuna porta. Iscrizioni aperte la prima sera, poi chiuse. Chi vuole può ancora ospitare dal suo PC (D-24) | la persona, 18/12/2026, sulla proposta `docs/proposte/SERVER_DEDICATO.md` |
| D-86 | Un unico dungeon, niente regioni | Le **regioni spariscono**: il gioco ha **un solo dungeon, profondo**. Non ci sono biomi da attraversare né un ingresso da scovare: il dungeon si raggiunge dal portale (D-87). Supera D-09, D-13 e, per le regioni, D-28; di D-14 e D-74 cade la «scoperta». Le risorse si raccolgono nel dungeon. Quanti piani nella MVP e in tutto: PA-41 | la persona, 18/12/2026: «Le regioni spariranno e sarà un unico dungeon bello profondo» (SNZ-307, decisione 1) |
| D-87 | Il portale sull'altare, in cima alla città verticale | La città è costruita **in verticale nella parete di una montagna** (gradini, ponti, la parete di roccia che divide le zone); **in cima** c'è l'**altare col portale del dungeon**. Dal dungeon (ingresso del piano 1, estrazione, uscita dopo il boss) si torna all'altare. Supera D-55 per la meta del portale (prima: la regione). La città resta gestita dal gioco (D-06 per la città) | la persona, 18/12/2026 (SNZ-307, decisione 1); la registrazione del 17/12/2026, [04:57]: «questa città è nella roccia … la città si espande in verticale. … E soprattutto, l'altare con il portale del dungeon» |
| D-88 | L'hub personale, da sbloccare con le monete | L'ex campo base diventa l'**hub personale**: uno **per giocatore**, non condiviso, che **si sblocca pagando con le monete** guadagnate vendendo in città le risorse del dungeon. **Prima dello sblocco non si lavora**: in città si può solo comprare (e vendere). Nell'hub stanno le postazioni dei job (D-07). Supera D-06 per il campo base, D-12 e, per base e strutture, D-25. Prezzo, che cosa c'è dentro, visite dei compagni: PA-33, PA-34 | la persona, 18/12/2026 (SNZ-307, decisione 2) |
| D-89 | Niente grande cassa, un piccolo deposito personale | Non c'è un deposito comune grande: il bottino **si vende quasi tutto**. Ogni giocatore ha un **piccolo deposito suo** per le cose di valore, che nessuna morte tocca. Supera RF-53 (il baule condiviso) e la grande cassa del 17/12/2026 (SNZ-254). Dove sta e quanti posti ha: PA-35 | la persona, 18/12/2026 (SNZ-307, decisione 2) |
| D-90 | Crescita solo a punti di classe | **Tutta la crescita è per i punti di classe**: il personaggio non ha più esperienza né livello. Ogni **run** dà punti alla **classe usata** in quella run; si spendono nell'**albero della classe** per sbloccare abilità, potenziamenti e **sottoclassi**. Supera D-22 e D-25 per i livelli: si conservano i punti e ciò che è sbloccato. Che cosa dà una run finita con la morte e che cosa diventano i livelli già salvati: D-96 (era PA-37) | la persona, 18/12/2026: «tutta la crescita è per i punti di classe» (SNZ-307, decisione 3); la registrazione del 17/12/2026, [07:08] |
| D-91 | La classe si sceglie a ogni run | La classe scelta alla creazione è solo il **preset di partenza**, col suo equipaggiamento base: prima di ogni run si sceglie fra le classi **sbloccate**, le classi base e le **sottoclassi** sbloccate nell'albero, che restano **per sempre**. Supera D-35. L'equipaggiamento base a ogni run: D-97 (era PA-39) | la registrazione del 17/12/2026, [07:08]: «la classe che sceglierà all'inizio non è la classe definitiva … Una volta che tu sblocchi una sottoclasse ce l'hai permanentemente, e la puoi scegliere come classe per startare la prossima run»; applicata con la decisione 3 del 18/12/2026 (SNZ-307) |
| D-92 | Il job resta esclusivo | D-27 vale ancora: un job per personaggio, scelto alla creazione e fisso; solo chi ha quel job ne usa la postazione, che ora sta nel **suo** hub (D-88). Job nuovi: PA-32 | la persona, 18/12/2026 (SNZ-307, decisione 3: «il job resta esclusivo») |
| D-93 | Subito | La nuova direzione vale **da subito** e cambia la MVP (§7): le card sulle regioni, sul campo base condiviso, sulla grande cassa, sul livello e sulla classe fissa si annullano o cambiano come dice `docs/NUOVA_DIREZIONE.md` | la persona, 18/12/2026: «Subito»; «Prepara le card e tutto» |
| D-95 | Classi e albero della MVP (chiude PA-31) | Come la proposta di PA-31: nella MVP le **2 classi base** sono **Guerriero** (mischia) e **Arciere** (distanza); ognuna ha un **albero di 6-8 nodi**: le 2 abilità di oggi, 2-3 potenziamenti e **1 sottoclasse**. La sottoclasse è una **classe a sé**, col suo equipaggiamento base e il suo albero, e i punti di una run fatta con lei vanno al suo albero. Nomi, nodi e costi li propone il Game designer e li approva la persona. Il mago viene dopo la MVP | la persona, 18/12/2026: «Sì, va bene» (SNZ-307, commento del coordinatore); con lei: «Possiamo iniziare a lavorare al nuovo sistema delle classi, non più legata al singolo player» |
| D-96 | I punti alla morte e i salvataggi di oggi (chiude PA-37) | Come la proposta di PA-37: (a) una run finita con la **morte** dà i punti di ciò che si è fatto, **dimezzati** (parametro); con l'estrazione si guadagna di più. (b) Nei **salvataggi di oggi** esperienza e livello spariscono e **ogni livello oltre il primo** diventa **1 punto** della classe che il personaggio aveva; le abilità già sbloccate restano sbloccate | la persona, 18/12/2026: «Sì, va bene» (SNZ-307) |
| D-97 | Arma e armatura base all'altare (chiude PA-39) | Scegliendo la classe all'altare, chi non ha addosso un'arma adatta riceve **gratis l'arma e l'armatura base** della classe; chi ha di meglio lo tiene. Cambia la proposta di PA-39, che dava solo l'arma | la persona, 18/12/2026: «arma e armatura di base» (SNZ-307) |
| D-98 | La città della MVP, e la gilda (chiude PA-42) | Come la proposta di PA-42: nella MVP la città ha l'**altare col portale**, i **2 mercanti** di oggi (fabbro ed erborista), la **gilda**, la **locanda** (PA-36) e l'accesso all'**hub**. **Alla gilda** si spendono i punti nell'albero della classe e si apre il **deposito personale** (risponde in parte a PA-35: i posti restano aperti). Le quest della gilda, la biblioteca, il pescatore, lo chef e il mercante casuale vengono dopo | la persona, 18/12/2026: «Sì, alla gilda» (SNZ-307) |

### 3.1 La direzione della registrazione del 17/12/2026

La persona e Sciarmated hanno descritto a voce il gioco che immaginano (trascrizione ripulita del 17/12/2026, minuti fra
parentesi). **Non sono decisioni**: sono la direzione verso cui vanno le card dopo la MVP, e diventano decisioni solo con una
risposta della persona (i punti aperti PA-30 … PA-42 in §9). Ciò che è già deciso sta in D-86 … D-93 e D-95 … D-98.

| # | Direzione | Dalla registrazione |
|---|-----------|---------------------|
| DIR-01 | **La città degli avventurieri**, fantasy, nella roccia, che cresce in verticale: gradini, ponti, la parete che divide le zone, l'altare in cima. Non per forza coi bassifondi; un giorno forse le **fogne** come altro dungeon; la storia della montagna è da studiare | [00:59], [04:57] |
| DIR-02 | **I luoghi della città**: la **gilda** (quest con ricompense), il **fabbro**, l'**alchimista**, la **biblioteca** (il fabbro dei maghi: bastoni e **tomi**, per esempio per l'evocatore), il **pescatore** (vende le cose per la pesca), lo **chef**, un **mercante** che vende un po' di tutto, a caso, **diverso ogni giorno**. In città **si sistema la classe** (abilità e potenziamenti) | [00:59], [02:00] |
| DIR-03 | **L'hub personale** serve a portare armi e armature a una potenza più alta; ha un **campo** da coltivare, un **laghetto** per pescare e le postazioni dei job (la fucina del fabbro, il tavolo alchemico, la **cucina** dello chef e quelle che verranno): una parte di farming e gestione legata ai job | [03:26] |
| DIR-04 | **La run a estrazione**: si scende sempre più in profondità, si raccolgono materiali, si esce e si riporta il bottino; il bottino potenzia armi, armature e job (la carne di un lupo raro, cucinata dallo chef, dà dei bonus; la pelle diventa armature) | [08:53] |
| DIR-05 | **Le classi**: all'inizio le classi base, ognuna col suo equipaggiamento base; ogni run dà punti alla classe usata; l'albero delle abilità contiene le **sottoclassi**, che sbloccate restano per sempre e si scelgono per partire | [07:08] |
| DIR-06 | **Le razze**: da definire; piacciono il **paguro**, la **vetrata**, il **sole**, la **stella cadente**, ma ogni razza deve stare bene con tutte le classi («il paguro con un arco leggendario di decimo livello, tutto rosso fluo»); oppure razze standard, per semplificare | [09:51] |
| DIR-07 | **Per la MVP poche cose** | [00:59] |
| D-94 | Aggiornamenti del gioco (18/12/2026) | Chi ha una versione del gioco più vecchia di quella della partita in cui entra può **aggiornarlo dal gioco**, se lo vuole («Aggiorna ora»: il gioco chiede sempre). Il gioco nuovo sta nelle **release del repository GitHub privato** del progetto; ogni amico riceve **dalla persona un suo accesso di sola lettura** (un token, solo quel repository, scade dopo un anno), **di persona o in una chat cifrata**, mai per email né in un gruppo; gli amici non sono collaboratori. Ogni versione è **firmata dalla persona** sul suo PC, e il gioco installa solo ciò che è firmato; mai una versione più vecchia; resta **una** versione precedente; la chiave non si revoca; nessun agente tocca la chiave (regola 70). La prima versione che sa aggiornarsi si passa a mano. **Verifica in due passi sull'account GitHub spenta**: rischio accettato dalla persona. Costo 0 € | decisione della persona del 18/12/2026 sulla proposta `docs/proposte/AGGIORNAMENTI_GIOCO.md` (SNZ-336, commenti 2654, 2660, 2666): «github ma manteniamo il repository privato attuale», «Sì, tutto come proposto», «Sì, approvo», «Di persona o chat cifrata», verifica in due passi: «No» |

## 4. Glossario

- **Partita**: il mondo condiviso del gruppo (città, campo base, regioni, dungeon, personaggi).
- **Membro**: un giocatore che ha un personaggio nella partita.
- **Ospite**: il membro che, in una sessione, tiene aperta la partita e accoglie gli altri.
- **Sessione**: il tempo in cui la partita è aperta da un ospite.
- **Addosso**: l'equipaggiamento indossato più l'inventario del personaggio.
- **Spedizione**: il tempo fra il primo ingresso nel dungeon e l'uscita di tutti i giocatori.
- **Reset**: dal 15/12/2026, la ricomposizione del dungeon da un **seme nuovo**, una volta per **settimana di gioco** (D-59). *Fino alla 0.10: la ricomposizione allo scadere del timer, superata.*
- **Settimana di gioco**: 7 giorni del calendario; il reset cade all'alba dei giorni 8, 15, 22… (D-73).
- **Seme**: il numero da cui si ricava, sempre uguale, la composizione dei piani di una settimana (D-58, PA-16).
- **Piano**: un livello del dungeon, composto di stanze e corridoi; si scende al piano dopo da un passaggio (D-65).
- **Tema**: l'aspetto e i pezzi di un gruppo di 5 piani (D-66).
- **Completamento**: il dungeon è completato quando il gruppo vince il boss dell'ultimo piano (D-77).
- **Livello di difficoltà**: un numero del dungeon, da 1 a 5, che sale a ogni reset senza completamento (D-60, D-76).
- **Ordalia**: il livello 6, in cui i mostri escono dal dungeon e invadono una zona (D-76).
- **Stanza di riposo** (o punto di riposo): la stanza sicura di ogni piano, da cui si fa l'estrazione (D-68, D-80).
- **Estrazione**: l'uscita dal dungeon dalla stanza di riposo di un piano; si rientra lì (D-80, D-81).
- **Tipologia di stanza**: piccola, media, grande o arena del boss, con misure provvisorie nei dati (D-78).
- **Memoria evolutiva**: ciò che il dungeon conserva dopo il reset (stadi, nemici portatori di oggetti, mutazioni).
- **Run**: dal 18/12/2026, il tempo fra l'ingresso di un giocatore nel dungeon dal portale e la sua uscita (estrazione, uscita dal piano 1 o dopo il boss) o la sua morte; è di ogni giocatore e si fa con una classe sola (D-90, D-91).
- **Altare**: il punto in cima alla città verticale dove sta il portale del dungeon (D-87).
- **Hub personale**: l'ex campo base, uno per giocatore, da sbloccare con le monete; vi stanno le postazioni dei job (D-88).
- **Deposito personale**: il piccolo contenitore di un giocatore per le cose di valore, che nessuna morte tocca (D-89).
- **Punti di classe**: ciò che una run dà alla classe usata; si spendono nell'albero di quella classe (D-90).
- **Albero della classe**: i nodi che una classe sblocca coi suoi punti: abilità, potenziamenti, sottoclassi (D-90).
- **Classe sbloccata**: una classe base o una sottoclasse sbloccata nell'albero, con cui si può partire per una run (D-91).

## 5. Requisiti funzionali

### 5.1 Partita, sessione e cooperativa

- RF-01 Il menu principale permette: nuova partita, continua una partita, ospita, unisciti, opzioni (lingua, controlli, camera), esci.
- RF-02 Un membro ospita una partita e gli altri si uniscono **online**, fino a 4 giocatori in tutto. Un quinto viene rifiutato con un messaggio. Gli amici entrano col **codice d'invito** che l'ospite mostra, anche da case diverse e senza configurare nulla (il collegamento passa per il relay del gruppo, D-44); in rete locale si collegano diretti. Per ospitare via relay serve la chiave del gruppo nelle opzioni; se il relay non risponde, l'ospite vede un messaggio e un codice che funziona solo in rete locale o con la porta aperta. Resta accettato l'indirizzo dell'ospite scritto a mano. **Sul server dedicato** (D-85) i 4 giocatori sono tutti collegati, perché il server non gioca; si entra **sempre dal relay** col codice d'invito del server, che non cambia fra un riavvio e l'altro; chi non è ancora nella partita entra solo quando il server accoglie nuovi giocatori, altrimenti legge «Questa partita non accoglie nuovi giocatori».
- RF-03 Si gioca con chi c'è: da 1 a 4. Un giocatore può unirsi o uscire durante la sessione; uscendo, il suo personaggio è salvato com'è e dov'è, e rientrando ricomincia **dall'ultimo punto in cui era** (D-42); se è in un dungeon, per qualche secondo non subisce danni. Il personaggio nuovo comincia al campo base.
- RF-04 Ogni membro ritrova sempre **il proprio** personaggio; non può usare quello di un altro.
- RF-05 Qualunque membro può ospitare la partita (D-34): a ogni salvataggio la copia della partita va a tutti i membri presenti; chi ospita usa la propria copia; se un membro si unisce con una copia più recente di quella dell'ospite, il gioco lo dice a entrambi prima di procedere.
- RF-06 La partita si salva da sola a ogni cambio di giorno e quando l'ospite esce; se l'ospite si disconnette, gli altri tornano al menu con un messaggio. Sul server dedicato (D-85) si salva anche a intervalli di pochi minuti, quando esce l'ultimo giocatore e allo spegnimento, con copie di riserva; se il server si ferma, i giocatori tornano al menu con «Il server si è fermato».
- RF-07 La difficoltà dei nemici si adatta al numero di giocatori presenti, così che si possa giocare da soli **(valori da bilanciare)**.
- RF-08 All'ingresso in una partita online, chi ha una versione del gioco diversa da quella dell'ospite è rifiutato con «Versione diversa»; chi ha la stessa versione ma **dati di gioco diversi** è rifiutato con «Dati di gioco diversi» (D-51). In entrambi i casi resta nel menu e la partita dell'ospite non cambia. Dal 18/12/2026 (D-94) il rifiuto per versione dice anche la versione dell'ospite.
- RF-126 Chi è rifiutato con «Versione diversa» da una partita che ha una versione **più nuova** della sua legge «C'è la versione X. Aggiorna ora?» se quella versione è disponibile, e con il suo accesso può aggiornare il gioco senza riceverlo a mano: il gioco scarica, controlla la firma della persona, si chiude e riparte nella versione nuova; se qualcosa non torna non installa niente, lo dice, e la versione di prima resta. Se la partita ha una versione **più vecchia** legge «Il server ha una versione più vecchia: avvisa chi lo gestisce» (D-94).

### 5.2 Personaggio

- RF-10 *(Superato il 18/12/2026 da RF-141: la classe non è più fissa.)* Alla creazione il membro sceglie nome, razza, classe e job. Classe e job sono **fissi** (D-27, D-35).
- RF-11 MVP: **1 razza**, **2 classi** (una da mischia, una a distanza) e **2 job**: Fabbro e Alchimista (D-36). Niente sottoclassi nella MVP. Dal 18/12/2026 le 2 classi sono **classi base**, ognuna con l'albero e almeno una sottoclasse (RF-139, PA-31).
- RF-12 *(Superato il 18/12/2026 da RF-137 … RF-139: niente esperienza né livello, solo punti di classe.)* Il personaggio guadagna esperienza combattendo e sale di livello; il livello aumenta le statistiche. Livello e abilità **si conservano alla morte**.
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

Dal 18/12/2026 il campo base diventa l'**hub personale** (D-88, §5.13): RF-50 e RF-53 sono superati; RF-51, RF-52 e RF-54
valgono nell'hub di ciascuno, con le correzioni di RF-134 … RF-136 e di PA-34 e PA-36.

- RF-50 *(Superato il 18/12/2026 da RF-134: l'hub è di ogni giocatore.)* Il campo base è condiviso; ha dei **lotti** su cui costruire le strutture.
- RF-51 Una struttura si costruisce con monete e materiali; qualunque membro può pagarla, la struttura è di tutti.
- RF-52 MVP: **Fucina** (job Fabbro: armi e armature dai minerali) e **Laboratorio** (job Alchimista: pozioni dalle erbe). Solo chi ha il job della struttura può usarla; gli altri vedono il messaggio "Serve il job …".
- RF-53 *(Superato il 18/12/2026 da RF-136: un piccolo deposito personale, D-89.)* Un **baule condiviso** al campo base conserva gli oggetti al sicuro: è l'unico modo di non perderli in spedizione.
- RF-54 Il letto: ci si dorme per chiudere la giornata (RF-32); vi si rinasce dopo la morte.

### 5.7 Regione e portale

*Tutta la sezione è superata il 18/12/2026 da D-86 e D-87: niente regioni; il portale sull'altare porta nel dungeon (RF-130).*

- RF-60 In città un **portale** porta nella regione; dalla regione si torna in città dal portale. Fra campo base e città si viaggia da un punto di passaggio. Nel campo base non c'è nessun portale (D-55).
- RF-61 MVP: **1 regione** fantasy, disegnata a mano e persistente, con nodi di risorse, un accampamento di goblin e l'ingresso del dungeon nascosto.
- RF-62 I nodi di risorse (minerali, erbe) si raccolgono e ricrescono dopo un numero di giorni **(da bilanciare)**. Alcuni oggetti del paesaggio sono distruttibili.
- RF-63 L'ingresso del dungeon va **scoperto** avvicinandosi: da lì in poi è segnato sulla mappa della regione, per sempre.

### 5.8 Dungeon

- RF-70 *(Superato il 15/12/2026 da RF-111 e RF-112.)* Il dungeon è composto da stanze disegnate a mano, scelte e collegate a ogni reset; termina con la stanza del boss.
- RF-71 Si esce dal dungeon dall'ingresso o, dopo il boss, da un'uscita che si apre; ciò che si ha addosso all'uscita è salvo. Dal 15/12/2026: il boss è quello dell'ultimo piano (RF-111); si esce dall'ingresso del piano 1 e dalla stanza di riposo di ogni piano (D-80, RF-122).
- RF-72 *(Superato il 15/12/2026 da RF-113.)* Quando l'ultimo giocatore esce, parte il **timer di reset** (in tempo di gioco). Durante il timer il dungeon resta com'è stato lasciato: rientrando si ritrovano i nemici uccisi assenti e i corpi dove erano.
- RF-73 *(Superato il 15/12/2026 da RF-114.)* Allo scadere: nuova composizione delle stanze, nemici ordinari, loot e boss rigenerati; la **memoria evolutiva** resta (§5.10).
- RF-74 Un giocatore morto non può rientrare nel dungeon fino al reset: all'ingresso compare il messaggio con il tempo che manca. Dal 16/12/2026 (D-75) il blocco dura fino al mattino dopo (parametro, in giorni), non fino al reset, e il messaggio dice quando si potrà rientrare.

### 5.9 Morte e recupero

- RF-80 Alla morte il personaggio lascia un **corpo** con tutto ciò che aveva addosso e rinasce al letto del campo base, con livello e abilità. Dal 18/12/2026: rinasce con i punti di classe e ciò che ha sbloccato (D-90); dove, finché non ha l'hub: PA-36.
- RF-81 I compagni ancora vivi possono prendere gli oggetti dal corpo e portarli fuori.
- RF-82 Quando tutti i giocatori escono dal dungeon (o muoiono), gli oggetti rimasti sul corpo passano al **nemico che ha ucciso** quel giocatore (D-39).
- RF-83 Il nemico che porta oggetti di un giocatore **resta nel dungeon anche dopo il reset**, riconoscibile, finché qualcuno non lo uccide; ucciso, lascia cadere quegli oggetti.
- RF-84 Se il nemico uccisore è stato ucciso prima di ricevere gli oggetti, questi restano sul corpo fino al reset, poi si perdono (D-39).

### 5.10 Evoluzione dei nemici

- RF-90 MVP: **1 specie che evolve**, il Goblin, con **2 stadi**: Goblin e Goblin Veterano. Lo stadio si vede dall'aspetto. Dal 16/12/2026 nel dungeon il goblin sta nei piani 5-10, e nei piani 1-4 ci sono 1-2 specie nuove (D-72, RF-125).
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

### 5.12 Il dungeon a piani (dal 15/12/2026, D-57 … D-81)

Dal 16/12/2026 tutti i punti aperti del dungeon sono decisi (D-57 … D-84).

- RF-110 Nel dungeon la camera è sempre in terza persona, anche dove stanze e corridoi hanno tetto e muri tutt'intorno e anche se la prima persona degli edifici è accesa (D-57).
- RF-111 Un dungeon ha i piani che dice la sua definizione nei dati: **il primo ne ha 10**, tutti dello stesso tema (D-72); quelli che verranno da 20 a 50 (D-70). Ogni piano, tranne l'ultimo, ha un **passaggio al piano dopo**; l'ultimo finisce con la stanza del boss. Si esce dall'ingresso del piano 1, dalla stanza di riposo di ogni piano (RF-122) e, vinto il boss, dall'uscita che si apre.
- RF-112 Ogni piano si compone dal **seme della settimana** e dal suo numero, assemblando con un senso stanze, corridoi e zone speciali disegnati a mano (D-58, D-69): con lo stesso seme il dungeon è identico per tutti e a ogni rientro; con un seme diverso cambiano i pezzi scelti, il loro ordine e ciò che contengono.
- RF-113 Il dungeon si resetta all'alba di ogni settimana di gioco (giorni 8, 15, 22…) (D-59, D-73). Fra un reset e l'altro si rientra quante volte si vuole e il dungeon resta com'è stato lasciato (D-74). All'ingresso un cartello dice quanto manca al reset, il livello di difficoltà e se il dungeon è già completato. Chi è dentro all'ora del reset riceve l'avviso «Esci al più presto o il dungeon ti divorerà» e ha 5 minuti reali (parametro) per uscire; chi resta dentro **perde tutto** ciò che ha addosso, per sempre e senza corpo, e rinasce al campo base (D-82), poi il dungeon si resetta.
- RF-114 Al reset: seme nuovo, quindi piani nuovi; nemici ordinari, bottino, trappole, segreti, boss e mappa da capo. Restano la scoperta dell'ingresso, la **memoria evolutiva** (§5.10), i nemici portatori di oggetti (RF-83) e il livello di difficoltà (D-74).
- RF-115 Vinto il boss dell'ultimo piano il dungeon è **completato**: un forziere per ogni giocatore presente, una volta per settimana (D-61, D-77).
- RF-116 Il **livello di difficoltà** va da 1 a 5: sale di 1 a ogni reset senza completamento e scende di 1 a ogni reset dopo il completamento; rende più forti i nemici e più ricche le ricompense (D-60, D-76).
- RF-117 Dopo la prima versione: ogni 5 piani cambia il **tema**; nei piani di mezzo i pezzi del tema dopo compaiono in misura crescente (D-66).
- RF-118 I piani mescolano stanze di combattimento, **platform**, **puzzle**, **trappole**, **loot nascosto** e **zone segrete** che si aprono con una **magia**, che per ora è un oggetto (D-62, D-79).
- RF-119 Nel dungeon si apre una **mappa** del piano in cui si è, che mostra solo ciò che il gruppo ha già visto (D-63).
- RF-120 Un nemico che non si è accorto dei giocatori non attacca; si accorge di loro vedendoli o sentendoli, e chi lo coglie alle spalle gli fa più danno (D-64).
- RF-121 Le stanze del dungeon sono di più **tipologie** (piccola, media, grande, arena del boss), grandi per i combattimenti; le misure di ogni tipologia sono provvisorie nei dati e le sceglie la persona provandole in gioco (D-67, D-78).
- RF-122 In **ogni piano** c'è una **stanza di riposo**: i nemici non entrano, vita e abilità si ricaricano, e da lì si fa l'**estrazione**, cioè si esce nella regione (D-68, D-80). Dal 18/12/2026 si esce all'altare in città (RF-130).
- RF-123 Chi ha fatto l'estrazione rientra **dove aveva lasciato**: nella stanza di riposo di quel piano; il piano di rientro è di ogni giocatore (D-71, D-81). Al reset si riparte dal piano 1. Chi muore rientra nella stanza di riposo del piano in cui è morto, e all'ingresso si può sempre ripartire dal piano 1 (D-84). *(Fino alla rettifica del 15/12/2026: arrotondato per difetto al multiplo di 5, superato.)*
- RF-124 Un reset senza completamento al livello 5 apre l'**ordalia** (livello 6): i mostri del dungeon escono e invadono la regione del dungeon finché il gruppo non vince il capo dell'invasione o completa il dungeon; poi il livello torna a 5 (D-76, D-83). Dal 18/12/2026 la regione non c'è più: la zona invasa è PA-40.
- RF-125 Le specie dei nemici dipendono dal piano: nel primo dungeon i goblin dal piano 5 al 10, una o due specie nuove nei piani 1-4 (D-72).

### 5.13 La nuova direzione (dal 18/12/2026, D-86 … D-93)

- RF-130 Il gioco ha **un solo dungeon** e nessuna regione. Il **portale sull'altare** in cima alla città porta all'ingresso del dungeon (con la scelta del piano di rientro, RF-123); dall'ingresso del piano 1, dall'estrazione e dall'uscita dopo il boss si torna **all'altare** (D-86, D-87).
- RF-131 Una partita nuova e un personaggio nuovo cominciano **in città** (dove di preciso: PA-36).
- RF-132 Le risorse (minerali, erbe) si raccolgono **nei piani del dungeon**: i nodi e gli oggetti distruttibili li mette la composizione del piano e tornano col reset (D-86, RF-114).
- RF-133 Il bottino si vende: ogni oggetto che si può trovare nel dungeon ha **almeno un mercante** in città che lo compra, salvo quelli che i dati marcano come non vendibili (D-89).
- RF-134 Ogni giocatore ha il suo **hub personale**, **bloccato** all'inizio. Si sblocca in città pagando il prezzo (parametro) con le **proprie** monete; sbloccato, vi si va dalla città e se ne torna. Prima dello sblocco nessuna postazione dei job si può usare: in città si compra e si vende soltanto (D-88). Visite dei compagni e contenuto: PA-33, PA-34.
- RF-135 Nell'hub le postazioni dei job sono **del proprietario** (D-88, D-92): solo lui le costruisce e, se ha il job, le usa.
- RF-136 Il **deposito personale** è piccolo (posti a parametro) e lo apre solo il proprietario; il contenuto non si perde per nessuna morte né al reset (D-89). Sta **alla gilda** (D-98); quanti posti: PA-35.
- RF-137 Il personaggio **non ha esperienza né livello**: vita, danno e le altre statistiche vengono dalla classe della run, dall'albero e dall'equipaggiamento (D-90).
- RF-138 Finita una run con l'uscita dal dungeon, il giocatore riceve i **punti della classe** con cui l'ha fatta, secondo la regola dei parametri (che cosa conta lo fissa il Game designer, PA-09); un avviso lo dice. Una run finita con la morte dà i punti **dimezzati** (parametro); nei salvataggi di oggi ogni livello oltre il primo diventa 1 punto della classe che il personaggio aveva e le abilità sbloccate restano (D-90, D-96).
- RF-139 Ogni classe ha nei dati un **albero**: nodi con un costo in punti di quella classe e dei prerequisiti; un nodo sblocca un'abilità, un potenziamento o una **sottoclasse**. Ciò che si sblocca resta per sempre, anche alla morte e al reset. I punti si spendono **alla gilda** (D-90, D-98). Nella MVP: le classi e gli alberi di D-95.
- RF-140 Prima di ogni run il giocatore sceglie la classe fra le **classi sbloccate**; una sottoclasse sbloccata è una classe a sé con cui partire (D-91). Scelta la classe all'altare, chi non ha addosso un'arma adatta riceve gratis **arma e armatura base** della classe; chi ha di meglio lo tiene (D-97).
- RF-141 Alla creazione il membro sceglie nome, razza, **job** e **classe di partenza**: il job è fisso (D-92), la classe si cambia prima di ogni run (D-91).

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

## 7. MVP — "un giro completo" (riscritta il 18/12/2026, D-93)

**Cosa potrà fare l'utente con la sola MVP**: da 1 a 4 amici, online, creano i personaggi (nome, razza, job, classe di
partenza) e arrivano nella città verticale; in cima, all'altare, scelgono la classe e attraversano il portale; ogni run
scende per i 10 piani dell'unico dungeon, combattendo e raccogliendo bottino e risorse, e finisce con l'estrazione o con
la morte, che costa tutto ciò che si ha addosso. In città vendono quasi tutto, mettono le cose di valore nel deposito
personale e spendono i punti della classe nel suo albero (abilità, potenziamenti, una sottoclasse con cui ripartire); con
le monete ciascuno sblocca il suo hub e lì, col suo job, forgia o distilla oggetti migliori di quelli della città.

Dentro la MVP: partita condivisa e cooperativa online 1-4; creazione del personaggio (1 razza, 2 classi base, 2 job:
Fabbro e Alchimista; classi e job nuovi: PA-30 … PA-32); combattimento con cooldown; calendario e giorno/notte; la città
verticale con l'altare e il portale, i 2 mercanti (fabbro ed erborista), monete e reputazione, il posto dove si rinasce e
si dorme (PA-36) e il deposito personale (PA-35); niente regioni; 1 dungeon generato dal seme della settimana, di 10 piani
di un tema solo (D-72), con le risorse da raccogliere nei piani, una stanza di riposo e d'estrazione in ogni piano, il
rientro dove si era lasciato, tipologie di stanze grandi scelte provandole, il boss in fondo, la ricompensa del
completamento e il reset settimanale con l'avviso a chi è dentro; morte, corpo, recupero, blocco del morto fino al
mattino dopo, oggetti al nemico; goblin a 2 stadi con memoria della specie, dal piano 5, e 1-2 specie nuove per i piani
1-4; il bottino che si vende tutto; i punti di classe a ogni run, l'albero di ognuna delle 2 classi con almeno una
sottoclasse, la scelta della classe all'altare; l'hub personale da sbloccare con le monete, con la postazione del proprio
job (fucina o laboratorio) e il letto; italiano e inglese; tastiera e controller; camera in terza persona con mirino, menu
in partita e indicatori di ciò che è fuori schermo (§5.11); grafica segnaposto; contenuti nei dati, salvataggi con
versione e controllo di versione e dati all'ingresso (RNF-06 … RNF-08).

Fuori dalla MVP, anche se nella direzione (§3.1): gilda con le quest, biblioteca, pescatore, chef, mercante casuale,
campo e laghetto dell'hub, razze nuove, job nuovi, altre sottoclassi, i piani oltre il decimo.

### 7.1 La MVP fino alla 0.12 (superata il 18/12/2026)

**Cosa avrebbe potuto fare l'utente con la sola MVP**: da 1 a 4 amici, online, creano i personaggi, partono
dal campo base, vanno in città, attraversano il portale, esplorano la regione raccogliendo risorse e scovano il
dungeon; lo affrontano, rischiano di perdere tutto e recuperano i compagni caduti; tornano, lavorano
le risorse alla fucina e al laboratorio, vendono in città e costruiscono. Al ritorno nel dungeon
ritrovano i goblin evoluti e quelli che portano il loro equipaggiamento. Il dungeon scende per 10
piani, con nemici nuovi nei primi e i goblin dal quinto; da ogni piano ci si estrae dalla stanza di riposo e si rientra
lì; è lo stesso per tutta la settimana di gioco (si rientra e si riprova) e, completato, ripaga bene.

Dentro la MVP: partita condivisa e cooperativa online 1-4; creazione del personaggio (1 razza,
2 classi, 2 job); combattimento con cooldown; calendario e giorno/notte; città con 2 mercanti,
monete e reputazione; campo base con fucina, laboratorio, baule e letto; 1 regione con portale,
risorse e scoperta del dungeon; 1 dungeon generato dal seme della settimana, di 10 piani di un tema solo
(D-72), con una stanza di riposo e d'estrazione in ogni piano e il rientro dove si era lasciato, con tipologie di stanze
grandi scelte provandole, il boss in fondo, la ricompensa del completamento e il reset settimanale con l'avviso a
chi è dentro (dal 15-16/12/2026, al posto delle stanze ricomposte e del timer di reset); morte,
corpo, recupero, blocco del morto fino al mattino dopo, oggetti al nemico; goblin a 2 stadi con memoria della specie,
dal piano 5, e 1-2 specie nuove per i piani 1-4;
italiano e inglese; tastiera e controller; camera in terza persona con mirino, menu in partita e
indicatori di ciò che è fuori schermo (§5.11); grafica segnaposto; contenuti nei dati, salvataggi con
versione e controllo di versione e dati all'ingresso (RNF-06 … RNF-08).

## 8. Dopo la MVP

Dal 18/12/2026 (§3.1): i luoghi della città oltre i due mercanti (gilda con le quest e le ricompense, biblioteca con
bastoni e tomi, pescatore, chef, il mercante casuale di ogni giorno); il campo, il laghetto e la cucina dell'hub, con la
pesca (SNZ-139) e il farming; le razze della registrazione (PA-30); le fogne come secondo dungeon; il dungeon oltre i 10
piani (PA-41). Restano dopo la MVP, dalla lista di prima: altre sottoclassi, razze, classi e job; NPC assoldabili (lavoratori e mercenari) — anche come
risposta per chi gioca da solo con i job esclusivi; automazione della base; gilda e spedizioni
automatiche; relazioni profonde con gli NPC (dialoghi, regali, routine); agricoltura e allevamento;
stagioni; altri biomi e dungeon; nel dungeon (15-16/12/2026): il cambio di tema ogni 5 piani e i dungeon da 20 a 50 piani, la difficoltà che
cresce e l'ordalia, le stanze platform, puzzle, con trappole, loot nascosto e zone segrete con le magie, la mappa del dungeon,
la furtività e la terza persona garantita col flag della prima persona acceso; mutazioni ed evoluzione per vittorie e tempo; evoluzione del boss;
audio; grafica definitiva; pubblicazione. Mod e contenuti da cartelle esterne restano esclusi
finché l'utente non decide altrimenti (D-52).

## 9. Punti aperti

PA-01 … PA-06 e PA-10 … PA-12 sono state confermate dall'utente il 09/12/2026: ora sono le decisioni D-34 … D-42 (§3).
PA-07 (motore di gioco e architettura di rete) è chiuso dalla scelta dell'utente del 09/12/2026: decisioni D-43 … D-45 (§3); motore, modello di rete e prova tecnica sono descritti in `docs/ARCHITETTURA.md` (§3, §6, §6.7).
PA-15 (dove guarda il corpo mentre si cammina) è chiuso dalla decisione della persona del 12/12/2026: D-54 (§3).
PA-08 (ruoli del team per il videogioco) è chiuso dalla scelta dell'utente del 09/12/2026: decisione D-46 (§3); la corrispondenza fra aree del backlog e ruoli è in testa a `docs/BACKLOG.md`.
PA-30 … PA-42 (18/12/2026) sono le domande della nuova direzione per la persona: ognuna ha la proposta dell'analista, e le
card di `docs/NUOVA_DIREZIONE.md` che ne dipendono lo dicono nella colonna «Aspetta».

| # | Punto | Proposta dell'analista |
|---|-------|------------------------|
| PA-09 | Valori di bilanciamento | Durata del giorno, timer di reset (proposta ChatGPT: 15/30/60/120 minuti per tipo di dungeon), soglie di reputazione e di evoluzione: li fissa il **Game designer** (D-46) |
| PA-13 | PC di riferimento per le prestazioni (RNF-09) | **Deciso** il 12/12/2026: «prevediamo settings di grafica per sistemare le prestazioni, non so dirti quale computer è meno potente ne da quale base partire». Riferimento: il PC della persona (Ryzen 7 5800X, Radeon RX 6600), col livello Alta. Il PC meno potente non si conosce: lo coprono le impostazioni di grafica (RF-105, T-072) |
| PA-14 | Salto e dislivelli | **Niente** nella MVP: il personaggio cammina su un solo piano, come oggi, e rilievi e gradini sono solo scenario. Salto, scale e pendenze sarebbero una card a parte dopo la MVP. **Cambiato dalla persona il 12/12/2026**: negli edifici ci sono soppalchi con scale, e da un bordo si cade senza danni (SNZ-108 il formato e il controllo, SNZ-110 il movimento, SNZ-109 gli edifici). **E il 13/12/2026**: si salta (SNZ-118), con Spazio o il pulsante in basso del controller: circa 1,1 m, più lontano correndo, senza danni e senza consumare niente; muri, tetti, ringhiere e bordi dei luoghi restano chiusi |
| PA-16 | Che cosa genera il seme (D-58) | **Deciso il 15/12/2026: D-69**, come la proposta. *Proposta di allora:* Le stanze restano **disegnate a mano** (come moduli); il seme sceglie quali usare, le gira, le collega e decide che cosa c'è dentro (nemici, bottino, trappole, segreti, varianti degli arredi). La forma di stanze e corridoi **non** si genera dal nulla: costa molto di più e si controlla male (misure, prestazioni, camera) |
| PA-17 | Il dungeon della MVP, l'uscita e come cambia il tema (D-65, D-66, D-70) | **Deciso il 16/12/2026: D-72** (10 piani, un tema; l'uscita: D-80). *Proposta di allora:* Il numero dei piani è deciso (D-70: da 20 a 50). Il primo dungeon ne ha **20**; **nella MVP tutti del primo tema** (i temi dopo vengono dopo la MVP), col boss solo al piano 20. Si esce dall'**ingresso di ogni piano**, che è anche il punto d'arrivo del rientro (D-71). Il tema: il piano 1 è tutto del tema A, il piano 6 tutto del tema B, e nei piani 2-5 i pezzi del tema B sono il 20, 40, 60, 80% (parametro). I due temi li sceglie la persona fra le proposte del designer |
| PA-18 | Settimana di gioco e momento del reset (D-59, SNZ-23) | **Deciso il 16/12/2026: D-73** (chi è dentro riceve l'avviso e deve uscire; il reset non aspetta). *Proposta di allora:* Una settimana sono **7 giorni del calendario**, contati dal giorno 1 della partita; il reset cade all'**alba** (ora del parametro) dei giorni 8, 15, 22…, uguale per tutti i dungeon. Se in quel momento qualcuno è dentro, il reset **aspetta** che il dungeon si svuoti (cartello «Reset in sospeso»): nessuno viene espulso |
| PA-19 | Che cosa resta fra un ingresso e l'altro e dopo il reset (D-14, D-19, D-22) | **Deciso il 16/12/2026: D-74**, come la proposta. *Proposta:* **Nella stessa settimana** il dungeon resta come lasciato: nemici uccisi assenti, bottino preso, porte, puzzle e segreti aperti, mappa e corpi. **Al reset** tutto si rifà dal seme nuovo; restano la scoperta dell'ingresso, la memoria della specie, i Veterani vivi e i portatori di oggetti (che ricompaiono allo stesso numero di piano) e il livello di difficoltà |
| PA-20 | Blocco del morto (D-11) con il reset settimanale | **Deciso il 16/12/2026: D-75**, fino al mattino dopo. *Proposta di allora:* Oggi un morto resta fuori fino al reset: fino a 7 giorni di gioco, e da soli non si potrebbe più «provare a completarlo». Proposta: il blocco dura **fino al mattino dopo** (parametro, in giorni), e cambia D-11. In alternativa resta fino al reset |
| PA-21 | Quanto cresce la difficoltà (D-60) | **Deciso il 16/12/2026: D-76** (livelli 1-5, il 6 è l'ordalia). *Proposta di allora:* **+1 livello** per ogni reset senza completamento, fino a un tetto (parametro, proposta 5); il completamento lo riporta **giù di uno**. Ogni livello alza vita e danno dei nemici e il loro numero (parametri) e anche le ricompense. Non tocca la memoria della specie, che resta un conto a parte |
| PA-22 | Completamento e ricompense (D-61) | **Deciso il 16/12/2026: D-77**, come la proposta. *Proposta:* «Completato» = vinto il boss dell'ultimo piano. Si apre la **stanza del tesoro**: un forziere **per ogni giocatore** che era nel dungeon in quel momento, col bottino proprio, più ricco col livello di difficoltà; **una volta per settimana**. Fino al reset il dungeon resta «Completato»: si rientra, ma il boss non torna e il premio non si ridà |
| PA-23 | Le magie delle zone segrete (D-62) | **Deciso il 16/12/2026: D-79**, un oggetto. *Proposta:* Non legarle alla classe, che è fissa (D-35): sono **pergamene** che chiunque usa, per ora due, **fuoco** (brucia rovi e ragnatele) e **luce** (mostra muri falsi e rune); si trovano nel dungeon e si comprano dall'erborista. Dopo la MVP |
| PA-24 | Quanto grandi (D-67) | **Deciso il 16/12/2026: D-78**: tipologie di stanze con valori provvisori, scelte dalla persona provandole; i numeri qui sotto diventano i valori provvisori di partenza. *Proposta di allora:* Nel dungeon: corridoi **almeno 8 m**, stanze **almeno 16 m** di lato (consigliato 20-24), stanza del boss **almeno 32 m**, soffitto **almeno 6 m** (boss 10), passaggi 4 × 4 m. L'architetto conferma che reggono i 60 fotogrammi (RNF-09) e aggiorna A-34 |
| PA-25 | Che cosa fa un punto di riposo (D-68) | **Deciso il 16/12/2026: D-80**, come la proposta ma **una in ogni piano**, ed entra nella MVP perché è l'estrazione. *Proposta di allora:* Una stanza **sicura**: i nemici non entrano e non ci si combatte; vita e abilità si ricaricano piano; da lì si **esce** dal dungeon. Uno ogni 2 piani (parametro). Il rientro lo decide D-71 (il piano lasciato), non il punto di riposo. Dopo la MVP |
| PA-26 | Il rientro al piano lasciato: di chi, alla morte e al reset (D-71) | **Per giocatore**: ognuno ha il suo piano di rientro, l'ultimo piano da cui è uscito, e arriva **all'ingresso** di quel piano; all'ingresso del dungeon sceglie fra quel piano e il piano 1, così chi è rimasto indietro può ripartire con un compagno nuovo. Chi **muore** ha come piano di rientro quello in cui è morto (quando potrà rientrare, PA-20). **Al reset** tutti ripartono dal piano 1, perché i piani sono nuovi. **Risposta del 16/12/2026: D-81** («Esci e rientri dove avevi lasciato»); ciò che resta passa a PA-29 |
| PA-27 | Il reset con qualcuno dentro: quanto tempo e che cosa si perde (D-73) | **Deciso il 16/12/2026: D-82**, come la proposta. *Proposta:* Dall'avviso ha **5 minuti reali** (parametro) per uscire, con un conto alla rovescia a schermo. Chi resta dentro è «divorato»: tutto ciò che ha addosso **si perde per sempre**, senza corpo da recuperare e senza passare al nemico (D-39 non vale); rinasce al letto del campo base con livello e abilità (D-22), e non ha il blocco del morto perché il dungeon è nuovo |
| PA-28 | L'ordalia: quale zona e come finisce (D-76) | **Deciso il 16/12/2026: D-83**, come la proposta. *Proposta:* La zona è la **regione del dungeon**: i mostri del dungeon vi girano e attaccano chi passa, e i nodi di risorse vicini all'ingresso non si raccolgono. Finisce quando il gruppo vince il **capo dell'invasione**, che compare nella regione; allora il livello torna a 5. Durante l'ordalia il dungeon si può affrontare al livello massimo, e completarlo la fa finire anche lui |
| PA-29 | Il rientro: alla morte e con chi è più indietro (D-81) | **Deciso il 16/12/2026: D-84**, come la proposta. *Proposta:* Chi **muore** rientra, dopo il blocco, nella stanza di riposo del piano in cui è morto. Per giocare con un compagno che è più indietro, all'ingresso si può sempre scegliere di **ripartire dal piano 1**; il proprio piano di rientro non si perde finché non se ne fa un'estrazione da un altro piano |
| PA-30 | Le razze (DIR-06) | **Domanda per la persona.** Razze che stanno bene con tutte le classi (paguro, vetrata, sole, stella cadente…) o razze standard? *Proposta:* nella MVP resta **una razza** standard (RF-11); le razze della registrazione vengono dopo, una alla volta, e ognuna si prova con ogni classe e coi suoi oggetti migliori (il «paguro con l'arco leggendario») prima di entrare. Le razze non danno bonus finché la persona non lo decide |
| PA-31 | Classi e sottoclassi della MVP (D-90, D-91) | **Deciso il 18/12/2026: D-95**, come la proposta (Guerriero e Arciere). *Proposta:* le **2 classi base** di oggi (mischia e distanza) restano le classi base; ognuna ha un **albero piccolo** (circa 6-8 nodi: le 2 abilità di oggi, 2-3 potenziamenti, **1 sottoclasse**); una sottoclasse è una classe a sé, col suo equipaggiamento base e il suo albero, e i punti di una run fatta con lei vanno al suo albero; nomi, nodi e costi li propone il Game designer e la persona li approva. Il mago (bastoni e tomi della biblioteca, l'evocatore) è una classe di dopo la MVP |
| PA-32 | I job nuovi (D-92, DIR-02, DIR-03) | **Domanda per la persona.** Chef, pescatore, contadino (il campo), chi lavora la pelle (DIR-04): quali sono job e quando? *Proposta:* nella MVP restano **Fabbro e Alchimista**; la pelle per ora la lavora il Fabbro (armature); **chef** e **pescatore** sono i primi job di dopo la MVP, con la cucina e il laghetto dell'hub; il pescatore della città vende l'attrezzatura (SNZ-139) |
| PA-33 | Che cosa resta del campo base condiviso (D-88) | **Domanda per la persona.** *Proposta:* non c'è più un luogo del gruppo. Il campo base già disegnato (SNZ-24: conca, cascata, laghetto, casa) diventa il **modello dell'hub**: ogni giocatore ne ha una **copia sua**, con la casa (un letto, una camera), la postazione del suo job e il laghetto. I compagni **possono entrare** nell'hub di un altro quando il proprietario è dentro, ma non usano le sue postazioni né il suo deposito. Le 4 camere della casa comune diventano una |
| PA-34 | L'hub: prezzo e che cosa c'è dentro (D-88) | **Domanda per la persona.** *Proposta:* il prezzo è un **parametro** (lo fissa il Game designer, circa 3-5 run di vendite); sbloccato, l'hub ha la casa col letto e **un lotto** su cui il proprietario costruisce, con monete e materiali, **la postazione del suo job** (riusa SNZ-26: Fucina o Laboratorio). Campo, laghetto da pesca e cucina dopo la MVP |
| PA-35 | Il deposito personale: dove e quanto (D-89) | **Domanda per la persona.** Il dove è deciso il 18/12/2026 (D-98: alla gilda); resta quanti posti. *Proposta:* c'è **da subito, in città** (alla gilda o in una banca), perché l'hub all'inizio è chiuso; ha **8 posti** (parametro) nella griglia dello zaino; sbloccato l'hub, lo stesso deposito si apre anche da casa. Ci va qualunque oggetto; nessuna morte e nessun reset lo toccano |
| PA-36 | Dove si comincia, si rinasce e si dorme prima dell'hub (D-22, D-82, RF-32, RF-54, RF-80) | **Domanda per la persona.** *Proposta:* una **locanda in città** con un letto per ogni giocatore: lì comincia la partita, lì si rinasce dopo la morte e lì si dorme per chiudere la giornata. Sbloccato l'hub, si rinasce e si dorme nel letto dell'hub. La giornata si chiude quando tutti i presenti dormono, ognuno nel suo letto |
| PA-37 | Morte e livelli: i punti della run e i personaggi già salvati (D-90) | **Deciso il 18/12/2026: D-96**, come la proposta. (a) *Proposta:* una run finita con la morte dà **comunque** i punti di ciò che si è fatto, ma **ridotti** (parametro, la metà): con l'estrazione si guadagna di più. (b) *Proposta:* nei salvataggi di oggi esperienza e livello spariscono e **ogni livello oltre il primo** diventa 1 punto della classe che il personaggio aveva; le abilità già sbloccate restano sbloccate |
| PA-38 | Le monete alla morte (D-41) | **Domanda per la persona.** Le monete oggi stanno addosso e si perdono alla morte (D-41); ora servono a sbloccare l'hub. *Proposta:* le monete **non stanno più nello zaino**: sono un conto del personaggio, che nessuna morte tocca (nel dungeon non si spendono). Cambia D-41 e un criterio di SNZ-31. In alternativa restano come oggi, e le cose di valore si salvano solo col deposito |
| PA-39 | L'equipaggiamento base della classe a ogni run (D-91) | **Deciso il 18/12/2026: D-97**: arma **e armatura** base, non solo l'arma. Ogni classe ha il suo equipaggiamento base; alla morte si perde tutto (D-05). *Proposta di allora:* scegliendo la classe all'altare, chi non ha addosso un'arma adatta riceve **gratis l'arma base** della classe (niente armatura); chi ne ha una migliore la tiene. Così una morte non lascia mai senza arma |
| PA-40 | L'ordalia senza regione (D-76, D-83) | **Domanda per la persona.** *Proposta:* i mostri escono dal portale e invadono **la terrazza dell'altare** in cima alla città; il portale si raggiunge solo combattendo; finisce come oggi (il capo dell'invasione o il completamento). Resta dopo la MVP |
| PA-41 | Quanto è profondo il dungeon (D-70, D-72, D-86) | **Domanda per la persona.** *Proposta:* nella MVP restano i **10 piani** di D-72; il dungeon unico cresce poi verso i **50 piani** di D-70, un tema ogni 5 piani (D-66), con le card dei temi |
| PA-42 | I luoghi della città nella MVP e dove si spendono i punti (DIR-02) | **Deciso il 18/12/2026: D-98**, come la proposta: albero e deposito alla gilda. *Proposta:* nella MVP la città ha l'**altare col portale**, i **2 mercanti** di oggi (fabbro ed erborista), la **gilda** come edificio, dove si spendono i punti nell'albero e si apre il deposito, la **locanda** (PA-36) e l'accesso all'**hub**. Le quest della gilda, la biblioteca, il pescatore, lo chef e il mercante casuale vengono dopo |
