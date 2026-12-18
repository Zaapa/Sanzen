#!/bin/sh
# Sanzen, il server dedicato: aggiorna il server alla versione di questo pacchetto (ISTRUZIONI.md, «Aggiornare»,
# SNZ-335), e torna indietro (torna-indietro.sh, che lancia questo script con --indietro).
#
# Uso, dalla cartella del pacchetto nuovo, estratto (ISTRUZIONI.md, passo 1):
#   sudo ./aggiorna-server.sh [--attesa <secondi>]
#
# Fa da solo i passi di «Aggiornare»: controlla le impronte del pacchetto (SHA256SUMS, lista chiusa), ferma il
# server, fa la copia datata della partita in /var/backups/sanzen-server, installa la versione nuova accanto alla
# vecchia in /opt/sanzen-server (di root), sposta `attuale`, rimette il servizio se è cambiato, avvia e aspetta nel
# registro «partita fissa aperta sul relay» per al più <secondi> (di base 120). Poi tiene le 3 copie più recenti.
# Se un passo fallisce, o l'avvio non mostra la riga entro il tempo, torna da solo alla versione di prima con la
# sua copia della partita, e lo dice.
#
# Non scarica niente, non parla col relay, non legge né scrive la chiave, il segreto o il codice d'invito, e non
# stampa il registro: per leggerlo, sudo journalctl -u sanzen-server -n 40 --no-pager.
set -u

VERSIONE='@VERSIONE@'
SERVIZIO=sanzen-server
RIGA_APERTA='partita fissa aperta sul relay'
COPIE_DA_TENERE=3
# Solo per le prove (strumenti/test-aggiornamento-server.sh): una cartella finta davanti a /opt, /var e /etc.
# sudo non la passa: sul server resta vuota.
R=${SANZEN_PROVA_RADICE:-}
OPT=$R/opt/sanzen-server
DATI=$R/var/lib/sanzen-server
COPIE=$R/var/backups/sanzen-server
UNITA=$R/etc/systemd/system/sanzen-server.service
ULTIMO=$COPIE/ultimo-aggiornamento

NOME=aggiorna-server.sh
MODO=aggiorna
ATTESA=120
VER_ARG=
COPIA_ARG=

dici() { printf '%s\n' "$*"; }
errore() { printf '%s: %s\n' "$NOME" "$*" >&2; }
uso() {
    if [ "$MODO" = indietro ]; then
        printf 'Uso: sudo /opt/sanzen-server/attuale/torna-indietro.sh [<versione di prima> <copia>] [--attesa <secondi>]\n' >&2
    else
        printf 'Uso, dalla cartella del pacchetto nuovo: sudo ./aggiorna-server.sh [--attesa <secondi>]\n' >&2
    fi
    exit 64
}

# Una versione del pacchetto: 0.1.0-1a2b3c4d, con -modificato se l'albero di chi l'ha costruito aveva modifiche.
versione_valida() {
    case $1 in '' | *[!0-9a-z.-]*) return 1 ;; esac
    printf '%s\n' "$1" | grep -Eqx '[0-9]+\.[0-9]+\.[0-9]+-[0-9a-f]{8}(-modificato)?'
}

# Il nome di una copia in /var/backups/sanzen-server, senza cartelle: campaigns-<data>-<ora>.tar.gz.
copia_valida() {
    case $1 in '' | *[!0-9a-z.-]*) return 1 ;; esac
    printf '%s\n' "$1" | grep -Eqx 'campaigns-[0-9]{8}-[0-9]{4}([0-9]{2})?\.tar\.gz'
}

# --------------------------------------------------------------------------------------------- gli argomenti

if [ "${1:-}" = --indietro ]; then
    MODO=indietro
    NOME=torna-indietro.sh
    shift
fi
while [ "$#" -gt 0 ]; do
    case $1 in
        --attesa)
            [ "$#" -ge 2 ] || uso
            ATTESA=$2
            shift
            ;;
        -*) uso ;;
        *)
            [ "$MODO" = indietro ] || uso
            if [ -z "$VER_ARG" ]; then VER_ARG=$1
            elif [ -z "$COPIA_ARG" ]; then COPIA_ARG=$1
            else uso
            fi
            ;;
    esac
    shift
