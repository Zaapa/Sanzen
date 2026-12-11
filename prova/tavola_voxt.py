"""Tavola dei modelli .voxt resa come il riferimento (STILE-VOXEL 0.6 §8, §9, §10).

    python prova/tavola_voxt.py base <uscita.html>    il corpo del base: il template accanto, quote e parti
    python prova/tavola_voxt.py moduli <uscita.html>  la tavola del base coi moduli (riferimento 0.6-0.9)
    python prova/tavola_voxt.py pose <uscita.html>    sagoma con le quote, pose di prova e combinazioni

Resa a raster, senza contorni: ogni faccia di voxel col suo colore (la scacchiera morbida è nei .voxt),
luce morbida dall'alto, ombre fredde, occlusione ai bordi interpolata sulla faccia, sfondo blu notte.
Le immagini sono PNG in data: URI dentro un HTML statico: nessuno script, nessuna risorsa esterna.
Solo libreria standard. La luce e l'occlusione imitano il motore (§8): l'albedo sono i colori dei .voxt.
"""

from __future__ import annotations

import base64
import html
import math
import struct
import sys
import zlib
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from anteprima_voxt import (CARTELLA_VOXEL, RADICE, ErroreVoxt, FACCE, Montaggio, applica, componi,  # noqa: E402
                            gruppi_parti, leggi, leggi_montaggio, relativo, rgb, specchia)

MONTAGGI = RADICE / "prova" / "montaggi"
RIFERIMENTO = RADICE / "docs" / "fonti" / "stile" / "base-modulare-riferimento-chatgpt.webp"
TEMPLATE = RADICE / "docs" / "fonti" / "stile" / "template-misure-riferimento-chatgpt.webp"
SFONDO = (0x22, 0x22, 0x2b)
AMBIENTE = (0.50, 0.51, 0.62)     # le facce in ombra tirano al blu, come nel riferimento
DIRETTA = (0.70, 0.68, 0.62)      # la luce dall'alto, appena calda
SS = 2                            # sovracampionamento per lato


# ---------------------------------------------------------------- raster

class Camera:
    def __init__(self, yaw, pitch, px):
        a, e = math.radians(yaw), math.radians(pitch)
        dh = (math.sin(a), 0.0, math.cos(a))
        self.R = (math.cos(a), 0.0, -math.sin(a))
        self.D = (math.cos(e) * dh[0], math.sin(e), math.cos(e) * dh[2])
        self.U = (-math.sin(e) * dh[0], math.cos(e), -math.sin(e) * dh[2])
        L = tuple(-0.45 * self.R[i] + 0.55 * dh[i] + 0.91 * (1.0 if i == 1 else 0.0) for i in range(3))
        n = math.sqrt(sum(c * c for c in L))
        self.L = tuple(c / n for c in L)
        self.px = px

    def proietta(self, p):
        return (sum(p[i] * self.R[i] for i in range(3)), sum(p[i] * self.U[i] for i in range(3)),
                sum(p[i] * self.D[i] for i in range(3)))


def facce_visibili(gruppi, lucenti, cam, occupato):
    """Le facce dei voxel rivolte alla camera, coi 4 spigoli in mondo, il colore illuminato e l'AO."""
    out = []
    for g, (vox, M, t) in enumerate(gruppi):
        for (x, y, z), col in vox.items():
            c = rgb(col)
            emiss = col in lucenti
            for n, spigoli in FACCE:
                if (x + n[0], y + n[1], z + n[2]) in vox:
                    continue
                nw = applica(M, n)
                if sum(nw[i] * cam.D[i] for i in range(3)) <= 1e-6:
                    continue
                if emiss:
                    lit = tuple(min(1.0, v * 1.08) for v in c)
                    ao = (1.0, 1.0, 1.0, 1.0)
                else:
                    lam = max(0.0, sum(nw[i] * cam.L[i] for i in range(3)))
                    if nw[1] > 0.7:
                        lam += 0.16  # le facce in alto nettamente più chiare, come nel riferimento
                    lit = tuple(c[i] * (AMBIENTE[i] + DIRETTA[i] * lam) for i in range(3))
                    ao = tuple(ao_spigolo(vox, M, t, occupato, g, x, y, z, n, s) for s in spigoli)
                mondo = [tuple(applica(M, (x + s[0], y + s[1], z + s[2]))[i] + t[i] for i in range(3))
                         for s in spigoli]
                out.append((mondo, lit, ao, emiss))
    return out


def ao_spigolo(vox, M, t, occupato, g, x, y, z, n, s):
    """Occlusione di uno spigolo: i tre voxel attorno, davanti alla faccia, nella parte o in un'altra parte
    (non nella parte stessa rivoxelizzata: una parte ruotata non si fa ombra da sola)."""
    assi = [i for i in range(3) if n[i] == 0]
    base = [x + n[0], y + n[1], z + n[2]]
    d = [1 if s[i] else -1 for i in range(3)]

    def pieno(*spost):
        p = list(base)
        for a in spost:
            p[a] += d[a]
        p = tuple(p)
        if p in vox:
            return True
        w = applica(M, (p[0] + .5, p[1] + .5, p[2] + .5))
        return occupato.get((math.floor(w[0] + t[0]), math.floor(w[1] + t[1]), math.floor(w[2] + t[2])), g) != g

    s1, s2, c = pieno(assi[0]), pieno(assi[1]), pieno(assi[0], assi[1])
    k = 0 if (s1 and s2) else 3 - s1 - s2 - c
    return 0.50 + 0.50 * k / 3


class Immagine:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.pix = [SFONDO] * (w * h)


