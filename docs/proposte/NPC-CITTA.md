# Proposta — I sette NPC della città verticale

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare.** Una scheda per ogni NPC dei sette
> luoghi della città che la persona e Sciarmated hanno nominato nella registrazione del 17/12/2026 (DIR-02):
> **gilda, fabbro, alchimista, biblioteca, pescatore, chef, mercante del giorno**. Scritta con la nuova direzione
> (`docs/NUOVA_DIREZIONE.md`, SNZ-307, D-86 … D-93) e con la città verticale di SNZ-310, che disegna i luoghi: qui si
> dice **dove sta** ognuno, non dove sta il suo edificio. La guida di stile dei personaggi è `docs/STILE-VOXEL.md`;
> questa proposta non la cambia. Coordinate nelle convenzioni del `.bbmodel` (davanti **−z**, dietro **+z**, sinistro
> **−x**), misure in voxel a 1/16 m. Le decisioni sono numerate **NC-1 … NC-8** (§6).

## 0. Le schede

| Luogo | NPC | Chi è, in una riga | Scheda |
|---|---|---|---|
| Gilda | **Banri**, Kijin | il capo della gilda: un gigante gentile col registro sotto il braccio e un corno scheggiato | `NPC-GILDA.md` |
| Fucina | **Mastro Hagane**, Umano | il fabbro di oggi, con la barba rossa a trecce: stesso modello, ora parla e lavora | `NPC-FABBRO.md` |
| Bottega delle erbe | **Nonna Yomogi**, Umana | l'erborista di oggi, che è anche l'alchimista della città: stesso modello, ora parla e lavora | `NPC-ALCHIMISTA.md` |
| Biblioteca | **Kuroba**, Tengu | la bibliotecaria dalle piume nere, con gli occhiali sul becco e il bastone a uncino | `NPC-BIBLIOTECA.md` |
| Pontile | **Kawata**, Kappa | il pescatore basso e placido, col guscio, l'acqua sul capo e la canna più lunga di lui | `NPC-PESCATORE.md` |
| Locanda | **Marugoro**, Tanuki | il cuoco e oste della locanda, tondo, con la fascia rossa in fronte e il mestolo | `NPC-CHEF.md` |
| Belvedere | **Il viandante**, Umano | il mercante del giorno con la bottega sulla schiena: ogni giorno un viandante diverso | `NPC-MERCANTE-DEL-GIORNO.md` |

## 1. Che cosa hanno in comune

- **Scala**: 1 voxel = 1/16 m; il corpo medio è alto **36** (1,69 m in scena, alla scala 0,75). Le taglie
  sono quelle del catalogo delle razze (`docs/proposte/PERSONAGGI.md` §3, sul ramo dei personaggi): **bassa 31**,
  **media 36**, **alta 39**. La testa resta il cubo di **8**, in ogni taglia.
- **Lo scheletro**: le 15 ossa del corpo base, coi nomi e i padri di sempre (`pelvis`, `torso`, `head`, braccia,
  gambe), coi pivot spostati per la taglia. Ognuno ha in più l'osso dell'attrezzo in mano, figlio della mano
  destra, come la mazza e il bastone dei mercanti di oggi; le parti che si muovono da sole (ali, coda, ante,
  becco) hanno un osso loro, detto nella scheda.
- **Il viso** si muove come quello dei mercanti di oggi (SNZ-150): occhi e bocca in un modulo della faccia, le
  espressioni sono quelle del gioco (`neutral`, `happy`, `sad`, `angry`, `surprised`, `suspicious`, `tired`,
  `asleep`, `determined`, …). Ogni scheda dice quali usa e come si leggono.
- **Un solo colore saturo di riconoscimento** a testa (STILE-VOXEL §6), tutto il resto spento. Sono sette
  colori diversi, così da lontano si distinguono anche fermi:

  | NPC | Colore di riconoscimento | Valori |
  |---|---|---|
  | Banri | la pelle rosso mattone | #ac6a4d · #9a573f |
  | Hagane | la barba rossa | #ad4f38 · #944031 |
  | Yomogi | lo scialle verde erba | #74b95f · #4f9a4e |
  | Kuroba | i pompon d'oro sul petto | #d5b55c · #c19d45 |
  | Kawata | l'acqua azzurra sul capo, che brilla piano | #8fd9cf · #3f9aa6 |
  | Marugoro | la fascia rossa in fronte | #a33b48 · #832839 |
  | Il viandante | la tettoia della sua bottega, che cambia col giorno | quattro colori, nella scheda |

