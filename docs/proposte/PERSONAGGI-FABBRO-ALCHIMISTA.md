# Scheda — Fabbro e Alchimista

> **Proposta del Character designer, 13/12/2026, approvata dall'utente in chat il 14/12/2026.** Prima scheda dei job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5). Fabbro e Alchimista sono **i due job della MVP** (`blacksmith` e
> `alchemist` in `gioco/dati/job.json`, RF-11). Le loro card sono nello sprint 2 «Il giro in superficie»:
> **SNZ-27** (la Fucina), **SNZ-28** (il Laboratorio) e **SNZ-29** (la schermata di lavorazione). Questa scheda
> dà al Game designer e al Voxel artist la **fantasia** di ogni job, il **segno sul corpo**, il **gesto del
> lavoro**, **l'aspetto di ciò che si produce** e una **proposta di ricette**. I **numeri** (materiali,
> valori, prezzi) restano del Game designer. Fissa anche le **regole comuni a tutti i job** (§1), che le altre
> otto schede seguiranno. Le decisioni sono **JB-1 … JB-6** (regole comuni) e **FA-1 … FA-8** (i due job), in §6.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| I due job | solo l'`id` | `job.json` |
| Le regole | un job a testa, fisso; **solo chi ha il job** usa la sua struttura, gli altri leggono «Serve il job …»; due personaggi possono avere lo stesso job | D-27, D-36, RF-10, RF-52 |
| Esperienza del job | **non c'è**: i job non hanno livelli; l'esperienza è solo del combattimento | RF-12 |
| La città | la **bottega del fabbro** e quella dell'**erborista** vendono la versione di base; i prodotti dei giocatori sono **migliori** | RF-43, SNZ-30 |
| Strutture e ricette | `strutture.json` e `ricette.json` sono vuoti; la lavorazione consuma i materiali da un contenitore e consegna il prodotto | SNZ-26, SNZ-27 |
| Oggetti | `iron_ore`, `healing_potion` (cura 30), `iron_sword`, `short_bow`, `leather_armor`; **nessuna erba** | `oggetti.json` |
| Le armature si vedono? | **no**: un'armatura riduce il danno, ma sul corpo restano i vestiti scelti | `ItemDef`, SNZ-121 |
| Oggetti di scena già modellati | incudine, insegna della fucina, alambicco, ampolle, calderone, mortaio, bancone | `gioco/asset/modelli/amb_*` |

## 1. Regole comuni a tutti i job

**JB-1 — Il job non ha livelli, e non ne serve uno.** Un Fabbro cresce perché trova **materiali migliori**
(più a fondo nella regione e nel dungeon), non perché sale di livello. Le ricette sono tutte note dall'inizio;
quelle forti chiedono materiali rari. Così non serve un sistema nuovo, e il job resta legato all'esplorazione.

**JB-2 — Il segno del job sta sul corpo** (PERSONAGGI §5.1, C-4). È fatto di **moduli sui socket del corpo
che esistono già** (`busto`, `braccio`, `avambraccio`, `coscia`, `stinco`, `cappello`), che il job dichiara nei
dati (`marks` in `job.json`) e che il personaggio porta **sempre**: non si perde morendo, non si cambia. Vale
sopra i vestiti scelti e sopra ogni razza (le schede delle razze lo dicono già).

**JB-3 — Il gesto del lavoro.** Ogni job ha **un'animazione di lavoro** (`work_<job>`), che gira mentre la
schermata di lavorazione è aperta e per un attimo quando l'oggetto è pronto. **Gli attrezzi stanno nella
struttura, non nell'inventario**: il martello sta sull'incudine, il pestello nel mortaio; l'animazione li prende
sul `socket_mano_arma` e li rimette giù. L'arma del personaggio, intanto, va a riposo (`socket_arma_riposo`).
Niente oggetti in più da portare o da perdere.

**JB-4 — Chi passa vede che lavori.** La struttura in uso fa **fumo, scintille o vapore** (le particelle del
gioco) finché il lavoro è aperto: dal campo base si capisce chi sta lavorando, senza interfaccia.

