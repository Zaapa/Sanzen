# strumenti/test-combattimento: la prova a piu' processi del combattimento deciso dall'ospite (SNZ-92), livello 3
# dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/combat_probe.tscn, che usa la scena principale e il menu veri), ognuna con la sua cartella dei
# salvataggi:
#   ospite   apre una partita col suo personaggio, gioca e controlla
#   aldo     con la rete lenta: colpisce da fermo, di lato, camminando, oltre la portata, e l'ultimo colpo con Bruna; e
#            scatta sotto i colpi del nemico: schiva se lo fa un attimo prima di vederli arrivare, se no no (SNZ-113)
#   bruna    con la rete lenta: l'ultimo colpo con Aldo, la pozione, cade con la risposta in viaggio
#   carla    entra tardi, e manda richieste e un rapporto che non devono passare
#   bruna-2  la stessa cartella di bruna: rientra protetta, con le pozioni che ha l'ospite
# Poi, in una partita a parte su porte proprie (SNZ-21), i nemici in rete:
#   ospite-nemici  fa sentire un rumore a un nemico girato dall'altra parte: Dario ne vede l'icona dell'attenzione (SNZ-234); poi
#                  fa nascere un nemico, che insegue e colpisce Dario; poi lo uccide: resta il corpo col bottino (SNZ-214)
#   dario          con la rete lenta: lo vede comparire, muoversi, attaccare (con l'avviso alle spalle), perdere vita solo
#                  quando lo dice l'ospite, morire, sparire e lasciare il corpo; spostarlo o farlo pensare da qui non serve
#   enea           con la rete lenta, arciere: incocca e tira sul goblin la freccia di ghiaccio e quella di fuoco, che
#                  decide l'ospite (SNZ-301); vede lo stesso corpo; con Dario prende insieme la stessa pila (la prende uno solo), poi il corpo si svuota e sparisce
# La rete lenta e' un passacarte UDP dentro il processo del client. I processi si aspettano coi file di
# <Cartella>/passi. Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 52240; mai la 27450 del gioco). Usa le porte fino a Porta+22: da Porta+11
#                quelle della partita dei nemici (e da Porta+20 quelle di Enea), da Porta+15 quelle della partita della morte.
#   -Ritardo     millisecondi di ritardo di ogni verso, per aldo, bruna, bruna-2, dario, enea ed elio (default 75).
#   -Cartella    dove vanno salvataggi e passi (default build/prove-combattimento; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo della prova (default 200); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-combattimento-*.log.
param(
    [int] $Porta = 52240,
    [int] $Ritardo = 75,
    [string] $Cartella = '',
    [int] $TimeoutSec = 200,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 22 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65512) { throw "Porta fuori intervallo: $Porta" }
if ($Ritardo -lt 1) { throw "Ritardo non ammesso: $Ritardo" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-combattimento' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

# -Locale e' la porta del processo; con la rete lenta le due seguenti sono del passacarte.
function Start-Copia([string]$Nome, [string]$Cartellina, [int]$Locale, [int]$Lentezza, [int]$Ospite = $Porta) {
    $argomenti = @("--name=$Nome", "--port=$Ospite", "--local-port=$Locale", "--timeout=$TimeoutSec", "--steps-dir=$passi",
        ('--saves-dir=' + (Join-Path $Cartella "$Cartellina/salvataggi")))
    if ($Lentezza -gt 0) { $argomenti += @("--delay-msec=$Lentezza", "--delay-port=$($Locale + 1)") }
    return Start-ProcessoProva 'test-combattimento' $Nome 'res://test/rete/combat_probe.tscn' $argomenti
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
    $processi += Start-Copia 'ospite' 'ospite' 0 0
    Wait-Passo 'aperta' 60 $processi
    $processi += Start-Copia 'aldo' 'aldo' ($Porta + 1) $Ritardo
    $processi += Start-Copia 'bruna' 'bruna' ($Porta + 4) $Ritardo
    Wait-Passo 'vite-3' 150 $processi
    $processi += Start-Copia 'carla' 'carla' ($Porta + 7) 0
    Wait-Passo 'bruna-caduta' 60 $processi
    $processi += Start-Copia 'bruna-2' 'bruna' ($Porta + 8) $Ritardo
    $limite = $inizio.AddSeconds($TimeoutSec + 15)
    foreach ($voce in $processi) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
    }

    # I nemici in rete (SNZ-21): un'altra partita, sulle porte da Porta+11.
    $nemici = @()
    $nemici += Start-Copia 'ospite-nemici' 'ospite-nemici' 0 0 ($Porta + 11)
    $processi += $nemici
    Wait-Passo 'n-aperta' 60 $nemici
    $nemici += Start-Copia 'dario' 'dario' ($Porta + 12) $Ritardo ($Porta + 11)
    $nemici += Start-Copia 'enea' 'enea' ($Porta + 20) $Ritardo ($Porta + 11)
    $processi += $nemici[1..2]
    $limite = (Get-Date).AddSeconds($TimeoutSec + 15)
    foreach ($voce in $nemici) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
    }

    # La morte in rete (SNZ-42): un'altra partita, sulle porte da Porta+15.
    $morte = @()
    $morte += Start-Copia 'ospite-morte' 'ospite-morte' 0 0 ($Porta + 15)
    $processi += $morte
    Wait-Passo 'm-aperta' 60 $morte
    $morte += Start-Copia 'elio' 'elio' ($Porta + 16) $Ritardo ($Porta + 15)
    $morte += Start-Copia 'fulvia' 'fulvia' ($Porta + 19) 0 ($Porta + 15)
    $processi += $morte[1..2]
    $limite = (Get-Date).AddSeconds($TimeoutSec + 15)
    foreach ($voce in $morte) {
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
    Show-Righe $voce.Log '\[test-combattimento\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 11) { $codice = 1 }

Write-Host "test-combattimento: codice $codice"
exit $codice
