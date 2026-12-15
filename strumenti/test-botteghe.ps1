# strumenti/test-botteghe: il collaudo delle botteghe dei mestieri (SNZ-158), livello 2 dei test. Una copia headless del gioco
# sulla scena res://test/botteghe/botteghe_probe.tscn (gioco/test/ShopWalkCheck.cs) apre il campione prova/botteghe_campione e ci
# entra dallo sporto; poi ne apre una copia scritta in memoria, con gli stessi lotti e 14 m di strada davanti, l'arco dell'androne
# e la tettoia del dehors. Il personaggio, con l'input simulato, entra in ogni bottega camminando e correndo, va contro banco,
# muri, stipiti e finestre (saltando e scattando, anche in volo), sta in quattro davanti al banco, va al posto del mercante e
# ne esce; passa sotto l'arco e la tettoia. A ogni passo il corpo non entra in nessuna scatola che ferma. Nessuna rete.
# Le botteghe non hanno nomi fissi: la prova le trova dalle uscite verso sud del campione e dalle scatole del luogo.
# --fixed-fps 60: un passo della fisica per fotogramma, senza aspettare l'orologio (la prova dura minuti, non decine).
#
# Parametri:
#   -Cartella    i salvataggi della prova (default build/prove-botteghe; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo del processo (default 1200); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-botteghe.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 1200,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-botteghe' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, '--fixed-fps', '60', 'res://test/botteghe/botteghe_probe.tscn', '--log-file', (Join-Path $script:Log 'test-botteghe-godot.log'), '--', "--saves-dir=$Cartella") $TimeoutSec 'test-botteghe.log' -UserIsolato
Show-Righe 'test-botteghe.log' '\[test-botteghe\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-botteghe.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-botteghe: codice $codice"
exit $codice
