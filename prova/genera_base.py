"""Generatore del modello base e dei moduli, stile 0.6 (docs/STILE-VOXEL.md §2, §9, §10).

    python prova/genera_base.py

Scrive in gioco/asset/voxel/ i file base_*.voxt (lo scheletro comune, a 1 voxel = 1/16 m) e mod_*.voxt
(i moduli: forme di testa, occhi, nasi, bocche, orecchie, fasce e cinghie per busto, braccia e gambe),
con le misure ricavate dal riferimento docs/fonti/stile/base-modulare-riferimento-chatgpt.webp.
Strumento di prova, solo libreria standard: i .voxt sono il prodotto, questo script è il modo di rifarli
uguali. Le coordinate qui sono rispetto al pivot della parte (x a sinistra del modello, y in alto,
z in avanti); il file le sposta in modo che stiano tutte da 0 in su.
"""

from __future__ import annotations

from pathlib import Path

RADICE = Path(__file__).resolve().parent.parent
USCITA = RADICE / "gioco" / "asset" / "voxel"

# Tavolozza comune 0.6 (STILE-VOXEL §4.1), presa dal riferimento: un simbolo, un colore, in ogni file.
TAVOLOZZA = {
    "i": ("#a5857f", "argilla (pelle del base)"),
    "j": ("#997c76", "argilla, macchia scura"),
    "I": ("#b18e88", "argilla, macchia chiara"),
    "g": ("#7a5d5c", "argilla in cavità"),
    "k": ("#3d303c", "quasi nero (orbite, pupille, narici)"),
    "K": ("#573a3d", "interno della bocca"),
    "w": ("#e7cfbe", "zanne e denti, punta"),
    "W": ("#cbb3a2", "zanne e denti, base"),
    "T": ("#90454c", "lingua"),
    "R": ("#7a343f", "lingua in ombra"),
    "e": ("#cdb9b3", "occhio chiaro"),
    "D": ("#c1ada8", "occhio chiaro in ombra"),
    "E": ("#f1c669", "occhio giallo (emissivo)"),
    "F": ("#e6b25a", "occhio giallo scuro (emissivo)"),
    "G": ("#9ac563", "occhio verde (emissivo)"),
    "H": ("#8eb95c", "occhio verde scuro (emissivo)"),
    "O": ("#e39a45", "pupilla arancio (emissivo)"),
    "c": ("#462e31", "cinghia di cuoio scuro"),
    "d": ("#5b3e40", "cinghia di cuoio, tono chiaro"),
    "b": ("#654f59", "fascia di stoffa"),
    "B": ("#54434d", "fascia di stoffa in ombra"),
    "t": ("#40313d", "benda scura"),
    "u": ("#4a3238", "benda bruna"),
}

INTESTAZIONE = """sanzen-voxt 1
// Formato v1 nell'ipotesi minima (la sintassi la fissa T-060; docs/ARCHITETTURA.md 7.4):
// x verso destra guardando il modello di fronte, y in alto, z verso il davanti (il modello guarda +z);
// in ogni strato le righe vanno da z = 0 (dietro) a z = max (davanti); '.' è il vuoto.
// Stile 0.6 (docs/STILE-VOXEL.md): 1 voxel = 1/16 m, tavolozza comune; '(emissivo)' nel nome = emissivo.
// Generato da prova/genera_base.py: si cambia lì e si rigenera."""


def tono(x, y, z, seme=0):
    """La grana dell'argilla: macchie di 2 × 2 × 2 voxel, una su quattro più scura e una su quattro più
    chiara (±7 %), scelte con un hash della posizione; dentro la macchia il tono è uno solo."""
    x, y, z = x // 2, y // 2, z // 2
    h = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791) ^ (seme * 2654435761)
    r = (((h ^ (h >> 13)) * 1274126177 & 0xFFFFFFFF) >> 7) % 100
    return "j" if r < 25 else "I" if r < 50 else "i"


def scatola(v, x0, x1, y0, y1, z0, z1, sim=None, seme=0):
    """Riempie il parallelepipedo [x0, x1) × [y0, y1) × [z0, z1); senza simbolo, l'argilla a scacchiera."""
    for x in range(x0, x1):
        for y in range(y0, y1):
            for z in range(z0, z1):
                v[(x, y, z)] = sim or tono(x, y, z, seme)


