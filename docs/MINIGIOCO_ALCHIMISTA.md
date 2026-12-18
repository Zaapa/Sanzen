# Il minigioco dell'alchimista — proposta di design (SNZ-280)

> **Stato: proposta**, da approvare dalla persona. Niente di questo documento è ancora codice o dati:
> i campi e i numeri qui sotto sono quelli che proponiamo, e diventano veri solo con le card di §10.
> La pagina per la persona, con gli schemi delle tre fasi viste dagli occhi del personaggio e le tabelle dei numeri, è
> `mockups/proposte/snz-280.html`. Il modello di forma e di regole è `docs/MINIGIOCO_FABBRO.md` (SNZ-270): qui si scrive
> solo ciò che cambia, e il resto si rimanda là.

## 1. Da dove partiamo

- La persona, 18/12/2026: «iniziamo a pensare anche al minigioco dell'alchimista». Le sue risposte: **le stesse regole del
  fabbro** — il minigioco è **facoltativo**, il **«Prepara» col clic resta** e dà un **Comune**, tutto **in prima persona**,
  fatto bene dà **qualità, meno ingredienti ed esperienza del job**, **in gruppo gli altri guardano soltanto**, smettere
  **prima del primo consumo non perde nulla** e dopo dà un **Comune**, il grado più basso è il **Comune**.
- **Le fasi scelte**: pestare le erbe nel mortaio, scaldare e mescolare, distillare e imbottigliare. **Non** il dosaggio.
- **Il premio del grado** per una pozione: **effetto più forte**, **effetto più lungo** (per quelle che durano) e **boccette in più**.
- Oggi (SNZ-27, SNZ-253): il Laboratorio (struttura `laboratory`, job `alchemist`, scheda `potions`) ha la schermata della
  lavorazione al marcatore `struttura` (vicino al calderone); l'ospite toglie gli ingredienti dallo zaino e dalla grande
  cassa e mette la pozione nel deposito del Laboratorio. Solo chi ha il job `alchemist` lavora (RF-52).
- Il Laboratorio (`gioco/livelli/edifici/laboratorio.livello`) ha già i pezzi delle tre postazioni: il **`mortaio`** sul
  `banco_alchimia` in fondo, il **`calderone`** sul davanti accanto al `camino`, l'**`alambicco`** accanto al mortaio, e
  `ampolle` e `scaffale_pozioni` per le boccette.
- Sui rami di SNZ-272 e SNZ-273 ci sono già **il grado degli oggetti** (`grade` su ogni pila: `common`, `good`, `fine`,
  `masterwork`; `inventory.grades` in `parametri.json`; pile di gradi diversi non si impilano) e **l'esperienza del job**
  (`jobExperience`; `crafting.gradeExperience` [10, 15, 20, 30] e `crafting.quickCraftExperience` 10, che vale già anche al
  Laboratorio).

## 2. Il giro in breve

Nella schermata della lavorazione del Laboratorio, sotto la ricetta scelta, accanto a **«Prepara»** (il clic di oggi) c'è
**«Prepara a mano»**.

| Comando | Tastiera e mouse | Controller |
|---|---|---|
| Prepara (subito, qualità Comune) | clic su «Prepara» | A (pulsante in basso) |
| Prepara a mano (il minigioco) | clic su «Prepara a mano» | Y (pulsante in alto) |

Oggi il pulsante dice «Lavora» (`crafting.craft`) alla Fucina come al Laboratorio: «Prepara» è il nome che usa la persona,
e lo scrive in `testi.csv` la card dell'interfaccia, insieme a «Forgia» del fabbro.

