# Scheda — Tanuki

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> TN-1 … TN-8 di §10 sono decisioni). Terza scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3), e la prima di **taglia bassa**: fissa come si accorcia il modello
> base, e vale da regola per Kappa, Iwabito e Nani (come i Kijin per la taglia alta, J-1). Riusa ciò che
> le schede approvate hanno già deciso: il socket delle orecchie in cima dei Kitsunebito, l'osso della
> coda, la capsula uguale per tutti (J-6). Misure in voxel da 1/16 m (`docs/STILE-VOXEL.md` §9-§10).
> Dove la guida o `docs/ARCHITETTURA.md` §7.4 dicono altro, valgono loro. Le decisioni sono numerate
> **TN-1 … TN-8** (§10).

> **Corretta il 13/12/2026** dalle decisioni approvate dell'architetto (`PERSONAGGI-ARCHITETTURA.md`, PA-R1 …
> PA-R10): orecchie e coda stanno nel modello del corpo della razza, su ossa loro (PA-R3, PA-R8); niente scala
> nelle animazioni (PA-R10); le misure si rileggono nelle convenzioni del `.bbmodel` (PA-R9).

## 1. Chi sono

La **gente-tasso** delle colline e dei villaggi di strada: allegri, panciuti, mercanti nati. Nel
folklore il tanuki si mette una foglia in testa e cambia forma per prendersi gioco della gente; i nostri
lo fanno ancora, ma solo per ridere.

- **Carattere**: ottimisti, chiacchieroni, sempre con un affare in tasca. Il loro motto: «un Tanuki paga
  sempre… prima o poi». Tengono un **taccuino dei conti** in cui segnano ogni favore, fatto e ricevuto.
- **Il passivo**: **prezzi migliori coi mercanti**. Nel dungeon non danno nessun vantaggio: un Tanuki
  Guardiano regge quanto un Kijin Guardiano.
- **La foglia in testa**: una foglia sulla cima della testa è il loro segno, e serve per l'emote della
  trasformazione (§7). Non è un'abilità.
- **Il tamburo della pancia**: nelle notti di luna i Tanuki si battono la pancia come un tamburo. Piace
  ai Taiko, e ai Kijin.

Stanno bene (senza alcun bonus) con Taiko, Artificiere, Monaco e Guerriero (Guardiano), e coi job di
Cuoco, Ceramista e Maestro del tè.

## 2. La sagoma in una riga

**Il più basso e il più tondo, con una testa grande sul corpo piccolo, due orecchie tonde, la pancia
che sporge e una coda grossa ad anelli che pende in basso.** Di spalle si leggono la coda bassa e la
testa grande con le orecchie tonde.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | testa grande, due semicerchi sopra, la pancia che allarga il busto |
| Sagoma di spalle, a un colore | la coda che pende **verso il basso** e si arriccia in fondo |
| Sagoma di fianco | la pancia davanti e la coda dietro: un fagiolo |
| Accanto a un **Kitsunebito** | Kitsunebito: coda **alta a fiamma**, punta chiara, orecchie a punta, taglia media. Tanuki: coda **bassa ad anelli**, punta scura, orecchie tonde, taglia bassa |
| Accanto a un **Kappa** | Kappa: guscio sul dorso, piatto in testa, nessuna coda. Tanuki: coda, orecchie, pancia davanti |
| Accanto a **Iwabito e Nani** | loro: spalle larghe, pietra o barba. Tanuki: spalle strette, pancia tonda |

## 3. Proporzioni: la taglia bassa

### 3.1 La regola della taglia bassa (vale per tutte le razze basse)

Come la taglia alta (J-1): si accorciano i segmenti e i blocchi che li riempiono, **nessun osso nuovo**,
nessun pivot fuori dall'articolazione. La **testa non si rimpicciolisce**: resta il cubo 8, e la testa
grande sul corpo piccolo è proprio il carattere delle razze basse.

| Misura | Base (media) | **Bassa** | Differenza |
|---|---|---|---|
| Caviglia | 3 | 3 | piede come il base |
| Ginocchio | 10 | **8** | stinco 7 → 5 |
| Anca e inforcatura | 17 | **13** | coscia 7 → 5 |
| Pivot del busto (vita) | 19 | **15** | — |
| Collo / pivot della testa | 28 | **23** | petto 5 → 4 |
| Spalla (pivot) | 25 | **20** | −1 sul busto |
| Gomito | 21 | **17** | braccio 6 → 5 |
| Polso | 16 | **13** | avambraccio 5 → 4 |
| Punta delle dita | 13 | **10** | 3 sotto l'inforcatura: braccia corte |
| Cima della testa | 36 | **31** | 3,9 teste invece di 4,5 |

In scena, alla scala 0,75: **1,45 m** (1,59 m con le orecchie) contro 1,69 m del base e 1,83 m dei Kijin.

Mani e piedi restano **quelli del base**: su un corpo piccolo sembrano grandi, e va bene così.

### 3.2 Che cosa cambia solo per i Tanuki: la pancia

Una **sostituzione del busto**, come `kijin_torso` (J-2):

