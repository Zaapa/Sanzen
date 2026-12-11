# strumenti/test-game: test di livello 2 col motore headless (gioco/test).
# Importa il progetto, poi esegue res://test/smoke_test.tscn, che chiude il motore col codice
# dell'esito. I salvataggi delle prove vanno in build/prove-salvataggi (--saves-dir, T-008).
# Log: build/log/test-game*.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$codice = Invoke-Importazione
if ($codice -ne 0) { exit $codice }
$godot = Get-GodotPath
$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, 'res://test/smoke_test.tscn', '--log-file', (Join-Path $script:Log 'test-game-godot.log'), '--', ('--saves-dir=' + (Join-Path $script:Build 'prove-salvataggi'))) 180 'test-game.log' -UserIsolato
Show-Righe 'test-game.log' '\[test-game\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-game.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-game: codice $codice"
exit $codice
