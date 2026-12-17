# strumenti/test-costruire: la prova a piu' processi di SNZ-26 (si costruisce sui lotti del campo base, e decide l'ospite), livello 3
# dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/build_probe.tscn, che usa la scena principale e il menu veri, coi comandi di prova), ognuna con la sua cartella dei
# salvataggi:
#   ospite   apre la partita dal campo base vero; controlla che la Fucina costruita dal cliente sia sul lotto e nella partita salvata
#   cliente  entra e crea il personaggio; con i comandi di prova prende monete e minerale; il Laboratorio senza abbastanza e' rifiutato,
#            la Fucina e' costruita (il costo gli e' tolto), la Fucina di nuovo e' rifiutata; poi esce
#   ritorno  la stessa cartella di cliente: rientra e trova la Fucina sul lotto e le monete che gli erano rimaste
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta        porta UDP dell'ospite (default 58380; mai la 27450 del gioco). I client usano come porta locale Porta+1 e Porta+2.
#   -Cartella     dove vanno salvataggi e passi (default build/prove-costruire; si svuota a ogni corsa).
#   -TimeoutSec   tetto di tempo della prova (default 240); allo scadere chiude i processi per PID.
#   -SenzaImport  salta compilazione e importazione (se appena fatte).
# Log: build/log/test-costruire-*.log.
param(
    [int] $Porta = 58380,
    [string] $Cartella = '',
    [int] $TimeoutSec = 240,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 2 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-costruire' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Start-Copia([string]$Chi, [string]$Cartellina, [string[]]$Altri) {
    return Start-ProcessoProva 'test-costruire' $Chi 'res://test/rete/build_probe.tscn' (@("--name=$Chi", "--port=$Porta", "--timeout=$TimeoutSec",
        "--steps-dir=$passi", ('--saves-dir=' + (Join-Path $Cartella "$Cartellina/salvataggi"))) + $Altri)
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
    $processi += Start-Copia 'ospite' 'ospite' @()
    Wait-Passo 'aperta' $processi $limite
    $cliente = Start-Copia 'cliente' 'cliente' @("--local-port=$($Porta + 1)")
    $processi += $cliente
    Wait-Passo 'cliente-esci' $processi $limite
    if (-not $cliente.Processo.WaitForExit(30000)) { throw 'cliente non e'' uscito entro 30 s.' }
    # L'ospite sa che il cliente e' uscito: solo allora rientra, con la stessa cartella.
    Wait-Passo 'ritorno-vieni' @($processi[0]) $limite
    $processi += Start-Copia 'ritorno' 'cliente' @("--local-port=$($Porta + 2)")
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
    Show-Righe $voce.Log '\[test-costruire\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 3) { $codice = 1 }

Write-Host "test-costruire: codice $codice"
exit $codice