«Prepara a mano» chiude la schermata e il personaggio, in prima persona, passa dal **mortaio** al **calderone**
all'**alambicco**: la camera scivola da sola alla postazione dopo (1 s), senza camminare, come alla Fucina. Le tre fasi stanno
**intorno a un minuto** (54-57 s con i passaggi e l'esito, §6.1). Alla fine l'esito dice il grado, la cura o l'effetto, le
boccette, gli ingredienti risparmiati e l'esperienza del job; le boccette vanno nel deposito del Laboratorio come oggi.

I comandi sono **quelli del fabbro**, più uno solo nuovo, per mescolare:

- **Lavora** (`craft_act`): clic sinistro / grilletto destro (RT);
- **Mescola** (`craft_stir`, nuovo): **muovere il mouse in cerchio** / **ruotare la levetta destra**; da tastiera, in
  alternativa, **W D S A in giro** (ogni tasto dopo il precedente è un quarto di giro). Si usa solo al calderone. Vedi la
  domanda D-3.
- **I quattro segni** (`craft_up/right/down/left`) non servono all'alchimista.
- **Smetti** (Esc / Start) chiede conferma (§7).

Fuori dalla mescolata il mouse e la levetta destra non girano la camera: la inquadra da sola il minigioco.

## 3. Le fasi

Ogni fase dà un **punteggio da 0 a 100**, come alla Fucina; i tipi di fase sono codice, le ricette li mettono in fila coi loro
parametri (§6.2). I valori di un colpo sono quelli del fabbro: **perfetto 100, buono 60, fuori 0**.

### 3.1 Pestare le erbe nel mortaio (`grind`) — al banco, circa 12 s

In prima persona si vedono il mortaio sul banco, la mano sinistra che lo tiene e la destra col **pestello**. Il pestello
sale e scende da solo a una **cadenza fissa** (un battito ogni 0,8 s, con un «toc» di legno e un cerchio che pulsa sul bordo
del mortaio): si preme **Lavora** quando il pestello tocca il fondo.

- **Perfetto**: entro ±0,08 s dal battito (100), le erbe si schiacciano e il verde scurisce;
- **Buono**: entro ±0,18 s (60);
- **Fuori**: una pressione lontana dal battito (0) **fa schizzare** un ciuffo fuori dal mortaio; un battito senza
  pressione è un battito perso (0), senza schizzo.

Nel mortaio le erbe passano per **tre stadi** a vista: foglie, poltiglia, polvere fine. Il numero dei battiti lo dice la
ricetta (12-14 oggi). Alla fine si **versa** nel calderone (1 s, da solo): **è il momento in cui gli ingredienti si
consumano** (il «primo consumo», §7).

**Come si sbaglia**: premere fuori tempo (schizzi), premere a raffica (ogni pressione fuori dalla finestra è uno schizzo),
saltare i battiti. **Punteggio**: la media dei battiti. **Conta anche per gli ingredienti** (§5.2): un'erba pestata bene ne
fa bastare meno.

### 3.2 Scaldare e mescolare (`brew`) — al calderone, 14 s a stadio

Si vede il calderone dall'alto, il mestolo nella mano destra e, sotto, il fuoco. Due indicatori, da tenere insieme:

1. **Il calore**: un termometro a fianco sale a ogni pressione di **Lavora** (la mano sinistra soffia col soffietto o butta un
   ciocco: +10%) e scende da solo (−12% al secondo): circa una pressione al secondo. Va tenuto nella **fascia dello stadio**:
   *dolce* 30-50%, *vivo* 50-70%, *forte* 70-90%.
2. **La mescolata**: si gira il mestolo in cerchio con **Mescola**; un quadrante a fianco dice la velocità. Va tenuta
   **fra 0,8 e 1,4 giri al secondo** (con W D S A: fra 3 e 6 tasti al secondo).

Ogni ricetta ha **uno, due o tre stadi** di 14 s, ognuno con la sua fascia di calore: al cambio dello stadio il liquido
**cambia colore** (dal verde dell'erba al rosso della cura, al giallo del vigore) e la fascia sul termometro si sposta.

**Come si sbaglia**: sotto la fascia il liquido non bolle e si fa torbido; sopra, bolle troppo e il termometro diventa rosso;
mescolare piano fa attaccare sul fondo (bolle scure), troppo forte fa **traboccare** (schizzi sul bordo). **Punteggio**: 50%
il tempo con il calore nella fascia, 50% il tempo con la mescolata nella sua, su tutti gli stadi. È il cuore della pozione e
**pesa il doppio** delle altre due fasi.

> **SNZ-377, un gesto solo** (la persona: «troppo complicato cliccare e ruotare il mouse contemporaneamente»). Lavora al calderone
> non fa più niente: il fuoco si tiene da sé al centro della fascia dello stadio, e il termometro lo mostra. Si gira e basta (il
> mouse, la levetta destra o W D S A in giro), e la mescolata giusta **segue il fuoco**: 0,8-1,4 giri al secondo col *vivo*, la
> stessa fascia nella misura del centro della fascia di calore col *dolce* (due terzi, 0,53-0,93) e col *forte* (quattro terzi,
> 1,07-1,87). Il punteggio è il tempo con la mescolata nella fascia del suo stadio (`heatShare` a 0 in `parametri.json`). Ogni giro
> del giocatore è un giro del mestolo, anche per chi guarda.

### 3.3 Distillare e imbottigliare (`distill`) — all'alambicco, circa 11 s

Si vede la boccia dell'alambicco col liquido che bolle e, al becco, **le gocce** che cadono. Le gocce cambiano aspetto da sole:
prima **torbide** (la «testa», da 2 a 4 s, la decide il seme dell'ospite), poi **limpide e del colore della pozione** (il
«cuore», 5 s), poi di nuovo **torbide** (la «coda»).

1. **Il taglio d'inizio**: si preme **Lavora** per mettere la boccetta sotto il becco **quando le gocce diventano limpide**:
   entro 0,4 s è perfetto, entro 1 s buono; prima, nella boccetta entra la testa (0).
2. **Il taglio di fine**: si preme **Lavora** per toglierla **quando tornano torbide**: entro 0,4 s dal cambio è perfetto,
   entro 1 s buono (prima o dopo); oltre 1 s dopo, entra la coda (0); se non si preme mai, dopo 3 s la fase va avanti da
   sola (0).
3. **Riempire e tappare**: si tiene premuto **Lavora** per versare il distillato nella boccetta (40% al secondo) e si lascia
   **quando arriva alla linea** (85-100% buono, 92-100% perfetto), come la colata del fabbro; il tappo lo mette la mano da sola.

**Come si sbaglia**: tagliare presto (testa torbida) o tardi (coda torbida); lasciare la boccetta mezza vuota o farla
traboccare. **Punteggio**: 35% il taglio d'inizio, 35% quello di fine, 30% il riempimento.

### 3.4 Il passaggio e l'esito

Fra due fasi la camera scivola alla postazione dopo (1 s) e la scritta della fase compare in alto («Scaldare e mescolare», 2
di 3). Alla fine (2 s) un riquadro dice: il **grado**, l'effetto che ne viene («Cura 84», «Danno +6 per 90 s»), le **boccette**
(«2 boccette»), gli **ingredienti risparmiati** e l'**esperienza del job**. Le boccette vanno nel deposito del Laboratorio,
come col clic.

## 4. Dal punteggio al grado

Il punteggio del lavoro **S** è la media pesata delle fasi: `brew` pesa 2, `grind` e `distill` 1 (il peso sta nel tipo, nei
parametri). Le soglie dei gradi sono **quelle del fabbro**:

| Grado | S | Cornice dell'icona | Esperienza del job |
|---|---|---|---|
| **Comune** | sotto 50, o «Prepara» col clic | quella di oggi | 10 |
| **Buono** | 50-74 | verde | 15 |
| **Fine** | 75-91 | blu | 20 |
| **Capolavoro** | 92-100 | oro | 30 |

Il **Comune è il pavimento**: un lavoro a mano andato male non dà mai meno del clic. La qualità è **della pozione**: una
pozione Fine e una Comune sono due pile diverse nello zaino, nel deposito, nel salvataggio e sulla rete (già così con SNZ-272).

## 5. Che cosa dà il grado a una pozione

### 5.1 Forza, durata, boccette

| Grado | Forza (cura e valore degli effetti) | Durata (effetti a tempo) | Boccette in più | Prezzo (quando ci sarà) |
|---|---|---|---|---|
| **Comune** | ×1 | ×1 | nessuna | ×1 |
| **Buono** | ×1,2 | ×1,25 | nessuna | ×1,25 |
| **Fine** | ×1,4 | ×1,5 | +1 una volta su due | ×1,5 |
| **Capolavoro** | ×1,6 | ×2 | +1 sempre | ×2 |

- **La forza** moltiplica `heal` e il `value` degli `effects` positivi della pozione (in `oggetti.json`), **arrotondata per
  eccesso**, e ogni grado dà **almeno 1 in più** del grado prima: con valori piccoli come +4 al danno i gradi non finiscono
  sullo stesso numero. Le pozioni hanno numeri più grandi delle armature (una cura è 30 o 60), quindi qui un moltiplicatore
  funziona meglio dei numeri fissi del fabbro; un valore negativo (un effetto che toglie) non si moltiplica.
- **La durata** moltiplica `durationSeconds` degli effetti a tempo (`modifier`), arrotondata al secondo.
- **Le boccette in più** si aggiungono alla `quantity` del prodotto della ricetta: col Fine l'ospite tira a sorte (50%),
  col Capolavoro ce n'è sempre una. Sono dello stesso grado. Vedi la domanda D-1.
- Il grado si applica **quando si beve**: la pozione resta nei dati come oggi, e la regola che la usa legge il suo grado.
  Vale per **ogni** pozione, anche per quelle che non hanno ricetta (oggi `healing_potion`), così una pozione Fine trovata
  in un bottino o venduta un giorno da un mercante funziona già.

Con le pozioni di oggi:

| Pozione | Comune | Buono | Fine | Capolavoro |
|---|---|---|---|---|
| Pozione di cura superiore (`greater_healing_potion`, `heal` 60) | Cura 60 | Cura 72 | Cura 84 | Cura 96 |
| Pozione di vigore (`vigor_potion`, danno +4 per 60 s) | +4 per 60 s | +5 per 75 s | +6 per 90 s | +7 per 120 s |
| Pozione di cura (`healing_potion`, `heal` 30, senza ricetta) | Cura 30 | Cura 36 | Cura 42 | Cura 48 |
| Boccette per lavoro (tutte e due le ricette) | 1 | 1 | 1 o 2 | 2 |

La vita massima è 100 (più 10 a livello): una Cura 96 di Capolavoro è quasi una vita intera, una ricompensa forte ma non
oltre la vita di un personaggio. Quale pozione beve il rombo delle scorciatoie quando ce ne sono di gradi diversi lo chiede
la domanda D-2.

### 5.2 Meno ingredienti: la resa del mortaio

Il risparmio viene **solo dal mortaio** (§3.1), che è la fase in cui gli ingredienti si consumano, con **la stessa tabella della
fusione del fabbro**:

| Punteggio del mortaio | Risparmio su ogni ingrediente |
|---|---|
| sotto 75 | nessuno |
| 75-94 | 15%, arrotondato per eccesso |
| 95-100 | 30%, arrotondato per eccesso |

Mai sotto 1 dell'ingrediente. Con le ricette di oggi:

| Ricetta | Ingredienti | Mortaio 75-94 | Mortaio 95+ |
|---|---|---|---|
| Pozione di cura superiore | 3 erbe | 2 erbe | 2 erbe |
| Pozione di vigore | 2 erbe, 1 minerale di ferro | 1 erba, 1 minerale | 1 erba, 1 minerale |

Con quantità così piccole l'arrotondamento per eccesso fa risparmiare molto (2 erbe → 1): è la stessa regola del fabbro
(arco: 3 → 2), e la domanda D-4 chiede se va bene anche qui. Per cominciare servono **tutti** gli ingredienti; il risparmio
è ciò che l'ospite **non toglie** al versamento nel calderone.

### 5.3 L'esperienza del job

Quella del fabbro, senza niente di nuovo: `crafting.gradeExperience` [10, 15, 20, 30] per il lavoro a mano,
`crafting.quickCraftExperience` 10 per «Prepara» (che il ramo di SNZ-273 dà già al Laboratorio). Le boccette in più non danno
esperienza in più: l'esperienza è del lavoro.

## 6. Le fasi di ogni ricetta

### 6.1 Le ricette di oggi

| Ricetta | Fasi | Parametri | Durata (con passaggi ed esito) |
|---|---|---|---|
| Pozione di cura superiore (`greater_healing_potion`) | Mortaio → Calderone → Alambicco | 14 battiti; stadi *dolce*, *vivo* | ~56 s |
| Pozione di vigore (`vigor_potion`) | Mortaio → Calderone → Alambicco | 12 battiti; stadi *vivo*, *forte* | ~55 s |

Il conto della cura superiore: mortaio 14 × 0,8 = 11,2 + versare 1 ≈ 12; calderone 2 stadi × 14 = 28; alambicco testa 2-4 +
cuore 5 + il taglio ~0,5 + riempire ~2,3 + tappo 0,5 ≈ 10-12; due passaggi da 1 s; esito 2 = 54-58 s secondo la testa. La
pozione di vigore ha 2 battiti in meno (−1,6 s). Una ricetta più difficile, in futuro, mette tre stadi al calderone (~70 s).

### 6.2 Come una ricetta dichiara le sue fasi

Lo **stesso campo del fabbro**, `handwork`, facoltativo, nella ricetta di `ricette.json`, con tre tipi di fase nuovi. Senza
`handwork` la ricetta ha solo «Prepara».

```json
{ "id": "vigor_potion", "structureId": "laboratory", "job": "alchemist", "category": "potions",
  "ingredients": [ { "itemId": "healing_herb", "quantity": 2 }, { "itemId": "iron_ore", "quantity": 1 } ],
  "product": { "itemId": "vigor_potion", "quantity": 1 },
  "handwork": { "phases": [
    { "type": "grind", "beats": 12 },
    { "type": "brew", "heat": [ "medium", "high" ] },
    { "type": "distill" }
  ] } }
```

- `type`: uno di `grind`, `brew`, `distill` (oltre ai quattro del fabbro). Un tipo nuovo è codice, una ricetta nuova no.
- `grind.beats` da 6 a 20; `brew.heat` da 1 a 3 stadi, ognuno una delle fasce di `parametri.json` (`low`, `medium`,
  `high`: *dolce*, *vivo*, *forte*); `distill` non ha parametri.
- Le regole di forma del fabbro restano: da 1 a 6 fasi, **la prima fase è quella in cui si consuma** (qui `grind`, col
  versamento), il risparmio c'è solo se la ricetta ha una fase che lo dà (`smelt` o `grind`). La validazione all'avvio lo
  controlla col file, la ricetta, il campo e il motivo (RNF-06); il codice non guarda mai l'`id` della ricetta (E-1), né
  sceglie le fasi dalla struttura: una ricetta della Fucina con `grind` sarebbe valida (ma non c'è una postazione: la
  validazione chiede che la struttura abbia il pezzo della postazione, §6.4).
- Il **colore** del liquido di ogni stadio e quello delle gocce del cuore stanno nella pozione, in `oggetti.json`, come
  campo facoltativo `brewColors` (`["#5a8a3a", "#c8402e"]`, uno a stadio, l'ultimo anche per il distillato); senza, i colori
  dei tre stadi vengono da `parametri.json`. È un campo nuovo, quindi codice (card 1 di §10).

### 6.3 I numeri in `parametri.json` (proposti)

Dentro la sezione `crafting` del fabbro, accanto ai suoi tipi; i nomi e la forma seguono quelli dei rami di SNZ-272 e
SNZ-273:

```json
"crafting": {
  "handwork": {
    "grind":   { "beatSeconds": 0.8, "perfect": 0.08, "good": 0.18, "pourSeconds": 1.0, "stages": 3, "weight": 1 },
    "brew":    { "stageSeconds": 14.0, "heatPerPress": 0.10, "heatLossPerSecond": 0.12,
                 "bands": { "low": [0.30, 0.50], "medium": [0.50, 0.70], "high": [0.70, 0.90] },
                 "stirTurnsPerSecond": [0.8, 1.4], "heatShare": 0.5, "weight": 2 },
    "distill": { "headSeconds": [2.0, 4.0], "heartSeconds": 5.0, "cutPerfect": 0.4, "cutGood": 1.0, "cutTimeout": 3.0,
                 "fillPerSecond": 0.40, "fillGood": [0.85, 1.0], "fillPerfect": [0.92, 1.0],
                 "cutShare": 0.35, "weight": 1 }
  },
  "grindSavings": [ { "minScore": 75, "share": 0.15 }, { "minScore": 95, "share": 0.30 } ],
  "extraBottleChance": [ 0.0, 0.0, 0.5, 1.0 ]
},
"inventory": { "grades": {
  "potionPower":    [ 1.0, 1.2, 1.4, 1.6 ],
  "potionDuration": [ 1.0, 1.25, 1.5, 2.0 ]
} }
```

- `potionPower` e `potionDuration`: 4 numeri ≥ 1, mai sotto il grado prima, come `weaponDamage` e `armorDamageReduction`
  di SNZ-272; `extraBottleChance`: 4 numeri fra 0 e 1, mai sotto il grado prima.
- `grindSavings` ha gli stessi numeri di `smeltSavings`: se la persona preferisce una tabella sola per tutti e due, si
  chiama `savings` e la usano tutte le fasi che danno risparmio (una scelta della card 1, non della persona).
- I testi nuovi (le fasi, i messaggi di §3, «Prepara a mano», le boccette nell'esito) vanno in `testi.csv`.

### 6.4 Le postazioni

Le tre postazioni sono i pezzi del Laboratorio che già ci sono: `mortaio` (sul `banco_alchimia` in fondo), `calderone` (sul
davanti), `alambicco` (accanto al mortaio). Come alla Fucina, il tipo di fase dice il pezzo della sua postazione (nei
parametri: `grind` → `mortaio`, `brew` → `calderone`, `distill` → `alambicco`) e la camera si mette davanti al pezzo che
trova nel lotto. Il giro va dal fondo al davanti e di nuovo in fondo: la camera scivola in 1 s, che basta anche per i circa 9
m fra il banco e il calderone.

## 7. Il gruppo: chi decide, chi guarda, chi smette

È tutto **come alla Fucina** (MINIGIOCO_FABBRO §6), con gli stessi messaggi; cambiano solo le parole:

1. **Si comincia** (`HandworkStart`): l'ospite controlla job, portata, ingredienti (tutti), che la ricetta abbia `handwork`
   e che il **Laboratorio sia libero**. Se sì risponde col **seme** (qui decide la durata della testa all'alambicco e la
   sorte della boccetta in più) e il Laboratorio diventa «occupato». Niente si toglie ancora.
2. **Il versamento** (`HandworkPour`, alla fine del mortaio): il client manda il punteggio del mortaio; l'ospite toglie gli
   ingredienti meno il risparmio, nello stesso passo e con lo stesso salvataggio di oggi. Se nel frattempo mancano (qualcuno
   ha preso dalla grande cassa) il lavoro si ferma con `crafting_missing_materials` e niente cambia.
3. **La fine** (`HandworkFinish`): il client manda i punteggi delle fasi; l'ospite li tiene fra 0 e 100, controlla col suo
   orologio i minimi di ogni fase (il calderone non può durare meno dei suoi stadi), calcola S, il grado, le boccette e
   l'esperienza, mette le boccette **col loro grado** nel deposito e libera il Laboratorio. Il deposito che non ha posto per le
   boccette (contando quella in più possibile) ferma il lavoro al passo 1.

I tempi si misurano sul PC di chi gioca; l'ospite controlla solo che i numeri siano possibili.

**Gli altri vedono** il corpo di chi lavora alla postazione giusta, con le animazioni (pestare, soffiare sul fuoco e
mescolare, mettere e togliere la boccetta, riempire) e i suoni; ogni battito del mortaio e ogni taglio arrivano come evento,
con «perfetto», «buono» o «fuori», per lo schizzo e il suono giusti; ogni cambio di stadio del calderone arriva come evento,
e **il liquido cambia colore anche per loro**, con il vapore. Sopra il Laboratorio un'etichetta: «Al lavoro: Pozione di
vigore». **Non** vedono il termometro, il quadrante, il cerchio dei battiti né la linea della boccetta, e non usano il
Laboratorio né il suo deposito finché il lavoro non finisce («Laboratorio occupato»). Possono guardare, parlare, andarsene.

**Smettere a metà**:

| Quando | Come | Che cosa succede |
|---|---|---|
| prima del versamento nel calderone | *Smetti* confermato, caduta di rete, l'ospite chiude, troppo lontano | niente è stato tolto: gli ingredienti restano dove sono, niente esperienza |
| dopo il versamento | *Smetti* confermato | la pozione si finisce come **Comune**, **una boccetta**, coi materiali già tolti (meno il risparmio già guadagnato al mortaio) e l'esperienza del clic (10) |
| dopo il versamento | caduta di rete, l'ospite chiude la partita, il PC si spegne | come sopra: l'ospite chiude il lavoro come Comune appena se ne accorge, o al prossimo avvio dal salvataggio (il lavoro aperto del Laboratorio) |

## 8. Prima persona, camera e comandi

- Si entra dalla schermata della lavorazione, quindi si è già nel Laboratorio e in prima persona. Durante il lavoro il
  movimento, il salto, le abilità e il rombo delle scorciatoie sono spenti; la camera la guida il minigioco.
- In prima persona si vedono le **mani**: al mortaio la sinistra tiene la ciotola e la destra il pestello; al calderone la
  destra il mestolo e la sinistra il soffietto; all'alambicco la destra la boccetta.
- Gli indicatori (il cerchio dei battiti, termometro e quadrante, la linea della boccetta) stanno al centro, grandi; la
  riuscita si sente anche col suono (il «toc» pieno o sordo, il gorgoglio, la goccia), per chi non guarda gli indicatori.
- **Mescola** col mouse conta i giri attorno al centro dello schermo (non la camera); con la levetta destra i giri della
  levetta; con W D S A i quarti di giro. La vibrazione del controller sullo schizzo e sul trabocco è una proposta per la card
  dell'interfaccia.

## 9. I pezzi del fabbro che si riusano

| Pezzo del fabbro (MINIGIOCO_FABBRO) | Si riusa così | Che cosa si aggiunge |
|---|---|---|
| Le regole: punteggi 100/60/0, S media pesata, soglie dei gradi, Comune come pavimento (§4.1) | uguali | i pesi dei tre tipi nuovi |
| Il grado sulla pila (SNZ-272) | uguale: le pozioni hanno già `grade` | `potionPower`, `potionDuration` e la regola che li applica quando si beve |
| L'esperienza del job (SNZ-273) | uguale, già anche al Laboratorio | niente |
| Il risparmio della fusione (§4.2) | la stessa tabella e lo stesso arrotondamento, dal mortaio | `grindSavings` (o una tabella sola) |
| La finestra a tempo della martellatura (§3.2) | i battiti del mortaio: stesse finestre ±0,08 / ±0,18 | la cadenza fissa al posto dell'anello |
| La fascia del mantice (§3.1) | il calore del calderone | più fasce, a stadi |
| La colata (§3.1) | il riempimento della boccetta | niente |
| `handwork` in `ricette.json` e la sua validazione (§5.2) | uguale | tre tipi, `brewColors` in `oggetti.json` |
| La rete: `HandworkStart`, `HandworkPour`, `HandworkFinish`, `HandworkAbort`, la struttura occupata, il lavoro aperto nel salvataggio, gli eventi dei colpi (§6) | uguale, per ogni struttura con ricette `handwork` | l'evento del cambio di stadio; la boccetta in più nel seme |
| L'interfaccia: il pulsante «… a mano», la camera di postazione in postazione, l'esito, *Smetti*, i simboli del dispositivo (§7) | uguale | i tre indicatori nuovi e l'azione `craft_stir` |

## 10. Le card di sviluppo proposte (da creare solo dopo l'approvazione)

Tutte dopo le card del fabbro corrispondenti (MINIGIOCO_FABBRO §9), di cui riusano il codice.

| # | Card | Ruolo | Che cosa | Dipende da |
|---|---|---|---|---|
| 1 | Le regole del lavoro a mano dell'alchimista | Developer Godot | `Rules/Crafting`: i tipi `grind`, `brew`, `distill` coi punteggi, il risparmio del mortaio, le boccette in più col seme; `brewColors` in `oggetti.json`, i numeri di §6.3 e la validazione; prove di `Sanzen.Core` sui casi di §3-§7 | fabbro 3 |
| 2 | Il grado delle pozioni | Developer Godot | `potionPower` e `potionDuration` applicati quando si beve (cura, `modifier` a tempo), il nome e l'effetto col grado nella schermata e nell'inventario, il rombo delle scorciatoie coi gradi (D-2); prove | SNZ-272 |
| 3 | La rete del Laboratorio | Developer Godot | i messaggi del fabbro per il Laboratorio (occupato, lavoro aperto nel salvataggio), il seme della testa e della boccetta in più, gli eventi dei battiti, dei tagli e degli stadi (col colore) per gli altri | 1, fabbro 4 |
| 4 | L'interfaccia del lavoro a mano dell'alchimista | Developer Godot (UI) | «Prepara a mano», la camera fra mortaio, calderone e alambicco, il cerchio dei battiti, termometro e quadrante, la linea della boccetta, l'azione `craft_stir` (mouse in cerchio, levetta destra, W D S A in giro), l'esito con le boccette; testi | 1, 3, fabbro 5 |
| 5 | Modelli e animazioni del laboratorio | Modellatore / animatore | pestello, mestolo, soffietto, boccetta in mano; le erbe nel mortaio nei tre stadi; il liquido del calderone che cambia colore, il vapore, le bolle; le gocce torbide e limpide; le pose in prima e in terza persona | — (in parallelo) |
| 6 | I suoni del laboratorio | chi fa l'audio | il «toc» pieno e sordo del pestello, lo schizzo, il fuoco soffiato, il gorgoglio e il trabocco, la goccia, il riempire e il tappo | — (in parallelo) |
| 7 | Le fasi e i numeri nei dati | Game designer | `handwork` per le due ricette, i numeri di §6.3, `brewColors` delle pozioni, e la lista di collaudo del ritmo e della difficoltà | 1, 2 |

## 11. Domande aperte per la persona

- **D-1 Le boccette in più.** Proposta: col Fine una boccetta in più una volta su due (a sorte, decide l'ospite), col
  Capolavoro sempre. In alternativa, niente sorte: la boccetta in più solo col Capolavoro. Va bene la sorte?
- **D-2 Quale pozione beve il rombo delle scorciatoie.** Oggi un posto del rombo dice solo la pozione, non il grado. Proposta:
  beve **la più forte** che hai di quella pozione (in battaglia serve quella). In alternativa la più debole, per risparmiare
  le migliori. Quale?
- **D-3 Mescolare in cerchio.** Proposta: al calderone si mescola girando il mouse in cerchio o la levetta destra (o W D S A
  in giro): è l'unico comando nuovo rispetto al fabbro, ed è il gesto del mestolo. In alternativa si mescola a tempo con
  *Lavora*, come i battiti del mortaio, senza comandi nuovi. Cerchio?
- **D-4 Il risparmio con poche erbe.** Proposta: la stessa regola del fabbro (−15% da 75 punti, −30% da 95, per eccesso), che
  con 2 erbe ne fa bastare 1 già da 75 punti. In alternativa, per le pozioni il risparmio comincia solo da 95 punti. Come
  il fabbro?
