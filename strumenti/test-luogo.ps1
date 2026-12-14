# strumenti/test-luogo: il luogo da provare dalla riga di comando (SNZ-131), livello 3 dei test.
# Una copia headless del gioco per caso, una dopo l'altra, sulla scena res://test/luogo/luogo_probe.tscn (la scena
# principale vera e "Continua"), coi parametri dopo -- come li scrive la persona: un luogo, il campo base (SNZ-24), una stanza e un edificio;
# un nome che non c'e' (il registro dice quali ci sono e il gioco non si chiude); i comandi di prova spenti; nessun
# parametro; maiuscole, spazi, parametro vuoto o di soli spazi (che la riga di comando di Windows riduce a vuoto), due --luogo, una cartella o l'estensione nel nome; e la ripresa:
# chi chiude nel luogo e riprende senza il parametro (coi comandi di prova accesi o spenti) e' al campo base, e col
# parametro torna nel luogo. Nessuna rete: si gioca da soli.
#
# Parametri:
#   -Cartella    salvataggi e id delle partite di ogni caso (default build/prove-luogo; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo di ogni processo (default 120); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-luogo-<caso>.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 120,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-luogo' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$tutti = @('bottega_erborista', 'bottega_fabbro', 'casa', 'casa_comune', 'fucina', 'laboratorio', 'campo_base', 'campo_campione', 'conca_campione', 'dungeon_campione', 'grotta_campione', 'piazza_campione', 'citta')

