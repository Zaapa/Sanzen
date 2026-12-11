# strumenti/format: verifica che il C# rispetti il formato (dotnet format --verify-no-changes).
# Con -Correggi applica le correzioni invece di verificarle. Log: build/log/format.log
param([switch] $Correggi)
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$argomenti = @('format', $script:Soluzione, '--no-restore')
if (-not $Correggi) { $argomenti += '--verify-no-changes' }
$codice = Invoke-Limitato 'dotnet' $argomenti 600 'format.log'
if ($codice -ne 0) { Get-Content -LiteralPath (Join-Path $script:Log 'format.log') -TotalCount 30 | ForEach-Object { Write-Host $_ } }
Write-Host "format: codice $codice"
exit $codice
