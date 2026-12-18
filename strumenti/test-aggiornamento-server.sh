#!/bin/sh
# strumenti/test-aggiornamento-server: server/aggiorna-server.sh e server/torna-indietro.sh (SNZ-335) su un albero finto
# che imita /opt/sanzen-server, /var/lib/sanzen-server, /var/backups/sanzen-server e /etc/systemd/system (la variabile
# SANZEN_PROVA_RADICE degli script), senza systemd vero, senza root, senza rete e senza il motore.
# In testa al PATH: un systemctl e un journalctl finti (lo stato del servizio e il registro sono file dell'albero),
# un id che dice root, un chown che non fa niente e un install che ignora -o, -g e -m. Il "gioco" dei pacchetti finti
# e' uno script che scrive nel registro finto la riga della partita fissa (o non la scrive, o scrive «avvio
# fermato:») e segna la partita col suo nome, come una versione nuova che la porta avanti.
# Gira con sh su Linux o con Git Bash su Windows (non con WSL); i collegamenti di /opt/sanzen-server/attuale
# su Windows vogliono i collegamenti simbolici veri (MSYS=winsymlinks:nativestrict, che lo script imposta).
#
# Uso: strumenti/test-aggiornamento-server.sh [cartella]   (di base build/prove-aggiornamento, che si svuota)
# Esce con 0 se tutti i casi passano; scrive un riga per caso e, per quelli falliti, l'uscita dello script.
set -u

