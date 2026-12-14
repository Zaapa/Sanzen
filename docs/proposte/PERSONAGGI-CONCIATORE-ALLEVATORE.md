# Scheda — Conciatore e Allevatore

> **Correzioni da `PERSONAGGI-JOB-INSIEME.md`:** JI-1 (il **Latte di capra** non è più un aiuto da bere ma un **materiale** per Cuoco e Alchimista: AL-4 cambia, e il dubbio 2 è chiuso); JI-3 (il mangime viene dal Contadino: dubbio 3 chiuso); JI-4 (proposta di **non** limitare il *kozane* al corpo a corpo: dubbio 4, al Game designer); JI-8 (i colori della tracolla vanno nella card della tavolozza).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Seconda scheda dei job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5): il **Conciatore** (`tanner`, Conceria) e l'**Allevatore** (`breeder`,
> Stalla). Non sono nella MVP (RF-11) e non hanno ancora una card. Segue il modello di
> `PERSONAGGI-FABBRO-ALCHIMISTA.md` (approvata il 14/12/2026) e ne rispetta le regole comuni **JB-1 … JB-6**, che
> qui si citano e non si riscrivono. Dà al Game designer e al Voxel artist la **fantasia** di ogni job, il
> **segno sul corpo**, il **gesto del lavoro**, l'**aspetto** di ciò che si produce e una **proposta di
> ricette**. I **numeri** sono indicativi e restano del Game designer. Le decisioni sono **CN-1 … CN-7**
> (Conciatore) e **AL-1 … AL-8** (Allevatore), in §6.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| I due job | **non ci sono**: `job.json` ha solo `blacksmith` e `alchemist` | `job.json`, catalogo §5 |
| Pelli, uova, animali | **non ci sono**: nessun oggetto, nessuna bestia; i soli nemici sono goblin | `oggetti.json`, `specie.json` |
| Armature | una sola, `leather_armor` (riduce il danno di 2), venduta dalla bottega del fabbro | `oggetti.json`, RF-41 |
| Che cosa sa fare un oggetto | arma (`damage`), armatura (`damageReduction`), pozione (`heal`); `classTags` dice chi può indossarlo | `ItemDef` |
| Gli effetti delle abilità | `damage`, `heal`, `modifier` su `max_health`, `damage`, `damage_reduction`; la velocità arriverà con SNZ-115 | `Effects/`, `StatId` |
| Il compagno che combatte | **solo proposto**: il sistema `summon` (AR-1), approvato sulla carta, non ancora nel codice | `PERSONAGGI-ARTIFICIERE-PALADINO-NEGROMANTE.md`, CI-1 |
| L'inventario | posti limitati; equipaggiamento: un'arma e un'armatura | RF-13 |
| Oggetti di scena già modellati | `amb_pelle` (una pelle stesa con zampe e testa), `amb_vasca`, `amb_secchio`, `amb_cesto`, `amb_sacchi`, `amb_banco_lavoro`, `amb_fuoco` | `gioco/asset/modelli/` |
| La tracolla nello stile | esiste già un modulo generico `mod_busto_cinghia` (tracolla di cuoio, 8 × 9 × 7) | STILE-VOXEL §10.2 |

## 1. Le regole comuni

Valgono **JB-1 … JB-6** (`PERSONAGGI-FABBRO-ALCHIMISTA.md`, §1). Che cosa vogliono dire qui:

- **JB-1**: niente livelli. Il Conciatore cresce con **pelli più dure** (dal dungeon), l'Allevatore con
  **cuccioli più rari** (dalla regione).
- **JB-2**: i due segni sono moduli sui socket del corpo che esistono (`busto`, `avambraccio`), dichiarati in
  `marks`.
- **JB-3**: gli attrezzi stanno nella Conceria e nella Stalla; l'arma va a riposo.
- **JB-4**: la Conceria fa **fumo di paglia**, la Stalla **paglia e piume** che volano.
- **JB-5**: la città vende la `leather_armor` semplice; il Conciatore fa le versioni rifinite.
- **JB-6**: quando le armature si vedranno, quelle del Conciatore prendono il posto del `top`, mai delle scarpe.

