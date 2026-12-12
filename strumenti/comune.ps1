# Funzioni comuni agli script di strumenti/ (ARCHITETTURA 9.6).
# Si include con:  . "$PSScriptRoot/comune.ps1"
# Regole: Godot solo con --headless e dal percorso in SANZEN_GODOT; ogni processo senza finestra,
# con un tetto di tempo, chiuso per PID; l'uscita lunga va in build/log/.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$script:Radice = Split-Path -Parent $PSScriptRoot
$script:Gioco = Join-Path $script:Radice 'gioco'
$script:Build = Join-Path $script:Radice 'build'
$script:Log = Join-Path $script:Build 'log'
$script:Soluzione = Join-Path $script:Radice 'Sanzen.sln'
$script:ProgettoGioco = Join-Path $script:Gioco 'Sanzen.csproj'
$script:ProgettoTestCore = Join-Path $script:Radice 'core/Sanzen.Core.Tests/Sanzen.Core.Tests.csproj'

function Initialize-Ambiente {
    # Le variabili del canale del team non arrivano a dotnet ne' al motore.
    Remove-Item Env:BROTEAM_URL -ErrorAction SilentlyContinue
    Remove-Item Env:BROTEAM_MACHINE_KEY -ErrorAction SilentlyContinue
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    # Nessun processo di compilazione che resta vivo dopo lo script.
    $env:MSBUILDDISABLENODEREUSE = '1'
    $env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
    $env:UseSharedCompilation = 'false'
    New-Item -ItemType Directory -Force -Path $script:Log | Out-Null
}

function Get-GodotPath {
    $percorso = $env:SANZEN_GODOT
    if ([string]::IsNullOrWhiteSpace($percorso)) {
        throw "La variabile SANZEN_GODOT non e' impostata: deve contenere il percorso dell'eseguibile di Godot 4.8 .NET (README, 'Ambiente')."
    }
    if (-not (Test-Path -LiteralPath $percorso -PathType Leaf)) {
        throw "La variabile SANZEN_GODOT non punta a un file esistente."
    }
    return $percorso
}

function ConvertTo-ArgomentoCmd([string]$Valore) {
    if ($Valore -eq '' -or $Valore -match '[\s&|<>^"]') {
        return '"' + ($Valore -replace '"', '""') + '"'
    }
    return $Valore
}

# Avvia un comando senza finestra, con l'uscita (stdout e stderr) in build/log/<NomeLog>,
# aspetta al piu' TimeoutSec secondi e, se non ha finito, chiude il suo albero per PID.
# Restituisce il codice d'uscita (124 se scaduto il tempo).
# Con -UserIsolato il processo vede APPDATA in build/prove-appdata: il gioco avviato da una prova
# scrive il suo user:// li', non nella cartella utente della persona. (Non vale per l'editor, che
# in APPDATA trova i modelli di esportazione.)
function Invoke-Limitato {
    param(
        [Parameter(Mandatory)] [string] $Programma,
        [Parameter(Mandatory)] [string[]] $Argomenti,
        [Parameter(Mandatory)] [int] $TimeoutSec,
        [Parameter(Mandatory)] [string] $NomeLog,
        [switch] $UserIsolato
    )
    $fileLog = Join-Path $script:Log $NomeLog
    $riga = (@($Programma) + $Argomenti | ForEach-Object { ConvertTo-ArgomentoCmd $_ }) -join ' '
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
    $info.Arguments = '/d /s /c "' + $riga + ' > ' + (ConvertTo-ArgomentoCmd $fileLog) + ' 2>&1"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $script:Radice
    if ($UserIsolato) {
        $appData = Join-Path $script:Build 'prove-appdata'
        New-Item -ItemType Directory -Force -Path $appData | Out-Null
        $info.EnvironmentVariables['APPDATA'] = $appData
    }
    $processo = [System.Diagnostics.Process]::Start($info)
    if (-not $processo.WaitForExit($TimeoutSec * 1000)) {
        Write-Host "Tempo scaduto ($TimeoutSec s): chiudo il processo $($processo.Id) e i suoi figli."
        & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $processo.Id /T /F | Out-Null
        $processo.WaitForExit()
        return 124
    }
    $processo.WaitForExit()
    return $processo.ExitCode
}

# Righe d'errore del motore in un log (ERROR:, SCRIPT ERROR:, USER ERROR:, anche coi colori ANSI).
function Get-ErroriGodot([string]$NomeLog) {
    $fileLog = Join-Path $script:Log $NomeLog
    if (-not (Test-Path -LiteralPath $fileLog)) { return @() }
    return @(Select-String -LiteralPath $fileLog -Pattern '^(\x1b\[[0-9;]*m|\s)*(ERROR|SCRIPT ERROR|USER ERROR):' | ForEach-Object { $_.Line })
}