RADICE_REPO=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd -P)
C=${1:-$RADICE_REPO/build/prove-aggiornamento}
case $C in /*) ;; *) C=$(pwd -P)/$C ;; esac
SERVER=$RADICE_REPO/server
MSYS=winsymlinks:nativestrict
export MSYS

VERO_INSTALL=$(command -v install)
VERO_ID=$(command -v id)

rm -rf -- "$C"
mkdir -p -- "$C/bin" "$C/pacchetti" "$C/uscite"

# ------------------------------------------------------------------------------------------ i comandi finti

cat > "$C/bin/id" << FINE
#!/bin/sh
if [ "\${1:-}" = -u ]; then printf '%s\n' "\${FINTO_UID:-0}"; exit 0; fi
exec "$VERO_ID" "\$@"
FINE

cat > "$C/bin/chown" << 'FINE'
#!/bin/sh
printf 'chown %s\n' "$*" >> "$FINTO/chiamate"
FINE

cat > "$C/bin/install" << FINE
#!/bin/sh
# install senza -o, -g e -m: qui non c'e' root, e su Windows i permessi 0700 non si mettono.
for a in "\$@"; do
    shift
    if [ -n "\${salta:-}" ]; then salta=; continue; fi
    case \$a in -o | -g | -m) salta=1; continue ;; esac
    set -- "\$@" "\$a"
done
exec "$VERO_INSTALL" "\$@"
FINE

cat > "$C/bin/systemctl" << 'FINE'
#!/bin/sh
printf 'systemctl %s\n' "$*" >> "$FINTO/chiamate"
case $1 in
    stop)
        [ ! -f "$FINTO/stop-fallisce" ] || exit 1
        if [ -f "$FINTO/attivo" ]; then
            rm -f "$FINTO/attivo"
            printf '%s|[Sanzen] spento: partita salvata\n' "$(date '+%Y-%m-%d %H:%M:%S')" >> "$FINTO/registro"
        fi
        ;;
    start)
        touch "$FINTO/attivo"
        "$SANZEN_PROVA_RADICE/opt/sanzen-server/attuale/Sanzen.x86_64" || rm -f "$FINTO/attivo"
        ;;
    is-active) [ -f "$FINTO/attivo" ] ;;
    daemon-reload) ;;
    *) exit 1 ;;
esac
FINE

cat > "$C/bin/journalctl" << 'FINE'
#!/bin/sh
printf 'journalctl %s\n' "$*" >> "$FINTO/chiamate"
da=
while [ "$#" -gt 0 ]; do
    case $1 in --since) da=$2; shift ;; esac
    shift
done
[ -f "$FINTO/registro" ] || exit 0
while IFS= read -r riga; do
    quando=${riga%%|*}
    # Le righe da --since in poi (le date si confrontano come testo, che qui vale come l'ordine del tempo).
    if [ -z "$da" ] || [ "$(printf '%s\n%s\n' "$da" "$quando" | LC_ALL=C sort | head -n 1)" = "$da" ]; then
        printf '%s\n' "${riga#*|}"
    fi
done < "$FINTO/registro"
FINE
chmod 0755 "$C/bin/"*

# ------------------------------------------------------------------------------------------ i pacchetti finti

# pacchetto <versione> <ok|muto|fermato> [servizio diverso: si]
pacchetto() {
    p=$C/pacchetti/$1-$2${3:+-servizio}/Sanzen-server-$1
    rm -rf -- "$p"
    mkdir -p -- "$p/data_Sanzen_linuxbsd_x86_64"
    case $2 in
        ok) riga='partita fissa aperta sul relay' ;;
        muto) riga='partita fissa persa: il relay non risponde' ;;
        fermato) riga='avvio fermato: relayMatch manca' ;;
    esac
    cat > "$p/Sanzen.x86_64" << FINE
#!/bin/sh
# Il gioco finto della versione $1: porta avanti la partita e scrive nel registro.
printf '%s\n' 'aperta da $1' >> "\$SANZEN_PROVA_RADICE/var/lib/sanzen-server/campaigns/7/campaign.json"
printf '%s|[Sanzen] %s\n' "\$(date '+%Y-%m-%d %H:%M:%S')" '$riga' >> "\$FINTO/registro"
FINE
    printf 'pck %s\n' "$1" > "$p/Sanzen.pck"
    printf 'libreria %s\n' "$1" > "$p/data_Sanzen_linuxbsd_x86_64/libfinta.so"
    for f in avvia-server.sh togli-amico.sh server.esempio.json torna-indietro.sh sanzen-server.service; do
        cp -- "$SERVER/$f" "$p/$f" 2> /dev/null || : > "$p/$f"
    done
    [ -z "${3:-}" ] || printf '# servizio della versione %s\n' "$1" >> "$p/sanzen-server.service"
    sed "s/@VERSIONE@/$1/g" "$SERVER/ISTRUZIONI.md" > "$p/ISTRUZIONI.md"
    if [ -f "$SERVER/aggiorna-server.sh" ]; then
        sed "s/@VERSIONE@/$1/g" "$SERVER/aggiorna-server.sh" > "$p/aggiorna-server.sh"
    else
        : > "$p/aggiorna-server.sh"
    fi
    chmod 0755 "$p/Sanzen.x86_64" "$p/"*.sh
    (cd -- "$p" && find . -type f | sed 's|^\./||' | LC_ALL=C sort | while IFS= read -r f; do
        printf '%s  %s\n' "$(sha256sum < "$f" | cut -c1-64)" "$f"
    done > SHA256SUMS)
    printf '%s\n' "$p"
}

PRIMA=0.1.0-aaaaaaaa
NUOVA=0.1.0-bbbbbbbb
P_PRIMA=$(pacchetto "$PRIMA" ok)
P_OK=$(pacchetto "$NUOVA" ok)
P_SERVIZIO=$(pacchetto "$NUOVA" ok si)
P_MUTO=$(pacchetto "$NUOVA" muto si)
P_FERMATO=$(pacchetto "$NUOVA" fermato)

# ------------------------------------------------------------------------------------------ l'albero

# Un albero nuovo: la versione di prima installata e attuale, il servizio, la partita, il server acceso.
albero() {
    CASO=$1
    A=$C/alberi/$CASO
    rm -rf -- "$A"
    FINTO=$A/finto
    SANZEN_PROVA_RADICE=$A/radice
    export FINTO SANZEN_PROVA_RADICE
    mkdir -p -- "$FINTO" "$SANZEN_PROVA_RADICE/opt/sanzen-server" "$SANZEN_PROVA_RADICE/etc/systemd/system" \
        "$SANZEN_PROVA_RADICE/var/lib/sanzen-server/campaigns/7" "$SANZEN_PROVA_RADICE/var/backups"
    cp -R -- "$P_PRIMA" "$SANZEN_PROVA_RADICE/opt/sanzen-server/$PRIMA"
    ln -s "$SANZEN_PROVA_RADICE/opt/sanzen-server/$PRIMA" "$SANZEN_PROVA_RADICE/opt/sanzen-server/attuale"
    cp -- "$P_PRIMA/sanzen-server.service" "$SANZEN_PROVA_RADICE/etc/systemd/system/sanzen-server.service"
    printf 'la partita\n' > "$SANZEN_PROVA_RADICE/var/lib/sanzen-server/campaigns/7/campaign.json"
    touch "$FINTO/attivo"
    printf '2000-01-01 00:00:00|[Sanzen] partita fissa aperta sul relay\n' > "$FINTO/registro"
    : > "$FINTO/chiamate"
    OPT=$SANZEN_PROVA_RADICE/opt/sanzen-server
    DATI=$SANZEN_PROVA_RADICE/var/lib/sanzen-server
    COPIE=$SANZEN_PROVA_RADICE/var/backups/sanzen-server
    UNITA=$SANZEN_PROVA_RADICE/etc/systemd/system/sanzen-server.service
    USCITA=$C/uscite/$CASO.txt
}

# lancia <script> <argomenti...>: l'uscita in $USCITA, il codice in $CODICE.
lancia() {
    PATH="$C/bin:$PATH" sh "$@" > "$USCITA" 2>&1
    CODICE=$?
}

FALLITI=0
PASSATI=0
PROBLEMI=
atteso() { # <condizione descritta> <comando...>
    descrizione=$1
    shift
    if ! "$@"; then PROBLEMI="$PROBLEMI
    - $descrizione"; fi
}
codice() { [ "$CODICE" -eq "$1" ]; }
dice() { grep -qF -- "$1" "$USCITA"; }
attuale_e() { [ -L "$OPT/attuale" ] && [ "$(cd -P -- "$OPT/attuale" && pwd -P)" = "$(cd -P -- "$OPT" && pwd -P)/$1" ]; }
partita_e() { [ "$(cat "$DATI/campaigns/7/campaign.json")" = "$1" ]; }
copie() { ls -1 "$COPIE"/campaigns-*.tar.gz 2> /dev/null | wc -l | tr -d ' '; }
chiamato() { grep -qF -- "$1" "$FINTO/chiamate"; }
non() { ! "$@"; }
acceso() { [ -f "$FINTO/attivo" ]; }
niente_cambiato() {
    attuale_e "$PRIMA" && [ ! -e "$OPT/$NUOVA" ] && [ "$(copie)" -eq 0 ] && partita_e 'la partita' && acceso && non chiamato 'systemctl stop'
}
fine_caso() {
    if [ -z "$PROBLEMI" ]; then
        PASSATI=$((PASSATI + 1))
        printf 'OK      %s\n' "$CASO"
    else
        FALLITI=$((FALLITI + 1))
        printf 'FALLITO %s (codice %s):%s\n' "$CASO" "$CODICE" "$PROBLEMI"
        sed 's/^/      | /' "$USCITA"
    fi
    PROBLEMI=
}

# ------------------------------------------------------------------------------------------ i casi

albero aggiorna-riuscito
lancia "$P_OK/aggiorna-server.sh" --attesa 5
atteso 'esce con 0' codice 0
atteso 'attuale sulla versione nuova' attuale_e "$NUOVA"
atteso 'la versione di prima resta accanto' test -f "$OPT/$PRIMA/Sanzen.x86_64"
atteso 'la versione nuova installata e intera' sh -c "cd '$OPT/$NUOVA' && sha256sum -c --quiet SHA256SUMS"
atteso 'nessuna cartella temporanea in /opt' test ! -e "$OPT/.nuova-$NUOVA"
atteso 'una copia della partita' test "$(copie)" -eq 1
atteso 'la copia ha la partita di prima' sh -c "tar -xzOf '$COPIE'/campaigns-*.tar.gz campaigns/7/campaign.json | grep -qx 'la partita'"
atteso 'la partita aperta dalla versione nuova' partita_e "$(printf 'la partita\naperta da %s' "$NUOVA")"
atteso 'il servizio uguale: niente daemon-reload' non chiamato 'systemctl daemon-reload'
atteso 'fermato prima della copia' sh -c "grep -n . '$FINTO/chiamate' | grep -m1 'systemctl' | grep -q 'systemctl stop'"
atteso 'il server acceso' acceso
atteso 'il ricordo per torna-indietro' grep -qx "prima=$PRIMA" "$COPIE/ultimo-aggiornamento"
atteso 'dice che e fatto' dice "Fatto: il server va con $NUOVA"
fine_caso

albero aggiorna-servizio-cambiato
lancia "$P_SERVIZIO/aggiorna-server.sh" --attesa 5
atteso 'esce con 0' codice 0
atteso 'il servizio nuovo installato' cmp -s "$P_SERVIZIO/sanzen-server.service" "$UNITA"
atteso 'daemon-reload' chiamato 'systemctl daemon-reload'
atteso 'lo dice' dice 'Il servizio è cambiato'
fine_caso

albero aggiorna-tetto-copie
mkdir -p "$COPIE"
for d in 20261101-1000 20261102-1000 20261103-100000 20261104-1000; do
    printf 'vecchia\n' > "$COPIE/campaigns-$d.tar.gz"
    touch -d "$(printf '%s' "$d" | sed 's/^\(....\)\(..\)\(..\)-\(..\)\(..\).*/\1-\2-\3 \4:\5/')" "$COPIE/campaigns-$d.tar.gz"
