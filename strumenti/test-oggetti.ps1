# strumenti/test-oggetti: la prova a piu' processi degli oggetti in rete (RF-13, T-010, T-015), livello 3 dei
# test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/items_probe.tscn, che usa la scena principale, il menu e l'inventario veri), ognuna con la
# sua cartella dei salvataggi:
#   ospite   apre una partita col suo personaggio e gioca
#   aldo     entra, lascia a terra, raccoglie in gara con Bruna, da', e cade mentre da'
#   bruna    entra dopo (vede cio' che e' gia' a terra), raccoglie, riceve, si riempie, cade col dono in viaggio
#   bruna-2  la stessa cartella di bruna: rientra e ritrova il dono
# I processi si aspettano coi file di <Cartella>/passi. Esce con 0 se ogni processo chiude con 0, senza righe
# d'errore del motore.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 52140; mai la 27450 del gioco). I client usano come porta
#                locale Porta+1 ... Porta+3.
#   -Cartella    dove vanno salvataggi e passi (default build/prove-oggetti; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo della prova (default 180); allo scadere chiude i processi per PID.
#   -RitardoRapportoMs  ritarda di tanto il rapporto di Bruna al passo 6 (default 0), per riprodurre un PC carico.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-oggetti-*.log.
param(
    [int] $Porta = 52140,
    [string] $Cartella = '',
    [int] $TimeoutSec = 180,
    [int] $RitardoRapportoMs = 0,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 3 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-oggetti' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Start-Copia([string]$Nome, [string]$Cartellina, [int]$Locale) {
    return Start-ProcessoProva 'test-oggetti' $Nome 'res://test/rete/items_probe.tscn' @("--name=$Nome", "--port=$Porta",
        "--local-port=$Locale", "--timeout=$TimeoutSec", "--report-delay-ms=$RitardoRapportoMs", "--steps-dir=$passi", ('--saves-dir=' + (Join-Path $Cartella "$Cartellina/salvataggi")))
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
    $processi += Start-Copia 'ospite' 'ospite' 0
    Wait-Passo 'aperta' 60 $processi
    $processi += Start-Copia 'aldo' 'aldo' ($Porta + 1)
    Wait-Passo 'ospite-visto' 60 $processi
    $processi += Start-Copia 'bruna' 'bruna' ($Porta + 2)
    Wait-Passo 'bruna-caduta' 120 $processi
    $processi += Start-Copia 'bruna-2' 'bruna' ($Porta + 3)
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
    Show-Righe $voce.Log '\[test-oggetti\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 4) { $codice = 1 }

Write-Host "test-oggetti: codice $codice"
exit $codice
