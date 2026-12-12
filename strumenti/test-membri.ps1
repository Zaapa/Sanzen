# strumenti/test-membri: la prova a piu' processi di T-011 (entrare e uscire durante la sessione), livello 3
# dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del
# gioco (res://test/rete/members_probe.tscn, che usa la scena principale e il menu veri), ognuna con la sua
# cartella dei salvataggi (e quindi il suo memberId):
#   ospite   apre da "Ospita" una partita col suo personaggio ed entra a giocare     -> codice d'invito
#   aldo     entra per la prima volta: crea il personaggio, si muove, sale di esperienza,
#            riempie l'inventario ed esce                                          -> salvato come l'ha lasciato
#   bruna    entra per la prima volta, crea il personaggio, vede Aldo sparire, resta e lo vede
#            ricomparire nel suo ultimo punto
#   aldo-2   la stessa cartella di aldo (lo stesso memberId) rientra                -> ritrova il suo personaggio,
#            nell'ultimo punto in cui era
#   intruso  il memberId di aldo, mentre aldo e' dentro                              -> "Questo membro e' gia' in partita"
# poi l'ospite chiude: salva coi personaggi di chi e' dentro, e bruna e aldo-2 tornano al menu con
# "L'ospite ha lasciato la partita". Esce con 0 se ogni processo chiude con 0, senza righe d'errore del
# motore.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 47500; mai la 27450 del gioco). I client usano come porta
#                locale Porta+1 ... Porta+4.
#   -Cartella    dove vanno salvataggi, codice d'invito, stato ed esito (default build/prove-membri; si
#                svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo della prova (default 150); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-membri-*.log; esito dell'ospite in <Cartella>/esito.txt.
param(
    [int] $Porta = 47500,
    [string] $Cartella = '',
    [int] $TimeoutSec = 150,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 4 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-membri' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$invito = Join-Path $Cartella 'invito.txt'
$stato = Join-Path $Cartella 'stato.txt'
$esito = Join-Path $Cartella 'esito.txt'
$statoAldo = Join-Path $Cartella 'aldo-uscito.json'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$scena = 'res://test/rete/members_probe.tscn'

function Get-Salvataggi([string]$Cartellina) { return Join-Path $Cartella "$Cartellina/salvataggi" }
function Start-Copia([string]$Nome, [string]$Cartellina, [string[]]$Argomenti) {
    return Start-ProcessoProva 'test-membri' $Nome $scena (@("--name=$Nome", "--port=$Porta", "--timeout=$TimeoutSec",
        ('--saves-dir=' + (Get-Salvataggi $Cartellina))) + $Argomenti)
}
function Wait-Stato([string]$Atteso, [int]$Secondi, [object]$Ospite) {
    $inizioAttesa = Get-Date
    while ((-not (Test-Path -LiteralPath $stato)) -or (([string](Get-Content -LiteralPath $stato -Raw)).Trim() -ne $Atteso)) {
        if ($Ospite.Processo.HasExited) { throw "L'ospite e' uscito prima dello stato '$Atteso' (build/log/test-membri-ospite.log)." }
        if (((Get-Date) - $inizioAttesa).TotalSeconds -gt $Secondi) { throw "Lo stato '$Atteso' non e' arrivato entro $Secondi s." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "stato dell'ospite: $Atteso"
}

$processi = @()
$inizio = Get-Date
try {
    $ospite = Start-Copia 'ospite' 'ospite' @('--role=host', "--status-file=$stato", "--invite-file=$invito", "--results-file=$esito", "--aldo-file=$statoAldo")
    $processi += $ospite
    Wait-Stato 'aperta' 60 $ospite
    $codiceInvito = ([string](Get-Content -LiteralPath $invito -Raw)).Trim()
    Write-Host "codice d'invito: $codiceInvito"

    $aldo = Start-Copia 'aldo' 'aldo' @('--role=client', "--local-port=$($Porta + 1)", "--target=$codiceInvito", '--character=Aldo',
        '--first-time=true', '--play-and-leave=true', "--state-file=$statoAldo")
    $processi += $aldo
    $processi += Start-Copia 'bruna' 'bruna' @('--role=client', "--local-port=$($Porta + 2)", "--target=$codiceInvito", '--character=Bruna',
        '--first-time=true', '--watch-leaver=true', "--aldo-file=$statoAldo")

    Wait-Stato 'aldo-uscito' 90 $ospite
    if (-not $aldo.Processo.WaitForExit(30000)) { throw 'aldo non e'' uscito entro 30 s.' }
    $processi += Start-Copia 'aldo-2' 'aldo' @('--role=client', "--local-port=$($Porta + 3)", "--target=127.0.0.1:$Porta", '--character=Aldo',
        "--state-file=$statoAldo")

    Wait-Stato 'aldo-rientrato' 60 $ospite
    $membroAldo = (Get-Content -LiteralPath (Join-Path (Get-Salvataggi 'aldo') 'settings.json') -Raw | ConvertFrom-Json).memberId
    $processi += Start-Copia 'intruso' 'intruso' @('--role=client', "--local-port=$($Porta + 4)", "--target=$codiceInvito",
        "--member-id=$membroAldo", '--character=Aldo', '--expect=join.member_in_game')

    $limite = $inizio.AddSeconds($TimeoutSec + 15)
    foreach ($voce in $processi) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
    }
}
finally {
    # Chi non ha finito si chiude per PID, col suo albero: solo i processi avviati qui.
    Stop-ProcessiProva $processi
}

$codice = 0
foreach ($voce in $processi) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    Show-Righe $voce.Log '\[test-membri\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 5) { $codice = 1 }

Write-Host "test-membri: codice $codice"
exit $codice