done
lancia "$P_OK/aggiorna-server.sh" --attesa 5
atteso 'esce con 0' codice 0
atteso 'restano 3 copie' test "$(copie)" -eq 3
atteso 'tolte le due piu vecchie' sh -c "test ! -e '$COPIE/campaigns-20261101-1000.tar.gz' && test ! -e '$COPIE/campaigns-20261102-1000.tar.gz'"
atteso 'resta la copia nuova' sh -c "tar -tzf \"\$(ls -1t '$COPIE'/campaigns-*.tar.gz | head -n 1)\" > /dev/null"
fine_caso

albero aggiorna-avvio-muto-torna-indietro
lancia "$P_MUTO/aggiorna-server.sh" --attesa 3
atteso 'esce con 1' codice 1
atteso 'dice fallito' dice 'AGGIORNAMENTO FALLITO'
atteso 'dice tornato' dice "TORNATO INDIETRO: il server va di nuovo con $PRIMA"
atteso 'attuale sulla versione di prima' attuale_e "$PRIMA"
atteso 'la versione nuova tolta' test ! -e "$OPT/$NUOVA"
atteso 'il servizio di prima rimesso' cmp -s "$P_PRIMA/sanzen-server.service" "$UNITA"
atteso 'la partita della copia, riaperta dalla versione di prima' partita_e "$(printf 'la partita\naperta da %s' "$PRIMA")"
atteso 'la partita della versione nuova messa da parte' sh -c "grep -qx 'aperta da $NUOVA' '$DATI'/campaigns-scartata-*/7/campaign.json"
atteso 'la copia resta' test "$(copie)" -eq 1
atteso 'nessun ricordo di aggiornamento' test ! -e "$COPIE/ultimo-aggiornamento"
atteso 'il server acceso' acceso
fine_caso

