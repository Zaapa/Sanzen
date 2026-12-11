"""Anteprima dei modelli .voxt (prova di capacità, solo libreria standard di Python).

Legge i file .voxt secondo l'ipotesi minima sul formato v1 scritta in testa ai file (la sintassi
vera la fissa T-060) e genera un HTML statico con l'anteprima isometrica da quattro lati: SVG in
linea, nessuno script e nessuna risorsa esterna.

    python prova/anteprima_voxt.py verifica                 legge tutti i .voxt di gioco/asset/voxel
    python prova/anteprima_voxt.py anteprima <montaggio> <uscita.html>
    python prova/anteprima_voxt.py piani <prefisso>         conta i gradini delle sagome (STILE-VOXEL §9.5)
    python prova/anteprima_voxt.py moduli <uscita.html> <montaggio>...   tavola dei moduli e combinazioni

Un montaggio (prova/montaggi/*.montaggio) fa per l'anteprima ciò che nel gioco farà la scena
gioco/scenes/visual/<visual>.tscn: dice quali parti rigide montare e dove va il pivot di ognuna,
in voxel, rispetto all'origine della scena (il punto a terra sotto il modello) o al pivot della parte
madre; può dare la posa neutra e delle pose di prova (la sintassi è in testa a leggi_montaggio).
"""

from __future__ import annotations

import html
import math
import re
import sys
from pathlib import Path

RADICE = Path(__file__).resolve().parent.parent
CARTELLA_VOXEL = RADICE / "gioco" / "asset" / "voxel"
SIMBOLO = re.compile(r"^[A-Za-z0-9]$")
COLORE = re.compile(r"^#[0-9a-fA-F]{6}$")
VOXEL_M = 1 / 16


class ErroreVoxt(Exception):
    def __init__(self, file: Path, riga: int, motivo: str):
        super().__init__(f"{relativo(file)}:{riga}: {motivo}")


def relativo(p: Path) -> str:
    try:
        return p.resolve().relative_to(RADICE).as_posix()
    except ValueError:
        return p.name


class Modello:
    def __init__(self, file: Path):
        self.file = file
        self.nome = ""
        self.dimensioni = (0, 0, 0)
        self.pivot = (0, 0, 0)
        self.tavolozza: dict[str, tuple[str, str]] = {}
        self.voxel: dict[tuple[int, int, int], str] = {}


def righe_utili(testo: str):
    for n, riga in enumerate(testo.splitlines(), start=1):
        r = riga.rstrip()
        if n > 1 and (not r.strip() or r.lstrip().startswith("//")):
            continue
        yield n, r


def mezzi(file, n, campi, nome):
    """Tre posizioni in voxel, intere o a mezzo voxel (1.5): una parte larga 3 si centra così fra due celle."""
    try:
        v = tuple(float(c) for c in campi)
    except ValueError:
        v = None
    if len(campi) != 3 or v is None or any((c * 2) != int(c * 2) for c in v):
        raise ErroreVoxt(file, n, f"'{nome}' vuole 3 numeri, interi o a mezzo voxel (es. 1.5)")
    return tuple(int(c) if c == int(c) else c for c in v)


def interi(file, n, campi, quanti, nome):
    if len(campi) != quanti:
        raise ErroreVoxt(file, n, f"'{nome}' vuole {quanti} numeri")
    try:
        return tuple(int(c) for c in campi)
    except ValueError:
        raise ErroreVoxt(file, n, f"'{nome}' vuole numeri interi") from None


def leggi(file: Path) -> Modello:
    m = Modello(file)
    righe = list(righe_utili(file.read_text(encoding="utf-8")))
    if not righe or righe[0][1] != "sanzen-voxt 1":
        raise ErroreVoxt(file, 1, "intestazione o versione sconosciuta (atteso 'sanzen-voxt 1')")
    i = 1

    def chiave(attesa):
        nonlocal i
        if i >= len(righe):
            raise ErroreVoxt(file, righe[-1][0], f"manca '{attesa}'")
        n, r = righe[i]
        campi = r.split()
        if not campi or campi[0] != attesa:
            raise ErroreVoxt(file, n, f"atteso '{attesa}'")
        i += 1
        return n, campi[1:]

    n, c = chiave("nome")
    if len(c) != 1 or not re.match(r"^[a-z][a-z0-9_]{1,39}$", c[0]):
        raise ErroreVoxt(file, n, "nome non valido (snake_case)")
    m.nome = c[0]
    n, c = chiave("dimensioni")
    m.dimensioni = interi(file, n, c, 3, "dimensioni")
    if min(m.dimensioni) < 1:
        raise ErroreVoxt(file, n, "dimensioni devono essere positive")
    n, c = chiave("pivot")
    m.pivot = interi(file, n, c, 3, "pivot")
    if any(p < 0 or p > d for p, d in zip(m.pivot, m.dimensioni)):
        raise ErroreVoxt(file, n, "pivot fuori dalle dimensioni")
    chiave("tavolozza")
    while i < len(righe) and not righe[i][1].startswith("strato"):
        n, r = righe[i]
        campi = r.split(maxsplit=2)
        if len(campi) < 2 or not SIMBOLO.match(campi[0]) or not COLORE.match(campi[1]):
            raise ErroreVoxt(file, n, "voce di tavolozza non valida ('simbolo #rrggbb nome')")
        if campi[0] in m.tavolozza:
            raise ErroreVoxt(file, n, f"simbolo '{campi[0]}' ripetuto in tavolozza")
        m.tavolozza[campi[0]] = (campi[1].lower(), campi[2] if len(campi) > 2 else "")
        i += 1
    if not m.tavolozza:
        raise ErroreVoxt(file, righe[i - 1][0], "tavolozza vuota")
    X, Y, Z = m.dimensioni
    for y in range(Y):
        n, c = chiave("strato")
        if c != [str(y)]:
            raise ErroreVoxt(file, n, f"atteso 'strato {y}'")
        for z in range(Z):
            if i >= len(righe):
                raise ErroreVoxt(file, righe[-1][0], f"strato {y}: mancano righe (attese {Z})")
            n, r = righe[i]
            if r.startswith("strato"):
                raise ErroreVoxt(file, n, f"strato {y}: righe {z}, attese {Z}")
            if len(r) != X:
                raise ErroreVoxt(file, n, f"riga di {len(r)} simboli, attesi {X}")
            for x, s in enumerate(r):
                if s == ".":
                    continue
                if s not in m.tavolozza:
                    raise ErroreVoxt(file, n, f"simbolo '{s}' assente dalla tavolozza")
                m.voxel[(x, y, z)] = s
            i += 1
    if i < len(righe):
        raise ErroreVoxt(file, righe[i][0], f"numero di strati diverso da dimensioni ({Y})")
    return m