## 2. Conciatore

### 2.1 Chi è

**Chi rende utile ciò che resta della caccia.** Il Conciatore di Sanzen lavora fuori mano, sottovento,
vicino all'acqua. Raschia, sala, affumica la pelle col fumo di paglia di riso finché diventa bruna e morbida.
Prima di cominciare fa **un breve inchino al telaio**: una pelle era un animale, e si ringrazia.

- **Chi lo sceglie**: chi vuole **proteggere il gruppo senza appesantirlo**. Le sue armature sono leggere e
  vanno bene a tutte le classi; il suo cuoio serve anche agli altri job.
- **In città**: la bottega del fabbro vende `leather_armor`. Un **sellaio** di città, maestro del job, può
  arrivare coi maestri dei job; fino ad allora basta la bottega del fabbro.

### 2.2 Il segno: la tracolla dei ferri

Sul catalogo: «cinghia di cuoio a tracolla». Il rischio è confonderla col modulo generico `mod_busto_cinghia`.
La tracolla del Conciatore si riconosce da **tre cose**: le cuciture, i ferri e il verso.

- **`mod_busto_tracolla`** (nuovo), sul socket `busto`: una fascia larga 2 che sporge di 1 (STILE-VOXEL §5),
  dalla **spalla sinistra al fianco destro**, davanti e dietro. Guscio di circa 10 × 9 × 7, come gli altri
  moduli del busto.
- **Le cuciture**: un punto chiaro 1 × 1 ogni 2 voxel lungo i due bordi della fascia. Da vicino dice «cucita a
  mano»; da lontano resta una fascia scura con un bordo vivo.
- **I ferri**, davanti sul petto: un **astuccio** 2 × 3 × 1 cucito sulla fascia, da cui escono tre manici
  1 × 1 (punteruolo, ago grosso, lisciatoio).
- **Il coltello a mezzaluna**, dietro, sulla scapola destra: un fodero 3 × 2 × 1 con il manico che esce in
  alto. Si vede **di spalle**.
- **Colori**, tutti in `tavolozza.json`: fascia «casa, cuoio 1» #4d2f1e e «cuoio 2» #653f28 (2 voxel su 3
  il primo, STILE-VOXEL §4.2); cuciture «casa, cera 1» #d8cba6; manici «dungeon, legno scuro 2» #4a362b; punte e
  lama «città, ferro chiaro 3» #939aa5.
- **Il verso** è scelto apposta: per Kappa e Tengu il **tamburo del Taiko** pende al fianco sinistro, da una
  cinghia che scende dalla **spalla destra** (`PERSONAGGI-MIKO-TAIKO.md`). Un Taiko Conciatore porta così **due
  cinghie a X**, che si leggono tutte e due, invece di due cinghie una sull'altra.
- **Sopra l'armatura** (JB-6): la tracolla resta fuori, sopra il `top` più spesso. Il guscio si misura su
  quello: è una nota per l'architetto, quando JB-6 arriva.

### 2.3 Il gesto: `work_tannery`

