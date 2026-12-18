# strumenti/pacchetto-server: il pacchetto del server dedicato per Linux x86_64 (docs/proposte/SERVER_DEDICATO.md
# par. 8, SNZ-293), senza rete.
# 1. importazione headless; 2. esportazione col preset "Linux" di gioco/export_presets.cfg in build/server/esportazione/.
#    Il .NET per linux-x64 deve essere gia' nella cache di NuGet: lo script non scarica niente (il ripristino punta a
#    una cartella vuota) e, se manca, si ferma e dice che cosa manca: scaricarlo e' un gesto della persona;
# 3. la cartella build/server/Sanzen-server-<versione>/ da una lista chiusa: dall'esportazione Sanzen.x86_64, Sanzen.pck
#    e data_Sanzen_linuxbsd_x86_64/; da server/ avvia-server.sh, togli-amico.sh, aggiorna-server.sh, torna-indietro.sh,
#    sanzen-server.service, server.esempio.json e ISTRUZIONI.md (in ISTRUZIONI.md e aggiorna-server.sh la versione al
#    posto di @VERSIONE@), con gli a capo LF; poi SHA256SUMS;
# 4. i controlli di docs/proposte/SERVER_DEDICATO_SICUREZZA.md par. 4.5 e 4.8: lo script fallisce se trova file di
#    chiavi, segreti o codici, 32 o 16 cifre esadecimali isolate nei file di testo, settings.json o altro di user://,
#    salvataggi, registri, un server.json vero, .env, variabili o indirizzo del canale di BroTeam, percorsi personali,
#    indirizzi IPv4 nei file di server/, comandi vietati nelle istruzioni, o un servizio senza le righe dell'isolamento;
# 5. build/server/Sanzen-server-<versione>.tar.gz, gia' coi permessi giusti: tutto di root (uid 0), cartelle 0755,
#    file 0644, eseguibili (gli ELF che non sono librerie, e gli script .sh) 0755. Il tar di Windows li scriverebbe
#    0666/0777: lo si costruisce da un elenco mtree, che dice per ogni voce permessi, proprietario e contenuto.
# La versione e' GameVersion.Current e il commit (8 cifre), con "-modificato" se l'albero ha modifiche.
# -Esportazione <cartella>: salta i passi 1 e 2 e usa un'esportazione Linux gia' fatta.
# Log: build/log/pacchetto*.log
param([string] $Esportazione = '')
. "$PSScriptRoot/comune.ps1"
# L'host del canale di BroTeam, se c'e', da cercare nel pacchetto: si tiene solo qui e non si scrive mai.
$script:HostCanale = ''
if (-not [string]::IsNullOrWhiteSpace($env:BROTEAM_URL)) {
    try { $script:HostCanale = ([System.Uri]$env:BROTEAM_URL).Host } catch { $script:HostCanale = '' }
}
Initialize-Ambiente

$script:Server = Join-Path $script:Radice 'server'
$script:Uscita = Join-Path $script:Build 'server'
$script:DallEsportazione = @('Sanzen.x86_64', 'Sanzen.pck', 'data_Sanzen_linuxbsd_x86_64')
$script:DaServer = @('avvia-server.sh', 'togli-amico.sh', 'aggiorna-server.sh', 'torna-indietro.sh', 'sanzen-server.service',
    'server.esempio.json', 'ISTRUZIONI.md')
# I file di server/ in cui @VERSIONE@ diventa la versione del pacchetto (aggiorna-server.sh la installa con quel nome).
$script:ConVersione = @('ISTRUZIONI.md', 'aggiorna-server.sh')
$script:Impronte = 'SHA256SUMS'
$script:Segnaposto = '@VERSIONE@'

function Stop-Pacchetto([string]$Motivo, [int]$Codice = 1) {
    Write-Host "Pacchetto NON costruito: $Motivo"
    exit $Codice
}