def sfera(v, r, limiti, seme=0):
    """La sfera del giunto, centrata sul pivot e tagliata dentro i limiti (x0, x1, y0, y1, z0, z1)."""
    x0, x1, y0, y1, z0, z1 = limiti
    for x in range(x0, x1):
        for y in range(y0, y1):
            for z in range(z0, z1):
                if (x + .5) ** 2 + (y + .5) ** 2 + (z + .5) ** 2 <= r * r and (x, y, z) not in v:
                    v[(x, y, z)] = tono(x, y, z, seme)


def anello(v, x0, x1, y0, y1, z0, z1, toni, seme=0):
    """Una fascia di 1 voxel attorno a un blocco [x0, x1) × [z0, z1), per gli strati [y0, y1)."""
    for y in range(y0, y1):
        for x in range(x0 - 1, x1 + 1):
            for z in range(z0 - 1, z1 + 1):
                if x0 <= x < x1 and z0 <= z < z1:
                    continue
                if (x in (x0 - 1, x1)) and (z in (z0 - 1, z1)):
                    continue  # angoli smussati: la fascia gira attorno senza spigoli vivi
                h = ((x * 31 + y * 17 + z * 7 + seme) * 2654435761 >> 5) % 100
                v[(x, y, z)] = toni[0] if h < 65 else toni[1]


def scrivi(nome, descrizione, v):
    xs, ys, zs = zip(*v)
    lo = (min(min(xs), 0), min(min(ys), 0), min(min(zs), 0))
    hi = (max(max(xs) + 1, 0), max(max(ys) + 1, 0), max(max(zs) + 1, 0))
    X, Y, Z = (hi[i] - lo[i] for i in range(3))
    usati = sorted(set(v.values()), key=list(TAVOLOZZA).index)
    out = [INTESTAZIONE, f"// {descrizione}", f"nome {nome}", f"dimensioni {X} {Y} {Z}",
           f"pivot {-lo[0]} {-lo[1]} {-lo[2]}", "tavolozza"]
    out += [f"{s} {TAVOLOZZA[s][0]} {TAVOLOZZA[s][1]}" for s in usati]
    for y in range(Y):
        out.append(f"strato {y}")
        for z in range(Z):
            out.append("".join(v.get((x + lo[0], y + lo[1], z + lo[2]), ".") for x in range(X)))
    (USCITA / f"{nome}.voxt").write_text("\n".join(out) + "\n", encoding="utf-8", newline="\n")
    return nome


# ---------------------------------------------------------------- il modello base (STILE-VOXEL §9)
#
# Altezze dal suolo (voxel a 1/16 m, base 1.2 alto 36, il «Voxel Character Template» × 2): caviglia 3 ·
# ginocchio 10 · anca e inforcatura 17 · bacino 17-19 · vita 19-20 · addome 20-22 · petto 22-27 · collo 27-28
# · testa 28-36 · spalla (pivot) 25 · gomito 21 · polso 16 · punta delle dita 13. Sezioni: testa 8 × 8 × 8,
# petto 10 × 5, addome 8 × 4, vita 6 × 4, bacino 10 × 4, arti 3 × 3 con gli ingrossamenti 4 × 2 × 4 al
# ginocchio e al polso, mano 4 × 3 × 4, piede 3 × 3 × 5; larghezza con le braccia 16, delle gambe 7 (1 fra
# le due). Gli arti larghi 3 sono scritti per il lato sinistro (celle da -1 a 2 attorno al pivot) e il destro
# li monta a specchio; le cosce si montano a mezzo voxel (±1,5).

def ingrossamento(v, y0, y1, seme):
    """L'ingrossamento di un arto 3 × 3 (celle da -1 a 2) al ginocchio o al polso: un blocco 4 × 4 che lo
    contiene, più largo di 1 sul fuori e sul davanti; il lato interno resta in linea, così le due gambe
    accostate non si toccano. Alto da y0 a y1."""
    for x in range(-1, 3):
        for z in range(-1, 3):
            for y in range(y0, y1):
                v.setdefault((x, y, z), tono(x, y, z, seme))


