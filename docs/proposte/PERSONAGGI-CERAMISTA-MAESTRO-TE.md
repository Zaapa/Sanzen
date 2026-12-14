# Scheda — Ceramista e Maestro del tè

> **Correzioni da `PERSONAGGI-JOB-INSIEME.md`:** JI-1 (le tre famiglie: pozione, pasto, tè); JI-2 (il tè nel cerchio riusa la forma `circle` con `affects: allies`; giara e borsa usano lo stesso sistema «più posti»); JI-7 (verde chiaro al tè, verde bosco scuro senza orli all'Arciere); JI-8 (i colori di `tinte.json` vanno nella card della tavolozza).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Seconda scheda dei job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5): il **Ceramista** (`potter`, Fornace) e il **Maestro del tè** (`tea_master`,
> Casa del tè). Tutti e due vengono **dopo la MVP** (RF-11). Segue il modello di `PERSONAGGI-FABBRO-ALCHIMISTA.md`
> (approvata il 14/12/2026) e le sue **regole comuni JB-1 … JB-6**, che qui si citano e non si riscrivono. Dà al
> Game designer e al Voxel artist la **fantasia** di ogni job, il **segno sul corpo**, il **gesto del lavoro**,
> **l'aspetto di ciò che si produce** e una **proposta di ricette**. I **numeri** sono indicativi: li fissa il Game
> designer. Le decisioni sono **CE-1 … CE-7** (Ceramista) e **MT-1 … MT-8** (Maestro del tè), in §6.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| I due job | **non ci sono**: `job.json` ha solo `blacksmith` e `alchemist` | `job.json` |
| Le regole dei job | un job a testa, fisso; solo chi ha il job usa la struttura; la città vende la versione di base | D-27, D-36, RF-52 |
| Materiali | solo `iron_ore`; **niente argilla, niente foglie di tè**; le erbe yomogi e zenzero sono proposte (FA-8) | `oggetti.json` |
| Effetti | `damage`, `heal`, `modifier` a tempo su `max_health`, `damage`, `damage_reduction` | ARCHITETTURA, `StatId` |
| Reputazione | vendere a un mercante dà monete e **reputazione con lui**, a soglie; è **del gruppo** | D-08, D-41, RF-42 |
| Mercanti | due nella MVP, **fabbro** ed **erborista**; `mercanti.json` è ancora vuoto | RF-41, T-030 |
| Baule | un **baule condiviso** al campo base, l'unico posto sicuro | RF-53 |
| NPC assunti | dopo la MVP: un NPC fa **un oggetto al giorno** nella struttura di un job che manca | D-36, T-051 |
| Passivi vicini | Umani: la reputazione sale più in fretta (UM-1); Tanuki: prezzi migliori; Kodama: i nodi di erbe ricrescono prima (KD-1); Iwabito: vedono i filoni da lontano | schede delle razze |
| Oggetti di scena già modellati | vaso, vaso rotto, tazza, sgabello, crogiolo, focolare (`amb_fuoco`), bancone | `gioco/asset/modelli/amb_*` |

## 1. Le regole comuni

Valgono **JB-1 … JB-6** di `PERSONAGGI-FABBRO-ALCHIMISTA.md` §1, senza eccezioni: niente livelli del job (JB-1),
il segno fatto di moduli sui socket del corpo, dichiarato in `marks` (JB-2), un'animazione di lavoro con gli
attrezzi nella struttura (JB-3), la struttura in uso che fa fumo o vapore (JB-4), due modelli per ciò che fa
anche la città (JB-5). Due note su come si applicano qui:

- **JB-5 per il tè**: il tè servito non è un oggetto (MT-3). La versione «di base» della città è quindi un tè
  **servito in città**, più debole, a pagamento (MT-7).
- **JB-2 per il socket `mano`**: le mani d'argilla del Ceramista usano lo stesso socket `mano` che chiedono
  l'Alchimista (FA-5) e il Monaco (MO-2). Resta **uno solo**, da confermare con l'architetto.

## 2. Ceramista

### 2.1 Chi è

