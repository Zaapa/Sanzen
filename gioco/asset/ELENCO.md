# Elenco degli asset

File → uso (criterio di T-005 e T-006, `docs/ARCHITETTURA.md` §7.1 e §11.6). I modelli voxel stanno in
`gioco/asset/voxel/`; ogni modello è un insieme di parti rigide montate nella scena
`gioco/scenes/visual/<visual>.tscn`, dove `<visual>` è il nome citato dal campo `visual` delle definizioni.

## Scene `visual`

| `visual` | Scena | Parti | Stato |
|---|---|---|---|
| `goblin` | `gioco/scenes/visual/goblin.tscn` | `goblin_gamba` (×2), `goblin_braccio` (×2), `goblin_corpo`, `goblin_testa`, `goblin_clava` | Scena da fare (T-005, dopo T-060); il montaggio di prova è in `prova/montaggi/goblin.montaggio` |
| `goblin_veteran` | `gioco/scenes/visual/goblin_veteran.tscn` | `goblin_gamba` (×2), `goblin_braccio` (×2), `goblin_veteran_corpo`, `goblin_veteran_testa`, `goblin_veteran_spallaccio`, `goblin_veteran_ascia` | Scena da fare (T-005, dopo T-060); il montaggio di prova è in `prova/montaggi/goblin_veteran.montaggio` |

## Modelli voxel (`gioco/asset/voxel/`)

| File | Uso |
|---|---|
| `goblin_gamba.voxt` | Goblin e Goblin Veterano: gamba, montata due volte; pivot all'anca |
| `goblin_braccio.voxt` | Goblin e Goblin Veterano: braccio, montato due volte; pivot alla spalla |
| `goblin_corpo.voxt` | Goblin: busto con perizoma di stracci, cintura e bandoliera; pivot alla base |
| `goblin_testa.voxt` | Goblin: testa con orecchie a punta, occhi gialli e zanne; pivot alla base del collo |
| `goblin_clava.voxt` | Goblin: clava chiodata nella mano destra; pivot all'impugnatura |
| `goblin_veteran_corpo.voxt` | Goblin Veterano: busto con corazza di cuoio, piastre di ferro e stoffa rossa; pivot alla base |
| `goblin_veteran_testa.voxt` | Goblin Veterano: testa con elmo cornuto, cicatrice sull'occhio e pittura di guerra; pivot alla base del collo |
| `goblin_veteran_spallaccio.voxt` | Goblin Veterano: spallaccio di ferro sulla spalla sinistra; pivot sotto il centro |
| `goblin_veteran_ascia.voxt` | Goblin Veterano: ascia nella mano destra; pivot all'impugnatura |
