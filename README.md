# Sanzen

Gioco cooperativo online da 1 a 4 giocatori, 3D in terza persona in stile voxel, per PC Windows.
Motore **Godot 4.8 .NET** con **C#**; le regole del gioco stanno nella libreria pura
`core/Sanzen.Core`, senza Godot. I documenti di progetto sono in `docs/` (requisiti, backlog,
architettura); le regole del repository sono in `docs/ARCHITETTURA.md` §4.

## Struttura

| Cartella | Contenuto |
|---|---|
| `Sanzen.sln` | soluzione .NET: `Sanzen.Core`, `Sanzen.Core.Tests`, il progetto C# del gioco, il relay, `verifica_modelli` e `icone` |
| `core/Sanzen.Core/` | regole di gioco pure, senza riferimenti a Godot |
| `core/Sanzen.Core.Tests/` | test di livello 1 (xUnit, senza motore) |
| `gioco/` | progetto Godot: `project.godot`, `Sanzen.csproj`, `export_presets.cfg`, `scenes/`, `src/` |
| `gioco/test/` | test di livello 2, eseguiti dal motore headless (non entrano nella build esportata) |
| `relay/` | il servizio `sanzen-relay` (A-27), i suoi test, il Dockerfile e il runbook (`relay/README.md`) |
| `strumenti/` | script di build e test, uno per verbo (`.ps1`, con un `.sh` gemello per Git Bash); in `verifica_modelli/` e `icone/` i programmi C# degli script omonimi |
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
  Se una cartella aveva già lanciato `strumenti/build` prima dell'importatore dei modelli (SNZ-60) e
  `strumenti/import` dà l'errore CS0246 su `EditorPlugin`, basta rilanciare `dotnet restore Sanzen.sln`.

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

## Modelli (Blockbench)

Un modello è un file **`.bbmodel`** con la sua texture **PNG** accanto, tutti e due in
**`gioco/asset/modelli/`**, senza sottocartelle. Il formato, i nomi e ciò che l'importatore accetta sono in
`docs/ARCHITETTURA.md` §7.4.

- **Aggiungere o cambiare un modello**: si salvano lì il `.bbmodel` e il PNG (il modello cita il PNG col solo
  nome) e si lancia `strumenti/import`; nell'editor aperto l'importazione parte da sola. Nel repository
  entrano anche i due file `.import` che Godot scrive accanto. Il modello si usa da una scena di
  `gioco/scenes/visual/`, che ne decide la scala, e ha una riga in `gioco/asset/ELENCO.md`.
- **Leggere un errore**: un modello sbagliato non si importa e non ferma gli altri; `strumenti/import` esce
  diverso da 0 e scrive una riga per problema, `[modelli] file: elemento: motivo` (nell'editor, nel pannello
  *Output*). L'elemento è il nome del cubo, del gruppo, del locator o della texture da correggere. Se
  mancava solo il PNG, nell'editor serve *Reimporta* sul modello; `strumenti/import` lo riprova da solo.
- **Dopo un cambio dell'importatore** (`_GetFormatVersion` più alto) si lancia `strumenti/import`, che rifà i
  modelli, e si consegnano i `.bbmodel.import` cambiati; l'editor aperto a mano non si accorge del solo numero
  nuovo, e lì serve *Reimporta*. Chi riceve i `.import` aggiornati non deve fare altro.
- **Un pezzo d'ambiente** (`amb_*`): dopo la prima importazione, nel `.png.import` si scrive `mipmaps/generate=true` (o
  nell'editor, scheda *Importazione*: *Mipmaps → Generate*, poi *Reimporta*). `strumenti/test-game` nomina chi non le ha.
- **Moduli e tinta**: la scena `visual` ha per radice `ModularRig` e il corpo nel figlio `Model`. Nell'ispettore *Modules*
  è l'elenco socket → modulo e *Tint* la mappa dei colori; mentre si gioca `Mount("socket_cappello", modulo)` cambia un
  modulo. Nell'editor si vedono lanciando la scena, non mentre la si modifica. Un esempio è `gioco/test/rig_campione.tscn`.