# La versione del pacchetto: quella del gioco e il commit, cosi' ogni pacchetto ha la sua cartella in /opt.
function Get-VersionePacchetto {
    $file = Join-Path $script:Radice 'core/Sanzen.Core/Common/GameVersion.cs'
    $riga = Select-String -LiteralPath $file -Pattern 'const string Current = "([0-9]+\.[0-9]+\.[0-9]+)"'
    if (-not $riga) { Stop-Pacchetto "GameVersion.Current non si legge in $file" }
    $gioco = $riga.Matches[0].Groups[1].Value
    $commit = (& git -C $script:Radice rev-parse --short=8 HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $commit -notmatch '^[0-9a-f]{8}$') { Stop-Pacchetto 'il commit non si legge (git rev-parse)' }
    $modifiche = & git -C $script:Radice status --porcelain
    $versione = "$gioco-$commit"
    if ($modifiche) { $versione += '-modificato' }
    return $versione
}

# Il .NET per linux-x64 (il pacchetto del runtime) dev'essere gia' nella cache di NuGet: l'esportazione e'
# autonoma (self-contained) e senza di lui il ripristino lo scaricherebbe.
function Test-RuntimeLinux {
    $cache = $env:NUGET_PACKAGES
    if ([string]::IsNullOrWhiteSpace($cache)) { $cache = Join-Path $env:USERPROFILE '.nuget\packages' }
    $runtime = Join-Path $cache 'microsoft.netcore.app.runtime.linux-x64'
    if (-not (Test-Path -LiteralPath $runtime) -or @(Get-ChildItem -LiteralPath $runtime -Directory).Count -eq 0) {
        Stop-Pacchetto ("manca il .NET per Linux (microsoft.netcore.app.runtime.linux-x64) nella cache di NuGet. " +
            "Scaricarlo e' un gesto della persona, una volta, col suo permesso: dalla radice del repository " +
            "'dotnet restore gioco/Sanzen.csproj -r linux-x64 -p:SelfContained=true'. Poi si rilancia questo script.") 2
    }
}

function Invoke-EsportazioneLinux([string]$Cartella) {
    $godot = Get-GodotPath
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
    Test-RuntimeLinux
    if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
    # Niente rete: il ripristino dei pacchetti di dotnet publish (lanciato dal motore) cerca solo in una cartella
    # vuota, quindi usa la cache o fallisce; e niente controllo delle vulnerabilita', che chiederebbe la rete.
    $nessunaFonte = Join-Path $script:Uscita 'nessuna-fonte'
    New-Item -ItemType Directory -Force -Path $nessunaFonte | Out-Null
    $env:RestoreSources = $nessunaFonte
    $env:NuGetAudit = 'false'
    try {
        # APPDATA normale: il motore vi trova i modelli d'esportazione.
        $codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, '--export-release', 'Linux', (Join-Path $Cartella 'Sanzen.x86_64'), '--log-file', (Join-Path $script:Log 'pacchetto-godot.log')) 900 'pacchetto-esportazione.log'
    }
    finally {
        Remove-Item Env:RestoreSources -ErrorAction SilentlyContinue
        Remove-Item Env:NuGetAudit -ErrorAction SilentlyContinue
    }
    $errori = @(Get-ErroriGodot 'pacchetto-esportazione.log')
    if ($codice -ne 0 -or $errori.Count -gt 0) {
        $errori | Select-Object -First 20 | ForEach-Object { Write-Host $_ }
        if ($codice -eq 0) { $codice = 1 }
        Stop-Pacchetto "esportazione Linux fallita (codice $codice, $($errori.Count) righe d'errore): build/log/pacchetto-esportazione.log" $codice
    }
    Write-Host 'Esportazione Linux riuscita: build/server/esportazione/'
}

