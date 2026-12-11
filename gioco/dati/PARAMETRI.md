# Parametri di bilanciamento

I **numeri globali** del gioco stanno in `gioco/dati/parametri.json` (T-002, RNF-05,
`docs/ARCHITETTURA.md` §8.1 e §11.1 E-3). Il Game designer li regola qui, senza toccare il codice: si
cambia il valore, si salva e si **riavvia il gioco** (dall'editor basta rilanciarlo con F5; il gioco
esportato si riesporta con `strumenti/build`, senza ricompilare il codice). Non c'è ricarica a caldo
(§11.7).

> **I valori di oggi sono segnaposto.** Servono a far partire il gioco e le prove; quelli veri li
> fissa il Game designer (PA-09, D-46). Finché non lo fa, nessuna card li tratta come decisi.

## I parametri

Il file è un oggetto con una sezione per area; ogni parametro è **obbligatorio** e si nomina col suo
percorso (`sezione.campo`).

| Percorso | Che cosa regola | Unità | Valori ammessi | Segnaposto | Chi lo usa |
|---|---|---|---|---|---|
| `time.dayLengthRealMinutes` | Durata di un giorno di gioco | minuti reali | intero > 0 | 20 | T-034 (giorno e notte) |
| `dungeon.resetGameMinutes` | Timer di reset del dungeon, da quando l'ultimo giocatore ne esce | minuti di gioco | intero > 0 | 720 | T-041 (stato e reset) |
| `player.maxHealth` | Vita massima di base del personaggio del giocatore | punti vita | intero > 0 | 100 | i personaggi (oggi il log di avvio, vedi sotto) |

Un parametro nuovo lo porta la card che lo usa: un campo nel record della sua sezione
(`core/Sanzen.Core/Data/Parameters/`), il valore qui sopra e una riga in questa tabella, con unità,
valori ammessi e controllo in `ParametersReader`.

## Un numero sta in un posto solo

- **Globale** (vale per tutta la partita, non per un contenuto) → `parametri.json`. Esempio: la
  durata del giorno.

  ```json
  { "time": { "dayLengthRealMinutes": 20 } }
  ```

- **Di un contenuto** (una specie, un'abilità, un oggetto…) → nella **definizione di quel contenuto**,
  nel suo file di `gioco/dati/` (§11.2), e **mai** in `parametri.json`. Esempio: la vita del Goblin sta
  nello stadio della specie, in `specie.json`.

  ```json
  { "entries": [ { "id": "goblin", "stages": [
    { "id": "base", "baseStats": { "maxHealth": 30 } } ] } ] }
  ```

  (È la forma di `docs/ARCHITETTURA.md` §11.2; i campi degli stadi li aggiunge alla definizione la card
  della specie, T-021.) Allo stesso modo la ricarica di un'abilità sta in `abilita.json` e il prezzo di un oggetto in
  `oggetti.json`. Nessun numero compare in entrambi i posti.

## Se un parametro manca o non è valido

All'avvio il gioco legge `parametri.json` insieme ai file di definizioni. Se il file manca, non è JSON
valido, o un parametro manca, ha un nome sbagliato, non è un intero o è fuori dai valori ammessi, il
gioco **non entra in partita** e mostra la schermata degli errori nei dati: una riga per errore, con
il file (`parametri.json`), il **percorso del parametro** (per esempio `player.maxHealth`) e il motivo.
Le stesse righe finiscono nel log del motore (`[Sanzen] errore nei dati: …`). Gli errori si vedono
tutti insieme, non uno alla volta.

Senza motore, `strumenti/test-core` carica i dati veri del repository: se `parametri.json` ha un
errore, il test `Load_RealRepositoryData_HasNoErrors` lo nomina nel suo messaggio.

## Dove si vede

Con i dati validi il log di avvio ha la riga
`[Sanzen] parametri: player.maxHealth = <valore>`: cambiando il valore nel file e riavviando, la
riga mostra il valore nuovo. La vita comparirà a schermo con la card del personaggio e dell'interfaccia
che la usa.

## Contenuti provvisori

Come i valori dei parametri, anche questi contenuti sono **segnaposto** da rivedere col Game designer:
li ha messi T-013 perché la creazione del personaggio abbia qualcosa da offrire (RF-11: 1 razza,
2 classi, una da mischia e una a distanza, e i job Fabbro e Alchimista). Gli ID, una volta in
`develop`, non si rinominano (§11.2): il Game designer può cambiare nomi e descrizioni in
`gioco/testi/testi.csv` e aggiungere i campi delle definizioni con le card che li usano.

| File | ID | Nome (IT) | Note |
|---|---|---|---|
| `razze.json` | `human` | Umano | la razza della MVP |
| `classi.json` | `warrior` | Guerriero | da mischia (i `tags` `melee`/`ranged` li aggiunge T-015) |
| `classi.json` | `archer` | Arciere | a distanza |
| `job.json` | `blacksmith` | Fabbro | D-36 |
| `job.json` | `alchemist` | Alchimista | D-36 |

Le descrizioni (`class.<id>.desc`, `job.<id>.desc`) sono provvisorie quanto i nomi.