function Show-Righe([string]$NomeLog, [string]$Modello) {
    $fileLog = Join-Path $script:Log $NomeLog
    if (Test-Path -LiteralPath $fileLog) {
        Select-String -LiteralPath $fileLog -Pattern $Modello | ForEach-Object { Write-Host $_.Line }
    }
}

# Godot segna `valid=false` nel .import di un file che non e' riuscito a importare e poi lo salta finche'
# il file non cambia: una seconda importazione riuscirebbe in silenzio, e un modello rifiutato perche'
# mancava il PNG non tornerebbe da solo. Senza quella riga il motore lo riprova (T-060).
function Reset-ImportazioniFallite {
    $modelli = Join-Path $script:Gioco 'asset/modelli'
    if (-not (Test-Path -LiteralPath $modelli)) { return }
    foreach ($file in Get-ChildItem -LiteralPath $modelli -Filter '*.import' -File) {
        $testo = [System.IO.File]::ReadAllText($file.FullName)
        $nuovo = $testo -replace '(?m)^valid=false\r?\n', ''
        if ($nuovo -ne $testo) { [System.IO.File]::WriteAllText($file.FullName, $nuovo) }
    }
}

# Godot si fida di .godot/editor/filesystem_cache: se le date di un modello e del suo .import sono quelle
# dell'ultima scansione non controlla altro, nemmeno la versione dell'importatore, e tiene in silenzio la
# scena vecchia. Con la data nuova rifa' il controllo, e reimporta solo se serve (T-062): il numero della
# versione resta solo in BbmodelImporter._GetFormatVersion.
function Reset-DateModelli {
    $modelli = Join-Path $script:Gioco 'asset/modelli'
    if (-not (Test-Path -LiteralPath $modelli)) { return }
    foreach ($file in Get-ChildItem -LiteralPath $modelli -Filter '*.bbmodel.import' -File) {
        $file.LastWriteTimeUtc = [DateTime]::UtcNow
    }
}

# Importazione headless del progetto Godot: compila il C# del gioco, poi importa le risorse.
# Restituisce 0 se finisce senza errori.
function Invoke-Importazione {
    $godot = Get-GodotPath
    $codice = Invoke-Limitato 'dotnet' @('build', $script:ProgettoGioco, '--no-restore') 600 'import-dotnet.log'
    if ($codice -ne 0) {
        Write-Host "Compilazione C# del gioco fallita (codice $codice): build/log/import-dotnet.log"
        return $codice
    }
    Reset-ImportazioniFallite
    Reset-DateModelli
    $codice = Invoke-Limitato $godot @('--headless', '--path', $script:Gioco, '--import', '--log-file', (Join-Path $script:Log 'import-godot.log')) 600 'import.log'
    $errori = @(Get-ErroriGodot 'import.log')
    if ($codice -ne 0 -or $errori.Count -gt 0) {
        Write-Host "Importazione fallita (codice $codice, $($errori.Count) righe d'errore): build/log/import.log"
        $errori | Select-Object -First 20 | ForEach-Object { Write-Host $_ }
        if ($codice -eq 0) { return 1 }
        return $codice
    }
    Write-Host 'Importazione headless riuscita, senza errori.'
    return 0
}

# Avvia in background, senza finestra, un processo di una prova a piu' processi (test-net,
# test-sessione): Godot headless sulla scena data, uscita su build/log/<Prefisso>-<Nome>.log, APPDATA
# in build/prove-appdata (il gioco non scrive nella cartella utente della persona). Chi lo avvia lo
# aspetta col suo tetto di tempo e, se non ha finito, lo chiude per PID (Stop-ProcessiProva).
function Start-ProcessoProva([string]$Prefisso, [string]$Nome, [string]$Scena, [string[]]$ArgomentiProva) {
    $godot = Get-GodotPath
    $argomenti = @('--headless', '--path', $script:Gioco, $Scena, '--log-file', (Join-Path $script:Log "$Prefisso-$Nome-godot.log"), '--') + $ArgomentiProva
    $fileLog = Join-Path $script:Log "$Prefisso-$Nome.log"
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
    return [pscustomobject]@{ Nome = $Nome; Processo = $p; Log = "$Prefisso-$Nome.log" }
}

# Chiude per PID, col suo albero, ogni processo avviato da Start-ProcessoProva che non ha finito.
function Stop-ProcessiProva([object[]]$Processi) {
    foreach ($voce in $Processi) {
        if (-not $voce.Processo.HasExited) {
            Write-Host "Tempo scaduto: chiudo $($voce.Nome) (PID $($voce.Processo.Id)) e i suoi figli."
            & (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $voce.Processo.Id /T /F | Out-Null
            $voce.Processo.WaitForExit()
        }
    }
}