| Parte | Base | Tanuki | Note |
|---|---|---|---|
| Petto | 10 × 5 × 5 | **8 × 4 × 5** | spalle strette, più strette della testa |
| Addome | 8 × 2 × 5 | **10 × 3 × 7** | `tanuki_torso`: la pancia, sporge di 2 davanti e di 1 ai lati |
| Vita | 6 × 1 × 4 | **assente** | la pancia scende fino al bacino: nessun gradino stretto |
| Bacino | 10 × 2 × 4 | 10 × 2 × 5 | |
| Spalla (pivot) | ±6 | **±5** | le braccia restano attaccate ai lati del petto |

Il davanti della pancia ha **un tono più chiaro** della pelle (§5): si legge come pancia anche da lontano.

### 3.3 Testa e viso

| Parte | Modulo | Misura | Note |
|---|---|---|---|
| Testa | `mod_testa_guance` | 10 × 9 × 8 | **esistente**: il cubo con le guance, qui guance di pelo |
| Maschera | nella texture della testa | righe 3-6, colonne 0-3 dal centro | la «mascherina da bandito» scura attorno agli occhi; è il segno più forte del viso |
| Occhi | `mod_occhio_chiaro` | 2 × 2 × 1 | chiari, dentro la maschera scura: risaltano |
| Naso | `mod_naso_piccolo` | 4 × 2 × 2 | la punta in `k` |
| Bocca | `mod_bocca_chiusa` | 6 × 4 al più | gli angoli in su |
| Foglia | `mod_foglia_tanuki` (nuovo) | 4 × 1 × 3 | sulla cima, inclinata di 20°, sul socket `cappello`. Sotto un copricapo si nasconde |

### 3.4 Le orecchie: `mod_orecchio_tanuki` (nuovo)

- **Dove**: sugli stessi socket dei Kitsunebito, `orecchio_alto_sx` / `orecchio_alto_dx` sull'osso
  `head`, ma più in fuori: a **(±3, 8, 0)**.
- **Forma**: 3 × 3 × 2 con gli **angoli in alto tolti**: un semicerchio a scalini.
- **Colori**: fuori scuro (il tono più basso della tinta del pelo), dentro chiaro.
- Si muovono poco: ±15° al massimo. Per le espressioni contano di più la coda e la pancia (§6).
- **Copricapi**: la stessa regola di orecchie e corna (K-5).

### 3.5 La coda: osso `tail_1`

Lo stesso osso dei Kitsunebito, figlio di `pelvis` con il pivot dietro al bacino, a **(0, 1, −2,5)** per
via del bacino più profondo.

| Pezzo | Misura (l × a × p) | Note |
|---|---|---|
| radice | 4 × 4 × 3 | |
| corpo | 5 × 5 × 4 | la parte grossa |
| punta | 4 × 4 × 3 | **scura**, sempre |

- **Lunghezza** 10, **inclinata di 25° in giù**, con la punta che risale di 15°: pende e si arriccia, al
  contrario della coda della volpe.
- **Gli anelli**: una fascia scura larga 1 voxel ogni 2, lungo tutta la coda (3 anelli più la punta).
- **Una coda sola**, sempre: niente code in più col livello, quella è una cosa delle volpi (K-3).

## 4. Il corpo e il vestito di base

- **Pelle** fra le tinte `skin_*` di `gioco/dati/tinte.json`, come gli Umani.
- **Vestito di base** (quello che resta dopo la morte): un **haori corto** aperto, che lascia vedere la
  pancia; una fascia annodata **sotto** la pancia; braghe corte fino al ginocchio (`mod_coscia_braghe`).