albero aggiorna-avvio-fermato-subito
inizio=$(date +%s)
lancia "$P_FERMATO/aggiorna-server.sh" --attesa 60
durata=$(($(date +%s) - inizio))
atteso 'esce con 1' codice 1
atteso 'dice avvio fermato' dice 'avvio fermato:'
atteso 'non aspetta i 60 secondi' test "$durata" -lt 30
atteso 'attuale sulla versione di prima' attuale_e "$PRIMA"
atteso 'il servizio non cambiato: niente daemon-reload' non chiamato 'systemctl daemon-reload'
fine_caso

albero aggiorna-impronte-sbagliate
P_ROTTO=$C/pacchetti/rotto/Sanzen-server-$NUOVA
rm -rf -- "$P_ROTTO" && mkdir -p -- "$C/pacchetti/rotto" && cp -R -- "$P_OK" "$P_ROTTO"
printf 'cambiato\n' >> "$P_ROTTO/Sanzen.pck"
lancia "$P_ROTTO/aggiorna-server.sh" --attesa 5
atteso 'esce con 65' codice 65
atteso 'niente cambiato' niente_cambiato
fine_caso

albero aggiorna-file-in-piu
P_PIU=$C/pacchetti/piu/Sanzen-server-$NUOVA
rm -rf -- "$P_PIU" && mkdir -p -- "$C/pacchetti/piu" && cp -R -- "$P_OK" "$P_PIU"
printf 'x\n' > "$P_PIU/chiave-server"
lancia "$P_PIU/aggiorna-server.sh" --attesa 5
atteso 'esce con 65' codice 65
atteso 'niente cambiato' niente_cambiato
fine_caso

albero aggiorna-impronte-fuori-dal-pacchetto
P_FUORI=$C/pacchetti/fuori/Sanzen-server-$NUOVA
rm -rf -- "$P_FUORI" && mkdir -p -- "$C/pacchetti/fuori" && cp -R -- "$P_OK" "$P_FUORI"
printf '%s  ../altro\n' "$(printf x | sha256sum | cut -c1-64)" >> "$P_FUORI/SHA256SUMS"
lancia "$P_FUORI/aggiorna-server.sh" --attesa 5
atteso 'esce con 65' codice 65
atteso 'niente cambiato' niente_cambiato
fine_caso

