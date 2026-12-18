# strumenti/test-bacheca: la prova a due giocatori di SNZ-367 (la bacheca della gilda in rete: presa, consegna e conto chiesti dal client e
# decisi dall'ospite), livello 3 dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia due copie headless
# del gioco (res://test/rete/quest_probe.tscn, che usa la scena principale e il menu veri, coi comandi di prova), ognuna con la sua
# cartella dei salvataggi:
#   ospite  apre la partita; prende per se' una caccia della bacheca di socio e pubblica le uccisioni nel piano (prima da solo, poi con socio)
#   socio   entra, guarda la sua bacheca con "bacheca", prende la caccia con "prendi" (e si vede rifiutare un annuncio non suo e la consegna
#           col conto vuoto), vede il conto salire solo per l'uccisione col gruppo, consegna con "consegna" e riceve le monete; se ha una
#           raccolta, la prende, si fa dare gli oggetti con "dai" e la consegna
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta        porta UDP dell'ospite (default 58420; mai la 27450 del gioco). Il client usa come porta locale Porta+1.
#   -Cartella     dove vanno salvataggi e passi (default build/prove-bacheca; si svuota a ogni corsa).
#   -TimeoutSec   tetto di tempo della prova (default 180); allo scadere chiude i processi per PID.
#   -SenzaImport  salta compilazione e importazione (se appena fatte).
# Log: build/log/test-bacheca-*.log.
param(
    [int] $Porta = 58420,
    [string] $Cartella = '',
    [int] $TimeoutSec = 180,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 1 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-bacheca' }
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
    return Start-ProcessoProva 'test-bacheca' $Chi 'res://test/rete/quest_probe.tscn' (@("--name=$Chi", "--port=$Porta", "--timeout=$TimeoutSec",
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
    $processi += Start-Copia 'socio' @("--local-port=$($Porta + 1)")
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
    Show-Righe $voce.Log '\[test-bacheca\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 2) { $codice = 1 }

Write-Host "test-bacheca: codice $codice"
exit $codice
