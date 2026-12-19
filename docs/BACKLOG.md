# Backlog — Sanzen

> **Versione 2.0** (18/12/2026, card SNZ-307) — **la nuova direzione** (`docs/REQUISITI.md` 0.13, D-86 … D-93;
> `docs/NUOVA_DIREZIONE.md`): niente regioni e un unico dungeon col portale sull'altare in cima alla città verticale; hub
> personale da sbloccare con le monete; niente grande cassa ma un deposito personale; crescita solo a punti di classe, con
> la classe scelta a ogni run. **Annullate** T-025, T-033, T-036, T-037, T-052 (e, sulla board, SNZ-254 e SNZ-258);
> **superata** T-014; **cambiano** T-017, T-019, T-035, SNZ-141 e SNZ-255 (criteri nuovi in `docs/NUOVA_DIREZIONE.md` §2);
> nuove le schede **ND-01 … ND-19** (sezione «La nuova direzione»). **ND-nn è un numero provvisorio**, come DG-nn. La MVP è
> riscritta (riga «MVP» sotto il Riepilogo). Le domande per la persona sono PA-30 … PA-42; il 18/12/2026 la persona ha
> risposto a PA-31, PA-37, PA-39 e PA-42 (D-95 … D-98) e sono nate le card ND-03 … ND-11 (SNZ-345 … SNZ-352: tabella in
> `docs/NUOVA_DIREZIONE.md` §3).
> **Versione 1.9** (16/12/2026) — le risposte della persona (`docs/REQUISITI.md` 0.12, D-72 … D-81): 10 piani, specie nuove
> nei piani 1-4 (DG-20 … DG-22), tipologie di stanze da provare (DG-01, DG-24), stanza di riposo e d'estrazione in ogni piano
> (DG-13, DG-18 entrano nella MVP), avviso al reset (T-041), blocco fino al mattino (T-044), ordalia (DG-23).
> **Versione 1.8** (15/12/2026) — la persona descrive i dungeon (`docs/REQUISITI.md` 0.11, D-57 … D-71, §5.12):
> cambiano T-038 … T-042, T-044, T-045 e T-050; nuove le schede **DG-01 … DG-19** (sezione «Il dungeon a piani»).
> **DG-nn è un numero provvisorio**: la board dà a ogni card il suo SNZ-nn, che lo sostituisce qui. Dove un criterio
> dipendeva da un punto aperto, dal 16/12/2026 è deciso: PA-27 … PA-29 sono diventati D-82 … D-84.
>
> Versione 1.7 — progetto BroTeam **SNZ**. Requisiti: `docs/REQUISITI.md` 0.9 (i rimandi D-nn,
> RF-nn, RNF-nn, PA-nn sono lì). Dalla 1.1 le proposte già PA-01 … PA-06 e PA-10 … PA-12 sono
> decisioni dell'utente (D-34 … D-42, conferma del 09/12/2026). Dalla 1.2 motore e rete sono decisi
> (D-43 … D-45, scelta dell'utente del 09/12/2026, già PA-07; dettaglio in `docs/ARCHITETTURA.md`):
> nuovo T-059 (prova tecnica della rete), da cui dipende T-009. Dalla 1.3 i ruoli del team sono
> decisi (D-46, scelta dell'utente del 09/12/2026, già PA-08): tabella «Area → ruolo» qui sotto.
> Dalla 1.4 (scelta dell'utente del 09/12/2026, su segnalazione del PM) c'è T-060, l'importatore dei
> modelli di `docs/ARCHITETTURA.md` §7.4, che nessuna card copriva: ne dipendono i
> segnaposto (T-005, T-006) e i luoghi che mostrano i pezzi voxel (T-024, T-030, T-033, T-038).
> Dalla 1.6 (12/12/2026, decisioni della persona dell'11/12/2026 in `docs/proposte/BLOCKBENCH.md`) i modelli
> sono file Blockbench `.bbmodel`, non più `.voxt`: T-060 è riscritta e si ferma al corpo fermo nella
> scena; nuovi T-062 (giunture flessibili) e T-063 (`strumenti/verifica_modelli`); **proposte**, da
> approvare, T-064 (animazioni) e T-065 (moduli, tinta, emissivo). T-005 e T-006 ne tengono conto.
> Dalla 1.5 (decisioni dell'utente del 09/12/2026 sull'estendibilità, D-47 … D-52, `docs/ARCHITETTURA.md`
> §11) c'è T-061, il nucleo estendibile (registri dei contenuti, ID tipizzati, eventi di dominio,
> `SimulationBuilder`, test dei confini, `contentHash`). Ne dipendono direttamente T-003, T-005, T-006,
> T-008, T-013, T-015 e T-018, e per loro tramite tutte le card che leggono i registri o usano gli
> eventi. I criteri di T-002, T-003, T-005, T-006, T-008, T-009, T-013, T-015, T-018 … T-021, T-023,
> T-026 … T-029, T-031 … T-033, T-035, T-039, T-041, T-046, T-047 e T-059 portano le regole di §11.
> Dalla 1.7 (12/12/2026) la vista è in **terza persona** (D-53, «approvo la terza persona»;
> `docs/ARCHITETTURA.md` 1.5, §7.3, §7.5, §7.6): nuove **T-067** (la camera, che toglie l'isometrica), **T-068**
> (mira e combattimento decisi dall'ospite), **T-069** (menu in partita) e **T-070** (indicatori di ciò che è fuori
> schermo); aggiornate T-005, T-006, T-017, T-019 … T-021, T-023, T-024, T-030, T-033, T-034, T-037 … T-040,
> T-042, T-064 e T-065. Le card già chiuse (T-004 compresa) restano come storia.
> Il 12/12/2026 si aggiunge **T-071** (giunture a filo nel modello base), chiesta dalla persona dopo aver visto la
> figura che si piega.
> Le regole di §11 (E-1 … E-6) valgono per ogni card: la review le usa come metro.
>
> **Aree** (il gioco non ha Frontend/Backend): **Strumenti** (progetto, build, dati e parametri),
> **Gameplay** (regole e sistemi di gioco), **Mondo** (luoghi disegnati: città, campo base, regione,
> stanze), **Rete** (cooperativa online), **UI** (menu, schermate, HUD, testi), **Asset** (modelli
> segnaposto), **Audio** (dopo la MVP). Un task tocca una sola area, salvo la prova tecnica T-059
> (Strumenti/Rete, per scelta dell'utente) e le voci delle Opzioni di T-067, che stanno con la camera.
>
> Il motore è Godot 4 .NET con C# (D-43), la rete è il collegamento diretto con codice d'invito
> (D-44); chi esegue un task lo dice la sua area, nella tabella qui sotto (D-46). Dove un criterio
> cita "il parametro", il valore sta nei parametri di bilanciamento (T-002) e lo fissa il Game
> designer (PA-09). Resta aperto PA-09 (bilanciamento); PA-14 è decisa (12/12/2026: negli edifici scale e
> soppalchi, SNZ-110; dal 13/12/2026 anche il salto, SNZ-118); PA-15 è decisa (D-54, 12/12/2026), con la vista frontale in SNZ-91.

## Area → ruolo

Ruoli di D-46. Non esistono ancora né nel plugin né nell'app BroTeam: i nomi tecnici dei ruoli li
fisserà quella modifica. Ogni task passa poi dal Code reviewer C#/Godot e dal Tester di gioco.

| Area | Ruolo che esegue |
|------|------------------|
| Strumenti | Developer Godot (C#) |
| Gameplay | Developer Godot (C#) |
| UI | Developer Godot (C#) |
| Rete (anche la prova tecnica T-059, Strumenti/Rete) | Developer rete |
| Mondo | Level designer |
| Asset | Voxel artist |
| Dati di gioco e bilanciamento (valori dei parametri di T-002, PA-09) | Game designer |
| Audio | Da definire dopo la MVP |

## Riepilogo

| ID | Titolo | Area | MVP | Priorità | Dipendenze |
|----|--------|------|-----|----------|------------|
| T-001 | Progetto avviabile e build Windows | Strumenti | Sì | Alta | — |
| T-002 | Parametri di bilanciamento modificabili | Strumenti | Sì | Alta | T-001 |
| T-003 | Testi in italiano e inglese | UI | Sì | Alta | T-001, T-061 |
| T-004 | Camera isometrica e movimento | Gameplay | Sì | Alta | T-001 |
| T-005 | Segnaposto di personaggi, nemici e NPC | Asset | Sì | Alta | T-060, T-061, T-062, T-063, T-064, T-065, T-067 |
| T-006 | Segnaposto degli ambienti | Asset | Sì | Alta | T-060, T-061, T-063 |
| T-007 | Menu principale e opzioni | UI | Sì | Alta | T-003 |
| T-008 | Salvataggio e caricamento della partita | Strumenti | Sì | Alta | T-001, T-061 |
| T-009 | Ospitare e unirsi a una partita | Rete | Sì | Alta | T-004, T-007, T-008, T-059 |
| T-010 | Sincronizzazione fra i partecipanti | Rete | Sì | Alta | T-009 |
| T-011 | Entrare e uscire durante la sessione | Rete | Sì | Alta | T-010, T-013 |
| T-012 | Copia condivisa della partita e cambio di ospite | Rete | Sì | Media | T-011 |
| T-013 | Creazione del personaggio | UI | Sì | Alta | T-007, T-008, T-061 |
| T-014 | Esperienza, livello e statistiche (chiusa; **superata il 18/12/2026** da ND-05) | Gameplay | No | Alta | T-013 |
| T-015 | Inventario ed equipaggiamento | Gameplay | Sì | Alta | T-013, T-061 |
| T-016 | Schermata di inventario ed equipaggiamento | UI | Sì | Alta | T-015 |
| T-017 | HUD (cambiata il 18/12/2026: `docs/NUOVA_DIREZIONE.md` §2.4) | UI | Sì | Alta | T-014, T-018, T-067 |
| T-018 | Combattimento di base e pozioni | Gameplay | Sì | Alta | T-004, T-015, T-061 |
| T-019 | Classe da mischia (cambiata il 18/12/2026: `docs/NUOVA_DIREZIONE.md` §2.5) | Gameplay | Sì | Alta | T-018, T-068 |
| T-020 | Classe a distanza | Gameplay | Sì | Alta | T-018, T-068 |
| T-021 | Il Goblin: comportamento e bottino | Gameplay | Sì | Alta | T-018, T-005, T-068, T-070 |
| T-022 | Difficoltà secondo il numero di giocatori | Gameplay | Sì | Media | T-021, T-010 |
| T-023 | Calendario, giorno/notte e sonno | Gameplay | Sì | Alta | T-008, T-024 |
| T-024 | Il campo base | Mondo | Sì | Alta | T-006, T-004, T-060, T-067 |
| T-025 | Il baule condiviso (**annullata il 18/12/2026**, D-89) | Gameplay | No | Alta | T-024, T-015 |
| T-026 | Costruire le strutture sui lotti | Gameplay | Sì | Alta | T-024, T-031 |
| T-027 | La Fucina (job Fabbro) | Gameplay | Sì | Alta | T-026 |
| T-028 | Il Laboratorio (job Alchimista) | Gameplay | Sì | Alta | T-026 |
| T-029 | Schermata di lavorazione | UI | Sì | Alta | T-027, T-028 |
| T-030 | La città e i due mercanti | Mondo | Sì | Alta | T-006, T-004, T-060, T-067 |
| T-031 | Compravendita, monete e reputazione | Gameplay | Sì | Alta | T-030, T-015 |
| T-032 | Schermata del negozio | UI | Sì | Alta | T-031 |
| T-033 | La regione: disegno della mappa (**annullata il 18/12/2026**, D-86) | Mondo | No | Alta | T-006, T-060, T-067 |
| T-034 | Raccolta delle risorse e oggetti distruttibili | Gameplay | Sì | Alta | T-033, T-015, T-023 |
| T-035 | Viaggiare fra città, dungeon e campo base (cambiata il 18/12/2026: `docs/NUOVA_DIREZIONE.md` §2.1) | Gameplay | Sì | Alta | T-024, T-030, T-010 |
| T-036 | Scoperta del dungeon e persistenza della regione (**annullata il 18/12/2026**, D-86) | Gameplay | No | Alta | T-035, T-021 |
| T-037 | Mappa della regione (**annullata il 18/12/2026**, D-86) | UI | No | Media | T-036 |
| T-038 | Le stanze del dungeon | Mondo | Sì | Alta | T-006, T-060, T-067 |
| T-039 | Composizione del dungeon dalle stanze | Gameplay | Sì | Alta | T-038, T-036 |
| T-040 | Il boss e l'uscita del dungeon | Gameplay | Sì | Alta | T-039, T-021 |
| T-041 | Stato del dungeon, timer e reset | Gameplay | Sì | Alta | T-039, T-023 |
| T-042 | Morte, corpo e rinascita | Gameplay | Sì | Alta | T-018, T-024 |
| T-043 | Recupero dal corpo | Gameplay | Sì | Alta | T-042 |
| T-044 | Blocco del morto | Gameplay | Sì | Alta | T-042, T-041 |
| T-045 | Gli oggetti al nemico che ha ucciso | Gameplay | Sì | Alta | T-043, T-041 |
| T-046 | Evoluzione individuale: Goblin Veterano | Gameplay | Sì | Alta | T-021, T-042 |
| T-047 | Memoria della specie dopo il reset | Gameplay | Sì | Alta | T-046, T-041 |
| T-048 | Mutazioni dalla storia del dungeon | Gameplay | No | Alta | T-047 |
| T-049 | Terzo stadio: Goblin Capo | Gameplay | No | Media | T-047 |
| T-050 | Evoluzione per vittorie e per tempo | Gameplay | No | Media | T-047 |
| T-051 | NPC assunto in una struttura di job | Gameplay | No | Alta | T-027, T-028 |
| T-052 | Sottoclassi (**annullata il 18/12/2026**: ND-03, ND-06, ND-07) | Gameplay | No | Media | T-019, T-020 |
| T-053 | Relazioni con gli NPC: dialoghi e regali | Gameplay | No | Media | T-031 |
| T-054 | Musica ed effetti sonori | Audio | No | Media | T-001 |
| T-055 | Rimappatura dei comandi | UI | No | Bassa | T-007 |
| T-056 | Automazione della base | Gameplay | No | Bassa | T-051 |
| T-057 | Gilda e spedizioni automatiche | Gameplay | No | Bassa | T-051, T-041 |
| T-058 | Stagioni | Gameplay | No | Bassa | T-023 |
| T-059 | Prova tecnica della rete | Strumenti/Rete | Sì | Alta | T-001 |
| T-060 | Importatore dei modelli Blockbench (.bbmodel → scena) | Strumenti | Sì | Alta | T-001 |
| T-061 | Nucleo estendibile: registri dei contenuti, ID tipizzati, eventi di dominio, SimulationBuilder, test dei confini, contentHash | Strumenti | Sì | Alta | T-001 |
| T-062 | Giunture flessibili dei modelli | Strumenti | Sì | Alta | T-060 |
| T-063 | Verifica dei modelli prima del commit (`strumenti/verifica_modelli`) | Strumenti | Sì | Media | T-060 |
| T-064 | Animazioni dei personaggi dai modelli | Strumenti | Sì | Alta | T-062, T-067 |
| T-065 | Moduli sui socket, tinta della specie e texture emissive | Strumenti | Sì | Media | T-060 |
| T-066 | Gli oggetti a terra restano nel salvataggio | Gameplay | Sì | Media | T-008, T-010 |
| T-067 | Camera in terza persona e mirino, al posto dell'isometrica | Gameplay | Sì | Alta | T-004, T-018, T-062 |
| T-068 | Mira e combattimento decisi dall'ospite | Rete | Sì | Alta | T-010, T-011, T-018, T-067 |
| T-069 | Menu in partita | UI | Sì | Alta | T-007, T-009, T-067 |
| T-070 | Indicatori di ciò che è fuori schermo | UI | Sì | Alta | T-067, T-068 |
| T-071 | Giunture a filo nel modello base | Asset | Sì | Alta | T-062, T-063 |
| T-072 | Impostazioni di grafica | UI | Sì | Alta | T-007, T-067 |
| DG-01 | Le tipologie di stanze del dungeon nel controllo dei `.livello` | Strumenti | Sì | Alta | — |
| DG-02 | I piani del dungeon e il passaggio al piano dopo | Gameplay | Sì | Alta | T-039 |
| DG-03 | Il completamento e la stanza del tesoro | Gameplay | Sì | Alta | T-040, T-041, DG-02 |
| DG-04 | La difficoltà che cresce senza completamento | Gameplay | No | Alta | T-041, DG-03 |
| DG-05 | La mappa del dungeon che si scrive esplorando | UI | No | Alta | DG-02, T-037 |
| DG-06 | Le trappole | Gameplay | No | Alta | T-039 |
| DG-07 | Il vuoto delle stanze platform | Gameplay | No | Media | T-039 |
| DG-08 | I puzzle: leve, piastre e porte | Gameplay | No | Media | T-039 |
| DG-09 | Il loot nascosto e i muri falsi | Gameplay | No | Media | T-039 |
| DG-10 | Le stanze speciali del primo tema | Mondo | No | Media | DG-01, DG-06, DG-07, DG-08, DG-09 |
| DG-11 | Le magie delle zone segrete | Gameplay | No | Media | DG-09 |
| DG-12 | La furtività | Gameplay | No | Media | T-021 |
| DG-13 | La stanza di riposo e l'estrazione | Gameplay | Sì | Alta | DG-02 |
| DG-14 | Nel dungeon sempre la terza persona | Gameplay | No | Media | T-039 |
| DG-15 | I temi ogni 5 piani, col passaggio graduale | Gameplay | No | Media | DG-02 |
| DG-16 | I pezzi del secondo tema | Asset | No | Media | — |
| DG-17 | Le stanze del secondo tema | Mondo | No | Media | DG-01, DG-16 |
| DG-18 | Le stanze di riposo del primo tema | Mondo | Sì | Alta | DG-01, DG-24 |
| DG-19 | Il rientro dove si era lasciato | Gameplay | Sì | Alta | DG-13, T-041 |
| DG-20 | Le specie dei piani 1-4 (Esegue: `game-designer`) | — | Sì | Alta | — |
| DG-21 | I modelli delle specie dei piani 1-4 | Asset | Sì | Alta | DG-20 |
| DG-22 | Le specie dei piani 1-4 in gioco | Gameplay | Sì | Alta | DG-20, DG-21, DG-02 |
| DG-23 | L'ordalia | Gameplay | No | Media | DG-04 |
| DG-24 | Le tipologie di stanze da provare in gioco | Mondo | Sì | Alta | DG-01 |
| ND-01 | Il dungeon senza regione: si entra e si esce dall'altare | Gameplay | Sì | Alta | T-035, T-039 |
| ND-02 | L'altare col portale del dungeon | Asset | Sì | Media | — |
| ND-03 | L'albero della classe: nodi, punti e sblocchi | Gameplay | Sì | Alta | T-019, T-020 |
| ND-04 | I punti di classe a fine run | Gameplay | Sì | Alta | ND-03, T-041, DG-13 |
| ND-05 | Niente più esperienza e livello del personaggio | Gameplay | Sì | Alta | ND-03, ND-04 |
| ND-06 | Gli alberi delle due classi base (Esegue: `game-designer`) | — | Sì | Alta | ND-03 |
| ND-07 | La sottoclasse sbloccata diventa una classe con cui partire | Gameplay | Sì | Alta | ND-03, ND-06 |
| ND-08 | La scelta della classe prima di ogni run | Gameplay | Sì | Alta | ND-01, ND-07 |
| ND-09 | La schermata dell'albero della classe | UI | Sì | Alta | ND-03 |
| ND-10 | La schermata della scelta della classe all'altare | UI | Sì | Alta | ND-08 |
| ND-11 | Creazione del personaggio: la classe di partenza non è più fissa | UI | Sì | Media | ND-08 |
| ND-12 | Le risorse nei piani del dungeon | Gameplay | Sì | Alta | ND-01, T-034, T-039 |
| ND-13 | Il controllo che tutto il bottino si possa vendere | Strumenti | Sì | Media | — |
| ND-14 | Chi compra il bottino e a quanto (Esegue: `game-designer`) | — | Sì | Media | ND-12, ND-13 |
| ND-15 | Cominciare, rinascere e dormire in città | Gameplay | Sì | Alta | T-042, T-023 |
| ND-16 | L'hub personale: un luogo per ogni giocatore | Gameplay | Sì | Alta | T-035 |
| ND-17 | Sbloccare l'hub con le monete | Gameplay | Sì | Alta | ND-16, T-031 |
| ND-18 | Il campo base diventa l'hub personale | Mondo | Sì | Alta | T-024, ND-16 |
| ND-19 | La postazione del job nell'hub | Gameplay | Sì | Alta | ND-17, ND-18, T-026, T-027, T-028 |

**MVP** (riscritta il 18/12/2026, D-93): T-001 … T-047 **tranne** T-014, T-025, T-033, T-036 e T-037; T-059 … T-072;
DG-01 … DG-03, DG-13, DG-18 … DG-22 e DG-24; **ND-01 … ND-19** (85 task); e, sulla board, SNZ-141 (la città verticale) e
SNZ-255 (il deposito personale), cambiate (`docs/NUOVA_DIREZIONE.md` §2). Con la sola MVP da 1 a 4 amici arrivano nella
città verticale, scelgono la classe all'altare, fanno run a estrazione nei 10 piani dell'unico dungeon, vendono il bottino,
crescono a punti di classe e sottoclassi e, sbloccato il proprio hub con le monete, lavorano col loro job.
*Fino alla 1.9: T-001 … T-047, T-059 … T-072 e DG-01 … DG-03, DG-13, DG-18 … DG-22 e DG-24 (71 task).*

---

## Fondamenta

### T-001 Progetto avviabile e build Windows
- **Descrizione**: il progetto del gioco in Godot 4 .NET con C# (D-43), vuoto ma avviabile, con la procedura per produrre l'eseguibile per Windows. È la base di ogni altro task.
- **Criteri di accettazione**:
  - La procedura di build, scritta nel repository, produce un eseguibile Windows.
  - Avviando l'eseguibile su un PC Windows senza strumenti di sviluppo si apre una finestra con una scena di prova, e chiudendola il processo termina.
  - Il README dice come avviare il gioco dallo strumento di sviluppo e come fare la build.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: — · **Stato**: Da fare

### T-002 Parametri di bilanciamento modificabili
- **Descrizione**: i numeri del gioco (vite, danni, cooldown, prezzi, timer, soglie, durata del giorno) stanno in file di dati, non nel codice (RNF-05), così il Game designer (D-46) li regola senza programmare.
- **Criteri di accettazione**:
  - Esiste un file (o un insieme di file) di parametri, documentato, con almeno: durata del giorno di gioco, timer di reset del dungeon, vita del giocatore.
  - Cambiando la vita del giocatore nel file e riavviando, il nuovo valore si vede nel gioco senza ricompilare il codice.
  - Un parametro mancante o non valido fa comparire all'avvio un messaggio che nomina il parametro, invece di un blocco silenzioso.
  - Un numero sta in un posto solo (E-3, RNF-05): in `parametri.json` stanno solo i numeri globali (durata del giorno, timer di reset, porta di rete…); un numero di un contenuto (vita del Goblin, ricarica di un'abilità, prezzo di un oggetto) sta nella definizione di quel contenuto (T-061) e non compare in `parametri.json`. Il documento dei parametri lo dice, con un esempio per ciascuno dei due posti.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001 · **Stato**: Da fare

### T-003 Testi in italiano e inglese
- **Descrizione**: ogni testo a schermo viene da una tabella di traduzioni italiano/inglese (RNF-01).
- **Criteri di accettazione**:
  - Nessun testo a schermo è scritto nel codice: tutti stanno nella tabella delle traduzioni.
  - Cambiando lingua dalle opzioni, i testi visibili cambiano subito, senza riavviare.
  - La lingua scelta resta alla riapertura del gioco.
  - Al primo avvio la lingua è quella del sistema se è italiano o inglese, altrimenti inglese.
  - Un testo senza traduzione mostra la sua chiave, non uno spazio vuoto.
  - Le chiavi dei testi dei contenuti si ricavano dal tipo e dall'ID e non si scrivono nelle definizioni: `<tipo>.<id>.name` e, dove c'è, `<tipo>.<id>.desc` (es. `species.goblin.name`, `species.goblin.stage.veteran.name`, `ability.war_cry.desc`).
  - Un test automatico verifica che ogni definizione di ogni registro (T-061) abbia le sue chiavi in italiano e in inglese; togliendo una chiave il test fallisce nominando tipo, ID e lingua mancante.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001, T-061 · **Stato**: Da fare

### T-004 Camera isometrica e movimento
- **Descrizione**: la vista isometrica che segue il personaggio e il movimento in 8 direzioni, sia da tastiera e mouse sia da controller (RNF-02). *Storia*: la vista e lo sguardo verso il puntatore li sostituisce T-067 (D-53); il movimento resta.
- **Criteri di accettazione**:
  - La camera è isometrica e segue il personaggio del giocatore locale.
  - Con la tastiera (WASD) e con la levetta sinistra del controller il personaggio si muove nelle 8 direzioni, alla velocità del parametro.
  - Con il mouse il personaggio si gira verso il puntatore; con il controller verso la levetta destra.
  - Il personaggio non attraversa muri e ostacoli.
  - Collegando o scollegando il controller durante il gioco, i comandi passano all'altro dispositivo senza riavviare.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001 · **Stato**: Da fare

### T-005 Segnaposto di personaggi, nemici e NPC
- **Descrizione**: modelli semplici in Blockbench, sostituibili in seguito (RNF-03), per ciò che si muove nella MVP. Stanno in `gioco/asset/modelli/` (`.bbmodel` e PNG, `docs/ARCHITETTURA.md` §7.4), con lo scheletro di `base.bbmodel`.
- **Criteri di accettazione**:
  - Esistono i modelli: personaggio della razza MVP nelle 2 classi (distinguibili a colpo d'occhio), Goblin, Goblin Veterano, boss, fabbro ed erborista della città.
  - Il Goblin Veterano si distingue dal Goblin per l'aspetto, non solo per la dimensione (D-31).
  - Ogni modello ha almeno le animazioni fermo, cammina, attacca, muore, prese da `base_animazioni.bbmodel` (T-064) o proprie nel suo file.
  - `strumenti/verifica_modelli` (T-063) e `strumenti/import` passano su tutti i modelli. I `.voxt` rimasti in `gioco/asset/voxel/` vanno in `gioco/asset/voxel/archivio/` e le loro righe escono dall'elenco.
  - Un elenco nel repository dice, per ogni modello, il nome del file e a che cosa serve.
  - Ogni modello è montato in una scena `gioco/scenes/visual/<visual>.tscn`, dove `<visual>` è il nome che le definizioni citano nel campo `visual` (es. `goblin`, `goblin_veteran`); l'elenco dice, per ogni scena, il suo `visual`. Con i dati del repository il test di livello 2 di T-061 sulle scene `visual` passa.
  - Da vicino e di spalle (`docs/ARCHITETTURA.md` §7.4, D-53): nella scena di prova, con la camera in terza persona, schiena, nuca e dietro delle gambe di ogni personaggio hanno lo stesso dettaglio del davanti, senza buchi né facce mancanti girandogli attorno. Ogni personaggio sta nel limite di §7.6 (3 000 triangoli).
- **Come è stata fatta (SNZ-5)**: Goblin e Goblin Veterano, le classi Guerriero e Arciere da montare sul corpo comune, il fabbro e l'erborista, e il boss. Il boss è il **Re dei Lumi**, scelto dalla persona fra due proposte (13/12/2026); l'altra, il Campanaro, resta in `prova/genera_boss.py` per un altro dungeon. Animazioni, istanti dei colpi, colori della lanterna e parti che si staccano sono in `gioco/asset/ELENCO.md`. Il comportamento del boss (danni, anello, buio, goblin in aiuto, l'avanzata nella Giravolta, far partire i colori insieme agli attacchi) è di T-040. Gli attacchi sono quelli scelti dalla persona lo stesso giorno («Tutte e quattro»): la Giravolta al posto della Falciata, il Salto del lampione al posto del fuoco a terra, il buio con la riaccensione, e l'inciampo dopo la Giravolta; il richiamo dei goblin resta com'era. Visto in gioco, la persona ha chiesto un Salto più potente ed effetti alle luci, alle mosse e ai movimenti (14/12/2026): il bacino sale a 4 m, il punto più alto a 6,53 (la stanza del boss vuole un soffitto di almeno 7 m), e ogni mossa ha i suoi cubetti. Le due classi si vedono addosso al personaggio in gioco, in rete e nell'anteprima della creazione (14/12/2026): i pezzi vengono da `classi.json`; il guerriero tiene la spada, l'arciere non ha ancora l'arco in mano perché il suo attacco è un colpo da vicino. Aspetta il collaudo della persona.
- **Area**: Asset · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-060, T-061, T-062, T-063, T-064, T-065, T-067 · **Stato**: In collaudo

### SNZ-150 Le facce di mercanti e goblin
- **Descrizione**: fabbro, erborista, goblin e goblin veterano avevano la faccia dipinta, ferma. Ricevono quella che si muove, con lo stesso sistema del
  personaggio (SNZ-146 i modelli, SNZ-147 il gioco) e coi tratti già approvati dalla persona (`docs/ARCHITETTURA.md` §7.4, «Mercanti e goblin»).
- **Criteri di accettazione**:
  - Fabbro, erborista, goblin e goblin veterano fanno le espressioni, battono le ciglia e muovono la bocca col sistema di SNZ-147, senza codice a parte.
  - A riposo si riconoscono uguali a quelli approvati: barba, naso, sopracciglia, occhi che brillano dei goblin.
  - Le sopracciglia e i baffi di chi li ha seguono l'espressione.
  - Verifica dei modelli verde ed elenco degli asset aggiornato. La persona guarda e approva.
- **Come è stata fatta (SNZ-150)**: un modulo per ciascuno, `mod_faccia_fabbro`, `_erborista`, `_goblin` e `_veterano`, scritto da `prova/genera_facce.py`
  con le stesse pose degli altri; sopracciglia e baffi sono quelli dei modelli, diventati ossa del modulo. Il veterano non ha sopracciglia. Nel gioco
  `CharacterFace.WearOwn` accende la faccia montata dalla scena: i mercanti in `MerchantInteraction.Create`, i goblin quando entreranno in gioco come
  nemici (risposta del coordinatore, 15/12/2026). Lo sguardo non muove i loro occhi. La prova è in `FaceCheck` (`strumenti/test-game`).
- **Area**: Asset · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: SNZ-146, SNZ-147, SNZ-5 · **Stato**: In review

### T-006 Segnaposto degli ambienti
- **Descrizione**: i pezzi (`amb_*.bbmodel` in `gioco/asset/modelli/`, `docs/ARCHITETTURA.md` §7.4) con cui si disegnano città, campo base, regione e stanze del dungeon; toni cozy per gli hub e cupi per il dungeon (RNF-04).
- **Criteri di accettazione**:
  - Esistono i pezzi per: terreno, muri, porte, **soffitti**, una **torcia** (o altra fonte di luce), pezzi alti almeno 4 m per chiudere i bordi all'aperto, alberi, rocce, nodi di minerale e di erba, il portale, il letto, il baule, i lotti vuoti, la Fucina, il Laboratorio, due botteghe.
  - Esistono almeno 3 oggetti distruttibili (es. cassa, barile, vaso), ciascuno con un aspetto "rotto" in un secondo modello (`amb_<pezzo>_rotto.bbmodel`).
  - Ogni pezzo ha un gruppo solo (mesh statica), sta nelle celle da 16 unità con l'appoggio a y = 0, e passa `strumenti/verifica_modelli` (T-063).
  - I pezzi del dungeon hanno una tavolozza più scura di quelli degli hub.
  - Un elenco nel repository dice, per ogni pezzo, il nome del file e a che cosa serve.
  - Ciò che una definizione cita con un campo `visual` (la Fucina, il Laboratorio e le altre strutture di `strutture.json`) è montato in una scena `gioco/scenes/visual/<visual>.tscn`; con i dati del repository il test di livello 2 di T-061 sulle scene `visual` passa.
  - Le misure reggono la terza persona (`docs/ARCHITETTURA.md` §7.5, A-34): coi pezzi si monta un interno coi muri alti 4 m, il soffitto e una porta larga 2 m e alta 3, senza fessure. Di ogni pezzo si vedono tutti i lati, anche da sotto.
  - Le texture `amb_*` hanno le mipmap nel loro `.import`, e le facce da 16 × 16 stanno su isole allineate a multipli di 16 texel (§7.4, A-35).
- **Prima fase (SNZ-6)**: un campione di stile, da approvare prima degli altri pezzi. Indicazioni della persona (12/12/2026): campo base d'autunno, erba alta animata, terra, pietre e ciottoli, punti luce di torce; il dungeon resta cupo, con le stesse torce. I pezzi sono in `gioco/asset/ELENCO.md`; i due luoghi campione si aprono con F7 e F6 nella scena di prova (README). Stile approvato lo stesso giorno («al momento ottimo lavoro sugli ambienti»), con fuoco e alberi animati e qualche fiore, aggiunti subito dopo. Fuoco più lento e foglie approvati («Sì, va bene»).
- **Seconda fase (SNZ-6)**: tutti gli altri pezzi, e una piazza che li mostra in fondo al sentiero del campo campione (il campo base vero è T-024). Approvata dalla persona il 12/12/2026 («si al momento sono ottimi, possiamo proseguire») e chiusa. `strutture.json` è vuoto e `StructureDef` non ha ancora un campo `visual`: Fucina e Laboratorio adesso sono gli edifici di SNZ-109, `fucina.livello` e `laboratorio.livello`: la card che aggiunge il campo cita quelli.
- **Costruzione dei luoghi (SNZ-108)**: i `.livello` si leggono, si controllano e si costruiscono (`docs/ARCHITETTURA.md` §7.5), con gli edifici in file loro; il campo e il dungeon campione sono `.livello`, e da SNZ-109 anche la piazza. Serve a T-024, T-030, T-033, T-038 e T-039, che disegnano i luoghi e danno vita ai marcatori; il cambio di luogo non c'è ancora.
- **Edifici in cui si entra (SNZ-109)**, in corso: nella piazza campione ce ne sono cinque, tutti con l'interno di 12 × 12 m arredato: le botteghe del fabbro e dell'erborista (questa con la serra a volta, sul disegno della persona), la Fucina, il Laboratorio col soppalco e la casa. Aspettano il collaudo della persona. L'aspetto dei vetri delle finestre, da vicino e da lontano, è rimandato a SNZ-117.
- **Corsa (SNZ-111)**: tenendo premuto Maiusc, o la levetta sinistra, si corre a 8 m/s; non all'indietro né durante un colpo (`docs/ARCHITETTURA.md` §7.3, §6.1). Polvere dai piedi e poche scie d'aria (§7.4). L'animazione `run` è provvisoria, come le altre di `base_animazioni.bbmodel`: la rifà chi fa i modelli. Seguono SNZ-112 (accovacciarsi) e SNZ-113 (scatto).
- **La camera accanto a un muro (SNZ-116)**: girando lo sguardo contro un muro la camera non scatta più (fino a 41 cm in un fotogramma, a 60 e a 180 al secondo): fermata da un muro sta dove si sposta meno, invece di tagliare il braccio di metri (`docs/ARCHITETTURA.md` §7.3). La prova di corsa di `CorridorCheck` torna a fare la strada intera.
- **Accovacciarsi (SNZ-112)**: Ctrl, o la levetta destra premuta, abbassa e rialza; da bassi si va a 2,5 m/s e si passa sotto gli ostacoli bassi (`docs/ARCHITETTURA.md` §7.3, §6.1, §7.4). Il corpo che urta e quello che si colpisce scendono a 1,45 m, anche per l'ospite; correre rialza, se c'è spazio. La vista frontale sul controller passa alla croce direzionale in giù. `crouch_idle` e `crouch_walk` sono provvisorie, come `run`. Per provarlo c'è un passaggio basso nella piazza del campo campione. Seguono SNZ-118 (salto) e SNZ-113 (scatto).
- **Scivolata (SNZ-119)**: Ctrl, o la levetta destra premuta, mentre si corre: 4,5 m in 0,8 s, bassi, partendo poco sopra la corsa e frenando; poi 0,5 s di attesa (`docs/ARCHITETTURA.md` §7.3, §6.1, §7.4). Col tasto giù, o senza spazio sopra, si finisce accovacciati. La direzione è quella in cui si correva, e intanto non si colpisce. I numeri stanno in `parametri_provvisori.json` (`slide…`). `slide` è provvisoria, come `run`. Lo slancio (`Impulse`) serve anche a SNZ-113 (scatto).
- **Salto (SNZ-118)**: Spazio, o il pulsante in basso del controller: 1,1 m di altezza, 3,8 m di lunghezza camminando e 6,1 correndo, 0,77 s in aria, dove si corregge poco (`docs/ARCHITETTURA.md` §7.3, §6.1, §7.4, §7.5). Vale anche un attimo prima di terra e un attimo dopo il bordo. Si sale su casse, tavoli e letti, non su muri, rocce, tetti e ringhiere. Fra gli arredi non si resta incastrati, nemmeno scattando: lo prova `strumenti/test-incastri`. I numeri stanno in `parametri_provvisori.json` (`jump…`, `airAcceleration`). `jump`, `leap` e `land` sono provvisorie, come `run`.
- **Dash e schivata (SNZ-113)**: Q, o il pulsante a destra del controller (B, cerchio): 4 m in 0,3 s dove ci si muove, o in avanti da fermi; poi 1 s di attesa, e per mezzo secondo non si corre (`docs/ARCHITETTURA.md` §7.3, §6.1, §7.4). Nei primi 0,15 s i colpi non fanno danno, e chi schiva vede un velo chiaro su di sé. Da accovacciati rialza, interrompe la scivolata. In aria si può una volta per volo: la quota resta quella, poi si cade; di corsa si passano così fino a 11,5 m invece di 6,1. La pozione passa da Q a R. I numeri stanno in `parametri_provvisori.json` (`dash…`). `dash` e `dash_back` sono provvisorie, come `run`.
- **Niente cerchio sotto i personaggi** (la persona, 14/12/2026): il disco blu ai piedi del proprio e quello arancione dei compagni, segnaposto dei primi giorni, non ci sono più.
- **Le porte (SNZ-126)**: le ante aperte fermano chi cammina. Prima fermavano solo la camera: il corpo ci passava dentro e l'ospite lo riportava indietro. Nel vano restano 1,37 m (`docs/ARCHITETTURA.md` §7.5). Il corpo non entra più neanche per un passo negli spigoli dei muri (§7.3).
- **Muri e lastre, in ogni posa (SNZ-127)**: l'ospite respinge chi ha il corpo dentro un muro, un'anta o una lastra anche dicendosi accovacciato, in scivolata, in salto o in dash, che prima non guardava (`docs/ARCHITETTURA.md` §6.1). Chi gioca onesto non è toccato.
- **In gruppo nei luoghi campione (SNZ-130)**: F7 e F6 li ha chi ospita, e portano tutti nel campo e nel dungeon campione, ognuno al suo posto accanto all'inizio; chi entra dopo o rientra arriva dove sta il gruppo, e chi si è unito e li preme legge che decide chi ospita (`docs/ARCHITETTURA.md` §6.4, la prova `test-gruppo`).
- **Il vuoto (SNZ-114)**: chi cade più in basso di `death.voidDepth` (30 m) sotto il luogo torna accanto al suo letto del campo base, con inventario, vita ed
  esperienza com'erano; da soli, per chi ospita e per chi si collega (decide l'ospite, che non respinge il ritorno; gli altri lo vedono arrivare). Una
  partita salvata in un punto senza pavimento riparte dal punto sicuro del campo base, e una pila a terra senza pavimento rinasce nel campo base
  (`docs/ARCHITETTURA.md` §6.1 «Il vuoto»). Non è DG-07, il vuoto delle stanze platform, che costa vita e riporta all'ultimo punto fermo.
- **Idee non fatte**: l'erba che si piega al passaggio del personaggio (chiede la sua posizione allo shader a ogni fotogramma), muri del dungeon con pietre sporgenti.
- **Area**: Asset · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-060, T-061, T-063 · **Stato**: Fatto

### T-007 Menu principale e opzioni
- **Descrizione**: il menu con cui comincia il gioco (RF-01).
- **Criteri di accettazione**:
  - Il menu ha le voci: Nuova partita, Continua, Ospita, Unisciti, Opzioni, Esci; si usa sia col mouse sia col controller.
  - "Continua" elenca le partite salvate su questo PC, col nome e il giorno di gioco raggiunto; senza partite è disattivato.
  - Le Opzioni permettono di scegliere la lingua e mostrano lo schema dei comandi per tastiera e per controller.
  - "Esci" chiude il gioco.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-003 · **Stato**: Da fare

### T-008 Salvataggio e caricamento della partita
- **Descrizione**: la partita intera (personaggi, campo base, città, regione, dungeon, calendario, memoria evolutiva) si salva in un file e si ricarica identica. Ogni sistema successivo aggiunge qui i suoi dati.
- **Criteri di accettazione**:
  - Nuova partita: si sceglie un nome e la partita compare in "Continua".
  - Salvando, chiudendo il gioco e ricaricando, la posizione dei personaggi, il contenuto degli inventari e il giorno di gioco sono gli stessi.
  - Un file di salvataggio danneggiato non blocca il gioco: compare il messaggio "Salvataggio non leggibile" e le altre partite restano caricabili.
  - Il salvataggio scrive prima su un file temporaneo e poi lo sostituisce, così una chiusura improvvisa lascia intatto il salvataggio precedente.
  - Il salvataggio porta `schemaVersion`; un salvataggio con una versione più alta di quella del gioco non si apre e compare «Salvataggio di una versione più recente del gioco» (D-50, RNF-07); le altre partite restano caricabili.
  - Un salvataggio con una versione più vecchia passa, in ordine, per le migrazioni (`IMigration`, una per passo) fino alla versione corrente. Ogni versione dello schema ha il suo file campione in `core/Sanzen.Core.Tests/Save/Campioni/campaign.v<N>.json`, e un test di livello 1 porta ogni campione alla versione corrente e lo legge senza errori. Il rapporto della card che alza la versione dice la migrazione e il campione aggiunti.
  - Dopo la lettura ogni ID di contenuto del salvataggio (razza, classe, job, oggetti, specie, stadi…) è verificato contro i registri (T-061): un ID sconosciuto dà «Salvataggio non leggibile», e il registro degli errori nomina l'ID.
  - Il salvataggio contiene solo gli ID dei contenuti, mai copie dei loro valori: un test cambia la vita di una definizione e ricarica lo stesso salvataggio, e vede il nuovo valore.
  - Le impostazioni locali (`settings.json`) hanno la loro `schemaVersion`, con la stessa regola: migrazioni, campioni e rifiuto della versione più recente.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001, T-061 · **Stato**: Da fare

### T-060 Importatore dei modelli Blockbench (.bbmodel → scena)
- **Descrizione**: i modelli del gioco sono file Blockbench `.bbmodel` con le texture in PNG accanto (`docs/ARCHITETTURA.md` §7.4, A-28 … A-31); l'importatore li trasforma in scene Godot. Senza di lui i segnaposto (T-005, T-006) non si vedono nel gioco. Lettura e geometria stanno in `Sanzen.Core/Models` (libreria pura), il passaggio in Godot nel plugin `gioco/addons/sanzen_modelli`. La card finisce col corpo base della prova al posto della capsula del giocatore. Qui i `giunto_*` sono cubi rigidi: si piegano con la T-062. Le animazioni sono della T-064. La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - **Lettura** (livello 1): `base.bbmodel` dà 15 ossa coi padri giusti, 25 cubi, 16 locator e una texture `base.png`.
  - **Scala e facce** (livello 1): un cubo 16 × 1 × 16 diventa 1 m × 1/16 m × 1 m, col pivot del gruppo nell'origine dell'osso. Un cubo 4 × 4 × 4 in `box_uv` dà 6 facce, 24 vertici, 12 triangoli; ogni faccia copre 4 × 4 texel, coi quattro angoli UV attesi per ognuno dei sei lati; ogni triangolo gira in senso orario visto da fuori.
  - **Assi e rotazioni** (livello 1): nessun asse si ribalta (un cubo a x negativa resta a x negativa). Con rotazione `[90, 90, 0]` il punto (0,1,0) va in (1,0,0); un cubo ruotato dentro un osso ruotato sta dove dice la composizione padre · figlio.
  - **Rifiuti** (livello 1, un caso per ogni errore della tabella «sottoinsieme ammesso» di §7.4): almeno versione sconosciuta, tipo di elemento non ammesso, `inflate`, `mirror_uv`, rotazione di una faccia, elemento fuori da un gruppo, nome ripetuto, `relative_path` con una cartella, JSON rotto. Un file con tre problemi li dice tutti e tre, ognuno con file, elemento e motivo. `source` e `path` nella texture non sono un errore.
  - **Un file sbagliato non ferma gli altri**: con un `.bbmodel` rotto messo per prova in `gioco/asset/modelli/`, `strumenti/import` esce diverso da 0 e nomina file, elemento e motivo, mentre `base.bbmodel` risulta importato. Anche un PNG che manca è un errore che lo nomina. Il rapporto riporta l'uscita.
  - **Scena** (livello 2): quella di `base.bbmodel` ha `Skeleton3D` con 15 ossa, una `Mesh` col riquadro a riposo x −0,5 … 0,5, y 0 … 2,25, z −0,3125 … 0,25 m, e `%socket_naso` è un `Marker3D` a (0, 1,875, −0,25) m. Ruotando l'osso `head` il socket lo segue. Un modello campione con un gruppo solo non ha `Skeleton3D` e ha la sua `Mesh`.
  - **Texture** (livello 2): quella caricata è 64 × 64, senza mipmap, coi pixel uguali a quelli di `base.png`; il materiale è illuminato, con filtro Nearest senza mipmap.
  - **Il modello della prova passa nel gioco**: `modelli/prova/base.bbmodel` e `base.png` si spostano con `git mv` in `gioco/asset/modelli/` e la cartella `modelli/` sparisce. Nello spostamento i quattro locator `socket_occhio_*` e `socket_orecchio_*` passano da `_sx`/`_dx` a `_l`/`_r`, e il cubo `collo` si sposta di 0,5 verso il davanti (z da −2,5 a 1,5): oggi la sua faccia dietro è sullo stesso piano di quella del petto e sfarfallerebbe. `gioco/asset/ELENCO.md` ha la riga del modello.
  - **Il corpo al posto della capsula**: `gioco/scenes/visual/base_body.tscn` monta il modello a scala 0,75; `player.tscn` e `player_avatar.tscn` mostrano quella scena al posto di `Body` (capsula) e `Nose`. Livello 2, sul giocatore locale e sull'avatar di un altro collegato: il punto più basso della mesh è a y = 0 rispetto al personaggio (± 1 mm), l'altezza è 1,69 m, e per almeno due direzioni di sguardo il socket del naso sta davanti (−Z del personaggio) e `socket_orecchio_l` alla sua sinistra.
  - **Chi è chi**: un disco piatto ai piedi, senza collisione, blu per il giocatore locale e arancio per gli altri (i colori di oggi delle due capsule), finché i modelli delle classi non li distinguono (T-005).
  - **Collisione, movimento e colpi restano quelli di oggi**: le due `CapsuleShape3D` di `player.tscn` non cambiano, e `MovementCheck`, `CombatCheck` e `SyncCheck` passano senza modifiche alle loro attese. Il lampo del colpo (`HitFlash`) copre il corpo nuovo.
  - **Confini**: il modulo `Voxel` del test dei confini diventa `Models` (può usare solo `Common`, §11.4).
  - **Niente binari prodotti**: dopo `strumenti/import` `git status` non mostra `.scn`, `.res` né altri binari; i `.import` di modelli e texture sono versionati. Un clone pulito importa tutto con un solo `strumenti/import`.
  - Il README dice dove mettere un `.bbmodel` e il suo PNG, come importarli e come leggere un errore, rimandando a §7.4. La build esportata mostra il corpo (il plugin dell'editor non entra nel gioco).
  - **Collaudo della persona** (a occhio): nella scena di prova il personaggio è il corpo base, coi piedi a terra, girato verso il puntatore, coi pixel netti; una seconda copia collegata lo vede uguale, col disco arancio.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001 · **Stato**: Da fare

### T-061 Nucleo estendibile: registri dei contenuti, ID tipizzati, eventi di dominio, SimulationBuilder, test dei confini, contentHash
- **Descrizione**: l'ossatura che permette di aggiungere razze, classi, job, specie, stadi, abilità e biomi con dati e classi nuove, senza riscrivere il codice esistente (D-47, D-48, RNF-06; `docs/ARCHITETTURA.md` §11, A-16 … A-21, A-24). Porta il caricamento dei file di definizioni in registri tipizzati con la validazione all'avvio, gli ID tipizzati, il bus degli eventi di dominio, il punto unico di composizione (`SimulationBuilder` in Core, `GameComposition` in Godot), il test che fa rispettare i confini dei moduli di `Sanzen.Core` (§11.4) e l'impronta dei dati (`contentHash`, §11.5). Non porta contenuti: le definizioni le aggiungono le card che le usano (T-013, T-015, T-018 …). La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - Ogni file di definizioni di `docs/ARCHITETTURA.md` §8.1 (tutti salvo `parametri.json`) esiste in `gioco/dati/` con la forma comune: un oggetto con il solo campo `entries`, un array di definizioni con `id` come primo campo (anche vuoto, finché la card del contenuto non lo riempie).
  - Per ogni tipo di contenuto esiste un ID tipizzato (`ItemId`, `RaceId`, `ClassId`, `JobId`, `StructureId`, `RecipeId`, `AbilityId`, `SpeciesId`, `StageId`, `BiomeId`, `MerchantId`…), letto e scritto in JSON come testo dal convertitore comune; un test di livello 1 verifica andata e ritorno di un ID in JSON.
  - Un ID che non rispetta `^[a-z][a-z0-9_]{1,39}$`, o ripetuto nello stesso file, dà un errore di validazione che nomina file e ID.
  - `ContentLoader.Load(source)` restituisce `Result<ContentDb>`; `ContentDb` ha un `Registry` per tipo con `Get(id)`, `TryGet(id)` e `All` nell'ordine del file; un test lo verifica con una sorgente di prova su disco. Core non legge file: in Godot la sorgente è `IContentSource` in `Boot/` (con `FileAccess`).
  - Lettura severa: un campo sconosciuto e un campo obbligatorio mancante sono errori; i campi facoltativi prendono il default scritto nel record. Sulla card, l'esito dice se `UnmappedMemberHandling.Disallow` e i parametri obbligatori del costruttore bastano con l'SDK fissato (il punto [da verificare] di §11.2), o come si è fatto.
  - Validazione tutta insieme: un test con una sorgente che contiene insieme un campo sconosciuto, un riferimento a un ID che non esiste nel suo registro e una probabilità maggiore di 1 riceve **tutti e tre** gli errori, ognuno con file, ID, campo e motivo.
  - Avviando il gioco con un file di dati sbagliato compare un messaggio con la lista degli errori (file, ID, campo, motivo) e non si entra in partita, come per i parametri (T-002).
  - Un test di livello 1 carica i dati veri del repository (`gioco/dati/`) e non trova nessun errore.
  - Un test di livello 2 verifica che ogni `visual` citato nelle definizioni abbia la sua scena `res://scenes/visual/<visual>.tscn` (e ogni `vfx` la sua in `res://scenes/vfx/`); fallisce nominando la definizione e la scena mancante.
  - Eventi di dominio: esistono `IDomainEvent` e un `EventBus` non statico, uno per simulazione. Test di livello 1: i gestori sono chiamati in modo sincrono nell'ordine di sottoscrizione; un evento pubblicato dentro un gestore è consegnato dopo quello in corso, non dentro (niente rientri).
  - `SimulationBuilder` è l'unico posto in Core dove si registrano strategie, sistemi (`ISimSystem`) e sottoscrizioni; un test di livello 1 verifica che i sistemi registrati ricevano `Tick` nell'ordine dell'elenco. In Godot l'equivalente è `Boot/GameComposition`. Niente stato statico, niente classi scoperte per riflessione.
  - Test dei confini: un test di livello 1 legge i sorgenti di `Sanzen.Core` e fallisce se un file viola la tabella di §11.4, nominando il file e il `using` vietato. Il rapporto dice come lo si è visto fallire (es. un `using Sanzen.Core.Rules.Economy` messo per prova in `Rules/Combat`).
  - `contentHash`: SHA-256 di `parametri.json` e dei file di definizioni, in ordine di nome, con gli a capo normalizzati a LF, esclusi i testi; lo calcola `ContentLoader` all'avvio. Test di livello 1: lo stesso file con a capo CRLF o LF dà la stessa impronta; cambiare un valore in un file di definizioni la cambia; cambiare la tabella dei testi non la cambia.
  - Il README spiega dove stanno i file di dati, come si aggiunge una definizione e dove si legge un errore di validazione, rimandando alle liste di controllo di §11.6.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001 · **Stato**: Da fare

### T-062 Giunture flessibili dei modelli
- **Descrizione**: i cubi `giunto_*` (gomiti, polsi, ginocchia) si piegano fra osso padre e osso figlio invece di restare rigidi: è la scelta della persona nella prova di Blockbench (`docs/ARCHITETTURA.md` §7.4 «Le giunture pesate», A-30). Nella scena di prova una figura piega gomiti e ginocchia, così si giudica a occhio. La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - **Fette e pesi** (livello 1): un `giunto_*` ha 4 fette lungo la sua Y locale e pesi del figlio 0, 0,25, 0,5, 0,75, 1 anello per anello; la somma è 1 e nessun vertice ha più di 2 ossa. Le UV sono divise in proporzione. I cubi normali restano rigidi.
  - **Verso** (livello 1): l'estremità del figlio è quella in basso per `giunto_gomito_l` e `giunto_ginocchio_l` del modello base, quella in alto per un collo campione col cubo `giunto_collo` nell'osso della testa.
  - **Casi del §9 della prova** (livello 1, file campione): cubo ruotato a riposo, osso ruotato a riposo, un osso con due figli che hanno ognuno il suo giunto. In tutti la forma a riposo è identica a quella del cubo rigido, e ogni giunto lega solo suo padre e suo figlio.
  - **Errori** (livello 1): un giunto in un osso senza padre, e uno in un osso senza cubi normali, danno ognuno un errore che nomina il cubo.
  - **La piega non si spacca** (livello 1, sul modello base, gomito +90° e ginocchio −90° su X): l'anello del padre non si muove, quello del figlio segue rigido il suo osso, nessun triangolo del giunto ha area nulla, e nessuna sezione scende sotto il 70 % dello spessore a riposo.
  - **La figura di prova**: in `test_play.tscn`, a (3, 0, 0), un secondo corpo base rivolto alla camera, senza collisione né bersaglio, passa dalla posa di riposo a quella di prova e torna, in circa 4 secondi: gomiti +90°, e a turno una gamba alzata (`thigh` +45°, `shin` −90°). Livello 2: a metà ciclo le ossa hanno quegli angoli. È un nodo della sola scena di prova, e si toglie con lei.
  - Il corpo del giocatore resta fermo nella posa di riposo: nessuna animazione di gioco (T-064). I test di T-060 passano.
  - **Collaudo della persona** (a occhio): guardando la figura mentre si muove, gomiti e ginocchia si piegano senza buchi né pezzi staccati.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-060 · **Stato**: Da fare

### T-063 Verifica dei modelli prima del commit (`strumenti/verifica_modelli`)
- **Descrizione**: il controllo di ciò che l'importatore lascia passare ma nel repository non deve entrare (`docs/ARCHITETTURA.md` §7.4, A-31). Serve a chi fa i modelli (T-005, T-006) e dopo ogni ritocco della persona in Blockbench. Un programma C# in `strumenti/verifica_modelli/`, senza pacchetti, che usa `Sanzen.Core/Models`; le regole stanno in Core. La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - `strumenti/verifica_modelli` controlla tutti i file di `gioco/asset/modelli/`, o quelli che gli si danno; scrive una riga per problema con file, elemento e motivo, ed esce diverso da 0 se ce n'è uno. Un test di livello 1 esegue gli stessi controlli sui modelli veri del repository.
  - **Modelli**, un caso di prova ciascuno: tutto ciò che rifiuta l'importatore; `source` presente o `path` non vuoto; stato dell'editor nei gruppi (`selected`, `isOpen`, `_static`, `children` nell'elenco dei gruppi); file non in forma canonica; nomi fuori da §7.4 (anche `_sx`/`_dx`, o un cubo col nome di un osso); dimensioni dei cubi non intere; posizioni, pivot e locator non a multipli di 0,5; una faccia che non copre tanti texel quante unità; un osso comune col padre sbagliato rispetto a `base.bbmodel`; un `giunto_*` non centrato sul pivot; due cubi non ruotati con facce sullo stesso piano, stesso verso e sovrapposte (sfarfallio). Due cubi che si compenetrano **non** sono un errore.
  - **PNG**, un caso di prova ciascuno: lato oltre 256 px; più di 32 KB; formato diverso da 8 bit RGB/RGBA; alfa diversa da 0 e 255; un colore fuori da `tavolozza.json`; un PNG che nessun modello cita.
  - `gioco/asset/modelli/tavolozza.json` esiste (colore e nome) e contiene i 6 colori di `base.png`; gli altri li aggiunge il Voxel artist.
  - `--correggi` toglie `source`, `path`, la cartella da `relative_path` e lo stato dell'editor, e riscrive il file in forma canonica (tabulazioni, LF, una voce per riga, chiavi in ordine alfabetico, numeri com'erano scritti). Non tocca geometria, nomi, uuid né PNG. Prova: lo stesso modello salvato dal server e da Blockbench desktop (file campione) diventa, a meno dei campi che solo uno dei due scrive, lo stesso testo; applicarlo due volte non cambia niente.
  - `base.bbmodel` passa la verifica. Il README dice quando lanciarla.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-060 · **Stato**: Da fare

### T-064 Animazioni dei personaggi dai modelli
- **Descrizione**: card proposta dall'Architetto e approvata dalla persona il 12/12/2026 («Sì, entrambe»). L'importatore legge le animazioni dei `.bbmodel` (`docs/ARCHITETTURA.md` §7.4 «Le animazioni») e il personaggio si anima mentre gioca. La esegue il Developer Godot (C#); le animazioni definitive le fa il Voxel artist nello stesso file, e qui bastano provvisorie.
- **Criteri di accettazione**:
  - `base_animazioni.bbmodel` contiene almeno fermo, cammina, attacca, muore; importato dà una `AnimationLibrary` con quei nomi e tracce sulle ossa, a 30 campioni al secondo. Un test di livello 1 confronta la posa a tre istanti con quella attesa; un'interpolazione diversa da lineare e a gradino, o una traccia di scala, è un errore che nomina animazione e osso.
  - Nella scena di prova il giocatore cammina quando si muove, sta fermo quando è fermo e attacca quando colpisce; lo stesso si vede sugli altri collegati (il loro attacco e la loro morte da quando l'ospite li manda: qui resta il punto d'ingresso). Movimento, collisione e danno non dipendono dall'animazione.
  - Nessuna animazione supera i limiti di piega di §7.4: al più 90° per una giuntura, 60° per il polso, 30° per `head`, 15° per `torso`. Un test di livello 1 lo controlla a ogni campione, anche sulla miscela in gioco.
  - Il personaggio cammina anche all'indietro e di lato, perché il corpo guarda dove guarda la camera (`docs/ARCHITETTURA.md` §7.3): all'indietro è la camminata al contrario, di lato c'è un'animazione per parte. Alla velocità del giocatore i passi di lato sarebbero troppo fitti: lì si girano verso il cammino le gambe e, con loro, tutto il bacino; busto e testa tornano verso la mira fin dove arrivano i limiti (§7.4; la persona, 12/12/2026, provate tre varianti, ha scelto quella in cui il bacino segue tutto il giro). Il ritmo dei passi segue la velocità, e il passaggio fra un'animazione e l'altra è graduale.
  - Senza un'arma indossata i colpi riusciti sono pugni, destro e sinistro a turno, e dopo una pausa di nuovo il destro; con un'arma è l'attacco di prima. Da fermi il pugno muove tutto il corpo, camminando le gambe restano della camminata; cliccando a ripetizione niente scatta. *(chiesto dalla persona il 12/12/2026)*
  - A vita zero il corpo resta dov'è caduto e com'è girato, anche per gli altri: niente movimento, mirino, vista frontale, colpi, pozioni né oggetti; la camera gli gira attorno. Se la vita torna sopra zero tutto riprende. *(chiesto dalla persona il 12/12/2026)*
  - **Collaudo della persona** (a occhio, in terza persona): camminando nelle otto direzioni i piedi non scivolano in modo evidente.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-062, T-067 · **Stato**: Da fare

### T-065 Moduli sui socket, tinta della specie e texture emissive
- **Descrizione**: card proposta dall'Architetto e approvata dalla persona il 12/12/2026 («Sì, entrambe»). Ciò che serve per derivare un personaggio dal corpo base coi moduli, la scelta già fatta dalla persona (moduli come nodi figli dell'osso). La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - Un solo componente `ModularRig` riceve l'elenco socket → modulo e monta ogni modulo sul suo `%socket_*`, sia nelle scene `visual` sia mentre si gioca; cambiare un modulo toglie il precedente. Un socket che non esiste è un errore che lo nomina.
  - La tinta è una mappa di colori esatti applicata alla texture al caricamento, anche ai moduli; un colore che non c'è nella texture è un errore.
  - Una texture il cui nome finisce in `_emissivo` dà un materiale emissivo.
  - I modelli `amb_*` hanno il materiale con filtro Nearest con mipmap, tutti gli altri Nearest senza (`docs/ARCHITETTURA.md` §7.4, A-35). Livello 2: un modello campione `amb_` e `base.bbmodel` hanno ognuno il filtro giusto, e un `amb_*.png` importato senza mipmap fa fallire il test nominando il file.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-060 · **Stato**: Da fare

### T-066 Gli oggetti a terra restano nel salvataggio
- **Descrizione**: gli oggetti lasciati a terra si ritrovano quando la partita si riapre (card approvata dalla persona il 12/12/2026, «Sì, aggiungila»). Oggi si perdono alla chiusura dell'ospite (`docs/ARCHITETTURA.md` §6.5).
- **Criteri di accettazione**:
  - Un oggetto lasciato a terra, chiusa e riaperta la partita, è nello stesso luogo e nello stesso punto, con la stessa quantità; vale da soli e in cooperativa, anche per chi entra dopo.
  - Chi decide e chi salva è l'ospite: un oggetto sta o in un inventario o a terra, mai in tutti e due, anche se il gioco si chiude di colpo fra un salvataggio e l'altro.
  - Lo schema del salvataggio sale di una versione, con la sua migrazione e il suo file campione; le partite di prima si aprono senza oggetti a terra.
  - Un oggetto a terra con un contenuto che non esiste più segue la regola dei contenuti mancanti già in uso per l'inventario.
  - Quali luoghi dimenticano gli oggetti a terra (per esempio un dungeon che si resetta) lo decide la card di quel luogo.
  - `docs/ARCHITETTURA.md` §6.5 e §8 aggiornate.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-008, T-010 · **Stato**: Da fare

## Terza persona

### T-067 Camera in terza persona e mirino, al posto dell'isometrica
- **Descrizione**: la camera definitiva, sopra la spalla, con cambio di lato (D-53, D-54, RF-100 … RF-102, RF-106; `docs/ARCHITETTURA.md` §7.3, §7.6, A-32, A-33, A-36). L'isometrica si toglie. Il corpo guarda sempre verso il mirino (PA-15, decisa con D-54). Si parte da un ramo nuovo nato da `develop`, **non** da `prova-camera`, dove le due viste convivono; dalla prova (commit b7859b3, sola lettura) si copia ciò che serve. Le voci delle Opzioni stanno qui. La esegue il Developer Godot (C#).
  - *Si tengono della prova*: il calcolo di posizione e collisione di `ThirdPersonCamera`, l'interpolazione fra i passi della fisica, la dissolvenza, il punto di mira, i valori della scena, i casi di `CameraCheck` e la stanza `test_interior.tscn` (col corridoio di 2 m, il caso peggiore), che resta il banco di prova della camera finché c'è `test_play.tscn`.
  - *Si buttano*: `CameraView`, il cambio di vista (V), la variante del corpo (C), `StartView`, i testi `camera.trial.*` e il loro riquadro, i gruppi `third_person_roof` e `camera_ignored`, il calcolo a parte del pavimento.
- **Criteri di accettazione**:
  - **Una vista sola**: in partita la camera è quella di §7.3, coi valori della tabella. `IsoCamera`, `Facing.ForGamepad`, lo sguardo verso il puntatore e le loro prove non ci sono più; cercando `IsoCamera` e `isometr` in `core/`, `gioco/` e `README.md` non si trova niente.
  - **Girare**: mouse e levetta destra girano la camera; l'inclinazione si ferma a −65° e +45°; avanti è dove guarda la camera, e indietro e di lato di conseguenza, con la stessa velocità di oggi. Passando da mouse a controller e viceversa si continua senza riavviare.
  - **La spalla**: Tab o il dorsale sinistro la cambiano in 0,3 s, senza scatto.
  - **Muri e soffitti** (livello 2): nella stanza e nel corridoio di prova, girando di 360° a ridosso di ogni muro e con l'inclinazione a −65°, 0° e +45°, la camera resta sempre dentro e sopra il pavimento. Un nemico, un altro giocatore, un oggetto a terra o un distruttibile fra camera e personaggio non la spostano. Gli strati `corpi` e `camera` hanno il nome in `project.godot`.
  - **La dissolvenza**: sotto 1,3 m dalla testa il corpo sfuma, sotto 0,7 m non si vede, e torna pieno allontanandosi; vale anche per i moduli e gli oggetti montati sui socket. Gli altri giocatori non sfumano.
  - **Il mirino e il colpo**: col nemico di prova sotto il mirino, entro portata e da tutte e due le spalle, l'attacco base lo prende; il corpo si gira subito verso la mira. Con un altro collegato fra il personaggio e il nemico il punto di mira resta sul nemico. Il calcolo dal punto di mira alla direzione (imbardata, inclinazione, caso sotto 0,3 m) è in Core, con prove di livello 1; `TargetFinder` riceve la direzione e non legge più lo sguardo del corpo. *(SNZ-101: un muro in mezzo ferma il colpo, da soli e in gruppo; chi sporge da uno spigolo si colpisce ancora; `docs/ARCHITETTURA.md` §7.6.)* *(SNZ-103: un bersaglio senza la capsula nel figlio `Collision` dà un errore che nomina la scena e non è colpibile, senza chiudere il gioco.)*
  - **Il puntatore** (livello 2): lo tocca solo `PointerControl`. In partita è preso; aprendo l'inventario o la creazione del personaggio, o perdendo il fuoco la finestra, è libero, il mirino sparisce e la camera non gira; chiudendo torna preso. Il clic che chiude la schermata o riprende la finestra non fa partire un colpo. Nei menu fuori partita è sempre libero. Finché non c'è T-069, Esc lo libera e un clic lo riprende.
  - **Vista frontale** (D-54, RF-106; la persona, 12/12/2026: «Per quanto riguarda la telecamera prevediamo semplicemente un tasto che ci gira la telecamera verso il fronte del player, per il resto l'omino guarda e si muove verso puntatore»): tenendo premuto V, o la levetta destra del controller (pressione), la camera è quella di sempre girata di mezzo giro attorno al personaggio: stessa distanza, altezza, inclinazione e scarto della spalla. Si vede il personaggio di fronte e, oltre lui, ciò che ha alle spalle. Ci arriva ruotando con dolcezza in 0,35 s, e al rilascio torna per la stessa strada alla vista di prima; per tutto il giro distanza, altezza e inclinazione non cambiano, e lasciando o ripremendo a metà riparte da dov'è (SNZ-91; la persona dopo averla provata, 12/12/2026: «Il movimento che fa la telecamera quando teniamo premuto V non mi piace molto, inoltre zoomma sul character chiudendo appunto la visione. consiglio di tenere la telecamente alla stessa alezza di sempre semplicemente è rivolta verso dietro»; e dopo aver provato il cambio immediato: «mi andava bene l'animazione che ruotava, semplicemente non andava bene l'altezza e lo zoom. ora come ora il cambio camera è troppo istantaneo»). Mentre il tasto è premuto il corpo non si gira, mouse e levetta fanno orbitare la camera come sempre, muri e soffitti la fermano anche a metà giro, il mirino sparisce finché la camera non è tornata, ma si colpisce lo stesso, davanti al personaggio: la mira è quella che si avrebbe senza il tasto, non il centro della vista girata, e il corpo non si gira per il colpo (SNZ-88; la persona, 12/12/2026: «quando siamo in telecamera diversa cliccando V dobbiamo comunque poter attaccare verso avanti»; prima non partiva nessun attacco); chi cammina va nella sua direzione di prima, coi comandi non invertiti. Gli altri giocatori non vedono cambiamenti. Aprendo una schermata o perdendo il fuoco finisce. Livello 2: ogni fotogramma del giro, il ritorno, l'inversione a metà, i muri, la direzione mandata in rete che non cambia, il colpo che prende il nemico davanti e non quello dietro, a ogni punto del giro.
  - **Opzioni**: sensibilità del mouse e della levetta (da 0,25 a 3), asse verticale invertito, spalla di partenza; valgono subito e restano alla riapertura. `settings.json` sale alla versione 3 con migrazione e campione. Lo schema dei comandi mostra le azioni nuove. Testi in italiano e inglese.
  - **Rete**: un altro giocatore si vede girato dove guarda la sua camera; nessun messaggio cambia e `protocolVersion` resta quello di oggi. `strumenti/test-sync` passa.
  - **Riga di misura**: coi comandi di prova accesi un tasto mostra fotogrammi al secondo, chiamate di disegno e primitive (§7.6); nel gioco esportato non c'è. Nel progetto MSAA 4×.
  - README aggiornato: comandi, scena di prova, niente più camera isometrica.
  - **Collaudo della persona** (a occhio): la vista è quella approvata nella prova; niente tremolii camminando e girando; il corridoio di 2 m si attraversa; le opzioni si sentono.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-004, T-018, T-062 · **Stato**: Da fare

### T-072 Impostazioni di grafica
- **Descrizione**: dalle Opzioni si alleggerisce la grafica finché il gioco va bene sul proprio PC (RF-105, RNF-09). Parole della persona, 12/12/2026: «prevediamo settings di grafica per sistemare le prestazioni, non so dirti quale computer è meno potente ne da quale base partire». La esegue il Developer Godot (C#).
- **Criteri di accettazione**:
  - Nelle Opzioni, voce «Grafica»: livello **Bassa**, **Media**, **Alta**; cambiando una singola voce il livello diventa «Personalizzata». *(SNZ-96: lo schermo intero non è di nessun livello, quindi resta scegliendone uno; «Mostra prestazioni» non cambia il livello.)*
  - Le singole voci: modalità a finestra o a schermo intero, sincronia verticale, limite di fotogrammi (30, 60, 120, nessuno), scala della risoluzione 3D (50-100 %; l'interfaccia resta nitida), ombre (spente, basse, alte), antialiasing (spento, 2×, 4×), distanza visibile (corta, media, lunga, con la nebbia che copre il taglio).
  - Un cambio vale subito, senza riavviare, sia dal menu principale sia da partita aperta, e resta alla riapertura. `settings.json` sale di una versione con migrazione e campione. Un valore sconosciuto o fuori limite torna a quello del livello, senza errori a schermo.
  - **Il livello di partenza**: al primo avvio si sceglie da sé dalla scheda video: Bassa con una integrata o sconosciuta, Media con una dedicata. Non si sceglie Alta da soli. Chi ha già un `settings.json` parte allo stesso modo.
  - **Mostra prestazioni**: una voce delle opzioni mostra i fotogrammi al secondo in un angolo, anche nel gioco esportato (la riga di misura completa di T-067 resta per i comandi di prova).
  - Le impostazioni sono del PC: non viaggiano in rete e non cambiano regole né ciò che l'ospite decide. Con la distanza corta un nemico entro la portata di un'arma a distanza si vede sempre.
  - I valori dei tre livelli stanno nei dati, non nel codice; un test di livello 1 li legge. Livello 2: ogni livello applicato cambia davvero ciò che dichiara.
  - Testi in italiano e inglese; tutto si regola anche col controller.
  - **Collaudo della persona** (a occhio): sul suo PC Alta tiene 60 fotogrammi nella scena di prova; passando a Bassa il gioco resta leggibile e i fotogrammi salgono. Quando un amico gioca, si leggono i suoi.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-007, T-067 · **Stato**: Da fare

### T-068 Mira e combattimento decisi dall'ospite
- **Descrizione**: oggi attacchi, pozioni ed esperienza di chi si unisce restano sul suo PC. Da qui li decide l'ospite, che riceve la **direzione della mira** (RF-101; `docs/ARCHITETTURA.md` §6.1, §7.6, A-33). Vale per la mischia di oggi e prepara la direzione con l'altezza che userà il proiettile di T-020. La esegue il Developer rete.
- **Criteri di accettazione**:
  - La richiesta porta abilità, numero progressivo, imbardata e inclinazione; l'ospite controlla classe, livello, ricarica, vita e che i numeri siano finiti, parte dall'ultima posizione buona della pedina e trova i bersagli con le stesse forme di chi gioca da solo. Una richiesta che non passa non cambia niente, e il client riceve il no.
  - Con un ospite e due client (livello 3): il nemico di prova è uno solo e tutti ne vedono la stessa vita; colpito da un client perde vita per tutti, muore una volta sola, e l'esperienza arriva a ogni giocatore vicino una volta sola.
  - Due client che danno insieme l'ultimo colpo: una sola morte, un solo `EnemyKilled`.
  - Il client vede subito il gesto e la ricarica; la vita di chiunque cambia solo quando lo dice l'ospite. Con 150 ms di ritardo simulato andata e ritorno un nemico fermo a portata si colpisce sempre, e la portata della mischia di un client è più lunga di `combat.remoteReachTolerance` (parametro nuovo, provvisorio 0,5 m).
  - Vita, livello ed esperienza di chi si unisce li tiene l'ospite: un rapporto del client che li alza non vale. La pozione segue l'ordine di §6.5 (A-37): l'ospite la toglie e cura nello stesso passo, e nessuna caduta la raddoppia o la perde.
  - Nessun colpo toglie vita a un compagno (D-37). Chi è protetto al rientro in un dungeon non perde vita (D-42).
  - Da soli tutto resta com'è, con lo stesso codice e senza messaggi. `protocolVersion` sale, e §6.1, §6.5 e il README lo dicono.
- **Com'è fatto** (SNZ-92): `docs/ARCHITETTURA.md` §6.1 («Com'è fatto») e §6.5 (la pozione); la prova a più processi è `strumenti/test-combattimento`. Restano ad altre card: quali luoghi sono dungeon, per la protezione (T-041); i nemici veri, che nascono come il nemico di prova (T-021); la rinascita (T-042).
- **Area**: Rete · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-010, T-011, T-018, T-067 · **Stato**: Da fare

### T-069 Menu in partita
- **Descrizione**: col puntatore catturato serve un modo di riaverlo e di uscire (RF-103; `docs/ARCHITETTURA.md` §7.3, A-36).
- **Criteri di accettazione**:
  - Esc, o Start sul controller, apre il menu; Esc, Start o «Riprendi» lo chiude. Se è aperta un'altra schermata, Esc chiude quella e il menu non si apre.
  - Voci: Riprendi, Opzioni (la stessa schermata del menu principale, e al ritorno si è di nuovo qui), Codice d'invito (solo per chi ospita, con «Copia»), Torna al menu principale, Esci dal gioco. Si usa col mouse e col solo controller.
  - «Torna al menu principale» ed «Esci dal gioco» salvano prima; a chi ospita con qualcuno collegato chiedono conferma dicendo che la partita si chiude per tutti (RF-06).
  - In «Nuova partita» e «Continua» il menu ferma il gioco (tempo, nemici, ricariche) e chiudendolo riprende da lì; in una partita ospitata o unita non ferma niente, e il personaggio resta fermo dov'è ma si può colpire. Un test di livello 2 prova i due casi.
  - Col menu aperto il puntatore è libero, il mirino nascosto, e nessun tasto muove, gira o fa colpire; il clic su «Riprendi» non è un colpo.
  - Se il salvataggio non riesce il menu lo dice e chiede se uscire lo stesso; la X della finestra salva allo stesso modo, senza chiedere niente (SNZ-93).
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-007, T-009, T-067 · **Stato**: Da fare

### T-070 Indicatori di ciò che è fuori schermo
- **Descrizione**: in terza persona non si vede chi arriva da dietro né dove sono i compagni (RF-104). Un componente solo, che riceve una direzione o un punto del mondo e un tipo di segno. Com'è fatto: `docs/ARCHITETTURA.md` §7.3 (SNZ-94).
- **Criteri di accettazione**:
  - Sopra un compagno inquadrato si leggono il nome e una barra della vita, anche dietro un muro. Uno **dello stesso luogo** fuori dall'inquadratura ha un segno sul bordo dello schermo, dalla sua parte, con nome e distanza in metri; alle spalle il segno sta in basso. Uno in un altro luogo non ha segno (lo dice l'HUD, T-017).
  - Un colpo subito mostra per circa un secondo un arco attorno al mirino dalla parte da cui arriva, e l'arco segue la camera che gira; due colpi da parti diverse ne mostrano due. Alle spalle è ben diverso da davanti.
  - Il componente accetta anche «sta per colpire»: un segno d'avviso per chi attacca da fuori schermo. Qui lo provano i comandi di prova; lo accende il Goblin (T-021).
  - Nessun segno copre il mirino (un cerchio libero di 120 pixel di diametro a 1080 righe) né sta sotto un riquadro dell'HUD. Ogni segno si distingue anche senza il colore, per forma.
  - Livello 2: con la camera in quattro direzioni e un compagno fermo, il segno è dalla parte giusta, e sparisce quando il compagno entra nell'inquadratura. Con una schermata aperta i segni non si vedono.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-067, T-068 · **Stato**: Da fare

### T-071 Giunture a filo nel modello base
- **Descrizione**: nel modello base ogni `giunto_*` era un cubo più stretto dei pezzi, nascosto dentro di loro: a riposo si vedeva una strozzatura, piegato uno scalino. La persona, dopo aver visto la figura che si piega (12/12/2026): «confermo il non essere buchi ma dobbiamo aggiornare il modello rendendole seamless rispetto al braccio, non deve esserci dislivello cosi sembra veramente una giuntura». Cambiano solo `base.bbmodel` e `base.png`; l'importatore resta com'è. La esegue il Voxel artist.
- **Criteri di accettazione**:
  - A riposo braccia e gambe sono continue: nessuna strozzatura, scalino o fessura a gomiti, polsi e ginocchia. Altezza e misure esterne del corpo, pivot, ossa e locator non cambiano.
  - Anche la texture è continua: nessuna fascia scura o chiara fra pezzo e giunto, texel alla stessa densità, solo colori di `tavolozza.json`.
  - Piegati fino a 90° (gomito in avanti, ginocchio all'indietro) pezzi e giunto restano a filo lungo tutto il bordo: nessun buco, nessuno scalino, nessun pezzo rigido che sporge o si compenetra, nessuno sfarfallio. Una stiratura moderata della texture sul lato esterno è accettata.
  - `strumenti/verifica_modelli` non trova problemi, e passano `import`, `test-core`, `format` e `test-game`.
  - **Collaudo della persona** (a occhio): nella scena di prova, guardando da vicino la figura che si piega, gomiti e ginocchia sembrano un arto solo, fermi e in movimento. Confronto prima e dopo: `mockups/proposte/giunture-a-filo.png`.
- **Area**: Asset · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-062, T-063 · **Stato**: Da fare

## Cooperativa online

### T-059 Prova tecnica della rete
- **Descrizione**: prova a tempo, **al più una sessione**, prima che le card di Rete diano per acquisito il modello di `docs/ARCHITETTURA.md` §6 (D-44, D-45): un ospite e due client senza finestra sulla stessa macchina, due luoghi, repliche filtrate per luogo, codice d'invito, misura della latenza in locale (§6.7). Conferma o corregge i punti [da verificare] della rete. Non è una funzionalità del gioco: il suo prodotto è la prova che gira e l'esito scritto.
- **Criteri di accettazione**:
  - Un comando documentato nel README avvia, sulla stessa macchina e senza aprire finestre, un ospite e due client; i due client si collegano all'ospite e l'ospite registra 2 giocatori collegati.
  - L'ospite produce un codice d'invito; decodificato, il codice restituisce lo stesso indirizzo e la stessa porta da cui l'ospite ascolta, e un client si collega usando solo quel codice.
  - Un client si collega anche con un indirizzo `ip:porta` scritto a mano, senza codice (il caso della rete privata virtuale di ripiego, D-44).
  - L'ospite tenta l'apertura della porta col router (UPnP) e scrive l'esito (riuscita, o fallimento col motivo); un fallimento non blocca il collegamento in locale.
  - Con il client 1 nel luogo A e il client 2 nel luogo B, ognuno riceve solo le entità del proprio luogo: un'entità creata o tolta nel luogo A compare o sparisce per il client 1 e mai per il client 2 (il punto [da verificare] di ARCHITETTURA §6.4, comparsa e sparizione comprese).
  - Quando il client 2 passa dal luogo B al luogo A, comincia a ricevere le entità di A e smette di ricevere quelle di B.
  - La prova misura il tempo di andata e ritorno fra ospite e client in locale su almeno 100 scambi e ne scrive media e massimo.
  - Il primo messaggio del client (ingresso, `docs/ARCHITETTURA.md` §6.5) porta `protocolVersion` e `contentHash`. Un client avviato con un `protocolVersion` diverso è rifiutato con «Versione diversa»; uno con lo stesso `protocolVersion` e un `contentHash` diverso con «Dati di gioco diversi»; in entrambi i casi l'ospite non lo conta fra i collegati. Qui il `contentHash` può essere un valore di prova passato all'avvio: il calcolo vero è di T-061.
  - Sulla card, l'esito scritto dice per ogni punto [da verificare] di rete di `docs/ARCHITETTURA.md` se è confermato o corretto (e come), e la versione di Godot e dell'SDK .NET usate; se la sessione finisce prima, dice quali punti restano non verificati.
- **Area**: Strumenti/Rete · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-001 · **Stato**: Da fare

### T-009 Ospitare e unirsi a una partita
- **Descrizione**: un membro apre una partita online e gli altri entrano, fino a 4 giocatori (RF-02, RF-03), con il collegamento diretto e il codice d'invito (D-44); il modello è quello confermato dalla prova tecnica T-059.
- **Criteri di accettazione**:
  - "Ospita" apre la partita scelta e mostra un codice d'invito che si può copiare.
  - Con quel codice, da un altro PC, "Unisciti" porta il giocatore nella partita.
  - "Unisciti" accetta anche l'indirizzo dell'ospite scritto a mano (rete privata virtuale di ripiego) e con quello porta il giocatore nella partita.
  - Se l'apertura automatica della porta col router non riesce, "Ospita" lo dice e indica la guida al ripiego con la rete privata virtuale.
  - Con 4 giocatori dentro, un quinto riceve il messaggio "Partita piena" e resta nel menu.
  - Si può ospitare e giocare anche da soli, senza nessun altro collegato.
  - All'ingresso il client manda versione del gioco, `protocolVersion` e `contentHash` (calcolato da T-061 sui dati del suo gioco); l'ospite controlla nell'ordine: versione del gioco o `protocolVersion` diversi → «Versione diversa»; `contentHash` diverso → «Dati di gioco diversi» (D-51, RF-08); poi «Partita piena». Chi è rifiutato resta nel menu col messaggio, e la partita dell'ospite non cambia.
  - Prova: due copie del gioco con lo stesso codice e un solo valore diverso in un file di `gioco/dati/` (es. il prezzo di un oggetto) non si collegano, e chi entra vede «Dati di gioco diversi»; cambiando solo la tabella dei testi si collegano.
- **Area**: Rete · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-004, T-007, T-008, T-059 · **Stato**: Da fare

### T-010 Sincronizzazione fra i partecipanti
- **Descrizione**: ciò che succede nella partita lo vedono tutti allo stesso modo: movimenti, attacchi, nemici, oggetti a terra.
- **Criteri di accettazione**:
  - Con 2 PC collegati, i due personaggi si vedono muovere a vicenda entro mezzo secondo, in una rete domestica normale.
  - Un nemico ucciso da un giocatore sparisce per tutti; un oggetto raccolto da uno sparisce da terra per tutti.
  - Un oggetto non può essere raccolto da due giocatori insieme: lo prende uno solo.
  - Con 4 giocatori collegati per 30 minuti non compaiono differenze fra i PC nella posizione dei nemici o negli oggetti a terra.
- **Area**: Rete · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-009 · **Stato**: Da fare

### T-011 Entrare e uscire durante la sessione
- **Descrizione**: si gioca con chi c'è; ciascuno ritrova il proprio personaggio (RF-03, RF-04, RF-06).
- **Criteri di accettazione**:
  - Un membro che si unisce per la prima volta crea il suo personaggio (T-013); le volte dopo ritrova il suo, con inventario e livello.
  - Un membro non può prendere il personaggio di un altro.
  - Chi crea il personaggio compare al campo base. Chi rientra compare nell'ultimo punto in cui era (luogo e coordinate), e lì lo vedono anche gli altri; vale anche per l'ospite e per chi gioca da solo con «Continua» (D-42, cambiata dalla persona il 12/12/2026).
  - Un giocatore che esce sparisce dal mondo per gli altri e il suo personaggio è salvato come l'ha lasciato, dov'era.
  - Se l'ultimo punto è in un dungeon, al rientro non subisce danni per i secondi di `dungeon.returnProtectionSeconds`.
  - Se l'ultimo punto non è più valido (il luogo non c'è, le coordinate non sono numeri finiti), si ricomincia dal campo base, senza errori.
  - Se l'ospite si disconnette, gli altri tornano al menu con il messaggio "L'ospite ha lasciato la partita".
- **Area**: Rete · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-010, T-013 · **Stato**: Da fare

### T-012 Copia condivisa della partita e cambio di ospite
- **Descrizione**: qualunque membro può ospitare la stessa partita (D-24): la copia viaggia ai presenti a ogni salvataggio (D-34).
- **Criteri di accettazione**:
  - A ogni salvataggio automatico, ogni membro collegato riceve la copia aggiornata della partita, che compare nel suo "Continua".
  - Dopo una sessione ospitata da A con B presente, B può ospitare la stessa partita dal suo PC e A vi si unisce ritrovando tutto com'era.
  - Se un membro si unisce con una copia più recente (giorno di gioco più avanti) di quella dell'ospite, entrambi vedono un avviso che lo dice prima che l'ingresso sia completato.
  - La copia che arriva a un client non contiene il `memberId` degli altri giocatori (né in `members` né in `characters`; decisione della persona del 18/12/2026 su SNZ-305, D-1, e SNZ-306): li tengono solo l'ospite e il server. La guardia di `test-membri` resta verde.
- **Area**: Rete · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-011 · **Stato**: Da fare

## Personaggio

### T-013 Creazione del personaggio
- **Descrizione**: la schermata con cui un membro crea il personaggio: nome, razza, classe, job (RF-10, RF-11). Classe e job fissi (D-27, D-35, D-36).
- **Criteri di accettazione**:
  - Si sceglie un nome (da 1 a 16 caratteri), la razza (una sola nella MVP, già selezionata), una delle 2 classi e uno dei 2 job (Fabbro, Alchimista).
  - Per ogni classe e job la schermata mostra una descrizione di una o due righe.
  - Con il nome vuoto il pulsante "Crea" è disattivato.
  - Dopo la creazione classe e job non si cambiano più.
  - Due membri della stessa partita possono scegliere la stessa classe e lo stesso job.
  - Razze, classi e job offerti sono quelli dei registri (`razze.json`, `classi.json`, `job.json`, T-061), nell'ordine dei file; nomi e descrizioni vengono dalle chiavi ricavate (`class.<id>.name`, `class.<id>.desc`…, T-003). Nessun elenco di razze, classi o job è scritto nel codice o nella scena.
  - Prova: aggiungendo una classe di prova a `classi.json` (con i suoi testi) e riavviando, la classe compare nella schermata senza toccare il codice.
  - Il personaggio salva razza, classe e job come ID (`race`, `characterClass`, `job`).
- **L'aspetto (SNZ-121)**: nella stessa schermata si scelgono pelle, capelli, parte sopra, parte sotto, scarpe e i loro colori, col
  personaggio in 3D che cambia subito e si gira, e «A caso». L'aspetto si salva e in gruppo lo vedono tutti; le voci vengono da
  `vestiti.json` e `tinte.json` (`docs/ARCHITETTURA.md` §7.4). La prima serie (SNZ-120): camicia,
  tunica e gilet di cuoio; pantaloni, brache con le fasce e gonnellino; scarpe basse e stivali alti; capelli corti, lunghi, con la treccia o niente.
  Altre capigliature (SNZ-145): caschetto, ricci, coda alta, chignon, due trecce, dreadlock, cresta, rasati,
  ciuffo di lato, all'indietro, mossi, mezza coda e a corona. I capelli lunghi (treccia, due trecce, coda alta, lunghi, mezza coda, dreadlock) cadono e si
  appoggiano al corpo: restano indietro correndo, saltando e scattando, senza entrare nel busto (`docs/ARCHITETTURA.md` §7.4 «I capelli lunghi cadono»).
  Coi pezzi della classe (SNZ-153) si appoggiano anche a faretra, spallacci e armatura, con le forme che la scena della classe dichiara («I capelli e i pezzi della classe»).
- **Nuova partita in due passi (SNZ-195)**: prima il salvataggio (il nome della partita, con un nome proposto), poi la schermata del
  personaggio a tutto schermo, col personaggio grande e le schede Razza e classe, Corpo e viso, Capelli, Vestiti. Razze, classi e job
  sono riquadri cliccabili col nome e una riga di descrizione (anche la razza, `race.<id>.desc`), tutti della stessa misura, uno accanto
  all'altro senza sovrapporsi a nessuna risoluzione; capelli, barbe, facce e vestiti sono riquadri con l'anteprima 3D del pezzo addosso
  al personaggio, coi colori scelti; i colori sono campioni della tavolozza, quello scelto premuto. LB e RB (Q ed E) cambiano scheda; «Indietro» torna al salvataggio e annullare non scrive niente. Chi si unisce
  usa la stessa schermata, senza il salvataggio (`docs/ARCHITETTURA.md` §7.3 «Nuova partita»).
- **Le armi si estraggono solo in combattimento** (card «Armi riposte»): la spada sta nel fodero, scudo e arco sulla schiena; escono colpendo, colpiti o presi di mira, e si ripongono dopo 8 s. X, o croce in giù, le
  estrae e le ripone. L'arciere le estrae solo col tasto, finché non ha il suo tiro (T-020). Resta a T-021 dire chi è preso di mira (`PlayerCombat.Targeted`) (`docs/ARCHITETTURA.md` §7.4 «Le armi riposte»).
- **I colpi e l'estrazione della spada**: tre colpi diversi in fila, uno per clic, con la scia della lama; quando arriva, schegge a cubetti, una fermata breve e un piccolo colpo di camera. La spada esce ed entra nel fodero lungo la lama, e colpendo
  ad arma riposta la si estrae tagliando. Danni, portata e ricarica non cambiano (`docs/ARCHITETTURA.md` §7.4 «Il colpo con l'arma»).
- **Barbe e baffi (SNZ-151)**: accanto ai capelli si sceglie anche la barba, abbinabile a ogni capigliatura e del loro colore: nessuna, corta, piena, lunga,
  intrecciata, a due punte, pizzetto, baffi folti e all'insù. Quelle lunghe cadono e si appoggiano al petto (`docs/ARCHITETTURA.md` §7.4 «Barbe e baffi»).
- **La faccia (SNZ-147)**: si scelgono anche la forma e il colore degli occhi. Le espressioni vengono da `espressioni.json`: da codice o da un'animazione
  si dice quale, per quanto e dove guardare; il battito, il dolore e gli occhi chiusi da morti vengono da soli, e in gruppo si vedono uguali
  (`docs/ARCHITETTURA.md` §7.4 «La faccia»). Mercanti e goblin hanno la loro (SNZ-150).
- **La faccia cambia con le azioni (SNZ-152)**: colpo, scatto, salto di corsa, caduta alta, pozione, raccolta e poca vita, da `azioni_faccia.json`; in gruppo
  si vede uguale senza messaggi in più. Comprare, bauli, dormire e gli oggetti rari si aggiungono con le loro card.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-007, T-008, T-061 · **Stato**: Da fare

### T-014 Esperienza, livello e statistiche

> **Superata il 18/12/2026** (D-90): niente esperienza né livello; ND-05 li toglie.
- **Descrizione**: il personaggio cresce combattendo (RF-12).
- **Criteri di accettazione**:
  - Uccidere un nemico dà esperienza a tutti i giocatori vicini (entro la distanza del parametro), nella quantità del parametro.
  - Raggiunta l'esperienza della soglia, il personaggio sale di livello: vita massima e danno aumentano dei valori del parametro, e compare un avviso "Livello N".
  - Livello ed esperienza restano dopo il salvataggio e dopo la morte (T-042).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-013 · **Stato**: Da fare

### T-015 Inventario ed equipaggiamento
- **Descrizione**: ogni personaggio ha il suo inventario e il suo equipaggiamento (D-25, RF-13).
- **Criteri di accettazione**:
  - L'inventario ha il numero di posti del parametro; gli oggetti uguali impilabili (materiali, pozioni) occupano un posto fino al massimo del parametro.
  - Con l'inventario pieno un oggetto non si raccoglie e compare "Inventario pieno".
  - Si possono indossare un'arma e un'armatura; l'arma cambia il danno, l'armatura riduce il danno subito, secondo i parametri dell'oggetto.
  - Un'arma di una classe diversa dalla propria non si indossa e compare "Non adatta alla tua classe".
  - Un oggetto si può lasciare a terra o dare a un compagno vicino.
  - Gli oggetti sono definizioni di `oggetti.json` (T-061): tipo, impilabile, valori; la classe che può indossare un'arma è un campo della definizione (i `tags` della classe, es. `melee`/`ranged`), non un ramo del codice sulla classe.
  - L'inventario del personaggio implementa `IItemContainer` (`docs/ARCHITETTURA.md` §11.3), in `Core/Rules/Inventory`; aggiungere, togliere, dare e lasciare a terra lavorano su `IItemContainer`, non sul personaggio. Un test di livello 1 sposta oggetti fra due contenitori diversi (inventario e un contenitore di prova) con la stessa regola dei posti e delle pile.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-013, T-061 · **Stato**: Da fare

### SNZ-198 L'inventario a griglia, con oggetti di più misure
- **Descrizione**: la persona, 16/12/2026: «l'inventario deve essere una griglia dove posso organizzare gli spazi, alcuni oggetti 2x1 altri 1x1 altri
  2x2». Gli oggetti hanno forma fissa e non si ruotano; gli oggetti uguali si impilano in un riquadro fino a un massimo per oggetto. La schermata
  nello stile Forgia è SNZ-81.
- **Criteri di accettazione**:
  - L'inventario è una griglia di larghezza × altezza dai parametri; ogni oggetto ha nei dati (`oggetti.json`) la sua misura in celle e il massimo della pila.
  - Un oggetto occupa sempre le sue celle a forma fissa; si mette e si sposta solo dove le celle sono libere; una pila dello stesso oggetto accoglie fino al massimo, il resto va in un'altra cella libera o resta dov'era.
  - Raccogliere, comprare, prendere da un corpo, ricevere da un compagno mettono l'oggetto nella prima posizione libera dove entra; se non entra da nessuna parte non si prende.
  - Equipaggiamento, cintura delle pozioni e scambi restano come oggi, con la nuova griglia.
  - In partita decide l'ospite: un client che chiede di mettere un oggetto dove non entra o su celle occupate viene respinto.
  - Il salvataggio passa a una versione nuova con la migrazione dalla v7; quelli che non entrano restano in una pila a terra al campo base.
- **Come è fatta (SNZ-198)**: griglia 8 × 5 (`inventory.width`, `inventory.height`); spada 1×2, arco 2×1, armatura di cuoio 2×2, minerale 1×1 fino
  a 20, pozione 1×1 fino a 10, monete 1×1 fino a 999 (`oggetti.json`: `width`, `height`, `maxStack`). Regole in `Core/Rules/Inventory`
  (`CharacterInventory` a griglia, `ItemRules.Arrange`) e `Common/CellGrid`; salvataggio 8 e protocollo 22 (`docs/ARCHITETTURA.md` §6.5 «La griglia», §8.2).
- **Area**: Gameplay · **Priorità**: Alta · **Stato**: In revisione

### T-016 Schermata di inventario ed equipaggiamento
- **Descrizione**: la schermata dove il giocatore vede e sistema i suoi oggetti.
- **Criteri di accettazione**:
  - Si apre e si chiude con un tasto e con un pulsante del controller; mostra inventario, arma, armatura, livello e statistiche.
  - Ogni oggetto mostra nome, descrizione e valori (danno, difesa, cura).
  - Da qui si indossa, si toglie, si lascia a terra e si dà a un compagno vicino (se non ce n'è, la voce è disattivata).
  - Con la schermata aperta il gioco non si ferma per gli altri giocatori.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-015 · **Stato**: Da fare

### T-017 HUD

> **Cambiata il 18/12/2026**: al posto di esperienza e livello, la classe della run e i suoi punti
> (`docs/NUOVA_DIREZIONE.md` §2.4).
- **Descrizione**: le informazioni sempre a schermo.
- **Criteri di accettazione**:
  - Si vedono: vita, esperienza e livello, le abilità con il tempo di ricarica che scorre, le pozioni sul tasto rapido col loro numero, le monete, il giorno e l'ora.
  - Si vedono il nome e la vita di ogni compagno collegato.
  - Un'abilità in ricarica appare diversa da una pronta e mostra i secondi che mancano.
  - Il centro dello schermo resta libero: il mirino è di T-067, i segni attorno e sopra i compagni sono di T-070, e i riquadri dell'HUD stanno lungo i bordi, nel gruppo `hud_box` (SNZ-94): i segni gli girano attorno.
  - Di un compagno in un altro luogo si legge quale luogo.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-014, T-018, T-067 · **Stato**: Da fare

### SNZ-194 Tre direzioni per l'interfaccia, viste nel gioco
- **Descrizione**: la persona ha scartato la guida «Lanterna» (16/12/2026, «Ripartiamo da zero»): tre direzioni diverse dell'interfaccia,
  da guardare nel gioco prima di sceglierne una. Le card SNZ-75…83 aspettano la scelta.
- **Criteri di accettazione**:
  - Tre direzioni distinte, ognuna con un nome e due righe di intento: «Forgia» (ferro battuto e brace, Cinzel e Alegreya Sans),
    «Runa» (ossidiana inclinata e luce fredda, JetBrains Mono e Alegreya Sans), «Blocco» (blocchi della tavolozza voxel, Pixelify Sans).
  - Ognuna sulle stesse schermate campione: menu principale, HUD in partita (vita, resistenza, abilità, mirino, segni dei compagni) e
    inventario con la sezione finta di un corpo.
  - Coi comandi di prova il tasto T passa dall'interfaccia di oggi ad A, B, C e di nuovo a quella di oggi, senza riavviare.
  - Col solo controller e a 1280×720, 1920×1080 e 2560×1440 senza tagli (`strumenti/test-interfaccia`).
  - Nessun dato né regola del gioco toccati; spenta, le schermate sono quelle di prima.
  - Le catture delle tre direzioni in `build/da-guardare/interfaccia/` (`test-interfaccia -Catture`); la persona sceglie.
- **Esito**: la persona ha scelto «Forgia» (16/12/2026); la portano nel gioco SNZ-75 e le schermate SNZ-76…83, B e C si tolgono.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: — · **Stato**: In review

### SNZ-75 Il tema «Forgia» per tutto il gioco, caratteri e impostazioni dello schermo
- **Descrizione**: la direzione «Forgia» di SNZ-194 smette di essere una prova col tasto T e diventa il tema del gioco, su tutte
  le schermate di oggi. L'inventario prende solo lo stile: diventa una griglia con le icone in SNZ-81.
- **Criteri di accettazione**:
  - Il tema Forgia è il tema del progetto (project.godot), in un file di testo sotto gioco/; le direzioni B e C e il tasto T si tolgono.
  - Schermo di base 1920 × 1080, canvas_items, expand; a 1280 × 720 e a 2560 × 1440 la UI scala senza tagli (`test-interfaccia`).
  - Cinzel, Alegreya Sans, JetBrains Mono e Pixelify Sans in gioco/asset/font/, ognuno con OFL.txt; nessun testo sotto 24 px a 1080p.
  - Pulsanti con gli stati normale, focus, premuto, disattivato, sopra; il focus color brace si vede col controller; anche
    OptionButton, CheckBox, schede e campi di testo hanno lo stile Forgia.
  - Nelle scene di scenes/ui e scenes/boot non restano theme_override_colors né theme_override_font_sizes (test di livello 2).
  - La persona guarda tutte le schermate di oggi nello stile e approva.
- **Note**: la creazione del personaggio (`character_creation.tscn`, `appearance_picker.tscn`) la rifà SNZ-195 e prende lo stile dopo.
  Con lo schermo di base a 1920 × 1080 le prove di livello 2 che misuravano su 1152 × 648 misurano su 1920 × 1080, e quelle che
  cliccano nella finestra headless di 64 pixel portano il punto nell'interfaccia scalata; la pagina della grafica lega le righe
  per la croce, perché un interruttore corto non resti saltato.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: SNZ-194 · **Stato**: In review

## Combattimento

### T-018 Combattimento di base e pozioni
- **Descrizione**: attacco base, danno, vita e pozioni (RF-20, RF-21, RF-22).
- **Criteri di accettazione**:
  - L'attacco base (clic sinistro / un pulsante del controller) colpisce nella direzione in cui guarda il personaggio e toglie vita ai nemici colpiti.
  - Un nemico a vita zero muore e sparisce dopo l'animazione.
  - I colpi dei giocatori non feriscono i compagni (D-37).
  - Il tasto rapido della pozione cura della quantità del parametro e consuma una pozione; senza pozioni non succede niente e il tasto appare disattivato nell'HUD.
  - Un colpo subito mostra un segnale visibile sul personaggio colpito.
  - Personaggi e nemici hanno gli stessi componenti di combattimento in Core (`Stats`, `Health`, `AbilitySlots`, `ActiveEffects`, E-2); un test di livello 1 verifica la formula `(base + Σ Add) × (1 + Σ Multiply)` con modificatori da almeno due fonti (es. classe ed equipaggiamento).
  - Le abilità sono definizioni di `abilita.json` (bersaglio, `cooldownSeconds`, `effects`); gli effetti `damage`, `heal` e `modifier` (a tempo) hanno ciascuno il suo gestore registrato in `SimulationBuilder` e un test di livello 1. La pozione cura con l'effetto `heal`.
  - Prova: un'abilità di prova scritta solo in `abilita.json`, con effetti esistenti, funziona senza codice nuovo (test di livello 1 su `AbilityService.Use`).
  - Un nemico che muore pubblica l'evento `EnemyKilled`; un giocatore che muore pubblica `PlayerKilled` con chi l'ha ucciso (T-061). Il combattimento non chiama direttamente esperienza, evoluzione o bottino: reagiscono agli eventi.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-004, T-015, T-061 · **Stato**: Da fare

### T-019 Classe da mischia

> **Cambiata il 18/12/2026**: la seconda abilità si sblocca nell'albero, non a un livello (`docs/NUOVA_DIREZIONE.md` §2.5).
- **Descrizione**: la prima classe della MVP, da corpo a corpo, con 2 abilità con tempo di ricarica (RF-20). Nome e abilità precise li fissa il Game designer (D-46); qui i vincoli.
- **Criteri di accettazione**:
  - La classe ha 2 abilità, su due tasti e due pulsanti del controller; almeno una colpisce più nemici vicini insieme.
  - Usata un'abilità, non si può riusare finché non scade il suo tempo di ricarica (parametro).
  - Le abilità si sbloccano ai livelli del parametro (al più tardi una al livello 1) e restano dopo la morte.
  - La classe è una voce di `classi.json` con modificatori, `tags` (almeno `melee`) e l'elenco delle abilità col livello di sblocco; le abilità stanno in `abilita.json` e usano effetti registrati (T-018). Un effetto nuovo che servisse (es. `knockback`) ha il suo record, il suo gestore registrato in `SimulationBuilder` e un test di livello 1.
  - Nessun ramo del codice dipende dall'ID della classe o delle abilità (E-1): cercando quegli ID nei sorgenti C# fuori dai test non se ne trova nessuno.
  - Le abilità vanno verso il mirino e le decide l'ospite (T-068, `docs/ARCHITETTURA.md` §7.6); i loro tasti non usano quelli della camera (Tab, dorsale sinistro, V, croce direzionale in giù, levetta destra) né quelli per accovacciarsi (Ctrl, pressione della levetta destra).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-018, T-068 · **Stato**: Da fare

### T-020 Classe a distanza
- **Descrizione**: la seconda classe della MVP, che attacca da lontano, con 2 abilità con tempo di ricarica.
- **Criteri di accettazione**:
  - L'attacco base è un proiettile che va verso il **punto sotto il mirino, altezza compresa** (`docs/ARCHITETTURA.md` §7.6, A-33): parte dal personaggio, vola dritto, si ferma sul primo muro, pavimento o nemico o alla sua portata, e attraversa i compagni. Prova: da tutte e due le spalle colpisce un bersaglio a 3, 10 e 25 m, e uno più in alto o più in basso del personaggio.
  - Se fra il personaggio e il punto di mira c'è un muro che la camera, stando di lato, non vede, il mirino cambia forma.
  - Il proiettile lo crea e lo muove l'ospite, con la direzione della richiesta (T-068); tutti lo vedono partire e fermarsi.
  - La classe ha 2 abilità; almeno una aiuta a prendere distanza o a controllare i nemici (es. un salto indietro, un rallentamento).
  - Tempi di ricarica e sblocco come in T-019.
  - La classe è una voce di `classi.json` con modificatori, `tags` (almeno `ranged`) e l'elenco delle abilità col livello di sblocco; le abilità stanno in `abilita.json` con effetti registrati (T-018); un effetto nuovo (es. `dash`) ha record, gestore registrato e test di livello 1; la forma `projectile` del bersaglio sta in `gioco/src/Gameplay/Targeting`, con un test di livello 2.
  - Come in T-019, nessun ramo del codice dipende dall'ID della classe o delle abilità (E-1).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-018, T-068 · **Stato**: in parte fatta
- **Fatto il tiro (SNZ-20, 15/12/2026)**: l'attacco base dell'arciere è `arrow_shot`, con la forma `projectile`: si tiene premuto per mirare e tendere,
  si rilascia per tirare; la freccia cade per il suo peso (scelta della persona: non vola dritta), si pianta dove arriva e toglie vita al primo
  nemico che tocca, una volta. I proiettili sono dati, `gioco/dati/proiettili.json` (`docs/ARCHITETTURA.md` §7.6 «I proiettili», §11.6): un kunai
  o uno shuriken sono una voce e un aspetto. Il colpo lo decide l'ospite, che fa partire la freccia dalla pedina e la vede. In rete (`protocolVersion` 19) la richiesta
  porta la carica, che l'ospite tiene fra 0 e 1, e l'annuncio la mira e la carica: gli altri client vedono partire la freccia dalla pedina di chi
  tira (prova: `test-membri`). **Restano**: la posa da arciere degli altri (oggi vedono il gesto e la freccia); il mirino che cambia
  forma dietro un muro; le 2 abilità; la prova da tutte e due le spalle a 3, 10 e 25 m.

### T-021 Il Goblin: comportamento e bottino
- **Descrizione**: il nemico della MVP, nella regione e nel dungeon.
- **Criteri di accettazione**:
  - Fermo o di pattuglia, il Goblin si accorge di un giocatore entro la distanza del parametro, lo insegue e lo attacca.
  - Se il giocatore si allontana oltre la distanza di rinuncia, il Goblin torna al suo posto.
  - Ucciso, il Goblin lascia a terra il bottino della sua tabella (monete e/o materiali), con le probabilità del parametro.
  - Il Goblin ricorda chi ha ucciso (serve a T-045 e T-046).
  - Il Goblin è una voce di `specie.json`: lo stadio corrente dà `baseStats`, `abilities`, `loot`, `visual` e `brain`; vita, danno e bottino stanno lì, non in `parametri.json` né nel codice (E-3). Nessun ramo del codice dipende da `goblin` (E-1).
  - Il comportamento è il cervello `chaser`: la decisione (pattuglia, inseguimento, rinuncia, ritorno) sta in Core, `Rules/Ai`, come `IEnemyBrain.Decide(perception, self)`, registrato in `SimulationBuilder` e scelto dal campo `brain` dello stadio; un test di livello 1 copre i quattro passaggi. Percezione ed esecuzione stanno in `gioco/src/Gameplay/Enemies`.
  - Quando un goblin uccide un giocatore si pubblica `PlayerKilled` con il nemico uccisore, la specie, lo stadio e il personaggio ucciso con i `tags` della sua classe; un test di livello 1 lo verifica.
  - Decide l'ospite, e tutti vedono lo stesso goblin. Prima di colpire prepara l'attacco con un gesto visibile lungo i secondi del parametro; se è fuori dallo schermo del giocatore che sta per colpire, compare il segno d'avviso di T-070 (`OffscreenMarks.Show`, §7.3).
  - Il suo corpo non sposta la camera (`docs/ARCHITETTURA.md` §7.3).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-018, T-005, T-068, T-070 · **Stato**: in parte fatta
- **Fatto (SNZ-21, 16/12/2026)**: il Goblin e il Goblin veterano sono due stadi di `specie.json` (vita, danno, velocità, sensi, abilità, bottino); il cervello
  `chaser` in `Core/Rules/Ai`, con la vista e, su richiesta della persona del 16/12/2026 («I nemici devono anche poter sentire se faccio qualche rumore»),
  l'udito: allerta, indagine, inseguimento, ricerca, rinuncia e ritorno, e l'avviso ai vicini (`docs/ARCHITETTURA.md` §7.5 «I nemici»). Preparano il colpo e
  colpiscono con le abilità di `abilita.json`; prendono i colpi di spada e le frecce; muoiono con l'animazione e lasciano monete (l'oggetto `coin`) e materiali.
  `PlayerKilled` porta specie, stadio e tags della vittima, e il nemico ricorda chi ha ucciso. In rete decide l'ospite, e la prova a più processi è nella partita dei
  nemici di `strumenti/test-combattimento`. Mentre prepara il colpo, chi sta entro la sua portata ha il segno d'avviso fuori schermo (T-070). Chi lo colpisce lo
  fa inseguire anche oltre la rinuncia per `senses.grudgeSeconds` (decisione del coordinatore sulla review, 16/12/2026). Si fanno comparire col comando di prova
  **G**. **Restano**: dove compaiono nel gioco vero (marcatori `nemico`, biomi, dungeon);
  la navigazione attorno agli ostacoli; la furtività vera (SNZ-185) sopra il gancio `noise.crouchShare`.

### T-022 Difficoltà secondo il numero di giocatori
- **Descrizione**: i nemici si adattano a quanti giocano, così che si possa giocare da soli (RF-07).
- **Criteri di accettazione**:
  - Vita e numero dei nemici che compaiono crescono col numero di giocatori collegati, secondo la tabella del parametro (1, 2, 3, 4 giocatori).
  - Con un solo giocatore valgono i valori della riga "1 giocatore".
  - Se un giocatore entra o esce, i nemici che compaiono da quel momento usano la nuova riga; quelli già presenti non cambiano.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-021, T-010 · **Stato**: Da fare
- **Fatto (SNZ-22)**: `gioco/dati/difficolta_giocatori.json` si legge e si valida all'avvio (`docs/ARCHITETTURA.md` §8.1 e §7.5 «I giocatori collegati»): vita e numero dei nemici che nascono seguono i giocatori collegati in quel momento, anche sul server dedicato; nei piani 1-10 un punto fa nascere in media più nemici di prima (al piano 1, col seme di prova, 40 da soli e 60 in due). Prova di gruppo: `strumenti/test-server -Solo difficolta`.

## Tempo

### T-023 Calendario, giorno/notte e sonno
- **Descrizione**: il tempo di gioco (D-23, D-38, RF-30 … RF-33).
- **Criteri di accettazione**:
  - Un giorno dura i minuti reali del parametro; la luce cambia fra giorno e notte. Né il giorno né l'ora si leggono a schermo (D-56, decisione della persona del 13/12/2026, che toglie «Il gioco mostra "Giorno N" e l'ora»: «non voglio che sia scritto e a vista l'orario ne il calendario, se si consulta un orologio a livello di oggetto in mappa possiamo saperlo»). Sanzen.Core li dà a chi li consulta, uguali per ospite e client: l'orologio, un oggetto nel mondo, è una card a parte.
  - Il tempo scorre solo a partita aperta: chiudendo il gioco al giorno 3 alle 14:00 e riaprendo, si riparte da giorno 3 alle 14:00.
  - Quando tutti i giocatori collegati sono a letto al campo base, si passa al prossimo mattino che viene (ora del parametro) e la partita si salva: alle 22:00 quello del giorno dopo, dopo mezzanotte quello dello stesso giorno (decisione della persona del 13/12/2026: «Sì, stesso giorno»).
  - Se non tutti dormono, il tempo continua; a mezzanotte il giorno avanza di uno.
  - Il calendario espone il "tempo di gioco trascorso", che usano i timer (T-034, T-041).
  - A ogni nuovo giorno si pubblica l'evento `DayStarted` (T-061): ciò che è giornaliero vi si sottoscrive in `SimulationBuilder`, senza che il calendario lo chiami; un test di livello 1 lo verifica.
  - Il cielo, ora visibile, segue l'ora. Di notte, all'aperto e senza torce, un nemico fermo a 10 m si distingue dallo sfondo (collaudo della persona).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-008, T-024 · **Stato**: in parte fatta (SNZ-23). L'ora e la luce sono uguali per tutti in gruppo (`docs/ARCHITETTURA.md` §6.4). Manca il sonno (letto, tasto e chi dorme): la regola «si passa al prossimo mattino e si salva» c'è già, `GameCalendar.PassToMorning`, e il salto arriva da sé ai client

## Campo base

### T-024 Il campo base
- **Descrizione**: il luogo condiviso del gruppo (D-12, RF-50, RF-54), disegnato a mano, tono cozy.
- **Criteri di accettazione**:
  - Il campo base ha: almeno 4 lotti vuoti di circa 16 × 16 m (SNZ-109, `docs/ARCHITETTURA.md` §7.5: il campo è di almeno 50 × 50 m), un letto, il posto del baule, il portale verso la regione, il passaggio verso la città.
  - Una nuova partita comincia al campo base, di giorno.
  - Ogni lotto mostra, avvicinandosi, l'indicazione "Lotto libero".
  - Regge la terza persona (`docs/ARCHITETTURA.md` §7.5, §7.6): bordi chiusi, nessun vuoto visibile oltre la mappa, passaggi larghi almeno 2 m, il controllo sui `.livello` passa. Camminando ovunque la camera non si infila negli edifici. La persona legge la riga di misura nel punto peggiore: 60 fotogrammi al secondo (RNF-09), e il rapporto scrive chiamate e primitive; qui si confermano o si correggono i limiti di §7.6 per l'aperto.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-006, T-004, T-060, T-067 · **Stato**: Da fare
- **Fatto il luogo (SNZ-24)**: `gioco/livelli/campo/campo_base.livello`, con la casa comune chiusa, a stanze, in `edifici/casa_comune.livello` (`docs/ARCHITETTURA.md` §7.5). Per decisione della persona nel campo non c'è il portale verso la regione: si esce solo verso la città. Il luogo è di 76 × 81 m, chiuso tutto intorno dalla montagna, col laghetto, la cascata e il pontile; la casa ha davanti la sala e le quattro camere, e dietro, scavate nella roccia, cucina, dispensa, armi e trofei e sorgente calda. Resta alla persona la misura con F11.
- **Fatto il gioco (SNZ-24)**: la partita nuova comincia al campo, di giorno, da soli e in gruppo; una partita salvata in un luogo che non c'è più riparte da lì. «Lotto libero» vicino ai lotti. Dal portone si va in città e si torna (metà di T-035). La luce della fessura nella roccia segue il sole. Il manichino d'allenamento è di SNZ-134. **Limite noto**: il caso dei messaggi di stato persi all'arrivo di un viaggio (l'ospite ha già spostato chi viaggia, ma il client può non saperlo) non è gestito: la revisione di SNZ-24 lo ha lasciato com'è.
- **Il manichino d'allenamento (SNZ-134)**: in mezzo alla terra battuta del campo base. Si colpisce con le regole di tutti i colpi, si piega dalla parte giusta, perde paglia e non muore mai; non dà esperienza né oggetti. Un altro si mette con una riga del `.livello` (`docs/ARCHITETTURA.md` §7.5). Resta alla persona guardarlo in gioco.
- **I pezzi per chiuderlo con una montagna (SNZ-136)**: pareti, passaggio, cascata, laghetto e fuoco da campo, montati in `gioco/livelli/prova/conca_campione.livello`; come si usano è in `docs/ARCHITETTURA.md` §7.5, «La conca». La persona li ha approvati il 13/12/2026.
- **I pezzi per le stanze nella roccia (SNZ-136)**: pareti, angoli, soffitto, archi, fenditura, sorgente calda e giunto con la casa, montati in `gioco/livelli/prova/grotta_campione.livello` sulla pianta approvata; come si usano è in `docs/ARCHITETTURA.md` §7.5, «Gli interni nella roccia». La persona li ha approvati il 13/12/2026: ora il level designer monta campo e casa.

### T-025 Il baule condiviso

> **Annullata il 18/12/2026** (D-89: niente deposito del gruppo; il deposito personale è SNZ-255 cambiata).
- **Descrizione**: dove il gruppo mette al sicuro gli oggetti (RF-53).
- **Criteri di accettazione**:
  - Avvicinandosi al baule si apre una schermata con il contenuto del baule e il proprio inventario; si spostano oggetti nei due sensi.
  - Un oggetto messo nel baule da un giocatore lo vedono e lo possono prendere tutti.
  - Il baule ha il numero di posti del parametro; pieno, compare "Baule pieno".
  - Il contenuto del baule non si perde per nessuna morte.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-024, T-015 · **Stato**: Da fare

### T-026 Costruire le strutture sui lotti
- **Descrizione**: si costruiscono Fucina e Laboratorio (RF-51).
- **Criteri di accettazione**:
  - Su un lotto libero si sceglie la struttura da costruire; per ognuna si vedono costo in monete e materiali.
  - Con monete e materiali sufficienti nell'inventario di chi costruisce, la struttura compare sul lotto e il costo viene tolto a lui.
  - Fucina e Laboratorio sono edifici chiusi in cui si entra, con l'interno arredato di almeno 12 × 12 m (SNZ-109, `docs/ARCHITETTURA.md` §7.5): occupano il lotto intero, non sono bancarelle.
  - Senza abbastanza, compare "Ti mancano: …" con l'elenco di ciò che manca e non si costruisce niente.
  - Ogni struttura si può costruire una volta sola nella MVP; già costruita, non compare più nella scelta.
  - La struttura costruita resta dopo il salvataggio ed è del gruppo.
  - Le strutture costruibili sono quelle del registro `strutture.json` (costo, `job` richiesto, `visual`), nell'ordine del file; nessun elenco di strutture è scritto nel codice. Prova: una struttura di prova aggiunta al file (con testi e scena `visual`) compare nella scelta senza toccare il codice.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-024, T-031 · **Stato**: Da fare

### T-027 La Fucina (job Fabbro)
- **Descrizione**: il Fabbro trasforma i minerali in armi e armature, migliori di quelle in vendita in città (D-27, RF-43, RF-52).
- **Criteri di accettazione**:
  - La Fucina ha almeno 4 ricette: un'arma per classe e 2 armature, ognuna con i materiali del parametro.
  - Solo un personaggio col job Fabbro può usarla; un altro vede "Serve il job Fabbro".
  - Lavorando una ricetta con i materiali nell'inventario, i materiali si consumano e l'oggetto entra nell'inventario (o, pieno, cade a terra accanto).
  - Ogni oggetto della Fucina ha valori più alti del corrispondente venduto dal fabbro della città.
  - Le ricette sono voci di `ricette.json` (`structureId`, ingredienti, prodotto, `job`); il job richiesto si legge dai dati, non da un ramo del codice sul job (E-1).
  - La lavorazione sta in Core, `Rules/Crafting`, e lavora su `IItemContainer` (T-015) per gli ingredienti e per il prodotto, non sul personaggio: chiunque la può chiamare. Un test di livello 1 la esegue con un contenitore che non è un inventario (es. il baule) e verifica consumo e consegna.
  - Ogni lavorazione riuscita pubblica l'evento `ItemCrafted` (T-061).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-026 · **Stato**: Da fare

### T-028 Il Laboratorio (job Alchimista)
- **Descrizione**: l'Alchimista trasforma le erbe in pozioni, migliori di quelle della città.
- **Criteri di accettazione**:
  - Il Laboratorio ha almeno 2 ricette: una pozione di cura più forte di quella della città e una seconda pozione dall'effetto diverso (es. aumento del danno per un tempo).
  - Solo un personaggio col job Alchimista può usarlo; un altro vede "Serve il job Alchimista".
  - Consumo dei materiali e consegna come in T-027.
  - Le ricette sono voci di `ricette.json` e usano la stessa lavorazione su `IItemContainer` di T-027, senza codice proprio del Laboratorio: aggiungere il Laboratorio è aggiungere dati (struttura, ricette, oggetti, testi, scena `visual`). Gli effetti delle pozioni usano gli effetti già registrati (T-018: `heal`, `modifier` a tempo), senza codice nuovo.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-026 · **Stato**: Da fare

### T-029 Schermata di lavorazione
- **Descrizione**: la schermata comune a Fucina e Laboratorio.
- **Criteri di accettazione**:
  - Elenca le ricette della struttura con il risultato e i materiali richiesti, indicando per ognuno quanti se ne hanno.
  - Una ricetta senza materiali sufficienti appare disattivata.
  - Si usa con mouse e con controller; si chiude con un tasto e allontanandosi.
  - L'elenco si costruisce dal registro delle ricette filtrato per `structureId` della struttura aperta; nomi e descrizioni dalle chiavi ricavate (T-003). La stessa schermata serve Fucina, Laboratorio e ogni struttura futura, senza rami del codice sulla struttura.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-027, T-028 · **Stato**: Da fare

## Città

### T-030 La città e i due mercanti
- **Descrizione**: l'hub sociale, disegnato a mano, tono cozy, non modificabile (RF-40, RF-41).
- **Criteri di accettazione**:
  - La città ha la bottega del fabbro, quella dell'erborista e il passaggio verso il campo base.
  - Ogni mercante sta nella sua bottega; avvicinandosi compare l'invito a parlare.
  - Nella città non si può costruire né distruggere niente.
  - Regge la terza persona come T-024; le botteghe sono sempre edifici chiusi in cui si entra, mai banchi sulla strada (la persona, SNZ-109: «le voglio grandi non bancarelle voglio che siano "vivibili"»): interno arredato di almeno 12 × 12 m, soffitto ad almeno 4 m, porta 2 × 3 m, un angolo in cui il mercante vive (§7.5).
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-006, T-004, T-060, T-067 · **Stato**: Da fare

### T-031 Compravendita, monete e reputazione
- **Descrizione**: vendere ai mercanti dà monete e reputazione con quel mercante (D-08, RF-42).
- **Criteri di accettazione**:
  - Le monete sono di ciascun personaggio (stanno nell'inventario) e si perdono alla morte come il resto.
  - Il fabbro compra minerali, armi e armature; l'erborista compra erbe e pozioni; ciò che un mercante non compra non compare nella sua lista di vendita.
  - Ogni vendita aggiunge reputazione con quel mercante (parametro); la reputazione è del gruppo con quel mercante.
  - Raggiunta una soglia di reputazione, il mercante paga di più del parametro e/o aggiunge oggetti alla sua merce, e compare un avviso.
  - Il fabbro vende armi e armature di base, l'erborista pozioni di cura di base; comprare senza monete sufficienti mostra "Monete insufficienti".
  - Mercanti, cataloghi, ciò che ognuno compra, soglie e premi di reputazione sono voci di `mercanti.json`; i prezzi stanno nelle definizioni (E-3). La compravendita lavora su `IItemContainer` (T-015) e ogni vendita pubblica l'evento `ItemsSold` (T-061), a cui la reputazione reagisce.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-030, T-015 · **Stato**: Da fare

### T-032 Schermata del negozio
- **Descrizione**: la schermata di compravendita con un mercante.
- **Criteri di accettazione**:
  - Due schede, "Compra" e "Vendi", con prezzi; in alto le proprie monete e il livello di reputazione col mercante, con quanto manca alla soglia successiva.
  - Gli oggetti che non si possono permettere appaiono disattivati.
  - Si usa con mouse e con controller.
  - Le liste "Compra" e "Vendi" si costruiscono dal registro dei mercanti e da quello degli oggetti (T-031); la stessa schermata serve ogni mercante, senza rami del codice sul mercante.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-031 · **Stato**: Da fare

## Regione

### T-033 La regione: disegno della mappa

> **Annullata il 18/12/2026** (D-86: niente regioni). Tutta la sezione «Regione» è superata, salvo T-034 (raccolta) e
> T-035 (viaggio), che restano con le correzioni di ND-12 e di `docs/NUOVA_DIREZIONE.md` §2.1.
- **Descrizione**: l'unica regione fantasy della MVP, disegnata a mano (D-28, RF-61).
- **Criteri di accettazione**:
  - La regione ha: il portale di arrivo, almeno 10 nodi di minerale e 10 di erba, almeno 5 oggetti distruttibili, un accampamento di almeno 4 goblin, l'ingresso del dungeon in un punto non visibile dal portale, perché c'è un ostacolo davanti e non solo perché è lontano.
  - Dal portale all'ingresso del dungeon serve almeno un minuto di cammino.
  - Ogni punto della regione è raggiungibile a piedi dal portale.
  - La regione è una voce di `biomi.json` (con il Game designer): il file `.livello` della regione, il gruppo di stanze del suo dungeon, le specie con i loro pesi, i nodi di risorse e l'ambiente; nessun dato della regione è scritto nel codice, e la validazione di T-061 non trova errori.
  - Regge la terza persona (`docs/ARCHITETTURA.md` §7.5, §7.6): bordi chiusi da pezzi alti almeno 4 m, nebbia dell'aperto, un piano solo; 60 fotogrammi al secondo nel punto da cui si vede di più (RNF-09), letti dalla persona. Ci sono almeno 3 punti di riferimento alti, riconoscibili da lontano, per orientarsi.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-006, T-060, T-067 · **Stato**: Da fare

### T-034 Raccolta delle risorse e oggetti distruttibili
- **Descrizione**: le interazioni voxel mirate (D-29, RF-62).
- **Criteri di accettazione**:
  - Colpendo o usando un nodo, questo cambia aspetto e mette nell'inventario la risorsa (minerale o erba) nella quantità del parametro.
  - Un nodo esaurito ricresce dopo i giorni di gioco del parametro, anche dopo un salvataggio.
  - Un oggetto distruttibile, colpito, mostra l'aspetto "rotto" e può lasciare un piccolo bottino; si ripristina dopo i giorni del parametro.
  - Tutti i giocatori vedono lo stesso stato dei nodi.
  - Fra più nodi o distruttibili a portata vale quello sotto il mirino o, se non ce n'è, il più vicino al centro dello schermo (`docs/ARCHITETTURA.md` §7.3).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-033, T-015, T-023 · **Stato**: Da fare

### T-035 Viaggiare fra campo base, città e regione

> **Cambiata il 18/12/2026**: titolo e criteri nuovi in `docs/NUOVA_DIREZIONE.md` §2.1 (città ↔ dungeon dal portale,
> città ↔ campo base, poi hub; niente regione).
- **Descrizione**: portale e passaggi fra i luoghi (RF-60, D-40): ogni giocatore viaggia per conto suo, e i giocatori possono stare in luoghi diversi.
- **Criteri di accettazione**:
  - Usando il portale del campo base si arriva al portale della regione, e viceversa.
  - Usando il passaggio del campo base si arriva in città, e viceversa.
  - Ogni giocatore viaggia da solo: due giocatori possono stare uno in città e uno nella regione, e ciascuno vede i compagni del suo luogo.
  - Durante il caricamento compare una schermata con il nome del luogo di arrivo.
  - Il posto di un luogo nel mondo non è fisso nel codice (A-22, D-49, `docs/ARCHITETTURA.md` §6.4): l'ospite lo assegna quando carica il luogo, il primo libero da 0, e lo libera quando il luogo si svuota; i client lo ricevono col luogo. Un test di livello 1 carica e scarica luoghi in ordini diversi e verifica che due luoghi caricati insieme non abbiano mai lo stesso posto e che un posto liberato si riusi.
  - Il posto non sta nel salvataggio né nei dati di gioco.
- **Già fatto (SNZ-24)**: il viaggio fra campo base e città, ognuno per conto suo, col nome del luogo nella schermata di caricamento. I due luoghi hanno un posto fisso, dall'ordine dei file (`docs/ARCHITETTURA.md` §6.4). Restano la regione col suo portale, e il posto assegnato dall'ospite quando i luoghi saranno di più o generati.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-024, T-030, T-033, T-010 · **Stato**: Da fare

### T-036 Scoperta del dungeon e persistenza della regione

> **Annullata il 18/12/2026** (D-86).
- **Descrizione**: il dungeon va prima scovato (D-09, RF-63); la regione resta com'è stata lasciata (D-13).
- **Criteri di accettazione**:
  - Avvicinandosi all'ingresso del dungeon per la prima volta, tutti i giocatori vedono "Dungeon scoperto"; da allora l'ingresso è segnato sulla mappa (T-037), anche dopo il salvataggio.
  - Prima della scoperta l'ingresso non è segnato da nessuna parte.
  - I goblin dell'accampamento uccisi restano assenti finché non passano i giorni del parametro, poi ricompaiono.
  - Nodi raccolti e oggetti rotti restano così fino al loro ripristino (T-034), anche uscendo e rientrando.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-035, T-021 · **Stato**: Da fare

### T-037 Mappa della regione

> **Annullata il 18/12/2026** (D-86). La mappa del dungeon (DG-05) resta.
- **Descrizione**: la mappa che mostra dove si è e dove sta il dungeon scoperto.
- **Criteri di accettazione**:
  - Si apre e si chiude con un tasto e con un pulsante del controller.
  - Mostra la regione, la posizione del giocatore e dei compagni nella regione, il portale.
  - Dopo la scoperta mostra l'ingresso del dungeon; prima no.
  - La mappa ha il nord sempre in alto, e il segno del giocatore e dei compagni è una freccia che dice dove guardano.
- **Area**: UI · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: T-036 · **Stato**: Da fare

## Dungeon

### T-038 Le stanze del dungeon
- **Descrizione**: le stanze disegnate a mano che il seme sceglie, gira, collega e riempie (D-58, PA-16), tono cupo. **Cambiata il 15/12/2026**: stanze per i piani (D-65) e misure molto grandi (D-67, DG-01). Sulla board è nello sprint 1: si propone di spostarla nello sprint 3, dopo DG-01.
- **Criteri di accettazione**:
  - Esistono una stanza d'ingresso del piano, una stanza col **passaggio al piano dopo**, una stanza del boss e almeno 8 stanze normali, ciascuna con le uscite segnate (nord, sud, est, ovest).
  - Ogni stanza normale ha i punti dove il seme può mettere nemici, bottino e oggetti distruttibili, e almeno una variante di arredo che il seme sceglie.
  - Le stanze usano i pezzi scuri del dungeon (T-006).
  - Ogni stanza dichiara la sua tipologia (piccola, media, grande, arena del boss) e ne rispetta le misure, quelle scelte dalla persona con DG-24 (D-78); ci sono stanze normali di almeno due tipologie; il controllo sui `.livello` passa. *(Fino alla 1.7: le misure minime di A-34; nella 1.8: misure fisse, superate il 16/12/2026.)*
  - Ogni stanza è al chiuso e ha i marcatori `luce`, entro i limiti di §7.6. Nelle stanze più scure un nemico fermo a 10 m si distingue dal fondo; nella stanza più grande, con 4 giocatori e 20 nemici, la persona legge 60 fotogrammi al secondo col livello Alta (RNF-09); qui si confermano o si correggono i limiti di §7.6 per il chiuso.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-006, T-060, T-067, DG-01, DG-24 · **Stato**: Da fare

### T-039 Composizione del dungeon dalle stanze
- **Descrizione**: un piano del dungeon si compone dalle stanze col seme della settimana (RF-112, D-58). **Cambiata il 15/12/2026**: il seme lo riceve (dal reset settimanale, T-041) insieme al numero del piano; i piani li mette insieme DG-02. Titolo proposto: «Composizione di un piano del dungeon dal seme».
- **Criteri di accettazione**:
  - Il piano composto ha la stanza d'ingresso, il numero di stanze normali del parametro e, se è l'ultimo, la stanza del boss, se no quella del passaggio al piano dopo; tutto collegato in modo che il boss o il passaggio sia sempre raggiungibile dall'ingresso.
  - Con lo stesso seme e lo stesso numero di piano la composizione è identica; con due semi diversi è diversa nell'ordine, nella scelta o nel giro delle stanze. *(Fino alla 1.7: «due composizioni successive dopo un reset sono diverse».)*
  - Stanze, corridoi e zone speciali sono disegnati a mano: il seme li sceglie, li gira, li collega e sceglie che cosa c'è nei loro punti e quale variante di arredo usano (D-69).
  - **Il senso dell'assemblaggio** (D-69), con le regole nei dati del gruppo di pezzi e i numeri nei parametri:
    - *percorso principale*: dall'ingresso al passaggio (o al boss) c'è una via sola obbligata, lunga fra il minimo e il massimo di stanze del parametro; il resto sono **deviazioni** che finiscono in un vicolo con un premio, e le zone segrete stanno solo sulle deviazioni, mai sul percorso principale;
    - *adiacenza*: ogni pezzo dice nei dati con che cosa può confinare (per esempio due stanze sono sempre unite da un corridoio, la stanza del passaggio non sta accanto all'ingresso), e il compositore non ne viola nessuna;
    - *ritmo*: sul percorso principale, dopo al più le stanze di combattimento di fila del parametro viene una stanza di altro tipo (puzzle, platform, riposo, quando ci saranno); la stanza prima del boss è senza nemici.
  - Una prova di livello 1 compone 1000 piani con semi diversi e verifica tutte le regole qui sopra su ognuno.
  - Nei punti delle stanze compaiono goblin, bottino e oggetti distruttibili secondo i parametri.
  - Fra un reset e l'altro la composizione resta la stessa, anche dopo il salvataggio.
  - Il compositore è `room_graph`, un `IDungeonComposer.Compose(seed, biome, rooms)` in Core, `Rules/Dungeon`, registrato in `SimulationBuilder` e scelto dal campo `composer` del bioma (`biomi.json`); un test di livello 1 verifica che con lo stesso seme la composizione sia identica e che il boss sia raggiungibile.
  - Le stanze sono quelle del gruppo che il bioma nomina, in `gioco/livelli/stanze/<gruppo>/`; i nemici che compaiono sono le specie del bioma secondo i loro pesi **e i piani in cui ognuna compare** (16/12/2026, D-72: nel primo dungeon i goblin dal piano 5 al 10, le specie di DG-20 nei piani 1-4). Nessun elenco di stanze o di specie è scritto nel codice; una prova di livello 1 verifica che al piano 3 non compaiono goblin e al piano 7 sì.
  - Un'uscita che la composizione non usa è chiusa da muri pieni fino al soffitto; fra due stanze collegate non si vede il vuoto (`docs/ARCHITETTURA.md` §7.5).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-038, T-036 · **Stato**: Da fare

### T-040 Il boss e l'uscita del dungeon
- **Descrizione**: la fine della spedizione (RF-71). Sulla board i criteri del boss sono più ricchi (il Re dei Lumi, le sue quattro mosse): valgono quelli. **Cambiata il 15/12/2026**: il boss sta all'ultimo piano (D-65) e la sua sconfitta completa il dungeon (DG-03).
- **Criteri di accettazione**:
  - Nella stanza del boss **dell'ultimo piano** c'è un boss con almeno 2 attacchi diversi e più vita dei goblin (parametri); negli altri piani non c'è.
  - Ucciso il boss, lascia il suo bottino, il dungeon è completato (DG-03) e si apre un'uscita che porta alla regione, accanto all'ingresso.
  - Si può sempre uscire nella regione, anche senza aver ucciso il boss: dall'ingresso del piano 1 e dalla stanza di riposo di ogni piano (DG-13, D-80).
  - Ciò che un giocatore ha addosso quando esce dal dungeon è suo e salvo.
  - La figura è `goblin_king` (SNZ-5): durate, istanti dei colpi, ossa e colori sono in `gioco/asset/ELENCO.md`, «Il Re dei Lumi». Ogni attacco fa partire insieme l'animazione del modello e quella di `Lantern`. Coi comandi di prova **B** lo fa vedere in gioco, senza combattere (`World/BossPreview`): quando c'è il boss vero si toglie.
  - Ogni attacco del boss si prepara con un gesto visibile, e da fuori schermo accende il segno di T-070. Anche a ridosso del boss la camera resta dietro il personaggio: il suo corpo non la sposta.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-039, T-021 · **Stato**: Da fare

### T-041 Stato del dungeon, timer e reset
- **Descrizione**: il dungeon resta com'è stato lasciato per tutta la settimana di gioco e si resetta una volta a settimana, con un seme nuovo (D-59, D-17, RF-113, RF-114, PA-18, PA-19). **Riscritta il 15/12/2026**: il timer che partiva all'uscita dell'ultimo (D-15, D-16) è superato. Titolo proposto: «Stato del dungeon, seme e reset settimanale».
- **Criteri di accettazione**:
  - Alla prima volta che serve, l'ospite dà al dungeon un **seme**; resta lo stesso, anche dopo il salvataggio, fino al reset.
  - Il reset cade all'alba (ora del parametro) dei giorni 8, 15, 22… della partita, cioè ogni `resetDays` giorni (parametro, 7), in tempo di gioco; a gioco chiuso il tempo non passa (D-17). Una prova di livello 1 porta il calendario dal giorno 7 all'alba del giorno 8 e vede il reset.
  - Fra due reset si rientra quante volte si vuole: nemici uccisi, bottino raccolto, porte aperte e corpi sono come lasciati.
  - Se all'ora del reset qualcuno è nel dungeon, riceve a schermo l'avviso «Esci al più presto o il dungeon ti divorerà» (italiano e inglese) con un conto alla rovescia del parametro (5 minuti reali, D-82). Chi esce in tempo tiene ciò che ha addosso. Chi è ancora dentro allo scadere è «divorato»: perde per sempre ciò che ha addosso, senza corpo e senza che passi al nemico, e rinasce al letto del campo base con livello e abilità; poi il dungeon si resetta (D-73). *(Nella 1.8: il reset aspettava che il dungeon si svuotasse, superato il 16/12/2026.)*
  - Al reset: seme nuovo, diverso dal precedente; i piani si ricompongono (T-039, DG-02); nemici ordinari, bottino e boss rigenerati; la scoperta dell'ingresso, la memoria evolutiva (T-045, T-047) e il livello di difficoltà (DG-04) restano.
  - *(Fino alla 1.7, superati: il timer che parte all'uscita dell'ultimo, si ferma rientrando e riparte da capo.)*
  - Chi esce dal gioco dentro il dungeon e rientra in partita compare nell'ultimo punto in cui era, senza subire danni per i secondi del parametro (D-42): la regola c'è già (T-011), questa card dice al gioco quali luoghi sono dungeon (`WorldPlaces.IsDungeon`).
  - All'ingresso del dungeon un cartello mostra quanti giorni mancano al reset e, quando ci saranno, il livello di difficoltà (DG-04) e «Completato» (DG-03).
  - L'ingresso di un giocatore nel dungeon pubblica `DungeonEntered`, il reset pubblica `DungeonReset` (T-061): la memoria evolutiva (T-045, T-047) reagisce all'evento, il reset non la chiama.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-039, T-023 · **Stato**: Da fare

## Il dungeon a piani (15/12/2026)

Dalla descrizione della persona del 15/12/2026 e dalle sue risposte del 16/12/2026 (D-57 … D-81, RF-110 … RF-125). DG-nn
è un numero provvisorio: lo sostituisce il numero SNZ-nn della board. Nella MVP entrano DG-01 … DG-03, DG-13, DG-18 … DG-22
e DG-24; le altre vengono dopo.

### DG-01 Le tipologie di stanze del dungeon nel controllo dei `.livello`
- **Descrizione**: le stanze del dungeon sono di più tipologie, grandi per i combattimenti, e le misure non sono fisse: valori provvisori nei dati che la persona sceglie provandoli (D-67, D-78, RF-121). L'architetto scrive in `docs/ARCHITETTURA.md` §7.5 (A-34) come una stanza dichiara la tipologia; il controllo dei `.livello` la fa rispettare. Va prima di DG-24 e di T-038. *(Nella 1.8: misure fisse, superate il 16/12/2026.)*
- **Criteri di accettazione**:
  - Esistono le tipologie piccola, media, grande e arena del boss, e per ognuna lato minimo e massimo, larghezza dei corridoi che vi arrivano, soffitto e passaggi stanno nei dati, in un posto solo; i valori di partenza sono provvisori (proposta: piccola 12-16 m, media 16-24, grande 24-32, arena 32-40; corridoi 6-8 m; soffitto 6 m, arena 10). Una tipologia in più si aggiunge coi dati.
  - Ogni stanza di dungeon dichiara la sua tipologia; il controllo rifiuta una stanza senza tipologia o fuori dalle sue misure, e dice file, tipologia, misura trovata e misura attesa. Una prova automatica lo vede fallire con una stanza «media» di 10 m e passare con una di 18 m.
  - Cambiare i valori nei dati non chiede di toccare il codice: la prova lo fa con un file di dati di prova.
  - Città, campo base, regione ed edifici restano con le misure di A-34, e i loro `.livello` passano il controllo come prima.
  - `docs/ARCHITETTURA.md` §7.5 e A-34 dicono come si dichiara la tipologia.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: — · **Stato**: Da fare

### DG-02 I piani del dungeon e il passaggio al piano dopo
- **Descrizione**: il dungeon ha più piani, e ogni piano porta al successivo (D-65, RF-111, RF-112).
- **Criteri di accettazione**:
  - Il numero di piani sta nella definizione del dungeon, nei dati: il primo dungeon ne ha **10**, tutti del primo tema (D-72); i dungeon che verranno da 20 a 50 (D-70). Nessun numero di piani è scritto nel codice.
  - Ogni piano si compone con T-039 dal seme della settimana e dal suo numero: due piani della stessa settimana sono diversi, e lo stesso piano è identico a ogni rientro della settimana. Una prova di livello 1 lo verifica.
  - Ogni piano tranne l'ultimo ha il passaggio al piano dopo, raggiungibile dall'ingresso del piano; l'ultimo ha la stanza del boss e nessun passaggio.
  - Usando il passaggio si arriva all'ingresso del piano dopo, con la schermata di caricamento «Piano 2» (italiano e inglese); dall'ingresso del piano 1 si esce nella regione. L'estrazione dagli altri piani la fa DG-13, il rientro DG-19.
  - Ogni giocatore scende e sale per conto suo (D-40): due giocatori su piani diversi vedono ciascuno solo i compagni del proprio piano. I piani si caricano e si scaricano come gli altri luoghi, col posto assegnato dall'ospite (T-035).
  - Chi esce dal gioco su un piano e rientra in partita ricompare su quel piano, nell'ultimo punto in cui era (D-42).
  - Lo stato di ogni piano (nemici uccisi, bottino preso, corpi) resta dopo il salvataggio e fino al reset.
- **Già fatto (SNZ-170, in parte)**: le regole dei piani in `Sanzen.Core` (`DungeonFloors`, ARCHITETTURA §7.5): il numero dei piani dai dati,
  il piano dopo, l'ultimo col boss, l'uscita nella regione dal piano 1, il nome del luogo di ogni piano; la prova di livello 1 sui dieci piani
  del primo dungeon, con le stanze di prova (piani diversi nella settimana, uguali a ogni rientro, passaggio raggiungibile dall'ingresso).
  Poi (SNZ-170, 17/12): i gruppi di stanze veri caricati dai file, il piano messo insieme nel mondo dalle stanze vere (`FloorAssembly`, §7.5
  «Il piano nel mondo»: stanze girate perché le uscite si guardino, raccordi dove servono, muri sulle uscite non usate), coi nemici delle
  specie del piano, il bottino e i distruttibili ai loro punti; in gioco il comando «piano N» della console di prova, la discesa con
  `interact` che porta all'ingresso del piano dopo sotto la schermata «Piano N» (italiano e inglese), in gruppo con l'ospite che porta tutti
  (prova a più processi in `test-console`). Il seme della settimana è fisso in un punto solo (`DungeonFloorPlaces.Week`).
  **Restano**, perché mancano le card da cui dipendono: il seme della settimana, lo stato dei piani nel salvataggio e il rientro sullo stesso
  piano (SNZ-41, D-42), ognuno sul suo piano col posto assegnato dall'ospite (T-035, D-40: oggi in gruppo l'ospite porta tutti), la regione e
  il portale del dungeon con l'uscita dal piano 1 (T-033), il boss nell'arena dell'ultimo piano.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-03 Il completamento e la stanza del tesoro
- **Descrizione**: completare il dungeon dà laute ricompense (D-61, RF-115), una volta per settimana (PA-22).
- **Criteri di accettazione**:
  - Vinto il boss dell'ultimo piano il dungeon è «Completato»: tutti i giocatori nel dungeon vedono «Dungeon completato».
  - Si apre la stanza del tesoro, con un forziere per ogni giocatore che era nel dungeon in quel momento; ognuno apre solo il suo e ci trova il bottino della tabella del completamento (nei dati), più ricco del bottino del boss.
  - Il bottino cresce col livello di difficoltà del dungeon (parametro; al livello 1 vale la tabella di base).
  - Fino al reset il premio non si ridà: chi rientra trova il dungeon «Completato», niente boss e il proprio forziere vuoto se l'ha già aperto; chi non era presente alla vittoria non ha un forziere.
  - Al reset il dungeon torna «Non completato». Il completamento resta dopo il salvataggio.
  - Il completamento pubblica l'evento `DungeonCompleted`, a cui reagiscono la difficoltà (DG-04) e il cartello dell'ingresso (T-041); una prova di livello 1 lo verifica.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-040, T-041, DG-02 · **Stato**: Da fare

### DG-04 La difficoltà che cresce senza completamento
- **Descrizione**: se non è completato entro il reset il dungeon diventa più difficile (D-60, D-76, RF-116). Il livello 6, l'ordalia, è DG-23.
- **Criteri di accettazione**:
  - Ogni dungeon ha un livello di difficoltà, 1 alla prima settimana; il cartello dell'ingresso lo mostra.
  - A un reset senza completamento il livello sale di 1 fino a 5, la difficoltà massima; al livello 5 un altro reset senza completamento porta al 6 e pubblica `OrdealStarted` (DG-23). A un reset dopo il completamento scende di 1, non sotto 1.
  - A ogni livello vita, danno e numero dei nemici crescono delle percentuali dei parametri, insieme alla difficoltà per numero di giocatori (T-022); una prova di livello 1 confronta i nemici generati al livello 1 e al livello 4 con lo stesso seme.
  - Il livello resta dopo il salvataggio, ed è un conto a parte dalla memoria della specie (T-047): una prova verifica che il reset senza completamento non cambia il conteggio dei Veterani.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Alta · **Dipendenze**: T-041, DG-03 · **Stato**: Da fare

### DG-05 La mappa del dungeon che si scrive esplorando
- **Descrizione**: nel dungeon una mappa che si riempie man mano che il gruppo esplora (D-63, RF-119). Scelte dell'analista, da confermare alla prova: la mappa è del gruppo, per piano, e si cancella al reset.
- **Criteri di accettazione**:
  - Nel dungeon il tasto e il pulsante della mappa della regione (T-037) aprono la mappa del piano in cui si è; si passa agli altri piani già visitati.
  - All'inizio della settimana la mappa è vuota; una stanza o un tratto di corridoio vi compare quando un giocatore del gruppo ci entra, e da allora lo vedono tutti.
  - Mostra la posizione dei compagni dello stesso piano, l'ingresso e, una volta visti, il passaggio al piano dopo, i punti di riposo (DG-13) e le zone segrete aperte; quelle non trovate non compaiono.
  - Nord in alto e frecce per sé e per i compagni, come T-037.
  - Ciò che è scoperto resta dopo il salvataggio e fino al reset; al reset la mappa torna vuota.
- **Area**: UI · **MVP**: No · **Priorità**: Alta · **Dipendenze**: DG-02, T-037 · **Stato**: Da fare

### DG-06 Le trappole
- **Descrizione**: trappole nelle stanze, messe dal seme (D-62, RF-118).
- **Criteri di accettazione**:
  - Ci sono almeno 3 tipi di trappola nei dati (proposta: piastra con spuntoni, dardi dal muro, pavimento che crolla), coi loro danni nei parametri; un tipo nuovo con effetti già esistenti si aggiunge solo coi dati.
  - Ogni trappola ha un segno visibile da almeno 4 m (una piastra di colore diverso, dei fori, una crepa) e si attiva quando un giocatore ci passa sopra o davanti.
  - Il seme mette le trappole sui punti segnati delle stanze: stesso seme, stesse trappole.
  - In gruppo decide l'ospite: tutti vedono la stessa trappola scattare nello stesso momento.
  - Una trappola scattata resta scattata fino al reset, se il suo tipo non si ricarica (campo nei dati).
- **Area**: Gameplay · **MVP**: No · **Priorità**: Alta · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-07 Il vuoto delle stanze platform
- **Descrizione**: le stanze platform si attraversano saltando (SNZ-118); cadere nel vuoto costa (D-62).
- **Criteri di accettazione**:
  - Cadendo in un vuoto segnato nel `.livello`, il giocatore riappare dopo 1 s (parametro) sull'ultimo punto fermo da cui è saltato, con il danno del parametro; mai dentro un nemico o un compagno.
  - Se il danno lo uccide, muore come altrove (T-042), col corpo sull'ultimo punto fermo.
  - Il controllo dei `.livello` rifiuta una stanza platform con un salto più lungo di quello di corsa (parametro), dicendo file e punto.
  - In gruppo decide l'ospite.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-08 I puzzle: leve, piastre e porte
- **Descrizione**: stanze puzzle che aprono passaggi e premi (D-62).
- **Criteri di accettazione**:
  - Esistono leve, piastre a pressione (premute finché sopra c'è un giocatore o una cassa spinta lì) e porte che si aprono a una combinazione, tutte nei dati.
  - Ci sono almeno 2 tipi di puzzle: «tutte le piastre premute insieme» e «leve nell'ordine giusto», con un indizio nella stanza.
  - Ogni puzzle si risolve anche da soli (D-24): per le piastre ci sono abbastanza casse.
  - Risolto, apre la sua porta; resta risolto fino al reset, anche dopo il salvataggio.
  - In gruppo tutti vedono lo stesso stato di leve, piastre e porte; decide l'ospite.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-09 Il loot nascosto e i muri falsi
- **Descrizione**: bottino nascosto da cercare (D-62).
- **Criteri di accettazione**:
  - Il seme mette dei nascondigli sui punti segnati: dietro un muro che si rompe (con una crepa visibile da vicino), sotto un oggetto distruttibile, in una nicchia fuori vista.
  - Il bottino di un nascondiglio viene da una tabella più ricca di quella normale (dati).
  - Un nascondiglio aperto resta aperto fino al reset.
  - Il muro che si rompe è un oggetto distruttibile come quelli della regione (T-034), ma non si ripristina prima del reset.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-10 Le stanze speciali del primo tema
- **Descrizione**: le stanze disegnate a mano con platform, puzzle, trappole e nascondigli (D-62).
- **Criteri di accettazione**:
  - Esistono almeno 2 stanze platform, 2 puzzle, 2 con trappole, 2 con nascondigli e 1 con una zona segreta, coi punti segnati per il seme.
  - Rispettano le misure del dungeon (DG-01) e il controllo dei `.livello` passa.
  - La persona le gioca da sola e in due e le approva.
- **Area**: Mondo · **MVP**: No · **Priorità**: Media · **Dipendenze**: DG-01, DG-06, DG-07, DG-08, DG-09 · **Stato**: Da fare

### DG-11 Le magie delle zone segrete
- **Descrizione**: zone segrete che si aprono solo con una magia specifica (D-62). Decisa il 16/12/2026 (D-79): la magia, per ora, è un oggetto.
- **Criteri di accettazione**:
  - Esistono 2 magie, come pergamene che chiunque usa e che si consumano: **fuoco** brucia rovi e ragnatele che chiudono un passaggio, **luce** mostra un muro falso o una runa per qualche secondo.
  - Una zona chiusa dal fuoco non si apre in nessun altro modo: gli attacchi non la scalfiscono.
  - Le pergamene si trovano nel dungeon e le vende l'erborista (T-031).
  - Ogni piano ha le zone segrete del parametro, messe dal seme; dietro c'è il bottino dei nascondigli (DG-09).
  - Una magia nuova con effetti già esistenti si aggiunge solo coi dati.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: DG-09 · **Stato**: Da fare

### DG-12 La furtività
- **Descrizione**: certe zone si passano senza farsi notare (D-64, RF-120). Usa l'accovacciarsi già fatto (SNZ-112).
- **Criteri di accettazione**:
  - Un nemico è ignaro, sospettoso o allertato, e un segno sopra la testa lo dice a tutti.
  - Un nemico ignaro non attacca. Si accorge di un giocatore se lo vede (angolo e distanza dei parametri, più corta al buio) o se lo sente: corsa e scatto si sentono da lontano, il passo meno, da accovacciati quasi niente (parametri).
  - Un nemico sospettoso va a guardare dove ha sentito; se trova un giocatore diventa allertato, se no torna ignaro dopo i secondi del parametro.
  - Un nemico allertato allerta quelli entro la distanza del parametro.
  - Colpire alle spalle un nemico ignaro fa il danno moltiplicato del parametro.
  - Ogni piano ha almeno una zona con nemici ignari (di ronda o addormentati) che si può aggirare.
  - Vista e udito di ogni specie stanno nei dati; in gruppo decide l'ospite.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-021 · **Stato**: Da fare

### DG-13 La stanza di riposo e l'estrazione
- **Descrizione**: in ogni piano una stanza speciale, sicura, da cui si fa l'estrazione o ci si prepara a proseguire (D-68, D-80, RF-122). Entra nella MVP perché con 10 piani è l'unico modo di uscire senza risalire. *(Nella 1.8: «I punti di riposo», uno ogni 2 piani, dopo la MVP; cambiata il 16/12/2026.)*
- **Criteri di accettazione**:
  - In ogni piano c'è esattamente una stanza di riposo, messa dal seme fuori dal percorso principale ma raggiungibile dall'ingresso del piano.
  - I nemici non vi entrano (si fermano alla soglia) e dentro non si colpisce né si subiscono colpi.
  - Dentro, vita e tempi di ricarica si recuperano alla velocità del parametro.
  - Da lì si fa l'**estrazione**: usando il punto d'estrazione, con conferma, si esce nella regione con tutto ciò che si ha addosso, salvo; ognuno si estrae per conto suo.
  - L'estrazione aggiorna il punto di rientro del giocatore (DG-19).
  - In gruppo decide l'ospite; la stanza e il suo stato restano dopo il salvataggio.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-02 · **Stato**: Da fare

### DG-14 Nel dungeon sempre la terza persona
- **Descrizione**: la prima persona degli edifici (SNZ-161, dietro un flag spento) non vale nel dungeon (D-57, RF-110): stanze e corridoi hanno tetto e muri, e la accenderebbero. Va fatta prima di accendere il flag.
- **Criteri di accettazione**:
  - Col flag della prima persona acceso, nelle stanze e nei corridoi del dungeon la camera resta in terza persona; una prova automatica lo verifica.
  - In una bottega della città, col flag acceso, si passa in prima persona come prima.
  - Il «niente prima persona» è un campo del luogo nei dati, non un controllo sul suo nome.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-039 · **Stato**: Da fare

### DG-15 I temi ogni 5 piani, col passaggio graduale
- **Descrizione**: ogni 5 piani il dungeon cambia tema, gradualmente nei piani di mezzo (D-66, RF-117, PA-17).
- **Criteri di accettazione**:
  - La definizione del dungeon elenca i suoi temi; ogni tema ha il suo gruppo di stanze, i suoi pezzi, la sua luce e la sua nebbia.
  - I piani 1, 6, 11… sono tutti di un tema (il piano 1 del primo, il 6 del secondo…); nei quattro piani fra uno e l'altro le stanze del tema dopo sono il 20, 40, 60 e 80% (parametro). Una prova di livello 1 conta le stanze dei temi piano per piano con un seme fisso.
  - Con lo stesso seme la miscela è identica.
  - Un tema in più si aggiunge con dati, stanze e pezzi, senza toccare il codice.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: DG-02 · **Stato**: Da fare

### DG-16 I pezzi del secondo tema
- **Descrizione**: i pezzi voxel del secondo tema del primo dungeon, scelto dalla persona fra le proposte del designer (PA-17).
- **Criteri di accettazione**:
  - La persona ha scelto il tema; ci sono pavimento, muro, pilastro, passaggio, soffitto e almeno 6 arredi, nello stile dei pezzi del dungeon (T-006).
  - Ogni modello passa `strumenti/verifica_modelli`.
  - Tre pezzi del primo tema e tre del secondo, messi uno accanto all'altro, si raccordano senza buchi (render nello scratchpad o in `mockups/proposte/`).
- **Area**: Asset · **MVP**: No · **Priorità**: Media · **Dipendenze**: — · **Stato**: Da fare

### DG-17 Le stanze del secondo tema
- **Descrizione**: le stanze del secondo tema (D-66), per i piani 6-10 quando il dungeon avrà più temi: la prima versione ne ha uno solo (D-72).
- **Criteri di accettazione**:
  - Esistono una stanza d'ingresso del piano, una del passaggio, una del boss e almeno 8 normali del secondo tema, coi pezzi di DG-16.
  - Rispettano le misure del dungeon (DG-01) e il controllo dei `.livello` passa.
  - Nella stanza più grande, con 4 giocatori e 20 nemici, la persona legge 60 fotogrammi al secondo col livello Alta.
- **Area**: Mondo · **MVP**: No · **Priorità**: Media · **Dipendenze**: DG-01, DG-16 · **Stato**: Da fare

### DG-18 Le stanze di riposo del primo tema
- **Descrizione**: le stanze in cui stanno la stanza di riposo e il punto d'estrazione di ogni piano (DG-13, D-80). Entra nella MVP.
- **Criteri di accettazione**:
  - Esistono almeno 3 stanze di riposo del primo tema, riconoscibili a colpo d'occhio (una luce calda, un fuoco), ciascuna col punto d'estrazione e la soglia che i nemici non passano segnati nel `.livello`.
  - Hanno la tipologia scelta dalla persona con DG-24 e il controllo dei `.livello` passa.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-01, DG-24 · **Stato**: Da fare

### DG-19 Il rientro dove si era lasciato
- **Descrizione**: chi esce rientra dove aveva lasciato (D-71, D-81, RF-123): nella stanza di riposo del piano da cui ha fatto l'estrazione. Per giocatore (D-81, «Esci e rientri»). Morte e ripartenza dal piano 1: D-84. *(Rettifiche: 15/12/2026, niente arrotondamento al multiplo di 5; 16/12/2026, si arriva nella stanza di riposo, non all'ingresso del piano.)*
- **Criteri di accettazione**:
  - Ogni giocatore ha il suo punto di rientro: la stanza di riposo dell'ultimo piano da cui ha fatto l'estrazione (dal 7 è il 7, poi dal 3 è il 3); chi è uscito dall'ingresso del piano 1 rientra lì.
  - Entrando nel dungeon il giocatore arriva al suo punto di rientro; può scegliere invece di ripartire dal piano 1 (D-84), e il suo punto di rientro resta finché non fa un'altra estrazione.
  - Chi muore rientra, finito il blocco (T-044), nella stanza di riposo del piano in cui è morto (D-84).
  - Al reset il punto di rientro di tutti torna l'ingresso del piano 1.
  - Il punto di rientro resta dopo il salvataggio e quando il giocatore esce e rientra in partita.
  - Una prova di livello 1 verifica: estrazione dal 7 → rientro al 7; poi dal 3 → 3; morte al 9 → 9; scelta del piano 1 che non cancella il 3; reset → ingresso del piano 1.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-13, T-041 · **Stato**: Da fare

### DG-20 Le specie dei piani 1-4
- **Esegue**: `game-designer`
- **Descrizione**: nel primo dungeon i goblin stanno nei piani 5-10; per i piani 1-4 servono 1-2 specie nuove (D-72, RF-125). Il game designer le propone alla persona e, scelte, le scrive nei dati.
- **Criteri di accettazione**:
  - Alla persona arrivano almeno 3 proposte di specie, ognuna con una scheda: nome (italiano e inglese), aspetto in poche righe, comportamento in combattimento, 1-2 attacchi, come si distingue dal goblin, e se evolve (stadi).
  - Ogni proposta dice quali cervelli e quali effetti già esistenti usa; se ne serve uno nuovo lo dice, ed è il lavoro di DG-22.
  - La persona sceglie 1 o 2 specie; le scelte sono in `specie.json` coi loro numeri, nel bioma coi pesi e coi piani in cui compaiono (1-4), e la validazione all'avvio non trova errori.
  - I testi delle specie sono in `testi.csv`, in italiano e in inglese.
- **Area**: — (lavoro del Game designer) · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: — · **Stato**: Da fare

### DG-21 I modelli delle specie dei piani 1-4
- **Descrizione**: i modelli voxel e le animazioni delle specie scelte in DG-20.
- **Criteri di accettazione**:
  - Per ogni specie scelta c'è un modello `.bbmodel` con le animazioni di fermo, cammino, attacco (una per attacco della scheda), colpo subito e morte, e gli istanti dei colpi sono in `gioco/asset/ELENCO.md`.
  - Ogni modello passa `strumenti/verifica_modelli`.
  - La persona vede i render (nello scratchpad o in `mockups/proposte/`) e li approva prima che entrino in gioco.
  - Una specie si distingue dal goblin a 10 m nelle stanze più scure del dungeon.
- **Area**: Asset · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-20 · **Stato**: Da fare

### DG-22 Le specie dei piani 1-4 in gioco
- **Descrizione**: le specie di DG-20 combattono nei piani 1-4 (D-72). Se DG-20 usa solo cervelli ed effetti già esistenti, il codice non cambia e la card si chiude con le prove qui sotto.
- **Criteri di accettazione**:
  - Nei piani 1-4 compaiono solo le specie di DG-20, nei piani 5-10 i goblin (T-039).
  - Ogni specie fa i suoi attacchi con l'animazione e gli istanti di DG-21, e ogni attacco si prepara con un gesto visibile e accende il segno di T-070 da fuori schermo.
  - Un cervello nuovo, se serve, è una strategia scelta per nome dai dati (D-48), con una prova di livello 1; nessun ramo del codice dipende dall'identificativo della specie.
  - In gruppo decide l'ospite; la persona gioca i piani 1-4 e approva.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-20, DG-21, DG-02 · **Stato**: in parte fatta
- **Fatto (SNZ-175, 16/12/2026)**: il Ragno di Lume e la Larva di Pozzo sono specie di `specie.json`, col cervello `chaser` (vista, udito, allerta) e i numeri
  della scheda di DG-20; le loro scene `visual` (le uova del ragno pulsano e si spengono alla morte, nel nodo `Glow`). Il colpo arriva all'istante della clip
  (`windupSeconds` dell'abilità); la larva, su richiesta della persona del 16/12/2026 («vorrei che facesse un salto molto velocemente verso il suo target
  attaccando ad altezza testa»), balza in avanti con la strada della clip (`lunge`, `Core/Rules/Ai/EnemyAttack`) e morde dove punta al distacco, e chi si
  sposta di lato la schiva; ogni stadio può dire la misura del suo corpo (`body`). Nessun ramo per specie. Compaiono col comando di prova **G**; in rete come
  i goblin. **Restano**: farli comparire nei piani 1-4 e i goblin nei 5-10 (DG-02, T-039: oggi nessun nemico nasce nei luoghi); la prova della persona. Il segno fuori schermo
  (T-070) c'è anche per loro dall'unione con SNZ-21.

### DG-23 L'ordalia
- **Descrizione**: al livello 6 i mostri escono dal dungeon e invadono una zona (D-76, RF-124). Zona e fine: D-83.
- **Criteri di accettazione**:
  - All'evento `OrdealStarted` (DG-04) tutti i giocatori della partita vedono l'avviso «Ordalia: i mostri escono dal dungeon» (italiano e inglese), e il cartello dell'ingresso dice «Ordalia».
  - Nella regione del dungeon compaiono gruppi di mostri del dungeon, nel numero del parametro, che girano e attaccano chi passa; i nodi di risorse entro la distanza del parametro dall'ingresso non si raccolgono.
  - Compare nella regione il capo dell'invasione (una specie o uno stadio nei dati); vinto lui, l'ordalia finisce, i mostri rimasti spariscono e il livello torna a 5. Anche il completamento del dungeon la fa finire.
  - Durante l'ordalia il dungeon si affronta al livello massimo.
  - L'ordalia resta dopo il salvataggio; in gruppo decide l'ospite.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: DG-04 · **Stato**: Da fare

### DG-24 Le tipologie di stanze da provare in gioco
- **Descrizione**: la persona sceglie le misure delle stanze provandole (D-78). Va prima di T-038 e DG-18.
- **Criteri di accettazione**:
  - C'è un luogo di prova, raggiungibile coi comandi di prova, con per ogni tipologia (piccola, media, grande, arena del boss) almeno 2 varianti di misura diverse, ognuna con un cartello che dice tipologia e misure, e con alcuni goblin fermi o in combattimento.
  - La persona le prova da sola (e, se vuole, in due) e sceglie una misura per tipologia; le scelte vanno nei valori dei dati di DG-01 e sono scritte nella card.
  - Nella variante più grande, con 4 giocatori e 20 nemici, la persona legge i fotogrammi al secondo col livello Alta, e il numero è scritto nella card.
  - Il luogo di prova non è raggiungibile giocando normalmente.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: DG-01 · **Stato**: Da fare

## Morte e recupero

### T-042 Morte, corpo e rinascita
- **Descrizione**: si perde tutto ciò che si ha addosso, si conservano livello e abilità, si rinasce al campo base (D-05, D-22, RF-80).
- **Criteri di accettazione**:
  - A vita zero il personaggio muore; nel punto della morte resta un corpo con tutto il suo inventario, l'equipaggiamento e le monete.
  - Dopo il tempo del parametro il giocatore rinasce al letto del campo base, con inventario ed equipaggiamento vuoti, livello ed esperienza intatti.
  - Il contenuto del baule condiviso non cambia.
  - La morte fuori dal dungeon (nella regione) segue la stessa regola; il corpo resta nella regione finché qualcuno non lo svuota o finché non passano i giorni del parametro.
  - Se muoiono tutti i giocatori nel dungeon, rinascono tutti al campo base e il dungeon resta com'è fino al reset settimanale (T-041). *(Cambiato il 15/12/2026: prima «col suo timer».)*
  - Dalla morte alla rinascita la camera resta sul corpo e si può girare; mirino, movimento e attacchi sono spenti. *(Già fatto nella SNZ-88: da morti non ci si muove, non ci si gira, non si colpisce, non si beve e non si toccano gli oggetti; qui resta da tenerlo fino alla rinascita.)*
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-018, T-024 · **Stato**: In review
- **Fatto (SNZ-42, 16/12/2026)**: a `PlayerKilled` l'ospite mette inventario, arma, armatura e monete (l'oggetto `coin`) in un corpo della partita
  (salvataggio alla versione 7, `corpses`) e lo fa vedere a tutti, vestito e sdraiato, dov'è caduto; il personaggio resta vuoto, con livello ed
  esperienza. Dopo `death.respawnSeconds` rinasce a vita piena accanto a un letto della casa comune del campo base (uno per personaggio). Il baule
  condiviso non c'è ancora (SNZ-25): la morte non tocca `baseCamp`. Nella regione e nel dungeon vale la stessa regola; i corpi fuori dal dungeon
  spariscono dopo `death.corpseDays` giorni, quelli nel dungeon restano (provato solo nel livello 1, `CorpsesTests`: un dungeon vero non c'è ancora).
  Decisioni della card: un compagno può ancora dare un oggetto a chi è morto, e lo tiene dopo la rinascita; chi esce da morto si salva al letto e rientra
  rinato. Prove: `DeathCheck` in `test-game` (morte nella stanza del dungeon di prova F6, che sta nella scena di prova e per la morte è regione: la stanza e
  il suo nemico restano, il corpo scade dopo i giorni) e la partita della morte in `test-combattimento`.
  **Resta**: il dungeon a più piani e il suo reset, con lo svuotamento dei corpi rimasti (SNZ-41: oggi `Corpses.Expire` li lascia per sempre quando
  il luogo è un dungeon); svuotare un corpo e farlo sparire (fatto in SNZ-43); il blocco del morto (SNZ-44).

### T-043 Recupero dal corpo
- **Descrizione**: i compagni prendono gli oggetti del caduto e li portano fuori (D-10, RF-81).
- **Criteri di accettazione**:
  - Vicino al corpo di un compagno, premendo E (il tasto d'interazione) si apre la lista dei suoi oggetti; se ne prendono uno alla volta o tutti, nei limiti dell'inventario. **Cambiato il 16/12/2026** (la persona: «dobbiamo cliccare E per interagire e raccogliere/aprire l'inventario del cadavere»): prima la lista si apriva avvicinandosi.
  - Vicino a una pila di oggetti a terra, premendo E la si raccoglie.
  - Un invito a schermo dice che cosa fa E quando c'è qualcosa a portata.
  - Gli oggetti presi sono di chi li prende: per restituirli bisogna darli (T-015).
  - Un corpo svuotato del tutto sparisce.
  - Il proprio corpo, dopo essere rinati, si può svuotare solo se si può raggiungerlo (non nel dungeon bloccato: T-044).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-042 · **Stato**: In review
- **Fatto (SNZ-43, 16/12/2026)**: la lista dei corpi a portata (la distanza di raccolta, `inventory.pickUpDistance`) sta nella schermata
  dell'inventario, sotto le pile a terra: il nome del morto, una voce per pila e «Prendi tutto». Decide l'ospite (`CorpseLoot`, ARCHITETTURA
  §6.1 «Svuotare un corpo»): da vicino, ciò che il corpo porta ancora, quanto entra nell'inventario (il resto resta al corpo); ciò che si prende
  è di chi lo prende e passa ad altri solo dandolo. Vuoto, il corpo sparisce per tutti e dalla partita salvata. Il proprio corpo si svuota da
  rinati come quello di un compagno; il gancio per il dungeon bloccato c'è (`MatchDeaths.Places.IsBarred`, «Non puoi raggiungere il tuo
  corpo»), ma oggi non chiude niente: lo riempie SNZ-44. **E** (l'azione `interact`) accanto a un corpo apre la schermata dell'inventario col
  focus sulla prima pila del corpo; accanto a una pila a terra la raccoglie, con la richiesta di sempre (`IItemExchange.PickUp`). L'invito lo
  dice («Fruga il corpo di …», «Raccogli …»): le pile e i corpi a portata sono posti dell'invito che vanno e vengono (`ItemsInReach`), e
  tutti gli inviti scelgono insieme con la regola di SNZ-30 (il posto a portata più vicino al centro dello schermo): uno solo alla volta, anche
  accanto a un mercante o a un'uscita. Prove: `CorpseLootTests` e `CorpsesTests` (livello 1), il corpo nella schermata
  (`InventoryScreenCheck`) e il proprio corpo svuotato da soli, con E sul corpo e sulla pila (`DeathCheck`), in `test-game`, Fulvia che svuota
  il corpo di Elio in `test-combattimento`.

### T-044 Blocco del morto
- **Descrizione**: chi muore nel dungeon non rientra fino al reset (D-11, RF-74).
- **Criteri di accettazione**:
  - Un giocatore morto in un dungeon, provando a rientrarvi prima del mattino dopo (parametro, in giorni), resta fuori e vede «Potrai rientrare domattina». **Cambiato il 16/12/2026 (D-75)**: prima il blocco durava fino al reset, col messaggio «Non puoi rientrare finché il dungeon non si resetta».
  - Al mattino dopo il blocco sparisce, e il giocatore rientra secondo DG-19.
  - Gli altri giocatori, non morti, entrano normalmente.
  - Dopo il reset il blocco sparisce per tutti.
  - Il blocco resta dopo il salvataggio e anche se il giocatore esce e rientra in partita.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-042, T-041 · **Stato**: Da fare

### T-045 Gli oggetti al nemico che ha ucciso
- **Descrizione**: ciò che resta sul corpo passa al nemico uccisore, che lo porta anche dopo il reset (D-10, D-22, D-39, RF-82 … RF-84).
- **Criteri di accettazione**:
  - Quando tutti i giocatori sono fuori dal dungeon, gli oggetti rimasti sul corpo di un giocatore passano al nemico che lo ha ucciso, e il corpo sparisce.
  - Il nemico portatore è riconoscibile (un segno visibile e, avvicinandosi, il nome del giocatore derubato).
  - Il nemico portatore c'è ancora dopo il reset, nel dungeon ricomposto, allo stesso numero di piano in cui era (15/12/2026, PA-19).
  - Ucciso il portatore, gli oggetti del giocatore cadono a terra tutti.
  - Se l'uccisore era già morto, gli oggetti restano sul corpo fino al reset e poi si perdono.
  - Se il nemico portatore uccide altri giocatori, porta anche i loro oggetti.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-043, T-041 · **Stato**: Da fare

## Evoluzione

### T-046 Evoluzione individuale: Goblin Veterano
- **Descrizione**: il goblin che uccide si evolve (D-19, D-20, D-31, RF-90, RF-91).
- **Criteri di accettazione**:
  - Un goblin che uccide un giocatore guadagna i punti di evoluzione del parametro; alla soglia diventa Goblin Veterano subito, sotto gli occhi dei giocatori.
  - Il Veterano ha l'aspetto del Veterano (T-005), vita e danno più alti e un'abilità in più (parametri).
  - Il Veterano resta tale finché è vivo, anche dopo il reset (come il portatore di T-045).
  - Stadi, soglie (`evolveAt`) e punti (`evolutionPoints.onKillPlayer`) si leggono da `specie.json`: il Veterano è il secondo stadio del Goblin, non un tipo nel codice. Nessun ramo del codice dipende da `goblin` o `veteran` (E-1).
  - L'evoluzione sta in Core, `Rules/Evolution`, e reagisce all'evento `PlayerKilled` (T-021), con la sottoscrizione in `SimulationBuilder`; il combattimento non la chiama. Prova: un test di livello 1 con una specie di prova a tre stadi la porta fino al terzo senza codice nuovo.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-021, T-042 · **Stato**: Da fare

### T-047 Memoria della specie dopo il reset
- **Descrizione**: il dungeon ricorda i Veterani e ne genera di nuovi dopo il reset (D-19, RF-92).
- **Criteri di accettazione**:
  - Il dungeon tiene un conteggio dei Veterani nati nelle spedizioni; resta dopo il reset e dopo il salvataggio.
  - Dopo il reset, fra i goblin generati ci sono Veterani nel numero che la regola del parametro ricava dal conteggio, senza superare il tetto del parametro.
  - Un dungeon in cui non è mai nato un Veterano genera solo goblin semplici.
  - Uccidere i Veterani riduce il conteggio secondo il parametro, così che l'evoluzione si possa contrastare.
  - La memoria si tiene per specie, con gli stadi letti da `specie.json` (la regola della memoria sta nella definizione della specie), non per il Goblin scritto nel codice.
  - Conteggio e generazione reagiscono agli eventi (`EnemyKilled` per le uccisioni dei Veterani, `DungeonReset` per la generazione, T-041), sottoscritti in `SimulationBuilder`; un test di livello 1 pubblica gli eventi e verifica il conteggio e i Veterani generati.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-046, T-041 · **Stato**: Da fare

## La nuova direzione (18/12/2026)

Da `docs/REQUISITI.md` 0.13 (D-86 … D-93, RF-130 … RF-141) e `docs/NUOVA_DIREZIONE.md` §3. **Aspetta**: la risposta della
persona che serve prima di cominciare il lavoro; i criteri sono scritti sulla proposta dell'analista. Ruolo: quello
dell'area (tabella «Area → ruolo»). Stato di tutte: Da fare.

### ND-01 Il dungeon senza regione: si entra e si esce dall'altare

- **Descrizione**: D-86, D-87, RF-130. La regione esce dal gioco: dai dati, dai luoghi e dalle uscite del dungeon, che oggi portano nella regione.
- **Criteri di accettazione**:
  - Nei dati di gioco non c'è più nessuna regione: il dungeon ha la sua definizione (piani, gruppi di stanze, specie per piano, bottino) senza passare da una regione, e la validazione all'avvio non trova errori.
  - Dall'ingresso del piano 1, dall'estrazione da una stanza di riposo e dall'uscita dopo il boss si arriva davanti al portale della città, non più in una regione.
  - Nessun passaggio, portale o menu porta in una regione; cercando il luogo «regione» nei sorgenti C# fuori dai test e nei dati non si trova niente, salvo la conversione dei salvataggi.
  - Una partita salvata prima di questa card si apre (D-50): chi era nella regione si ritrova davanti al portale della città.
  - Prova del motore (estrazione e uscita dal piano 1 → città) e prova di livello 1 della conversione, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-035 (cambiata), T-039 · **Aspetta**: — · **Stato**: Da fare

### ND-02 L'altare col portale del dungeon

- **Descrizione**: D-87: in cima alla città verticale c'è l'altare col portale del dungeon. Serve a SNZ-141.
- **Criteri di accettazione**:
  - Un modello voxel dell'altare col portale, nello stile del gioco e con la sua tavolozza, che da lontano si riconosce come la meta in cima alla città.
  - Il portale ha un effetto che si muove (luce o vortice), leggero: resta fluido nelle tre qualità grafiche.
  - Il dato del portale della città usa il modello nuovo; collisione e invito restano giusti; controlli dei livelli verdi.
  - `strumenti/verifica_modelli` verde, elenco degli asset aggiornato.
  - Render per la persona (nello scratchpad o in `mockups/proposte/`), che approva.
- **Area**: Asset · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: — · **Aspetta**: — · **Stato**: Da fare

### ND-03 L'albero della classe: nodi, punti e sblocchi

- **Descrizione**: D-90, RF-139: ogni classe ha nei dati un albero di nodi da sbloccare coi suoi punti. Qui le regole e i dati; il contenuto degli alberi è ND-06, la schermata ND-09.
- **Criteri di accettazione**:
  - Ogni classe ha nei dati il suo albero: nodi con un costo in punti, i prerequisiti (altri nodi) e un effetto: sblocca un'abilità, applica un potenziamento (un modificatore già registrato) o sblocca una sottoclasse.
  - La validazione all'avvio segnala un nodo con un prerequisito che non esiste, un ciclo di prerequisiti o un costo non positivo, con file, nodo e motivo.
  - Ogni personaggio ha, per ogni classe, i suoi punti non spesi e i nodi sbloccati; restano dopo il salvataggio, dopo la morte e dopo il reset.
  - Con punti sufficienti e prerequisiti sbloccati, sbloccare un nodo toglie il costo dai punti di quella classe e lo segna sbloccato; altrimenti è rifiutato con il motivo («Punti insufficienti», «Serve prima: ‹nodo›») e niente cambia.
  - I punti di una classe si spendono solo nel suo albero; un potenziamento vale nelle run fatte con quella classe e non con le altre.
  - Decide l'ospite; prova di livello 1 sulle regole e prova di rete (lo sblocco chiesto da un client), viste rosse prima.
  - Nessun ramo del codice sugli ID di classi o nodi (E-1): un nodo di prova aggiunto ai dati, coi suoi testi, compare senza toccare il codice.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-019 (cambiata), T-020 · **Aspetta**: — · **Stato**: Da fare

### ND-04 I punti di classe a fine run

- **Descrizione**: D-90, RF-138: ogni run dà punti alla classe con cui si è fatta.
- **Criteri di accettazione**:
  - Quando un giocatore esce dal dungeon (estrazione, uscita dal piano 1, uscita dopo il boss) la sua run finisce e riceve i punti della classe con cui l'ha fatta, secondo la regola dei parametri (che cosa conta lo fissa il Game designer); compare «‹Classe›: +N punti».
  - I punti vanno solo a quella classe; le altre non cambiano.
  - Una run finita con la morte, anche divorati dal reset, dà i punti dimezzati (D-96: la metà, parametro, arrotondata per difetto).
  - Ogni giocatore riceve i suoi: due giocatori nella stessa spedizione con classi diverse ricevono ognuno i punti della sua.
  - Chi esce dalla partita a metà run e rientra (RF-03) continua la stessa run; i punti arrivano una volta sola.
  - La fine della run pubblica un evento di dominio, a cui i punti reagiscono.
  - Prova di livello 1 sulla regola, prova del motore (estrazione → punti) e prova di rete con due giocatori, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-03, T-041, DG-13 · **Aspetta**: — (PA-37 (a) deciso: D-96) · **Stato**: Da fare

### ND-05 Niente più esperienza e livello del personaggio

- **Descrizione**: D-90, RF-137: tutta la crescita è per i punti di classe; esperienza e livello di T-014 escono dal gioco.
- **Criteri di accettazione**:
  - Uccidere un nemico non dà esperienza, e non compare più nessun avviso «Livello N».
  - Il personaggio non ha più livello né esperienza: vita massima, danno e le altre statistiche vengono dalla classe della run, dai potenziamenti sbloccati nel suo albero e dall'equipaggiamento. Un test di livello 1 lo verifica con e senza un nodo che dà vita.
  - Le abilità sbloccate a un livello (T-019, T-020) diventano nodi dell'albero: la prima già sbloccata, la seconda da sbloccare.
  - Nei parametri non restano soglie di esperienza né aumenti per livello.
  - Un salvataggio di prima si apre (D-50): esperienza e livello spariscono e diventano punti della classe che il personaggio aveva, come dice D-96: 1 punto per ogni livello oltre il primo; le abilità già sbloccate restano sbloccate. Prova su un file campione.
  - Nessun testo a schermo parla del livello del personaggio (il livello di difficoltà del dungeon resta).
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-03, ND-04 · **Aspetta**: — (PA-37 (b) deciso: D-96) · **Stato**: Da fare

### ND-06 Gli alberi delle due classi base

- **Descrizione**: D-90, D-91, D-95 (era PA-31): il contenuto degli alberi della MVP. Esegue: `game-designer`. Card: SNZ-346.
- **Criteri di accettazione**:
  - Ognuna delle 2 classi base, Guerriero e Arciere, ha un albero di 6-8 nodi: le 2 abilità di oggi (la prima già sbloccata), almeno 2 potenziamenti e 1 sottoclasse, con effetti già registrati.
  - Ogni sottoclasse è una classe nei dati, con la classe madre, l'equipaggiamento base, le sue abilità e un suo albero di almeno 3 nodi.
  - Costi dei nodi e regola dei punti per run stanno nei dati e nei parametri; una tabella dice in quante run si sblocca la sottoclasse, e la persona la approva.
  - Nomi e descrizioni dei nodi in italiano e in inglese.
  - La validazione all'avvio non trova errori.
- **Area**: — (Esegue: `game-designer`) · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-03 · **Aspetta**: — (PA-31 deciso: D-95) · **Stato**: Da fare

### ND-07 La sottoclasse sbloccata diventa una classe con cui partire

- **Descrizione**: D-91: una sottoclasse sbloccata resta per sempre e si può scegliere per la run dopo.
- **Criteri di accettazione**:
  - Sbloccando il nodo di una sottoclasse, la sottoclasse diventa una classe sbloccata del personaggio, per sempre; compare «Sottoclasse sbloccata: ‹nome›».
  - Con la sottoclasse si gioca con le sue abilità e il suo equipaggiamento base, e i punti di quelle run vanno al suo albero.
  - Prima dello sblocco non si può scegliere; dopo sì, anche dopo la morte, il reset e il salvataggio.
  - Nessun ramo del codice sulla sottoclasse: è una classe dei dati.
  - Prova di livello 1 e prova di rete, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-03, ND-06 · **Aspetta**: — · **Stato**: Da fare

### ND-08 La scelta della classe prima di ogni run

- **Descrizione**: D-91, RF-140: la classe si sceglie all'altare, prima di attraversare il portale.
- **Criteri di accettazione**:
  - Prima di entrare nel dungeon dal portale il giocatore sceglie la classe della run fra le sue classi sbloccate; quella della run di prima è già proposta.
  - La run si fa con quella classe: abilità, statistiche e potenziamenti del suo albero; durante la run la classe non cambia.
  - Le abilità delle altre classi non si usano; l'equipaggiamento resta addosso.
  - Equipaggiamento base (D-97): chi non ha addosso un'arma adatta alla classe scelta riceve gratis l'arma e l'armatura base della classe; chi ha di meglio lo tiene.
  - Dopo l'uscita si può scegliere di nuovo.
  - Decide l'ospite; prova di livello 1, prova del motore e prova di rete, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-01, ND-07 · **Aspetta**: — (PA-39 deciso: D-97) · **Stato**: Da fare

### ND-09 La schermata dell'albero della classe

- **Descrizione**: RF-139, DIR-02 («in città ti sistemi la classe»). Si apre alla gilda (D-98, era PA-42).
- **Criteri di accettazione**:
  - Si apre con E alla gilda (D-98); nel dungeon non si apre.
  - Mostra le classi sbloccate del personaggio; per ognuna l'albero coi nodi, il costo, i prerequisiti e i punti non spesi; nodi sbloccati, disponibili e bloccati si distinguono a colpo d'occhio.
  - Scegliendo un nodo disponibile e confermando, il nodo si sblocca (ND-03) e la schermata si aggiorna; un nodo non disponibile mostra il motivo.
  - Si usa con mouse e con controller; testi in italiano e in inglese.
  - Si costruisce dai dati: la stessa schermata serve ogni classe, senza rami del codice sulla classe.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-03 · **Aspetta**: — (PA-42 deciso: D-98) · **Stato**: Da fare

### ND-10 La schermata della scelta della classe all'altare

- **Descrizione**: D-91: la scelta di ND-08 a schermo.
- **Criteri di accettazione**:
  - Avvicinandosi al portale compare l'invito; con E si apre la scelta: le classi sbloccate con il nome, una riga di descrizione e le abilità sbloccate; la classe dell'ultima run è evidenziata.
  - Confermando si entra nel dungeon (poi la scelta del piano di rientro, SNZ-173); annullando si resta all'altare.
  - Si usa con mouse e con controller; testi in italiano e in inglese; l'elenco si costruisce dai dati.
- **Area**: UI · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-08 · **Aspetta**: — · **Stato**: Da fare

### ND-11 Creazione del personaggio: la classe di partenza non è più fissa

- **Descrizione**: RF-141: alla creazione si sceglie la classe di partenza, che poi si cambia all'altare; il job resta fisso.
- **Criteri di accettazione**:
  - La schermata di T-013 chiede nome, razza, job e classe di partenza (solo fra le classi base; le sottoclassi non compaiono).
  - Sotto la classe c'è la riga «La classe si cambia prima di ogni run»; sotto il job «Il job non si cambia».
  - La classe scelta è la prima classe sbloccata del personaggio, con 0 punti.
  - Il criterio di T-013 «Dopo la creazione classe e job non si cambiano più» vale solo per il job.
- **Area**: UI · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: ND-08 · **Aspetta**: — · **Stato**: Da fare

### ND-12 Le risorse nei piani del dungeon

- **Descrizione**: D-86, RF-132: senza regione, minerali ed erbe si raccolgono nel dungeon.
- **Criteri di accettazione**:
  - La composizione di ogni piano mette nodi di minerale e di erba e oggetti distruttibili nei punti segnati nelle stanze (con il level designer), nel numero dei dati del piano; con lo stesso seme, gli stessi nodi.
  - Si raccolgono come in T-034; un nodo raccolto resta esaurito fino al reset (nel dungeon non ricresce a giorni).
  - Al reset nodi e distruttibili tornano, col seme nuovo.
  - Tutti i giocatori vedono lo stesso stato dei nodi.
  - Prova di livello 1 e prova del motore (raccolta, rientro nella stessa settimana, reset), viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-01, T-034, T-039 · **Aspetta**: — · **Stato**: Da fare

### ND-13 Il controllo che tutto il bottino si possa vendere

- **Descrizione**: D-89, RF-133: si vende quasi tutto, quindi ogni oggetto del dungeon deve avere un compratore.
- **Criteri di accettazione**:
  - All'avvio la validazione dei dati segnala ogni oggetto che può comparire nel dungeon (bottino dei piani, dei nemici, dei nodi) che nessun mercante compra e che non è marcato non vendibile, con file, oggetto e motivo.
  - Un oggetto marcato non vendibile non compare in nessuna lista «Vendi».
  - Prova: un oggetto di prova nel bottino, senza compratore, fa fallire la validazione; vista rossa prima.
- **Area**: Strumenti · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: — · **Aspetta**: — · **Stato**: Da fare

### ND-14 Chi compra il bottino e a quanto

- **Descrizione**: D-88, D-89: il bottino si vende, e con le monete si sblocca l'hub. Esegue: `game-designer`.
- **Criteri di accettazione**:
  - Ogni oggetto del bottino del dungeon ha almeno un compratore fra fabbro ed erborista (o è marcato non vendibile) e un prezzo nella sua definizione; la validazione di ND-13 è verde.
  - Una tabella dice in quante run di vendite si paga il prezzo dell'hub (PA-34) e la persona la approva.
- **Area**: — (Esegue: `game-designer`) · **MVP**: Sì · **Priorità**: Media · **Dipendenze**: ND-12, ND-13 · **Aspetta**: PA-34 · **Stato**: Da fare

### ND-15 Cominciare, rinascere e dormire in città

- **Descrizione**: RF-131, PA-36: senza campo base condiviso, prima dell'hub si comincia, si rinasce e si dorme in città (proposta: la locanda).
- **Criteri di accettazione**:
  - Una partita nuova e un personaggio nuovo cominciano in città, alla locanda, di giorno.
  - Alla morte, e da divorati dal reset, chi non ha l'hub rinasce al letto della locanda; chi ce l'ha, al letto del suo hub.
  - Si dorme al letto della locanda o dell'hub; la giornata si chiude quando tutti i presenti dormono, ognuno nel suo letto (RF-32).
  - La locanda ha almeno 4 letti: il level designer la mette nella città di oggi, e SNZ-141 la riprende.
  - Prova del motore e prova di rete, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-042, T-023 · **Aspetta**: PA-36 · **Stato**: Da fare

### ND-16 L'hub personale: un luogo per ogni giocatore

- **Descrizione**: D-88, RF-134: l'hub non è più del gruppo: ogni giocatore ha il suo. Con la rete.
- **Criteri di accettazione**:
  - Ogni giocatore ha un hub suo: un luogo a sé, caricato dall'ospite per lui, con il suo stato (letto, lotto, postazione) nel salvataggio, legato al giocatore.
  - Due giocatori nei rispettivi hub stanno in due luoghi diversi e non si vedono.
  - (PA-33, proposta) Un compagno entra nell'hub di un altro solo quando il proprietario è dentro, e non usa le sue postazioni né il suo deposito.
  - Un giocatore nuovo che si unisce alla partita ha il suo hub, bloccato.
  - Città, dungeon e 4 hub caricati insieme hanno posti diversi (A-22); prova di livello 1.
  - Prova di rete con due giocatori ognuno nel suo hub, vista rossa prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-035 (cambiata) · **Aspetta**: PA-33 · **Stato**: Da fare

### ND-17 Sbloccare l'hub con le monete

- **Descrizione**: D-88, RF-134: l'hub si paga con le monete delle vendite; prima non si lavora.
- **Criteri di accettazione**:
  - All'accesso dell'hub in città, chi non l'ha ancora sbloccato vede «Hub: ‹prezzo› monete»; con monete sufficienti conferma e lo sblocca: le monete si tolgono a lui solo, e si entra.
  - Senza abbastanza monete compare «Monete insufficienti: ne servono ‹prezzo›» e niente cambia.
  - Il prezzo è un parametro.
  - Prima dello sblocco non si entra nell'hub e nessuna postazione dei job si usa; in città si compra e si vende come sempre.
  - Lo sblocco è del solo giocatore e resta nel salvataggio.
  - Decide l'ospite; prova di livello 1, prova del motore e prova di rete, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-16, T-031 · **Aspetta**: PA-34 · **Stato**: Da fare

### ND-18 Il campo base diventa l'hub personale

- **Descrizione**: D-88, PA-33: il luogo di T-024 diventa il modello dell'hub di ciascuno.
- **Criteri di accettazione**:
  - Prima di costruire c'è una pianta approvata dalla persona.
  - Conca, cascata e laghetto di T-024 restano; la casa comune diventa la casa del giocatore, con un letto e il posto del deposito (se PA-35 lo apre anche da casa).
  - C'è un lotto per la postazione del job (ND-19) e lo spazio libero per campo e cucina di dopo la MVP (DIR-03).
  - Non ci sono la grande cassa né un baule del gruppo; le casse rimaste sono arredo.
  - Il passaggio nella roccia porta all'accesso dell'hub in città.
  - I controlli dei livelli sono verdi; i fotogrammi al secondo restano quelli di T-024.
- **Area**: Mondo · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: T-024, ND-16 · **Aspetta**: PA-33, PA-34 · **Stato**: Da fare

### ND-19 La postazione del job nell'hub

- **Descrizione**: D-88, D-92, RF-135: nell'hub il proprietario costruisce la postazione del suo job.
- **Criteri di accettazione**:
  - Nell'hub sbloccato il proprietario costruisce sul lotto, con monete e materiali come in T-026, la postazione del suo job: la scelta offre solo quella (Fucina per il Fabbro, Laboratorio per l'Alchimista).
  - Nell'hub di un altro non si costruisce niente.
  - La postazione è del proprietario e resta nel salvataggio; usarla segue T-027 e T-028.
  - Le lavorazioni prendono i materiali dallo zaino (e dal deposito, se PA-35 lo apre anche da casa).
  - Prova di livello 1 e prova di rete, viste rosse prima.
- **Area**: Gameplay · **MVP**: Sì · **Priorità**: Alta · **Dipendenze**: ND-17, ND-18, T-026, T-027, T-028 · **Aspetta**: PA-34 · **Stato**: Da fare

## Dopo la MVP

### T-048 Mutazioni dalla storia del dungeon
- **Descrizione**: i goblin sviluppano mutazioni scelte da ciò che è successo nel dungeon (D-20, D-31).
- **Criteri di accettazione**:
  - Esistono almeno 3 mutazioni (es. resistenza fisica, resistenza magica, attacco in gruppo), almeno una visibile e una nascosta.
  - La scelta dipende dalla storia registrata (es. se i giocatori morti erano soprattutto da mischia, cresce la probabilità della resistenza fisica), con le regole del parametro.
  - Le mutazioni della specie restano dopo il reset.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Alta · **Dipendenze**: T-047 · **Stato**: Da fare

### T-049 Terzo stadio: Goblin Capo
- **Descrizione**: completa l'albero del goblin (D-20).
- **Criteri di accettazione**:
  - Un Veterano che raggiunge la seconda soglia diventa Goblin Capo, con aspetto proprio.
  - Il Capo rende più forti i goblin vicini (parametro).
  - La memoria della specie (T-047) conta anche i Capi.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-047 · **Stato**: Da fare

### T-050 Evoluzione per vittorie e per tempo
- **Descrizione**: le altre due cause dell'evoluzione (D-18).
- **Criteri di accettazione**:
  - Un goblin che sopravvive a uno scontro in cui il gruppo fugge guadagna punti di evoluzione (parametro).
  - Il tempo di gioco passato **con almeno un giocatore nel dungeon** dà punti di evoluzione; senza nessuno dentro o a gioco chiuso no. *(Cambiato il 15/12/2026: lo stato «in attesa di reset» non c'è più.)*
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-047 · **Stato**: Da fare

### T-051 NPC assunto in una struttura di job
- **Descrizione**: un NPC assunto lavora nella struttura di un job che nessun personaggio ha (D-36): serve a chi gioca da solo o in pochi.
- **Criteri di accettazione**:
  - In città si può assumere un NPC con un job, pagandolo nella misura del parametro.
  - L'NPC assunto produce, nella struttura del suo job, un oggetto al giorno fra quelli scelti dal gruppo, consumando i materiali dal baule.
  - Senza materiali nel baule l'NPC non produce e lo segnala.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Alta · **Dipendenze**: T-027, T-028 · **Stato**: Da fare

### T-052 Sottoclassi

> **Annullata il 18/12/2026**: la sottoclasse si sblocca nell'albero e diventa una classe di partenza (ND-03, ND-06, ND-07).
- **Descrizione**: specializzazione della classe (pilastro 4).
- **Criteri di accettazione**:
  - Al livello del parametro ogni personaggio sceglie una sottoclasse fra almeno 2 della sua classe.
  - La sottoclasse aggiunge almeno un'abilità; la scelta è definitiva.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-019, T-020 · **Stato**: Da fare

### T-053 Relazioni con gli NPC: dialoghi e regali
- **Descrizione**: le relazioni oltre la compravendita (pilastro 5).
- **Criteri di accettazione**:
  - Ogni mercante ha dialoghi che cambiano con la reputazione.
  - Un regalo gradito aumenta la reputazione, uno sgradito la diminuisce; ogni mercante ha i suoi gusti.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-031 · **Stato**: Da fare

### T-054 Musica ed effetti sonori
- **Descrizione**: l'audio, con il tono cozy/cupo (D-32).
- **Criteri di accettazione**:
  - Musica diversa per campo base, città, regione e dungeon.
  - Effetti per attacchi, colpi subiti, morte, raccolta, costruzione.
  - Volume di musica ed effetti regolabile separatamente nelle opzioni.
- **Area**: Audio · **MVP**: No · **Priorità**: Media · **Dipendenze**: T-001 · **Stato**: Da fare

### T-055 Rimappatura dei comandi
- **Descrizione**: scegliere i propri tasti.
- **Criteri di accettazione**:
  - Dalle opzioni si cambia il tasto o il pulsante di ogni azione; un tasto già usato chiede conferma dello scambio.
  - La scelta resta alla riapertura; "Ripristina" torna ai comandi di partenza.
- **Area**: UI · **MVP**: No · **Priorità**: Bassa · **Dipendenze**: T-007 · **Stato**: Da fare

### T-056 Automazione della base
- **Descrizione**: catene di lavoro fra NPC (pilastro 6). Da dettagliare col Game designer (D-46).
- **Criteri di accettazione**:
  - Un NPC raccoglitore porta i materiali al baule, e l'NPC di una struttura li usa senza intervento dei giocatori.
  - I giocatori assegnano a ogni NPC una priorità di lavoro.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Bassa · **Dipendenze**: T-051 · **Stato**: Da fare

### T-057 Gilda e spedizioni automatiche
- **Descrizione**: mandare NPC nel dungeon (pilastri 6 e 7). Da dettagliare col Game designer (D-46).
- **Criteri di accettazione**:
  - Si forma una squadra di NPC, la si equipaggia e la si manda in un dungeon scoperto.
  - Al rientro (dopo i giorni del parametro) la squadra porta bottino o perdite, secondo forza della squadra e memoria evolutiva del dungeon.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Bassa · **Dipendenze**: T-051, T-041 · **Stato**: Da fare

### T-058 Stagioni
- **Descrizione**: il calendario a stagioni, escluso dalla MVP (D-23).
- **Criteri di accettazione**:
  - L'anno ha 4 stagioni di un numero di giorni del parametro; chi consulta un orologio legge stagione e giorno (D-56).
  - Ogni stagione cambia almeno l'aspetto della regione e le risorse disponibili.
- **Area**: Gameplay · **MVP**: No · **Priorità**: Bassa · **Dipendenze**: T-023 · **Stato**: Da fare
