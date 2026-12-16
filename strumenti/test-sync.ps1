# strumenti/test-sync: la prova a piu' processi di T-010 (sincronizzazione), livello 3 dei test.
# Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia quattro copie headless del
# gioco (res://test/rete/sync_probe.tscn, che usa la scena principale e la scena di gioco vere), ognuna
# con la sua cartella dei salvataggi: l'ospite e tre client (4 giocatori), ognuno con un bot che cammina.
# L'ospite conduce e controlla (dettagli in gioco/test/rete/SyncProbe.cs):
#   - c3 entra tardi, dopo che l'ospite ha fatto nascere le entita', ne ha tolta una e ha fatto
#     raccogliere un oggetto: riceve quelle che ci sono e non vede mai quelle gia' sparite;
#   - ognuno dei 4 si muove e gli altri 3 vedono muoversi la sua pedina entro mezzo secondo;
#   - un client salta di 25 m: l'ospite rifiuta e lo riporta all'ultima posizione buona;
#   - lo stesso client sale la scala, va sul soppalco e cade dal bordo: nessun rifiuto, e gli altri lo vedono
#     all'altezza giusta; poi dice di salire per aria e l'ospite lo riporta giu' (SNZ-110);
#   - un altro client corre, e colpisce correndo: nessun rifiuto, e gli altri lo vedono correre; piu' in fretta
#     della regola o all'indietro l'ospite lo rifiuta (SNZ-111);
#   - chi era gia' accovacciato e' basso anche per c3; uno si accovaccia di corsa, passa sotto una trave e si
#     rialza: nessun rifiuto, e gli altri lo vedono basso; in piedi sotto la trave, o di corsa da accovacciato,
#     l'ospite lo rifiuta (SNZ-112);
#   - uno scivola in corsa: nessun rifiuto, e gli altri vedono la scivolata intera; piu' lunga della regola, o ripetuta
#     senza aspettare, l'ospite la rifiuta (SNZ-119);
#   - uno scatta: nessun rifiuto, e gli altri vedono tutta la strada, la posa e le scie; piu' lungo della regola, o ripetuto
#     senza aspettare, l'ospite lo rifiuta (SNZ-113);
#   - uno salta da fermo, camminando e di corsa: nessun rifiuto, e gli altri vedono stacco, volo, atterraggio e polvere;
#     piu' in alto della regola, sospeso per aria o due volte di fila in aria, l'ospite lo rifiuta (SNZ-118);
#   - un muro che c'e' solo sull'ospite, sulla strada di c1: chi lo attraversa accovacciato, scivolando, scattando o saltando e'
#     rifiutato, e la sua pedina non lo oltrepassa (SNZ-127);
#   - oggetti di prova contesi da piu' giocatori insieme: uno solo li prende, spariscono per tutti;
#   - per -DurataSec secondi bot a caso, entita' di prova che nascono, si muovono, "muoiono" e si
#     raccolgono; ogni 5 s lo stato di ogni client e' confrontato con quello dell'ospite;
#   - un client esce e la sua pedina sparisce per tutti; poi l'ospite chiude la partita.
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 47480; mai la 27450 del gioco). I client usano come
#                porta locale Porta+1 ... Porta+3.
#   -DurataSec   durata della corsa con i confronti (default 30, la prova corta che gira sempre).
#                La prova lunga del criterio "4 giocatori per 30 minuti" e' -DurataSec 1800 (facoltativa).
#   -Cartella    dove vanno salvataggi ed esito di ogni processo (default build/prove-sync; si svuota).
#   -TimeoutSec  tetto di tempo della prova (default DurataSec + 300); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
#   -FonteGuastaMs  prova della prova (SNZ-122): c2 smette di mandare i suoi stati per quei ms ogni secondo; la prova deve uscire rossa
#                con «fonte a salti che torna».
# Log: build/log/test-sync-*.log; esito dell'ospite in <Cartella>/esito.txt.
param(
    [int] $Porta = 47480,
    [int] $DurataSec = 30,
    [string] $Cartella = '',
    [int] $TimeoutSec = 0,
    [switch] $SenzaImport,
    [int] $FonteGuastaMs = 0
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 3 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($DurataSec -lt 10) { throw "-DurataSec almeno 10 (letto $DurataSec)." }
if ($TimeoutSec -le 0) { $TimeoutSec = $DurataSec + 300 }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-sync' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$pronto = Join-Path $Cartella 'pronto.txt'
$esito = Join-Path $Cartella 'esito.txt'
$tardi = Join-Path $Cartella 'tardi.txt'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$scena = 'res://test/rete/sync_probe.tscn'

function Start-Copia([string]$Nome, [string[]]$Argomenti) {
    return Start-ProcessoProva 'test-sync' $Nome $scena (@("--name=$Nome", "--port=$Porta", "--timeout=$TimeoutSec",
        ('--saves-dir=' + (Join-Path $Cartella "$Nome/salvataggi"))) + $Argomenti)
}

$processi = @()
$inizio = Get-Date
try {
    $processi += Start-Copia 'ospite' @('--role=host', "--ready-file=$pronto", "--late-file=$tardi", "--results-file=$esito", '--expect-joined=3', "--duration=$DurataSec")

    # L'ospite scrive il file quando e' nella scena di gioco.
    while (-not (Test-Path -LiteralPath $pronto)) {
        if ($processi[0].Processo.HasExited) { throw "L'ospite e' uscito prima di aprire la partita (build/log/test-sync-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 60) { throw 'La partita non si e'' aperta entro 60 s.' }
        Start-Sleep -Milliseconds 200
    }
    $indirizzo = "127.0.0.1:$Porta"
    foreach ($i in 1..2) {
        $guasta = if ($i -eq 2 -and $FonteGuastaMs -gt 0) { @("--sparse-source=$FonteGuastaMs") } else { @() }
        $processi += Start-Copia "c$i" (@('--role=client', "--local-port=$($Porta + $i)", "--target=$indirizzo") + $guasta)
    }

    # c3 entra tardi: quando l'ospite ha gia' fatto nascere, togliere e raccogliere qualcosa.
    while (-not (Test-Path -LiteralPath $tardi)) {
        if ($processi[0].Processo.HasExited) { throw "L'ospite e' uscito prima di far entrare c3 (build/log/test-sync-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 120) { throw 'L''ospite non ha fatto entrare c3 entro 120 s.' }
        Start-Sleep -Milliseconds 200
    }
    $processi += Start-Copia 'c3' @('--role=client', "--local-port=$($Porta + 3)", "--target=$indirizzo")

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
    if ($voce.Nome -ne 'ospite') { Show-Righe $voce.Log '\[test-sync\]' }
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
Show-Righe 'test-sync-ospite.log' '\[test-sync\]'
if ($processi.Count -lt 4) { $codice = 1 }
Write-Host "test-sync: codice $codice"
exit $codice