def nucleo(v, x0, x1, y0, y1, z0, z1, seme):
    """Il nucleo del giunto oltre il pivot: un blocchetto pieno che resta dentro l'osso vicino."""
    for x in range(x0, x1):
        for y in range(y0, y1):
            for z in range(z0, z1):
                v.setdefault((x, y, z), tono(x, y, z, seme))


def base():
    fatti = []
    v = {}  # bacino «a slip»: pivot fra le anche (0, 17, 0); 8 × 2 × 4, più largo della vita
    scatola(v, -5, 5, 0, 2, -2, 2, seme=1)
    fatti.append(scrivi("base_pelvis", "Modello base: bacino (pelvis), radice dello scheletro: blocco 10 × 2 × 4 "
                        "che scende fino all'attacco delle cosce, i fianchi più larghi della vita; pivot fra le "
                        "anche, alla sua base.", v))
    v = {}  # busto: pivot alla vita (0, 19, 0); a strati come il riquadro «Torso» del template
    scatola(v, -3, 3, 0, 1, -2, 2, seme=2)          # vita, il gradino più stretto
    scatola(v, -4, 4, 1, 3, -2, 3, seme=2)          # addome
    scatola(v, -5, 5, 3, 8, -2, 3, seme=2)          # petto, più largo della testa, spalle squadrate
    scatola(v, -2, 2, 8, 9, -2, 2, seme=2)          # collo
    sfera(v, 2.0, (-2, 2, -2, 0, -2, 2), seme=2)
    fatti.append(scrivi("base_torso", "Modello base: busto (torso) a strati, vita 6 × 1 × 4, addome 8 × 2 × 5, "
                        "petto 10 × 5 × 5 a spalle squadrate, più largo della testa, e collo 4 × 1 × 4; pivot alla "
                        "vita.", v))
    v = {}  # testa: pivot alla base della testa, in cima al collo (0, 28, 0)
    scatola(v, -4, 4, 0, 8, -4, 4, seme=3)
    sfera(v, 2.0, (-2, 2, -1, 0, -2, 2), seme=3)
    fatti.append(scrivi("base_head", "Modello base: testa (head), cubo 8 × 8 × 8 a facce piane, senza "
                        "tratti (i tratti sono moduli, §10); pivot sopra il collo.", v))
    v = {}  # braccio: pivot alla spalla (±6, 25, 0), al lato del petto; 3 × 6 × 3
    scatola(v, -1, 2, -4, 2, -1, 2, seme=4)
    fatti.append(scrivi("base_upper_arm", "Modello base: braccio (upper_arm), 3 × 6 × 3, al lato del petto con "
                        "la cima in piano con lui; pivot alla spalla, 2 strati sotto la cima; lato sinistro, il "
                        "destro a specchio.", v))
    v = {}  # avambraccio: pivot al gomito (0, -4, 0); 3 × 5 × 3 e il polsino in fondo
    scatola(v, -1, 2, -5, 0, -1, 2, seme=5)
    ingrossamento(v, -5, -3, 5)                     # polso: il blocco 4 × 2 × 4 in fondo
    nucleo(v, 0, 1, 0, 1, 0, 1, 5)
    fatti.append(scrivi("base_forearm", "Modello base: avambraccio (forearm), 3 × 5 × 3 con l'ingrossamento del "
                        "polso 4 × 2 × 4 in fondo (più largo di 1 sul fuori e davanti); pivot al gomito; lato sinistro, "
                        "il destro a specchio.", v))
    v = {}  # mano: pivot al polso (0, -5, 0); blocco 4 × 3 × 4 che continua il polso
    scatola(v, -1, 3, -3, 0, -1, 3, seme=6)
    fatti.append(scrivi("base_hand", "Modello base: mano a blocco (hand), 4 × 3 × 4, in linea col blocco del "
                        "polso, che continua; pivot al polso; lato sinistro, il destro a specchio.", v))
    v = {}  # coscia: pivot all'anca (±1,5, 17, 0); 3 × 7 × 3
    scatola(v, -1, 2, -7, 0, -1, 2, seme=7)
    nucleo(v, 0, 1, 0, 1, 0, 1, 7)
    fatti.append(scrivi("base_thigh", "Modello base: coscia (thigh), 3 × 7 × 3; pivot all'anca; sopra il "
                        "pivot solo il nucleo del giunto, dentro il bacino; lato sinistro, il destro a specchio.", v))
    v = {}  # gamba: pivot al ginocchio (0, -7, 0); 3 × 7 × 3 allineata alla coscia, col blocco del ginocchio
    scatola(v, -1, 2, -7, 0, -1, 2, seme=8)
    ingrossamento(v, -2, 0, 8)                      # ginocchio: il blocco 4 × 2 × 4 in cima
    nucleo(v, 0, 1, 0, 1, 0, 1, 8)
    fatti.append(scrivi("base_shin", "Modello base: gamba (shin), 3 × 7 × 3 allineata alla coscia, con "
                        "l'ingrossamento del ginocchio 4 × 2 × 4 in cima (più largo di 1 sul fuori e davanti); pivot al "
                        "ginocchio; lato sinistro, il destro a specchio.", v))
    v = {}  # piede: pivot alla caviglia (0, -7, 0); blocco 3 × 3 × 5
    scatola(v, -1, 2, -3, 0, -1, 4, seme=9)
    fatti.append(scrivi("base_foot", "Modello base: piede a blocco (foot), 3 × 3 × 5, sporge di 2 in avanti, "
                        "il tallone in linea con la gamba; pivot alla caviglia; lato sinistro, il destro a "
                        "specchio.", v))
    return fatti


