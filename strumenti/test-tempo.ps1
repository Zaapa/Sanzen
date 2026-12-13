# strumenti/test-tempo: la prova a piu' processi dell'ora uguale per tutti (SNZ-23), livello 3 dei test. Sulla stessa
# macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/time_probe.tscn, che usa la scena principale e il menu veri), ognuna con la sua cartella dei salvataggi:
#   ospite   apre una partita al giorno 2 alle 16:30 e decide l'ora
#   lento    entra subito, dietro una rete con ritardo e perdite (un passacarte UDP dentro il suo processo)
#   tardi    entra quando l'ospite e' arrivato alla notte, e aspetta prima di creare il personaggio
# Due giri. "vero": il giorno dura quanto dice parametri.json; F5 sull'ospite e su un client, messaggi impossibili,
# l'ospite in pausa, il mattino dopo. "giorno": un giorno di -MinutiGiorno minuti reali, e si aspetta che passi tutto.
# Alla fine l'ospite confronta l'ora e la luce che ognuno aveva in ogni momento (dettagli in gioco/test/rete/TimeProbe.cs).
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta         porta UDP dell'ospite (default 58020; mai la 27450 del gioco). Usa le porte fino a Porta+4.
#   -Ritardo       millisecondi di ritardo di ogni verso, per "lento" (default 100).
#   -Perdite       pacchetti persi su cento in ogni verso, per "lento" (default 10).
#   -MinutiGiorno  quanti minuti reali dura il giorno del secondo giro (default 3; meno, e i 10 minuti di gioco che fanno un salto passano nel ritardo della rete).
#   -Giro          vero, giorno o tutti (default tutti).
#   -Cartella      dove vanno dati, salvataggi e passi (default build/prove-tempo; si svuota a ogni corsa).
#   -TimeoutSec    tetto di tempo di un giro (default 120 + 60 per -MinutiGiorno); allo scadere chiude i processi per PID.
#   -SenzaImport   salta compilazione e importazione (se appena fatte).
# Log: build/log/test-tempo-*.log.
param(
    [int] $Porta = 58020,
    [int] $Ritardo = 100,
    [ValidateRange(0, 50)] [int] $Perdite = 10,
    [ValidateRange(1, 60)] [int] $MinutiGiorno = 3,
    [ValidateSet('vero', 'giorno', 'tutti')] [string] $Giro = 'tutti',
    [string] $Cartella = '',
    [int] $TimeoutSec = 0,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 4 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65520) { throw "Porta fuori intervallo: $Porta" }
if ($Ritardo -lt 1) { throw "Ritardo non ammesso: $Ritardo" }
if ($TimeoutSec -le 0) { $TimeoutSec = 120 + (60 * $MinutiGiorno) }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-tempo' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Wait-Passo([string]$Passi, [string]$Passo, [object[]]$Avviati, [datetime]$Limite) {
    while (-not (Test-Path -LiteralPath (Join-Path $Passi "$Passo.txt"))) {
        foreach ($voce in $Avviati) {
            if ($voce.Processo.HasExited) { throw "$($voce.Nome) e' uscito prima del passo '$Passo'." }
        }
        if ((Get-Date) -gt $Limite) { throw "Il passo '$Passo' non e' arrivato in tempo." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "passo: $Passo"
}

function Invoke-Giro([string]$Nome) {
    $radice = Join-Path $Cartella $Nome
    $passi = Join-Path $radice 'passi'
    New-Item -ItemType Directory -Force -Path $passi | Out-Null
    $dati = Join-Path $radice 'dati'
    Copy-Item -LiteralPath (Join-Path $script:Gioco 'dati') -Destination $dati -Recurse
    if ($Nome -eq 'giorno') {
        $file = Join-Path $dati 'parametri.json'
        $testo = [System.IO.File]::ReadAllText($file)
        $nuovo = $testo -replace '"dayLengthRealMinutes": \d+', "`"dayLengthRealMinutes`": $MinutiGiorno"
        if ($nuovo -notmatch "`"dayLengthRealMinutes`": $MinutiGiorno\b") { throw 'parametri.json non ha time.dayLengthRealMinutes.' }
        [System.IO.File]::WriteAllText($file, $nuovo)
    }
    $comuni = @("--port=$Porta", "--timeout=$TimeoutSec", "--round=$Nome", "--steps-dir=$passi", "--data-dir=$dati")
    function Start-Copia([string]$Chi, [string[]]$Altri) {
        return Start-ProcessoProva "test-tempo-$Nome" $Chi 'res://test/rete/time_probe.tscn' ($comuni + @("--name=$Chi", ('--saves-dir=' + (Join-Path $radice "$Chi/salvataggi"))) + $Altri)
    }

    Write-Host "--- giro $Nome"
    $processi = @()
    $limite = (Get-Date).AddSeconds($TimeoutSec + 15)
    $esito = 0
    try {
        $processi += Start-Copia 'ospite' @()
        Wait-Passo $passi 'aperta' $processi $limite
        $processi += Start-Copia 'lento' @("--local-port=$($Porta + 1)", "--delay-msec=$Ritardo", "--loss-percent=$Perdite", "--delay-port=$($Porta + 2)")
        Wait-Passo $passi 'notte' $processi $limite
        $processi += Start-Copia 'tardi' @("--local-port=$($Porta + 4)")
        foreach ($voce in $processi) {
            [void]$voce.Processo.WaitForExit([int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds))
        }
    }
    catch {
        Write-Host "FALLITO: $_"
        $esito = 1
    }
    finally {
        # Chi non ha finito si chiude per PID, col suo albero: solo i processi avviati qui.
        Stop-ProcessiProva $processi
    }

    foreach ($voce in $processi) {
        $voce.Processo.WaitForExit()
        $uscita = $voce.Processo.ExitCode
        Show-Righe $voce.Log '\[test-tempo\]'
        $errori = @(Get-ErroriGodot $voce.Log)
        $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
        Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
        if ($uscita -ne 0 -or $errori.Count -gt 0) { $esito = 1 }
    }
    if ($processi.Count -lt 3) { $esito = 1 }
    $script:Codice = [Math]::Max($script:Codice, $esito)
}

$script:Codice = 0
foreach ($nome in @('vero', 'giorno')) {
    if ($Giro -eq 'tutti' -or $Giro -eq $nome) { Invoke-Giro $nome }
}
Write-Host "test-tempo: codice $script:Codice"
exit $script:Codice
