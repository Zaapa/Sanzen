# strumenti/test-sessione: la prova a piu' processi di T-009 (ospitare e unirsi), livello 3 dei test.
# Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia otto copie headless del
# gioco (res://test/rete/session_probe.tscn, che usa la scena principale e il menu veri), ognuna con la
# sua cartella dei salvataggi (e quindi il suo memberId) e, dove serve, i suoi dati o i suoi testi:
#   ospite  apre da "Ospita" una partita salvata; il router finto fallisce      -> codice d'invito
#   c1      "Unisciti" col solo codice d'invito                                  -> entra
#   c2      l'indirizzo 127.0.0.1:porta scritto a mano, copia dei dati uguale     -> entra
#   c3      l'indirizzo a mano, copia con la sola tabella dei testi cambiata      -> entra (4 giocatori)
# poi, con la partita piena (l'ordine dei controlli: versione, dati, posti):
#   c4      un solo valore diverso in gioco/dati (parametri.json, player.maxHealth) -> "Dati di gioco diversi"
#   c5      versione del gioco diversa                                           -> "Versione diversa"
#   c6      protocolVersion diverso                                              -> "Versione diversa"
#   c7      tutto uguale, il quinto giocatore                                    -> "Partita piena"
# L'ospite controlla giocatori, rifiuti e salvataggio invariato e chiude la partita; ogni client
# controlla di essere entrato (e di vedere l'ospite andarsene) o di essere rimasto nel menu col
# messaggio. Lo script controlla poi che i memberId di settings.json dei client siano arrivati
# all'ospite, che il registro del gioco dell'ospite non li scriva interi (SNZ-292, SV-2) e che l'impronta dei dati della
# copia coi testi cambiati sia quella dell'ospite.
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore, e i controlli passano.
#
# Parametri:
#   -Porta       porta UDP dell'ospite (default 47460; mai la 27450 del gioco). I client usano come
#                porta locale Porta+1 ... Porta+7.
#   -Cartella    dove vanno salvataggi, dati, testi, codice d'invito ed esito di ogni processo
#                (default build/prove-sessione; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo della prova (default 150); allo scadere chiude i processi per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
# Log: build/log/test-sessione-*.log; esito dell'ospite in <Cartella>/esito.txt.
param(
    [int] $Porta = 47460,
    [string] $Cartella = '',
    [int] $TimeoutSec = 150,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 7 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65520) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-sessione' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null
$invito = Join-Path $Cartella 'invito.txt'
$stato = Join-Path $Cartella 'giocatori.txt'
$esito = Join-Path $Cartella 'esito.txt'

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)
$scena = 'res://test/rete/session_probe.tscn'

# Le copie del gioco: dati uguali, un valore dei dati cambiato, la sola tabella dei testi cambiata.
function New-CopiaDati([string]$Nome) {
    $cartellaDati = Join-Path $Cartella "$Nome/dati"
    New-Item -ItemType Directory -Force -Path $cartellaDati | Out-Null
    Copy-Item -Path (Join-Path $script:Gioco 'dati/*.json') -Destination $cartellaDati
    return $cartellaDati
}
$datiUguali = New-CopiaDati 'c2'
$datiDiversi = New-CopiaDati 'c4'
$parametri = Join-Path $datiDiversi 'parametri.json'
$testo = [System.IO.File]::ReadAllText($parametri)
$cambiato = [regex]::Replace($testo, '("maxHealth"\s*:\s*)(\d+)', { param($m) $m.Groups[1].Value + ([int]$m.Groups[2].Value + 1) }, 1)
if ($cambiato -eq $testo) { throw 'player.maxHealth non trovato in parametri.json: la copia coi dati diversi non si prepara.' }
[System.IO.File]::WriteAllText($parametri, $cambiato)
$testi = Join-Path $Cartella 'c3/testi.csv'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $testi) | Out-Null
$tabella = [System.IO.File]::ReadAllText((Join-Path $script:Gioco 'testi/testi.csv'))
$etichetta = 'Unisciti (testi cambiati)'
$tabellaCambiata = $tabella.Replace("`nmenu.main.join,Unisciti,Join`n", "`nmenu.main.join,$etichetta,Join (texts changed)`n")
if ($tabellaCambiata -eq $tabella) { throw 'menu.main.join non trovato in testi.csv: la copia coi testi diversi non si prepara.' }
[System.IO.File]::WriteAllText($testi, $tabellaCambiata)
Write-Host "copie: dati uguali in $datiUguali; player.maxHealth cambiato in $parametri; testi cambiati in $testi"