# ---------------------------------------------------------------- forme di testa (sostituiscono head)

def teste():
    fatti = []
    v = {}  # guance: il cubo con due blocchi 1 × 2 × 2 ai lati, in basso sul davanti
    scatola(v, -4, 4, 0, 8, -4, 4, seme=11)
    sfera(v, 2.0, (-2, 2, -1, 0, -2, 2), seme=11)
    for s in (-1, 1):
        x0 = 4 if s > 0 else -5
        scatola(v, x0, x0 + 1, 1, 3, 1, 3, seme=11)
    fatti.append(scrivi("mod_testa_guance", "Forma di testa: il cubo 8 × 8 × 8 con le guance, due blocchi "
                        "1 × 2 × 2 ai lati in basso; sostituisce head; pivot alla base del collo.", v))
    v = {}  # muso: il cubo con una mascella 8 × 3 che sporge di 2 e due nocche ai lati
    scatola(v, -4, 4, 0, 8, -4, 4, seme=12)
    scatola(v, -3, 3, 0, 3, 4, 6, seme=12)
    for s in (-1, 1):
        x0 = 3 if s > 0 else -5
        scatola(v, x0, x0 + 2, 1, 3, 3, 5, seme=12)
    sfera(v, 2.0, (-2, 2, -1, 0, -2, 2), seme=12)
    fatti.append(scrivi("mod_testa_muso", "Forma di testa: il cubo con il muso, una mascella 6 × 3 che sporge "
                        "di 2 e due nocche ai lati (goblin, orchi, bestie); sostituisce head.", v))
    v = {}  # cresta: il cubo con l'arcata che sporge di 1, la cima smussata e una cresta di 2 sul cranio
    scatola(v, -4, 4, 0, 7, -4, 4, seme=13)
    scatola(v, -3, 3, 7, 8, -3, 4, seme=13)
    scatola(v, -1, 1, 8, 10, -3, 3, seme=13)
    scatola(v, -4, 4, 6, 7, 4, 5, seme=13)
    for s in (-1, 1):
        x0 = 4 if s > 0 else -5
        scatola(v, x0, x0 + 1, 3, 7, -2, 2, seme=13)
    sfera(v, 2.0, (-2, 2, -1, 0, -2, 2), seme=13)
    fatti.append(scrivi("mod_testa_cresta", "Forma di testa: cranio con l'arcata che sporge di 1, la cima "
                        "smussata, una cresta 2 × 2 e le tempie a blocco (bestie, orchi); sostituisce head.", v))
    return fatti


# ---------------------------------------------------------------- moduli del viso
#
# Socket della testa cubica, rispetto al pivot della testa (§10.1): occhi (±2, 4, 4), naso (0, 2, 4),
# bocca (0, 0, 4), orecchie (±4, 3, 0), cappello (0, 8, 0). Il pivot del modulo va sul socket: per il viso
# è il centro in x, la base in y e il dietro in z (cresce in avanti dalla faccia); per le orecchie il lato
# interno, la base e il centro in z (cresce in fuori). Occhi e orecchie sono scritti per il lato sinistro.