- **Animazioni**: quelle comuni a tutti i personaggi sono in `base_animazioni.bbmodel`, coi nomi `idle`, `walk`, `run`, `walk_left`,
  `walk_right`, `attack` (con un'arma), `guard`, `jab_right`, `jab_left` (a mani nude) e `death`. Cambiate lì e rilanciato `strumenti/import`, il gioco usa le nuove: la lunghezza del passo la
  misura da sé. Quanto si girano le gambe, i passaggi e il ritmo si regolano in
  `gioco/scenes/gameplay/character_animator.tscn`, anche dall'ispettore.
- **Emissivo**: le facce con una texture `…_emissivo.png` fanno luce da sé.
- **Prima di ogni commit** che tocca quella cartella, e dopo ogni salvataggio in Blockbench (col file chiuso, se no
  Blockbench lo riscrive): `strumenti/verifica_modelli --correggi`. Riporta i `.bbmodel` alla forma del repository
  (toglie la texture incorporata, i percorsi e lo stato dell'editor; non tocca geometria, nomi né PNG) e poi controlla
  tutta la cartella: una riga per problema, `file: elemento: motivo`, e codice diverso da 0 se ce n'è uno. Senza
  `--correggi` controlla soltanto; coi percorsi di uno o più file guarda solo quelli. Non usa Godot. Le stesse regole
  girano in `strumenti/test-core`.
- **Un colore nuovo** in una texture si aggiunge prima a `gioco/asset/modelli/tavolozza.json`, con un nome.
- **Un vestito o una capigliatura nuova** (`abito_<parte>_<nome>`): la guida, passo per passo, è in `docs/ARCHITETTURA.md` §7.4,
  «I vestiti e l'aspetto». Non serve codice.

## Avviare il gioco dall'editor

1. Apri l'editor di Godot 4.8 .NET (`Godot_v4.8-stable_mono_win64.exe`).
2. Nel gestore dei progetti: *Importa* → scegli `gioco/project.godot`.
3. Al primo avvio compila il C#: pulsante **Build** (il martello) in alto a destra.
4. Premi **F5** (*Esegui progetto*): si apre il **menu principale** (T-007). «Nuova partita» chiede prima
   il **nome della partita** (con un nome proposto) e poi apre la **creazione del personaggio** (T-013, SNZ-195) a tutto schermo:
   il nome del personaggio e le schede Razza e job, Corpo e viso, Capelli, Vestiti (LB e RB, o Q ed E, cambiano scheda), coi
   riquadri di razze e job dei registri di `gioco/dati/` e i colori in campioni (la classe non si sceglie: la run la prende all'altare, SNZ-352); «Indietro» torna al nome della partita; «Crea» salva la partita (che poi compare in «Continua» e
   in «Ospita») e porta al **campo base** (SNZ-24), di giorno, in terza persona da sopra la spalla. Vicino ai lotti si legge «Lotto libero»;
   dal portone in fondo alla strada, con **E**, si va in città, e dal suo passaggio a sud si torna. Ognuno viaggia per conto suo.
   La **scena di prova** (`gioco/scenes/world/test_play.tscn`), di cui parlano i punti qui sotto, si apre per le partite nuove coi comandi di prova
   e `--scena-di-prova` dopo `--`; una partita salvata lì si riapre lì coi comandi di prova, e senza comincia dal campo base. «Ospita» e «Unisciti» aprono una partita agli amici o
   entrano in quella di un amico (sotto, «Giocare in rete»); «Esci» o la chiusura della finestra
   terminano il gioco. I nomi si scrivono con la tastiera: col solo controller il campo si
   raggiunge, ma non c'è ancora una tastiera a schermo.
   **I comandi della vista** (T-067): il **mouse** (o la **levetta destra**) gira la camera, e il corpo guarda
   sempre verso il mirino; **WASD** (o la **levetta sinistra**) cammina rispetto a dove si guarda; tenendo premuto **Maiusc** (o la
   **levetta sinistra**, come pulsante) si **corre** (SNZ-111), ma non all'indietro né mentre si colpisce; **Ctrl** (o la
   **levetta destra**, come pulsante) fa **accovacciare** e, premuto ancora, rialzare (SNZ-112): si passa sotto gli ostacoli
   bassi, dove non ci si può rialzare, e correre rialza; lo stesso tasto **mentre si corre** fa **scivolare** per 4,5 m (SNZ-119): tenendolo
   premuto si finisce accovacciati; **Spazio** (o il **pulsante in basso** del controller: A, croce) fa **saltare** (SNZ-118), di circa 1,1 m e più
   lontano correndo; **Q** (o il **pulsante a destra** del controller: B, cerchio) fa **scattare** di circa 4 m dove ci si muove, anche a mezz'aria una
   volta per salto (SNZ-113),
   e all'inizio i colpi si schivano; **Tab** (o il
   **dorsale sinistro**) cambia spalla; tenendo premuto **V** (o la **croce direzionale a sinistra**) la camera
   gira attorno al personaggio e lo mostra in viso, e al rilascio torna com'era: intanto il mirino non c'è, ma si
   colpisce lo stesso, davanti al personaggio. In partita il puntatore è
   del gioco; col menu in partita o l'inventario aperti, e quando la finestra perde il fuoco, è libero.
   **Esc** (o **Start**) apre il **menu in partita** (SNZ-93): Riprendi, Opzioni, Codice d'invito (solo chi ospita),
   Torna al menu principale, Esci dal gioco. Esc, Start, **B** o «Riprendi» lo chiudono; se è aperta un'altra schermata,
   Esc e Start chiudono quella. In «Nuova partita» e «Continua» il gioco si ferma finché il menu è aperto; in una
   partita ospitata o unita no. Uscendo, anche con la X della finestra, la partita si salva; a chi ospita con
   qualcuno collegato il menu chiede conferma, la X no. Nelle **Opzioni**, dal menu principale o da quello in
   partita: sensibilità del mouse e della levetta, asse verticale invertito, spalla di partenza.
   In fondo, **«Grafica»** (SNZ-96): livello Bassa, Media o Alta, oppure le singole voci (schermo intero, sincronia
   verticale, limite di fotogrammi, risoluzione della scena 3D, ombre, antialiasing, distanza visibile), e allora il livello
   diventa «Personalizzata». Vale subito, anche in partita, e solo per quel PC. Al primo avvio il gioco sceglie da sé:
   Media con una scheda video dedicata, Bassa con ogni altra. **«Mostra prestazioni»** mostra i fotogrammi al secondo in
   alto a destra, anche nel gioco esportato; con la sincronia verticale accesa non superano quelli del monitor. I
   valori dei livelli stanno in `gioco/dati/grafica.json`.
   Nella scena di prova, davanti a destra di dove si comincia, ci sono una **stanza** e un **corridoio** di 2 m col soffitto
   (`gioco/scenes/world/test_interior.tscn`), per provare la camera contro i muri. Dietro a sinistra ci sono una **scala** e un
   **soppalco** (SNZ-110, `gioco/scenes/world/test_loft.tscn`): si sale e si scende camminando, e dal lato in cui la ringhiera
   manca si cade, senza danni. Chi cade più in basso di `death.voidDepth` (30 m) sotto il luogo, per esempio dove un aggiornamento ha tolto il
   pavimento, torna accanto al suo letto del campo base (SNZ-114), con inventario, vita ed esperienza com'erano.
5. Nella scena di prova, con una partita creata o ripresa da «Continua», **I** (o **Back** del
   controller) apre e chiude l'**inventario** del personaggio (T-015): posti e pile, arma e armatura,
   gli oggetti lasciati a terra. L'inventario è una griglia di 8 × 5 celle (SNZ-198), qui ancora mostrata come una lista di celle in ordine
   di lettura: un oggetto più grande di una cella (la spada 1×2, l'arco 2×1, l'armatura 2×2) sta nella sua prima cella, e le altre che copre
   dicono «… (continua)». Si sceglie un posto e poi «Indossa» o «Lascia a terra»; si preme l'arma
   o l'armatura per toglierla e una pila a terra per raccoglierla. **«Riempi (prova)»** è un comando di
   prova che c'è solo dall'editor (build di debug), non nel gioco esportato: riempie i posti con ogni
   oggetto di `oggetti.json`, per vedere «Inventario pieno» e «Non adatta alla tua classe». Ogni cambio
   si salva nella partita; gli oggetti a terra della scena di prova invece non si salvano. Vicino al corpo di
   chi è morto (SNZ-43), l'invito dice «Fruga il corpo di …» ed E apre l'inventario sulla sua lista: si preme
   una pila per prenderla o «Prendi tutto», nei limiti dei posti; svuotato, il corpo sparisce. Accanto a una pila
   a terra l'invito dice «Raccogli …» ed E la raccoglie.
