# Scheda — Nekomata

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> NK-1 … NK-8 di §10 sono decisioni). Sesta scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3), la prima scritta **dopo** le decisioni tecniche approvate
> (`docs/proposte/PERSONAGGI-ARCHITETTURA.md`, PA-R1 … PA-R10). Quindi:
>
> - le coordinate sono già nelle **convenzioni del `.bbmodel`** (PA-R9): il davanti è **−z**, il dietro **+z**,
>   il sinistro **−x**; ossa `_l` / `_r`; misure assolute da `gioco/asset/modelli/base.bbmodel` (testa da 28 a 36,
>   caviglia a 2, spalle a ±6,5 e 25,5);
> - orecchie e code **stanno nel modello del corpo** della razza, su ossa loro (PA-R3, PA-R8);
> - **niente scala** nelle animazioni (PA-R10).
>
> Taglia **media**, corporatura `media`: i vestiti comuni calzano già. Le decisioni sono numerate
> **NK-1 … NK-8** (§10).

## 0. Il passivo da rifare

Il catalogo dava ai Nekomata **«vedono al buio; niente danno da caduta»**. Nel gioco di oggi tutte e due le
metà sono vuote:

- **niente danno da caduta**: da un bordo si cade senza danno, per tutti (SNZ-110; TG-8);
- **vedono al buio**: il gioco è fatto per leggersi anche di notte e senza torce («un nemico fermo a 10 m si
  distingue dal fondo senza torce vicine, e lo stesso vale di notte», ARCHITETTURA §7.6). Vedere al buio non
  darebbe niente.

Proposta (NK-1), dal folklore: il nekomata **sente i morti**. Nel gioco c'è già la regola che fa da
appiglio: chi muore lascia un **corpo** con tutto ciò che aveva, i compagni possono recuperarlo, e ciò che
resta passa al **nemico che ha ucciso**, anche dopo il reset (D-10, D-22, D-39, RF-80 … RF-84). Il passivo:

> **«Fiutano ciò che è stato perso.»** In un dungeon un Nekomata vede da lontano dove sono i **corpi dei
> compagni caduti**; e, quando il corpo non c'è più, riconosce il **nemico che porta gli oggetti** persi da
> un membro del gruppo, segnato quando gli è vicino.

Non dà danno né difesa: aiuta a **recuperare**, cioè la parte cooperativa della morte. Le distanze sono del
game designer.

Ripiego, se lo si trova troppo forte o troppo costoso: **corrono più veloci fuori dal combattimento**.

L'idea «il Negromante sente dove è morto un compagno» (PERSONAGGI §4) passa ai Nekomata e si toglie dalla
classe: due cose uguali non servono (NK-8).

## 1. Chi sono

La **gente-gatto** dei vicoli e dei templi: gatti che hanno vissuto così a lungo che la coda si è
divisa in due. Camminano su due zampe da secoli, ma non hanno perso le abitudini.

- **Carattere**: indipendenti, curiosi, un po' altezzosi. Scelgono loro di chi essere amici, e quando lo
  scelgono restano. Escono la notte, dormono al sole.
- **Il passivo** viene dalla leggenda: il nekomata sa dove stanno i morti. Nel gioco questo vuol dire
  **riportare a casa ciò che il gruppo ha perso** (NK-1).
- **La campanella** al collo (*suzu*) è il loro segno: la portano da quando erano gatti di casa.
- **La danza**: nelle notti di festa ballano con un fazzoletto (*tenugui*) in testa, come vuole il folklore.

Stanno bene (senza alcun bonus) con Shinobi, Spadaccino (Danzalame), Arciere e Negromante, e coi job di
Cuoco (il pesce), Conciatore e Allevatore.

## 2. La sagoma in una riga

**Il corpo del base, due orecchie corte a triangolo larghe sulla testa e due code sottili e lunghe che
salgono dietro e si piegano a uncino in cima.** Di spalle si leggono le **due linee** delle code.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | due triangoli bassi e larghi sopra il cubo della testa |
| Sagoma di spalle, a un colore | **due code sottili** a «V», con le punte piegate in fuori |
| Sagoma di fianco | le code che salgono dietro e si piegano, a forma di punto di domanda |
| Accanto a un **Kitsunebito** | Kitsunebito: orecchie **alte** (5), una coda **grossa** (5 × 5) a fiamma, punta chiara. Nekomata: orecchie **basse** (3), **due code sottili** (2 × 2) a uncino, rigate |
| Accanto a un **Tanuki** | Tanuki: basso, una coda bassa e grossa. Nekomata: taglia media, due code alte e sottili |

## 3. Proporzioni

**Taglia media**: il corpo è `base.bbmodel` così com'è (36), corporatura **`media`**. Con le orecchie la cima
arriva a **39**.

### 3.1 Testa e viso

