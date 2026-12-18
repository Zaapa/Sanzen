# strumenti/test-boss: il collaudo del boss (SNZ-40), livello 2 dei test, a se' perche' test-game e' gia' vicino al suo
# tetto di tempo. Una copia headless del gioco sulla scena res://test/boss/boss_probe.tscn (gioco/test/BossCheck.cs): il
# comando 'boss' porta nella sala del boss dell'ultimo piano, e le sue mosse, scelte col caso fissato, si provano sul
# personaggio: i colpi agli istanti delle clip, la Giravolta contro un muro e a vuoto, l'anello a terra e saltando, l'Editto,
# il buio; poi muore e l'uscita porta in citta'. Nessuna rete: si gioca da soli.
#
# Parametri:
#   -Cartella    i salvataggi della prova (default build/prove-boss; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo del processo (default 300); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
#   -Catture     salva in build/da-guardare/boss/ la pianta dall'alto di ogni mossa (PNG).
# Log: build/log/test-boss.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 300,
    [switch] $SenzaImport,
    [switch] $Catture
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-boss' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$argomenti = @('--headless', '--path', $script:Gioco, 'res://test/boss/boss_probe.tscn', '--log-file', (Join-Path $script:Log 'test-boss-godot.log'), '--', "--saves-dir=$Cartella")
if ($Catture) {
    $cartellaCatture = Join-Path $script:Build 'da-guardare/boss'
    if (Test-Path -LiteralPath $cartellaCatture) { Remove-Item -LiteralPath $cartellaCatture -Recurse -Force }
    $argomenti += ('--catture=' + $cartellaCatture)
}
$codice = Invoke-Limitato $godot $argomenti $TimeoutSec 'test-boss.log' -UserIsolato
Show-Righe 'test-boss.log' '\[test-boss|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-boss.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-boss: codice $codice"
exit $codice