**Chi cuoce la terra.** Il Ceramista di Sanzen scava l'argilla sulle rive, la lavora al tornio a pedale e la cuoce
in una **fornace a tunnel** scavata nel pendio del campo base, che fuma per ore. Non fa armi né pozioni: fa le
cose che **restano**. I vasi da vendere, le giare dove il gruppo tiene la scorta, i barattoli in cui il Maestro
del tè chiude le foglie per i doni.

- **Chi lo sceglie**: chi vuole **far crescere il campo e la borsa** del gruppo, più che la forza in dungeon.
- **In città**: la **chaya** (la casa da tè della città, MT-7) vende il vasellame grezzo e compra quello smaltato.
  Il vasaio che la rifornisce è il **maestro** del job, quando ci saranno i maestri dei job.
- **La ceramica non va in dungeon.** Pesa e si rompe: chi scende porta zucche, non vasi. È una regola di mondo,
  non un sistema: i prodotti del Ceramista servono **al campo e in città** (CE-2).

### 2.2 Il segno: mani d'argilla e straccio

Sul catalogo: «mani grigie d'argilla secca». In voxel:

- **Mani d'argilla** `mod_mano_argilla` (nuovo) sulle due mani (socket `mano`), a specchio: un guscio sottile
  6 × 3 × 6 sulle dita e sul palmo. Il bordo verso il polso è **a dente di sega** (l'argilla che si stacca): si
  legge come argilla e non come guanto.
- **Colori**: i grigi caldi di `hair_grey` in `tinte.json`, che il gioco ha già: **#b9b3ac** il fondo, **#d6d0c6**
  le scaglie secche (1 voxel su 4), **#998e81** due crepe sul dorso. Non sono toni di pelle, quindi la tinta della
  razza non li tocca e valgono su ogni pelle.
- **Uno straccio** `mod_busto_straccio` (nuovo), sul socket `busto`, **dietro**, infilato alla vita: 3 × 4 × 1 color
  lino (`cloth_linen` #ddcbad · #cdb99a), con due macchie d'argilla #b9b3ac. Si vede **di spalle** (terza persona).
  Sta al centro dietro: non tocca la faretra (`socket_fianco`), il fodero (`socket_fodero`) né ciò che va sulla
  schiena, che sta più in alto.
- **Perché lo straccio**: sulle pelli di pietra degli Iwabito (granito #9a9088, marmo #d8d2ca) il grigio delle
  mani si perde. Lo straccio porta il segno anche lì.
- Kappa (mani palmate) e corporature con le mani grandi: il guscio delle mani si fa **per corporatura** (PA-R1).

### 2.3 Il gesto: `work_pottery`

Due tempi, come l'Alchimista. Parti rigide e punti di rotazione:

1. **Al tornio** (`amb_tornio`, nuovo): seduto sullo sgabello (`amb_sgabello`, c'è già). Il `pelvis` scende di 7 e
   le cosce vanno in orizzontale (`thigh_*` a −90° attorno all'anca). Il **piede destro spinge il volano**:
   `thigh_r` e `shin_r` avanti e indietro di 20°, a ritmo. Le **mani a coppa** sul pezzo: gli avambracci in avanti,
   le mani vicine, che salgono e scendono di 2. Il vaso sul tornio **cresce in tre stati**, tre modelli che si
   mostrano uno dopo l'altro: niente scala nelle animazioni (PA-R10).
2. **Alla fornace** (`amb_fornace`, nuova): in piedi, infila il vaso nella bocca con la **pala di legno**
   (`amb_pala_fornace`, nuova, sul `socket_mano_arma`); il braccio sinistro si alza davanti al viso, contro il
   calore. Il camino **fuma** e la bocca ha un **bagliore arancio** (JB-4).
3. **Quando è pronto**: tira fuori il vaso, ci **soffia sopra** per togliere la cenere e lo **gira fra le mani**
   (`hand_*` che ruotano di 90° attorno al polso), guardando la colatura dello smalto.

- **Modelli nuovi**: `amb_tornio` (piano 6 × 1 × 6 su un telaio, volano 6 × 1 × 6 in basso, alto 10), con il vaso
  in tre stati (2, 4, 6 di altezza); `amb_fornace` (tunnel di 3 camere a gradini sul pendio, con camino);
  `amb_pala_fornace` (manico 10, pala 3 × 4 × 1), appoggiata alla fornace quando nessuno lavora.

### 2.4 Che cosa fa: le ricette (proposta per il Game designer)

**Dove si incastra.** La zucca *hyōtan* dell'Alchimista resta com'è (FA-7): è leggera, non si rompe, ed è la cosa
giusta per il dungeon. Il Ceramista **non fa i contenitori delle pozioni** (CE-2). Fa tre cose che oggi non fa
nessuno:

| Ricetta | Che cosa fa | Con che cosa si fa (indicativo) | Aspetto (JB-5) |
|---|---|---|---|
| **Barattolo da tè** (*chaire*) | il contenitore che il Maestro del tè riempie per il **Tè dell'ospite** (MT-6); si vende anche | argilla | 2 × 3 × 2 col coperchio 2 × 1 × 2 color chiaro #b9a8a2; smalto bruno scuro #5b3e40 con una **colatura** di verde spento #67774e sulla spalla |
| **Giara della scorta** (*kame*) | si usa sul **baule condiviso**: il baule ha **posti in più** (indicativo: +4 per giara, fino a 3 giare). La giara compare accanto al baule | molta argilla | 6 × 8 × 6, bocca larga, due anse 1 × 2; smalto bruno con la colatura verde |
| **Vaso smaltato** (*tsubo*) | **oggetto da vendere**: vale molto più dei suoi materiali, e lo compra solo la chaya | argilla e un poco di `iron_ore` (lo smalto color ruggine) | 4 × 6 × 4, spalla larga, smalto **ruggine** (bruni #765240 · #5b3e40) con la colatura verde |

- **La versione della città** (JB-5): il barattolo e la giara grezzi, in **terracotta senza smalto** (bruno
  #765240 e ocra #ce925d), come l'`amb_vaso` che c'è già. Il vaso smaltato la città non lo vende.
- **Il sigillo del vasaio**: ogni pezzo del job ha sul fondo **un voxel nel colore primario dei vestiti** di chi
  l'ha fatto, come il cordoncino della corazza a lamelle (FA-3). Si vede nell'inventario e a terra.
- **Le «urne» del catalogo** sono le giare: un solo oggetto, non due.
- **Materiali**: serve l'**argilla**, che oggi non c'è. Proposta: **banchi d'argilla** sulle rive della regione,
  come **nodi di minerale** che ricrescono (RF-62). Così il passivo degli Iwabito (vedono i filoni) vale anche qui.
  Il ferro dello smalto è lo stesso del Fabbro, in piccola quantità.

### 2.5 Pose ed espressioni

- Al tornio: **labbra strette**, sguardo in basso sulle mani; il busto un poco in avanti (`torso` +10°).
- Alla fornace: **occhi stretti** e la testa girata di lato (`head` −20° attorno al collo).
- Al vaso pronto: **bocca a cerchio** mentre soffia, poi **un sorriso aperto**. Le espressioni stanno nella
  texture del viso, come per le razze.
- Nessuna posa in combattimento: il job non tocca la classe (C-3 del catalogo).

## 3. Maestro del tè

### 3.1 Chi è

**Chi fa sedere tutti.** Il Maestro del tè di Sanzen tiene la **Casa del tè** del campo base: una stanza bassa,
col focolare incassato nel pavimento e il bollitore che fuma. Prima di una spedizione il gruppo entra, si siede, e
lui serve un tè **a tutti insieme**. È l'unico job che **non produce oggetti per chi combatte**: produce un momento
del gruppo e i **buoni rapporti** con la gente della città.

- **Chi lo sceglie**: chi vuole **tenere unito il gruppo** e chi ama la città più del dungeon.
- **In città**: la **chaya** serve un tè semplice a pagamento (MT-7). La padrona della chaya è il **maestro** del
  job, quando ci saranno.

### 3.2 Il segno: la fusciacca col nodo

Sul catalogo: «fusciacca verde col nodo sul fianco». In voxel:

- **Fusciacca** `mod_busto_fusciacca` (nuovo), sul socket `busto`: una fascia attorno alla vita e all'addome,
  10 × 3 × 7. Come tutti i gusci **sporge di 1** e sta fuori dal vestito, senza facce sul piano del bacino (STILE-VOXEL §10.2).
- **Il nodo** sul fianco **destro, davanti**: un fiocco 2 × 2 × 2 e **due code** 1 × 4 × 1 che pendono sulla coscia.
  Sta davanti perché poco dietro, sullo stesso fianco, c'è il `socket_fianco` (faretra, borsa dei kunai, lanterna).
- **Colori**: due verdi chiari di `cloth_green`, **#678550 · #527042** (2 voxel su 3 il primo, STILE-VOXEL §4.2), con un **orlo
  color lino** #ebdcc1 di 1 voxel in alto e in basso; le punte delle code sono di lino.

**Il verde dell'Arciere.** La fascia di classe dell'Arciere è **verde bosco** (CI-6), e da lontano due verdi si
confondono. Le due cose però non stanno nello stesso posto e non hanno la stessa forma:

| | Fascia dell'Arciere (CL-5) | Fusciacca del Maestro del tè |
|---|---|---|
| Dove | **braccio sinistro** | **vita**, tutto attorno |
| Forma | una fascia stretta, col simbolo della sottoclasse | larga 3, col **nodo e due code** sul fianco destro |
| Colore | **verde scuro**, senza orli | **verde chiaro** con gli **orli di lino** |

Proposta (MT-2): **il verde bosco dell'Arciere prende i toni scuri** di `cloth_green` (#3f5a34 · #36493f), la
fusciacca quelli chiari, e **l'orlo di lino** resta solo della fusciacca. CI-6 lasciava le tinte esatte al Voxel
artist: questo non cambia una decisione, la precisa. L'orlo serve anche quando il vestito è verde: la fusciacca
non sparisce sopra una giacca dello stesso colore.

### 3.3 Il gesto: `work_tea`

1. **In ginocchio** (*seiza*) davanti al focolare (`amb_ro`, nuovo) col bollitore di ferro (`amb_kama`, nuovo). Il
   `pelvis` scende di 12; le cosce in avanti, gli stinchi a terra sotto il corpo (`thigh_*` circa −90°, `shin_*` piegati del tutto all'indietro).
2. Con la **mestola di bambù** (`amb_hishaku`, nuova, sul `socket_mano_arma`) prende l'acqua dal bollitore e la
   versa nella **ciotola** (`amb_chawan`, nuova), che la sinistra tiene sul `socket_mano_secondaria`.
3. Posa la mestola e prende la **frusta di bambù** (`amb_chasen`, nuova): **frulla svelto**, sei colpi avanti e
   indietro, l'avambraccio destro che ruota di ±15° attorno al gomito. Il bollitore **fa vapore** (JB-4).
4. **Quando è pronto**: gira la ciotola **due volte** sul palmo sinistro e la porge con tutte e due le mani,
   col busto inchinato (`torso` +25° in avanti). Chi è servito fa il gesto **comune del bere** (FA, §3.5): una
   sola animazione per pozioni e tè.

- **Modelli nuovi**: `amb_ro` (cornice 6 × 1 × 6 nel pavimento), `amb_kama` (4 × 4 × 4, scuro #473e4a, coperchio
  col pomello), `amb_hishaku` (manico 10, coppa 2 × 2 × 2), `amb_chasen` (manico 1 × 3 × 1, testa a ciuffo
  2 × 2 × 2 color lino), `amb_chawan` (4 × 3 × 4). Mestola e frusta stanno accanto al focolare quando nessuno
  lavora. La `amb_tazza` che c'è già è la tazza della chaya.

### 3.4 Il tè e il pasto: la regola (MT-3)

Il tè del Maestro va **distinto dal pasto del Cuoco**. La scheda del Cuoco, scritta in parallelo
(`PERSONAGGI-CUOCO-CONTADINO.md`, §2.5, CU-3), propone già una divisione: il pasto tocca **il corpo** (vita massima,
difesa, un poco di danno), il tè **mai vita massima e difesa**. La seguo, e la completo dal lato del tè:

| | **Tè** (Maestro del tè) | **Pasto** (Cuoco, CU-3) |
|---|---|---|
| Chi lo prende | **tutto il gruppo presente** nella Casa del tè, compreso chi serve | **solo chi lo mangia** |
| È un oggetto? | **no**: si serve e si beve lì, non si porta via | sì: si porta, si mangia fuori dal dungeon |
| Che cosa alza | **il ritmo**: la **velocità** di movimento e le **ricariche** delle abilità. Mai vita massima, difesa o danno | il corpo: vita massima, difesa, un poco di danno |
| Quanto | **piccolo**, per **una spedizione**, come il pasto | una spedizione |
| Quanti | **un tè alla volta** a testa: uno nuovo prende il posto del vecchio | un pasto alla volta |
| Insieme | **un tè e un pasto si sommano** | |
| Morendo | **si perde**, come ciò che si ha addosso (D-05) | lo stesso |

- **Chi è «presente»**: chi sta nella Casa del tè, o entro un cerchio attorno a lei (indicativo: 6 m), quando il
  tè è pronto. Lo stesso cerchio delle abilità di gruppo (`circle`, `affects: allies`, CI-1, CI-2); chi serve lo
  prende sempre (CI-8), così il job vale anche per chi gioca da solo.
- **Perché così**: il tè chiede di **tornare al campo e sedersi insieme**, ed è il momento del gruppo; il pasto
  resta la scelta di ognuno. Sulle statistiche non si toccano: il pasto **regge**, il tè **sveglia**.
- **Il prezzo**: oggi le due statistiche del tè **non ci sono**. La velocità arriva con SNZ-115 (CLASSI-INSIEME
  §1); le ricariche più brevi sono una statistica nuova (`cooldown`, nome proposto). Finché mancano, il tè non può
  uscire: lo dico chiaro in §4.

### 3.5 Che cosa fa: le ricette (proposta per il Game designer)

| Ricetta | Che cosa fa (indicativo) | Con che cosa si fa | Vapore e colore nella ciotola |
|---|---|---|---|
| **Sencha** | tutto il gruppo: `modifier` sulla **velocità** (+5 %) | foglie di tè | giallo verde |
| **Tè di yomogi** | tutto il gruppo: `modifier` sulle **ricariche** (−10 %) | foglie di tè, foglia di yomogi (FA-8) | verde scuro |
| **Matcha della cerimonia** | tutto il gruppo: **tutti e due**, velocità (+5 %) e ricariche (−10 %) | molte foglie di tè, una **foglia d'ombra** | verde vivo con la schiuma lino |
| **Tè dell'ospite** | **un oggetto**: il dono per un mercante (MT-6) | foglie di tè, un **barattolo da tè** (del Ceramista o della chaya) | — (il barattolo chiuso) |

- **Materiali**: servono le **foglie di tè**, che oggi non ci sono. Proposta: **cespugli di tè** selvatici nella
  regione, come **nodi di erbe** che ricrescono (RF-62); così il passivo dei Kodama (KD-1) vale anche qui. La
  **foglia d'ombra** è rara: sui cespugli più a fondo nella regione (JB-1: si cresce coi materiali). Il Contadino
  coltiva il **cespuglio del tè** al campo (la sua scheda, §3): con lui le foglie sono di più, ma senza di lui
  ci sono i nodi (D-36).
- **Il tè di yomogi** usa l'erba dell'Alchimista, che anche il Contadino coltiva: i job si incrociano su un
  materiale, senza dipendere uno dall'altro.

### 3.6 I rapporti con gli NPC (MT-6): un dono, niente di più

I rapporti con gli NPC sono un **sistema nuovo**, e lo tengo **minimo**: poggia sulla **reputazione che c'è già**
(RF-42, del gruppo per D-41).

- Il **Tè dell'ospite** si **offre** a un mercante, nella sua schermata: **zero monete**, ma **molta reputazione**
  con lui (indicativo: quanto cinque vendite). **Un dono al giorno per mercante**, perché non diventi una fabbrica.
- Lo fa il Maestro del tè, ma lo può offrire **chiunque** lo porti: è un oggetto come gli altri.
- **Non si sovrappone** agli Umani (la reputazione sale più in fretta **vendendo**, UM-1) né ai Tanuki (pagano
  meno): il dono apre le soglie dei mercanti **senza vendere**.
- **Che cosa serve**: un'azione «Offri» nella schermata del mercante, che ogni mercante accetta anche se non compra
  il tè; la reputazione di un oggetto nei dati, invece del solo parametro per vendita; il limite di un dono al
  giorno.
- **Dopo, da non decidere ora**: gli NPC assunti (T-051) restano come sono. Un aggancio possibile, che **segnalo
  soltanto**: l'NPC da assumere si presenta a una soglia di reputazione col mercante del suo mestiere.

### 3.7 Pose ed espressioni

- Mentre frulla: **occhi chiusi**, viso disteso; le spalle ferme, si muove solo l'avambraccio.
- Al porgere: **un sorriso quieto** e l'inchino.
- Quando qualcuno entra nella Casa del tè: un piccolo **cenno del capo** (`head` +15°, poi indietro).
- Nessuna posa in combattimento (C-3 del catalogo).

## 4. Che cosa serve, in pratica

Tutti e due i job vengono **dopo la MVP**. Quando arrivano:

1. **Game designer**: `potter` e `tea_master` in `job.json` coi loro `marks`; i numeri delle ricette; i materiali
   nuovi in `oggetti.json`: **argilla** (`clay`), **foglie di tè** (`tea_leaf`), **foglia d'ombra**
   (`shade_tea_leaf`), coi loro nodi nella regione; i prodotti `tea_caddy`, `storage_jar`, `glazed_jar`,
   `guest_tea` (ID proposti); la **chaya** in `mercanti.json`, che compra la ceramica smaltata e vende quella grezza.
2. **Voxel artist**: i moduli `mod_mano_argilla`, `mod_busto_straccio`, `mod_busto_fusciacca`; i prodotti nelle due
   versioni (JB-5); gli attrezzi e le strutture (§2.3, §3.3); le due animazioni `work_pottery` e `work_tea`, con le
   pose **seduta** e **in ginocchio**, che oggi non ci sono. I grigi di `hair_grey` e i verdi di `cloth_green` che
   uso stanno in `tinte.json` ma **non ancora nella tavolozza dei moduli** (STILE-VOXEL §4.1): ci entrano prima.
3. **Developer Godot**, cose **nuove**:
   - una ricetta che **non consegna un oggetto** ma applica i suoi effetti a chi sta nel cerchio (il tè, MT-3);
   - le due statistiche del tè: la **velocità** (SNZ-115) e le **ricariche** (`cooldown`, nuova), e un effetto che
     dura **una spedizione**, lo stesso che chiede il pasto del Cuoco (MT-4);
   - un oggetto che **si usa sul baule** e gli dà posti in più (la giara, CE-4): oggi il baule ha una misura fissa;
   - l'azione **«Offri»** dal mercante e il limite di un dono al giorno (MT-6);
   - la **chaya** in città, che serve il tè semplice al gruppo che paga (MT-7).
4. **Architetto**: il socket `mano` (già chiesto da FA-5 e MO-2).

## 5. Che cosa non cambia

Le regole dei job esclusivi (D-27, D-36); la schermata di lavorazione comune (SNZ-29), che non ha rami per job,
salvo la ricetta del tè senza oggetto; la zucca dell'Alchimista e la fiala della città (FA-7); la reputazione del
gruppo (D-41) e i passivi di Umani e Tanuki; le fasce di classe (CI-6), di cui si precisa solo la tinta
dell'Arciere.

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **CE-1** | **Ceramista**: chi cuoce la terra al campo base; segno: **mani d'argilla secca** (grigi di `hair_grey`, socket `mano`) e uno **straccio di lino** dietro alla vita, che si legge anche sugli Iwabito |
| **CE-2** | La ceramica **non va in dungeon**: il Ceramista **non fa i contenitori delle pozioni** (la zucca resta, FA-7); fa ciò che serve al campo e in città |
| **CE-3** | Il gesto: **al tornio** seduto, il piede sul volano e il vaso che cresce in tre stati; **alla fornace** con la pala, il camino che fuma; al pezzo pronto **soffia via la cenere** |
| **CE-4** | Ricette: **Barattolo da tè** (per il Tè dell'ospite), **Giara della scorta** (posti in più nel baule condiviso), **Vaso smaltato** (da vendere). Le «urne» del catalogo sono le giare |
| **CE-5** | Ogni pezzo del job porta il **sigillo del vasaio**, un voxel nel colore primario dei vestiti; la città vende la **terracotta grezza** |
| **CE-6** | L'**argilla** viene da **banchi sulle rive**, nodi di minerale che ricrescono; lo smalto usa un poco di `iron_ore` |
| **CE-7** | Chi compra la ceramica è la **chaya** della città, una bottega sola per i due job (MT-7) |
| **MT-1** | **Maestro del tè**: chi fa sedere tutti; segno: **fusciacca** alla vita col **nodo e due code** sul fianco destro, davanti |
| **MT-2** | Fusciacca nei **verdi chiari** con l'**orlo di lino**; il verde bosco dell'Arciere prende i **toni scuri** senza orli. Precisa CI-6, non la cambia |
| **MT-3** | **Il tè vale per tutto il gruppo presente** nella Casa del tè (chi serve compreso), **non è un oggetto**, uno alla volta, si perde morendo; **il pasto vale solo per chi lo mangia**; un tè e un pasto si sommano. È la divisione di CU-3 del Cuoco, vista dal tè |
| **MT-4** | **Il tè alza il ritmo**: velocità di movimento e ricariche delle abilità, **mai** vita massima, difesa o danno; piccolo, per una spedizione. Chiede due statistiche che oggi non ci sono |
| **MT-5** | Il gesto: **in ginocchio** al focolare, la **mestola**, la **frusta** che frulla, la ciotola girata due volte e porta con l'inchino; chi è servito fa il gesto comune del bere |
| **MT-6** | Rapporti con gli NPC, **minimi**: il **Tè dell'ospite** si offre a un mercante, zero monete e molta reputazione, **uno al giorno per mercante**. Gli NPC assunti restano come in T-051 |
| **MT-7** | La versione della città è il **tè semplice servito alla chaya**, a pagamento, più debole del Sencha del job |
| **MT-8** | Le **foglie di tè** vengono da **cespugli** nella regione, nodi di erbe che ricrescono; la **foglia d'ombra** è rara, più a fondo. Ricette: **Sencha**, **Tè di yomogi**, **Matcha della cerimonia**, **Tè dell'ospite** |

## 7. Punti aperti

1. **Il tè senza statistiche**: MT-4 si appoggia alla velocità (SNZ-115) e alle ricariche (nuove). Se le ricariche
   non si fanno, il tè resta sulla sola velocità e il Matcha va ripensato. Ripiego da evitare: dare al tè vita o
   difesa, che sono del pasto (CU-3). → Game designer.
2. **L'NPC assunto e il tè**: T-051 fa **un oggetto al giorno nel baule**, ma il tè non è un oggetto. Proposta: un
   NPC del tè serve il Sencha all'alba a chi è al campo. → Game designer.
3. **Umani e dono**: il bonus degli Umani (UM-1) vale anche sul Tè dell'ospite? Proposta: no, vale solo vendendo.
   → Game designer.
4. **Due Maestri del tè** nello stesso gruppo: con «un tè alla volta» il secondo non aggiunge niente al primo.
   È voluto: lo dico perché si sappia.
