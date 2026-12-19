# strumenti/test-carico: il carico di disegno stimato dei luoghi del dungeon (SNZ-263, gioco/test/DrawLoadCheck): chiamate, oggetti, luci e
# triangoli nel punto peggiore di ogni stanza, del piano 1 composto, del campo base, della piazza e della citta' (SNZ-363); fallisce sopra il tetto di
# gioco/dati/prestazioni.json. Parametro -Solo per un luogo. Log: build/log/test-carico.log
param([string] $Solo = '')
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$codice = Invoke-Importazione
if ($codice -ne 0) { exit $codice }
$godot = Get-GodotPath
$argomenti = @('--headless', '--path', $script:Gioco, 'res://test/carico/load_probe.tscn', '--log-file', (Join-Path $script:Log 'test-carico-godot.log'), '--')
if ($Solo -ne '') { $argomenti += "--solo=$Solo" }
$codice = Invoke-Limitato $godot $argomenti 900 'test-carico.log' -UserIsolato
Show-Righe 'test-carico.log' '\[carico\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-carico.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-carico: codice $codice"
exit $codice
