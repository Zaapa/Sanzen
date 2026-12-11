# strumenti/test-core: test di livello 1 (core/Sanzen.Core.Tests, xUnit, senza motore).
# Log: build/log/test-core.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$codice = Invoke-Limitato 'dotnet' @('test', $script:ProgettoTestCore, '--no-restore') 600 'test-core.log'
Show-Righe 'test-core.log' '(Superato|Non superato|Passed|Failed)[!]?\s+-|\[FAIL\]|error '
exit $codice