def rendi(gruppi, lucenti, yaw, pitch, px, margine=1.0, ombra=True, occupato=None, cornice=None):
    """Rende le parti; restituisce l'immagine e la funzione che porta un punto del mondo in pixel."""
    cam = Camera(yaw, pitch, px)
    if occupato is None:
        occupato = {}
    facce = facce_visibili(gruppi, lucenti, cam, occupato)
    tutti = [cam.proietta(p) for f in facce for p in f[0]]
    if cornice:
        x0, x1, y0, y1 = cornice
    else:
        x0, x1 = min(p[0] for p in tutti) - margine, max(p[0] for p in tutti) + margine
        y0, y1 = min(p[1] for p in tutti) - margine, max(p[1] for p in tutti) + margine
    s = px * SS
    W, H = int(math.ceil((x1 - x0) * s)), int(math.ceil((y1 - y0) * s))
    zb = [-1e9] * (W * H)
    col = [None] * (W * H)
    emis = [False] * (W * H)

    def a_pixel(p):
        return ((p[0] - x0) * s, (y1 - p[1]) * s, p[2])

    for mondo, lit, ao, em in facce:
        P = [a_pixel(cam.proietta(p)) for p in mondo]
        (ax, ay, ad), (bx, by, bd), _, (dx_, dy_, dd) = P
        e1x, e1y, e2x, e2y = bx - ax, by - ay, dx_ - ax, dy_ - ay
        det = e1x * e2y - e1y * e2x
        if abs(det) < 1e-9:
            continue
        xs, ys = [p[0] for p in P], [p[1] for p in P]
        ix0, ix1 = max(0, int(min(xs))), min(W - 1, int(max(xs)) + 1)
        iy0, iy1 = max(0, int(min(ys))), min(H - 1, int(max(ys)) + 1)
        a0, a1, a2, a3 = ao
        eps = 0.6 / max(1.0, s)
        for iy in range(iy0, iy1 + 1):
            cy = iy + 0.5 - ay
            riga = iy * W
            for ix in range(ix0, ix1 + 1):
                cx = ix + 0.5 - ax
                u = (cx * e2y - cy * e2x) / det
                if u < -eps or u > 1 + eps:
                    continue
                v = (e1x * cy - e1y * cx) / det
                if v < -eps or v > 1 + eps:
                    continue
                d = ad + u * (bd - ad) + v * (dd - ad)
                k = riga + ix
                if d <= zb[k]:
                    continue
                zb[k] = d
                u = min(1.0, max(0.0, u))
                v = min(1.0, max(0.0, v))
                f = a0 * (1 - u) * (1 - v) + a1 * u * (1 - v) + a2 * u * v + a3 * (1 - u) * v
                col[k] = (lit[0] * f, lit[1] * f, lit[2] * f)
                emis[k] = em

    # sfondo con l'ombra morbida a terra, poi le facce
    sf = tuple(c / 255 for c in SFONDO)
    gx, gy, _ = a_pixel(cam.proietta((0, 0, 0)))
    if ombra:
        ext = [cam.proietta(p) for p in ((-9, 0, -6), (9, 0, -6), (-9, 0, 6), (9, 0, 6))]
        rx = (max(p[0] for p in ext) - min(p[0] for p in ext)) / 2 * s * 0.75
        ry = max(6.0, (max(p[1] for p in ext) - min(p[1] for p in ext)) / 2 * s * 0.8)
    img = [None] * (W * H)
    for k in range(W * H):
        if col[k] is not None:
            img[k] = col[k]
            continue
        c = sf
        if ombra:
            iy, ix = divmod(k, W)
            q = ((ix + .5 - gx) / rx) ** 2 + ((iy + .5 - gy) / ry) ** 2
            if q < 1:
                c = tuple(v * (1 - 0.45 * (1 - q) ** 1.5) for v in sf)
        img[k] = c

    # bagliore degli emissivi
    if any(emis):
        r = max(2, int(0.6 * s))  # un bagliore appena accennato, come nel riferimento
        canali = [[col[k][i] if emis[k] else 0.0 for k in range(W * H)] for i in range(3)]

        def sfoca(a):  # due passate di media mobile, per righe e per colonne
            for _ in range(2):
                for passo, n, m in ((1, W, H), (W, H, W)):
                    for j in range(m):
                        base = j * (W if passo == 1 else 1)
                        riga = [a[base + i * passo] for i in range(n)]
                        acc, out = 0.0, [0.0] * n
                        pref = [0.0]
                        for v in riga:
                            acc += v
                            pref.append(acc)
                        for i in range(n):
                            lo, hi = max(0, i - r), min(n, i + r + 1)
                            out[i] = (pref[hi] - pref[lo]) / (2 * r + 1)
                        for i in range(n):
                            a[base + i * passo] = out[i]
            return a

        canali = [sfoca(c) for c in canali]
        img = [a if emis[k] else (a[0] + .35 * canali[0][k], a[1] + .35 * canali[1][k], a[2] + .35 * canali[2][k])
               for k, a in enumerate(img)]

    # riduzione del sovracampionamento
    w, h = W // SS, H // SS
    out = Immagine(w, h)
    pix = []
    for y in range(h):
        for x in range(w):
            rr = gg = bb = 0.0
            for dy in range(SS):
                base = (y * SS + dy) * W + x * SS
                for dx in range(SS):
                    c = img[base + dx]
                    rr += c[0]
                    gg += c[1]
                    bb += c[2]
            n = SS * SS * 1.0
            pix.append((min(255, int(rr / n * 255 + .5)), min(255, int(gg / n * 255 + .5)),
                        min(255, int(bb / n * 255 + .5))))
    out.pix = pix

    def mappa(p):
        q = cam.proietta(p)
        return ((q[0] - x0) * px, (y1 - q[1]) * px)

    return out, mappa


def png(img: Immagine) -> bytes:
    righe = bytearray()
    for y in range(img.h):
        righe.append(1)  # filtro Sub
        prec = (0, 0, 0)
        for x in range(img.w):
            c = img.pix[y * img.w + x]
            righe += bytes(((c[0] - prec[0]) & 255, (c[1] - prec[1]) & 255, (c[2] - prec[2]) & 255))
            prec = c

    def blocco(tipo, dati):
        return struct.pack(">I", len(dati)) + tipo + dati + struct.pack(">I", zlib.crc32(tipo + dati) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n" + blocco(b"IHDR", struct.pack(">IIBBBBB", img.w, img.h, 8, 2, 0, 0, 0)) +
            blocco(b"IDAT", zlib.compress(bytes(righe), 9)) + blocco(b"IEND", b""))


# ---------------------------------------------------------------- le figure

def lucenti_di(parti):
    return {c for _, m, _, _ in parti for c, n in m.tavolozza.values() if "emissivo" in n.lower()}


def figura_montaggio(mt: Montaggio, yaw, pitch, px, posa=None, ombra=True, cornice=None):
    gruppi = gruppi_parti(mt, posa)
    occupato = {}  # cella del mondo -> la parte che la occupa
    for g, (vox, M, t) in enumerate(gruppi):
        for (x, y, z) in vox:
            w = applica(M, (x + .5, y + .5, z + .5))
            occupato[(math.floor(w[0] + t[0]), math.floor(w[1] + t[1]), math.floor(w[2] + t[2]))] = g
    return rendi(gruppi, lucenti_di(mt.parti), yaw, pitch, px, ombra=ombra, occupato=occupato, cornice=cornice)