- **La Conceria**: un **telaio di bambù** con una pelle tesa (`amb_telaio_pelle`, nuovo, che riusa la pelle di
  `amb_pelle`), la **vasca della concia** (`amb_vasca`, c'è), sotto il telaio un **braciere di paglia** (piccolo,
  nuovo, o `amb_fuoco` ridotto) e un bancone (`amb_banco_lavoro`, c'è).
- **All'apertura**: un breve inchino al telaio, mezzo secondo, una volta sola.
- **Primo tempo, raschia**: prende il **raschietto** a due manici dal telaio (destra sul `socket_mano_arma`,
  sinistra sull'altro manico) e fa **tre passate** dall'alto in basso, il busto che segue il braccio.
- **Secondo tempo, cuce**: al bancone, fora col **punteruolo**, poi tira il filo con l'ago in un gesto largo,
  il gomito destro che va in fuori. Tre punti.
- **Quando è pronto**: batte il cuoio col palmo, lo **solleva controluce** a due mani e lo guarda.
- **JB-4**: dal braciere sale **fumo di paglia**, chiaro e lento, finché il lavoro è aperto. È anche il modo
  in cui si affumica la pelle.
- **Modelli nuovi**: `amb_raschietto` (lama 6 × 1 × 1 fra due manici di 2), `amb_punteruolo` (5), `amb_ago`
  (3, col filo), appoggiati sul telaio e sul bancone quando nessuno lavora.

### 2.4 Che cosa fa: le ricette (proposta per il Game designer)

Quattro ricette; tre usano solo ciò che il gioco sa fare oggi. I numeri sono **indicativi**.

| Ricetta | Che cosa fa | Con che cosa | Aspetto (JB-5) |
|---|---|---|---|
| **Cuoio conciato** | materiale per gli altri job (§2.6); si vende anche in città | pelle grezza + sale | un **rotolo** di cuoio legato con uno spago, 4 × 2 × 2, bruno |
| **Giubba di pelle affumicata** | armatura leggera, un po' migliore di `leather_armor` (indicativo: riduzione 3) | `damageReduction`, nessun `classTags` | un *haori* corto di pelle, aperto davanti, con **motivi a fumo** più scuri (onde e scaglie) sul dorso |
| **Corazza di cuoio cucita** | armatura leggera migliore (indicativo: riduzione 4), da pelli dure del dungeon | `damageReduction`, nessun `classTags` | **la stessa di FA-3**: un *dō* di cuoio a strisce orizzontali, legate col cordoncino |
| **Borsa da cintura** (*dōran*) | più posti nell'inventario | **sistema nuovo** (§4) | una borsa di cuoio 3 × 3 × 2 col coperchio a ribalta e un fermaglio di legno; dopo |

- **La città** vende la `leather_armor` com'è oggi: un giubbetto liscio, senza motivi né strisce. Così la
  giubba e la corazza del Conciatore si riconoscono addosso (quando JB-6 arriva) e nell'inventario.
- **I materiali**: **pelle grezza** (comune, dalle bestie della regione), **pelle dura** (rara, dai mostri del
  dungeon), **sale** (in città). Quali nemici le lasciano lo decide il Game designer, col bottino che c'è già
  (`carriedLoot`). Finché non ci sono bestie, le pelli grezze si possono **comprare in città**, come la stoffa
  del Fabbro.

### 2.5 Il confine col Fabbro

FA-4 dice che la corazza di cuoio passa al Conciatore quando arrivano le pelli. Propongo così:

- **Il Conciatore fa il cuoio e la pelle; il Fabbro fa il metallo.** Le armature del Conciatore sono
  **leggere** e vanno a **tutte le classi** (nessun `classTags`). Quelle del Fabbro sono **pesanti**: proposta al
  Game designer di dare al *kozane* i `classTags` del corpo a corpo, e più avanti un costo in velocità
  (SNZ-115).
- **Il passaggio**: quando entra il Conciatore, la ricetta della corazza cucita **esce dalla Fucina** ed entra
  nella Conceria **con lo stesso ID e lo stesso modello**. Chi ne ha una la tiene; non ci sono due corazze
  uguali con due nomi.
- **Le riduzioni restano ordinate**: città 2 < giubba < corazza cucita < *kozane*. Il Conciatore non arriva al
  ferro; il Fabbro non scende sotto il cuoio.

### 2.6 Il cuoio per gli altri

Il **cuoio conciato** può entrare nelle ricette degli altri job, se il Game designer lo vuole: le **impugnature**
della spada temprata (Fabbro), la **corda e la presa** degli archi di legno (Falegname), il **collarino** del
compagno (Allevatore, §3.5), e la pelle dei **tamburi** dei Taiko, se un giorno il tamburo diventa un oggetto.

### 2.7 Pose ed espressioni

- Mentre cuce: **un occhio chiuso** quando infila l'ago (l'occhio sinistro 2 × 2 diventa una riga 2 × 1),
  la **bocca stretta** di lato quando tira il filo.
- Al pezzo pronto: **soffia** via la polvere (bocca a «o» 2 × 2) e annuisce una volta.
- Nessuna posa in combattimento: il job non tocca la classe (C-3 del catalogo).

## 3. Allevatore

### 3.1 Chi è

**Chi conosce le bestie.** L'Allevatore di Sanzen tiene una stalla di paglia e legno con qualche gallina e
una capra, e porta a casa i cuccioli che trova soli nella regione. Li cresce, e alcuni lo seguono fuori.

- **Chi lo sceglie**: chi vuole **dare materiali a tutti** (uova, latte, piume) e mandare un piccolo
  **compagno** con chi esce.
- **In città**: nessun mercante, oggi. Proposta: la **crusca di riso** per il mangime in vendita in città; un
  allevatore di città, maestro del job, coi maestri dei job.

### 3.2 Il segno: la treccia col pelo e la piuma

Sul catalogo: «piuma o pelo intrecciato al polso». Li teniamo **tutti e due**:

- **`mod_avambraccio_treccia`** (nuovo), sul socket `avambraccio` **sinistro** soltanto: un braccialetto
  intrecciato di **pelo di capra**, un guscio di 6 × 1 × 6 che sporge di 1, a due toni alternati come una
  treccia (un voxel chiaro, uno scuro).
- **Una piuma di fagiano** appesa all'esterno del polso: 1 × 4 × 1, a bande, che scende verso la mano. È la
  stessa piuma che la Stalla produce (§3.4).
- **Colori**, in `tavolozza.json`: pelo «campo base, fiori bianchi 2» #d6d0c6 e «fiori bianchi 1» #b9b3ac;
  piuma a bande «campo base, foglie ocra 2» #8e6f2c e «casa, pelliccia 1» #5d4a3c.
- **Un braccio solo**: la destra prende gli attrezzi e l'arma (`socket_mano_arma`); la sinistra resta libera
  per mostrare il segno.
- **Col Monaco** (MO-2): le bende del Monaco stanno sul polso. La treccia sale di 1 voxel, sopra l'ultimo giro
  di benda, e la piuma pende sopra la benda. Si vedono tutte e due.

### 3.3 Il gesto: `work_stable`

- **La Stalla**: una **mangiatoia** (`amb_mangiatoia`, nuova), il **secchio** (`amb_secchio`, c'è), il
  **cesto** (una variante di `amb_cesto` con paglia e uova), una **striglia** (`amb_striglia`, nuova, 4 × 1 × 2)
  appesa a un palo, e due animali di scena: **una capra** e **due galline**.
- **Primo tempo, nutre**: prende il secchio e **versa** il mangime nella mangiatoia, scuotendolo due volte.
- **Secondo tempo, striglia**: passa la striglia sul fianco della capra, **tre passate** lunghe, con la sinistra
  appoggiata sul suo dorso.
- **Quando è pronto**: si **accovaccia** (la posa di SNZ-112) e **alza a due mani** ciò che è pronto, davanti
  a sé: un uovo, la ciotola del latte, il sonaglio.
- **JB-4**: **paglia e piume** che si alzano piano dalla mangiatoia (particelle), finché il lavoro è aperto.
- **Modelli nuovi**: `amb_mangiatoia`, `amb_striglia`, la variante del cesto. La capra e le galline sono
  **figure animate**: ognuna avrà una scheda breve sua, quando arriva la card della Stalla.

### 3.4 Che cosa fa: le ricette (proposta per il Game designer)

Quattro ricette. Tre usano ciò che il gioco sa fare oggi (un materiale e un `modifier`); una aspetta
`summon`.

| Ricetta | Che cosa fa | Con che cosa | Aspetto (JB-5) |
|---|---|---|---|
| **Uova** | materiale per il Cuoco e l'Alchimista (l'albume lega le pozioni dense) | mangime | il **cesto di paglia** con tre uova chiare, 4 × 3 × 4 |
| **Latte di capra** | per qualche minuto **più vita massima** (indicativo: +15, 3 minuti); anche materiale per il Cuoco | `modifier` su `max_health` | un **tubo di bambù** 2 × 5 × 2 con un tappo di paglia: non è né la fiala della città né la zucca dell'Alchimista |
| **Piume di fagiano** | materiale per le frecce e gli archi del Falegname; si vendono in città | uovo di fagiano + mangime | un **mazzetto** di tre piume lunghe a bande, legate con uno spago |
| **Sonaglio dell'uribō** | chiama un **compagno**: un cinghialetto (§3.5) | `summon` (AR-1) | un **sonaglio** *suzu* d'ottone 2 × 2 × 2 su un cordino di cuoio |

- **Gli input cambiano un poco rispetto al catalogo** («uova, cuccioli»): la Stalla **prende** mangime, **uova
  di fagiano** e **cuccioli** trovati nella regione, e **dà** uova di gallina. Il fagiano verde (*kiji*) e il
  cinghiale sono animali del folklore e dei campi giapponesi.
- **I materiali**: **crusca di riso** (mangime, in città; poi dal Contadino), **uova di fagiano** (da **nidi**
  nella regione che ricrescono, come i nodi di erbe, RF-62), **cucciolo di cinghiale** (raro, nelle **tane**
  della regione). È JB-1: il compagno chiede il materiale raro.
- **Il latte e la vita massima**: l'Alchimista usa `heal` e `damage`; il latte usa `max_health`, che nessun
  altro prodotto usa. Non si sovrappongono.

### 3.5 Il compagno: l'uribō

**Riusa `summon` (AR-1)?** Sì. AR-1 dice già tutto ciò che serve: un **padrone**, segue, **attacca il nemico
che il padrone ha colpito per ultimo**, ha vita e **durata**, un **tetto**, e **si spegne** senza corpo né
oggetti. Il compagno della Stalla è **una voce di `specie.json` con l'etichetta `ally`**, come lo scheletro del
Signore delle Ossa. Le differenze stanno **nei dati**, non nel sistema:

- **Lo chiama un oggetto, non un'abilità**: si usa il sonaglio come si beve una pozione. Serve quindi che un
  oggetto porti un **effetto** (`summon`), come chiede già il Tonico del bue (FA-7) col suo `modifier`: è
  **la stessa richiesta**, fatta una volta.
- **La durata è lunga**: resta fino al ritorno al campo base o finché ha vita.
- **Il tetto**: **un uribō per giocatore**. Il compagno del **Cacciatore** (GA-8, un *shiba* o un falco)
  resta un'altra cosa: un'abilità di classe, breve. Un Cacciatore con il sonaglio ha due animali per poco
  tempo (vedi i dubbi, §6).
- **Il sonaglio non si consuma**: quando l'uribō **scappa** (vita finita), si richiama il giorno dopo, dopo il
  sonno (RF-32). Morendo si perde il sonaglio, come ogni oggetto addosso (D-05): l'Allevatore ne fa un altro.
- **Va a chi porta il sonaglio**, non solo all'Allevatore: come le spade del Fabbro, i prodotti sono per il
  gruppo.

**Piccolo e leggibile in coop a 4.** Con quattro giocatori ci possono essere quattro uribō. Per questo:

- **Piccolo**: lungo 12, largo 6, alto 8 (un quarto dell'eroe di 36). Non copre i giocatori in terza persona.
- **Di chi è**: porta un **collarino** di cuoio nel **colore primario dei vestiti** del padrone (la tinta,
  come il cordoncino del *kozane*, FA-3), col sonaglio d'ottone sotto il mento.
- **Debole**: poco danno, poca vita (indicativo: un quarto del danno del padrone, vita di un goblin). Distrae
  i nemici; non vince da solo. Non deve diventare una seconda classe.
- **Non si mette in mezzo**: proposta al Developer che gli alleati **non fermino** i giocatori quando
  camminano. E finché le forme non hanno il lato (CI-2), i colpi ad arco dei compagni lo feriscono: va
  detto alla squadra.

**Com'è, in breve** (la scheda completa, in sei parti, arriva con la sua card):

- **Sagoma**: un barilotto basso su quattro zampette, il grugno davanti, una codina dritta. Di spalle: le
  **strisce chiare lungo il dorso**, il segno degli *uribō* veri.
- **Misure**: corpo 8 × 5 × 6; testa 5 × 5 × 5 con un grugno 3 × 2 × 2 e due narici; orecchie 1 × 2 × 1;
  zampe 2 × 2 × 2; coda 1 × 2 × 1.
- **Colori**, in `tavolozza.json`: pelo «casa, pelliccia 2» #75604d e «pelliccia 1» #5d4a3c; tre strisce
  «pelliccia 4» #a89078; grugno «pelliccia 1» #5d4a3c; sonaglio «città, oro 2» #dcab48 e «oro 1» #b5832c;
  collarino nella tinta del padrone («tinta, principale» #d2d2d8, ritinta).
- **Ossa**: corpo, testa, quattro zampe, coda.
- **Animazioni**: `idle` (annusa a terra, la coda che gira), `run` (trotto fitto), `attack` (testa bassa,
  scatto di mezzo metro e indietro), `hit` (un saltello), `flee`: si gira, **scappa** e sparisce in uno sbuffo
  di polvere. Non muore: torna alla Stalla. È l'«animazione sua» di AR-1.
- **Più avanti**, con lo stesso sistema: altri cuccioli della regione, sempre animali veri e piccoli (per
  esempio una **donnola**, *itachi*, veloce e fragile). Una card ciascuno.

### 3.6 Pose ed espressioni

- Mentre versa: **fischietta** (bocca a «o» 2 × 2).
- Mentre striglia: **occhi a mezzaluna**, contenti (la riga bassa dei due occhi si spegne).
- Al prodotto pronto: **sorriso largo**; quando chiama l'uribō col sonaglio, alza la sinistra (la treccia si
  vede).
- Nessuna posa in combattimento: il job non tocca la classe.

## 4. Che cosa serve, in pratica

**Che cosa manca nel gioco** (va fatto prima, o insieme):

1. **Le pelli**: pelle grezza e pelle dura non esistono, né le **bestie** che le lasciano. Primo passo: pelli
   grezze in vendita in città.
2. **Il sale** e la **crusca di riso**: due oggetti da vendere in città.
3. **Uova di fagiano** e **cuccioli di cinghiale**: non esistono, né i **nidi** e le **tane** nella regione.
4. **Gli oggetti con un effetto**: oggi una pozione sa solo `heal`. Il latte (`modifier`) e il sonaglio
   (`summon`) lo chiedono, come già il Tonico del bue (FA-7).
5. **`summon`** (AR-1): solo proposto. Finché non c'è, l'Allevatore **non ha il compagno**: fa uova, latte e
   piume.
6. **La borsa** chiede un sistema nuovo: un oggetto portato che **aggiunge posti** all'inventario. Va dopo;
   le altre tre ricette del Conciatore non lo aspettano.

**Per ruolo, quando arrivano le card:**

1. **Game designer**: i due job in `job.json` (con `marks`); i numeri delle otto ricette; pelli, sale, crusca,
   uova, piume nei dati; quali nemici lasciano le pelli; i nidi e le tane; il tetto e la durata dell'uribō;
   il passaggio della corazza cucita (§2.5).
2. **Voxel artist**: i due segni (`mod_busto_tracolla`, `mod_avambraccio_treccia`); giubba, rotolo, cesto,
   tubo di bambù, mazzetto di piume, sonaglio; telaio, raschietto, punteruolo, ago, mangiatoia, striglia;
   l'uribō, la capra e le galline, ognuno dalla sua scheda.
3. **Developer Godot**: le animazioni `work_tannery` e `work_stable` con gli attrezzi (JB-3); il fumo e la
   paglia (JB-4); l'effetto sugli oggetti; `summon` con AR-1.

## 5. Che cosa non cambia

Gli ID `blacksmith`, `alchemist`, `leather_armor`, `iron_ore`, `healing_potion`; le regole dei job esclusivi
(D-27, D-36); la schermata di lavorazione comune (SNZ-29); le regole JB-1 … JB-6; il sistema `summon` come lo
descrive AR-1; l'aspetto della corazza cucita (FA-3), che cambia solo struttura.

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **CN-1** | **Conciatore**: chi rende utile ciò che resta della caccia; affumica la pelle col fumo di paglia; un breve inchino al telaio prima di lavorare |
| **CN-2** | Segno: **`mod_busto_tracolla`**, dalla **spalla sinistra al fianco destro**, con le **cuciture chiare**, l'**astuccio dei ferri** davanti e il **coltello a mezzaluna** dietro; si distingue da `mod_busto_cinghia`; col Taiko fa una X |
| **CN-3** | Gesto `work_tannery`: **raschia** tre volte al telaio, **cuce** tre punti al bancone, **solleva il cuoio controluce**; fumo di paglia dal braciere |
| **CN-4** | Ricette: **Cuoio conciato** (materiale), **Giubba di pelle affumicata** e **Corazza di cuoio cucita** (`damageReduction`, per tutte le classi), **Borsa da cintura** (dopo, sistema nuovo) |
| **CN-5** | **Il Conciatore fa cuoio e pelle, il Fabbro il metallo**: armature leggere per tutti contro pesanti; la corazza cucita passa alla Conceria **con lo stesso ID e modello** |
| **CN-6** | Materiali: **pelle grezza** (regione), **pelle dura** (dungeon), **sale** (città); all'inizio le pelli grezze si comprano in città |
| **CN-7** | Espressioni: **un occhio chiuso** quando infila l'ago, **soffia** la polvere al pezzo pronto |
| **AL-1** | **Allevatore**: chi conosce le bestie; una stalla con galline e una capra, e i cuccioli trovati nella regione |
| **AL-2** | Segno: **`mod_avambraccio_treccia`** al polso **sinistro**, pelo di capra intrecciato con una **piuma di fagiano** appesa; col Monaco sale di 1 sopra le bende |
| **AL-3** | Gesto `work_stable`: **versa** il mangime, **striglia** la capra, si **accovaccia** e alza il prodotto a due mani; paglia e piume che volano |
| **AL-4** | Ricette: **Uova** (materiale), **Latte di capra** (`modifier` su `max_health`, nel **tubo di bambù**), **Piume di fagiano** (materiale), **Sonaglio dell'uribō** (`summon`) |
| **AL-5** | Il compagno **riusa `summon` (AR-1)**, senza un sistema nuovo; lo chiama un **oggetto** (il sonaglio), dura fino al ritorno, **uno per giocatore**, il sonaglio non si consuma |
| **AL-6** | L'**uribō**: cinghialetto striato, 12 × 6 × 8, **collarino nel colore del padrone**, debole; quando finisce la vita **scappa** e torna alla Stalla, non muore |
| **AL-7** | La Stalla **prende** mangime (crusca di riso), uova di fagiano (nidi) e cuccioli (tane), e **dà** uova, latte e piume agli altri job: Cuoco, Alchimista, Falegname |
| **AL-8** | Gli animali dei compagni sono **animali veri e piccoli** con un nome giapponese (*uribō*, poi *itachi*), mai creature di altri giochi; ognuno ha la sua scheda prima del modello |

**Dubbi aperti**, per chi coordina:

1. **Cacciatore e uribō**: due animali per lo stesso giocatore? Proposta: sì, perché quello del Cacciatore è
   breve. In alternativa, **un animale per giocatore** in tutto.
2. **Latte e pasti del Cuoco**: tutti e due danno un aiuto prima o durante la spedizione. Proposta: il latte
   dura minuti e dà solo vita massima; i pasti del Cuoco durano la spedizione e danno altro.
3. **Mangime**: il catalogo dà al Contadino il raccolto per Cuoco, Alchimista e Maestro del tè. Proposta:
   aggiungere l'Allevatore.
4. **Il *kozane* solo per il corpo a corpo** (CN-5) tocca le ricette del Fabbro (FA-3): va bene al Game
   designer?
