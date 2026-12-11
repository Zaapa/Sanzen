"""Anteprima dei modelli .voxt (prova di capacità, solo libreria standard di Python).

Legge i file .voxt secondo l'ipotesi minima sul formato v1 scritta in testa ai file (la sintassi
vera la fissa T-060) e genera un HTML statico con l'anteprima isometrica da quattro lati: SVG in
linea, nessuno script e nessuna risorsa esterna.

    python prova/anteprima_voxt.py verifica                 legge tutti i .voxt di gioco/asset/voxel
    python prova/anteprima_voxt.py anteprima <montaggio> <uscita.html>

Un montaggio (prova/montaggi/*.montaggio) fa per l'anteprima ciò che nel gioco farà la scena
gioco/scenes/visual/<visual>.tscn: dice quali parti rigide montare e dove va il pivot di ognuna,
in voxel, rispetto all'origine della scena (il punto a terra sotto il modello).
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

def leggi_montaggio(file: Path):
    nome, parti = file.stem, []
    for n, r in righe_utili(file.read_text(encoding="utf-8")):
        campi = r.split()
        if not campi or campi[0].startswith("//"):
            continue
        if campi[0] == "montaggio" and len(campi) == 2:
            nome = campi[1]
        elif campi[0] == "parte" and len(campi) == 6:
            pos = interi(file, n, campi[3:], 3, "parte")
            parti.append((campi[1], leggi(CARTELLA_VOXEL / (campi[2] + ".voxt")), pos))
        else:
            raise ErroreVoxt(file, n, "atteso 'montaggio <nome>' o 'parte <nome> <file> <x> <y> <z>'")
    return nome, parti


def componi(parti):
    """Voxel della scena: (x, y, z) -> colore; le parti dopo coprono quelle prima."""
    scena = {}
    for _, m, (px, py, pz) in parti:
        ox, oy, oz = px - m.pivot[0], py - m.pivot[1], pz - m.pivot[2]
        for (x, y, z), s in m.voxel.items():
            scena[(x + ox, y + oy, z + oz)] = m.tavolozza[s][0]
    return scena


# ---------------------------------------------------------------- disegno

FACCE = [  # normale, quattro spigoli del cubo unitario
    ((0, 1, 0), [(0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)]),
    ((0, -1, 0), [(0, 0, 0), (0, 0, 1), (1, 0, 1), (1, 0, 0)]),
    ((1, 0, 0), [(1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0)]),
    ((-1, 0, 0), [(0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)]),
    ((0, 0, 1), [(0, 0, 1), (0, 1, 1), (1, 1, 1), (1, 0, 1)]),
    ((0, 0, -1), [(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)]),
]
LUCE = (-0.45, 0.8, 0.4)  # luce fissa nel mondo, dall'alto a sinistra davanti
ELEVAZIONE = math.radians(35.264)  # come la camera del gioco (§7.3)


def tono(hexc: str, f: float) -> str:
    r, g, b = (int(hexc[i:i + 2], 16) for i in (1, 3, 5))
    return "#%02x%02x%02x" % tuple(max(0, min(255, round(c * f))) for c in (r, g, b))


def svg_vista(scena, angolo_gradi: float, scala: float = 9.0) -> str:
    a = math.radians(angolo_gradi)
    ca, sa, ce, se = math.cos(a), math.sin(a), math.cos(ELEVAZIONE), math.sin(ELEVAZIONE)
    ln = math.sqrt(sum(c * c for c in LUCE))
    luce = tuple(c / ln for c in LUCE)

    def proietta(x, y, z):
        xr = x * ca - z * sa
        zr = x * sa + z * ca
        return xr * scala, (-y * ce + zr * se) * scala, zr * ce + y * se

    poligoni = []
    for (x, y, z), col in scena.items():
        for (nx, ny, nz), spigoli in FACCE:
            if (x + nx, y + ny, z + nz) in scena:
                continue
            verso = (nx * sa + nz * ca) * ce + ny * se
            if verso <= 1e-9:
                continue
            luminosita = 0.62 + 0.38 * max(0.0, nx * luce[0] + ny * luce[1] + nz * luce[2])
            punti = [proietta(x + dx, y + dy, z + dz) for dx, dy, dz in spigoli]
            profondita = proietta(x + 0.5 + nx * 0.5, y + 0.5 + ny * 0.5, z + 0.5 + nz * 0.5)[2]
            poligoni.append((proietta(x + 0.5, y + 0.5, z + 0.5)[2], profondita, punti, tono(col, luminosita)))
    poligoni.sort(key=lambda p: (p[0], p[1]))
    xs = [p[0] for q in poligoni for p in q[2]]
    ys = [p[1] for q in poligoni for p in q[2]]
    m = 6
    x0, y0, w, h = min(xs) - m, min(ys) - m, max(xs) - min(xs) + 2 * m, max(ys) - min(ys) + 2 * m
    parti = [f'<svg viewBox="{x0:.1f} {y0:.1f} {w:.1f} {h:.1f}" '
             f'width="{w * 1.6:.0f}" height="{h * 1.6:.0f}" role="img" '
             f'aria-label="vista da {angolo_gradi:.0f} gradi">']
    for _, _, punti, col in poligoni:
        pts = " ".join(f"{px:.2f},{py:.2f}" for px, py, _ in punti)
        parti.append(f'<polygon points="{pts}" fill="{col}" stroke="{col}" stroke-width="0.35" stroke-linejoin="round"/>')
    parti.append("</svg>")
    return "\n".join(parti)


VISTE = [(45, "davanti, dal suo fianco sinistro (come la camera del gioco)"),
         (315, "davanti, dal suo fianco destro"), (225, "dietro, dal suo fianco destro"),
         (135, "dietro, dal suo fianco sinistro")]


def html_anteprima(nome, parti, scena) -> str:
    xs, ys, zs = zip(*scena)
    dx, dy, dz = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, max(zs) - min(zs) + 1
    colori = {}
    for _, m, _ in parti:
        for s, (c, n) in m.tavolozza.items():
            colori.setdefault(c, (s, n))
    usati = set(scena.values())
    e = html.escape
    out = ["<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
           f"<title>Anteprima voxel: {e(nome)}</title>",
           "<style>body{font-family:system-ui,sans-serif;background:#1e2126;color:#e8e6e1;margin:24px}"
           "h1{font-size:20px}.viste{display:flex;flex-wrap:wrap;gap:16px}"
           "figure{margin:0;background:#2a2e35;padding:12px;border-radius:6px;text-align:center}"
           "figcaption{font-size:13px;color:#b8b4ab;margin-top:6px}table{border-collapse:collapse;font-size:13px}"
           "td,th{padding:3px 10px;border-bottom:1px solid #3a3f47;text-align:left}"
           ".c{display:inline-block;width:14px;height:14px;border-radius:2px;vertical-align:middle}</style>",
           "</head><body>", f"<h1>Anteprima voxel: {e(nome)}</h1>",
           f"<p>Ingombro {dx} × {dy} × {dz} voxel (x × y × z) = "
           f"{dx * VOXEL_M:.3f} × {dy * VOXEL_M:.3f} × {dz * VOXEL_M:.3f} m, a 1 voxel = 1/16 m; "
           f"{len(scena)} voxel pieni, {len(usati)} colori. Proiezione ortogonale con l'inclinazione "
           "della camera del gioco (35,264°); la luce è solo dell'anteprima.</p>",
           '<div class="viste">']
    for ang, didascalia in VISTE:
        out.append(f"<figure>{svg_vista(scena, ang)}<figcaption>{e(didascalia)}</figcaption></figure>")
    out.append("</div><h2>Parti rigide</h2><table><tr><th>parte</th><th>file</th><th>dimensioni</th>"
               "<th>pivot</th><th>montata a</th><th>voxel</th></tr>")
    for nome_parte, m, pos in parti:
        out.append(f"<tr><td>{e(nome_parte)}</td><td>{e(relativo(m.file))}</td>"
                   f"<td>{'×'.join(map(str, m.dimensioni))}</td><td>{' '.join(map(str, m.pivot))}</td>"
                   f"<td>{' '.join(map(str, pos))}</td><td>{len(m.voxel)}</td></tr>")
    out.append("</table><h2>Tavolozza usata</h2><table><tr><th></th><th>simbolo</th><th>colore</th><th>nome</th></tr>")
    for c, (s, n) in colori.items():
        if c in usati:
            out.append(f'<tr><td><span class="c" style="background:{c}"></span></td><td>{e(s)}</td>'
                       f"<td>{c}</td><td>{e(n)}</td></tr>")
    out.append("</table></body></html>")
    return "\n".join(out) + "\n"


def main(argv):
    if len(argv) >= 1 and argv[0] == "verifica":
        file = sorted(CARTELLA_VOXEL.glob("*.voxt"))
        errori = 0
        for f in file:
            try:
                m = leggi(f)
                print(f"ok  {relativo(f)}: {m.nome} {m.dimensioni} pivot {m.pivot}, "
                      f"{len(m.voxel)} voxel, {len(m.tavolozza)} colori")
            except ErroreVoxt as ex:
                errori += 1
                print(f"ERR {ex}")
        print(f"{len(file)} file, {errori} errori")
        return 1 if errori else 0
    if len(argv) == 3 and argv[0] == "anteprima":
        try:
            nome, parti = leggi_montaggio(Path(argv[1]))
        except ErroreVoxt as ex:
            print(f"ERR {ex}")
            return 1
        scena = componi(parti)
        uscita = Path(argv[2])
        uscita.parent.mkdir(parents=True, exist_ok=True)
        uscita.write_text(html_anteprima(nome, parti, scena), encoding="utf-8", newline="\n")
        print(f"scritta {relativo(uscita)}: {len(scena)} voxel")
        return 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
