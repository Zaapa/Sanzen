# strumenti/import: importazione headless del progetto Godot (ARCHITETTURA 9.3, 9.6).
# Esce con 0 se l'importazione finisce senza errori. Log: build/log/import*.log
. "$PSScriptRoot/comune.ps1"
Initialize-Ambiente
exit (Invoke-Importazione)