6. Nella scena di prova si combatte (T-018): **clic sinistro** (o **grilletto destro** del controller)
   è l'attacco base, verso ciò che sta sotto il **mirino**; **R** (o **croce in su**) beve una pozione di cura,
   se ce n'è una e la vita non è piena; **X** (o **croce in giù**) estrae e ripone le armi della classe, che da sole si estraggono solo
   combattendo e si ripongono dopo 8 s; con la spada, continuando a colpire i colpi sono tre, diversi, in fila. Il guerriero, tenendo il **tasto destro** (o il **grilletto sinistro**), alza lo scudo (SNZ-190): va più piano, e i colpi da davanti fanno meno danno e consumano la sua resistenza, finita la quale lo scudo si abbassa; alzato appena prima del colpo è una parata perfetta: nessun danno, il nemico barcolla e il colpo subito dopo fa più danno. Per le altre classi il tasto destro non fa niente. L'arciere tira (SNZ-20): tenendo premuto l'attacco mira, con la camera accanto al busto, e tende la corda; rilasciandolo la freccia parte verso il mirino, cade per il suo peso e si pianta dove arriva, e se tocca un nemico gli toglie vita. In basso a sinistra l'HUD mostra la vita e le pozioni. Con
   l'inventario aperto non si attacca e non si beve. Solo dall'editor (build di debug), o col parametro
   `--debug-commands` dopo `--`, ci sono i comandi di prova: il **nemico di prova** (un manichino verde
   che muore e sparisce, e dà esperienza), **F9** (un nemico ucciso sul posto) e **F10** (il nemico di prova
   colpisce il personaggio, e in rete quelli di tutti, per vedere il segnale del colpo subito) e **F11** (una riga con fotogrammi al
   secondo, chiamate di disegno e primitive, e il giorno e l'ora). **F5** fa passare **un'ora di gioco** (SNZ-23), per guardare
   la notte: una partita nuova comincia alle 7, quindi la si vede premendolo 14 volte, e altre 10 riportano al mattino. Vale solo
   per chi decide il tempo, cioè da soli o da ospite, e chi è collegato lo vede subito; su un client non fa niente; lo spostamento resta nella partita salvata. Nel gioco normale l'ora e il giorno non si leggono mai: il tempo si capisce dalla luce, che cambia solo all'aperto (nel dungeon no) coi
   valori di `gioco/dati/luce.json`. **F4** accende e spegne la prima persona dentro gli edifici (SNZ-161), che di suo è accesa (la persona, 15/12/2026). **F2** fa fare al personaggio l'espressione dopo, e ricomincia dalla prima, e **F3** lo fa parlare
   per tre secondi guardando a sinistra, poi a destra, poi avanti (SNZ-147): per guardarlo in faccia da vicino si tiene premuto **V**; in rete lo vedono tutti; finché non si torna con **F2** all'espressione neutra, quella scelta copre le facce delle azioni (SNZ-152). **G** fa comparire **i nemici** (SNZ-21): un goblin, un goblin veterano, una Larva di Pozzo e un Ragno di Lume (SNZ-175), 9 m davanti al personaggio e girati dall'altra parte; il primo fa la
   pattuglia. Non vedono alle spalle: ci si avvicina camminando, o meglio accovacciati, senza farsi sentire; correndo, scattando, atterrando da un salto o
   colpendo qualcosa si fanno sentire (meno dietro un muro), si girano, vanno a vedere e, se vedono il personaggio, lo inseguono e avvisano l'altro. Da vicino
   alzano l'arma e colpiscono; con la spada o con l'arco si uccidono, e lasciano a terra monete e a volte una pozione o del minerale. Allontanandosi molto
   rinunciano e tornano al loro posto. In rete li fa comparire chi ospita, e li vedono tutti. **B** fa comparire davanti al personaggio il **Re dei Lumi** (SNZ-5), che fa da solo il giro delle sue mosse, col nome in alto a sinistra, e premuto di nuovo lo toglie: non combatte, e lo vede solo chi preme. **F8** accende per due secondi il segno «sta per colpire» del nemico di
   prova, che si vede solo se lui è fuori dallo schermo. Nel gioco esportato non ci sono.
   **I luoghi campione** (SNZ-6): **F7** porta nell'angolo del campo base e **F6** nella stanza del dungeon, per giudicare
   lo stile dei pezzi d'ambiente; non sono i luoghi veri. Dal campo, il sentiero dietro a chi arriva porta a una piazza con
   le botteghe del fabbro e dell'erborista, la Fucina, il Laboratorio e una casa, in cui si entra, il portale e i nodi; in fondo alla piazza, a sinistra della casa, c'è un passaggio di pietra alto 1,6 m, per
   provare ad accovacciarsi (SNZ-112) e a passarci sotto scivolando (SNZ-119). **F12** salva nella cartella dei salvataggi la foto dello schermo
   e un resoconto (`foto-….png` e `.txt`). Campo, piazza e dungeon sono i file di
   `gioco/livelli/prova/`, gli edifici quelli di `gioco/livelli/edifici/` (`docs/ARCHITETTURA.md` §7.5); edifici e piazza li scrive `prova/genera_campioni.py`. **In gruppo** (SNZ-130) F7 e F6 li ha chi ospita, e portano tutti: ognuno arriva al suo posto accanto all'inizio, col luogo costruito, e chi entra dopo o rientra arriva dove sta il gruppo; chi si è unito e li preme legge «In gruppo i luoghi di prova li sceglie chi ospita». I pezzi sono disegnati da `prova/genera_ambienti.py`, `prova/genera_edifici.py`, `prova/genera_arredi.py`, `prova/genera_mestieri.py` e `prova/genera_cucina.py` (l'ordine è in `gioco/asset/ELENCO.md`). Chi riprende senza i comandi di prova una partita lasciata lì ricomincia dal punto d'inizio.
   **Il campo base** (SNZ-24) è `gioco/livelli/campo/campo_base.livello`: la partita comincia lì; con `--luogo=campo_base`, come qui sotto, si guarda da solo, senza lotti né viaggi.
   **La conca di prova** (SNZ-136), `--luogo=conca_campione`: i pezzi di montagna, la cascata, il laghetto e il fuoco da campo montati, per girarci. La scrive `prova/genera_conca.py`.
   **La grotta di prova** (SNZ-136), `--luogo=grotta_campione`: le stanze scavate nella roccia della casa comune, con la sorgente calda e l'uscita sul laghetto. La scrive `prova/genera_grotta.py`.
   **Le gallerie dei temi del dungeon** (SNZ-38, proposta), `--luogo=galleria_roccia_campione` e `--luogo=galleria_cera_campione`: una stanza media di «Roccia viva» e una di «Cera», coi pezzi della grotta. Le scrive `prova/genera_gallerie.py`.
   **Le stanze del primo dungeon** (SNZ-38), in `gioco/livelli/stanze/roccia_viva/` (`rv_…`, piani 1-5) e `cera/` (`cr_…`, piani 6-10), coi loro `gruppo.json`: per esempio `--luogo=rv_caverna`, `--luogo=cr_trono_dei_lumi` (l'arena del boss); le varianti d'arredo sono in `varianti/`, `--luogo=rv_caverna_v1`. Le scrive `prova/genera_stanze_dungeon.py`; `prova/controlla_gruppi.py` valida i gruppi e `prova/controlla_soffitti.py` cerca le fessure nel soffitto. Le zone segrete (SNZ-226) sono `rv_tana_radici`, `rv_fenditura`, `cr_cappella_colata` e `cr_cripta_nascosta`; `prova/controlla_segreti.py` prova che il premio si raggiunge solo dal passaggio nascosto. Le stanze di Roccia viva hanno brecce nel bordo, gallerie laterali coi cunicoli da passare accovacciati e i nidi (SNZ-242): `prova/controlla_cunicoli.py` prova che nei cunicoli in piedi non si passa e accovacciati sì, il controllo dei luoghi (`LevelCheck`) cammina anche accovacciato e conosce `cunicolo_dritto` e `cunicolo_curva` (SNZ-249, `--luogo=cunicolo_campione`), e `prova/pianta_stanze.py <cartella> <file.livello>…` disegna le piante in PNG.
   **Le tipologie delle stanze** (SNZ-169), `--luogo=tipologie_campione`: per ogni tipologia di `gioco/dati/tipologie_stanze.json` la stanza più piccola e la più grande, col corridoio, la porta e il cartello sul pavimento (tipologia, lato, corridoio, soffitto); i nemici li porta **G**. La scrive `prova/genera_tipologie.py` dai dati: dopo una scelta delle misure si rilancia.
   **Un luogo qualsiasi da provare** (SNZ-131): coi comandi di prova, `--luogo=<nome>` dopo `--` apre il luogo, la stanza o
   l'edificio di `gioco/livelli/` con quel nome (quello della riga `nome`, senza cartella né `.livello`) quando si entra
   nella scena di prova con «Nuova partita» o «Continua», e ci porta il personaggio: al marcatore `inizio` o, se manca
   (gli edifici), nel punto calpestabile più basso e più vicino al mezzo. Ha l'ambiente e la luce del luogo (un edificio
   tiene quelli della scena di prova), e **F11** mostra la riga di misura. Per esempio, dalla radice del repository:
   `& $env:SANZEN_GODOT --path gioco -- --debug-commands --luogo=casa`; col gioco esportato,
   `build\windows\Sanzen.exe -- --debug-commands --luogo=casa`; dall'editor, che ha già i comandi di prova, in
   *Impostazioni del progetto → Editor → Run → Main Run Args* (`editor/run/main_run_args`): `-- --luogo=casa`. Un nome che non c'è
   scrive nel registro quali ci sono, e si resta dov'era il personaggio. Vale solo per chi gioca da solo, e senza i
   comandi di prova non fa niente; chi esce da lì e riprende senza il parametro ricomincia dal punto d'inizio.
   **La console dei comandi di prova** (SNZ-213): coi comandi di prova, il tasto sotto **Esc** (a sinistra dell'1: sulla tastiera
   italiana è **\\**, su quella spagnola **º**, su quella americana il backtick), o **\\** dove sta altrove, apre in basso una riga in cui si
   scrive un comando; **Invio** lo esegue, **Esc** (o di nuovo il tasto) chiude, **freccia su** e **giù** richiamano i comandi di prima e
   **Tab** completa il nome (del comando, del luogo, della specie o dell'oggetto; se le scelte sono più d'una le elenca). Mentre è aperta
   il personaggio sta fermo. Un errore si legge lì («Luogo sconosciuto: …»), in italiano o in inglese. I comandi:

   | Comando | Che cosa fa |
   |---|---|
   | `vai ‹luogo›` | porta nel luogo, nella stanza o nell'edificio con quel nome: uno qualsiasi dei `.livello` di `gioco/livelli/` e delle sue cartelle, letti all'avvio (anche quelli aggiunti dopo); come `--luogo=` qui sotto, ma anche in gruppo |
   | `nemico ‹specie› [quanti]` | fa nascere davanti al personaggio, girati verso di lui, i nemici di una specie di `gioco/dati/specie.json` (il primo stadio); `quanti` da 1 a 99, di base 1 |
   | `dai ‹oggetto› [quanti]` | mette nell'inventario gli oggetti di `gioco/dati/oggetti.json` (con l'identificatore, come `healing_potion`); ciò che non entra non c'è |
   | `ora ‹hh:mm›` | porta l'orologio della partita a quell'ora del giorno in corso |
   | `giorno ‹n›` | porta la partita al giorno `n`, alla stessa ora |
   | `vita piena` | rende tutta la vita (non a chi è KO o morto: lì valgono la rianimazione e la rinascita) |
   | `aiuto` | elenca i comandi, con una riga di spiegazione |

   **In gruppo** i comandi li esegue chi ospita, come gli altri gesti, e li vedono tutti: `vai` porta tutti nel luogo, ognuno al suo
   posto; `ora` e `giorno` cambiano il tempo per tutti; `nemico`, `dai` e `vita piena` valgono per chi li ha scritti. Un client li può
   chiedere solo se è entrato coi comandi di prova, e se li ha anche chi ospita: se no l'ospite risponde «L'ospite non esegue i comandi
   di prova di chi non li ha accesi». I comandi stanno in una tabella sola, in `gioco/src/World/DebugCommands.cs`: aggiungerne uno vuol
   dire una riga e una funzione. Sostituiranno a poco a poco i tasti F di prova qui sopra.
   **I segni** (SNZ-94): sopra un compagno inquadrato ci sono il nome e la barra della vita, anche dietro un muro; se è
   fuori dallo schermo, sul bordo dalla sua parte c'è un cerchio con la punta, col nome e i metri. Un colpo subito mostra
   per un secondo un arco attorno al mirino dalla parte da cui arriva: alle spalle sono due archi larghi. Un triangolo con
   l'esclamativo è qualcuno che sta per colpire da fuori schermo.
   Coi comandi di prova e una cartella data con `--saves-dir=<cartella>` la scena scrive anche il **registro dei
   fotogrammi lenti** (SNZ-105), `fotogrammi-lenti.txt` in quella cartella: una riga per ogni fotogramma oltre 25 ms.