def occhi():
    fatti = []
    for nome, a, b, descr in (("mod_occhio_chiaro", "e", "D", "chiaro, a quadratini"),
                              ("mod_occhio_giallo", "E", "F", "giallo luminoso"),
                              ("mod_occhio_verde", "G", "H", "verde luminoso")):
        v = {(-1, 1, 0): a, (0, 1, 0): b, (-1, 0, 0): b, (0, 0, 0): a}
        fatti.append(scrivi(nome, f"Modulo occhio (socket occhio): 2 × 2 × 1, {descr}, sporge di 1 dalla "
                            "faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro.", v))
    v = {(-1, 1, 0): "O", (0, 1, 0): "k", (-1, 0, 0): "k", (0, 0, 0): "k"}
    fatti.append(scrivi("mod_occhio_orbita", "Modulo occhio: orbita scura 2 × 2 con la pupilla arancio "
                        "luminosa verso il naso; sinistro, il destro a specchio.", v))
    return fatti


def nasi():
    fatti = []
    v = {}
    scatola(v, -2, 2, 0, 1, 0, 1)
    scatola(v, -1, 1, 0, 2, 0, 2)
    fatti.append(scrivi("mod_naso_piccolo", "Modulo naso: piccolo, base 4 × 1 e punta 2 × 2 che sporge di 2; "
                        "pivot al centro in x, base, dietro.", v))
    v = {}
    scatola(v, -1, 1, 0, 3, 0, 1)
    scatola(v, -2, 2, 1, 2, 0, 1)
    scatola(v, -1, 1, 1, 2, 1, 2)
    fatti.append(scrivi("mod_naso_croce", "Modulo naso: a croce, 4 × 3, il centro sporge di 2.", v))
    v = {}
    scatola(v, -2, 2, 0, 2, 0, 2)
    v[(-2, 0, 1)] = v[(1, 0, 1)] = "k"
    v[(-1, 0, 1)] = v[(0, 0, 1)] = "g"
    fatti.append(scrivi("mod_naso_suino", "Modulo naso: grugno 4 × 2 che sporge di 2, con due narici scure.", v))
    v = {}
    scatola(v, -1, 1, 1, 4, 0, 1)
    scatola(v, -1, 1, 0, 3, 1, 2)
    scatola(v, -1, 1, 0, 2, 2, 3)
    fatti.append(scrivi("mod_naso_uncino", "Modulo naso: a uncino, 2 × 4, piega in giù e sporge di 3 (goblin).", v))
    return fatti


