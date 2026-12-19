# SNZ-368 — nota di consegna (Developer Godot)

Ramo `feat/snz-368` (worktree `E:\Documents\Sanzen-wt\snz-368`), non pushato.

- `e4b4948f` — la card da sola: marcatori `bacheca` e `bancone` nel `.livello` (`LevelMarkerKind.QuestBoard/QuestDesk`),
  `Rules/Guild/QuestSheet` (che cosa mostrare: libero/preso/pronto/fatto, conto, monete al livello di difficoltà con
  `QuestJournals.CoinsOf`), `GuildInteraction` (E: «Leggi la bacheca», «Parla con la segretaria»), `UI/QuestBoardScreen`
  (tema Forgia, bacheca e bancone, mouse/tastiera/controller), `UI/QuestDiary` (diario piccolo in alto a sinistra, «alla gilda»
  e avviso quando una quest è pronta; nascosto a bacheca aperta come rombo e barre), testi it/en, prova `QuestBoardCheck`.
- `2e270d7e` — **merge di `feat/snz-363` (a3268d1f)**: la gilda della città esiste solo lì. Senza questo merge la bacheca non si
  apre dalla gilda. Se il ramo deve entrare prima di SNZ-363, si prende fino a `e4b4948f` e i due marcatori li mette Q-7.
- `309cf492` — i marcatori nella gilda: `bacheca 6 1 1` e `bancone 15 1 4` in `prova/genera_citta_babilonese_interni.py`,
  `citta_gilda.livello` rigenerato; `GuildMarkersTests`.
- `111a0778` — catture in `mockups/proposte/snz-368/` (bacheca, bancone, hud-diario).

## Come provarlo

Build: `build/windows-bacheca/Sanzen.exe` (da `strumenti/build.ps1 -Cartella windows-bacheca`, verde).
Avviala con i comandi di prova (`Sanzen.exe -- --debug-commands`), entra in partita, apri la console col tasto sotto Esc e scrivi:

    vai citta_gilda

Alla parete nord, fra le due bacheche: E apre la bacheca (6 annunci, «Prendi»). Davanti al bancone di mezzo: E apre il bancone
(«Consegna», acceso solo con la quest pronta). Per arrivare presto a una quest pronta: `prendi <id>` / `dai iron_ore 8` con
`gather_iron`. La segretaria come figura arriva con SNZ-369.

## Prove

- Livello 1: `QuestSheetTests` (6) e `TheBoardAndTheDesk_AreMarkersWithTheirPlace` visti rossi sullo scheletro (7/7 falliti),
  poi verdi; `GuildMarkersTests` (2) rossi sulla gilda di prima, verdi dopo. `test-core` 4029/4029 verdi; `format` verde.
- Livello 2: `test-game -Solo bacheca` rosso senza il collegamento in Main/GameComposition («la scena non ha la schermata
  della bacheca»), verde dopo: E sulla bacheca, focus, freccia giù, Invio, A per prendere, Esc; diario 0/N; al bancone
  «Consegna» spento poi acceso, clic, monete del premio nello zaino; testi in inglese.
- `test-interfaccia -Catture` verde (bacheca, bancone e diario dentro lo schermo, testi ≥ 24 px, focus brace).
- `import` senza errori (dopo il merge la prima importazione dà errori `f.is_null()` sui PNG nuovi, la seconda è pulita).
- `test-game` completo non lanciato (ClassOutfitCheck si blocca, SNZ-348).

## Note

- Toccato in `Net/` solo `MatchQuests.Difficulty` (proprietà in lettura); nessuna RPC.
- Rinunciare a una quest (§1) non ha ancora una regola in Core: proposta di card.