7. In una partita ospitata o unita (T-011) ognuno gioca il **suo** personaggio: l'ospite il suo, con
   «Entra in partita»; chi si unisce per la prima volta lo crea con la schermata che compare sopra la scena
   (solo il nome, la razza, la classe e il job: la partita c'è già; «Esci dalla partita» torna al menu), le
   volte dopo ritrova il suo, con livello e inventario, **nell'ultimo punto in cui era**. Vale per tutti,
   anche per l'ospite e per chi gioca da solo con «Continua»: il punto si salva uscendo o chiudendo la
   finestra. Solo il personaggio nuovo comincia al **campo base**. Il personaggio di chi si unisce è salvato dall'ospite, nella sua partita: quando esce
   (e a ogni cambio) com'è e dove l'ha lasciato. Con lo stesso `memberId` (le impostazioni di un altro PC
   copiate) non si entra mentre quel membro gioca: «Questo membro è già in partita». Se l'ospite chiude, gli
   altri tornano al menu con «L'ospite ha lasciato la partita». **Il combattimento lo decide l'ospite**
   (SNZ-92): chi si unisce vede subito il suo gesto, e la vita di tutti, le morti, l'esperienza e le pozioni
   cambiano quando lo dice l'ospite. Degli altri si vedono i colpi, coi pugni o con l'arma, e la caduta. Nessuno ferisce un compagno, e un muro in mezzo ferma il colpo (SNZ-101). Il nemico di prova è uno solo per tutti: lo mette
   l'ospite, se i suoi comandi di prova sono accesi, e F9 e F10 funzionano solo da lui. Si gioca insieme solo con la
   stessa versione (`protocolVersion` 26): se no, «Versione diversa». **La Fucina** (SNZ-27): chi ha il job Fabbro
   lavora le ricette all'incudine (tasto E, «Lavora: Fucina»), da soli con `--luogo=fucina` e in gruppo con F7, nella piazza campione;
   decide l'ospite, anche per chi si è unito.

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
3. avvia l'eseguibile esportato in modalità headless, per qualche frame, e controlla che apra il
   menu principale e termini con codice 0.

Per giocare su un altro PC si copia **l'intera cartella** `build/windows/` e si avvia `Sanzen.exe`.
Esce con codice 0 se tutto è riuscito; i dettagli sono in `build/log/build*.log` e `build/log/avvio*.log`.

## Altri comandi (`strumenti/`)

Tutti lanciano Godot solo con `--headless`, leggono `SANZEN_GODOT`, scrivono l'uscita lunga in
`build/log/` ed escono col codice dell'esito. Si lanciano come `build` (`.ps1` da PowerShell, `.sh`
da Git Bash).