def bocche():
    fatti = []
    v = {}
    scatola(v, -3, 3, 1, 2, 0, 2)
    v[(-3, 2, 0)] = v[(-3, 2, 1)] = tono(-3, 2, 0)
    v[(2, 2, 0)] = v[(2, 2, 1)] = tono(2, 2, 0)
    scatola(v, -2, 2, 0, 1, 0, 1, "K")
    fatti.append(scrivi("mod_bocca_chiusa", "Modulo bocca: labbro 6 × 1 con gli angoli in su e la fessura "
                        "scura sotto; pivot al centro in x, base, dietro.", v))
    v = {}
    scatola(v, -3, 3, 1, 2, 0, 2)
    scatola(v, -2, 2, 0, 1, 0, 1, "K")
    for x in (-3, 2):
        v[(x, 0, 1)], v[(x, -1, 1)], v[(x, -2, 1)] = "W", "W", "w"
    fatti.append(scrivi("mod_bocca_zanne_giu", "Modulo bocca: labbro 6 × 1 e due zanne 1 × 2 che scendono "
                        "agli angoli, lunghe 3, sotto il mento (vampiri, bestie); pivot alla base del labbro.", v))
    v = {}
    scatola(v, -3, 3, 0, 1, 0, 2)
    scatola(v, -2, 2, 1, 2, 0, 1, "K")
    for x in (-3, 2):
        v[(x, 1, 1)], v[(x, 2, 1)], v[(x, 3, 1)] = "W", "W", "w"
    fatti.append(scrivi("mod_bocca_zanne_su", "Modulo bocca: mascella 6 × 1 che sporge di 2 e due zanne 1 × 3 "
                        "che salgono agli angoli (goblin, orchi).", v))
    v = {}
    scatola(v, -2, 2, 0, 1, 0, 1)
    scatola(v, -2, 2, 1, 2, 0, 1, "K")
    for x in (-3, 2):
        v[(x, 1, 0)] = tono(x, 1, 0)
        v[(x, 2, 0)] = tono(x, 2, 0)
    v[(-1, 1, 0)] = v[(0, 1, 0)] = "W"
    fatti.append(scrivi("mod_bocca_ghigno", "Modulo bocca: ghigno 6 × 3, aperta coi denti in alto e gli angoli "
                        "che salgono.", v))
    v = {}
    scatola(v, -3, 3, 1, 2, 0, 2)
    scatola(v, -2, 2, 0, 1, 0, 1, "K")
    scatola(v, -1, 1, 0, 1, 1, 2, "T")
    scatola(v, -1, 1, -1, 0, 1, 4, "T")
    v[(-1, 0, 1)] = v[(-1, -1, 2)] = v[(-1, -1, 3)] = "R"
    fatti.append(scrivi("mod_bocca_lingua", "Modulo bocca: aperta con la lingua rossa larga 2 che esce di 3 e "
                        "pende.", v))
    v = {}
    scatola(v, -2, 2, 0, 2, 0, 2)
    fatti.append(scrivi("mod_bocca_mento", "Modulo bocca: mento a blocco 4 × 2 che sporge di 2.", v))
    return fatti


