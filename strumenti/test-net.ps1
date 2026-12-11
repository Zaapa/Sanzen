# strumenti/test-net: prova tecnica della rete (T-059, ARCHITETTURA 6.7), livello 3 dei test.
# Avvia sulla stessa macchina, senza finestre, un ospite e quattro client headless di
# res://test/rete/net_probe.tscn, tutti su 127.0.0.1:
#   c1  luogo A, col solo codice d'invito scritto dall'ospite      -> accolto
#   c2  luogo B, con l'indirizzo ip:porta scritto a mano            -> accolto
#   c3  protocolVersion diverso                                     -> rifiutato, "Versione diversa"
#   c4  stesso protocolVersion, contentHash diverso                 -> rifiutato, "Dati di gioco diversi"
# L'ospite conduce la prova (ingressi, repliche filtrate per luogo, cambio di luogo, latenza) e
# chiude col codice dell'esito. Esce con 0 se l'ospite e ogni client chiudono con 0.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 47450; mai la 27450 del gioco). I client usano
#                come porta locale Porta+1 ... Porta+4.
#   -Upnp        finto-ko (default: il router finto fallisce), finto-ok (riesce, indirizzo
#                pubblico 203.0.113.7), vero (SOLO la persona: parla col router di casa, apre la
#                porta e la toglie a fine prova; lista di collaudo di T-059).
#   -Scambi      andata e ritorno misurati per client (default 120).
#   -Fps         tetto di fotogrammi di ogni processo (default 60, come il gioco).
#   -Cartella    dove vanno codice d'invito ed esito (default build/prove-rete).
#   -TimeoutSec  tetto di tempo della prova (default 120); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-net-*.log; esito dell'ospite in <Cartella>/esito.txt.
param(
    [int] $Porta = 47450,
    [ValidateSet('finto-ko', 'finto-ok', 'vero')] [string] $Upnp = 'finto-ko',
    [int] $Scambi = 120,
    [int] $Fps = 60,
    [string] $Cartella = '',
    [int] $TimeoutSec = 120,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -eq 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-rete' }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$invito = Join-Path $Cartella 'invito.txt'
$esito = Join-Path $Cartella 'esito.txt'
Remove-Item -LiteralPath $invito, $esito -ErrorAction SilentlyContinue

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
$godot = Get-GodotPath
$scena = 'res://test/rete/net_probe.tscn'
$protocollo = '1'
$hash = 'prova-t059-dati-a'

# Avvia un processo della prova in background, senza finestra, con l'uscita su file.
function Start-Processo([string]$Nome, [string[]]$ArgomentiProva) {
    $argomenti = @('--headless', '--path', $script:Gioco, $scena, '--log-file', (Join-Path $script:Log "test-net-$Nome-godot.log"), '--') + $ArgomentiProva
    $fileLog = Join-Path $script:Log "test-net-$Nome.log"
    $riga = (@($godot) + $argomenti | ForEach-Object { ConvertTo-ArgomentoCmd $_ }) -join ' '
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
    $info.Arguments = '/d /s /c "' + $riga + ' > ' + (ConvertTo-ArgomentoCmd $fileLog) + ' 2>&1"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $script:Radice
    $appData = Join-Path $script:Build 'prove-appdata'
    New-Item -ItemType Directory -Force -Path $appData | Out-Null
    $info.EnvironmentVariables['APPDATA'] = $appData
    $p = [System.Diagnostics.Process]::Start($info)
    Write-Host "avviato $Nome (PID $($p.Id))"
    return [pscustomobject]@{ Nome = $Nome; Processo = $p; Log = "test-net-$Nome.log" }
}

$comuni = @("--fps=$Fps", "--timeout=$TimeoutSec")
$processi = @()
$inizio = Get-Date
try {
    $processi += Start-Processo 'ospite' (@('--role=host', '--bind=127.0.0.1', "--port=$Porta", "--protocol=$protocollo",
        "--content-hash=$hash", "--upnp=$Upnp", "--invite-file=$invito", "--results-file=$esito", "--pings=$Scambi",
        '--expect-joined=2', '--expect-rejections=content_mismatch,version_mismatch') + $comuni)

    # Il codice d'invito lo scrive l'ospite quando ascolta.
    while (-not (Test-Path -LiteralPath $invito)) {
        if ($processi[0].Processo.HasExited) { throw "L'ospite e' uscito prima di scrivere il codice d'invito (build/log/test-net-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 60) { throw 'Il codice d''invito non e'' arrivato entro 60 s.' }
        Start-Sleep -Milliseconds 200
    }
    $codiceInvito = (Get-Content -LiteralPath $invito -Raw).Trim()
    Write-Host "codice d'invito: $codiceInvito"
    $indirizzo = "127.0.0.1:$Porta"

    $processi += Start-Processo 'c1' (@('--role=client', '--name=c1', '--location=A', "--invite=$codiceInvito",
        "--local-port=$($Porta + 1)", "--protocol=$protocollo", "--content-hash=$hash", '--expect=join') + $comuni)
    $processi += Start-Processo 'c2' (@('--role=client', '--name=c2', '--location=B', "--address=$indirizzo",
        "--local-port=$($Porta + 2)", "--protocol=$protocollo", "--content-hash=$hash", '--expect=join') + $comuni)
    $processi += Start-Processo 'c3' (@('--role=client', '--name=c3', '--location=A', "--address=$indirizzo",
        "--local-port=$($Porta + 3)", '--protocol=2', "--content-hash=$hash", '--expect=version_mismatch') + $comuni)
    $processi += Start-Processo 'c4' (@('--role=client', '--name=c4', '--location=A', "--address=$indirizzo",
        "--local-port=$($Porta + 4)", "--protocol=$protocollo", '--content-hash=prova-t059-dati-b', '--expect=content_mismatch') + $comuni)

    $limite = $inizio.AddSeconds($TimeoutSec + 15)
    foreach ($voce in $processi) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
    }
}
finally {
    # Chi non ha finito si chiude per PID, col suo albero: solo i processi avviati qui.
    foreach ($voce in $processi) {
        if (-not $voce.Processo.HasExited) {
            Write-Host "Tempo scaduto: chiudo $($voce.Nome) (PID $($voce.Processo.Id)) e i suoi figli."
            & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $voce.Processo.Id /T /F | Out-Null
            $voce.Processo.WaitForExit()
        }
    }
}

$codice = 0
foreach ($voce in $processi) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    if ($voce.Nome -ne 'ospite') { Show-Righe $voce.Log '\[test-net\]' }
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
Show-Righe 'test-net-ospite.log' '\[test-net\]'
if ($processi.Count -lt 5) { $codice = 1 }
Write-Host "test-net: codice $codice"
exit $codice