| Script | Che cosa fa |
|---|---|
| `build` | esportazione Windows in `build/windows/` e avvio di controllo headless |
| `pacchetto-server` | il pacchetto del server dedicato per Linux x86_64 (SNZ-293): esportazione col preset **Linux**, poi `build/server/Sanzen-server-<versione>/` e il suo `.tar.gz` da una lista chiusa (il gioco e i file di `server/`, con `SHA256SUMS`), coi controlli di `docs/proposte/SERVER_DEDICATO_SICUREZZA.md` §4.8. Senza rete: il .NET per linux-x64 dev'essere già nella cache di NuGet (scaricarlo è un gesto della persona). `-Esportazione <cartella>` usa un'esportazione già fatta. Le istruzioni per la persona sono in `server/ISTRUZIONI.md` |
| `import` | compilazione C# del gioco e importazione headless del progetto; fallisce se il motore scrive errori. Va lanciato dopo ogni `.tscn` modificato a mano |
| `test-core` | test di livello 1: `dotnet test` su `core/Sanzen.Core.Tests` |
| `test-relay` | test di livello 1 del relay: `dotnet test` su `relay/Sanzen.Relay.Tests` (i socket veri solo su `127.0.0.1`, porte 49950-49984) |
| `test-game` | test di livello 2: importazione, poi `gioco/test/smoke_test.tscn` nel motore headless (scena principale, dati sbagliati che fermano l'avvio, scene d'aspetto citate dai dati, modelli e corpo base, menu, menu in partita, Ospita e Unisciti sul loopback con `-PortaRete`, default 47472-47474) |
| `test-incastri` | test di livello 2, lungo (una mezz'ora): nei luoghi campione il personaggio cammina, salta e scatta contro gli arredi, nei posti in cui si era incastrato e a caso coi semi dati, e non deve restare incastrato né essere respinto dall'ospite. Una parte breve sta in `test-game` |
| `format` | `dotnet format --verify-no-changes` sulla soluzione (`-Correggi` per applicare) |
| `verifica_modelli` | controllo dei modelli e delle texture prima del commit (sopra, «Modelli»); `--correggi` li riporta alla forma del repository. Non usa Godot |
| `icone` | le icone degli oggetti dai loro modelli (SNZ-199, `docs/ARCHITETTURA.md` §7.4): `gioco/asset/icone/<id>.png`, 64 px per cella, e il foglio con tutte in `build/da-guardare/icone/foglio.png`. Va rilanciato dopo un modello o un oggetto cambiato, poi `import`; un oggetto senza `model` in `oggetti.json` ha l'icona di ripiego. Non usa Godot |
| `test-net` | test di livello 3, la prova tecnica della rete (T-059): un ospite e quattro client headless su `127.0.0.1` |
| `test-sessione` | test di livello 3 di T-009: otto copie headless del gioco su `127.0.0.1` che ospitano ed entrano dal menu (sotto) |
| `test-sync` | test di livello 3 di T-010: quattro copie headless del gioco su `127.0.0.1` che giocano insieme coi bot e confrontano lo stato (sotto) |
| `test-membri` | test di livello 3 di T-011: un ospite e due client headless su `127.0.0.1` che entrano, creano il personaggio, escono, rientrano e restano senza ospite (sotto) |
| `test-oggetti` | test di livello 3 degli oggetti in rete: un ospite e due client headless su `127.0.0.1` che lasciano a terra, raccolgono, si danno oggetti e cadono a metà (sotto) |
| `test-tempo` | test di livello 3 dell'ora uguale per tutti (SNZ-23): un ospite e due client headless su `127.0.0.1`, uno con ritardo e perdite, e un giorno di gioco intero (sotto) |
| `test-gruppo` | test di livello 3 di SNZ-130: un ospite e due client headless su `127.0.0.1`; F7 e F6 dell'ospite portano tutti nel campo e nel dungeon campione (sotto) |
| `test-console` | test di livello 3 di SNZ-213: un ospite e due client headless su `127.0.0.1`; i comandi della console passano dall'ospite, e chi non ha i comandi di prova è rifiutato (sotto) |
| `test-costruire` | test di livello 3 di SNZ-26: un ospite e un client headless su `127.0.0.1`; il client costruisce la Fucina su un lotto del campo base, decide l'ospite, e rientrando la ritrova (sotto) |
| `test-interfaccia` | test di livello 2 di SNZ-75: il tema «Forgia» è quello del progetto, lo schermo di base è 1920×1080, le scene non ritoccano colori né caratteri, e su ogni schermata di oggi i testi sono da 24 px in su, niente esce dallo schermo a 1280×720, 1920×1080 e 2560×1440 e il focus del controller è color brace. Con `-Catture` salva le catture in `build/da-guardare/forgia/` |
| `test-combattimento` | test di livello 3 del combattimento deciso dall'ospite: un ospite e tre client headless su `127.0.0.1`, con la rete rallentata di 150 ms (sotto) |

### La prova di rete (`test-net`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-net.ps1
```

oppure `./strumenti/test-net.sh`. Senza finestre, sulla stessa macchina e solo sul loopback
(`127.0.0.1`), avvia `gioco/test/rete/net_probe.tscn` in cinque processi headless:

- l'**ospite**, che tenta l'apertura della porta col router (di default un router *finto* che
  fallisce: la prova non parla col router di casa), scrive il codice d'invito e conduce la prova;
- **c1**, che si collega col solo codice d'invito e sta nel luogo A;
- **c2**, che si collega con l'indirizzo `127.0.0.1:porta` scritto a mano e sta nel luogo B;
- **c3** con un `protocolVersion` diverso (atteso «Versione diversa») e **c4** con un `contentHash`
  diverso (atteso «Dati di gioco diversi»).

L'ospite controlla i 2 giocatori collegati, i rifiuti, le entità di ogni luogo che arrivano solo ai
client di quel luogo (nascita, posizione, sparizione, cambio di luogo di c2 da B ad A) e misura
l'andata e ritorno con ogni client (media, massimo, minimo). Esce con 0 se l'ospite e ogni client
chiudono con l'esito atteso; le righe `[test-net]` compaiono a schermo, l'esito dell'ospite è in
`build/prove-rete/esito.txt`, i log in `build/log/test-net-*.log`.

Parametri: `-Porta` (default 47450, mai la 27450 del gioco; i client usano le quattro seguenti),
`-Upnp finto-ko|finto-ok|vero`, `-Scambi` (default 120), `-Fps` (default 60), `-Cartella`,
`-TimeoutSec` (default 120), `-SenzaImport`. **`-Upnp vero` lo usa solo la persona**: parla col
router di casa, apre la porta UDP e la toglie a fine prova. L'esito della prova è in
`docs/prove/T-059-rete.md`.

### La prova della sessione (`test-sessione`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-sessione.ps1
```

oppure `./strumenti/test-sessione.sh`. Senza finestre e solo sul loopback avvia otto copie del gioco
(`gioco/test/rete/session_probe.tscn`, che usa la scena principale e il menu veri), ognuna con la sua
cartella dei salvataggi e quindi il suo `memberId`: l'**ospite** apre da «Ospita» una partita salvata
(router finto che fallisce: deve dirlo e mostrare la guida); **c1** entra col solo codice d'invito,
**c2** con `127.0.0.1:porta` scritto a mano e una copia identica dei dati, **c3** con la sola tabella
dei testi cambiata; a partita piena **c4** ha un solo valore diverso in `gioco/dati/`
(`parametri.json`, `player.maxHealth`) e resta nel menu con «Dati di gioco diversi», **c5** (versione
del gioco) e **c6** (`protocolVersion` 5, quello di prima) con «Versione diversa», **c7** (il quinto giocatore) con
«Partita piena». L'ospite controlla giocatori, rifiuti e salvataggio invariato; lo script controlla
che i `memberId` di `settings.json` siano arrivati all'ospite e che l'impronta dei dati di c3 sia
quella dell'ospite. Parametri: `-Porta` (default 47460; i client usano le sette seguenti),
`-Cartella` (default `build/prove-sessione`, si svuota a ogni corsa), `-TimeoutSec` (default 150),
`-SenzaImport`. Log in `build/log/test-sessione-*.log`, esito dell'ospite in `<Cartella>/esito.txt`.

### La prova dei membri (`test-membri`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-membri.ps1
```

oppure `./strumenti/test-membri.sh`. Senza finestre e solo sul loopback avvia l'ospite, che apre da
«Ospita» una partita col suo personaggio ed entra a giocare; due client che entrano per la prima volta e
creano il loro personaggio; uno dei due gioca (si muove, sale di livello, riempie l'inventario) ed esce, e
l'ospite controlla che sia salvato come l'ha lasciato e che sia sparito per l'altro; poi rientra con la
stessa cartella (lo stesso `memberId`) e ritrova il suo personaggio nel punto in cui era
uscito, dove lo vedono anche l'ospite e l'altro client (anche l'ospite comincia dal suo ultimo punto, e
chiudendo è salvato dov'è); una copia col suo
`memberId` è rifiutata con «Questo membro è già in partita»; infine l'ospite chiude, salva coi personaggi
di chi è dentro, e i due client tornano al menu con «L'ospite ha lasciato la partita». Chi esce e l'ospite che chiude
passano dal menu in partita, con la sua conferma. Parametri: `-Porta`
(default 47500, i client dalla seguente), `-Cartella` (default `build/prove-membri`), `-TimeoutSec`,
`-SenzaImport`. Log in `build/log/test-membri-*.log`, esito dell'ospite in `<Cartella>/esito.txt`.

### La prova degli oggetti in rete (`test-oggetti`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-oggetti.ps1
```

oppure `./strumenti/test-oggetti.sh`. Senza finestre e solo sul loopback avvia l'ospite e due client
(`gioco/test/rete/items_probe.tscn`, con la scena principale e l'inventario veri, di cui si premono i
pulsanti): un oggetto lasciato a terra lo vedono tutti, anche chi entra dopo; da lontano non si raccoglie; in
due che lo raccolgono insieme lo prende uno solo; «Dai a …» passa la pila una volta sola anche coi rapporti
in ritardo; ciò che non entra resta a chi dà o a terra; chi cade mentre riceve ritrova il dono, chi cade
mentre dà non lo perde né lo duplica. Parametri: `-Porta` (default 52140, i client dalla seguente),
`-Cartella` (default `build/prove-oggetti`, si svuota a ogni corsa), `-TimeoutSec`, `-SenzaImport`,
`-RitardoRapportoMs` (ritarda il rapporto d'inventario di Bruna al passo del posto per due: riproduce un PC
carico; ogni passo che dipende da un cambio d'inventario di un client aspetta che l'**ospite** lo conosca,
mai un ritardo fisso). Log in `build/log/test-oggetti-*.log`.

### La prova del combattimento in rete (`test-combattimento`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-combattimento.ps1
```

oppure `./strumenti/test-combattimento.sh`. Senza finestre e solo sul loopback avvia l'ospite e i client
(`gioco/test/rete/combat_probe.tscn`, con la scena principale vera); due stanno dietro un passacarte UDP che tiene
ogni pacchetto 75 ms per verso. Controlla che il nemico sia uno solo con la stessa vita per tutti; che il gesto parta
subito e la vita scenda dopo; i colpi da fermo, addosso e di lato fino a 90°, camminando, e la tolleranza della
portata; l'ultimo colpo dato in due (cinque volte); i compagni illesi; la pozione, anche cadendo con la risposta in
viaggio; la protezione al rientro in un dungeon; chi entra tardi; i pugni, il colpo con l'arma, la caduta e il ritorno in vita
sulle pedine degli altri; l'arco del colpo e i segni dei compagni con la loro vita; il colpo con V premuto; col menu in partita aperto si è colpiti e si muore; da morti niente spostamenti né scambi di oggetti; le richieste e i rapporti che non devono passare. Poi, in una partita a parte, i nemici (SNZ-21): il client li vede
comparire, muoversi e attaccare (con l'avviso alle spalle), perdere vita solo quando lo dice l'ospite, morire, lasciare il bottino e sparire; spostarli o
farli pensare dal client non cambia niente. In un'altra partita, il KO e la morte (SNZ-203, SNZ-42): un client va KO, chi si
dichiara rianimato da solo è respinto, e un compagno che tiene premuto il tasto d'interazione lo rialza; poi un nemico lo rimette KO, il
tempo finisce e muore: il corpo con le sue cose nasce per tutti dov'è caduto, e dopo `death.respawnSeconds` il client rinasce vuoto accanto a un letto del campo base, col livello di prima.
Poi un altro client svuota il corpo (SNZ-43): da lontano no, accanto una pila e poi tutto, e il corpo sparisce per tutti.
Parametri: `-Porta` (default 52240, usa le diciannove seguenti), `-Ritardo` (default 75, per verso), `-Cartella` (default
`build/prove-combattimento`, si svuota a ogni corsa), `-TimeoutSec`, `-SenzaImport`. Log in
`build/log/test-combattimento-*.log`.

### La prova dell'ora (`test-tempo`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-tempo.ps1
```

oppure `./strumenti/test-tempo.sh`. Senza finestre e solo sul loopback avvia l'ospite, un client dietro una rete con ritardo e
perdite e uno che entra a notte fatta (`gioco/test/rete/time_probe.tscn`, con la scena principale vera). Ognuno segna la sua ora e la
sua luce venti volte al secondo, e alla fine l'ospite le confronta con le sue: al più 1 secondo reale di scarto (1,2 minuti di gioco; 2 secondi appena entrati), la
stessa luce alla stessa ora, mai indietro e senza scatti. Due giri: uno con la durata vera del giorno (F5 sull'ospite e su un
client, messaggi impossibili, la pausa, il mattino dopo) e uno con un giorno di tre minuti, che passa tutto. Dura circa cinque minuti.
Parametri: `-Porta` (default 58020, usa le quattro seguenti), `-Ritardo` (default 100 ms per verso), `-Perdite` (default 10 %),
`-MinutiGiorno` (default 3), `-Giro vero|giorno|tutti`, `-Cartella` (default `build/prove-tempo`, si svuota a ogni corsa), `-TimeoutSec`,
`-SenzaImport`. Log in `build/log/test-tempo-*.log`.

### La prova del gruppo nei luoghi campione (`test-gruppo`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-gruppo.ps1
```

oppure `./strumenti/test-gruppo.sh`. Senza finestre e solo sul loopback (`gioco/test/rete/group_probe.tscn`, con la scena principale vera e
i comandi di prova): l'ospite comincia al campo base vero e preme F7; il primo client arriva nel campo, al suo posto, legge l'avviso
premendo F7, cammina, corre e salta; il secondo entra a partita iniziata e arriva al campo; F6 porta tutti nel dungeon, dove i due client
passano dalla porta della stanza; il secondo esce e rientra, e arriva nel dungeon. Ognuno guarda di avere il luogo costruito, un posto
suo e gli altri in vista; nessuno è riportato indietro. Dura circa due minuti. Parametri: `-Porta` (default 58300, usa le tre
seguenti), `-Cartella` (default `build/prove-gruppo`, si svuota a ogni corsa), `-TimeoutSec` (default 240), `-SenzaImport`. Log in
`build/log/test-gruppo-*.log`.

### La prova della console in rete (`test-console`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-console.ps1
```

oppure `./strumenti/test-console.sh`. Senza finestre e solo sul loopback (`gioco/test/rete/console_probe.tscn`, con la scena principale
vera): l'ospite e il client `prova` hanno i comandi di prova, il client `senza` no. `prova` scrive nella sua console `dai`, `ora` e `vai`
con un luogo di una sottocartella di `gioco/livelli/`: l'oggetto entra nel suo inventario, l'ora cambia anche per lui e l'ospite va nel
luogo e ci porta tutti, anche `senza`. `senza` non ha la console; manda lo stesso una richiesta, e l'ospite la rifiuta e glielo dice.
Parametri: `-Porta` (default 58340, usa le due seguenti), `-Cartella` (default `build/prove-console`, si svuota a ogni corsa),
`-TimeoutSec` (default 240), `-SenzaImport`. Log in `build/log/test-console-*.log`.

### La prova della costruzione in rete (`test-costruire`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-costruire.ps1
```

oppure `./strumenti/test-costruire.sh`. Senza finestre e solo sul loopback (`gioco/test/rete/build_probe.tscn`, con la scena principale
vera e i comandi di prova): l'ospite apre la partita dal campo base vero; il client `cliente` entra, prende monete e minerale con `dai`,
chiede il Laboratorio senza abbastanza (l'ospite rifiuta, niente cambia), poi la Fucina sul lotto `18_38`: l'ospite la costruisce, il costo è
tolto al cliente, tutti e due vedono l'edificio sul lotto e la partita salvata dell'ospite lo porta; la Fucina di nuovo è rifiutata. Poi
`ritorno`, con la cartella di `cliente`, rientra e trova la Fucina e le monete rimaste.
Parametri: `-Porta` (default 58380, usa le due seguenti), `-Cartella` (default `build/prove-costruire`, si svuota a ogni corsa),
`-TimeoutSec` (default 240), `-SenzaImport`. Log in `build/log/test-costruire-*.log`.

### La prova della sincronizzazione (`test-sync`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-sync.ps1
```

oppure `./strumenti/test-sync.sh`. Senza finestre e solo sul loopback avvia quattro copie del gioco
(`gioco/test/rete/sync_probe.tscn`, con la scena principale e la scena di gioco vere): l'**ospite** e
**c1**, **c2**, **c3**, 4 giocatori, ognuno con un bot che preme le azioni di movimento. c3 entra
tardi, dopo che l'ospite ha fatto nascere entità, ne ha tolta una e ha fatto raccogliere un oggetto:
riceve quelle che ci sono e non vede mai quelle già sparite. L'ospite conduce e controlla: ognuno dei 4 si muove e gli altri 3 vedono muoversi la sua pedina **entro mezzo
secondo** (orologio di sistema, con media e massimo nel log); c2 salta di 25 m e l'ospite lo riporta
all'ultima posizione buona; oggetti di prova contesi da più giocatori nello stesso momento li prende
**uno solo** e spariscono per tutti; per `-DurataSec` secondi i bot camminano a caso mentre l'ospite fa
nascere entità di prova che si muovono, le toglie («nemico ucciso»), mette oggetti e li fa contendere,
e **ogni 5 s confronta lo stato di ogni client col suo** (le stesse entità; per ognuna, l'ultimo stato
ricevuto è identico a uno deciso dall'ospite e non più vecchio di 150 ms; chi ha preso ogni oggetto);
alla fine c3 esce e la sua pedina sparisce per tutti. Le entità di prova esistono solo nella prova.
Parametri: `-Porta` (default 47480; i client usano le tre seguenti), `-DurataSec` (default 30, la prova
corta; **la prova lunga del criterio «4 giocatori per 30 minuti» è `-DurataSec 1800`**, facoltativa),
`-Cartella` (default `build/prove-sync`, si svuota), `-TimeoutSec` (default durata + 150),
`-SenzaImport`. Log in `build/log/test-sync-*.log`, esito dell'ospite in `<Cartella>/esito.txt`.

### Gli edifici a quote diverse (`test-quote`)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File strumenti\test-quote.ps1
```

oppure `./strumenti/test-quote.sh`. Senza finestre e senza rete apre il luogo di prova `prova/quote_campione`
(`gioco/test/QuoteCheck.cs`): il personaggio, con l'input simulato, al passo e poi di corsa, sale tre rampe di strada fino al
terrapieno a +3 ed entra nella casa che ci sta, sale la scalinata fino a +6 ed entra nell'altra casa, poi torna a terra. Un ospite
finto guarda ogni stato e non ne deve rifiutare nessuno. Parametri: `-Cartella` (default `build/prove-quote`, si svuota),
`-TimeoutSec` (default 600), `-SenzaImport`. Log in `build/log/test-quote.log`.

La compilazione e i test della libreria delle regole non richiedono l'eseguibile di Godot:

```powershell
dotnet build Sanzen.sln --no-restore
dotnet test core/Sanzen.Core.Tests --no-restore
```

## Giocare in rete (Ospita e Unisciti)

Si gioca da 1 a 4 (T-009). Tutti devono avere **la stessa build del gioco** (la stessa cartella
`build/windows/`): una versione diversa è rifiutata con «Versione diversa», dati di gioco diversi con
«Dati di gioco diversi»; la tabella dei testi invece può essere diversa.

- **Chi ospita**: «Ospita» → sceglie una partita salvata. La partita è aperta: la schermata mostra il
  **codice d'invito** (`SNZ-…`, «Copia» lo mette negli appunti), se il router ha aperto da solo la
  porta UDP **27450** (UPnP), gli indirizzi di questo PC e i giocatori dentro. «Entra in partita» porta
  a giocare, anche da soli; «Chiudi la partita» (o Esc / B) la chiude e toglie la porta dal router.
- **Chi si unisce**: «Unisciti» → incolla il codice d'invito («Incolla» prende gli appunti, comodo col
  controller) o scrive l'indirizzo dell'ospite con la porta, poi «Unisciti». Se l'ospite rifiuta o non
  risponde, si resta nel menu col motivo.
- Alla prima partita ospitata Windows può chiedere il permesso del firewall per `Sanzen.exe`: va
  concesso almeno per le **reti private**, altrimenti gli altri non entrano.

### Giocare con la rete privata virtuale

Se «Ospita» dice che l'apertura automatica della porta non è riuscita (router senza UPnP, UPnP
spento, o connessione dietro CGNAT), il codice d'invito basta solo a chi è nella stessa casa. Per gli
amici di altre case il ripiego gratuito è una **rete privata virtuale** (D-44):

1. Tutti installano lo stesso programma, **Tailscale** o **ZeroTier** (gratuiti per un gruppo di
   amici), ed entrano nella **stessa rete** (in Tailscale: lo stesso account o un invito alla stessa
   rete; in ZeroTier: lo stesso ID di rete, con i membri approvati).
2. Chi ospita apre la partita con «Ospita» e legge il suo **indirizzo virtuale**: lo mostra il
   programma della rete privata virtuale (in Tailscale comincia di solito con `100.`), e compare anche
   fra gli «Indirizzi di questo PC» della schermata.
3. Chi si unisce scrive in «Unisciti» quell'indirizzo seguito da `:27450`, per esempio
   `100.101.102.103:27450` (senza porta vale la 27450), e preme «Unisciti».
4. Se non entra: la rete privata virtuale deve essere accesa su entrambi i PC, e il firewall di
   Windows deve lasciar passare `Sanzen.exe` (punto sopra).