def sotto_montaggio(base: Montaggio, nomi, moduli=(), sostituisci=None):
    """Alcune ossa del base, col primo osso all'origine, e i moduli (osso, file) sul pivot dell'osso."""
    mt = Montaggio("tessera")
    for nome, m, pos, padre in base.parti:
        if nome not in nomi:
            continue
        if sostituisci and nome in sostituisci:
            m = leggi(CARTELLA_VOXEL / f"{sostituisci[nome]}.voxt")
        if padre not in nomi:
            pos, padre = (0, 0, 0), None
        mt.parti.append((nome, m, pos, padre))
        if nome in base.neutra and padre:
            mt.neutra[nome] = base.neutra[nome]
    for osso, file, sock, spec in moduli:
        m = leggi(CARTELLA_VOXEL / f"{file}.voxt")
        mt.parti.append((f"{osso}.{file}{'.s' if spec else ''}", specchia(m) if spec else m, sock, osso))
    return mt


def senza_sopra(m):
    """La parte senza i voxel sopra il pivot (la sfera del giunto, che nel modello sta dentro il padre)."""
    from anteprima_voxt import Modello
    nuovo = Modello(m.file)
    nuovo.nome, nuovo.dimensioni, nuovo.pivot, nuovo.tavolozza = m.nome, m.dimensioni, m.pivot, m.tavolozza
    nuovo.voxel = {k: v for k, v in m.voxel.items() if k[1] < m.pivot[1]}
    return nuovo


def data_png(img):
    return "data:image/png;base64," + base64.b64encode(png(img)).decode("ascii")


# ---------------------------------------------------------------- la tavola (pagina base)

SOCKET_TESTA = {"occhio_sx": (2, 4, 4), "occhio_dx": (-2, 4, 4), "naso": (0, 2, 4), "bocca": (0, 0, 4),
                "orecchio_sx": (4, 3, 0), "orecchio_dx": (-4, 3, 0)}
SOCKET_MUSO = dict(SOCKET_TESTA, naso=(0, 3, 4), bocca=(0, 0, 6), orecchio_sx=(4, 4, 0), orecchio_dx=(-4, 4, 0))
SOCKET_CRESTA = dict(SOCKET_TESTA, orecchio_sx=(5, 2, 0), orecchio_dx=(-5, 2, 0), naso=(0, 2, 4))

TESTE_COMPOSTE = [
    ("umano", "base_head", SOCKET_TESTA, ["mod_occhio_chiaro", "mod_naso_piccolo", "mod_bocca_chiusa",
                                          "mod_orecchio_umano"], None),
    ("goblin", "mod_testa_muso", SOCKET_MUSO, ["mod_occhio_giallo", "mod_naso_uncino", "mod_bocca_zanne_su",
                                               "mod_orecchio_punta"], "verde"),
    ("elfo", "mod_testa_guance", SOCKET_TESTA, ["mod_occhio_verde", "mod_naso_croce", "mod_bocca_zanne_giu",
                                                "mod_orecchio_lungo"], None),
    ("bestia", "mod_testa_cresta", SOCKET_CRESTA, ["mod_occhio_orbita", "mod_naso_suino", "mod_bocca_zanne_su",
                                                   "mod_orecchio_tondo"], "bruno"),
]
TINTE = {"verde": {"#a5857f": "#789550", "#997c76": "#708b4a", "#b18e88": "#809f56", "#7a5d5c": "#5b3e40"},
         "bruno": {"#a5857f": "#765240", "#997c76": "#6e4c3c", "#b18e88": "#7e5844", "#7a5d5c": "#5b3e40"}}


def testa_composta(testa, socket, moduli, tinta):
    from anteprima_voxt import ritingi
    mt = Montaggio("testa")
    mt.parti.append(("head", leggi(CARTELLA_VOXEL / f"{testa}.voxt"), (0, 0, 0), None))
    tipi = ["occhio", "naso", "bocca", "orecchio"]
    for tipo, file in zip(tipi, moduli):
        m = leggi(CARTELLA_VOXEL / f"{file}.voxt")
        if tipo in ("occhio", "orecchio"):
            mt.parti.append((f"head.{tipo}_sx", m, socket[f"{tipo}_sx"], "head"))
            mt.parti.append((f"head.{tipo}_dx", specchia(m), socket[f"{tipo}_dx"], "head"))
        else:
            mt.parti.append((f"head.{tipo}", m, socket[tipo], "head"))
    if tinta:
        mt.parti = [(n, ritingi(m, TINTE[tinta]), p, pa) for n, m, p, pa in mt.parti]
    return mt


def solo(file, specchio_a=None):
    mt = Montaggio("modulo")
    m = leggi(CARTELLA_VOXEL / f"{file}.voxt")
    mt.parti.append(("m", m, (0, 0, 0), None))
    if specchio_a is not None:
        mt.parti.append(("m2", specchia(m), specchio_a, None))
    return mt


