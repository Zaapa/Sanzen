# Il minigioco del fabbro — proposta di design (SNZ-270)

> **Stato: proposta**, da approvare dalla persona. Niente di questo documento è ancora codice o dati:
> i campi e i numeri qui sotto sono quelli che proponiamo, e diventano veri solo con le card di §9.
> La pagina per la persona, con gli schemi di ogni fase e la tabella dei numeri, è
> `mockups/proposte/snz-270.html`.

## 1. Da dove partiamo

- La persona, 17/12/2026: «vorrei fare le martellate sull'incudine, sciogliere i minerali, bagnare la spada,
  affilatura a quick time event, cose così». Minigiochi «alla Schedule One», **in prima persona** (la Fucina lo è già:
  SNZ-161, SNZ-165, SNZ-219), con un premio se i comandi sono eseguiti bene.
- Le sue risposte: il minigioco è **facoltativo** (un NPC assunto, dopo la MVP, non ne avrà bisogno: D-36); il pulsante
  **«Forgia» col clic resta**; fatto bene dà **qualità dell'oggetto, meno materiali ed esperienza del job**; **le fasi
  dipendono dall'oggetto** (ogni ricetta dice le sue); **in gruppo gli altri possono solo guardare**.
- Oggi (SNZ-27, SNZ-216, SNZ-253, SNZ-254): la schermata della lavorazione si apre all'incudine, le ricette stanno in schede
  (`weapons`, `armor`), l'ospite toglie i materiali dallo zaino e dalla grande cassa del luogo e mette il prodotto nel
  deposito della Fucina. Solo chi ha il job `blacksmith` lavora (RF-52, D-27).
- La Fucina (`gioco/livelli/edifici/fucina.livello`) ha già i pezzi che servono: `forgia`, `mantice`, `crogiolo`,
  `incudine`, `secchio`, `botte_lance`, `mola`.
- Gli oggetti oggi non hanno una qualità: un'arma è un `itemId` con i numeri di `oggetti.json`; il job non ha esperienza.

## 2. Il giro in breve

