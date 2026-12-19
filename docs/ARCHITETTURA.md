# Architettura — Sanzen

> **Versione 1.0** (09/12/2026), progetto BroTeam **SNZ**. Chiude il punto aperto **PA-07** (motore
> di gioco e architettura di rete) di `docs/REQUISITI.md` 0.3, sul backlog `docs/BACKLOG.md` 1.1.
> Le scelte sono dell'utente (09/12/2026): **Godot 4 .NET (C#)**, rete **diretta con UPnP e codice
> d'invito** (Tailscale/ZeroTier come ripiego, 0 €), **prova tecnica sulla rete prima di T-009** (una
> sessione). Le decisioni del registro (§10) sono approvate. Le sigle D-nn, RF-nn, RNF-nn, T-nnn sono
> quelle di requisiti e backlog; le decisioni dell'Architetto sono **A-nn**. Il confronto dei motori e
> dei trasporti scartati sta, in breve, nell'Appendice A.
>
> Nessuno strumento è stato installato né provato per scrivere questo documento: i punti marcati
> **[da verificare]** si confermano in **T-001** o nella **prova tecnica sulla rete** (§6.7).
>
> **Versione 1.1** (09/12/2026), sulla richiesta dell'utente di preparare il codice C# a crescere
> («aggiungere in futuro nuove funzionalità più facilmente»): nuova **§11 Estendibilità**, vincolante
> per chi sviluppa e metro della review (contenuti guidati dai dati, composizione, punti di
> estensione, confini, versioni di salvataggi e messaggi, liste di controllo, ciò che non si astrae);
> decisioni **A-16 … A-24**. Ritocchi coerenti in §4 (il repository git ora esiste), §6.4 (posto dei
> luoghi non più fisso), §6.5 (ingresso), §7.2, §8.1, §8.2, §9.2.
>
> **Versione 1.2** (09/12/2026): l'utente approva A-16 … A-24 (scelta dell'utente del 09/12/2026) e
> decide due punti della 1.1, ora a registro: **niente mod né contenuti esterni** (A-25, §11.7) e
> **rifiuto all'ingresso di chi ha dati di gioco diversi** (A-26, §6.5, §11.5).
>
> **Versione 1.3** (12/12/2026), card SNZ-65 (R-0): la persona approva la proposta
> `docs/proposte/RELAY.md` (§10, decisioni del 12/12/2026). Le partite fra case passano per un **relay
> UDP puro** (`sanzen-relay`) sul server di BroTeam, in un contenitore isolato, con **chiave del
> gruppo** per aprire le partite e **codice d'invito formato 2**; diretto in rete locale e con UPnP
> quando c'è; Tailscale/ZeroTier non sono più il ripiego consigliato. Decisione **A-27**; ritocchi in
> §2, §3, §6.2, §7.1, §9.5, Appendice A. Il dettaglio di protocollo, limiti, log e sicurezza resta in
> `docs/proposte/RELAY.md` §3.1, §5, §6, ed è vincolante come questo documento. I punti marcati
> **[da verificare in R-1]** li conferma o corregge la prova tecnica del relay (SNZ-66).
>
> **Versione 1.4** (12/12/2026): la persona approva i modelli in **Blockbench**
> (`docs/proposte/BLOCKBENCH.md`, §8) e la prova P-9 riesce (§9, 11/12/2026). Il formato `.voxt` è ritirato
> prima di avere un lettore; **§7.4 è riscritta**: `.bbmodel`, texture in PNG separati, scheletro, giunture
> flessibili. Decisioni **A-28 … A-31** (sostituiscono A-10, rileggono A-11); ritocchi in §0, §1, §4, §5,
> §7.1, §7.2, §8.1, §9.5, §9.6, §11.4, §11.6.
>
> **Versione 1.5** (12/12/2026): la persona, giocata la prova, decide «approvo la terza persona» (D-53). La
> camera isometrica esce; **§7.3** (camera, puntatore, comandi) e **§7.5** (misure degli interni) sono
> riscritte, nuova **§7.6** (mira e colpo, luce, limiti di prestazioni); ritocchi in §0, §6.1, §7.2, §7.4,
> §8.1, §8.2, §9.5, §11.3. Decisioni **A-32 … A-36**. Inoltre **A-37** (l'ordine degli scambi di oggetti in
> rete, §6.5) e **A-38** (le giunture come consegnate dalla T-062, §7.4).
>
> **Versione 1.6** (12/12/2026, card T-067): la persona decide che il corpo guarda sempre verso il mirino (D-54, già
> PA-15) e chiede la **vista frontale**: §7.3 ha la regola e l'azione `camera_front_view`. Provata,
> la vuole senza zoom né cambi d'altezza (SNZ-91): la stessa camera, che ruota di 180°.
>
> **Versione 1.7** (12/12/2026, card SNZ-88): le animazioni si importano e il personaggio si anima (§7.4, «Le animazioni» e
> «Le animazioni in gioco»); il limite di 60° del polso entra nel controllo. Nella vista frontale
> si colpisce, davanti al personaggio (§7.3).
>
> **Versione 1.8** (12/12/2026, card SNZ-96): i livelli di grafica come consegnati (§7.6), `grafica.json` (§8.1) e
> `settings.json` alla versione 4 (§8.2).
>
> **Versione 1.9** (12/12/2026, card SNZ-94): i segni di ciò che è fuori schermo (§7.3) e la vita massima nel messaggio
> della vita, `protocolVersion` 7 (§6.1).
>
> **Versione 1.10** (12/12/2026, card SNZ-108): i luoghi si costruiscono dai `.livello`; §7.5 fissa la sintassi, i campi di
> `pezzi.json` e gli edifici, anche con soppalchi e scale. Decisione **A-39**; ritocchi in §7.1, §7.2, §7.4, §8.1, §11.4, §11.5 e §11.6.
>
> **Versione 1.11** (12/12/2026, card SNZ-110): si sale, si scende e si cade. Le misure di scale e soppalchi (§7.5), il
> movimento a terra (§7.3), ciò che l'ospite accetta in verticale (§6.1) e la regola dello stesso piano (§7.6). Decisione **A-40**.
>
> **Versione 1.12** (12/12/2026, card SNZ-109): botteghe e strutture sono edifici chiusi in cui si entra, coi lotti di
> 16 × 16 m, scritti in `gioco/livelli/edifici/`, e la piazza campione è un `.livello` (§7.5); scale al più di 40°, 3 m sopra un
> soppalco; le luci degli interni e le primitive della piazza (§7.6).
>
> **Versione 1.13** (12/12/2026, card SNZ-111): si corre. Le andature (§7.3), ciò che l'ospite accetta di corsa (§6.1) e
> l'animazione `run`, la polvere e le scie (§7.4). Decisione **A-41**.
>
> **Versione 1.14** (13/12/2026, card SNZ-121): l'aspetto del personaggio: i vestiti, la guida per chi li modella e la tinta
> (§7.4), `vestiti.json` e `tinte.json` (§8.1), salvataggio alla versione 4 (§8.2), `protocolVersion` 8 (§6.5), la lista di §11.6.
>
> **Versione 1.15** (13/12/2026, card SNZ-120): i primi vestiti; la guida di §7.4 dice come stanno uno sull'altro e come si cerca la
> pelle che spunta.
>
> **Versione 1.16** (13/12/2026, card SNZ-112): ci si accovaccia. La posizione del corpo, lo spazio per rialzarsi, la camera e i
> comandi (§7.3), ciò che viaggia e ciò che l'ospite accetta (§6.1), le animazioni `crouch_idle` e `crouch_walk` (§7.4);
> `protocolVersion` 9. Decisione **A-42**.
>
> **Versione 1.17** (13/12/2026, card SNZ-119): di corsa si scivola. Lo slancio, che servirà anche allo scatto (§7.3), ciò che viaggia e
> ciò che l'ospite accetta (§6.1), l'animazione `slide` e la polvere (§7.4); `protocolVersion` 10. Decisione **A-43**.
>
> **Versione 1.18** (13/12/2026, card SNZ-126): le ante aperte fermano chi cammina (§7.5), e il corpo non entra quasi mai negli spigoli (§7.3).
>
> **Versione 1.19** (13/12/2026, card SNZ-23): il tempo di gioco (§6.4, §8.2) e la luce dell'ora (§7.6), `luce.json` (§8.1);
> l'ora dell'ospite ai client (§6.4), `protocolVersion` 13.
>
> **Versione 1.20** (13/12/2026, card SNZ-118): si salta. Il salto, lo strato `salto` e la camera (§7.3), ciò che viaggia e ciò che
> l'ospite accetta (§6.1), le animazioni `jump`, `leap` e `land` e la polvere (§7.4), dove non si sale (§7.5); `protocolVersion` 11.
> Decisione **A-44**.
>
> **Versione 1.21** (13/12/2026, card SNZ-113): si scatta, anche a mezz'aria, e si schiva. Il dash e la sua camera (§7.3), ciò che l'ospite accetta e quando decide
> un colpo su chi è collegato (§6.1), le animazioni `dash` e `dash_back` e il vento (§7.4); la pozione passa a R; `protocolVersion` 12.
> Decisione **A-45**.
>
> **Versione 1.22** (13/12/2026, card SNZ-118 e SNZ-113): chi gioca non resta più incastrato fra gli arredi, né a terra né per aria (§7.3); ciò che
> l'ospite accetta da chi si posa per un attimo su un bordo (§6.1) e la prova `test-incastri` (§9.6). Con la SNZ-23 unita, `protocolVersion` 14.
>
> **Versione 1.23** (13/12/2026, card SNZ-120): i vestiti a filo. Petto, bacino e cosce hanno tutti mezza unità di margine, ciò che si vede
> è fatto di blocchi chiusi, e `prova/foglio_vestiti.py --profilo` misura quanto sporge il bacino, i bordi di foglio e il panno in vista (§7.4).
>
> **Versione 1.24** (13/12/2026, card SNZ-147): le facce nel gioco (§7.4 «La faccia»), `occhi.json` ed `espressioni.json` (§8.1), salvataggio
> alla versione 5 (§8.2), le espressioni uguali per tutti (§6.1), `protocolVersion` 15.
>
> **Versione 1.25** (13/12/2026, card SNZ-24): il campo base nella conca, e la casa comune con le stanze scavate nella montagna (§7.5).
> La partita comincia lì, e fra campo e città si viaggia (§6.4, §7.5).
>
> **Versione 1.26** (13/12/2026, card SNZ-5): il colore di una parte emissiva che cambia mentre si gioca, e le mosse che spostano il corpo (§7.4).
> Il 14/12/2026 si aggiungono gli effetti a cubetti legati a una mossa (§7.4) e le classi addosso ai personaggi (§7.4, §6.5), `protocolVersion` 16;
> e, con la SNZ-151, barbe e baffi (§7.4) e il salvataggio alla versione 6 (§8.2), `protocolVersion` 17.
>
> **Versione 1.27** (14/12/2026, card SNZ-152): la faccia cambia con le azioni (§7.4 «La faccia»), `azioni_faccia.json` (§8.1). Nessun messaggio nuovo.
>
> **Versione 1.28** (14/12/2026, card «Armi riposte»): le armi della classe si estraggono solo in combattimento (§7.4 «Le armi riposte»), l'azione `draw_weapon` (§7.3), e se è estratta
> lo dice lo stato del corpo (§6.1), `protocolVersion` 18.
>
> **Versione 1.29** (14/12/2026, card «I colpi e l'estrazione della spada»): tre colpi in fila, il fendente d'estrazione e i segni del colpo quando la lama arriva (§7.4 «Il colpo con l'arma»); le armi
> escono scorrendo dal loro posto (§7.4 «Le armi riposte»). Nessun messaggio nuovo: `protocolVersion` resta 18.
>
> **Versione 1.30** (14/12/2026, card SNZ-134): il manichino d'allenamento si colpisce (§7.5), e la parte `Objects` di chi combatte. Nessun messaggio nuovo.
>
> **Versione 1.31** (14/12/2026, card SNZ-161): la prima persona dentro gli edifici (§7.3), dietro un flag spento. Nessun messaggio nuovo.
>
> **Versione 1.32** (15/12/2026, card SNZ-20): i proiettili come dati, `proiettili.json` (§7.6 «I proiettili», §8.1, §11.6); il tiro dell'arciere
> è la forma `projectile`, con la carica e la gravità; i numeri del tiro in `parametri.json` (`combat.aimingPace`, `chargeSeconds`, `leastCharge`).
> Nessun messaggio nuovo: la carica di un client e la mira per gli altri client restano da portare in rete (§7.6).
>
> **Versione 1.33** (15/12/2026, card SNZ-20, rete): la carica nella richiesta `AbilityRequest` e la mira e la carica nell'annuncio `AbilityUsed`
> (§6.1, §7.6 «I proiettili»): gli altri client vedono la freccia. `protocolVersion` 19.
>
> **Versione 1.34** (15/12/2026, card SNZ-20, review): sull'ospite la carica di un client non supera il tempo dal suo tiro di prima diviso
> `combat.chargeSeconds` (`ShotCharge.Bound`, `AbilitySlots.SinceUse`); `restSpeed` e `bite` nei proiettili (§7.6). Nessun messaggio nuovo.
>
> **Versione 1.35** (15/12/2026, card SNZ-165): le rifiniture della prima persona negli edifici (§7.3): il corpo sfuma col passaggio, l'ombra ha
> la testa, i tipi di luogo in cui vale sono un dato (`FirstPersonPlaces`); nei dungeon si resta in terza persona (la persona, 15/12/2026). Nessun
> messaggio nuovo.
>
> **Versione 1.36** (16/12/2026, card SNZ-143): gli edifici a quote diverse nei luoghi, con `quota` nella riga di `edifici` (§7.5); i terrapieni
> a cui porta una scala restano liberi dalle scatole del salto, e il controllo guarda il bordo e le porte anche in quota (§7.5); la prova
> `test-quote` (§9.6). Nessun messaggio nuovo.
>
> **Versione 1.37** (15/12/2026, card SNZ-127): l'ospite respinge chi ha il corpo dentro un muro, un'anta o una lastra in qualunque posa che dica
> (accovacciato, scivolata, salto, dash), non solo in piedi (§6.1, `Footing.FitsBody`). Il protocollo non cambia.
>
> **Versione 1.38** (16/12/2026, card SNZ-168; **proposta del developer, da rivedere dall'architetto**): le tipologie delle stanze del
> dungeon. Una stanza dice la sua dopo il tipo (`tipo stanza media`, §7.5); lato, corridoi, soffitto e passaggi di ognuna stanno in
> `tipologie_stanze.json` (§8.1), e il controllo dei `.livello` li pretende (A-34). Città, campo base, regione ed edifici come prima.
> Nessun messaggio nuovo.
>
> **Versione 1.39** (16/12/2026, card SNZ-21): i nemici (§7.5 «I nemici»): `specie.json` con stadi, sensi e bottino (§8.1, §11.2), il cervello
> `chaser` con la vista e l'udito in `Core/Rules/Ai` (§11.3), i rumori dei giocatori (`noise` in `parametri.json`), `enemies` in `parametri.json`,
> `PlayerKilled` con specie, stadio e tags della vittima. In rete il nemico è un'entità dell'ospite che si muove (`ReplicatedKinds.RegisterMoving`), e i
> suoi attacchi viaggiano nel posto dei salti dello stato del corpo (`IShownGestures`): nessun messaggio nuovo, `protocolVersion` invariato. L'avviso
> fuori schermo all'attacco, `enemies.attackReach`, `senses.grudgeSeconds`; la partita dei nemici in `test-combattimento` (§9.6).
>
> **Versione 1.40** (16/12/2026, card SNZ-130, rete): in gruppo F7 e F6, i luoghi campione dei comandi di prova, li ha chi ospita e portano
> tutti (§6.4, «I luoghi di prova in gruppo»): ognuno al suo posto libero accanto all'inizio (`GroupSeats`), con la RPC `GatherAt`;
> chi entra dopo o rientra arriva lì. `protocolVersion` 20. La prova `test-gruppo` (§9.6).
>
> **Versione 1.41** (16/12/2026, card SNZ-42): la morte, il corpo e la rinascita (§6.1 «Da morti», §7.3 «Da morti»): `Core/Rules/Death` (`Deaths`,
> `Belongings`) e `DeathSystem`, l'evento `RespawnDue`, i corpi nella partita (`Core/Save/Corpses`, salvataggio alla **versione 7**, §8.2), i punti
> accanto ai letti (`Core/Levels/BedSpots`), `death` in `parametri.json` (§8.1). In rete il corpo è un'entità ferma dell'ospite (`corpse`), e la
> rinascita di un client è una nuova epoca del suo corpo (`MoveAuthority.Respawn`) detta con `CorrectOwnState`: nessun messaggio nuovo,
> `protocolVersion` invariato. La partita della morte in `test-combattimento` (§9.6).
>
> **Versione 1.42** (16/12/2026, card SNZ-175): le specie dei piani 1-4, Ragno di Lume (`lantern_spider`) e Larva di Pozzo (`pit_grub`), col cervello
> `chaser` e senza codice per specie (§7.5 «I nemici»). Un'abilità dice l'istante del colpo di un nemico (`windupSeconds`) e lo spostamento mentre
> attacca (`lunge`, `Core/Rules/Ai/EnemyAttack`); uno stadio la misura del suo corpo (`body`); un aspetto le sue luci animate (`Glow`). L'avviso fuori
> schermo e `enemies.attackReach` contano l'istante del colpo e il balzo. In rete come i goblin: nessun messaggio nuovo, `protocolVersion` invariato.
>
> **Versione 1.44** (16/12/2026, card SNZ-122): `test-sync` stabile: le prove a più processi mettono `Engine.PhysicsJitterFix` a 0 e misurano lo scatto sui passi di fisica (§ livelli dei test, «Il passo dei fotogrammi»).
>
> attacca (`lunge`, `Core/Rules/Ai/EnemyAttack`); uno stadio la misura del suo corpo (`body`); un aspetto le sue luci animate (`Glow`). In rete
> come i goblin: nessun messaggio nuovo, `protocolVersion` invariato.
>
> **Versione 1.45** (16/12/2026, card SNZ-190): la parata con lo scudo (§7.4 «Lo scudo»): `guard` in `classi.json` (§8.1), `ShieldGuard` in
> `Core/Rules/Combat`, l'azione `shield` (tasto destro, grilletto sinistro, §7.3), chi barcolla non usa abilità, il contrattacco. In rete decide
> l'ospite: `BodyState.IsGuarding`, l'undicesimo valore di `NetState`, e `HealthUpdate.Guard` (§6.1); `protocolVersion` 20.
>
> **Versione 1.46** (16/12/2026, card SNZ-114): chi cade nel vuoto torna al campo base (§6.1 «Il vuoto»): `death.voidDepth` in `parametri.json`
> (§8.1), `Voids` in `Core/Rules/Death`, `LevelFloors` in `Core/Levels` (un punto salvato senza pavimento non è un posto da cui ricominciare,
> `Main.IsARealPlace`), `MatchFalls` e `MatchSync.HasFloorUnder` nel gioco. Nessun messaggio nuovo: `protocolVersion` invariato.
>
> **Versione 1.47** (16/12/2026, card SNZ-194): tre direzioni dell'interfaccia da provare nel gioco (§7.3 «Le direzioni dell'interfaccia»):
> solo coi comandi di prova, il tasto T le alterna su menu, HUD e inventario; spenta, l'interfaccia è quella di prima. I caratteri OFL in
> `gioco/asset/font/` (§4, regola 1); il comando `test-interfaccia` (§9.6). Niente dati né regole del gioco toccati.
>
> **Versione 1.48** (16/12/2026, card SNZ-75): il tema «Forgia» è il tema di tutto il gioco (§7.3 «Il tema "Forgia"»): schermo di
> base 1920 × 1080 (`canvas_items`, `expand`), nessun testo sotto 24 px, le scene scelgono i tipi del tema invece di ritoccare
> colori e caratteri. Le direzioni B e C e il tasto T di SNZ-194 si tolgono; `test-interfaccia` prova il tema.
>
> **Versione 1.49** (16/12/2026, card SNZ-198): l'inventario a griglia (§6.5 «La griglia», §8.1, §8.2). `inventory.width` × `inventory.height` in
> `parametri.json` al posto di `inventory.slots`; in `oggetti.json` ogni oggetto ha `width`, `height` (a forma fissa, non si ruota) e `maxStack`, al
> posto di `stackable` e del parametro globale `inventory.maxStack`. In `Core`: `Common/CellGrid` e `CellSize` (la geometria, che usano le regole e la
> lettura del salvataggio), `CharacterInventory` a griglia con `Fits`, `CoveredBy`, `Read`, e `ItemRules.Arrange`. Salvataggio alla versione 8 con la
> migrazione dalla 7; in rete `ItemArrange` (18), `NetPlacedItem` e `InventoryUpdate.PutAt`, `protocolVersion` 22.
>
> **Versione 1.50** (16/12/2026, card SNZ-195): «Nuova partita» in due passi (§7.3 «Nuova partita»): il salvataggio (`NewGameScreen`, nome
> proposto da `NewGame.ProposedName`) e poi la schermata del personaggio a tutto schermo, con le schede di `CreationTabs` (`Core/Data/Registries`),
> i riquadri di razze, classi e job (`ChoiceCard`, a misura fissa), le anteprime dei pezzi (`PieceCard`, `AppearanceSlots.Preview`) e i campioni
> delle tinte (`ColorSwatch`). Le azioni `menu_tab_previous` e `menu_tab_next`
> (LB e RB, Q ed E). Le razze hanno la descrizione (`race.<id>.desc`). Nessun messaggio nuovo: `protocolVersion` invariato.
>
> **Versione 1.51** (16/12/2026, card SNZ-203, rete): il KO prima della morte e i compagni che rianimano (§6.1 «Il KO»): `Knockouts` e
> `KnockoutSystem` in `Core/Rules/Combat` e `Core/Sim`, `Health.IsDown`, gli eventi `PlayerDowned` e `PlayerRescued`, `knockout` in
> `parametri.json` (§8.1). In rete `HealthUpdate.Down` e `HealthUpdate.RescuedBy`, e la richiesta `RescueRequest` (RPC `HoldRescue`): `protocolVersion` 23
> (`RescueRequest` è il 19). Le clip di SNZ-205 in `CharacterMotion` (`ko_fall`, `ko_idle`, `ko_crawl` al suo passo, `ko_rise`, `revive`). Nel gioco
> `MatchKnockouts`, il segno `KnockoutBanner` e l'invito da tenere premuto (`InteractionSpot.Held`). Prove: `KnockoutCheck` in `test-game` e il KO
> nella partita della morte di `test-combattimento`.
>
> **Versione 1.52** (16/12/2026, card SNZ-210): il KO non muore subito, e il segno è un anello (§6.1 «Il KO»). Causa: i colpi già partiti
> (sul client l'ospite li decide con un ritardo, `BlowDelaySeconds`) o di un altro goblin arrivavano a KO fatto, e «un colpo da KO uccide». Ora di base
> `knockout.enemies` è `ignore`: i colpi dei nemici su chi è KO non fanno niente (`Combatant.SparedWhenDown`, che `Knockouts.Allow` tiene aggiornato);
> con `engaged` o `always` uccidono come prima. Al posto della scritta, `KnockoutRings` (era `KnockoutBanner`) e `KnockoutPainter`: un anello piccolo
> del tema «Forgia» (tipo `KnockoutPainter`, `prova/genera_tema_forgia.py`) che si svuota col tempo del KO, con la croce; mentre un compagno rianima si
> riempie e l'icona è un cuore (`KnockoutGauge` in `Core/Rules/Combat`). Sta nell'HUD di chi è a terra, con una riga piccola, e sopra chi è a terra,
> per tutti. Nessun messaggio nuovo: `protocolVersion` 23.
>
> **Versione 1.53** (16/12/2026, card SNZ-43): svuotare un corpo (§6.1 «Svuotare un corpo»): `Core/Rules/Death/CorpseLoot` (una pila o tutto, nei
> limiti della griglia, ognuna nel primo posto libero dove entra, da `inventory.pickUpDistance`, il proprio corpo solo se il suo luogo è aperto) e `Corpses.Loot` (un corpo vuoto sparisce);
> nella schermata dell'inventario i corpi a portata, che E (`interact`) apre accanto a un corpo, ed E su una pila a terra la raccoglie, con un
> invito che sceglie insieme a quelli dei luoghi (§7.3, `ItemsInReach`). In rete decide l'ospite: il messaggio `CorpseTake` (tipo 17) e la RPC `LootCorpse`, ciò che
> il corpo porta nel testo della sua entità; `protocolVersion` 24, sopra il 23 del KO. Con SNZ-203 l'invito di E sceglie insieme a quello
> di «Rianima», ogni posto alla portata del suo invito, e da KO non si fruga né si raccoglie. Il salvataggio resta alla versione 8.
>
> **Versione 1.54** (17/12/2026, card SNZ-213, rete): la console dei comandi di prova (§6.1 «La console di prova»): `Core/Common/Commands`,
> `World/DebugCommands`, `UI/DebugConsole`; in rete `DebugCommandRequest` (22), `DebugCommandOutcome` (23) e `JoinRequest.DebugCommands`,
> `protocolVersion` 26. La prova `test-console` (§9.6).
>
> **Versione 1.55** (17/12/2026, card SNZ-26): si costruisce sui lotti del campo base, pagando (§6.1 «Costruire sui lotti», §7.5, §8.2).
> `strutture.json` porta per ogni struttura `job`, `cost` (pile di oggetti: le monete sono l'oggetto `coin`) e `visual` (il nome di un
> `.livello` di `edifici/`); le regole in `Core/Rules/Building`, l'edificio sul lotto in `Levels/Plots.Placement` e `LevelLibrary.PlanOf(nome,
> costruiti)`; il marcatore `lotto` ha la sua rotazione. Salvataggio alla versione 9 (`baseCamp`), `protocolVersion` 27 coi messaggi
> `BuildRequest` (24) e `BaseCampUpdate` (25). La prova `test-costruire` (§9.6).
>
> **Versione 1.56** (17/12/2026, card SNZ-216 e SNZ-28): la schermata di lavorazione unica col deposito delle strutture (§6.1 «Il deposito
> delle strutture»): `strutture.json` porta `store`, il prodotto va nel deposito; `protocolVersion` 28 coi messaggi `StoreTake` (26) e
> `StoreContents` (27); salvataggio alla versione 11, col deposito di una struttura costruita nel suo lotto (§8.2). Il Laboratorio è soli
> dati, e una pozione può avere `effects` (§6.1 «La pozione»).
>
> **Versione 1.57** (17/12/2026, card SNZ-223): i nemici combattono con le tattiche dello stadio (§7.5 «I nemici», «Come combatte»): `tactics` in
> `specie.json` (`EnemyTactics`), il riflesso della schivata (`Core/Rules/Ai/DodgeReflex`, `Combatant.Evade`, che `Damage` interroga prima del
> colpo) e il combattimento del cervello `chaser` (girare attorno, il fianco e la schiena, tenersi lontano ferito o in svantaggio, non ammassarsi).
> In rete decide l'ospite: la schivata viaggia come quella del dash (`HealthUpdate.Dodged`) e lo spostamento con la posizione del nemico. Nessun
> messaggio nuovo, `protocolVersion` invariato.
>
> **Versione 1.58** (17/12/2026, card SNZ-214): il nemico ucciso non sparge il bottino a terra, lascia il suo corpo (§7.5 «I nemici», «La morte»;
> §6.1 «Svuotare un corpo»): il bottino tirato alla morte (`LootTable.Roll`, poi `LootTable.Piles`) entra in un corpo della partita (`Corpses.Fall`,
> `CampaignCorpse.Enemy`) che si salva, nasce per tutti come l'entità `corpse` con la specie e lo stadio nel testo e si vede, nella posa della fine
> di `death`, quando il nemico sparisce; E lo fruga come quello di un compagno, con l'invito «Fruga ‹specie›» (`interaction.enemy_corpse`).
> Svuotato sparisce sfumando (`enemies.fadeSeconds`); senza bottino non c'è corpo e il nemico sparisce dopo `enemies.corpseSeconds`; non frugato,
> nella regione dura `enemies.corpseDays`, nel dungeon fino al reset. Il salvataggio passa alla versione 12 (§8.2), `protocolVersion` a 30 (il
> testo dell'entità `corpse`, sopra il 29 di SNZ-220). Le zone di bottino dei piani restano pile a terra.
>
> **Versione 1.59** (17/12/2026, card SNZ-234, rete): l'icona dell'attenzione dei nemici arriva anche ai client (§7.5 «I nemici», «L'icona
> dell'attenzione»; §6.3). Il byte di `Awareness.Pack` viaggia con lo stato replicato del nemico, `NetMark` di `ReplicatedBody`, solo quando
> cambia; `protocolVersion` a 31.
>
> **Versione 1.60** (17/12/2026, card SNZ-253): le schede della lavorazione (§6.1 «Le schede e i riquadri»): `categories` in `strutture.json`,
> `category` obbligatoria in `ricette.json`, testi `recipe_category.<id>.name`; riquadri delle ricette e posti delle icone della stessa misura,
> col tipo `CraftingScreen` nel tema «Forgia».

> **Versione 1.61** (17/12/2026, card SNZ-269): gli avvisi piccoli (§7.3, il tema «Forgia»): `UI/ToastStack` (scena `toast_stack.tscn` in `TestPlay`, tipo `ToastPanel` del tema), riusabile per ogni messaggio breve; la pila e il riassunto («e altri 5 oggetti») sono la regola `Core/Rules/Toasts` (area nuova di §11.4, senza dipendenze), i numeri `toasts.*` in `parametri.json`. Per ora li usa solo il deposito nella grande cassa, al posto del `LevelNotice`.
>
> **Versione 1.62** (18/12/2026, card SNZ-298, rete): gli stati sul combattente (docs/ABILITA_CLASSE.md §1.3, D5 per il boss; §6.1 «Gli stati»):
> `Core/Rules/Combat/CombatStatuses` su ogni `Combatant` (provocato, in fiamme, congelato, temprato, rallentato, il gelo del boss, protetto), uno per
> tipo, che si rinnovano; `rank` e `statusResist` nello stadio di `specie.json`, il gruppo `status` in `parametri.json`. La bruciatura colpisce con
> `Damage.Scorch` (`CombatantDamaged.Burn`, il numero `DamageBurnLabel`), il colpo preso da chi protegge si dice con `Damage.Covered`
> (`GuardOutcome.Covered`, la parola «Protetto», `DamageCoveredLabel`). Il nemico congelato sta fermo e non attacca, rallentato va e attacca più piano.
> In rete `StatusUpdate` (32, RPC `ShowStatus`) a ogni cambio e a chi entra, e `HealthUpdate.Burn`: `protocolVersion` 38.
>
> **Versione 1.63** (18/12/2026, card SNZ-301, rete): le frecce di fuoco e di ghiaccio dell'arciere (§7.6 «I proiettili», «Le frecce da incoccare»):
> `nocks` in `abilita.json` e `Core/Rules/Combat/ArrowNock`, gli effetti `burn` e `freeze`, `standIn` in `proiettili.json`. Protocollo invariato (38).
>
> **Versione 1.64** (18/12/2026, card SNZ-302, interfaccia): l'HUD delle abilità e degli stati (accanto a «L'icona dell'attenzione», «Le icone degli stati»):
> `Core/Rules/Combat/AbilityDial`, `StatusDial` e `Drain` dicono come si vedono; `UI/CombatHud.Abilities` e `UI/StatusPainter` le mostrano. Protocollo invariato.

> **Versione 1.62** (18/12/2026, card SNZ-290, SD-0 del server dedicato): la persona approva `docs/proposte/SERVER_DEDICATO.md` con le
> risposte del 18/12 (server Linux con IPv4 fisso; mondo fermo senza giocatori; sul server una partita nuova; si entra sempre col relay,
> nessuna porta aperta sul server). **A-46 sostituisce A-03**: l'ospite autorevole è un giocatore **oppure il gioco in modalità server**,
> senza finestra e senza personaggio, che apre la sua partita sul relay come **partita fissa**. Ritocchi in §2, §6.1, §6.2, §6.4, §6.5,
> §6.6, §7.1, §8.2. La modalità server, il pacchetto e la forma del relay (SD-11) restano specificati nella proposta (§2-§6.4, §8).
>
> **Versione 1.65** (18/12/2026, card SNZ-339, AG-0): la persona approva `docs/proposte/AGGIORNAMENTI_GIOCO.md` revisione 3
> (strada T). Nuova **§12 Aggiornamenti del gioco**: le release del repository privato con un token per amico, la firma
> ECDSA P-256 in DER (K-1), il manifesto e l'ordine dei controlli, le chiamate a GitHub, la sostituzione su Windows, i rischi
> accettati (verifica in due passi spenta). Decisione **A-47**; `JoinReply` porta `serverGameVersion` (§6.5, §12.2); modulo
> `Core/Update` in §11.4. In REQUISITI: D-94, RF-126. La proposta resta come allegato.

## 0. Requisiti che guidano l'architettura

1. **Lavoro agentico**: chi sviluppa sono agenti che leggono e scrivono file di testo. Servono formati
   di scene, risorse e progetto leggibili e modificabili da testo, una CLI per build e test **senza
   finestre** (regola «Niente finestre visibili»), test automatici e un compilatore che dia un
   riscontro immediato.
2. **Cooperativa online 1-4 con un giocatore che ospita** (D-24, RF-02), i giocatori in **luoghi
   diversi nello stesso momento** (D-40), la **copia della partita a tutti i presenti** a ogni
   salvataggio (D-34), niente migrazione dell'ospite a caldo (RF-06: se l'ospite cade, si torna al menu).
3. **3D in terza persona, voxel come stile** (D-01, D-29, D-53): modelli e ambienti si vedono da vicino e da
   ogni lato, gli interni hanno un soffitto, all'aperto si vede l'orizzonte. Il mondo non si modifica a blocchi, quindi
   **non serve un motore voxel** a chunk; bastano modelli a blocchi, pezzi d'ambiente a griglia e
   poche interazioni mirate (nodi, distruttibili, lotti). Grafica segnaposto (D-33), sostituibile (RNF-03).
4. **PC Windows, tastiera/mouse e controller con cambio a caldo** (D-26, RNF-02, T-004), **IT+EN**
   (RNF-01), **parametri fuori dal codice** (RNF-05).
5. **Costi e licenza**: gioco privato fra amici, forse pubblicato dopo: niente costi ricorrenti nella
   MVP, nessun vincolo di licenza che pesi su una pubblicazione futura.

## 1. Il motore: Godot 4, edizione .NET, con C# (A-01, A-02)

- **Licenza e costi**: MIT, gratuito, nessuna royalty, nessun account da attivare.
- **Testo**: scene (`.tscn`), risorse (`.tres`) e progetto (`project.godot`, `export_presets.cfg`)
  sono testo; i riferimenti fra file sono percorsi `res://` (più gli `uid://` delle versioni recenti,
  anch'essi testo).
- **Senza finestre**: il motore gira con `--headless` (niente finestra, niente audio); test,
  importazione e build si lanciano da riga di comando (§9.6).
- **C# e libreria pura**: le regole di gioco stanno in `Sanzen.Core`, senza riferimenti a Godot, e si
  verificano con `dotnet test` in secondi, rosso prima e verde dopo; il compilatore ferma gli errori
  d'API che con GDScript si vedrebbero solo eseguendo.
- **Rete**: `MultiplayerAPI` integrata (RPC, `MultiplayerSpawner`, `MultiplayerSynchronizer` con
  visibilità per peer) su ENet (UDP), classe `UPNP` integrata; il trasporto è sostituibile sotto
  `MultiplayerPeer` (§6.2).
- **Modelli**: scene generate da un importatore nostro a partire dai modelli Blockbench `.bbmodel`, che
  sono testo (§7.4). Il modulo `godot_voxel` (terreno a chunk) non serve (D-29).
- **Attenzioni note**: esempi e componenti aggiuntivi spesso in GDScript (si possono usare, il codice
  nostro è C#); i modelli a volte confondono le API di Godot 3 e 4 (lo frenano compilatore e
  convenzioni, §9); niente predizione di rete pronta (per una cooperativa PvE non serve, §6.1).

## 2. Modello di rete

- **Ospite autorevole** (A-46, dalla 1.62; prima A-03): chi simula la partita è **un giocatore che
  ospita** (listen server: gioca e insieme simula) **oppure il gioco in modalità server** (il server
  dedicato: lo stesso gioco avviato con `--headless -- --server`, senza finestra e senza personaggio, su
  una macchina Linux sempre accesa; `docs/proposte/SERVER_DEDICATO.md` §2). Gli altri sono client, e le
  regole d'autorità (§6.1) sono le stesse nei due casi. Niente lockstep deterministico.
- **Il server dedicato passa sempre dal relay** (A-46): non apre nessuna porta in ingresso; apre la sua
  partita su `sanzen-relay` come l'ospite di oggi, ma come **partita fissa**, con una chiave del server e
  un codice d'invito che non cambia fra un riavvio e l'altro (§6.2). Il tempo scorre solo con almeno un
  giocatore collegato (§6.4).
- **Niente migrazione dell'ospite a caldo**: se l'ospite cade, o il server si ferma, gli altri tornano al
  menu (RF-06, §6.6); il cambio di ospite avviene fra due sessioni grazie alla copia condivisa (D-34, §6.5).
- **Trovarsi oltre il NAT** (A-07, A-27, dalla 1.3): fra case diverse il collegamento passa per il
  **relay** `sanzen-relay` sul server di BroTeam: un servizio che inoltra i datagrammi ENet fra
  l'ospite e i client **senza leggerli**, così nessuna porta si apre sui router di casa e funziona con
  ogni NAT (anche CGNAT e router senza UPnP). Chi ospita apre la partita sul relay con la **chiave del
  gruppo**; il **codice d'invito formato 2** porta l'indirizzo del relay e il segreto della partita, e
  chi entra non configura nulla (§6.2). In **rete locale** si gioca diretto; dove **UPnP** riesce,
  il diretto resta possibile col codice di formato 1. L'ospite resta autorevole: il relay non simula
  niente e non è un server di gioco (A-46). Tailscale e ZeroTier **non** sono più il ripiego
  consigliato; l'`ip:porta` scritto a mano resta accettato. Il punch-through (solo punto d'incontro,
  RELAY.md §4) non si fa ora. Steam resta il passo naturale per una pubblicazione futura, come altro
  trasporto (§6.2, Appendice A).

## 3. Che cosa resta da confermare

- In **T-001** (confermati): versione di Godot e dell'SDK .NET (§5); importazione headless con
  `--import` (`strumenti/import`); esportazione Windows da riga di comando con `--export-release`
  (`strumenti/build`).
- Nella **prova tecnica sulla rete** (§6.7): repliche filtrate per luogo (§6.4) [da verificare],
  UPnP e codice d'invito, latenza in locale.
- Nella **prova tecnica del relay** R-1 (SNZ-66, dalla 1.3): le tre ipotesi su ENet di §6.2 [da
  verificare in R-1], la banda e l'andata-ritorno attraverso il relay. Le informazioni sul server
  (RELAY.md §8, S1-S12) le dà la persona prima del rilascio (R-6); fino ad allora valgono le ipotesi di
  default di RELAY.md §8, da confermare.

Le installazioni e la variabile `SANZEN_GODOT` sono gesti della persona (§5): nessuna card li dà per
fatti finché la persona non lo dice. Il repository git invece esiste (§4).

## 4. Le regole del repository

Le legge ogni agente all'inizio di ogni card.

1. **Solo formati di testo** sotto `gioco/` e `core/`: `.tscn`, `.tres`, `.cs`, `.json`, `.csv`,
   `.bbmodel`, `.livello`, `.cfg`, `.import`, `.md`. **Vietati** `.scn`, `.res` e ogni risorsa binaria
   salvata dall'editor. Le uniche eccezioni binarie ammesse sono audio e font, in `gioco/asset/audio/` e
   `gioco/asset/font/`, e le **texture PNG dei modelli**, in `gioco/asset/modelli/`, accanto al
   `.bbmodel` che le cita per nome (dalla 1.4): al più **256 × 256 px** e **32 KB** per file, colori pieni
   della tavolozza comune, nessun PNG non citato (§7.4); e le **icone degli oggetti**, in `gioco/asset/icone/`
   (SNZ-199), che non si disegnano a mano: le scrive `strumenti/icone` dai modelli (§7.4, «Le icone degli oggetti»). Il `.bbmodel` non porta texture incorporate
   (`source`) né percorsi assoluti (`path`). Lo controlla `strumenti/verifica_modelli` (T-063). I modelli campione
   dei test di livello 2 stanno in `gioco/test/modelli/` (dalla T-065), con le stesse regole e gli stessi limiti.
2. **Niente finestre**: il motore si lancia sempre con `--headless`; i test e le build solo dagli
   script di `strumenti/` (§9.6). Le prove che richiedono di vedere il gioco le fa la persona, con la
   lista di collaudo della card.
3. **Le regole di gioco stanno in `core/Sanzen.Core`**, che non fa riferimento a Godot; `gioco/src`
   le usa e le mostra. Una regola scritta in un nodo Godot è un difetto da review.
4. **I numeri stanno in `gioco/dati/parametri.json`** (RNF-05), i testi in `gioco/testi/testi.csv`
   (RNF-01): né numeri di bilanciamento né testi a schermo nel codice.
5. `gioco/.godot/`, `bin/`, `obj/`, `build/` non si versionano (`.gitignore`).
6. La versione di Godot e quella dell'SDK .NET sono fissate in `docs/ARCHITETTURA.md` §5 e in
   `global.json`; cambiarle è una decisione a registro.

7. **Git**: `E:\Documents\Sanzen` è un repository git con i rami `main` e `develop`. Ogni lavoro
   sta in un worktree proprio (in `E:\Documents\Sanzen-wt\<ramo>`), su un ramo nato da `develop`;
   nell'albero principale non si scrive. Il ramo entra in `develop` col treno; `main` riceve solo da
   `develop`.
8. **Estendibilità**: le regole di §11 valgono come queste; in particolare il codice non decide mai
   in base all'identificatore di un contenuto (§11.1, E-1).

## 5. Ambiente di sviluppo (gesti della persona)

Da installare a cura della persona, con il permesso una tantum per T-001 (regola «Niente rete e
niente installazioni»). Installati dalla persona per T-001 (11/12/2026); un agente che non trova
questi strumenti si ferma e lo dice nel rapporto.

- **Godot 4.8 .NET** (`4.8.stable.mono.official.6b1d9928d`), con i **modelli di esportazione**
  Windows x86_64 della stessa versione. Il progetto C# usa `Godot.NET.Sdk/4.8.0` e `net10.0`.
- **SDK .NET 10** (10.0.405), fissato in `global.json` (`rollForward: latestPatch`).
- I **pacchetti NuGet** al primo `dotnet restore` (i pacchetti di Godot 4.8.0, quelli dei test
  xUnit, e il runtime .NET per Windows che l'esportazione mette nel gioco): un download, quindi
  anch'esso col permesso della persona; le versioni sono fissate nei `.csproj`.
- **Blockbench** e il suo server MCP headless, con un Node suo (dalla 1.4): servono **solo a chi fa i
  modelli**, mai a importare, provare o costruire il gioco. Il server è registrato fuori dal repository, a
  una versione fissata, con la radice sui worktree; niente plugin MCP nell'editor desktop e niente
  `risky_eval`. I suoi collegamenti `web_app` non si usano. Un render di prova va nello scratchpad o in
  `mockups/proposte/`, mai in `gioco/`.

Il percorso dell'eseguibile di Godot lo legge `strumenti/` dalla variabile `SANZEN_GODOT`, che la
persona imposta: nessun percorso di macchina nel repository.

## 6. Rete

### 6.1 Ruoli e autorità (A-46, A-04)

| Cosa | Chi decide |
|---|---|
| Movimento e orientamento del **proprio** personaggio | Il **client** (lo simula e invia posizione e direzione a 30 Hz); l'ospite controlla la plausibilità (velocità massima del parametro, salite, cadute e corsa: «In verticale» e «Di corsa», qui sotto) e in caso contrario lo riporta all'ultima posizione buona |
| Intenzioni del giocatore (attacca, usa abilità, raccogli, interagisci, compra, costruisci, dormi) | Il client **chiede**, l'ospite **decide** e applica |
| Camera, spalla e mirino | Il **client**, e non viaggiano. Viaggia solo la **direzione della mira**, dentro la richiesta di un'abilità (§7.6) |
| Nemici, danni, morti, bottino, oggetti a terra, nodi, distruttibili, baule, lotti, monete, reputazione, tempo di gioco, dungeon | **Ospite** |
| Salvataggio | **Ospite**, poi copia ai presenti (§6.5) |

Fra amici non serve un anticheat: la fiducia sul movimento rende il proprio personaggio reattivo senza
predizione e correzione. Ogni conflitto (due raccolgono lo stesso oggetto, T-010) lo risolve l'ospite
nell'ordine d'arrivo: vince la prima richiesta, la seconda riceve un rifiuto silenzioso.

**L'abilità chiesta da un client** (SNZ-92, già T-068; `protocolVersion` 6). La
richiesta è una RPC affidabile con l'ID dell'abilità, un numero progressivo e la direzione della mira
(imbardata e inclinazione, in radianti, numeri finiti). L'ospite controlla che l'abilità sia di quella classe e
sbloccata (SNZ-348), la ricarica e che il personaggio sia vivo; parte dall'**ultima posizione buona** della pedina, non
da una posizione scritta nella richiesta; trova i bersagli, applica gli effetti e lo dice a tutti. Il client mostra
subito il gesto e la ricarica, e aspetta l'ospite per vita e morti; un rifiuto gli rimette la
ricarica com'era. Il client vede i nemici in ritardo: per chi non è l'ospite la portata **della mischia** è
allungata di `combat.remoteReachTolerance` metri. Nessun'altra compensazione del ritardo.

Com'è fatto (`gioco/src/Net/MatchCombat`, uno per PC; le RPC sono di `MatchSync`, affidabili, col corpo in JSON):

- **Un codice solo**: chi decide (da soli questo PC, in rete l'ospite) usa `AbilityCaster.Cast` per il suo personaggio
  e per la pedina di ogni client; sull'ospite la pedina ha il combattente di Sanzen.Core, la `Hurtbox` e l'`AbilityCaster`.
- **Andata**: `AbilityRequest` (9: numero progressivo da 1 a ogni ingresso, abilità, imbardata, inclinazione e, dalla SNZ-20 con
  `protocolVersion` 19, la carica del tiro: l'ospite la tiene fra 0 e 1 e sotto il tempo dal tiro di prima, `ShotCharge.Bound`, e fuori da un proiettile non conta) e la RPC
  `DrinkPotion`, senza corpo. Appena prima della richiesta parte la posizione di adesso, se l'ospite non l'ha ancora:
  così mira e posizione sono dello stesso passo, e un nemico addosso visto di lato (fino a 90°) si colpisce come da
  soli, senza scrivere la posizione nella richiesta.
- **Ritorno**: `AbilityRefusal` (10: il numero e il motivo, per il registro; 0 se non si legge), solo a chi ha chiesto;
  `HealthUpdate` (11: la vita di un combattente, la sua massima (SNZ-94, `protocolVersion` 7) e chi l'ha colpito se è un
  colpo, e dalla SNZ-190 che cosa ha fatto lo scudo, `Guard`), a tutti a ogni cambio e tutte a chi entra; `ProgressUpdate` (12: la crescita, dalla SNZ-348 senza livello né esperienza), a ognuno i suoi; `AbilityUsed` (13: chi ha usato che cosa, e dalla SNZ-20
  la mira e la carica con cui l'ospite l'ha decisa), agli altri client, solo per mostrare il gesto e il proiettile (§7.6 «I proiettili»).
- **Gli stati** (SNZ-298, `protocolVersion` 38): li decide l'ospite (`CombatStatuses`, sul combattente). `StatusUpdate` (32, ospite → client, RPC
  `ShowStatus`) dice i secondi che restano a ognuno, le cariche del gelo e chi protegge, a tutti quando uno è messo, rinnovato, finito o tolto
  (`CombatStatuses.Version`), e quelli in corso a chi entra; il client li mette sul combattente (i nemici, il suo personaggio) o a parte per i
  compagni (`MatchCombat.StatusesOf`) e li lascia scendere da sé, senza danno. I colpi della bruciatura arrivano con `HealthUpdate.Burn`; il colpo
  preso da chi protegge con `HealthUpdate.Guard` a `Covered`.
- **Le espressioni** (SNZ-147, `protocolVersion` 15): `FaceRequest` (15, client → ospite, RPC `AskFace`: espressione, per quanto, sguardo, per
  quanto parla) vale solo per il personaggio di chi chiede; l'ospite guarda ID, durata (al più `face.maxSeconds`) e sguardo, e non ne accetta una prima di
  `face.requestSeconds` dalla precedente (`FaceRequests`); `FaceShown` (16, ospite → client, RPC `ShowFace`) dice di chi è: il peer, o il numero dell'entità per
  un NPC o un nemico (`MatchFaces.ShowEntity`). A chi entra arrivano quelle in corso. **Dolore e morte non viaggiano**: ogni PC li ricava da `HealthUpdate`.
- **La ricarica** la tiene l'ospite. Una richiesta può anticiparla di 250 ms (`NetTiming.CooldownMarginMsec`), perché la
  rete porta un messaggio più in fretta del precedente; l'anticipo si aggiunge alla ricarica dopo, quindi non si
  colpisce più spesso.
- **La stamina** (SNZ-246) la tiene l'ospite, e il client la spende da sé al `Begin`, un ritardo di rete prima: lo stesso margine vale per lei
  (`StaminaPool.Attack`). Finita ma piena entro il margine conta come tornata; e l'attacco subito dopo quello che l'ha finita per meno di quanta ne
  torna nel margine ha la ricarica di sempre, perché il client, che la conta a passi diversi, può averla vista ancora non finita. Un rifiuto
  dell'ospite restituisce al client, con la ricarica, anche la stamina che quell'attacco aveva speso (`MatchCombat.Receive(AbilityRefusal)`).
- **Da morti** (vita 0) l'ospite non accetta niente: né colpi né pozioni, e nemmeno posizione, direzione, raccolta,
  lascio e dono. Chi si sposta torna dov'è caduto (`MoveAuthority`, `canMove`); la direzione non conta; le richieste sugli
  oggetti hanno una risposta senza parole. Ricevere un oggetto si può ancora, e ciò che si riceve da morti resta dopo la rinascita (SNZ-42).
- **La morte** (SNZ-42) la decide l'ospite: a `PlayerKilled` toglie al personaggio inventario, arma e armatura e li mette in un corpo nuovo
  della partita (`Corpses.Die`), che salva, e fa nascere per tutti l'entità ferma `corpse` dov'è caduto (dettaglio: corpo, personaggio,
  classe e aspetto). Il client si vuota da sé quando l'ospite gli dice vita 0, e finché aspetta l'ospite non tiene i suoi rapporti. Dopo
  `death.respawnSeconds` (`Deaths`, `DeathSystem`, `RespawnDue`) l'ospite gli rende la vita piena e lo porta accanto a un letto del campo
  base: per un client è una nuova epoca del corpo (`MoveAuthority.Respawn`) detta con `CorrectOwnState`, così le posizioni partite dal
  corpo non valgono più. Chi esce da morto si salva già al letto, e rientra rinato. A ogni giorno nuovo l'ospite toglie i corpi fuori
  dal dungeon più vecchi di `death.corpseDays` (`Corpses.Expire`); quelli del dungeon restano fino al reset (T-041).
- **Svuotare un corpo** (SNZ-43) lo decide l'ospite. Il testo dell'entità `corpse` porta anche il nome del morto e ciò che il corpo porta,
  e ogni client mostra nella schermata dell'inventario i corpi a portata (`inventory.pickUpDistance`), nel pannello di sinistra sotto ciò
  che sta a terra (SNZ-81), con una voce per pila e «Prendi tutto»; accanto a un corpo, `interact` apre la schermata su di lui (§7.3). La richiesta (`CorpseTake`, con la RPC `LootCorpse`) dice il numero dell'entità e la pila come la si vede (posto, oggetto,
  quantità), o tutto. L'ospite trova il corpo dell'entità (`MatchDeaths.Find`) e decide con `CorpseLoot`: da morti o da KO nessuna risposta a
  parole; lontano `pickup_too_far`; una pila che il corpo non porta più così `corpse_changed`; il proprio corpo in un luogo chiuso
  `corpse_unreachable` (il blocco del morto, SNZ-44: oggi nessun luogo è chiuso, il gancio è `MatchDeaths.Places.IsBarred`); ciò che non
  entra resta al corpo. Poi toglie dal corpo (`Corpses.Loot`, senza salvare), mette nell'inventario che tiene del membro e salva una volta
  sola; il client riceve un `InventoryUpdate` per pila, la risposta sull'ultimo. Il corpo cambiato rinasce per tutti con un numero nuovo
  (girato com'era), così una richiesta partita prima trova il corpo che non c'è più; vuoto, sparisce. Ciò che si prende è di chi lo prende.
  Dalla SNZ-214 lo stesso vale per il corpo di un nemico (§7.5 «I nemici»): uguale per tutti, e di due che prendono la stessa pila insieme la
  prende chi arriva prima all'ospite, l'altro ha `corpse_changed`. Svuotato, rinasce vuoto per `enemies.fadeSeconds`, il tempo di sfumare, e poi sparisce.
- **Il KO** (SNZ-203) lo decide l'ospite: a vita zero, con un compagno in piedi nella partita (`Combatant.CanGoDown`, che `Knockouts.Allow`
  rifà a ogni passo), il personaggio non muore ma va KO (`PlayerDowned`) per `knockout.seconds`: striscia, e non colpisce, non para, non scatta
  e non beve. Un compagno a `knockout.rescueReach` che tiene premuto il tasto d'interazione per `knockout.rescueSeconds` lo rialza con
  `knockout.rescueHealthShare` della vita (`PlayerRescued`); il client lo chiede con `RescueRequest`, e l'ospite conta il tempo e rifiuta chi
  rianima se stesso, chi è KO o morto e chi è lontano. Staccarsi, allontanarsi o venire colpiti interrompe. Un colpo da KO, il tempo che
  finisce o nessuno più in piedi danno `PlayerKilled`, e la morte va come sopra. Tutti lo sanno dalla vita (`HealthUpdate.Down`, i secondi che
  restano). Da soli non c'è KO. I nemici lasciano chi è KO secondo `knockout.enemies` (di base `ignore`: non lo cercano e i loro colpi, anche già partiti, non fanno niente; con
  `engaged` lo finisce chi lo inseguiva, con `always` chiunque; SNZ-210). Il segno è un anello che si svuota col tempo e si riempie rianimando (`KnockoutRings`). Chi esce da KO non è più KO. Da KO le armi si ripongono; si cade, si sta e si striscia con le clip del KO (SNZ-205), a
  `knockout.crawlShare` del passo, cioè al passo di `ko_crawl`, e rialzati ci si alza con `ko_rise`. Chi rianima va da sé a inginocchiarsi
  di fronte al busto del compagno (`PlayerController.KneelAt`) con `revive`, e tutti lo vedono: l'ospite dice chi rianima in
  `HealthUpdate.RescuedBy`.
- **Il registro** dell'ospite ha al più una riga di rifiuto al secondo per client, col conteggio delle altre (`RefusalLog`).
- **Sul client** i combattenti mostrano la vita detta dall'ospite: nessuno la perde, muore o dà esperienza da sé.
- **Gli altri giocatori**: il loro gesto e la loro morte li sa la loro pedina, `PlayerAvatar`, sull'ospite e su ogni client, che li
  passa al suo `CharacterAnimator` (§7.4): il gesto da `AbilityUsed`, la morte dalla vita, l'arma indossata da
  `PresentCharacters`, che l'ospite rimanda quando uno la prende o la posa. A chi colpisce il gesto parte subito e non
  torna; chi entra dopo trova già a terra chi è morto, senza vederlo cadere.
- **I nemici sono entità** dell'ospite (`MatchSync.SpawnEntity`), con l'identità del combattente nel testo della nascita.
  Oggi c'è il nemico di prova (`TestDummy`).

**In verticale** (SNZ-110). `MoveAuthority` riceve le misure del movimento (`MoveLimits`) e, a ogni stato, com'è il terreno lì
(`Footing`, lo legge `GroundProbe` sulla scena dell'ospite). Accetta chi sale quanto cammina, cioè al più della pendenza
massima, e chi scende non più in fretta della caduta. Rifiuta chi sale da fermo, chi passa da una parte all'altra di un solaio e chi,
senza niente sotto i piedi per più di un decimo di secondo, non cade almeno a metà della gravità. Il tempo della caduta è quello
del client, più il ritardo che il suo orologio prende su quello dell'ospite, oltre `ClockMarginMsec` (0,25 s), se non lo
recupera entro altrettanto: con un orologio lento si resta per aria circa mezzo secondo, mentre chi esce da un buco di rete, coi
messaggi a raffica, non è toccato. A terra vuol dire dove il corpo si regge davvero, anche col centro fino a 0,28 m oltre un
bordo: la sonda è larga quasi quanto lui. Chi è rifiutato mentre è per aria torna all'ultimo punto a terra. Un morto non si
sposta, ma se è per aria cade. La velocità e la pendenza vengono dai
parametri: la regola non contiene la velocità né l'altezza del corpo, la sonda le legge da lì.
I messaggi non cambiano, quindi nemmeno `protocolVersion`. L'ospite guarda il **suo** terreno: il giorno in cui due giocatori
saranno in luoghi diversi, deve averli tutti e due.

**Il vuoto** (SNZ-114). Chi cade più in basso di `death.voidDepth` metri sotto il fondo del luogo (`Voids.IsLost`: la quota 0 è il pavimento
del luogo, la soglia è dei parametri, 30 m) non ha più un pavimento dove atterrare, e torna accanto al **suo letto del campo base**, lo stesso punto
della rinascita (`BedSpots`, `Main.BedOf`), fermo e con tutto ciò che aveva: inventario, vita ed esperienza non cambiano (a differenza della
morte, §6.1 «La morte», che lascia il corpo). Decide l'ospite, a ogni passo di fisica (`MatchFalls.Step`): il personaggio di questo PC lo sposta la
scena (`PlayerController.PutBack`, il luogo e la partita si salvano); quello di un client lo riporta `MatchSync.Respawn`, la stessa strada
della rinascita: l'arbitro del movimento (`MoveAuthority.Respawn`) lo mette lì con un'epoca nuova, così gli stati partiti da giù non valgono
più, e il client lo sa con `CorrectOwnState`. L'ospite non respinge il ritorno, e gli altri vedono la pedina arrivare dal letto. Chi aspetta di
rinascere non c'entra. Nessun messaggio nuovo, quindi nemmeno `protocolVersion`. **Una partita salvata** in un punto senza pavimento non si
riapre lì: `LevelFloors.HasUnder` guarda i pavimenti del luogo (`LevelPlan.Boxes`, quelli di oggi, non quelli di quando si è salvato) e un
punto che non ne ha non è un posto valido (`MemberCharacters.StartFrom`): si ricomincia dal punto sicuro del campo base (D-42), per chi gioca da
solo, per l'ospite e per chi si collega. Se il punto ha un pavimento ma è per aria, si cade fin lì. **Una pila a terra** senza niente sotto
(`GroundProbe.HasFloorUnder`) non si perde: l'ospite guarda ogni secondo, e se per due volte di fila sotto non c'è un pavimento la pila, la
stessa, rinasce nel campo base. Il vuoto delle stanze platform, che costa vita e riporta all'ultimo punto fermo, è un'altra card (DG-07).

**Di corsa** (SNZ-111). Il client non dice se corre: i messaggi e `protocolVersion` (7) non cambiano, e gli altri vedono la corsa
dalla velocità della pedina. La velocità massima è `player.runSpeed`, col margine di sempre (25 %); vale invece
`player.moveSpeed` andando all'indietro, cioè a più di `runMaxDegrees` + 20° da dove il corpo guardava prima **e** da dove
guarda adesso, e per `strikeSeconds` da ogni colpo accettato (`MoveAuthority.Strike`, lo chiama `MatchCombat`). Il limite è di ogni pedina (`MoveLimits`), quindi può
essere diverso da un giocatore all'altro. Un rifiuto non dà credito e non toglie quello che c'era: un errore breve non diventa una raffica.
Nemmeno ridà il margine dell'orologio già usato (SNZ-123): chi si faceva respingere apposta per riaverlo faceva centinaia di metri in 10 s.

**Da accovacciati** (SNZ-112, `protocolVersion` 9). Chi è accovacciato lo dice: `BodyState.IsLow` viaggia con posizione e
direzione, dal client all'ospite e dall'ospite a tutti (il sesto valore di `NetState`), quindi arriva anche a chi entra dopo, che lo
vede basso da subito. Ogni PC abbassa con quello la pedina, ciò che si vede e ciò che si colpisce (`PlayerAvatar.IsLow`): l'ospite
giudica i colpi su quella. Fra due stati bassi la velocità massima è `player.crouchSpeed`, più ciò che resta della corsa di chi si è appena
abbassato, che cala a `gaitAcceleration` come sul client; nel passaggio da uno stato all'altro vale la regola di chi è in piedi.
Chi dice di stare in piedi dove non ci sta (`Footing.FitsStanding`) torna indietro, com'era: lo decide `Headroom.IsClear`, la stessa
domanda che il client si fa dopo ogni passo, prima di mandare lo stato. La linea che cerca un solaio
in mezzo passa a metà del corpo, alto o basso.

**Il corpo dentro un muro** (SNZ-127). Chi si dice accovacciato, in scivolata, in salto o in dash non era mai guardato nello spazio: bastava dirlo
per attraversare un muro pieno o una lastra. Ora per ogni stato, in ogni posa, `GroundProbe` chiede (`Footing.FitsBody`) se il corpo, alto come
dice la posa, ci sta nel punto detto: la stessa sfera che sale dai piedi alla testa con cui il client si chiede `BodySpace.Fits` (raggio 0,378,
`BodySpace.Spare`), contro ciò che ferma i corpi e la camera (non i limiti dei luoghi, come `Headroom`). Se i due stati distano tanto che in
mezzo ci sta un muro che il corpo passerebbe senza toccare (più di 0,74 m), si guarda anche a metà strada, ogni 35 cm al più (12 punti), ma con
una tolleranza ben diversa: una sfera di 20 cm, dal ginocchio fin sotto la testa, perché coi messaggi persi un corpo onesto può aver girato
uno spigolo, un bordo o il soffitto che sfiora saltando, e il segmento diritto gli taglia l'angolo. Un muro o un'anta in mezzo si vedono lo stesso.
Chi non passa torna all'ultima posizione buona, com'è per ogni altra regola; chi è morto non si sposta. Nessun messaggio nuovo: `protocolVersion` resta com'è.

**Gli slanci** (SNZ-119, `protocolVersion` 10). Anche lo slancio in corso viaggia con la posizione: `BodyState.Impulse`
(`ImpulseKind`, il settimo valore di `NetState`; oggi `Slide`), quindi chi entra a metà di una scivolata la vede. L'ospite ha la
stessa forma del client (`MoveLimits.ShapeOf`): fra due stati dello stesso slancio la strada è al più quella che la forma dà in quel
tempo; respinge chi lo fa durare di più, chi ne comincia un altro prima dell'attesa (una sola per tutti i tipi), chi scivola in piedi e un
tipo che non conosce. Finito lo slancio valgono i limiti di sempre, con la frenata. Chi è riportato indietro è fermo, senza slancio.

**Scattando** (SNZ-113, `protocolVersion` 12) lo slancio è `Dash`, più veloce della corsa, e vale di più (`ImpulseShape.Interrupts`): può
interrompere una scivolata, non ne aspetta l'attesa e si fa anche durante un colpo; dopo un dash, invece, aspettano tutti. L'ospite conta anche i metri di tutto il dash da quando può essere cominciato, e il margine del 25 % lo dà solo sulla velocità della
corsa: chi mente coi dash in 10 s fa 97-100 m, chi mente correndo 100. Un giocatore onesto non è respinto fino a 300 ms e al 20 %
di messaggi persi; a metà persi ogni tanto si perde un dash intero, e si torna indietro. Gli altri lo vedono dal primo metro: fra uno stato
senza dash e uno col dash `InterpolationBuffer` mostra già il dash.

**L'attesa e il passo dopo un dash** (SNZ-113) li conta anche l'orologio dell'ospite, che un rifiuto non azzera. Dopo un rifiuto il tempo del
client riparte da dove dice lui: chi si faceva respingere apposta saltava l'attesa e schivava sempre. Ora schiva al più una volta al secondo.
La tolleranza è di 250 ms in tutto (`ClockMarginMsec`), per il ritardo che cambia, e chi la usa non la riprende. Chi è onesto e torna
indietro a metà dash riparte dal passo (`Pace.PutBack`), non dalla velocità che aveva: se no sarebbe respinto ancora, a raffica.

**Scattando in volo** (SNZ-113) l'ospite riconosce da sé che chi scatta era per aria: il messaggio non cambia. Accetta un dash per volo e
respinge il secondo, finché non si è toccato terra. La quota non supera quella dell'inizio, oltre la solita tolleranza. Restare sospesi è
giusto solo finché dura il dash: il tempo della caduta riparte dalla sua fine, e un salto di grazia dopo non c'è. Il mezzo secondo al passo
conta da quando si atterra. Chi dopo lo scatto si posa per un passo su un bordo, fra due messaggi, da lì può saltare: vale il pavimento che
l'ospite gli ha visto subito sotto (SNZ-118). Strisciando sopra uno spigolo si può salire fino a 0,2 m da ciò che si ha sotto i piedi.
E chi è retto da due cose insieme, uno spigolo e un muro, per `GroundProbe` è a terra: non è dentro niente, ma 10 cm più in basso toccherebbe
qualcosa. Chi è già dentro qualcosa per più di 2 cm no: un muro, o la scatola invisibile che gli sta sopra, non regge nessuno, e chi bara entrandoci
è respinto entro un secondo e mezzo, sospeso, saltando o camminando per aria (`WedgeCheck`). All'aperto, chi trucca per restare in aria in 2 s scende comunque di 7-9 m.

**La schivata** (SNZ-113). La decide l'ospite, per tutti allo stesso modo: `Combatant.Dodge` apre una finestra di `dashDodgeSeconds`, in cui
`Damage` non toglie niente e pubblica `CombatantDodged`. Per chi gioca sul PC dell'ospite comincia col dash; per chi è collegato
all'arrivo del primo stato di un dash accettato (`MoveAuthority.Started`), una volta per dash e sull'orologio dell'ospite: nessun messaggio la
allunga. Chi è collegato però vede i colpi in ritardo, e il suo dash arriva in ritardo: un colpo su di lui si decide dopo
`BlowDelaySeconds`, cioè il giro di rete misurato da ENet più i 100 ms dell'interpolazione, al più 300 ms (`MaxBlowDelayMsec`). Così
schiva allo stesso istante, a schermo, di chi ospita; ciò che è già deciso non torna indietro, e chi finge una rete lenta rimanda il danno di
0,3 s senza evitarlo. Oltre 200 ms di giro bisogna scattare un poco prima. Il segno arriva con `HealthUpdate.Dodged`.

**Saltando** (SNZ-118, `protocolVersion` 11). Con la posizione viaggiano anche `BodyState.IsAirborne` e `BodyState.Jumps`, quanti
salti ha fatto (un byte, che ricomincia da 0): sono l'ottavo e il nono valore di `NetState`. Chi entra a metà di un salto lo vede in
volo, e due salti di fila restano due anche se il messaggio dell'atterraggio si perde. L'ospite (`MoveAuthority`) conosce altezza e gravità
(`MoveLimits.Jump`) e accetta un salto nuovo solo se c'era un pavimento sotto, o c'era fino a `jumpLateSeconds` prima, e se
da quello prima c'è stato il tempo di salire e tornare giù. In volo l'altezza sta sotto l'arco di quel salto, e il tempo
senza pavimento non supera quello che serve a ricadere: respinge chi vola, resta sospeso, sale troppo o salta di nuovo a mezz'aria. Sul piano
vale la velocità di prima dello stacco. Un giocatore onesto non è respinto fino a 300 ms di ritardo e al 20 % di messaggi persi; a metà
persi succede a meno di uno stato su 10 000.

**Lo scudo** (SNZ-190, `protocolVersion` 21). Con la posizione viaggia anche `BodyState.IsGuarding`, l'undicesimo valore di `NetState`. Dal
client è il comando tenuto: l'ospite lo passa al suo `ShieldGuard` (`MatchCombat.Guard`, con l'imbardata dello stato) e lo scudo si alza con le
sue regole e sul suo orologio, dall'arrivo dello stato; agli altri manda lo scudo come l'ha deciso lui. La parata perfetta conta da quando lo
stato arriva, e un colpo su chi è collegato si decide dopo `BlowDelaySeconds`, come la schivata: chi alza lo scudo un attimo prima di vedere il
colpo para come chi ospita. L'esito viaggia in `HealthUpdate.Guard` (`Blocked`, `Parried`): ogni PC ne fa il gesto dello scudo, il barcollare del
nemico e, sul client che ha parato, la resistenza che scende (`ShieldGuard.Blocked`). Un client non si dichiara parato da sé.

**L'arma estratta** (card «Armi riposte», `protocolVersion` 18). Con la posizione viaggia anche `BodyState.IsDrawn`, il decimo valore di `NetState`: lo decide il proprietario, l'ospite non lo
controlla (non cambia danni né tempi) e da morti è il lato che si vede sul suo corpo. Una pedina morta da un'altra parte del gesto ci si adegua dopo mezzo secondo. Chi entra dopo vede l'arma dov'è. Il colpo di una pedina la mostra in mano da subito, anche se lo stato arriva dopo (§7.4 «Le armi riposte»).

Limiti noti, per le card che vengono:

- **Abbassarsi e rialzarsi a ogni messaggio**: un client che lo facesse apposta andrebbe alla velocità di chi è in piedi, non di più.
- **Il colpo di corsa**: per l'ospite il rallentamento comincia dall'ultimo stato arrivato. Se la richiesta del colpo arriva
  400-450 ms o più dopo gli stati del client, chi è onesto può ricevere una correzione.
- **Corsa e scatto** (SNZ-111, SNZ-113): la linea fra due stati è dritta. Dopo un buco di rete su una scala o attorno a un solaio può tagliarlo,
  e chi è onesto torna indietro: succede da circa 1 s di buco a 5 m/s, 0,67 s a 8, 0,2 s nel primo tratto di un dash.
- Dopo 1 s di silenzio un solo stato può salire a 45° per la strada di quel secondo, anche senza una scala sotto: lo stato dopo,
  se è ancora per aria, deve cadere.
- Chi cade, tocca un ostacolo durante un buco di rete e ricade può essere rifiutato: l'ospite non ha visto la sosta.

### 6.2 Trasporto (A-07)

Il gioco usa solo `MultiplayerApi` di Godot; il trasporto si crea in un unico punto,
`gioco/src/Net/Transport/ITransportFactory.cs`, con due implementazioni (dalla 1.3, A-27):

- `EnetUpnpTransport`: ENet su UDP, porta di default **27450** dal parametro, apertura con `UPNP`;
  il collegamento diretto (rete locale, UPnP riuscito, `ip:porta` scritto a mano).
- `RelayTransport`: lo stesso ENet, più i messaggi del relay (`JOIN`, `BIND`, controllo) mandati
  **dal socket di ENet** con `ENetConnection.socket_send` (il peer è `ENetMultiplayerPeer.Host`).
  L'ospite usa **un solo peer ENet** per i client diretti e per quelli via relay: il relay assegna a
  ogni client una porta propria verso l'ospite (intervallo 27460-27475), così l'ospite vede peer
  distinti senza modifiche a ENet.

Steam si aggiungerà come altra implementazione, senza toccare il resto.

**Il relay (A-27)** — protocollo, porte, flusso e limiti sono quelli di `docs/proposte/RELAY.md`
§3.1 e §5.1, vincolanti; qui il riassunto che serve a chi scrive il gioco:

- Porte UDP del relay: **27450** traffico ENet dei client, **27451** canale di controllo dell'ospite,
  **27460-27475** una porta per client verso l'ospite.
- **Ospita**: l'ospite apre ENet su 27450 locale e, dal canale di controllo, chiede una partita
  provando di conoscere la **chiave del gruppo** (HMAC-SHA256 su un nonce e un istante, scarto massimo
  60 s: la chiave non viaggia); il relay risponde con **numero di partita** (32 bit) e **segreto di
  partita** (64 bit) casuali. L'ospite interroga il controllo ogni secondo e, per ogni client in
  arrivo sulla porta `P`, manda dal socket ENet un `BIND(numero, segreto, P)` a `relay:P`.
- **Unisciti**: il client crea il peer ENet verso `relay:27450` e dallo stesso socket manda
  `JOIN(numero, segreto)`. Il relay inoltra solo fra due capi che si sono presentati col segreto
  giusto, mai verso un indirizzo scritto in un pacchetto.
- **Chiave del gruppo**: 128 bit, inserita una volta nelle opzioni da chi ospita, salvata nelle
  impostazioni locali (`settings.json` in `user://`: campo nuovo, quindi `schemaVersion` alzata con la
  sua migrazione, §11.5), mai nel repository né nei log. Chi entra non ne ha bisogno.
- **Indirizzo e porte del relay**: default in `gioco/dati/parametri.json` (RNF-05, A-27); l'IPv4 è
  quello fisso del server [da verificare: RELAY.md §8, S3 e S12, li dà la persona prima di R-6].
- Il relay ha un proprio **numero di versione del protocollo del relay**, distinto da
  `protocolVersion` (§11.5): se non coincide, «Ospita» e «Unisciti» dicono «Relay da aggiornare». Il
  relay non guarda `protocolVersion` né `contentHash`: il controllo d'ingresso resta dell'ospite (§6.5).
  **Versione 2** (SNZ-74): l'ospite libera col gettone (`RELEASE`) il legame di un client che non c'è
  più, e il client il cui `JOIN` il relay ha rifiutato per partita al completo lo sa con `ASK` e legge
  «Partita al completo, riprova tra poco» (relay/README.md, «Il protocollo in breve»).
- Il traffico ENet resta in chiaro, come nel diretto; il relay non lo legge.
- **La partita fissa del server dedicato** (A-46, dalla 1.62; card SD-11): il server non usa `OPEN` né
  la chiave del gruppo, ma apre col messaggio `CLAIM` e una **chiave del server** propria una partita il
  cui numero e segreto stanno nella configurazione del relay (`fixedMatches`); la rinnova con `RENEW`
  ogni ora (affitto di 12 ore invece della chiusura dopo 12 ore), e un `CLAIM` valido la riprende dopo un
  riavvio. Così il **codice d'invito** del server è di formato 2, con `0.0.0.0:0` come indirizzo di rete
  locale (il client va subito al relay), e **non cambia**. 4 legami, fuori da `maxMatches`; versione del
  protocollo del relay 3. La forma intera, i tentativi del server e le condizioni di sicurezza S-1 … S-8
  sono in `docs/proposte/SERVER_DEDICATO.md` §6.4, vincolante dalla review di SD-11.
- [da verificare in R-1] (a) `socket_send` di Godot parte dal socket di ENet sia sull'ospite (modo
  server) sia sul client; (b) l'ospite ENet accetta 3 peer dallo stesso IP con porte diverse; (c) un
  datagramma non ENet in arrivo sull'ospite è scartato in silenzio. Se R-1 ne smentisce uno, questo
  paragrafo si corregge prima di R-2 e R-3.

**Codice d'invito (T-009, `core/Sanzen.Core/Net/Protocol/InviteCode`)**: `SNZ-` seguito dalla codifica
Base32 (RFC 4648, maiuscole, senza `=`) di un contenuto il cui primo byte è la versione del formato.
Una forma canonica sola per codice (quella che scrive `Encode`). Big-endian per porte e numeri.

| Formato | Byte | Contenuto | Caratteri dopo `SNZ-` |
|---|---|---|---|
| **1** (invariato) | 11 | `[versione 1][IPv4 pubblico 4][IPv4 di rete locale 4][porta 2]`; pubblico 0.0.0.0 se UPnP non è riuscito | 18 |
| **2** (dalla 1.3) | 25 | `[versione 2][IPv4 del relay 4][porta client del relay 2][numero di partita 4][segreto di partita 8][IPv4 di rete locale dell'ospite 4][porta locale 2]` | 40 |

- Il formato 1 resta valido e si decodifica come prima (le prove esistenti restano verdi); una
  versione sconosciuta è un codice non valido (`join.invite_invalid`).
- `JoinTarget` diventa una lista ordinata di **destinazioni**, ognuna diretta (`IPEndPoint`) o via
  relay (`IPEndPoint` del relay, numero e segreto di partita); `Session.Join` sceglie il trasporto per
  ogni destinazione. **Ordine** per il formato 2: se il client ha un'interfaccia nella stessa
  sottorete /24 dell'IPv4 locale dell'ospite, prima il **diretto** con un tempo breve (**2 s**, dal
  parametro), poi il relay; altrimenti **subito il relay**. Per il formato 1 l'ordine di oggi
  (pubblico, poi locale). Un `ip:porta` scritto a mano è una sola destinazione diretta.
- **«Ospita»**: se il gioco ha la chiave del gruppo e l'indirizzo del relay, apre la partita sul relay
  e mostra il codice di **formato 2**; intanto tenta UPnP come oggi (innocuo). Se il relay non risponde
  entro **5 s** (dal parametro), mostra il codice di **formato 1** e il messaggio «Relay non
  raggiungibile: funziona solo in rete locale o con la porta aperta». Senza chiave del gruppo non
  prova il relay e mostra il formato 1 come prima della 1.3. Ogni testo nuovo sta
  in `testi.csv`. Il README non rimanda più alla rete privata virtuale come ripiego.

### 6.3 Frequenze e repliche

- Fisica e logica dell'ospite a **30 tick/s**; stato delle entità mobili inviato a **20 Hz**,
  interpolato sul client con 100 ms di ritardo; eventi (colpi, morti, raccolte) come RPC affidabili.
- Ciò che cambia di rado viaggia a parte, solo quando cambia: il segno sopra un nemico (l'icona dell'attenzione, un byte, SNZ-234) è una
  proprietà `OnChange` dello stesso sincronizzatore, al più a 20 Hz (§7.5 «L'icona dell'attenzione»).
- Il criterio di T-010 (vedersi muovere entro mezzo secondo in rete domestica) sta largamente in questi
  numeri.
- ENet, di suo, scarta per qualche secondo i pacchetti non affidabili verso un peer che risponde più lento del solito,
  e chi è appena entrato vede tutto fermo. La `Session` lo spegne per ogni client (`ThrottleConfigure`, SNZ-92): la banda
  è poca. Misure di SNZ-97 (12/12/2026, un PC solo, rete simulata), in uscita dall'ospite, intestazioni comprese:

  | Partita | Uscita dell'ospite |
  |---|---|
  | 2 giocatori | 15 kbit/s |
  | 4 giocatori | 91 kbit/s |
  | 4 giocatori e 12 nemici mobili di prova | 387 kbit/s (129 per client) |

  Ogni client ne manda circa 20. È solo movimento: colpi, morti e raccolte si aggiungono. La prova li imitava con
  messaggi affidabili finti, 4 al secondo, che pesano circa 4 kbit/s per client.
- **Banda minima di chi ospita**: 0,13 Mbit/s in uscita in quattro, 0,5 con una dozzina di nemici. Con questa, lo scarto
  spento non cambia niente. Sotto è peggio che con lo scarto di ENet: a 96 kbit/s in quattro gli stati arrivano dopo
  1,45 s invece di 0,7, e gli eventi affidabili dopo circa 3,3 s di mediana invece di 0,8, con punte di 16-40 s
  invece di 3-5.
- Lo scarto resta spento lo stesso (SNZ-97, scelta della persona): con lo scarto, un blocco di 0,8 s all'ingresso
  fermava le figure fino a 1,2-1,3 s. Un'alternativa provata in poche corse è `ThrottleConfigure(5000, 32, 2)`: toglie
  anche lei il blocco all'ingresso e aiuta con 12 nemici a 128 kbit/s per client (stati a 0,35 s invece di 1,15), ma non
  a 96 kbit/s in quattro (1,44 s).

### 6.4 Luoghi diversi nello stesso momento (D-40, A-05)

- Ogni **luogo** (campo base, città, regione, dungeon) è un sottoalbero `Location` sotto `World`, in
  un **unico** `World3D`, spostato di **2000 m** sull'asse X per il suo **posto**: le fisiche non si
  toccano e la precisione dei float resta sotto il millimetro. Il posto non è fisso nel codice (dalla
  1.1, A-22): l'ospite lo assegna quando carica il luogo, il primo libero da 0, e lo libera quando il
  luogo si svuota; così un bioma o un dungeon in più non tocca questa regola. Il posto non si salva e
  non viaggia nei dati di gioco: i client lo ricevono col luogo.
- **Com'è oggi** (SNZ-24): i luoghi sono due e fissi, e il posto viene dall'ordine dei file, uguali su ogni PC che entra (`contentHash`): `PlaceMap`, il campo
  base a 2000 m e la città a 4000. Così nessun messaggio lo porta. Il posto assegnato dall'ospite servirà coi luoghi generati (dungeon, regione). L'ospite
  tiene costruiti i due luoghi, e le pedine di chi è altrove restano replicate: a 2000 m non si vedono, e non hanno segni a schermo.
- L'ospite **carica e simula solo i luoghi con almeno un giocatore**. Un luogo vuoto vive solo nei
  dati di salvataggio: ciò che deve cambiare col tempo (ricrescita dei nodi, ritorno dei goblin,
  timer di reset) è scritto come **istante di gioco di scadenza** e si applica quando il luogo si
  ricarica (A-06). È anche ciò che rende vero D-17 senza codice in più.
- Un client carica **solo il luogo del suo personaggio**. L'ospite gli replica solo le entità di quel
  luogo (visibilità per peer di `MultiplayerSynchronizer`) [da verificare nella prova tecnica sulla rete: anche la
  comparsa/sparizione dei nodi di `MultiplayerSpawner` va filtrata per luogo].
- Ambiente e luce (cozy/cupo, RNF-04; giorno/notte) li applica ogni macchina in base al luogo del
  **proprio** giocatore: sono solo visivi.
- **Il server dedicato** (A-46, dalla 1.62) non ha un personaggio e non sta in nessun luogo: tiene
  costruiti **solo i luoghi in cui c'è almeno un giocatore collegato**, e nessuno a server vuoto. Le
  regole che oggi guardano «il luogo dell'ospite» (il terreno di §6.1, «In verticale»; i due luoghi fissi
  di «Com'è oggi») sul server guardano i luoghi dei giocatori [da verificare in SD-1]. **Il tempo si
  ferma** quando esce l'ultimo giocatore e riparte all'ingresso del primo (D-23, D-85; `pauseWhenEmpty`):
  «a partita aperta» vuol dire, sul server, «con almeno un giocatore collegato». Non ci sono luoghi di
  prova (F6, F7) né comandi di prova.
- **I luoghi di prova in gruppo** (SNZ-130, `protocolVersion` 20). I luoghi campione (F7 il campo con la piazza, F6 il dungeon) sono un
  comando di prova, e in gruppo li ha solo chi ospita, perché è lui che controlla dove sta ognuno: un client che li preme legge un avviso
  («In gruppo i luoghi di prova li sceglie chi ospita»), e non va da nessuna parte. L'ospite va all'inizio del luogo e ci porta tutti
  (`MatchSync.Gather`): a ognuno sceglie un posto libero accanto all'inizio, il primo di un quadrato di posti a 1,2 m che ha spazio per il
  corpo (lo guarda il `GroundProbe` dell'ospite, che ha costruito il luogo) ed è a 1,2 m da quelli già presi (`Core/Net/Protocol/GroupSeats`).
  Glielo dice la RPC affidabile `GatherAt` (il nome del luogo, l'epoca, il posto): il client costruisce il luogo sotto «Caricamento…», ci
  mette il personaggio e lo dice con la sua posizione, che l'ospite accetta senza guardare il cammino perché è il posto che gli ha dato
  (entro 0,5 m). Da lì valgono le regole di sempre (§6.1). Chi entra dopo, o rientra, riceve `GatherAt` al posto di `PlaceOwnState`, con un
  posto libero fra quelli in cui stanno gli altri in quel momento; e sul client il punto salvato del personaggio non conta più, una volta che
  l'ospite ha detto dove comincia. Senza il gruppo in un luogo di prova, chi era rimasto in uno comincia dal punto della scena, non nel vuoto.
  Senza comandi di prova, sull'ospite, niente cambia.
- **L'ora** (SNZ-23, `protocolVersion` 13) la decide l'ospite: `GameCalendar.Decide` da soli e sull'ospite, `GameCalendar.Follow` su un
  client, che fra un messaggio e l'altro va avanti da sé e non pubblica `DayStarted`. La dice `TimeUpdate` (14: giorno, minuto, parte del
  minuto, tempo trascorso e se l'ospite è in pausa; RPC affidabile `ShowTime`, solo dall'ospite): a chi entra nel mondo, anche prima che
  abbia un personaggio, a ogni salto (il prossimo mattino, il comando di prova) e ogni 2 s. Lo fa `gioco/src/Net/MatchClock`, uno per PC.
  - Una differenza oltre 10 minuti di gioco è un salto e vale subito; una più piccola il client la recupera andando a una volta e mezza o
    a metà velocità, mai indietro, così la luce non scatta. Un messaggio può solo tardare: a uno che dice un'ora più indietro di quella
    attesa il client crede dal secondo di fila.
  - In pausa dell'ospite il client si ferma; se l'ospite tace per più di 5 s (un PC bloccato) anche. Se l'ospite non è ancora in partita il
    client non sa l'ora, `GameCalendar.Now` è `null` e il luogo ha la luce disegnata.
  - Un'ora che non esiste si scarta, e resta quella di prima. Un client non ha modo di cambiarla: nessuna richiesta, e F5 vale solo per chi decide.
  - L'ora del client è quella dell'ospite meno il ritardo della rete: con 100 ms per verso e il 10 % di pacchetti persi al più 1 s reale,
    cioè 1,2 minuti di gioco, e 2 s appena entrato (`test-tempo`).

### 6.5 Copia della partita e cambio di ospite (D-34, T-012, A-08)

- Ogni partita ha un `campaignId` (UUID) e una **`revision`** intera che l'ospite incrementa a ogni
  salvataggio. Il criterio «copia più recente» di T-012 confronta prima `revision` e poi, per il
  messaggio, mostra il `gameDay` delle due copie.
- A ogni salvataggio l'ospite serializza la partita (JSON, §8), la comprime (gzip), ne calcola lo
  SHA-256 e la invia a ogni client presente come messaggio affidabile, a blocchi da 32 KB. Il client
  ricompone, verifica l'hash e la scrive con la stessa scrittura atomica dell'ospite (temporaneo, poi
  sostituzione, T-008); la partita compare così nel suo «Continua». **Questo invio è di T-012, che non è
  ancora fatta**: oggi il client non riceve la partita e non la scrive sul suo disco (riceve solo il suo
  personaggio, `CharacterOffer`). **Quando si farà** (decisione della persona del 18/12/2026, D-1 di
  SNZ-305: «No, nascondili»), la copia data a un client **non porta il `memberId` degli altri
  giocatori**, né in `members` né in `characters`: li tengono solo l'ospite e il server, e al client
  arriva al più un alias che non serve a entrare al posto di un altro. Lo controlla già `test-membri`
  (SNZ-306): ogni client scrive tutto ciò che riceve, e né lì né nella sua cartella dei salvataggi deve
  comparire il `memberId` di un altro.
- **Ingresso** (handshake, primo messaggio): il client manda `gameVersion`, `protocolVersion`,
  `contentHash` (§11.5), `memberId`, nome, `campaignId` e `revision` della sua copia (se ce l'ha).
  L'ospite risponde, nell'ordine: «Versione diversa» se `gameVersion` o `protocolVersion` non
  coincidono (dalla 1.65 la risposta porta anche `serverGameVersion`, la versione dell'ospite, e la sua
  forma non cambia più: §12.2, A-47); «Dati di gioco diversi» se non coincide `contentHash` (A-26); «Partita piena» con 4 giocatori (RF-02); se la copia del
  client è più recente, avviso a entrambi (T-012) e attesa della conferma dell'ospite; altrimenti
  accoglie (personaggio esistente o creazione, T-011).
- **Sul server dedicato** (A-46, dalla 1.62): i 4 posti sono **4 client**, perché il server non è un
  giocatore; chi non è in `members` è rifiutato con «Questa partita non accoglie nuovi giocatori» quando
  il server non accoglie nuovi membri (`acceptNewMembers` falso, codice di rifiuto nuovo, dopo i
  controlli di versione, dati e posti); non c'è nessuno che confermi una copia più recente del client
  (T-012): **vince la copia del server**, il client legge un avviso ed entra nella partita del server,
  e la sua copia resta sul suo PC. Il resto dell'ingresso è uguale (SERVER_DEDICATO.md §4.2, §4.3).
- **Identità del membro**: al primo avvio il gioco genera un `memberId` (UUID) e lo salva nelle
  impostazioni locali; il personaggio è legato al `memberId` (RF-04). Non è un'autenticazione: tra
  amici basta (A-09). Dalla T-011 un `memberId` entra una volta sola: chi si presenta con quello di un
  membro già dentro (l'ospite compreso) trova «Questo membro è già in partita» (`join.member_in_game`,
  dopo i controlli di versione, dati e posti), così nessuno prende il personaggio di chi gioca.
- **Il personaggio del membro (T-011, `protocolVersion` 4)**: vive nella partita dell'ospite, che lo dà e
  lo salva (`Core/Save/MemberCharacters`, le regole; `gioco/src/Net/HostedCharacters`, chi le applica).
  I messaggi, RPC affidabili di `Session` col corpo in JSON (`Net/Protocol`, tipo nel primo byte):
  `CharacterOffer` (3, ospite → client entrato: il suo personaggio col punto da cui comincia e i
  secondi senza danni, o «crealo», o il codice del rifiuto della creazione), `CharacterCreateRequest`
  (4, client → ospite: nome, razza, classe e job come testo, e l'aspetto (SNZ-121, `protocolVersion` 8; uno che non si può portare
  diventa quello di partenza, e gli altri lo ricevono in `PresentCharacters`);
  decide `CharacterCreation`), `CharacterReport` (5, client → ospite, a ogni salvataggio del client:
  inventario ed equipaggiamento; il livello e l'esperienza che porta non contano, li tiene l'ospite (SNZ-92);
  l'ospite lo tiene solo se il personaggio è di quel membro e non cambia nome, razza, classe o job, e se il
  salvataggio si rilegge; se no lo scarta in silenzio). Il personaggio viaggia come `NetCharacter` (gli ID come testo), senza posizione: dove
  sta lo sa l'ospite dalla pedina. Che cosa indossa e toglie lo decide il client (fra amici, come il
  movimento, §6.1); la vita, il livello, l'esperienza, le pozioni e gli oggetti che passano di mano li decide
  l'ospite (§6.1 e qui sotto). La vita non si salva: chi rientra comincia a vita piena, come con «Continua». Il
  client non scrive mai la partita sul suo disco.
- **Da dove si comincia (D-42, dal 12/12/2026)**: dall'ultimo punto salvato, in qualunque luogo; il
  personaggio nuovo dal campo base (il marcatore `inizio` di `campo_base.livello`, SNZ-24). La regola è
  una, `MemberCharacters.StartFrom`, per chi gioca da solo, per l'ospite (`Main.BindLocal`) e per chi si
  unisce (`HostedCharacters`): se il punto non è più valido (il luogo non c'è per `WorldPlaces.Exists`, o le
  coordinate non sono finite), dal campo base. Il punto (0, 0, 0) della scena di prova, che avevano tutti i
  salvataggi di prima e sta dentro il cubo, conta come non valido. Per chi si unisce l'ospite fa nascere lì la
  pedina e l'arbitro del movimento (`MatchSync`, `MoveAuthority`) e lo dice al client con la RPC
  `PlaceOwnState`; il client non manda la sua posizione prima di averla ricevuta, così la prima non è un
  salto. In un dungeon il combattente è protetto per `dungeon.returnProtectionSeconds`
  (`Combatant.Protect`): `Damage.Deal` non toglie vita e non pubblica il colpo. Per chi si unisce vale il
  combattente che ha l'ospite, da quando ha la scena pronta (SNZ-92). Quali luoghi sono dungeon lo dirà la loro card
  (`WorldPlaces.IsDungeon`): oggi nessuno.
- **Gli oggetti che passano di mano (RF-13: lasciare a terra, raccogliere, dare; `protocolVersion` 5; regola
  fissata da A-37)**. Decide l'**ospite**, con
  `ItemRules` sull'inventario che lui tiene di ogni membro (`gioco/src/Net/MatchItems`); **da soli** decide
  questo PC, con lo stesso codice e senza messaggi. L'ordine è sempre questo, e vale per **ogni** scambio
  futuro (baule, compravendita, lavorazione, corpo, pozione bevuta in rete): nessuna card ne inventa un altro.
  1. **Il client chiede** (`ItemOffer`, 6: posto, oggetto, quantità, a chi o a terra; la raccolta è la RPC
     `ClaimPickup` di T-010). Niente cambia: l'oggetto resta addosso a lui, e finché l'ospite non risponde il
     suo inventario sta fermo (`CarriedItems.Settling`: non si indossa, non si toglie, non si beve, non parte
     una seconda richiesta). I rapporti e le richieste sono RPC affidabili sullo stesso canale, quindi quando
     la richiesta arriva l'ospite ha già l'inventario com'era quando è partita.
  2. **L'ospite decide nell'ordine d'arrivo**: controlla il posto, la distanza (`inventory.giveDistance`,
     `inventory.pickUpDistance`, dalle ultime posizioni buone) e quanto entra. La raccolta prende l'entità con
     `EntityLedger` (vince la prima richiesta). Ciò che non entra resta a chi dà, o a terra.
  3. **Nello stesso passo** toglie di qua, mette di là e salva **una volta sola**: nessun salvataggio, uscita
     o caduta può cadere in mezzo. Chi esce prima che la richiesta arrivi ha ancora l'oggetto; chi esce dopo,
     senza aver letto la risposta, rientrando trova ciò che l'ospite ha deciso.
  4. **L'ospite lo dice** a chi ha chiesto e a chi riceve (`InventoryUpdate`, 7: il cambio, numerato da 1 per
     ogni membro a ogni ingresso, e la risposta). Il client lo applica così com'è e lo conferma col rapporto
     (`CharacterReport.applied`). Ogni richiesta ha una risposta, anche quando è un no.
  5. **Un rapporto in ritardo** (partito prima che il client sapesse del cambio) dice un numero più basso:
     l'ospite riapplica su quel rapporto i cambi che mancano (`InventoryLedger`), così un oggetto ceduto non
     torna e uno ricevuto non sparisce. Un rapporto che non torna coi cambi si scarta.
  6. Se intanto il client si è riempito da solo e il dono **non gli entra più**, lo dice nel rapporto
     (`spilled`) e l'ospite lo mette a terra accanto a lui; se cade prima di dirlo, ce lo mette l'ospite.

  **La griglia** (SNZ-198, `protocolVersion` 22). L'inventario è una griglia di `inventory.width` × `inventory.height` celle; ogni oggetto
  occupa le celle della sua misura (`width` × `height` in `oggetti.json`), sempre con la stessa forma, e la sua pila sta nella cella in alto a
  sinistra: i posti di `IItemContainer` sono le celle in ordine di lettura, e una cella coperta da una pila che comincia altrove è un posto
  vuoto ma non libero (`IItemContainer.Fits`, che per gli altri contenitori vuol dire solo «posto vuoto»). Raccogliere, comprare, prendere da
  un corpo, ricevere e togliersi l'equipaggiamento mettono l'oggetto, dopo aver riempito le pile uguali fino al `maxStack` dell'oggetto, nella
  **prima cella, in ordine di lettura, da cui tutte le sue celle sono libere**; se non entra da nessuna parte non si prende («Inventario
  pieno»). Indossare rimette ciò che era indossato nelle celle lasciate libere, se ci entra, se no nella prima posizione dove entra, se no
  non si indossa. Spostare una pila nella griglia (`ItemRules.Arrange`) segue l'ordine di sopra: il client chiede (`ItemArrange`, 18: posto,
  oggetto, quantità, posto di arrivo) e sta fermo; l'ospite sposta solo su celle libere (senza contare quelle che la pila lascia) o sopra
  una pila dello stesso oggetto fino al suo massimo, lasciando il resto dov'era, e se no risponde `item_does_not_fit` («Lì non entra»);
  lo salva, lo segna nel registro del membro (`InventoryLedger.Moved`) e lo dice (`InventoryUpdate` con `takenFrom` e `putAt`). Un rapporto
  del client con una pila fuori dalla griglia o sopra un'altra non si tiene (`CharacterInventory.Read`). L'inventario viaggia con le pile
  coi loro posti (`NetCharacter.Inventory`, `NetPlacedItem`). La schermata (SNZ-81) è un pannello verticale sul lato destro (metà schermo resta libera): l'avatar 3D con gli slot (`UI/InventoryFigure`;
  vivi solo arma e busto, i due posti di `EquipmentSlot`; trascinare uno slot indossa con la stessa `ItemRules.Equip` di «Indossa»), la
  cintura, e sotto la griglia (`UI/InventoryGrid`) con ogni pila
  alla sua misura, l'icona e il numero; si prende una pila e la si posa col mouse (anche trascinando), col controller o con la tastiera, e
  dove andrebbe si vede verde o rosso secondo `GridAim` (`Core/Rules/Inventory`), cioè `ItemRules.Arrange` su una copia: la schermata non ha
  regole sue, e posando chiede `ItemArrange` all'ospite come sopra. Il riquadro verde o rosso, e senza niente in mano quello del cursore
  (`GridCursor`), coprono tutta la pila: la cella col focus da sola non si accende. Il fondo del pannello lascia vedere il gioco, e con
  l'inventario aperto **si cammina** (`Gameplay/IWalkableScreen`): il personaggio si muove (WASD o levetta sinistra), salta (Spazio),
  scatta e si accovaccia, mentre il mouse resta all'interfaccia (`PointerControl` non lo prende), la camera non gira e non si colpisce né
  si usano abilità (`PlayerCombat` vede il focus sull'interfaccia); col controller la levetta muove il personaggio e la croce il cursore.

  **La pozione** (SNZ-92, `protocolVersion` 6) segue lo stesso ordine: il client chiede (RPC `DrinkPotion`) e il suo
  inventario sta fermo; l'ospite, con le regole di `Potions`, nello stesso passo cura, toglie la pozione e salva
  (`MatchItems.DecideDrink`); la risposta è un `InventoryUpdate`, la vita un `HealthUpdate`. Chi cade prima che la richiesta
  arrivi ha ancora la pozione; chi cade dopo, rientrando non l'ha più. Una pozione può portare in `oggetti.json`, oltre a `heal`, i
  suoi `effects` (SNZ-28), con i tipi e i gestori delle abilità (`heal`, `modifier` a tempo) e la stessa validazione di `abilita.json`:
  `Potions.Drink` li fa su chi beve, e una pozione con degli effetti si beve anche a vita piena. Il tasto rapido beve la prima pozione
  dell'inventario, in ordine di lettura; il Laboratorio (struttura `laboratory`, job `alchemist`) è soli dati, come la Fucina.

  **La lavorazione** (SNZ-27, `protocolVersion` 25, dopo il 24 dei corpi di SNZ-43) segue lo stesso ordine. Il client chiede
  (`CraftRequest`, 21: la ricetta; RPC `CraftRecipe`) e il suo inventario sta fermo; l'ospite legge il job dal personaggio che il membro ha
  nella partita (`IMemberCharacters.CharacterOf`), non dalla richiesta, e con `Rules/Crafting` (`CraftingRules`) nello stesso passo toglie i
  materiali (nell'ordine della ricetta, ognuno dai posti in ordine di lettura), mette il prodotto come una raccolta nel **deposito della
  struttura** (SNZ-216) e salva una volta sola (`MatchItems.DecideCraft`); poi i cambi, uno per pila tolta, e per ultima la risposta,
  sempre con un codice: `crafting_done` per una riuscita (solo allora la schermata dice «Pronto»); `crafting_wrong_job`,
  `crafting_missing_materials`, `crafting_store_full` (il prodotto non entra tutto nel deposito: niente cambia), `items_dead` o
  `crafting_unavailable` (personaggio, posto, job o deposito che l'ospite non ha) per un rifiuto. Da soli decide questo PC, con lo stesso
  codice. La schermata è `UI/CraftingScreen` (`scenes/ui/crafting_screen.tscn`), una per tutte le strutture, che `Main.Crafting` apre
  con `Open(structureId)`: oggi la apre l'incudine della Fucina (il marcatore `struttura`, `StructureInteraction`), che si trova con
  `--luogo=fucina` da soli e, in gruppo, con F7 nella piazza campione o «vai fucina» dalla console; quando le strutture si costruiranno
  (SNZ-26) sarà la struttura costruita ad aprirla.

  **Le schede e i riquadri** (SNZ-253). Le ricette si vedono in schede: «Tutto» (`crafting.category.all`), sempre, e poi le
  `categories` della struttura in `strutture.json`, nel loro ordine, ognuna col nome `recipe_category.<id>.name`; ogni ricetta dice la
  sua in `category`, che deve essere una di quelle della sua struttura (la validazione lo controlla), e `CraftingRules.RecipesAt(struttura,
  categoria)` dà quelle della scheda. LB/RB (Q/E, `menu_tab_previous`/`menu_tab_next`) cambiano scheda. Ogni riquadro ha la stessa misura e
  l'icona del prodotto sta in un posto quadrato, adattata senza deformarla, qualunque sia la sua misura nello zaino; così le icone degli
  ingredienti. Le misure stanno nel tema «Forgia», tipo `CraftingScreen` (`recipe_icon`, `recipe_height`, `recipe_padding`,
  `ingredient_icon`, `icon_margin`).

  **Raggiungere la struttura** (SNZ-230). Lavorare e prendere dal deposito vogliono che la struttura sia costruita su un lotto e che chi
  chiede sia a non più di `interaction.workReach` (4 m) dal bordo di quel lotto, nello spazio del luogo (`Rules/Building/StructureReach`,
  con `Levels/Plots.IsNearAny`; `MatchBaseCamp.CanUse`, chiamata da `MatchItems.DecideCraft` e `DecideStoreTake` prima di toccare
  inventari e depositi): l'ospite rifiuta con `building_structure_not_built` o `building_structure_too_far` e niente cambia. L'eccezione è
  il luogo di prova («vai fucina») e la scena di prova: stanno fuori da ogni luogo del gioco (`PlaceMap.At(x)` è `null`), e lì la struttura
  del luogo conta come presente, senza lotto e senza distanza.

  **Il deposito delle strutture** (SNZ-216, `protocolVersion` 28, dopo il 27 e i tipi 24-25 delle strutture costruite di SNZ-26). Ogni struttura di lavorazione ha in
  `strutture.json` la misura del suo deposito (`store: { width, height }`), una griglia con le regole dell'inventario
  (`Rules/Crafting/StructureStores`, un `CharacterInventory` per struttura). Il prodotto va lì, tutto o niente
  (`CraftingRules.Craft`), mai nello zaino né a terra. Ogni struttura si costruisce una volta sola, quindi il deposito è uno per struttura:
  quello della Fucina costruita su un lotto è lo stesso che apre l'incudine del luogo di prova («vai fucina»). Sul disco vive con la
  struttura costruita (`baseCamp.plots[].store`), e solo quello di una struttura non costruita sta in `structureStores` (§8.2); in memoria
  stanno tutti in `Campaign.StructureStores`, e li sposta `CampaignCodec`. I depositi li tiene chi decide: li rilegge dalla partita
  in `Main.BindLocal` e li riscrive a ogni salvataggio (`Gameplay/StoredItems`). Il client chiede di mettere una pila del deposito nello
  zaino (`StoreTake`, 26: struttura, posto, oggetto e quantità come li vede; RPC `TakeFromStore`); l'ospite, con
  `CraftingRules.TakeFromStore`, la mette nello zaino come una raccolta o risponde di no (`crafting_store_changed` se la pila non è più
  quella, `inventory_full`), salva, e risponde con un `InventoryUpdate` (`crafting_taken`). Ogni deposito cambiato lo dice a tutti
  (`StoreContents`, 27: la struttura e le pile coi posti; RPC `ShowStore`), e a chi entra li dice tutti (`MatchItems.WelcomeStores`).
  La schermata mostra le ricette come riquadri con l'icona del prodotto (spenti quelli che ora non si fanno), gli ingredienti con
  l'icona e «posseduti/richiesti» (in rosso dove mancano), i valori del prodotto confrontati con ciò che si indossa
  (`Rules/Inventory/ItemComparison`), il deposito e lo zaino: dal deposito si trascina nello zaino, o «Nello zaino».

  **Il lavoro a mano** (SNZ-275, `protocolVersion` 40, MINIGIOCO_FABBRO §6). Decide l'ospite, come per la lavorazione; da soli questo PC,
  con lo stesso codice (`Net/MatchItems.Handwork`). L'interfaccia del minigioco (SNZ-276) chiama `Gameplay/IHandwork`: `StartHandwork`,
  `Pour`, `FinishHandwork`, `AbortHandwork` e `ShowGesture`, e ascolta `HandworkAnswered`, `GestureSeen` e `WorkChanged` (`WorkAt` dice chi
  lavora a una struttura). Il client giudica i gesti col suo orologio (`HandworkRules`, un colpo a ±0,08 s non regge il ritardo) e li manda
  come numeri, fase per fase (`NetHandworkPhase`: i gesti e i secondi della fase); l'ospite calcola i punteggi (`HandworkRules.ScoreOf`), il
  grado e l'esperienza, e controlla col suo orologio, da quando ha risposto alla richiesta prima, che le fasi siano durate almeno il loro
  minimo (`HandworkRules.LeastSeconds`, contando ogni gesto riuscito al primo istante della sua finestra): il client comincia la fase dopo
  alla risposta, così il ritardo della rete allunga e non accorcia. Gesti in più o in meno, numeri impossibili o fasi troppo brevi hanno il
  no `crafting_handwork_rejected` e il lavoro resta com'era (`HandworkWork.Pour`/`Finish`). I messaggi: `HandworkStart` (32: l'ospite
  controlla job, portata, materiali con la grande cassa, deposito con posto e struttura libera, `CraftingRules.CanStartHandwork`, e risponde
  col seme dei segni; niente si toglie), `HandworkPour` (33: la prima fase, la colata; `CraftingRules.TakeMaterials` toglie i materiali meno
  il risparmio dallo zaino e poi dalla grande cassa, e si salva una volta sola col lavoro aperto; se i materiali non ci sono più il lavoro si
  chiude con `crafting_missing_materials`), `HandworkFinish` (34: le fasi dopo la colata; `CraftingRules.Deliver` mette il prodotto col suo
  grado nel deposito e pubblica `ItemCrafted` con l'`Experience` del grado), `HandworkAbort` (35: prima della colata niente, dopo un Comune
  con l'esperienza del clic), `HandworkAnswer` (36: la risposta, col passo, il no, se il lavoro è ancora aperto, il seme, il grado, il
  punteggio, l'esperienza e i materiali tolti) e `HandworkBusy` (37: chi lavora a una struttura e che cosa, a tutti a ogni cambio e a chi
  entra, `MatchItems.WelcomeHandwork`). Finché uno lavora, la struttura e il suo deposito sono suoi: la lavorazione col clic, il deposito e un
  secondo lavoro a mano hanno il no `crafting_structure_busy`, e chi lavora ha un lavoro alla volta. I gesti che vedono gli altri (il mantice,
  la colata, i colpi, l'immersione, i segni, col loro esito: `Rules/Crafting/HandworkGesture`) sono due numeri su RPC senza conferma
  (`ShowHandworkGesture` verso l'ospite, `SeeHandworkGesture` verso gli altri): l'ospite li passa solo da chi ha un lavoro aperto e solo a chi
  è nello stesso luogo. Chi esce o cade col lavoro aperto lo chiude come *Smetti* (`MatchItems.ForgetHandwork`); quello dopo la colata sta
  nella partita (`openHandwork`, §8.2) e, se l'ospite chiude prima, al prossimo avvio diventa un Comune nel deposito
  (`MatchItems.CloseSavedHandwork`). La prova è `strumenti/test-fucina` (§9.6).
  **Il Laboratorio** (SNZ-283, `protocolVersion` 44, MINIGIOCO_ALCHIMISTA §7) usa gli stessi messaggi, la stessa struttura occupata e lo stesso
  lavoro aperto nel salvataggio: la colata è il versamento del mortaio nel calderone. Il seme di `HandworkStart` lo tira sempre l'ospite e
  `HandworkWork` lo vuole (niente valore di ripiego): decide la testa all'alambicco e la boccetta in più, che l'ospite mette nel deposito
  (`CraftingRules.Deliver`) e dice in `HandworkAnswer.ExtraProducts`. Del calderone viaggia anche la mescolata (`NetHandworkPhase.StirSeconds`).
  Un lavoro salvato si chiude sempre come un Comune, senza boccetta in più: il seme non si salva. Gli altri vedono i battiti del mortaio, i
  tagli e il riempimento dell'alambicco come gesti (`Beat`, `Cut`, `Fill`; il soffietto è `Bellows`, il versamento `Pour`), e gli stadi del
  calderone su RPC con conferma (`ShowHandworkStage` verso l'ospite, `SeeHandworkStage` verso gli altri, `IHandwork.ShowStage` e
  `StageSeen`): l'ospite scarta uno stadio che il calderone del lavoro non ha (`HandworkRules.BrewStagesOf`) e manda il colore del liquido,
  `#rrggbb`, quello della pozione o dei parametri (`HandworkRules.BrewColorOf`). La prova è `strumenti/test-laboratorio` (§9.6).
  **L'interfaccia del lavoro a mano** (SNZ-276, MINIGIOCO_FABBRO §2-§7). «Lavora a mano» (Y) sta accanto a «Lavora» nella lavorazione, per le
  ricette con `handwork`; `UI/HandworkScreen` chiede di cominciare e, al sì, chiude la lavorazione e tiene il focus fino alla chiusura
  dell'esito. Le regole del minigioco stanno in `Rules/Crafting/HandworkPlay` (Sanzen.Core: il mantice, la colata, l'anello, il raffreddamento,
  i segni, la posa, la postazione e lo stadio del pezzo, i gesti da mostrare; i rapporti di fase che si mandano all'ospite); il nodo legge i
  comandi `craft_act` e `craft_up/right/down/left`, fa avanzare il gioco e mostra. Il personaggio resta in prima persona
  (`ThirdPersonCamera.IsAtWork`, lo sguardo da `SetWorkLook` con gli angoli delle pose di ELENCO.md) e scivola da una postazione all'altra senza
  camminare (`PlayerController.WorkPose`, al più alla velocità della corsa, che l'ospite accetta): le postazioni sono i pezzi d'arredo del
  luogo più vicini al segno della struttura (`World/HandworkStations`; quali pezzi, le distanze e gli sguardi in `handwork_screen.tscn`).
  Busto e braccia fanno le clip `forge_*` di `base_fucina` (`CharacterMotion.PlayForge`, sopra la locomozione come la mappa); martello, pinza,
  pezzo, crogiolo, scintille e vapore sono `Gameplay/HandworkBody` (`handwork_body.tscn`), uguali per chi guarda da fuori
  (`Gameplay/HandworkWatch`, dagli eventi `GestureSeen` e `WorkChanged`). Gli indicatori (`UI/HandworkGauge`, tipo di tema `HandworkGauge`)
  sono pannelli che cambiano misura, senza allocare a ogni fotogramma. La prova è `HandworkCheck` (§9.5).
  Il Laboratorio (SNZ-284, MINIGIOCO_ALCHIMISTA §2-§8) usa lo stesso nodo: «Prepara» e «Prepara a mano» sono le chiavi
  `crafting.craft.laboratory` e `crafting.handwork.laboratory`, come «Forgia» è `crafting.craft.forge` (`CraftingScreen` prende
  `‹chiave›.‹struttura›` se i testi l'hanno); le
  postazioni sono mortaio, calderone e alambicco (i primi due tondi, `FrontlessPieces`: ci si mette dal lato dell'edificio). Al calderone la
  mescolata è l'azione `craft_stir` (W D S A in giro, la levetta destra in cerchio) o il mouse in cerchio: la direzione del movimento, ogni
  `StirMouse.X` pixel, dà i giri con `Rules/Crafting/StirTurns`; lì mouse e levetta non girano lo sguardo. Gli indicatori nuovi sono
  `HandworkGaugeKind.Brew` (termometro con la fascia dello stadio e quadrante della mescolata) e `Distill` (le gocce e la boccetta con le sue
  linee). Sulle postazioni stanno i modelli di SNZ-285 (`Gameplay/HandworkProp` in `handwork_tools.tscn`): erbe, liquido, bolle, vapore,
  becco e gocce; il liquido prende il colore dello stadio sui toni «tinta» (`Rules/Crafting/BrewTint`, con `TintCache`), e chi guarda lo vede
  da `StageSeen`. Nello schema dei comandi una levetta coi quattro versi è una voce sola (`controls.gamepad.stick_‹n›_round`). La prova è
  `HandworkCheck.RunLaboratory` (`test-game -Solo laboratorio-a-mano`).

  **La console di prova** (SNZ-213, `protocolVersion` 26, dopo il 25 della lavorazione). Coi comandi di prova il tasto sotto Esc apre la
  riga di `UI/DebugConsole`; i comandi stanno in una tabella sola, `World/DebugCommands` (una riga e una funzione), e la riga la legge
  `Core/Common/Commands` (`CommandLine`, il completamento e `CommandHistory`), sui nomi che ci sono: i `.livello` letti all'avvio, le specie
  e gli oggetti dei dati. Come gli altri gesti li esegue chi decide: il client chiede (`DebugCommandRequest`, 22: la riga; RPC
  `AskDebugCommand`) e l'ospite, se il client è entrato coi comandi di prova (`JoinRequest.DebugCommands`, che il posto ricorda in
  `SessionSeat.DebugCommands`) e li ha anche lui (`DebugCommandPolicy`), la esegue per lui e risponde (`DebugCommandOutcome`, 23: la chiave
  del testo e i valori; RPC `TellDebugOutcome`); se no, risponde di no. «vai» apre il luogo con `LevelTrial` e porta tutti (`Gather`; il
  client lo costruisce con `LevelTrial.Follow`), «dai» passa da `MatchItems.DecideGift`, «ora» e «giorno» da `GameCalendar.MoveTo`.

  **I passaggi del dungeon chiesti da un client** (SNZ-400, `protocolVersion` 49, dopo il 48 delle classi senza livello). Il portale della città, la
  discesa al piano dopo e l'uscita verso l'altare (dall'ingresso del piano 1 e dopo il boss) invitano su ogni PC. Chi decide li usa da sé e
  porta tutti (`LevelTrial.EnterDungeon`, la discesa, `LevelTrial.BackToAltar`, poi `Gather`); un client li chiede all'ospite con la RPC
  `AskPassage`, affidabile, col numero di `Passage` (1 portale, 2 discesa, 3 uscita; un altro numero non si legge), subito dopo la sua
  posizione di adesso, come un'abilità. L'ospite (`LevelTrial.Decide`) guarda che chi chiede sia vivo, non KO, e a portata (`interaction.reach`,
  nello spazio, `InteractionChoice.IsInReach`) di un passaggio di quel tipo, dall'ultima posizione buona: i portali delle città costruite
  (`GamePlaces.PortalCenters`), le discese e le uscite del piano aperto; poi lo usa come se l'avesse usato il suo personaggio. Finché il luogo
  dopo non è aperto e tutti i portati non sono arrivati al loro posto (`MatchSync.IsGathering`), un'altra richiesta si scarta; una scartata lascia una riga nel registro dell'ospite (`[luogo] il passaggio … non si usa: …`) e al
  client nessuna risposta. L'attesa dei portati ha un tetto, `relay.gatherSeconds` (SNZ-405): passato quello, un portato che non ha detto di
  essere arrivato non chiude più i passaggi agli altri, e se arriva tardi l'ospite lo accetta lo stesso al suo posto. Così si entra nel dungeon
  anche sul server dedicato, dove l'ospite non ha un personaggio. La prova è `test-server -Solo passaggi`, anche con due richieste di fila al
  portale e con un client che non arriva mai.

  **L'estrazione chiesta da un client** (SNZ-404, `protocolVersion` 50). Al punto `estrazione` della stanza di riposo (SNZ-171) un client ha
  l'invito e la conferma come chi decide; poi chiede all'ospite con la RPC `AskExtraction`, affidabile, col nome del piano (`ExtractionAsk.Read`:
  da 1 a 128 caratteri, senza spazi ai bordi né caratteri di controllo; un altro nome non si legge), subito dopo la sua posizione di adesso.
  L'ospite (`LevelTrial.DecideExtraction`) guarda che sia il piano aperto, che nessun passaggio sia in corso (`IsGathering`), che chi chiede
  sia vivo, non KO, a portata del punto (`interaction.reach`) e nella stanza di riposo (`Shelters.Contains`), dall'ultima posizione buona;
  poi pubblica `FloorExtracted` per il suo personaggio e porta **solo lui** davanti al portale dell'altare della città (`MatchSync.SendAlone`:
  lo stesso `GatherAt` del gruppo, a un solo peer), con ciò che ha addosso. Gli altri restano nel piano. Da lì, dal dungeon, l'ospite porta
  solo chi è nel dungeon (`Gather` con `fromTrialPlaces`: la discesa, l'uscita, la console da un piano), e il portale della città, chiesto da
  chi si è estratto, aspetta che il gruppo sia uscito (`il gruppo è ancora nel dungeon`): l'ospite ha un piano aperto alla volta. Vale anche
  sul server dedicato, che ha il posto del punto anche senza l'invito. L'ospite che gioca si estrae ancora col gruppo (`BackToAltar`): per
  restare in città da solo col piano vivo per gli altri, l'ospite dovrebbe tenere aperto un piano in cui il suo personaggio non c'è. Una
  richiesta scartata lascia una riga nel registro dell'ospite (`[riposo] l'estrazione chiesta … non si fa: …`). La prova è
  `test-server -Solo estrazione`.

  **Costruire sui lotti** (SNZ-26, `protocolVersion` 27). Su un lotto libero del campo base E apre `UI/BuildScreen` (`Main.Building`,
  `scenes/ui/build_screen.tscn`, dall'invito «Lotto libero: costruisci» di `PlotInteraction`, che segue sul lotto il punto più vicino al
  personaggio): le strutture di `strutture.json` non ancora costruite, nell'ordine del file (`BuildingRules.Choices`), col costo, quanto se
  ne ha su quanto ne serve. Senza abbastanza la schermata dice «Ti mancano: …» (`BuildingRules.Missing`) e non chiede niente. Se no
  chiede: il client con `BuildRequest` (24: lotto e struttura; RPC `BuildStructure`), da soli questo PC. Decide l'ospite
  (`MatchItems.DecideBuild`, `BuildingRules.Build`): la struttura che c'è, il lotto del campo che c'è ed è libero, la struttura non ancora
  costruita (una volta sola), il costo nell'inventario di chi chiede, che gli toglie pila per pila nell'ordine dei posti. Poi tiene le
  strutture nella partita (`MatchBaseCamp.Record`), salva una volta, dice i cambi a chi ha pagato e risponde `building_done` (o il codice del
  rifiuto, `error.<codice>`), e dice a tutti le strutture del campo (`BaseCampUpdate`, 25: la lista lotto-struttura; RPC `ShowBaseCamp`),
  anche a chi entra dopo. Ognuno ricostruisce il campo (`GamePlaces.Rebuild`) con l'edificio della struttura sul lotto, che toglie il lotto e
  il suo `lotto_vuoto` e porta il marcatore `struttura` dell'edificio (l'incudine della Fucina, che apre la lavorazione); chi stava sul lotto va
  sul bordo, fuori (`Plots.Outside`). Le strutture sono del gruppo: stanno nella partita dell'ospite, non nel personaggio.

  A terra ogni pila è un'entità replicata (`GroundItem`, tipo `ground_item`) che non cambia mai: se se ne
  raccoglie una parte, il resto è un'entità nuova; chi entra dopo la riceve come ogni entità. Essendo ferma
  viaggia solo alla nascita (`BodyMode.Still`). Chi c'è, col nome del personaggio per «Dai a …», lo dice
  l'ospite a ogni ingresso e uscita (`PresentCharacters`, 8), con l'arma indossata o no, l'aspetto e la classe (SNZ-5, `protocolVersion` 16).
  La barba sta nell'aspetto (SNZ-151, `protocolVersion` 17): quattro personaggi con gli ID e i nomi più lunghi stanno ancora nei 4096 byte del messaggio, e una
  barba che chi riceve non conosce vale nessuna barba. Una classe che chi riceve non conosce non è un errore: quel personaggio si vede senza i pezzi della classe. **Gli oggetti a terra restano fuori dal
  salvataggio**, come prima: alla chiusura della partita ciò che è a terra è perso, finché la card dei luoghi
  non porta i `groundItems` di §8.2.

### 6.6 Uscite e cadute

- Un client che esce o cade: l'ospite salva il suo personaggio nello stato attuale, dov'è, anche in un
  dungeon (D-42), e lo toglie dal mondo. Dalla T-011: lo stato è
  l'ultimo rapporto del client (che l'ospite salva anche appena arriva) e la posizione è l'ultima buona
  della sua pedina (`MatchSync.TryGetLastPosition`). Se il luogo è un dungeon lo dice
  `Main.Places` (`WorldPlaces.IsDungeon`): oggi nessun luogo lo è, e la card dei dungeon lo prende dai dati
  dei luoghi.
- Il personaggio dell'ospite, e quello di chi gioca da solo, si salva nel punto in cui si trova a ogni
  salvataggio e chiudendo il gioco (`Main.SaveCampaign`, `Main._ExitTree`). Se il processo muore di colpo
  resta il punto dell'ultimo salvataggio.
- L'ospite che esce: salva e chiude la sessione, i client tornano al menu con «L'ospite ha lasciato la
  partita» (RF-06). Dalla T-011 il salvataggio della chiusura porta anche i personaggi dei membri ancora
  dentro, ognuno dove l'ospite l'ha visto l'ultima volta. Un'uscita improvvisa dell'ospite lascia valida l'ultima copia ricevuta da tutti.
- **Il server dedicato che si ferma** (A-46, dalla 1.62; Ctrl+C, chiusura del servizio, comando
  `chiudi`): salva coi personaggi ancora dentro, come l'ospite che esce, e chiude; i client tornano al
  menu con «Il server si è fermato» (un'informazione in più nell'ultimo messaggio). Se cade di colpo vale
  l'ultimo salvataggio, al più vecchio di `autosaveMinutes` (§8.2). Quando esce l'**ultimo** giocatore il
  server salva e il tempo si ferma (§6.4), ma la partita resta aperta sul relay.

### 6.7 Prova tecnica sulla rete (A-15)

Decisa dall'utente: prima di T-009, una card di prova tecnica di **una sessione** (la scrive
l'analista nel backlog). Contenuto atteso: un ospite e due client headless sulla stessa macchina, due
luoghi, repliche filtrate per luogo, apertura UPnP e codice d'invito, misura della latenza in locale.
Conferma o corregge i punti [da verificare] di §6.2 e §6.4, e il suo esito aggiorna questo documento,
prima che le card di Rete li diano per acquisiti.

## 7. Ossatura del progetto

### 7.1 Albero

```
Sanzen/
├─ docs/                         requisiti, backlog, architettura, fonti
├─ Sanzen.sln                    soluzione .NET: core, test e progetto Godot
├─ global.json                   versione fissata dell'SDK .NET
├─ core/
│  ├─ Sanzen.Core/               regole di gioco pure, senza Godot (§7.2)
│  └─ Sanzen.Core.Tests/         xUnit: livello 1 dei test
├─ gioco/                        progetto Godot (project.godot, Sanzen.csproj, export_presets.cfg)
│  ├─ addons/sanzen_modelli/     plugin dell'editor: importatore dei .bbmodel (§7.4)
│  ├─ src/                       C# che dipende da Godot, per area (§7.2)
│  ├─ scenes/                    .tscn: una cartella per area, stessa divisione di src/
│  ├─ dati/                      JSON: parametri e definizioni (§8.1)
│  ├─ testi/testi.csv            traduzioni IT/EN
│  ├─ livelli/                   .livello: campo base, città, regione, stanze, edifici/ e prova/ (§7.5)
│  ├─ asset/
│  │  ├─ modelli/                .bbmodel e i loro PNG (§7.4)
│  │  ├─ voxel/                  archivio dei .voxt ritirati: nessuno li legge
│  │  ├─ materiali/              .tres
│  │  ├─ audio/ · font/          binari ammessi (§4)
│  │  └─ ELENCO.md               file → uso (criterio di T-005 e T-006)
│  └─ test/                      livello 2: test col motore headless
├─ relay/                        dalla 1.3 (A-27): il servizio sanzen-relay, che non dipende da Godot
│  ├─ Sanzen.Relay/              console .NET 10 senza dipendenze esterne; usa i messaggi di
│  │                             core/Sanzen.Core/Net/Relay/ (una sola definizione per gioco e relay)
│  ├─ Sanzen.Relay.Tests/        xUnit: livello 1 del relay (codec, HMAC, partite, limiti)
│  ├─ Dockerfile                 immagine runtime-deps, binario self-contained linux-x64
│  ├─ relay.esempio.json         configurazione d'esempio, senza chiavi (la vera sta sul server)
│  └─ README.md                  runbook: avviare, fermare (l'interruttore), cambiare la chiave,
│                                log, aggiornare, tornare alla versione precedente
├─ server/                       dalla 1.62 (A-46, SD-3): i file del pacchetto del server dedicato,
│                                senza segreti: avvia-server.sh, sanzen-server.service,
│                                server.esempio.json, ISTRUZIONI.md; strumenti/pacchetto-server li
│                                mette accanto all'esportazione Linux in build/
├─ strumenti/                    script di build, test, prove di rete (PowerShell + sh)
└─ build/                        uscita delle build (non versionata)
```

### 7.2 Moduli per area

| Area (backlog) | In `core/Sanzen.Core/` (puro) | In `gioco/src/` (Godot) |
|---|---|---|
| **Strumenti** | `Data/` caricamento e validazione di parametri e definizioni (T-002); `Save/` modello, serializzazione, migrazioni, scrittura atomica (T-008) | `Boot/` avvio, lettura impostazioni, errori di parametri a schermo; importatore dei modelli in `gioco/addons/sanzen_modelli` (plugin editor C#, fuori da `src/`) |
| **Gameplay** | `Rules/` personaggio, statistiche, inventario, combattimento (calcolo danni e cooldown), economia, costruzione, lavorazione, tempo e calendario, dungeon (composizione col seme, timer, reset), morte e corpi, evoluzione, decisione dell'IA (dalla 1.1, §11.3); `Sim/GameState` lo stato vivo della partita | `Gameplay/` nodi di giocatori, nemici (percezione, esecuzione dell'IA e animazione), proiettili, interazioni; traducono input e fisica in chiamate a `Rules/` |
| **Mondo** | `Levels/` lettura e controllo del formato `.livello`, posti di pezzi, scatole e luci, marcatori, grafo delle stanze | `World/` costruzione dei luoghi da `.livello` (`LevelPlace`, §7.5), `World`, `Location`, camera in terza persona, luce dei luoghi |
| **Rete** | `Net/Protocol` messaggi (record C#) e loro serializzazione, handshake, confronto di revisioni, codice d'invito; `Net/Relay` messaggi del relay (controllo, `JOIN`, `BIND`), usati dal gioco e da `relay/` (dalla 1.3, A-27) | `Net/` sessione, trasporto (§6.2), RPC, sincronizzatori, copia della partita |
| **UI** | — (nessuna regola) | `UI/` menu, opzioni, creazione personaggio, inventario, negozio, lavorazione, mappa, HUD; focus per controller |
| **Asset** | `Models/` lettura dei `.bbmodel`, geometria e pesi come array di vertici, regole di `verifica_modelli` | `asset/modelli/` e `scenes/visual/`; l'importatore traduce gli array in una scena (§7.4) |
| **Audio** | — | `Audio/` bus Musica ed Effetti (dopo la MVP, T-054) |

Dipendenze ammesse: `gioco/src` → `Sanzen.Core`; mai il contrario. Dentro `gioco/src`, `UI` legge lo
stato e manda intenzioni, non modifica lo stato da sé. Le cartelle interne di `Sanzen.Core` e le
dipendenze fra loro sono in §11.4 (dalla 1.1).

### 7.3 Scena principale e flusso

`Main.tscn` contiene `Boot` (carica impostazioni, parametri e testi), `Session` (rete), `World`
(luoghi) e `UiRoot` (schermate). Il menu (T-007) non usa la rete; «Nuova partita» e «Continua»
avviano comunque una sessione ENet da ospite **senza porte aperte** (si gioca da soli con lo stesso
codice della cooperativa: T-009, «anche da soli»); «Ospita» la apre agli altri.

**Nuova partita** (T-013, SNZ-195) è in due passi. Prima il salvataggio, `NewGameScreen` nel centro del menu: il nome della partita, con
un nome proposto già scritto e selezionato (`NewGame.ProposedName`: il modello tradotto `menu.new_game.proposed_name` col primo numero
che nessuna partita di questo PC porta). «Avanti» apre la schermata del personaggio, `CharacterCreationScreen`, a tutto schermo: il nome
del personaggio sopra le schede di `CreationTabs` (razza e classe, corpo e viso, capelli, vestiti) e accanto il personaggio grande
(`AppearancePicker`). Razze, classi e job sono riquadri (`ChoiceCard`) col nome e la descrizione dei registri, tutti della misura fissa
della scena in un `HFlowContainer`: la descrizione va a capo dentro e ciò che non ci sta finisce coi puntini (un `Button` non è un
contenitore, e la misura dei testi che porta dentro non la vede). Le tinte sono campioni della tavolozza (`ColorSwatch`, il tono principale
di ogni tinta di `tinte.json`); capigliature, barbe, facce e vestiti sono riquadri con l'anteprima 3D (`PieceCard`): un `SubViewport` col
corpo base vestito di `AppearanceSlots.Preview` (i pezzi di partenza, i colori scelti e quella voce), fermo (la faccia e i capelli non
lavorano a ogni fotogramma) e disegnato una volta (`UpdateMode.Once`), di nuovo solo quando cambia un colore. Le anteprime pesano (un
mondo e un corpo per voce): ci sono solo mentre la schermata del personaggio si vede, e si liberano quando si nasconde, così il menu,
«Continua» e ogni `Main` delle prove non le costruiscono. Sotto le schede una riga (`Detail`) dice la descrizione intera del riquadro
col focus o sotto il mouse, che nel riquadro può finire coi puntini. Le scene che un oggetto della partita carica e conserva (i pezzi
delle classi in `ClassOutfits`, le pose delle facce in `Wardrobe`) passano da `GameScenes.Load`, che le tiene come le scene riaperte
(«Uscire», SNZ-92): con la partita se ne andrebbero, e ricaricate dalla partita dopo darebbero «Handle is not initialized». Le anteprime di una scelta
hanno la stessa camera ortogonale, sullo spazio di tutti i suoi pezzi (`PreviewDegrees`, `PreviewMargin`, `PreviewMinExtent` nella scena
di `AppearancePicker`). La voce scelta resta premuta. `CreationLayoutCheck` (livello 2) guarda che a 1280×720, 1920×1080 e 2560×1440
nessun riquadro, etichetta o anteprima delle schede si sovrapponga a un altro, e le anteprime. LB e RB (azioni `menu_tab_previous` e `menu_tab_next`; Q ed E sulla tastiera, che nel campo del nome si scrivono) cambiano
scheda, col focus sulla prima voce. «Indietro» dal personaggio torna al salvataggio, col nome scritto e il personaggio com'era; la
partita si scrive solo con «Crea», quindi annullare non lascia partite a metà. Chi si unisce la prima volta usa la stessa schermata a
tutto schermo (`ForJoinedGame`), senza il passo del salvataggio.

**La camera** (D-53, A-32, T-067): una sola, `ThirdPersonCamera`, in `gioco/src/World/` e
`gioco/scenes/world/third_person_camera.tscn`, figlia del luogo e legata al giocatore locale. Prospettica. I
valori sono quelli che la persona ha provato e stanno nella scena, come `[Export]`: sono presentazione, non
bilanciamento, quindi non vanno in `parametri.json`.

| Valore | Quanto |
|---|---|
| Distanza, altezza del perno dai piedi, scarto di lato | 2,8 m · 1,5 m · 0,55 m |
| Campo visivo verticale · piano vicino · piano lontano | 60° · 0,05 m · 100 m |
| Inclinazione: minima, massima, di partenza | −65° · +45° · −12° |
| Cambio di spalla | 0,3 s, graduale |
| Sensibilità a 1,0: mouse, levetta in orizzontale, levetta in verticale | 0,12° per pixel · 200°/s · 120°/s |
| Il corpo sfuma | da 1,3 m (pieno) a 0,7 m (sparito) dalla testa |
| Il mezzo giro della vista frontale, all'andata e al ritorno | 0,35 s, graduale |

- **I muri** (SNZ-107): la camera sta al più dove si ferma una sfera di 0,2 m che va dalla testa a lei; in un muro non entra
  mai. Prima di arrivarci si muove da sé, al più a 7 m al secondo: cerca **spazio dietro** scostandosi dalla spalla
  verso l'altra (accanto a un muro 10 cm di lato valgono metri indietro), il meno che basta per averne quasi tutto: di più, e
  girando la mira salterebbe. Guarda anche attorno a dove il personaggio
  sarà fra **0,25 s**, così un'architrave la trova già vicina. Avvicinata, aspetta 0,25 s prima di tornare indietro, con
  dolcezza. Tre trappole, tutte misurate nel corridoio: la sfera appoggiata a un muro si crede ferma appena parte (perciò la
  spalla ne resta 4 cm più lontana); `CastMotion` a certi angoli un muro non lo vede e lo attraversa, perciò la corsa si
  controlla anche col raggio del centro e con la sfera ferma all'arrivo; e il raggio dice il piano della faccia, non dove la
  faccia finisce, perciò vale solo se lì la sfera la tocca. `CorridorCheck` ci cammina, a 2 e a 4 m, e conta gli scatti.
  Il taglio d'un muro è **dolce** (SNZ-116): quando la sfera trova il braccio già dentro un muro (girando lo sguardo accanto a una parete,
  la camera ci entra di un dito), non si accorcia il braccio di metri in un fotogramma; fra i posti liberi (scostandosi verso l'altra
  spalla, 24 passi) vale quello che la sposta meno. `CorridorCheck` ci prova anche fermi, e premendo avanti contro il muro in fondo
  al corridoio di 4 m, con lo sguardo che oscilla di 20°, a 60 e a 180 fotogrammi al secondo (fermi: al più 2 cm a fotogramma).
  La sfera guarda solo lo strato di collisione
  `camera`: ci stanno pavimenti, muri, soffitti e pezzi d'ambiente grandi; **non** ci stanno giocatori, nemici,
  oggetti a terra, distruttibili e pezzi con `blocksCamera: false` (§8.1).
- **Strati di collisione** (nomi in `project.godot`): 1 `corpi`, ciò che ferma chi cammina; 2 `camera`, ciò che
  ferma la camera e i colpi in mischia (§7.6). Un muro sta in tutti e due. Ogni luogo ha la collisione del **pavimento**: ci si
  cammina sopra, e la usano la camera, la mira e i proiettili. Solai e pavimenti stanno solo in `camera`, muri e rampe in
  tutti e due, le ringhiere solo in `corpi`: così un bordo non si sente come un muro. 3 `salto` (SNZ-118): le scatole che non si vedono
  sopra muri, ringhiere e bordi (§7.5), che fermano solo il personaggio; camera, mira, colpi e nemici non le sentono. Chi cammina ha
  `collision_mask` 7.
- **Camminare, salire, cadere** (SNZ-110, `PlayerController`). Sul piano ci si muove **come prima**, in orizzontale e contro gli
  strati `corpi` e `salto`: `LoftCheck` confronta 528 camminate col modo di prima, e sono uguali al bit. Su una rampa, su un bordo e per aria vale il
  modo a terra di Godot, con la gravità: la velocità lungo la rampa è quella del piano, e chi scende resta
  attaccato (`GroundSnap`, che segue la velocità). Da un bordo si cade, senza danno. Cade anche chi è morto, chi ha
  l'inventario aperto e chi riprende un salvataggio a mezz'aria. Gravità, caduta massima e pendenza stanno in
  `parametri_provvisori.json`. I nemici restano su un piano solo.
- **Correre** (SNZ-111): tenendo premuto `run` (Maiusc, o la levetta sinistra come pulsante). `Movement.GaitOf` sceglie l'andatura
  (`Gait`), `MovementParameters.SpeedOf` ne dà la velocità e `Pace` passa dall'una all'altra a `gaitAcceleration` (15 m/s²: 0,2 s);
  il nodo legge solo il comando. Si corre in avanti, in diagonale e di lato, fino a `runMaxDegrees` (100°) da dove si guarda; all'indietro si
  cammina. Un colpo riuscito riporta al passo per `strikeSeconds` (0,5 s, quanto dura `attack`), poi, se il tasto è ancora
  giù, si riprende. Contro un muro si scorre, e chi preme di lato può finire all'indietro: allora rallenta al passo
  (`Pace.Moved`), se no l'ospite, che guarda gli spostamenti, lo rifiuterebbe. Camminando la velocità è `moveSpeed` al bit. Per un'andatura nuova (SNZ-113) si aggiungono una voce a
  `Gait`, la sua velocità e quando vale; la velocità massima che l'ospite accetta sta in `MoveLimits`.
- **Contro gli spigoli** (SNZ-126): ogni tanto il motore non vede l'urto con uno spigolo e il corpo ci entra con tutto il passo, fino a 12 cm.
  Sul piano `Walk` chiude perciò ogni passo con `MoveAndCollide(Vector3.Zero)`, che quasi sempre ne esce nello stesso passo: nei giri a caso della review restano due casi, al più 3,5 cm, senza rifiuti. `JambCheck` lo prova alle porte della piazza, anche scivolando.
- **Nei varchi stretti** (SNZ-118): la capsula che urta ha raggio 0,398 m, non 0,4 (`BodySpace.BodyRadius`, una costante sola per chi gioca e per
  l'ospite). Gli arredi lasciano varchi di 0,80 m, e un corpo largo altrettanto ci entrava e restava bloccato per sempre, anche solo
  camminando: il motore tiene 1 mm da ogni parte e lì non trovava posto.
- **Dove il corpo non ci sta non ci va** (SNZ-118, SNZ-113): una capsula dritta e lo spigolo di un muro sono paralleli, e il motore a volte non
  ne trova il contatto nemmeno a 25 cm di profondità. Lo stesso vale per uno `ShapeCast3D` con la capsula: `BodySpace` chiede perciò con una
  sfera, 2 cm più stretta del corpo, che sale dai piedi alla testa. Dopo ogni passo `PlayerController` fa tre cose. `StayOut`: un passo che
  finisce nella pietra si ferma all'ultimo punto in cui il corpo ci sta, e chi c'è già dentro ne esce al passo. `Fall`: chi per aria è tenuto su dal
  motore, ma ha posto sotto, cade lo stesso e continua ad accelerare. `GetOut`: chi è stretto fra due cose opposte e non si muove, ma ha posto
  dove vuole andare o fino a 60° di lato, ci va. Contro un muro o uno spigolo solo non cambia niente: ci si ferma come prima
  (`LoftCheck`, al bit). Non si entra così in nessun posto nuovo. Lo provano `WedgeCheck` in `test-game` e, per intero, `test-incastri`.
- **Accovacciarsi** (SNZ-112): una pressione di `crouch` (Ctrl, o la levetta destra come pulsante) abbassa, un'altra rialza, e rialza
  anche mettersi a correre. Decide `Posture`, in Core. Premendolo mentre si corre si scivola. Le misure sono tre parametri: `standHeight` (1,8 m), `crouchHeight` (1,45 m) e `crouchSpeed` (2,5 m/s, in ogni direzione). Con la mappa del dungeon in mano
  (SNZ-243, `map_toggle`, M) si cammina a `moveSpeed`, come sempre (la persona, 17/12/2026: «no la velocità resta la stessa»): `Gait.Map`, senza corsa, scatto, salto né attacchi (`MapHold`, `combat_map_in_hand`). Le
  capsule, quella che urta e quella che si colpisce, si abbassano subito e coi piedi fermi (`LowerableCapsule`); la loro forma è
  `resource_local_to_scene`, se no si abbasserebbero tutte le pedine insieme.
  **Ci si rialza solo dove c'è spazio**: a ogni passo `Headroom.CanRise` guarda la parte di corpo che chi è basso non occupa. Se non
  c'è, la richiesta resta, e ci si rialza appena fuori. Chi si trova in piedi con un ostacolo **sopra la testa** (rientrato, o tornato in
  vita, lì sotto) si abbassa da sé: lo dice `Headroom.IsClear`, con raggi che salgono dalla testa di chi è basso a quella di chi è in
  piedi; chi ha la testa dentro un muro pieno o una lastra non ci sta (SNZ-126). Ciò che sta di fianco non conta mai. Camminando in piedi
  sotto un ostacolo basso non si va: se dopo il passo ci si è finiti, si resta dov'era prima. Chi
  muore resta com'è caduto, e tornando in vita si rialza. Da bassi si attacca restando bassi. Non si salva: chi rientra è in piedi.
  Un ostacolo basso ha il sotto fra 1,5 e 1,75 m: quello della piazza campione, accanto alla casa, è a 1,6.
- **Scivolare** (SNZ-119): `crouch` mentre si corre davvero (`Pace.IsRunning`: almeno il 60 % della velocità comandata, coi piedi a terra) fa partire uno
  slancio invece di accovacciare. Va dove si stava correndo, e non si corregge; lo sguardo gira libero. Parte a
  1,1 volte la corsa **di quel personaggio** (`slideStartShare`) e frena piano fino a 0,3 (`slideEndShare`) in 0,8 s
  (`slideSeconds`): 4,5 m. Dalla fine, 0,5 s di attesa (`slideRestSeconds`): correre e basta porta più lontano. Chi preme e tiene giù durante l'attesa scivola
  appena può; un tocco solo non fa niente. Si è bassi da subito; alla fine ci si rialza, o si resta accovacciati se il comando è
  giù o sopra non c'è spazio. Finisce prima contro un muro (0,1 s senza avanzare) e per aria (0,05 s senza pavimento: si cade in
  piedi). Intanto non si colpisce (`FaceAim`); morire o essere riportati indietro dall'ospite la ferma; aprire una schermata no. Se nello stesso passo parte anche un colpo, vale il colpo.
  **Lo slancio è un pezzo a sé, anche per il dash (SNZ-113)**: `Impulse` (direzione bloccata, tempo, attesa) e `ImpulseShape` (quote
  della corsa, durata, attesa, con la distanza esatta, che non dipende dal passo). Uno nuovo vuole una voce in `ImpulseKind`, una
  forma in `MovementParameters` e in `MoveLimits.ShapeOf`, e chi lo fa partire, come `Slide`; rete e ospite ci sono già.
- **Scattare** (SNZ-113): `dash` (Q, o il pulsante a destra del controller: B, cerchio). Decide `Dash`, in Core. Va dove ci si sta muovendo, o in
  avanti da fermi, e non si corregge. La distanza è in proporzione alla corsa **di quel personaggio**: parte a 3,05 volte (`dashStartShare`) e
  frena fino a 0,3 (`dashEndShare`) in 0,3 s (`dashSeconds`): 4 m a 8 m/s. Poi 1 s di attesa (`dashRestSeconds`), e per 0,5 s si va al più
  al passo (`dashWalkSeconds`): ripeterlo appena si può dà in media il 97 % della corsa (il 94 % a 10 m/s, il 99,6 % a 6), alternato alle
  scivolate l'80 %. Chi cammina o va all'indietro invece ci guadagna: 6,8 m/s. I primi 0,15 s si schiva (`dashDodgeSeconds`, §6.1).
  **Da accovacciati** ci si rialza, se c'è spazio; se no niente. **Dalla scivolata** la si interrompe, in ogni direzione.
  **In aria** si può una volta per volo, in ogni suo punto e anche cadendo da un bordo: la quota resta quella (`Jump.Hold`), poi si cade con
  la velocità di chi salta (`Jump.Release`). Finché non si tocca terra niente altro dash e niente salto, nemmeno quello di grazia; il passo
  (`dashWalkSeconds`) conta da quando si atterra. Di corsa un salto passa 6,1 m, con lo scatto in volo fino a 11,5.
  **Durante un colpo** si può: il colpo è già dato. Intanto non si colpisce, non si salta e non ci si accovaccia; si beve. Vale anche se
  premuto un attimo prima (`jumpEarlySeconds`). Muri, ringhiere e personaggi fermano come sempre, e contro un muro finisce in 0,1 s; oltre un
  bordo si va avanti cadendo, anche se è basso: in un passo del dash il motore cerca il pavimento fino a mezzo metro sotto, per seguire le
  rampe, ma se lì sotto è in piano ci si attacca solo a quanto ci si attaccherebbe di corsa (`PlayerController.Walk`).
  **Le abilità** (SNZ-19, SNZ-20) chiamano `PlayerController.AskDash`, o danno a `Impulse` un'altra `ImpulseShape`.
  B nei menu è «indietro» (`ui_cancel`): il dash si legge dopo l'interfaccia, come il salto, quindi B che chiude una schermata non fa scattare.
  La pozione (`use_potion`) è passata da Q a R; sul controller resta la croce in su.
- **La camera di chi scatta** (SNZ-113): il perno parte con la velocità che aveva e raggiunge il corpo in un attimo (`DashSoftSeconds`, 0,06 s; al più
  0,8 m indietro), sempre dove il corpo è già passato e mai dentro un muro. Il corpo cambia passo di 400 mm in un fotogramma, la camera di
  100 sul piano e al più di 190 scendendo una scala.
- **Saltare** (SNZ-118): `jump` (Spazio, o il pulsante in basso del controller). Decide `Jump`, in Core; i numeri sono `jumpHeight` (1,1 m),
  `jumpEarlySeconds` (0,12 s), `jumpLateSeconds` (0,1 s) e `airAcceleration` (6 m/s²). La gravità è quella di sempre, quindi sul piano si
  sta in aria 0,77 s. Si tiene la velocità che si ha, qualunque sia quella del personaggio: 3,8 m camminando, 6,1 correndo. In aria la si
  corregge poco, mai oltre quella dello stacco (o il passo, per chi parte da fermo). Una pressione è un salto: vale anche se data un attimo prima
  di toccare terra o un attimo dopo il bordo, e tenerla giù non ripete. L'altezza è la stessa a ogni ritmo di passi. Contro un
  soffitto o un solaio (`GroundProbe`) si smette di salire. Un urto toglie velocità e non ne dà: la spinta con cui il motore rimette fuori da
  uno spigolo non si tiene. Chi per aria non scende davvero, perché è incastrato, finisce il salto e può rifarlo.
  **Da accovacciati** ci si rialza e si salta, se sopra c'è spazio; se no niente. **Dalla scivolata** la si interrompe, al più alla
  velocità della corsa: ripeterlo non porta più lontano che correre. In aria si attacca e si beve senza frenare, un colpo
  ricevuto non cambia il volo, chi muore cade dritto, e `crouch` non fa niente.
  Spazio e il pulsante in basso scelgono anche nei menu (`ui_accept`): il salto si legge in `_UnhandledInput`, dopo l'interfaccia, quindi
  la stessa pressione non fa tutte e due le cose, nemmeno se chiude il menu.
- **La camera di chi salta** (SNZ-118): in aria il perno segue in verticale con un ritardo morbido (`AirSoftSeconds`, 0,08 s; al più 0,5 m), così
  stacco e atterraggio non si sentono come colpi. Guardando in su da vicino a terra è il prato ad accorciare il braccio, come sempre.
- **Il corpo** guarda sempre verso il mirino, cioè dove guarda la camera (D-54), e cammina rispetto a lei: avanti,
  indietro e di lato. Colpendo si gira subito verso il punto sotto il mirino e ci resta per 0,4 s.
  Si disegna interpolato fra due passi della fisica, se no trema rispetto allo sfondo.
- **La camera di chi è accovacciato** (SNZ-112): il perno scende di 0,35 m (`CrouchDrop`) in 0,3 s, partendo e arrivando piano, e così
  risale. Se intanto c'è già un ostacolo sopra, il perno gli resta sotto con la sfera di sempre.
  **Sotto un'architrave** (SNZ-119) la pietra si mette fra la testa e la camera d'un tratto. Entrando, la camera guarda avanti già dalla
  testa abbassata; e se non basta, per chi è basso e per 1 s dopo, il braccio si accorcia a 10 m/s (`UnderSpeed`) invece di saltare. È un
  compromesso: per 3-4 fotogrammi a 60 al secondo (8 guardando a -60°) taglia la pietra. Vale solo per ciò che sta in alto e lascia libera la
  via all'altezza di chi è accovacciato: i muri, e tutto per chi sta in piedi, fermano la camera subito. Uscendo, la testa
  risale solo quando l'architrave non le coprirebbe più la camera: chi si ferma appena fuori la tiene bassa.
- **In prima persona dentro gli edifici** (SNZ-161): il flag `FirstPersonIndoors` di `third_person_camera.tscn`, **acceso** dal 15/12/2026: la
  persona l'ha approvata e la vuole «abilitata a prescindere». Vale nei tipi di luogo di `FirstPersonPlaces`, con le parole della riga `tipo` dei
  `.livello` (`campo_base`, `citta`, `edificio`; SNZ-165): nelle stanze dei dungeon, dove si combatte, si resta in terza persona anche sotto un soffitto
  (la persona, 15/12/2026). Lo dicono, entrando in un luogo, `GamePlaces` e i luoghi di prova (`LevelTrial`). Lì la camera guarda ogni decimo di secondo se è dentro: un tetto sopra la
  testa e un muro in almeno il 70% di 16 raggi attorno (per uscire, sotto il 60%). Dentro scivola in 0,45 s negli occhi, che vanno con la testa del modello:
  il proprio corpo si vede, la testa no, e scattando il corpo resta indietro quanto la camera. **Il passaggio** (SNZ-165): nel primo terzo il corpo sfuma,
  a metà, quando non si vede, la testa si chiude nel collo e il corpo va dove lo vuole la prima persona, nell'ultimo terzo ricompare; uscendo, lo stesso
  all'indietro. **L'ombra** resta intera: uno scheletro gemello (`HeadShadow`) copia la posa del corpo con la testa e porta copie delle sue mesh che fanno
  solo ombra, mentre le vere non ne fanno; i moduli sui socket (faccia, armi) restano come sono. **Mirando con l'arco** dentro si resta negli occhi, col
  campo visivo della prima persona: la camera da mira sopra la spalla serve a vedere oltre il corpo, e dagli occhi non serve. La vista frontale e chi è
  morto restano in terza persona. Solo presentazione, solo sul PC di chi gioca: agli altri arriva la pedina di sempre (la rete porta solo posizione,
  verso e stato del corpo), e i mercanti non si toccano. La mira parte dagli occhi. La controlla `test-citta` (`FirstPersonCheck`).
- **La vista frontale** (D-54, RF-106, SNZ-91): finché si tiene `camera_front_view` la camera è quella di sempre girata
  di 180° attorno al personaggio. Ci arriva ruotando, dalla parte della spalla, e torna per la stessa strada; perno,
  distanza, inclinazione e spalla non cambiano mai, solo un muro la avvicina, anche a metà giro. Lasciando o
  ripremendo a metà riparte da dov'è. Mouse e levetta la fanno orbitare, ma è uno scarto a parte: la direzione e
  l'inclinazione di chi gioca non cambiano, quindi si torna com'era, si cammina come prima e in rete non parte niente
  di diverso. Il corpo finisce il giro verso la mira, se lo stava facendo, e poi resta fermo, anche colpendo. Il mirino torna quando la camera è di nuovo dietro la
  spalla, perché intanto al centro dello schermo non c'è il bersaglio; **si colpisce lo stesso, davanti al personaggio**
  (SNZ-88): `TakeAim` e `AimPoint` partono sempre dalla spalla e dal verso della vista di sempre, calcolati come se il
  tasto non fosse premuto, quindi girare o orbitare non sposta il colpo. È l'unica mira, per ogni colpo. Finisce anche quando il puntatore torna libero.
- **Lo schema dei comandi** nelle Opzioni scorre dentro un'altezza fissa (SNZ-118), quindi un comando nuovo non allunga la schermata: con la
  rotella, con la barra o, quando ha il focus, con su e giù; in fondo il focus passa ai pulsanti.
- **Opzioni** (RF-102, `settings.json`, §8.2): sensibilità del mouse e della levetta (moltiplicatori da 0,25 a 3),
  asse verticale invertito, spalla di partenza. La pagina «Grafica» è in §7.6.
- **Da morti** (SNZ-88) la camera resta sul corpo e si può girare, e nient'altro: a vita zero il personaggio non cammina e non
  si gira, quindi agli altri va la direzione in cui è caduto; niente mirino né vista frontale, niente colpi, pozioni né oggetti da
  raccogliere, lasciare o indossare. Lo dice la vita del combattente (`PlayerCombat.IsDead`), mai l'animazione, e se torna sopra zero
  tutto riprende. La rinascita (SNZ-42, §6.1 «La morte») porta il personaggio accanto a un letto del campo base (`BedSpots`: la cella
  libera vicina al marcatore `letto`, uno per personaggio nell'ordine della partita); il corpo (`Corpse`, `scenes/gameplay/corpse.tscn`)
  è vestito come lui e sdraiato, e non si vede finché il personaggio è ancora lì a terra. Arrivando in un luogo parte
  alle spalle del personaggio.

**I segni di ciò che è fuori schermo** (RF-104, SNZ-94): un componente solo, `OffscreenMarks` (`gioco/src/UI/`), nella
scena del luogo dopo la camera e le pedine; `MarkPainter` li disegna. Quattro forme, che si distinguono senza il colore:

| Segno | Quando | Forma e posto |
|---|---|---|
| Compagno inquadrato | sempre, anche dietro un muro | nome e barra della vita sopra la testa |
| Compagno fuori schermo | dello stesso luogo | cerchio con la punta, nome e metri, sul bordo dalla sua parte; alle spalle in basso |
| Colpo subito | 1 s | un arco attorno al mirino dalla parte da cui arriva; alle spalle (oltre 120°) due archi larghi |
| Sta per colpire | finché lo dice chi attacca, e solo da fuori schermo | triangolo con l'esclamativo, sul bordo |

- **Accenderne uno**: `Show(tipo, punto o nodo da seguire, secondi)`, `ShowTowards` con una direzione, `Hide(nodo)`. Chi
  attacca (T-021) chiama `Show(MarkKind.Threat, sé stesso, i secondi della preparazione)` su ogni PC, anche se è inquadrato:
  quando serve lo decide il componente. I compagni li dice `ICompanionSight` (in partita `MatchCompanions`, dalle pedine).
- **I conti** sono in `Core/Rules/Characters`: `ScreenView` (dove cade un punto, da che parte sta, da dove arriva un colpo) e
  `ScreenBox` (il posto libero più vicino). Il bordo si conta dalla camera, quindi nella vista frontale vale ciò che si vede;
  il colpo si conta dal personaggio, rispetto a dove guarda la camera, e resta quello del punto da cui è partito. Il client
  quel punto ce l'ha già: il messaggio dice chi ha colpito, e i nemici sono entità.
- **Dove non stanno**: sul mirino (120 pixel di diametro a 1080 righe, in proporzione), sui riquadri dell'HUD e, compagni
  e avvisi, l'uno sull'altro. Gli archi dei colpi stanno fermi attorno al mirino e per quel secondo possono passare sopra un nome. Un riquadro fisso dell'HUD nuovo entra nel gruppo `hud_box` nella sua scena, e i segni gli girano attorno.
- Con una schermata aperta non ci sono. A regime un fotogramma non fa nascere oggetti, e un test lo controlla: i testi si
  rifanno solo quando cambia il metro o la lingua.

**I numeri del danno** (SNZ-225): `DamageNumbers` (`gioco/src/UI/`, `scenes/ui/damage_numbers.tscn`), nella scena del luogo dopo la camera.
Sopra chi è colpito compare il numero dei punti persi quando il colpo si vede arrivare (`BlowLanded`), sopra chi si cura i punti resi
(`CombatantHealed`, che pubblica l'effetto `heal`), e al posto del numero una parola per la parata perfetta e la schivata. Tipo e valore li
dà `Core/Rules/Combat/DamageNumber` dai fatti di chi decide: sul client il colpo e la schivata arrivano con `HealthUpdate`, e la cura si
ricava dalla vita che sale senza un colpo (`DamageNumber.HealIn`), quindi tutti vedono lo stesso numero dello stesso colpo e la rete non
cambia. `DamageNumberBoard` tiene i posti fissi, la salita, la dissolvenza (meno di un secondo) e le corsie: più colpi sullo stesso bersaglio
non stanno mai uno sull'altro. I colori sono i tipi `Damage*Label` del tema; la voce delle Opzioni li spegne (`damageNumbers`, §8.2). Un
colpo critico nelle regole non c'è ancora: quando ci sarà, il suo segno vorrà un dato in `HealthUpdate`.

**Il puntatore** (A-36): lo tiene **un solo** componente, `gioco/src/UI/PointerControl`; nessun altro tocca
`Input.MouseMode`. Il gioco lo prende se si è in partita, la finestra ha il fuoco e nessuna schermata è aperta;
in ogni altro caso è libero, il mirino sparisce e mouse e levetta non girano la camera. Il clic che chiude una
schermata o riprende la finestra non è un colpo. **Esc** o **Start** chiude la schermata aperta o, se non ce n'è,
apre il menu in partita (`GameMenu`, SNZ-93), che nasce la prima volta che serve: ciò che si costruisce entrando in scena
ritarda i primi stati al client che si unisce (`test-sync`). Chiudere la creazione del personaggio aperta sopra la partita di un
altro vuol dire uscire da quella partita, come il suo pulsante.

**La pausa** (A-36): in una partita senza porte aperte («Nuova partita», «Continua») il menu in partita ferma il
gioco; in una ospitata o unita non ferma niente, anche se non è entrato ancora nessuno. Le altre schermate
(inventario, negozio, baule) non fermano mai. È la pausa del motore (`SceneTree.Paused`): continuano solo i nodi con
`process_mode = 3` nella scena, cioè il menu, `PointerControl`, i segni (per sparire dietro al menu; il loro tempo è fermo), la camera (la vista frontale finisce e torna dietro la
spalla anche col gioco fermo) e `PlayerCombat`, che segue il grilletto ma col menu aperto non colpisce. Un nodo nuovo che
fa passare il tempo del gioco non deve averlo. La pausa c'è solo senza sessione, quindi la rete non si ferma mai.

**Uscire** (SNZ-93): «Torna al menu principale», «Esci dal gioco» e la X della finestra passano dallo stesso
salvataggio (`Main.SaveCampaign`); la X non chiede conferma e chiude anche se il salvataggio non riesce, il menu invece lo
dice e chiede. Chi ospita chiude la sessione, che salva anche i membri (§6.6). Il client manda l'ultimo rapporto e
aspetta 0,25 s prima di chiudere: se rapporto e chiusura arrivano all'ospite nello stesso fotogramma, il motore scarta il
rapporto. Una richiesta di oggetto ancora in viaggio la decide l'ospite, che ha gli inventari veri (§6.5).
Il processo si chiude solo da `GameExit.Quit` (`Boot/`), gioco e prove: prima libera gli oggetti Godot che il C# ha
lasciato, perché il finalizzatore di .NET non ci passi mentre il motore si smonta. Una scena che si apre più volte si istanzia con
`GameScenes.Instantiate` (`Boot/`), mai con `GD.Load`, che a ogni apertura abbandona il suo involucro C#: se il
motore riprende la scena fra la raccolta e il finalizzatore perde la maniglia («Handle is not initialized», SNZ-92).

**Input**: azioni della `InputMap` definite in `project.godot`, ognuna con tasto e comando del controller;
il dispositivo attivo è l'ultimo usato (cambio a caldo, T-004). Il mouse e la levetta destra girano la camera;
attacco: clic sinistro o grilletto destro; cambio di spalla (`camera_swap_shoulder`): Tab o dorsale sinistro;
vista frontale (`camera_front_view`), tenuta premuta: V o il dorsale destro (la croce a sinistra fino alla SNZ-220); estrarre e
riporre le armi (`draw_weapon`, §7.4): X o il pulsante Y (la croce in giù fino alla SNZ-220); il **rombo delle scorciatoie** (SNZ-220,
`quick_up`, `quick_right`, `quick_down`, `quick_left`, al posto di `use_potion`): i tasti 1-4 o la croce direzionale, su, destra, giù,
sinistra; le regole in `QuickSlots` (`Sanzen.Core.Rules.Combat`), il rombo sistemato da ogni personaggio in `settings.json` (§8.2),
perché è di chi gioca su quel PC: non passa per la rete; usarlo sul client chiede all'ospite la pozione del posto, col suo nome
(protocollo 29); alzare lo scudo (`shield`, tenuto, SNZ-190, §7.4 «Lo scudo»): tasto destro
del mouse o grilletto sinistro, e solo per la classe che ha `guard`; accovacciarsi (`crouch`): Ctrl o la pressione della levetta destra; saltare (`jump`): Spazio o il pulsante in basso (A, croce);
menu: Esc o Start. Un'**interazione** (baule, letto, mercante, portale, corpo, nodo) resta a portata, avvicinandosi:
se a portata ce n'è più d'una, vale la più vicina al centro dello schermo, e lo stesso nome compare nell'invito.
Dalla SNZ-30: la portata è `interaction.reach` (3 m, dal petto del personaggio, nello spazio), la scelta è di
`Rules/World/InteractionChoice`, l'invito (`InteractionInvite`) è solo del personaggio di questo PC e non c'è con una
schermata aperta né da morti; si usa con `interact`: E o il pulsante X del controller (a sinistra). Ciò che usarla cambia nella
partita lo decide l'ospite; parlare con un mercante non cambia niente (il negozio è della T-032).
Dalla SNZ-43 sono posti dell'invito anche le **pile a terra** e i **corpi** a portata di raccolta (`inventory.pickUpDistance`, come li dice
`MatchItems.InReach`): `ItemsInReach` mette su ogni entità il suo posto, che `InteractionInvite.Nearby` offre insieme a quelli del luogo.
Su una pila `interact` la raccoglie con la stessa richiesta della schermata (`IItemExchange.PickUp`, decide l'ospite); su un corpo apre la
schermata dell'inventario sulla sua lista (`InventoryScreen.OpenCorpse`). Gli inviti nell'albero che possono agire scelgono insieme, fra
tutti i loro posti, con la stessa regola, ognuno alla portata del suo invito (`InteractionChoice.Pick` con una portata per posto: si
raccoglie a `interaction.reach`, si rianima a `knockout.rescueReach`): uno solo invita, e `interact` usa solo quello. Da KO l'invito
delle pile e dei corpi tace, la schermata dell'inventario non li elenca (`MatchItems.OwnIsDown`) e l'ospite non fa né raccogliere
né frugare (SNZ-203).
Dalla SNZ-217 l'invito è piccolo, a destra del mirino, col **simbolo del tasto**: il primo comando di `interact` nella mappa dei comandi
per il dispositivo usato per ultimo (`ControlScheme.Glyph`: E con tastiera e mouse, il nome corto del pulsante, `controls.glyph.…`, col
controller). Con più cose a portata è un **elenco** (`Rules/World/InteractionMenu`, uno per PC, comune agli inviti che scelgono insieme):
le righe vanno dalla più vicina al centro dello schermo, la scelta di partenza è la prima, cioè quella di `InteractionChoice`; la
rotellina o la croce su e giù (`interact_previous`, `interact_next`) la spostano, girando agli estremi, e resta sulla stessa cosa finché
è a portata, anche se la camera gira. Finché l'elenco è aperto l'invito le prende in `_Input`: non arrivano al rombo né a chi un domani
userà la rotellina (zoom, armi). Se ne vedono al più `rows` righe; misure e aspetto nel tema (`InviteList`, `InviteRow`,
`InviteRowChosen`, `InviteText`, `InviteTextChosen`, `InviteKey`). Lo mostra l'invito a cui appartiene la scelta, e `interact` usa
quella. Un invito nuovo (per esempio «Fruga» sui corpi dei nemici) è un posto in più fra quelli offerti, senza altro da fare.

#### Il tema «Forgia» (SNZ-75)

L'interfaccia di tutto il gioco veste un tema solo, «Forgia» (la direzione A di SNZ-194, scelta dalla persona il 16/12/2026):
ferro battuto con bordi smussati e luce di brace, titoli in Cinzel, testo in Alegreya Sans, il codice d'invito in JetBrains Mono.
È `gioco/scenes/ui/forgia/tema.tres`, il tema del progetto (`project.godot`, `gui/theme/custom`), scritto da
`prova/genera_tema_forgia.py`: chi lo ritocca a mano riporta il ritocco nel generatore. Accanto, lo sfondo del menu, del
caricamento e della schermata degli errori (`sfondo.tscn`) e il mirino (`mirino.tscn`, nella camera).

- **Lo schermo di base** è 1920 × 1080, `canvas_items`, `expand`: a 1280 × 720 e a 2560 × 1440 l'interfaccia scala tutta insieme.
  Le misure nelle scene sono in pixel di quello schermo; **nessun testo sotto 24 px** (il generatore lo rifiuta).
- **Le scene non ritoccano colori né misure dei caratteri** (`theme_override_colors`, `theme_override_font_sizes`): scelgono un
  tipo del tema con `theme_type_variation`. Testi: `TitleLabel`, `HeaderLabel`, `SubheaderLabel`, `ValueLabel`, `ErrorLabel`,
  `WarningLabel`, `SmallLabel`, `CodeLabel`, `HudLabel`, `BannerLabel`, `InviteLabel` (il «Lotto libero»), `LoadingLabel`; l'invito
  d'interazione (SNZ-217): `InviteList`, `InviteRow`, `InviteRowChosen`, `InviteText`, `InviteTextChosen`, `InviteKey`; pannelli: `MenuFrame` (la
  cornice dietro al menu principale, `UI/MenuFrame`), `InventoryPanel`, `HudFrame`, `ForgeBand`; barre e tasti: `HealthBar`,
  `SlotButton`, `PotionSlot`; le cornici del grado degli oggetti (SNZ-272): `ItemGradeCommon` (vuota), `ItemGradeGood`, `ItemGradeFine`,
  `ItemGradeMasterwork`; i numeri del danno (SNZ-225, `DamageNumbers`): `DamageEnemyLabel`, `DamageAllyLabel`, `DamageHealLabel`,
  `DamageParryLabel`, `DamageDodgeLabel`. I segni dei compagni (`MarkPainter`) leggono colori e misure dal tipo `MarkPainter`. Le costanti di
  impaginazione (`separation`, margini) restano nelle scene.
- **I controlli**: tasti coi cinque stati (normale, sopra, premuto o acceso, disattivato, focus), `OptionButton` con la sua
  tendina (`PopupMenu`), `CheckBox` e `CheckButton` (icone `GradientTexture2D` a fasce nette, di testo), schede (`TabContainer`,
  `TabBar`), campi di testo, cursori e barre di scorrimento. Il focus è un bordo color brace che si vede col controller.
- Le scene della creazione del salvataggio e del personaggio (SNZ-195) vestono il tema come le altre: titolo `HeaderLabel`, nome dei
  riquadri `SubheaderLabel`, voce scelta `ValueLabel`, suggerimento `SmallLabel`, errore `WarningLabel`.

Lo prova `strumenti/test-interfaccia` (livello 2, `ForgeThemeCheck`); con `-Catture` ridipinge ogni schermata di oggi e il
campionario dei controlli in `build/da-guardare/forgia/` (`UiPicture`, senza finestra).

### 7.4 I modelli: Blockbench, formato `.bbmodel` (A-28 … A-31)

Personaggi, nemici, moduli, oggetti e pezzi d'ambiente sono modelli **Blockbench** (`.bbmodel`, JSON) con
le texture in PNG separati. Un importatore nostro li trasforma in scene Godot: niente glTF, nessun file
generato nel repository. Il cammino della scelta è in `docs/proposte/BLOCKBENCH.md`; **vale questa sezione**.

**Dove stanno e come si chiamano**

```
gioco/asset/modelli/            una cartella sola, senza sottocartelle
├─ base.bbmodel · base.png      corpo comune: scheletro, giunture, locator dei socket
├─ <specie>[_<parte>].bbmodel   personaggi, nemici, NPC
├─ mod_<parte>_<nome>.bbmodel   un modulo per file, con l'origine sul punto del socket
├─ abito_<parte>_<nome>.bbmodel vestiti e capelli, con le ossa del corpo base (SNZ-121)
├─ amb_<pezzo>[_rotto].bbmodel  pezzi d'ambiente e oggetti; `_rotto` è il secondo aspetto (T-006, T-034)
├─ tavolozza.json               i colori ammessi nelle texture (dalla T-063)
└─ *.import                     testo, scritti da Godot: si versionano, come `testi.csv.import`
```

- Nomi `^[a-z][a-z0-9_]*$`. Le **ossa** (i gruppi) in inglese, come nello scheletro di `base.bbmodel`:
  `pelvis`, `torso`, `head`, `upper_arm`, `forearm`, `hand`, `thigh`, `shin`, `foot`; i **cubi** in
  italiano, mai col nome di un osso; i **locator** `socket_<nome>`; le giunture `giunto_<nome>`.
- Un nome è unico nel file. Il lato è il suffisso `_l` / `_r` per ossa, cubi, giunti **e locator** (non
  `_sx`/`_dx`): sinistra e destra **del personaggio**.
- Lo scheletro comune si ripete con gli stessi nomi e gli stessi padri in ogni personaggio; cambiano solo
  le posizioni dei pivot. Ossa in più (coda, ali) sono figlie di ossa comuni.

**Scala e assi**

- **1 unità di Blockbench = 1 texel = 1/16 m** (A-11 riletta). Il corpo base è alto 36 unità (2,25 m) e la
  sua scena `visual` lo scala a 0,75 (1,69 m). Un pezzo d'ambiente sta in celle da 16 unità, con x e z da
  −8 a 8 attorno all'origine e il piano d'appoggio a y = 0.
- **Nessuna conversione di assi.** Blockbench e Godot sono entrambi destrorsi con y in alto; il modello
  guarda **−Z**, che è il davanti di un nodo Godot (`-Basis.Z`, come `Facing` e `TargetFinder`): il
  sinistro `_l` sta a −x e il destro a +x in tutti e due. L'importatore divide per 16 e basta: niente
  specchi, niente mezzi giri, e nessuna scena `visual` ruota il modello per raddrizzarlo.
- **Rotazioni**: gradi `[x, y, z]`, applicate attorno all'`origin` nell'ordine x, poi y, poi z (matrice
  `Rz·Ry·Rx`). Vale per cubi, gruppi e locator. Prova di riferimento: `[90, 90, 0]` porta (0,1,0) in
  (1,0,0). Nel file `from`, `to`, `origin` e la `position` dei locator sono **assoluti**, in unità, prima
  delle rotazioni degli antenati: la posizione locale di un osso è `origin − origin del padre`.

**Il sottoinsieme ammesso.** Due controlli con due compiti: l'**importatore** rifiuta ciò che non saprebbe
mostrare giusto; **`strumenti/verifica_modelli`** (T-063) ciò che si vede ma non deve entrare nel repository.

| Cosa | L'importatore |
|---|---|
| `meta.format_version` | Accetta `"5.0"`; un'altra versione è un errore. Si allarga con una card e un file campione |
| `meta.model_format` | Accetta `"free"` |
| Elementi `cube`, `locator`, gruppi | Letti. Ogni altro tipo (mesh, null object…) è un errore, come un nome ripetuto o assente, o il nome di un osso o di un locator con un carattere che Godot toglie dai nodi (`. : @ / " %`) |
| Cubi | `from < to` su ogni asse; `origin`, `rotation`. Errore: `inflate` ≠ 0, `rescale` vero, `mirror_uv` vero |
| Facce | Vale `faces.<lato>.uv`, per i cubi in `box_uv` e per quelli a UV per faccia (`uv_offset` non si legge). Errore: un lato che manca, `rotation` ≠ 0, una texture non assegnata, `uv` senza 4 numeri. `texture: null` = faccia non disegnata |
| Gruppi | Ogni cubo e ogni locator sta in un gruppo: un elemento alla radice è un errore, come un gruppo dell'`outliner` che non è in `groups` |
| Texture | Solo `relative_path`, un nome di file `.png` accanto al modello: cartelle o file assente sono errori, come la misura delle UV che manca (`uv_width`/`uv_height`, o `resolution`). `source` e `path` **si ignorano**: Blockbench desktop riscrive `source` a ogni salvataggio e la persona deve vedere subito il suo ritocco; li ferma `verifica_modelli` |
| `export: false` | L'elemento non entra nella scena |
| `animations` | Lette (SNZ-88): rotazione e posizione delle ossa, chiavi `linear` e `step`. Errore, con animazione e osso: un'altra interpolazione, la scala, un'espressione al posto di un numero, un gruppo che non c'è, un nome ripetuto o assente, `loop` diverso da `once`, `hold` e `loop`; e animazioni in un modello con un gruppo solo |
| Testi | Un nome, una chiave o un altro testo con un carattere Unicode spezzato (`\ud800` spaiato) è un errore, ovunque sia |
| Campi sconosciuti | Ignorati (stato dell'editor, `ai_used`, `ai_agents`…) |

**Ciò che ferma `verifica_modelli`.** Prima di tutto ciò che rifiuta l'importatore; poi:

- **il testo**: `source` ovunque nel file, `path` non vuoto; lo stato dell'editor (`selected`, `isOpen`, `_static`
  nei gruppi e nell'`outliner`, e `children` nell'elenco `groups`: nell'`outliner` è la gerarchia, e resta); un file
  che non è in **forma canonica**: UTF-8 senza BOM, tabulazioni, LF, una voce per riga, chiavi in ordine alfabetico
  (per codice: maiuscole, `_`, minuscole), numeri e testi com'erano scritti, niente a capo in fondo;
- **i nomi** di file, ossa, cubi e locator come qui sopra; il nome di un osso comune è vietato ai cubi anche senza il
  lato (`hand`). Che la texture porti il nome del suo modello lo guarda la review;
- **le misure**: lati interi; `from`, `origin` e `position` a multipli di 0,5; ogni faccia copre tanti texel **del PNG
  vero** quante unità misura; un `giunto_*` ha il centro, ruotato, sul pivot del suo osso. **Solo i modelli `mod_faccia_*`
  hanno 2 texel per unità, su tutte le facce; ogni altro modello ne ha 1** (SNZ-146: a 1 le espressioni non si distinguono).
  La regola è in `ModelRules.CheckTexels` (SNZ-147);
- **lo scheletro**: un osso col nome di uno comune ha lo stesso padre che in `base.bbmodel` (nessuno, per `pelvis`);
- **lo sfarfallio**: due cubi non ruotati, con le stesse ossa ruotate sopra, con due facce disegnate sullo stesso
  piano, dallo stesso verso e sovrapposte. Che si compenetrino va bene;
- **le animazioni**: un nome fuori dalla forma, e una piega oltre i limiti («Le animazioni», sotto) a un campione qualsiasi;
- **i PNG**: i limiti di «Texture e materiali», e un PNG che nessun modello cita. Un PNG interlacciato, o coi dati rotti (CRC,
  somma di zlib), si rifiuta; di un pixel trasparente il colore non conta;
- **la cartella**: solo i file dell'elenco qui sopra, senza sottocartelle.

Un elemento con `export: false` non entra nella scena: se ne guarda solo il testo. `tavolozza.json` ha la forma
`{ "colors": [ { "color": "#rrggbb", "name": "…" } ] }`, in minuscolo e senza ripetizioni.

**Chi fa che cosa**

- `Sanzen.Core/Models/` (puro, provato con `dotnet test`): `BlockModelReader.Read(fileName, json, textureExists)` dà il
  `BlockModel` (ossa col padre prima dei figli, cubi, locator, texture) o **tutti** i problemi insieme,
  ognuno con file, elemento (nome, o uuid se non ne ha) e motivo. `ModelMeshBuilder.Build(model)` dà, per
  ogni texture usata, gli array pronti: posizioni in metri nello spazio del modello, normali, UV 0-1,
  indici, 4 ossa e 4 pesi per vertice. `ModelFolderVerifier.Verify(files)` dà i problemi di `verifica_modelli` e
  `BbmodelText.Correct` il testo di `--correggi`. Niente Godot e niente accesso ai file. Anche il verso dei
  triangoli si decide qui: **orario visto da fuori**, come vuole Godot.
- `gioco/addons/sanzen_modelli/` (`plugin.cfg`, `BbmodelPlugin`, `BbmodelImporter`; C# sotto `#if TOOLS`,
  abilitato in `project.godot`): un `EditorImportPlugin` che legge il file, chiama Core e traduce gli array
  in nodi. Nessuna regola di geometria qui. Sta in `addons/` perché Godot cerca i plugin solo lì.
  `_GetImportOrder` viene dopo le texture, `_CanImportThreaded` è falso, e `_GetFormatVersion` si alza a
  ogni cambio del risultato, se no le cartelle `.godot/` già piene tengono la scena vecchia.
- **Col numero nuovo dell'importatore si consegnano anche i `.bbmodel.import` aggiornati** da `strumenti/import`, quelli
  del gioco e quelli dei campioni: un test di livello 1 ferma chi li dimentica.

**La scena prodotta** (`PackedScene`, in `gioco/.godot/imported/`, mai versionata)

```
Node3D                          modello con più di un gruppo
├─ Skeleton3D                   un osso per gruppo: nome, padre, riposo = (origin − origin del padre)/16 e rotazione
│  ├─ Mesh (MeshInstance3D)     una mesh sola con Skin dai riposi; una superficie per texture
│  └─ Attach_<osso> (BoneAttachment3D)      solo per le ossa con locator
│     └─ socket_<nome> (Marker3D)
└─ AnimationPlayer              solo se il file ha animazioni

Node3D                          modello con un gruppo solo (moduli, pezzi d'ambiente, oggetti): statico
├─ Mesh (MeshInstance3D)        nessuno scheletro: è la mesh che i luoghi disegnano a blocchi (§7.5)
└─ socket_<nome> (Marker3D)
```

- Ogni `Marker3D` ha il nome unico nella scena: si prende con `%socket_naso` dalla radice del modello, che
  abbia lo scheletro o no. Un modulo lo monta `ModularRig` (qui sotto); un'arma si aggiunge come figlio del marker.
- **Pesi**: ogni cubo è rigido, al 100 % sull'osso del suo gruppo. Fanno eccezione i `giunto_*`.
- **Collisioni**: l'importatore non ne crea. Personaggi e nemici hanno la capsula della loro scena, un
  pezzo d'ambiente un box per cella.
- Le scene di gioco non istanziano un `.bbmodel` da sole: passano da `gioco/scenes/visual/<visual>.tscn`,
  dove stanno la scala e il montaggio.

**I moduli e la tinta** (T-065). Uno solo li applica: `ModularRig` (`gioco/src/Gameplay/`), la radice della scena
`visual`, col corpo nel figlio `Model`. `base_body.tscn` lo è già, senza moduli.

- `Modules`, nella scena: nome intero del socket → scena del modulo (`"socket_naso"` → `mod_naso_….bbmodel`). Lo stesso
  modulo può stare su più socket. Mentre si gioca `Mount(socket, modulo)` toglie il modulo di prima e mette il nuovo;
  con `null` lo toglie soltanto. Gli altri nodi sul socket (un'arma) restano. `Mount` vale anche prima che il nodo entri
  nella scena, e vince su `Modules` per quel socket.
- `Tint`, nella scena o dal codice prima che il nodo entri nella scena: `"#cb9989"` → `"#789550"`, colori esatti in
  minuscolo, cambiati tutti insieme. Cambia una copia della texture di quel personaggio: gli altri restano com'erano.
  Vale per il corpo e per ogni modulo, montato prima o dopo. Cambiata mentre si gioca, si applica con `Assemble()`.
- **Errori**: un socket che non esiste (gli altri moduli si montano), un testo che non è un colore e un colore che non
  c'è nella texture **del corpo** (la tinta non si applica). I moduli di pelle ripetono i toni del corpo; un modulo che
  non ne ha, come un elmo o un occhio, non è un errore. `strumenti/test-game` controlla così tutte le scene `visual`.

**I vestiti e l'aspetto** (SNZ-121). Un personaggio è il corpo base con la tinta della pelle e, addosso, capelli, parte
sopra, parte sotto e scarpe, ognuno col suo colore: nove scelte (`CharacterAppearance`). Che cosa c'è da scegliere lo dicono
`vestiti.json` e `tinte.json` (§8.1). Il vestito è una mesh in più sullo scheletro del corpo, legata alle ossa **per nome**:
segue ogni animazione senza codice, e sfuma col corpo quando la camera è addosso. Uno solo veste tutti: `Wardrobe`
(`gioco/src/Gameplay/`), dentro `ModularRig`. Prepara modelli e texture tinte all'avvio, prima del menu; giocando non crea
texture, e i personaggi con la stessa tinta dividono lo stesso materiale (`TintCache`). Lo usano l'anteprima della creazione
(`UI/AppearancePicker`), il personaggio di questo PC (`Main.BindLocal`) e le pedine degli altri (`MatchSync`, dall'elenco dei
presenti). **Un aspetto che manca, rovinato o di un vestito che non c'è diventa tutto quello di partenza**
(`Appearances.OrStarting`), senza errori: vale per un salvataggio, per un client e per l'ospite.

**I capelli lunghi cadono** (SNZ-145). Treccia, due trecce, coda alta, lunghi, mezza coda e dreadlock hanno ossa loro, `hair_<pezzo>_<n>`, in fila sotto
`head` coi perni dall'attaccatura in giù; l'ultima è la punta e non porta cubi. Le altre capigliature restano tutte in `head`.
- **Dove vivono**: nel modello della capigliatura. `Wardrobe` le aggiunge allo scheletro di chi la mette, quando la mette: il corpo base, le animazioni e chi non ha
  capelli lunghi restano con le 15 ossa di sempre, e ogni capigliatura ne ha quante gliene servono. Stanno nello scheletro del corpo, e non in uno loro come la
  faccia, perché le capsule contro cui si appoggiano seguono busto e braccia. Cambiando capelli le ossa con lo stesso nome si riusano.
- **Chi le muove**: lo `SpringBoneSimulator3D` di Godot, nella scena `scenes/gameplay/hair_motion.tscn` con le regolazioni e le sue forme (testa, bacino, orlo della
  tunica, braccia, il piano della schiena, il pavimento), larghe quanto il vestito più largo. Ogni ciocca sta discosta di quanto è spessa, letto dalla sua mesh. `HairMotion`
  aggiunge tre cose: la posa a cui tornano è quella disegnata, **a piombo** comunque si pieghi la testa (da fermi sono uguali al modello, e la gravità delle molle non
  serve), ma chi si china li ha **aperti sopra la schiena** e sopra l'orlo della tunica; la velocità che sentono ha un tetto (`MostSpeed`), così in un dash non partono per
  aria, di lato ne sentono un terzo e all'indietro niente (finirebbero nelle braccia e nella schiena), e oltre 40 m/s (viaggio, rinascita) ripartono da fermi; chi è a terra
  li ha stesi sul pavimento.
- **Il costo**: oltre `face.visibleDistance` (20 m) le molle si fermano e i capelli restano a piombo; dietro la camera o nascosti niente. Nessuna allocazione a fotogramma, niente rete.
  Con 4 personaggi coi capelli lunghi vicini sono circa 0,05 ms a fotogramma nel gioco esportato: 7 µs di `HairMotion`, 42 di molle.
- **Due trappole di Godot**: `position_offset` e `rotation_offset` di una forma **si perdono nel gioco esportato** (la scena si salva senza uno scheletro, e le forme finiscono tutte
  sui perni): dove sta una forma sul suo osso lo dice la sua `transform` nella scena, in unità / 16, e `HairMotion` lo riporta; una forma senza è un errore all'avvio. `strumenti/build` lo guarda
  nell'eseguibile (`World/HairSample`, dentro `--style-samples-check`): una pedina coi lunghi e una coi dreadlock si accovacciano, le molle girano, e fallisce se una forma non sta
  dov'è nella scena o una punta entra nella schiena. E il corpo è in
  scala 0,75: gli spostamenti vanno scalati, raggi e altezze no.
- **La prova** (`test/HairCheck.cs`): ogni capigliatura lunga, blocco per blocco, contro il corpo e **tutti i vestiti insieme**: fermo, accovacciato (anche in cammino, girandosi e
  in partita), di corsa, di lato e indietro, nel salto, nel dash, in scivolata, girandosi di scatto e da morto. Al più 0,3 unità dentro, mai staccata dall'attaccatura, al più 65° da
  com'è da ferma. Due eccezioni: la mezza coda, disegnata già 0,35 dentro il petto della camicia (0,36), e partendo di lato, dove il busto gira di 70° in un attimo (0,5).

**I capelli e i pezzi della classe** (SNZ-153). Le ciocche si appoggiano anche a ciò che la classe ha addosso.
- **Le forme le dichiara la scena della classe**, nel nodo `HairSupports` sotto la radice: capsule, sfere e piani di Godot (`SpringBoneCollision*3D`), ognuno col suo `bone_name` e con
  la sua `transform` sull'osso, in unità / 16 (mai `position_offset`: nell'esportato si perde). `ClassOutfits` le dà a `HairMotion` quando la classe si indossa e le toglie quando cambia; una forma senza
  osso o senza posto è un errore all'avvio. Chi non ha classe ha solo quelle del corpo. Quando non c'è posto per tutte, vince il tronco, poi la classe, poi le braccia.
- **Le capigliature ferme non si toccano**: si fa posto nei pezzi. Dietro il busto armatura, tracolla e collare arrivano a z = 3 (le ciocche cominciano a 3,5) e il collare a y = 26,5;
  gli spallacci cominciano a 7,5 unità dal mezzo.
- **La faretra è appoggiata alla schiena** e i capelli le cadono sopra: da z = 1,5, un'unità dentro i vestiti, a 4,5, dietro la spalla destra e inclinata di 37°. Così la bocca sta sotto i capelli
  fermi sulla testa (y 25,5), le penne escono oltre di loro e il gomito, che correndo va indietro, la sfiora e basta (0,8 unità; 1 nello scatto). Le forme sono due: `Quiver`, stretta come lei, e
  `OverQuiver`, una capsula di traverso che alza le ciocche larghe, perché le molle sentono solo l'osso in mezzo: lunghi e dreadlock da fermi se ne stanno fuori di 10-14°.
- **Niente resta staccato dal corpo** (`HairCheck.NothingIsDetached`): ogni pezzo di una classe arriva a meno di 0,5 unità dal corpo vestito, o tocca un pezzo che ci poggia e che non è più piccolo
  di lui. Fa eccezione lo scudo, tenuto dalla sua imbracciatura.
- **La prova** (`HairCheck`, `WithEveryClass`): le 16 capigliature coi pezzi di ogni classe, in tutti i movimenti di sopra e colpendo. Da fermi al più 0,3 unità. Muovendosi restano, per qualche
  istante, nella faretra e nelle penne: la punta dei capelli all'indietro 0,7, accovacciati; dreadlock 0,5, due trecce e mezza coda 0,5, caschetto 0,4, lunghi 0,3, mossi 0,2, le altre niente; negli altri pezzi la
  chioma dei lunghi nella tracolla e nella gorgiera 0,85, due trecce contro gli spallacci 0,6 e fino a 1,5 negli spallacci e nel collare davanti, in salto, scivolata, dash, colpo e da morti: lì il braccio alzato o la testa
  piegata portano lo spallaccio anche nella testa senza capelli, e si toglie solo cambiando le animazioni. Nell'eseguibile lo guarda `World/HairSample`: lunghi col guerriero, dreadlock con l'arciere. `genera_classi.py --misure`, che guarda
  solo ciò che si vede, dà ancora un passaggio ed esce con 1: la punta sinistra dei mossi nello spallaccio del guerriero, 0,8 in corsa, 1,4 in scivolata e nel dash, 2,0 nel dash indietro. Segnala anche il collare sulla piastra e sulla tracolla dietro, che
  ci poggia sopra, e un moncone del fazzoletto del gilet sotto la sciarpa. Le ciocche con le ossa loro, contro la faretra, le stampa e basta: lì stanno ferme con la testa.

**Barbe e baffi** (SNZ-151). La parte `beard` dell'aspetto: una riga di `vestiti.json` per barba, la prima (`beard_none`) è nessuna. `abito_capelli_barba_<nome>` e
`abito_capelli_baffi_<nome>` si portano **insieme** a qualunque capigliatura, e ne prendono la tinta: un colore loro non c'è (`dye` nella riga non conta, ma deve essere dei capelli).
Toglierne, aggiungerne o cambiarne una è la riga, il suo testo e il modello: le prove le leggono dai dati.
- **Il materiale è quello dei capelli**, se no sarebbe il nono: le righe da 40 a 63 di ogni texture di capelli sono uguali (`striscia_barbe`), e una barba prende i texel solo da lì. `Wardrobe`
  le dà il materiale tinto della capigliatura; a chi è senza capelli resta il suo, `abito_capelli_barbe.png`, tinto uguale. Una capigliatura nuova sta nelle prime 40 righe.
- **La bocca resta libera**: fra x −1,5 e 1,5 e y 28,5 e 30 niente davanti; i baffi sono un listello girato fra naso e bocca. La basetta sale a y = 33,5, sotto ogni capigliatura.
- **Ciò che pende sotto il mento** nelle due barbe lunghe sta nelle ossa `hair_beard_<n>`, e lo muove la stessa `HairMotion` dei capelli, a specchio: si appoggia al piano `Chest` di
  `hair_motion.tscn` (z = −4, il laccio del gilet), e chi si piega indietro ce l'ha stesa sul petto. Un piano voltato in avanti lo sentono solo le barbe, uno voltato indietro solo i capelli. Ogni classe dichiara il suo in `HairSupports/Chest`: −5 il guerriero, per la piastra, e l'arciere, per la tracolla. Le forme di ogni pezzo sono elencate una per una: di più esclusioni Godot ne segue una sola.
- **L'acciaio del petto sta sotto il mento**: la piastra davanti finisce a y = 24 e la gorgiera c'è solo dietro. Fino a 27,5 se ne vedevano 3,1 unità quadre fra le treccine della barba intrecciata,
  2,8 accovacciati; ora 0,5 e 0,25, due fessure accanto al primo anello (`Worn.SteelInBeard`, di fronte; al più 0,5). Le altre barbe 0.
- **La prova** (`HairCheck`): ogni barba in tutti i movimenti, senza classe e con ognuna. Ciò che cade, da fermi: 0 nel corpo e 0,6 nella sciarpa dell'arciere, che resta dietro.
  Muovendosi: 0,5 nel busto vestito, 0,7 nei pezzi della classe, 1,3 nella corazza in scivolata, dove il mento è chino sul petto. Braccia e ginocchia le passano attraverso per un istante, fino a 1,5: l'avambraccio
  partendo di lato e colpendo, la coscia in scivolata. Ciò che è fermo sulla testa è com'è disegnato: 0,5 nel colletto (1 il pizzetto nel fazzoletto del gilet, 1,3 nella sciarpa), e
  fino a 1,5 muovendosi. Nell'eseguibile lo guarda `World/HairSample`: ogni barba lunga, avanti e indietro, senza classe, col guerriero e con l'arciere.

*Guida per chi modella un vestito.* I primi (SNZ-120) e gli altri (SNZ-164: farsetto, casacca, grembiule, calzoni a sbuffo, sandali, scarponcini) li fa `prova/genera_vestiti.py`, con le sue stoffe (panno, cuoio, maglia, fasce, pieghe, trapunta)
e i suoi pezzi comuni (`gambe`, `vita`, `busto`): da lì si copia. Chi ne ritocca uno in Blockbench lo toglie prima da `VESTITI` nello script, che
se no lo riscrive.

1. **File**: `gioco/asset/modelli/abito_<parte>_<nome>.bbmodel` e il suo PNG, con `<parte>` `capelli`, `sopra`, `sotto` o
   `scarpe`. Un file per vestito, una texture di **64 × 64** o meno, sfondo trasparente.
2. **Ossa**: si parte da una copia di `base.bbmodel` e si cancellano i cubi, i locator e la texture, **lasciando tutti i 15
   gruppi** col loro nome, posto e pivot, anche quelli vuoti. Niente ossa in più (solo i capelli lunghi: `hair_<pezzo>_<n>`, vedi sopra; nello script, `Vestito.catena`), niente animazioni, niente socket.
3. **Cubi**: ognuno nel gruppo dell'osso che deve seguire. Capelli in `head`; busto in `torso`; spalla e manica in
   `upper_arm_*`, sotto il gomito in `forearm_*`; vita e falda in `pelvis`; gamba in `thigh_*` e `shin_*`; scarpa in `foot_*`.
   Dove il vestito passa su un gomito, un polso o un ginocchio ci vuole il suo `giunto_gomito_*`, `giunto_polso_*` o
   `giunto_ginocchio_*`, nel gruppo del figlio e centrato sul pivot, come nel corpo («Le giunture pesate»).
4. **Misure**: un guscio **più largo del corpo di almeno 0,5 unità per lato**, perché la pelle non spunti, col nome del pezzo che copre. Mai un lato
   sullo stesso piano di uno del corpo, o di un vestito di un'altra parte: sfarfallerebbe. Larghezza, altezza e profondità intere, posizioni a
   multipli di 0,5. I gusci di oggi, da → a (lato sinistro; il destro è a specchio in x):

   | Pezzo | Corpo | Guscio |
   |---|---|---|
   | testa (capelli) | −4 28 −4 → 4 36 4 | −4,5 33,5 −4,5 → 4,5 36,5 4,5, e la nuca di dietro |
   | petto | −4,5 22 −3 → 4,5 27 2 | −5 21,5 −3,5 → 5 27,5 2,5, girato di 1° attorno a y |
   | addome | −3,5 19 −2 → 3,5 22 2 | due blocchi, `addome_dietro` e `addome_davanti`, che si stringono scendendo: −4,5 18,5 −1,5 → 4,5 21,5 2,5 e −4 18,5 −2,5 → 4 21,5 −0,5 |
   | braccio | −8 24 −1,5 → −5 27 1,5 | −8,5 24 −2 → −4,5 27 2, e la cima della spalla −8 27 −1,5 → −5 28 1,5 |
   | gomito | −8 20 −1,5 → −5 24 1,5 | −8,5 20 −2 → −4,5 24 2 |
   | bacino | −4,5 17 −2 → 4,5 19 2 | −5 16 −2,5 → 5 20 2,5, girato di 1° attorno a y |
   | coscia | −4,5 12 −2 → −0,5 17 2 | −5 12 −2,5 → 0 16 2,5, e fino a y = 18, dentro il bacino, i due blocchi dell'anca |
   | ginocchio | −4,5 8 −2 → −0,5 12 2 | −5 8 −2,5 → 0 12 2,5 |
   | stinco | −4,5 2 −2 → −0,5 8 2 | −5 3 −2,5 → 0 8 2,5 |
   | caviglia (delle scarpe) | — | −5 1 −2,5 → 0 3 2,5, nell'osso `shin_*` |
   | piede | −5,5 0 −5 → −0,5 2 2 | −6 −0,5 −5,5 → 0 2,5 3,5 |

   - **I giunti sono alti quanto quelli del corpo**: con un'altra altezza si piegano in un altro modo, e la pelle li buca.
   - **Petto, bacino e cosce sono a filo**, come nel corpo: un bacino più largo di una sola unità, visto di fianco, è una gobba. Un secondo
     strato (la falda della tunica, lo sbuffo delle brache, il telo del gonnellino) sta a ±5,5 e ±3: mezza unità in più, mai una intera.
   - **Blocchi chiusi, mai fogli**, in ciò che si vede: di un foglio girato si vede il bordo, come una lama. Dove un pezzo entra nel vicino
     (la vita nella cintura, l'anca nel bacino) due blocchi girati si stringono verso l'interno. Due scatole a filo che girano una nell'altra
     hanno i fianchi sullo stesso piano, e `verifica_modelli` guarda solo la posa a riposo: una delle due si gira di un grado.
   - **La spalla** (`spalla`): un blocco pieno con la cima più stretta. Il braccio può entrare un po' nel petto, purché coperto.
   - **La cintura è in cima al bacino**, e la parte sopra ci entra: fra le due non si vede il panno dei pantaloni.
   - **In Blockbench i giunti restano rigidi** e a ginocchio piegato la pelle si mescola ai pantaloni. Nel gioco no: il giunto è pesato nello
     stesso modo per pelle e stoffa, che restano staccate di almeno un terzo di unità.
   - **Da dentro a fuori**: pelle, parte sopra infilata nei pantaloni, parte sotto, falda della tunica, stivali.
   - **Ogni parte sotto arriva a y = 3**, e ogni paio di scarpe copre la caviglia da lì in giù: così stanno bene tutte con tutte.
   - **Fra le due gambe** c'è mezza unità, cioè posto per uno strato solo. Chi ne copre un altro (gli stivali sui pantaloni, il gonnellino sulle
     calzebraghe) lascia senza texture la faccia interna e ci mette un foglio con una faccia sola, girato di 2° attorno a z: sta appena più in fuori e
     non è mai sullo stesso piano (`Vestito.fuori`).
   - **Ciò che pende segue la coscia**: i teli della tunica e le due metà del gonnellino stanno in `thigh_*`, non più giù di y = 11, perché a ginocchio
     piegato il polpaccio li bucherebbe. In mezzo un pezzo fermo in `pelvis` chiude fra le gambe.
   - **Capelli più lunghi delle spalle**: ciò che pende sta nelle ossa `hair_*`, col primo perno dentro un pezzo di `head` e un osso ogni 4-7 unità, dove un
     blocco finisce; il centro sta almeno a z = 3,5, se no da fermo tocca la schiena e si sposta.
   - **Davanti alla faccia (x fra −4 e 4) niente scende sotto y = 34**, anche dopo la rotazione: occhi e sopracciglia stanno fra 30 e 34. La
     calotta, sulla fronte, finisce a 34,5; le ciocche che incorniciano il viso stanno da |x| = 3,5 in fuori («La faccia», sotto).
5. **Colori**: ciò che prende la tinta si dipinge **solo** coi quattro toni chiave: chiaro `#e8e8ec`, principale `#d2d2d8`, scuro
   `#babac2`, più scuro `#a0a0aa` (in tavolozza «tinta, …»). Il gioco li cambia coi quattro toni della tinta scelta, nello stesso
   ordine. Tutto il resto (cinture, bottoni, suole) ha i suoi colori della tavolozza e non cambia mai.
6. **Dati**: la riga in `gioco/dati/vestiti.json`, per esempio
   `{ "id": "coat", "part": "top", "model": "abito_sopra_cappotto", "dye": "cloth_brown" }`: `part` è `hair`, `beard`, `top`, `bottom` o
   `shoes`, `dye` la tinta che ha di partenza, `model` `null` vuol dire niente addosso. L'ordine è quello della schermata e **la
   prima voce di ogni parte è quella di partenza**. Il nome in `gioco/testi/testi.csv`: `wearable.coat.name`, IT ed EN. Una tinta
   nuova è una riga di `tinte.json` (`use` `skin`, `hair` o `cloth`, e i quattro toni, che vanno anche in tavolozza) e
   `dye.<id>.name`. Poi la riga in `gioco/asset/ELENCO.md`.
7. **Come si controlla**: `strumenti/verifica_modelli --correggi` (nome, ossa, sfarfallio col corpo e con gli altri vestiti),
   `strumenti/import`, `strumenti/test-core` (gusci più larghi del corpo, toni in tavolozza, testi), `strumenti/test-game` (si
   porta, segue le ossa, si tinge). `python prova/foglio_vestiti.py --controlla` veste il corpo con ogni abbinamento, lo mette in 13 istanti di ogni
   animazione e in tre pose ai limiti delle giunture (accovacciata, salto, scivolata), lo guarda da 10 lati e nomina la pelle che spunta, da un texel in
   su; senza `--controlla` ne fa il foglio di immagini. Insieme, o da solo con `--profilo`, misura ogni abbinamento sopra × sotto in 25 istanti
   di ogni animazione, contro il corpo nudo nella stessa posa: quanto il bacino sporge, dietro e ai fianchi, oltre il busto e oltre le cosce, quanto
   la spalla esce dalla sagoma del petto e, da 10 lati, i bordi di foglio in vista e il panno fra la parte sopra e la cintura. I limiti sono nello script. `python prova/guarda_vestiti.py` monta i vestiti di SNZ-164 addosso, senza classe, col guerriero e con l'arciere, davanti e di dietro, in `build/da-guardare/vestiti_nuovi.bbmodel`, da guardare in Blockbench. Poi a occhio nel gioco: «Nuova partita», e in partita camminando, correndo e colpendo.

**Le classi addosso** (SNZ-5). Una classe non cambia il corpo né i vestiti: ci mette sopra dei pezzi. Quali sono lo dice la scena del suo
`visual` (`warrior.tscn`, `archer.tscn`): i `Modules` della radice `ModularRig`, e le scene istanziate nei `BoneAttachment3D` sotto
`Model/Skeleton3D`, cioè le armi e ciò che pende dal corpo. `ClassOutfits` (`gioco/src/Gameplay/`, lo tiene `Wardrobe.Outfits`) apre tutte le scene all'avvio e monta
quei pezzi sul personaggio di questo PC (`Main.BindLocal`) e sulle pedine degli altri (`MatchSync`, dalla classe in `PresentCharacters`, §6.5).
**Solo dove la classe vale** (SNZ-352, la persona 19/12/2026: «al di fuori dei dungeon non abbiamo armi»): `Wardrobe.WearInPlace` li dà a quei corpi
se nel loro punto vale `PlaceUse.UsesClassKit` (nel dungeon e nei luoghi di prova, la stessa regola delle abilità di SNZ-384), e
`Wardrobe.FollowPlaces`, a ogni passo di `TestPlay`, li dà e li toglie quando passano da un luogo all'altro; in città, negli edifici e al campo base
nessuno ha armi né pezzi della classe. L'anteprima della creazione non ne ha: la classe non si sceglie, il personaggio nasce con la prima classe
base del file (`CharacterChoices.StartingClass`), e la classe della run si sceglie all'altare (SNZ-350). Nessun nome di pezzo sta nel codice. I pezzi tengono i colori loro, senza copie di materiali né texture; sfumano col
corpo e prendono il velo della schivata. Una classe che non c'è, anche arrivata dalla rete, non dà nessun pezzo e nessun errore.
`"showsWeapon": true` in `classi.json` dice che la classe **colpisce con la sua arma**: allora il colpo è quello con l'arma, mai un pugno, anche senza un'arma
indossata. L'arciere l'ha `false` finché il suo attacco è un colpo da vicino: colpisce a mani nude, con l'arco sulla schiena. Quando avrà il suo
tiro (T-020) basta scrivere `true`. L'arma che si vede è quella della classe, non quella dell'inventario.

**Lo scudo** (SNZ-190). La classe che ha `guard` in `classi.json` para: il codice non conosce le classi (E-1), e chi non ce l'ha col tasto destro
non fa niente. `PlayerCombatants` gli dà uno `ShieldGuard` (`Core/Rules/Combat`) coi numeri della voce, e le regole stanno lì e in `Damage`:
- tenendo `shield` lo scudo è alzato: le armi escono e restano fuori (`WeaponDraw.Guard`), non si corre e si cammina a `paceShare`;
- un colpo da davanti, entro `arcDegrees` rispetto a dove guarda chi para (`Combatant.Yaw`, che il gioco aggiorna come la posizione), perde
  `reduction` del danno e costa `staminaPerBlock` della stamina della classe (`stamina`, qui sotto); il colpo parato che la finisce abbassa lo
  scudo, e a stamina finita **si alza più piano** (la persona, 17/12/2026: «No, si alza più piano»): ci mette `raiseSeconds` per
  `combat.spentSlowdown` (`ShieldGuard.IsRaising`), e finché non è su non para; con la stamina è su subito. A scudo alzato la stamina non torna.
  Il client manda «scudo tenuto» anche mentre si alza, e l'ospite fa l'alzata coi suoi tempi. Da dietro o di lato lo scudo non conta;
- **la parata perfetta**: un colpo da davanti entro `parrySeconds` da quando lo scudo è su (dopo l'alzata lenta, se la stamina è finita) non fa niente e non costa niente; chi ha colpito
  barcolla per `staggerSeconds` (`Combatant.Stagger`: non usa abilità, `combat_caster_staggered`, e un nemico resta fermo) e il primo colpo di chi
  ha parato entro `riposteSeconds` vale `riposteScale` volte (`Combatant.Riposte`, nell'effetto `damage`). Si riapre solo se lo scudo è stato giù
  per `parryRearmSeconds`: alzarlo e abbassarlo di continuo non la tiene aperta;
- la schivata del dash viene prima dello scudo; l'esito sta in `CombatantDamaged.Guard`.

**La stamina** (SNZ-246). La classe che ha `stamina` in `classi.json` (`max`, `perSecond`) ne ha una sola, uno `StaminaPool`
(`Core/Rules/Combat`) su `Combatant.Stamina`, che spendono gli attacchi e lo scudo (che la vuole: `guard` senza `stamina` è un errore dei dati).
Ogni abilità costa il suo `staminaCost` di `abilita.json` (0 se manca): `AbilityService.Use`, e sul client `Begin`, lo tolgono; a zero la stamina
è finita finché non è tornata piena, e un attacco che costa più di quanta ne resta parte e la finisce. **Senza stamina si attacca più piano, non
si sta fermi** (la persona, 17/12/2026: «Più piano, non fermo»): finita, un attacco che costa parte lo stesso e non spende, ma la sua ricarica dura
`combat.spentSlowdown` volte tanto (`StaminaPool.Slowdown`), e così il ritmo dei colpi tenuti (`HeldAttack.Struck`) e la carica del tiro
(`ShotCharge.Step`; l'ospite la limita col tempo rallentato). Il rallentamento è quello di prima dell'attacco: quello che la finisce ha la ricarica
di sempre. Anche lo scudo si alza più piano (qui sopra). Torna di `perSecond` al secondo, tranne a scudo alzato.
Decide l'ospite (`Use`, con la ricarica rallentata); il client la spende da sé come la vedrà l'ospite, senza messaggi nuovi, col margine di rete
del §6.1. Chi non ha stamina, come i nemici, attacca senza spendere. L'HUD la mostra nella barra sotto la vita (`HudStaminaBar`), spenta mentre è
finita (`HudStaminaBarSpent`).

Come si vede: `ShieldMotion` (in `CharacterMotion`, `IsGuarding`) mette busto, testa e braccia nelle pose `shield_raise`, `shield_hold`,
`shield_lower` sopra il passo, e quando il colpo arriva a schermo (`BlowShow`) `shield_block` o `shield_parry`; durante un colpo il braccio dello
scudo resta in guardia. La misura dello scudo non conta: para l'angolo dei dati. La parata perfetta non lampeggia (`HitFlash.Parries`); il
nemico che barcolla interrompe il gesto e ondeggia all'indietro (`Enemy.ShowStagger`, su ogni PC). La resistenza non ha ancora una barra.

**L'attacco tenuto premuto** (SNZ-221; la persona, 17/12/2026: «Per l'attacco del guerriero sto pensando al tenere premuto il tasto invece che
cliccare più volte»). Un clic è un colpo, come prima; tenendo premuto `attack` con un attacco base di mischia la combo prosegue da sola: un colpo
ogni `combat.heldAttackSeconds` (0,6 s, dentro i `ComboSeconds` della fila, sopra la ricarica di `basic_strike`). Rilasciando la sequenza finisce:
il colpo in corso resta, il prossimo non parte. La fermano anche lo scudo alzato, lo scatto, il KO, la morte, la pausa e una schermata col focus, e
per riprenderla si ripreme. Un colpo dovuto che le regole non lasciano partire (la ricarica, chi barcolla; un domani la resistenza, se l'attacco
la costerà) si richiede a ogni passo per `combat.heldAttackWindowSeconds` (0,25 s), poi la sequenza si ferma. Il quando è `HeldAttack`
(`Core/Rules/Combat`); `PlayerCombat` lo chiede come un clic, quindi su un client ogni colpo è la richiesta all'ospite di sempre: nessun
messaggio nuovo, `protocolVersion` invariato. Il tiro con l'arco non cambia: tenendo si tende.

**Le armi riposte** (card «Armi riposte»). Fuori dal combattimento le mani sono libere: la spada nel fodero al fianco sinistro, lo scudo sulla schiena, l'arco sulla schiena in diagonale,
dalla spalla sinistra al fianco destro, sotto la faretra che gli passa sopra di traverso.
- **Quando** lo decide `WeaponDraw` (`Sanzen.Core/Rules/Combat`, lo tiene `PlayerCombat`): si estrae quando si colpisce, si è colpiti (`CombatantDamaged`) o si è presi di mira, cioè un colpo schivato
  (`CombatantDodged`) o `PlayerCombat.Targeted()`, che chiamerà chi muove i nemici (T-021); si ripone `combat.sheatheAfterSeconds` (8 s) dopo l'ultimo. Col tasto (`draw_weapon`, §7.3) si estrae e
  resta fuori finché non si ripreme, e si ripone anche in combattimento: la riestrae il colpo dopo, dato o preso, e non un nemico che continua a mirare. Chi non colpisce con la sua arma la estrae solo col
  tasto, e colpendo la ripone; il tiro no (`WeaponDraw.Shot`, SNZ-358): la mira estrae l'arco col tasto, e dopo il tiro resta in mano finché non si ripreme, anche sulla pedina, che col colpo del tiro non ripone un'arma che va in mano. Da morti resta com'era **sul corpo** (`IsWeaponInHand`), anche se il colpo mortale l'avrebbe estratta o il gesto era a metà, e chi rinasce ce l'ha riposta.
- **Dove** lo dice la scena della classe. Un'arma sta in mano in un `BoneAttachment3D`; il suo posto riposto è uno `StowedPlace` (un `Marker3D`) **con lo stesso nome** in un altro. Una scena senza marcatore (il fodero) sta
  sempre lì; un'arma in mano senza marcatore è un errore all'avvio. Ogni arma è un nodo solo, che cambia genitore (`WornOutfit.Show`): non ce ne sono mai due né nessuna. I posti li calcola `genera_classi.py` (`riponi`) e li stampa.
- **Ciò che pende** (`HangingPiece`, col punto più lontano in `Tip`): in scivolata e da morti il fodero si coricherebbe sotto il pavimento; gira sul suo attacco quanto basta perché la punta resti a terra.
- **Il gesto** (`DrawMotion`; `DrawGesture` nella radice della scena): `draw_hip_back` o `draw_back`, di `combat.drawSeconds` (0,65 s; al più 0,8). Ha tre tempi: la mano arriva (`drawGripShare`), l'arma scorre fuori dal suo posto
  (`drawClearShare`), e poi segue la mano fino in guardia. Riporre è lo stesso gesto all'indietro. Muove busto e braccia sopra ciò che fanno le gambe, e la testa resta alla mira: non ferma e non rallenta niente. Ogni braccio va per conto suo (`WeaponSide`).
- **La strada** dell'arma la dice lo `StowedPlace`: `Way`, di quanto si sposta per uscire, e per la spada `LeanTo`, verso dove il fodero gira la bocca finché la lama esce. Finché non è fuori l'arma è figlia del suo posto, e scorre lungo `Way`; poi
  della mano, che la raccoglie da dov'è: non scatta mai. La spada sta sul bacino e la mano sul busto: finché la lama scorre `ArmReach` porta il pugno sull'elsa, comunque si muova il corpo (il braccio è corto: al più gli mancano 4 unità).
- **Un colpo non lo aspetta**: con la spada ancora nel fodero è il fendente d'estrazione (`attack_draw`), che la sfila tagliando, e lo scudo arriva subito dopo; se è già uscita è il colpo normale. Un altro X torna indietro da dov'è; un dash, una
  scivolata o la morte la mandano in fretta dalla parte più vicina, e un salto non cambia niente. Chi rinasce o compare non fa il gesto. I gesti e i colpi li scrive `prova/genera_spada.py`, con gli stessi numeri del fodero che stanno nella scena del guerriero.
- **I capelli** si appoggiano anche alle armi riposte: le loro forme stanno in `HairSupports/Stowed`, e `HairMotion.LeanOnStowed` le toglie quando le armi sono in mano, senza far ripartire le molle.
  `HairCheck` li misura con le armi riposte e in mano, con i limiti di prima: da fermi al più 0,3 unità. Nel gesto la mano che va alla schiena passa nei capelli che ci cadono: lunghi 1,4
  (guerriero) e 0,95 (arciere), dreadlock 0,7, treccia 0,6; la mano che va all'elsa passa 1,4 nelle barbe lunghe; gli altri niente. Quel movimento ha il suo limite, 1,5.
  Il braccio che sale porta anche lo spallaccio nelle ciocche: lunghi 1,41 e dreadlock 1,40 (arciere), dreadlock 0,79 (guerriero), col limite 1,45; nei colpi due trecce 0,92 (guerriero) e dreadlock 0,95 (arciere, l'arco che torna sulla schiena), col limite 1.
  La misura si ferma a metà dello spessore del pezzo, 1,5 negli spallacci: 1,41 vuol dire che per un istante la ciocca è quasi a metà dello spallaccio. La punta dell'arco e la corda passano dietro le chiome ferme sulla testa, che ci entrano di 0,12.

**La faccia** (SNZ-146 i modelli, SNZ-147 il codice). Un modulo per forma degli occhi, `mod_faccia_grandi`, `_tondi`, `_mandorla` e `_bottone`,
con le stesse ossa e le stesse pose: cambiare forma è cambiare modulo. Li scrive `prova/genera_facce.py`, che ne controlla tutte le combinazioni.
Ogni disegno è un pezzo col suo osso; quelli che non servono stanno dentro la testa, e una posa li porta fuori. Niente shader, niente nodi da
accendere. Il contratto:

- **Dove**: `ModularRig.Mount("socket_bocca", modulo)`, sul corpo di oggi. Il modulo ha il suo `Skeleton3D` e il suo `AnimationPlayer`,
  indipendenti da quelli del corpo. Una texture 64 × 64, un materiale, 82 triangoli.
- **Ossa**: `face`, e figlie sue `nose`, `brow_l/r`, `eye_<posa>_l/r`, `pupil_l/r`, `pupil_low_l/r`, `pupil_small_l/r`, `mouth_<posa>`.
- **Pose**: animazioni di 0,1 s che restano ferme, una per parte. Ognuna muove **solo** le ossa della sua parte e le muove tutte, quindi si
  sommano in qualsiasi ordine. A riposo i pezzi della faccia neutra stanno staccati dalla pelle: appena montato si applicano tre pose, una per parte.
  - `brows_`: `neutral`, `happy`, `sad`, `angry`, `scared`, `surprised`, `suspicious`, `disgusted`;
  - `eyes_`: `open`, `angry`, `sad`, `half`, `wide`, `scared`, e senza pupille `happy`, `closed`, `hurt`, `fainted`;
  - `mouth_`: `neutral`, `ajar`, `open`, `smile`, `sad`, `angry`, `scared`, `surprised`, `hurt`, `disgusted`.
- **Espressione**: una posa per parte, in `gioco/dati/espressioni.json` (§8.1): le undici di `prova/facce_esempio.json`, la proposta di partenza, `dead`, e `determined` e `tired` (SNZ-152). **Battito**: `eyes_closed` e poi gli occhi di prima, non se l'espressione ha `blinks` falso. **Parlato**: `mouth_neutral`,
  `mouth_ajar`, `mouth_open` al posto della bocca dell'espressione, con qualsiasi sopracciglia e occhi; alla fine torna la sua.
- **Sguardo**: dopo la posa si somma alla posizione di tutte e sei le `pupil*` lo stesso x, **−0,03125 o +0,03125 m** (mezza unità, un texel) nello
  spazio del modulo. Di più esce dall'occhio. x positivo è la destra del personaggio.
- **Tempi consigliati**: battito ogni 3-6 s a caso, occhi chiusi 0,12 s; sopracciglia sfumate in 0,12 s; occhi e bocca scattano, perché a metà strada
  starebbero nella pelle; bocca che parla, un'apertura ogni 0,10 s, mai due volte la stessa. Oltre 20 m si può fermare tutto.
- **Tinte**, tutte insieme in un passaggio solo, perché un colore d'arrivo può essere anche un tono chiave: i quattro toni della pelle (il naso),
  che `ModularRig` cambia già; sopracciglia `#babac2` `#a0a0aa`; iride `#4a9bd0` `#2f6fa8`; linea della bocca, labbro e guancia `#7c4a35` `#ad6c4b`
  `#c27a48`. Sopracciglia e bocca **non si scelgono**: vengono dai capelli e dalla pelle (`brows` e `mouth` in `tinte.json`; una riga con `skin` vince su quella
  senza). Queste tinte sono solo del modulo: dentro `Tint` darebbero errore, perché il corpo non ha quei toni. Ciglia, pupille, bianco e denti non cambiano.
- **Materiali**: un guerriero vestito ne ha 7 (corpo, 4 vestiti, classe, faccia), 8 se l'arma ha la sua texture: il tetto di §7.6 è 8.

*Il codice* (SNZ-147). `FaceMotion` (Core) dice quali tre pose e quale sguardo, adesso: l'espressione di fondo, quelle a tempo sopra, il colpo, la
morte, il battito, il parlato. `CharacterFace`, il nodo `Face` di `base_body.tscn`, le mette sulle ossa lette da `FacePoses`, solo quando cambiano: niente
`AnimationPlayer`, niente allocazioni. Oltre `face.visibleDistance` dalla camera le ossa stanno ferme e il tempo continua. `Wardrobe.Dress` monta il modulo
della forma scelta coi colori di `FaceTints` (un passaggio solo), quindi giocatore, pedine, anteprima della creazione e scena di preparazione ce l'hanno tutti.

- **Da codice**: `CharacterFace.Of(personaggio)?.ShowExpression("happy", 2, FaceLook.Left)` la mostra per 2 secondi e torna quella di prima; con 0 secondi
  resta, e diventa quella a cui si torna. `Talk(3)` muove la bocca per 3 secondi. Chi non ha il modulo accetta e non fa niente.
- **Da un `AnimationPlayer`**: una traccia di metodo su `Body/Face` con `ShowExpression` (i tre argomenti; lo sguardo è 0 avanti, 1 sinistra, 2 destra) o
  `Talk`; o una traccia di proprietà, a scatti, su `Body/Face:Expression` e `Body/Face:Look`, che cambia l'espressione di fondo.
- **In rete**: quelle chiamate valgono su un PC solo, e bastano a una scena che gira su tutti i PC. Ciò che decide uno solo passa da `MatchFaces` (§6.1):
  `Request` per il proprio personaggio, `ShowPlayer` e `ShowEntity` da chi decide.
- **Da sola**: il battito; la faccia `hurt` a ogni colpo preso; `dead`, a occhi chiusi, finché è morto; le azioni, qui sotto.

*Le azioni* (SNZ-152). Quale azione fa quale faccia, per quanto e con quale precedenza sta in `gioco/dati/azioni_faccia.json`; una riga tolta, e quell'azione
non cambia più niente. `FaceActions` (Core) le riconosce e `FaceMotion` sceglie la faccia:

| Azione | Faccia | Da che cosa si capisce, su ogni PC |
|---|---|---|
| `attack` | `angry` | il gesto del colpo (`CharacterAnimator.PlayAttack`) |
| `dash`, `run_jump` | `determined` | lo scatto, e il salto più vicino alla corsa che al passo, finché dura |
| `high_fall` | `scared` | in aria, da `face.highFallMeters` sotto il punto più alto |
| `potion` | `disgusted`, poi `happy` | la vita sale e la massima no: oggi cura solo la pozione. Una cura nuova avrà bisogno di distinguersi |
| `pick_up` | `happy` | l'oggetto raccolto, che l'ospite annuncia già (`MatchSync.ItemPickedUp`) |
| `low_health` | `tired` | la vita fino a `face.lowHealthShare` della massima |

- **Precedenze**: morte, dolore, una faccia chiesta (`ShowExpression`, un'animazione, `MatchFaces`), le azioni, la neutra. Una faccia chiesta senza tempo vale
  finché non si richiede `neutral`: un dialogo che finisce la rimette. Fra due azioni vince `priority`, poi l'ultima cominciata.
- **Niente sfarfallio**: un'azione ripetuta fa ripartire il suo tempo, e a pari precedenza una faccia resta almeno `face.actionLeastSeconds`.
- **In rete** niente messaggi: ogni PC le ricava da ciò che riceve già, anche chi entra dopo. Chi non ha il modulo della faccia non fa niente.
- **Quando ci saranno**: comprare, il baule o una sorpresa, dormire, un oggetto *raro* (oggi gli oggetti non hanno rarità, e vale ogni raccolta). Ognuna è una
  riga nei dati, un ID in `FaceActionDef.Actions` e la chiamata dove accade.

*Mercanti e goblin* (SNZ-150). Fabbro, erborista, goblin e goblin veterano hanno ognuno il suo modulo, `mod_faccia_fabbro`, `_erborista`, `_goblin` e
`_veterano`, con le stesse pose degli altri: il codice è lo stesso, e le espressioni, il battito e la bocca che parla vengono da `espressioni.json`.

1. **Il modello** ha un `socket_bocca` in `head`, dove il generatore del modello lo dice (`FACCIA` in `genera_mercanti.py` e `genera_goblin.py`), e sul
   cranio non ha più occhi e bocca dipinti: restano la pelle, le borse, le orbite e i fianchi della bocca dei goblin. Naso, barba, zanne restano nel modello.
2. **Sopracciglia e baffi** del modello approvato diventano ossa del modulo, con le loro texture a due texel: `brow_l/r`, mosse dalle pose `brows_*`, e
   `mustache_l/r` del fabbro, mosse dalle pose `mouth_*`, quindi anche dalla bocca che parla. Il generatore del modello li fa e li toglie (`Creatura.togli`),
   così le texture del resto non cambiano. Il veterano non ha sopracciglia (la tesa dell'elmo): le sue pose `brows_*` non muovono niente.
3. **Le misure** sono quelle della testa di ciascuno: occhi e bocca stanno dove il modello li dipingeva, a filo della pelle; nascosti, stanno in un cubo
   della testa (il cranio, il muso), ognuno su un piano suo. Gli occhi non hanno pupille che si spostano: lo sguardo non li muove.
4. **I goblin**: gli occhi sono accesi, nella seconda texture del modulo, `_emissivo`; aperto è il cubo del modello che sporge, le altre pose sono piastre
   a filo dell'orbita. Bocca e denti stanno sul muso, dove c'era la fessura.
5. **Il gioco**: la scena `visual` ha il nodo `Face` e il modulo in `ModularRig.Modules["socket_bocca"]`; `CharacterFace.WearOwn(content)` lo monta, se
   non c'è già, e comincia a muoverlo. I mercanti lo fanno in `MerchantInteraction.Create`; i goblin, che in partita non ci sono ancora, lo faranno da
   chi li mette in gioco. Senza `WearOwn` il modulo sta nella posa di riposo, coi pezzi un poco staccati dalla pelle.
6. **I controlli** sono in `prova/genera_facce.py`, come per il personaggio: ogni posa davanti alla sua pelle, mai sullo stesso piano della testa o
   delle altre parti, i pezzi nascosti chiusi nella testa, quanto la testa copre di ogni pezzo e quali espressioni si somigliano. Scrive anche
   `build/da-guardare/facce_<nome>.bbmodel`, le espressioni sulla testa, da guardare. Prima si scrivono i modelli, poi le facce.

**Le giunture pesate** (T-062, A-30, A-38). Un `giunto_*` non è un cubo rigido: passa dall'osso padre al figlio.

Un cubo `giunto_<nome>[_l|_r]` sta nel gruppo dell'osso **figlio**, centrato sul suo pivot. In Blockbench resta rigido.
**A filo** (dalla T-071): ha la stessa larghezza e la stessa profondità dei due pezzi vicini e li tocca senza
sovrapporsi, perché ogni pezzo finisce dove il giunto comincia. Così a riposo l'arto è un blocco continuo, e piegato i bordi
del giunto restano su quelli dei pezzi. Vale anche per la texture: stessi colori e stesse piastrelle attraverso il
bordo, nessuna riga scura dove un pezzo incontra il giunto. **L'altezza decide la piega**: i due pezzi non si
compenetrano finché `tan(piega / 2)` non supera altezza ÷ spessore, quindi per arrivare a 90° il giunto è alto
almeno quanto è spesso. Nel modello base, larghezza × altezza × profondità: gomito 3 × 4 × 3, ginocchio 4 × 4 × 4, polso
3 × 2 × 3. Il polso è basso perché piega poco: chi anima lo tiene entro **60°**.

1. **Asse**: la **Y locale del cubo**, sempre. Se il cubo o l'osso sono ruotati a riposo non cambia niente:
   i pesi si calcolano sulla Y del cubo prima di ruotarlo. Per una giuntura coricata (una coda) chi modella
   ruota il cubo finché la sua Y segue l'arto.
2. **Quale estremità è del figlio**: quella dalla parte dei cubi normali dell'osso figlio (il centro del
   loro riquadro, proiettato sull'asse a partire dal centro del giunto). Gomiti, polsi e ginocchia pendono,
   un collo sale: la regola è la stessa. Osso senza cubi normali, centro a meno di 0,5 unità, o giunto in
   un osso senza padre: errore che nomina il cubo (`ModelJoints.Problem`). Se l'osso ha già un cubo sbagliato si
   riporta solo quello.
3. **Fette**: 4 uguali lungo l'asse, quindi 5 anelli, coi pesi del figlio 0, 0,25, 0,5, 0,75, 1 e il resto
   al padre: mai più di 2 ossa per vertice. Le UV si dividono in proporzione; le due basi restano intere.
   Le diagonali dei due triangoli di ogni fetta seguono una regola, al punto 7.
4. **Un osso con più figli** (il bacino con le cosce, il busto con le braccia e la testa): ogni figlio ha il
   suo giunto, fra sé e il padre. Un giunto non lega mai due fratelli.
5. **Busto e collo restano rigidi**: nel modello base non hanno `giunto_*`, e non serve. I pezzi sono
   scatole chiuse che si toccano sul pivot: inclinandosi uno entra nell'altro e non si vede il vuoto.
   Limiti per chi anima: `head` 30°, `torso` 15°. Se un giorno si volessero morbidi basta un
   `giunto_collo` o un `giunto_vita` nel modello: il codice è lo stesso. Lo stesso vale per spalle, anche
   e caviglie.
6. **Limite di piega 90°**, per ogni animazione e posa. La **sezione** è un anello di vertici della giuntura, e
   il suo spessore è la distanza fra il bordo davanti e quello dietro: il più stretto è l'anello centrale, a metà
   fra le due ossa, che a 90° è al **70,7 %** dello spessore a riposo (coseno di metà piega; a 120° al 50 %). Il
   minimo ammesso è il 70 %: oltre i 90° la giuntura si schiaccia. Segni: il gomito si piega in avanti con
   **+X**, il ginocchio all'indietro con **−X**.
7. **Le diagonali dei lati est e ovest**: in ogni fetta la diagonale passa per l'angolo **+Z** dell'anello più
   vicino al centro della giuntura, quindi nelle due fette di mezzo per quello dell'anello centrale; fra le due
   fette sopra e le due sotto è specchiata. Serve
   alle giunture alte quanto sono spesse (il ginocchio, 4 × 4 × 4): a 90° tre angoli interni e quello
   esterno dell'anello centrale finiscono in fila, e con l'altra diagonale un triangolo si ridurrebbe a una riga.
   L'angolo +Z è quello interno di una piega **−X**. Per chi modella: una giuntura che si piega verso **+X** è
   più alta che spessa (il gomito, 3 × 4 × 3). Nord, sud e i cubi normali hanno la diagonale di sempre.

**Texture e materiali**

- PNG a 8 bit RGB o RGBA, colori pieni (alfa 0 o 255), lati al più **256 px**, al più **32 KB**, coi soli
  colori della tavolozza comune (§4, regola 1). Una texture di un modello porta il suo nome (`base.png`,
  `base_<parte>.png`); una usata da più modelli ha un nome proprio. Nessun PNG che nessun modello cita.
- Il PNG lo importa **Godot** e la scena lo cita come risorsa: così un ritocco della sola texture si vede
  senza reimportare il modello. In `project.godot`, `[importer_defaults]` per `texture`: compressione
  **Lossless**, **mipmap spente**, `detect_3d/compress_to` **spento** (se no l'editor la ricomprime appena
  la vede in 3D e rovina i pixel).
- `StandardMaterial3D` illuminato, filtro **Nearest senza mipmap** per personaggi, nemici, moduli e oggetti: a
  1080 righe e 60° un texel del corpo copre circa 44/d pixel a d metri, quindi scende sotto 1 pixel solo oltre i
  40 m, poco prima della nebbia; e su una texture a isole le mipmap mescolerebbero colori di facce diverse. Alfa 0:
  ritaglio (`AlphaScissor`), mai semitrasparenza.
- **I pezzi d'ambiente fanno eccezione** (dalla 1.5, A-35): un pavimento visto di taglio scende sotto 1 pixel per
  texel già a 10-12 m, e camminando sfarfallerebbe. Le texture dei modelli `amb_*` hanno quindi le **mipmap**
  (`mipmaps/generate=true` nel loro `.import`, che si versiona; Godot le importa senza, e `strumenti/test-game` nomina
  quella dimenticata) e il loro materiale il filtro **Nearest con
  mipmap**: lo decide l'importatore dal nome del file (T-065). Perché i colori non si mescolino, le facce da
  16 × 16 usano l'UV per faccia e stanno su isole allineate a multipli di 16 texel. Una texture di un `amb_*` non
  si usa in altri modelli.
- **Ciò che si muove da sé** (SNZ-6): erba, fiori, chiome, fiamme e il velo del portale hanno shader nostri, in
  `gioco/asset/materiali/`, scritti dentro i `.tres`; l'elenco è in `gioco/asset/ELENCO.md`. La fase viene dal posto nel
  mondo: nessun codice a ogni fotogramma, e le collisioni non si muovono. **Il vento è uno solo**, in `vento.tres`, che gli
  altri includono. Le foglie che cadono sono copie mosse dallo shader, non particelle: come particelle illuminate e girate
  (`particle_flag_rotate_y`) nel gioco si vedevano nere, e nere si sono viste anche quelle della cascata, che non erano né illuminate né girate (SNZ-136): la
  causa nel motore non è nota, quindi la schiuma è di cubi mossi dallo shader, e così il vapore della sorgente e le scintille del fuoco da campo. Le scintille
  delle torce e dei camini sono ancora particelle, fatte come gli spruzzi che si vedevano nere. Ogni shader nuovo si compila al
  primo disegno: chi ne aggiunge uno, o una particella, lo mette in `World/ScenePreparation` (§7.6). L'erba si disegna a gruppi (`PieceBlock`, §7.5), un
  `MultiMesh` senza collisione né ombra, che ne mostra metà con la distanza visibile Corta e tre quarti con la Media.
- **Un `Vector4[]` esportato da C# si scrive `PackedVector4Array(…)` nel `.tscn`** (SNZ-6): scritto `Array[Vector4]([…])`
  il progetto lo legge, ma l'esportazione lo perde in silenzio. `strumenti/build` apre i luoghi campione
  nell'eseguibile esportato (`--style-samples-check`) e fallisce se a un gruppo di copie manca qualcosa.
- **Si guarda da vicino** (dalla 1.5): il personaggio sta a 1-3 m dalla camera, quasi sempre **di spalle**.
  Schiena, nuca e dietro delle gambe si curano quanto il davanti. Di un pezzo d'ambiente si vedono tutti i lati:
  `texture: null` solo sulle facce che nessuno può vedere, e mai sotto un soffitto.
- **Emissivo** (T-065): una texture col nome che finisce in `_emissivo` dà alle sue facce un materiale che fa luce da sé
  coi colori della texture, uguali al buio e al sole. Le parti che non brillano usano un'altra texture nello stesso
  modello. Non illumina ciò che sta intorno.
  Il suo colore, se cambia mentre si gioca (SNZ-5, la lanterna del boss), sta nella scena `visual` e non nel `.bbmodel`: una texture emissiva
  sua, un materiale della scena al posto di quello importato (`resource_local_to_scene`, emissione in moltiplicazione) e un `AnimationPlayer` a parte.
- **Chi si sposta mentre attacca** (SNZ-5): l'animazione resta sul posto, e il corpo lo muove il codice. `ELENCO.md` dice di quanto, da quando a quando e a che velocità: i
  piedi sono disegnati per quella strada, e a un'altra velocità scivolano. Se una mossa prosegue da metà di un'altra, l'elenco dice da che istante.
- **Gli effetti di una mossa** (SNZ-5): un `MultiMeshInstance3D` nella scena `visual`, con tutti i cubetti della mossa già scritti in un `.tres` (dove, quando, per
  quanto, verso dove) e uno shader che li mette al posto giusto all'istante dato da una traccia dell'animazione (`cubetti_mossa.tres`). Niente particelle né codice:
  interrotta la mossa non resta niente, e una chiamata di disegno basta per tutti. I `.tres` li scrive il generatore del modello, dalle pose. Per chi si
  muove a comando, e non con un'animazione, c'è `CubeSwarm`.

**Errori.** Un file sbagliato non ferma gli altri: per ogni problema una riga d'errore
`[modelli] <file>: <elemento>: <motivo>`, il file non si importa, gli altri sì; `strumenti/import` esce
diverso da 0. Non si lascia una scena a metà né un cubo segnaposto.

**Le animazioni** (SNZ-88). Quelle comuni stanno in `base_animazioni.bbmodel` (stesso scheletro, nessun cubo): `idle`,
`walk`, `run`, `walk_left`, `walk_right`, `crouch_idle`, `crouch_walk`, `attack`, `attack_2`, `attack_3` e `attack_draw` (i colpi con un'arma), `bow_ready`, `bow_draw`, `bow_hold` e `bow_release` (il tiro con l'arco, SNZ-163), `shield_raise`, `shield_hold`, `shield_block`, `shield_parry` e `shield_lower` (la parata con lo scudo, SNZ-191), `map_draw`, `map_hold` e `map_stow` (la mappa del dungeon, SNZ-243), `guard`, `jab_right`, `jab_left` (a mani nude), `death`. Una specie può averne di proprie nel suo file. L'importatore mette
accanto allo scheletro un `AnimationPlayer` con una `AnimationLibrary` senza nome: le animazioni si chiamano come nel file,
con tracce `Skeleton3D:<osso>` di rotazione e posizione a 30 campioni al secondo. Un modello senza animazioni non ha
l'`AnimationPlayer`.

- I valori di una chiave sono lo **scarto dal riposo**, in gradi e in unità, con gli stessi segni dei gruppi: i gradi si
  sommano a quelli del gruppo, e fra due chiavi si interpolano i gradi, come fa Blockbench. Per questo si campiona in
  `Sanzen.Core/Models` (`PoseClips`) e non nel motore.
- **Limiti di piega** (`BendLimits`), misurati come angolo intero della rotazione dal riposo: 90° ogni giuntura, 60° il
  polso, 30° `head`, 15° `torso`. La radice (`pelvis`) non ne ha. Li controllano `verifica_modelli` sui file, a ogni
  campione, e un test sulla miscela in gioco; e in gioco ciò che gira le ossa si ferma lì. Eccezione (SNZ-163): nelle clip il cui nome comincia con `bow_` `upper_arm_*` e `forearm_*` arrivano a 150°, `head` a 60°, `torso` a 30° (`BendLimits.Of(osso, clip)`, usato da `verifica_modelli` e dalle prove); in gioco la posa la applica `BowAim` sopra l'animatore e `CharacterMotion` non cambia.
- **Le camminate** devono portare dove dice il nome: se in `walk`, `run`, `crouch_walk`, `walk_left` o `walk_right` nessun punto delle suole resta entro
  0,25 unità dal pavimento e scorre dalla parte opposta, il passo sarebbe lungo zero. È un errore che nomina l'animazione, sia di
  `verifica_modelli` sia del gioco. Un'animazione dura al più 60 s.

**Le animazioni in gioco** (SNZ-88). `CharacterAnimator` (`gioco/src/Gameplay/`), figlio del giocatore e della pedina degli altri,
guarda di quanto si sposta il corpo a schermo, lo dice a `CharacterMotion` (`Sanzen.Core/Models`, provato senza motore) e
mette la posa sulle ossa. Le pose non passano in rete, e movimento, collisione, mira e danno non lo leggono mai. Nella
pausa si ferma col gioco.

- **Il ritmo** dei passi è quello che tiene fermo il piede a terra: quanti metri fa un ciclo si **misura** dall'animazione (le
  suole che toccano il pavimento), quindi un'animazione nuova non chiede numeri. All'indietro il ritmo è negativo.
- **Di lato** un ciclo fa metà strada che in avanti: a 5 m/s i passi andrebbero a quasi tre volte il ritmo. Perciò, alla
  velocità del giocatore, **le gambe si girano verso dove si va** e si usa la camminata in avanti (o al contrario, se si va
  indietro). **Il bacino fa tutto il giro con le gambe**, così all'anca non c'è torsione: la persona l'ha scelto
  fra tre varianti provate il 12/12/2026. Busto (15°) e testa (30°) disfano il giro del bacino fin dove arrivano i limiti: in
  diagonale la testa resta sulla mira, di lato no. In gradi, verso la mira 0:

  | Si va | Cosce | Bacino | Busto | Testa |
  |---|---|---|---|---|
  | Avanti, indietro | 0 | 0 | 0 | 0 |
  | In diagonale | 45 | 45 | 30 | 0 |
  | Di lato | 90 | 90 | 75 | 45 |
  | A 105° (solo con la levetta) | 105 | 105 | 90 | 60 |

  È solo l'aspetto: anche il colpo di chi va di lato si vede girato col busto, ma prende dove si mira. Il giro del bacino si
  riduce con `PelvisShare` e `PelvisMaxDegrees`, e ciò che manca lo fanno le cosce.

  All'indietro in diagonale il giro è dalla parte opposta al cammino. `walk_left` e `walk_right` valgono sotto i 2,5 m/s; fra 2,5 e
  3,5 m/s si passa dall'uno all'altro. Più in fretta si fanno solo i passi in avanti, anche mentre le gambe si stanno ancora
  girando: i passi di lato sono corti, e mischiandoli alla falcata il bacino saliva di 4-5 cm e il ritmo cambiava a ogni
  ingresso in una diagonale (SNZ-111). In cambio, per quell'attimo il piede a terra scivola.
- **La corsa** (`run`, SNZ-111) prende il posto di `walk` quando la velocità passa il 17 % della strada fra il passo e la corsa **di quel
  personaggio**, e lo lascia sotto il 7 % (`RunAboveShare`, `WalkBelowShare`: oggi 5,5 e 5,2 m/s; le due velocità le dà `SetSpeeds`), con la
  dissolvenza di sempre. Decide la velocità a schermo, quindi vale uguale per la pedina degli altri. Un ciclo fa 4,22 m a
  scala 0,75: 1,9 cicli al secondo a 8 m/s, con mezzo ciclo senza piedi a terra. Un modello senza `run` corre con `walk`, più in
  fretta. L'animazione provvisoria la scrive `prova/genera_corsa.py`: chi la rifà in Blockbench non lo rilancia.
- **Da accovacciati** (SNZ-112): `crouch_idle` e `crouch_walk` prendono il posto di `idle` e dei passi in 0,28 s (`CrouchSeconds`),
  partendo e arrivando piano; chi è già basso quando compare lo è da subito. Si fanno solo passi in avanti o a ritroso, con le gambe girate verso il
  cammino a ogni velocità: così in diagonale non si saltella. Un ciclo fa 1,55 m a scala 0,75: 1,6 cicli al secondo a 2,5 m/s. Colpendo si
  muovono busto e braccia, e le gambe restano piegate. Un modello senza le due animazioni resta in piedi. Le scrive
  `prova/genera_accovacciata.py`, come la corsa.
- **Scivolando** (SNZ-119): `slide` (0,8 s, si ferma sull'ultima posa) dura quanto lo slancio: gamba sinistra tesa avanti, destra piegata sotto,
  busto indietro, mano verso terra. Entra in 0,24 s ed esce in 0,28 s (`SlideInSeconds`, `SlideOutSeconds`); le gambe vanno verso il cammino, e su
  una rampa il corpo si adagia sulla pendenza (`CharacterMotion.Incline`). Un modello senza `slide` usa `crouch_idle`. La scrive
  `prova/genera_scivolata.py`.
- **Saltando** (SNZ-118): da fermi `jump`, a gambe raccolte; di corsa `leap`, una falcata con davanti la gamba che c'era già (allo specchio quando
  serve); in mezzo si mischiano secondo la velocità. A che punto è il volo lo dice la velocità verticale, non il tempo: battendo
  la testa o cadendo dal soppalco la posa è quella giusta. A terra `land` piega le ginocchia, tanto quanto si arriva forte e meno correndo. Saltando
  di fila, la posa di prima sfuma in quella nuova. Sta in `AirMotion`; un modello senza queste animazioni resta in piedi. Le scrive
  `prova/genera_salto.py`.
- **Scattando** (SNZ-113): `dash`, un affondo con le braccia indietro che pianta il piede davanti e frena, e `dash_back`, un balzo indietro, se si
  va alle proprie spalle. Di lato è l'affondo: bacino e gambe si girano verso il cammino, e il corpo pende di là mentre la testa resta verso la
  mira. Durano quanto il dash, entrano in 0,05 s ed escono in 0,14 (`DashInSeconds`, `DashOutSeconds`), sopra tutte le altre pose
  tranne il volo e la morte; davanti va la gamba che c'era già. Sta in `DashMotion`; un modello senza corre. Le scrive
  `prova/genera_scatto.py`. Chi ha schivato un colpo ha per 0,25 s un velo chiaro, vestiti compresi (`HitFlash.DodgeMaterial`): lo vede solo lui.
- **Gli effetti di chi corre** (SNZ-111): `run_effects.tscn`, sotto il personaggio e sotto ogni pedina, guarda solo
  `CharacterAnimator`, quindi vale per tutti senza messaggi. A ogni appoggio (`CharacterMotion.Landed`) 4 cubetti di polvere neutra; dall'80 % della
  strada fra passo e corsa, una scia d'aria ogni 0,8 m. Scivolando (SNZ-119)
  un cubetto ogni 0,17 m (`SlideDustEveryMeters`), dai piedi e da dove striscia il corpo: frenando si dirada da sé. Atterrando (SNZ-118) 8 cubetti in cerchio attorno ai piedi (`LandingDust`), con Bassa 4. Scattando (SNZ-113) uno sbuffo dove si parte e stecche di vento sottili, `dash_wind.tscn`, una ogni 0,28 m
  lungo tutta la strada: svaniscono entro 0,45 s e ci sono anche con Bassa, sei su dieci. Niente al passo, da fermi, da morti e senza un pavimento sotto. I
  cubetti li muove `World/CubeSwarm`, un pezzo a sé che chiunque può usare: un `MultiMesh` di grandezza fissa, coi valori nella scena
  (`foot_dust.tscn`, `wind_trails.tscn`); non crea memoria, si ferma in pausa, non si disegna attorno al mirino e si dirada
  con la distanza visibile come i pezzi (con Bassa metà polvere e nessuna scia). Sta in `ScenePreparation`.
- Mischiando le pose una suola può finire sotto il pavimento: il corpo si rialza sul punto più basso.
- **Il colpo con l'arma** sono tre in fila, uno per clic o, tenendo premuto, uno ogni `combat.heldAttackSeconds` (SNZ-221) (`HitMotion`): `attack`, fendente da destra in alto; `attack_2`, rovescio orizzontale da sinistra; `attack_3`, il più pesante, dall'alto. Ognuno comincia da dove finisce quello prima, e
  dopo `ComboSeconds` (1 s) senza colpire si riparte; `attack_draw` è il fendente d'estrazione («Le armi riposte»), e dopo di lui si comincia dal primo. Una specie che ha solo `attack` ripete quello. Da fermi è tutto il corpo, con un mezzo passo solo disegnato;
  camminando le gambe continuano, e il bacino aggiunge metà del suo giro. Caricata 0,1 s, taglio 0,1 s, poi la lama si ferma e torna. **Il danno resta al clic**, deciso come prima. Quale dei tre si vede non viaggia: ogni PC lo ricava dai gesti che arrivano, con la
  stessa regola. A cavallo del secondo esatto la rete può farne vedere uno diverso, fino alla pausa dopo.
- **Quando la lama arriva** lo misura `SwordCut` dall'animazione (`CharacterMotion.SecondsToContact`): cambiare un'animazione non chiede numeri. `World/BlowShow` tiene fino ad allora i segni sul colpito (`GameEvents.BlowLanded`, da cui parte `HitFlash`), e
  poi fa partire le schegge, la fermata della posa (`combat.hitStopSeconds`, `heavyHitStopSeconds`) di chi colpisce e di chi è colpito, e un colpo di camera solo per chi attacca (`hitCameraDegrees`; 0 lo spegne; la mira non si sposta). Un colpo che non è di spada
  si vede subito, come prima. La scia è in `strike_effects.tscn` (`StrikeEffects`): cubetti nell'arco vero della lama fra un fotogramma e l'altro, anche a vuoto. Tutto questo è di ogni PC, senza messaggi.
- **Il tiro con l'arco** (SNZ-163): `bow_ready` (prende la freccia e si mette di fianco), `bow_draw` (tende, a passo costante: la carica dice fin dove), `bow_hold` (tesa, col respiro) e `bow_release` (scocca e torna alla posa da cui comincia `bow_ready`). Tutto il corpo, nella posa di un arciere vero: bacino e gambe a −64°, il busto a −90° (le spalle in linea col tiro), la testa a −40° dalla mira; la freccia sta a 7,25 unità a destra del centro e a 26,5 di altezza, sotto il mento (la testa comincia a 27,5, col bacino abbassato di 0,5); il pugno dell'arco a 25,5, all'altezza della spalla, 15,3 davanti, col braccio quasi teso; la mano che tira va da z 2 a 3,25, accanto all'angolo della mascella, col gomito alto e indietro. Più avanti di z 2 l'avambraccio entrerebbe nella sciarpa. Le clip `bow_` hanno limiti di piega propri: braccio e avambraccio 150°, testa 60°, busto 30°. L'arco, la corda e la freccia li mette il gioco, dritti nel pugno sinistro come nella demo. Le scrive `prova/genera_arco.py`, che con `--misure` dice quanto un pezzo entra in un altro.
- **La parata con lo scudo** (SNZ-191): `shield_raise` (0,133 s: lo scudo è pronto all'ultimo campione), `shield_hold` (1,2 s, ciclo), `shield_block` (0,4 s: il colpo parato, cede fino a 0,067 s e torna), `shield_parry` (0,3 s: la parata perfetta, la spinta ha il culmine a 0,1 s) e `shield_lower` (0,267 s, fino alla posa di `idle`). Solo busto, testa e braccia, come i gesti delle armi: le gambe restano del passo. La guardia: lo scudo dritto, con la faccia al bersaglio (entro 10°) e l'avambraccio quasi orizzontale (24°) davanti alla spalla sinistra; busto girato a destra di 12° e piegato di 5° a destra, spalla sinistra avanti di 1,4 unità, la testa verso il bersaglio; la spada nella destra avanti e alta, la punta che sale. Più dritto di così l'avambraccio entra nella corazza: dalla spalla al gomito il braccio è lungo 3,5 unità. Lo scudo è grande (66 per 80 cm, `SCUDO_*` in `prova/genera_classi.py`) e l'avambraccio gli passa in mezzo; a riposo sta dritto e parallelo al fianco. Visto da davanti in guardia copre il 95% del petto e metà della testa sotto gli occhi, che restano sopra il bordo (coperti all'1%). Nella scivolata, con la mano a terra, la sua metà di dietro va sotto il pavimento. Riposto sulla schiena (capovolto e appoggiato alla corazza), alto fra le scapole con la cima sotto la nuca, largo quasi il doppio del busto, lo attraversano per un attimo le mani camminando e i gomiti nello scatto (fino a 1,4 unità, 7 cm), e da accovacciati i capelli dietro la testa (fino a 1,2): nessun posto della schiena ne è libero. Le scrive `prova/genera_scudo.py`, che con `--misure` dice pieghe, compenetrazioni, dove sta lo scudo e quanto copre.
- **La mappa del dungeon in mano** (SNZ-243): `map_draw` (0,667 s: la pergamena compare arrotolata nella destra a 0,167 s e le mani la aprono da 0,4 s), `map_hold` (2,4 s, ciclo: la testa china scorre la mappa) e `map_stow` (`map_draw` al contrario: si chiude in 0,267 s, sparisce a 0,5 s e finisce nella posa di `idle`). Solo busto, testa e braccia, come lo scudo: si cammina leggendola. Le fa `MapMotion` (in `CharacterMotion`, `IsHoldingMap`, `MapGesture`, `MapTime`): la posa entra e, finito `map_stow`, esce in `BlendSeconds`; cambiando idea a metà il gesto contrario riparte dalla stessa posa. La pergamena è `mod_pergamena_mappa` (`MapScroll`, `map_scroll.tscn`) su un `BoneAttachment3D` di `hand_r`, come la spada; quando si vede e quanto è aperta lo dice `MapScrollOpening` coi tempi della scena, e aprendola l'osso `foglio` si allarga in X e `rullo_l` si allontana. Il disegno della mappa (`MapPicture`, 768 × 512, come la faccia, 3:2) è il materiale della superficie `mod_pergamena_mappa_disegno`. In prima persona lo sguardo scende a `MapPitchDegrees` (−44°, dove `map_hold` tiene la mappa) e, riposta, torna dov'era. Gli altri la vedono con lo stato del corpo (`BodyState.IsReadingMap`).
- **A mani nude** i colpi riusciti sono pugni, destro (`jab_right`) e sinistro (`jab_left`) a turno. Finito un pugno si resta in `guard`
  per 0,5 s, poi in 0,2 s si torna a `idle` o alla camminata, e il prossimo è di nuovo il destro. Da fermi il pugno muove tutto il corpo, gambe
  comprese; camminando le gambe restano della camminata, il bacino aggiunge metà del giro del pugno (10° su 20°) e le cosce lo
  disfano. Un colpo che comincia prima della fine dell'altro parte dalla posa in cui si è, quindi cliccando a ripetizione niente
  scatta. Danno, ricarica e istante del colpo non cambiano.
- **La morte** prende tutto e resta a terra
  finché il personaggio è morto. Li dice chi li sa, con `PlayAttack()`, `IsArmed` (un'arma indossata) e `IsDead`: per il personaggio di questo PC
  `PlayerCombat` e la scena. Per gli altri collegati la loro pedina, `PlayerAvatar`, da ciò che dice
  l'ospite (SNZ-92, §6.1); anche lì i pugni si alternano da sé.
- **Le regolazioni** stanno tutte in `gioco/scenes/gameplay/character_animator.tscn`, come quelle della camera:
  sono presentazione, non bilanciamento. Con `TurnFromSpeed` e `TurnFullSpeed` oltre i 5 m/s le gambe non si girano più e di lato
  si vedono sempre i passi di lato.

**Le icone degli oggetti** (SNZ-199). Ogni voce di `oggetti.json` ha un'icona, `gioco/asset/icone/<id>.png`, che è
l'immagine del suo modello: il campo `model` nomina `asset/modelli/<model>.bbmodel`, e un oggetto senza modello ha
l'icona di ripiego, una cassa grigia (`test-game` lo dice con un avviso). Godot senza finestra non disegna, quindi le
icone non le fa il motore: le scrive `strumenti/icone`, un programma C# senza pacchetti (`strumenti/icone/`) che usa
`IconRenderer` e `ItemIcons` di `Sanzen.Core/Models`. Prende i triangoli del modello a riposo (`ModelMeshBuilder`) e li
proietta in ortogonale, **dritto, senza angolo** (SNZ-81: un'icona piatta, come un disegno 2D del modello): si guarda
lungo l'asse più sottile del modello, così che se ne veda la figura, di fronte (da −Z, il davanti, col su in +Y), di
fianco (da +X) o dall'alto (da +Y, col davanti in su), e a parità di fronte: l'armatura di fronte, la moneta di faccia,
la spada di profilo. Se la figura è lunga per l'altro verso dell'icona (una spada in 1 × 2, un arco in 2 × 1) si gira di
un quarto, e ciò che stava a destra va in su: di fianco è il davanti del modello, la punta di un'arma in pugno. Una luce
fissa quasi dalla camera e un po' dall'alto (ambiente 0,5, diffusa 0,5) fa chiara la faccia vista; le
texture si leggono al texel più vicino, un texel con alfa sotto 128 non si disegna. Il modello riempie il riquadro
fino a 3 px dal bordo, il fondo è trasparente e ogni pixel trasparente che lo tocca, anche d'angolo, è il contorno
`#1a1410`, che lo stacca su ogni fondo. L'icona è di **64 px per cella**: un oggetto di 2 × 1 celle (`width` × `height` della sua
definizione in `oggetti.json`, SNZ-198, che il comando legge come il gioco, da `ItemDef`) ha un'icona di 128 × 64. Gli stessi modelli danno
gli stessi pixel: il comando riscrive un PNG solo se i pixel cambiano, toglie le icone degli oggetti che non ci sono
più e lascia il foglio con tutte le icone, su un fondo scuro e su uno medio, in `build/da-guardare/icone/foglio.png`.
Allo stesso modo (SNZ-303) ogni `asset/modelli/icona_<nome>.bbmodel`, una figura piatta, è l'icona di un'abilità o di uno stato,
`gioco/asset/icone/abilita/<nome>.png` di 64 × 64; anche quella cartella è tutta del comando.
`test-core` (`ItemIconTests`) vuole per ogni oggetto la sua icona, della sua misura e uguale a quella che il comando
scriverebbe adesso: un modello cambiato senza rilanciare `strumenti/icone` è una prova rossa. Le mostra
`InventoryScreen` (`ItemIcon`, in `gioco/src/UI/`) nei posti, nell'equipaggiamento e nelle pile a terra.

**Mani diverse sullo stesso file.** Un `.bbmodel` aperto dalla persona in Blockbench non si tocca finché
lei non l'ha salvato e chiuso. Blockbench desktop riscrive il file su una riga sola, con un altro ordine
delle chiavi: prima di ogni commit si passa `strumenti/verifica_modelli --correggi` (T-063), che lo riporta
alla forma canonica e rende leggibile il diff: toglie `source`, `path`, la cartella da `relative_path` e lo stato
dell'editor; geometria, nomi, uuid e PNG non li tocca. Scrive un file temporaneo accanto e poi lo sostituisce: se
qualcosa fallisce l'originale resta com'era. Un file che non è UTF-8 è un errore e non si riscrive.

I `.voxt` sono ritirati: nessun codice li legge, e `gioco/asset/voxel/` è solo archivio.

**Verificato in T-060**: un clone pulito (senza `.godot/`) importa tutto con una sola `strumenti/import`,
plugin C# compreso: lo script compila il C# prima di aprire il motore. Godot però segna `valid=false` nel
`.import` di un file rifiutato e poi lo salta finché il file non cambia: lo script toglie quella riga prima
di ogni importazione, così un modello sbagliato fa fallire ogni corsa, non solo la prima.

### 7.5 Luoghi e stanze: formato `.livello` (A-12)

Ogni luogo, ogni stanza del dungeon e ogni edificio è un file di testo a strati in `gioco/livelli/`, letto all'avvio da
`Sanzen.Core/Levels` e costruito da `World/LevelPlace` (SNZ-108, A-39). Un file sbagliato ferma il gioco con la schermata
degli errori dei dati, una riga per errore: `prova/campo.livello:31 · strato 2 · Simbolo che la legenda non ha (?)`. Questo è
`prova/dungeon_campione.livello`, accorciato dove ci sono i puntini:

```text
sanzen-livello 1
nome dungeon_campione               // come il file; i nomi sono unici in tutte le cartelle
tipo stanza prova                   // campo_base | citta | prova | stanza_ingresso | stanza | stanza_boss | edificio; poi, per le stanze, la tipologia
ambiente chiuso cripta              // aperto | chiuso, e la scena gioco/scenes/world/ambienti/<nome>.tscn
seme 7
dimensioni 12 6 19                  // x, strati, z, in celle di 1 m

legenda
# pavimento_pietra_scura            // un simbolo, un pezzo di pezzi.json e, se serve, il giro: 0 | 90 | 180 | 270
M muro_pietra_scura
S stipite_pietra_scura
…

strato 0                            // il pavimento; poi «strato 1», dove si cammina, e così via
............
.##########.
…
giri 0                              // facoltativo: il giro di ogni cella, in quarti (0-3)
............
.2130330131.
…
copie                               // pezzi messi al centimetro: x y z in metri, gradi, e se serve scala e luce
torcia 3.5 1.5 1.5 180 luce 2.2 8 ombra
cassa 9.9 0 7.6 6

marcatori
inizio 5 1 16                       // x, strato, z della cella
distruttibile 9 1 7
```

Le regole della sintassi:

- **Le coordinate** partono dall'angolo del luogo: x verso est, z verso sud, e la prima riga di uno strato è il lato nord.
  Lo strato *s* sta fra y = *s* − 1 e y = *s*, quindi si cammina a y = 0. Il giro è quello di Godot attorno a Y.
- **Uno strato** ha z righe di x simboli, senza spazi; `.` è il vuoto, e non va in legenda. Gli strati vuoti non si scrivono.
  Da `//` in poi è un commento, e le righe vuote non contano, ma non dentro uno strato o dei `giri`.
- **Le quote**: un pavimento nello strato *s* si calpesta a y = *s*, e i marcatori di quella quota dicono lo strato sopra
  (*s* + 1). Un pavimento in alto riempie la cella in pianta, ma può essere sottile e stare a qualunque sedicesimo di metro (un
  impalcato messo con `copie` a 3 m, spesso 3/16): il suo marcatore dice lo strato in cui cade la sua cima. Da una quota all'altra si passa solo con un pezzo che ha `ramp`.
- **`copie`**: `<pezzo> <x> <y> <z> <gradi> [scala <n>] [luce <forza> <portata> [ombra]]`. `luce` vale solo per un pezzo che
  ne ha una, e cambia i suoi valori di partenza. I limiti: y da −1 a 32, gradi da −360 a 360, scala da 0,1 a 10, forza e
  portata da 0,01 a 64.
- **`semina`**: `<pezzo> <quanti per cella> su <pezzo> [<pezzo>…]` sparge erba, fiori, ciottoli e foglie sulle celle di
  pavimento fatte di quei pezzi, lontano da ciò che ferma. Solo pezzi che non fermano niente, al più 16 per
  cella. Vuole `seme`.
- **Il tetto**: un luogo ha al più 524 288 pezzi, con le celle, le copie, gli edifici e ciò che è sparso. Un numero fuori dai
  limiti, o che non è un numero (`NaN`, `Infinity`), è un errore con la sua riga.
- **La tipologia** (SNZ-168, dalla 1.38; *proposta del developer, da rivedere dall'architetto*): una stanza del dungeon (`stanza_ingresso`,
  `stanza`, `stanza_boss`) dice la sua tipologia come terza parola della riga `tipo`: `tipo stanza media`, `tipo stanza_boss arena`. È l'`id` di
  una voce di `gioco/dati/tipologie_stanze.json`, che porta le misure (qui sotto, «Le misure per la terza persona»); un nome che il file non
  ha è un errore dei dati con la sua riga, e una tipologia dopo un altro tipo pure. Una stanza senza tipologia si legge, ma il controllo la
  rifiuta (`room_type`). Gli altri luoghi e gli edifici non ne hanno, e il loro `.livello` resta com'era.
- **`edifici`**: `<nome> <x> <z> <gradi> [quota <metri>]` mette un file di `tipo edificio` con la cella più a nord-ovest in (x, z), girato a
  quarti; celle, copie, luci, scatole e marcatori girano con lui, e le sue celle prendono il posto di quelle del luogo (il
  pavimento al posto del prato). Un edificio non ha `ambiente`, e non contiene altri edifici né `semina`. Gli esempi sono
  `edifici/casa`, `bottega_fabbro` (soppalco e scala) e `bottega_erborista` (serra). Due edifici non stanno nelle stesse celle.
- **La quota di un edificio** (SNZ-143) è facoltativa: un numero intero da 0 a 31, in metri, cioè in strati. Con `quota 3` il suo strato 0
  diventa lo strato 3 del luogo, e tutto sale di 3 m: celle, copie, luci, scatole e marcatori (un `uscita … 1 …` dell'edificio diventa
  `… 4 …`), senza cambiare altro, nemmeno i giri a caso. Senza quota, o con `quota 0`, l'edificio sta a terra come sempre, e il piano del luogo è
  identico al bit. Prende il posto solo delle celle del luogo in cui ha una cella sua: quelle sotto restano, quindi **su che cosa poggia lo
  mette il luogo**, di solito un terrapieno di celle (`contenimento` e, in cima, `contenimento_cima`) il cui strato più alto è quello
  della quota; dove l'edificio non ha pavimento (la gronda) si cammina sul terrapieno. Un edificio in quota sta tutto negli strati del
  luogo (quota + i suoi strati ≤ gli strati del luogo); due edifici si possono sovrapporre in pianta se non hanno celle nello stesso strato.
  Ciò che è sparso (`semina`) cade solo sui pavimenti a terra. Per esempio, nella riga dell'edificio:
  ```text
  edifici
  casa 33 12 180 quota 3          // sul terrapieno a +3
  casa 14 1 180 quota 6           // sul terrapieno a +6
  ```
  A un terrapieno si sale con una scala o con le rampe di strada (`rampa_strada`, 1 m ogni 6, dopo l'una l'altra); dove si cadrebbe, un
  parapetto. Il luogo di prova è `prova/quote_campione.livello` (lo scrive `prova/genera_quote.py`): tre rampe da terra a +3, una
  casa a +3, una scalinata larga a +6 e un'altra casa lassù; `strumenti/test-quote` ci cammina e ci corre.
- **`marcatori`**: `uscita nord|sud|est|ovest <x> <strato> <z> [larga <celle>]` (2 celle se non è scritto, dalla prima verso
  est o verso sud), `luce <x> <strato> <z> <forza> <portata> [ombra]` (una luce senza pezzo), e col solo posto `inizio`,
  `portale`, `ingresso_dungeon`, `nemico`, `bottino`, `distruttibile`, `nodo_minerale`, `nodo_erba`, `lotto`, `letto`, `baule`,
  `grande_cassa` (SNZ-254, qui sotto), `bacheca` (SNZ-368: la bacheca degli incarichi della gilda; con E apre la bacheca coi fogli
  appesi, `UI/QuestBoardScreen`, per prendere: BACHECA_QUEST.md §1); `bancone <x> <strato> <z> <dialogo>` (SNZ-368: il bancone delle
  segretarie, col dialogo di `dialoghi.json` che E apre, «Parla con la segretaria»; un dialogo detto da un marcatore ha `"atMarker": true`
  e non è di un mercante; un nodo con `"turnInNext"` elenca gli incarichi pronti, «Ho finito: …», e la consegna va a quel nodo; la
  condizione `quest_ready` vale con un incarico pronto);
  `albero_classe` (SNZ-351: alla gilda, con E apre la schermata dell'albero della classe; nelle stanze
  del dungeon non offre niente, `PlaceUse.Offers`; nella stessa schermata, sotto l'albero, la configurazione della classe: le abilità
  sbloccate, `Rules/Characters/ClassLoadouts`, nei posti della run, quanti ne dice `combat.abilitySlots`, coi comandi `ability_1`…`ability_4`,
  R F T G e LB+X/Y/A/B; la scelta sta in `ClassStanding.Slots`, si salva per classe e l'HUD mostra quei posti; in rete per ora la cambia solo
  chi decide, `MatchClasses.RequestSlot`);
  `punto <x> <strato> <z> <nome>` è un punto con un nome (SNZ-40), che un sistema cerca per nome; quelli della sala del boss hanno la
  loro parola (`BossPoints`, qui sotto): `boss <x> <strato> <z> [0|90|180|270]`, `rinforzo <x> <strato> <z>`,
  `chiusura <x> <strato> <z> [larga <celle>]` (sul bordo della stanza, col lato del bordo; 2 celle se non è scritto) e
  `portale_vittoria <x> <strato> <z>`. Una copia può dire in coda il suo gruppo, `… [luce …] gruppo <nome>` (SNZ-40: `gruppo buio`, le
  luci che il Buio del boss spegne; in gioco il nodo della luce sta nel gruppo `luci_<nome>`);
  `lotto <x> <strato> <z> [0|90|180|270]` ha anche la rotazione dell'edificio che ci si costruisce (SNZ-26; senza, 0);
  `mercante <x> <strato> <z> <mercante>` dice anche chi è, con l'id di `mercanti.json` (SNZ-30), e `struttura <x> <strato> <z> <struttura>`
  quale struttura, con l'id di `strutture.json` (SNZ-27: l'incudine della Fucina, `StructureInteraction`, invito «Lavora: Fucina»). Per ora si
  leggono e si controllano soltanto, salvo il mercante, la struttura e quelli della raccolta (SNZ-34, qui sotto): li fanno agire le loro card,
  con un `IInteraction` (§11.3).
- **La raccolta** (SNZ-34): su `nodo_minerale`, `nodo_erba` e `distruttibile` sta la voce di `raccolta.json` del suo tipo
  (`Gameplay/Gathering/GatheringInteraction`, una per marcatore), al centro della cella, senza giro. L'aspetto (`GatheringLook`) è il pezzo
  intero o quello consumato; ferma chi cammina con le scatole del pezzo, ma non la camera né i colpi. Intero vuol dire che c'è il suo
  **segno**, un'entità ferma dell'ospite (`GatheringMark`, tipo `gathering`) che lui fa nascere per ogni posto intero dei luoghi costruiti e
  toglie quando si consuma: così ogni PC, anche chi entra dopo, vede lo stato dell'ospite, senza RPC né messaggi nuovi (il protocollo resta
  quello di prima). Un nodo intero invita («Raccogli» e il nome della risorsa, `interaction.gather`); usarlo è chiedere il segno come un
  oggetto a terra (`RequestPickup`): l'ospite (`Net/MatchGathering`) guarda la portata (`interaction.reach`, più la tolleranza di rete per un
  client), lo dà al primo e mette la risorsa nello zaino (`MatchItems.DecideGift`); ciò che non entra resta a terra, come le altre pile. Un
  distruttibile non invita: il suo segno porta la `Hurtbox` (`scenes/gameplay/interactions/gathering_hurtbox.tscn`) e un combattente della
  parte degli oggetti con la vita della voce, la stessa identità su ogni PC (`GatheringSpots.CombatantIdOf`); quando la vita finisce Sanzen.Core
  lo dice come un nemico ucciso, senza esperienza, e l'ospite toglie il segno e fa cadere il bottino (`enemies.lootSpread`). Dal primo passo del
  giorno di gioco scritto in `spentSpots` (§8.2) il segno rinasce. Ci sono nel campo base e in `prova/campo_campione`; la regione (T-033) li avrà
  con gli stessi marcatori, senza codice nuovo. In città non ci sono (`PlaceUse`).
- **Le casse** (SNZ-241, `protocolVersion` 35; con la mappa del dungeon di SNZ-243, 34, insieme 36): il marcatore `baule` (`LevelMarkerKind.Chest`, SNZ-261) porta la voce di tipo `chest` (`chest`, il pezzo `baule`, con `store` e `draws`): non si rompe, si apre.
  Non ha segno né combattente: è sempre intero, e invita sempre («Apri il baule», `interaction.open_trunk`); il suo pezzo sta nel luogo come decorazione (col suo verso e le sue scatole), e il marcatore, nella stessa cella, ci mette solo l'invito; usarla apre la schermata
  dell'inventario col pannello della cassa accanto allo zaino (`GatheringBoard.Opened`, `InventoryScreen.OpenChest`, lo stesso `ContainerPanel`
  del corpo, con le pile ai loro posti: `ContainerGrid.Of`). Le regole sono in `Core/Rules/World/Chests` (una griglia per cassa, come i
  depositi): la prima volta che qualcuno la apre l'ospite la riempie con `draws` voci tirate col loro peso (`ChestLoot`) dalla tabella del
  bottino del luogo (`Sim/ChestFill`): in un piano del dungeon quella delle stanze del piano (`bottino_piani.json`, `room`, o il bottino del
  tema), altrove nessuna, e la cassa è un deposito vuoto. Nel dungeon ogni cassa ricorda la settimana del piano (`DungeonFloorPlaces.Week`) e a
  una settimana nuova, il reset, si riempie di nuovo; altrove resta com'è. Il client chiede (`ChestRequest`, 29: la chiave, aprire, prendere una
  pila o tutto, mettere una pila dello zaino, col posto, l'oggetto e la quantità come li vede; RPC `UseChest`); l'ospite (`MatchItems`, in
  `MatchItems.Chests.cs`) guarda la portata come per la raccolta, sposta con `Chests.Take`, `TakeAll` o `Put` (`chest_changed`,
  `inventory_full`, `chest_full`, `chest_unreachable`), salva una volta e risponde con `InventoryUpdate`; la cassa com'è la dice a chi la apre
  e, quando cambia, a tutti (`ChestContents`, 30: la chiave, la voce, la griglia e le pile coi posti; RPC `ShowChest`). Le casse si salvano
  in `chests` (§8.2). Le casse di legno (`crate`) sono distruttibili come barili e vasi, con le schegge di SNZ-244 (SNZ-261: la SNZ-241 le aveva rese apribili per un
  equivoco sul nome). I bauli con marcatore sono quelli delle stanze del dungeon (uno per ogni pezzo `baule`, `LevelCheck` lo vuole raggiungibile), delle case
  e di `prova/campo_campione`.
- **La grande cassa del gruppo** (SNZ-254, `protocolVersion` 37; la 36 è di SNZ-243): il marcatore `grande_cassa` (`LevelMarkerKind.GroupChest`) porta la voce di
  `raccolta.json` di tipo `group_chest` (`group_chest`: griglia 10 × 8, il pezzo `grande_cassa`, col modello
  suo `amb_grande_cassa` dalla SNZ-258: prima era la `cassa` grande `scale` 1,6 volte). Si apre con E come le altre casse, con le stesse regole e gli stessi messaggi (`Chests`, `ChestRequest`, `ChestContents`), e si
  salva in `chests`: nessuna versione nuova del salvataggio. Sta nel campo base vero, davanti alla casa comune (`37 1 33`), e in
  `prova/campo_campione` (`15 1 26`, per `test-gruppo`). Una cassa la cui voce ha `deposit` raccoglie da sola: chi arriva nel luogo costruito che
  la contiene, da un altro luogo (`Rules/World/ChestArrivals`: la prima volta che lo si vede, entrando in partita o rinascendo dal
  salvataggio, non è un arrivo; nemmeno da morti), vi lascia dallo zaino ciò che la regola prende (`Rules/World/ChestDeposits`): gli oggetti dei
  tipi `deposit.kinds` (`resource`, `potion`, `product`), se l'oggetto non dice altro col suo `deposit` in `oggetti.json` (`coin` ha `false`);
  di un tipo in `deposit.keep` restano nello zaino i primi di ogni oggetto (5 pozioni per oggetto: quelle della cintura; l'ospite non sa il
  rombo di chi gioca, che sta nelle impostazioni del suo PC). Armi, armature e gioielli (armature `neck`) restano. Ogni pila va prima sopra le
  pile uguali della cassa, poi nel primo posto libero; ciò che non entra resta dov'era. Decide l'ospite (`MatchItems.Deposits.cs`, ogni 15 passi
  della fisica): sposta, salva una volta, dice a chi è arrivato i cambi del suo zaino (`InventoryUpdate`, come gli altri scambi) e l'avviso
  (`DepositNotice`, 31: la cassa, che cosa è entrato e che cosa no; RPC `ShowDeposit`), e a tutti la cassa (`ChestContents`). Dal SNZ-269 l'avviso a
  schermo non è più una scritta grande: è un avviso piccolo per oggetto («Minerale di ferro ×12 → grande cassa», e «…: non entra e resta nello zaino» per ciò che non è entrato), nella pila in alto a destra (`UI/ToastStack`, `UI/DepositToasts`, `toast.*` in `testi.csv`). A chi entra in partita l'ospite dice le grandi casse che ci sono
  (`WelcomeChests`). **Fucina e laboratorio** contano e consumano anche i materiali della grande cassa del luogo in cui sta chi lavora
  (decisione della persona del 17/12): gli ingredienti dicono quanti ce ne sono fra zaino e cassa (`CraftingRules.Count`/`HasMaterials` con la
  riserva, `IRecipeWork.Reserve`), e lavorare toglie prima dallo zaino, poi dalla cassa ciò che manca (`CraftingRules.Craft` con la riserva,
  `CraftedItems.FromReserve`); la cassa cambiata la sanno tutti.
- **In città** (SNZ-30, `Levels/PlaceUse`) non si costruisce e non si distrugge niente, e il baule non si apre: vale per ogni
  edificio che ci sta, che resta com'è. I suoi pezzi `breakable` si vedono e fermano come gli altri, e i marcatori `lotto`,
  `distruttibile`, `nodo_*` e `baule` non offrono la loro interazione. Negli altri luoghi tutto come prima. Chi costruisce, rompe o
  apre lo chiede a `PlaceUse` prima di farlo. Un passaggio di cui manca ancora il viaggio si chiude con `limite` sul bordo, oltre le
  celle dell'uscita: non ferma la camera, quindi il controllo lo lascia passare.

**I pezzi** (`gioco/dati/pezzi.json`). L'identificatore è quello del modello senza `amb_`. Ogni misura sta entro 32 m dal
centro della cella, `visibleTo` entro 1000 m. Per ognuno:

| Campo | Che cosa dice | Se manca |
|---|---|---|
| `model` o `visual` | Il modello `.bbmodel`, o la scena di `scenes/visual/` se ha un materiale suo o si muove. Senza nessuno dei due non si vede: `limite`, o la sola luce di `luce_lampada` | — |
| `blocksWalk`, `blocksCamera` | Se ferma chi cammina, se ferma la camera e i colpi (§7.3) | sì |
| `boxes` | Le scatole che fermano, `[x0, y0, z0, x1, y1, z1]` in metri dal centro della cella, alla base | la cella intera |
| `ramp` | La collisione di una scala, `[x0, y0, z0, x1, y1, z1]`: un cuneo pieno che sale da `y0` (lato `z1`) a `y1` (lato `z0`), cioè verso nord a 0 gradi, e gira col pezzo. Va da sola o con `boxes` | nessuna |
| `seeThrough` | Ci si vede attraverso, come una vetrata. Ciò che ferma lo dicono `blocksWalk` e `blocksCamera`; questo dice al controllo che non nasconde: va bene nel muro di un edificio, non sul bordo di un luogo né in un dungeon | no |
| `breakable` | Si rompe: il controllo dei luoghi non lo conta | no |
| `closed` | Di una grata aperta, il pezzo della stessa grata chiusa (SNZ-399): posata nel vano della chiusura della sala del boss, allo scontro il gioco nasconde la copia e ci mette questo pezzo, con le sue scatole, e a scontro finito torna l'aperta | il pezzo non cambia |
| `turns` | Una cella senza un giro scritto si gira a caso, col seme | no |
| `descent` | È la discesa al piano più in basso (SNZ-38): un pozzo senza pavimento, con la sua `ramp` che scende sotto `y = 0` (il file è rifiutato senza). Il controllo dei luoghi non lo conta come buco: le celle che le sue scatole e la sua scala coprono hanno pavimento a quota 0 e al fondo della rampa, sotto lo 0 non cerca fessure nelle loro colonne, e per quella rampa non conta la pendenza massima né il pianerottolo in fondo. Larghezza della scala, soffitto e marcatori valgono come sempre, e un buco senza il pezzo resta `open_edge`. `LevelTrialCheck` fa scendere il personaggio dal marcatore `portale` fino in fondo (per questo l'architrave sul pianerottolo, `grotta_discesa` boxes, parte 0,5 m più in là: la testa di chi scende a 45° non lo urta) | no |
| `castsShadow` | Se fa ombra: no per terreno, soffitti e ciò che è sparso | sì |
| `lowShare` | Quante copie restano con la distanza Corta (tre quarti con la Media) | non si dirada |
| `visibleTo` | Oltre quanti metri non si disegna (arredi piccoli), e dove si spegne la sua luce | sempre; in un edificio la luce si spegne a 14 m |
| `hides` | Il raggio della chioma, che nasconde il bordo all'aperto ma non ferma | 0 |
| `light` | Dove sta la luce, colore, forza, portata, se trema (`flickers`) e se è la luce del giorno che entra da un'apertura (`daylight`, SNZ-24): segue la forza del sole, e di notte, anche con la luna, è spenta | nessuna |

**Uguale per tutto il gruppo.** I luoghi e `pezzi.json` entrano in `contentHash` (§11.5): chi ha un muro diverso non entra
nella partita. Il caso è solo quello del `seme`, con un generatore di soli interi (`LevelRandom`), che non dipende dalla
versione di .NET; i giri a quarti sono conti esatti, e la scatola di un pezzo messo di traverso si gira al quarto più vicino.
Le celle piene vicine diventano una scatola sola: in un muro non restano spigoli in cui impigliarsi.

**I luoghi in gioco** (SNZ-24). I luoghi del gioco sono il campo base e la città (`tipo campo_base` e `tipo citta`, fuori da `prova/`).

- `PlaceMap` (Core/Levels) dà a ognuno il suo posto nel mondo (§6.4) e dice dove si comincia, dove portano le uscite e se un viaggio è vero. `GamePlaces`
  (`gioco/src/World/`) costruisce il luogo la prima volta che serve e mostra quello in cui sta il personaggio di questo PC, chiunque ce l'abbia
  messo. La scena resta `test_play.tscn`: coi comandi di prova le partite salvate lì si riaprono lì, senza cominciano dal campo base.
- **Nel salvataggio** `location` è il nome del luogo coi metri dal suo angolo. Un luogo che non c'è più, o un punto fuori dal luogo, vale l'`inizio` del campo.
- **Le uscite**: valgono solo i marcatori `uscita` scritti nel luogo (`Level.Markers`), non quelli dei suoi edifici (`LevelPlan.Markers`). Dal campo si va
  in città, dalla città al campo. Si usa con `interact` quando c'è l'invito («Vai in città», «Torna al campo base»), e si arriva 4 m dentro
  l'uscita dell'altro luogo, girati verso l'interno: quel tratto va lasciato libero.
- **Ognuno viaggia per conto suo** (D-40). L'ospite decide senza messaggi nuovi: lo stato di un client che salta da un'uscita al suo arrivo è un viaggio
  (`PlaceMap.IsTravel`, poi `MoveAuthority.Arrive`); ogni altro salto torna indietro. L'ospite tiene costruiti tutti i luoghi, perché guarda il terreno di tutti.
- **«Lotto libero»** (`PlotHint`) si legge su un lotto, 18 × 16 m attorno al marcatore, e fino a `interaction.reach` metri dal bordo; un invito ha la precedenza.

**Il manichino d'allenamento** (SNZ-134). Il pezzo `manichino_allenamento`, in qualunque luogo: basta una riga di `copie`. La sua scena ha `World/TrainingDummy`, e chi costruisce un
luogo lo fa entrare in partita (`TestPlay.Dummies`, `TrainingDummies.Enter`). Per Sanzen.Core (`Rules/Combat/TrainingTarget`) è un combattente della parte `Objects`, che solo i giocatori
colpiscono, e `IsUnbreakable`: il colpo arriva, la vita non cambia, quindi niente morte, esperienza o bottino. Non è un'entità della rete: l'identità viene dal luogo e dal suo numero fra
i manichini del luogo, uguale per tutti, e il colpo arriva a ogni PC con `HealthUpdate`. **Da che parte** lo decide ogni PC da dove vede chi colpisce: per chi colpisce correndo proprio
sulla diagonale due PC possono scegliere due parti vicine. `blocksCamera` è `false`: se no la sua scatola fermerebbe i colpi (§7.3). **La reazione** comincia da `TrainingDummy.Hit(da dove,
in che punto)`, quando il colpo si vede arrivare (`GameEvents.BlowLanded`, §7.4 «Il colpo con l'arma»). Le animazioni sono in due librerie, usate a turno, perché `AnimationPlayer` non ricomincia né
sfuma un'animazione in sé stessa. A riposo
dondola (`idle`) solo se è sullo schermo (`VisibleOnScreenNotifier3D`) ed entro `SwayDistance` dalla camera, 20 m: se no non gira niente. `CubeSwarm` senza cubetti si spegne.

**I nemici** (SNZ-21). Un nemico è uno stadio di una specie di `specie.json`: la scena `scenes/gameplay/enemy.tscn` (`Gameplay/Enemies/Enemy`, un
`CharacterBody3D` sul livello dei corpi, che la camera non sente) monta l'aspetto `visual` dello stadio, con le animazioni `idle`, `walk`, `attack` e `death`, e il
combattente di `Sim/EnemyCombatants` (vita, danno, riduzione e abilità dello stadio; la specie e lo stadio vanno negli eventi). Il codice non conosce le specie.
- **Chi decide.** È un'entità dell'ospite che si muove, col testo `specie/stadio/identità`: nasce su ogni PC con lo stesso combattente, e la vita la manda l'ospite
  come quella di tutti (`HealthUpdate`). Pensa e si muove solo su chi decide; sui client si vede dove dice l'ospite, e il suo combattente sta lì (da lì viene il segno
  di un suo colpo). I suoi attacchi li conta (`Gestures`) e il numero viaggia nel posto dei salti dello stato del corpo (`IShownGestures`): chi guarda fa partire
  `attack` quando cambia. La prova a più processi è la partita dei nemici di `strumenti/test-combattimento` (`CombatProbe.Enemies.cs`).
- **Il cervello** (`Core/Rules/Ai`, §11.3) è scelto da `brain` fra quelli registrati in `SimulationBuilder`; oggi `chaser`. Riceve `AiPerception` (i giocatori vivi, con
  «c'è un muro in mezzo?», i rumori di questo passo, l'avviso di un vicino, chi l'ha appena colpito) e `EnemySelf` (dove sta e guarda, il suo posto, la pattuglia, i sensi,
  la portata del suo attacco, ciò che ricordava), e restituisce `AiIntent`: ciò che ricorderà (`AiMemory`), dove va e con che passo, dove guarda, chi attacca, se avvisa i vicini.
  Gli stati: fermo o di pattuglia → in allerta, girato verso il rumore (`enemies.alertSeconds`) → va a vedere → cerca intorno (`enemies.searchSeconds`) → torna; chi vede
  davanti a sé (entro `senses.sightDistance` e `senses.sightDegrees`, senza muri) lo insegue, e lo segue anche alle spalle fino a `senses.giveUpDistance`; perso di vista,
  cerca dove l'ha visto l'ultima volta; oltre la rinuncia torna al suo posto. Chi lo colpisce lo fa inseguire, anche oltre la rinuncia per `senses.grudgeSeconds` dal
  colpo, così un arciere lontano non colpisce senza risposta. Lo sguardo (`Rules/Ai/Sight`) lo usa anche `EnemyPack`: chi non insegue cerca il muro in mezzo con un raggio
  solo per chi ha nello sguardo e per chi l'ha colpito. Chi si mette in allerta, o comincia a inseguire, avvisa i
  vicini entro `senses.alertRadius`, che si mettono in allerta senza avvisare a loro volta.
- **I rumori** (`Rules/Ai/Noise`, `noise` in `parametri.json`): passi, corsa, scatto, scivolata, atterraggio, colpi che arrivano e proiettili che si piantano. Accovacciati
  i passi valgono `noise.crouchShare`: è il gancio della furtività (SNZ-185). Un nemico sente un rumore fino al suo raggio per `senses.hearing`; un muro fra i due (lo strato
  `camera`, misurato da `Gameplay/Enemies/EnemyPack` con un raggio) ne lascia passare `noise.wallShare`.
- **L'icona dell'attenzione** (SNZ-222, `Core/Rules/Ai/Awareness`, `enemies.awareness` in `parametri.json`): sopra un nemico che sta per notarci un'icona piccola
  nello stile «Forgia» (`UI/AwarenessMarks`, disegnata da `UI/AwarenessPainter`, tipo di tema `AwarenessPainter`). La ricava chi lo fa pensare dalla memoria del cervello,
  a ogni passo (`Enemy.Awareness`): calmo, di pattuglia o di ritorno nessuna icona; in allerta il punto di domanda e l'arco color brace che cresce fino a
  `awareness.alertFill`, andando a vedere fino a `awareness.investigateFill` (meno di 1); quando insegue il punto esclamativo e l'arco rosso, pieno; cercando il punto di
  domanda cenere, con l'arco che si svuota nel tempo della ricerca; poi sparisce. È l'attenzione del nemico verso il gruppo, la stessa per tutti (i rumori non dicono chi li
  ha fatti); ognuno la vede entro `awareness.showDistance` metri dal suo personaggio. Per viaggiare con lo stato del nemico sta in un byte (`Awareness.Pack`/`Unpack`: il
  segno nei due bit alti, quanto è piena in 64 gradini). **In rete** (SNZ-234, `protocolVersion` 31, che con gli slot di SNZ-209 è diventato 33 in pre-dev) il nemico è un `IShownMark`: il suo `Mark` è quel byte, e
  `ReplicatedBody` lo pubblica in `NetMark`, una proprietà a parte dello stesso `MultiplayerSynchronizer`, con la nascita e poi solo quando cambia
  (`ReplicationMode.OnChange`, al più a 20 Hz con `DeltaInterval`), coi peer del filtro di visibilità dello stato. Sul client arriva subito, senza
  l'interpolazione della posizione, in `Enemy.Mark`, che la scrive in `Enemy.Awareness`: `AwarenessMarks` la legge come sull'ospite. Calmo, il nemico non
  manda niente; mentre l'icona cresce o si svuota cambia al più 20 volte al secondo, un byte di valore per volta (più l'intestazione del sincronizzatore).
- **Le icone degli stati** (SNZ-302, docs/ABILITA_CLASSE.md §7): accanto all'icona dell'attenzione, entro la stessa `awareness.showDistance`, una per stato
  (provocato, in fiamme, congelato, il gelo del boss coi puntini delle cariche, temprato col fiocco spento), in fila e centrate sopra la testa; da provocato lo scudo
  rosso sta al posto dell'icona dell'attenzione. Quali e quanto è pieno l'arco li dice `Core/Rules/Combat/StatusDial` dagli stati del combattente (`CombatStatuses`, che
  sul client arrivano con `StatusUpdate`): l'arco si svuota dal tempo visto alla partenza (`Drain`), perché chi guarda sa solo quanto resta. Le disegna
  `UI/StatusPainter` (tipo di tema `StatusPainter`) con le icone di `asset/icone/abilita/stato_*.png`, o un tondo del colore dello stato finché mancano. Lo stesso
  pittore mostra nell'HUD, sotto la vita di chi gioca, «protetto» quando un compagno lo protegge (non lo scudo che uno alza da sé). L'HUD ha subito sopra la vita, in una riga allineata a sinistra con lei che si nasconde con le barre (SNZ-379), le due
  abilità dei posti (`UI/CombatHud.Abilities`, tipi `HudAbilities` e `HudAbility…`): l'immagine di `asset/icone/abilita/<id>.png` (o un quadrato del colore
  dell'effetto), il tasto sotto, dal dispositivo usato per ultimo (col controller `hud.ability.chord`, «LB+X»), l'ombra della ricarica dal basso coi secondi, grigia
  se non partirebbe, il bordo arancio o azzurro sulla freccia incoccata (`Core/Rules/Combat/AbilityDial`); col dorsale tenuto le icone si ingrandiscono.
- **L'attacco**: il cervello lo chiede entro `enemies.attackReach` della portata dell'attacco, la prima abilità dello stadio (con la strada del balzo: `EnemyAttack.Reach`);
  se l'abilità è pronta il nemico si ferma e prepara il colpo, girato verso il bersaglio, fino all'istante dell'abilità (`windupSeconds` in `abilita.json`, l'istante
  del colpo dell'animazione `attack` in `asset/ELENCO.md`; senza, `enemies.windupSeconds`), poi colpisce con la sua abilità come i giocatori (`AbilityCaster`,
  `TargetFinder`). Quando il gesto comincia, su ogni PC (`EnemyPack.AttackBegun`), chi sta entro la portata ha il segno «sta per colpire»
  (`OffscreenMarks.Show(MarkKind.Threat, il nemico, l'istante del colpo)`, che si vede solo da fuori schermo) e `PlayerCombat.Targeted()`.
- **Lo spostamento mentre attacca** (SNZ-175, `lunge` nell'abilità; i conti in `Core/Rules/Ai/EnemyAttack`): tratti `{ fromSeconds, toSeconds, metres }` dall'inizio
  del gesto, a velocità costante, la strada che la clip presuppone (§7.4 «Chi si sposta mentre attacca»). Al distacco (l'inizio del primo tratto) il nemico fissa la
  direzione verso il bersaglio e la parte di strada che farà: tutta se basta, meno se il bersaglio è più vicino, così il colpo cade `stopShort` metri prima di lui.
  Il colpo va dritto dove balza: chi si sposta di lato al distacco, o scatta (SNZ-113), lo schiva. La portata che il cervello usa conta la strada fino al colpo
  (`EnemyAttack.Reach`), e il nemico non fa altro finché lo spostamento non finisce. Lo usa la Larva di Pozzo: balza di 2,5 m in 0,17 s e morde all'altezza della
  testa, che è l'altezza della clip (la persona, 16/12/2026); il colpo è quello di `melee_arc`, che conta solo l'orizzontale.
- **Come combatte** (SNZ-223, `tactics` nello stadio, `Data/Definitions/EnemyTactics`; senza, combatte da fermo come prima). Goblin, ragno e larva
  usano lo stesso cervello con numeri loro. Le scelte stanno in Sanzen.Core, il gioco le esegue:
  - **La schivata** (`Rules/Ai/DodgeReflex`): chi decide il nemico mette `Combatant.Evade`, e `Damage` lo chiama quando un colpo sta per arrivare,
    prima dello scudo e del dash. Se chi colpisce gli sta nello sguardo (`Sight`), se non sta preparando un suo attacco, non barcolla e non sta già
    schivando, e se è passato `dodgeCooldownSeconds` dalla schivata di prima, schiva con la probabilità `dodgeChance`: all'indietro, via da chi
    colpisce (la parte `dodgeBackShare`), o di lato, a caso. Fa `dodgeMetres` in `dodgeSeconds`, guardando ancora il bersaglio, e per quei
    secondi i colpi non lo toccano (`Combatant.Dodge`, come il dash: si pubblica `CombatantDodged`). Il caso lo tira `Enemy.Roll`, che le prove
    fissano. Il colpo di un giocatore si decide al clic (§7.4 «Il colpo con l'arma»): la schivata comincia lì, prima che la lama arrivi a vista.
    Sugli altri PC il nemico si sposta dove dice l'ospite e il velo della schivata (`HitFlash.ShowDodge`, `enemy.tscn`) arriva con
    `HealthUpdate.Dodged`, come per il dash. Le clip di schivata e di passo laterale non ci sono ancora (le chiede SNZ-223 al Voxel artist): intanto si vede la camminata.
  - **Il riposizionamento** (`ChaserBrain`, in inseguimento con un bersaglio in vista): col suo attacco carico gli va addosso e lo attacca;
    mentre si ricarica gli gira attorno a `ringMetres`, di `circleStepDegrees` per meta, guardandolo, verso la schiena, e oltre `flankDegrees`
    dalla sua faccia (90 il fianco, 180 la schiena) resta lì. Ferito (sotto `retreatHealthShare` della vita) sceglie a caso, con probabilità `retreatChance`, se ritirarsi: per al più `retreatSeconds`, e raggiunto torna ad attaccare; dopo, o se rinuncia, non sceglie di nuovo per `retreatPauseSeconds` (SNZ-239). In svantaggio (entro `crowdMetres`
    più giocatori che nemici, lui compreso) si tiene a `retreatMetres` e attacca solo chi gli arriva a tiro. Un altro nemico a meno di
    `spacingMetres` lo spinge via dalla sua meta, e gli fa girare attorno al bersaglio dall'altra parte (a parità decide l'identità): due nemici
    vicini si dividono. Il gioco gli dà dove guarda ogni giocatore (`SensedPlayer.Yaw`), gli altri nemici (`AiPerception.Allies`), la sua vita e
    se l'attacco è carico (`EnemySelf`). Le prove: `DodgeReflexTests`, `ChaserTacticsTests`, `EnemyTacticsDataTests` (livello 1); in
    `EnemyCheck` un goblin schiva il colpo annunciato del personaggio e non il secondo, e due goblin si dividono attorno a lui (livello 2); in
    `test-combattimento` Dario vede la schivata decisa dall'ospite (livello 3).
- **Il corpo** (SNZ-175, `body` nello stadio: `radius`, `height`, `eyeHeight`): la capsula che urta, quella da colpire (più larga dello stesso tanto che nella
  scena) e l'altezza degli occhi. Senza, vale la scena, fatta per il goblin.
- **Le luci** (SNZ-175): l'aspetto può avere accanto a `Model` un secondo `AnimationPlayer`, `Glow`, con animazioni degli stessi nomi; parte insieme a quella del
  modello, su ogni PC, se ce l'ha. Nel Ragno di Lume fa pulsare le uova e la luce dell'addome, e le spegne alla morte.
- **La morte**: `EnemyKilled` come per tutti; l'animazione `death`, e dopo `enemies.corpseSeconds` chi decide lo toglie. Il bottino lo tira `Rules/Inventory/LootTable`
  (ogni voce per conto suo, con `chance` e `count`; `Piles` ne fa pile mai oltre `maxStack`) e dalla SNZ-214 non cade a terra: resta nel **corpo del nemico**.
  Chi decide (`EnemyPack.Fall` → `MatchDeaths.EnemyFell`) lo mette nella partita (`Corpses.Fall`: il morto è il combattente del nemico, `enemy` la specie e lo
  stadio), salva e lo fa nascere per tutti come entità `corpse` (`CorpseLook.Species`, `Stage`). Il nodo `Gameplay/Corpse` monta l'aspetto dello stadio fermo
  alla fine della clip `death` e non si vede finché c'è il combattente del nemico che muore (`Main.IsLying`): il passaggio non si nota. Si fruga come quello di un
  compagno (§6.1 «Svuotare un corpo»), con l'invito `interaction.enemy_corpse` («Fruga ‹nome della specie›», nella lingua di ogni PC). Svuotato, chi decide lo fa
  rinascere vuoto: sfuma in `enemies.fadeSeconds` (la trasparenza dei pezzi) e poi lo toglie. Senza bottino non c'è corpo. Non frugato resta, anche dopo il
  salvataggio: nella regione fino a `enemies.corpseDays` giorni (`Corpses.Expire`), nel dungeon fino al reset. Le zone di bottino dei piani restano pile a
  terra; `enemies.lootSpread` vale ancora per i distruttibili (SNZ-34). Le prove: `EnemyCorpsesTests` (livello 1), in `EnemyCheck` il goblin ucciso → corpo →
  E → bottino nello zaino → corpo sparito (livello 2), in `test-combattimento` Dario ed Enea vedono lo stesso corpo e prendono insieme la stessa pila: la
  prende uno solo (livello 3). Chi uccide un personaggio se lo ricorda
  (`Combatant.Victims`), e `PlayerKilled` dice la sua specie, il suo stadio e i tags della classe della vittima.
- **Dove compaiono**: per ora solo col comando di prova **G** (`TestPlay.SpawnEnemies`), uno per stadio di ogni specie davanti al personaggio (dalla 1.40 anche il
  ragno e la larva); i marcatori `nemico` dei
  luoghi e i biomi li useranno le loro card. Si muovono in linea retta, senza navigazione.

**Come si disegna.** Ogni pezzo è un `MultiMesh` per blocco di **16 × 16 celle** (`PieceBlock`), così ciò che è fuori vista
non si disegna; una scena con altro oltre alla mesh (le scintille di una torcia) resta una scena per copia. Una luce di un
edificio si spegne oltre i 14 m, un fuoco oltre i 16. Niente codice a ogni fotogramma, salvo il tremolio delle luci. I conti, dalle
posizioni e dai triangoli dei pezzi, con la camera a 1,7 m e le ombre del sole a 60 m (senza finestra il motore non disegna:
i numeri veri li legge la persona con F11):

| Lato del blocco | Campo campione: chiamate · migliaia di primitive (con le ombre) | Regione di 120 × 120, 16 campi accostati |
|---|---|---|
| ogni copia da sola | 1 810 · 209 | 15 692 · 1 869 |
| 8 celle (il valore di partenza degli ottanti di `GridMap`, che si può cambiare) | 249 · 278 | 2 089 · 2 275 |
| **16 celle** | **152 · 381** | **1 068 · 2 666** |
| 32 celle | 54 · 416 | 459 · 3 496 |
| tutto insieme | 54 · 416 | 75 · 7 230 |

Se tutti i pezzi facessero ombra, quelle del campo sarebbero 765 mila primitive e non 68: `castsShadow` conta più del blocco. Una
regione fitta di erba come il campo supera il milione di §7.6: vuole meno erba o un `visibleTo`. `GridMap` non si usa: mette i
pezzi solo nelle celle e non li dirada, quindi erba, rocce e arredi starebbero comunque in un `MultiMesh`. Le sue
chiamate dipendono dal lato degli ottanti come qui da quello del blocco: non è stato costruito.

**Nel dungeon i blocchi sono da 64 celle** (SNZ-263, `LevelPlace.DungeonBlockSide`), per i pezzi senza `visibleTo`: il piano composto è un luogo
solo, largo oltre cento metri, e con blocchi da 16 celle aveva 646 blocchi quasi vuoti, tutti dentro i 100 m della camera: oltre 500 chiamate
di disegno (sopra 400 secondo la persona) contro le 139 di adesso, stesso aspetto. Un pezzo con la sua distanza (`visibleTo`: funghi, ragnatele,
muschio) resta a blocchi da 16, perché la distanza si misura dal mezzo del blocco. Le chiamate si stimano senza finestra con
`strumenti/test-carico` (`DrawLoadCheck`, anche dentro `test-game`): per ogni stanza, per il piano 1 e per i luoghi all'aperto, dal campo
visivo della camera da molti punti e giri; il tetto del dungeon è `drawCalls.max` di `gioco/dati/prestazioni.json` (200), quello del campo base e
della piazza (`maxOpenAir`, 700) è solo un argine: lì le chiamate sono ancora oltre 590.

**Di un piano si disegnano solo le zone che si vedono** (SNZ-266, `FloorSight` in Sanzen.Core, `FloorSightShow` nel gioco). Le zone sono i
rettangoli dei pezzi e dei raccordi del piano (`FloorAssembly`), che tengono anche i loro muri; due zone sono collegate se un confine le unisce.
Quando il piano nasce, `FloorSight.Seeing` traccia in pianta le linee di vista da ogni zona (una cella su tre, 128 direzioni, fino alla fine
della nebbia del dungeon) fermandosi ai muri, cioè alle scatole che fermano personaggio o camera fra 1 e 3 m d'altezza: 200-280 ms per piano,
sotto «Caricamento…». Si mostrano la zona del personaggio di questo PC, quella della camera, le zone collegate (`dungeon.linksSeen` di
`grafica.json`) e quelle che le linee di vista raggiungono; le altre si nascondono (`LevelPlace.ShowZones`), i corpi e le luci restano. In
gruppo ognuno vede le sue: niente viaggia in rete. Nei piani i pezzi senza `visibleTo` stanno in un blocco per zona. `test-carico` misura tutti
i piani e controlla, con una griglia di raggi della camera da ogni punto e giro, che nessuna zona nascosta entri nel campo prima della nebbia;
il tetto dei triangoli visibili è `drawCalls.maxTriangles` di `prestazioni.json`. Numeri del punto peggiore, prima e dopo: 403-495 mila
triangoli contro 204-324 mila, 74-118 chiamate contro 79-122. La vista del dungeon (`dungeon.view`) resta 50/90/100 m: con le zone, portare la
camera a 60 m toglieva l'1% dei triangoli (piano 1: 178 contro 176 mila) e avrebbe avvicinato la nebbia. Le facce nascoste fra pezzi vicini
non si tolgono: i modelli già non hanno quelle interne (la faccia senza texture), le facce sul bordo della cella sono il 9% del soffitto e
servono dove il pezzo vicino manca, e toglierle vorrebbe una mesh per ogni combinazione di vicini, cioè più chiamate.

**Tempo di costruzione**, sul PC di sviluppo, senza finestra: il campo (2 947 pezzi, 179 scatole) 47-53 ms la prima volta, che
legge anche i modelli, e 4-7 ms poi; il dungeon 38 e 0,5-2 ms. Nasce sotto «Caricamento…» (§7.6), e il registro lo scrive
(`[livelli]`); se non si costruisce si torna al menu con l'avviso.

**Il controllo** (`Levels/LevelCheck`, provato a livello 1 su ogni file di `gioco/livelli/`) lavora su ciò che ferma davvero,
edifici compresi: al chiuso un soffitto alto abbastanza, nessun buco nei muri, corridoi, stanze e porte con le misure qui
sotto, a ogni quota; all'aperto un bordo che non si passa e alto 4 m, contati da terra e (SNZ-143) da ogni metro intero a cui si
cammina sotto il cielo, perché da un terrapieno a +6 il bordo deve arrivare a 10; dappertutto, scale, parapetti e marcatori in cui si
arriva a piedi, anche dalle scale, e le porte degli edifici del luogo libere per 3 m sopra il pavimento, a ogni quota. I soppalchi sono provati con un edificio di prova (`StairsSample`) e con quello del fabbro; far
salire il personaggio è di SNZ-110. Gli arredi li guarda `BuildingMeasuresTests`, su ogni `tipo edificio`: un cerchio largo 2 m
parte dalla porta e, a ogni piano, deve arrivare alle scale e accanto a ogni arredo; e fra 1,9 e 2,35 m dal pavimento, a più di 1 m
dai muri, non ci dev'essere niente a mezz'aria, nemmeno ciò che non ferma la camera.

**I cunicoli** (SNZ-249): il controllo cammina due volte, in piedi (`player.standHeight`) e accovacciato (`player.crouchHeight`, entrambi da
`parametri_provvisori.json`; i valori di base di `LevelMeasures` sono gli stessi e una prova li tiene uguali). Un marcatore si
raggiunge se ci si arriva in uno dei due modi, e un bordo aperto o un vuoto contano come sempre. Una parte stretta (non in un quadrato largo
come il corridoio) col soffitto fra l'altezza da accovacciati (inclusa) e quella in piedi è un **cunicolo**: non è `low_ceiling` né
`narrow`, e non è una fessura (`prova/controlla_soffitti.py` conta `cunicolo_dritto` e `cunicolo_curva` come roccia). Un soffitto più basso
dell'altezza da accovacciati, o una frana nel cunicolo, ferma anche l'accovacciato: il bottino di là è `unreachable`. La stanza di prova è
`gioco/livelli/prova/cunicolo_campione.livello` (`--luogo=cunicolo_campione`), con le prove `LevelCrouchTests`; `prova/controlla_cunicoli.py`
non chiede di dichiarare le celle dei due pezzi.

**Il campo base** (SNZ-24) è `gioco/livelli/campo/campo_base.livello`, 76 × 81 m, con la casa comune in `edifici/casa_comune.livello`: scritti a
mano, nessuno script li rigenera. Il bordo è la montagna («La conca», qui sotto): la sua linea va da 4, 13 a 72, 77. Il campo ha un marcatore `inizio`, quattro
`lotto` e un'`uscita sud` larga 6 verso la città, la sola via, nel passaggio fra le rocce, chiusa dal portone (`montagna_porta`), che si attraversa con l'invito «Vai in città» (§6.4); niente
portale, perché ai dungeon si va dalla città. I quattro `letto` e il `baule` sono marcatori della casa, quindi di `LevelPlan.Markers` e non di `Level.Markers`; lo sono anche
le due `uscita` della casa, la porta e quella sul laghetto, che **non portano fuori dal campo**: chi fa i viaggi guarda solo `Level.Markers`. Un lotto è di 18 × 16 celle e il suo
marcatore sta nel mezzo: l'edificio va con la cella più a nord-ovest 9 celle a ovest e 8 a nord del marcatore, girato di 270 nei due lotti a ovest e di 90 in quelli a est, così la
porta guarda il fuoco (casa e Laboratorio, profondi 17, nei lotti a ovest partono una cella più a est, per stare a filo della strada). Chi costruisce toglie il `lotto_vuoto` che sta
lì. Fra due cose che fermano restano almeno 1,2 m, o meno di 0,7: in mezzo il corpo, largo 0,8, si incastra.
Con SNZ-26 questa regola la fa il codice, non chi scrive il livello: la rotazione sta nel marcatore (`lotto 18 1 38 270`), e `Plots.Placement`
gira l'edificio della struttura (`visual`), lo mette a filo del lato del lotto verso cui guarda la porta e lo centra sull'altro asse.
All'avvio `LevelLibrary.Load` controlla che l'edificio di ogni struttura ci sia (`level_unknown_building`) e stia in ogni lotto di ogni luogo
(`level_outside`), sulla riga del lotto.

- **La casa comune**: davanti, di legno, 22 × 14 m, una sala aperta fino al tetto e quattro camere; dietro, scavate nella montagna, la cucina con la dispensa, la sala delle armi e dei
  trofei e la sorgente calda, con l'uscita sul laghetto («Gli interni nella roccia»). Nessuna stanza ha una funzione o un proprietario. La cucina ha i suoi pezzi (SNZ-138): la stufa con piano e cappa, il paiolo,
  il lavello, la mensola con le stoviglie e il tagliere.
- **Le luci**: coi quattro lotti costruiti, in ogni ordine di Fucina, Laboratorio e case, da ogni punto se ne contano al più 8, di cui 2 con le ombre (contate a 1,5 e 6 m da terra; quelle che non sfumano
  a 20 m, le altre dove si spengono). Per starci, nelle stanze piccole di casa, Laboratorio e casa comune c'è `luce_camera`, che si spegne a 9 m. Chi aggiunge una luce qui le riconta.
- **Sott'acqua**, dove la riva finisce nel largo, il fondo scende di 6 cm e il modello non ha quella faccia: la coprono copie di `terreno_terra` in scala 0,625 a y = −1.

**La conca** (SNZ-136): i pezzi per chiudere un luogo all'aperto con una montagna. Li mostra tutti montati `gioco/livelli/prova/conca_campione.livello`, 64 × 64 m,
che scrive `prova/genera_conca.py`.

- **Le pareti** sono copie con l'origine **sulla linea della conca**, nel mezzo del modulo: la roccia sta fuori, profonda 4 m, quindi il luogo ha 4 celle di bordo per
  lato, col terreno anche lì sotto. Gradi: 0 la parete a sud (guarda a nord), 90 a est, 180 a nord, 270 a ovest. `montagna_a`, `_b`, `_c` sono larghe 8 m, `montagna_corta` 4, `cascata_stretta` 8, `cascata`
  e `montagna_passaggio` 16. La collisione è a celle intere, dalla linea, e sale dritta da terra a 10 m: la faccia irregolare sta
  fino a 1 m più dentro. Dove due pezzi si toccano il profilo è uguale in tutti, e la texture si prende dal posto: la giunta non si vede.
- **`montagna_angolo_dentro`** ha l'origine dove due linee si incontrano e prende 4 m di tutte e due: 0 l'angolo a sud-est, 90 nord-est, 180 nord-ovest, 270 sud-ovest. È il solo che esce
  dalla linea, a gradini di celle: di 3 m lungo le pareti, di 2 nel mezzo. Un lato libero è lungo quindi 8 m più i moduli. **`montagna_angolo_fuori`** è uno sperone di 4 × 4 m: a 0 gradi sta a sud-est
  della sua origine e si vede da nord e da ovest; le pareti ripartono 4 m più in là.
- **`montagna_passaggio`** sta sul bordo del luogo: l'`uscita` è nell'ultima fila di celle, larga 6. `montagna_porta`, nello stesso posto e con gli stessi gradi, lo chiude.
- **Il crinale** (`crinale_a`, `_b`, alti 36 e 28 m, da 6 m dietro la linea) e **le vette** (`vetta_alta`, `vetta_larga`, 56 e 46 m, da 24 m dietro) si posano sulla stessa linea delle pareti e con gli
  stessi gradi, a y = 0: un crinale ogni 24 m, una vetta ogni 40 o più. L'origine sta nella pianta, la montagna ne esce. Non fermano, non fanno ombra e **non seguono la distanza visibile**: il loro
  shader (`vetta.tres`) le disegna dietro a ogni altra cosa, in fondo alla profondità, con una foschia sua. Con la nebbia del luogo sparirebbero: copre tutto a 56, 72 e 90 m, e la camera taglia a 60, 80 e 100. Una
  stanza scavata nella roccia le copre, anche dove ci passano in mezzo.
- **I pini** sono tre, `pino` 6 m, `pino_medio` 10 e `pino_alto` 14: gli alti al piede della roccia o piantati in cima alla prima fascia (una copia a y = 7, 3 m dietro la linea), i piccoli verso il campo.
- **L'ombra**: la fa solo la prima fascia. Col sole d'autunno, alto 28° e da nord-ovest, una conca di 64 m resta al sole per circa due terzi del terreno (stima sul profilo medio); a 40° sarebbero quattro quinti.
- **Il laghetto** è fatto di celle dello strato 0, al posto del terreno. A 0 gradi la terra è a nord per `laghetto_riva` e `_riva_sassi`, a nord e a ovest per `laghetto_angolo`, e solo
  nello spigolo a nord-ovest per `laghetto_punta` (dove la riva gira attorno alla terra); 90 gradi portano il nord a ovest. Contro la roccia la riva non serve. Sulle rive si cammina, coi
  piedi nell'acqua, fino alla cella del largo, `laghetto`, che **ferma chi cammina** (solo strato `corpi`, fino a 0,5 m: camera e colpi ci passano). `laghetto_basso` è uguale a vedersi ma non ferma: sta nelle
  celle sotto il pontile, o dove si vuole un guado.
- **`pontile`**, 3 × 4 m: l'origine è a metà del lato a terra, sul confine fra la terra e la riva; a 0 gradi va verso sud, a 180 verso nord. Le celle del largo
  che copre sono `laghetto_basso`; quelle attorno, `laghetto`, fanno da parapetto.
- **Quanto pesa** (dai triangoli dei pezzi, senza le ombre): un metro di parete circa 145; tutta la conca di prova, 64 × 64 m, 80 000: 39 000 la prima fascia con le cascate, 25 000 crinale e vette, 9 500
  i pini. Solo la prima fascia e i pini fanno ombra **[da misurare dalla persona con F11]**. La cascata non ha luci; il fuoco da campo ne ha una, senza ombra.

**Gli interni nella roccia** (SNZ-136): i pezzi per scavare stanze nella montagna. Li mostra montati `gioco/livelli/prova/grotta_campione.livello`, con le quattro
stanze della casa comune (SNZ-24) alle misure della pianta; lo scrive `prova/genera_grotta.py`, e le sue copie si possono ricopiare, spostandole.

- **La roccia è una massa sola**: la texture di fuori, `amb_montagna.png`, posata dallo shader `roccia_interna.tres` dal posto nel mondo. Pareti, celle di
  pavimento e lastre di soffitto non hanno giunte, e possono sovrapporsi. Un edificio va su celle intere e girato a quarti, com'è di regola.
- **Le pareti** hanno l'origine sulla linea della stanza, nel mezzo, e gli stessi gradi di quelle di fuori: 0 a sud, 90 a est, 180 a nord, 270 a ovest. `grotta_parete_a` e `_b`
  sono larghe 4 m, `_media` 2, `_corta` 1. La collisione è il piano della linea, profonda 1 m e alta 5: la faccia arretra al più di 0,38 m, e sotto il soffitto, sopra i 3,5 m, esce di 0,12. Fra due stanze basta 1 m di roccia.
- **`grotta_angolo_dentro`** va in ogni angolo (0 a sud-est, 90 a nord-est, 180 a nord-ovest, 270 a sud-ovest) e non toglie lunghezza alle pareti; non si mette dove il vano di un arco arriva all'angolo.
  **`grotta_angolo_fuori`** copre uno spigolo che sporge nella stanza: a 0 gradi la roccia sta a sud-est dell'origine.
- **`grotta_pavimento`** è una cella dello strato 0. **`grotta_soffitto`** è una copia a y = 0 ogni 4 × 4 m, con l'origine nel mezzo: 4 m liberi sotto, e la roccia finisce a 5. In una stanza che non è multipla di 4 due lastre si sovrappongono.
- **`grotta_arco`** prende 4 m di parete, spessa 1, col vano di 2 × 3 m nel mezzo e le travi dalla parte della stanza; il dietro fa da parete alla stanza di là. Per un passaggio di 2 m se ne mettono due,
  schiena a schiena. Contro la casa il dietro tocca il muro di fondo, col vano di fronte al suo. Sul pavimento del vano, celle di `grotta_pavimento`.
- **`grotta_fenditura`**, nello stesso posto e con gli stessi gradi di un arco, ne chiude il vano: ci si vede attraverso, non ci si passa, e porta la luce del giorno (`daylight`): segue il sole, e di notte è spenta.
- **`montagna_sbocco`** è un modulo della prima fascia, 8 m, con due vani a 2 m dal mezzo, per l'uscita e la fenditura: dietro, a 3 m dalla linea, ci vanno i due archi della stanza, voltati dalla sua parte. Il passaggio è lungo 3 m e una
  porta può esserlo 2 (tabella qui sotto): l'`uscita` dell'edificio sta nella seconda cella. Sotto il modulo ci va il terreno, anche nei vani.
- **`montagna_giunto`** copre lo spigolo in cui il fianco della casa entra nella montagna: origine sulla linea delle pareti, mezzo metro fuori dal fianco. Serve uguale dalle due parti.
- **Sopra le stanze** la montagna ricomincia con gli stessi moduli (`montagna_a`…) a y = 5: in basso la loro collisione riempirebbe le stanze.
- **`grotta_sorgente`**, 6 × 4 m, sta al posto di 6 × 4 celle di pavimento, con l'origine nel mezzo: acqua di 5 × 3,4 m, profonda 0,35, in cui si scende da ogni lato. Il vapore sono cubi mossi da uno shader.
- **`grotta_puntello`** si posa sulla linea di una parete; una torcia gli sta davanti con l'origine 0,625 m dentro la stanza. **`grotta_trave`** è lunga 4 m: con un puntello per parte attraversa 6 m. Non fermano, e stanno sopra i 2,6 m, salvo il palo, che esce di 12 cm.
- **Quanto pesa**: un metro di parete circa 80 triangoli, un metro quadro di soffitto 26; le quattro stanze coi passaggi 26 000, sorgente compresa.

**Le misure per la terza persona** (dalla 1.5, A-34). La camera sta 2,8 m dietro la testa: dove manca lo
spazio si avvicina, e sotto 1,3 m il personaggio sfuma. Nella prova, in un corridoio largo 2 m, arrivava a meno di
1 m. Le misure sono libere, da muro a muro:

| Che cosa | Minimo | Consigliato |
|---|---|---|
| Corridoio, larghezza | 4 m | 5 m |
| Stanza, lato | 8 m | 12-16 m |
| Bottega, Fucina, Laboratorio, lato interno (SNZ-109) | 12 m | 12-14 m |
| Lotto del campo base, lato (SNZ-109) | 16 m | — |
| Stanza del dungeon, lato, soffitto, corridoi e passaggi | quelli della sua tipologia (qui sotto) | — |
| Soffitto (altezza libera) | 4 m | — |
| Porta o passaggio | 2 m di larghezza, 3 m di altezza, al più 2 m di profondità | al centro del lato |
| Passaggio fra due ostacoli alti più di 1 m | 2 m | 3 m |

**Le tipologie delle stanze del dungeon** (SNZ-168, dalla 1.38; *proposta del developer, da rivedere dall'architetto*). Ogni stanza del
dungeon dichiara la sua (§7.5, la riga `tipo`), e le misure sono le sue, al posto di quelle della tabella: stanno solo in
`gioco/dati/tipologie_stanze.json`, una voce per tipologia, e una tipologia in più è una voce in più, senza codice. Sono valori di
partenza provvisori (la persona, 16/12/2026: «prevediamo magari diverse tipologie di stanze e proposte da vedere stesso in game»):

| Tipologia (`id`) | Lato (`sideMin`-`sideMax`) | Corridoi (`corridorMin`-`corridorMax`) | Soffitto (`ceiling`) | Passaggi (`passageWidth` × `passageHeight`) |
|---|---|---|---|---|
| `piccola` | 12-16 m | 6-8 m | 6 m | 2 × 3 m |
| `media` | 16-24 m | 6-8 m | 6 m | 2 × 3 m |
| `grande` | 24-32 m | 6-8 m | 6 m | 2 × 3 m |
| `arena` (del boss) | 32-40 m | 6-8 m | 10 m | 2 × 3 m |
| `prova` | 8-16 m | 4-8 m | 4 m | 2 × 3 m |

- **Il lato** di una stanza è quello del quadrato libero più grande che ci sta, da muro a muro, a una quota: una sala di 18 × 30 m conta 18.
  Fuori dal minimo è `small_room`, oltre il massimo `large_room`; l'errore dice il file, la tipologia, il lato trovato e quello atteso
  (`sala.livello · media · lato 10 m · atteso 16-24 m`).
- **I corridoi**: ogni cella che non è nel vano di una porta sta in un quadrato libero largo `corridorMin` (se no `narrow`, come prima); ciò che
  resta fuori dai quadrati del lato minimo è corridoio, e non ha un quadrato libero più largo di `corridorMax` (`wide_corridor`).
- **Il soffitto** è `ceiling` dove si cammina, e i passaggi sono larghi e alti come dice la tipologia; il resto (scale, soppalchi, nicchie,
  gronde) come per tutti i luoghi. La riga di `tipo` è il solo posto in cui la stanza lo dice: chi compone il dungeon la legge da lì.
- **`prova`** tiene le misure minime di prima (stanza 8 m, corridoio 4, soffitto 4): è la tipologia di `prova/dungeon_campione.livello` e
  delle stanze scritte nelle prove, che le prove col motore usano così come sono. Una stanza vera non la usa.
- I **passaggi** non hanno ancora un valore della persona: sono le porte di sempre, 2 × 3 m. Le misure di città, campo base, regione ed
  edifici restano quelle della tabella qui sopra, in `LevelMeasures`.

**La composizione di un piano** (SNZ-39, D-69; *proposta del developer, da rivedere dall'architetto*). Un piano si compone con
`IDungeonComposer.Compose(seed, biome, groups)` (`Core/Rules/Dungeon`, §11.3): `seed` è un `FloorSeed`, il seme della settimana (lo dà il
reset, SNZ-41) e il numero del piano da 1; `biome` dice il compositore (`composer`), i piani (`floors`), le specie e i temi (`themes`, qui
sotto); `groups` sono i `RoomGroup` caricati dalle cartelle `gioco/livelli/stanze/<gruppo>/`, fra cui il compositore prende per nome quelli
dei temi del piano. Lo stesso seme e lo stesso piano danno lo stesso piano su ogni PC
(SplitMix64, solo interi): il piano non si salva, si ricompone; si salva il seme. `Simulation.ComposeFloor` sceglie il compositore registrato
col nome del bioma; l'unico è `room_graph` (`RoomGraphComposer`).

- **Il gruppo** è una cartella con un `.livello` per pezzo (stanze, corridoi, zone speciali, tutti disegnati a mano) e un `gruppo.json`, con
  la forma di §11.2: una voce per pezzo, e l'`id` è il `nome` del suo `.livello`. Il `.livello` dice ciò che ha già: le uscite (i marcatori
  `uscita`, un lato al più una volta) e i punti `nemico`, `bottino` e `distruttibile`; chi carica il gruppo ne fa un `RoomShape` per pezzo
  (`RoomGroup.Read(nome, testo, forma)`), perché `Rules` non legge i `.livello` (§11.4). `gruppo.json` dice il resto:

  | Campo | Che cosa dice | Se manca |
  |---|---|---|
  | `role` | La parte: `entrance` (l'ingresso), `room` (una stanza normale), `corridor`, `passage` (il passaggio al piano dopo), `boss`, `reward` (il vicolo col premio), `secret` (la zona segreta) | obbligatorio |
  | `neighbors` | Con quali parti confina senza niente in mezzo. Un confine vale se lo permettono **tutti e due** i pezzi; dove non vale, il compositore mette un corridoio che confini con tutti e due. Le stanze che scrivono solo `["corridor"]` sono sempre unite da un corridoio | obbligatorio |
  | `fight` | Se è una stanza di combattimento: solo lì compaiono nemici, e il ritmo le conta | `false` |
  | `apart` | Le parti che non gli stanno mai accanto, né confinanti né al di là di un solo corridoio (il passaggio: `["entrance"]`) | `[]` |
  | `variants` | Quante varianti di arredo ha; il seme ne sceglie una, da 0 | `1` |

  ```json
  { "entries": [
    { "id": "ingresso_volta", "role": "entrance", "neighbors": ["corridor"], "variants": 2 },
    { "id": "passaggio_scala", "role": "passage", "neighbors": ["corridor"], "apart": ["entrance"] },
    { "id": "corridoio_dritto", "role": "corridor", "neighbors": ["entrance", "room", "passage", "boss", "reward", "secret"] },
    { "id": "sala_pilastri", "role": "room", "neighbors": ["corridor"], "fight": true, "variants": 3 },
    { "id": "sala_leve", "role": "room", "neighbors": ["corridor"] }
  ] }
  ```
  Un gruppo con cui non si compone un piano lo dice `RoomGroup.Problems()`: manca un ingresso, una stanza, un passaggio, un boss o un
  premio; nessuna stanza senza combattimento (serve al ritmo e alla stanza prima del boss); una stanza o un corridoio con meno di 2 uscite,
  gli altri con meno di 1; una stanza di combattimento senza punti `nemico`; un premio senza punti `bottino`; un pezzo senza il suo `.livello`.
  Con i numeri di `dungeon.floor` (`Problems(parameters)`, prima di comporre): le deviazioni che i parametri rendono obbligate (`deviationsMin`,
  o `rooms` oltre `mainPathMax`) senza stanze con una terza uscita per ospitarle; due parti che il compositore deve unire (ingresso e stanza,
  stanza e stanza, stanza e passaggio, boss, premio, zona segreta) senza un confine diretto né un corridoio che confini con tutte e due.
- **I numeri** stanno in `parametri.json`, `dungeon.floor`: `rooms` (le stanze normali del piano), `mainPathMin`-`mainPathMax` (quante sul
  percorso principale), `deviationsMin`-`deviationsMax`, `secretZones` (quante deviazioni finiscono nella zona segreta, se il gruppo ne ha),
  `fightStreak` (stanze di combattimento di fila, al più), `enemyChance`, `lootChance`, `breakableChance` (per punto), `themeBlend` (le
  percentuali del passaggio graduale fra due temi, da 0 a 100, SNZ-186). Nei piani di una fascia di `difficolta_giocatori.json` (SNZ-22)
  `enemyChance` è quella della fascia: non dipende dai giocatori, così ogni PC compone lo stesso piano.
- **I giocatori collegati** (SNZ-22, RF-07, `PlayerScaling`): chi decide, a ogni nemico che nasce (dai punti `nemico`, dai comandi di prova,
  chiamato dal boss), legge quanti giocatori sono collegati in quel momento (da soli 1; in gruppo i client entrati, `SessionRoster.ConnectedPlayers`,
  più l'ospite se gioca: il server dedicato non conta, e vuoto vale 1) e ne prende la riga di `perPlayers`. La vita massima della specie si
  moltiplica per `healthMultiplier`, e il moltiplicatore viaggia nel testo dell'entità (`specie/stadio/id/moltiplicatore`), così ogni PC dà al
  nemico la stessa vita; il danno non cambia. Un punto `nemico` pieno fa nascere un numero fra `enemiesPerPoint` `[min, max]` della fascia del
  piano (fuori dalle fasce 1), per `enemyCountMultiplier`, arrotondato al più vicino, almeno 1: il primo sul punto, gli altri in cerchio a
  `spreadMeters` l'uno dall'altro; il boss nasce da solo. Chi è già nato non cambia quando un giocatore entra o esce.
- **Il piano** (`FloorLayout`) è un albero: i pezzi (`PlacedRoom`: quale, giri da 0 a 3 come i `giri` dei `.livello`, variante, se è sul
  percorso, e per ogni punto, nell'ordine del `.livello`, la specie o niente, il bottino sì o no, l'oggetto sì o no), i confini (`RoomLink`,
  con l'uscita già girata di ognuno dei due) e il percorso principale. L'ingresso è il primo pezzo; la fine è il boss all'ultimo piano del
  bioma, il passaggio negli altri. Le deviazioni nascono dalle stanze del percorso e finiscono nel vicolo col premio (tutti i suoi punti
  `bottino` pieni) o nella zona segreta, mai sul percorso. Sul percorso, dopo al più `fightStreak` stanze di combattimento viene una stanza
  senza; la stanza prima del boss è senza combattimento. I nemici solo nelle stanze di combattimento, almeno uno, e solo delle specie del
  bioma per quel piano (`floors` di ogni specie), scelte coi pesi.
- **I temi** (SNZ-186, DG-15; decisione della persona del 16/12/2026). Il bioma elenca i suoi temi in `themes`, nell'ordine dei piani,
  attaccati senza buchi dal piano 1 all'ultimo (lo controlla il caricamento). Ogni tema ha `id`, i suoi piani (`floors`, `[da, a]`), il
  gruppo di stanze (`roomGroup`), l'ambiente con la sua luce e la sua nebbia (`surroundings`, la scena `gioco/scenes/world/ambienti/<nome>.tscn`,
  come `ambiente` nei `.livello`) e i pezzi (`pieces`: `wall`, `floor`, `ceiling`, da `pezzi.json`; il muro chiude le uscite non usate). Un
  tema in più è una voce in più, con la sua cartella di stanze e la sua scena: niente codice. Il primo dungeon ne ha due: «Roccia viva»
  (`roccia_viva`, piani 1-5: gallerie umide, muschio, radici, funghi luminosi) e «Cera» (`cera`, piani 6-10: candele e colate, il Re dei
  Lumi). Finché non arrivano i pezzi della cera (DG-16), «Cera» usa i pezzi della pietra scura.

  ```json
  "themes": [
    { "id": "roccia_viva", "floors": [1, 5], "roomGroup": "roccia_viva", "surroundings": "roccia_viva",
      "pieces": { "wall": "muro_pietra_scura", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } },
    { "id": "cera", "floors": [6, 10], "roomGroup": "cera", "surroundings": "cera", "pieces": { … } }
  ]
  ```
  **Il passaggio graduale** (`ThemeMix`): il primo piano di un tema è tutto suo. Nei piani che precedono il cambio, una parte delle stanze
  normali viene già dal gruppo del tema dopo: le percentuali sono `dungeon.floor.themeBlend`, l'ultima del piano subito prima del cambio,
  la penultima di quello prima, e così via; le stanze sono `rooms × percentuale / 100`, arrotondato. Per il primo dungeon, dieci piani e un
  cambio solo, la curva è `[0, 0, 10, 20]` (proposta del developer): ai piani 2 e 3 niente cera, al piano 4 una stanza su 8, al piano 5
  due, le prime gocce; dal 6 tutto «Cera». La curva della card, `[20, 40, 60, 80]` su temi di 5 piani, si ottiene cambiando solo il
  parametro. Quali stanze vengono dal tema dopo lo sceglie il seme (lo stesso seme, la stessa miscela); un piano tutto di un tema non tira
  nessun numero in più. Ingresso, fine, vicoli e zone segrete sono sempre del tema del piano; un corridoio è del tema del pezzo a cui porta,
  o di quello da cui parte se l'altro non ne ha uno adatto. `PlacedRoom.Group` dice il gruppo di ogni pezzo, e `Describe()` lo scrive dove non
  è quello dell'ingresso. Chi costruisce il piano in gioco (DG-02) prende l'ambiente del tema del piano.
- **Le regole** le controlla `FloorRules.Check` su ogni piano composto (dal SNZ-186 anche i temi: ogni pezzo dal gruppo del tema del piano o
  del tema dopo, e le stanze del tema dopo quante ne dice `themeBlend`): il compositore non consegna un piano che ne viola una, riprova col
  caso del tentativo dopo e, dopo 32, è l'errore `no_layout`. **La forma** dei pezzi non si genera e il piano non ha ancora le posizioni nel
  mondo: dove mettere ogni pezzo, perché le uscite unite combacino senza sovrapporsi, e i muri delle uscite non usate (§7.5, qui sotto) li fa
  chi costruisce il piano in gioco (DG-02, con le stanze vere di SNZ-38).
- **I piani del dungeon** (DG-02, SNZ-170): `DungeonFloors` (`Core/Rules/Dungeon`) li prende dalla definizione del bioma (`floors`, il
  primo dungeon 10; nessun numero di piani nel codice). Il passaggio del piano `n` porta all'ingresso del piano `n + 1` (`After`, `null`
  all'ultimo, che ha il boss); dall'ingresso del piano 1 si esce nella regione (`ExitsToRegion`), dagli altri con l'estrazione (DG-13).
  `FloorLayout.Goal` è la fine del percorso principale e `WayFromEntrance` la via dall'ingresso a un pezzo. Ogni piano è un luogo col nome
  `<bioma>/piano_<n>` (`PlaceOf`, `FloorOf`): la barra non sta nei nomi dei `.livello`, e il salvataggio lo tiene come gli altri luoghi
  (D-42).
- **Il piano nel mondo** (SNZ-170, *proposta del developer, da rivedere dall'architetto*). Il gioco carica i gruppi dei temi da
  `livelli/stanze/<gruppo>/gruppo.json` e dai `.livello` letti all'avvio: la forma di ogni pezzo è `LevelOutline.Of(level)` (`Core/Levels`:
  i lati delle uscite e i punti; `LevelOutline.SamePlan` dice se una variante `varianti/<pezzo>_v<n>.livello` ha la pianta del pezzo; una variante senza file ripiega sul pezzo), che
  diventa il `RoomShape` del compositore. La nascita di un piano dal seme sta in un punto solo, `DungeonFloorBirth` (`Core/Sim`), usato dal
  gioco (`gioco/src/World/DungeonFloorPlaces.cs`, che gli dà solo i file) e dalle prove: `Levels` e `Rules` non si vedono (§11.4), e `Sim`,
  il punto di composizione, da SNZ-170 usa anche `Levels` (*proposta del developer, da rivedere dall'architetto*). Composto il piano,
  `FloorAssembly.Build` (`Core/Levels`) ne fa **un luogo solo**, un `Level` di tipo `stanza` col nome del piano e l'ambiente del tema, che
  `LevelLibrary.PlanOf(Level)` rende pronto da costruire come ogni altro:
  - dall'ingresso, col giro del compositore, si segue l'albero dei confini; il compositore sceglie *quali* uscite si uniscono, non dove
    stanno, quindi ogni pezzo nuovo **si gira** perché la sua uscita guardi quella del pezzo da cui si arriva, e sta davanti a lei:
    attaccato, come le stanze di SNZ-38, o, se toccherebbe un pezzo già messo, in fondo a un **raccordo** dritto (`FloorAssembly.Gaps`:
    2, 4, … 32 celle), largo un corridoio (`LevelMeasures.Corridor`, 4 m) col mezzo su quello dell'uscita, coi pezzi `floor`, `wall` e
    `ceiling` del tema. Se nessun raccordo basta, `DungeonFloorBirth` compone di nuovo col tentativo dopo (il seme spostato di 2³²), fino a
    16: stesso seme, stesso piano su ogni PC. Se nessuno dei 16 sta nel mondo il piano non nasce: l'errore `no_floor_place`, che il gioco
    oggi solleva come eccezione aprendo il luogo, e chi lo apriva torna al menu con l'avviso «il luogo non si è aperto» (la prova di livello
    1 ne fa nascere 12 settimane × 10 piani senza mai arrivarci);
  - le uscite non usate si chiudono col `wall` del tema, dallo strato 1 al soffitto;
  - restano l'`inizio` dell'ingresso, i portali (la discesa del passaggio), le luci; i punti `nemico` con una specie, che è l'`Id` del
    marcatore; i punti `bottino` pieni con l'oggetto (`Id`) e quanti (`Count`), scelti col seme fra il `loot` del tema; i punti
    `distruttibile` pieni con un oggetto di `pieces.breakables` del tema, messo lì come copia. Le uscite delle stanze non sono uscite del luogo.
  - **il boss (SNZ-40)**: la stanza `boss` dell'ultimo piano ha il boss del bioma (`biomi.json` `boss`, una specie con uno stadio
    `"rank": "boss"` e il blocco `boss` di `specie.json`), sul punto `boss` della stanza o, senza, sul suo primo punto `nemico` libero
    (la sala del primo dungeon è `stanze/cera/cr_trono_dei_lumi`, SNZ-353). Gli altri punti della sala (`BossPoints`): `rinforzo` (uno o
    più, da dove arrivano i goblin dell'Editto, i più vicini al boss; senza, attorno a lui); `chiusura` (il vano che la grata sbarra alla
    prima mossa del boss e riapre quando cade o quando tutto il gruppo nel suo luogo è KO, su ogni PC, `BossGrate`; senza, la soglia. Dalla
    SNZ-399 la grata sono i due modelli: l'aperta è la copia posata nel vano di un pezzo col campo `closed` (`BossGrates`), la chiusa il pezzo
    di `closed`, con le sue scatole; un vano senza quella copia ha le sbarre provvisorie. Lo stato lo decide chi decide e viaggia nel byte dei
    gesti del boss: `BossShow.Calm` (lo 0) è nessuno scontro, un gesto ha un numero da 1 a 31; chi entra dopo lo legge subito); `portale_vittoria` (dove si apre il portale
    quando muore; senza, dove era comparso); `soglia_boss` lo scrive il montaggio, all'uscita della stanza usata (il comando «boss» della
    console porta lì). Il Buio spegne le luci del gruppo `buio` entro `dark.reachMetres` dal boss; se la sala non ne ha, ogni luce entro
    quella portata che non stia su un corpo. Ucciso il boss, il portale porta tutti a `biomi.json` `exitTo` (oggi `citta`), come
    l'`inizio` del piano 1.

  Il piano lo controlla `LevelCheck` come ogni luogo al chiuso (la prova di livello 1 `FloorAssemblyTests`: soffitti, muri, corridoi e la
  discesa raggiungibile dall'ingresso). In gioco lo apre `LevelTrial` (il comando «piano N» della console di prova, e la discesa), sotto
  la schermata «Piano N» (`dungeon.floor.title`); chi decide fa nascere i nemici e le pile del bottino per tutti e toglie quelli del piano
  di prima; dalla discesa (`interaction.descend`) porta al piano dopo, in gruppo con tutti (un client la chiede all'ospite, SNZ-400, §6). **Rimedio provvisorio, fino a T-035** (i piani
  come luoghi di `PlaceMap`, ognuno al suo posto): un piano si apre all'altro angolo dei luoghi da provare (−3000 m invece di −2000 m, e
  viceversa), e il luogo di prima resta, nascosto, ancora 10 s, perché in gruppo l'ospite giudica i passi di chi non è ancora arrivato sul
  pavimento di prima e, se sparisse subito, lo darebbe nel vuoto. Un luogo che resta ancora sull'angolo da riusare (tre aperture in 10 s)
  si toglie subito: mai due luoghi sullo stesso angolo. Il seme della settimana è
  `DungeonFloorPlaces.Week`, fisso, in un punto solo, finché non lo dà il reset (SNZ-41).

  `biomi.json`, per tema, ha in più (facoltativi) `pieces.breakables` (pezzi di `pezzi.json`) e `loot` (`itemId`, `count`, `weight`).
  **Restano**: il piano come luogo di `PlaceMap` col posto assegnato dall'ospite e ognuno sul suo piano (T-035, D-40: oggi i piani si aprono
  come i luoghi da provare, e in gruppo l'ospite porta tutti), il rientro sullo stesso piano (D-42) e lo stato dei piani nel salvataggio
  (SNZ-41), l'uscita nella regione e il portale del dungeon (T-033), il boss nell'arena dell'ultimo piano.

- **Le zone di bottino e le zone segrete** (SNZ-226, *proposta del level designer*). Nelle stanze del primo dungeon i punti `bottino` hanno
  un senso: uno in fondo a un vicolo cieco (un'ansa, col `baule` contro la roccia), uno dietro un nemico (dalla parte opposta al vano più
  vicino a lui), il resto sparso, ognuno su un mucchio di sassi (in Cera anche di cera); li mette `prova/genera_stanze_dungeon.py`. Ogni gruppo
  ha due pezzi `secret` (`neighbors: ["room"]`): una tasca cieca dietro l'uscita, e una camera con 4 punti `bottino` (tutti pieni, come il
  vicolo col premio) che si raggiunge solo da una fenditura nella roccia larga 2 m e profonda 1, nascosta senza magie in due modi: dietro una
  tenda di radici o una cascata di cera (pezzi che non fermano) in `rv_tana_radici` e `cr_cappella_colata`, o nella parete accanto all'arco,
  che dall'uscita non si vede, in `rv_fenditura` e `cr_cripta_nascosta`. Lo controlla `prova/controlla_segreti.py` (una sola uscita, il
  bottino solo di là dalla fenditura, la fenditura coperta o fuori vista). Il compositore ne mette una per piano (`secretZones`).
  **Il bottino per piano** sta in `gioco/dati/bottino_piani.json` (`id`, `floors`, `room` per le stanze, `prize` per il vicolo
  e la zona segreta, voci come `loot`) e dalla SNZ-227 il gioco lo legge (`DungeonFloorBirth`): ogni punto `bottino` pieno si tira dalla
  tabella della prima voce che ha il piano, `prize` nei pezzi `reward` e `secret` e `room` negli altri, col seme del piano; senza voce o
  con la tabella vuota vale il `loot` del tema in `biomi.json`. Il passaggio basso da fare accovacciati o il muro che si rompe con un colpo
  sono card per il Developer.

- **Le stanze selvagge, i cunicoli e i nidi** (SNZ-242, *proposta del level designer*; la persona, 17/12/2026: «monotone e molto
  artificiali, mancano zone non toccate dall'uomo, zone che puoi attraversare solo accovacciato, nidi, ragnatele»). Solo in Roccia viva
  (piani 1-5): Cera resta com'era. `prova/genera_stanze_dungeon.py` apre nel bordo di ogni stanza brecce di 1-3 m, col seme, che restano
  solo se la pianta tiene le misure della tipologia; ingresso e discesa tengono misure, uscite e numero di punti (le prove li contano).
  Cinque stanze (`rv_anse`, `rv_cunicolo`, `rv_budello`, `rv_galleria_lunga`, `rv_caverna_doppia`) hanno sul lato senza uscite una
  **galleria laterale** larga 6 m, separata dalla stanza da 1 m di roccia, con un'apertura di 6 m a un capo e all'altro **il cunicolo**:
  un vano largo 2 m nella roccia (il pezzo `grotta_cunicolo_alto`, un modulo di parete come l'arco alto; finché il catalogo non lo ha,
  l'arco alto) con sopra una copia di `limite` a y = 1,625, a metà fra `player.crouchHeight` (1,45) e `player.standHeight` (1,8) di
  `parametri_provvisori.json`: in piedi non si passa, accovacciati sì. È una scorciatoia: 2 m accovacciati invece di 12-46 in piedi.
  Per LevelCheck è il vano di una porta (profondo 1 m, la camera ferma a 3 m, `limite` non la ferma), quindi passa i controlli di
  sempre; il controllo dei cunicoli è `prova/controlla_cunicoli.py`, con le misure del personaggio dai dati (il raggio dalla capsula di
  `player.tscn`): il soffitto del vano fra le due altezze, la larghezza della capsula, in piedi non ci si entra e accovacciati si esce
  di là. Le stanze **selvagge** non hanno puntelli, torce né bauli (la luce è dei funghi, il bottino sta sui sassi); ingresso, discesa,
  `rv_galleria_storta` e il vicolo col premio sì. Ogni stanza e la sua variante hanno un **carattere** diverso (frana, radici, umida,
  funghi), che sceglie i pezzi lungo le pareti, a terra e in mezzo; la frana è un mucchio di rocce e massi in un angolo. Sei stanze hanno
  **un nido** (`nido_ragno` o `nido_larva`), in fondo alla galleria o nel punto più lontano dai vani, coi primi 2-3 punti `nemico` della
  stanza a 2-4 m, e attorno ai nidi dei ragni le ragnatele. La specie di quei punti la sceglie ancora il compositore fra quelle del bioma
  per il piano (un nido di ragni può far nascere una larva): un punto `nemico` con la sua specie, e un cunicolo più lungo di 2 m o col
  bottino solo di là (LevelCheck ora cammina anche accovacciato: SNZ-249, qui sopra), sono card per il Developer. La
  pianta di ogni stanza, vista dall'alto, la disegna `prova/pianta_stanze.py`.
- **Al chiuso** (stanze del dungeon, botteghe in cui si entra) ogni cella calpestabile ha un soffitto, e i
  muri arrivano fino a lui: nessuna fessura da cui si veda fuori. Il soffitto c'è sempre: niente tetti che spariscono.
- **Botteghe e strutture** (SNZ-109) sono sempre edifici chiusi, arredati e abitati: non banchi sulla strada. Un interno di
  12 × 12 m coi muri di una cella è un corpo di 14 × 14 m, e con 1 m di gronda per lato riempie un lotto di **16 × 16 m**; un
  portico o un'insegna escono sul davanti, dove c'è la strada. Con 4 lotti, due per lato, 3 m fra l'uno e l'altro, una
  piazza in mezzo larga almeno 14 m e il bordo, il campo base è di almeno **50 × 50 m** (il campione ne ha 30 × 30).
- **Gli arredi**: 2 m liberi fra l'uno e l'altro e dalla porta fino a ognuno; quelli alti contro i muri, non in mezzo, dove
  la camera li incontrerebbe. Una collisione semplice per arredo; tazze, libri e attrezzi non ne hanno. Le ante aperte
  fermano chi cammina e la camera (SNZ-126): i 2 m della tabella sono quelli del vano, e fra un'anta e l'altra ne restano 1,37 (almeno 1,2).
  Ciò che si vede pieno e ha i fianchi non sta mai nel solo strato `camera`: il corpo ci entrerebbe, e l'ospite, coi piedi lì dentro,
  non vede il pavimento.
- **Le finestre** (SNZ-109, richiesta della persona) sono aperture vere: si vede attraverso da dentro e da fuori. Chi gioca ha
  gli occhi a circa 1,5 m, quindi davanzale a 1 m dal piano in cui si sta, bordo alto a 2,1, larghe 2 m. Il vetro ferma chi
  cammina, i colpi e la camera: la collisione è quella del muro, intera.
- **La serra** (SNZ-109, richiesta e disegno della persona) è un quarto di volta: quasi dritta dal muretto, poi sempre più piana, fino
  al muro sotto il colmo a due terzi della sua altezza; sopra, lungo tutto quel muro, le finestre che danno luce alla bottega. La curva la
  fanno 8 file di lastre piane. La collisione invece è a scatole, appena più basse del vetro: lungo il fianco restano 4 m
  liberi, e la camera non entra nelle lastre.
- **Il soppalco** (SNZ-109): sotto almeno 4 m liberi, scala larga 2 m e al più 40°, con la collisione a rampa e i gradini solo
  disegnati; sopra restano 3 m; una ringhiera di 1 m ferma chi cammina, non la camera. Nella bottega del fabbro sta sopra l'ingresso, lungo tutto il
  muro della porta: si entra sotto, poi la stanza si apre fino alle capriate. Il piano è a 4,5 m e la
  scala a 38,7°: sono parametri di `prova/genera_campioni.py`. Ci si sale e se ne cade con le regole di SNZ-110 (§7.3).
- **Le travi** (SNZ-109): sopra ogni piano in cui si cammina restano 3 m senza travi né capriate, soppalco compreso: più in basso
  la camera ci finisce dietro. La capriata ha perciò la catena rialzata.
- **Un'uscita non usata** dalla composizione del dungeon si chiude con muri pieni fino al soffitto (T-039).
- **All'aperto** il bordo del luogo è chiuso da pezzi alti almeno 4 m (rocce, alberi fitti, mura, case):
  dall'interno non si vede mai il vuoto oltre la mappa. Ciò che deve restare nascosto (l'ingresso del dungeon,
  T-033) ha un ostacolo davanti: la sola distanza non basta.
- **Più quote negli edifici** (deciso dalla persona il 12/12/2026, cambia PA-14 per gli interni): un soppalco si raggiunge con
  una scala. Ogni quota ha le stesse misure, e il soffitto si conta dal suo pavimento: 4 m sotto un soppalco, 3 m sopra. Una scala
  è larga almeno 2 m, sale al più di 40°, ha 3 m liberi sopra e 2 m piani a tutti e due i capi; dove si cadrebbe
  di più di 1 m c'è un parapetto. Sono misure di partenza, in `LevelMeasures`. All'aperto ci sono quote diverse coi terrapieni e gli
  edifici in quota (SNZ-143): valgono le stesse regole, e il bordo del luogo si conta anche da lassù (qui sotto, «Il controllo»).
- **Dove non si sale saltando** (SNZ-118): si sale su ciò che è alto al più 1,05 m (`LevelMeasures.Climb`: casse, tavoli, letti, barili), contato dal pavimento o dal soppalco su cui sta. Sopra tutto
  ciò che è più alto, e sopra ringhiere, parapetti e bordi chiusi di ogni altezza, `LevelGuards` mette una scatola che non si vede, sullo
  strato `salto`, dal pavimento che copre fino a 4 m oltre la cosa più alta del luogo: niente tetti, mura o vuoto oltre la mappa. Dal varco
  di un soppalco si salta giù. Restano liberi anche i terrapieni (SNZ-143): il pieno su cui si arriva dalla cima di una scala o di una
  rampa, e ciò che gli sta accanto alla stessa quota. Le calcola `LevelPlanner` da sé, per ogni `.livello`; una prova cammina e salta per tutti i luoghi veri
  e pretende che nessun posto fuori sia raggiungibile. Una scena fatta a mano le mette da sé (`Guards`, in `test_area.tscn` e `test_loft.tscn`).
- Al chiuso ogni cella calpestabile sta in un quadrato libero di 4 × 4 celle, nel vano di una porta o, in un edificio, in una
  nicchia profonda al più 3 m **da cui non si passa**: l'angolo accanto a un camino o a una scala. Un passaggio fra due parti, anche
  della stessa stanza, è una porta: largo almeno 2 m. Contano i muri (le celle piene): arredi e distruttibili
  no, quindi i 2 m fra due ostacoli li guarda chi disegna il luogo; negli edifici, la prova degli arredi.

**Scale e soppalchi** (SNZ-110, provate da `LoftCheck` con le misure della bottega del fabbro; i limiti sono quelli di
`Core/Levels/LevelMeasures`, SNZ-108):

| Che cosa | Minimo o massimo | Consigliato |
|---|---|---|
| Pendenza della scala | al più 40° | 38,7°: gradini alti 4/16 e profondi 5/16 di metro |
| Alzata di un gradino | al più 4/16 di metro | 4/16 |
| Larghezza della scala, fra muri e ringhiere | 2 m | 2 m |
| Piano libero davanti al primo gradino e in cima | 2 m | 2 m |
| Altezza libera sopra ogni gradino | 3 m | 4 m |
| Altezza libera sotto un soppalco | 4 m | 4,1 m: soppalco a 4,5 m, solaio di 6/16 |
| Altezza libera sopra un soppalco | 3 m | 4 m |
| Ringhiera, dove si cadrebbe da più di 1 m | 1 m | 1 m |

- **La collisione di una scala è una rampa**, un cuneo pieno negli strati `corpi` e `camera`; i gradini sono solo disegnati. La rampa passa
  per gli angoli **interni** dei gradini: comincia al piede della prima alzata e finisce a filo del piano in cima. Così la camera,
  una sfera di 0,2 m che sta fuori dalla rampa, sta fuori anche dai gradini.
- **Il solaio** sta nel solo strato `camera`, come i pavimenti: regge chi ci cammina, ferma camera, colpi e mira. **La
  ringhiera** sta nel solo strato `corpi`: ferma chi cammina, non la camera né i colpi. Il bordo senza ringhiera è aperto: si cade.
- **Su e giù a ogni velocità**: a 5 e 8 m/s i piedi restano sulla rampa; a 16 (uno scatto) lo stesso, con 8 cm oltre il piano per un passo solo in
  cima. Un passo in orizzontale è sempre lungo al più 0,27 m: più in fretta di così serve riprovare.

### 7.6 Mira, luce e limiti della vista in terza persona (dalla 1.5)

**La mira** (A-33). Il **punto di mira** si cerca così: un raggio dal centro dello schermo, che parte alla
profondità del personaggio (ciò che sta fra lui e la camera non è un bersaglio), lungo al più 40 m, che si
ferma su ciò che ferma chi cammina, sul pavimento e sulle `Hurtbox` dei nemici. Il proprio corpo e i **compagni**
non lo fermano. Se non trova niente, il punto è in fondo al raggio. Da lì la direzione:

- **In mischia** (`melee_arc`) conta solo l'**imbardata**, dal corpo al punto: portata e arco si misurano in
  orizzontale, come oggi (`basic_strike`: 1,8 m, 100°), e guardare in alto o in basso non cambia il colpo.
  **Solo sullo stesso piano** (SNZ-110): fra i piedi dei due ci sono al più 1,8 m, se no dal bordo di un soppalco si
  colpirebbe chi sta sotto. La regola è una, `Core/Common/SameFloor`, e vale anche per raccogliere, dare un oggetto e, quando ci
  saranno, prendere dal corpo di un compagno (T-043) e rianimare. Non vale per i proiettili.
  **Un muro ferma il colpo** (SNZ-101): fra i due corpi deve passare una linea libera, dal petto al petto oppure fra i
  fianchi e le teste (non dalla camera), così chi sporge da uno spigolo o da un muretto si colpisce. La fermano le
  cose dello strato `camera` (§7.3); compagni, altri nemici, distruttibili e pezzi con `blocksCamera: false` no. Per un
  client parte dall'ultima posizione buona, come la portata. Ogni `Hurtbox` è una capsula in piedi nel figlio `Collision`.
- **Attorno** (`circle`, SNZ-299, il turbine) la mira non conta: il cerchio è un cilindro col centro sul petto, largo `radius` e alto
  `height` sopra e sotto, tutto il giro; il muro lo ferma come in mischia, e per un client ha la stessa portata in più (`remoteReachTolerance`).
  **Le abilità a colpi** (`pulses`, `durationSeconds`, `paceShare` in `abilita.json`): all'uso partono ricarica, stamina e il loro tempo
  (`Combatant.Pulses`, `AbilityPulses`), e lo scudo si abbassa; a ogni istante di `pulses`, chi decide (da soli questo PC, in rete l'ospite,
  dall'ultima posizione buona della pedina: `AbilityCaster.Origin`) cerca di nuovo la forma e applica il colpo (`AbilityService.Pulse`), con gli
  effetti che valgono a quel colpo (`EffectDef.AppliesOn`: `knockback` con `lastPulse` solo all'ultimo). Finché dura si va a `paceShare` del passo,
  senza correre e senza scudo; lo scatto, il KO, la morte e il congelamento la fermano, e i colpi che restano non partono. Il client la mostra
  col suo tempo, senza colpi, e la ferma se l'ospite la rifiuta. Gli altri la vedono da `AbilityUsed`, col gesto dei dati (`gesture`, o il colpo
  di sempre per chi non ha la clip); i danni arrivano con `HealthUpdate`, e la spinta (`CombatantKnockedBack`, che muove il nemico sull'ospite) con
  la posizione del nemico: nessun messaggio nuovo.
- **Verso un compagno** (`ally`, SNZ-300, il balzo del protettore, docs/ABILITA_CLASSE.md §2 e D2): un'abilità a colpi col colpo
  all'atterraggio (`durationSeconds` = l'ultimo di `pulses`). All'uso `GuardianLeap.Plan` (Core) dice dove porta: il compagno vivo più vicino al
  mirino entro `range`, senza muri in mezzo e al più `maxRise` più in alto, e l'arrivo a `landGap` da lui dalla parte del nemico più vicino; senza
  compagni `soloMetres` in avanti. Chi c'è attorno lo misura `LeapScout` (le pedine, il personaggio di qui, i nemici, un raggio contro i muri), senza
  allocare: lo usa anche lo scudo vuoto sul compagno che si sceglierebbe (`ShelterMarks`). Il corpo resta a terra per `liftSeconds`,
  finché la clip `leap_guard` si stacca, e poi vola ad arco per il resto della durata (`AbilityDef.FlightSeconds`, `arcHeight`,
  `GuardianLeap.Velocity`, `PlayerController.Leap`): l'arrivo cade quando la clip tocca terra (SNZ-374: 0,2 e 0,7 s); in volo non si attacca, non si scatta e non si usa l'altra abilità (`AbilityPulses.IsLeaping`).
  All'atterraggio chi decide cerca attorno al punto (`TargetFinder.Around`, fin dove arrivano gli effetti: `EffectDef.Reach`) e applica `taunt`
  (lo stato «provocato»: il cervello `chaser` insegue e attacca solo chi l'ha provocato, senza ritirarsi né girare alle spalle) e `guard_ally`
  (chi balza protegge sé, con lo scudo alzato da solo, `Combatant.IsWarding`, e il compagno più vicino all'arrivo entro `keepMetres`: i colpi
  diretti a lui li prende chi protegge, ridotti come dallo scudo, da ogni lato e senza stamina, in `Damage.Settle`). La protezione finisce se chi
  protegge attacca, usa un'abilità, scatta o va KO, o se il compagno si allontana oltre `keepMetres`; la provocazione se chi l'ha messa va KO.
  **In rete**, protocollo invariato (38) e nessun messaggio nuovo: il client vola da sé e in volo non manda la posizione; l'ospite, accettata la
  richiesta, decide lui l'arrivo (coi compagni, i nemici e i muri che vede: un muro sulla strada ferma il balzo `landGap` metri prima,
  `GuardianLeap.StopAtWall`) e lo aspetta per la durata del volo e `LeapGraceMsec` (`MatchSync.ExpectLeap`): vale solo una posizione sul volo
  verso quell'arrivo (`GuardianLeap.OnTheWay`, col margine della rete), e arrivato lì la finestra si chiude; il resto lo giudica il controllo di
  sempre, che riporta indietro un client che dice di essere arrivato altrove. All'atterraggio l'ospite mette la pedina dove l'ha deciso lui
  (`MatchSync.Land`) finché non arriva lo stato del client. Gli stati viaggiano con `StatusUpdate`; lo scudo sopra il compagno lo disegna
  `ShelterMarks` su ogni PC, il filo dorato fra i due `AbilityLooks` (sotto).
- **Gli effetti delle abilità** (SNZ-374, `World/AbilityLooks`, `scenes/visual/ability_looks.tscn`), su ogni PC e senza messaggi nuovi: col gesto
  parte l'effetto a cubetti `gestureEffect` dei dati sul corpo di chi la usa (la scia del turbine), e alla fine del balzo `landingEffect` nel mondo,
  dove arriva (l'onda): lo chiamano `PlayerCombat` per il personaggio di qui e `PlayerAvatar.ShowAbility` per le pedine; l'arrivo è quello deciso
  qui, quello deciso dall'ospite per la pedina di un client (`AbilityCaster.Landing`) o, per la pedina di un altro, il balzo visto da qui con la
  mira dell'ospite (`AbilityCaster.ShownAim`, `LeapScout`). Dagli stati, a ogni fotogramma: le fiammelle su chi brucia, il ghiaccio ai piedi e sul
  corpo di chi è congelato, che sciolto va in pezzi (due `ShardSwarm`), e il filo dorato fra chi protegge e il compagno. I file, le misure e i
  colori stanno nella scena; i nodi si fanno una volta, e un fotogramma non alloca.
- **A distanza** (`projectile`) la direzione ha anche l'**altezza**: va dal punto da cui parte il proiettile
  (sull'asse del corpo, a `launchHeight` metri dai piedi) al punto di mira. Dalla SNZ-20, per scelta della persona, il
  proiettile **cade per il suo peso**; si ferma al primo muro, pavimento o nemico, o dopo il suo tempo di volo; attraversa
  i compagni (D-37). Com'è fatto e come vola sta in «I proiettili», qui sotto.

**I proiettili** (SNZ-20). Un tipo di proiettile è una voce di `gioco/dati/proiettili.json` (§11.2): `visual` (la scena
`scenes/visual/<visual>.tscn`, con l'origine in coda e la punta verso −Z), `minSpeed` e `maxSpeed` (m/s, dalla carica più bassa
alla piena), `gravity` (m/s²; 0 vola dritto), `length` (il tratto che tocca le cose), `radius` (facoltativo: 0 è una linea, di più
una sfera che scorre), `impact` (`stick` si pianta e segue il nemico, con la parte `bite` della lunghezza dentro; `bounce` rimbalza con `bounciness` e
si ferma sotto `restSpeed` m/s; `vanish` sparisce),
`flightSeconds` (poi sparisce), `stuckSeconds` (quanto resta piantato o fermo), `spinDegreesPerSecond` e `spinAxis` (`forward`,
`up`, `side`: una freccia non gira, uno shuriken gira in piano). L'abilità lo nomina nel `targeting`: `{ "shape": "projectile",
"projectile": "arrow", "launchHeight": 1.5 }`; il danno è quello dei suoi effetti, coi numeri della classe e dell'arma come in mischia.

- **Le regole** stanno in `Core/Rules/Combat`: `ProjectileFlight` (dalla carica la velocità, dalla mira la direzione, il passo con la
  gravità, che cosa fa all'impatto) e `ShotCharge` (la carica sale in `combat.chargeSeconds`; sotto `combat.leastCharge` il rilascio
  non tira). `AbilityService.Use` con la forma `projectile` fa partire la ricarica e basta; gli effetti li porta il proiettile,
  `AbilityService.Land`, una volta sola, sul primo che tocca.
- **Il volo** è `Gameplay/Targeting/ProjectileShot`: a ogni passo di fisica percorre il tratto dalla punta di prima a quella di adesso e
  chiede alla fisica che cosa c'è: lo fermano le cose dello strato `camera` (muri e pavimenti, non i pezzi con `blocksCamera: false`, come
  per la mischia) e la `Hurtbox` di chi è di un'altra squadra, anche dal suo corpo; il proprio corpo e i compagni no. Lo fa partire `AbilityCaster.Cast`
  di chi decide, come le altre forme; sul client che tira, lo stesso proiettile parte solo per farsi vedere (`AbilityCaster.Show`).
- **Il tiro** del personaggio di questo PC è di `PlayerCombat`: se l'attacco base ha un proiettile, tenendo l'attacco si mira (si cammina a
  `combat.aimingPace`) e si tende, rilasciando si tira. Come si vede (la posa, la corda, la camera) è `BowAim`, che non decide niente.
- **Le frecce da incoccare** (SNZ-301, docs/ABILITA_CLASSE.md §4-§6, D3): un'abilità di un posto con `"nocks": true` (solo con la forma
  `projectile`) il suo comando non la chiede ma la mette sull'arco (`Core/Rules/Combat/ArrowNock`, lo stato di chi tira sul suo PC): il tiro
  seguente chiede lei al posto dell'attacco base, una volta sola, e la ricarica e la stamina partono col tiro. Ripremendo torna la freccia normale,
  l'altro comando passa all'altra; non si incocca ciò che adesso non partirebbe (`AbilityService.WhyNot`: in ricarica, senza la stamina che costa);
  riponendo l'arco, da KO, da morti o con la stamina finita torna nella faretra; la carica resta. Gli effetti `burn` (`seconds`, `tickSeconds`,
  `scalePerTick` del danno di chi tira, senza la riduzione del bersaglio) e `freeze` (`seconds`; dopo, temprato, e il boss col gelo, coi numeri di
  `status`) mettono gli stati di §6.1 solo su chi il colpo raggiunge davvero (`Damage.Afflicts`: non i compagni, gli oggetti, i morti, i protetti
  né chi lo schiva). Un proiettile senza la sua scena si vede con `standIn` (`ProjectileShot.LookPath`): le frecce speciali hanno quella di
  sempre finché non arrivano i loro modelli; la freccia in cocca prende l'aspetto di quella che partirà, e `BowAim` mostra la clip `bow_nock` se
  l'aspetto la ha. **In rete** nessun messaggio nuovo (protocollo 38): la richiesta è quella del tiro, con l'abilità incoccata; l'ospite tiene la
  carica dal tiro di prima con qualunque freccia (`AbilityService.SinceShot`), e gli stati arrivano con `StatusUpdate`.
- **In rete** il colpo lo decide l'ospite: la richiesta è quella di ogni abilità (§6.1), con la carica (`AbilityRequest.Draw`, tenuta fra 0
  e 1 e non oltre il tempo dal tiro di prima, `AbilitySlots.SinceUse`, col margine della ricarica, diviso `combat.chargeSeconds`: scritta a
  mano non tira più forte di un tiro carico del tutto, né carico del tutto a ogni ricarica), e l'ospite fa partire il proiettile dalla pedina, con la direzione e la
  carica della richiesta, e lo vede volare e piantarsi. L'annuncio `AbilityUsed` porta agli altri client la mira e la carica: la pedina di chi
  tira fa partire lo stesso proiettile, solo per farlo vedere (`AbilityCaster.Watch` e `Show`). **Resta** la posa da arciere degli altri
  (lo stato del corpo dovrebbe dire che mira, quanto è tesa la corda e l'inclinazione, e `BowAim` girare sulla pedina): oggi vedono il gesto e
  la freccia.
- Se il punto è a meno di 0,3 m dal personaggio, in orizzontale, si usa la direzione della camera. Più in là vale il
  punto: il raggio parte di lato, sopra la spalla, e un nemico addosso sta a 0,3-1 m, anche a 90° dalla vista. Con 1 m
  (il valore fino a SNZ-91) quei colpi andavano a vuoto, e vicino a un muro la direzione saltava di 34° passando la
  soglia. Se il raggio comincia già dentro un nemico, il punto è lì; dentro altro, prosegue.
- Il calcolo (dal punto alla direzione) è una funzione pura in `Core/Rules/Characters`; il raggio lo fa Godot. Chi
  usa un'abilità si gira **subito** verso la mira e ci resta per 0,4 s, salvo nella vista frontale (§7.3). Nessun aggancio del bersaglio nella MVP:
  dalla SNZ-356 chi colpisce in `melee_arc` si volta invece, in fretta e senza scatti, verso il nemico vivo più vicino davanti (`combat.strikeTurn*`,
  `Core/Rules/Combat/StrikeTurn`), e la direzione del colpo è quella; la camera non si muove.
- In rete la direzione viaggia nella richiesta, e i bersagli li trova l'ospite (§6.1). Da soli, lo stesso codice
  senza messaggi. Un nemico usa le stesse forme, con la direzione decisa dal suo cervello.

**La luce** (A-35). Ogni luogo dichiara se è **all'aperto** o **al chiuso**, e con quale ambiente.

- **All'aperto**: un sole (`DirectionalLight3D`) con le ombre fino a 60 m; cielo visibile, che segue l'ora (SNZ-23, «La luce dell'ora»);
  nebbia che comincia a 50 m e copre tutto a 90 m, dentro il piano lontano di 100 m.
- **Al chiuso**: niente sole né cielo; una luce d'ambiente bassa e le luci dei marcatori `luce`. Cupo non vuol dire
  illeggibile: un nemico fermo a 10 m si distingue dal fondo senza torce vicine, e lo stesso vale di notte.
- L'ambiente è quello del luogo del giocatore locale (§6.4). `Forward+`, MSAA 4×, niente SSAO né illuminazione
  globale finché una misura non dice che ci stanno.

**La luce dell'ora** (SNZ-23). `World/DayLight` modula ciò che l'ambiente del luogo ha di suo: alle 12:30 il sole del luogo è quello disegnato in
`scenes/world/ambienti/`. I momenti della giornata stanno in `gioco/dati/luce.json`; fra uno e l'altro si passa poco a poco, e
`Data/Graphics/Daylight` dà la luce a ogni ora senza creare memoria. Di ogni momento: di quanto gira e quanto è alto il sole, la sua
forza, il suo colore e quanto resta di quello del luogo, quanto si vedono il suo disco e l'alone, la forza della luce d'ambiente e,
dalla SNZ-271, i colori del cielo (in alto, all'orizzonte, sotto), delle nuvole (alla luce e in ombra) e quanto si vedono le stelle.

**Il cielo** (SNZ-271). All'aperto è lo shader `asset/materiali/cielo.tres`: il colore dell'ora, le nuvole dipinte che scorrono col vento,
le stelle e il disco della luce del luogo, che è la luna quando il sole non ha il colore del luogo (`DaylightLook.IsMoon`). La luce d'ambiente
e la nebbia vengono dal cielo, ma nel passaggio della luce d'ambiente lo shader dà solo il colore: nuvole, stelle e disco non la cambiano.
Il vento, quanto vanno e quanto coprono le nuvole stanno nell'oggetto `clouds` di `luce.json`. Le nuvole a voxel, provate, sono state
tolte per scelta della persona (18/12/2026): restano solo quelle dipinte. Al chiuso non c'è cielo. È grafica locale, ma tutti vedono lo
stesso cielo: colori e posto delle nuvole vengono dall'ora di gioco, che è di tutti. Le nuvole non usano `TIME`, che ricomincia ogni ora:
di quanto la loro tela è scorsa lo dà `CloudSettings.PaintedShift` dai minuti di gioco (velocità per minuto di gioco), già dentro il periodo,
e `DayLight` lo passa a ogni fotogramma; la tela si ripete ogni `PaintedPeriod`, quindi al giro non c'è salto.

- Il sole di notte fa da luna: un sole solo, quindi nessun costo in più e gli stessi valori a ogni livello di grafica. Passa dall'altra parte
  del cielo quando la sua forza è 0, e lì anche l'alone è 0, se no nel cielo resterebbe un disco scuro.
- La notte è buia come l'ha scelta la persona (13/12/2026, il quarto di cinque livelli): sul terreno arriva fra 0,12 e 0,2 volte la luce del
  giorno, mai meno. Dalle 18 alle 21 la luce cala e basta, e dalle 4:30 alle 7 cresce e basta: quando il sole è spento e la luna non c'è
  ancora il cielo è più chiaro di quello di notte (lo controllano dei test sui dati veri).
- Al chiuso, dove il luogo non ha il sole, non cambia niente. Chi cambia l'ambiente di un luogo chiama `DayLight.TakePlace`.
- Si aggiorna ogni `refreshSeconds` (0,1 s). L'ambiente modulato è una copia: quello della scena non si tocca.
- **L'ora non si scrive mai a schermo** (D-56). La legge `GameCalendar.Now` (giorno, ora, minuti; `null` se non si sa), che userà
  l'orologio; coi comandi di prova si vede nella riga di F11.

**I limiti per i 60 fotogrammi** (RNF-09, A-35), per ciò che la camera inquadra nel punto peggiore di un luogo, coi
giocatori e i nemici presenti **[da verificare in T-024 e T-038]**:

| Che cosa | Al più |
|---|---|
| Chiamate di disegno | 2 000 |
| Primitive (triangoli) | 1 000 000 |
| Luci accese entro 20 m da chi guarda, in ogni punto del luogo · di queste, con le ombre | 8 · 2 |
| Un personaggio coi suoi moduli | 3 000 triangoli, 8 materiali: corpo, 4 vestiti, classe, faccia (SNZ-146), arma |

Senza finestra il motore non disegna, quindi i fotogrammi non li misura un test: coi comandi di prova una riga a
schermo (F11) mostra fotogrammi al secondo, chiamate e primitive (T-067), e la persona li legge nel collaudo dei luoghi. Se un
luogo sfora, nell'ordine: meno luci con le ombre, nebbia più vicina, occlusione fra le stanze; si decide con la misura.

**Misure della persona**, Radeon RX 6600, livello Alta: campo base campione (SNZ-6, commit 8d247e6, prima di fuoco, chiome e
fiori animati) **838** fotogrammi al secondo, circa 1,2 ms; la scena di prova ne faceva 1100. Con fuoco, chiome e fiori animati (commit 11bde9b,
1152 × 648): **837, 838, 820 e 681** secondo l'inquadratura, con 198-242 chiamate di disegno e 546-746 mila primitive. I PC
più deboli non sono misurati. La piazza campione (SNZ-6, approvata): **610** fotogrammi al secondo con 356 chiamate e
**1.120.440** primitive nel punto peggiore, oltre il limite; 687 con 827.420 e 725 con 429.812 negli altri due.

**Da dove venivano quelle primitive** (SNZ-109, stima dalla scena di allora): sei su dieci erano ombre. Il sole ridisegna un oggetto in
ognuna delle sue 4 cascate e una torcia con l'ombra fino a 6 volte, e un gruppo di copie si disegna sempre tutto intero. Perciò
foglie, terreno e palizzata non fanno ombra, le copie stanno in blocchi da 16 m, e chi sta a terra in centinaia di copie non ha le
facce di sotto; nemmeno i pavimenti e i soffitti di assi fanno ombra, perché sopra c'è sempre un tetto. Con la piazza in `.livello`, larga
56 m, e i cinque edifici di SNZ-109, la stima nel punto peggiore è di 0,99 milioni e 1 600 chiamate, senza scartare ciò che un muro
copre **[da misurare dalla persona con F11]**. Con due edifici la stima era 0,85, e la persona ha misurato al massimo 0,47 milioni e 621
fotogrammi al secondo, in Media.

**Gli interni e le luci** (SNZ-109): una luce sola con l'ombra per interno, il camino; tutte hanno la dissolvenza di
distanza (`distance_fade_*`), lunga 4 m: un fuoco è spento a 16 m, una lampada a 14, e chi ha un `visibleTo` lì: la luce verde del
calderone a 10 e `luce_camera`, per una stanzetta dietro una tenda, a 9. Così gli edifici in cui non si è non costano. Fra due edifici
vicini si sommano: `StyleSamplesCheck` conta le luci ogni mezzo metro, a terra e all'altezza di un soppalco, e nella piazza sono al più 8. Da fuori la stanza spenta non si vede: il
vetro delle finestre (`materiali/vetro.tres`) sfuma in un vetro scuro, appena caldo, fra 6 e 11 m dalla camera, prima che le luci si
spengano. Da lontano spariscono anche gli arredi (30 m) e le cose piccole (22 m), con `visibility_range_end`. La serra fa eccezione, perché il
suo vetro (`vetro_serra.tres`) non si chiude a nessuna distanza: le piante e i semenzai si disegnano fino a 60 m e la sua lampada, senza
ombra, fino a 36 (`visibleTo` di `luce_serra`).

**I blocchi di un momento** (SNZ-105). Misurati sul PC di una persona, sono due, e nessuno dei due è la dissolvenza:

- **Il primo disegno di un luogo.** La prima volta che disegna qualcosa in un modo nuovo il motore compila le pipeline: su
  un PC nuovo, o col driver appena aggiornato, il gioco si è fermato per 1,06 s. Perciò un luogo si apre sotto
  **«Caricamento…»** (`UI/LoadingScreen`), che è a schermo prima di caricare, e `World/ScenePreparation` mette davanti
  alla camera, per 4 fotogrammi, ciò che si vedrà solo dopo: un corpo vestito che sfuma, uno col lampo del colpo, uno col velo della schivata, una pila a terra.
  Sono **copie**: il corpo del giocatore non si tocca. Se aprire il luogo dà un errore si torna al menu, con l'avviso. Chi aggiunge una cosa che compare giocando con un materiale di altro
  tipo (un effetto, un'arma) la aggiunge lì.
- **Il GC.** Ogni fotogramma allocava 6 KB, e soprattutto una ventina di oggetti Godot da finalizzare: ogni 4-8 s a 1300
  fotogrammi al secondo una raccolta fermava il gioco per 25-39 ms. Adesso un fotogramma alloca poche decine di byte
  (§9.2, «Ogni fotogramma»), e una prova di `test-game` lo controlla. Le impostazioni del GC sono quelle di .NET.

Coi comandi di prova e `--saves-dir`, `World/SlowFrameLog` scrive in `fotogrammi-lenti.txt`, in quella cartella, una riga
per fotogramma oltre 25 ms: quanto è durato e quanto di quello è disegno, le pipeline compilate per tipo (i monitor
`PIPELINE_COMPILATIONS_*`), le raccolte del GC, la distanza della camera e la trasparenza del corpo; una riga in più
all'apertura della scena e una alla chiusura. Senza finestra le pipeline sono sempre zero: il registro lo riempie la persona.

**I livelli di grafica** (RF-105, T-072). I limiti qui sopra valgono col livello Alta sul PC di riferimento
(PA-13). Bassa e Media tolgono, nell'ordine: ombre, antialiasing, distanza visibile, scala della risoluzione 3D.
Bassa tiene però l'antialiasing 2× e la scala all'85 %, per non essere sgranata (SNZ-102, scelta della persona).
Un luogo si disegna per i limiti di Alta; non si fanno modelli o livelli diversi per i PC deboli. I livelli stanno
nei dati, la scelta in `settings.json`; non toccano rete né regole.

Come sono fatti (SNZ-96):

- **I dati** stanno in `gioco/dati/grafica.json`: per ogni livello sincronia verticale, limite di fotogrammi, scala della
  scena 3D, ombre, antialiasing e distanza; poi le misure delle ombre e delle tre distanze. Il file è fuori da
  `parametri.json` perché **non entra in `contentHash`**: chi ritocca la grafica gioca lo stesso con gli altri.

  | Distanza | Nebbia da · tutto coperto da · la camera disegna fino a |
  |---|---|
  | Corta · Media · Lunga | 44 · 56 · 60 m — 47 · 72 · 80 m — 50 · 90 · 100 m |

  Anche con la corta la nebbia comincia oltre la mira (40 m) e oltre l'arma più lunga di `abilita.json`, più i 3 m della
  camera: un bersaglio a tiro si vede sempre uguale. Un test lo controlla, e ferma un'arma nuova che va più in là.
- **Le scelte** (`Core/Save/GraphicsSettings`): il livello e le sole voci cambiate a mano; una voce vuota vale quanto dice il
  livello. Lo schermo intero non è di nessun livello: cambiarlo rende «Personalizzata», ma scegliendo un livello resta.
- **Il livello di partenza** lo dice `GraphicsData.StartLevel` dalla scheda che il motore sta usando: Media con una dedicata,
  Bassa con ogni altra. Si sceglie e si scrive una volta, al primo avvio con una finestra; headless vale Bassa e non si scrive.
- **Chi applica**: `Boot/GraphicsOptions` ciò che è della finestra (scala, MSAA, ombre delle lampade, limite, sincronia,
  schermo), `World/LocationGraphics`, un nodo di ogni luogo, ciò che è del luogo (piano lontano della camera, nebbia, ombre
  del sole). La scena di un luogo porta i valori di Alta. La nebbia è in profondità e prende il colore del cielo.
- **Il passo della fisica resta 60 al secondo** con qualunque limite: movimento, ricariche e messaggi della partita
  avanzano lì. Chi ospita a 30 fotogrammi riceve i messaggi a ogni fotogramma, quindi fino a 33 ms dopo.

## 8. Modello dei dati

### 8.1 Dati statici (in `gioco/dati/`, JSON, chiavi camelCase, identificatori snake_case)

| File | Contenuto |
|---|---|
| `parametri.json` | Tutti i numeri di bilanciamento (RNF-05, T-002): durata del giorno, timer di reset, vite, danni, cooldown, prezzi, soglie, giorni di ricrescita, porta di rete. Un parametro mancante o non valido: messaggio all'avvio col suo percorso (es. `player.maxHealth`) |
| `grafica.json` | I tre livelli di grafica e le misure di ombre e distanze (SNZ-96, §7.6). Non è una regola: non entra in `contentHash`. Un errore ferma l'avvio come negli altri file |
| `luce.json` | La luce dei luoghi all'aperto a ogni ora (SNZ-23, §7.6). Come `grafica.json`: fuori da `contentHash`, e un errore ferma l'avvio |
| `oggetti.json` | Definizioni degli oggetti: id, tipo (arma, armatura, pozione, risorsa, prodotto), misura nella griglia dell'inventario (`width` × `height`, da 1, non più grande della griglia; dalla SNZ-198), quanti in una pila (`maxStack`, da 1; armi e armature 1), valori, il modello da cui nasce l'icona (`model`, SNZ-199, §7.4); l'icona ha la misura `width` × `height`. Dalla SNZ-209 armi e armature dicono il loro posto dell'equipaggiamento (`slot`, obbligatorio: `head`, `neck`, `chest`, `legs`, `hands`, `feet`, `weapon`, `offhand`; un'arma solo `weapon` o `offhand`, un'armatura mai `weapon`) e i pezzi che si vedono addosso (`wear`, facoltativo: `socket` del corpo base e `model`, coi suoi colori, accanto ai pezzi della classe; uno uguale a quello che la classe ha già su quel socket non si ripete). Dalla SNZ-254 `deposit` (facoltativo): `true` o `false` se va da solo nella grande cassa del gruppo all'arrivo, al posto di ciò che dice il suo tipo (§7.5 «La grande cassa del gruppo»). Dalla SNZ-392 `held` (facoltativo, solo di un'arma): la scena `scenes/visual/<held>.tscn` che prende il posto dell'arma della classe, in mano e riposta, coi nomi dei nodi della scena della classe (un arco ha `Wood` e `String`), anche agli altri giocatori; e `modifiers` (facoltativo, armi e armature): i modificatori della fonte dell'equipaggiamento, come quelli di una classe (`stat`, `kind`, `value`), il tratto di un pezzo unico |
| `classi.json`, `razze.json`, `job.json` | Classi con abilità, razza MVP, job con struttura. Dalla SNZ-345 ogni classe ha l'albero, `tree` (D-90, RF-139): nodi `{ id, cost, requires?, effect }`, con `id` unico nella classe, `cost` in punti di quella classe (da 1), `requires` gli `id` di altri nodi dello stesso albero, ed `effect` di tipo `ability` (`ability`, da `abilita.json`), `modifier` (`stat`, `kind`, `value`, come i modificatori della classe: vale solo nelle run con quella classe, fonte `class_tree`) o `subclass` (`class`, un'altra classe di `classi.json`). Una sottoclasse nomina la madre con `parent` (che esiste, non è lei e non ci torna: `cycle`), e i potenziamenti sbloccati nell'albero della madre, e delle madri di lei, valgono anche nelle sue run (D5 di SNZ-346); testi `class.<classe>.node.<nodo>.name` e `.desc`. La validazione dice prerequisiti che non esistono, cicli (`cycle`) e costi non positivi, col nodo nel dettaglio. Il contenuto vero lo scrive il game designer. Dalla SNZ-348 un'abilità dei posti che un nodo `ability` sblocca si usa solo col nodo sbloccato; finché ND-07 non lo usa, l'effetto `subclass` si sblocca e basta. Dalla SNZ-350 (D-97) ogni classe può avere l'equipaggiamento di base, `baseWeapon` e `baseArmor` (ID di `oggetti.json`, facoltativi): l'arma va nel posto `weapon`, l'armatura in un altro posto, e la classe li porta (`classTags`), se no `invalid_value`; chi entra nel dungeon senza un'arma adatta alla classe della run li riceve gratis (`ItemRules.GiveClassKit`) |
| `vestiti.json`, `tinte.json` | L'aspetto del personaggio (SNZ-121, §7.4): vestiti, capelli e barbe (`id`, `part`, `model` o `null`, `dye` di partenza) e tinte (`id`, `use`, i quattro `tones`) |
| `occhi.json`, `espressioni.json` | La faccia (SNZ-147, §7.4): le forme degli occhi (`id`, `model`, testo `eyes.<id>.name`) e le espressioni (`id`, le pose `brows`, `eyes` e `mouth`, `blinks`). I colori degli occhi sono in `tinte.json` con `use` `eyes`; lì anche `brows` sui capelli e `mouth` sulla pelle |
| `azioni_faccia.json` | Che faccia fa chi compie un'azione (SNZ-152, §7.4): `id` dell'azione, `priority`, `faces` (in fila, `expression` e `seconds`) |
| `strutture.json`, `ricette.json` | Strutture costruibili (costo, job, deposito, le categorie delle ricette `categories`: SNZ-253), ricette di Fucina e Laboratorio (con la loro `category` e, facoltativo, il lavoro a mano `handwork` con le sue fasi `smelt`, `hammer`, `quench`, `sequence`: SNZ-274, MINIGIOCO_FABBRO §5.2) |
| `mercanti.json` | Mercanti, cataloghi, soglie e premi di reputazione |
| `dialoghi.json` | I dialoghi degli NPC (SNZ-308), uno per NPC, con l'`id` dell'NPC (oggi un mercante): `openings` (`node`, `when`: la prima che vale; l'ultima senza condizioni) e `nodes` (`id`, `choices`: `id`, `next` o niente per chiudere, `when`, `effects`). Condizioni (`type`): `time_of_day` (`from`, `to`), `job`, `class`, `race`; effetti: `open_shop`. I testi si ricavano: `dialogue.<npc>.<nodo>` e `dialogue.<npc>.<nodo>.<scelta>` |
| `specie.json` | Specie e stadi (dalla 1.39): per stadio `visual`, `brain`, `baseStats` (vita, danno, riduzione, velocità), `senses` (vista, sguardo, udito, rinuncia, avviso, rancore), `abilities` (la prima è l'attacco), `loot` (oggetto, quanti, probabilità), `evolveAt` dal secondo, `body` (la capsula e gli occhi, dalla 1.42), `tactics` (schivate e riposizionamento, dalla 1.56), `rank` e `statusResist` (il boss e la resistenza agli stati, facoltativi, dalla 1.62), `lootPick` (SNZ-392, facoltativo: oltre al `loot` cade sempre una sola di queste voci, `itemId`, `count`, `weight`, scelta col suo peso: il pezzo unico del boss); poi la regola della memoria della specie (T-046) |
>
| `specie.json` | Specie e stadi (dalla 1.39): per stadio `visual`, `brain`, `baseStats` (vita, danno, riduzione, velocità), `senses` (vista, sguardo, udito, rinuncia, avviso, rancore), `abilities` (la prima è l'attacco), `loot` (oggetto, quanti, probabilità), `evolveAt` dal secondo; poi la regola della memoria della specie (T-046) |
| `pezzi.json` | Pezzi d'ambiente: modello o scena, che cosa fermano, ombra, luce, quanto si diradano (§7.5). Non hanno un nome a schermo, quindi nessun testo |
| `abilita.json` | Abilità (dalla 1.1): id, bersaglio (per un proiettile il suo tipo e `launchHeight`: §7.6), tempo di ricarica, elenco di effetti (§11.3), `staminaCost`, la stamina che costa a chi ne ha (SNZ-246, §7.4 «La stamina»); per l'attacco di un nemico (dalla 1.42) `windupSeconds`, l'istante del colpo, e `lunge`, lo spostamento (§7.5 «I nemici») |
| `proiettili.json` | Tipi di proiettile (SNZ-20, §7.6 «I proiettili»): aspetto, velocità per la carica, gravità, misura, che cosa fanno all'impatto, durata, rotazione. Non hanno un nome a schermo |
| `tipologie_stanze.json` | Le tipologie delle stanze del dungeon (SNZ-168, §7.5): `id`, lato `sideMin`-`sideMax`, corridoi `corridorMin`-`corridorMax`, `ceiling`, passaggi `passageWidth` × `passageHeight`, in metri. Un `.livello` di stanza ne nomina una nella riga `tipo`. Sta qui e non in `parametri.json` perché ha una voce per tipologia, con l'`id` a cui la stanza si riferisce, come i pezzi; entra in `contentHash` |
| `raccolta.json` | I nodi di risorse e gli oggetti distruttibili (SNZ-34, §7.5 «La raccolta»): `id`, `kind` (`ore_node`, `herb_node`, `breakable`, `chest`, `group_chest`: il marcatore su cui sta), `piece` e `spentPiece` (i pezzi di `pezzi.json` intero e consumato o rotto; senza `spentPiece` si vede l'intero schiacciato), `days` (dopo quanti giorni di gioco torna, da 1), `loot` (come quello degli stadi: per un nodo la risorsa nella sua quantità, con `chance` 1; per un distruttibile il piccolo bottino) e, solo per un distruttibile, `health` (la vita), o al suo posto, per un baule o una grande cassa che si aprono (SNZ-241, SNZ-261), `store` (`{ width, height }`, la griglia) e `draws` (quante voci tira dalla tabella del bottino del luogo, `[da, a]`; senza `loot` e senza `health`). Un distruttibile che si rompe ha anche `shatter` (SNZ-244), ciò che schizza quando si rompe: `pieces` e `dust` (quanti pezzi e quanti cubetti di polvere), `seconds` (quanto durano), `speed` (a quanti m/s schizzano), `size` (`[larghezza, altezza, lunghezza]` di un pezzo, in metri) e `colors` (quanti dei colori più usati del modello intero prendono i pezzi; la polvere ha il colore medio, schiarito); come volano (caduta, rimbalzo, quanti insieme) lo dice `scenes/visual/shatter_bits.tscn`, e le vede ogni PC che ha costruito il luogo, quando l'ospite toglie il segno. Dalla SNZ-254 il tipo `group_chest` (il marcatore `grande_cassa`, con `store` obbligatorio), `scale` (quanto è più grande il pezzo, da 1) e, per una cassa, `deposit` (`kinds`, i tipi di oggetto che raccoglie da sola, e `keep`, `[ { kind, count } ]`, quanti ne restano nello zaino per oggetto; §7.5 «La grande cassa del gruppo»). Più voci dello stesso tipo: ogni marcatore ne prende una dalla sua chiave, sempre la stessa |
| `biomi.json` | Biomi (dalla 1.1): file `.livello` della regione, gruppo di stanze del dungeon, specie e pesi, nodi di risorse, ambiente (aperto o chiuso, luce, nebbia: §7.6). Dal SNZ-39 il dungeon: `composer`, `floors` e `species` (`speciesId`, `weight`, `floors` `[da, a]`); dal SNZ-186 `themes` (`id`, `floors`, `roomGroup`, `surroundings`, `pieces`) al posto di `roomGroup`, §7.5 «La composizione di un piano»; dal SNZ-170, per tema, `pieces.breakables` e `loot` (`itemId`, `count`, `weight`), §7.5 «Il piano nel mondo» |
| `bottino_piani.json` | Il bottino dei piani del dungeon (SNZ-226, letto dalla SNZ-227, §7.5 «Il piano nel mondo»): `id`, `floors` `[da, a]`, `room` (le stanze) e `prize` (il vicolo col premio e la zona segreta), voci come il `loot` dei temi; ciò che manca lo dà il tema. Entra in `contentHash` |
| `difficolta_giocatori.json` | La difficoltà secondo i giocatori collegati (SNZ-22, RF-07, §7.5 «I giocatori collegati»): `perPlayers`, una riga per numero di giocatori da 1 senza buchi (`players`, `healthMultiplier` e `enemyCountMultiplier`, da 1; oltre l'ultima vale l'ultima), `density`, le fasce di piani senza sovrapposizioni (`floors` `[da, a]`, `enemiesPerPoint` `[min, max]` da 1, `enemyChance` fra 0 e 1, che sostituisce `dungeon.floor.enemyChance`), e `spreadMeters` (da 0). Non è un file di voci con `id`: lo legge `PlayerDifficultyReader`, severo come gli altri, e un errore ferma l'avvio; senza il file non c'è adattamento. Entra in `contentHash` |
| `quest.json` | Gli annunci della bacheca della gilda (SNZ-364, docs/BACHECA_QUEST.md §5): `id`, `kind` (`hunt`, `deliver`, `reach_floor`, `defeat_boss`), `band` (`notice`, `bounty`, `contract`), `stars` (1-4), `goal` coi campi del suo tipo (`speciesId` e `count` la caccia, che vive in un piano dei dungeon; `itemId` e `count` la raccolta; `floor` la profondità, fino all'ultimo piano; `speciesId` il capo, che è il `boss` di un dungeon), `floors` `[da, a]` facoltativo solo per la caccia, `reward` (`coins` da 1, `classPoints` da 0, `items`). È il catalogo comune da cui ogni giocatore ha la sua bacheca (personale, D1 di SNZ-359; quanti annunci per giocatore: `guild` in `parametri.json`). Testi `quest.<id>.name` e `.desc`. Entra in `contentHash` |

**`blocksCamera` sui pezzi** (SNZ-103). Ferma la camera **e** i colpi in mischia (§7.3, §11.1): `false` lo si scrive solo
su un pezzo che non deve fermare né l'una né gli altri, come un cespuglio o un oggetto basso. Su un muro vero (che ferma chi
cammina: `blocksWalk`) non si usa mai, perché lascerebbe passare i colpi; un muro che si attraversa con lo sguardo si dice
con `seeThrough`, e `blocksCamera` resta vero. Il nemico che ha la sua `Hurtbox` ha la capsula nel figlio `Collision`;
se manca, la scena dà un errore che la nomina e il bersaglio non è colpibile (SNZ-103).

Dalla 1.1 ogni file di definizioni segue §11.2 (forma comune, ID stabili, registri, validazione
all'avvio); un numero di bilanciamento sta **in un posto solo**: in `parametri.json` se è globale,
nella definizione se è di quel contenuto (E-3).

### 8.2 Salvataggio della partita (A-08, A-13)

Un file per partita: `user://campaigns/<campaignId>/campaign.json` (con `use_custom_user_dir`, in
`%APPDATA%\Sanzen`), scritto in modo atomico (T-008). Impostazioni locali a parte, in
`user://settings.json` (`memberId`, nome, lingua, chiave del gruppo; dalla T-067 `camera`:
`mouseSensitivity`, `stickSensitivity`, `invertY`, `shoulder`, con la versione 3 e la sua migrazione; dalla SNZ-96, versione 4, `graphics`: `level`, `custom`,
`screenMode`, `vSync`, `maxFps`, `renderScale`, `shadows`, `antialiasing`, `viewDistance`, `showPerformance`. Lì `null`, o un
valore che non si riconosce, vuol dire «quello del livello», e un `level` che manca si sceglie dalla scheda video; dalla SNZ-220,
versione 5, `quickBars`, facoltativo: per ogni personaggio che l'ha sistemato, `characterId` e i quattro `items` del rombo delle
scorciatoie, su, destra, giù, sinistra, `null` per un posto vuoto; dalla SNZ-225, versione 6, `damageNumbers`: se si vedono i numeri del
danno sopra nemici e alleati, `true` per chi viene dalla 5).
Accanto, `tutorials.json` (SNZ-377, versione 1, con la stessa scrittura atomica e le stesse regole di versione): `hidden`, gli
identificatori delle strutture il cui minigioco del lavoro a mano non mostra più la spiegazione prima di cominciare. Sta fuori da
`settings.json` perché una build che lo conosce non ne cambi la versione: le altre build continuano a leggere le impostazioni.
Schema (le liste sono array di oggetti):

```text
Campaign
  schemaVersion: int            versione dello schema, con migrazioni in Core/Save/Migrations
  campaignId: uuid · name: string · revision: int · savedAt: ISO-8601 · gameVersion: string
  time: { gameDay: int, minuteOfDay: int, totalGameMinutes: long }        (SNZ-23)
  members:    [ { memberId, displayName } ]
  characters: [ { characterId, memberId, name, race, characterClass, job,
                  coins, jobExperience,                                      (level ed experience fino alla versione 22: SNZ-348, v23)
                  classes: [ { class, points, unlocked: [ { node, cost } ], slots: [abilityId|null] | null } ] (SNZ-345; slots SNZ-351, v22),
                  appearance: { skin, hair, hairDye, top, topDye, bottom, bottomDye, shoes, shoesDye, eyes, eyesDye, beard },
                  inventory: [ { x, y, item: ItemStack } ] (la griglia, SNZ-198),
                  equipment: { head, neck, chest, legs, hands, feet, weapon, offhand } (SNZ-209; prima { weapon, armor }),
                  location: { locationId, x, y, z },
                  dungeonLocks: [ { dungeonId, untilResetIndex } ],          (T-044)
                  quests: { week: long|null, board: [questId], active: [ { quest, count } ], done: [questId] } } ]
                                                                             (SNZ-366, versione 20: la bacheca personale; week null = mai guardata;
                                                                              un annuncio che quest.json non ha più si toglie con una riga nel registro)
                  run: { class, floors, kills, boss } | null                 (SNZ-347, versione 21: la run aperta nel dungeon)
  baseCampGround: [ItemStack]                                                (SNZ-198)
  spentSpots: [ { key, readyDay } ]                                          (SNZ-34)
  chests: [ { key, gatheringId, week: long|null, items: [ { x, y, item: ItemStack } ] } ]  (SNZ-241)
  openHandwork: [ { structureId, recipeId, characterId } ]                  (SNZ-275, i lavori a mano aperti dopo la colata)
  structureStores: [ { structureId, items: [ { x, y, item: ItemStack } ] } ] (SNZ-216, strutture non costruite)
  baseCamp:   { plots: [ { plotId, structureId|null, store?: [ { x, y, item } ] } ], sharedChest: [ItemStack] }  (T-025, T-026, SNZ-216)
  town:       { reputation: [ { merchantId, points } ] }                      (D-41)
  regions:    [ { regionId, dungeonDiscovered: bool,
                  camps:      [ { spawnId, deadUntilMinute|null } ],
                  corpses:    [Corpse], groundItems: [GroundItem] } ]
  dungeons:   [ { dungeonId, regionId, seed: int, resetIndex: int,
                  layout: [ { roomId, gridX, gridZ, exits: [ "N"|"S"|"E"|"W" ] } ],
                  state: "fresh"|"occupied"|"awaiting_reset",
                  resetRemainingMinutes: int|null,                          (T-041)
                  enemies: [ { enemyId, species, stage, evolutionXp, alive, roomId, x, y, z,
                               carriedLoot: [ { fromCharacterId, items: [ItemStack] } ] } ],
                  lootTaken: [ spawnPointId ], brokenBreakables: [ breakableId ],
                  corpses: [Corpse], groundItems: [GroundItem],
                  speciesMemory: [ { species, veteransLastExpedition: int } ] } ]  (T-047)
ItemStack  = { itemInstanceId, itemId, quantity, grade }   (grade: common|good|fine|masterwork, SNZ-272)
Corpse     = { corpseId, characterId, killerEnemyId|null, items: [ItemStack], coins, x, y, z,
               expiresAtMinute|null }
GroundItem = { itemStack: ItemStack, x, y, z }
```

Regole: gli istanti futuri sono in **minuti di gioco totali** (`totalGameMinutes`), che scorrono solo a
partita aperta (D-23, D-17); i portatori di bottino (T-045) sono i nemici con `carriedLoot` non vuoto e
sopravvivono al reset; l'identità di un oggetto (`itemInstanceId`) serve ai conflitti di raccolta.
Ogni card che aggiunge dati aggiunge qui i suoi campi, aggiorna questo schema e, se cambia un campo
esistente, scrive la migrazione e alza `schemaVersion`. **Dalla 1.1 la regola è più stretta**: ogni
cambio dello schema, anche solo un campo aggiunto, alza `schemaVersion` e porta una migrazione e il
file campione della versione precedente (§11.5). Il salvataggio contiene solo **ID** di contenuti
(`race`, `characterClass`, `species`, `itemId`…), mai copie dei loro valori: un ribilanciamento vale
anche per le partite già salvate.

**Il tempo** (SNZ-23). `time` c'era già, quindi lo schema non cambia. Una partita nuova comincia al mattino del giorno 1
(`time.morningHour`); un giorno o un minuto che non esistono, o un tempo trascorso che non è quello di quel
giorno e minuto, rendono il salvataggio illeggibile (`Common/GameTimeLimits`, gli stessi limiti dell'ora detta ai client). All'ultimo giorno, il milionesimo, il tempo si ferma.
Dormendo (`GameCalendar.PassToMorning`, solo chi decide il tempo) si va al prossimo mattino che viene: alle 22:00 del giorno 3 alle 7:00 del 4,
alle 2:15 del giorno 3 alle 7:00 del 3, senza un altro `DayStarted`, che c'è stato a mezzanotte. Il tempo trascorso avanza di quanto è passato davvero. In partita il tempo sta in
`Rules/Time/GameCalendar` (`GameState.Calendar`), lo fa scorrere `Sim/TimeSystem`, e `Main` lo riporta nel salvataggio a ogni scrittura e alla
chiusura. I timer leggono `IGameClock.TotalGameMinutes`. Prima che il tempo scorresse ogni partita si salvava alla mezzanotte del giorno 1, con
niente trascorso: un'ora così si legge come il mattino del giorno 1 (`CampaignCodec`), se no riaprirebbe al buio. Oggi nessuna partita ci passa.

**Nel codice (T-008)**: `Core/Save` — `Campaign` e i suoi record, `CampaignCodec` (versione, migrazioni,
lettura severa, verifica degli ID), `CampaignStore` (crea, salva, carica, elenca per «Continua»),
`SettingsStore`, `AtomicFile` (temporaneo `.tmp`, poi sostituzione), `CampaignSchema` e
`SettingsSchema` con la versione corrente, `Migrations/`. **La versione 1 porta**: l'intestazione,
`time`, `members` e di `characters` solo `characterId, memberId, name, race, characterClass, job,
inventory, location`; gli altri campi dello schema qui sopra li aggiungono le loro card, alzando la
versione. **La versione 2 (T-014)** aggiunge a `characters` `level` (≥ 1) ed `experience` (≥ 0,
l'esperienza totale); la migrazione da 1 dà a ogni personaggio livello 1 ed esperienza 0. Livello ed
esperienza stanno solo qui, nello stato persistente del personaggio: la morte (T-042) non li tocca.
**La versione 4 (SNZ-121)** aggiunge `appearance`, ID di `vestiti.json` e `tinte.json`; la migrazione dalla 3 lo mette a `null`, e la
lettura dà quello di partenza a chi non ce l'ha o ne ha uno che non si può portare: un vestito non costa mai la partita.
**La versione 5 (SNZ-147)** aggiunge ad `appearance` `eyes` (ID di `occhi.json`) ed `eyesDye`; la migrazione dalla 4 li mette a `null`, e la lettura dà
quelli di partenza a chi non li ha o ne ha di sbagliati, senza toccare i vestiti.
**La versione 6 (SNZ-151)** aggiunge ad `appearance` `beard` (ID di `vestiti.json`); la migrazione dalla 5 lo mette a `null`, e la lettura dà nessuna barba a chi non
l'ha o ne ha una che non c'è, senza toccare il resto.
**La versione 7 (SNZ-42)** aggiunge alla partita `corpses: [ { corpseId, characterId, location: { locationId, x, y, z }, gameDay, items: [ItemStack] } ]`, i corpi
di chi è morto, in ogni luogo (le monete sono l'oggetto `coin` fra le pile); la migrazione dalla 6 la mette vuota, e la lettura controlla le pile come quelle
dell'inventario. Le forme `regions[].corpses` e `dungeons[].corpses` qui sopra restano il progetto di T-041. Un corpo svuotato del tutto
(SNZ-43, `Corpses.Loot`) esce da `corpses`; uno svuotato in parte vi resta con ciò che gli rimane, senza cambiare versione.
**La versione 9 (SNZ-26)** aggiunge alla partita `baseCamp: { plots: [ { plotId, structureId } ] }`, le strutture costruite sui lotti del
campo base: `plotId` è il nome del lotto, `"<x>_<z>"` dal suo marcatore, e `structureId` l'id di `strutture.json`. Ci sono solo i lotti
costruiti. La migrazione dalla 8 la mette vuota; la lettura rifiuta un lotto senza nome, un lotto o una struttura ripetuti e una struttura che
i dati non hanno. Un lotto che il campo non ha più si legge, e non mostra niente.
**La versione 8 (SNZ-198)** porta l'inventario a griglia: `characters[].inventory` è la lista delle pile coi loro posti, `{ x, y, item }`, dove
`x` e `y` sono la colonna e la riga della cella in alto a sinistra della pila; e la partita ha `baseCampGround`, le pile che aspettano a terra al
campo base. La migrazione dalla 7 fa delle pile dei posti di prima, nel loro ordine, pile senza posto (`x` e `y` `null`); la lettura
(`CampaignCodec.Read`, che conosce la griglia e le misure degli oggetti) le mette nel primo posto libero dove entrano, e quelle che non entrano in
`baseCampGround`. Lo stesso vale per una pila salvata fuori dalla griglia o sopra un'altra (per esempio se la griglia dei parametri si stringe): non
costa la partita e niente si perde. Le pile di `baseCampGround` le fa nascere a terra al campo base chi decide, appena la scena è pronta
(`gioco/src/Net/MatchLeftovers`), e la partita si salva senza: da lì sono oggetti a terra come gli altri. Una pila oltre il `maxStack` del suo
oggetto (un massimo ribassato) si legge com'è, e non cresce più.
**La versione 10 (SNZ-34)** aggiunge `spentSpots`: i nodi di risorse consumati e i distruttibili rotti, con la chiave del marcatore
(`<luogo>/<tipo>/<x>/<strato>/<z>`, `Levels/GatheringMarkers`) e il giorno di gioco (`readyDay`) in cui tornano interi; la migrazione dalla 9
la mette vuota. Prende il posto di `nodes` e `breakables` che lo schema dava a `regions`, in minuti, e che ora non ci sono più: la card chiede
giorni di gioco, e una lista sola vale per ogni luogo, campo base e regione. Lo stato delle regole è in `Rules/World` (`GatheringSpots`, `SpentSpot`), e il passaggio
fra `SpentSpot` e `CampaignSpentSpot` sta in Godot (`Net/MatchGathering`), come per le pile.
**La versione 11 (SNZ-216)** salva i depositi delle strutture di lavorazione, con le pile al loro posto nella griglia del deposito (`store`
della struttura in `strutture.json`): quello di una struttura costruita col suo lotto, `baseCamp.plots[].store: [ { x, y, item: ItemStack } ]`
(manca se è vuoto), quelli delle strutture non costruite (il luogo di prova) in `structureStores: [ { structureId, items: [ { x, y, item } ] } ]`.
La migrazione dalla 10 mette `structureStores` vuota. La lettura controlla struttura e pile come quelle dell'inventario; una pila senza un
posto giusto va nel primo posto libero del suo deposito, e se non entra in `baseCampGround`, come quelle di una struttura che nei dati non ha
più un deposito. Una struttura costruita dopo che il suo deposito si è riempito nel luogo di prova se lo porta sul lotto al primo salvataggio.
**La versione 12 (SNZ-214)** aggiunge a un corpo `enemy: { species, stage } | null`: il corpo di un nemico, con dentro il suo bottino; `characterId`
è allora il combattente del nemico. La migrazione dalla 11 non cambia niente: i corpi salvati sono di personaggi. La lettura controlla specie e stadio
contro `specie.json`. Fuori dal dungeon sparisce dopo `enemies.corpseDays` giorni, nel dungeon resta fino al reset.
**La versione 13 (SNZ-209)** porta l'equipaggiamento a otto posti, `equipment: { head, neck, chest, legs, hands, feet, weapon, offhand }`,
ognuno una `ItemStack|null`. La migrazione dalla 12 tiene l'arma dov'è e mette l'armatura nel busto (`chest`): ciò che si indossava resta indossato.
La lettura (`CampaignCodec.Read`, che conosce i dati) rimette nel suo posto un pezzo che sta nel posto di un altro (l'elmo che fino alla 12 era
«l'armatura», o un oggetto a cui i dati hanno cambiato `slot`); se il suo posto è occupato va nella griglia, e da lì dove entra: non costa la
partita e niente si perde. Un oggetto che non si indossa, o una pila da più di uno, resta illeggibile. Il rapporto di un client
(`MemberCharacters.Report`) invece non si rimette a posto: un pezzo fuori dal suo posto, o di una classe che non lo porta, e il rapporto non si
tiene (`character_equipment_refused`).
**La versione 14 (SNZ-243)** aggiunge la mappa del dungeon che si scrive esplorando, `dungeonMaps: [ { dungeon, week, floors: [ { floor, areas: [int] } ] } ]`:
per ogni dungeon il seme della settimana a cui vale e, per piano, le zone già viste (gli indici di `FloorChart`, Rules/Dungeon). La migrazione dalla 13 non
cambia niente: manca, e si legge vuota. La lettura rifiuta un dungeon senza nome e toglie i doppioni e gli indici negativi. Una settimana diversa da quella
salvata è un altro dungeon (il reset, SNZ-41): la mappa riparte vuota (`DungeonCharts.Reveal`). In rete la manda l'ospite (`DungeonMapUpdate`, TypeId 28,
`protocolVersion` 34; con le casse di SNZ-241 insieme, 36), a chi entra e a ogni zona nuova; con la 34 anche `BodyState.IsReadingMap`, la pergamena in mano (la posa `map_hold`).
**La versione 15 (SNZ-241)** aggiunge `chests`: le casse che qualcuno ha aperto, con la chiave del marcatore, la voce di `raccolta.json` da cui
hanno la griglia (`store`), la settimana del piano in cui si sono riempite (`null` fuori dal dungeon) e le pile coi posti; la migrazione dalla 14
la mette vuota. La lettura controlla voce e pile come quelle dell'inventario; una pila senza un posto giusto va nel primo libero, e le pile di
una voce che non è più una cassa aspettano in `baseCampGround`. La grande cassa del gruppo (SNZ-254) è una di queste casse, con la voce `group_chest`: nessuna versione
nuova.
**La versione 16 (SNZ-272)** aggiunge a ogni pila il suo grado di qualità, `grade` (`common`, `good`, `fine`, `masterwork`; MINIGIOCO_FABBRO §4.1):
la migrazione dalla 15 lo mette `common` a ogni oggetto JSON con `itemInstanceId` e `itemId`, dovunque stia (zaino, equipaggiamento, corpi, terra,
depositi, casse); un grado che non c'è rende la partita illeggibile. Il grado è dell'oggetto (`ItemPile.Grade`, `Data/Definitions/ItemGrade`): pile di
gradi diversi non si impilano (`ItemRules`, `GridAim`), e il bonus del grado indossato (`inventory.grades` in `parametri.json`, per le armi il danno,
per le armature la riduzione) lo somma `ItemRules.BonusOf`. In rete viaggia come testo in `NetItem.Grade` (`protocolVersion` 38): lo decide chi crea
la pila, cioè l'ospite; una pila di un grado che non c'è non si legge, e un rapporto che ne ha una non si tiene. Il nome a schermo lo dice col testo
`inventory.grade.<grado>` (il Comune è il nome e basta) e la pila ha la cornice del tipo `ItemGrade<Grado>` del tema «Forgia» (`UI/ItemGradeFrame`). La
console di prova lo chiede con `dai ‹oggetto› [quanti] [grado]`.
**La versione 17 (SNZ-273)** aggiunge a ogni personaggio l'esperienza del suo job, `jobExperience` (MINIGIOCO_FABBRO §4.3): la migrazione dalla 16 la mette 0; un
numero negativo rende la partita illeggibile. Si conta soltanto (livelli e sblocchi del job non ci sono: D-3). Vive nel `CharacterProgress` accanto al livello e
all'esperienza, e `CharacterProgression.OnItemCrafted` (sottoscritto in `SimulationBuilder` all'`ItemCrafted` col suo `CrafterId`) dà `crafting.quickCraftExperience`
a chi ha lavorato una ricetta, alla Fucina come al Laboratorio; `crafting.gradeExperience` (10/15/20/30 per grado) aspetta il lavoro a mano. In rete la decide l'ospite:
viaggia in `NetCharacter.JobExperience` e in `ProgressUpdate.JobExperience` (`protocolVersion` 39). La scheda del personaggio la mostra (`inventory.job_experience`).
**La versione 18 (SNZ-275)** aggiunge i lavori a mano rimasti aperti dopo la colata, `openHandwork: [ { structureId, recipeId, characterId } ]`
(`Save/CampaignHandwork`, MINIGIOCO_FABBRO §6): la migrazione dalla 17 mette la lista vuota; una struttura o una ricetta che i dati non hanno rende la partita
illeggibile. Li scrive chi decide a ogni salvataggio, coi depositi; alla lettura li chiude come un Comune nel deposito della struttura, con l'esperienza del clic per
il personaggio. La struttura resta libera anche col deposito pieno: il Comune che non entra aspetta un posto (e resta in `openHandwork`), ed entra, con
l'esperienza, appena dal deposito si prende qualcosa (`MatchItems.DeliverWaiting`). Un lavoro prima della colata non si salva: non ha tolto niente.
**La versione 19 (SNZ-345)** aggiunge a ogni personaggio le sue classi, `classes: [ { class, points, unlocked: [ { node, cost } ] } ]` (`Save/CampaignClassStanding`,
D-90): per classe i punti non spesi e i nodi sbloccati dell'albero, nell'ordine in cui si sono sbloccati, col costo pagato; la migrazione dalla 18 mette la lista
vuota (che cosa diventano livelli ed esperienza lo dice ND-05). Una classe che i dati non hanno, una classe o un nodo ripetuti, punti negativi o un costo non
positivo rendono la partita illeggibile; un nodo che l'albero non ha più no (gli alberi cambiano con gli aggiornamenti, commento 2689 della card): all'apertura si
toglie, il suo costo torna ai punti non spesi della classe e una riga lo dice nel registro (`CampaignStore`, parametro `log`). In memoria stanno nel
`CharacterProgress` (`ClassBook`, `Rules/Characters`), quindi restano alla morte e al reset come il resto della crescita (due progressi con gli stessi numeri
sono uguali: `ClassBook` e `ClassStanding` si confrontano per valore, e nessun libro vale il libro vuoto); le regole sono in `ClassTrees`
(sblocco coi punti e i prerequisiti, o il no col motivo: `class_tree_requires` «Serve prima: ‹nodo›», `class_tree_not_enough_points` «Punti insufficienti»). In
rete decide l'ospite (`gioco/src/Net/MatchClasses`): il client chiede con `ClassNodeRequest`, l'ospite sblocca sulla crescita della sua simulazione, salva e
risponde con `ClassNodeAnswer`; il libro nuovo viaggia in `ProgressUpdate.Classes` e, all'ingresso, in `NetCharacter.Classes` (`protocolVersion` 43). La prova
di rete è in `test-gruppo` (`primo` chiede, l'ospite dà i punti e decide).
**La versione 22 (SNZ-351)** aggiunge a ogni classe di un personaggio la sua configurazione, `classes[].slots: [abilityId | null]` o `null`
(`Save/CampaignClassStanding`): le abilità scelte alla gilda per i posti della run, al più `ClassDef.AbilitySlotCount`; la migrazione dalla 21 la
mette `null` (i posti sono le abilità della classe). Un'abilità che i dati o la classe non hanno più lascia il posto vuoto (`ClassLoadouts.InSlot`).
La scelta non viaggia ancora in rete (`ClassBooks.ToNet`): su un client i posti sono quelli della classe.
**La classe della run (SNZ-350, ND-08, ND-10, D-91)** non cambia lo schema: è `characters[].class`, che da allora è la classe dell'ultima run. Si sceglie
all'altare, col portale della città, prima di entrare (`GamePlaces.ChooseRunClass` apre `UI/RunClassScreen`): le classi sbloccate (`RunClassChoice.Options`)
con l'ultima proposta; fuori dal dungeon e senza una run aperta, se no `run_class_in_run`. Decide l'ospite (`MatchClasses.DecideRunClass`): un client chiede con
`RunClassRequest` e l'ospite risponde con `RunClassAnswer` (`protocolVersion` 51); per un client il sì mette la classe nel suo personaggio, salva e la dice a
tutti (`AnnouncePresent`). Col sì ogni PC dà al suo personaggio la classe (`CarriedItems.Reclass`, il combattente rifatto: `TestPlay.RebindCombat`, e
sull'ospite `MatchCombat`) e l'equipaggiamento di base (`ItemRules.GiveClassKit`), e lo riporta come sempre; chi entra nel dungeon portato dal gruppo, senza
un'arma adatta, riceve lo stesso l'equipaggiamento di base (`TestPlay.DungeonEntered`). L'equipaggiamento per classe salvato alla gilda (commento 2813 della
card) è rimandato: l'arma resta al personaggio, e una che la classe nuova non porta torna nello zaino.
**In gruppo (SNZ-409)** il portale non porta subito tutti: chi decide apre la **chiamata all'altare** (`Rules/Characters/AltarCall`, da
`MatchClasses.CallToAltar`, chiamata da `LevelTrial.Decide` per un client e da `GamePlaces` per l'ospite che gioca). Chi ha usato il portale ha già scelto;
ogni altro personaggio presente si aspetta finché la sua `RunClassRequest` non ha il sì, al più per `dungeon.altarWaitSeconds`, e chi esce dalla partita non si
aspetta più. Lo stato va a tutti con `AltarCallUpdate` (47, nella `protocolVersion` 51, che non era ancora uscita): a chi è aspettato si apre da sé la scelta,
e tutti vedono in alto «in attesa di…» coi nomi e i secondi. Quando tutti hanno scelto, o il tempo è finito, la discesa parte (`MatchClasses.Step`): chi non
ha scelto entra con la classe che ha, quella proposta, e l'equipaggiamento di base come sempre (`TestPlay.DungeonEntered`). Da soli si entra subito.

**La versione 21 (SNZ-347, ND-04)** aggiunge a ogni personaggio la sua run aperta nel dungeon, `run: { class, floors, kills, boss }` o `null`
(`Save/CampaignClassRun`, D-90, RF-138): la classe con cui la run si fa e che cosa ha dato finora; la migrazione dalla 20 la mette `null`. Una classe che i
dati non hanno o un numero negativo rendono la partita illeggibile. In memoria sta in `GameState.Runs` (`Rules/Characters/ClassRuns`, una run per
personaggio), fuori dal `CharacterProgress`, così il progresso che va ai client non cambia a ogni nemico. Chi decide, dopo aver detto il posto di ogni
personaggio presente, dice con che classe gioca (`Sim/DungeonRuns.Follow`, da `TestPlay` per il suo e da `MatchCombat` per i membri): in un piano del
dungeon la run comincia, se non ce n'è una; fuori finisce con l'uscita (l'ingresso del piano 1, il portale dopo il boss, l'estrazione: tutte portano
fuori). La morte la chiude subito (`PlayerKilled`), e chi è morto non ne comincia una nuova finché il suo corpo è nel piano; il reset che divora chi è
dentro (D-82) la chiuderà con `DungeonRuns.End(…, Devoured)`. La run conta i piani raggiunti dalla scala (`FloorReached`), i nemici abbattuti nel piano
da chi era entro `progression.shareRadius` (`EnemyKilledOnFloor`, che dalla SNZ-347 porta il punto dell'uccisione) e il boss (`BossDefeated`). La fine
pubblica `ClassRunEnded` coi punti di `ClassRunPoints` (`classPoints` in `parametri.json`), una volta sola, e `CharacterProgression.OnClassRunEnded` li dà
alla classe della run e a nessun'altra. Perché i piani aperti da `LevelTrial` abbiano il loro nome, `GamePlaces.NameAt` chiede a `LevelTrial.FloorAt` il
piano che sta in quel punto (prima vi si era nella scena di prova, `test_play`, e le gesta della SNZ-365 non vedevano le uccisioni nei piani). Chi esce
dalla partita a metà run non è più seguito: la run resta nello stato e nel salvataggio, e rientrando continua. In rete (`MatchClasses`, `protocolVersion`
45) chi decide salva e dice a chi gioca quel personaggio «‹Classe›: +N punti» (`dungeon.run.class_points`, nel banner in alto, `UI/ClassRunText`): a sé
subito, a un client con `ClassRunNotice`; i punti arrivano come sempre con `ProgressUpdate.Classes`. Le prove: livello 1 (`ClassRunPointsTests`,
`DungeonRunsTests`, `ClassRunSaveTests`), `test-game -Solo punti-di-classe` (`ClassRunCheck`) e `test-gruppo`.
**Le quest in partita (SNZ-367, BACHECA_QUEST §7 Q-4)**: i diari della versione 20 (`characters[].quests`) li tiene chi decide, nei
`QuestJournals` della sua simulazione: li legge all'apertura della partita e li scrive a ogni salvataggio (`gioco/src/Gameplay/QuestDiaries`
passa fra `CampaignQuests`, `QuestJournal` e la rete); un client non li salva, e il suo rapporto non li tocca. In rete decide l'ospite
(`gioco/src/Net/MatchQuests`): il client chiede con `QuestRequest` (`look`, `take`, `turn_in`), l'ospite giudica con `Rules/Guild` e
`Sim/QuestDesk` e risponde a presa e consegna con `QuestAnswer`; il diario (`QuestJournalUpdate`, col personaggio di cui è) va **solo** al
client di quel personaggio, quando lo chiede e a ogni cambio, anche il conto salito per un compagno nello stesso piano (`GameEvents.QuestsCounted`,
dopo le regole): così il conto del gruppo arriva a chi ha la stessa quest e a nessun altro (`protocolVersion` 46, dopo i punti di classe della SNZ-347). La consegna muove gli oggetti
in un colpo (`MatchItems.DecideQuestTurnIn`): toglie quelli di una raccolta e mette le monete, nell'oggetto `guild.coinItem`, e gli oggetti del
premio; ciò che non entra va a terra. La settimana è `DungeonFloorPlaces.Week`, la stessa del dungeon (fissa finché SNZ-41 non la dà dal reset);
il livello di difficoltà, finché non c'è (RF-116), è il primo. Dalla console di prova: «bacheca», «prendi ‹annuncio›», «consegna ‹annuncio›». La
prova di rete è `test-bacheca`.
**La versione 23 (SNZ-348, ND-05)** toglie a ogni personaggio `level` ed `experience` (D-90: tutta la crescita è per i punti di classe). La migrazione
dalla 22 (`Save/Migrations/CampaignV22ToV23`, D-96, PA-37 b; dopo la 22 della SNZ-351) dà alla classe del personaggio (`characterClass`) 1 punto per ogni livello oltre il primo,
accanto a quelli che aveva in `classes`; un livello sotto 1 rende la partita illeggibile, come prima. Le abilità che il personaggio aveva restano
sbloccate: prima le aveva tutte dal livello 1, quindi i nodi dell'albero della sua classe che sbloccano un'abilità dei suoi posti entrano in `unlocked`,
col costo dei dati come pagato e senza togliere punti. Quei nodi li sa solo chi conosce i dati: la lettura usa la catena di
`CampaignMigrations.For(content)`; `CampaignMigrations.Chain`, senza dati, non sblocca nodi. In memoria il `CharacterProgress` non ha più livello né
esperienza (l'esperienza del job e le classi); `Progression`, `LevelBonus`, l'evento `CharacterLeveledUp`, la fonte `level` delle statistiche e
`Combatant.ExperienceReward` non ci sono più, ed `EnemyKilled` non porta esperienza. Le statistiche del personaggio vengono dalla classe della run, dai
potenziamenti del suo albero e dall'equipaggiamento (`Sim/PlayerCombatants`). Un'abilità dei posti della classe che un nodo del suo albero sblocca (effetto
`ability`) è sbloccata solo col nodo (`ClassTrees.IsAbilityUnlocked`): senza, la configurazione della classe non la offre e il posto senza scelta
resta vuoto (`ClassLoadouts.IsAvailable` e `InSlot`, SNZ-351); quella senza nodo, la prima, c'è da subito. In rete `NetCharacter` e `ProgressUpdate` non portano più livello ed esperienza (`protocolVersion` 48, dopo la 47 della pozione di SNZ-383). Nei parametri
`progression` ha solo `shareRadius`.
**La versione 3 (T-015)** aggiunge `equipment: { weapon, armor }` (due `ItemStack|null`; la
migrazione dalla 2 li mette a `null`) e la lettura rifiuta una pila con `quantity` ≤ 0, una pila da più
di uno di un oggetto che non si impila, e nell'equipaggiamento una pila che non sia un oggetto solo del
tipo del suo posto (un'arma in `weapon`, un'armatura in `armor`). Lo stato delle
regole è in `Rules/Inventory` (`ItemPile`, `CharacterInventory`, `CharacterEquipment`): poiché `Save` non
può usare `Rules` (§11.4), il passaggio fra `ItemStack` e `ItemPile` sta in Godot
(`gioco/src/Gameplay/CarriedItems`). I campioni stanno in `core/Sanzen.Core.Tests/Save/Campioni/`. In Godot la cartella è
`Boot/SaveLocation`: `user://`, o quella data dopo `--` con `--saves-dir=<cartella>`, che
`strumenti/test-game` passa sempre (`build/prove-salvataggi`).

**Il server dedicato** (A-46, dalla 1.62; SERVER_DEDICATO.md §2.3, §3): la cartella è `dati-server`
(`--cartella=`), con `server.json`, `campaigns/<campaignId>/campaign.json` nello stesso schema, il
registro e `riserva/`. Tutto ciò che salva l'ospite resta; in più il server salva **ogni
`autosaveMinutes`** minuti reali (5) se c'è qualcuno collegato o qualcosa è cambiato, **allo
spegnimento** (§6.6) e **quando esce l'ultimo giocatore**. A ogni salvataggio a intervalli tiene una
**copia di riserva** datata in `riserva/` (al più `backupsKept`, 48, più una al giorno per 7 giorni), con
la stessa scrittura atomica. La partita del server è **nuova** (creata al primo avvio con
`"campaign": "nuova"`); il server non ha un `memberId` né un personaggio, e non scrive `settings.json`.

## 9. Convenzioni di codice

### 9.1 Lingua

**Codice, dati e chiavi in inglese**; commenti, documenti, messaggi di commit in italiano (A-14).
Le API di Godot e .NET sono in inglese e i modelli sbagliano meno; il glossario lega i due mondi:

| Italiano | Codice | Italiano | Codice |
|---|---|---|---|
| Partita | `Campaign` | Luogo | `Location` |
| Membro / Ospite | `Member` / `Host` | Campo base / Città / Regione | `BaseCamp` / `Town` / `Region` |
| Sessione | `Session` | Stanza / Lotto / Struttura | `Room` / `Plot` / `Structure` |
| Personaggio / Classe / Razza | `Character` / `CharacterClass` / `Race` | Fucina / Laboratorio | `Forge` / `Laboratory` |
| Addosso | `Carried` | Baule condiviso | `SharedChest` |
| Spedizione | `Expedition` | Corpo | `Corpse` |
| Memoria evolutiva | `EvolutionMemory` | Portatore | `LootCarrier` |
| Nodo di risorse / Distruttibile | `ResourceNode` / `Breakable` | Mercante / Reputazione / Monete | `Merchant` / `Reputation` / `Coins` |
| Specie / Stadio | `Species` / `Stage` | Giorno di gioco / Tempo di gioco | `GameDay` / `GameTime` |

### 9.2 C#

- Convenzioni .NET: `PascalCase` per tipi, metodi, proprietà; `_camelCase` per i campi privati;
  namespace a livello di file (`namespace Sanzen.Core.Rules;`); un tipo per file, il file col nome del tipo.
- `<Nullable>enable</Nullable>` e `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in tutti i
  progetti; `dotnet format --verify-no-changes` nella verifica di ogni card.
- **Core deterministico**: niente `DateTime.Now`, niente `Random` globale, niente stato statico
  mutabile; il tempo arriva da `IGameClock`, il caso da un `Rng` con seme passato esplicitamente
  (la composizione del dungeon si ripete dal `seed`, T-039).
- Errori: un esito atteso (inventario pieno, job sbagliato, monete insufficienti) è un risultato
  `Result`/`Result<T>` con un codice (`InventoryFull`, `JobRequired`…) che la UI traduce con la chiave
  `error.<codice>`; un'eccezione è solo un difetto.
- Godot: i nodi C# sono `partial` e sottili; segnali Godot solo verso la UI, eventi C# dentro Core.
  RPC solo nelle classi di `gioco/src/Net`.
- Dalla 1.1: composizione invece di ereditarietà, ID tipizzati, eventi di dominio, punti di
  estensione e ciò che non si astrae sono in §11, e valgono come queste righe.

**Ogni fotogramma** (SNZ-105). In ciò che gira a ogni `_Process` o `_PhysicsProcess` non si creano oggetti Godot che .NET
deve finalizzare: niente `GetNode("…")` (il testo diventa un `NodePath`: il nodo si tiene in un campo), niente testi al posto
di uno `StringName` statico, niente `GetChildren()` (`GetChildCount` e `GetChild`), niente domande a
`PhysicsDirectSpaceState3D` (un `RayCast3D` o uno `ShapeCast3D` spento, interrogato a mano). In `Sanzen.Core`, negli stessi
posti, niente LINQ né `foreach` su un'interfaccia.

### 9.3 Scene e risorse

- Nomi di file `snake_case` (`goblin_veteran.tscn`), nomi di nodo `PascalCase`.
- Una scena per entità o schermata; niente scene oltre ~200 righe di testo: si scompongono.
- Chi modifica un `.tscn` a mano verifica che il progetto si importi in headless senza errori
  (`strumenti/import`), che è parte della verifica della card.

### 9.4 Testi

`gioco/testi/testi.csv` con colonne `keys,it,en`; chiavi `area.schermata.voce` (`menu.main.host`,
`error.inventory_full`). Una chiave mancante si vede come chiave (T-003), e un test controlla che ogni
chiave abbia entrambe le lingue.

### 9.5 Test

| Livello | Dove | Come si lancia | Per che cosa |
|---|---|---|---|
| 1 | `core/Sanzen.Core.Tests` | `dotnet test` | Ogni regola di gioco, salvataggio e migrazioni, formati `.bbmodel`/`.livello`, parametri |
| 2 | `gioco/test` | Godot `--headless` con gdUnit4Net (o runner nostro) | Scene che si caricano, input simulato, costruzione dei luoghi, UI navigabile col solo controller |
| 3 | `strumenti/test-net` | 1 ospite + 1-3 client headless sulla stessa macchina, bot che giocano | Ingresso, partita piena, repliche, conflitti, copia del salvataggio, e la prova di durata di T-010 con confronto periodico dell'hash dello stato fra le macchine |
| 1 (relay, dalla 1.3) | `relay/Sanzen.Relay.Tests` e `core/Sanzen.Core.Tests` (`Net/Relay`, `InviteCode`) | `dotnet test` | Codec dei messaggi del relay, codice d'invito formato 2 (e formato 1 invariato), HMAC, tabella di partite e legami, ogni limite di RELAY.md §5.1 con un orologio finto, nessuna risposta più lunga della richiesta, nessun IP intero nei log |
| 3 (relay, dalla 1.3) | `strumenti/test-net` | Il **relay vero** come processo su `127.0.0.1` con porte di prova (37450, 37451, 37460-37467) e una chiave di prova generata al volo; 1 ospite + 2-3 client headless che entrano col codice di formato 2 | Ingresso via relay, «Partita piena» al quinto, segreto sbagliato rifiutato, chiave sbagliata all'apertura rifiutata, client in «rete locale» (loopback) che entra diretto, chiusura per inattività; misura di banda e andata-ritorno attraverso il relay |

Ogni card di Gameplay porta test di livello 1 (rosso prima, verde dopo); le card di Rete un test di
livello 3; ciò che si giudica solo a occhio (aspetto, tono, leggibilità) va nella lista di collaudo
manuale della card, per la persona. **La vista** (dalla 1.5): senza finestra il motore non cattura il puntatore e
non disegna, quindi i test guardano ciò che il gioco chiede (`PointerControl`) e dove sta la camera, non i pixel;
comodità, leggibilità e fotogrammi al secondo li giudica la persona.
**Il passo dei fotogrammi nelle prove senza finestra** (dalla 1.44, SNZ-122): su Windows, col timer di sistema a 15 ms, i fotogrammi senza finestra
arrivano a coppie (14 ms e 1 ms) e Godot dà a ognuno un passo lisciato (8 ms). `CharacterAnimator` ricava la velocità dalle posizioni
sul passo e vede 16 e 1 m/s a turno: scarta il 16 come salto di posizione e il personaggio degli altri sembra fermo (la corsa, la falcata
e lo scatto di `test-sync` cadevano a caso, a seconda di ciò che girava sulla macchina). Le prove a più processi (`SyncProbe`) mettono
`Engine.PhysicsJitterFix` a 0, così il passo è il tempo vero; il gioco con la finestra non ne ha bisogno (sincronia verticale).
Le prove del relay non usano le porte del gioco né si aprono alla
rete (come `NetworkSettings.Loopback`); il comportamento coi router veri non esiste sul loopback e si
giudica nel **collaudo fra case** della persona (R-6), con una lista.

### 9.6 Comandi (in `strumenti/`, uno script per verbo)

`build` (esportazione Windows in `build/`), `test-core`, `test-game` (con `-Solo bacheca` la bacheca della gilda, SNZ-368), `test-net`, `test-oggetti`, `test-combattimento`, `test-incastri`, `test-tempo`, `test-quote` (SNZ-143), `test-gruppo` (SNZ-130), `test-console` (SNZ-213), `test-bacheca` (SNZ-367: la bacheca della gilda fra l'ospite e un client), `test-boss` (SNZ-40: il comando «boss», le mosse del Re dei Lumi col caso fissato e l'uscita verso la città, `BossCheck`), `test-costruire` (SNZ-26), `test-fucina` (SNZ-275: il lavoro a mano fra l'ospite e un client che bara), `test-laboratorio` (SNZ-283: il lavoro a mano al Laboratorio, un client lavora e l'ospite guarda), `test-interfaccia` (SNZ-75: il tema «Forgia» su ogni schermata e, con `-Catture`, le catture in `build/da-guardare/forgia/`, ridipinte senza finestra), `import`, `format`,
`verifica_modelli` (dalla T-063; non usa Godot), `icone` (SNZ-199; non usa Godot).
Ogni script lancia Godot solo con `--headless`, legge il percorso da `SANZEN_GODOT`, termina col codice
d'uscita del test e scrive l'uscita lunga in un file sotto `build/log/`.

## 10. Registro delle decisioni

Tutte del 09/12/2026, **approvate**: fonte, la scelta dell'utente del 09/12/2026 (motore Godot 4 .NET,
rete diretta con UPnP e codice d'invito, prova tecnica sulla rete prima di T-009).

| # | Decisione | Motivo |
|---|---|---|
| A-01 | Motore: **Godot 4, edizione .NET** | Formati testuali leggibili, CLI headless, editor, MIT senza account né costi |
| A-02 | Linguaggio **C#**; regole in una libreria pura `Sanzen.Core` | Il compilatore e `dotnet test` danno agli agenti un riscontro rapido senza motore |
| A-03 | ~~**Ospite autorevole** (listen server), niente migrazione a caldo~~ — **sostituita da A-46** (1.62, 18/12/2026) | È ciò che chiedono D-24 e RF-06; nessun server da gestire |
| A-04 | Movimento del proprio personaggio deciso dal client, con controllo di plausibilità; tutto il resto dall'ospite | Reattività senza predizione; fra amici basta |
| A-05 | Luoghi in un unico `World3D`, a 2000 m l'uno dall'altro; repliche filtrate per luogo | D-40 con il minimo di macchinario |
| A-06 | Si simulano solo i luoghi occupati; i cambi a tempo sono istanti di scadenza in minuti di gioco | Meno carico sull'ospite; D-17 vero per costruzione |
| A-07 | Trasporto MVP: ENet diretto + UPnP con codice d'invito, ripiego rete privata virtuale; Steam dopo, dietro `ITransportFactory` | Costo zero e gioco privato; pubblicare non richiede di rifare la rete |
| A-08 | Copia della partita: JSON compresso, `revision` crescente, hash, scrittura atomica sul client | D-34 e T-012 con un solo formato di salvataggio |
| A-09 | Identità del membro: `memberId` generato al primo avvio, senza autenticazione | RF-04 fra amici, nessun account |
| A-10 | *Dalla 1.4 sostituita da A-28.* Voxel in formato testuale `.voxt`, mesh generata dall'importatore con greedy meshing | Gli agenti scrivono gli asset come testo; nessun motore voxel (D-29) |
| A-11 | *Dalla 1.4 si legge «1 unità di Blockbench = 1 texel = 1/16 m» (A-28).* Scala: 1 voxel = 1/16 m, griglia d'ambiente di 1 m | Coerenza fra pezzi, personaggi e collisioni |
| A-12 | Luoghi e stanze in formato testuale `.livello`, costruiti a runtime (in `GridMap` fino alla A-39) | Livelli leggibili, verificabili da test, nessun editor obbligatorio |
| A-13 | Salvataggio JSON con `schemaVersion` e migrazioni in Core | Leggibile, diffabile, testabile; regge le card che aggiungono dati |
| A-14 | Codice in inglese, documenti e commenti in italiano, con glossario | API e modelli in inglese; dominio e team in italiano |
| A-15 | Prova tecnica sulla rete, di una sessione, prima di T-009 | Conferma i punti [da verificare] della rete prima che le card li diano per acquisiti |

Dalla versione 1.1 (09/12/2026), sulla richiesta dell'utente sull'estendibilità del codice;
**approvate** nella versione 1.2: fonte, la scelta dell'utente del 09/12/2026 («Sì, approvo» per
A-16 … A-24; «Sì, esclusi» per A-25; «Sì, rifiutato» per A-26). Il dettaglio è in §11.

| # | Decisione | Motivo |
|---|---|---|
| A-16 | Contenuti guidati dai dati: definizioni JSON lette in **registri tipizzati** all'avvio, validate tutte insieme; lo schema è il record C# con lettura severa; ID `snake_case` stabili e tipizzati (§11.2) | Una specie, un job, un'abilità in più è un file di dati, non codice; gli errori di dati si vedono all'avvio, non in partita |
| A-17 | Il codice non decide mai sull'ID di un contenuto: le differenze sono campi della definizione o strategie scelte per nome (E-1) | È ciò che rende vero A-16; un `if (id == "goblin")` è il primo passo verso il nucleo da riscrivere |
| A-18 | Composizione: stessi componenti di combattimento per personaggi, nemici e NPC; statistiche come base più modificatori da fonti; ereditarietà al più di un livello (E-2) | Classi, sottoclassi, stadi, mutazioni, equipaggiamento e aure si sommano senza gerarchie |
| A-19 | Strategie scelte per nome dai dati: effetti delle abilità, cervelli dell'IA (decisione in Core), compositori del dungeon, interazioni; bersagli risolti in Godot (§11.3) | Un tipo nuovo è una classe e una registrazione; il resto non cambia |
| A-20 | Eventi di dominio sincroni, su un bus per simulazione; le aree di funzione non si chiamano fra loro (§11.3, §11.4) | Evoluzione, mutazioni, reputazione, gilda reagiscono a ciò che succede senza toccare chi lo fa succedere |
| A-21 | Un solo punto di composizione, `SimulationBuilder`; niente contenitore di dipendenze | Tutte le registrazioni in un file leggibile; nessuna magia da imparare |
| A-22 | Il posto dei luoghi nel `World3D` lo assegna l'ospite al caricamento (§6.4) | Biomi e dungeon in più senza indici fissi |
| A-23 | Salvataggi: ogni cambio di schema alza `schemaVersion`, con migrazione e file campione; un salvataggio più recente del gioco si rifiuta (§11.5) | Le partite degli amici sopravvivono a ogni aggiornamento, e la prova lo dimostra |
| A-24 | Rete: `protocolVersion` e `contentHash` nell'ingresso; nessuna compatibilità fra versioni diverse (§11.5) | Tutti giocano la stessa build e gli stessi dati; il Game designer che ritocca i dati non crea partite incoerenti |
| A-25 | **Niente mod** né contenuti caricati da cartelle o librerie esterne: i dati stanno nel gioco, viaggiano col codice e non hanno versione (§11.7) | Tiene semplici caricamento, versioni e rete; una pubblicazione futura che li volesse è una decisione a sé |
| A-26 | Chi entra con dati di gioco diversi da quelli dell'ospite (`contentHash`) è **rifiutato** con «Dati di gioco diversi» (§6.5, §11.5) | Niente partite incoerenti fra macchine con parametri o definizioni diversi |

Dalla versione 1.3 (12/12/2026), **approvata**: fonte, le decisioni della persona del 12/12/2026 sulla
proposta `docs/proposte/RELAY.md` (§10: «Sì, approvo»; «Il devops, con permesso»; «No, aspetto il
relay»; punch-through non ora). Aggiorna A-07 (il ripiego con la rete privata virtuale non è più
quello consigliato); A-03 resta: il relay inoltra e non simula.

| # | Decisione | Motivo |
|---|---|---|
| A-27 | Fra case diverse le partite passano per un **relay UDP puro** (`sanzen-relay`, C# .NET 10, cartella `relay/`) sul server di BroTeam, in un **contenitore isolato** (o unità systemd con utente proprio, secondo RELAY.md §8), **sempre acceso** coi limiti di RELAY.md §5.1 e un **interruttore**; **chiave del gruppo** per aprire le partite, **segreto di partita** nel **codice d'invito formato 2**; formato 1, diretto in rete locale, UPnP e `ip:porta` restano; `RelayTransport` dietro `ITransportFactory`. Tailscale/ZeroTier escono dal ripiego consigliato; niente punch-through ora. Il rilascio e ogni aggiornamento li fa il **devops**, con un **permesso della persona per ogni rilascio** e dopo il parere del security engineer (RELAY.md §5.5, §6); nessun inoltro manuale della porta nel frattempo. Le informazioni sul server (RELAY.md §8, S1-S12) arrivano dalla persona prima del rilascio | Funziona con ogni NAT e router, senza account né programmi per gli amici e a 0 € in più (se il traffico è incluso, [da verificare] S6); gli amici entrano incollando un codice. Il prezzo, un servizio in più sul server di produzione, è contenuto dall'isolamento e dai limiti |

Dalla versione 1.4 (12/12/2026). Fonte: le decisioni della persona dell'11/12/2026 su
`docs/proposte/BLOCKBENCH.md` (§8: «Sì, tutto Blockbench», «Importatore nostro del .bbmodel», «PNG
separati», «Sì, prima la prova»; §9: giunture flessibili fatte dall'importatore). Il resto, che chiude i
punti lasciati aperti dalla prova, è dell'Architetto. Dettaglio in §7.4.

| # | Decisione | Motivo |
|---|---|---|
| A-28 | Tutti i modelli, ambiente compreso, in **Blockbench** (`.bbmodel`), importati da un plugin nostro: lettura e geometria in `Sanzen.Core/Models`, in Godot solo il passaggio. 1 unità = 1 texel = 1/16 m; **nessuna conversione di assi** (il modello guarda −Z, `_l` a −x, come i nodi Godot); suffissi `_l`/`_r` ovunque. **Sostituisce A-10** (`.voxt`, greedy meshing) e rilegge A-11 | È la tecnica dei riferimenti, la persona ritocca i modelli da sé, e la geometria si prova con `dotnet test` |
| A-29 | *Dalla 1.5 i pezzi `amb_*` hanno le mipmap (A-35).* Texture in **PNG separati**, eccezione binaria di §4 (256 px, 32 KB, tavolozza); le importa Godot e la scena le cita; Lossless, filtro Nearest, **senza mipmap**; i `.import` si versionano | Un ritocco della sola texture si vede subito; le mipmap mescolerebbero facce diverse e a questa camera non servono |
| A-30 | Ossa → **`Skeleton3D`** con una mesh sola (invece dei `Node3D` annidati di P-6); modelli con un gruppo solo → mesh statica; locator → `Marker3D` col nome unico. **Giunture** `giunto_*`: asse = Y locale del cubo, estremità del figlio dalla parte dei suoi cubi, 4 fette, al più 2 ossa; busto e collo rigidi; ogni figlio ha il suo giunto | Una giuntura pesata vuole lo scheletro; bastano regole geometriche, senza casi speciali per cubi ruotati o ossa con più figli |
| A-31 | **Due controlli**: l'importatore rifiuta ciò che non sa mostrare e ignora `source`, `path` e le animazioni (queste fino alla SNZ-88, che le importa); `strumenti/verifica_modelli` ferma ciò che non deve entrare nel repository e, con `--correggi`, riporta il file alla forma canonica. Cambia il dettaglio di P-4 per cui l'importatore rifiutava `source` | Chi ritocca in Blockbench vede subito il risultato, e il diff resta leggibile |

Dalla versione 1.5 (12/12/2026). Fonte di A-32: la persona, dopo aver giocato la prova del ramo `prova-camera`
(commit b7859b3), «approvo la terza persona» (D-53). Da A-33 ad A-36 sono le conseguenze tecniche, decise
dall'Architetto. A-37 è la proposta approvata dal coordinatore; A-38 registra la consegna della T-062.

| # | Decisione | Motivo |
|---|---|---|
| A-32 | Una camera sola, **in terza persona sopra la spalla**, coi valori della prova (§7.3). L'**isometrica si toglie del tutto**: `IsoCamera`, lo sguardo verso il puntatore e quello con la levetta destra. Uno strato di collisione dice che cosa ferma la camera | Due viste vorrebbero due mire, due misure dei livelli e due collaudi; nessuno ha chiesto di tenerla |
| A-33 | **Mira dal centro dello schermo**: in mischia conta l'imbardata, a distanza anche l'altezza. La richiesta di un'abilità porta la **direzione**, l'ospite mette la posizione, trova i bersagli e applica; piccola tolleranza di portata in mischia per chi non è l'ospite (§6.1, §7.6) | La camera è di lato: colpire lungo il suo asse passerebbe accanto a un bersaglio vicino. Col danno deciso dall'ospite nessuno vede un nemico morto solo sul proprio PC |
| A-34 | **Misure minime degli interni** (corridoi 4 m, stanze 8 m, porte 2 × 3 m, soffitto a 4 m), soffitti sempre presenti, bordi chiusi all'aperto, un piano solo (dalle SNZ-108 e SNZ-110 solo all'aperto); le controlla un test sui `.livello` (§7.5). Dalla 1.38 (SNZ-168, *proposta del developer, da rivedere dall'architetto*) ogni stanza del dungeon dichiara la sua **tipologia** nella riga `tipo` (`tipo stanza media`), e lato minimo e massimo, corridoi, soffitto e passaggi sono quelli della tipologia, in `tipologie_stanze.json` (piccola 12-16 m, media 16-24, grande 24-32, arena del boss 32-40; corridoi 6-8; soffitto 6, arena 10): senza tipologia o fuori misura il controllo la rifiuta. Gli altri luoghi restano con le misure di prima | In un corridoio di 2 m la camera finiva a meno di 1 m dalla testa; rifare le stanze dopo costa più che disegnarle larghe |
| A-35 | Luce per luogo aperto o chiuso, nebbia entro 100 m, **limiti di disegno** per i 60 fotogrammi; **mipmap solo per i pezzi `amb_*`** (cambia A-29 per loro) (§7.4, §7.6) | In prospettiva si vede l'orizzonte e il pavimento di taglio: senza nebbia si disegna tutto, senza mipmap il terreno sfarfalla |
| A-36 | **Un solo padrone del puntatore**, `PointerControl`; Esc apre il menu in partita; il gioco si ferma solo in una partita senza porte aperte (§7.3) | Col puntatore catturato ogni schermata che lo toccasse da sé sarebbe un difetto; con altri collegati il tempo è di tutti |
| A-37 | **L'ordine degli scambi di oggetti in rete** è uno, in sei passi (§6.5): il client chiede e tiene fermo il suo inventario; l'ospite decide in ordine d'arrivo; toglie, mette e salva **nello stesso passo, una volta sola**; lo dice con un cambio numerato; riapplica i cambi ai rapporti in ritardo; ciò che non entra più va a terra. Vale per ogni scambio futuro | Un oggetto sta sempre in un posto solo, anche se qualcuno cade a metà: né doppioni né perdite |
| A-38 | **Giunture** come consegnate dalla T-062 (precisa A-30): la «sezione» è un anello della giuntura, 70,7 % a 90° con minimo 70 %; nessuna animazione oltre i 90°; diagonali dei lati est e ovest per l'angolo +Z dell'anello più vicino al centro; una giuntura che si piega verso +X è più alta che spessa. **Dalla T-071 il giunto è a filo coi pezzi**, non più stretto, e li tocca senza sovrapporsi (la persona, 12/12/2026: «non deve esserci dislivello») | Oltre i 90° la giuntura si schiaccia, e con la diagonale sbagliata un triangolo del ginocchio spariva; col giunto più stretto a riposo si vedeva una strozzatura e piegato uno scalino |
| A-39 | I luoghi si costruiscono in **`MultiMesh` a blocchi di 16 × 16 celle**, non in `GridMap`; gli edifici sono `.livello` loro, anche a più quote, con le scale a rampa; i `.livello` entrano in `contentHash`; `Levels` può usare `Data` (SNZ-108, §7.5) | Copie al centimetro, diradamento e ombre per pezzo, con la metà delle chiamate; stesse collisioni per tutto il gruppo; un pezzo si legge dal suo registro e non da una copia |
| A-40 | **Scale come rampe, e due modi di camminare** (SNZ-110, §7.3, §7.5): sul piano il movimento di prima, al bit; su rampe, bordi e per aria quello a terra con la gravità. L'ospite giudica anche la quota, col suo terreno (§6.1); «stesso piano» è una regola sola, `SameFloor` | I gradini veri fanno scattare chi cammina e la camera; il modo a terra di Godot, usato ovunque, cambiava di centimetri muri e spigoli già collaudati |
| A-41 | **La corsa la decide il client e non viaggia** (SNZ-111, §6.1, §7.3): l'ospite ha un tetto solo, quello della corsa, abbassato al passo all'indietro e durante un colpo; gli altri la vedono dalla velocità. Le andature sono un elenco, con la velocità nei parametri | Nessun messaggio nuovo e nessuna versione nuova; un client che mente guadagna al più la velocità di chi corre |
| A-42 | **Chi è accovacciato lo dice nel messaggio del movimento** (SNZ-112, §6.1, §7.3): un valore in più in ogni stato, `protocolVersion` 9. L'altezza è una sola, nei parametri, per l'urto, per i colpi e per l'ospite; la richiesta di rialzarsi resta finché non c'è spazio | Dalla velocità non si capisce; con la posizione arriva insieme e in ordine, anche a chi entra dopo. Chi preme una volta sotto un ostacolo non deve ripremere |
| A-43 | **Scivolata e scatto sono uno slancio solo** (SNZ-119, §6.1, §7.3): una forma (velocità in quote della corsa, durata, attesa) che client e ospite leggono dagli stessi parametri, e il suo tipo in ogni stato, `protocolVersion` 10. Direzione bloccata, niente colpi intanto, un'attesa sola per tutti | L'ospite sa quanta strada può fare ogni tratto, quindi non serve tolleranza in più; la velocità segue quella del personaggio. Con attese separate, scivolata e scatto a turno batterebbero la corsa |
| A-44 | **Il salto lo dice chi salta, e l'ospite ne conosce l'arco** (SNZ-118, §6.1, §7.3, §7.5): «per aria» e il numero del salto in ogni stato, `protocolVersion` 11. Dove non si sale lo dicono scatole invisibili calcolate dal luogo, su uno strato loro | Col numero, un atterraggio perso non unisce due salti in uno, e il secondo a mezz'aria si vede. Alzare muri e ringhiere avrebbe cambiato i modelli, la camera e la mira; uno strato a parte no, e chi disegna un luogo non deve ricordarsene |
| A-45 | **La schivata è una finestra dell'ospite, e un colpo su chi è collegato si decide quando lui lo vede** (SNZ-113, §6.1, §7.3): 0,15 s dall'arrivo del dash, e il colpo aspetta il giro di rete più l'interpolazione, al più 0,3 s. Il dash è uno slancio (A-43) che passa avanti alla scivolata, in proporzione alla corsa, e dopo si va per 0,5 s al passo; `protocolVersion` 12 | Decidere subito, con 150 ms di giro, chiederebbe di scattare un quarto di secondo prima di vedere il colpo; credere all'istante detto dal client permetterebbe schivate a cose fatte. Senza il passo dopo il dash, ripeterlo batterebbe la corsa del 5 % |

Dalla versione 1.62 (18/12/2026), **approvata**: fonte, le risposte della persona del 18/12/2026 sulla proposta
`docs/proposte/SERVER_DEDICATO.md` (SNZ-288, commento del coordinatore sulla card): «Linux con IPv4 fisso»; «Sì, si
ferma»; «Una nuova»; «Sempre col relay». Sostituisce A-03.

| # | Decisione | Motivo |
|---|---|---|
| A-46 | **Ospite autorevole: un giocatore che ospita (listen server) oppure il gioco in modalità server**, senza finestra e senza personaggio, su una macchina Linux sempre accesa, che **apre la sua partita sul relay** come partita fissa (chiave del server, `CLAIM`, `RENEW`, codice che non cambia; SERVER_DEDICATO.md §6.4, card SD-11) e **non apre porte** in ingresso. Regole d'autorità uguali (§6.1); niente migrazione a caldo; sul server 4 client, tempo fermo senza giocatori, la copia del server vince, salvataggio a intervalli con copie di riserva, partita nuova (§2, §6.4-§6.6, §8.2) | La persona vuole una partita sempre accesa che non dipenda dal PC di un amico. Lo stesso gioco come ospite tiene un solo codice di regole e le stesse versioni; il relay sempre in mezzo lascia il server chiuso a internet e i codici come oggi; il mondo fermo tiene vere D-17 e D-23 senza codice nuovo |

Dalla versione 1.65 (18/12/2026, card SNZ-339, AG-0), **approvata**: fonte, la decisione della persona del 18/12/2026
sulla proposta `docs/proposte/AGGIORNAMENTI_GIOCO.md` revisione 3 (SNZ-336, commento 2666: «Sì, approvo»; consegna del
token «Di persona o chat cifrata»; verifica in due passi «No»), coi pareri di sicurezza 2652, 2658 e 2664; in REQUISITI è D-94.

| # | Decisione | Motivo |
|---|---|---|
| A-47 | **Aggiornamenti del gioco dalle release del repository GitHub privato, strada T** (§12): un token fine-grained di sola lettura della persona per ogni amico, cifrato con DPAPI sul suo PC; manifesto firmato dalla persona con **ECDSA P-256 / SHA-256, firma DER in base64** (K-1), chiave privata solo sul suo PC (regola 70); mai all'indietro; il rifiuto per versione porta **`serverGameVersion`**, senza alzare `protocolVersion`, e **la forma di `JoinReply` da qui non cambia più** (eccezione a §11.5); regole in `Core/Update`, solo `Common`. Verifica in due passi su GitHub spenta: rischio accettato dalla persona (§12.9) | Gli amici non scrivono nel repository, quindi la catena che la persona firma resta chiusa, a 0 € e senza superfici nuove sulla macchina di BroTeam; la firma rende innocuo ciò che GitHub o un token rubato possono fare; senza la versione del server il client non sa quale release chiedere, e `JoinReply` deve leggersi fra versioni diverse |

## 11. Estendibilità (dalla 1.1)

Scopo: dopo la MVP il backlog aggiunge soprattutto **contenuti** (razze, classi, job, specie, stadi,
mutazioni, biomi, oggetti) e **sistemi che reagiscono** a ciò che succede (evoluzione, NPC, gilda,
stagioni). Il nucleo deve accoglierli con dati e classi nuove, non riscrivendo quelle esistenti. Le
regole di questa sezione sono **vincolanti** come §4 e §9, e la review le usa come metro.

### 11.1 Principi

- **E-1 Il codice non conosce i contenuti.** Nessun ramo del codice, in Core o in Godot, dipende
  dall'ID di un contenuto (`if (species == "goblin")`, `switch` sulle classi, un elenco di razze
  scritto in un menu). Un comportamento diverso è un **campo della definizione** o una **strategia
  scelta per nome** (§11.3). Le liste a schermo (razze alla creazione, ricette, cataloghi) si
  costruiscono dai registri. Unica eccezione: i test.
- **E-2 Composizione, non gerarchie.** Personaggi, nemici e (dopo la MVP) NPC hanno gli **stessi
  componenti** di combattimento in Core: `Stats` (base più modificatori), `Health`, `AbilitySlots`
  (abilità e ricariche), `ActiveEffects` (modificatori a tempo). Gli effetti e il danno lavorano su
  questi componenti, non sul tipo di entità. Le statistiche finali sono
  `(base + Σ Add) × (1 + Σ Multiply)` sui modificatori di tutte le fonti: razza, classe, sottoclasse,
  stadio, mutazioni, equipaggiamento, effetti attivi. Ereditarietà: **al più un livello** fra tipi
  nostri (una base astratta e le concrete); i nodi Godot ereditano solo da tipi di Godot e compongono
  il comportamento con nodi figli (`Hurtbox`, `AbilityCaster`, `VisualMount`). Interfacce piccole:
  uno o due metodi, con un nome che dice il ruolo (`IItemContainer`, `IEnemyBrain`).
- **E-3 Un numero in un posto solo.** Numero globale (durata del giorno, timer di reset, porta) in
  `parametri.json`; numero di un contenuto (vita del Goblin, ricarica di un'abilità, prezzo di un
  oggetto) nella sua definizione. Mai in entrambi.
- **E-4 Le aree di funzione non si chiamano fra loro** (§11.4): reagiscono agli **eventi di dominio**.
- **E-5 Una registrazione in un posto solo**: ogni strategia, sistema e sottoscrizione si registra in
  `Sim/SimulationBuilder` (Core) o in `Boot/GameComposition` (Godot). Niente registrazioni sparse,
  niente riflessione che scopre le classi da sé, niente stato statico.
- **E-6 Il salvataggio e la rete hanno una versione**, e ogni cambio la alza (§11.5).

### 11.2 Contenuti guidati dai dati

**Forma dei file** (`gioco/dati/*.json`, tabella di §8.1): un oggetto con un solo campo `entries`,
un array di definizioni; ogni definizione ha `id` come primo campo. Chiavi `camelCase`.

```json
{ "entries": [
  { "id": "goblin", "stages": [
    { "id": "base", "visual": "goblin", "brain": "chaser",
      "baseStats": { "maxHealth": 30, "damage": 6, "moveSpeed": 4.2 },
      "senses": { "sightDistance": 14, "sightDegrees": 140, "hearing": 1.0, "giveUpDistance": 26, "alertRadius": 10, "grudgeSeconds": 8 },
      "abilities": ["goblin_slash"],
      "loot": [ { "itemId": "coin", "count": [1, 4], "chance": 1.0 }, { "itemId": "healing_potion", "count": [1], "chance": 0.25 } ] },
    { "id": "veteran", "evolveAt": 100, "visual": "goblin_veteran", "brain": "chaser", … } ] } ] }
```

(È la forma consegnata con SNZ-21; i valori li fissa il Game designer, PA-09. Le monete sono un oggetto, `coin`; i punti evolutivi,
`evolutionPoints`, li aggiunge T-045.)

- **ID**: `^[a-z][a-z0-9_]{1,39}$`, unici dentro il proprio tipo. Un ID entrato in `develop` **non si
  rinomina e non si riusa**: rinominarlo o toglierlo è una migrazione del salvataggio (§11.5).
- **ID tipizzati** in C#: `readonly record struct SpeciesId(string Value)`, uno per tipo (`ItemId`,
  `RaceId`, `ClassId`, `JobId`, `StructureId`, `RecipeId`, `AbilityId`, `BiomeId`, `MerchantId`,
  `StageId`…), con il convertitore JSON comune: il compilatore impedisce di passare un oggetto dove
  serve una specie.
- **Lo schema è il record C#** (`SpeciesDef`, `StageDef`… in `Data/Definitions`), letto con
  `System.Text.Json` e opzioni comuni severe: campo sconosciuto = errore, campo obbligatorio mancante
  = errore, i facoltativi hanno il default scritto nel record [da verificare nella card di fondazione,
  T-061 da creare, con l'SDK fissato: `UnmappedMemberHandling.Disallow`, parametri obbligatori del costruttore].
- **Caricamento**: Core non legge file (in un gioco esportato `res://` è dentro il pacchetto): Godot
  passa i testi con `IContentSource` (in `Boot/`, con `FileAccess`), i test con una sorgente su disco.
  `ContentLoader.Load(source)` restituisce `Result<ContentDb>`. `ContentDb` raccoglie un
  `Registry<TId, TDef>` per tipo: `Get(id)`, `TryGet(id)`, `All` nell'ordine del file. I registri non
  cambiano dopo l'avvio e si passano esplicitamente a chi li usa.
- **Validazione all'avvio, tutta insieme**: forma; riferimenti (ogni ID citato esiste nel suo
  registro: ricetta → oggetti e struttura, classe → abilità, bioma → specie e stanze); regole del
  tipo (soglie degli stadi crescenti, probabilità fra 0 e 1). Gli errori si raccolgono tutti, ognuno
  con file, ID, campo e motivo, e il gioco li mostra all'avvio come i parametri (T-002). Un test di
  livello 1 carica i dati veri del repository e non deve trovarne nessuno.
- **Testi**: le chiavi dei contenuti **si ricavano**, non si scrivono nella definizione:
  `<tipo>.<id>.name` e, dove c'è, `<tipo>.<id>.desc` (`species.goblin.name`,
  `species.goblin.stage.veteran.name`, `ability.war_cry.desc`). Un test verifica che ogni definizione
  abbia le sue chiavi in italiano e in inglese.
- **Aspetto**: il campo `visual` nomina una scena `res://scenes/visual/<visual>.tscn` (e `vfx`,
  facoltativo, una scena di `res://scenes/vfx/`); Core tratta l'ID come testo. Un test di livello 2
  verifica che ogni `visual` citato esista.

### 11.3 Punti di estensione

| Punto | Dove | Nella MVP | Come si aggiunge un tipo nuovo |
|---|---|---|---|
| **Registri dei contenuti** | `Core/Data` | tutti i file di §8.1 | Una definizione nel file JSON: nessun codice |
| **Effetti delle abilità** | `Core/Rules/Combat/Effects` | `damage`, `heal`, `modifier` (a tempo), `knockback` (SNZ-299: `metres` in `seconds`, lontano dal centro del colpo; `lastPulse`), `taunt` e `guard_ally` (SNZ-300: `radius`, `seconds`, `keepMetres` attorno all'atterraggio del balzo), `burn` e `freeze` (SNZ-301: le frecce speciali), `dash` (li conferma il Game designer con T-019/T-020) | Un record `XxxEffectDef : EffectDef` con discriminatore `type` (polimorfismo di `System.Text.Json`), un `IEffectHandler` e la registrazione; un test di livello 1 |
| **Bersagli delle abilità** | `gioco/src/Gameplay/Targeting` | `self`, `melee_arc`, `circle`, `projectile`, `ally` (SNZ-300) | Una forma in più è codice Godot e un valore dell'enum: la fisica trova i bersagli, Core applica gli effetti (`AbilityService.Use(caster, abilityId, targets)`). Dalla 1.5 ogni forma riceve la **direzione della mira** (imbardata e inclinazione), non lo sguardo del corpo (§7.6) |
| **Cervelli dell'IA** | `Core/Rules/Ai` (decisione) e `gioco/src/Gameplay/Enemies` (percezione ed esecuzione) | `chaser` (pattuglia, inseguimento, rinuncia, ritorno: T-021) | Un `IEnemyBrain.Decide(perception, self) → AiIntent` e la registrazione; lo stadio lo sceglie con `brain`; un test di livello 1 sulla decisione |
| **Eventi di dominio** | `Core/Events` | `PlayerKilled`, `EnemyKilled` (con specie, stadio e rango, SNZ-365), `ItemCrafted`, `ItemsSold`, `DayStarted`, `DungeonEntered`, `DungeonReset`; per le quest (SNZ-365, `Sim/DungeonDeeds`) `EnemyKilledOnFloor`, `BossDefeated`, `FloorReached`, col piano e con chi c'era (si aggiungono con le card che li producono) | Un record `IDomainEvent`; chi reagisce si sottoscrive in `SimulationBuilder` |
| **Sistemi della simulazione** | `Core/Sim` | tempo, ricariche ed effetti a tempo, IA, timer del dungeon | Un `ISimSystem.Tick(SimTick)` nell'elenco ordinato di `SimulationBuilder`; ciò che è giornaliero si sottoscrive a `DayStarted` |
| **Composizione del dungeon** | `Core/Rules/Dungeon` | `room_graph` (T-039) | Un `IDungeonComposer.Compose(seed, biome, groups)`; il bioma lo sceglie con `composer`. Le stanze stanno in `gioco/livelli/stanze/<gruppo>/`, e ogni tema del bioma nomina il suo gruppo (SNZ-186) |
| **Condizioni ed effetti dei dialoghi** (SNZ-308) | `Core/Data/Definitions/Dialogue`, `Core/Rules/Dialogue` e `gioco/src/UI/DialogueEffects` | condizioni `time_of_day`, `job`, `class`, `race`; effetto `open_shop` | Una condizione: un record `XxxConditionDef : DialogueConditionDef` con discriminatore `type`, il suo fatto in `DialogueFacts`, un `IDialogueCondition` registrato in `DialogueConditions.Standard`, un test di livello 1. Un effetto: un record `XxxEffectDef : DialogueEffectDef` e il suo gestore in `GameComposition.Dialogues` (ciò che cambia la partita lo fa chi decide) |
| **Interazioni** | `gioco/src/Gameplay/Interactions` | letto, baule, lotto, mercante, portale, nodo, distruttibile | Un `IInteraction` per tipo di marcatore di `.livello`, registrato in `GameComposition`; la regola che applica sta in Core |
| **Contenitori di oggetti** | `Core/Rules/Inventory` | inventario del personaggio, baule condiviso | Chi tiene oggetti implementa `IItemContainer`; lavorazione, compravendita e morte lavorano su `IItemContainer`, non sul personaggio |
| **Trasporto** | `gioco/src/Net/Transport` | `EnetUpnpTransport` | Come in §6.2 |

**Bus degli eventi**: uno per simulazione (solo sull'ospite), non statico; `Publish` è sincrono, i
gestori si chiamano nell'ordine di sottoscrizione; un evento pubblicato durante un gestore si mette in
coda e si consegna dopo quello in corso (niente rientri, ordine deterministico). Gli eventi non si
salvano: ciò che serve dopo (la storia del dungeon, la memoria della specie) un gestore lo scrive in
`GameState`. Ciò che i client devono vedere lo manda `gioco/src/Net`, sottoscritto al bus.

### 11.4 Confini dei moduli in `Sanzen.Core`

```
Sanzen.Core/
├─ Common/       Result, Rng, IGameClock, base degli ID tipizzati, opzioni JSON comuni
├─ Data/         Definitions/ (record *Def), Registries/ (Registry, ContentDb), Loading/
│                (ContentLoader, IContentSource, contentHash), Validation/, Parameters/
├─ Events/       IDomainEvent, EventBus, i record degli eventi
├─ Rules/
│  ├─ Stats/ · Inventory/ · Time/                       aree di base
│  └─ Combat/ (abilità, effetti, danno) · Ai/ · Characters/ · Crafting/ · Economy/ ·
│     Building/ · World/ (regioni, nodi, distruttibili) · Dungeon/ · Death/ · Evolution/ · Toasts/ · Dialogue/ ·
│     Guild/ (la bacheca della gilda, SNZ-366)
│                                                       aree di funzione
├─ Sim/          GameState (uno stato per area), ISimSystem, SimulationBuilder
├─ Save/         modello, serializzazione, Migrations/
├─ Net/Protocol/ messaggi, protocolVersion
├─ Update/       versioni del gioco, manifesto, firma, percorsi e tetti degli aggiornamenti (§12)
└─ Levels/ · Models/
```

| Modulo | Può usare |
|---|---|
| `Common` | niente |
| `Data`, `Events` | `Common`; `Events` anche gli ID di `Data` |
| Aree di base di `Rules` | `Common`, `Data`, `Events`, altre aree di base |
| Aree di funzione di `Rules` | le precedenti e i tipi di stato di `Sim`; **non** altre aree di funzione (E-4). Un'eccezione è una decisione a registro |
| `Sim` | tutto `Rules` (è il punto di composizione) e, da SNZ-170, `Levels`: la nascita di un piano del dungeon (`DungeonFloorBirth`, §7.5; proposta del developer, da rivedere dall'architetto) |
| `Save` | `Common`, `Data`, `Sim` |
| `Net/Protocol` | `Common`, gli ID di `Data` |
| `Levels` (A-39) | `Common`, `Data`: i pezzi di `pezzi.json` e la forma degli errori |
| `Models` (dalla 1.4, già `Voxel`) | `Common` |
| `Update` (dalla 1.65, A-47) | `Common` |

Un test di livello 1 (nella card di fondazione, T-061 da creare) legge i sorgenti di `Sanzen.Core` e fallisce se un file viola la
tabella (un `using Sanzen.Core.Rules.Economy` in `Rules/Combat`, per esempio): basta il testo, nessun
pacchetto in più. Lato Godot valgono §7.2 e §9.2.

### 11.5 Versioni: salvataggi, impostazioni, rete, dati

- **Salvataggio** (A-13, A-23): `schemaVersion` intero, il corrente è una costante in `Core/Save`.
  Alla lettura: JSON in `JsonObject`; versione **più recente** del gioco → rifiuto con «Salvataggio
  di una versione più recente del gioco»; più vecchia → si applicano in ordine le migrazioni
  `IMigration { int From; void Apply(JsonObject root); }`, una per passo, fino alla corrente; poi la
  lettura tipizzata; poi la **verifica degli ID** contro i registri (un ID sconosciuto → «Salvataggio
  non leggibile», e il registro dell'errore nomina l'ID; l'aspetto no, §8.2). **Ogni cambio dello schema**, anche un campo
  aggiunto, alza la versione e porta la sua migrazione (anche solo il valore di default) e il file
  campione della versione precedente in `core/Sanzen.Core.Tests/Save/Campioni/campaign.v<N>.json`; un
  test porta ogni campione alla versione corrente. Migrazioni e campioni non si cancellano. Un ID di
  contenuto tolto o rinominato si gestisce in una migrazione. L'ospite migra prima di copiare la
  partita ai client (§6.5).
- **Impostazioni locali** (`settings.json`): stessa regola, con la sua `schemaVersion`.
- **Messaggi di rete**: record in `Net/Protocol`, ognuno con un numero di tipo stabile;
  `protocolVersion` (costante intera) si alza a ogni cambio di un messaggio. Nessuna compatibilità fra
  versioni: l'ingresso rifiuta (§6.5). Gli ID di contenuto viaggiano come testo.
- **Dati di gioco**: i file di `gioco/dati/` viaggiano col codice e **non hanno versione**.
  `contentHash` è lo SHA-256 di `parametri.json` e dei file di definizioni, in ordine di nome e con
  gli a capo normalizzati a LF (i testi esclusi: la lingua non cambia la partita); lo calcola
  `ContentLoader` all'avvio e l'ingresso lo confronta e rifiuta chi è diverso (§6.5, A-26). Dalla SNZ-108 quello
  dell'ingresso comprende anche i `.livello` (`LevelLibrary.ContentHash`): le collisioni devono essere le stesse.

### 11.6 Liste di controllo

Ogni lista dice **tutti** i file da toccare. Se un'aggiunta richiede di modificare un file che la
lista non nomina (fuori dalla registrazione in `SimulationBuilder`/`GameComposition`), il nucleo non
regge: chi sviluppa si ferma e lo scrive nella nota della card per l'Architetto.

**Una specie nuova (o uno stadio nuovo)**
1. `gioco/dati/specie.json`: la definizione, con stadi (`evolveAt`, `visual`, `brain`, `baseStats`,
   `senses`, `body` se non è un umanoide, `abilities`, `loot`, e se serve `rank` e `statusResist`, SNZ-298) ed `evolutionPoints`.
2. `gioco/dati/abilita.json`: le abilità nuove, se servono, con tipi di effetto esistenti, e per l'attacco `windupSeconds` (l'istante
   del colpo della clip) e, se si sposta, `lunge`.
3. `gioco/dati/biomi.json`: la specie nell'elenco di uno o più biomi, col suo peso.
4. `gioco/asset/modelli/`: il modello `.bbmodel` e i suoi PNG (§7.4); `gioco/scenes/visual/<visual>.tscn`; `asset/ELENCO.md`.
5. `gioco/testi/testi.csv`: `species.<id>.name` e `species.<id>.stage.<stadio>.name`, IT ed EN.
6. Codice: nessuno. Un comportamento nuovo è un cervello nuovo (§11.3), con la sua prova.

**Un job nuovo**
1. `gioco/dati/job.json`: id e struttura del job.
2. `gioco/dati/strutture.json`: la struttura (costo, `job` richiesto, `visual`).
3. `gioco/dati/ricette.json`: le ricette (`structureId`, ingredienti, prodotto, `job`).
4. `gioco/dati/oggetti.json`: i prodotti e i materiali nuovi, col loro `model`; `mercanti.json`: la versione di base dei
   prodotti in vendita in città (D-36). Poi `strumenti/icone` e `strumenti/import`: le icone (§7.4, SNZ-199).
5. Aspetto (`.bbmodel` e PNG, `scenes/visual/`, `ELENCO.md`) e testi (`job.`, `structure.`, `item.`).
6. Codice: nessuno. Lotti, costruzione, lavorazione e la sua schermata leggono i registri.

**Un'abilità nuova**
1. `gioco/dati/abilita.json`: `targeting` (forma, portata), `cooldownSeconds`, `effects`, `vfx`
   facoltativo.
2. `classi.json` (o la sottoclasse, o lo stadio di `specie.json`): l'abilità nell'elenco, col livello
   di sblocco.
3. Testi `ability.<id>.name` e `ability.<id>.desc`, IT ed EN.
4. Codice: nessuno, se forma ed effetti esistono già. Un effetto nuovo: record, gestore,
   registrazione e test di livello 1 (§11.3). Una forma nuova: codice Godot e test di livello 2.

**Un vestito, una capigliatura o un colore nuovo** (SNZ-121)
1. `gioco/asset/modelli/abito_<parte>_<nome>.bbmodel` e il suo PNG, con la guida di §7.4; la riga in `ELENCO.md`.
2. `gioco/dati/vestiti.json` (o `tinte.json`, coi toni in `tavolozza.json`).
3. Testi `wearable.<id>.name` o `dye.<id>.name`, IT ed EN.
4. Codice: nessuno. Una parte nuova (un cappello, dei guanti) è invece un campo nuovo dell'aspetto: salvataggio e protocollo.

**Un'espressione, un colore o una forma degli occhi nuova** (SNZ-147)
1. Un'espressione di pose che ci sono già: una riga di `gioco/dati/espressioni.json`. Nessun codice; coi comandi di prova **F2** la mostra.
2. Un colore: una riga di `tinte.json` con `use` `eyes`, e il testo `dye.<id>.name`.
3. Una posa o una forma nuova: `prova/genera_facce.py` in tutti i moduli; una forma vuole anche la riga in `occhi.json` e il testo `eyes.<id>.name`.

**Un pezzo d'ambiente, un luogo o un edificio nuovo**
1. Il pezzo: modello `amb_<id>.bbmodel` (§7.4), la voce in `gioco/dati/pezzi.json`, la riga in `ELENCO.md`. Se si muove, la sua scena in
   `scenes/visual/`, e se lo shader è nuovo `World/ScenePreparation`.
2. Il luogo: `gioco/livelli/<cartella>/<nome>.livello`; l'edificio in `gioco/livelli/edifici/`. Un ambiente nuovo è una
   scena in `gioco/scenes/world/ambienti/`.
3. Codice: nessuno. `strumenti/test-core` controlla il file.

**Una classe nuova** (SNZ-5)
1. `gioco/dati/classi.json`: `tags`, `basicAttack`, modificatori, `visual` e, se l'attacco è fatto per l'arma che tiene, `showsWeapon`; se para con
   lo scudo, `guard` (SNZ-190, §7.4 «Lo scudo»). Le abilità dei due posti in `abilities` (SNZ-297), con le loro voci in `abilita.json`: i comandi
   `ability_1` e `ability_2` le chiedono a chi decide come l'attacco base (`AbilityService`, la richiesta all'ospite di sempre).
2. I pezzi (`mod_*`) e la scena `gioco/scenes/visual/<visual>.tscn`, copiata da `warrior.tscn`: `Modules`, l'arma nel suo `BoneAttachment3D` in mano, un
   `Marker3D` col suo nome dove sta riposta e `DrawGesture` (§7.4, «Le armi riposte»). Se un pezzo sporge dove cadono i capelli, la sua forma in
   `HairSupports`, e in `HairSupports/Stowed` quella di un'arma riposta (§7.4, «I capelli e i pezzi della classe»).
3. Testi `class.<id>.name` e `class.<id>.desc`, IT ed EN. Codice: nessuno.

**Un proiettile nuovo** (SNZ-20: un kunai, uno shuriken, un'altra freccia)
1. `gioco/dati/proiettili.json`: la voce, con i numeri di §7.6 «I proiettili».
2. L'aspetto: `gioco/scenes/visual/<visual>.tscn` (l'origine in coda, la punta verso −Z; con un modello, `.bbmodel` e `ELENCO.md`).
3. L'abilità che lo tira, in `abilita.json` (`targeting.projectile`), e la classe che la usa (§«Un'abilità nuova»). Codice: nessuno.

Allo stesso modo una **razza** nuova è una voce di `razze.json` (modificatori, abilità), aspetto e testi; un **bioma** nuovo è una voce
di `biomi.json`, un `.livello` di regione, un gruppo di stanze e il portale che lo raggiunge.

### 11.7 Che cosa NON si astrae ora

- **Niente mod** né contenuti caricati da cartelle esterne o librerie esterne: i dati stanno nel
  gioco e viaggiano col codice (per questo non hanno versione). È una decisione dell'utente (A-25):
  riaprirla è una decisione a registro.
- **Niente file JSON Schema** né generatori: lo schema è il record C# (nessun pacchetto in più).
- **Niente formule né linguaggi di scripting nei dati**: gli effetti hanno parametri tipizzati; una
  regola nuova è codice C# con la sua prova.
- **Niente motore ECS** né contenitore di dipendenze: componenti come oggetti semplici, composizione a
  mano in `SimulationBuilder`.
- **Statistiche e tipi di danno sono un elenco chiuso** (enum `StatId`, `DamageType`): ognuno porta
  regole nel codice, quindi aggiungerne uno è una card. Il danno è una funzione sola sulle
  statistiche (le resistenze sono statistiche), non una catena di passi configurabile.
- **Il bus degli eventi** non è asincrono, non ha priorità, non si salva e non si ripete.
- **Nessuna compatibilità di rete** fra versioni, nessuna migrazione all'indietro dei salvataggi.
- **Niente ricarica a caldo dei dati**: si riavvia, come chiede T-002.
- **Niente indici numerici** al posto degli ID di testo, in rete o nel salvataggio, finché una misura
  non lo chiede.
- **Le interfacce nascono con il secondo uso**, salvo quelle di §11.3: niente `IQualcosa` con
  un'implementazione sola e nessun piano per la seconda.

### 11.8 Banco di prova: dove si attaccano le estensioni del backlog

| Estensione | Dove si attacca | Codice nuovo |
|---|---|---|
| **T-048 Mutazioni** | `mutazioni.json` (modificatori, `visible`, pesi secondo contatori della storia); un gestore di `PlayerKilled` (con i `tags` della classe della vittima) scrive la storia del dungeon in `GameState`; un `MutationSelector` in `Rules/Evolution` sceglie al `DungeonReset`; le mutazioni sono una fonte di modificatori (E-2); `speciesMemory[].mutations` nel salvataggio, con migrazione | Il selettore e il gestore; nessuna modifica a combattimento o IA |
| **T-049 Goblin Capo** | Un terzo stadio in `specie.json` (`evolveAt`, `visual`); l'aura è un'abilità passiva con effetto `aura` (modificatore agli alleati nel raggio) | Un gestore d'effetto, `aura` |
| **T-051 NPC assunto** (e T-056, T-057) | L'NPC ha i componenti di E-2 e un `JobId`; un gestore di `DayStarted` chiama la stessa lavorazione dei giocatori su `IItemContainer` (il baule); l'assunzione è un'interazione col mercante | Il gestore giornaliero e l'interazione; la lavorazione non cambia se T-027/T-028 rispettano §11.3 |
| **T-052 Sottoclassi** | `classi.json` con `subclasses` (modificatori, abilità, livello di scelta); `characters[].subclass` nel salvataggio, con migrazione | La scelta (regola e schermata); il calcolo delle statistiche non cambia |
| **T-058 Stagioni** | Un sistema di calendario che pubblica `SeasonChanged`; `availableSeasons` facoltativo sui nodi di risorse in `biomi.json`; ambiente per stagione nella definizione del bioma | Il sistema e la lettura in Godot dell'ambiente |
| **Un bioma nuovo** | §11.6; i luoghi hanno un posto assegnato (A-22) e i salvataggi hanno già `regions[]` e `dungeons[]` | Nessuno |

## 12. Aggiornamenti del gioco (dalla 1.65, A-47)

Fonte: la proposta `docs/proposte/AGGIORNAMENTI_GIOCO.md`, revisione 3 (SNZ-336, 927138dc), che resta
come allegato col confronto delle strade, la tabella dei fallimenti (§2.3), le istruzioni della prima
volta (§6) e le verifiche su GitHub (§3.7); le decisioni della persona del 18/12/2026 (commenti 2654,
2660, 2666 su SNZ-336); i pareri di sicurezza 2652, 2658 e 2664. Le condizioni si citano con la loro
sigla (K, M, W, P, G, Z): il testo intero è nei pareri e in §7 della proposta. Questa sezione **decide**;
dove la proposta e questa sezione dicono cose diverse vale questa.

### 12.1 La decisione in breve

- Il gioco Windows nuovo arriva agli amici **dalle release del repository GitHub privato di oggi**
  (account personale, nessuna organizzazione), **strada T**: la persona crea **un token fine-grained per
  ogni amico** (solo il repository del gioco, «Contents: read-only» più il «Metadata: read-only» che
  GitHub aggiunge, nessun permesso d'account, scadenza un anno, nome «Sanzen – ‹amico›»), glielo consegna
  **di persona o in una chat cifrata da un capo all'altro**, mai per email né in un gruppo (G-9, 2666).
  Gli amici **non sono collaboratori**: non scrivono nel repository.
- **Nessun token comune** nel gioco, nel repository o nel pacchetto. **Nessun aggiornamento di nascosto**:
  il gioco chiede sempre. **Nessun aggiornamento del server dal gioco** (lo fa la persona, SNZ-335).
- L'integrità la dà **la firma della persona** sul manifesto (§12.3), non GitHub: chi entra in GitHub o
  in un token può al più non dare l'aggiornamento o darne uno che il gioco rifiuta.
- **Mai all'indietro**, **una** versione vecchia per PC in `precedente/`, **nessuna revoca** della chiave
  (decisioni 2654). La prima versione che sa aggiornarsi passa a mano un'ultima volta (proposta §6).
- Valgono **K-1…K-6, M-1…M-5, W-1…W-6, P-1, P-2, G-1…G-4, G-6…G-12, Z-1**. **G-5** (organizzazione) e
  **S-1…S-7** (strada A) **cadono**; **G-13** (verifica in due passi) **non è adottata** (§12.9).
- La regola di progetto **70** (P-2): nessun agente crea, legge, copia, sposta o usa la chiave privata, la
  sua password o la sua copia cifrata; nessun agente lancia `strumenti/chiave-rilascio` né
  `strumenti/firma-rilascio`, né legge o elenca la cartella della chiave. Nessun agente vede, scrive o
  prova un token vero (regola 21): le prove usano un finto GitHub; il collaudo col token vero è della
  persona.

### 12.2 Il rifiuto per versione porta `serverGameVersion` (AG-3)

- **`JoinReply`** (tipo 2, `Net/Protocol`) diventa `JoinReply(string? Rejection, string? ServerGameVersion)`,
  in JSON `{"rejection": …, "serverGameVersion": …}`. `ServerGameVersion` vale `GameVersion.Current`
  dell'ospite (giocatore o server, A-46) **solo** quando `Rejection` è `join.version_mismatch`; negli altri
  casi, compreso l'ingresso accolto, è `null`. Lo scrivono l'ospite e il server da `JoinPolicy`, nello
  stesso punto in cui oggi scelgono il codice.
- **Eccezione a §11.5, a registro (A-47)**: questo cambio **non alza `protocolVersion`**. `JoinReply` si
  legge prima del confronto delle versioni, quindi la sua forma deve valere fra versioni diverse; **da qui
  in avanti la forma di `JoinReply` non cambia più** (nessun campo aggiunto, tolto o rinominato; un nuovo
  motivo di rifiuto è solo un codice nuovo in `Rejection`). Un client 0.1.0, che non conosce il campo, non
  legge la risposta (`JsonDefaults.Strict` rifiuta i campi sconosciuti) e ricade su «Versione diversa»
  (`JoinReply.FromBytes`): lo stesso esito di oggi. Un client nuovo davanti a un ospite vecchio riceve il
  campo mancante, cioè `null`.
- **La forma di una versione** (M-2, G-7), una sola regola in `Core/Update/GameVersionNumber`: tre parti
  separate da «.», ognuna un intero da 0 a 9999 senza zeri in testa (`0` sì, `07` no), niente altro (né
  `v`, né spazi, né suffissi); lunghezza al più 14 caratteri. Il confronto è parte per parte, come numeri
  (`0.10.0` viene dopo `0.9.0`). `GameVersion.Current` rispetta la stessa forma (un test lo prova).
- **Che cosa fa il client** al rifiuto `join.version_mismatch`:
  - `serverGameVersion` assente, non nella forma, o uguale alla propria → «Versione diversa», come oggi;
  - **più vecchia** della propria → «Il server ha una versione più vecchia: avvisa chi lo gestisce»;
  - **più nuova** → il percorso di §12.5. Nessuna chiamata a GitHub in nessun altro momento (mai
    all'avvio).
- **Limite, scritto**: il rifiuto del **relay** per versione (`RelayRefusalCode.VersionMismatch`, «Relay da
  aggiornare») arriva prima dell'ospite e non porta nessuna versione del gioco. Una versione del gioco che
  alza `RelayWire.ProtocolVersion` **non si può avere con «Aggiorna ora»** da chi ha la versione di prima:
  la card che la alza lo scrive nei suoi criteri, e quella versione la persona la passa a mano (proposta
  §6), a meno che una card a parte non faccia accettare al relay anche la versione precedente.

### 12.3 La firma (K-1 per iscritto, K-2…K-6)

- **Algoritmo** (K-1): **ECDSA sulla curva P-256 (secp256r1) con SHA-256**, con l'`ECDsa` del .NET, nessun
  pacchetto nuovo. Si firmano **i byte esatti** di `aggiornamento.json` così come stanno nella release
  (nessuna normalizzazione degli a capo, nessun BOM aggiunto o tolto).
- **Formato della firma**: **DER** (`DSASignatureFormat.Rfc3279DerSequence`, cioè la `SEQUENCE { r, s }`
  di RFC 3279), **non** l'IEEE P1363 a 64 byte che il .NET usa di default: si passa sempre il formato
  esplicito, sia in `SignData` sia in `VerifyData`. Il file **`aggiornamento.firma`** contiene il DER in
  **base64 standard** (alfabeto `A-Z a-z 0-9 + /`, col `=` di riempimento), **una riga sola**, seguita al
  più da un `\n`; niente altro (al più 256 byte, M-1). Chi legge rifiuta qualsiasi altro carattere.
- **Chiave pubblica**: `gioco/dati/chiave-rilascio.pub`, PEM `-----BEGIN PUBLIC KEY-----` (SubjectPublicKeyInfo,
  `ExportSubjectPublicKeyInfoPem`), letta con `ImportFromPem` e rifiutata se la curva non è P-256. È
  **l'unica** che il gioco usa (K-5): né il manifesto, né il server, né `user://`, né la riga di comando la
  cambiano. Non entra in `contentHash`. La chiave di prova vive solo in `core/Sanzen.Core.Tests/` e
  `strumenti/` la rifiuta nel pacchetto (K-6).
- **Controllo a mano, anche sul server Linux**: `base64 -d aggiornamento.firma > firma.der && openssl dgst
  -sha256 -verify chiave-rilascio.pub -signature firma.der aggiornamento.json` deve stampare `Verified OK`.
  AG-1 ha un test che verifica una firma DER fatta con la chiave di prova e rifiuta la stessa firma in P1363.
- **Chiave privata** (K-2, K-3, regola 70): la crea la persona con `strumenti/chiave-rilascio`, PKCS#8
  cifrato (`ExportEncryptedPkcs8PrivateKeyPem` con `PbeEncryptionAlgorithm.Aes256Cbc`, `SHA256`, **almeno
  600 000 iterazioni**), in una cartella dell'utente fuori da ogni repository e worktree; copia cifrata
  su una chiavetta, password a memoria o nel gestore della persona. La password si chiede senza eco, mai
  da argomento, variabile d'ambiente o file, mai nei registri. `.gitignore` porta `chiave-rilascio*` e
  `!chiave-rilascio.pub` (AG-2).
- **`strumenti/firma-rilascio`** (K-4) prima di chiedere la password mostra versione, commit, numero dei file
  e peso totale, e rifiuta un albero sporco o un commit che non sta su `develop`.

### 12.4 Il manifesto e l'ordine dei controlli (AG-1, M-1…M-5)

- **`aggiornamento.json`**, JSON UTF-8 senza BOM, chiavi camelCase (forma letta con `JsonDefaults.Strict`):
  `{ "formato": 1, "gameVersion": "0.2.0", "protocolVersion": 18, "contentHash": "…", "zip": { "nome":
  "Sanzen-windows-0.2.0.zip", "byte": 123, "sha256": "…" }, "file": [ { "percorso": "Sanzen.exe", "byte":
  123, "sha256": "…" }, … ] }`. Le impronte in esadecimale minuscolo di 64 caratteri. `formato` diverso da
  1 → rifiuto.
- **L'ordine è fisso** (M-1), una funzione sola in `Core/Update/ManifestVerifier`: (1) tetti — manifesto al
  più 1 MB, firma come in §12.3; (2) **la firma sui byte grezzi**; (3) solo ora il JSON; (4) le versioni —
  `gameVersion` nella forma di §12.2, **strettamente più alta** della propria e **uguale** a
  `serverGameVersion` (M-2); (5) i percorsi (M-3); (6) i tetti (M-4); solo dopo si scarica lo zip.
- **Percorsi** (M-3, `Core/Update/UpdatePaths`): relativi, separati da «/»; vietati «..», «\\», «:», una
  lettera di unità, un nome riservato di Windows in qualsiasi parte (`CON`, `PRN`, `AUX`, `NUL`,
  `COM1`…`COM9`, `LPT1`…`LPT9`, anche con un'estensione), una parte che finisce con un punto o uno spazio,
  due percorsi uguali a meno delle maiuscole, la prima parte `aggiornamento` o `precedente`, e il file
  `*.console.exe` (W-5).
- **Tetti** (M-4), numeri in `parametri.json` nel gruppo `aggiornamenti` (regola 4): `maxManifestBytes`
  1 048 576, `maxFiles` 4096, `maxFileBytes` 1 073 741 824, `maxTotalBytes` 2 147 483 648, e spazio libero
  richiesto almeno 2 volte il totale (`freeSpaceFactor` 2). Lo scaricamento si ferma alla dimensione
  dichiarata. Un file «già uguale» si tiene solo se la sua impronta ricalcolata coincide (M-5).
- **Lo zip** (Z-1): si apre solo dopo che la sua impronta torna col manifesto; si estraggono solo le voci
  con un nome identico a un percorso del manifesto (una voce in più → rifiuto di tutto); ogni voce si
  ferma alla dimensione dichiarata; attributi e percorsi scritti nello zip si ignorano; ogni file estratto
  si ricontrolla con la sua impronta.
- **Dove**: le regole (versioni, manifesto, firma, percorsi, tetti, piano dell'estrazione) in
  `core/Sanzen.Core/Update/`, che usa solo `Common` (riga nuova di §11.4), coi test; la chiave di prova
  solo nei test. Lo scaricamento, il token e la sostituzione dei file in `gioco/src/Update/`.

### 12.5 GitHub: le chiamate (AG-4, G-2…G-4, G-8, G-12)

- **Dati fissi del gioco**, in `parametri.json` nel gruppo `aggiornamenti`, non segreti: `repository`
  (`proprietario/nome`), `publisherAccountId` (l'identificativo **numerico** dell'account della persona,
  G-8), `tokenExpiryWarningDays` 30. Finché valgono i segnaposto (`""` e `0`) il gioco non offre
  aggiornamenti, e il pacchetto di AG-2 fallisce; i valori veri li scrive la persona seguendo le
  istruzioni di AG-2.
- **Solo `https://api.github.com`**, certificato controllato dal sistema, nessuna opzione per spegnerlo
  (nemmeno di debug); User-Agent generico `Sanzen-aggiornamenti`; intestazioni `Accept:
  application/vnd.github+json`, `X-GitHub-Api-Version: 2022-11-28`, `Authorization: Bearer ‹token›`.
  Nessun indirizzo viene dal server, dal manifesto o dalla riga di comando (G-2). Risposte lette con tetti
  (G-4): al più 1 MB di JSON.
- **Le chiamate**, in quest'ordine:
  1. `GET /repos/{repository}/releases/tags/v{serverGameVersion}` (la versione già controllata nella
     forma, G-7). 404 → «Aggiornamento non ancora disponibile: riprova più tardi». La release vale solo se
     `author.id` e l'`uploader.id` di `aggiornamento.json`, `aggiornamento.firma` e dello zip sono
     `publisherAccountId` (G-8); i nomi delle voci della release non decidono niente oltre a trovare quei
     tre file (G-4).
  2. Manifesto e firma, poi lo zip: `GET /repos/{repository}/releases/assets/{id}` con `Accept:
     application/octet-stream` e **`AllowAutoRedirect = false`** (G-3): la risposta 302 dà `Location`, che
     si accetta solo in HTTPS e verso un elenco chiuso di domini dei file di GitHub (in `parametri.json`,
     `assetHosts`; [da verificare] dalla persona quali sono oggi); la richiesta a `Location` parte **senza
     `Authorization`**. Per riprendere con `Range` si richiede a `api.github.com` un indirizzo nuovo.
- **Il token incollato** (G-12): prima di salvarlo, `GET /user/repos?visibility=private&per_page=2` deve
  rispondere **un solo** repository, con `full_name` uguale a `repository` (senza badare alle maiuscole);
  altrimenti il token non si salva e il gioco dice «Questo token apre troppo: chiedine uno nuovo» [da
  verificare dalla persona, §3.7 della proposta: che per un token fine-grained l'elenco dia solo i
  repository scelti]. Un permesso in più del token l'API non lo mostra: lo copre la lista «che cosa devi
  vedere» di G-9 (§12.9).
- **Risposte**: 401 → il token salvato **si cancella** (non si riprova) e «Il tuo accesso a GitHub non vale
  più: chiedine uno nuovo»; 403 e 429 → ci si ferma, si rispetta `Retry-After`, nessun tentativo in
  ciclo; la scadenza del token si legge dall'intestazione `github-authentication-token-expiration` [da
  verificare] e, a 30 giorni dalla fine, il gioco dice di chiederne uno nuovo.
- **Le prove** (AG-4) girano contro un finto GitHub locale (un server HTTP del test), con un rimando finto
  verso un dominio fuori elenco che deve essere rifiutato e una richiesta a `Location` che deve arrivare
  senza `Authorization`. Nessuna prova usa la rete.

### 12.6 Il token sul PC dell'amico (G-1)

- Accettato solo se comincia per `github_pat_`; `ghp_`, `gho_`, `ghu_`, `ghs_`, `ghr_` e ogni altra forma si
  rifiutano spiegando perché. La casella si svuota dopo il salvataggio; un tasto nelle opzioni lo toglie.
- Si salva in `user://aggiornamenti/token.bin`, cifrato con **DPAPI dell'utente corrente** chiamando
  direttamente `CryptProtectData`/`CryptUnprotectData` di `crypt32.dll` (P/Invoke, nessun pacchetto
  NuGet). Se DPAPI fallisce, o fuori da Windows, **non si salva** e si chiede ogni volta; mai in chiaro.
  La cartella `aggiornamenti/` sta fuori dalle copie di riserva e dalla copia della partita (§6.5, §8.2).
- Mai nei registri, nei messaggi d'errore né nelle intestazioni stampate. Limite scritto: un programma che
  gira come l'amico lo legge.

### 12.7 La sostituzione su Windows (AG-4, W-1…W-6)

La sequenza è quella della proposta §2.2, coi fallimenti della tabella §2.3 (compresa la riga W-3 del
cambio interrotto) e i testi in `testi.csv`. In più, qui si fissa:

- lo zip e i file estratti in `aggiornamento/` e `aggiornamento/<versione>/`, dentro la cartella del
  gioco; il **file di stato** è `aggiornamento/stato.json`; la versione vecchia in `precedente/`, una sola;
- la versione nuova si avvia con l'opzione utente `--sanzen-installa ‹PID del gioco vecchio›` (dopo `--`
  di Godot) e ricava la cartella di destinazione **da due livelli sopra il proprio eseguibile**, mai dalla
  riga di comando (W-2); con quell'opzione ricontrolla firma e impronte prima di spostare qualsiasi cosa;
- aspetta il gioco vecchio per PID col suo handle e un tempo massimo, mai per nome; gli spostamenti sono
  rinomine sullo stesso disco; i reparse point si rifiutano; ciò che non è nel manifesto va in
  `precedente/` (W-3, W-4);
- avvio col percorso pieno, argomenti tra virgolette, mai via `cmd` o la shell, senza console;
  `precedente/` non si avvia mai da solo (W-5); nessuna elevazione dei privilegi, nessuna richiesta di
  escludere il gioco dall'antivirus (W-1); il collaudo dice che cosa fa Defender (W-6).

### 12.8 La release, a ogni versione (AG-2, P-1, P-2)

1. La persona aggiorna il server (SNZ-335).
2. `strumenti/build` costruisce lo zip Windows con `aggiornamento.json` e `SHA256SUMS`; il controllo P-1
   fallisce se trova `chiave-rilascio*` (tranne `.pub`), `*.pem`, `*.key`, `*.pfx`, i testi «BEGIN PRIVATE
   KEY», «BEGIN ENCRYPTED PRIVATE KEY», «BEGIN EC PRIVATE KEY» (anche dentro `.pck` e DLL),
   `settings.json`, un `memberId` o la chiave del gruppo, la chiave di prova (K-6) o i segnaposto di §12.5.
3. La persona lancia `strumenti/firma-rilascio` (regola 70), poi crea la release `v‹versione›` e carica tre
   file: lo zip, `aggiornamento.json`, `aggiornamento.firma` (dalla pagina, o col comando `gh release
   create` che lo script stampa già scritto; `gh` lo usa solo lei, regola 55). L'ordine server-prima
   non è un vincolo di sicurezza: una release in anticipo resta invisibile finché il server non ha quella
   versione (M-2).
4. **AG-5** (security engineer) controlla, prima del primo token, ciò che un token legge (tutti i rami,
   i tag, la storia, le release vecchie; G-6, §3.4 della proposta), e lo ripete a campione dopo ogni
   release. Un segreto trovato si cambia alla fonte.

### 12.9 Rischi accettati dalla persona

- **Verifica in due passi spenta sull'account GitHub della persona** (G-13 proposta dal security engineer
  nel parere 2664, **non adottata**: «No», decisione della persona del 18/12/2026, commento 2666). Quell'account
  è la radice di repository, release e token degli amici: chi ne prende la password può leggere e cambiare
  il repository, creare o cancellare release e token, e togliere l'accesso agli amici. **Non può far
  installare niente** senza anche la chiave di firma e la sua password (§12.3), che non stanno su GitHub.
  Rischio accettato da lei; si riapre solo se lo chiede lei.
- **Nessuna revoca della chiave**: chiave e password rubate insieme bloccano gli amici su una versione
  falsa finché non si ripassa il gioco a mano (proposta §6, parere 2652).
- **La firma dice da dove viene la build, non che cosa contiene**: la persona firma ciò che costruiscono
  gli script; la catena di costruzione resta chiusa perché gli amici non scrivono (strada T).
- **Un token letto da altri legge tutto il repository** (codice, storia, documenti sulla macchina di
  BroTeam) a nome della persona, che lo scopre solo da «Last used»: la difesa è la revoca del singolo token.
  Un token creato con l'accesso sbagliato lo ferma G-12 per gli altri repository, non per i permessi in più:
  per quelli vale la lista di G-9.
- **DPAPI** non protegge da un programma che gira come l'amico; **SmartScreen** non guarda i file scaricati
  dal gioco: il controllo è tutto nella firma.

### 12.10 Le card

AG-1 (developer, core: §12.2 la forma delle versioni, §12.3, §12.4), AG-2 (devops: §12.3 strumenti della
chiave, §12.8, istruzioni per la persona e per gli amici, con SNZ-335), AG-3 (developer di rete: §12.2),
AG-4 (developer Godot: §12.5-§12.7), AG-5 (security engineer: §12.8 punto 4, poi la review di AG-2 e
AG-4). Prima dei token: le verifiche della proposta §3.7 (punti 1, 2, 3, 6, 7, più 8, 9 e 10 del parere
2664), gesti della persona.

## Appendice A — Alternative scartate (09/12/2026)

Per non rimetterle in discussione per sbaglio; il confronto completo è nella versione 0.1.

| Alternativa | Perché no |
|---|---|
| **Unity 6** (C#) | Scene e prefab YAML con riferimenti `fileID`/`guid` legati ai `.meta`, fragili da modificare a mano; licenza proprietaria con attivazione via account anche in batchmode; installazione pesante e test lenti. Rete completa (Netcode, Unity Relay), ma non serve per una cooperativa 1-4 |
| **Bevy** (Rust) | Tutto codice e ottimo da testare, ma API che si rompono ogni pochi mesi e che i modelli conoscono in modo datato; niente editor; rete, UI e localizzazione da comporre con crate esterni |
| **Unreal Engine 5** | Blueprint, livelli e asset binari (`.uasset`, `.umap`), illeggibili per un agente; installazione enorme; royalty oltre 1 M$ |
| **GDScript** al posto di C# | Nessun compilatore che fermi gli errori d'API prima dell'esecuzione; la logica non si prova fuori dal motore |
| **Steam** come trasporto della MVP | 100 $ una tantum e un account Steamworks con dati fiscali; resta il trasporto per una pubblicazione futura, dietro `ITransportFactory` |
| **Epic Online Services** | Gratuito con relay, ma account sviluppatore e un SDK da integrare: più lavoro del bisogno |
| **Relay proprio** (es. *noray*) | Circa 5 €/mese e un server da tenere acceso. *Dalla 1.3 superata da A-27*: il relay sta sul server di BroTeam che c'è già, a 0 € in più |
| **Rete privata virtuale** come ripiego consigliato (Tailscale, ZeroTier) | *Dalla 1.3* (A-27): un programma e un account per ogni amico; il relay non chiede niente a chi entra |
| **Punch-through** con solo punto d'incontro sul server (RELAY.md §4) | *Dalla 1.3* (A-27): non ora; una card futura di priorità Bassa se banda o latenza del relay daranno fastidio |
