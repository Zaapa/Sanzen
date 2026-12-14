# Scheda — Falegname e Incisore di rune

> **Correzioni da `PERSONAGGI-JOB-INSIEME.md`:** JI-4 (i **due hankyu** restano tutti e due: dubbio 2 chiuso); JI-5 (le rune si incastonano **dall'inventario**: dubbio 3 chiuso); JI-6 (il socket `mano` a strati di IR-9 vale per tutti i job; `mod_bocca_soffio` è comune).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Seconda scheda dei job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5): il **Falegname** (`carpenter`, Segheria) e l'**Incisore di rune**
> (`runesmith`, Bottega delle rune), che sostituisce il Calligrafo (C-5). Segue il modello di
> `PERSONAGGI-FABBRO-ALCHIMISTA.md` (approvata il 14/12/2026) e ne rispetta le regole comuni **JB-1 … JB-6**, che
> qui non si riscrivono. Dà al Game designer e al Voxel artist la fantasia di ogni job, il segno sul corpo, il
> gesto del lavoro, l'aspetto di ciò che si produce e una proposta di ricette. **I numeri sono indicativi**:
> materiali, valori e prezzi restano del Game designer. Le rune sono un **sistema nuovo**: questa scheda ne
> propone il minimo. Le decisioni sono **FL-1 … FL-6** (Falegname) e **IR-1 … IR-9** (Incisore), in §6.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| I due job | **non ci sono**: `job.json` ha solo `blacksmith` e `alchemist` | `job.json` |
| Strutture e ricette | `strutture.json` e `ricette.json` sono vuoti | SNZ-26, SNZ-27 |
| Legno | **nessun legno** fra gli oggetti; gli alberi della regione sono pezzi del paesaggio (`albero_*` in `pezzi.json`), non nodi da raccogliere; c'è la catasta `amb_legna` | `oggetti.json`, `pezzi.json` |
| Nodi di risorse | minerali ed erbe, che ricrescono dopo qualche giorno | RF-62, `amb_nodo_*` |
| Armi di legno | solo `short_bow` (lo hankyu, GA-6); il bastone `oak_staff` del Monaco e le altre armi di legno sono proposte delle schede delle classi | `oggetti.json`, MO, MK, TK |
| Un oggetto da vendere | il tipo `product` c'è già | `ItemKind` |
| Le statistiche | `max_health` (100 di base), `damage`, `damage_reduction`; un `modifier` oggi ha sempre una durata | `StatId`, `parametri.json` |
| L'equipaggiamento | due posti, arma e armatura; un oggetto ha un'identità (`ItemInstanceId`) ma **nessuno stato suo**: due spade uguali sono uguali | `EquipmentSlot`, `ItemStack` |
| Ciò che fa luce | una texture che finisce in `_emissivo` fa luce da sé, fissa, uguale al buio e al sole; c'è sui pezzi d'ambiente, non ancora sui personaggi | ARCHITETTURA (T-065) |
| Il socket della mano | **non c'è**: lo chiedono le bende del Monaco (MO-2) e le dita macchiate dell'Alchimista (FA-5) | STILE-VOXEL §10.1 |
| Oggetti di scena utili | banco da lavoro, catasta di legna, mola | `amb_banco_lavoro`, `amb_legna`, `amb_mola` |

## 1. Che cosa aggiunge questa scheda alle regole comuni

Valgono **JB-1 … JB-6** (`PERSONAGGI-FABBRO-ALCHIMISTA.md` §1). Due cose in più, che toccano anche altri:

- **I gusci sulla mano vanno a strati** (IR-9). Sul socket `mano` stanno già le bende del Monaco (segno della
  classe, MO-2) e le dita macchiate dell'Alchimista (FA-5); qui arrivano il pollice fasciato e la runa tatuata.
  Propongo: la classe sporge di 1, il job di 2. Così la runa si vede **sopra** le bende di un Monaco Incisore. Le
  mani più grandi (Kijin, Iwabito 5 × 4 × 5) chiedono una variante del modulo, come i vestiti per corporatura.
- **Il legno si raccoglie caduto** (FL-5). Le schede di Kodama ed Elfi dicono che loro lavorano «solo legno
  caduto». Propongo che valga **per tutti**: nel mondo di Sanzen nessuno abbatte un albero vivo, si raccolgono i
  tronchi caduti e i rami secchi. Così non serve un'eccezione per razza, e i Kodama non fanno uno scandalo.

## 2. Falegname

### 2.1 Chi è

**Chi ascolta il legno.** Il Falegname di Sanzen gira la regione coi compagni e torna con un tronco caduto sulla
spalla. Alla Segheria lo taglia, lo pialla, lo lascia stagionare, e ne fa **archi, bastoni e piccoli mobili**.
Non ha fretta: un arco storto è un arco perso.

- **Chi lo sceglie**: chi vuole armare le classi **che combattono col legno** (Arciere, Monaco, Miko, Taiko,
  Onmyoji) e chi vuole un mestiere che porta **monete** con gli oggetti da vendere.
- **In città**: la **bottega del fabbro** vende già lo hankyu semplice (`short_bow`); quando ci sarà, un
  **falegname della città** venderà i bastoni semplici e sarà il maestro del job.

### 2.2 Il segno: segatura e pollice fasciato

Sul catalogo: «segatura nei capelli, pollice fasciato». In voxel:

- **Segatura sulle spalle**: `mod_busto_segatura` (nuovo) sul socket `busto`. Sei o sette trucioli di 1 × 1 × 1
  sparsi sulla cima delle spalle e sul colletto, che sporgono di 2 (sopra il vestito). Colori `campo base, legno 5`
  #c39362 e `campo base, lino 2` #ddcbad. Si vede **di spalle**, che è ciò che conta in terza persona.
- **Segatura nei capelli**: tre trucioli sul socket `cappello`, alla cima della chioma. Le capigliature hanno
  altezze diverse (la cima va da 0,5 a 2,5 sopra la testa), quindi serve **una variante per capigliatura** (oggi
  tre). Sotto un copricapo non si vedono; nelle razze senza capelli (Kodama, Iwabito) restano solo le spalle.
  Se tre varianti costano troppo, basta la spalla (FL-1, dubbio §7).
- **Pollice sinistro fasciato**: `mod_mano_pollice` (nuovo) sul socket `mano`, solo a sinistra (la mano che
  tiene il pezzo). Un giro di benda a **L** sullo spigolo davanti e interno della mano (2 voxel sul davanti, 2 sul
  lato, alto 2), che sporge di 2 (IR-9); un nodo 1 × 1 sul dorso. Colori `campo base, lino 3` #ebdcc1 e
  `campo base, lino 1` #cdb99a, nel nodo.

### 2.3 Il gesto: `work_carpentry`

All'orientale, **la sega e la pialla tagliano tirando**, non spingendo. È il gesto che distingue il Falegname
dal Fabbro, che batte dall'alto.

- Il Falegname sta **davanti al banco** (`amb_banco_lavoro`), il pezzo di legno appoggiato sopra, il piede
  sinistro sul gradino del banco.
- **Primo tempo, la sega**: prende la **sega a tirare** (*nokogiri*) con la destra e tira **tre volte** verso di
  sé, il gomito che va indietro oltre il fianco (`upper_arm_r` da −30° a +20° in x, `forearm_r` piegato a −60°);
  la sinistra ferma il pezzo, il pollice fasciato in vista. A ogni tirata, **segatura** che cade (JB-4).
- **Secondo tempo, la pialla**: posa la sega, prende la **pialla** (*kanna*) con due mani e la tira lungo il pezzo
  in **due passate lunghe**, il busto che si piega in avanti di 15° e torna dritto; escono **trucioli** arricciati.
- **Quando l'oggetto è pronto**: lo alza all'altezza dell'occhio e **guarda lungo il pezzo** con un occhio chiuso,
  per vedere se è dritto; poi **soffia** via la segatura.
- **Modelli nuovi**: `amb_nokogiri` (manico 6 fasciato, lama 7 × 2 × 1) e `amb_kanna` (blocco 5 × 2 × 3 con la
  lama in una riga di ferro), appoggiati sul banco quando nessuno lavora. Lama in `città, ferro chiaro 3` #939aa5
  e `4` #b4bac3; manico `campo base, legno 4` #b18051, fasciatura `casa, cuoio 2` #653f28; blocco della pialla
  `campo base, legno 5` #c39362.

### 2.4 Che cosa fa: le ricette (proposta per il Game designer)

**Il confine col Fabbro** (FL-3, da FA-4): al Falegname le armi **tutte di legno** e gli archi **senza ferro**;
al Fabbro le armi con **una lama o col ferro**. Quindi la naginata del Lanciere, la falce del Negromante, il
martello del Paladino, l'archibugio della Polvere Nera e lo Hankyu rinforzato restano al Fabbro. Le armi di legno
delle classi sono: lo hankyu e lo *yumi* (Arciere, Tiratore), il bastone `oak_staff` (Monaco), il bastone dei
campanelli `bell_staff` (Miko), le bacchette `arma_bachi` (Taiko), la bacchetta `wand` (Onmyoji Evocatore).
Ognuna entra nella Segheria **quando arriva la sua classe**. Proposta delle prime quattro:

| Ricetta | Che cos'è | Quando | Aspetto (JB-5: diverso da quello della città) |
|---|---|---|---|
| **Hankyu laminato** | l'arco dell'Arciere, migliore di `short_bow` | subito: l'Arciere c'è | lo stesso hankyu di 22 (GA-6), a **strisce** di due legni lungo l'arco (`campo base, legno 2` #8a5c39 e il bambù `casa, tela 3` #bba67f), con **legature di rattan** ogni 4 voxel (`casa, tela 1` #8f7a58) |
| **Bastone stagionato** | il *bō* del Monaco, migliore di `oak_staff` | con il Monaco | lo stesso bastone di 29 (MO), in quercia chiara con la **venatura** a due toni (`campo base, legno 3` #9f6e45 e `4` #b18051), **tre legature** di tela e i puntali laccati (`dungeon, legno scuro 1` #3a2a22) |
| **Yumi laccato** | l'arco lungo del Tiratore | con il Tiratore | le misure le dà la sua scheda (GA-6); lacca scura con le legature di rattan del laminato |
| **Scatola intagliata** | un oggetto da vendere (`product`) | subito | 5 × 3 × 4 in `campo base, legno 5` #c39362, coperchio con un **fiore intagliato** in `legno 2` #8a5c39 |

- **Hankyu laminato e Hankyu rinforzato** sono due archi migliori dello stesso arco. È voluto (FL-3): un gruppo
  con tutti e due i job sceglie; uno senza Fabbro ha comunque un arco migliore. I numeri devono restare vicini;
  le due strade si distinguono per **il materiale** (legno della regione contro ferro), non per l'arco.
- **I mobili del campo**: un mobile che si **posa al campo base** è un sistema che non c'è (dove si mette, che cosa
  fa). Per ora i mobili del Falegname sono **oggetti da vendere** (`product`), che portano monete. I mobili da
  posare vengono dopo, con una card loro (FL-6).
- **Materiali**: servono **legni**, che oggi non ci sono (FL-5). Proposta: **quercia caduta** (`fallen_oak`) e
  **bambù secco** (`dry_bamboo`), da **nodi di legno caduto** nella regione (un tronco a terra, un fascio di canne
  secche), che ricrescono come gli altri (RF-62). I Kodama li fanno ricrescere prima: KD-1 lo prevede già.

### 2.5 Pose ed espressioni

- Mentre sega: **la lingua all'angolo della bocca**; mentre pialla, il viso **sereno**, gli occhi bassi sul pezzo.
- Al pezzo pronto: **un occhio chiuso** (l'altro aperto, la testa inclinata di 10° sul lato), poi la **bocca a
  soffio**. Serve un modulo di bocca piccola e tonda, `mod_bocca_soffio` (2 × 2, nuovo), lo stesso per l'Incisore.
- Un tocco di carattere, nel riposo al campo (con lo strato delle espressioni, PA-R3): ogni tanto **scuote la mano
  sinistra**, come chi si è preso una martellata sul pollice. È il perché della fascia.
- Nessuna posa in combattimento: il job non tocca la classe (C-3).

## 3. Incisore di rune

### 3.1 Chi è

**Chi chiude una forza in un segno.** L'Incisore di rune scende nel dungeon per i suoi **frammenti**: schegge di
pietra che hanno la stessa luce del portale. Alla Bottega le taglia in piccole pietre piatte e ci incide un
**segno** che lega quella luce a un effetto. Poi la pietra si **incastona** in un'arma o in un'armatura, e la
rende più forte finché chi la porta resta vivo.

- **Chi lo sceglie**: chi vuole **migliorare l'equipaggiamento di tutti**, sopra quello che fanno Fabbro e
  Falegname. È il job che dà più valore alle **spedizioni nel dungeon**.
- **Perché le rune si perdono** (C-5, voluto): incastonata, la runa segue l'oggetto. Morendo si perde
  l'equipaggiamento (D-05), e la runa con lui. Così l'Incisore ha sempre lavoro.
- **In città**: la **bottega del fabbro** vende la **runa grezza** (IR-6). Il maestro del job è un vecchio
  incisore di sigilli, quando ci saranno i maestri.

### 3.2 Il segno: la runa sul dorso della mano

Sul catalogo: «runa tatuata sul dorso della mano, che brilla piano». In voxel:

- `mod_mano_runa` (nuovo) sul socket `mano`, solo a **sinistra** (la mano che guida lo scalpello). Sta sulla
  faccia esterna della mano (4 di profondità × 3 di altezza), e sporge di 2 (IR-9).
- Il segno è una **cornice aperta col punto al centro**, in una griglia di 3 × 3 (`#` è un voxel, `.` è vuoto):

  ```
  # # .
  # . #
  . # #
  ```

  Non è una lettera di nessun alfabeto: è il **marchio dell'incisore**, lo stesso per tutti.
- **Colori**: i voxel del segno in `città, vortice 3` #3f9aa6, il voxel di mezzo della diagonale in `vortice 4`
  #8fd9cf. È la luce del portale (`amb_portale` usa la stessa famiglia): la runa viene dal dungeon.
- **La luce**: i voxel del segno stanno su una texture `_emissivo` (T-065). Questo **funziona già**, ma la luce è
  **fissa**: «brilla piano» nel senso che è tenue (il tono più scuro fa luce, quello chiaro solo al centro).
  Una luce che **pulsa**, o che si accende di più mentre l'Incisore lavora, chiede un materiale **animato**, che
  oggi non c'è: lo dico in §4 ed è facoltativo (IR-1).
- **Che i personaggi possano avere parti emissive** va confermato con l'architetto: T-065 l'ha fatto per i pezzi
  d'ambiente. Gli occhi gialli e verdi dello stile (STILE-VOXEL §4.1) lo chiedono già.

### 3.3 Il gesto: `work_runes`

- L'Incisore sta **chino sul banco** (`amb_banco_lavoro`, o un banco basso suo), la pietra fermata in un piccolo
  morsetto di legno.
- **Primo tempo, l'incisione**: lo **scalpello** (*tagane*) nella sinistra, tenuto corto e inclinato; il
  **mazzuolo** nella destra batte **cinque colpi piccoli e svelti**, il polso che si muove e il gomito fermo
  (`forearm_r` da −70° a −50° in x, nient'altro). A ogni colpo, **polvere di pietra che brilla** del colore della
  runa (JB-4: dal campo si vede un banco che scintilla di freddo, non di caldo come la fucina).
- **Secondo tempo**: posa gli attrezzi, si china e **soffia** sulla pietra (`mod_bocca_soffio`).
- **Quando la runa è pronta**: la stringe nel **pugno sinistro** e la porta al petto; per un attimo il segno sul
  dorso della mano e la runa brillano insieme (se c'è la luce animata; se no, solo la polvere).
- **Modelli nuovi**: `amb_tagane` (5 × 1 × 1, `città, ferro chiaro 2` #757b87 e `3` #939aa5) e `amb_kozuchi`, il
  mazzuolo (manico 5, testa 2 × 2 × 3 in `dungeon, legno scuro 2` #4a362b); un morsetto `amb_morsetto`
  (3 × 2 × 3, legno chiaro). Stanno sul banco quando nessuno lavora.

### 3.4 Le rune: il sistema minimo

Un sistema nuovo, ridotto al minimo che rende l'idea. Le regole (IR-3):

1. **La runa è un oggetto**, di un tipo nuovo `rune`. La fa l'Incisore alla Bottega, con la schermata di
   lavorazione comune (SNZ-29): materiali dentro, runa fuori, come una pozione. Niente di nuovo lì.
2. **Una runa porta un `modifier` permanente**: la stessa forma dei dati di oggi (`stat`, `kind: add`, `value`),
   ma **senza durata**. E dice **dove va**: `fits: weapon` o `fits: armor`.
3. **Ogni arma e ogni armatura ha un incastro solo.** Un personaggio porta al più **due rune**: una sull'arma, una
   sull'armatura. Poche, e ognuna si sente.
4. **Incastonare lo fa chiunque, dall'inventario**: si trascina la runa sull'oggetto. Così la Bottega resta solo
   dell'Incisore (D-27), ma la runa fatta da lui va a un compagno senza passaggi in più.
5. **Non si toglie.** Una runa nuova su un incastro pieno **prende il posto** della vecchia, che si rompe (con una
   domanda di conferma).
6. **Si perde con l'oggetto**: morendo, l'arma e l'armatura cadono con la loro runa (C-5, D-05).

**Che cosa chiede al codice**: un oggetto deve **ricordare la sua runa**, quindi l'equipaggiamento ha uno stato
per istanza (un campo `rune` sull'oggetto salvato e su quello che passa in rete); il bonus dell'equipaggiamento
somma il `modifier` della runa a quello dell'oggetto (`EquipmentBonus` oggi conta solo danno e riduzione: serve
anche la vita massima). È una card del Developer, non solo dati.

### 3.5 Che cosa fa: le ricette (proposta per il Game designer)

Tre rune, coi soli effetti di oggi. **Il colore segue il codice dei nastri delle pozioni** (FA-8: rosso la vita,
ambra la forza, azzurro la difesa), così chi gioca impara un codice solo; e ogni runa ha **un segno diverso**, per
chi distingue male i colori.

| Ricetta | Dove va | Che cosa fa (valore indicativo) | Colore | Segno (3 × 3) |
|---|---|---|---|---|
| **Runa del filo** | arma | `modifier` su `damage`, +2 (la spada di ferro fa 6) | ambra, `dungeon, fiamma 2` #ffa53a · `3` #ffcf62 | una diagonale con una tacca: `. . #` / `. # .` / `# # .` |
| **Runa del guscio** | armatura | `modifier` su `damage_reduction`, +1 (il cuoio dà 2) | azzurro, `regione, minerale 2` #4a9bd0 · `3` #7cc3ea | una cornice chiusa: `# # #` / `# . #` / `# # #` |
| **Runa del respiro** | armatura | `modifier` su `max_health`, +10 (la vita di base è 100) | rosso, `campo base, foglie rosse 4` #ad4f38 · `5` #c56746 | un tratto a zeta: `# # .` / `. # .` / `. # #` |

- **Guscio o respiro**: vanno tutte e due sull'armatura, che ha un incastro solo. È una scelta, ed è voluta.
- **I segni sono inventati**: tratti dritti e squadrati, come un pennello tradotto in voxel, chiusi a volte in una
  cornice come un **sigillo** (*hanko*). Non sono rune nordiche e non sono kanji veri (IR-7).
- **La runa come oggetto** (a terra, nell'inventario): una **pietra piatta** 3 × 1 × 3 in `regione, roccia scura 3`
  #464c5a e `4` #565d6c, col segno in alto, emissivo, nei due toni della runa.
- **La runa grezza della città** (JB-5, IR-6): la stessa pietra col segno del filo **inciso e spento**, in
  `regione, roccia scura 1` #2b2f3a, senza luce; vale circa la metà (+1). La città vende solo questa: chi non ha
  l'Incisore ha un ripiego, non le tre rune.
- **Materiali** (IR-8): servono due cose che oggi non ci sono. La **pietra da sigillo** (`seal_stone`), una seconda
  resa dei nodi di minerale (gli Iwabito la vedono già, col loro passivo) o in vendita in città; e il **frammento
  del dungeon** (`dungeon_shard`), che lasciano i nemici del dungeon e i forzieri. Ogni runa: una pietra e qualche
  frammento; quella del respiro di più.

### 3.6 Come si vede una runa incastonata

- **Sull'arma**: ogni modello d'arma dichiara un punto, `socket_runa` (un locator nel file dell'arma), dove compare
  un **intarsio** `mod_runa_filo` (e così via) di 2 × 2 × 1, emissivo, che sporge di 1. Su una superficie così
  piccola il segno di 3 × 3 non ci sta: l'intarsio ha una **forma sua**, una per runa: il filo **due voxel in
  diagonale**, il guscio **quattro pieni**, il respiro **due in verticale**.
- **Dove sta il punto**: sulla spada, sulla lama appena sopra la *tsuba*, dalla parte che si vede di spalle; sullo
  hankyu e sullo yumi, sopra l'impugnatura; sul bastone, al centro della fasciatura; sul ventaglio, sulla costola
  esterna. Lo decide il Voxel artist arma per arma: deve vedersi **di spalle a 2 m**.
- **Sull'armatura**: oggi l'armatura non si vede (§0). La runa dell'armatura si vede solo **nell'inventario**
  (la pietra disegnata sull'icona). Quando le armature si vedranno (JB-6), l'intarsio va al centro del petto.

### 3.7 Elfi e Nani

Le rune sono **oggetti uguali per tutti**: una runa del filo fatta da un Nano e una fatta da un Kitsunebito sono
la stessa. Cambia solo **il segno sul corpo**, e solo dopo, se piace (IR-7): per un **Nano** il marchio della mano è
**inciso a spigoli**, come una lettera scolpita nella pietra, in `città, oro 2` #dcab48 (l'oro degli anelli della
barba) invece del vortice; per un **Elfo** è **sottile e curvo**, un tratto solo che gira, nei toni del vortice.
Sono due moduli in più, e nessuna regola in più.

### 3.8 Pose ed espressioni

- Mentre incide: **trattiene il fiato**, le labbra chiuse e strette, gli occhi socchiusi sulla pietra; la testa
  china di 20°, ferma: si muove solo il polso.
- Al soffio, la `mod_bocca_soffio`; alla runa pronta, **un sorriso piccolo**, gli occhi aperti.
- Nessuna posa in combattimento (C-3).

## 4. Che cosa serve, in pratica

**Per far entrare il Falegname:**

1. **Game designer**: `carpenter` in `job.json`; la Segheria in `strutture.json`; le ricette (subito Hankyu
   laminato e Scatola intagliata); i legni `fallen_oak` e `dry_bamboo` in `oggetti.json` e i **nodi di legno
   caduto** nella regione; il prezzo della scatola dai mercanti.
2. **Voxel artist**: il nodo di legno caduto (tronco a terra, fascio di canne), l'hankyu laminato, la scatola, la
   sega, la pialla, `mod_busto_segatura`, `mod_mano_pollice`, i trucioli nei capelli (una variante per capigliatura).
3. **Developer Godot**: le particelle di segatura e trucioli della Segheria (JB-4), come quelle della Fucina.

**Per far entrare l'Incisore di rune:**

1. **Developer Godot**: il tipo d'oggetto `rune`; lo **stato per istanza** dell'equipaggiamento (la runa
   incastonata, salvata e passata in rete); un `modifier` **senza durata** che vale finché l'oggetto è indossato;
   il bonus dell'equipaggiamento che conta anche `max_health`; il gesto di incastonare nell'inventario, con la
   conferma quando si sostituisce. **È il pezzo grosso**: senza questo le rune non esistono.
2. **Game designer**: `runesmith` in `job.json`; la Bottega delle rune; le tre rune e la runa grezza della città;
   `seal_stone` e `dungeon_shard` e da dove cadono.
3. **Voxel artist**: la pietra della runa (tre segni e la grezza), gli intarsi 2 × 2 e il `socket_runa` in ogni
   arma, `mod_mano_runa`, lo scalpello, il mazzuolo, il morsetto.
4. **Architetto**: che i moduli dei personaggi possano avere una texture `_emissivo` (la runa della mano, gli
   intarsi); la luce **animata** (pulsa, si accende col lavoro) solo se la si vuole: oggi non c'è.

**In comune ai due job**: il socket `mano` (già chiesto da MO-2 e FA-5, da confermare con l'architetto) con la
regola degli strati (IR-9); `mod_bocca_soffio`; le animazioni `work_carpentry` e `work_runes`.

## 5. Che cosa non cambia

Gli ID `short_bow`, `iron_sword`, `leather_armor`, `oak_staff` e quelli del Fabbro e dell'Alchimista; le regole dei
job esclusivi (D-27, D-36); la schermata di lavorazione comune (SNZ-29), che non ha rami per job: anche le rune
si fanno lì. Lo Hankyu rinforzato resta al Fabbro (FA-4). La perdita dell'equipaggiamento morendo (D-05) non ha
eccezioni per le rune.

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **FL-1** | **Falegname**: chi ascolta il legno e lo raccoglie caduto; segno: **segatura sulle spalle** (`busto`) e **nei capelli** (`cappello`, una variante per capigliatura), **pollice sinistro fasciato** (`mano`) |
| **FL-2** | Il gesto del Falegname: **sega a tirare** tre volte, **pialla a tirare** due volte, poi guarda lungo il pezzo con un occhio e soffia; segatura e trucioli dalla Segheria |
| **FL-3** | Il confine col Fabbro: al Falegname le armi **tutte di legno** e gli archi **senza ferro**; al Fabbro quelle con **una lama o col ferro**. Due archi migliori, uno per job, vicini nei numeri |
| **FL-4** | Ricette: **Hankyu laminato** e **Scatola intagliata** subito; **Bastone stagionato** col Monaco, **Yumi laccato** col Tiratore; le altre armi di legno con le loro classi |
| **FL-5** | **Nessuno abbatte un albero vivo**: il legno viene da **nodi di legno caduto** (quercia caduta, bambù secco) che ricrescono; vale per tutte le razze |
| **FL-6** | I mobili del Falegname sono **oggetti da vendere** finché non c'è un modo di posarli al campo (una card, dopo) |
| **IR-1** | **Incisore di rune**: chi chiude la luce del dungeon in un segno; segno: il **marchio dell'incisore** sul dorso della mano sinistra, emissivo fisso e tenue nei toni del vortice; la luce che pulsa è facoltativa e nuova |
| **IR-2** | Il gesto dell'Incisore: **cinque colpi piccoli** di mazzuolo sullo scalpello, polvere che brilla, un **soffio**, la runa stretta nel pugno |
| **IR-3** | Le rune: un oggetto di tipo `rune` con un `modifier` **permanente** e un `fits`; **un incastro** per arma e per armatura; si incastona **dall'inventario**, chiunque; una nuova sostituisce la vecchia; **si perde con l'oggetto** |
| **IR-4** | Tre rune: **del filo** (arma, `damage`), **del guscio** (armatura, `damage_reduction`), **del respiro** (armatura, `max_health`); colori col codice dei nastri (FA-8) e un segno diverso per ognuna |
| **IR-5** | Sull'arma la runa è un **intarsio emissivo 2 × 2** su un `socket_runa` dichiarato da ogni arma, con una forma per runa; sull'armatura si vede nell'inventario, poi sul petto (JB-6) |
| **IR-6** | La città vende solo la **runa grezza del filo**: pietra col segno spento, metà del valore |
| **IR-7** | I segni sono **inventati**, squadrati, a volte in una cornice da sigillo: né rune nordiche né kanji veri. Dopo, varianti del marchio della mano per **Nani** (a spigoli, oro) ed **Elfi** (curvo) |
| **IR-8** | Materiali nuovi: **pietra da sigillo** (dai nodi di minerale o dalla città) e **frammento del dungeon** (dai nemici e dai forzieri del dungeon) |
| **IR-9** | Sul socket `mano` i gusci vanno **a strati**: la classe sporge di 1, il job di 2; le mani più grandi hanno la loro variante |

## 7. Dubbi aperti

1. **La segatura nei capelli** costa una variante per capigliatura (oggi tre, poi di più). Se pesa, resta solo
   sulle spalle: si vede di spalle lo stesso.
2. **Due archi migliori dello stesso arco** (Fabbro e Falegname): se il Game designer preferisce, il Falegname fa
   solo lo *yumi* e lo hankyu resta al Fabbro; ma allora il Falegname non ha niente da fare finché non arriva il
   Tiratore.
3. **Incastonare dall'inventario** fa a meno della Bottega. L'alternativa (incastona solo l'Incisore, alla
   Bottega) dà più peso al job ma chiede alla schermata di lavorazione una ricetta che **modifica** un oggetto
   invece di produrne uno: un ramo per job, contro SNZ-29.
4. **Il frammento del dungeon** lega l'Incisore al dungeon: chi gioca solo in superficie non fa rune. È coerente
   col job, ma va saputo.
