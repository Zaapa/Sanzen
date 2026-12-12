# strumenti/test-relay: test di livello 1 del relay (relay/Sanzen.Relay.Tests, xUnit, senza motore).
# Le prove coi socket veri ascoltano solo su 127.0.0.1, porte 49950-49984 (mai quelle del gioco).
# Log: build/log/test-relay.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$progetto = Join-Path $script:Radice 'relay/Sanzen.Relay.Tests/Sanzen.Relay.Tests.csproj'
$codice = Invoke-Limitato 'dotnet' @('test', $progetto, '--no-restore') 600 'test-relay.log'
Show-Righe 'test-relay.log' '(Superato|Non superato|Passed|Failed)[!]?\s+-|\[FAIL\]|error '
exit $codice
