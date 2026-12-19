# SNZ-368 — nota di consegna (Developer Godot), seconda versione

Ramo `feat/snz-368` (worktree `E:\Documents\Sanzen-wt\snz-368`), non pushato. Rifatta dopo le due indicazioni della persona del
19/12/2026: «mi aspettavo di visionare proprio la bacheca con questi fogli selezionabili» e «per consegnare la quest dobbiamo
parlare con l'npc al bancone della gilda».

## Che cosa c'è

- **La bacheca** (`UI/QuestBoardScreen`): una tavola di sughero in una cornice di legno, coi fogli di pergamena appesi con la
  puntina, un po' storti e di misure diverse (`UI/QuestNote`). Ogni foglio: l'icona del tipo (spada caccia, sacco raccolta,
  scala profondità, corona boss, `UI/QuestKindIcon`), il titolo breve, la difficoltà come sigilli di ceralacca (`UI/QuestSeals`)
  e il timbro «PRESO» (rosso) o «PRONTO» (verde) (`UI/QuestStamp`). Sotto il puntatore o col focus il foglio si alza;
  clic, Invio o A lo staccano e lo portano davanti grande, con descrizione, obiettivo, premio, «Prendi» e «Indietro»;
  Esc o B lo rimettono sulla bacheca, poi chiudono. In alto, piccolo, «Presi 2/3». In basso i tasti disegnati come
  nell'invito di E (`InviteKey`, il simbolo cambia fra tastiera e controller), con una parola sola.
- **La consegna è un dialogo** (sistema SNZ-308): `bancone <x> <strato> <z> <dialogo>` nel `.livello`, nella gilda
  `bancone 15 1 4 guild_clerk`. E: «Parla con la segretaria». Con un incarico pronto la segretaria chiede se hai finito
  qualcosa, e c'è una riga per ogni incarico pronto («Ho finito: La gilda ripara le armi»); scegliendola ringrazia, il premio
  va nello zaino e l'incarico si chiude. Senza incarichi pronti dice che la bacheca è alle sue spalle. In Core: la condizione
  `quest_ready`, il fatto `DialogueFacts.ReadyQuests`, `"turnInNext"` sul nodo e `"atMarker"` sul dialogo (non è un mercante).
  Finché SNZ-369 non porta la figura, il dialogo parte dal marcatore. La schermata del bancone è tolta.
- **Il diario piccolo dell'HUD** com'era.
- Testi it/en in `gioco/testi/testi.csv`; il dialogo in `gioco/dati/dialoghi.json`.

## Come provarlo

Build: `build/windows-bacheca-2/Sanzen.exe` (da `strumenti/build.ps1 -Cartella windows-bacheca-2`).
Avviala con i comandi di prova (`Sanzen.exe -- --debug-commands`), entra in partita, apri la console col tasto sotto Esc e scrivi:

    vai citta_gilda

Alla parete nord, fra le due bacheche: E apre la bacheca. Davanti al bancone di mezzo: E parla con la segretaria. Per avere
subito un incarico pronto: `prendi gather_iron` e `dai iron_ore 8`, poi parla con la segretaria.

Catture in `mockups/proposte/snz-368/`: `bacheca.png`, `foglio.png` (foglio libero in primo piano), `foglio-preso.png`,
`dialogo-segretaria.png`, `hud-diario.png`.

## Prove

- Livello 1: `QuestDeskDialogueTests` (4) visti rossi prima del codice (4/4 falliti: niente `quest_ready`, `turnInNext`,
  `atMarker`, niente `guild_clerk`), poi verdi; il marcatore `bancone` col dialogo in `LevelReaderTests` e
  `GuildMarkersTests`; `LevelLibrary` controlla che il dialogo del bancone ci sia. `test-core` 4033/4033 verdi; `format` verde.
- Livello 2: `test-game -Solo bacheca` verde: 6 fogli, focus sul primo e alzato, il puntatore alza un foglio, frecce e croce
  da un foglio all'altro, Invio lo porta davanti, A prende, timbro «Preso» e «Presi 1/3», Esc lo rimette, Esc chiude, diario
  0/N; al bancone senza incarichi pronti la frase breve e nessuna riga; col conto pieno la riga «Ho finito: …», A consegna,
  le monete del premio nello zaino, la segretaria ringrazia; testi in inglese. Visto rosso con due tagli: i tasti in basso
  scritti a parole invece che disegnati, e il dialogo senza gli incarichi pronti (la riga «Ho finito» mancava).
- `test-interfaccia -Catture` verde (dentro lo schermo, testi ≥ 24 px, focus color brace sui fogli).
- `import` senza errori.
- `test-game` completo non lanciato (ClassOutfitCheck si blocca, SNZ-348).

## Commit

- `e4b4948f`, `2e270d7e` (**merge di `feat/snz-363` a3268d1f**: la gilda della città esiste solo lì), `309cf492`, `111a0778`,
  `d83dcdff`: la prima versione.
- l'ultimo commit del ramo: la bacheca coi fogli e la consegna dal dialogo.

## Note e proposte

- Il dialogo della segretaria mostra ancora l'aiuto scritto di SNZ-308 («Scegli con le frecce o la croce…») e le abilità
  dell'HUD gli passano sopra: vale per tutti i dialoghi, proposta di card per i tasti disegnati e l'HUD nascosto nei dialoghi.
- Toccato in `Net/` solo `MatchQuests.Difficulty` (proprietà in lettura); nessuna RPC.
- Rinunciare a un incarico (§1) non ha ancora una regola in Core: proposta di card.
