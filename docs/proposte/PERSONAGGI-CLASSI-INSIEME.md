# Le classi insieme — che cosa chiedono le undici schede

> **Nota del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»). Le schede di nove classi sono state scritte in
> parallelo da quattro character designer, sul modello di `PERSONAGGI-GUERRIERO-ARCIERE.md` (approvata):
> `PERSONAGGI-SPADACCINO-SHINOBI.md`, `PERSONAGGI-MONACO-ONMYOJI.md`, `PERSONAGGI-MIKO-TAIKO.md`,
> `PERSONAGGI-ARTIFICIERE-PALADINO-NEGROMANTE.md`, approvate insieme a questa nota. Questa nota le mette a confronto. Dice
> che cosa chiedono **insieme** al gioco, dove si **pestano i piedi** e come propongo di risolverlo. Le decisioni
> sono **CI-1 … CI-8** (§5). Dove una scheda e questa nota non vanno d'accordo, **vale questa nota**: le schede
> si correggono quando le approvi.

## 1. Due fatti del codice, verificati

Le schede avevano dei dubbi. Li ho controllati in `AbilityService.Use` e in `TargetFinder`:

1. **Un `modifier` va già sul nemico colpito.** Tutti gli effetti di un'abilità vanno agli **stessi
   bersagli**: a chi la usa se la forma è `self`, altrimenti a chi sta nella forma. Quindi la Freccia che
   azzoppa, il Metsubushi, le maledizioni, l'Aura del sigillo e il Rombo **non chiedono niente di nuovo**: solo
   la statistica giusta (la velocità arriva con SNZ-115). Il rovescio: **un'abilità non può colpire il nemico e
   insieme dare qualcosa a chi la usa**. Il drenaggio del Mietitore e il Passo indietro (scatto + freccia)
   chiedono quindi un'abilità **in due tempi** (CI-3).
2. **I colpi ad arco prendono anche i compagni.** `TargetFinder` prende ogni `Hurtbox` nell'arco, senza
   guardare da che parte sta. È così già oggi per l'attacco base: in gruppo, un colpo di spada che passa su un
   compagno lo ferisce. Con il Fendente largo (200°), l'Onda del tamburo (360°) e le cure ad area diventa un
   problema di tutti. Serve un **lato** su ogni forma (CI-2). Questo vale anche **oggi**, fuori dalle schede: lo
   segnalo alla squadra come possibile difetto.

## 2. I sistemi che le classi chiedono insieme

Ogni sistema qui sotto lo chiedono **almeno due** schede. Va fatto **una volta sola**, coi nomi che propongo.

| Sistema | Nome unico | Lo chiedono | Nota |
|---|---|---|---|
| Il **lato** del bersaglio: nemici, alleati o tutti | `affects`: `enemies` (se manca), `allies`, `all` | tutte le abilità ad area; Miko e Taiko per prime | CI-2. È anche la correzione del §1.2 |
| La **forma del cerchio** intorno a sé o dove arriva il colpo | **`circle`** (già nominata in ARCHITETTURA, tabella dei bersagli delle abilità), non `area` | Polvere Nera, Paladino, Lanciere, Miko, Taiko, Aura del Goblin Capo | la scheda dell'Artificiere scrive `area`: si corregge |
| Lo **scatto** come effetto | `dash`, che chiama il movimento di SNZ-113 | Passo indietro (Arciere), Taglio di passaggio (Spadaccino), Passo del vento (Monaco) | uno solo, con la direzione nei dati |
| Abilità **in due tempi** | `then`: una seconda forma con i suoi effetti | Passo indietro, drenaggio del Mietitore, Patto di sangue | CI-3 |
| Gli **alleati** che combattono | `summon` | Cacciatore, Karakuri, Evocatore, Signore delle Ossa | un solo sistema, già proposto dalla scheda dell'Artificiere (AR-1) |
| L'**aggro** | `taunt` | Guardiano, Votato | i nemici col cervello `chaser` scelgono chi seguire |
| Lo **scudo** | un posto `offhand` nell'equipaggiamento, famiglia `shield` | Guardiano, Paladino | uno scudo, due classi |
| Le abilità **a carica** | tenere premuto | Tiratore, Ronin | |
| La **catena** di colpi o la sequenza | un'abilità che cambia se ripremuta | Danzalame, Elementalista | |
| Le **zone posate** a terra | trappole, fumo, chiodi, cerchi | Cacciatore, Sabotatore, Via della Purificazione | |
| Lo stato **«bloccato»** | fermo e senza attacchi | Via dei Sigilli, Tuono | |
| La **furtività** | i nemici non vedono chi è velato | Assassino | deve restare diversa dal passivo degli Elfi (la scheda lo spiega) |