Nella schermata della lavorazione, sotto la ricetta scelta, accanto a **«Forgia»** (com'è oggi) c'è **«Lavora a mano»**.

| Comando | Tastiera e mouse | Controller |
|---|---|---|
| Forgia (subito, qualità Comune) | clic su «Forgia» | A (pulsante in basso) |
| Lavora a mano (il minigioco) | clic su «Lavora a mano» | Y (pulsante in alto) |

«Lavora a mano» chiude la schermata e il personaggio, in prima persona, passa da una postazione all'altra della Fucina:
la camera scivola da sola alla postazione dopo (1 s), senza camminare. Ogni fase dura pochi secondi, e tutto il lavoro di
una ricetta di oggi sta **fra 30 e 50 secondi**. Alla fine compare l'esito: il grado, la statistica, i materiali risparmiati
e l'esperienza del job; il prodotto va nel deposito della Fucina come oggi.

Tutte le fasi usano **due comandi soli**, uguali col mouse e col controller, perché nessuno dei due sia favorito:

- **Lavora** (`craft_act`): clic sinistro / grilletto destro (gli stessi dell'attacco, che in fucina non serve);
- **I quattro segni** della sequenza (`craft_up/right/down/left`): W D S A o le frecce / i quattro pulsanti frontali
  (Y in alto, B a destra, A in basso, X a sinistra), mostrati col simbolo del dispositivo usato per ultimo (`ControlScheme.Glyph`, SNZ-217).

Il mouse e la levetta destra non servono a mirare: la camera inquadra da sola il punto giusto. **Smetti** (Esc / Start)
chiede conferma (§6).

## 3. Le fasi

Ogni fase dà un **punteggio da 0 a 100**. I tipi di fase sono pochi e generici (sono codice); una ricetta ne mette in fila
quanti ne vuole, coi suoi parametri (§5).

### 3.1 Fusione del minerale (`smelt`) — alla forgia, 12 s

1. **Il mantice** (8 s): il crogiolo è sulla brace e un termometro verticale sale a ogni pressione di *Lavora* (+12%) e scende
   da solo (−18% al secondo). Bisogna tenerlo nella **fascia giusta** (55-75%), premendo a ritmo, circa due volte al secondo.
   Si vedono il mantice che soffia (le mani in prima persona) e la brace che schiarisce.
2. **La colata** (3 s): si tiene premuto *Lavora* e il crogiolo si inclina; lo stampo si riempie (40% al secondo). Si lascia
   **quando il metallo arriva alla tacca** (fra 85 e 100%; 92-100% è perfetto).

**Come si sbaglia**: sotto la fascia il minerale non fonde («freddo»), sopra brucia («troppo caldo», il termometro diventa
rosso); lasciare presto lascia lo stampo mezzo vuoto, oltre il 100% trabocca.
**Punteggio**: 70% il tempo nella fascia sugli 8 s, 30% la colata (perfetta 100, buona 60, fuori 0).
**Conta anche per i materiali** (§4.2): è la resa della fusione.

### 3.2 Martellatura sull'incudine (`hammer`) — all'incudine, 1,5 s a colpo

Il pezzo incandescente è sull'incudine. Sul pezzo si accende **un segno alla volta**, e attorno al segno **un anello si
stringe** in 1 s: si colpisce con *Lavora* quando l'anello tocca il segno. Poi una pausa di 0,5 s e il segno dopo.

- **Perfetto**: entro ±0,08 s (100), scintille grandi e il suono pieno;
- **Buono**: entro ±0,18 s (60);
- **Fuori**: prima, dopo, o l'anello che passa senza colpo (0), un suono sordo.

Il numero dei colpi lo dice la ricetta (6-12 oggi). **Punteggio**: la media dei colpi. Il pezzo cambia forma a ogni colpo
buono (dal lingotto alla lama: tre o quattro stadi del modello).

### 3.3 Tempra in acqua (`quench`) — al secchio o alla botte, 6 s

Il pezzo, preso con la pinza, cambia colore mentre si raffredda: rosso, arancio, **giallo paglia**, grigio, in 4 s.
1. **Immergi** con *Lavora* quando il colore è nella **finestra paglia** (0,4 s perfetta, più 0,5 s buona da ogni lato).
2. **Tieni giù** *Lavora* finché il vapore si ferma (1,5 s), poi lascia.

**Come si sbaglia**: troppo presto il pezzo si crepa (0), troppo tardi resta tenero (0), alzarlo prima della fine del vapore
dimezza la parte del tenere. **Punteggio**: 70% il momento, 30% il tenere.

### 3.4 Sequenza a tempo (`sequence`) — alla mola o al banco, 1,3 s a segno

È l'evento a tempo. Compare **un segno alla volta** (uno dei quattro), con una barra che si vuota in 1 s; si preme quel
segno. Una pausa di 0,3 s e il segno dopo; i segni sono a caso, con un seme dato dall'ospite.

- **Perfetto**: entro la prima metà della barra (100); **Buono**: nella seconda (60); **Fuori**: segno sbagliato o barra
  vuota (0).

Lo stesso tipo fa tre cose diverse, che la ricetta sceglie con `tool`:

| `tool` | Dove | Che cosa si vede | Per |
|---|---|---|---|
| `grindstone` — **Affilatura** | alla mola | la lama scorre sulla pietra, scintille a ogni segno | armi con la lama |
| `rivets` — **Rivettatura** | all'incudine | il martelletto chiude un ribattino a ogni segno | armature |
| `string` — **Incordatura** | al banco | la corda si tende sull'arco, un tratto a ogni segno | archi |

**Punteggio**: la media dei segni.

### 3.5 Il passaggio e l'esito

Fra due fasi la camera scivola alla postazione dopo (1 s) e la scritta della fase compare in alto («Martellatura», 3 di 4).
Dalla SNZ-338: all'inizio di ogni fase, e fra il mantice e la colata, un **avviso** sotto la scritta dice che cosa viene e come
si fa (`noticeSeconds`, 1,5 s); intanto i comandi non contano, e il momento dopo comincia solo con una pressione nuova: un clic
per il mantice non diventa una colata. Prima della colata il corpo alza il crogiolo e la vista ci va sopra. Mentre si lavora non
si vede nessun invito («Lavora: Fucina»).
Alla fine (2 s) un riquadro dice: il **grado**, la statistica che ne viene (es. «Danno 11»), i **materiali risparmiati** e
l'**esperienza del job**. Il prodotto va nel deposito della Fucina, come col clic.

## 4. Dal punteggio al premio

Il punteggio del lavoro **S** è la media pesata delle fasi: `hammer` pesa 2, le altre 1 (il peso sta nel tipo, nei
parametri).

### 4.1 La qualità dell'oggetto

| Grado | S | Armi: `damage` | Armature: `damageReduction` | Cornice dell'icona |
|---|---|---|---|---|
| **Comune** | sotto 50, o «Forgia» col clic | +0 | +0 | quella di oggi |
| **Buono** | 50-74 | +1 | +1 | verde |
| **Fine** | 75-91 | +2 | +2 | blu |
| **Capolavoro** | 92-100 | +4 | +3 | oro |

Con le ricette di oggi:

| Oggetto | Comune | Buono | Fine | Capolavoro |
|---|---|---|---|---|
| Spada forgiata (`forged_sword`, danno) | 9 | 10 | 11 | 13 |
| Arco rinforzato (`reinforced_bow`, danno) | 8 | 9 | 10 | 12 |
| Corazza di ferro (`iron_breastplate`, riduzione) | 4 | 5 | 6 | 7 |
| Elmo di ferro (`iron_helmet`, riduzione) | 3 | 4 | 5 | 6 |

- Il **Comune è il pavimento**: un lavoro a mano andato male non dà mai meno del clic (il minigioco è facoltativo e non
  punisce chi lo prova; costa solo il tempo). Vedi la domanda D-2.
- La qualità è **dell'oggetto**, non della ricetta: una spada Fine e una Comune sono due oggetti diversi nello zaino, nel
  deposito, nel salvataggio e sulla rete. Il nome a schermo prende il grado («Spada forgiata · Fine»); il Comune non lo dice.
- I bonus sono **numeri fissi per grado**, non percentuali: con riduzioni piccole come 3 e 4 una percentuale arrotonderebbe
  due gradi allo stesso numero. Stanno in `parametri.json` per tipo di oggetto, quindi valgono per ogni arma e armatura
  futura; una ricetta che ne vuole altri li scrive nella sua definizione (E-3).
- Il prezzo di vendita (quando ci sarà per i prodotti) sale col grado: ×1, ×1,25, ×1,5, ×2. Da confermare con la card del
  mercante che compra i prodotti.

### 4.2 Meno materiali: la resa della fusione

Il risparmio viene **solo dalla fusione** (§3.1), che è il momento in cui il minerale si consuma: una buona fusione tira fuori
più metallo dallo stesso minerale.

| Punteggio della fusione | Risparmio su ogni ingrediente |
|---|---|
| sotto 75 | nessuno |
| 75-94 | 15%, arrotondato per eccesso |
| 95-100 | 30%, arrotondato per eccesso |

Mai sotto 1 dell'ingrediente. Con le ricette di oggi (tutte di `iron_ore`):

| Ricetta | Minerale | Fusione buona (75-94) | Fusione perfetta (95+) |
|---|---|---|---|
| Spada forgiata | 4 | 3 | 2 |
| Arco rinforzato | 3 | 2 | 2 |
| Corazza di ferro | 6 | 5 | 4 |
| Elmo di ferro | 3 | 2 | 2 |

Per cominciare servono **tutti** i materiali della ricetta (la schermata non cambia); il risparmio è ciò che l'ospite
**non toglie** al momento della colata (§6).

### 4.3 L'esperienza del job

Oggi il job non ha esperienza. Proponiamo un contatore per personaggio, `jobExperience`, che sale a ogni lavoro riuscito:

| Come | Esperienza |
|---|---|
| «Forgia» col clic | 10 |
| A mano, Comune | 10 |
| A mano, Buono | 15 |
| A mano, Fine | 20 |
| A mano, Capolavoro | 30 |

Che cosa dà il livello del job (ricette nuove, finestre un po' più larghe, un grado in più per l'NPC assunto) è una scelta
della persona: la domanda D-3. Finché non c'è, l'esperienza si conta e si vede nella scheda del personaggio, e basta.

## 5. Le fasi di ogni ricetta

### 5.1 Le ricette di oggi

| Ricetta | Fasi | Colpi / segni | Durata (con passaggi ed esito) |
|---|---|---|---|
| Spada forgiata | Fusione → Martellatura → Tempra → Affilatura | 8 colpi, 6 segni | ~43 s |
| Arco rinforzato | Fusione → Martellatura (i rinforzi) → Incordatura | 6 colpi, 5 segni | ~32 s |
| Corazza di ferro | Fusione → Martellatura → Tempra → Rivettatura | 12 colpi, 6 segni | ~49 s |
| Elmo di ferro | Fusione → Martellatura → Tempra → Rivettatura | 8 colpi, 4 segni | ~41 s |

Il conto della spada: fusione 12 + martellatura 8 × 1,5 = 12 + tempra 6 + affilatura 6 × 1,3 ≈ 8 + tre passaggi da 1 s
+ esito 2 = 43 s.

### 5.2 Come una ricetta dichiara le sue fasi

Un campo nuovo, **facoltativo**, nella ricetta di `ricette.json`: `handwork`. Senza, la ricetta ha solo «Forgia» (così le
pozioni del Laboratorio finché non avranno il loro minigioco).

```json
{ "id": "forged_sword", "structureId": "forge", "job": "blacksmith", "category": "weapons",
  "ingredients": [ { "itemId": "iron_ore", "quantity": 4 } ],
  "product": { "itemId": "forged_sword", "quantity": 1 },
  "handwork": { "phases": [
    { "type": "smelt" },
    { "type": "hammer", "strikes": 8, "stages": 4 },
    { "type": "quench" },
    { "type": "sequence", "tool": "grindstone", "prompts": 6 }
  ] } }
```

- `type`: uno dei tipi di §3 (`smelt`, `hammer`, `quench`, `sequence`); un tipo nuovo è codice, una nuova ricetta no.
- `hammer.strikes` da 3 a 16; `hammer.stages` (quante forme prende il pezzo) da 1 a `strikes`;
  `sequence.prompts` da 3 a 10, `sequence.tool` uno di `grindstone`, `rivets`, `string`.
- Da 1 a 6 fasi; la **prima fase è quella in cui i materiali si consumano** (per le ricette del fabbro la fusione). Il
  risparmio di §4.2 c'è solo se la ricetta ha una fase `smelt`.
- La validazione all'avvio lo controlla, col file, la ricetta, il campo e il motivo (RNF-06); il codice non guarda mai
  l'`id` della ricetta (E-1).

### 5.3 I numeri in `parametri.json` (proposti)

Una sezione nuova `crafting`:

```json
"crafting": {
  "handwork": {
    "stepSeconds": 1.0, "noticeSeconds": 1.5, "resultSeconds": 2.0,
    "smelt": { "bellowsSeconds": 8.0, "heatPerPress": 0.12, "heatLossPerSecond": 0.18,
               "band": [0.55, 0.75], "pourPerSecond": 0.40, "pourGood": [0.85, 1.0], "pourPerfect": [0.92, 1.0],
               "bandShare": 0.7, "weight": 1 },
    "hammer": { "ringSeconds": 1.0, "pauseSeconds": 0.5, "perfect": 0.08, "good": 0.18, "weight": 2 },
    "quench": { "coolSeconds": 4.0, "perfectSeconds": 0.4, "goodSeconds": 0.5, "holdSeconds": 1.5,
                "timingShare": 0.7, "weight": 1 },
    "sequence": { "promptSeconds": 1.0, "pauseSeconds": 0.3, "perfectShare": 0.5, "weight": 1 },
    "goodScore": 60
  },
  "grades": [
    { "id": "common",      "minScore": 0,  "damage": 0, "damageReduction": 0, "experience": 10 },
    { "id": "good",        "minScore": 50, "damage": 1, "damageReduction": 1, "experience": 15 },
    { "id": "fine",        "minScore": 75, "damage": 2, "damageReduction": 2, "experience": 20 },
    { "id": "masterpiece", "minScore": 92, "damage": 4, "damageReduction": 3, "experience": 30 }
  ],
  "smeltSavings": [ { "minScore": 75, "share": 0.15 }, { "minScore": 95, "share": 0.30 } ],
  "quickCraftExperience": 10
}
```

I testi nuovi (nomi dei gradi `crafting.grade.<id>.name`, delle fasi, dei messaggi di §3) vanno in `testi.csv`.

## 6. Il gruppo: chi decide, chi guarda, chi smette

**Decide l'ospite**, come per la lavorazione di oggi (SNZ-27): da soli decide questo PC, con le stesse regole.

1. **Si comincia** (`HandworkStart`): l'ospite controlla job, portata (SNZ-230), materiali (tutti), che la ricetta abbia
   `handwork`, e che la **Fucina sia libera**: ci lavora una persona alla volta. Se sì risponde col seme della sequenza e
   la Fucina diventa «occupata» da quel membro. Niente si toglie ancora.
2. **La colata** (`HandworkPour`, alla fine della prima fase): il client manda il punteggio della fusione; l'ospite toglie i
   materiali meno il risparmio, nello stesso passo e con lo stesso salvataggio di oggi (`MatchItems.DecideCraft`). Se i
   materiali nel frattempo non ci sono più (qualcuno ha preso dalla grande cassa) il lavoro si ferma con
   `crafting_missing_materials` e niente cambia.
3. **La fine** (`HandworkFinish`): il client manda i punteggi delle fasi; l'ospite li tiene fra 0 e 100, controlla col suo
   orologio che ogni fase sia durata almeno il suo minimo (niente fasi saltate), calcola S, il grado e l'esperienza, mette il
   prodotto **con la sua qualità** nel deposito e libera la Fucina. Il deposito pieno ferma il lavoro **prima** della colata
   (al passo 1), non alla fine.

I tempi si misurano sul PC di chi gioca, perché un colpo a ±0,08 s non regge il ritardo della rete; l'ospite controlla solo
che i numeri siano possibili. È un gioco fra amici: basta che un client non possa dare un Capolavoro senza giocare.

**Gli altri vedono** il corpo di chi lavora alla postazione giusta, con le animazioni (soffiare col mantice, versare,
martellare, immergere col vapore, affilare con le scintille) e i suoni; ogni colpo e ogni segno arrivano come un evento,
con «perfetto», «buono» o «fuori», per le scintille e il suono giusti. Sopra la Fucina un'etichetta: «Al lavoro: Spada
forgiata». **Non** vedono il termometro, l'anello né i segni, e non possono usare la Fucina né il suo deposito finché il
lavoro non finisce (l'invito dice «Fucina occupata»). Possono guardare, parlare, andarsene.

**Smettere a metà**:

| Quando | Come | Che cosa succede |
|---|---|---|
| prima della colata | *Smetti* confermato, caduta di rete, l'ospite chiude, troppo lontano | niente è stato tolto: i materiali restano dove sono, niente esperienza |
| dopo la colata | *Smetti* confermato | il pezzo si finisce come **Comune**, coi materiali già tolti e l'esperienza del clic (10) |
| dopo la colata | caduta di rete, l'ospite chiude la partita, il PC si spegne | come sopra: l'ospite chiude il lavoro come Comune appena se ne accorge (o al prossimo avvio, dal salvataggio) |

Così **nessun materiale si perde** e smettere non conviene mai (non si può ricominciare per un grado migliore senza pagare
di nuovo i materiali). Per il salvataggio basta che la partita ricordi, per la Fucina, il lavoro aperto dopo la colata
(ricetta e membro): al riavvio diventa un Comune nel deposito.

## 7. Prima persona, camera e comandi

- Si entra nel lavoro dalla schermata della lavorazione, quindi si è già all'incudine e in prima persona (SNZ-219). Durante
  il lavoro il movimento, il salto, le abilità e il rombo delle scorciatoie sono spenti; la camera la guida il minigioco,
  postazione per postazione, e il mouse non la gira.
- In prima persona si vedono le **mani** (la pinza nella sinistra, il martello nella destra), come la mappa di SNZ-243.
- Gli indicatori (termometro, anello, barra dei segni) stanno al centro dello schermo, grandi, coi colori del grado; la
  riuscita di ogni colpo si sente anche col suono, per chi non guarda la barra.
- La vibrazione del controller sui colpi perfetti è una proposta per la card dell'interfaccia.

## 8. Che cosa non cambia

- «Forgia» col clic fa esattamente ciò che fa oggi, e dà un Comune.
- Le ricette senza `handwork` non hanno «Lavora a mano».
- Il Laboratorio non cambia: un minigioco dell'alchimista sarà un'altra proposta, coi suoi tipi di fase.
- Chi non ha il job vede «Serve il job …» come oggi (RF-52).

## 9. Le card di sviluppo proposte (da creare solo dopo l'approvazione)

| # | Card | Ruolo | Che cosa | Dipende da |
|---|---|---|---|---|
| 1 | La qualità degli oggetti | Developer Godot | il grado su ogni oggetto (pila, zaino, deposito, grande cassa, equipaggiamento), le statistiche che ne vengono, il nome a schermo e la cornice dell'icona, il salvataggio (versione nuova) e la rete | — |
| 2 | L'esperienza del job | Developer Godot | `jobExperience` sul personaggio, il salvataggio, la scheda del personaggio; «Forgia» dà 10 | — |
| 3 | Le regole del lavoro a mano | Developer Godot | `Rules/Crafting`: i quattro tipi di fase coi punteggi, S, il grado, il risparmio, l'esperienza; `handwork` in `ricette.json` e `crafting` in `parametri.json` con la validazione; prove di `Sanzen.Core` sui casi di §3-§6 | 1, 2 |
| 4 | La rete e l'ospite | Developer Godot | `HandworkStart`, `HandworkPour`, `HandworkFinish`, `HandworkAbort`, la Fucina occupata, il lavoro aperto nel salvataggio, gli eventi dei colpi per gli altri (`protocolVersion` nuovo) | 3 |
| 5 | L'interfaccia del lavoro a mano | Developer Godot (UI) | il pulsante «Lavora a mano», la camera che va di postazione in postazione, gli indicatori delle quattro fasi coi simboli del dispositivo, l'esito, *Smetti*; testi | 3, 4 |
| 6 | Modelli e animazioni della fucina | Modellatore / animatore | martello e pinza in mano; il pezzo incandescente nei suoi stadi per spada, arco, corazza, elmo; le pose (mantice, colata, martellata, immersione, mola, rivetti, incordatura) in prima e in terza persona; scintille e vapore | — (in parallelo) |
| 7 | I suoni della fucina | chi fa l'audio | mantice, colata, martellata piena e sorda, sfrigolio, mola, rivetto | — (in parallelo) |
| 8 | Le fasi e i numeri nei dati | Game designer | `handwork` per le quattro ricette, i numeri di §5.3, e la lista di collaudo del ritmo e della difficoltà | 3 |

## 10. Domande aperte per la persona

- **D-1 Smettere a metà.** Proposta: prima della colata non si perde niente; dopo, il pezzo esce Comune. In alternativa,
  dopo la colata il pezzo è perso e torna metà del minerale («rottame»). Va bene la proposta?
- **D-2 Il pavimento.** Proposta: un lavoro andato male dà comunque un Comune, come il clic. In alternativa, sotto 25
  punti esce un grado «Grezzo», peggiore del Comune (−1), per dare un rischio al minigioco. Comune come pavimento?
- **D-3 A che cosa serve l'esperienza del job.** Proposta: per ora si conta e basta; in una card dopo, i livelli del job
  sbloccano ricette nuove. In alternativa allargano un po' le finestre dei colpi. Quale?
- **D-4 Le fasi delle armature e dell'arco.** Proposta: l'affilatura solo per le armi con la lama; le armature hanno la
  rivettatura e l'arco l'incordatura (stessa meccanica a segni, altra scena). Va bene, o vuoi l'affilatura anche altrove?