function Get-Salvataggi([string]$Nome) { return Join-Path $Cartella "$Nome/salvataggi" }
function Start-Copia([string]$Nome, [string[]]$Argomenti) {
    return Start-ProcessoProva 'test-sessione' $Nome $scena (@("--name=$Nome", "--port=$Porta", "--timeout=$TimeoutSec",
        ('--saves-dir=' + (Get-Salvataggi $Nome))) + $Argomenti)
}

$processi = @()
$inizio = Get-Date
$indirizzo = "127.0.0.1:$Porta"
try {
    $processi += Start-Copia 'ospite' @('--role=host', "--status-file=$stato", "--invite-file=$invito", "--results-file=$esito",
        '--expect-joined=3', '--expect-rejections=join.content_mismatch,join.version_mismatch,join.version_mismatch,join.session_full')

    # Il codice d'invito lo scrive l'ospite quando la partita e' aperta.
    while (-not (Test-Path -LiteralPath $invito)) {
        if ($processi[0].Processo.HasExited) { throw "L'ospite e' uscito prima di scrivere il codice d'invito (build/log/test-sessione-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 60) { throw 'Il codice d''invito non e'' arrivato entro 60 s.' }
        Start-Sleep -Milliseconds 200
    }
    $codiceInvito = ([string](Get-Content -LiteralPath $invito -Raw)).Trim()
    if ($codiceInvito -eq '') { throw "L'ospite non ha scritto un codice d'invito (build/log/test-sessione-ospite.log)." }
    Write-Host "codice d'invito: $codiceInvito"

    $processi += Start-Copia 'c1' @('--role=client', "--local-port=$($Porta + 1)", "--target=$codiceInvito", '--expect=join')
    $processi += Start-Copia 'c2' @('--role=client', "--local-port=$($Porta + 2)", "--target=$indirizzo", "--data-dir=$datiUguali", '--expect=join')
    $processi += Start-Copia 'c3' @('--role=client', "--local-port=$($Porta + 3)", "--target=$indirizzo", "--texts-file=$testi",
        "--expect-join-label=$etichetta", '--expect=join')

    # I rifiuti si provano a partita piena: ospite e tre client.
    while ((-not (Test-Path -LiteralPath $stato)) -or (([string](Get-Content -LiteralPath $stato -Raw)).Trim() -ne '4')) {
        if ($processi[0].Processo.HasExited) { throw "L'ospite e' uscito prima che la partita fosse piena (build/log/test-sessione-ospite.log)." }
        if (((Get-Date) - $inizio).TotalSeconds -gt 90) { throw 'La partita non e'' arrivata a 4 giocatori entro 90 s.' }
        Start-Sleep -Milliseconds 200
    }
    Write-Host 'partita piena: 4 giocatori'

    $processi += Start-Copia 'c4' @('--role=client', "--local-port=$($Porta + 4)", "--target=$indirizzo", "--data-dir=$datiDiversi", '--expect=join.content_mismatch')
    $processi += Start-Copia 'c5' @('--role=client', "--local-port=$($Porta + 5)", "--target=$indirizzo", '--game-version=0.0.0-prova', '--expect=join.version_mismatch')
    $processi += Start-Copia 'c6' @('--role=client', "--local-port=$($Porta + 6)", "--target=$codiceInvito", '--protocol=6', '--expect=join.version_mismatch')
    $processi += Start-Copia 'c7' @('--role=client', "--local-port=$($Porta + 7)", "--target=$codiceInvito", '--expect=join.session_full')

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
    if ($voce.Nome -ne 'ospite') { Show-Righe $voce.Log '\[test-sessione\]' }
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
Show-Righe 'test-sessione-ospite.log' '\[test-sessione\]'
if ($processi.Count -lt 8) { $codice = 1 }

# I memberId di settings.json arrivano all'ospite: entrati c1-c3, rifiutati c4-c7.
$righeEsito = if (Test-Path -LiteralPath $esito) { Get-Content -LiteralPath $esito } else { @() }
foreach ($nome in 'c1', 'c2', 'c3', 'c4', 'c5', 'c6', 'c7') {
    $impostazioni = Join-Path (Get-Salvataggi $nome) 'settings.json'
    if (-not (Test-Path -LiteralPath $impostazioni)) { Write-Host "FALLITO $($nome): manca $impostazioni"; $codice = 1; continue }
    $membro = (Get-Content -LiteralPath $impostazioni -Raw | ConvertFrom-Json).memberId
    $atteso = if ($nome -in 'c1', 'c2', 'c3') { 'entrato:' } else { 'rifiutato:' }
    $trovato = @($righeEsito | Where-Object { $_ -match [regex]::Escape($atteso) -and $_ -match [regex]::Escape("memberId $membro") }).Count -gt 0
    $altrove = @($righeEsito | Where-Object { $_ -notmatch [regex]::Escape($atteso) -and $_ -match [regex]::Escape("memberId $membro") }).Count -gt 0
    if ($trovato -and -not $altrove) { Write-Host "OK $($nome): l'ospite ha ricevuto il memberId $membro di settings.json ($atteso)" }
    else { Write-Host "FALLITO $($nome): il memberId $membro di settings.json non e' fra i '$atteso' dell'ospite"; $codice = 1 }
}

# SNZ-292 (SV-2, L-1): il registro del gioco dell'ospite non scrive mai un memberId intero (le righe della prova si', nel suo esito).
$logOspite = Join-Path $script:Log 'test-sessione-ospite.log'
$righeGioco = if (Test-Path -LiteralPath $logOspite) { @(Get-Content -LiteralPath $logOspite | Where-Object { $_ -match '^\[Sanzen\]' }) } else { @() }
$interi = @(foreach ($nome in 'c1', 'c2', 'c3', 'c4', 'c5', 'c6', 'c7') {
    $impostazioni = Join-Path (Get-Salvataggi $nome) 'settings.json'
    if (-not (Test-Path -LiteralPath $impostazioni)) { continue }
    $membro = (Get-Content -LiteralPath $impostazioni -Raw | ConvertFrom-Json).memberId
    if (@($righeGioco | Where-Object { $_.ToLowerInvariant().Contains($membro.ToLowerInvariant()) }).Count -gt 0) { $nome }
})
if ($righeGioco.Count -gt 0 -and $interi.Count -eq 0) { Write-Host "OK nel registro del gioco dell'ospite ($($righeGioco.Count) righe) nessun memberId intero dei client" }
else { Write-Host "FALLITO nel registro del gioco dell'ospite ($($righeGioco.Count) righe) ci sono i memberId interi di: $($interi -join ', ')"; $codice = 1 }

# L'impronta dei dati: uguale per la copia coi soli testi cambiati, diversa per quella col valore cambiato.
function Get-Impronta([string]$Nome) {
    $riga = Select-String -LiteralPath (Join-Path $script:Log "test-sessione-$Nome.log") -Pattern 'contentHash ([0-9a-f]{64})' | Select-Object -First 1
    if ($null -eq $riga) { return '' }
    return $riga.Matches[0].Groups[1].Value
}
$improntaOspite = Get-Impronta 'ospite'
$improntaTesti = Get-Impronta 'c3'
$improntaDati = Get-Impronta 'c4'
if ($improntaOspite -ne '' -and $improntaTesti -eq $improntaOspite -and $improntaDati -ne '' -and $improntaDati -ne $improntaOspite) {
    Write-Host "OK contentHash: ospite $improntaOspite = c3 (solo testi cambiati); c4 (player.maxHealth cambiato) $improntaDati"
}
else {
    Write-Host "FALLITO contentHash: ospite '$improntaOspite', c3 '$improntaTesti', c4 '$improntaDati'"
    $codice = 1
}

Write-Host "test-sessione: codice $codice"
exit $codice
