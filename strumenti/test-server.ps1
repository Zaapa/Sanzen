# strumenti/test-server: la prova tecnica del server dedicato (SD-1, SNZ-291), livello 3 dei test (ARCHITETTURA 9.5).
# Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1):
#   relay    il relay vero (relay/Sanzen.Relay) con porte di prova e una chiave del gruppo di prova generata al volo;
#   server   il gioco vero, la scena principale con "--headless -- --server": nessun codice di prova. Apre una partita
#            nuova senza personaggio proprio, la apre sul relay e scrive il codice d'invito intero in un file;
#   aldo, bruna (res://test/rete/server_probe.tscn) entrano col codice via relay, creano il personaggio, controllano che il
#            server non abbia un personaggio, si vedono, si muovono, chiedono un nemico dalla console e lo colpiscono, escono;
#   aldo-2, bruna-2  le stesse cartelle (lo stesso memberId) rientrano: ritrovano il personaggio dov'erano usciti, e si muovono.
# Lo script misura la memoria e il processore del server (il processo di Godot) a server vuoto, con i due giocatori e di nuovo
# vuoto; poi chiude il server e il relay per PID e controlla la partita sul disco del server: i due personaggi, nessuno del server.
# Esce con 0 se ogni client chiude con 0, senza righe d'errore del motore, e i controlli passano.
#
# Parametri:
#   -PortaBase   la prima porta UDP (default 54300; mai la 27450 del gioco ne' la 27480 del server). Server PortaBase,
#                client PortaBase+1..+4, relay: client PortaBase+10, controllo PortaBase+11, legami PortaBase+20..+27.
#   -VuotoSec    per quanti secondi si misura il server vuoto, prima e dopo i giocatori (default 15).
#   -Cartella    salvataggi, chiave di prova, configurazione del relay, misure ed esiti (default build/prove-server; si svuota).
#   -TimeoutSec  tetto di tempo della prova (default 420); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione del gioco (se appena fatte).
# Log: build/log/test-server-*.log; misure in <Cartella>/misure.txt.
param(
    [int] $PortaBase = 54300,
    [int] $VuotoSec = 15,
    [string] $Cartella = '',
    [int] $TimeoutSec = 420,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

foreach ($vietata in 27450, 27480) {
    if ($PortaBase -le $vietata -and $PortaBase + 27 -ge $vietata) { throw "La prova non usa la porta $vietata del gioco: scegli un'altra -PortaBase." }
}
if ($PortaBase -lt 1024 -or $PortaBase -gt 65500) { throw "Porta fuori intervallo: $PortaBase" }
if ($VuotoSec -lt 5) { throw "-VuotoSec almeno 5 (letto $VuotoSec)." }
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
    limits = [ordered]@{ maxMatches = 4; maxMatchesPerHostAddress = 1; maxLinksPerMatch = 4; matchMbitPerSecond = 6.0
        idleSeconds = 30; maxMatchHours = 12; requestsPerSecond = 50; failuresBeforeBlock = 5; failureWindowSeconds = 60
        blockMinutes = 10; clockSkewSeconds = 60 }
}
$fileConfigurazione = Join-Path $Cartella 'relay.json'
[System.IO.File]::WriteAllText($fileConfigurazione, ($configurazione | ConvertTo-Json -Depth 4))

$progettoRelay = Join-Path $script:Radice 'relay/Sanzen.Relay/Sanzen.Relay.csproj'
$codice = Invoke-Limitato 'dotnet' @('build', $progettoRelay, '--no-restore', '-nodeReuse:false') 600 "$prefisso-build-relay.log"
if ($codice -ne 0) { Write-Host "Build del relay fallita (codice $codice): build/log/$prefisso-build-relay.log"; exit $codice }
$relayDll = Join-Path $script:Radice 'relay/Sanzen.Relay/bin/Debug/net10.0/Sanzen.Relay.dll'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$cartellaServer = Join-Path $Cartella 'server'
$fileInvito = Join-Path $cartellaServer 'invito.txt'
New-Item -ItemType Directory -Force -Path $cartellaServer | Out-Null
$sonda = 'res://test/rete/server_probe.tscn'
$relayClient = @('--relay-address=127.0.0.1', "--relay-client-port=$portaClientRelay", "--relay-control-port=$portaControllo", '--relay-poll=0.5', '--lan=none')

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

