# strumenti/test-incastri: nei luoghi veri non si resta incastrati da nessuna parte e l'ospite non respinge chi gioca onesto
# (SNZ-118, SNZ-113), per intero; una parte breve sta in test-game. Copie headless del gioco sulla scena
# res://test/incastri/wedge_probe.tscn, ognuna con una parte: i posti in cui e' successo, e per ogni luogo gli spigoli e i giri a
# caso coi semi dati. Nessuna rete: si gioca da soli.
#
# Parametri:
#   -Semi        i semi dei giri e degli spigoli (default 1,2,3).
#   -Spigoli     corse contro gli spigoli per ogni luogo e seme (default 1000).
#   -Giri        giri lunghi per ogni luogo e seme (default 340: con tre luoghi e tre semi, 3060).
#   -Ogni        nei posti si prova una corsa ogni tante (default 1: tutte).
#   -Insieme     quanti processi alla volta (default 4).
#   -Cartella    salvataggi di ogni processo (default build/prove-incastri; si svuota a ogni corsa).
#   -TimeoutSec  tetto di tempo di ogni processo (default 3000); allo scadere lo chiude per PID.
#   -SenzaImport salta compilazione e importazione (se appena fatte).
#   -Luoghi      solo questi luoghi, senza i posti (default tutti: i campioni, il campo base, la sala del trono del boss, SNZ-40, e la citta', SNZ-363).
# Log: build/log/test-incastri-<parte>.log
param(
    [int[]] $Semi = @(1, 2, 3),
    [int] $Spigoli = 1000,
    [int] $Giri = 340,
    [int] $Ogni = 1,
    [ValidateRange(1, 16)] [int] $Insieme = 4,
    [string] $Cartella = '',
    [int] $TimeoutSec = 3000,
    [switch] $SenzaImport,
    [string[]] $Luoghi = @()
)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente

if ($Cartella -eq '') { $Cartella = Join-Path $script:Build 'prove-incastri' }
$Cartella = [System.IO.Path]::GetFullPath($Cartella)
if (Test-Path -LiteralPath $Cartella) { Remove-Item -LiteralPath $Cartella -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Cartella | Out-Null

if (-not $SenzaImport) {
    $codice = Invoke-Importazione
    if ($codice -ne 0) { exit $codice }
}

# Nome della parte, e cio' che il nome delle prove deve contenere (WedgeCheck).
$parti = [System.Collections.Generic.Queue[object]]::new()
if ($Luoghi.Count -eq 0) {
    foreach ($posto in @('muro e cassa', 'scaffale e armadio', 'muro e banco, di fronte', 'muro e banco, di fianco', 'muro vicino alla cassa', 'muro basso e tenda')) {
        $parti.Enqueue(@{ Nome = ($posto -replace ',? ', '-'); Solo = $posto; Seme = $Semi[0] })
    }
    $Luoghi = @('piazza_campione', 'campo_campione', 'dungeon_campione', 'campo_base', 'cr_trono_dei_lumi', 'citta')
}
foreach ($luogo in $Luoghi) {
    # SNZ-363: nella citta' anche le vie, una volta: i ponti, i muretti da saltare, il percorso fino al molo.
    if ($luogo -eq 'citta') { $parti.Enqueue(@{ Nome = 'vie-citta'; Solo = 'vie di citta'; Seme = $Semi[0] }) }
    foreach ($seme in $Semi) {
        $parti.Enqueue(@{ Nome = "spigoli-$luogo-$seme"; Solo = "spigoli di $luogo"; Seme = $seme })
        $parti.Enqueue(@{ Nome = "giri-$luogo-$seme"; Solo = "giri a caso in $luogo"; Seme = $seme })
    }
}
$totale = $parti.Count

$falliti = @()
$vivi = @()
try {
    while ($parti.Count -gt 0 -or $vivi.Count -gt 0) {
        while ($parti.Count -gt 0 -and $vivi.Count -lt $Insieme) {
            $parte = $parti.Dequeue()
            $salvataggi = Join-Path $Cartella $parte.Nome
            New-Item -ItemType Directory -Force -Path $salvataggi | Out-Null
            $voce = Start-ProcessoProva 'test-incastri' $parte.Nome 'res://test/incastri/wedge_probe.tscn' @(
                "--saves-dir=$salvataggi", "--semi=$($parte.Seme)", "--spigoli=$Spigoli", "--giri=$Giri", "--ogni=$Ogni", "--solo=$($parte.Solo)")
            $vivi += [pscustomobject]@{ Voce = $voce; Scade = [DateTime]::UtcNow.AddSeconds($TimeoutSec) }
        }
        Start-Sleep -Milliseconds 500
        foreach ($uno in @($vivi)) {
            $scaduto = [DateTime]::UtcNow -gt $uno.Scade
            if (-not $uno.Voce.Processo.HasExited -and -not $scaduto) { continue }
            if ($scaduto) { Stop-ProcessiProva @($uno.Voce) }
            $vivi = @($vivi | Where-Object { $_ -ne $uno })
            Show-Righe $uno.Voce.Log '^\[incastri\] .*prove, '
            $errori = @(Get-ErroriGodot $uno.Voce.Log)
            if ($scaduto -or $uno.Voce.Processo.ExitCode -ne 0 -or $errori.Count -gt 0) {
                Write-Host "[test-incastri] $($uno.Voce.Nome): FALLITO, build/log/$($uno.Voce.Log)"
                Show-Righe $uno.Voce.Log '^\[incastri\]   |FALLITO:|ERRORE:'
                $falliti += $uno.Voce.Nome
            }
        }
    }
} finally {
    Stop-ProcessiProva @($vivi | ForEach-Object { $_.Voce })
}

if ($falliti.Count -eq 0) {
    Write-Host "[test-incastri] RIUSCITO: $totale parti"
    exit 0
}
Write-Host "[test-incastri] $($falliti.Count) parti fallite su ${totale}: $($falliti -join ', ')"
exit 1