- **Sagome diverse a colpo d'occhio**: in fila, di fronte e a un colore solo, ognuno ha una forma che gli altri
  non hanno. Il più alto è Banri (42 con le corna), il più basso Kawata (33 col piatto); il viandante ha la torre
  dello zaino (44), Kuroba la linea verticale del bastone, Marugoro la pancia e la coda.

  | NPC | Taglia | Alto (voxel) | In scena | Che cosa si legge da lontano |
  |---|---|---|---|---|
  | Banri | alta | 39, **42** con le corna | 1,97 m | spalle a trapezio, due corna di cui una mozza, il registro |
  | Hagane | media | 36 | 1,69 m | largo, calvo, la barba a trecce, la mazza in spalla |
  | Yomogi | bassa e curva | 29, **35** col cappello | 1,66 m | il cappello a falda larga e la gerla |
  | Kuroba | media, sulle geta | **38** | 1,78 m | ali chiuse a «V», becco, il bastone a uncino più alto di lei |
  | Kawata | bassa | 31, **33** col piatto | 1,55 m | il guscio dietro, la frangia, la canna in diagonale |
  | Marugoro | bassa | 32, **34** con le orecchie | 1,59 m | testa grande, pancia, la coda ad anelli |
  | Il viandante | media | 36, **44** con lo zaino | 2,06 m | la torre di legno sulla schiena col tetto colorato |

- **Le pose che servono a tutti**: **fermo**, **parla** (quando un giocatore gli parla), **lavora** (il suo
  mestiere, quando nessuno gli parla) e **cammina**, per andare dal posto del giorno a quello della notte. Le
  schede dicono le parti che si muovono, intorno a quali punti e fino a dove.
- **Il giorno e la notte**: il giorno va dall'alba al tramonto del calendario; la notte è il resto. Ognuno ha un
  posto per il giorno e uno per la notte, e lì fa una posa: la **routine semplice** della card. I luoghi sono
  quelli della città verticale di SNZ-310: se un luogo non c'è, vale il più vicino che c'è.

## 2. Chi c'è già e che cosa ne faccio

| NPC di oggi | Che cosa propongo | Perché |
|---|---|---|
| **Il fabbro** (`blacksmith`, SNZ-5 e SNZ-150) | **lo tengo com'è**: modello, texture e faccia. Riceve un nome, **parla** e **lavora** | è approvato, ha già la faccia che si muove ed è uno dei due mercanti della MVP (ND-14, PA-42); rifarlo costerebbe un modello senza cambiare niente per chi gioca |
| **L'erborista** (`herbalist`, SNZ-5 e SNZ-150) | **lo tengo com'è** e **diventa anche l'alchimista** della città: vende le erbe e le pozioni, come oggi. Riceve un nome, **parla** e **lavora** | DIR-02 chiama «alchimista» il luogo dove si comprano le pozioni, che oggi vende lei; la scheda del job Alchimista la fa già maestra del job; e la nuova direzione tiene «fabbro ed erborista» come i due mercanti della MVP. Un secondo NPC per le pozioni dividerebbe la stessa merce in due |

Nuovi sono i **cinque** altri: Banri, Kuroba, Kawata, Marugoro e il viandante (una sagoma base con quattro
varianti).

## 3. Le razze degli NPC

Quattro dei nuovi sono di razze del catalogo approvato il 13/12/2026 (Kijin, Tengu, Kappa, Tanuki): la città degli
avventurieri è di tutti, e quattro sagome diverse si riconoscono da lontano meglio di quattro umani vestiti
diversi. **Non sono razze giocabili** e non portano passivi: sono abitanti della città. Le misure seguono le schede
di quelle razze; dove una scheda di razza chiede un colore che la tavolozza del gioco non ha ancora, uso un colore
che c'è, e lo dico (NC-4).

La nuova direzione tiene aperta la domanda sulle razze (PA-30): se la persona preferisce che gli NPC aspettino
quella risposta, i quattro diventano Umani con lo stesso mestiere, lo stesso carattere e la stessa merce, e cambiano
le sagome (NC-3).

