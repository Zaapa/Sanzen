# Sottoclassi — regole comuni

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** SC-2 si legge come SI-1 (passivo e sanzen subito, la maestria può aspettare); in SC-3 il maestro fa un gesto per via (SI-2); il livello della maestria è un parametro (SI-3).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Le schede delle classi (approvate il
> 13/12/2026) danno a ogni sottoclasse **una riga**: l'idea, un'abilità, il segno e i sistemi che chiede. Qui
> fisso le **regole comuni** a tutte le 23 sottoclassi. Ogni sottoclasse ha poi la sua parte nelle schede
> `PERSONAGGI-SOTTOCLASSI-<CLASSI>.md`, una per coppia di classi come per le classi. Il confronto fra tutte è in
> `PERSONAGGI-SOTTOCLASSI-INSIEME.md`. Le decisioni qui sono **SC-1 … SC-8**.
>
> Vincoli già decisi:
> - T-052: al livello del parametro si sceglie una sottoclasse fra almeno due; aggiunge almeno un'abilità; la
>   scelta è definitiva (C-1). Nessuna sottoclasse nella MVP (RF-11).
> - ARCHITETTURA A-18 e T-052: `classi.json` con `subclasses` (modificatori, abilità, livello di scelta); le
>   statistiche si calcolano come oggi, con la sottoclasse come una fonte in più.
> - CL-4 e CL-5: la prova sul manichino nel dojo del maestro, poi la fascia al braccio sinistro.
> - CI-1 … CI-8: i sistemi fatti una volta coi nomi unici; `affects`; i due tempi (`then`); le abilità non chiedono
>   l'arma; il colore della fascia è della classe e il simbolo della sottoclasse.

## 1. Che cosa dà una sottoclasse

**SC-1 — Tre cose, non di più.** Ogni sottoclasse dà:

1. **un passivo**: un `modifier` permanente, piccolo, sulla statistica che la definisce (il Guardiano un po' di
   `damage_reduction`, il Berserker un po' di `damage`). Usa la «fonte» sottoclasse di A-18: niente codice nuovo;
2. **l'abilità del sanzen**, data al momento della scelta: è quella già scritta nella scheda della classe;
3. **l'abilità della maestria**, data qualche livello dopo (parametro del Game designer): completa l'idea della
   sottoclasse, non la cambia.

Le abilità della classe restano tutte: la sottoclasse **aggiunge**, non toglie. In tutto un personaggio pieno ha
l'attacco base, le due abilità della classe e le due della sottoclasse: **cinque tasti** al massimo.

**SC-2 — Ogni classe ha una sottoclasse «subito».** Per ogni classe almeno una sottoclasse usa **solo sistemi che
esistono** o che la sua classe già chiede. Così T-052 può partire con una sottoclasse per classe senza aspettare
`summon`, le trappole o le cariche, e l'altra arriva col suo sistema. Ogni scheda lo dichiara.

## 2. Il sanzen

**SC-3 — La scelta è una scena breve, uguale per tutti.** Al livello della sottoclasse il maestro della classe
(GA-1, SP-1 …) manda a chiamare il personaggio. Nel suo dojo al campo base o in città:

1. il maestro mostra le due vie con **un gesto ciascuna** (una posa e una battuta);
2. il giocatore **prova** ogni via sul manichino (SNZ-133) quanto vuole: le abilità sono prestate;
3. sceglie, e il maestro gli lega la fascia al braccio. Si vede l'animazione `bind_band`, una sola per tutti.

In coop la scena non ferma gli altri: chi sceglie è nel dojo, gli altri continuano a giocare.

**SC-4 — Ogni via ha una frase.** Una frase breve detta dal maestro, che è anche la riga della schermata di scelta.
Per esempio il Guardiano: «Chi sta davanti sceglie chi resta in piedi». Le frasi sono nelle schede.

## 3. Come si vede

**SC-5 — La fascia cresce con la maestria.** La fascia (CL-5) ha il colore della classe e il simbolo della
sottoclasse (CI-6). Con l'abilità della maestria le si aggiunge **una nappa** che pende dal nodo, nel colore
del simbolo: si vede di spalle chi è appena entrato nella via e chi la padroneggia. Una sola nappa per tutte le
sottoclassi, come modulo sul socket `braccio`.

**SC-6 — Il simbolo si disegna in 4 × 4.** Il simbolo è un disegno di 4 × 4 voxel in chiaro sulla fascia, leggibile
da vicino. Due sottoclassi della stessa classe devono avere **sagome diverse** (una piena e una vuota, una
verticale e una orizzontale), non solo disegni diversi.

**SC-7 — Un'arma della via, se serve.** Alcune sottoclassi hanno un'arma loro (la naginata del Lanciere, lo yumi
del Tiratore, la seconda lama del Danzalame, lo scudo del Guardiano, l'archibugio della Polvere Nera, il grimorio
del Signore delle Ossa). Funziona così:
- la sottoclasse **aggiunge** una famiglia d'armi ai `tags` della classe (CL-2), non ne toglie;
- l'abilità si usa anche senza quell'arma (CI-4): l'arma cambia l'aspetto e il danno;
- l'arma si fa coi job secondo il materiale (JI-4) e la città ne vende una versione di base.

## 4. I sistemi

**SC-8 — I sistemi delle sottoclassi si fanno una volta.** Le schede delle classi elencano i sistemi che le
sottoclassi chiedono (cariche, accumulo, provocazione, trappole, furtività, `summon`, zone a terra, barriere, stato
«bloccato», spinta, scatto come effetto, danno restituito, drenaggio). Le schede delle sottoclassi li riprendono
coi nomi di CLASSI-INSIEME §2 e non ne inventano altri senza dirlo. Il confronto
(`PERSONAGGI-SOTTOCLASSI-INSIEME.md`) li mette in ordine: quali servono a più sottoclassi, quali a una sola.

## 5. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SC-1** | Una sottoclasse dà **un passivo** (`modifier` piccolo e permanente), **l'abilità del sanzen** alla scelta e **l'abilità della maestria** qualche livello dopo; non toglie niente; cinque tasti al massimo |
| **SC-2** | **Ogni classe ha una sottoclasse «subito»**, fatta solo con sistemi che esistono o che la classe già chiede |
| **SC-3** | La scelta è una **scena breve** nel dojo del maestro: due gesti, la prova sul manichino, la fascia legata (`bind_band`); in coop non ferma gli altri |
| **SC-4** | Ogni via ha **una frase** del maestro, che è anche la riga della schermata di scelta |
| **SC-5** | Con la maestria la fascia prende **una nappa** nel colore del simbolo, uguale per tutti |
| **SC-6** | Il **simbolo è 4 × 4**, in chiaro; due vie della stessa classe hanno **sagome diverse** |
| **SC-7** | **L'arma della via** aggiunge una famiglia d'armi ai `tags`, non è obbligatoria (CI-4), si fa coi job secondo il materiale (JI-4) |
| **SC-8** | I **sistemi** delle sottoclassi si fanno una volta, coi nomi di CLASSI-INSIEME; il confronto li ordina |
