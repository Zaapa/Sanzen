# strumenti/test-citta: il collaudo della citta' (SNZ-30), livello 2 dei test, a se' perche' test-game e' gia' vicino
# al suo tetto di tempo. Una copia headless del gioco sulla scena res://test/citta/citta_probe.tscn (gioco/test/TownCheck.cs):
# nella citta' vera il personaggio cammina, con l'input simulato, contro la galleria a ovest (SNZ-363), addosso ai mercanti e ai
# barili, e l'invito si prova al bordo della portata, da ogni posto a cui si arriva a piedi, con due mercanti vicini e coi
# tasti veri (E e il pulsante X del controller). Nessuna rete: si gioca da soli.
#
# Parametri:
#   -Cartella    i salvataggi della prova (default build/prove-citta; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo del processo (default 300); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-citta.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 300,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-citta' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, 'res://test/citta/citta_probe.tscn', '--log-file', (Join-Path $script:Log 'test-citta-godot.log'), '--', "--saves-dir=$Cartella") $TimeoutSec 'test-citta.log' -UserIsolato
Show-Righe 'test-citta.log' '\[test-citt|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-citta.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-citta: codice $codice"
exit $codice