**JB-5 — Ciò che fa un giocatore si riconosce.** Gli oggetti dei job dei giocatori hanno un **aspetto
diverso** da quelli della città, non solo numeri più alti (RF-43): la città vende il modello semplice, il job
fa quello rifinito. È una regola per il Voxel artist: **due modelli per ogni oggetto** che si vende in città
e si fa anche col job.

**JB-6 — Le armature si vedono** (proposta, dopo la MVP). Oggi l'armatura non cambia l'aspetto. Propongo che
un'armatura indossata **prenda il posto del vestito `top`** (e, per quelle pesanti, delle `shoes`), usando lo
stesso guardaroba dei vestiti (SNZ-121) e le stesse corporature (PA-R1). Tolta l'armatura, torna il vestito
scelto. È ciò che rende il Fabbro **visibile** sui compagni. Nella MVP le armature restano invisibili, come oggi.

## 2. Fabbro

### 2.1 Chi è

**Chi dà forma al ferro.** Il Fabbro di Sanzen non è un artigiano di corte: è chi ripara le lame dopo ogni
spedizione, con la fucina **accesa al campo base** e le mani sempre calde. Il gruppo torna, posa le armi rotte
sul bancone, e lui le rimette in sesto e ne fa di migliori.

- **Chi lo sceglie**: chi vuole **equipaggiare il gruppo**. Le armi e le armature della Fucina sono il modo più
  diretto per essere più forti.
- **In città**: la **bottega del fabbro** (SNZ-30) vende la versione semplice. Il fabbro della città è anche
  il **maestro** del job, quando ci saranno i maestri dei job.

### 2.2 Il segno: bruciature e polsini

Sul catalogo: «bruciature a scintilla sugli avambracci». In voxel:

- **Polsini di cuoio** `mod_avambraccio_polsino` (nuovo) sui due avambracci (socket `avambraccio`): una fascia
  4 × 2 × 4 bruno scuro appena sopra il polso, a specchio.
- **Tre puntini di bruciatura** (1 × 1, rosso cupo e ocra) sul dorso dell'avambraccio destro, sopra il polsino:
  stanno nel modulo, non nella pelle, così valgono per tutte le pelli e tutte le razze (anche le scaglie dei
  Ryujin e la pietra degli Iwabito).

### 2.3 Il gesto: `work_forge`

- Il Fabbro sta **di fianco all'incudine** (`amb_incudine`), il piede sinistro avanti.
- Prende il **martello** dall'incudine con la destra e batte **tre colpi** sul pezzo, alzando il braccio sopra
  la spalla; al terzo, **scintille** (JB-4). La sinistra tiene il pezzo con la tenaglia, bassa.
- Quando l'oggetto è pronto: lo **alza davanti a sé** e lo guarda di traverso, controllando il filo.
- **Modelli nuovi**: `amb_martello_fabbro` (impugnatura 8, testa 3 × 2 × 2) e `amb_tenaglia` (8, a forbice),
  che stanno appoggiati sull'incudine quando nessuno lavora.

### 2.4 Che cosa fa: le ricette della MVP (proposta per il Game designer, SNZ-27)

La card chiede **un'arma per classe e due armature**. Proposta, coi nomi e l'aspetto:

| Ricetta | Che cos'è | Aspetto (JB-5: diverso da quello della città) |
|---|---|---|
| **Spada temprata** | la spada del Guerriero, migliore di `iron_sword` | la stessa uchigatana di 15 voxel (GA-4), con la **linea di tempra** chiara lungo il filo (*hamon*) e la *tsuba* traforata |
| **Hankyu rinforzato** | l'arco dell'Arciere, migliore di `short_bow` | lo stesso hankyu di 22 (GA-6), con **anelli di ferro** alle punte e all'impugnatura |
| **Corazza di cuoio cucita** | armatura leggera, migliore di `leather_armor` | un *dō* di cuoio a strisce orizzontali, legate con cordoncino |
| **Corazza a lamelle di ferro** | armatura pesante | il *kozane*: piccole lamelle di ferro in file, legate col cordoncino nel **colore primario dei vestiti** |