albero aggiorna-argomenti
for argomenti in '--attesa abc' '--attesa 0' '--attesa 1000' '--attesa' 'pippo' '--forza'; do
    # shellcheck disable=SC2086
    lancia "$P_OK/aggiorna-server.sh" $argomenti
    atteso "«$argomenti» esce con 64" codice 64
done
atteso 'niente cambiato' niente_cambiato
FINTO_UID=1000
export FINTO_UID
lancia "$P_OK/aggiorna-server.sh"
unset FINTO_UID
atteso 'senza root esce con 77' codice 77
atteso 'niente cambiato' niente_cambiato
fine_caso

albero aggiorna-gia-in-uso
lancia "$P_PRIMA/aggiorna-server.sh"
atteso 'la stessa versione esce con 65' codice 65
lancia "$OPT/attuale/aggiorna-server.sh"
atteso 'da /opt esce con 64' codice 64
atteso 'niente cambiato' niente_cambiato
fine_caso

albero aggiorna-stop-fallisce
touch "$FINTO/stop-fallisce"
lancia "$P_OK/aggiorna-server.sh" --attesa 5
atteso 'esce con 1' codice 1
atteso 'dice che non ha cambiato niente' dice 'Non ho cambiato niente'
atteso 'nessuna copia e nessuna versione nuova' sh -c "test ! -e '$OPT/$NUOVA' && test \"\$(ls -1 '$COPIE' 2> /dev/null | wc -l)\" -eq 0"
atteso 'attuale sulla versione di prima' attuale_e "$PRIMA"
fine_caso

albero torna-indietro-dopo-aggiornamento
lancia "$P_SERVIZIO/aggiorna-server.sh" --attesa 5
atteso 'l aggiornamento esce con 0' codice 0
lancia "$OPT/attuale/torna-indietro.sh" --attesa 5
atteso 'esce con 0' codice 0
atteso 'attuale sulla versione di prima' attuale_e "$PRIMA"
atteso 'la versione nuova resta accanto' test -f "$OPT/$NUOVA/Sanzen.x86_64"
atteso 'il servizio di prima rimesso' cmp -s "$P_PRIMA/sanzen-server.service" "$UNITA"
atteso 'la partita della copia, riaperta dalla versione di prima' partita_e "$(printf 'la partita\naperta da %s' "$PRIMA")"
atteso 'la partita della versione nuova messa da parte' sh -c "grep -qx 'aperta da $NUOVA' '$DATI'/campaigns-scartata-*/7/campaign.json"
atteso 'il ricordo tolto' test ! -e "$COPIE/ultimo-aggiornamento"
atteso 'il server acceso' acceso
lancia "$OPT/attuale/torna-indietro.sh" --attesa 5
atteso 'una seconda volta senza ricordo esce con 66' codice 66
fine_caso

albero torna-indietro-argomenti
lancia "$P_OK/aggiorna-server.sh" --attesa 5
COPIA=$(basename "$(ls -1 "$COPIE"/campaigns-*.tar.gz | head -n 1)")
for argomenti in "$PRIMA" "../$PRIMA $COPIA" "$PRIMA ../$COPIA" "$PRIMA $COPIA altro" "$PRIMA /tmp/$COPIA" "--attesa x"; do
    # shellcheck disable=SC2086
    lancia "$OPT/attuale/torna-indietro.sh" $argomenti
    atteso "«$argomenti» esce con 64" codice 64
done
lancia "$OPT/attuale/torna-indietro.sh" 0.1.0-cccccccc "$COPIA"
atteso 'una versione che non c e esce con 66' codice 66
mkdir -p "$C/estranea/altro" && printf 'x\n' > "$C/estranea/altro/f"
tar -czf "$COPIE/campaigns-20261201-1200.tar.gz" -C "$C/estranea" altro
lancia "$OPT/attuale/torna-indietro.sh" "$PRIMA" campaigns-20261201-1200.tar.gz
atteso 'una copia con altro che campaigns/ esce con 66' codice 66
atteso 'attuale ancora sulla versione nuova' attuale_e "$NUOVA"
atteso 'il server acceso' acceso
lancia "$OPT/attuale/torna-indietro.sh" "$PRIMA" "$COPIA" --attesa 5
atteso 'con versione e copia esce con 0' codice 0
atteso 'attuale sulla versione di prima' attuale_e "$PRIMA"
fine_caso

printf '\n%s casi passati, %s falliti (uscite in %s)\n' "$PASSATI" "$FALLITI" "$C/uscite"
[ "$FALLITI" -eq 0 ]