# ---------------------------------------------------------------- montaggio
#
# Un montaggio (prova/montaggi/*.montaggio) fa per l'anteprima ciò che nel gioco farà la scena
# gioco/scenes/visual/<visual>.tscn:
#   montaggio <nome>
#   scala <n>                                  1 voxel = 1/n m (solo per le misure; senza: 16)
#   parte <nome> <file> <x> <y> <z> [padre <parte>] [specchio]
#                                              'specchio': il file ribaltato in x attorno al pivot (le ossa
#                                              del lato destro, come occhi e orecchie)
#                                              dove va il pivot della parte: senza padre rispetto
#                                              all'origine della scena, con il padre rispetto al pivot
#                                              del padre e nel suo spazio (gerarchia delle ossa)
#   rot <parte> <rx> <ry> <rz>                 rotazione della posa neutra, in gradi, attorno al pivot:
#                                              prima x, poi y, poi z (positivo: regola della mano destra)
#   posa <nome>                                da qui le righe 'rot' sono di una posa di prova, che parte
#                                              dalla neutra e cambia solo le parti che nomina
#   quota <etichetta> <y>                      una linea di riferimento nella sagoma frontale
#   misura <etichetta> <parte>                 una linea al voxel più basso della parte, nella posa neutra
#   includi <file>                             legge un altro montaggio della stessa cartella, qui
#   sostituisci <parte> <file>                 cambia il file di una parte già scritta (es. un'altra testa)
#   socket <parte> <nome> <x> <y> <z>          un punto di aggancio, rispetto al pivot della parte
#   modulo <parte> <socket> <file> [specchio]  monta un modulo come parte figlia (nodo figlio dell'osso,
#                                              di nome <parte>.<socket>): il pivot del modulo va sul
#                                              socket; 'specchio' lo ribalta in x (il lato destro)
#   tinta <#colore> <#colore>                  ritinge un colore in tutte le parti (la pelle di una specie)

class Montaggio:
    def __init__(self, nome):
        self.nome, self.scala, self.parti = nome, 16, []   # parti: (nome, modello, pos, padre)
        self.neutra: dict[str, tuple] = {}
        self.pose: list[tuple[str, dict]] = []
        self.quote: list[tuple[str, float]] = []
        self.misure: list[tuple[str, str]] = []


def leggi_montaggio(file: Path) -> Montaggio:
    mt = Montaggio(file.stem)
    stato = {"rot": mt.neutra}
    nomi = set()
    socket: dict[tuple[str, str], tuple[int, int, int]] = {}
    moduli: list[tuple[str, str, Modello, bool]] = []
    tinte: dict[str, str] = {}

    def leggi_righe(f: Path):
        for n, r in righe_utili(f.read_text(encoding="utf-8")):
            campi = r.split()
            if not campi or campi[0].startswith("//"):
                continue
            riga(f, n, campi)

    def riga(f, n, campi):
        rot = stato["rot"]
        if campi[0] == "montaggio" and len(campi) == 2:
            mt.nome = campi[1]
        elif campi[0] == "includi" and len(campi) == 2:
            leggi_righe(f.parent / campi[1])
        elif campi[0] == "scala" and len(campi) == 2:
            mt.scala = interi(f, n, campi[1:], 1, "scala")[0]
            if mt.scala < 1:
                raise ErroreVoxt(f, n, "'scala' vuole un intero positivo")
        elif campi[0] == "parte" and len(campi) in (6, 7, 8, 9):
            spec = campi[-1] == "specchio"
            if spec:
                campi = campi[:-1]
            if len(campi) not in (6, 8):
                raise ErroreVoxt(f, n, "'parte' vuole nome, file, x y z, [padre <parte>] e [specchio]")
            pos = mezzi(f, n, campi[3:6], "parte")
            padre = None
            if len(campi) == 8:
                if campi[6] != "padre" or campi[7] not in nomi:
                    raise ErroreVoxt(f, n, "'padre' vuole una parte già scritta sopra")
                padre = campi[7]
            if campi[1] in nomi:
                raise ErroreVoxt(f, n, f"parte '{campi[1]}' ripetuta")
            nomi.add(campi[1])
            m = leggi(CARTELLA_VOXEL / (campi[2] + ".voxt"))
            mt.parti.append((campi[1], specchia(m) if spec else m, pos, padre))
        elif campi[0] == "sostituisci" and len(campi) == 3:
            if campi[1] not in nomi:
                raise ErroreVoxt(f, n, f"'sostituisci' di una parte sconosciuta: '{campi[1]}'")
            k = next(i for i, p in enumerate(mt.parti) if p[0] == campi[1])
            nome, _, pos, padre = mt.parti[k]
            mt.parti[k] = (nome, leggi(CARTELLA_VOXEL / (campi[2] + ".voxt")), pos, padre)
        elif campi[0] == "socket" and len(campi) == 6:
            if campi[1] not in nomi:
                raise ErroreVoxt(f, n, f"'socket' di una parte sconosciuta: '{campi[1]}'")
            socket[(campi[1], campi[2])] = interi(f, n, campi[3:6], 3, "socket")
        elif campi[0] == "modulo" and len(campi) in (4, 5):
            if (campi[1], campi[2]) not in socket:
                raise ErroreVoxt(f, n, f"socket sconosciuto: '{campi[1]} {campi[2]}'")
            if len(campi) == 5 and campi[4] != "specchio":
                raise ErroreVoxt(f, n, "dopo il file del modulo si può scrivere solo 'specchio'")
            moduli.append((campi[1], campi[2], leggi(CARTELLA_VOXEL / (campi[3] + ".voxt")), len(campi) == 5))
        elif campi[0] == "tinta" and len(campi) == 3:
            if not COLORE.match(campi[1]) or not COLORE.match(campi[2]):
                raise ErroreVoxt(f, n, "'tinta' vuole due colori #rrggbb")
            tinte[campi[1].lower()] = campi[2].lower()
        elif campi[0] == "rot" and len(campi) == 5:
            if campi[1] not in nomi:
                raise ErroreVoxt(f, n, f"'rot' di una parte sconosciuta: '{campi[1]}'")
            try:
                rot[campi[1]] = tuple(float(c) for c in campi[2:])
            except ValueError:
                raise ErroreVoxt(f, n, "'rot' vuole tre angoli in gradi") from None
        elif campi[0] == "quota" and len(campi) == 3:
            try:
                mt.quote.append((campi[1], float(campi[2])))
            except ValueError:
                raise ErroreVoxt(f, n, "'quota' vuole un'etichetta e un numero") from None
        elif campi[0] == "misura" and len(campi) == 3:
            if campi[2] not in nomi:
                raise ErroreVoxt(f, n, f"'misura' di una parte sconosciuta: '{campi[2]}'")
            mt.misure.append((campi[1], campi[2]))
        elif campi[0] == "posa" and len(campi) == 2:
            stato["rot"] = {}
            mt.pose.append((campi[1], stato["rot"]))
        else:
            raise ErroreVoxt(f, n, "atteso 'montaggio', 'includi', 'scala', 'parte', 'sostituisci', 'socket', "
                                   "'modulo', 'tinta', 'rot', 'quota', 'misura' o 'posa'")

    leggi_righe(file)
    # Moduli come nodi figli dell'osso (STILE-VOXEL 0.6 §10, opzione C decisa dall'utente): ogni modulo
    # resta una parte a sé, col pivot sul socket, e si cambia senza toccare l'osso.
    for p, s, mod, spec in moduli:
        mt.parti.append((f"{p}.{s}", specchia(mod) if spec else mod, socket[(p, s)], p))
    if tinte:
        mt.parti = [(n, ritingi(m, tinte), pos, padre) for n, m, pos, padre in mt.parti]
    return mt