done
case $ATTESA in '' | *[!0-9]*) uso ;; esac
if [ "${#ATTESA}" -gt 3 ] || [ "$ATTESA" -lt 1 ] || [ "$ATTESA" -gt 900 ]; then
    errore "--attesa vuole un numero di secondi da 1 a 900"
    exit 64
fi
if [ -n "$VER_ARG" ] && [ -z "$COPIA_ARG" ]; then uso; fi
if [ -n "$VER_ARG" ] && ! versione_valida "$VER_ARG"; then
    errore "«$VER_ARG» non è il nome di una versione (come 0.1.0-1a2b3c4d): guardalo con ls /opt/sanzen-server"
    exit 64
fi
if [ -n "$COPIA_ARG" ] && ! copia_valida "$COPIA_ARG"; then
    errore "«$COPIA_ARG» non è il nome di una copia (come campaigns-20261218-2130.tar.gz, senza cartella): sudo ls /var/backups/sanzen-server"
    exit 64
fi

if [ "$(id -u)" -ne 0 ]; then
    errore "va lanciato con sudo (il programma in /opt e la partita non sono tuoi)"
    exit 77
fi
if [ -n "$R" ]; then
    case $R in /*) ;; *) errore "SANZEN_PROVA_RADICE deve essere un percorso assoluto"; exit 64 ;; esac
fi

QUI=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd -P) || exit 1

# --------------------------------------------------------------------------------------------- i passi comuni

# Il registro dell'avvio partito dopo $1 (data e ora): 0 appena c'è la riga della partita fissa aperta, 1 se c'è
# «avvio fermato:» o se passano $ATTESA secondi.
aspetta_relay() {
    fine=$(($(date +%s) + ATTESA))
    while :; do
        righe=$(journalctl -u "$SERVIZIO" --since "$1" -o cat --no-pager 2> /dev/null) || righe=
        case $righe in *"$RIGA_APERTA"*) return 0 ;; esac
        case $righe in *"avvio fermato:"*)
            MOTIVO_REGISTRO="il registro dice «avvio fermato:»"
            return 1
            ;;
        esac
        if [ "$(date +%s)" -ge "$fine" ]; then
            MOTIVO_REGISTRO="dopo $ATTESA secondi il registro non dice «$RIGA_APERTA»"
            return 1
        fi
        sleep 2
    done
}

# Avvia il servizio e aspetta la riga; $1 è la versione, per i messaggi.
avvia_e_controlla() {
    MOTIVO_REGISTRO=
    # Un secondo di distacco: le righe di prima (anche quelle dell'avvio appena fallito) restano fuori da --since.
    sleep 1
    inizio=$(date '+%Y-%m-%d %H:%M:%S')
    dici "Avvio il server ($1) e aspetto «$RIGA_APERTA» (al più $ATTESA secondi)..."
    if ! systemctl start "$SERVIZIO"; then
        MOTIVO_REGISTRO="systemctl start non è riuscito"
        return 1
    fi
    aspetta_relay "$inizio"
}

# `attuale` sulla versione $1, sostituendo il collegamento in un colpo solo.
sposta_attuale() {
    ln -sfn "$OPT/$1" "$OPT/.attuale-nuovo" && mv -fT "$OPT/.attuale-nuovo" "$OPT/attuale"
}

# Il servizio dalla versione $1, se è diverso da quello installato. Le aggiunte di systemctl edit (IPAddressAllow,
# le cartelle di BroTeam) stanno in un file loro, che qui non si tocca.
rimetti_servizio() {
    if cmp -s "$OPT/$1/sanzen-server.service" "$UNITA"; then
        SERVIZIO_CAMBIATO=0
        return 0
    fi
    SERVIZIO_CAMBIATO=1
    install -o root -g root -m 0644 "$OPT/$1/sanzen-server.service" "$UNITA" && systemctl daemon-reload
}

# La copia $1 (in $COPIE) al posto della partita: quella di adesso resta accanto, in campaigns-scartata-<data>.
rimetti_partita() {
    if [ -d "$DATI/campaigns" ]; then
        SCARTATA=$DATI/campaigns-scartata-$(date +%Y%m%d-%H%M%S)
        mv -- "$DATI/campaigns" "$SCARTATA" || return 1
        dici "La partita di adesso è rimasta in $SCARTATA"
    fi
    # tar da root rimette proprietario e permessi della copia (sanzen-server, 0700 e 0600).
    tar -xzf "$COPIE/$1" -C "$DATI"
}

# Il contenuto di una copia: solo campaigns/ e ciò che c'è sotto, niente percorsi che escono.
copia_sana() {
    elenco=$(tar -tzf "$COPIE/$1" 2> /dev/null) || return 1
    [ -n "$elenco" ] || return 1
    printf '%s\n' "$elenco" | grep -Evq '^campaigns(/|$)' && return 1
    printf '%s\n' "$elenco" | grep -Eq '(^|/)\.\.(/|$)' && return 1
    return 0
}

# Le copie oltre le $COPIE_DA_TENERE più recenti (contengono i nomi e gli identificativi di tutti).
tieni_poche_copie() {
    vecchie=$(ls -1t -- "$COPIE"/campaigns-*.tar.gz 2> /dev/null | tail -n +$((COPIE_DA_TENERE + 1)))
    [ -n "$vecchie" ] || return 0
    printf '%s\n' "$vecchie" | while IFS= read -r vecchia; do
        rm -f -- "$vecchia" && dici "Tolta la copia vecchia $vecchia"
    done
}

# La versione di `attuale`: un collegamento a una cartella che sta proprio in /opt/sanzen-server.
versione_attuale() {
    [ -L "$OPT/attuale" ] || return 1
    destinazione=$(cd -P -- "$OPT/attuale" 2> /dev/null && pwd -P) || return 1
    [ "$destinazione" = "$(cd -P -- "$OPT" && pwd -P)/$(basename -- "$destinazione")" ] || return 1
    basename -- "$destinazione"
}

versione_installata() {
    versione_valida "$1" && [ -d "$OPT/$1" ] && [ -f "$OPT/$1/Sanzen.x86_64" ] && [ -f "$OPT/$1/sanzen-server.service" ]
}

# --------------------------------------------------------------------------------------------- tornare indietro

if [ "$MODO" = indietro ]; then
    ADESSO=$(versione_attuale) || {
        errore "$OPT/attuale non è un collegamento a una versione in $OPT"
        exit 66
    }
    if [ -z "$VER_ARG" ]; then
        if [ ! -f "$ULTIMO" ]; then
            errore "non trovo l'ultimo aggiornamento ($ULTIMO): di' tu versione e copia (ls /opt/sanzen-server, sudo ls /var/backups/sanzen-server)"
            exit 66
        fi
        VER_ARG=$(sed -n 's/^prima=//p' "$ULTIMO" | head -n 1)
        COPIA_ARG=$(sed -n 's/^copia=//p' "$ULTIMO" | head -n 1)
        DOPO=$(sed -n 's/^dopo=//p' "$ULTIMO" | head -n 1)
        if ! versione_valida "$VER_ARG" || ! copia_valida "$COPIA_ARG" || ! versione_valida "$DOPO"; then
            errore "$ULTIMO non si legge: di' tu versione e copia"
            exit 65
        fi
        if [ "$DOPO" != "$ADESSO" ]; then
            errore "l'ultimo aggiornamento ha portato a $DOPO, ma adesso è in uso $ADESSO: di' tu versione e copia"
            exit 65
        fi
    fi
    if ! versione_installata "$VER_ARG"; then
        errore "la versione $VER_ARG non c'è in $OPT (ls /opt/sanzen-server)"
        exit 66
    fi
    if [ ! -f "$COPIE/$COPIA_ARG" ] || ! copia_sana "$COPIA_ARG"; then
        errore "la copia $COPIE/$COPIA_ARG non c'è, o non contiene solo campaigns/"
        exit 66
    fi
    if [ ! -f "$UNITA" ] || [ ! -d "$DATI" ]; then
        errore "non trovo il servizio ($UNITA) o la cartella dei dati ($DATI)"
        exit 66
    fi

    dici "Torno da $ADESSO a $VER_ARG, con la partita della copia $COPIA_ARG."
    trap '' INT TERM HUP
    umask 022
    dici "Fermo il server..."
    systemctl stop "$SERVIZIO" || { errore "systemctl stop non è riuscito: non ho cambiato niente"; exit 1; }
    if ! sposta_attuale "$VER_ARG"; then
        errore "non riesco a spostare attuale su $VER_ARG: il server è fermo. Segui «Tornare indietro» a mano (ISTRUZIONI.md)"
        exit 1
    fi
    if ! rimetti_servizio "$VER_ARG"; then
        errore "non riesco a rimettere il servizio di $VER_ARG: il server è fermo. Segui «Tornare indietro» a mano (ISTRUZIONI.md)"
        exit 1
    fi
    [ "$SERVIZIO_CAMBIATO" -eq 0 ] || dici "Rimesso il servizio di $VER_ARG."
    umask 077
    if ! rimetti_partita "$COPIA_ARG"; then
        errore "non riesco a rimettere la copia $COPIA_ARG: il server è fermo. Segui «Tornare indietro» a mano (ISTRUZIONI.md)"
        exit 1
    fi
    if ! avvia_e_controlla "$VER_ARG"; then
        errore "TORNATO a $VER_ARG, ma il server non va: $MOTIVO_REGISTRO. Leggi il registro (sudo journalctl -u sanzen-server -n 40 --no-pager) e avvisa chi coordina il gioco"
        exit 1
    fi
    rm -f -- "$ULTIMO"
    dici "Fatto: il server è tornato a $VER_ARG con la partita della copia $COPIA_ARG, ed è aperto sul relay."
    dici "Gli amici rimettono il gioco di prima. Se il relay era stato aggiornato insieme, torna indietro anche lui."
    exit 0
fi

# --------------------------------------------------------------------------------------------- aggiornare

case $QUI/ in "$OPT"/*)
    errore "si lancia dalla cartella del pacchetto nuovo, non da $OPT"
    exit 64
    ;;
esac
if ! versione_valida "$VERSIONE"; then
    errore "questo script non viene da un pacchetto del server (versione «$VERSIONE»)"
    exit 65
fi

# Il pacchetto: impronte giuste, niente file fuori da SHA256SUMS, niente collegamenti, i file che servono.
IMPRONTE=$QUI/SHA256SUMS
if [ ! -f "$IMPRONTE" ]; then
    errore "manca SHA256SUMS accanto allo script: non è la cartella di un pacchetto"
    exit 65
fi
if grep -Evq '^[0-9a-f]{64}  [A-Za-z0-9_.+/-]+$' "$IMPRONTE" || grep -Eq '  /|(  |/)\.\.(/|$)' "$IMPRONTE"; then
    errore "SHA256SUMS ha righe che non sono impronte di file del pacchetto: non installo niente"
    exit 65
fi
dici "Controllo le impronte del pacchetto $VERSIONE..."
if ! (cd -- "$QUI" && sha256sum -c --quiet --strict SHA256SUMS); then
    errore "le impronte non tornano: il pacchetto non è arrivato intero o è stato cambiato. Ricopialo: non ho cambiato niente"
    exit 65
fi
if [ -n "$(find "$QUI" ! -type f ! -type d)" ]; then
    errore "nel pacchetto ci sono collegamenti o file speciali: non installo niente"
    exit 65
fi
FILE_TROVATI=$(find "$QUI" -type f ! -path "$QUI/SHA256SUMS" | wc -l)
FILE_SCRITTI=$(wc -l < "$IMPRONTE")
if [ "$FILE_TROVATI" -ne "$FILE_SCRITTI" ]; then
    errore "nella cartella del pacchetto ci sono $FILE_TROVATI file e SHA256SUMS ne elenca $FILE_SCRITTI: togli quelli in più, o estrai di nuovo il pacchetto in una cartella vuota"
    exit 65
fi
for file in Sanzen.x86_64 Sanzen.pck avvia-server.sh togli-amico.sh sanzen-server.service aggiorna-server.sh torna-indietro.sh; do
    if [ ! -f "$QUI/$file" ]; then
        errore "nel pacchetto manca $file"
        exit 65
    fi
done

# Il server di adesso: attuale, la partita, il servizio.
PRIMA=$(versione_attuale) || {
    errore "$OPT/attuale non è un collegamento a una versione in $OPT: la prima installazione si fa coi passi 1-15 di ISTRUZIONI.md"
    exit 66
}
if ! versione_installata "$PRIMA"; then
    errore "la versione in uso ($PRIMA) non è intera in $OPT: aggiorna a mano («Aggiornare», ISTRUZIONI.md)"
    exit 66
fi
if [ "$PRIMA" = "$VERSIONE" ]; then
    errore "la versione $VERSIONE è già quella in uso: non c'è niente da aggiornare"
    exit 65
fi
if [ -e "$OPT/$VERSIONE" ]; then
    errore "$OPT/$VERSIONE c'è già: per tornare a quella versione usa torna-indietro.sh («Tornare indietro», ISTRUZIONI.md)"
    exit 65
fi
if [ ! -d "$DATI/campaigns" ] || [ ! -f "$UNITA" ]; then
    errore "non trovo la partita ($DATI/campaigns) o il servizio ($UNITA): non ho cambiato niente"
    exit 66
fi

dici "Aggiorno il server da $PRIMA a $VERSIONE."

FERMATO=0
COPIA=
NUOVA_INSTALLATA=0
ATTUALE_SPOSTATO=0
SERVIZIO_CAMBIATO=0
AVVIATO=0
TEMPORANEA=$OPT/.nuova-$VERSIONE

# Torna alla versione di prima con la sua copia: $1 è il passo che è fallito.
torna_alla_prima() {
    trap '' INT TERM HUP
    dici ""
    dici "AGGIORNAMENTO FALLITO: $1."
    [ "$FERMATO" -eq 0 ] || dici "Torno da solo alla versione di prima, $PRIMA."
    rotto=0
    umask 022
    if [ "$AVVIATO" -eq 1 ] || [ "$FERMATO" -eq 1 ]; then
        systemctl stop "$SERVIZIO" || rotto=1
    fi
    if [ "$ATTUALE_SPOSTATO" -eq 1 ]; then
        sposta_attuale "$PRIMA" || rotto=1
    fi
    if [ "$SERVIZIO_CAMBIATO" -eq 1 ]; then
        rimetti_servizio "$PRIMA" || rotto=1
    fi
    if [ "$AVVIATO" -eq 1 ] && [ "$rotto" -eq 0 ]; then
        # La versione nuova ha aperto la partita: si rimette la copia fatta prima dell'avvio.
        umask 077
        rimetti_partita "$(basename -- "$COPIA")" || rotto=1
        umask 022
    fi
    if [ "$rotto" -ne 0 ]; then
        errore "NON sono riuscito a tornare indietro da solo: il server è fermo, attuale è $(versione_attuale || printf '?'). Segui «Tornare indietro» a mano (ISTRUZIONI.md) con la versione $PRIMA e la copia ${COPIA:-che hai}, e avvisa chi coordina il gioco"
        exit 3
    fi
    rm -rf -- "$TEMPORANEA"
    if [ "$NUOVA_INSTALLATA" -eq 1 ] && [ "$(versione_attuale)" = "$PRIMA" ]; then
        rm -rf -- "${OPT:?}/$VERSIONE"
    fi
    if [ "$FERMATO" -eq 1 ]; then
        if avvia_e_controlla "$PRIMA"; then
            [ -z "$COPIA" ] || tieni_poche_copie
            dici "TORNATO INDIETRO: il server va di nuovo con $PRIMA, ed è aperto sul relay. La versione $VERSIONE non è installata."
            [ "$AVVIATO" -eq 0 ] || dici "La partita è quella della copia $COPIA, fatta prima dell'aggiornamento."
            dici "Leggi il registro (sudo journalctl -u sanzen-server -n 80 --no-pager) e avvisa chi coordina il gioco."
            exit 1
        fi
        errore "TORNATO a $PRIMA, ma il server non va neanche così: $MOTIVO_REGISTRO. Leggi il registro (sudo journalctl -u sanzen-server -n 80 --no-pager) e avvisa chi coordina il gioco"
        exit 2
    fi
    dici "Non ho cambiato niente."
    exit 1
}

trap 'torna_alla_prima "interrotto"' INT TERM HUP

# 1. Fermare.
dici "Fermo il server..."
systemctl stop "$SERVIZIO" || torna_alla_prima "systemctl stop non è riuscito"
FERMATO=1

# 2. La copia datata di tutta la partita, prima di toccare qualsiasi cosa.
umask 077
install -d -o root -g root -m 0700 "$COPIE" || torna_alla_prima "non riesco a creare $COPIE"
NUOVA_COPIA=$COPIE/campaigns-$(date +%Y%m%d-%H%M%S).tar.gz
[ ! -e "$NUOVA_COPIA" ] || torna_alla_prima "la copia $NUOVA_COPIA c'è già"
if ! tar -czf "$NUOVA_COPIA.parziale" -C "$DATI" campaigns || ! mv -- "$NUOVA_COPIA.parziale" "$NUOVA_COPIA"; then
    rm -f -- "$NUOVA_COPIA.parziale"
    torna_alla_prima "la copia della partita non è riuscita (lo spazio su disco? df -h /var)"
fi
COPIA=$NUOVA_COPIA
dici "Copia della partita: $COPIA"

# 3. La versione nuova accanto alla vecchia: di root, gli altri leggono ed eseguono ma non scrivono.
umask 022
rm -rf -- "$TEMPORANEA"
cp -R -- "$QUI" "$TEMPORANEA" || torna_alla_prima "la copia del programma in $OPT non è riuscita"
chown -R root:root "$TEMPORANEA" && chmod -R u=rwX,go=rX "$TEMPORANEA" &&
    chmod 0755 "$TEMPORANEA/Sanzen.x86_64" "$TEMPORANEA/avvia-server.sh" "$TEMPORANEA/togli-amico.sh" \
        "$TEMPORANEA/aggiorna-server.sh" "$TEMPORANEA/torna-indietro.sh" ||
    torna_alla_prima "i permessi del programma in $TEMPORANEA non si mettono"
(cd -- "$TEMPORANEA" && sha256sum -c --quiet --strict SHA256SUMS) || torna_alla_prima "la copia del programma in $OPT non ha le impronte giuste"
mv -- "$TEMPORANEA" "$OPT/$VERSIONE" || torna_alla_prima "non riesco a mettere la versione nuova in $OPT/$VERSIONE"
NUOVA_INSTALLATA=1
dici "Installata in $OPT/$VERSIONE (la versione $PRIMA resta accanto)."

# 4. attuale sulla versione nuova.
ATTUALE_SPOSTATO=1
sposta_attuale "$VERSIONE" || torna_alla_prima "non riesco a spostare attuale"
dici "attuale -> $OPT/$VERSIONE"

# 5. Il servizio, se è cambiato.
rimetti_servizio "$VERSIONE" || torna_alla_prima "non riesco a mettere il servizio nuovo"
if [ "$SERVIZIO_CAMBIATO" -eq 1 ]; then
    dici "Il servizio è cambiato: messo quello nuovo (le tue aggiunte di systemctl edit restano)."
else
    dici "Il servizio non è cambiato."
fi

# 6. L'avvio e il registro.
AVVIATO=1
avvia_e_controlla "$VERSIONE" || torna_alla_prima "$MOTIVO_REGISTRO"
trap - INT TERM HUP

# 7. Il ricordo dell'aggiornamento per torna-indietro.sh, e il tetto delle copie.
umask 077
if ! printf 'prima=%s\ndopo=%s\ncopia=%s\n' "$PRIMA" "$VERSIONE" "$(basename -- "$COPIA")" > "$ULTIMO"; then
    errore "non riesco a scrivere $ULTIMO: per tornare indietro di' tu versione ($PRIMA) e copia ($(basename -- "$COPIA"))"
fi
tieni_poche_copie

dici ""
dici "Fatto: il server va con $VERSIONE ed è aperto sul relay. Il codice d'invito non cambia."
dici "Adesso gli amici aggiornano il gioco sul loro PC."
dici "Se la versione nuova non va: sudo /opt/sanzen-server/attuale/torna-indietro.sh"
exit 0
