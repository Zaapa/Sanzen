# strumenti/test-laboratorio: la prova a piu' processi del lavoro a mano al Laboratorio in rete (SNZ-283, MINIGIOCO_ALCHIMISTA par. 7),
# livello 3 dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia due copie headless del gioco
# (res://test/rete/laboratory_probe.tscn, con la scena principale vera e la pozione di vigore col suo lavoro a mano), ognuna con la sua
# cartella dei salvataggi:
#   ospite   apre una partita col suo personaggio (Alchimista) e guarda: vede il Laboratorio occupato da Lina, il lavoro aperto nel
#            salvataggio dopo il versamento, i battiti del mortaio, gli stadi del calderone col colore, i tagli e il riempimento, e le due
#            boccette di Capolavoro nel deposito
#   lina     entra (Alchimista) e lavora a mano la pozione da client, nei tempi e tutto perfetto: il Capolavoro con la boccetta in piu'
#            tirata dal seme dell'ospite
# I processi si aspettano coi file di <Cartella>/passi. Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 52200; mai la 27450 del gioco). Il client usa come porta locale Porta+1.
#   -Cartella    dove vanno salvataggi e passi (default build/prove-laboratorio; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo della prova (default 180); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-laboratorio-*.log.
param(
    [int] $Porta = 52200,
    [string] $Cartella = '',
    [int] $TimeoutSec = 180,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 1 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-laboratorio' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Start-Copia([string]$Nome, [int]$Locale) {
    return Start-ProcessoProva 'test-laboratorio' $Nome 'res://test/rete/laboratory_probe.tscn' @("--name=$Nome", "--port=$Porta",
        "--local-port=$Locale", "--timeout=$TimeoutSec", "--steps-dir=$passi", ('--saves-dir=' + (Join-Path $Cartella "$Nome/salvataggi")))
}
function Wait-Passo([string]$Passo, [int]$Secondi, [object[]]$Avviati) {
    $inizioAttesa = Get-Date
    while (-not (Test-Path -LiteralPath (Join-Path $passi "$Passo.txt"))) {
        foreach ($voce in $Avviati) {
            if ($voce.Processo.HasExited -and $voce.Processo.ExitCode -ne 0) { throw "$($voce.Nome) e' uscito con un errore prima del passo '$Passo'." }
        }
        if (((Get-Date) - $inizioAttesa).TotalSeconds -gt $Secondi) { throw "Il passo '$Passo' non e' arrivato entro $Secondi s." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "passo: $Passo"
}

$processi = @()
$inizio = Get-Date
$codice = 0
try {
    $processi += Start-Copia 'ospite' 0
    Wait-Passo 'aperta' 60 $processi
    $processi += Start-Copia 'lina' ($Porta + 1)
    $limite = $inizio.AddSeconds($TimeoutSec + 15)
    foreach ($voce in $processi) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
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
    Show-Righe $voce.Log '\[test-laboratorio\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 2) { $codice = 1 }

Write-Host "test-laboratorio: codice $codice"
exit $codice
