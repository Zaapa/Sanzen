# strumenti/verifica_modelli: il controllo dei modelli prima del commit (ARCHITETTURA 7.4 e 9.6, A-31).
# Senza file controlla tutta gioco/asset/modelli/; con --correggi prima riporta i .bbmodel alla forma
# canonica. Una riga per problema, e codice diverso da 0 se ce n'e' uno. Non usa Godot.
# Log: build/log/verifica_modelli*.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$progetto = Join-Path $PSScriptRoot 'verifica_modelli/Sanzen.VerificaModelli.csproj'
$codice = Invoke-Limitato 'dotnet' @('build', $progetto, '--no-restore') 300 'verifica_modelli-dotnet.log'
if ($codice -ne 0) {
    Write-Host "Compilazione fallita (codice $codice): build/log/verifica_modelli-dotnet.log"
    exit $codice
}
# I percorsi sono relativi alla cartella di chi lancia lo script; il programma gira nella radice.
$argomenti = @((Join-Path $PSScriptRoot 'verifica_modelli/bin/Debug/net10.0/Sanzen.VerificaModelli.dll'), (Join-Path $script:Gioco 'asset/modelli'))
foreach ($voce in $args) {
    if ("$voce".StartsWith('-')) { $argomenti += "$voce" }
    else { $argomenti += $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath("$voce") }
}
$codice = Invoke-Limitato 'dotnet' $argomenti 120 'verifica_modelli.log'
# I motivi hanno lettere accentate: si scrivono in UTF-8, e la console torna poi com'era.
$codifica = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    Get-Content -LiteralPath (Join-Path $script:Log 'verifica_modelli.log') -Encoding UTF8 | ForEach-Object { Write-Host $_ }
}
finally { [Console]::OutputEncoding = $codifica }
exit $codice
