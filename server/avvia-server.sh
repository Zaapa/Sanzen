#!/bin/sh
# Sanzen, il server dedicato (docs/proposte/SERVER_DEDICATO.md §2.4, SNZ-293).
#
# Uso: avvia-server.sh [cartella dei dati]     (di base /var/lib/sanzen-server)
#
# Lo avvia il servizio di sistema sanzen-server.service, come utente sanzen-server (ISTRUZIONI.md).
# Avvia il gioco senza finestra in modalità server, con la partita, le copie di riserva, server.json,
# la chiave e il codice d'invito nella cartella dei dati. Non parte come root, e se il server cade non
# riparte da sé: lo fa ripartire il servizio di sistema.
set -eu

if [ "$#" -gt 1 ]; then
    echo "avvia-server.sh: al più un argomento, la cartella dei dati" >&2
    exit 64
fi

if [ "$(id -u)" -eq 0 ]; then
    echo "avvia-server.sh: il server non si avvia come root. Avvialo col servizio: sudo systemctl start sanzen-server" >&2
    exit 77
fi

QUI=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd -P)
CARTELLA=${1:-/var/lib/sanzen-server}

if [ ! -d "$CARTELLA" ]; then
    echo "avvia-server.sh: la cartella dei dati $CARTELLA non c'è (ISTRUZIONI.md, «La cartella dei dati»)" >&2
    exit 66
fi

if [ ! -f "$CARTELLA/server.json" ]; then
    echo "avvia-server.sh: manca $CARTELLA/server.json: crealo da server.esempio.json (ISTRUZIONI.md, «Le impostazioni del server»)" >&2
    exit 66
fi

# I file nuovi sono solo dell'utente del servizio (0600, cartelle 0700).
umask 077

# Il registro di Godot e il suo user:// restano nella cartella dei dati, non nella casa dell'utente (F-4).
XDG_DATA_HOME="$CARTELLA/godot"
mkdir -p "$XDG_DATA_HOME"
# Niente canale di diagnostica di .NET in /tmp.
DOTNET_EnableDiagnostics=0
export XDG_DATA_HOME DOTNET_EnableDiagnostics

cd "$CARTELLA"
# exec: il segnale di chiusura (systemctl stop, Ctrl+C) arriva al gioco, che salva prima di uscire.
exec "$QUI/Sanzen.x86_64" --headless -- --server "--cartella=$CARTELLA"
