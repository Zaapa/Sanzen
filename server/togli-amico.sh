#!/bin/sh
# Sanzen, il server dedicato: toglie un amico dalla partita (ISTRUZIONI.md, «Togliere un amico dalla partita»).
#
# Uso: sudo /opt/sanzen-server/attuale/togli-amico.sh "<nome del personaggio>" [cartella dei dati]
#
# Col server fermo: fa una copia datata di campaigns/ in /var/backups/sanzen-server, poi toglie dalla partita
# di server.json il personaggio con quel nome, il suo posto fra i membri, i suoi corpi rimasti dove è morto
# (con gli oggetti che portava) e i suoi lavori a mano aperti. Nient'altro nella partita nomina il personaggio.
# Se il nome non c'è, o c'è due volte, non cambia niente.
set -eu

if [ "$#" -lt 1 ] || [ "$#" -gt 2 ] || [ -z "$1" ]; then
    echo "Uso: sudo $0 \"<nome del personaggio>\" [cartella dei dati]" >&2
    exit 64
fi

NOME=$1
CARTELLA=${2:-/var/lib/sanzen-server}
COPIE=/var/backups/sanzen-server

if [ "$(id -u)" -ne 0 ]; then
    echo "togli-amico.sh: va lanciato con sudo (la partita è dell'utente sanzen-server)" >&2
    exit 77
fi

if systemctl is-active --quiet sanzen-server 2>/dev/null; then
    echo "togli-amico.sh: il server è acceso. Fermalo prima: sudo systemctl stop sanzen-server" >&2
    exit 75
fi

if ! command -v python3 > /dev/null 2>&1; then
    echo "togli-amico.sh: manca python3 sul server: non ho cambiato niente" >&2
    exit 69
fi

if [ ! -f "$CARTELLA/server.json" ] || [ ! -d "$CARTELLA/campaigns" ]; then
    echo "togli-amico.sh: in $CARTELLA non ci sono server.json e campaigns/" >&2
    exit 66
fi

umask 077

# La copia di prima, come prima di un aggiornamento.
install -d -o root -g root -m 0700 "$COPIE"
COPIA="$COPIE/campaigns-$(date +%Y%m%d-%H%M%S).tar.gz"
tar -czf "$COPIA" -C "$CARTELLA" campaigns
echo "Copia della partita: $COPIA"

# Scrive campaign.json.nuovo accanto alla partita e ne dice il percorso; se non trova il nome, esce con 1.
NUOVO=$(python3 - "$CARTELLA" "$NOME" <<'FINE'
import json, os, sys

cartella, nome = sys.argv[1], sys.argv[2]
with open(os.path.join(cartella, "server.json"), encoding="utf-8") as f:
    numero = json.load(f).get("campaign")
percorso = os.path.join(cartella, "campaigns", str(numero), "campaign.json")
if not os.path.isfile(percorso):
    sys.exit(f"La partita di server.json ({numero}) non c'è in campaigns/: non ho cambiato niente")
with open(percorso, encoding="utf-8") as f:
    partita = json.load(f)

via = [c for c in partita["characters"] if c["name"] == nome]
if len(via) != 1:
    sys.exit(f"Nessun personaggio col nome {nome}, o più di uno: non ho cambiato niente")
membro, personaggio = via[0]["memberId"], via[0]["characterId"]

partita["characters"] = [c for c in partita["characters"] if c["characterId"] != personaggio]
partita["members"] = [m for m in partita["members"] if m["memberId"] != membro]
# I suoi corpi, con gli oggetti che portava: nessuno li deve più poter raccogliere a nome suo.
corpi = partita.get("corpses") or []
partita["corpses"] = [c for c in corpi if c.get("characterId") != personaggio]
lavori = partita.get("openHandwork") or []
partita["openHandwork"] = [w for w in lavori if w.get("characterId") != personaggio]

with open(percorso + ".nuovo", "w", encoding="utf-8") as f:
    json.dump(partita, f, ensure_ascii=False, indent=2)
print(f"Tolto il personaggio {nome} ({len(corpi) - len(partita['corpses'])} corpi): "
      f"nella partita restano {len(partita['characters'])} personaggi e {len(partita['members'])} membri", file=sys.stderr)
print(percorso)
FINE
)

install -o sanzen-server -g sanzen-server -m 0600 "$NUOVO.nuovo" "$NUOVO"
rm -f "$NUOVO.nuovo"
echo "Fatto. Riavvia il server: sudo systemctl start sanzen-server"