Restano di **una sola** classe: il danno restituito (Pugno di Ferro), il danno secondo il grado del nemico
(Giudice), il colpo alle spalle (Assassino), la barriera (Purificazione), la spinta (Tuono), il ritmo (Ritmo di
Guerra), più proiettili insieme (Sabotatore).

## 3. Gli agganci (socket)

Le schede ne hanno inventati sei, coi nomi della funzione (PA-R5). Ne propongo **cinque**:

| Socket | Dove | Che cosa ci va |
|---|---|---|
| `socket_mano_arma` | mano destra, al centro della presa | l'arma principale (CL-3, approvato) |
| `socket_mano_secondaria` | mano sinistra | arco, scudo, seconda lama, ventaglio (CL-3, approvato) |
| `socket_fianco` | fianco **destro**, un po' dietro | faretra, borsa dei kunai, lanterna (CL-3, approvato) |
| `socket_fodero` | fianco **sinistro** | il fodero della katana, la lama corta; **sostituisce `socket_arma_corta`** della scheda dello Shinobi |
| `socket_schiena` | la schiena | tamburo, zaino d'ingranaggi; c'è già nelle schede delle razze (KP-6, TG-6) |

`socket_arma_riposo` resta per l'arma lunga **sulla schiena**. Quando sulla schiena c'è già il tamburo o lo
zaino, l'arma lunga va **al fianco** (CI-5): come per Kappa e Tengu, decide il corpo. Il socket `mano` delle bende
del Monaco è un socket **del corpo** (STILE-VOXEL §10.1), non dell'equipaggiamento: va bene così.

## 4. Le fasce delle sottoclassi: 23 colori sono troppi

CL-5 dà a ogni sottoclasse **una fascia col suo colore e il suo simbolo**. Le schede ne usano 23, e si
pestano i piedi:

- **lavanda #978ea1**: Danzalame **e** Evocatore;
- **scuro #473e4a**: Assassino, Elementalista **e** Polvere Nera;
- **tre aranci**: Sabotatore, Ritmo di Guerra, Giudice;
- **due ocra**: Ronin e Pugno di Ferro;
- mancano nella tavolozza l'**arancio** del Sabotatore, il **giallo ottone**, il **rosa pesco** e il **verde
  acqua**.

Da lontano, nella terza persona, si distinguono forse **dieci** tinte, non 23. Propongo (CI-6):

- **il colore della fascia è della classe**: undici colori, uno per classe, ben distinti;
- **il simbolo è della sottoclasse**: due o tre simboli per classe, in chiaro sulla fascia.

Così di spalle si capisce **la classe** a colpo d'occhio, e la sottoclasse da vicino. Undici colori
sono molti meno da trovare: quelli col codice qui sotto sono già in tavolozza, gli altri li sceglie il Voxel
artist fra i toni che ci sono. **Cambia una decisione già approvata** (GA-8 dava un
colore a ogni sottoclasse di Guerriero e Arciere): per questo te lo chiedo.

Proposta dei colori di classe: Guerriero **rosso**, Arciere **verde bosco**, Spadaccino
**blu notte**, Shinobi **scuro** #473e4a, Monaco **ocra** #aa8737, Onmyoji **lavanda** #978ea1, Miko **oro**
#dcab48, Taiko **arancio brace** #cf7a35, Artificiere **marrone legno**, Paladino **bianco**, Negromante **viola
glicine** #7d5ba0. Le tinte esatte le fissa il Voxel artist con la tavolozza.

## 5. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **CI-1** | I sistemi del §2 si fanno **una volta sola**, coi nomi unici di quella tabella; le schede si correggono (`area` diventa `circle`, `socket_arma_corta` diventa `socket_fodero`) |
| **CI-2** | Ogni forma ha un **lato** (`affects`: nemici se manca, alleati, tutti). Oggi i colpi ad arco feriscono anche i compagni: lo segnalo alla squadra |
| **CI-3** | Un'abilità può avere **due tempi** (`then`), ognuno con la sua forma e i suoi effetti: scatto + freccia, colpo + cura a chi lo usa |
| **CI-4** | Le abilità **non chiedono l'arma** (MO-3 del Monaco, esteso a tutti): l'arma cambia l'aspetto e il danno, ma chi è disarmato può usarle tutte. Morire non toglie la classe |
| **CI-5** | Cinque socket dell'equipaggiamento (§3); se la schiena è occupata, l'arma lunga va al fianco |
| **CI-6** | **Il colore della fascia è della classe, il simbolo della sottoclasse**; undici colori presi dalla tavolozza. Corregge i colori di GA-8 |
| **CI-7** | Il **grigio acciaio** delle lame manca nella tavolozza (l'hanno notato tre schede): il Voxel artist propone due toni |
| **CI-8** | Le abilità di gruppo **prendono sempre anche chi le usa** (MK-1 della Miko, esteso a tutti): ogni classe serve anche a chi gioca da solo |
