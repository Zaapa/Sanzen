# strumenti/icone (SNZ-199, ARCHITETTURA 7.4): le icone degli oggetti dai loro modelli, senza Godot e senza finestre.
# Scrive gioco/asset/icone/<id>.png per ogni voce di gioco/dati/oggetti.json (solo se i pixel cambiano) e il foglio
# con tutte le icone in build/da-guardare/icone/foglio.png. Una riga per oggetto, codice diverso da 0 se un modello
# non si legge. Le icone delle abilità e degli stati (SNZ-303): ogni icona_<nome>.bbmodel dei modelli diventa
# gioco/asset/icone/abilita/<nome>.png. Dopo, strumenti/import fa le .import delle icone nuove.
# Log: build/log/icone*.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
$progetto = Join-Path $PSScriptRoot 'icone/Sanzen.Icone.csproj'
$codice = Invoke-Limitato 'dotnet' @('build', $progetto, '--no-restore') 300 'icone-dotnet.log'
if ($codice -ne 0) {
    Write-Host "Compilazione fallita (codice $codice): build/log/icone-dotnet.log"
    exit $codice
}
$foglio = Join-Path $script:Build 'da-guardare/icone'
$argomenti = @((Join-Path $PSScriptRoot 'icone/bin/Debug/net10.0/Sanzen.Icone.dll'), $script:Gioco, $foglio)
$codice = Invoke-Limitato 'dotnet' $argomenti 120 'icone.log'
# I nomi hanno lettere accentate: si scrivono in UTF-8, e la console torna poi com'era.
$codifica = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    Get-Content -LiteralPath (Join-Path $script:Log 'icone.log') -Encoding UTF8 | ForEach-Object { Write-Host $_ }
}
finally { [Console]::OutputEncoding = $codifica }
exit $codice
