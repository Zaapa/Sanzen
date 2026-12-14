# strumenti/test-pezzi-citta: il collaudo dei pezzi della citta' grande (SNZ-157), livello 2 dei test. Nessun livello li usa ancora
# (aspettano SNZ-143): una copia headless del gioco sulla scena res://test/pezzi_citta/pezzi_citta_probe.tscn
# (gioco/test/CityPiecesCheck.cs) apre un luogo di prova scritto in memoria con tutti i venti pezzi, e il personaggio, con
# l'input simulato, cammina e corre contro parapetti, contenimento, muri d'ala, case, torre e fontana, e sale la scalinata larga e
# tre rampe di strada in fila fino a +3; la luce della lanterna e l'acqua della fontana si leggono dai nodi. Nessuna rete.
#
# Parametri:
#   -Cartella    i salvataggi della prova (default build/prove-pezzi-citta; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo del processo (default 600); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-pezzi-citta.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 600,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-pezzi-citta' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, 'res://test/pezzi_citta/pezzi_citta_probe.tscn', '--log-file', (Join-Path $script:Log 'test-pezzi-citta-godot.log'), '--', "--saves-dir=$Cartella") $TimeoutSec 'test-pezzi-citta.log' -UserIsolato
Show-Righe 'test-pezzi-citta.log' '\[(test-)?pezzi-citt|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-pezzi-citta.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-pezzi-citta: codice $codice"
exit $codice