# Il client: la sua cartella dei salvataggi (quindi il suo memberId) e il file del suo stato restano uguali quando rientra.
function Start-Client([string]$Nome, [string]$Personaggio, [string]$Altro, [string]$AltroPersonaggio, [int]$Lato, [int]$PortaLocale, [bool]$Prima) {
    $chi = $Nome -replace '-2$', ''
    return Start-ProcessoProva $prefisso $Nome $sonda (@("--name=$chi", "--character=$Personaggio", "--other=$Altro", "--other-character=$AltroPersonaggio",
        "--side=$Lato", "--port=$portaServer", "--local-port=$PortaLocale", "--timeout=$TimeoutSec", "--steps-dir=$passi",
        "--invite-file=$fileInvito", ('--state-file=' + (Join-Path $Cartella "$chi-stato.txt")), "--first-time=$($Prima.ToString().ToLowerInvariant())",
        ('--saves-dir=' + (Join-Path $Cartella "$chi/salvataggi"))) + $relayClient)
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

function Watch-Server([object]$Godot, [object]$Server, [double]$Secondi, [scriptblock]$Fine) {
    $campioni = @()
    $inizio = Get-Date
    while ($true) {
        if ($Server.Processo.HasExited) { throw "Il server e' uscito (build/log/$($Server.Log))." }
        $campioni += Get-Campione $Godot
        if ($null -ne $Fine) { if (& $Fine) { break } }
        elseif (((Get-Date) - $inizio).TotalSeconds -ge $Secondi) { break }
        if (((Get-Date) - $script:Inizio).TotalSeconds -gt $TimeoutSec) { throw "Tempo scaduto ($TimeoutSec s)." }
        Start-Sleep -Milliseconds 1000
    }
    return , $campioni
}

$relay = $null
$server = $null
$client = @()
$controlli = @()
$script:Inizio = Get-Date
try {
    $relay = Start-Relay
    while (-not (Select-String -LiteralPath (Join-Path $script:Log $relay.Log) -SimpleMatch 'avvio:' -Quiet -ErrorAction SilentlyContinue)) {
        if ($relay.Processo.HasExited) { throw "Il relay e' uscito all'avvio (build/log/$($relay.Log))." }
        if (((Get-Date) - $script:Inizio).TotalSeconds -gt 30) { throw 'Il relay non e'' partito entro 30 s.' }
        Start-Sleep -Milliseconds 200
    }

    # Il server: il gioco vero, senza scena di prova.
    $server = Start-ProcessoProva $prefisso 'server' 'res://scenes/main.tscn' @('--server', "--saves-dir=$cartellaServer", "--porta=$portaServer",
        '--indirizzo=127.0.0.1', "--relay=127.0.0.1:${portaClientRelay}:$portaControllo", "--chiave-gruppo=$fileChiave")
    while (-not ((Test-Path -LiteralPath $fileInvito) -and ((Get-Content -LiteralPath $fileInvito -Raw).Trim() -match '^SNZ-[A-Z2-7]{40}$'))) {
        if ($server.Processo.HasExited) { throw "Il server e' uscito prima di aprire la partita sul relay (build/log/$($server.Log))." }
        if (((Get-Date) - $script:Inizio).TotalSeconds -gt 120) { throw 'Il server non ha aperto la partita sul relay entro 120 s.' }
        Start-Sleep -Milliseconds 300
    }
    $controlli += [pscustomobject]@{ Ok = $true; Testo = "il server ha aperto la partita sul relay: codice d'invito di formato 2 nel suo file" }
    $godot = Get-Godot $server
    if ($null -eq $godot) { throw 'Il processo di Godot del server non si trova.' }
    Write-Host "server: Godot PID $($godot.Id)"
    Add-Fase 'vuoto, prima' (Watch-Server $godot $server $VuotoSec $null)

    # Prima volta: creano il personaggio, giocano, escono.
    $client += Start-Client 'aldo' 'Aldo' 'bruna' 'Bruna' 0 ($PortaBase + 1) $true
    $client += Start-Client 'bruna' 'Bruna' 'aldo' 'Aldo' 1 ($PortaBase + 2) $true
    $giro = @($client)
    Add-Fase 'due giocatori, entrano e combattono' (Watch-Server $godot $server 0 { @($giro | Where-Object { -not $_.Processo.HasExited }).Count -eq 0 })

    # Rientrano con la stessa cartella: ritrovano il personaggio.
    $giro = @((Start-Client 'aldo-2' 'Aldo' 'bruna' 'Bruna' 1 ($PortaBase + 3) $false), (Start-Client 'bruna-2' 'Bruna' 'aldo' 'Aldo' 0 ($PortaBase + 4) $false))
    $client += $giro
    Add-Fase 'due giocatori, rientrano' (Watch-Server $godot $server 0 { @($giro | Where-Object { -not $_.Processo.HasExited }).Count -eq 0 })
    Add-Fase 'vuoto, dopo' (Watch-Server $godot $server $VuotoSec $null)
}
catch {
    Write-Host "[test-server] FALLITO $($_.Exception.Message)"
    $controlli += [pscustomobject]@{ Ok = $false; Testo = $_.Exception.Message }
}
finally {
    Stop-ProcessiProva $client
    foreach ($voce in @($server, $relay)) {
        if ($null -ne $voce -and -not $voce.Processo.HasExited) {
            Write-Host "Chiudo $($voce.Nome) (PID $($voce.Processo.Id))."
            & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $voce.Processo.Id /T /F | Out-Null
            $voce.Processo.WaitForExit()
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
if ($client.Count -lt 4) { $codice = 1 }

# Il server: le sue righe, nessun errore del motore, la partita senza personaggio proprio.
if ($null -ne $server) {
    Show-Righe $server.Log '\[Sanzen\] (server|rete):'
    # ENet, quando un client esce mentre l'ospite gli sta mandando qualcosa, scrive «Unable to send packet on channel 0, max
    # channels: 0» (lo stesso di test-gruppo): si conta a parte, gli altri errori fanno fallire la prova.
    $tutti = @(Get-ErroriGodot $server.Log)
    $errori = @($tutti | Where-Object { $_ -notmatch 'Unable to send packet on channel' })
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    $controlli += [pscustomobject]@{ Ok = $errori.Count -eq 0; Testo = "il server non ha righe d'errore del motore: $($errori.Count) (piu' $($tutti.Count - $errori.Count) 'Unable to send packet' all'uscita dei client)" }
    $logServer = Join-Path $script:Log $server.Log
    $senza = [bool](Select-String -LiteralPath $logServer -SimpleMatch 'pronta, senza personaggio proprio' -Quiet)
    $controlli += [pscustomobject]@{ Ok = $senza; Testo = "il server apre la scena senza personaggio proprio: $senza" }
}

# La partita sul disco del server: una sola, i due personaggi, nessuno col memberId del server.
$partite = @(Get-ChildItem -LiteralPath (Join-Path $cartellaServer 'campaigns') -Filter 'campaign.json' -Recurse -ErrorAction SilentlyContinue)
$impostazioni = Join-Path $cartellaServer 'settings.json'
$membroServer = if (Test-Path -LiteralPath $impostazioni) { (Get-Content -LiteralPath $impostazioni -Raw | ConvertFrom-Json).memberId } else { '' }
$personaggi = @()
if ($partite.Count -eq 1) { $personaggi = @((Get-Content -LiteralPath $partite[0].FullName -Raw | ConvertFrom-Json).characters) }
$nomi = ($personaggi | ForEach-Object { $_.name } | Sort-Object) -join ', '
$delServer = @($personaggi | Where-Object { $_.memberId -eq $membroServer }).Count
$controlli += [pscustomobject]@{ Ok = $partite.Count -eq 1 -and $nomi -eq 'Aldo, Bruna' -and $delServer -eq 0 -and $membroServer -ne ''
    Testo = "sul disco del server $($partite.Count) partita con i personaggi $nomi, $delServer del server" }

# Il relay: la partita aperta dal server.
$logRelay = Join-Path $script:Log "$prefisso-relay.log"
$aperta = (Test-Path -LiteralPath $logRelay) -and [bool](Select-String -LiteralPath $logRelay -Pattern 'partita \d+ aperta' -Quiet)
$controlli += [pscustomobject]@{ Ok = $aperta; Testo = "log del relay: partita aperta dal server $aperta" }

# La chiave e il codice di formato 2 (col segreto) non compaiono nei log.
$codiceCorpo = if (Test-Path -LiteralPath $fileInvito) { (Get-Content -LiteralPath $fileInvito -Raw).Trim() -replace '^SNZ-', '' } else { '' }
$trapelati = @(Get-ChildItem -LiteralPath $script:Log -Filter "$prefisso-*.log" | Where-Object {
    $testo = Get-Content -LiteralPath $_.FullName -Raw
    ($null -ne $testo) -and ($testo.ToLowerInvariant().Contains($chiave) -or ($codiceCorpo -ne '' -and $testo.ToUpperInvariant().Contains($codiceCorpo)))
} | ForEach-Object { $_.Name })
$controlli += [pscustomobject]@{ Ok = $trapelati.Count -eq 0; Testo = "chiave del gruppo e codice di formato 2 assenti dai log: $($trapelati.Count -eq 0) $($trapelati -join ', ')" }

# Le misure del server, per SERVER_DEDICATO 9.3.
$righe = @("Misure del server (Godot headless, Windows, loopback), $(Get-Date -Format s)",
    'fase | secondi | processore (% di un core) | memoria di lavoro media / massima (MB) | memoria privata massima (MB)')
foreach ($m in $misure) { $righe += "$($m.Fase) | $($m.Secondi) | $($m.CpuCore) | $($m.WorkingMedia) / $($m.WorkingMax) | $($m.PrivataMax)" }
[System.IO.File]::WriteAllLines((Join-Path $Cartella 'misure.txt'), $righe)
$righe | ForEach-Object { Write-Host "[test-server] misura: $_" }
$controlli += [pscustomobject]@{ Ok = $misure.Count -eq 4; Testo = "misure del server in 4 fasi: $($misure.Count)" }

foreach ($c in $controlli) {
    Write-Host ("[test-server] " + $(if ($c.Ok) { 'OK ' } else { 'FALLITO ' }) + $c.Testo)
    if (-not $c.Ok) { $codice = 1 }
}
Write-Host "test-server: codice $codice"
exit $codice
