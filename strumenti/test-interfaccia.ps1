# strumenti/test-interfaccia: il tema «Forgia» su tutto il gioco (SNZ-75), livello 2 col motore headless.
# Importa il progetto, poi esegue res://test/interface_probe.tscn: il tema e lo schermo di base del progetto, i caratteri
# con la loro OFL, le scene senza colori né misure dei caratteri ritoccati, e ogni schermata di oggi coi testi da 24 px
# in su, dentro lo schermo a 1280x720, 1920x1080 e 2560x1440 e col focus color brace col controller.
# Con -Catture salva in build/da-guardare/forgia/ le catture a 1920x1080 di ogni schermata e del campionario dei
# controlli: il motore headless non disegna, quindi sono ridipinte dall'albero dei Control (gioco/test/UiPicture.cs),
# senza il mondo 3D.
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
$argomenti = @('--headless', '--path', $script:Gioco, 'res://test/interface_probe.tscn', '--log-file', (Join-Path $script:Log 'test-interfaccia-godot.log'), '--', ('--saves-dir=' + $salvataggi))
if ($Catture) {
    $cartellaCatture = Join-Path $script:Build 'da-guardare/forgia'
    if (Test-Path -LiteralPath $cartellaCatture) { Remove-Item -LiteralPath $cartellaCatture -Recurse -Force }
    $argomenti += ('--catture=' + $cartellaCatture)
}
$codice = Invoke-Limitato $godot $argomenti 600 'test-interfaccia.log' -UserIsolato
Show-Righe 'test-interfaccia.log' '\[test-interfaccia\]|(ERROR|SCRIPT ERROR|USER ERROR):'
$errori = @(Get-ErroriGodot 'test-interfaccia.log')
if ($codice -eq 0 -and $errori.Count -gt 0) { $codice = 1 }
Write-Host "test-interfaccia: codice $codice"
exit $codice
