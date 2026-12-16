# strumenti/test-interfaccia: la prova delle direzioni dell'interfaccia (SNZ-194), livello 2 col motore headless.
# Importa il progetto, poi esegue res://test/ui_directions_probe.tscn: il tasto T dei comandi di prova passa da
# quella di oggi ad A, B, C e torna a quella di oggi; menu, HUD, segni, mirino e inventario si vestono e tornano
# com'erano; col controller si arriva a tutto; a 1280x720, 1920x1080 e 2560x1440 niente esce dallo schermo.
# Con -Catture salva in build/da-guardare/interfaccia/ le catture a 1920x1080 di menu, HUD e inventario per ogni
# direzione e per quella di oggi: il motore headless non disegna, quindi sono ridipinte dall'albero dei Control
# (gioco/test/UiPicture.cs), senza il mondo 3D.
# Nessuna rete. I salvataggi della prova vanno in build/prove-interfaccia (si svuota a ogni corsa).
# Log: build/log/test-interfaccia*.log
param([switch] $Catture, [switch] $SenzaImport)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$salvataggi = Join-Path $script:Build 'prove-interfaccia'
if (Test-Path -LiteralPath $salvataggi) { Remove-Item -LiteralPath $salvataggi -Recurse -Force }
$argomenti = @('--headless', '--path', $script:Gioco, 'res://test/ui_directions_probe.tscn', '--log-file', (Join-Path $script:Log 'test-interfaccia-godot.log'), '--', ('--saves-dir=' + $salvataggi))
if ($Catture) { $argomenti += ('--catture=' + (Join-Path $script:Build 'da-guardare/interfaccia')) }
$codice = Invoke-Limitato $godot $argomenti 600 'test-interfaccia.log' -UserIsolato
Show-Righe 'test-interfaccia.log' '\[test-interfaccia\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-interfaccia.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-interfaccia: codice $codice"
exit $codice