def orecchie():
    fatti = []
    v = {}  # a punta, chunky: larga 6 all'attacco, spessa 3, esce di 8 e sale (goblin)
    profilo = [(0, 6), (0, 6), (1, 6), (1, 7), (2, 7), (3, 7), (4, 8), (5, 8)]  # per colonna x: da y a y
    for x, (y0, y1) in enumerate(profilo):
        for y in range(y0, y1):
            for z in (-2, -1, 0):
                if x >= 6 and z == -2:
                    continue
                interno = z == 0 and 0 < x < 6 and y0 < y < y1 - 1
                v[(x, y, z)] = "g" if interno else tono(x, y, z, 21)
    fatti.append(scrivi("mod_orecchio_punta", "Modulo orecchio: a punta, larga 6 all'attacco, spessa 3 (2 in "
                        "punta), esce di 8 e sale di 6, interno in cavità (goblin); sinistro, il destro a "
                        "specchio; pivot al lato interno, base, centro in z.", v))
    v = {}  # umano: 2 × 4 × 3, il bordo attorno alla cavità
    scatola(v, 0, 1, 0, 4, -1, 2, seme=22)
    scatola(v, 1, 2, 0, 4, -1, 2, seme=22)
    for y in (1, 2):
        del v[(1, y, 0)]
        v[(0, y, 0)] = "g"
    fatti.append(scrivi("mod_orecchio_umano", "Modulo orecchio: umano, 2 × 4 × 3, il bordo attorno alla cavità.", v))
    v = {}  # lungo e sottile, esce di 7, sale e va indietro (elfi)
    for x, (y0, y1) in enumerate([(0, 3), (1, 4), (2, 5), (3, 6), (4, 7), (5, 8), (7, 9)]):
        dz = -(x // 3)
        for y in range(y0 - (1 if x < 4 else 0), y1):
            v[(x, y, dz - 2)] = tono(x, y, dz - 2, 23)
            v[(x, y, dz - 1)] = tono(x, y, dz - 1, 23)
            v[(x, y, dz)] = "g" if (0 < x < 5 and y0 < y < y1 - 1) else tono(x, y, dz, 23)
    fatti.append(scrivi("mod_orecchio_lungo", "Modulo orecchio: lungo, spesso 3, esce di 7, sale di 6 e va "
                        "indietro di 2 (elfi).", v))
    v = {}  # tondo, a blocco con la cavità (bestie)
    scatola(v, 0, 2, 0, 4, -2, 2, seme=24)
    for c in ((1, 0, -2), (1, 0, 1), (1, 3, -2), (1, 3, 1)):
        del v[c]
    v[(1, 1, 1)] = v[(1, 2, 1)] = "g"
    fatti.append(scrivi("mod_orecchio_tondo", "Modulo orecchio: tondo a blocco 2 × 4 × 4 con la cavità (bestie).", v))
    return fatti


# ---------------------------------------------------------------- varianti di busto, braccia e gambe
#
# Gusci di 1 voxel sopra le sezioni del base, montati come nodi figli dell'osso sul suo pivot (socket
# del corpo = pivot dell'osso): non coprono l'osso, ci girano attorno, e si cambiano in gioco.

def varianti():
    fatti = []
    v = {}  # cinghia a tracolla: dalla spalla sinistra (+x) all'anca destra, davanti e dietro
    for x in range(-4, 4):
        yc = round(1 + (x + 4) * 5 / 8)
        for y in (yc, yc + 1):
            for z in (3, -3):
                v[(x, y, z)] = "c" if (x + y) % 3 else "d"
    for x in (2, 3):
        for z in (-2, -1, 0, 1, 2):
            v[(x, 8, z)] = "c" if (x + z) % 3 else "d"
    fatti.append(scrivi("mod_busto_cinghia", "Variante di busto: cinghia a tracolla larga 2, dalla spalla "
                        "sinistra all'anca destra, davanti e dietro; nodo figlio di torso, pivot alla vita.", v))
    v = {}  # fasce: fascia sul petto basso e collare attorno al collo
    anello(v, -4, 4, 1, 3, -2, 3, ("b", "B"), 1)
    anello(v, -2, 2, 8, 9, -2, 2, ("b", "B"), 2)
    fatti.append(scrivi("mod_busto_fasce", "Variante di busto: fascia alta 2 sul petto basso e collare "
                        "attorno al collo; nodo figlio di torso, pivot alla vita.", v))
    v = {}  # braccio: due cinghie scure (sezione 4 × 5)
    anello(v, -2, 2, -1, 0, -2, 3, ("c", "d"), 2)
    anello(v, -2, 2, -3, -2, -2, 3, ("c", "d"), 3)
    fatti.append(scrivi("mod_braccio_cinghie", "Variante di braccio: due cinghie di cuoio alte 1 sul braccio; "
                        "nodo figlio di upper_arm, pivot alla spalla.", v))
    v = {}  # avambraccio: due giri di benda
    anello(v, -2, 2, -3, -2, -1, 3, ("b", "B"), 4)
    anello(v, -2, 2, -1, 0, -1, 3, ("b", "B"), 5)
    fatti.append(scrivi("mod_avambraccio_bende", "Variante di avambraccio: due giri di benda alti 1; nodo "
                        "figlio di forearm, pivot al gomito.", v))
    v = {}  # coscia: fascia larga in alto
    anello(v, -2, 2, -3, 0, -2, 3, ("t", "u"), 6)
    fatti.append(scrivi("mod_coscia_fascia", "Variante di coscia: fascia scura alta 3 in cima alla coscia; "
                        "nodo figlio di thigh, pivot all'anca.", v))
    v = {}  # coscia: braghe corte che coprono la coscia fino sopra il ginocchio
    anello(v, -2, 2, -5, 0, -2, 3, ("u", "t"), 9)
    fatti.append(scrivi("mod_coscia_braghe", "Variante di coscia: braghe di stoffa bruna che coprono la coscia "
                        "per 5 strati, fino sopra il ginocchio; nodo figlio di thigh, pivot all'anca.", v))
    v = {}  # gamba: bende scure sullo stinco
    anello(v, -2, 2, -3, -2, -2, 2, ("t", "u"), 7)
    anello(v, -2, 2, -6, -5, -2, 2, ("t", "u"), 8)
    fatti.append(scrivi("mod_stinco_bende", "Variante di gamba: due giri di benda scura alti 1 sullo stinco; "
                        "nodo figlio di shin, pivot al ginocchio.", v))
    return fatti


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    fatti = base() + teste() + occhi() + nasi() + bocche() + orecchie() + varianti()
    print(f"scritti {len(fatti)} file in {USCITA.relative_to(RADICE).as_posix()}: {', '.join(fatti)}")


if __name__ == "__main__":
    main()
