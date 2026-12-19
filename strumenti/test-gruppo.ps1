# strumenti/test-gruppo: la prova a piu' processi di SNZ-130 (in gruppo F7 e F6 portano tutti nel campo e nel dungeon campione),
# livello 3 dei test. Sulla stessa macchina, senza finestre e solo sul loopback (127.0.0.1), avvia copie headless del gioco
# (res://test/rete/group_probe.tscn, che usa la scena principale e il menu veri, coi comandi di prova), ognuna con la sua
# cartella dei salvataggi:
#   ospite     apre la partita dal campo base vero, preme F7 e poi F6
#   versione   una copia della versione 0.0.1 (SNZ-342), prima degli altri: resta nel menu con "Versione diversa" e la versione
#              dell'ospite
#   primo      entra e crea il personaggio, prende minerale e spada; chiede all'ospite lo sblocco di nodi dell'albero della sua classe,
#              prima senza punti e poi coi punti che l'ospite gli da' (SNZ-345); arriva nel campo e il minerale va nella grande cassa (SNZ-254),
#              preme F7 (l'avviso), cammina, corre e salta; nel dungeon passa la porta
#   secondo    entra a partita iniziata e arriva nel campo; nel dungeon passa la porta, poi esce
#   secondo-2  la stessa cartella di secondo: rientra e arriva nel dungeon, dove sta il gruppo
# SNZ-347: dopo la porta l'ospite porta tutti nel piano 1 del dungeon vero (secondo gioca da Arciere) e vi abbatte dieci nemici; secondo esce a
# meta' run; l'ospite porta primo in citta' e poi di nuovo nel dungeon campione, e solo allora secondo-2 rientra: fuori dal dungeon la sua
# stessa run finisce. Ognuno riceve una volta i punti della sua classe.
# Ognuno controlla di essere nel luogo costruito, al suo posto, e di vedere gli altri; nessuno e' mai riportato indietro.
# Esce con 0 se ogni processo chiude con 0, senza righe d'errore del motore.
#
# Parametri:
#   -Porta        porta UDP dell'ospite (default 58300; mai la 27450 del gioco). I client usano come porta locale Porta+1 ... Porta+4.
#   -Cartella     dove vanno salvataggi e passi (default build/prove-gruppo; si svuota a ogni corsa).
#   -TimeoutSec   tetto di tempo della prova (default 300); allo scadere chiude i processi per PID.
#   -SenzaImport  salta compilazione e importazione (se appena fatte).
# Log: build/log/test-gruppo-*.log.
param(
    [int] $Porta = 58300,
    [string] $Cartella = '',
    [int] $TimeoutSec = 300,
    [switch] $SenzaImport
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Porta -le 27450 -and $Porta + 4 -ge 27450) { throw 'La prova non usa la porta del gioco (27450): scegli un''altra -Porta.' }
if ($Porta -lt 1024 -or $Porta -gt 65530) { throw "Porta fuori intervallo: $Porta" }
if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-gruppo' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
$passi = Join-Path $Cartella 'passi'
New-Item -ItemType Directory -Force -Path $passi | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}
[void](Get-GodotPath)

function Start-Copia([string]$Chi, [string]$Cartellina, [string[]]$Altri) {
    return Start-ProcessoProva 'test-gruppo' $Chi 'res://test/rete/group_probe.tscn' (@("--name=$Chi", "--port=$Porta", "--timeout=$TimeoutSec",
        "--steps-dir=$passi", ('--saves-dir=' + (Join-Path $Cartella "$Cartellina/salvataggi"))) + $Altri)
}
function Wait-Passo([string]$Passo, [object[]]$Avviati, [datetime]$Limite) {
    while (-not (Test-Path -LiteralPath (Join-Path $passi "$Passo.txt"))) {
        foreach ($voce in $Avviati) {
            if ($voce.Processo.HasExited) { throw "$($voce.Nome) e' uscito prima del passo '$Passo'." }
        }
        if ((Get-Date) -gt $Limite) { throw "Il passo '$Passo' non e' arrivato in tempo." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "passo: $Passo"
}

$processi = @()
$finiti = @()
$limite = (Get-Date).AddSeconds($TimeoutSec + 15)
$codice = 0
try {
    $processi += Start-Copia 'ospite' 'ospite' @()
    Wait-Passo 'aperta' $processi $limite
    # versione esce da sola dopo il rifiuto: sta fuori da $processi, che Wait-Passo vuole vivi.
    $finiti += Start-Copia 'versione' 'versione' @("--local-port=$($Porta + 4)", '--game-version=0.0.1')
    if (-not $finiti[0].Processo.WaitForExit(90000)) { throw 'versione non e'' uscita entro 90 s.' }
    $processi += Start-Copia 'primo' 'primo' @("--local-port=$($Porta + 1)")
    Wait-Passo 'secondo-vieni' $processi $limite
    $secondo = Start-Copia 'secondo' 'secondo' @("--local-port=$($Porta + 2)")
    $processi += $secondo
    Wait-Passo 'secondo-esci' $processi $limite
    if (-not $secondo.Processo.WaitForExit(30000)) { throw 'secondo non e'' uscito entro 30 s.' }
    # SNZ-347: secondo-2 rientra quando il gruppo e' fuori dal dungeon.
    Wait-Passo 'gruppo-fuori' @($processi | Where-Object { $_ -ne $secondo }) $limite
    $processi += Start-Copia 'secondo-2' 'secondo' @("--local-port=$($Porta + 3)")
    foreach ($voce in $processi) {
        [void]$voce.Processo.WaitForExit([int][Math]::Max(0, ($limite - (Get-Date)).TotalMilliseconds))
    }
}
catch {
    Write-Host "FALLITO: $_"
    $codice = 1
}
finally {
    # Chi non ha finito si chiude per PID, col suo albero: solo i processi avviati qui.
    Stop-ProcessiProva ($finiti + $processi)
}

$processi = $finiti + $processi
foreach ($voce in $processi) {
    $voce.Processo.WaitForExit()
    $uscita = $voce.Processo.ExitCode
    Show-Righe $voce.Log '\[test-gruppo\]'
    $errori = @(Get-ErroriGodot $voce.Log)
    $errori | Select-Object -First 10 | ForEach-Object { Write-Host $_ }
    Write-Host "$($voce.Nome): codice $uscita, $($errori.Count) righe d'errore del motore"
    if ($uscita -ne 0 -or $errori.Count -gt 0) { $codice = 1 }
}
if ($processi.Count -lt 5) { $codice = 1 }

Write-Host "test-gruppo: codice $codice"
exit $codice
