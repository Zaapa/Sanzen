# strumenti/test-game: test di livello 2 col motore headless (gioco/test).
# Importa il progetto, poi esegue res://test/smoke_test.tscn, che chiude il motore col codice
# dell'esito. I salvataggi delle prove vanno in build/prove-salvataggi (--saves-dir, T-008).
# Ospita e Unisciti (T-009) si provano sul loopback: l'ospite su -PortaRete, il client dalla porta
# seguente, e la porta dopo ancora resta senza nessuno (default 47472: 47472-47474; mai la 27450 del gioco).
# Con -Solo <nome> solo quella prova (SNZ-352: classi; SNZ-338: lavoro-a-mano; SNZ-284: laboratorio-a-mano; SNZ-358: tiro; SNZ-356: colpo-voltato; SNZ-347: punti-di-classe; SNZ-374: effetti-abilita, balzo; SNZ-368: bacheca; SNZ-351: albero; SNZ-392: armi-in-mano; SNZ-383: combattimento; SNZ-171: estrazione; SNZ-408: creazione, fucina, camera, segni, campioni).
# Log: build/log/test-game*.log
param([int] $PortaRete = 47472, [string] $Solo = '')
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
if ($PortaRete -eq 27450 -or $PortaRete -lt 1025 -or $PortaRete -gt 65530) { throw "Porta di prova non ammessa: $PortaRete (mai la 27450 del gioco)." }
$codice = Invoke-Importazione
if ($codice -ne 0) { exit $codice }
$godot = Get-GodotPath
# Tetto di 1800 secondi: a PC carico, con altre corse insieme, la prova passa i 900 (SNZ-284).
$codice = Invoke-Limitato $godot (@('--headless', '--path', $script:Gioco, 'res://test/smoke_test.tscn', '--log-file', (Join-Path $script:Log 'test-game-godot.log'), '--', ('--saves-dir=' + (Join-Path $script:Build 'prove-salvataggi')), "--net-port=$PortaRete") + @(if ($Solo) { "--solo=$Solo" })) 1800 'test-game.log' -UserIsolato
Show-Righe 'test-game.log' '\[test-game\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-game.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-game: codice $codice"
exit $codice
