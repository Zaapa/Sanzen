#!/bin/sh
# Sanzen, il server dedicato: torna alla versione di prima con la sua copia della partita (ISTRUZIONI.md, «Tornare
# indietro», SNZ-335).
#
# Uso: sudo /opt/sanzen-server/attuale/torna-indietro.sh [<versione di prima> <copia>] [--attesa <secondi>]
#
# Senza versione e copia torna a quelle dell'ultimo aggiornamento riuscito di aggiorna-server.sh
# (/var/backups/sanzen-server/ultimo-aggiornamento). Con versione e copia (i nomi, come li dicono
# ls /opt/sanzen-server e sudo ls /var/backups/sanzen-server) torna a quelle. Ferma il server, sposta `attuale`,
# rimette il servizio di quella versione se è diverso, mette la partita di adesso da parte in
# /var/lib/sanzen-server/campaigns-scartata-<data>, rimette la copia, avvia e aspetta nel registro «partita fissa
# aperta sul relay» per al più <secondi> (di base 120). I passi sono quelli di aggiorna-server.sh, accanto.
set -eu

QUI=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd -P)
exec sh "$QUI/aggiorna-server.sh" --indietro "$@"
