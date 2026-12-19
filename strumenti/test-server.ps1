# strumenti/test-server: il server dedicato (SD-1 SNZ-291, modalita' server SD-2 SNZ-292), livello 3 dei test (ARCHITETTURA 9.5).
# Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1):
#   relay    il relay vero (relay/Sanzen.Relay) con porte di prova e una chiave di prova generata al volo;
#   server   il gioco vero, la scena principale con "--headless -- --server --cartella=<cartella>": nessun codice di prova. Legge
#            server.json (partita "nuova", iscrizioni aperte, salvataggio ogni 6 s, 3 copie di riserva), crea la partita senza
#            personaggio proprio, scrive il suo id in server.json, la apre sul relay e scrive il codice (formato 2, 0.0.0.0:0) nel
#            suo file;
#   aldo, bruna (res://test/rete/server_probe.tscn) entrano col codice via relay, creano il personaggio, controllano che il
#            server non abbia un personaggio, si vedono, si muovono, chiedono un nemico dalla console e lo colpiscono, escono;
#   poi il server resta vuoto -VuotoSec secondi: la partita non cambia (niente tempo, niente salvataggi);
#   relay-2  il relay si ferma e riparte (SNZ-295): il server riprende da solo la partita fissa col CLAIM, e il codice d'invito
#            resta lo stesso;
#   aldo-2, bruna-2  le stesse cartelle (lo stesso memberId) rientrano: ritrovano il personaggio dov'erano usciti, e l'ora del
#            gioco quasi uguale a quella dell'uscita (il mondo era fermo);
#   Ctrl+Break al server (il segnale di chiusura, come Ctrl+C o systemctl stop): salva ed esce;
#   server-2 la stessa cartella con "acceptNewMembers": false: riprende la partita di server.json;
#   carla    un giocatore nuovo: resta nel menu con "Questa partita non accoglie nuovi giocatori";
#   dario    una copia della versione 0.0.1 (SNZ-342): resta nel menu con "Versione diversa" e la versione del server;
#   aldo-3   un membro: entra e resta; al Ctrl+Break del server torna al menu con "Il server si e' fermato", e il server lo salva.
# La partita del server e' la partita fissa del relay (SNZ-295): numero e segreto nella configurazione del relay, chiave del server
# diversa da quella del gruppo; il codice d'invito e' lo stesso dopo il riavvio del relay e dopo quello del server.
# Lo script misura la memoria e il processore del server, controlla la partita e le copie di riserva sul disco del server, e cerca
# nei registri del server memberId interi, la chiave e il codice d'invito (L-1).
# Esce con 0 se ogni client chiude con 0, senza righe d'errore del motore, e i controlli passano.
#
# Parametri:
#   -PortaBase   la prima porta UDP (default 54300; mai la 27450 del gioco ne' la 27480 del server). Server PortaBase,
#                client PortaBase+1..+7, relay: client PortaBase+10, controllo PortaBase+11, legami PortaBase+20..+27.
#   -VuotoSec    per quanti secondi il server resta vuoto, prima e dopo i giocatori (default 15).
#   -Cartella    cartella del server, chiave di prova, configurazione del relay, misure ed esiti (default build/prove-server; si svuota).
#   -TimeoutSec  tetto di tempo della prova (default 900); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione del gioco (se appena fatte).
#   -Solo boss   solo la prova del boss in gruppo (SNZ-394): relay e server come sopra, poi aldo entra e chiede il boss dalla console,
#                bruna entra a scontro in corso; il buio lo vedono tutti e due insieme, nero per almeno 3 s, e l'Editto chiama un goblin
#                in piu' con due giocatori, mai oltre il tetto dei vivi. Poi Ctrl+Break al server.
#   -Solo difficolta  la difficolta' secondo i giocatori (SNZ-22): aldo entra da solo e chiede un nemico (vita della specie); entra
#                bruna, e il nemico chiesto dopo ha la vita di 2 giocatori, il primo no; poi aldo li porta al piano 1, dove ogni punto
#                pieno fa nascere piu' nemici con la vita di 2 giocatori, e il server scrive che i giocatori collegati sono 2.
#   -Solo passaggi  solo i passaggi del dungeon chiesti da un client (SNZ-400): relay e server come sopra; aldo va al piano 1 con la
#                console, prova la discesa da lontano (il server non la usa), esce dall'ingresso all'altare della citta', entra dal portale
#                nel piano 1, cammina fino alla discesa e scende al piano 2; bruna arriva ogni volta col gruppo. Poi (SNZ-405) bruna non va
#                piu' dove il server la porta: aldo torna al piano 1 con la console, e l'uscita il server prima la scarta e, passato il tetto
#                relay.gatherSeconds, la usa lo stesso. SNZ-350: portati al piano 1 dalla console ricevono l'arma di base della classe;
#                all'altare bruna sceglie la classe corpo a corpo, aldo dal portale quella a distanza, e nel piano 1 ognuno ha la sua arma.
#                SNZ-409: bruna sceglie prima la classe a distanza; al portale di aldo il server apre la chiamata all'altare, aldo vede
#                "in attesa di" bruna, a bruna si apre la scelta e prende quella corpo a corpo; solo allora il server porta tutti.
#                Poi Ctrl+Break al server.
#   -Solo estrazione  l'estrazione chiesta da un client (SNZ-404): relay e server come sopra; aldo va al piano 1 con la console e bruna
#                arriva col gruppo; da lontano il server non estrae aldo, poi aldo cammina fino al punto d'estrazione della stanza di
#                riposo, lo usa e conferma, e il server porta solo lui all'altare della citta'; bruna resta nel piano 1, poi va al
#                piano 2 con la console e aldo resta in citta'. Poi Ctrl+Break al server.
# Log: build/log/test-server-*.log; misure in <Cartella>/misure.txt.
param(
    [int] $PortaBase = 54300,
    [int] $VuotoSec = 15,
    [string] $Cartella = '',
    [int] $TimeoutSec = 900,
    [switch] $SenzaImport,
    [ValidateSet('', 'boss', 'difficolta', 'passaggi', 'estrazione')] [string] $Solo = ''
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

foreach ($vietata in 27450, 27480) {
    if ($PortaBase -le $vietata -and $PortaBase + 27 -ge $vietata) { throw "La prova non usa la porta $vietata del gioco: scegli un'altra -PortaBase." }
}
if ($PortaBase -lt 1024 -or $PortaBase -gt 65500) { throw "Porta fuori intervallo: $PortaBase" }
if ($VuotoSec -lt 10) { throw "-VuotoSec almeno 10 (letto $VuotoSec)." }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-server' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null
$prefisso = 'test-server'
Get-ChildItem -LiteralPath $script:Log -Filter "$prefisso-*.log" -ErrorAction SilentlyContinue | Remove-Item -Force

$portaServer = $PortaBase
$portaClientRelay = $PortaBase + 10
$portaControllo = $PortaBase + 11
$primoLegame = $PortaBase + 20
$ultimoLegame = $PortaBase + 27
$cartellaServer = Join-Path $Cartella 'server'
New-Item -ItemType Directory -Force -Path $cartellaServer | Out-Null

# Le chiavi di prova, casuali, solo in file sotto la cartella della prova: la chiave del gruppo (del relay), la chiave del server
# (la stessa nel file del relay e in quello del server, qui uno solo) e il segreto della partita fissa (64 bit).
function New-Esadecimale([int]$Quanti) {
    $byte = New-Object byte[] $Quanti
    $generatore = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $generatore.GetBytes($byte)
    $generatore.Dispose()
    return ([System.BitConverter]::ToString($byte) -replace '-', '').ToLowerInvariant()
}
$chiave = New-Esadecimale 16
$fileChiave = Join-Path $cartellaServer 'chiave-server'
[System.IO.File]::WriteAllText($fileChiave, $chiave)
$chiaveGruppo = New-Esadecimale 16
$fileChiaveGruppo = Join-Path $Cartella 'chiave-gruppo'
[System.IO.File]::WriteAllText($fileChiaveGruppo, $chiaveGruppo)
$segreto = New-Esadecimale 8
$fileSegreto = Join-Path $Cartella 'segreto-server'
[System.IO.File]::WriteAllText($fileSegreto, $segreto)
$partitaFissa = 20260 + ($PortaBase % 1000)
$configurazione = [ordered]@{
    enabled = $true; listenAddress = '127.0.0.1'; clientPort = $portaClientRelay; controlPort = $portaControllo
    linkPortFirst = $primoLegame; linkPortLast = $ultimoLegame; groupKeyFile = $fileChiaveGruppo
    fixedMatches = @([ordered]@{ matchNumber = $partitaFissa; secretFile = $fileSegreto; serverKeyFile = $fileChiave; maxLinks = 4 })
    limits = [ordered]@{ maxMatches = 4; maxMatchesPerHostAddress = 1; maxLinksPerMatch = 4; matchMbitPerSecond = 6.0
        idleSeconds = 30; maxMatchHours = 12; requestsPerSecond = 50; failuresBeforeBlock = 5; failureWindowSeconds = 60
        blockMinutes = 10; clockSkewSeconds = 60; fixedLeaseHours = 12 }
}
$fileConfigurazione = Join-Path $Cartella 'relay.json'
[System.IO.File]::WriteAllText($fileConfigurazione, ($configurazione | ConvertTo-Json -Depth 4))

# server.json, come lo scrive la persona dal modello del pacchetto (server/server.esempio.json, SNZ-293): i due valori da
# riempire (relayMatch e relayAddress), e poi le porte di prova, il loopback e i tempi corti della prova. Il resto resta del
# modello: la partita nuova, la chiave in chiave-server, le iscrizioni aperte, il mondo fermo senza giocatori.
$fileServerJson = Join-Path $cartellaServer 'server.json'
$copieTenute = 3
$impostazioniServer = [System.IO.File]::ReadAllText((Join-Path $script:Radice 'server/server.esempio.json')) | ConvertFrom-Json
$impostazioniServer.relayMatch = $partitaFissa
$impostazioniServer.relayAddress = '127.0.0.1'
$impostazioniServer.campaignName = 'Sanzen di prova'
$impostazioniServer.port = $portaServer
$impostazioniServer.bindAddress = '127.0.0.1'
$impostazioniServer.relayClientPort = $portaClientRelay
$impostazioniServer.relayControlPort = $portaControllo
$impostazioniServer.autosaveMinutes = 0.1
$impostazioniServer.backupsKept = $copieTenute
[System.IO.File]::WriteAllText($fileServerJson, ($impostazioniServer | ConvertTo-Json))

$progettoRelay = Join-Path $script:Radice 'relay/Sanzen.Relay/Sanzen.Relay.csproj'
$codice = Invoke-Limitato 'dotnet' @('build', $progettoRelay, '--no-restore', '-nodeReuse:false') 600 "$prefisso-build-relay.log"
if ($codice -ne 0) { Write-Host "Build del relay fallita (codice $codice): build/log/$prefisso-build-relay.log"; exit $codice }
$relayDll = Join-Path $script:Radice 'relay/Sanzen.Relay/bin/Debug/net10.0/Sanzen.Relay.dll'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$fileInvito = Join-Path $cartellaServer 'codice-invito.txt'
$argomentiServer = @('--server', "--cartella=$cartellaServer")
$sonda = 'res://test/rete/server_probe.tscn'
$relayClient = @('--relay-address=127.0.0.1', "--relay-client-port=$portaClientRelay", "--relay-control-port=$portaControllo", '--relay-poll=0.5', '--lan=none')

function Start-Relay([string]$Nome = 'relay') {
    $nomeLog = "$prefisso-$Nome.log"
    $riga = (@('dotnet', $relayDll, '--config', $fileConfigurazione) | ForEach-Object { ConvertTo-ArgomentoCmd $_ }) -join ' '
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
    $info.Arguments = '/d /s /c "' + $riga + ' > ' + (ConvertTo-ArgomentoCmd (Join-Path $script:Log $nomeLog)) + ' 2>&1"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $script:Radice
    $p = [System.Diagnostics.Process]::Start($info)
    Write-Host "avviato $Nome (PID $($p.Id))"
    $voce = [pscustomobject]@{ Nome = $Nome; Processo = $p; Log = $nomeLog }
    $inizio = Get-Date
    while (-not (Select-String -LiteralPath (Join-Path $script:Log $nomeLog) -SimpleMatch 'avvio:' -Quiet -ErrorAction SilentlyContinue)) {
        if ($p.HasExited) { throw "Il relay $Nome e' uscito all'avvio (build/log/$nomeLog)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 30) { throw "Il relay $Nome non e' partito entro 30 s." }
        Start-Sleep -Milliseconds 200
    }
    return $voce
}

# Ferma il relay per PID (il cmd e il suo dotnet), come un riavvio del servizio.
function Stop-Relay([object]$Voce) {
    & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $Voce.Processo.Id /T /F | Out-Null
    $Voce.Processo.WaitForExit()
    Write-Host "fermato $($Voce.Nome) (PID $($Voce.Processo.Id))"
}
function Get-Codice { return (Get-Content -LiteralPath $fileInvito -Raw).Trim() }
function Get-Righe([object]$Voce, [string]$Testo) { return @(Select-String -LiteralPath (Join-Path $script:Log $Voce.Log) -SimpleMatch $Testo -ErrorAction SilentlyContinue).Count }

# Il client: la sua cartella dei salvataggi (quindi il suo memberId) e il file del suo stato restano uguali quando rientra.
function Start-Client([string]$Nome, [string]$Personaggio, [string]$Altro, [string]$AltroPersonaggio, [int]$Lato, [int]$PortaLocale, [bool]$Prima, [string]$Modo = 'gioca', [string[]]$Altri = @()) {
    $chi = $Nome -replace '-\d$', ''
    return Start-ProcessoProva $prefisso $Nome $sonda (@("--name=$chi", "--character=$Personaggio", "--other=$Altro", "--other-character=$AltroPersonaggio",
        "--side=$Lato", "--port=$portaServer", "--local-port=$PortaLocale", "--timeout=$TimeoutSec", "--steps-dir=$passi", "--mode=$Modo",
        "--invite-file=$fileInvito", ('--state-file=' + (Join-Path $Cartella "$chi-stato.txt")), "--first-time=$($Prima.ToString().ToLowerInvariant())",
        ('--saves-dir=' + (Join-Path $Cartella "$chi/salvataggi"))) + $relayClient + $Altri)
}

# Il server parte quando il suo codice d'invito e' nel file: di formato 2, e col solo relay (0.0.0.0:0 come indirizzo di rete locale).
function Start-Server([string]$Nome) {
    if (Test-Path -LiteralPath $fileInvito) { Remove-Item -LiteralPath $fileInvito -Force }
    $voce = Start-ProcessoServer $Nome
    $inizio = Get-Date
    while (-not ((Test-Path -LiteralPath $fileInvito) -and ((Get-Content -LiteralPath $fileInvito -Raw).Trim() -match '^SNZ-[A-Z2-7]{40}$'))) {
        if ($voce.Processo.HasExited) { throw "$Nome e' uscito prima di aprire la partita sul relay (build/log/$($voce.Log))." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 120) { throw "$Nome non ha aperto la partita sul relay entro 120 s." }
        Start-Sleep -Milliseconds 300
    }
    $byteCodice = ConvertFrom-Base32 ((Get-Content -LiteralPath $fileInvito -Raw).Trim().Substring(4))
    $soloRelay = $byteCodice.Count -eq 25 -and $byteCodice[0] -eq 2 -and (@($byteCodice[19..24] | Where-Object { $_ -ne 0 }).Count -eq 0)
    $script:controlli += [pscustomobject]@{ Ok = $soloRelay; Testo = "${Nome}: codice d'invito di formato 2 col solo relay (0.0.0.0:0) nel suo file: $soloRelay" }
    $godot = Get-Godot $voce
    if ($null -eq $godot) { throw "Il processo di Godot di $Nome non si trova." }
    Write-Host "${Nome}: Godot PID $($godot.Id)"
    $voce | Add-Member -NotePropertyName Godot -NotePropertyValue $godot
    return $voce
}

# Come Start-ProcessoProva, ma con l'eseguibile di Godot senza "_console": quello lancia il gioco in un processo figlio legato al suo
# job, e col Ctrl+Break della console morirebbe anche il figlio prima di salvare. Il gioco resta nella console nascosta del cmd.
function Start-ProcessoServer([string]$Nome) {
    $godot = (Get-GodotPath) -replace '_console\.exe$', '.exe'
    if (-not (Test-Path -LiteralPath $godot)) { throw "Manca l'eseguibile di Godot senza console: $godot" }
    $argomenti = @('--headless', '--path', $script:Gioco, 'res://scenes/main.tscn', '--log-file', (Join-Path $script:Log "$prefisso-$Nome-godot.log"), '--') + $argomentiServer
    $fileLog = Join-Path $script:Log "$prefisso-$Nome.log"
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
    return [pscustomobject]@{ Nome = $Nome; Processo = $p; Log = "$prefisso-$Nome.log" }
}

function ConvertFrom-Base32([string]$Testo) {
    $alfabeto = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
    $buffer = 0; $bit = 0
    $uscita = [System.Collections.Generic.List[byte]]::new()
    foreach ($c in $Testo.ToCharArray()) {
        $buffer = (($buffer -shl 5) -bor $alfabeto.IndexOf($c)) -band 0xFFFF
        $bit += 5
        if ($bit -ge 8) { $uscita.Add([byte](($buffer -shr ($bit - 8)) -band 0xFF)); $bit -= 8 }
    }
    return , $uscita.ToArray()
}

# Il segnale di chiusura, come Ctrl+C nel terminale o systemctl stop su Linux: su Windows un processo a parte, senza finestra, si
# attacca alla console nascosta del server e manda Ctrl+Break (Ctrl+C lo ignorano i processi avviati da chi lo ignora). Il gioco lo
# riceve come SIGQUIT, con lo stesso gestore di SIGTERM e SIGINT; il cmd, la console e il processo stesso cadono.
$fileCtrlC = Join-Path $Cartella 'ctrl-break.ps1'
[System.IO.File]::WriteAllText($fileCtrlC, @'
param([int]$Bersaglio)
Add-Type -Namespace Prova -Name Console -MemberDefinition @"
[DllImport("kernel32.dll")] public static extern bool FreeConsole();
[DllImport("kernel32.dll")] public static extern bool AttachConsole(uint id);
[DllImport("kernel32.dll")] public static extern bool SetConsoleCtrlHandler(System.IntPtr handler, bool add);
[DllImport("kernel32.dll")] public static extern bool GenerateConsoleCtrlEvent(uint ctrlEvent, uint group);
"@
[void][Prova.Console]::FreeConsole()
if (-not [Prova.Console]::AttachConsole([uint32]$Bersaglio)) { exit 3 }
[void][Prova.Console]::SetConsoleCtrlHandler([System.IntPtr]::Zero, $true)
if (-not [Prova.Console]::GenerateConsoleCtrlEvent(1, 0)) { exit 4 }
Start-Sleep -Seconds 2
exit 0
'@)
function Send-CtrlC([object]$Voce) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = 'powershell.exe'
    $info.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$fileCtrlC`" -Bersaglio $($Voce.Processo.Id)"
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $p = [System.Diagnostics.Process]::Start($info)
    if (-not $p.WaitForExit(30000)) { & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $p.Id /T /F | Out-Null; throw 'Il Ctrl+Break non e'' partito entro 30 s.' }
    # 0xC000013A: il processo che manda l'evento e' caduto per lo stesso Ctrl+Break, dopo averlo mandato.
    Write-Host "Ctrl+Break a $($Voce.Nome) (codice $($p.ExitCode))"
    if ($p.ExitCode -ne 0 -and $p.ExitCode -ne -1073741510) { throw "Il Ctrl+Break a $($Voce.Nome) non e' partito (codice $($p.ExitCode))." }
    if (-not $Voce.Godot.WaitForExit(60000)) { throw "$($Voce.Nome) non si e' fermato entro 60 s dal Ctrl+Break." }
    $Voce.Processo.WaitForExit(10000) | Out-Null
}

# Il processo di Godot del server: fra i discendenti del cmd che lo avvia (l'eseguibile _console ne lancia un altro),
# quello che usa piu' memoria.
function Get-Godot([object]$Voce) {
    $tutti = @(Get-CimInstance Win32_Process)
    $genitori = @($Voce.Processo.Id)
    $discendenti = @()
    while ($genitori.Count -gt 0) {
        $figli = @($tutti | Where-Object { $genitori -contains $_.ParentProcessId })
        $discendenti += $figli
        $genitori = @($figli | ForEach-Object { $_.ProcessId })
    }
    $godot = $discendenti | Where-Object { $_.Name -like 'Godot*' } | Sort-Object WorkingSetSize -Descending | Select-Object -First 1
    if ($null -eq $godot) { return $null }
    return Get-Process -Id $godot.ProcessId -ErrorAction SilentlyContinue
}

# Un campione: memoria (insieme di lavoro e privata, MB) e tempo di processore (s) del server.
function Get-Campione([System.Diagnostics.Process]$Godot) {
    $Godot.Refresh()
    return [pscustomobject]@{ Ora = Get-Date; WorkingMB = $Godot.WorkingSet64 / 1MB; PrivataMB = $Godot.PrivateMemorySize64 / 1MB; Cpu = $Godot.TotalProcessorTime.TotalSeconds }
}

$misure = [System.Collections.Generic.List[object]]::new()
function Add-Fase([string]$Fase, [object[]]$Campioni) {
    if ($Campioni.Count -lt 2) { return }
    $primo = $Campioni[0]; $ultimo = $Campioni[-1]
    $secondi = ($ultimo.Ora - $primo.Ora).TotalSeconds
    $cpu = if ($secondi -gt 0) { 100 * ($ultimo.Cpu - $primo.Cpu) / $secondi } else { 0 }
    $misure.Add([pscustomobject]@{
        Fase = $Fase; Secondi = [Math]::Round($secondi, 1); CpuCore = [Math]::Round($cpu, 1)
        WorkingMedia = [Math]::Round(($Campioni | Measure-Object WorkingMB -Average).Average, 0)
        WorkingMax = [Math]::Round(($Campioni | Measure-Object WorkingMB -Maximum).Maximum, 0)
        PrivataMax = [Math]::Round(($Campioni | Measure-Object PrivataMB -Maximum).Maximum, 0) })
}

function Watch-Server([object]$Server, [double]$Secondi, [scriptblock]$Fine) {
    $campioni = @()
    $inizio = Get-Date
    while ($true) {
        if ($Server.Godot.HasExited) { throw "Il server e' uscito (build/log/$($Server.Log))." }
        $campioni += Get-Campione $Server.Godot
        if ($null -ne $Fine) { if (& $Fine) { break } }
        elseif (((Get-Date) - $inizio).TotalSeconds -ge $Secondi) { break }
        if (((Get-Date) - $script:Inizio).TotalSeconds -gt $TimeoutSec) { throw "Tempo scaduto ($TimeoutSec s)." }
        Start-Sleep -Milliseconds 1000
    }
    return , $campioni
}

# La partita sul disco del server: l'unica in campaigns/.
function Get-Partita {
    $file = @(Get-ChildItem -LiteralPath (Join-Path $cartellaServer 'campaigns') -Filter 'campaign.json' -Recurse -ErrorAction SilentlyContinue)
    if ($file.Count -ne 1) { return $null }
    return (Get-Content -LiteralPath $file[0].FullName -Raw | ConvertFrom-Json)
}
function Get-Copie { return @(Get-ChildItem -LiteralPath (Join-Path $cartellaServer 'riserva') -Filter 'campaign-*.json' -ErrorAction SilentlyContinue) }
function Test-Riga([object]$Voce, [string]$Testo) { return [bool](Select-String -LiteralPath (Join-Path $script:Log $Voce.Log) -SimpleMatch $Testo -Quiet -ErrorAction SilentlyContinue) }
function Wait-Riga([object]$Voce, [string]$Testo, [int]$Secondi) {
    $inizio = Get-Date
    while (-not (Test-Riga $Voce $Testo)) {
        if (((Get-Date) - $inizio).TotalSeconds -gt $Secondi) { return $false }
        Start-Sleep -Milliseconds 300
    }
    return $true
}
function Wait-Uscita([object[]]$Giro) {
    $limite = $script:Inizio.AddSeconds($TimeoutSec)
    foreach ($voce in $Giro) { [void]$voce.Processo.WaitForExit([int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds)) }
}

$relay = $null
$relay2 = $null
$codiceUno = ''
$server = $null
$server2 = $null
$client = @()
$script:controlli = @()
$script:Inizio = Get-Date
try {
    $relay = Start-Relay 'relay'
    if ($Solo -ne '') {
        $server = Start-Server 'server'
        $client += Start-Client 'aldo' 'Aldo' 'bruna' 'Bruna' 0 ($PortaBase + 1) $true $Solo
        $client += Start-Client 'bruna' 'Bruna' 'aldo' 'Aldo' 1 ($PortaBase + 2) $true $Solo
        $giro = @($client)
        Add-Fase "due giocatori: $Solo" (Watch-Server $server 0 { @($giro | Where-Object { -not $_.Processo.HasExited }).Count -eq 0 })
        [void](Wait-Riga $server "uscito l'ultimo giocatore" 15)
        if ($Solo -eq 'difficolta') {
            $script:controlli += [pscustomobject]@{ Ok = (Test-Riga $server 'con 2 giocatori collegati'); Testo = "il server fa nascere il piano 1 contando 2 giocatori collegati" }
        }
        Send-CtrlC $server
        throw 'FINE-SOLO'
    }

    # Il server: il gioco vero, senza scena di prova. La partita nuova finisce in server.json.
    $server = Start-Server 'server'
    $codiceUno = Get-Codice
    $idPartita = (Get-Content -LiteralPath $fileServerJson -Raw | ConvertFrom-Json).campaign
    $script:controlli += [pscustomobject]@{ Ok = ($idPartita -match '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'); Testo = "la partita nuova e' scritta in server.json: $idPartita" }
    Add-Fase 'vuoto, prima' (Watch-Server $server $VuotoSec $null)

    # Prima volta: creano il personaggio, giocano, escono. Intanto il server salva ogni 6 s, con le copie di riserva.
    $client += Start-Client 'aldo' 'Aldo' 'bruna' 'Bruna' 0 ($PortaBase + 1) $true
    $client += Start-Client 'bruna' 'Bruna' 'aldo' 'Aldo' 1 ($PortaBase + 2) $true
    $giro = @($client)
    Add-Fase 'due giocatori, entrano e combattono' (Watch-Server $server 0 { @($giro | Where-Object { -not $_.Processo.HasExited }).Count -eq 0 })
    $ultimo = Wait-Riga $server "uscito l'ultimo giocatore" 15
    $script:controlli += [pscustomobject]@{ Ok = $ultimo; Testo = "all'uscita dell'ultimo giocatore il server salva: $ultimo" }
    Start-Sleep -Seconds 2
    $dopoGiro = Get-Partita
    $copieGiro = @(Get-Copie)
    $script:controlli += [pscustomobject]@{ Ok = $copieGiro.Count -ge 2 -and $copieGiro.Count -le $copieTenute; Testo = "copie di riserva dei salvataggi a intervalli: $($copieGiro.Count), al piu' $copieTenute" }

    # Vuoto: il mondo e' fermo e salvato, la partita non cambia.
    Add-Fase 'vuoto, dopo' (Watch-Server $server $VuotoSec $null)
    $dopoVuoto = Get-Partita
    $ferma = $null -ne $dopoGiro -and $null -ne $dopoVuoto -and $dopoVuoto.revision -eq $dopoGiro.revision -and (($dopoVuoto.time | ConvertTo-Json -Compress) -eq ($dopoGiro.time | ConvertTo-Json -Compress))
    $script:controlli += [pscustomobject]@{ Ok = $ferma; Testo = "a server vuoto la partita non cambia per $VuotoSec s: revisione $($dopoGiro.revision) -> $($dopoVuoto.revision), ora $($dopoGiro.time | ConvertTo-Json -Compress) -> $($dopoVuoto.time | ConvertTo-Json -Compress)" }

    # Il relay si riavvia (SNZ-295): il server se ne accorge, riprende la partita fissa col CLAIM e il codice non cambia.
    $aperteprima = Get-Righe $server 'aperta sul relay: codice'
    Stop-Relay $relay
    $relay2 = Start-Relay 'relay-2'
    $persa = Wait-Riga $server 'partita fissa persa' 60
    $inizioRipresa = Get-Date
    while ((Get-Righe $server 'aperta sul relay: codice') -le $aperteprima -and ((Get-Date) - $inizioRipresa).TotalSeconds -lt 90) { Start-Sleep -Milliseconds 300 }
    $ripresaRelay = (Get-Righe $server 'aperta sul relay: codice') -gt $aperteprima
    $stessoCodice = (Get-Codice) -eq $codiceUno
    $script:controlli += [pscustomobject]@{ Ok = $persa -and $ripresaRelay -and $stessoCodice
        Testo = "al riavvio del relay il server perde la partita fissa ($persa), la riprende da solo ($ripresaRelay) e il codice d'invito e' lo stesso ($stessoCodice)" }

    # Rientrano con la stessa cartella: ritrovano il personaggio, e l'ora del gioco dell'uscita.
    # Si muovono verso l'esterno, come la prima volta: verso il centro ci sono i nemici uccisi.
    $giro = @((Start-Client 'aldo-2' 'Aldo' 'bruna' 'Bruna' 0 ($PortaBase + 3) $false), (Start-Client 'bruna-2' 'Bruna' 'aldo' 'Aldo' 1 ($PortaBase + 4) $false))
    $client += $giro
    Add-Fase 'due giocatori, rientrano' (Watch-Server $server 0 { @($giro | Where-Object { -not $_.Processo.HasExited }).Count -eq 0 })
    [void](Wait-Riga $server "uscito l'ultimo giocatore" 15)
    Start-Sleep -Seconds 1
    $primaDelSegnale = Get-Partita

    # Il segnale: salva ed esce.
    Send-CtrlC $server
    $spento = Test-Riga $server 'server: spento: partita salvata'
    $dopoSegnale = Get-Partita
    $script:controlli += [pscustomobject]@{ Ok = $spento -and $dopoSegnale.revision -gt $primaDelSegnale.revision
        Testo = "al Ctrl+Break il server salva ed esce: $spento, revisione $($primaDelSegnale.revision) -> $($dopoSegnale.revision)" }

    # Iscrizioni chiuse: la stessa cartella, la stessa partita.
    $json = Get-Content -LiteralPath $fileServerJson -Raw | ConvertFrom-Json
    $json.acceptNewMembers = $false
    [System.IO.File]::WriteAllText($fileServerJson, ($json | ConvertTo-Json))
    $server2 = Start-Server 'server-2'
    $stessoDopoServer = (Get-Codice) -eq $codiceUno
    $script:controlli += [pscustomobject]@{ Ok = $stessoDopoServer; Testo = "al riavvio del server il codice d'invito e' lo stesso: $stessoDopoServer" }
    $ripresa = Test-Riga $server2 "partita $idPartita"
    $chiuse = Test-Riga $server2 'iscrizioni chiuse'
    $script:controlli += [pscustomobject]@{ Ok = $ripresa -and $chiuse; Testo = "al riavvio il server riprende la partita di server.json ($ripresa), con le iscrizioni chiuse ($chiuse)" }
    $giro = @((Start-Client 'carla' 'Carla' 'aldo' 'Aldo' 0 ($PortaBase + 5) $true 'rifiutato'), (Start-Client 'aldo-3' 'Aldo' 'carla' 'Carla' 0 ($PortaBase + 6) $false 'resta'))
    $client += $giro
    # SNZ-342: una copia di un'altra versione del gioco legge «Versione diversa» con la versione del server.
    $dario = Start-Client 'dario' 'Dario' 'aldo' 'Aldo' 0 ($PortaBase + 7) $true 'versione' @('--game-version=0.0.1')
    $client += $dario
    $dentro = Join-Path $passi 'aldo-dentro-resta.txt'
    $inizioAttesa = Get-Date
    while (-not (Test-Path -LiteralPath $dentro)) {
        if ($giro[1].Processo.HasExited) { throw "aldo-3 e' uscito prima di entrare (build/log/$($giro[1].Log))." }
        if (((Get-Date) - $inizioAttesa).TotalSeconds -gt 180) { throw 'aldo-3 non e'' entrato entro 180 s.' }
        Start-Sleep -Milliseconds 300
    }
    Wait-Uscita @($giro[0], $dario)
    $primaDelSegnale = Get-Partita
    Send-CtrlC $server2
    Wait-Uscita $giro
    $dopoSegnale = Get-Partita
    $spento = Test-Riga $server2 'server: spento: partita salvata'
    $script:controlli += [pscustomobject]@{ Ok = $spento -and $dopoSegnale.revision -gt $primaDelSegnale.revision
        Testo = "al Ctrl+Break con aldo dentro il server lo salva ed esce: $spento, revisione $($primaDelSegnale.revision) -> $($dopoSegnale.revision)" }
}
catch {
    if ($_.Exception.Message -eq 'FINE-SOLO') { $script:controlli += [pscustomobject]@{ Ok = $true; Testo = "prova $Solo finita" } }
    else {
    Write-Host "[test-server] FALLITO $($_.Exception.Message)"
    $script:controlli += [pscustomobject]@{ Ok = $false; Testo = $_.Exception.Message }
    }
}
finally {
    Stop-ProcessiProva $client
    foreach ($voce in @($server2, $server, $relay2, $relay)) {
        if ($null -ne $voce -and -not $voce.Processo.HasExited) {
            Write-Host "Chiudo $($voce.Nome) (PID $($voce.Processo.Id))."
            & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $voce.Processo.Id /T /F | Out-Null
            $voce.Processo.WaitForExit()
        }
        if ($null -ne $voce -and $null -ne $voce.PSObject.Properties['Godot'] -and -not $voce.Godot.HasExited) {
            Write-Host "Chiudo Godot di $($voce.Nome) (PID $($voce.Godot.Id))."
            & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $voce.Godot.Id /T /F | Out-Null
            $voce.Godot.WaitForExit()
        }
    }
}

$codice = 0
foreach ($voce in $client) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    Show-Righe $voce.Log '\[test-server\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($Solo -ne '') {
    if ($client.Count -lt 2) { $codice = 1 }
    if ($Solo -eq 'passaggi') {
        # SNZ-400: il server ha usato i passaggi chiesti da aldo, e ha scartato la discesa chiesta da lontano.
        foreach ($riga in @('usa il passaggio Exit', 'usa il passaggio Portal', 'usa il passaggio Descent', 'il passaggio Descent chiesto dal peer')) {
            $c = Test-Riga $server $riga
            $script:controlli += [pscustomobject]@{ Ok = $c; Testo = "nel registro del server: '$riga': $c" }
        }
        $lontano = [bool](Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern 'il passaggio Descent chiesto dal peer \d+ non si usa: lontano' -Quiet)
        $script:controlli += [pscustomobject]@{ Ok = $lontano; Testo = "il server scarta la discesa chiesta da lontano: $lontano" }
        # Al portale aldo chiede due volte di fila: il server lo usa una volta sola e scarta l'altra.
        $portali = @(Select-String -LiteralPath (Join-Path $script:Log $server.Log) -SimpleMatch 'usa il passaggio Portal').Count
        $scartato = [bool](Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern 'il passaggio Portal chiesto dal peer \d+ non si usa' -Quiet)
        $script:controlli += [pscustomobject]@{ Ok = $portali -eq 1 -and $scartato; Testo = "due richieste di fila al portale: usato $portali volte (1 attesa), la seconda scartata: $scartato" }
        # SNZ-405: bruna non arriva piu' al suo posto, e l'uscita chiesta subito dopo la console il server la scarta; passato il tetto
        # (relay.gatherSeconds) la usa lo stesso. L'uscita in tutto due volte: all'inizio e dopo il tetto.
        $uscite = @(Select-String -LiteralPath (Join-Path $script:Log $server.Log) -SimpleMatch 'usa il passaggio Exit').Count
        $attesa = [bool](Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern 'il passaggio Exit chiesto dal peer \d+ non si usa: un altro passaggio' -Quiet)
        $script:controlli += [pscustomobject]@{ Ok = $uscite -eq 2 -and $attesa; Testo = "con un portato che non arriva, l'uscita prima scartata ($attesa) e poi usata: $uscite volte (2 attese)" }
        # SNZ-350: all'altare bruna e aldo scelgono la classe della run, e decide il server. SNZ-409: bruna sceglie due volte, prima e alla
        # chiamata all'altare; l'ultima scelta di ognuno, due classi diverse.
        $ultime = @{}
        Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern 'classe della run: il personaggio [0-9a-f-]+ del peer (\d+) sceglie la classe (\w+)' | ForEach-Object { $ultime[$_.Matches[0].Groups[1].Value] = $_.Matches[0].Groups[2].Value }
        $scelte = @($ultime.Values)
        $script:controlli += [pscustomobject]@{ Ok = $scelte.Count -eq 2 -and @($scelte | Select-Object -Unique).Count -eq 2; Testo = "il server decide la classe della run di bruna e aldo: $($scelte -join ', ') (2 classi diverse attese)" }
        # SNZ-409: il portale apre la chiamata all'altare, che aspetta bruna; la discesa parte quando ha scelto.
        $chiamata = (Test-Riga $server "chiamata all'altare: il peer") -and (Test-Riga $server "chiamata all'altare: tutti hanno scelto la classe: la discesa parte")
        $script:controlli += [pscustomobject]@{ Ok = $chiamata; Testo = "il server apre la chiamata all'altare e porta il gruppo quando tutti hanno scelto: $chiamata" }
    }
    if ($Solo -eq 'estrazione') {
        # SNZ-404: il server ha estratto aldo una volta sola, dopo aver scartato la richiesta da lontano.
        $estratti = @(Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern "\[riposo\] il peer \d+ \([0-9a-f-]+\) si estrae da").Count
        $script:controlli += [pscustomobject]@{ Ok = $estratti -eq 1; Testo = "il server estrae il client che lo chiede: $estratti volte (1 attesa)" }
        $lontano = [bool](Select-String -LiteralPath (Join-Path $script:Log $server.Log) -Pattern "l'estrazione chiesta dal peer \d+ da .* non si fa: lontano" -Quiet)
        $script:controlli += [pscustomobject]@{ Ok = $lontano; Testo = "il server scarta l'estrazione chiesta da lontano: $lontano" }
    }
    $tutti = @(Get-ErroriGodot $server.Log)
    $errori = @($tutti | Where-Object { $_ -notmatch 'Unable to send packet on channel' })
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    $script:controlli += [pscustomobject]@{ Ok = $errori.Count -eq 0; Testo = "il server non ha righe d'errore del motore: $($errori.Count)" }
    foreach ($c in $script:controlli) {
        Write-Host ("[test-server] " + $(if ($c.Ok) { 'OK ' } else { 'FALLITO ' }) + $c.Testo)
        if (-not $c.Ok) { $codice = 1 }
    }
    Write-Host "test-server -Solo ${Solo}: codice $codice"
    exit $codice
}
if ($client.Count -lt 7) { $codice = 1 }

# I server: le loro righe, nessun errore del motore, la partita senza personaggio proprio, niente UPnP.
foreach ($voce in @($server, $server2)) {
    if ($null -eq $voce) { continue }
    Show-Righe $voce.Log '\[Sanzen\] (server|rete):'
    # ENet, quando un client esce mentre l'ospite gli sta mandando qualcosa, scrive «Unable to send packet on channel 0, max
    # channels: 0» (lo stesso di test-gruppo): si conta a parte, gli altri errori fanno fallire la prova.
    $tutti = @(Get-ErroriGodot $voce.Log)
    $errori = @($tutti | Where-Object { $_ -notmatch 'Unable to send packet on channel' })
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    $script:controlli += [pscustomobject]@{ Ok = $errori.Count -eq 0; Testo = "$($voce.Nome) non ha righe d'errore del motore: $($errori.Count) (piu' $($tutti.Count - $errori.Count) 'Unable to send packet' all'uscita dei client)" }
    $senza = Test-Riga $voce 'pronta, senza personaggio proprio'
    $script:controlli += [pscustomobject]@{ Ok = $senza; Testo = "$($voce.Nome) apre la scena senza personaggio proprio: $senza" }
    $niente = Test-Riga $voce 'non si apre sul router, si entra col relay'
    $script:controlli += [pscustomobject]@{ Ok = $niente; Testo = "$($voce.Nome) non apre porte sul router (nessun UPnP): $niente" }
}
$aperte = $null -ne $server -and (Test-Riga $server 'Iscrizioni aperte: chiudile in server.json')
$script:controlli += [pscustomobject]@{ Ok = $aperte; Testo = "il registro del server ricorda le iscrizioni aperte: $aperte" }

# La partita sul disco del server: i due personaggi dei membri, nessuno del server ne' di carla; niente settings.json.
$partita = Get-Partita
$nomi = if ($null -ne $partita) { (@($partita.characters) | ForEach-Object { $_.name } | Sort-Object) -join ', ' } else { '' }
$membri = if ($null -ne $partita) { @($partita.members).Count } else { 0 }
$impostazioni = Test-Path -LiteralPath (Join-Path $cartellaServer 'settings.json')
$script:controlli += [pscustomobject]@{ Ok = $nomi -eq 'Aldo, Bruna' -and $membri -eq 2 -and -not $impostazioni
    Testo = "sul disco del server la partita con i personaggi $nomi e $membri membri; settings.json del server: $impostazioni" }
$copie = @(Get-Copie).Count
$fatte = @(foreach ($voce in @($server, $server2)) { if ($null -ne $voce) { Select-String -LiteralPath (Join-Path $script:Log $voce.Log) -SimpleMatch 'copia di riserva riserva/' } }).Count
$script:controlli += [pscustomobject]@{ Ok = $copie -ge 1 -and $copie -le $copieTenute -and $fatte -gt $copieTenute; Testo = "copie di riserva: $fatte fatte, $copie restano (al piu' $copieTenute)" }

# I relay: la partita fissa aperta dal server col CLAIM, prima e dopo il riavvio; nessuna partita aperta con OPEN.
$aperta = @(foreach ($nome in 'relay', 'relay-2') {
    $logRelay = Join-Path $script:Log "$prefisso-$nome.log"
    (Test-Path -LiteralPath $logRelay) -and [bool](Select-String -LiteralPath $logRelay -SimpleMatch "partita fissa $partitaFissa aperta col CLAIM" -Quiet)
    (Test-Path -LiteralPath $logRelay) -and -not [bool](Select-String -LiteralPath $logRelay -Pattern '^\S+ sanzen-relay: partita \d+ aperta' -Quiet)
})
$script:controlli += [pscustomobject]@{ Ok = @($aperta | Where-Object { -not $_ }).Count -eq 0; Testo = "log dei due relay: la partita fissa $partitaFissa aperta col CLAIM e nessuna con OPEN: $($aperta -join ', ')" }

# L-1: le chiavi, il segreto e il codice di formato 2 (col segreto) in nessun log; nei registri del server nessun memberId intero.
$codiceCorpo = if (Test-Path -LiteralPath $fileInvito) { (Get-Content -LiteralPath $fileInvito -Raw).Trim() -replace '^SNZ-', '' } else { '' }
$trapelati = @(Get-ChildItem -LiteralPath $script:Log -Filter "$prefisso-*.log" | Where-Object {
    $testo = Get-Content -LiteralPath $_.FullName -Raw
    $segretoDecimale = [System.UInt64]::Parse($segreto, [System.Globalization.NumberStyles]::HexNumber).ToString([System.Globalization.CultureInfo]::InvariantCulture)
    ($null -ne $testo) -and ($testo.ToLowerInvariant().Contains($chiave) -or $testo.ToLowerInvariant().Contains($chiaveGruppo) -or $testo.ToLowerInvariant().Contains($segreto) -or `
        $testo.Contains($segretoDecimale) -or ($codiceCorpo -ne '' -and $testo.ToUpperInvariant().Contains($codiceCorpo)))
} | ForEach-Object { $_.Name })
$script:controlli += [pscustomobject]@{ Ok = $trapelati.Count -eq 0; Testo = "chiavi, segreto e codice di formato 2 assenti dai log: $($trapelati.Count -eq 0) $($trapelati -join ', ')" }
$membriClient = @(foreach ($chi in 'aldo', 'bruna', 'carla') {
    $file = Join-Path $Cartella "$chi/salvataggi/settings.json"
    if (Test-Path -LiteralPath $file) { (Get-Content -LiteralPath $file -Raw | ConvertFrom-Json).memberId }
})
$conMembri = @(foreach ($voce in @($server, $server2)) {
    if ($null -eq $voce) { continue }
    $testo = (Get-Content -LiteralPath (Join-Path $script:Log $voce.Log) -Raw).ToLowerInvariant()
    foreach ($membro in $membriClient) { if ($testo.Contains($membro.ToLowerInvariant())) { "$($voce.Nome): $($membro.Substring(0, 8))..." } }
})
$script:controlli += [pscustomobject]@{ Ok = $membriClient.Count -eq 3 -and $conMembri.Count -eq 0
    Testo = "nei registri del server nessuno dei $($membriClient.Count) memberId interi dei client: $($conMembri.Count -eq 0) $($conMembri -join ', ')" }

# Le misure del server, per SERVER_DEDICATO 9.3.
$righe = @("Misure del server (Godot headless, Windows, loopback), $(Get-Date -Format s)",
    'fase | secondi | processore (% di un core) | memoria di lavoro media / massima (MB) | memoria privata massima (MB)')
foreach ($m in $misure) { $righe += "$($m.Fase) | $($m.Secondi) | $($m.CpuCore) | $($m.WorkingMedia) / $($m.WorkingMax) | $($m.PrivataMax)" }
[System.IO.File]::WriteAllLines((Join-Path $Cartella 'misure.txt'), $righe)
$righe | ForEach-Object { Write-Host "[test-server] misura: $_" }
$script:controlli += [pscustomobject]@{ Ok = $misure.Count -eq 4; Testo = "misure del server in 4 fasi: $($misure.Count)" }

foreach ($c in $script:controlli) {
    Write-Host ("[test-server] " + $(if ($c.Ok) { 'OK ' } else { 'FALLITO ' }) + $c.Testo)
    if (-not $c.Ok) { $codice = 1 }
}
Write-Host "test-server: codice $codice"
exit $codice