## 4. Che cosa offrono, con la nuova direzione

Proposta per il Game designer: i dati sono suoi, e ciò che dipende da una domanda aperta lo dico.

| NPC | Nella MVP (PA-42) | Dopo la MVP |
|---|---|---|
| Banri | alla gilda si **spendono i punti di classe** nell'albero (ND-09) e si apre il **deposito personale** (PA-35): lui è chi li apre | le **quest** con le ricompense |
| Hagane | compra minerali, armi, armature e pelli del dungeon; vende l'equipaggiamento base (ND-14) | maestro del job Fabbro |
| Yomogi | compra erbe e pozioni del dungeon; vende le pozioni base (ND-14) | maestra del job Alchimista |
| Kuroba | — (la biblioteca viene dopo) | **bastoni e tomi** per la classe del mago (PA-31) |
| Kawata | — | l'**attrezzatura da pesca** (SNZ-139) e il job del pescatore col laghetto dell'hub (PA-32) |
| Marugoro | è **l'oste della locanda** (PA-36): i quattro letti dove si comincia, si rinasce e si dorme | i **pasti** che danno bonus, con la carne e il pesce del dungeon (DIR-04), e il job dello chef (PA-32) |
| Il viandante | — | **un po' di tutto, a caso, diverso ogni giorno** (DIR-02) |

## 5. Dove stanno, di giorno e di notte

| NPC | Giorno | Notte |
|---|---|---|
| Banri | al banco della gilda, accanto alla bacheca degli incarichi | fino a tardi alla locanda, al tavolo d'angolo; poi nella sua stanza sopra la gilda |
| Hagane | all'incudine della fucina | seduto sulla soglia della fucina, a guardare la parete accesa; poi dorme nel retro |
| Yomogi | al banco della bottega delle erbe | al calderone acceso nel retro della bottega |
| Kuroba | fra gli scaffali della biblioteca | sulla terrazza più alta sotto l'altare, a guardare le stelle accanto all'astrolabio |
| Kawata | al suo banco del pesce, sulla piazza della locanda | sul pontile in fondo alla parete, a pescare con la lanterna |
| Marugoro | in cucina, dietro il bancone della locanda | al bancone della locanda; a notte fonda dorme sulla panca accanto al focolare |
| Il viandante | al belvedere, con la bottega aperta | alla locanda, lo zaino chiuso accanto; all'alba se ne va, e ne arriva un altro |

Una persona che gira la città la sera vede la luce accesa da Yomogi, Kawata con la lanterna sull'acqua, Banri e il
viandante alla locanda: la città resta viva anche di notte, come vuole il tono cozy.

## 6. Decisioni da prendere

| # | Domanda | Proposta |
|---|---|---|
| NC-1 | I sette NPC, coi nomi, l'aspetto e il carattere delle schede | **sì**, come scritti |
| NC-2 | Fabbro ed erborista restano i modelli di oggi, con un nome e le pose nuove; l'erborista è anche l'alchimista | **sì** (§2) |
| NC-3 | Gli NPC nuovi di razze del catalogo (Kijin, Tengu, Kappa, Tanuki), senza passivi, anche se PA-30 è aperta | **sì**; l'alternativa è tutti Umani (§3) |
| NC-4 | Le pelli di Banri e Kawata coi colori che la tavolozza ha già (le tegole della città), invece delle tinte proposte nelle schede Kijin e Kappa, che non sono ancora in tavolozza | **sì**, finché quelle razze non entrano nel gioco; allora si passa alle loro tinte |
| NC-5 | Marugoro, lo chef, è anche l'oste della locanda di PA-36 | **sì** |
| NC-6 | Il mercante del giorno: una sagoma base (lo zaino-bottega) e **quattro** viandanti che si danno il turno, mai lo stesso due giorni di fila | **sì**; altri viandanti si aggiungono come varianti |
| NC-7 | La notte di Kuroba sulla terrazza sotto l'altare: se l'ordalia la invade (PA-40), quella notte sta in biblioteca | **sì** |
| NC-8 | Le battute d'esempio delle schede come tono dei dialoghi | **sì**: il Game designer scrive i dialoghi nei dati, in italiano e in inglese |
