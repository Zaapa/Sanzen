# Sanzen

Gioco cooperativo online da 1 a 4 giocatori, 3D isometrico in stile voxel, per PC Windows.
Motore **Godot 4.8 .NET** con **C#**; le regole del gioco stanno nella libreria pura
`core/Sanzen.Core`, senza Godot. I documenti di progetto sono in `docs/` (requisiti, backlog,
architettura); le regole del repository sono in `docs/ARCHITETTURA.md` §4.

## Struttura

| Cartella | Contenuto |
|---|---|
| `Sanzen.sln` | soluzione .NET: `Sanzen.Core`, `Sanzen.Core.Tests` e il progetto C# del gioco |
| `core/Sanzen.Core/` | regole di gioco pure, senza riferimenti a Godot |
| `core/Sanzen.Core.Tests/` | test di livello 1 (xUnit, senza motore) |
| `gioco/` | progetto Godot: `project.godot`, `Sanzen.csproj`, `export_presets.cfg`, `scenes/`, `src/` |
| `gioco/test/` | test di livello 2, eseguiti dal motore headless (non entrano nella build esportata) |
| `strumenti/` | script di build e test, uno per verbo (`.ps1`, con un `.sh` gemello per Git Bash) |
| `build/` | uscita delle build e log (`build/log/`), non versionata |

## Ambiente

Strumenti da installare una volta (`docs/ARCHITETTURA.md` §5):

- **Godot 4.8 .NET** (`4.8.stable.mono`), con i **modelli di esportazione** Windows della stessa
  versione (dal gestore dei modelli dell'editor: *Editor → Gestisci modelli di esportazione*).
- **SDK .NET 10** (fissato in `global.json`: 10.0.405, si accettano le patch 10.0.4xx successive).
- La variabile d'ambiente **`SANZEN_GODOT`** col percorso dell'eseguibile *console* di Godot, per
  esempio `...\Godot_v4.8-stable_mono_win64_console.exe`. La leggono tutti gli script di
  `strumenti/`; nel repository non c'è nessun percorso di macchina.
- I pacchetti NuGet, una volta sola dopo il clone (è l'unico passo che scarica):
  `dotnet restore Sanzen.sln`. La prima esportazione scarica anche il runtime .NET per Windows che
  viaggia dentro il gioco esportato. Gli script usano poi solo la cache locale (`--no-restore`).

## Dati di gioco

I contenuti (oggetti, classi, razze, job, strutture, ricette, mercanti, specie, pezzi, abilità,
biomi) stanno in **`gioco/dati/`**, un file JSON per tipo (`docs/ARCHITETTURA.md` §8.1 e §11.2);
i numeri globali in `gioco/dati/parametri.json` (T-002). Ogni file di definizioni ha la stessa forma:

```json
{ "entries": [
  { "id": "goblin_ear", "...": "..." }
] }
```

- **Aggiungere una definizione**: una voce in più in `entries`, con `id` come primo campo
  (`^[a-z][a-z0-9_]{1,39}$`, unico nel file; un ID entrato in `develop` non si rinomina e non si
  riusa). Le chiavi sono quelle del record C# della definizione (`core/Sanzen.Core/Data/Definitions/`,
  in camelCase): un campo sconosciuto o uno obbligatorio mancante è un errore. Che cos'altro toccare
  (aspetto in `gioco/scenes/visual/`, testi, altri file di dati) lo dicono le **liste di controllo di
  `docs/ARCHITETTURA.md` §11.6**; un tipo di contenuto nuovo è un record in `Data/Definitions/`, un
  ID in `Data/Ids/` e una riga in `Data/Loading/ContentCatalog.cs`.
- **Dove si legge un errore di validazione**: all'avvio il gioco valida tutti i file insieme; se c'è
  un errore non entra in partita e mostra la lista, una riga per errore con **file · ID · campo ·
  motivo**, che finisce anche nel log del motore (righe `[Sanzen] errore nei dati: …`). Senza motore:
  `strumenti/test-core` carica i dati veri del repository e il test
  `Load_RealRepositoryData_HasNoErrors` elenca gli stessi errori nel suo messaggio.
- **Impronta dei dati** (`contentHash`, §11.5): SHA-256 di `parametri.json` e dei file di
  definizioni, in ordine di nome e con gli a capo a LF; la calcola il caricamento e la scrive nel log
  (`[Sanzen] dati di gioco caricati (contentHash …)`). I testi non ci entrano.

## Avviare il gioco dall'editor

1. Apri l'editor di Godot 4.8 .NET (`Godot_v4.8-stable_mono_win64.exe`).
2. Nel gestore dei progetti: *Importa* → scegli `gioco/project.godot`.
3. Al primo avvio compila il C#: pulsante **Build** (il martello) in alto a destra.
4. Premi **F5** (*Esegui progetto*): si apre la finestra con la scena di prova (un cubo visto dalla
   camera isometrica). Chiudendo la finestra il gioco termina.

La scena principale è `gioco/scenes/main.tscn` (`application/run/main_scene` in `project.godot`).

## Build per Windows

Da PowerShell, nella radice del repository:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\build.ps1
```

oppure da Git Bash: `./strumenti/build.sh`.

Lo script:

1. compila il C# del gioco e importa il progetto con Godot headless (`strumenti/import`);
2. esporta col preset **Windows Desktop** (x86_64, `gioco/export_presets.cfg`) in
   **`build/windows/`**: `Sanzen.exe`, `Sanzen.pck` e la cartella `data_Sanzen_windows_x86_64/`
   con il runtime .NET (il gioco esportato non richiede .NET installato);
3. avvia l'eseguibile esportato in modalità headless, per qualche frame, e controlla che carichi la
   scena di prova e termini con codice 0.

Per giocare su un altro PC si copia **l'intera cartella** `build/windows/` e si avvia `Sanzen.exe`.
Esce con codice 0 se tutto è riuscito; i dettagli sono in `build/log/build*.log` e `build/log/avvio*.log`.

## Altri comandi (`strumenti/`)

Tutti lanciano Godot solo con `--headless`, leggono `SANZEN_GODOT`, scrivono l'uscita lunga in
`build/log/` ed escono col codice dell'esito. Si lanciano come `build` (`.ps1` da PowerShell, `.sh`
da Git Bash).

| Script | Che cosa fa |
|---|---|
| `build` | esportazione Windows in `build/windows/` e avvio di controllo headless |
| `import` | compilazione C# del gioco e importazione headless del progetto; fallisce se il motore scrive errori. Va lanciato dopo ogni `.tscn` modificato a mano |
| `test-core` | test di livello 1: `dotnet test` su `core/Sanzen.Core.Tests` |
| `test-game` | test di livello 2: importazione, poi `gioco/test/smoke_test.tscn` nel motore headless (scena principale, dati sbagliati che fermano l'avvio, scene d'aspetto citate dai dati) |
| `format` | `dotnet format --verify-no-changes` sulla soluzione (`-Correggi` per applicare) |

`test-net` (prova di rete, T-059) arriva con la sua card.

La compilazione e i test della libreria delle regole non richiedono l'eseguibile di Godot:

```powershell
dotnet build Sanzen.sln --no-restore
dotnet test core/Sanzen.Core.Tests --no-restore
```