# Caso: nome, partita (cartella dei salvataggi condivisa fra i passi della stessa partita), passo, comandi,
# argomenti --luogo, luogo atteso, e il nome che il registro deve dire che non c'e' (o $null).
$casi = @(
    @{ Nome = 'luogo';          Partita = 'luogo';    Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=campo_campione'); Atteso = 'campo_campione' },
    @{ Nome = 'campo-base';     Partita = 'base';     Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=campo_base'); Atteso = 'campo_base' },
    @{ Nome = 'stanza';         Partita = 'stanza';   Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=dungeon_campione'); Atteso = 'dungeon_campione' },
    @{ Nome = 'edificio';       Partita = 'edificio'; Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=casa'); Atteso = 'casa' },
    @{ Nome = 'piazza';         Partita = 'piazza';   Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=piazza_campione'); Atteso = 'piazza_campione' },
    @{ Nome = 'conca';          Partita = 'conca';    Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=conca_campione'); Atteso = 'conca_campione' },
    @{ Nome = 'grotta';         Partita = 'grotta';   Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=grotta_campione'); Atteso = 'grotta_campione' },
    @{ Nome = 'citta';          Partita = 'citta';    Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=citta'); Atteso = 'citta' },
    @{ Nome = 'sconosciuto';    Partita = 'sc';       Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=castello'); Atteso = 'nessuno'; Sconosciuto = 'castello' },
    @{ Nome = 'senza-comandi';  Partita = 'sp';       Passo = 'prima';     Comandi = 'no'; Luogo = @('--luogo=casa'); Atteso = 'nessuno' },
    @{ Nome = 'senza-parametro'; Partita = 'np';      Passo = 'prima';     Comandi = 'si'; Luogo = @(); Atteso = 'nessuno' },
    @{ Nome = 'maiuscole';      Partita = 'mai';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=Casa'); Atteso = 'nessuno'; Sconosciuto = 'Casa' },
    @{ Nome = 'spazi';          Partita = 'spa';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo= casa '); Atteso = 'casa' },
    @{ Nome = 'vuoto';          Partita = 'vuo';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo='); Atteso = 'nessuno' },
    @{ Nome = 'solo-spazi';     Partita = 'sos';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=   '); Atteso = 'nessuno' },
    @{ Nome = 'senza-uguale';   Partita = 'su';       Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo', 'casa'); Atteso = 'nessuno' },
    @{ Nome = 'due-luoghi';     Partita = 'due';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=casa', '--luogo=fucina'); Atteso = 'fucina' },
    @{ Nome = 'cartella';       Partita = 'car';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=edifici/casa'); Atteso = 'nessuno'; Sconosciuto = 'edifici/casa' },
    @{ Nome = 'estensione';     Partita = 'est';      Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=casa.livello'); Atteso = 'nessuno'; Sconosciuto = 'casa.livello' },
    # La ripresa: si chiude nel luogo, si riprende senza il parametro, poi col parametro, poi senza comandi di prova.
    @{ Nome = 'ripresa-1-nel-luogo';       Partita = 'rip'; Passo = 'prima';     Comandi = 'si'; Luogo = @('--luogo=dungeon_campione'); Atteso = 'dungeon_campione' },
    @{ Nome = 'ripresa-2-senza-parametro'; Partita = 'rip'; Passo = 'riprendi';  Comandi = 'si'; Luogo = @(); Atteso = 'nessuno'; SalvatoNelLuogo = $true },
    @{ Nome = 'ripresa-3-col-parametro';   Partita = 'rip'; Passo = 'riprendi';  Comandi = 'si'; Luogo = @('--luogo=dungeon_campione'); Atteso = 'dungeon_campione' },
    @{ Nome = 'ripresa-4-senza-comandi';   Partita = 'rip'; Passo = 'riprendi';  Comandi = 'no'; Luogo = @(); Atteso = 'nessuno'; SalvatoNelLuogo = $true },
    # La stessa ripresa dalla città (SNZ-30, collaudo): chi chiude in città e riprende torna al campo base, e col parametro in città.
    @{ Nome = 'ripresa-citta-1-nel-luogo';       Partita = 'ripc'; Passo = 'prima';    Comandi = 'si'; Luogo = @('--luogo=citta'); Atteso = 'citta' },
    @{ Nome = 'ripresa-citta-2-senza-parametro'; Partita = 'ripc'; Passo = 'riprendi'; Comandi = 'si'; Luogo = @(); Atteso = 'nessuno'; SalvatoNelLuogo = $true },
    @{ Nome = 'ripresa-citta-3-col-parametro';   Partita = 'ripc'; Passo = 'riprendi'; Comandi = 'si'; Luogo = @('--luogo=citta'); Atteso = 'citta' }
)

$falliti = @()
foreach ($caso in $casi) {
    $partita = Join-Path $Cartella $caso.Partita
    New-Item -ItemType Directory -Force -Path $partita | Out-Null
    $nomeLog = "test-luogo-$($caso.Nome).log"
    $argomenti = @('--headless', '--path', $script:Gioco, 'res://test/luogo/luogo_probe.tscn', '--log-file', (Join-Path $script:Log "test-luogo-$($caso.Nome)-godot.log"), '--',
        "--saves-dir=$partita", "--campagna=$(Join-Path $partita 'campagna.txt')", "--passo=$($caso.Passo)", "--comandi=$($caso.Comandi)", "--atteso=$($caso.Atteso)") + $caso.Luogo
    if ($caso.ContainsKey('SalvatoNelLuogo')) { $argomenti += '--salvato-nel-luogo=si' }
    $codice = Invoke-Limitato $godot $argomenti $TimeoutSec $nomeLog -UserIsolato
    $problemi = @()
    if ($codice -ne 0) { $problemi += "codice $codice" }
    $errori = @(Get-ErroriGodot $nomeLog)
    if ($errori.Count -gt 0) { $problemi += "$($errori.Count) righe d'errore del motore: $($errori[0])" }
    $testo = [System.IO.File]::ReadAllText((Join-Path $script:Log $nomeLog))
    if ($caso.ContainsKey('Sconosciuto')) {
        $riga = "nessun luogo $([char]0xAB)$($caso.Sconosciuto)$([char]0xBB) in gioco/livelli; ci sono: "
        if (-not $testo.Contains($riga)) { $problemi += "il registro non dice che $([char]0xAB)$($caso.Sconosciuto)$([char]0xBB) non c'e'" }
        foreach ($nome in $tutti) { if (-not $testo.Contains($nome)) { $problemi += "il registro non elenca $nome" } }
    } elseif ($testo.Contains("nessun luogo $([char]0xAB)")) {
        $problemi += 'il registro dice che un luogo non c''e'''
    }
    if ($problemi.Count -eq 0) {
        Write-Host "[test-luogo] $($caso.Nome): riuscito"
    } else {
        Write-Host "[test-luogo] $($caso.Nome): FALLITO ($($problemi -join '; ')), build/log/$nomeLog"
        $falliti += $caso.Nome
    }
}

if ($falliti.Count -eq 0) {
    Write-Host "[test-luogo] RIUSCITO: $($casi.Count) casi"
    exit 0
}
Write-Host "[test-luogo] $($falliti.Count) casi falliti: $($falliti -join ', ')"
exit 1
