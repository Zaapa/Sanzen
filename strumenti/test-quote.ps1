# strumenti/test-quote: gli edifici a quote diverse (SNZ-143), livello 2 dei test. Una copia headless del gioco sulla scena
# res://test/quote/quote_probe.tscn (gioco/test/QuoteCheck.cs) apre il luogo di prova prova/quote_campione e il personaggio, con
# l'input simulato, al passo e di corsa, sale tre rampe di strada fino a +3 ed entra nella casa che ci sta, sale la scalinata fino
# a +6 ed entra nell'altra casa, poi torna a terra. Un ospite finto (MoveAuthority sul terreno della scena) guarda ogni stato e
# non ne deve rifiutare nessuno. Nessuna rete.
#
# Parametri:
#   -Cartella    i salvataggi della prova (default build/prove-quote; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo del processo (default 600); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-quote.log
param(
    [string] $Cartella = '',
    [int] $TimeoutSec = 600,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-quote' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, 'res://test/quote/quote_probe.tscn', '--log-file', (Join-Path $script:Log 'test-quote-godot.log'), '--', "--saves-dir=$Cartella") $TimeoutSec 'test-quote.log' -UserIsolato
Show-Righe 'test-quote.log' '\[(test-)?quote|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-quote.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-quote: codice $codice"
exit $codice