# Il percorso relativo con le barre /, come lo legge sha256sum sul server.
function Get-Relativo([string]$Base, [string]$Percorso) {
    return $Percorso.Substring($Base.TrimEnd('\', '/').Length + 1).Replace('\', '/')
}

function Get-TestoLf([string]$File) {
    $testo = [System.IO.File]::ReadAllText($File, [System.Text.Encoding]::UTF8)
    return $testo.Replace("`r`n", "`n")
}

function Write-TestoLf([string]$File, [string]$Testo) {
    [System.IO.File]::WriteAllText($File, $Testo, (New-Object System.Text.UTF8Encoding $false))
}

# ------------------------------------------------------------------ i controlli (SICUREZZA par. 4.5 e 4.8)

$script:Problemi = New-Object System.Collections.Generic.List[string]
function Add-Problema([string]$Testo) { $script:Problemi.Add($Testo) }

$script:NomiVietati = @(
    '^chiave', '^segreto', '^codice-invito', '^settings\.json$', '^server\.json$', '^\.env', '\.log$', '^override\.cfg$',
    '^(campaigns|riserva|dati-server|logs|app_userdata|prove-appdata|prove-salvataggi|\.godot)$', '^campaign.*\.json$')
$script:EstensioniTesto = @('.sh', '.service', '.json', '.md', '.txt', '.cfg', '.csv', '.xml', '.ini', '.config')
# Righe che il servizio deve avere (U-1, U-3, U-4, U-5, B-1, F-4).
$script:RigheServizio = @(
    'User=sanzen-server', 'Group=sanzen-server', 'NoNewPrivileges=yes', 'ProtectSystem=strict', 'ProtectHome=yes',
    'PrivateTmp=yes', 'PrivateDevices=yes', 'ProtectKernelTunables=yes', 'ProtectKernelModules=yes', 'ProtectKernelLogs=yes',
    'ProtectControlGroups=yes', 'ProtectClock=yes', 'ProtectHostname=yes', 'RestrictSUIDSGID=yes', 'RestrictNamespaces=yes',
    'RestrictRealtime=yes', 'LockPersonality=yes', 'SystemCallArchitectures=native', 'CapabilityBoundingSet=',
    'AmbientCapabilities=', 'RestrictAddressFamilies=AF_INET AF_INET6 AF_UNIX', 'UMask=0077',
    'Environment=DOTNET_EnableDiagnostics=0', 'Environment=XDG_DATA_HOME=/var/lib/sanzen-server/godot',
    'StateDirectory=sanzen-server', 'StateDirectoryMode=0700', 'Restart=on-failure', 'RestartSec=10',
    'StartLimitIntervalSec=600', 'StartLimitBurst=5', 'TimeoutStopSec=90', 'IPAddressDeny=any',
    'ExecStart=/opt/sanzen-server/attuale/avvia-server.sh /var/lib/sanzen-server')
# Comandi che nelle istruzioni e negli script non stanno mai (par. 4.8).
$script:ComandiVietati = @(
    'ufw disable', 'ufw allow', 'iptables -F', 'iptables -A', 'chmod 777', 'chmod -R 777', 'a+rwx', 'curl', 'wget', '| sh', '|sh',
    '| bash', '|bash', 'usermod', 'echo ', 'sudo -u', 'sudo -i', 'sudo su', 'sudo ./avvia-server', 'sudo ./Sanzen',
    'sudo /opt/sanzen-server/attuale/avvia-server', 'sudo /opt/sanzen-server/attuale/Sanzen')

function Test-Nomi([string]$Cartella) {
    foreach ($voce in Get-ChildItem -LiteralPath $Cartella -Recurse -Force) {
        foreach ($modello in $script:NomiVietati) {
            if ($voce.Name -match $modello) {
                Add-Problema "nome vietato: $(Get-Relativo $Cartella $voce.FullName)"
            }
        }
    }
}

function Test-ListaChiusa([string]$Cartella) {
    $attesi = @($script:DallEsportazione + $script:DaServer + $script:Impronte)
    foreach ($voce in Get-ChildItem -LiteralPath $Cartella -Force) {
        if ($attesi -notcontains $voce.Name) { Add-Problema "fuori dalla lista chiusa: $($voce.Name)" }
    }
    foreach ($nome in $attesi) {
        if (-not (Test-Path -LiteralPath (Join-Path $Cartella $nome))) { Add-Problema "manca: $nome" }
    }
}

# Cio' che non sta in nessun file, testo o binario: le variabili e l'indirizzo del canale di BroTeam, la cartella
# utente di chi costruisce.
function Get-AghiOvunque {
    $aghi = @('BROTEAM_URL', 'BROTEAM_MACHINE_KEY')
    if ($script:HostCanale) { $aghi += $script:HostCanale }
    if (-not [string]::IsNullOrWhiteSpace($env:USERPROFILE)) {
        $aghi += $env:USERPROFILE
        $aghi += $env:USERPROFILE.Replace('\', '/')
    }
    return $aghi
}

function Test-Contenuti([string]$Cartella) {
    $aghi = Get-AghiOvunque
    $latino = [System.Text.Encoding]::GetEncoding(28591)
    $esadecimali = '(?<![0-9A-Fa-f])([0-9A-Fa-f]{32}|[0-9A-Fa-f]{16})(?![0-9A-Fa-f])'
    foreach ($file in Get-ChildItem -LiteralPath $Cartella -Recurse -File -Force) {
        $relativo = Get-Relativo $Cartella $file.FullName
        if ($relativo -eq $script:Impronte) { continue }
        $byte = [System.IO.File]::ReadAllBytes($file.FullName)
        $letture = @($latino.GetString($byte), [System.Text.Encoding]::Unicode.GetString($byte))
        foreach ($ago in $aghi) {
            foreach ($lettura in $letture) {
                if ($lettura.IndexOf($ago, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
                    Add-Problema "$relativo contiene un testo vietato (il canale di BroTeam o la cartella utente di chi costruisce)"
                    break
                }
            }
        }
        if ($script:EstensioniTesto -contains $file.Extension.ToLowerInvariant()) {
            $testo = [System.Text.Encoding]::UTF8.GetString($byte)
            if ($testo -match $esadecimali) { Add-Problema "$relativo contiene $($Matches[1].Length) cifre esadecimali isolate (una chiave o un segreto?)" }
            if ($testo -match '(?i)[a-z]:[\\/]+users[\\/]') { Add-Problema "$relativo contiene un percorso personale" }
        }
    }
}

# I file scritti da noi (server/): niente indirizzi IPv4 oltre a 0.0.0.0 e al loopback, niente comandi vietati,
# niente segnaposto rimasti; il servizio con le righe dell'isolamento e senza MemoryDenyWriteExecute.
function Test-NostriFile([string]$Cartella) {
    foreach ($nome in $script:DaServer) {
        $file = Join-Path $Cartella $nome
        if (-not (Test-Path -LiteralPath $file)) { continue }
        $testo = [System.IO.File]::ReadAllText($file, [System.Text.Encoding]::UTF8)
        if ($testo.Contains("`r")) { Add-Problema "$nome ha a capo CRLF" }
        if ($testo.Contains($script:Segnaposto)) { Add-Problema "$nome ha ancora $($script:Segnaposto)" }
        foreach ($indirizzo in [regex]::Matches($testo, '(?<![0-9.])([0-9]{1,3}\.){3}[0-9]{1,3}(?![0-9.])')) {
            if ($indirizzo.Value -notmatch '^(0\.0\.0\.0|127\.0\.0\.[01])$') { Add-Problema "$nome contiene l'indirizzo $($indirizzo.Value)" }
        }
        # U-6 e M-1 del parere finale: su questa macchina c'e' BroTeam, e il gioco non raggiunge mai il loopback.
        if ($testo -match '(?m)^\s*IPAddressAllow=.*(localhost|127\.|\bany\b|0\.0\.0\.0)') { Add-Problema "$nome permette al gioco il loopback o tutto (IPAddressAllow)" }
        # Docker solo con sudo: l'utente della persona non sta nel gruppo docker, che vale root.
        if ($nome -eq 'ISTRUZIONI.md' -and $testo -match '(?<!sudo )(?<![\w-])docker (restart|logs|run|stop|start|rm|network|exec|inspect|build)') {
            Add-Problema "ISTRUZIONI.md ha un comando docker senza sudo: '$($Matches[0])'"
        }
        if ($nome -ne 'sanzen-server.service') {
            # Lo script scrive i suoi errori con echo; le istruzioni non hanno nessun echo (mai quello di una chiave).
            foreach ($comando in @($script:ComandiVietati | Where-Object { $nome -eq 'ISTRUZIONI.md' -or $_ -ne 'echo ' })) {
                if ($testo.IndexOf($comando, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) { Add-Problema "$nome contiene il comando vietato '$comando'" }
            }
        }
    }
    $servizio = Join-Path $Cartella 'sanzen-server.service'
    if (Test-Path -LiteralPath $servizio) {
        $righe = @(Get-Content -LiteralPath $servizio -Encoding UTF8 | ForEach-Object { $_.Trim() })
        foreach ($riga in $script:RigheServizio) {
            if ($righe -notcontains $riga) { Add-Problema "sanzen-server.service senza la riga '$riga'" }
        }
        foreach ($riga in $righe) {
            if ($riga -match '^(MemoryDenyWriteExecute|User=root|SupplementaryGroups|AmbientCapabilities=.+|CapabilityBoundingSet=.+)') {
                Add-Problema "sanzen-server.service ha la riga vietata '$riga'"
            }
        }
    }
    $esempio = Join-Path $Cartella 'server.esempio.json'
    if (Test-Path -LiteralPath $esempio) {
        $testo = [System.IO.File]::ReadAllText($esempio, [System.Text.Encoding]::UTF8)
        if ($testo -notmatch '"campaign":\s*"nuova"' -or $testo -notmatch '"relayMatch":\s*0\s*,') {
            Add-Problema 'server.esempio.json deve avere "campaign": "nuova" e relayMatch da riempire (0)'
        }
    }
}

function Test-Impronte([string]$Cartella) {
    $file = Join-Path $Cartella $script:Impronte
    if (-not (Test-Path -LiteralPath $file)) { return }
    $scritte = @{}
    foreach ($riga in [System.IO.File]::ReadAllLines($file)) {
        if ($riga -notmatch '^([0-9a-f]{64})  (\S.*)$') { Add-Problema "riga di $($script:Impronte) non valida: $riga"; continue }
        $scritte[$Matches[2]] = $Matches[1]
    }
    $trovati = 0
    foreach ($voce in Get-ChildItem -LiteralPath $Cartella -Recurse -File -Force) {
        $relativo = Get-Relativo $Cartella $voce.FullName
        if ($relativo -eq $script:Impronte) { continue }
        $trovati++
        $impronta = (Get-FileHash -LiteralPath $voce.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($scritte[$relativo] -ne $impronta) { Add-Problema "$($script:Impronte): $relativo manca o non torna" }
    }
    if ($trovati -ne $scritte.Count) { Add-Problema "$($script:Impronte) ha $($scritte.Count) righe per $trovati file" }
}

# ------------------------------------------------------------------ l'archivio

# Un nome nell'elenco mtree: i caratteri fuori da quelli sicuri come \ooo (ottale, byte UTF-8).
function ConvertTo-NomeMtree([string]$Testo) {
    $uscita = New-Object System.Text.StringBuilder
    foreach ($byte in [System.Text.Encoding]::UTF8.GetBytes($Testo)) {
        $carattere = [char]$byte
        if ($byte -lt 128 -and $carattere -match '[A-Za-z0-9._/:+-]') { [void]$uscita.Append($carattere) }
        else { [void]$uscita.Append('\' + [Convert]::ToString($byte, 8).PadLeft(3, '0')) }
    }
    return $uscita.ToString()
}

function Test-Eseguibile([System.IO.FileInfo]$File) {
    if ($File.Extension -eq '.sh') { return $true }
    if ($File.Extension -eq '.so' -or $File.Length -lt 4) { return $false }
    $flusso = [System.IO.File]::OpenRead($File.FullName)
    try {
        $inizio = New-Object byte[] 4
        [void]$flusso.Read($inizio, 0, 4)
    }
    finally { $flusso.Dispose() }
    return ($inizio[0] -eq 0x7F -and $inizio[1] -eq 0x45 -and $inizio[2] -eq 0x4C -and $inizio[3] -eq 0x46)
}

function Get-ElencoMtree([string]$Cartella, [string]$Nome) {
    $epoca = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $righe = New-Object System.Collections.Generic.List[string]
    $righe.Add('#mtree')
    $righe.Add("/set uid=0 gid=0 uname=root gname=root time=$epoca.0")
    $righe.Add("./$(ConvertTo-NomeMtree $Nome) type=dir mode=0755")
    foreach ($voce in Get-ChildItem -LiteralPath $Cartella -Recurse -Force | Sort-Object FullName) {
        $percorso = "./$(ConvertTo-NomeMtree ($Nome + '/' + (Get-Relativo $Cartella $voce.FullName)))"
        if ($voce.PSIsContainer) {
            $righe.Add("$percorso type=dir mode=0755")
        }
        else {
            $modo = if (Test-Eseguibile $voce) { '0755' } else { '0644' }
            $righe.Add("$percorso type=file mode=$modo contents=$(ConvertTo-NomeMtree $voce.FullName.Replace('\', '/'))")
        }
    }
    return ($righe -join "`n") + "`n"
}

# ------------------------------------------------------------------ la costruzione

$versione = Get-VersionePacchetto
$nome = "Sanzen-server-$versione"
Write-Host "Pacchetto $nome"

if ($Esportazione) {
    if (-not (Test-Path -LiteralPath $Esportazione -PathType Container)) { Stop-Pacchetto "la cartella dell'esportazione $Esportazione non c'e'" }
    $esportata = (Resolve-Path -LiteralPath $Esportazione).ProviderPath
    Write-Host "Esportazione gia' fatta: $esportata"
}
else {
    $esportata = Join-Path $script:Uscita 'esportazione'
    Invoke-EsportazioneLinux $esportata
}

$cartella = Join-Path $script:Uscita $nome
$archivio = Join-Path $script:Uscita "$nome.tar.gz"
foreach ($vecchio in @($cartella, $archivio)) {
    if (Test-Path -LiteralPath $vecchio) { Remove-Item -LiteralPath $vecchio -Recurse -Force }
}
New-Item -ItemType Directory -Force -Path $cartella | Out-Null

# La lista chiusa: dall'esportazione solo questi, il resto si nomina e si lascia.
foreach ($voce in $script:DallEsportazione) {
    $sorgente = Join-Path $esportata $voce
    if (-not (Test-Path -LiteralPath $sorgente)) { Stop-Pacchetto "l'esportazione non ha $voce" }
    Copy-Item -LiteralPath $sorgente -Destination (Join-Path $cartella $voce) -Recurse
}
foreach ($voce in Get-ChildItem -LiteralPath $esportata -Force) {
    if ($script:DallEsportazione -notcontains $voce.Name) { Write-Host "lasciato fuori dall'esportazione: $($voce.Name)" }
}
foreach ($voce in $script:DaServer) {
    $testo = Get-TestoLf (Join-Path $script:Server $voce)
    if ($script:ConVersione -contains $voce) { $testo = $testo.Replace($script:Segnaposto, $versione) }
    Write-TestoLf (Join-Path $cartella $voce) $testo
}

# Le impronte, come le controlla sha256sum -c sul server (A-1).
$righe = foreach ($file in Get-ChildItem -LiteralPath $cartella -Recurse -File -Force | Sort-Object FullName) {
    '{0}  {1}' -f (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), (Get-Relativo $cartella $file.FullName)
}
Write-TestoLf (Join-Path $cartella $script:Impronte) ((@($righe) -join "`n") + "`n")

Test-ListaChiusa $cartella
Test-Nomi $cartella
Test-Contenuti $cartella
Test-NostriFile $cartella
Test-Impronte $cartella
if ($script:Problemi.Count -gt 0) {
    $script:Problemi | ForEach-Object { Write-Host "  - $_" }
    Remove-Item -LiteralPath $cartella -Recurse -Force
    Stop-Pacchetto "$($script:Problemi.Count) problemi nei controlli: la cartella e' stata tolta"
}
$quanti = @(Get-ChildItem -LiteralPath $cartella -Recurse -File -Force).Count
Write-Host "Controlli superati: lista chiusa, nessun file o testo vietato, servizio isolato, $quanti file in $($script:Impronte)."

$tar = Join-Path $env:SystemRoot 'System32\tar.exe'
$elenco = Join-Path $script:Uscita "$nome.mtree"
Write-TestoLf $elenco (Get-ElencoMtree $cartella $nome)
$codice = Invoke-Limitato $tar @('-czf', $archivio, "@$elenco") 600 'pacchetto-tar.log'
Remove-Item -LiteralPath $elenco -Force
if ($codice -ne 0 -or -not (Test-Path -LiteralPath $archivio)) { Stop-Pacchetto "archivio non scritto (codice $codice): build/log/pacchetto-tar.log" }
Write-Host "Pacchetto pronto: build/server/$nome/ e build/server/$nome.tar.gz"
exit 0