def specchia(m: Modello) -> Modello:
    """Il modulo ribaltato in x attorno al suo pivot: il lato destro di un occhio o di un orecchio."""
    nuovo = Modello(m.file)
    nuovo.nome, nuovo.dimensioni, nuovo.tavolozza = m.nome, m.dimensioni, m.tavolozza
    X = m.dimensioni[0]
    nuovo.pivot = (X - m.pivot[0], m.pivot[1], m.pivot[2])
    nuovo.voxel = {(X - 1 - x, y, z): s for (x, y, z), s in m.voxel.items()}
    return nuovo


def ritingi(m: Modello, tinte: dict) -> Modello:
    """La parte coi colori ritinti (la pelle di una specie): cambia solo la tavolozza."""
    nuovo = Modello(m.file)
    nuovo.nome, nuovo.dimensioni, nuovo.pivot, nuovo.voxel = m.nome, m.dimensioni, m.pivot, m.voxel
    nuovo.tavolozza = {s: (tinte.get(c, c), n) for s, (c, n) in m.tavolozza.items()}
    return nuovo


def matrice(rx, ry, rz):
    """Rotazione: prima x, poi y, poi z (R = Rz · Ry · Rx)."""
    def esatto(g):
        a = math.radians(g)
        c, s = math.cos(a), math.sin(a)
        return (round(c) if abs(c - round(c)) < 1e-12 else c), (round(s) if abs(s - round(s)) < 1e-12 else s)
    cx, sx = esatto(rx)
    cy, sy = esatto(ry)
    cz, sz = esatto(rz)
    X = ((1, 0, 0), (0, cx, -sx), (0, sx, cx))
    Y = ((cy, 0, sy), (0, 1, 0), (-sy, 0, cy))
    Z = ((cz, -sz, 0), (sz, cz, 0), (0, 0, 1))
    return mul(Z, mul(Y, X))