- **Materiali**: il minerale di ferro c'è (`iron_ore`); le armature di cuoio chiedono anche **pelli**, che
  oggi non esistono. Proposta: nella MVP la corazza di cuoio usa **ferro e una stoffa** comprata in città;
  quando arriveranno il Conciatore e le pelli dei mostri, la ricetta di cuoio passa a lui (§5 del catalogo).
- **L'arco**: nel catalogo gli archi sono del Falegname. Nella MVP non c'è: l'arco **rinforzato col ferro**
  resta al Fabbro anche dopo, e gli archi **di legno** andranno al Falegname. Così i due job non si
  sovrappongono.

### 2.5 Pose ed espressioni

- Mentre lavora: **occhi stretti** contro il calore; al pezzo pronto, **un mezzo sorriso**.
- Nessuna posa in combattimento: il job non tocca la classe (C-3 del catalogo).

## 3. Alchimista

### 3.1 Chi è

**Chi conosce le erbe.** L'Alchimista di Sanzen sta fra il farmacista di villaggio e lo studioso: raccoglie
erbe nella regione, le pesta, le distilla, e ne fa **pozioni in zucche da viaggio**. È chi tiene in vita il
gruppo fra un dungeon e l'altro.

- **Chi lo sceglie**: chi vuole **sostenere il gruppo**, anche senza una classe di supporto.
- **In città**: la **bottega dell'erborista** (SNZ-30) vende le pozioni semplici. L'erborista della città è il
  maestro del job, quando ci saranno.

### 3.2 Il segno: dita macchiate e borsa delle erbe

- **Dita macchiate di colore**: un modulo `mod_mano_macchie` sulle due mani, con **tre voxel di colore** (verde
  erba, viola, ambra) sulla punta delle dita. Serve un socket del corpo **sulla mano** (`mano`): è lo stesso che
  la scheda del Monaco chiede per le bende (MO-2), uno solo per tutti e due.
- **Una borsetta di stoffa** al cinturone, sul socket `coscia` sinistro (2 × 3 × 2, color lino), con un
  rametto che esce: si vede di spalle.

### 3.3 Il gesto: `work_alchemy`

- L'Alchimista sta **davanti al mortaio** (`amb_mortaio`) sul bancone, poi passa al **calderone**
  (`amb_calderone`): due tempi.
- Primo: **pesta** nel mortaio col pestello, gomito alto, tre volte.
- Secondo: **versa** nel calderone e **mescola** con un mestolo, in cerchio; il calderone **fa vapore** colorato
  (JB-4), del colore della pozione che si sta facendo.
- Quando è pronta: **tappa la zucca** col pollice e la **scuote** vicino all'orecchio.
- **Modelli nuovi**: `amb_pestello` (5 × 1 × 1) e `amb_mestolo` (9), appoggiati nel mortaio e nel calderone.

### 3.4 Che cosa fa: le ricette della MVP (proposta per il Game designer, SNZ-28)

La card chiede una **cura più forte** di quella della città e una **seconda pozione dall'effetto diverso**.
Tutte e due coi soli effetti di oggi (`heal`, `modifier`):

| Ricetta | Che cosa fa | Con che cosa si fa | Aspetto |
|---|---|---|---|
| **Decotto di cura** | cura più di `healing_potion` | `heal` | **zucca da viaggio** (*hyōtan*) a due bolle, 3 × 6 × 3, con un tappo di sughero e un **nastro rosso** al collo |
| **Tonico del bue** | per qualche tempo i colpi fanno di più | `modifier` su `damage` | la stessa zucca col **nastro ambra** |

- **La pozione della città** (`healing_potion`) resta una **fiala di vetro** semplice (le `amb_ampolle` già
  modellate). Il job fa la zucca: si riconosce nella mano (JB-5).
- **Il colore del nastro dice l'effetto**: rosso cura, ambra forza; dopo: azzurro difesa, verde velocità. È una
  regola per tutte le pozioni future, e si legge anche a chi ha difficoltà coi colori perché ogni nastro ha
  anche **un nodo diverso** (uno, due, tre giri).