- **Gli oggetti di sempre**, parte del vestito di base e quindi non persi morendo:
  - la **zucca del sake** laccata, appesa al fianco destro, 3 × 4 × 3 (`mod_zucca_tanuki`, nuovo,
    sull'osso `pelvis`): è il colore di riconoscimento (§5);
  - il **taccuino dei conti** infilato nella fascia, 2 × 3 × 1, nello stesso modulo.
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze. Per il Contadino, il
  cappello di paglia sulla schiena va **sopra la coda**, non dietro.

## 5. Tavolozza

Un solo colore saturo di riconoscimento (STILE-VOXEL §6): **il vermiglio della zucca del sake**. Tutto il
resto è di terra.

| Parte | Colore | Da dove |
|---|---|---|
| Pelo (orecchie, coda, guance) | **segue la tinta dei capelli** | `hair_*`, come i Kitsunebito (K-2) |
| Anelli della coda, punta della coda, maschera | il tono più basso di `hair_black` (#1b1c22) mescolato a `k` #3d303c | fissi per tutti |
| Davanti della pancia, interno delle orecchie | i toni di `cloth_linen` | |
| Zucca del sake | vermiglio: i toni di `cloth_red` (#a33b48 · #832839), col tappo in `cloth_brown` | |
| Foglia | i toni di `cloth_green` | |

Le quattro **varianti di pelo** con le tinte che ci sono già:

| Tanuki | Tinta del pelo |
|---|---|
| **Bruno** *(predefinito)* | `hair_brown` |
| **Grigio** | `hair_grey` |
| **Fulvo** | `hair_chestnut` |
| **Nero** (gli anelli quasi spariscono: resta la sagoma) | `hair_black` |

## 6. Espressioni

Le orecchie tonde dicono poco: i Tanuki parlano con **la coda, la pancia e le guance**.

| Espressione | Occhi e bocca | Coda | Corpo |
|---|---|---|---|
| **Riposo** | occhi normali, bocca chiusa con gli angoli in su | pende, la punta oscilla piano | mani sulla pancia |
| **Felice** | occhi a mezzaluna, bocca aperta | **scodinzola** a destra e a sinistra | busto un po' all'indietro |
| **Furba** (l'affare) | un occhio chiuso | la punta che si arriccia di più | si tocca il taccuino |
| **Arrabbiata** | occhi stretti, bocca a ghigno | rigida, orizzontale | testa avanti e spalle alte (niente guance gonfie, PA-R10) |
| **Spaventata** | occhi grandi | rigida e **tra le gambe** (niente scala, PA-R10) | si rimpicciolisce, spalle alte |
| **Ferita / triste** | occhi socchiusi | tocca terra | spalle in giù |

## 7. Pose

Le pose di prova del base (STILE-VOXEL §9.4) valgono anche qui, con le misure basse; in più, per il
voxel artist:

1. **Riposo**: pancia avanti, peso sui talloni, le mani intrecciate sopra la pancia.
2. **Corsa**: passi corti e veloci, la coda che rimbalza.
3. **Seduta al campo base**: per terra con le gambe in avanti, la zucca in mano.
4. **Emote del tamburo della pancia**: due colpi a palmo aperto sulla pancia; la pancia **sta ferma** (PA-R10), il colpo lo dicono le mani e un suono.
5. **Emote della trasformazione**: si sistema la foglia in testa, una nuvoletta (particella) e per 2 s
   al suo posto c'è una **teiera** di voxel; poi ritorna. Solo un'emote: i nemici continuano a vederlo e
   a colpirlo (TN-6).
6. **Il saluto**: inchino profondo, una mano sulla pancia e l'altra dietro la schiena.
7. **Morte**: si siede di colpo all'indietro, poi si accascia di lato; la coda si posa per ultima.

## 8. Capsula, camera, oggetti

- **Capsula uguale per tutte le razze** (J-6): 0,4 × 1,8 m per gli urti, 0,5 × 1,9 m per i colpi, anche
  se il Tanuki è alto 1,45 m. Così le razze basse **non sono più difficili da colpire**. Il prezzo: un
  colpo che passa sopra la testa di un Tanuki lo prende lo stesso. È accettato, per la stessa ragione.
- **Oggetti in mano alla stessa misura per tutte le razze** (TN-7): una katana è lunga uguale in mano a
  un Kijin e a un Tanuki. Sul Tanuki sembra più grande, e la sagoma lo vuole (un Tanuki Guardiano dietro
  uno scudo grande è un'immagine da tenere). Niente versioni per taglia degli oggetti.
- **Camera**: con un personaggio più basso, la camera sopra la spalla vede di più. Rientra nel punto J-8
  per l'architetto.

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| varianti basse di `thigh`, `shin`, `upper_arm`, `forearm` e del busto | voxel artist | nuove, valgono per tutte le razze basse |
| `tanuki_torso` | voxel artist | nuovo (sostituzione) |
| `mod_orecchio_tanuki`, `mod_foglia_tanuki`, `mod_zucca_tanuki` | voxel artist | nuovi |
| coda ad anelli su `tail_1` | voxel artist | nuova (l'osso è quello dei Kitsunebito) |
| texture della maschera e della pancia | voxel artist | nuove |
| la teiera dell'emote | voxel artist | nuovo modello piccolo |
| `mod_testa_guance`, `mod_occhio_chiaro`, `mod_naso_piccolo`, `mod_bocca_chiusa`, `mod_coscia_braghe`, socket `orecchio_alto_*` | — | esistenti o già decisi |
| razza `tanuki` in `gioco/dati/razze.json` | developer / game designer | nuova voce |
| passivo «prezzi migliori coi mercanti» | game designer e developer | effetto nuovo |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| TN-1 | **Taglia bassa = −2 a coscia e stinco, −1 a petto, braccio e avambraccio, testa uguale** (31 di altezza): la regola vale per tutte le razze basse |
| TN-2 | I Tanuki hanno la **pancia**: una sostituzione del busto (`tanuki_torso`), spalle strette, niente vita |
| TN-3 | Viso **umano** con guance di pelo, la **maschera scura** attorno agli occhi e la **foglia** in testa |
| TN-4 | Il pelo segue la tinta dei capelli: **bruno** (predefinito), grigio, fulvo, nero |
| TN-5 | La **zucca del sake** e il **taccuino** fanno parte del vestito di base: non si perdono morendo |
| TN-6 | La trasformazione in teiera è **solo un'emote**: non nasconde dai nemici |
| TN-7 | Gli **oggetti in mano** hanno la stessa misura per tutte le razze |
| TN-8 | **Una coda sola**, sempre: le code in più sono solo delle volpi |
