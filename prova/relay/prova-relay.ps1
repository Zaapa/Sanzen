# prova/relay/prova-relay: la prova tecnica del relay (card R-1, SNZ-66). E' una PROVA, non una suite:
# il relay qui e' quello di prova (prova/relay/RelayProva), non il servizio sanzen-relay di R-2.
# Tutto sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1); nessun router, nessun UPnP.
#
# Fa due corse della prova di sincronizzazione di T-010 (res://test/rete/sync_probe.tscn: ospite + 3
# client headless coi bot, c3 che entra tardi, i confronti dello stato ogni 5 s):
#   1. diretto:   i client si collegano all'ospite come oggi;
#   2. via relay: il relay di prova ascolta su 127.0.0.1; i client si collegano alla sua porta client e
#      mandano JOIN dal socket ENet (SocketSend); l'ospite interroga il controllo e manda BIND dal suo
#      socket ENet; il relay inoltra con una porta propria per client; dopo il terzo BIND manda all'ospite
#      14 datagrammi non ENet. Il relay misura banda e tempo d'inoltro.
# Ogni processo misura il traffico ENet e l'andata-ritorno: le righe "misura:" si confrontano fra le corse.
# Esce con 0 se ogni processo di entrambe le corse chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -PortaBase   prima porta UDP della prova (default 49600; usa PortaBase .. PortaBase+43). Diretto: ospite
#                +10, client +11..+13. Relay: porta client +20, controllo +21, legami +30..+37, porta
#                sconosciuta dei datagrammi non ENet +39, ospite +40, client +41..+43.
#   -DurataSec   durata della corsa coi bot di ogni prova (default 30).
#   -Entita      nemici di prova in piu' che l'ospite fa nascere e lascia fino alla fine (default 0; con 26 i corpi
#                nel luogo sono circa 30 + 4 pedine, come la stima di RELAY.md, par. 2).
#   -Modo        Entrambi (default), Diretto o Relay.
#   -Cartella    salvataggi ed esiti (default build/prove-relay; si svuota).
#   -SenzaImport salta compilazione e importazione del gioco (se appena fatte).
# Log: build/log/prova-relay-*.log (il relay in prova-relay-relay.log).
param(
    [int] $PortaBase = 49600,
    [int] $DurataSec = 30,
    [int] $Entita = 0,
    [ValidateSet('Entrambi', 'Diretto', 'Relay')] [string] $Modo = 'Entrambi',
    [string] $Cartella = '',
    [switch] $SenzaImport
)
. "$PSScriptRoot/../../strumenti/comune.ps1"
Initialize-Ambiente