- **Materiali**: servono **erbe**, che oggi non ci sono. Proposta per la regione della MVP: due erbe, la
  **foglia di yomogi** (artemisia, per la cura) e la **radice di zenzero selvatico** (per il tonico), dai nodi
  di erbe che ricrescono (RF-62). I Kodama li fanno ricrescere prima (KD-1).

### 3.5 Pose ed espressioni

- Mentre lavora: **lingua fra i denti**, concentrata; al vapore, **arriccia il naso**.
- Il gesto di **bere una pozione** (oggi non c'è ancora un'animazione) sarà comune a tutti, non del job: chi ha il job **non beve
  meglio**, fa pozioni migliori.

## 4. Che cosa serve, in pratica

**Per la MVP (SNZ-27, SNZ-28, SNZ-29):**

1. **Game designer**: i numeri delle quattro ricette della Fucina e delle due del Laboratorio; le due erbe in
   `oggetti.json` e nei nodi della regione; la stoffa in vendita in città.
2. **Voxel artist**: le versioni del job (JB-5) di spada, hankyu, le due corazze (come oggetti a terra e
   nell'inventario), la zucca con i due nastri; il martello, la tenaglia, il pestello, il mestolo.
3. **Developer Godot**: mostrare un'animazione mentre la schermata di lavorazione è aperta (JB-3); le
   particelle della struttura in uso (JB-4).

**Dopo la MVP**: i segni del job sul corpo (JB-2, con il socket `mano` da confermare con l'architetto), le
animazioni di lavoro coi modelli degli attrezzi, le armature visibili (JB-6), i maestri dei job.

## 5. Che cosa non cambia

Gli ID `blacksmith`, `alchemist`, `iron_sword`, `short_bow`, `leather_armor`, `healing_potion`, `iron_ore`; le
regole dei job esclusivi (D-27, D-36); la schermata di lavorazione comune (SNZ-29), che non ha rami per job.

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **JB-1** | I job **non hanno livelli**: si cresce coi materiali, le ricette sono tutte note dall'inizio |
| **JB-2** | Il segno del job sono **moduli sui socket del corpo**, dichiarati in `job.json` (`marks`), sempre addosso, non si perdono morendo |
| **JB-3** | Ogni job ha la sua **animazione di lavoro**; gli **attrezzi stanno nella struttura**, non nell'inventario |
| **JB-4** | La struttura in uso fa **fumo, scintille o vapore**: si vede chi lavora |
| **JB-5** | Gli oggetti fatti col job hanno un **aspetto diverso** da quelli della città: due modelli per oggetto |
| **JB-6** | Dopo la MVP le **armature si vedono**: prendono il posto del vestito `top` (e delle scarpe, le pesanti) |
| **FA-1** | **Fabbro**: chi ripara e forgia al campo base; segno: **polsini di cuoio e bruciature** sugli avambracci |
| **FA-2** | Il gesto del Fabbro: **tre colpi** di martello all'incudine, scintille al terzo; martello e tenaglia sull'incudine |
| **FA-3** | Ricette della Fucina: **Spada temprata** (con l'*hamon*), **Hankyu rinforzato** (anelli di ferro), **Corazza di cuoio cucita**, **Corazza a lamelle di ferro** (*kozane*, cordoncino nel colore dei vestiti) |
| **FA-4** | L'arco **rinforzato col ferro** resta del Fabbro anche dopo; gli archi **di legno** saranno del Falegname. Le corazze di cuoio passano al Conciatore quando ci saranno le pelli |
| **FA-5** | **Alchimista**: chi conosce le erbe; segno: **dita macchiate** di tre colori e una **borsetta** al cinturone |
| **FA-6** | Il gesto dell'Alchimista: **pesta** nel mortaio, **mescola** nel calderone col vapore del colore della pozione, **scuote** la zucca |
| **FA-7** | Ricette del Laboratorio: **Decotto di cura** (`heal`) e **Tonico del bue** (`modifier` su `damage`), nella **zucca hyōtan**; la città vende la **fiala di vetro** |
| **FA-8** | Il **nastro** della zucca dice l'effetto (rosso cura, ambra forza, poi azzurro difesa, verde velocità), con **un nodo diverso** per ognuno; due erbe nella regione: **yomogi** e **zenzero selvatico** |
