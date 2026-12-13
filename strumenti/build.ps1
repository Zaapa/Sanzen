# strumenti/build: esportazione Windows x86_64 in build/windows/ (ARCHITETTURA 9.6).
# 1. importazione headless; 2. esportazione col preset "Windows Desktop" di gioco/export_presets.cfg;
# 3. avvio di controllo dell'eseguibile esportato, headless, che deve aprire il menu principale e
#    i dati di gioco di res://dati/ (T-061: i JSON entrano nel pacchetto con include_filter).
# Log: build/log/build*.log e build/log/avvio*.log
# -Cartella sceglie un'altra cartella sotto build/ (per esempio se il gioco di build/windows e' aperto).
param([ValidatePattern('^windows[\w-]*$')] [string] $Cartella = 'windows')
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$godot = Get-GodotPath

$codice = Invoke-Importazione
if ($codice -ne 0) { exit $codice }

$uscita = Join-Path $script:Build $Cartella
if (Test-Path -LiteralPath $uscita) { Remove-Item -LiteralPath $uscita -Recurse -Force }
New-Item -ItemType Directory -Force -Path $uscita | Out-Null
$eseguibile = Join-Path $uscita 'Sanzen.exe'

$codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, '--export-release', 'Windows Desktop', $eseguibile, '--log-file', (Join-Path $script:Log 'build-godot.log')) 900 'build.log'
$errori = @(Get-ErroriGodot 'build.log')
if ($codice -ne 0 -or $errori.Count -gt 0 -or -not (Test-Path -LiteralPath $eseguibile)) {
    Write-Host "Esportazione fallita (codice $codice, $($errori.Count) righe d'errore): build/log/build.log"
    $errori | Select-Object -First 20 | ForEach-Object { Write-Host $_ }
    if ($codice -eq 0) { $codice = 1 }
    exit $codice
}
Write-Host "Esportazione riuscita: build/$Cartella/Sanzen.exe"

# Avvio di controllo: headless (nessuna finestra), qualche frame, poi chiusura.
$logAvvio = Join-Path $script:Log 'avvio-godot.log'
$codice = Invoke-Limitato $eseguibile @('--headless', '--quit-after', '30', '--log-file', $logAvvio) 120 'avvio.log' -UserIsolato
$pronta = (Test-Path -LiteralPath $logAvvio) -and [bool](Select-String -LiteralPath $logAvvio -SimpleMatch '[Sanzen] menu principale pronto' -Quiet)
$dati = (Test-Path -LiteralPath $logAvvio) -and [bool](Select-String -LiteralPath $logAvvio -SimpleMatch '[Sanzen] dati di gioco caricati' -Quiet)
# Anche i .livello (SNZ-108) entrano con include_filter: nell'eseguibile devono essere quanti nel progetto.
$attesi = @(Get-ChildItem -LiteralPath (Join-Path $script:Gioco 'livelli') -Recurse -Filter '*.livello').Count
$livelli = (Test-Path -LiteralPath $logAvvio) -and [bool](Select-String -LiteralPath $logAvvio -SimpleMatch "[livelli] $attesi file letti" -Quiet)
$errori = @(Get-ErroriGodot 'avvio.log')
if ($codice -ne 0 -or -not $pronta -or -not $dati -or -not $livelli -or $errori.Count -gt 0) {
    Write-Host "Avvio di controllo fallito (codice $codice, menu pronto: $pronta, dati caricati: $dati, $attesi luoghi letti: $livelli, $($errori.Count) righe d'errore): build/log/avvio*.log"
    if ($codice -eq 0) { $codice = 1 }
    exit $codice
}
Write-Host "Avvio di controllo riuscito: l'eseguibile esportato apre il menu principale, carica i dati di gioco e $attesi luoghi, e termina (codice 0)."

# I luoghi campione (SNZ-6), costruiti dai .livello: cio' che l'esportazione perde da una scena si vede solo nell'eseguibile.
$codice = Invoke-Limitato $eseguibile @('--headless', '--log-file', (Join-Path $script:Log 'campioni-godot.log'), '--', '--debug-commands', '--style-samples-check', ('--saves-dir=' + (Join-Path $script:Build 'prove-salvataggi'))) 120 'campioni.log' -UserIsolato
Show-Righe 'campioni.log' '^\[(campioni|livelli)\]'
$errori = @(Get-ErroriGodot 'campioni.log')
if ($codice -ne 0 -or $errori.Count -gt 0) {
    Write-Host "Luoghi campione incompleti nell'eseguibile (codice $codice, $($errori.Count) righe d'errore): build/log/campioni.log"
    if ($codice -eq 0) { $codice = 1 }
    exit $codice
}
exit 0