def mul(A, B):
    return tuple(tuple(sum(A[i][k] * B[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def applica(M, v):
    return tuple(sum(M[i][k] * v[k] for k in range(3)) for i in range(3))


IDENTITA = ((1, 0, 0), (0, 1, 0), (0, 0, 1))


def gruppi_parti(mt: Montaggio, posa: dict | None = None):
    """Le parti nella posa come (voxel attorno al pivot -> colore, matrice, traslazione), per il disegno a
    cubi ruotati."""
    rot = dict(mt.neutra)
    rot.update(posa or {})
    mondo, out = {}, []
    for nome, m, pos, padre in mt.parti:
        R = matrice(*rot.get(nome, (0, 0, 0)))
        if padre:
            Mp, tp = mondo[padre]
            M, t = mul(Mp, R), tuple(tp[i] + applica(Mp, pos)[i] for i in range(3))
        else:
            M, t = R, tuple(float(c) for c in pos)
        mondo[nome] = (M, t)
        px, py, pz = m.pivot
        out.append(({(x - px, y - py, z - pz): m.tavolozza[s][0] for (x, y, z), s in m.voxel.items()}, M, t))
    return out


def componi(mt: Montaggio, posa: dict | None = None, solo: str | None = None):
    """Voxel della scena nella posa: (x, y, z) -> colore; le parti dopo coprono quelle prima.

    Una parte ruotata si rivoxelizza: ogni cella del mondo prende il voxel della parte in cui cade il suo
    centro. È solo dell'anteprima (nel gioco la mesh ruota intera) e mostra i buchi e le sovrapposizioni
    delle giunture come li vedrà il giocatore, a meno di un voxel.
    """
    rot = dict(mt.neutra)
    rot.update(posa or {})
    mondo = {}  # nome -> (matrice, traslazione) del pivot della parte
    scena = {}
    for nome, m, pos, padre in mt.parti:
        R = matrice(*rot.get(nome, (0, 0, 0)))
        if padre:
            Mp, tp = mondo[padre]
            M, t = mul(Mp, R), tuple(tp[i] + applica(Mp, pos)[i] for i in range(3))
        else:
            M, t = R, tuple(float(c) for c in pos)
        mondo[nome] = (M, t)
        if solo and nome != solo:
            continue
        px, py, pz = m.pivot
        if M == IDENTITA and all(abs(c - round(c)) < 1e-9 for c in t):
            ox, oy, oz = (round(t[0]) - px, round(t[1]) - py, round(t[2]) - pz)
            for (x, y, z), s in m.voxel.items():
                scena[(x + ox, y + oy, z + oz)] = m.tavolozza[s][0]
            continue
        X, Y, Z = m.dimensioni
        angoli = [applica(M, (a - px, b - py, c - pz)) for a in (0, X) for b in (0, Y) for c in (0, Z)]
        lo = [math.floor(min(p[i] for p in angoli) + t[i]) for i in range(3)]
        hi = [math.ceil(max(p[i] for p in angoli) + t[i]) for i in range(3)]
        Mt = tuple(tuple(M[j][i] for j in range(3)) for i in range(3))  # inversa di una rotazione
        for wx in range(lo[0], hi[0]):
            for wy in range(lo[1], hi[1]):
                for wz in range(lo[2], hi[2]):
                    q = applica(Mt, (wx + 0.5 - t[0], wy + 0.5 - t[1], wz + 0.5 - t[2]))
                    k = (math.floor(q[0] + px + 1e-9), math.floor(q[1] + py + 1e-9), math.floor(q[2] + pz + 1e-9))
                    s = m.voxel.get(k)
                    if s is not None:
                        scena[(wx, wy, wz)] = m.tavolozza[s][0]
    return scena


def emissivi(parti) -> set[str]:
    """I colori che la tavolozza segna come emissivi: '(emissivo)' nel nome (STILE-VOXEL §8)."""
    return {c for _, m, _, _ in parti for c, n in m.tavolozza.values() if "emissivo" in n.lower()}


# ---------------------------------------------------------------- disegno
#
# Solo per l'anteprima: la luce, l'occlusione ambientale e il bagliore degli emissivi qui imitano
# ciò che nel gioco farà il motore (STILE-VOXEL §8); i colori dei .voxt sono l'albedo.

FACCE = [  # normale, quattro spigoli del cubo unitario
    ((0, 1, 0), [(0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)]),
    ((0, -1, 0), [(0, 0, 0), (0, 0, 1), (1, 0, 1), (1, 0, 0)]),
    ((1, 0, 0), [(1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0)]),
    ((-1, 0, 0), [(0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)]),
    ((0, 0, 1), [(0, 0, 1), (0, 1, 1), (1, 1, 1), (1, 0, 1)]),
    ((0, 0, -1), [(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)]),
]
LUCE_CAMERA = (-0.35, 0.65, 0.68)    # luce calda dall'alto a sinistra, nello spazio della camera
AMBIENTE = (0.40, 0.42, 0.50)        # parte fredda e diffusa: le facce in ombra tirano al blu
DIRETTA = (0.80, 0.70, 0.56)         # parte calda e diretta: le facce in luce tirano all'arancio
ELEVAZIONE_GIOCO = 35.264            # come la camera del gioco (ARCHITETTURA §7.3)
CAMPIONI = 6                         # pixel per voxel del controllo di visibilità


def rgb(hexc: str):
    return tuple(int(hexc[i:i + 2], 16) / 255 for i in (1, 3, 5))


def esa(c) -> str:
    return "#%02x%02x%02x" % tuple(max(0, min(255, round(v * 255))) for v in c)


def ao_vertice(scena, x, y, z, n, spigolo) -> float:
    """Occlusione di un vertice della faccia: i tre voxel attorno, nello strato davanti alla faccia."""
    assi = [i for i in range(3) if n[i] == 0]
    base = [x + n[0], y + n[1], z + n[2]]
    d = [1 if spigolo[i] else -1 for i in range(3)]

    def pieno(*spost):
        p = list(base)
        for a in spost:
            p[a] += d[a]
        return tuple(p) in scena

    s1, s2, c = pieno(assi[0]), pieno(assi[1]), pieno(assi[0], assi[1])
    return 0.0 if (s1 and s2) else (3 - s1 - s2 - c) / 3


def visibili(pezzi, scala):
    """Tiene solo i pezzi che, dipinti nell'ordine, restano in vista in almeno un campione."""
    k = CAMPIONI / scala
    xs = [p[0] for q in pezzi for p in q[1]]
    ys = [p[1] for q in pezzi for p in q[1]]
    x0, y0 = min(xs), min(ys)
    W, H = int((max(xs) - x0) * k) + 2, int((max(ys) - y0) * k) + 2
    buf = [-1] * (W * H)
    for idx, (_, punti, _, _) in enumerate(pezzi):
        pts = [((px - x0) * k, (py - y0) * k) for px, py in punti]
        ys_ = [p[1] for p in pts]
        for yy in range(max(0, int(min(ys_))), min(H, int(max(ys_)) + 1)):
            cy = yy + 0.5
            tagli = []
            for i in range(len(pts)):
                (ax, ay), (bx, by) = pts[i - 1], pts[i]
                if (ay <= cy < by) or (by <= cy < ay):
                    tagli.append(ax + (cy - ay) * (bx - ax) / (by - ay))
            tagli.sort()
            for j in range(0, len(tagli) - 1, 2):
                for xx in range(max(0, int(tagli[j] + 0.5)), min(W, int(tagli[j + 1] + 0.5))):
                    buf[yy * W + xx] = idx
        cx = int(sum(p[0] for p in pts) / len(pts))
        cy = int(sum(p[1] for p in pts) / len(pts))
        buf[cy * W + cx] = idx  # anche i pezzi più sottili di un campione
    tenuti = set(buf)
    return [p for i, p in enumerate(pezzi) if i in tenuti]


def svg_vista(scena, lucenti, ident, angolo, elevazione, scala, didascalia, quarti=False, px=6.0,
              gruppi=None, cella=0) -> str:
    """Disegna la scena a griglia, oppure i 'gruppi' (voxel locali, matrice, traslazione): le parti ruotate
    come cubi ruotati, senza rivoxelizzarle; l'occlusione ai bordi è allora calcolata dentro ogni parte."""
    a, e = math.radians(angolo), math.radians(elevazione)
    ca, sa, ce, se = math.cos(a), math.sin(a), math.cos(e), math.sin(e)
    ln = math.sqrt(sum(c * c for c in LUCE_CAMERA))
    luce = tuple(c / ln for c in LUCE_CAMERA)

    def proietta(x, y, z):
        xr = x * ca - z * sa
        zr = x * sa + z * ca
        return xr * scala, (-y * ce + zr * se) * scala, zr * ce + y * se

    def allarga(punti):  # copre le fughe fra poligoni vicini senza contorno
        cx = sum(p[0] for p in punti) / len(punti)
        cy = sum(p[1] for p in punti) / len(punti)
        out = []
        for px, py in punti:
            dx, dy = px - cx, py - cy
            d = math.hypot(dx, dy) or 1
            out.append((px + dx / d * 0.22, py + dy / d * 0.22))
        return out

    def colore(col, n_cam, ao):
        if col in lucenti:
            return col
        diff = max(0.0, sum(n_cam[i] * luce[i] for i in range(3)))
        f = 0.48 + 0.52 * ao
        return esa(tuple(c * (AMBIENTE[i] + DIRETTA[i] * diff) * f for i, c in enumerate(rgb(col))))

    pezzi = []
    for voxel, M, t in (gruppi or [(scena, IDENTITA, (0, 0, 0))]):
      def mondo(x, y, z):
          q = applica(M, (x, y, z))
          return proietta(q[0] + t[0], q[1] + t[1], q[2] + t[2])
      for (x, y, z), col in voxel.items():
        for n, spigoli in FACCE:
            if (x + n[0], y + n[1], z + n[2]) in voxel:
                continue
            nx, ny, nz = applica(M, n)
            nr = nx * sa + nz * ca
            verso = nr * ce + ny * se
            if verso <= 1e-9:
                continue
            n_cam = (nx * ca - nz * sa, ny * ce - nr * se, verso)
            punti = [mondo(x + dx, y + dy, z + dz) for dx, dy, dz in spigoli]
            chiave = (mondo(x + 0.5, y + 0.5, z + 0.5)[2],
                      mondo(x + 0.5 + n[0] * 0.5, y + 0.5 + n[1] * 0.5, z + 0.5 + n[2] * 0.5)[2])
            p2 = [(p[0], p[1]) for p in punti]
            if col in lucenti:
                pezzi.append((chiave, p2, col, True))
                continue
            aov = [ao_vertice(voxel, x, y, z, n, s) for s in spigoli]
            media = sum(aov) / 4
            if not quarti or max(aov) - min(aov) < 1e-6:
                pezzi.append((chiave, p2, colore(col, n_cam, media), False))
                continue
            cx, cy = sum(p[0] for p in p2) / 4, sum(p[1] for p in p2) / 4
            for i in range(4):  # quattro quarti, ognuno col suo vertice
                a_, b_, c_ = p2[i - 1], p2[i], p2[(i + 1) % 4]
                q = [b_, ((b_[0] + c_[0]) / 2, (b_[1] + c_[1]) / 2), (cx, cy),
                     ((a_[0] + b_[0]) / 2, (a_[1] + b_[1]) / 2)]
                pezzi.append((chiave, q, colore(col, n_cam, 0.55 * aov[i] + 0.45 * media), False))
    pezzi.sort(key=lambda p: p[0])
    pezzi = visibili(pezzi, scala)

    xs = [p[0] for q in pezzi for p in q[1]]
    ys = [p[1] for q in pezzi for p in q[1]]
    if cella:
        for gxx in (-1.5, 1.5):
            for gzz in (-1.5, 1.5):
                q = proietta(gxx * cella, 0, gzz * cella)
                xs.append(q[0])
                ys.append(q[1])
    m = 3 * scala
    x0, y0 = min(xs) - m, min(ys) - m
    w, h = max(xs) - min(xs) + 2 * m, max(ys) - min(ys) + 2 * m
    vx = [k[0] for k in scena]
    vz = [k[2] for k in scena]
    gx, gy, _ = proietta((min(vx) + max(vx) + 1) / 2, 0, (min(vz) + max(vz) + 1) / 2)
    raggio = (max(max(vx) - min(vx), max(vz) - min(vz)) / 2 + 2) * scala
    out = [f'<svg viewBox="{x0:.0f} {y0:.0f} {w:.0f} {h:.0f}" width="{w / scala * px:.0f}" '
           f'role="img" aria-label="{html.escape(didascalia)}">',
           f'<defs><radialGradient id="f{ident}"><stop offset="0" stop-color="#3a3d47"/>'
           f'<stop offset="1" stop-color="#1c1d22"/></radialGradient>'
           f'<radialGradient id="o{ident}"><stop offset="0" stop-color="#000" stop-opacity="0.55"/>'
           f'<stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient>'
           f'<filter id="b{ident}" x="-3" y="-3" width="7" height="7">'
           f'<feGaussianBlur stdDeviation="{0.9 * scala:.2f}"/></filter></defs>',
           f'<rect x="{x0:.0f}" y="{y0:.0f}" width="{w:.0f}" height="{h:.0f}" fill="url(#f{ident})"/>',
           f'<ellipse cx="{gx:.0f}" cy="{gy:.0f}" rx="{raggio * 1.15:.0f}" ry="{raggio * max(0.18, se) * 1.15:.0f}" '
           f'fill="url(#o{ident})"/>']
    if cella:  # le celle d'ambiente da 1 m attorno al modello, per la misura
        linee = []
        for k in range(-1, 3):
            a_, b_ = proietta(k * cella - cella / 2, 0, -cella * 1.5), proietta(k * cella - cella / 2, 0, cella * 1.5)
            c_, d_ = proietta(-cella * 1.5, 0, k * cella - cella / 2), proietta(cella * 1.5, 0, k * cella - cella / 2)
            linee.append(f"M{a_[0]:.0f} {a_[1]:.0f}L{b_[0]:.0f} {b_[1]:.0f}M{c_[0]:.0f} {c_[1]:.0f}L{d_[0]:.0f} {d_[1]:.0f}")
        out.append(f'<path d="{"".join(linee)}" stroke="#4a4f5a" stroke-width="{0.25 * scala:.1f}" fill="none"/>')

    def d(punti):
        return "M" + "L".join(f"{px:.1f} {py:.1f}".replace(".0 ", " ") for px, py in allarga(punti)) + "Z"

    for _, punti, col, lucente in pezzi:
        out.append(f'<path d="{d(punti)}" fill="{col}"/>')
        if lucente:
            out.append(f'<path d="{d(punti)}" fill="{col}" opacity="0.85" filter="url(#b{ident})" '
                       'style="mix-blend-mode:screen"/>')
    out.append("</svg>")
    return "\n".join(out)


def svg_sagoma(mt: Montaggio, scena, px=5.0) -> str:
    """Sagoma frontale ortogonale, di un colore solo, con le quote in altezza e una griglia ogni 4 voxel."""
    celle = {(x, y) for (x, y, _) in scena}
    xs, ys = [c[0] for c in celle], [c[1] for c in celle]
    x0, x1, alto = min(xs) - 2, max(xs) + 3, max(ys) + 1
    quote = list(mt.quote)
    for etichetta, parte in mt.misure:
        v = componi(mt, solo=parte)
        if v:
            quote.append((etichetta, float(min(k[1] for k in v))))
    largo = x1 - x0 + 16
    out = [f'<svg viewBox="{x0} -2 {largo} {alto + 4}" width="{largo * px:.0f}" role="img" '
           'aria-label="sagoma frontale con le quote">',
           f'<rect x="{x0}" y="-2" width="{largo}" height="{alto + 4}" fill="#1c1d22"/>']
    griglia = " ".join(f"M{x0} {alto - y}H{x1}" for y in range(0, alto + 1, 4))
    out.append(f'<path d="{griglia}" stroke="#2c2f37" stroke-width="0.15"/>')
    righe = []
    for y in range(min(ys), alto):
        x = x0
        while x < x1:
            if (x, y) in celle:
                inizio = x
                while (x, y) in celle:
                    x += 1
                righe.append(f"M{inizio} {alto - y - 1}h{x - inizio}v1h{inizio - x}z")
            x += 1
    out.append(f'<path d="{"".join(righe)}" fill="#c9c2b6"/>')
    for i, (etichetta, y) in enumerate(sorted(quote, key=lambda q: q[1])):
        col = "#e0a64a" if any(etichetta == m[0] for m in mt.misure) else "#6fa3c8"
        out.append(f'<path d="M{x0} {alto - y}H{x1 + 1}" stroke="{col}" stroke-width="0.2" stroke-dasharray="0.6 0.4"/>')
        out.append(f'<text x="{x1 + 1.5}" y="{alto - y + 0.6 - (0.9 if i % 2 else 0):.1f}" font-size="1.7" '
                   f'fill="{col}" font-family="sans-serif">{html.escape(etichetta)} {y:g}</text>')
    out.append("</svg>")
    return "\n".join(out)


VISTA_GRANDE = (330, 15, 12, "tre quarti, dal suo fianco destro")
VISTE = [(0, 8, 5, "fronte"), (90, 8, 5, "lato, dal suo fianco sinistro"),
         (180, 8, 5, "retro"), (270, 8, 5, "lato, dal suo fianco destro")]
VISTA_POSA = (330, 15, 5)
VISTA_GIOCO = (45, ELEVAZIONE_GIOCO, 4, "camera del gioco (35,264°), sulle celle d'ambiente da 1 m")


def html_anteprima(mt: Montaggio) -> str:
    nome, parti, scala_m = mt.nome, mt.parti, mt.scala
    scena = componi(mt)
    xs, ys, zs = zip(*scena)
    dx, dy, dz = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, max(zs) - min(zs) + 1
    lucenti = emissivi(parti)
    colori = {}
    for _, m, _, _ in parti:
        for s, (c, n) in m.tavolozza.items():
            colori.setdefault(c, (s, n))
    usati = set(scena.values())
    e = html.escape
    neutri = gruppi_parti(mt)

    def fig(sc_, vista, ident, classe, quarti=False, gruppi=None):
        ang, el, sc, did = vista
        px = {"grande": 9.0, "piccola": 3.6, "posa": 4.2, "gioco": 2.4}[classe]
        if gruppi is None:
            gruppi = neutri
        cella = scala_m if classe == "gioco" else 0  # 1 m in voxel del modello
        return (f'<figure class="{classe}">'
                f'{svg_vista(sc_, lucenti, ident, ang, el, sc, did, quarti, px, gruppi, cella)}'
                f"<figcaption>{e(did)}</figcaption></figure>")

    out = ["<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
           f"<title>Anteprima voxel: {e(nome)}</title>",
           "<style>body{font-family:system-ui,sans-serif;background:#1d1e23;color:#e8e6e1;margin:24px}"
           "h1{font-size:20px}h2{font-size:15px;color:#cfcac0;margin:22px 0 8px}"
           ".tavola{display:flex;flex-wrap:wrap;gap:18px;align-items:flex-start}"
           ".viste{display:flex;flex-wrap:wrap;gap:10px;align-items:flex-end}"
           "figure{margin:0;text-align:center}figure svg{display:block;height:auto;border-radius:6px}"
           ".gioco svg{margin:auto}"
           "figcaption{font-size:12px;color:#a9a59c;margin-top:5px;max-width:210px}"
           "table{border-collapse:collapse;font-size:13px}"
           "td,th{padding:3px 10px;border-bottom:1px solid #34373f;text-align:left}"
           ".c{display:inline-block;width:22px;height:22px;border-radius:2px;vertical-align:middle}"
           "p{max-width:960px;font-size:13px;color:#c9c5bb}</style>",
           "</head><body>", f"<h1>Anteprima voxel: {e(nome)}</h1>",
           f"<p>Ingombro nella posa neutra {dx} × {dy} × {dz} voxel (x × y × z) = "
           f"{dx / scala_m:.2f} × {dy / scala_m:.2f} × {dz / scala_m:.2f} m a 1 voxel = 1/{scala_m} m; "
           f"{len(scena)} voxel pieni, {len(usati)} colori. Proiezione ortogonale. La luce calda, "
           "l'occlusione ai bordi e il bagliore degli emissivi sono solo dell'anteprima: nel gioco li fa il "
           "motore (docs/STILE-VOXEL.md §8). Le parti ruotate sono disegnate come cubi ruotati, come le muoverà il "
           "motore; l'occlusione ai bordi è calcolata dentro ogni parte.</p>",
           '<div class="tavola">', fig(scena, VISTA_GRANDE, "g", "grande"), '<div><div class="viste">']
    for i, v in enumerate(VISTE):
        out.append(fig(scena, v, f"v{i}", "piccola"))
    out.append("</div>")
    if mt.quote or mt.misure:
        out.append('<h2>Sagoma frontale e quote</h2><figure class="sagoma">' + svg_sagoma(mt, scena) +
                   "<figcaption>di fronte, proiezione ortogonale; le quote in voxel dal suolo, griglia ogni 4 "
                   "voxel; in arancio le misure prese dal modello</figcaption></figure>")
    if mt.pose:
        out.append('<h2>Pose di prova delle giunture</h2><div class="viste">')
        for i, (nome_posa, rot) in enumerate(mt.pose):
            dida = nome_posa.replace("_", " ") + ": " + "; ".join(
                f"{p} {' '.join(f'{a:g}' for a in r)}" for p, r in rot.items())
            out.append(fig(componi(mt, rot), (*VISTA_POSA, dida), f"p{i}", "posa", gruppi=gruppi_parti(mt, rot)))
        out.append("</div>")
    out.append("<h2>In gioco</h2>" + fig(scena, VISTA_GIOCO, "i", "gioco"))
    out.append("<h2>Tavolozza usata</h2><table><tr><th></th><th>simbolo</th><th>colore</th><th>nome</th></tr>")
    for c, (s, n) in colori.items():
        if c in usati:
            out.append(f'<tr><td><span class="c" style="background:{c}"></span></td><td>{e(s)}</td>'
                       f"<td>{c}</td><td>{e(n)}</td></tr>")
    out.append("</table></div></div><h2>Parti rigide</h2><table><tr><th>parte</th><th>padre</th><th>file</th>"
               "<th>dimensioni</th><th>pivot</th><th>montata a</th><th>rotazione neutra</th><th>voxel</th></tr>")
    for nome_parte, m, pos, padre in parti:
        r = mt.neutra.get(nome_parte)
        out.append(f"<tr><td>{e(nome_parte)}</td><td>{e(padre or '—')}</td><td>{e(relativo(m.file))}</td>"
                   f"<td>{'×'.join(map(str, m.dimensioni))}</td><td>{' '.join(map(str, m.pivot))}</td>"
                   f"<td>{' '.join(map(str, pos))}</td><td>{' '.join(f'{a:g}' for a in r) if r else '—'}</td>"
                   f"<td>{len(m.voxel)}</td></tr>")
    out.append("</table></body></html>")
    return "\n".join(out) + "\n"


# ---------------------------------------------------------------- piani ampi (STILE-VOXEL §9.5)

def profili(m: Modello):
    """I quattro profili della sagoma di una parte: sinistro e destro visti di fronte, davanti e dietro
    visti di lato; per ogni riga y il bordo esterno."""
    fronte, lato = {}, {}
    for (x, y, z) in m.voxel:
        fronte.setdefault(y, []).append(x)
        lato.setdefault(y, []).append(z)
    righe = sorted(fronte)
    return {"sinistro": [min(fronte[y]) for y in righe], "destro": [-max(fronte[y]) for y in righe],
            "dietro": [min(lato[y]) for y in righe], "davanti": [-max(lato[y]) for y in righe]}


def gradini(profilo, minimo=3):
    """Conta i gradini di un profilo. Un piano (strati di fila con lo stesso bordo) è corto se ha meno di
    'minimo' strati e non è il primo o l'ultimo. I piani corti di fila fanno un gruppo; un gruppo è uno
    smusso ammesso se ha al più 2 piani e il bordo, entrando e uscendo, si sposta sempre di 1 voxel nella
    stessa direzione (45°), oppure un piano inclinato regolare (un strato per piano, passo costante di
    1 o 2 voxel: le pendenze 1:1 e 1:2). Non contano i piani corti alle estremità del profilo, che non
    stanno fra due piani lunghi: sono l'attacco del giunto (la sua sfera), che nella posa neutra sta dentro
    l'osso vicino. Ogni altro piano corto fuori da questi casi è un gradino; i bozzi e le tacche
    (il bordo va e torna) si contano a parte. Restituisce (piani, gradini, bozzi)."""
    piani = []
    for v in profilo:
        if piani and piani[-1][0] == v:
            piani[-1][1] += 1
        else:
            piani.append([v, 1])
    gradi, bozzi, i = 0, 0, 1
    while i < len(piani) - 1:
        if piani[i][1] >= minimo:
            i += 1
            continue
        k = i
        while k < len(piani) - 1 and piani[k][1] < minimo:
            k += 1
        if piani[i - 1][1] < minimo or piani[k][1] < minimo:
            i = k  # all'estremità: l'attacco del giunto, che sta dentro l'osso vicino
            continue
        passi = [piani[n + 1][0] - piani[n][0] for n in range(i - 1, k)]
        smusso = k - i <= 2 and all(abs(d) == 1 for d in passi) and len({d > 0 for d in passi}) == 1
        # un piano inclinato regolare: un strato per piano e sempre lo stesso passo, di 1 (45°) o 2 (1:2)
        inclinato = (all(piani[n][1] == 1 for n in range(i, k)) and len(set(passi)) == 1
                     and abs(passi[0]) in (1, 2))
        smusso = smusso or inclinato
        if not smusso:
            gradi += k - i
            bozzi += sum(1 for n in range(len(passi) - 1) if passi[n] * passi[n + 1] < 0)
        i = k
    return len(piani), gradi, bozzi


def controlla_piani(file):
    totale = 0
    for f in file:
        m = leggi(f)
        conti = {k: gradini(v) for k, v in profili(m).items()}
        piani = sum(c[0] for c in conti.values())
        g = sum(c[1] for c in conti.values())
        b = sum(c[2] for c in conti.values())
        totale += g
        print(f"{relativo(f)}: {piani} piani nei 4 profili, {g} gradini (di cui {b} bozzi o tacche)")
    print(f"gradini in tutto: {totale}")
    return totale


CATEGORIE = [("Forme di testa", ["base_head", "mod_testa_*"]), ("Occhi", ["mod_occhio_*"]),
             ("Nasi", ["mod_naso_*"]), ("Bocche", ["mod_bocca_*"]), ("Orecchie", ["mod_orecchio_*"])]


def html_moduli(montaggi: list[Path]) -> str:
    """La tavola dei moduli per socket, come nel riferimento, e le combinazioni montate sul base."""
    e = html.escape
    out = ["<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
           "<title>Moduli voxel</title>",
           "<style>body{font-family:system-ui,sans-serif;background:#1d1e23;color:#e8e6e1;margin:24px}"
           "h1{font-size:20px}h2{font-size:15px;color:#cfcac0;margin:0 0 8px}"
           ".tavola{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-start}"
           ".gruppo{border:1px solid #34373f;border-radius:8px;padding:12px}"
           ".viste{display:flex;flex-wrap:wrap;gap:10px;align-items:flex-end}"
           "figure{margin:0;text-align:center}figure svg{display:block;height:auto;border-radius:6px;margin:auto}"
           "figcaption{font-size:11px;color:#a9a59c;margin-top:4px;max-width:180px}"
           "p{max-width:960px;font-size:13px;color:#c9c5bb}</style></head><body>",
           "<h1>Moduli voxel sul modello base</h1>",
           "<p>Ogni modulo si monta su un socket della testa (docs/STILE-VOXEL.md §10.1) e si fonde nella parte che "
           "lo porta. Gli occhi e le orecchie sono scritti per il lato sinistro; il destro è a specchio. Luce, "
           "occlusione e bagliore sono solo dell'anteprima.</p>", '<div class="tavola">']
    for titolo, schemi in CATEGORIE:
        file = [f for sch in schemi for f in sorted(CARTELLA_VOXEL.glob(sch + ".voxt"))]
        if not file:
            continue
        out.append(f'<div class="gruppo"><h2>{e(titolo)}</h2><div class="viste">')
        for f in file:
            m = leggi(f)
            scena = {k: m.tavolozza[sim][0] for k, sim in m.voxel.items()}
            lucenti = {c for c, n in m.tavolozza.values() if "emissivo" in n.lower()}
            px = min(16.0, 90.0 / max(m.dimensioni))
            svg = svg_vista(scena, lucenti, f"m{f.stem}", 330, 20, 10, f.stem, px=px)
            out.append(f"<figure>{svg}<figcaption>{e(f.stem)}<br>{'×'.join(map(str, m.dimensioni))}"
                       "</figcaption></figure>")
        out.append("</div></div>")
    out.append("</div>")
    for i, f in enumerate(montaggi):
        mt = leggi_montaggio(f)
        scena = componi(mt)
        lucenti = emissivi(mt.parti)
        gruppi = gruppi_parti(mt)
        out.append(f'<h2 style="margin-top:22px">Combinazione: {e(mt.nome)}</h2><div class="viste">')
        for j, (ang, el, sc, px, did) in enumerate(((330, 15, 10, 6.0, "tre quarti"), (0, 8, 6, 4.0, "fronte"),
                                                    (90, 8, 6, 4.0, "lato"))):
            out.append(f"<figure>{svg_vista(scena, lucenti, f'c{i}{j}', ang, el, sc, did, px=px, gruppi=gruppi)}"
                       f"<figcaption>{e(did)}</figcaption></figure>")
        out.append(f"</div><p>Montaggio: {e(relativo(f))}.</p>")
    out.append("</body></html>")
    return "\n".join(out) + "\n"


def main(argv):
    if len(argv) >= 2 and argv[0] == "moduli":
        try:
            testo = html_moduli([Path(a) for a in argv[2:]])
        except ErroreVoxt as ex:
            print(f"ERR {ex}")
            return 1
        uscita = Path(argv[1])
        uscita.write_text(testo, encoding="utf-8", newline="\n")
        print(f"scritta {relativo(uscita)}: {uscita.stat().st_size // 1024} KB")
        return 0
    if len(argv) == 2 and argv[0] == "piani":
        controlla_piani(sorted(CARTELLA_VOXEL.glob(argv[1] + "*.voxt")))
        return 0
    if len(argv) >= 1 and argv[0] == "verifica":
        file = sorted(CARTELLA_VOXEL.glob("*.voxt"))
        errori, simboli = 0, {}
        for f in file:
            try:
                m = leggi(f)
                print(f"ok  {relativo(f)}: {m.nome} {m.dimensioni} pivot {m.pivot}, "
                      f"{len(m.voxel)} voxel, {len(m.tavolozza)} colori")
                for s, (c, _) in m.tavolozza.items():  # tavolozza comune: un simbolo, un colore
                    if simboli.setdefault(s, (c, f))[0] != c:
                        errori += 1
                        print(f"ERR {relativo(f)}: simbolo '{s}' = {c}, ma in "
                              f"{relativo(simboli[s][1])} vale {simboli[s][0]}")
            except ErroreVoxt as ex:
                errori += 1
                print(f"ERR {ex}")
        print(f"{len(file)} file, {errori} errori")
        return 1 if errori else 0
    if len(argv) == 3 and argv[0] == "anteprima":
        try:
            mt = leggi_montaggio(Path(argv[1]))
        except ErroreVoxt as ex:
            print(f"ERR {ex}")
            return 1
        uscita = Path(argv[2])
        uscita.parent.mkdir(parents=True, exist_ok=True)
        uscita.write_text(html_anteprima(mt), encoding="utf-8", newline="\n")
        print(f"scritta {relativo(uscita)}: {uscita.stat().st_size // 1024} KB")
        return 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
