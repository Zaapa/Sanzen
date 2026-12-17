# strumenti/test-console: la prova a piu' processi di SNZ-213 (i comandi della console di prova passano dall'ospite), livello 3 dei
# test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/console_probe.tscn, che usa la scena principale e il menu veri), ognuna con la sua cartella dei salvataggi:
#   ospite  coi comandi di prova: apre la partita; e' lui che esegue i comandi
#   prova   coi comandi di prova: entra e scrive nella console "dai", "ora" e "vai" con un luogo di una sottocartella di gioco/livelli
#   senza   senza i comandi di prova: entra, non ha la console, arriva nel luogo col gruppo; poi manda lo stesso una richiesta e
#           l'ospite la rifiuta
# Al piano 1 (SNZ-243) i due client hanno la mappa del gruppo scritta dall'ospite; "senza" estrae la pergamena e gli altri la vedono.
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta        porta UDP dell'ospite (default 58340; mai la 27450 del gioco). I client usano come porta locale Porta+1 e Porta+2.
#   -Cartella     dove vanno salvataggi e passi (default build/prove-console; si svuota a ogni corsa).
#   -TimeoutSec   tetto di tempo della prova (default 240); allo scadere chiude i processi per PID.
#   -SenzaImport  salta compilazione e importazione (se appena fatte).
# Log: build/log/test-console-*.log.
param(
    [int] $Porta = 58340,
    [string] $Cartella = '',
    [int] $TimeoutSec = 240,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 2 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-console' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Start-Copia([string]$Chi, [string[]]$Altri) {
    return Start-ProcessoProva 'test-console' $Chi 'res://test/rete/console_probe.tscn' (@("--name=$Chi", "--port=$Porta", "--timeout=$TimeoutSec",
        "--steps-dir=$passi", ('--saves-dir=' + (Join-Path $Cartella "$Chi/salvataggi"))) + $Altri)
}
function Wait-Passo([string]$Passo, [object[]]$Avviati, [datetime]$Limite) {
    while (-not (Test-Path -LiteralPath (Join-Path $passi "$Passo.txt"))) {
        foreach ($voce in $Avviati) {
            if ($voce.Processo.HasExited) { throw "$($voce.Nome) e' uscito prima del passo '$Passo'." }
        }
        if ((Get-Date) -gt $Limite) { throw "Il passo '$Passo' non e' arrivato in tempo." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "passo: $Passo"
}

$processi = @()
$limite = (Get-Date).AddSeconds($TimeoutSec + 15)
$codice = 0
try {
    $processi += Start-Copia 'ospite' @()
    Wait-Passo 'aperta' $processi $limite
    $processi += Start-Copia 'prova' @("--local-port=$($Porta + 1)")
    $processi += Start-Copia 'senza' @("--local-port=$($Porta + 2)")
    foreach ($voce in $processi) {
        [void]$voce.Processo.WaitForExit([int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds))
    }
}
catch {
    Write-Host "FALLITO: $_"
    $codice = 1
}
finally {
    # Chi non ha finito si chiude per PID, col suo albero: solo i processi avviati qui.
    Stop-ProcessiProva $processi
}

foreach ($voce in $processi) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    Show-Righe $voce.Log '\[test-console\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 3) { $codice = 1 }

Write-Host "test-console: codice $codice"
exit $codice
