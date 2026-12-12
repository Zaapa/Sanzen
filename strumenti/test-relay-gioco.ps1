# strumenti/test-relay-gioco: la prova a piu' processi di R-3 (SNZ-68), livello 3 dei test (ARCHITETTURA 9.5).
# Il relay vero (relay/Sanzen.Relay) come processo su 127.0.0.1, con porte di prova e una chiave del gruppo
# di prova generata al volo, e la prova di sincronizzazione di T-010 (res://test/rete/sync_probe.tscn, la
# scena principale vera) che passa dal relay. Tutto sul loopback, senza finestre, chiuso per PID.
#   - l'ospite prima prova «Ospita» col relay muto (porta di controllo senza nessuno): dopo 5 s «Relay non
#     raggiungibile» e il codice di formato 1; poi con una chiave sbagliata: «chiave sbagliata», formato 1;
#     poi senza chiave: il relay non si prova; infine con la chiave delle sue impostazioni: la partita si apre
#     sul relay e il codice d'invito e' di formato 2 (SNZ- + 40 caratteri), scritto in un file;
#   - c1 e c2 entrano con quel codice via relay (nessun indirizzo nella sottorete dell'ospite: subito il relay);
#   - c3, che entra tardi, e' «in rete locale» (ha 127.0.0.1 come l'ospite): entra diretto col tentativo breve;
#   - tutta la sincronizzazione di T-010 deve passare (confronti dello stato, tempi, salto, raccolte, uscita);
#   - chiusa la partita, c4 prova lo stesso codice: «Partita chiusa» (il relay risponde, la partita non c'e' piu');
#   - nei log del gioco non compaiono ne' la chiave del gruppo ne' il codice di formato 2 (porta il segreto);
#     nel log del relay la partita si apre e si chiude «ospite uscito».
# Esce con 0 se tutto passa.
#
# Parametri:
#   -PortaBase   la prima porta UDP (default 37440; mai la 27450 del gioco). Ospite PortaBase, client
#                PortaBase+1..+4, porta di controllo muta PortaBase+5, relay: client PortaBase+10,
#                controllo PortaBase+11, legami PortaBase+20..+27.
#   -DurataSec   durata della corsa con i confronti (default 20).
#   -Cartella    salvataggi, chiave di prova, configurazione del relay ed esiti (default build/prove-relay-gioco; si svuota).
#   -TimeoutSec  tetto di tempo della prova (default DurataSec + 180); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione del gioco (se appena fatte).
# Log: build/log/test-relay-gioco-*.log; esito dell'ospite in <Cartella>/esito.txt.
param(
    [int] $PortaBase = 37440,
    [int] $DurataSec = 20,
    [string] $Cartella = '',
    [int] $TimeoutSec = 0,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($PortaBase -le 27450 -and $PortaBase + 27 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -PortaBase.' }
if ($PortaBase -lt 1024 -or $PortaBase -gt 65500) { throw "Porta fuori intervallo: $PortaBase" }
if ($DurataSec -lt 10) { throw "-DurataSec almeno 10 (letto $DurataSec)." }
if ($TimeoutSec -le 0) { $TimeoutSec = $DurataSec + 180 }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-relay-gioco' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$prefisso = 'test-relay-gioco'
Get-ChildItem -LiteralPath $script:Log -Filter "$prefisso-*.log" -ErrorAction SilentlyContinue | Remove-Item -Force

$portaOspite = $PortaBase
$portaMuta = $PortaBase + 5
$portaClientRelay = $PortaBase + 10
$portaControllo = $PortaBase + 11
$primoLegame = $PortaBase + 20
$ultimoLegame = $PortaBase + 27

# La chiave del gruppo di prova: 128 bit casuali, solo in un file sotto la cartella della prova.
$byte = New-Object byte[] 16
$generatore = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$generatore.GetBytes($byte)
$generatore.Dispose()
$chiave = ([System.BitConverter]::ToString($byte) -replace '-', '').ToLowerInvariant()
$fileChiave = Join-Path $Cartella 'chiave-gruppo'
[System.IO.File]::WriteAllText($fileChiave, $chiave)
$configurazione = [ordered]@{
    enabled = $true; listenAddress = '127.0.0.1'; clientPort = $portaClientRelay; controlPort = $portaControllo
    linkPortFirst = $primoLegame; linkPortLast = $ultimoLegame; groupKeyFile = $fileChiave
    # Tutti i processi della prova hanno lo stesso IP (127.0.0.1): il limite di richieste per indirizzo e'
    # piu' largo di quello del server (5/s), dove ogni casa ha il suo.
    limits = [ordered]@{ maxMatches = 4; maxMatchesPerHostAddress = 1; maxLinksPerMatch = 4; matchMbitPerSecond = 6.0
        idleSeconds = 30; maxMatchHours = 12; requestsPerSecond = 50; failuresBeforeBlock = 5; failureWindowSeconds = 60
        blockMinutes = 10; clockSkewSeconds = 60 }
}
$fileConfigurazione = Join-Path $Cartella 'relay.json'
[System.IO.File]::WriteAllText($fileConfigurazione, ($configurazione | ConvertTo-Json -Depth 4))

# Il relay vero: build (senza restore: i pacchetti li ha gia' la macchina), poi l'eseguibile.
$progettoRelay = Join-Path $script:Radice 'relay/Sanzen.Relay/Sanzen.Relay.csproj'
$codice = Invoke-Limitato 'dotnet' @('build', $progettoRelay, '--no-restore', '-nodeReuse:false') 600 "$prefisso-build-relay.log"
if ($codice -ne 0) { Write-Host "Build del relay fallita (codice $codice): build/log/$prefisso-build-relay.log"; exit $codice }
$relayDll = Join-Path $script:Radice 'relay/Sanzen.Relay/bin/Debug/net10.0/Sanzen.Relay.dll'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$scena = 'res://test/rete/sync_probe.tscn'
$pronto = Join-Path $Cartella 'pronto.txt'
$tardi = Join-Path $Cartella 'tardi.txt'
$esito = Join-Path $Cartella 'esito.txt'
$fileCodice = Join-Path $Cartella 'codice.txt'
$relayComune = @('--relay-address=127.0.0.1', "--relay-client-port=$portaClientRelay", "--relay-control-port=$portaControllo", '--relay-poll=0.5')

function Start-Relay {
    $nomeLog = "$prefisso-relay.log"
    $riga = (@('dotnet', $relayDll, '--config', $fileConfigurazione) | ForEach-Object { ConvertTo-ArgomentoCmd $_ }) -join ' '
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
    $info.Arguments = '/d /s /c "' + $riga + ' > ' + (ConvertTo-ArgomentoCmd (Join-Path $script:Log $nomeLog)) + ' 2>&1"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $script:Radice
    $p = [System.Diagnostics.Process]::Start($info)
    Write-Host "avviato relay (PID $($p.Id))"
    return [pscustomobject]@{ Nome = 'relay'; Processo = $p; Log = $nomeLog }
}

function Start-Copia([string]$Nome, [string[]]$Argomenti) {
    return Start-ProcessoProva $prefisso $Nome $scena (@("--name=$Nome", "--port=$portaOspite", "--timeout=$TimeoutSec",
        ('--saves-dir=' + (Join-Path $Cartella "$Nome/salvataggi"))) + $relayComune + $Argomenti)
}

function Wait-File([string]$File, [object]$Ospite, [int]$Secondi, [string]$Cosa) {
    $inizio = Get-Date
    while (-not (Test-Path -LiteralPath $File)) {
        if ($Ospite.Processo.HasExited) { throw "L'ospite e' uscito prima di $Cosa (build/log/$prefisso-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt $Secondi) { throw "L'ospite non e' arrivato a $Cosa entro $Secondi s." }
        Start-Sleep -Milliseconds 200
    }
}

$relay = $null
$processi = @()
$c4 = $null
$controlli = @()
$inizio = Get-Date
try {
    $relay = Start-Relay
    while (-not (Select-String -LiteralPath (Join-Path $script:Log $relay.Log) -SimpleMatch 'avvio:' -Quiet -ErrorAction SilentlyContinue)) {
        if ($relay.Processo.HasExited) { throw "Il relay e' uscito all'avvio (build/log/$($relay.Log))." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 30) { throw 'Il relay non e'' partito entro 30 s.' }
        Start-Sleep -Milliseconds 200
    }

    $ospite = Start-Copia 'ospite' @('--role=host', "--ready-file=$pronto", "--late-file=$tardi", "--results-file=$esito",
        "--invite-file=$fileCodice", '--expect-joined=3', '--expect-via-relay=2', "--duration=$DurataSec", "--group-key-file=$fileChiave",
        '--relay-checks', "--relay-dead-port=$portaMuta", "--relay-link-ports=$primoLegame-$ultimoLegame")
    $processi += $ospite
    Wait-File $pronto $ospite 90 'aprire la partita sul relay'
    $codiceInvito = (Get-Content -LiteralPath $fileCodice -Raw).Trim()
    $formato2 = $codiceInvito -match '^SNZ-[A-Z2-7]{40}$'
    $controlli += [pscustomobject]@{ Ok = $formato2; Testo = "codice d'invito di formato 2 (SNZ- + 40 caratteri): $formato2" }

    foreach ($i in 1..2) {
        $processi += Start-Copia "c$i" @('--role=client', "--local-port=$($portaOspite + $i)", "--target=$codiceInvito", '--lan=none')
    }
    Wait-File $tardi $ospite 120 'far entrare c3'
    $processi += Start-Copia 'c3' @('--role=client', "--local-port=$($portaOspite + 3)", "--target=$codiceInvito", '--lan=loopback')

    $limite = $inizio.AddSeconds($TimeoutSec)
    foreach ($voce in $processi) {
        $restano = [int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)
        [void]$voce.Processo.WaitForExit($restano)
    }

    # La partita e' chiusa (CLOSE al relay): lo stesso codice non fa piu' entrare.
    $c4 = Start-Copia 'c4' @('--role=client', "--local-port=$($portaOspite + 4)", "--target=$codiceInvito", '--lan=none', '--expect-fail=join.match_closed')
    [void]$c4.Processo.WaitForExit(60000)
}
finally {
    $tutti = @($processi)
    if ($null -ne $c4) { $tutti += $c4 }
    Stop-ProcessiProva $tutti
    if ($null -ne $relay -and -not $relay.Processo.HasExited) {
        Write-Host "Chiudo il relay (PID $($relay.Processo.Id))."
        & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $relay.Processo.Id /T /F | Out-Null
        $relay.Processo.WaitForExit()
    }
}

$codice = 0
$tutti = @($processi)
if ($null -ne $c4) { $tutti += $c4 }
foreach ($voce in $tutti) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    if ($voce.Nome -ne 'ospite') { Show-Righe $voce.Log '\[test-sync\]' }
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
Show-Righe "$prefisso-ospite.log" '\[test-sync\]'

# Il relay: la partita aperta e chiusa dall'ospite; nessun IP intero, chiave o segreto nel suo log.
$logRelay = Join-Path $script:Log "$prefisso-relay.log"
$aperta = [bool](Select-String -LiteralPath $logRelay -Pattern 'partita \d+ aperta' -Quiet)
$chiusa = [bool](Select-String -LiteralPath $logRelay -Pattern 'partita \d+ chiusa \(ospite uscito\).*client 2' -Quiet)
$controlli += [pscustomobject]@{ Ok = $aperta -and $chiusa; Testo = "log del relay: partita aperta $aperta, chiusa dall'ospite con 2 client via relay $chiusa" }
Show-Righe "$prefisso-relay.log" 'partita|rifiuti|bloccato'

# Nei log non compaiono la chiave del gruppo ne' il codice di formato 2 (che porta il segreto di partita).
$codiceCorpo = ''
if ($formato2) { $codiceCorpo = $codiceInvito.Substring(4) }
$trapelati = @(Get-ChildItem -LiteralPath $script:Log -Filter "$prefisso-*.log" | Where-Object {
    $testo = Get-Content -LiteralPath $_.FullName -Raw
    ($null -ne $testo) -and ($testo.ToLowerInvariant().Contains($chiave) -or ($codiceCorpo -ne '' -and $testo.ToUpperInvariant().Contains($codiceCorpo)))
} | ForEach-Object { $_.Name })
$controlli += [pscustomobject]@{ Ok = $trapelati.Count -eq 0; Testo = "chiave del gruppo e codice di formato 2 assenti dai log: $($trapelati.Count -eq 0) $($trapelati -join ', ')" }

foreach ($c in $controlli) {
    Write-Host ("[test-relay-gioco] " + $(if ($c.Ok) { 'OK ' } else { 'FALLITO ' }) + $c.Testo)
    if (-not $c.Ok) { $codice = 1 }
}
if ($processi.Count -lt 4 -or $null -eq $c4) { $codice = 1 }
Write-Host "test-relay-gioco: codice $codice"
exit $codice
