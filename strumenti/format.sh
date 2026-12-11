#!/bin/sh
# Lancia lo script PowerShell omonimo (il gioco si sviluppa e si costruisce su Windows).
exec powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$(dirname "$0")/$(basename "$0" .sh).ps1" "$@"