def figure_tavola():
    """Le immagini della tavola: (chiave, didascalia, data URI, larghezza, altezza) per riquadro."""
    base = leggi_montaggio(MONTAGGI / "base.montaggio")
    riquadri = {}

    richieste = {}

    def aggiungi(riq, chiave, dida, mt, yaw=25, pitch=18, px=11.0, ombra=False, posa=None):
        richieste.setdefault(riq, []).append((chiave, dida, mt, yaw, pitch, px, ombra, posa))

    pose = dict(base.pose)
    aggiungi("base", "base", "modello base in falcata", base, 25, 16, 14.5, ombra=True, posa=pose["falcata"])
    aggiungi("neutra", "neutra", "modello base in posa neutra", base, 25, 16, 14.5, ombra=True)
    for f in ("base_head", "mod_testa_guance", "mod_testa_muso", "mod_testa_cresta"):
        aggiungi("teste", f, f, solo(f), px=10.0)
    for f in ("mod_orecchio_punta", "mod_orecchio_umano", "mod_orecchio_lungo", "mod_orecchio_tondo"):
        aggiungi("orecchie", f, f, solo(f, (-2, 0, 0) if f == "mod_orecchio_punta" else None), yaw=20,
                 pitch=12, px=11.0)
    for f in ("mod_bocca_chiusa", "mod_bocca_zanne_giu", "mod_bocca_zanne_su", "mod_bocca_ghigno",
              "mod_bocca_lingua", "mod_bocca_mento"):
        aggiungi("bocche", f, f, solo(f), yaw=20, pitch=16, px=12.0)
    for f in ("mod_naso_piccolo", "mod_naso_croce", "mod_naso_suino", "mod_naso_uncino"):
        aggiungi("nasi", f, f, solo(f), yaw=28, pitch=14, px=12.0)
    for f in ("mod_occhio_chiaro", "mod_occhio_giallo", "mod_occhio_verde", "mod_occhio_orbita"):
        aggiungi("occhi", f, f, solo(f, (-4, 0, 0)), yaw=0, pitch=0, px=13.0)
    for nome, testa, sock, mods, tinta in TESTE_COMPOSTE:
        aggiungi("composte", nome, nome, testa_composta(testa, sock, mods, tinta), yaw=25, pitch=14, px=6.5)
    busto = ["torso", "upper_arm_l", "upper_arm_r", "pelvis"]
    for chiave, mods in (("busto", []), ("cinghia", [("torso", "mod_busto_cinghia", (0, 0, 0), False)]),
                         ("fasce", [("torso", "mod_busto_fasce", (0, 0, 0), False)]),
                         ("cinghia e fasce", [("torso", "mod_busto_cinghia", (0, 0, 0), False),
                                              ("torso", "mod_busto_fasce", (0, 0, 0), False)])):
        mt = sotto_montaggio(base, ["pelvis", "torso", "upper_arm_l", "upper_arm_r"], mods)
        mt.neutra = {}
        aggiungi("busti", chiave, chiave, mt, yaw=25, pitch=16, px=8.0)
    braccio = ["upper_arm_l", "forearm_l", "hand_l"]
    for chiave, mods in (("braccio", []), ("cinghie", [("upper_arm_l", "mod_braccio_cinghie", (0, 0, 0), False)]),
                         ("bende", [("forearm_l", "mod_avambraccio_bende", (0, 0, 0), False)]),
                         ("cinghie e bende", [("upper_arm_l", "mod_braccio_cinghie", (0, 0, 0), False),
                                              ("forearm_l", "mod_avambraccio_bende", (0, 0, 0), False)])):
        mt = sotto_montaggio(base, braccio, mods)
        mt.neutra = {"upper_arm_l": (0, 0, -14), "forearm_l": base.neutra.get("forearm_l", (0, 0, 0))}
        _, m, pos, padre = mt.parti[0]  # la tessera del braccio senza la sfera della spalla sopra il pivot
        mt.parti[0] = ("upper_arm_l", senza_sopra(m), pos, padre)
        aggiungi("braccia", chiave, chiave, mt, yaw=25, pitch=16, px=8.0)
    gamba = ["thigh_l", "shin_l", "foot_l"]
    for chiave, mods in (("gamba", []), ("fascia", [("thigh_l", "mod_coscia_fascia", (0, 0, 0), False)]),
                         ("braghe", [("thigh_l", "mod_coscia_braghe", (0, 0, 0), False)]),
                         ("braghe e bende", [("thigh_l", "mod_coscia_braghe", (0, 0, 0), False),
                                             ("shin_l", "mod_stinco_bende", (0, 0, 0), False)])):
        mt = sotto_montaggio(base, gamba, mods)
        mt.neutra = {}
        _, m, pos, padre = mt.parti[0]  # la tessera della gamba senza la sfera dell'anca sopra il pivot
        mt.parti[0] = ("thigh_l", senza_sopra(m), pos, padre)
        aggiungi("gambe", chiave, chiave, mt, yaw=25, pitch=16, px=8.0)
    # ogni riquadro alla scala più grande che entra nel suo spazio dell'impaginato (§ IMPAGINATO)
    for riq, lista in richieste.items():
        fattore = 1.0
        for _ in range(5):
            imgs = [figura_montaggio(mt, yaw, pitch, px * fattore, ombra=ombra, posa=posa)[0]
                    for _, _, mt, yaw, pitch, px, ombra, posa in lista]
            if riq not in IMPAGINATO:
                break
            _, _, _, w, h = IMPAGINATO[riq]
            file = FILE_RIQUADRO.get(riq, 1)
            per_fila = -(-len(imgs) // file)
            fila = [imgs[i:i + per_fila] for i in range(0, len(imgs), per_fila)]
            largo = max(sum(im.w for im in f) + 12 * (len(f) - 1) for f in fila)
            alto = sum(max(im.h for im in f) + 18 for f in fila) + 6 * (len(fila) - 1)
            f = min((w - 48) / largo, (h - 66) / alto)
            if 0.93 <= f <= 1.0 or (f > 1 and fattore >= 2.0):
                break
            fattore = min(2.0, fattore * f * 0.97)  # anche ingrandite, come nel riferimento
        for (chiave, dida, *_), img in zip(lista, imgs):
            riquadri.setdefault(riq, []).append((chiave, dida, data_png(img), img.w, img.h))
        print(f"  {riq}: {len(imgs)} figure, scala {fattore:.2f}", flush=True)
        SCALE[riq] = fattore * lista[0][5]
    return riquadri


SCALE = {}  # riquadro -> pixel per voxel usati


FILE_RIQUADRO = {"bocche": 2, "orecchie": 2}


def tavolozza_usata():
    viste, out = set(), []
    for f in sorted(CARTELLA_VOXEL.glob("*.voxt")):
        for s, (c, n) in leggi(f).tavolozza.items():
            if s not in viste:
                viste.add(s)
                out.append((s, c, n))
    return out


# impaginato del riferimento (1536 × 1024): riquadro -> (titolo, x, y, larghezza, altezza)
IMPAGINATO = {
    "teste": ("Forme di testa", 448, 35, 555, 240),
    "orecchie": ("Orecchie", 1022, 35, 485, 253),
    "bocche": ("Bocche", 448, 300, 555, 218),
    "nasi": ("Nasi", 1022, 310, 485, 160),
    "occhi": ("Occhi", 448, 545, 560, 130),
    "composte": ("Teste composte", 1030, 490, 477, 190),
    "busti": ("Busto", 30, 733, 516, 227),
    "braccia": ("Braccia", 567, 733, 388, 235),
    "gambe": ("Gambe", 975, 733, 367, 235),
}

STILE = """
body{margin:0;background:#22222b;color:#d6d2d8;font-family:system-ui,'Segoe UI',sans-serif}
main{padding:24px}
h1{font-size:20px;font-weight:600;margin:0 0 6px}
h2{font-size:16px;font-weight:600;margin:28px 0 10px;color:#cfcad2}
p{max-width:1100px;font-size:13px;line-height:1.5;color:#b9b4bd;margin:6px 0}
.confronto{display:flex;gap:16px;align-items:flex-start}
.confronto figure{margin:0}
.confronto figcaption{font-size:13px;color:#a9a4ad;margin-top:6px}
.rif{display:block;width:740px;height:493px;border:1px solid #3a3a48}
.mini{width:740px;height:493px;overflow:hidden;border:1px solid #3a3a48;position:relative}
.mini .tavola{transform:scale(.48177);transform-origin:0 0;position:absolute;left:0;top:0}
.tavola{position:relative;width:1536px;height:1024px;background:#22222b}
.riq{position:absolute;border:2px solid #343543;border-radius:10px;box-sizing:border-box;padding:16px 20px 10px}
.riq h3,.titolo-base{margin:0 0 6px;font-size:22px;font-weight:500;letter-spacing:1px;color:#c9c5cc}
.riq h3 small{font-size:11px;color:#77737e;letter-spacing:0;margin-left:6px}
.ingrandito{display:flex;gap:28px;align-items:flex-end}
.ingrandito figure{margin:0}
.ingrandito figcaption{font-size:13px;color:#a9a4ad;margin-top:6px}
.titolo-base{position:absolute;left:150px;top:30px}
.fila{display:flex;flex-wrap:wrap;align-items:center;justify-content:space-around;gap:6px 12px}
.fila.due{display:grid;justify-items:center}
.fig{display:block;background-repeat:no-repeat;background-size:100% 100%}
.cella{display:flex;flex-direction:column;align-items:center}
.cella span{font-size:11px;color:#8d8894;margin-top:2px}
.base{position:absolute;left:40px;top:80px}
.pal{display:grid;grid-template-columns:repeat(4,26px);gap:6px}
.pal i{display:block;width:26px;height:26px;border-radius:2px}
table{border-collapse:collapse;font-size:13px}
td,th{padding:3px 10px;border-bottom:1px solid #34343f;text-align:left}
"""


def html_base(uscita: Path):
    riquadri = figure_tavola()
    e = html.escape
    css, classi = [STILE], {}
    for riq, figure in riquadri.items():
        for i, (chiave, dida, uri, w, h) in enumerate(figure):
            cl = f"f-{riq}-{i}"
            css.append(f".{cl}{{background-image:url({uri});width:{w}px;height:{h}px}}")
            classi[(riq, i)] = cl

    def cella(riq, i, chiave):
        dida = riquadri[riq][i][1]
        return (f'<div class="cella"><div class="fig {classi[(riq, i)]}" role="img" aria-label="{e(dida)}"></div>'
                f"<span>{e(chiave)}</span></div>")

    def tavola():
        out = ['<div class="tavola">', '<div class="titolo-base">Modello base</div>',
               f'<div class="base">{cella("base", 0, "base_*.voxt, in falcata")}</div>']
        for riq, (titolo, x, y, w, h) in IMPAGINATO.items():
            out.append(f'<div class="riq" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px">'
                       f'<h3>{e(titolo)} <small>{SCALE[riq]:.0f} px/voxel</small></h3>' + (f'<div class="fila due" style="grid-template-columns:repeat('
                       f'{-(-len(riquadri[riq]) // 2)},1fr)">' if FILE_RIQUADRO.get(riq) == 2 else '<div class="fila">'))
            out += [cella(riq, i, f[0]) for i, f in enumerate(riquadri[riq])]
            out.append("</div></div>")
        out.append('<div class="riq" style="left:1363px;top:733px;width:144px;height:235px">'
                   '<h3>Tavolozza</h3><div class="pal">')
        for s, c, n in tavolozza_usata():
            out.append(f'<i style="background:{c}" title="{e(s)} {c} {e(n)}"></i>')
        out.append("</div></div></div>")
        return "\n".join(out)

    rif = "data:image/webp;base64," + base64.b64encode(RIFERIMENTO.read_bytes()).decode("ascii")
    css.append(f".rifimg{{background-image:url({rif});background-repeat:no-repeat}}")
    # confronto ingrandito: il «Base Model» del riferimento (x 20-440, y 90-710 su 1536 × 1024) e il nostro,
    # alla stessa altezza
    H = 600
    k = H / 620
    ritaglio = (f'<div class="rifimg" role="img" aria-label="Riferimento, Base Model" style="width:{420 * k:.0f}px;'
                f'height:{H}px;background-size:{1536 * k:.0f}px auto;background-position:-{20 * k:.0f}px '
                f'-{90 * k:.0f}px"></div>')

    def alla_stessa_altezza(riq, dida):
        _, _, _, w, h = riquadri[riq][0]
        return (f'<div class="fig {classi[(riq, 0)]}" role="img" aria-label="{e(dida)}" '
                f'style="width:{w * H / h:.0f}px;height:{H}px"></div>')
    corpo = [
        "<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
        "<title>Modello base e moduli, stile 1.3</title>", "<style>" + "\n".join(css) + "</style></head><body><main>",
        "<h1>Modello base e moduli: stile 1.3, personaggi a 1/16 m</h1>",
        "<p>In cima, il riferimento (" + e(relativo(RIFERIMENTO)) + ") accanto alla nostra tavola, nello stesso "
        "impaginato; sotto, la tavola a grandezza piena. Resa senza contorni: i colori sono quelli dei file .voxt "
        "(la scacchiera morbida è nei file), la luce dall'alto, le ombre fredde e l'occlusione ai bordi imitano "
        "il motore (docs/STILE-VOXEL.md §8). Il base è a 14,5 pixel per voxel, in falcata come il manichino del "
        "riferimento; ogni riquadro è alla scala più grande che entra nel suo spazio (i moduli sono quindi "
        "ingranditi rispetto al base, come nel riferimento: i pixel per voxel sono accanto al titolo), la stessa "
        "per tutte le sue figure. Occhi e orecchie sono in coppia, il destro a specchio.</p>",
        '<div class="confronto"><figure><div class="rif rifimg" role="img" aria-label="Riferimento: modello '
        'base e tavole dei moduli" style="background-size:100% 100%"></div><figcaption>Riferimento</figcaption>'
        '</figure>',
        '<figure><div class="mini">' + tavola() + "</div><figcaption>Il nostro render (stessa tavola, ridotta)"
        "</figcaption></figure></div>",
        "<h2>Confronto ingrandito: il modello base</h2><p>Il «Base Model» del riferimento ritagliato e il nostro, "
        "alla stessa altezza e tutti alti 600 px: a sinistra il riferimento, al "
        "centro il nostro nella stessa posa in falcata, a destra la nostra posa neutra.</p>"
        f'<div class="ingrandito"><figure>{ritaglio}<figcaption>Riferimento</figcaption></figure>'
        f'<figure>{alla_stessa_altezza("base", "il nostro modello base in falcata")}<figcaption>Il nostro, in '
        'falcata</figcaption></figure>'
        f'<figure>{alla_stessa_altezza("neutra", "il nostro modello base in posa neutra")}<figcaption>Il nostro, '
        'posa neutra</figcaption></figure></div>',
        "<h2>La tavola a grandezza piena</h2>", tavola(),
        "<h2>File</h2><p>Modello base: gioco/asset/voxel/base_*.voxt, montaggio prova/montaggi/base.montaggio. "
        "Moduli: gioco/asset/voxel/mod_*.voxt, ognuno un nodo figlio dell'osso sul suo socket. Teste composte: "
        "umano e elfo sulla pelle del base, goblin ritinto di verde e bestia di bruno con la tinta del montaggio. "
        "Generati da prova/genera_base.py; questa pagina da prova/tavola_voxt.py.</p>",
        "</main></body></html>"]
    uscita.write_text("\n".join(corpo) + "\n", encoding="utf-8", newline="\n")
    print(f"scritta {relativo(uscita)}: {uscita.stat().st_size // 1024} KB")


# ---------------------------------------------------------------- pagina del corpo (template delle misure)

def quota(mappa, p0, p1, testo, lato=(0, 0), colore="#c9c5cc"):
    """Una quota come nel template: la linea fra due punti del mondo, le stanghette e il numero."""
    (ax, ay), (bx, by) = mappa(p0), mappa(p1)
    ax, ay, bx, by = ax + lato[0], ay + lato[1], bx + lato[0], by + lato[1]
    lx, ly = bx - ax, by - ay
    n = math.hypot(lx, ly) or 1
    nx, ny = -ly / n * 6, lx / n * 6
    mx, my = (ax + bx) / 2, (ay + by) / 2
    return (f'<line x1="{ax:.1f}" y1="{ay:.1f}" x2="{bx:.1f}" y2="{by:.1f}" stroke="{colore}" stroke-width="1.5"/>'
            f'<line x1="{ax - nx:.1f}" y1="{ay - ny:.1f}" x2="{ax + nx:.1f}" y2="{ay + ny:.1f}" stroke="{colore}" '
            f'stroke-width="1.5"/><line x1="{bx - nx:.1f}" y1="{by - ny:.1f}" x2="{bx + nx:.1f}" y2="{by + ny:.1f}" '
            f'stroke="{colore}" stroke-width="1.5"/>'
            f'<rect x="{mx - 4 - 7 * len(testo) / 2:.1f}" y="{my - 11:.1f}" width="{8 + 7 * len(testo):.1f}" '
            f'height="20" fill="#22222b"/><text x="{mx:.1f}" y="{my + 5:.1f}" text-anchor="middle" '
            f'font-size="15" fill="{colore}">{html.escape(testo)}</text>')


def figura_quotata(mt, yaw, pitch, px, quote=(), posa=None, ombra=True, margine=2.5):
    gruppi = gruppi_parti(mt, posa)
    occupato = {}
    for g, (vox, M, t) in enumerate(gruppi):
        for (x, y, z) in vox:
            w = applica(M, (x + .5, y + .5, z + .5))
            occupato[(math.floor(w[0] + t[0]), math.floor(w[1] + t[1]), math.floor(w[2] + t[2]))] = g
    img, mappa = rendi(gruppi, lucenti_di(mt.parti), yaw, pitch, px, margine=margine, ombra=ombra,
                       occupato=occupato)
    svg = "".join(quota(mappa, *q) for q in quote)
    return img, svg


# impaginato del template (1536 × 1024): riquadro -> (titolo, x, y, larghezza, altezza)
IMPAGINATO_CORPO = {
    "panoramica": ("Panoramica del corpo", 20, 138, 425, 855),
    "testa": ("Testa", 458, 148, 238, 258),
    "viste": ("Posa neutra, fronte e fianco", 710, 148, 805, 258),
    "busto": ("Busto", 458, 423, 250, 330),
    "braccia": ("Braccia", 723, 423, 412, 330),
    "gambe": ("Gambe", 1150, 423, 365, 330),
    "misure": ("Misure: template × 2 = voxel nostri", 458, 768, 1057, 225),
}

MISURE_CORPO = [  # parte, template (blocchi, come scritto), voxel nostri
    ("Altezza", "18 (≈ 1,8 m)", "36 (1,69 m in scena a 0,75)"),
    ("Testa", "4 × 4 × 4", "8 × 8 × 8"),
    ("Busto (bacino, vita, petto)", "5 alto, 4 largo", "11 alto (17 → 28) a strati: bacino 10, vita 6, addome 8, petto 10 × 5, collo 1"),
    ("Braccio · avambraccio · mano", "4×2×2 · 4×2×2 · 2×2×2", "3×6×3 · 3×5×3 (polso 4×2×4) · 4×3×4 (gomito 21, dita a 13)"),
    ("Coscia · gamba · piede", "4×2×2 · 4×2×2 · 2×3×3", "3×7×3 · 3×7×3 (ginocchio 4×2×4) · 3×3×5 (anca 17, ginocchio 10)"),
    ("Larghezza", "6 (scritto) · ~8 con le braccia (contato)", "16 con le braccia (petto 10), 7 le gambe (1 fra le due)"),
]


def html_corpo(uscita: Path):
    e = html.escape
    base = leggi_montaggio(MONTAGGI / "base.montaggio")
    pose = dict(base.pose)
    css, figure = [STILE + CSS_CORPO], {}

    def metti(chiave, img, svg, dida, scala=1.0):
        w, h = img.w * scala, img.h * scala
        css.append(f".c-{chiave}{{background-image:url({data_png(img)});width:{w:.0f}px;height:{h:.0f}px}}")
        figure[chiave] = (img.w, img.h, scala)
        sv = (f'<svg viewBox="0 0 {img.w} {img.h}" width="{w:.0f}" height="{h:.0f}" aria-hidden="true">{svg}</svg>'
              if svg else "")
        return (f'<div class="cella"><div class="fig c-{chiave} q" role="img" aria-label="{e(dida)}">{sv}</div>'
                f"<span>{e(dida)}</span></div>")

    # la panoramica in falcata, con le quote di altezza e larghezza (punti del mondo, suolo a y 0)
    img, svg = figura_quotata(base, 15, 12, 13.5, posa=pose["falcata"], margine=4.0, quote=[
        ((-11, 0, 0), (-11, 36, 0), "36", (0, 0)),
        ((-8, -0.2, 5), (8, -0.2, 5), "16 con le braccia", (0, 26)),
        ((11, 28, -4), (11, 36, -4), "8", (0, 0)),
        ((11, 17, -4), (11, 28, -4), "11", (0, 0)),
        ((11, 0, -4), (11, 17, -4), "17", (0, 0))])
    panoramica = metti("panoramica", img, svg, "base_*.voxt in falcata (vista del template)")
    print("  panoramica", flush=True)
    testa = solo("base_head")
    img, svg = figura_quotata(testa, 25, 18, 14.0, margine=2.5, quote=[
        ((-4, 0, 4), (-4, 8, 4), "8", (-14, 0)), ((-4, 0, 4), (4, 0, 4), "8", (0, 14)),
        ((4, 0, 4), (4, 0, -4), "8", (10, 6))])
    c_testa = metti("testa", img, svg, "base_head 8 × 8 × 8")
    viste = []
    for chiave, yaw, pitch, dida in (("neutra", 15, 12, "posa neutra"), ("fronte", 0, 0, "fronte"),
                                     ("fianco", 90, 0, "fianco sinistro")):
        img, svg = figura_quotata(base, yaw, pitch, 5.2, margine=1.5,
                                  quote=[((-9, 0, 0), (-9, 36, 0), "36", (0, 0))] if chiave == "fronte" else [])
        viste.append(metti(chiave, img, svg, dida))
    busto = sotto_montaggio(base, ["pelvis", "torso"])
    busto.neutra = {}
    img, svg = figura_quotata(busto, 25, 16, 13.0, margine=2.5, quote=[
        ((-6, 0, 0), (-6, 11, 0), "11", (-16, 0)), ((-5, 11, -2), (5, 11, -2), "10", (0, -16))])
    c_busto = metti("busto", img, svg, "pelvis + torso")
    braccia, gambe = [], []
    for f, dida in (("base_upper_arm", "braccio 3×6×3"), ("base_forearm", "avambraccio 3×5×3 e polso"),
                    ("base_hand", "mano 4×3×4")):
        img, svg = figura_quotata(solo(f), 25, 16, 12.5, margine=1.2, ombra=False)
        braccia.append(metti(f, img, svg, dida))
    for f, dida in (("base_thigh", "coscia 3×7×3"), ("base_shin", "gamba 3×7×3 e ginocchio"), ("base_foot", "piede 3×3×5")):
        img, svg = figura_quotata(solo(f), 25, 16, 11.0, margine=1.2, ombra=False)
        gambe.append(metti(f, img, svg, dida))
    print("  parti", flush=True)

    righe = "".join(f"<tr><td>{e(a)}</td><td>{e(b)}</td><td>{e(c)}</td></tr>" for a, b, c in MISURE_CORPO)
    contenuti = {
        "panoramica": panoramica, "testa": c_testa, "viste": '<div class="fila">' + "".join(viste) + "</div>",
        "busto": c_busto, "braccia": '<div class="fila">' + "".join(braccia) + "</div>",
        "gambe": '<div class="fila">' + "".join(gambe) + "</div>",
        "misure": "<table><tr><th>parte</th><th>template (blocchi)</th><th>base 1.3 (voxel a 1/16 m)</th></tr>"
                  + righe + "</table>"}

    def tavola():
        out = ['<div class="tavola">', '<div class="testata"><b>Modello base 1.3</b><span>Corpo: misure e parti'
               '</span><i>1 voxel = 1/16 m · 1 blocco del template = 2 voxel<br>base alto 36 = 4,5 teste · arti 3 × 3</i></div>']
        for riq, (titolo, x, y, w, h) in IMPAGINATO_CORPO.items():
            out.append(f'<div class="riq corpo" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px">'
                       f"<h3>{e(titolo)}</h3>{contenuti[riq]}</div>")
        out.append("</div>")
        return "\n".join(out)

    def uri(p):
        return "data:image/webp;base64," + base64.b64encode(p.read_bytes()).decode("ascii")
    css.append(f".tplimg{{background-image:url({uri(TEMPLATE)});background-repeat:no-repeat}}")
    css.append(f".rifimg{{background-image:url({uri(RIFERIMENTO)});background-repeat:no-repeat}}")
    H = 600

    def ritaglio(classe, x0, y0, w, h, dida):
        k = H / h
        return (f'<div class="{classe}" role="img" aria-label="{e(dida)}" style="width:{w * k:.0f}px;height:{H}px;'
                f'background-size:{1536 * k:.0f}px auto;background-position:-{x0 * k:.0f}px -{y0 * k:.0f}px"></div>')

    grandi = []
    for chiave, posa in (("g-falcata", pose["falcata"]), ("g-neutra", None)):
        img, _ = figura_quotata(base, 15, 12, 15.0, posa=posa, margine=1.0)
        k = H / img.h
        css.append(f".{chiave}{{background-image:url({data_png(img)});width:{img.w * k:.0f}px;height:{H}px}}")
        grandi.append(chiave)
    corpo = [
        "<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
        "<title>Modello base 1.3: il corpo</title>", "<style>" + "\n".join(css) + "</style></head><body><main>",
        "<h1>Modello base 1.3: il corpo, dal «Voxel Character Template»</h1>",
        "<p>In cima, il template delle misure (" + e(relativo(TEMPLATE)) + ") accanto alla nostra tavola del corpo, "
        "nello stesso impaginato; 1 blocco del template = 2 voxel nostri (1/16 m). In questo giro solo il corpo: i "
        "moduli (testa, viso, accessori) si rifanno dopo. Resa senza contorni, luce morbida dall'alto, occlusione ai "
        "bordi, come il motore (docs/STILE-VOXEL.md §8).</p>",
        '<div class="confronto"><figure><div class="rif tplimg" role="img" aria-label="Template delle misure" '
        'style="background-size:100% 100%"></div><figcaption>Template (riferimento principale delle misure)'
        '</figcaption></figure>',
        '<figure><div class="mini">' + tavola() + "</div><figcaption>Il nostro corpo (stessa tavola, ridotta)"
        "</figcaption></figure></div>",
        "<h2>Confronto ingrandito: il corpo intero alla stessa altezza</h2><p>Da sinistra: il «Full Body "
        "Overview» del template, il «Base Model» del primo riferimento, il nostro in falcata e in posa neutra, "
        "tutti alti 600 px dalla cima della testa al suolo (le nostre con un margine di 1 voxel).</p>",
        '<div class="ingrandito">'
        f'<figure>{ritaglio("tplimg", 108, 225, 330, 565, "Template, Full Body Overview")}<figcaption>Template'
        '</figcaption></figure>'
        f'<figure>{ritaglio("rifimg", 20, 90, 420, 620, "Primo riferimento, Base Model")}<figcaption>Primo '
        'riferimento</figcaption></figure>'
        f'<figure><div class="fig g-falcata" role="img" aria-label="Il nostro in falcata"></div><figcaption>Il '
        'nostro, in falcata</figcaption></figure>'
        f'<figure><div class="fig g-neutra" role="img" aria-label="Il nostro in posa neutra"></div><figcaption>'
        'Il nostro, posa neutra</figcaption></figure></div>',
        "<h2>La tavola a grandezza piena</h2>", tavola(),
        "<h2>File</h2><p>gioco/asset/voxel/base_*.voxt (generati da prova/genera_base.py), montaggio "
        "prova/montaggi/base.montaggio; questa pagina da prova/tavola_voxt.py. Le pose di prova e la sagoma con "
        "tutte le quote sono in voxel-moduli.html.</p>",
        "</main></body></html>"]
    uscita.write_text("\n".join(corpo) + "\n", encoding="utf-8", newline="\n")
    print(f"scritta {relativo(uscita)}: {uscita.stat().st_size // 1024} KB")


CSS_CORPO = """
.testata{position:absolute;left:20px;top:18px;width:1496px;height:105px;border:2px solid #343543;
border-radius:10px;box-sizing:border-box;padding:14px 24px;display:flex;flex-direction:column}
.testata b{font-size:40px;font-weight:700;color:#e4e0e6;letter-spacing:1px}
.testata span{font-size:22px;color:#b9b4bd}
.testata i{position:absolute;right:20px;top:18px;font-style:normal;font-size:16px;color:#d6d2d8;
border:2px solid #343543;border-radius:8px;padding:8px 14px;line-height:1.6}
.riq.corpo{display:flex;flex-direction:column;overflow:hidden}
.riq.corpo .fila{flex:1;align-items:flex-end}
.riq.corpo>.cella{flex:1;justify-content:center}
.q{position:relative}
.q svg{position:absolute;left:0;top:0;overflow:visible}
.riq.corpo table{font-size:14px;margin-top:4px}
.riq.corpo td,.riq.corpo th{padding:4px 14px}
"""


# ---------------------------------------------------------------- pagina delle pose e delle combinazioni

def html_pose(uscita: Path):
    e = html.escape
    base = leggi_montaggio(MONTAGGI / "base.montaggio")
    blocchi = []

    def fig(img, dida, extra=""):
        return (f'<figure style="margin:0;position:relative"><img src="{data_png(img)}" alt="{e(dida)}" '
                f'width="{img.w}" height="{img.h}" style="display:block">{extra}'
                f'<figcaption style="font-size:12px;color:#a9a4ad;max-width:{max(img.w, 160)}px">{e(dida)}'
                "</figcaption></figure>")

    # sagoma frontale con le quote
    px = 12.0
    img, mappa = figura_montaggio(base, 0, 0, px, ombra=False, cornice=(-13, 13, -1.5, 37.5))
    mondo_mano = gruppi_parti(base)[[n for n, *_ in base.parti].index("hand_l")]
    vox, M, t = mondo_mano
    punta = min(applica(M, (x + a, y, z + c))[1] + t[1] for (x, y, z) in vox for a in (0, 1) for c in (0, 1))
    linee = []
    for etichetta, y in base.quote + [("punta delle dita", punta)]:
        _, py = mappa((0, y, 0))
        colore = "#e39a45" if etichetta.startswith("punta") else "#6b6a7d"
        linee.append(f'<line x1="0" x2="{img.w}" y1="{py:.1f}" y2="{py:.1f}" stroke="{colore}" stroke-width="1" '
                     f'stroke-dasharray="4 3"/><text x="{img.w - 4}" y="{py - 3:.1f}" text-anchor="end" '
                     f'font-size="11" fill="{colore}">{e(etichetta)} {y:.1f}</text>')
    svg = (f'<svg width="{img.w}" height="{img.h}" viewBox="0 0 {img.w} {img.h}" '
           f'style="position:absolute;left:0;top:0" aria-hidden="true">{"".join(linee)}</svg>')
    blocchi.append("<h2>Sagoma frontale e quote</h2><p>Di fronte, proiezione ortogonale, posa neutra; quote in "
                   "voxel dal suolo (1 voxel = 1/16 m); in arancio la punta delle dita misurata dal modello.</p>"
                   '<div style="display:flex;gap:18px;align-items:flex-end">' +
                   fig(img, "fronte, con le quote", svg))
    for yaw, dida in ((90, "lato, dal suo fianco sinistro"), (180, "dietro")):
        im, _ = figura_montaggio(base, yaw, 0, px, ombra=False, cornice=(-13, 13, -1.5, 37.5))
        blocchi.append(fig(im, dida))
    blocchi.append("</div>")
    print("  sagoma", flush=True)

    blocchi.append("<h2>Pose di prova delle giunture</h2><div style=\"display:flex;gap:18px;flex-wrap:wrap\">")
    for nome, rot in base.pose:
        im, _ = figura_montaggio(base, 25, 16, 9.0, posa=rot)
        dida = nome.replace("_", " ") + ": " + "; ".join(f"{p} {' '.join(f'{a:g}' for a in r)}"
                                                          for p, r in rot.items())
        blocchi.append(fig(im, dida))
        print(f"  posa {nome}", flush=True)
    blocchi.append("</div>")

    for f in ("umano", "goblin_base"):
        mt = leggi_montaggio(MONTAGGI / f"{f}.montaggio")
        blocchi.append(f"<h2>Combinazione: {e(mt.nome)}</h2><p>Montaggio prova/montaggi/{e(f)}.montaggio: "
                       "ogni modulo è un nodo figlio dell'osso, sul suo socket.</p>"
                       '<div style="display:flex;gap:18px;flex-wrap:wrap;align-items:flex-end">')
        for yaw, pitch, px_, dida in ((25, 16, 11.0, "tre quarti"), (0, 0, 7.0, "fronte"), (205, 16, 7.0, "dietro")):
            im, _ = figura_montaggio(mt, yaw, pitch, px_)
            blocchi.append(fig(im, dida))
        blocchi.append("</div>")
        print(f"  combinazione {f}", flush=True)

    righe = "".join(f"<tr><td>{e(n)}</td><td>{e(pa or '—')}</td><td>{e(relativo(m.file))}</td>"
                    f"<td>{'×'.join(map(str, m.dimensioni))}</td><td>{' '.join(map(str, m.pivot))}</td>"
                    f"<td>{' '.join(map(str, p))}</td></tr>" for n, m, p, pa in base.parti)
    corpo = ["<!doctype html>", '<html lang="it"><head><meta charset="utf-8">',
             "<title>Modello base: quote, pose e combinazioni, stile 1.3</title>",
             "<style>" + STILE + "</style></head><body><main>",
             "<h1>Modello base 1.3: quote, pose di prova e combinazioni coi moduli</h1>",
             "<p>Resa come nella tavola (voxel-base.html): niente contorni, luce morbida dall'alto, occlusione ai "
             "bordi; le parti ruotate sono cubi ruotati, come le muoverà il motore.</p>", *blocchi,
             "<h2>Ossa del base</h2><table><tr><th>osso</th><th>padre</th><th>file</th><th>dimensioni</th>"
             f"<th>pivot</th><th>montato a</th></tr>{righe}</table>", "</main></body></html>"]
    uscita.write_text("\n".join(corpo) + "\n", encoding="utf-8", newline="\n")
    print(f"scritta {relativo(uscita)}: {uscita.stat().st_size // 1024} KB")


def main(argv):
    try:
        if len(argv) == 2 and argv[0] == "base":
            html_corpo(Path(argv[1]))
            return 0
        if len(argv) == 2 and argv[0] == "moduli":
            html_base(Path(argv[1]))
            return 0
        if len(argv) == 2 and argv[0] == "pose":
            html_pose(Path(argv[1]))
            return 0
    except ErroreVoxt as ex:
        print(f"ERR {ex}")
        return 1
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