if ($PortaBase -le 27450 -and $PortaBase + 43 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -PortaBase.' }
if ($PortaBase -lt 1024 -or $PortaBase -gt 65480) { throw "Porta fuori intervallo: $PortaBase" }
if ($DurataSec -lt 10) { throw "-DurataSec almeno 10 (letto $DurataSec)." }
$TimeoutSec = $DurataSec + 150
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-relay' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

# Il relay di prova: restore senza rete (da una cartella di pacchetti vuota: non ne usa), poi build.
$progettoRelay = Join-Path $PSScriptRoot 'RelayProva/RelayProva.csproj'
$vuota = Join-Path $script:Build 'nuget-vuoto'
New-Item -ItemType Directory -Force -Path $vuota | Out-Null
$codice = Invoke-Limitato 'dotnet' @('restore', $progettoRelay, '--source', $vuota, '-nodeReuse:false') 300 'prova-relay-restore.log'
if ($codice -eq 0) { $codice = Invoke-Limitato 'dotnet' @('build', $progettoRelay, '--no-restore', '-nodeReuse:false') 300 'prova-relay-build.log' }
if ($codice -ne 0) { Write-Host "Build del relay di prova fallita (codice $codice): build/log/prova-relay-build.log"; exit $codice }
$relayExe = Join-Path $PSScriptRoot 'RelayProva/bin/Debug/net10.0/RelayProva.exe'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$scena = 'res://test/rete/sync_probe.tscn'

function Start-Relay([string[]]$Argomenti) {
    $fileLog = Join-Path $script:Log 'prova-relay-relay.log'
    $riga = (@($relayExe) + $Argomenti | ForEach-Object { ConvertTo-ArgomentoCmd $_ }) -join ' '
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
    $info.Arguments = '/d /s /c "' + $riga + ' > ' + (ConvertTo-ArgomentoCmd $fileLog) + ' 2>&1"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $script:Radice
    $p = [System.Diagnostics.Process]::Start($info)
    Write-Host "avviato relay (PID $($p.Id))"
    return [pscustomobject]@{ Nome = 'relay'; Processo = $p; Log = 'prova-relay-relay.log' }
}

# Una corsa: ospite, c1 e c2, poi c3 quando l'ospite lo chiede. Restituisce 0 se tutto e' andato.
function Invoke-Corsa([string]$Nome, [int]$PortaOspite, [string]$Bersaglio, [string[]]$ExtraOspite, [string[]]$ExtraClient, [object]$Relay) {
    $dir = Join-Path $Cartella $Nome
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $pronto = Join-Path $dir 'pronto.txt'
    $tardi = Join-Path $dir 'tardi.txt'
    $prefisso = "prova-relay-$Nome"
    $processi = @()
    if ($null -ne $Relay) { $processi += $Relay }
    $inizio = Get-Date
    try {
        $comune = @("--port=$PortaOspite", "--timeout=$TimeoutSec")
        $processi += Start-ProcessoProva $prefisso 'ospite' $scena (@('--name=ospite', '--role=host', "--saves-dir=$(Join-Path $dir 'ospite/salvataggi')",
                "--ready-file=$pronto", "--late-file=$tardi", "--results-file=$(Join-Path $dir 'esito.txt')", '--expect-joined=3', "--duration=$DurataSec", "--extra-movers=$Entita") + $comune + $ExtraOspite)
        $ospite = $processi[-1]
        while (-not (Test-Path -LiteralPath $pronto)) {
            if ($ospite.Processo.HasExited) { throw "L'ospite e' uscito prima di aprire la partita (build/log/$prefisso-ospite.log)." }
            if (((Get-Date) - $inizio).TotalSeconds -gt 60) { throw 'La partita non si e'' aperta entro 60 s.' }
            Start-Sleep -Milliseconds 200
        }
        foreach ($i in 1..3) {
            if ($i -eq 3) {
                while (-not (Test-Path -LiteralPath $tardi)) {
                    if ($ospite.Processo.HasExited) { throw "L'ospite e' uscito prima di far entrare c3 (build/log/$prefisso-ospite.log)." }
                    if (((Get-Date) - $inizio).TotalSeconds -gt 120) { throw 'L''ospite non ha fatto entrare c3 entro 120 s.' }
                    Start-Sleep -Milliseconds 200
                }
            }
            $processi += Start-ProcessoProva $prefisso "c$i" $scena (@("--name=c$i", '--role=client', "--saves-dir=$(Join-Path $dir "c$i/salvataggi")",
                    "--local-port=$($PortaOspite + $i)", "--target=$Bersaglio") + $comune + $ExtraClient)
        }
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

    $esito = 0
    foreach ($voce in $processi) {
        $voce.Processo.WaitForExit()
        $uscita = $voce.Processo.ExitCode
        $errori = @(Get-ErroriGodot $voce.Log)
        $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
        Write-Host "$Nome/$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
        if ($uscita -ne 0 -or $errori.Count -gt 0) { $esito = 1 }
    }
    if ($processi.Count -lt 4) { $esito = 1 }
    foreach ($voce in $processi) {
        Show-Righe $voce.Log '(\[relay-prova\] (JOIN|BIND|primo|datagramma da|mandati|totale|tempo|MISURA))|(\[test-sync\] .*(misura:|peer ENet|si muove:|nemici di prova in|finale con 4|FALLIT|RIUSCITA))'
    }
    return $esito
}

$codice = 0
if ($Modo -ne 'Relay') {
    $porta = $PortaBase + 10
    $codice = [Math]::Max($codice, (Invoke-Corsa 'diretto' $porta "127.0.0.1:$porta" @() @() $null))
}
if ($Modo -ne 'Diretto') {
    $porta = $PortaBase + 40
    $partita = Get-Random -Minimum 1 -Maximum 2000000000
    $byte = New-Object byte[] 8
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($byte)
    $rng.Dispose()
    $segreto = ([System.BitConverter]::ToString($byte)) -replace '-', ''
    $relay = "127.0.0.1:$($PortaBase + 20):$($PortaBase + 21)"
    $credenziali = @("--relay=$relay", "--relay-match=$partita", "--relay-secret=$segreto")
    $proc = Start-Relay @("--client-port=$($PortaBase + 20)", "--control-port=$($PortaBase + 21)", "--link-port=$($PortaBase + 30)", '--links=8',
        "--junk-port=$($PortaBase + 39)", "--match=$partita", "--secret=$segreto", "--host-enet-port=$porta", '--full-links=3',
        '--junk-after=3', '--junk-delay=3', '--idle-exit=3', "--timeout=$($TimeoutSec + 30)")
    $codice = [Math]::Max($codice, (Invoke-Corsa 'relay' $porta "127.0.0.1:$($PortaBase + 20)" $credenziali $credenziali $proc))
}
Write-Host "prova-relay: codice $codice"
exit $codice