| Parte | Dove (nel modello del corpo) | Misura | Note |
|---|---|---|---|
| Testa | come il base | 8 × 8 × 8 | il cubo neutro |
| Occhi | sulla faccia (−z), righe 4-5 | **3 × 2** | iride verde **emissiva** con la **pupilla a fessura** al centro, 1 colonna `k`. È un voxel più largo dei 2 × 2 della guida (STILE-VOXEL §7), per avere la fessura al centro (NK-3) |
| Naso | righe 2-3 | 2 × 1 × 1 | piccolo, la punta in `k` |
| Bocca | righe 0-1 | 4 × 2 | a «ω», dipinta; una zanna 1 × 1 in `w` all'angolo sinistro |
| Baffi | sulle guance, nella texture | tre punti per lato | più scuri della pelle; niente baffi in rilievo, sarebbero più sottili di un voxel |

### 3.2 Le orecchie: ossa `ear_l`, `ear_r`

Le stesse ossa dei Kitsunebito (PA-R3), con il pivot **più in fuori e un po' indietro**: **(∓3, 36, +0,5)**
(l'orecchio sinistro a −x).

- **Forma**: 3 × 3 × 2 a scalini (righe da 3, 2, 1): **più basse e più larghe** di quelle delle volpi.
- **Riposo**: 15° in fuori.
- **Colori**: fuori il pelo (§5), dentro chiaro.

### 3.3 Le due code: ossa `tail_l`, `tail_r` (figlie di `pelvis`)

- **Pivot**: dietro al bacino, **(∓0,5, 18, +2)**, accanto a quello della coda dei Kitsunebito.
- **Forma** di ognuna, **sottile**, sezione 2 × 2:

  | Pezzo | Misura (l × a × p) | Note |
  |---|---|---|
  | base | 2 × 2 × 5 | esce all'indietro (+z) salendo di 45° |
  | fusto | 2 × 6 × 2 | sale dritta |
  | uncino | 2 × 2 × 3 | la punta che si piega **in fuori** |

- **Disposizione di riposo**: le due code si aprono di **±15°** (la sinistra verso −x), le punte arrivano a
  **28**, all'altezza delle spalle: dalla camera sopra la spalla non coprono la testa.
- **Le righe**: una fascia di 1 voxel ogni 2, nel tono più basso della tinta del pelo (§5): valgono per ogni
  colore di pelo senza dati in più.
- **Corporatura**: se il foglio dei vestiti trova le code dentro i capelli lunghi, i Nekomata avranno la loro
  corporatura `nekomata`, che rimanda a `media` per tutto il resto, come previsto per i Kitsunebito
  (PERSONAGGI-ARCHITETTURA §2.3).

## 4. Il corpo e il vestito di base

- **Pelle** fra le tinte `skin_*` di `gioco/dati/tinte.json`, come gli Umani.
- **Vestiti**: quelli comuni della corporatura `media`, tutti. Il vestito di base proposto, una voce di
  `vestiti.json` come per le altre razze: *yukata* corto, **fascia annodata davanti** (dietro escono le
  code), calzini *tabi*.
- **L'oggetto di sempre**: la **campanella** su un cordino al collo, 2 × 2 × 2 dorata. È una **parte del corpo
  della razza**, come la zucca dei Tanuki (PERSONAGGI-ARCHITETTURA §2.3). Suona solo **al campo base e in
  città**; nel dungeon è muta, perché nessuno pensi che faccia sentire il Nekomata ai nemici (NK-6).
- **Il fazzoletto della danza** compare solo nell'emote (§7).
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze.

## 5. Tavolozza

Il colore saturo di riconoscimento (STILE-VOXEL §6) è **il verde degli occhi**, emissivo: l'unica razza
giocabile con gli occhi verdi che brillano. Di notte e nei dungeon si vedono da lontano.

| Parte | Colore | Da dove |
|---|---|---|
| Pelo (orecchie, code) | **segue la tinta dei capelli** (K-2) | `hair_*` |
| Righe delle code | il tono più basso della stessa tinta | |
| Interno delle orecchie | i toni di `cloth_linen` | |
| Occhi | `G` #9ac563 · `H` #8eb95c, **emissivi**; fessura `k` #3d303c | tavolozza comune |
| Campanella | i toni di `cloth_ochre` (#d5b55c · #c19d45); cordino rosso scuro `cloth_red` (#651c2c) | |

Le quattro **varianti di pelo** con le tinte che ci sono già:

| Nekomata | Tinta del pelo |
|---|---|
| **Nero** *(predefinito)* | `hair_black`: il gatto nero, con le righe quasi invisibili |
| **Rosso** | `hair_chestnut`: il gatto rosso tigrato |
| **Grigio** | `hair_grey` |
| **Crema** | `hair_blond` |

Il gatto **tricolore** (bianco, arancio e nero, il più classico dei nekomata) non si fa con una tinta sola:
resta un desiderio per quando le tinte del pelo potranno avere macchie.

## 6. Espressioni

I Nekomata hanno **due code**: possono dire due cose insieme. Orecchie e code si leggono di spalle.

| Espressione | Occhi e bocca | Orecchie | Code |
|---|---|---|---|
| **Riposo** | occhi normali, bocca «ω» | 15° in fuori | dritte, le punte che si muovono piano |
| **Amichevole** | occhi socchiusi | dritte | **tutte e due alte**, gli uncini verso l'altro |
| **Curiosa** | occhi aperti | in avanti di 15° | **una alta e una bassa** |
| **Irritata** | occhi stretti | indietro di −30° | sbattono a destra e a sinistra, veloci |
| **Arrabbiata** | bocca aperta, la zanna in vista | **piatte all'indietro**, −70° (meno dei 90° di limite) | **ritte e rigide**, aperte a ±30° (niente scala, PA-R10) |
| **Spaventata** | occhi grandi | piatte di lato | **basse e fra le gambe** |
| **Ferita / triste** | occhi socchiusi | basse | pendono |

## 7. Pose

Le pose di prova del base valgono anche qui; in più, per il voxel artist:

1. **Riposo**: peso su una gamba, le code che si incrociano lente dietro.
2. **Corsa**: busto basso e in avanti, code dritte dietro.
3. **Seduta al campo base**: **seduto sui talloni**, le mani fra le ginocchia, le code avvolte di lato.
4. **Emote della stiracchiata**: mani avanti a terra, schiena giù, poi su: la stiracchiata del gatto
   (entra nei limiti delle giunture, PERSONAGGI-ARCHITETTURA §4.3).
5. **Emote della danza**: il fazzoletto in testa annodato sotto il mento, passi laterali, le code a tempo.
6. **Il saluto**: la mano alzata col polso piegato che «chiama», come il gatto portafortuna.
7. **Morte**: si raggomitola su un fianco, le code avvolte attorno al corpo.

Emote, seduta e saluto aspettano il sistema delle emote, come per le altre razze (PERSONAGGI-ARCHITETTURA §9,
punto 9).

## 8. Capsula, camera, oggetti

- **Capsula uguale per tutte le razze** (J-6). Le code escono un po' dietro, come quella delle volpi.
- **Camera unica** (PA-R4): le code arrivano alle spalle e non coprono la vista.
- **Oggetti in mano alla stessa misura** (TN-7). La schiena è libera: le code partono dal bacino e salgono
  **dietro** la faretra e il tamburo, quindi gli oggetti da schiena restano sulla schiena. Da guardare nel
  foglio dei vestiti; se si toccano, i Nekomata li portano al fianco come Kappa e Tengu (PA-R5).

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| `nekomata.bbmodel`: il corpo del base con orecchie, due code e campanella | voxel artist | nuovo; ossa `ear_*` già decise, `tail_l` / `tail_r` nuove |
| animazione di riposo e delle espressioni delle code e delle orecchie | voxel artist | nuova, nel modello (PA-R3) |
| texture del viso (occhi 3 × 2, bocca «ω», baffi) | voxel artist | nuova |
| il vestito di base (*yukata*, fascia davanti, *tabi*) | lo script dei vestiti | nuova voce di `vestiti.json`, corporatura `media` |
| razza `nekomata` in `gioco/dati/razze.json` (`visual`, `build: media`) | developer / game designer | nuova voce |
| il passivo «fiutano ciò che è stato perso» | game designer e developer | effetto nuovo, sui corpi e sui nemici che portano oggetti (D-39) |
| la campanella muta nel dungeon | developer | piccolo, quando ci saranno i suoni |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

È la razza più economica dopo gli Umani: corporatura `media`, nessun vestito nuovo oltre al suo di base.

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| NK-1 | Il passivo diventa **«fiutano ciò che è stato perso»**: vedono i corpi dei compagni caduti e riconoscono il nemico che porta gli oggetti persi dal gruppo. Ripiego: corrono più veloci fuori dal combattimento |
| NK-2 | **Taglia media**, corporatura `media`: i vestiti comuni calzano |
| NK-3 | Occhi **3 × 2** verdi emissivi con la **fessura** al centro: un'eccezione ai 2 × 2 della guida |
| NK-4 | Orecchie **basse e larghe** (3 × 3) e **due code sottili** (2 × 2) a uncino, rigate nel tono scuro della tinta |
| NK-5 | Il pelo segue la tinta dei capelli: **nero** (predefinito), rosso, grigio, crema; il tricolore resta un desiderio |
| NK-6 | La **campanella** al collo è parte del corpo: suona al campo base e in città, è muta nel dungeon |
| NK-7 | Le due code dicono **due cose insieme** (curiosa: una alta e una bassa) |
| NK-8 | L'idea «il Negromante sente dove è morto un compagno» passa ai Nekomata e si toglie dalla classe |
