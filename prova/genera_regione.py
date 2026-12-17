"""La regione della MVP (SNZ-33, T-033): gioco/livelli/regione/regione.livello, disegnata coi pezzi della conca (SNZ-136).

Una valle chiusa dalla montagna, 144 × 144 m dentro la linea delle pareti, divisa da due creste di roccia in tre fasce che si
percorrono a serpentina: dal portale (fascia nord, a ovest) si va a est fino al primo varco, si torna a ovest nella fascia di mezzo
fino al secondo, e si va di nuovo a est nella fascia sud, fino all'ingresso del dungeon, nascosto dietro uno sperone di roccia.

- Fascia nord (z 0-44): il portale, il laghetto con la cascata (primo punto di riferimento), prati e nodi.
- Fascia di mezzo (z 52-92): la torre di guardia in rovina (secondo punto di riferimento), boschetti, nodi.
- Fascia sud (z 100-144): l'accampamento dei goblin dentro la palizzata, con la sua torre; a sud-est lo sperone e, dietro,
  l'ingresso del dungeon nel passaggio della montagna, sotto la vetta più alta (terzo punto di riferimento).

Coordinate di chi disegna: x verso est e z verso sud, in metri dalla linea delle pareti; nel file si contano dall'angolo del luogo,
4 celle più in là (il bordo di roccia). Lo script controlla anche, sulla pianta di ciò che ferma (a mezzo metro), la strada più
corta a piedi dal portale all'ingresso del dungeon e che dal portale l'ingresso non si veda.

    python prova/genera_regione.py
"""
import heapq
import json
import math
import os
import random

from genera_campioni import GIOCO, Livello
from genera_conca_luogo import metti_laghetto, pareti

L = 144                       # il lato dentro la linea delle pareti
CRESTA_1 = (44, 52, 0, 116)   # z da, z a, x da, x a: la cresta fra la fascia nord e quella di mezzo (varco a est)
CRESTA_2 = (92, 100, 28, 144) # la cresta fra la fascia di mezzo e quella sud (varco a ovest)
PORTALE = (6.0, 22.0, 270)    # il pezzo, girato verso est
PASSO = 5.0                   # m/s, player.moveSpeed di parametri_provvisori.json

A, B, C, CORTA = ('montagna_a', 8), ('montagna_b', 8), ('montagna_c', 8), ('montagna_corta', 4)
GIRO = [A, C, B, B, A, C, A, B, C]


def moduli(lungo, r, speciali=()):
    """Moduli che riempiono esattamente `lungo` metri (multiplo di 4): gli speciali, (pezzo, largo, da dove), al loro posto."""
    parti, u = [], 0
    speciali = sorted(speciali, key=lambda s: s[2])
    while u < lungo:
        if speciali and speciali[0][2] == u:
            pezzo, largo, _ = speciali.pop(0)
            parti.append((pezzo, largo))
            u += largo
            continue
        fino = speciali[0][2] if speciali else lungo
        if fino - u == 4 or (fino - u) % 8 == 4 and r.random() < 0.3:
            parti.append(CORTA)
            u += 4
        else:
            parti.append(GIRO[r.randrange(len(GIRO))])
            u += 8
    assert u == lungo, (lungo, u)
    return parti


def scatole(pezzi, pezzo, x, z, gradi, scala=1.0):
    """Le scatole che fermano chi cammina, in pianta, girate al quarto più vicino: (x0, z0, x1, z1, cima, ferma la camera)."""
    voce = pezzi[pezzo]
    if voce.get('blocksWalk', True) is False:
        return []
    camera = voce.get('blocksCamera', True) is not False
    quarto = round(gradi / 90) % 4
    fuori = []
    for x0, y0, z0, x1, y1, z1 in voce.get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
        if y0 * scala >= 1.8:  # sopra la testa: ci si passa sotto
            continue
        angoli = []
        for a, b in ((x0, z0), (x1, z1)):
            a, b = a * scala, b * scala
            for _ in range(quarto):  # Godot attorno a Y: x' = z, z' = −x a 90 gradi
                a, b = b, -a
            angoli.append((a, b))
        (a0, b0), (a1, b1) = angoli
        fuori.append((x + min(a0, a1), z + min(b0, b1), x + max(a0, a1), z + max(b0, b1), y1 * scala, camera))
    return fuori


def regione():
    r = random.Random(33)
    pezzi = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
    os.makedirs(os.path.join(GIOCO, 'livelli', 'regione'), exist_ok=True)
    s = Livello('regione', 'regione', 'regione', (-4, -4, L + 4, L + 4), [
        "La regione della MVP (SNZ-33): una valle chiusa dalla montagna, in tre fasce divise da due creste, da percorrere a serpentina.",
        "Dal portale (fascia nord, a ovest) all'ingresso del dungeon (fascia sud, a est, dietro lo sperone): più di un minuto a piedi.",
        "Punti di riferimento: la cascata col laghetto (nord), la torre in rovina (mezzo), la vetta alta sopra l'ingresso (sud-est).",
        "La scrive prova/genera_regione.py: chi la ritocca a mano riporta il ritocco nello script."], ('ambiente aperto autunno', 'seme 33'))
    s.strati = 10

    # ---- la strada: la linea di mezzo del sentiero, che segue la serpentina -------------------------------------------
    strada = [(9, 22.5), (30, 26), (60, 22), (92, 30), (118, 36), (130, 48), (124, 60), (96, 66), (88, 82), (60, 86), (30, 84), (14, 92), (14, 104),
              (30, 108), (52, 106), (88, 106), (108, 112), (114, 124), (118, 138), (128, 141)]

    def da_strada(x, z):
        meglio = 99
        for (ax, az), (bx, bz) in zip(strada, strada[1:]):
            dx, dz = bx - ax, bz - az
            t = max(0, min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)))
            meglio = min(meglio, math.hypot(x - ax - t * dx, z - az - t * dz))
        return meglio

    # ---- il laghetto e la cascata, come nella conca di prova ----------------------------------------------------------
    acqua = {(i, k) for k in range(0, 8) for i in range(29, 43)} | {(i, k) for k in range(8, 12) for i in range(29, 38)} | {(i, k) for k in range(2, 5) for i in range(27, 29)}
    acqua |= {(i, k) for k in range(0, 5) for i in range(9, 16)}
    metti_laghetto(s, acqua, lambda i, k: k < 0, {(i, k) for i in range(38, 41) for k in range(4, 8)})
    s.copia('pontile', (39.5, 0, 8, 180))
    s.copia('sassi_laghetto', (31.2, 0, 2.2, 20), (41.4, 0, 1.6, 200), (34.4, 0, 12.6, 100), (10.3, 0, 1.4, 70))
    s.copia('canne', *((x, 0, z, g) for x, z, g in (
        (27.9, 2.6, 0), (28.6, 1.9, 130), (29.6, 11.2, 60), (30.5, 11.6, 200), (42.2, 5.8, 300), (41.6, 6.9, 20), (42.3, 0.9, 90), (9.5, 3.9, 0), (15.2, 3.6, 70))))
    s.copia('ninfee', (30.6, 0, 8.4, 0), (33.4, 0, 9.2, 110), (36.6, 0, 4.6, 215))

    # ---- l'accampamento dei goblin, lo sperone, la torre ---------------------------------------------------------------
    campo = (54, 112, 82, 136)            # la palizzata: x da, z da, x a, z a
    porte = {('n', 66), ('n', 67), ('n', 68), ('n', 69), ('o', 122), ('o', 123), ('o', 124), ('o', 125)}
    sperone = (124, 128)                  # l'angolo a nord-ovest dello sperone di 8 × 8 m davanti all'ingresso
    torre = (72, 76)                      # la torre in rovina, fascia di mezzo: l'origine a metà del fronte, che guarda a sud

    for k in range(-4, L + 4):
        for i in range(-4, L + 4):
            if (i, k) in acqua:
                continue
            x, z = i + 0.5, k + 0.5
            d = da_strada(x, z) + r.uniform(-0.4, 0.4)
            nel_campo = campo[0] < x < campo[2] and campo[1] < z < campo[3]
            s.cella('sentiero' if d < 1.1 else 'terreno_terra' if d < 1.8 or nel_campo else 'terreno_erba', i, -1, k)

    # ---- la prima fascia: il bordo, le creste e i loro angoli -----------------------------------------------------------
    nord = moduli(136, r, [('cascata_stretta', 8, 8), A[:1] + (8, 16), ('cascata', 16, 24)])
    pareti(s, nord, lambda u, f: (u, -f), 180, 4)
    pareti(s, moduli(136, r, [('montagna_passaggio', 16, 116)]), lambda u, f: (u, L + f), 0, 4)
    pareti(s, moduli(36, r), lambda u, f: (-f, u), 270, 4)                 # ovest, fascia nord
    pareti(s, moduli(84, r), lambda u, f: (-f, u), 270, 56)                # ovest, fasce di mezzo e sud
    pareti(s, moduli(84, r), lambda u, f: (L + f, u), 90, 4)               # est, fasce nord e di mezzo
    pareti(s, moduli(36, r), lambda u, f: (L + f, u), 90, 104)             # est, fascia sud
    s.copia('montagna_angolo_dentro', (0, 0, 0, 180), (L, 0, 0, 90), (L, 0, L, 0), (0, 0, L, 270))
    za, zb, xa, xb = CRESTA_1
    s.copia('montagna_angolo_dentro', (0, 0, za, 270), (0, 0, zb, 180))
    pareti(s, moduli(xb - 4 - 4, r), lambda u, f: (u, za + f), 0, 4)        # la faccia nord della cresta 1
    pareti(s, moduli(xb - 4 - 4, r), lambda u, f: (u, zb - f), 180, 4)      # la faccia sud
    s.copia('montagna_angolo_fuori', (xb, 0, za, 270), (xb, 0, zb, 180))    # la punta a est
    za, zb, xa, xb = CRESTA_2
    s.copia('montagna_angolo_dentro', (L, 0, za, 0), (L, 0, zb, 90))
    pareti(s, moduli(xb - xa - 8, r), lambda u, f: (u, za + f), 0, xa + 4)
    pareti(s, moduli(xb - xa - 8, r), lambda u, f: (u, zb - f), 180, xa + 4)
    s.copia('montagna_angolo_fuori', (xa, 0, za, 0), (xa, 0, zb, 90))       # la punta a ovest
    a, b = sperone                                                            # lo sperone: quattro punte, una per angolo
    s.copia('montagna_angolo_fuori', (a, 0, b, 0), (a + 8, 0, b, 270), (a + 8, 0, b + 8, 180), (a, 0, b + 8, 90))

    # ---- la seconda fascia e le vette, fuori dalla pianta -----------------------------------------------------------------
    for n_, u in enumerate(range(-4, L + 8, 24)):
        s.copia('crinale_a' if n_ % 2 else 'crinale_b', (u, 0, 0, 180), (L - u, 0, L, 0))
        s.copia('crinale_b' if n_ % 2 else 'crinale_a', (0, 0, L - u, 270), (L, 0, u, 90))
    s.copia('vetta_alta', (128, 0, L, 0))                     # sopra l'ingresso del dungeon: la si vede da tutta la valle
    s.copia('vetta_alta', (0, 0, 70, 270), (52, 0, 0, 180))
    s.copia('vetta_larga', (L, 0, 40, 90), (100, 0, 0, 180), (0, 0, 124, 270), (40, 0, L, 0), (L, 0, 96, 90))

    # ---- il portale, la torre, l'accampamento ---------------------------------------------------------------------------
    s.copia('portale', (PORTALE[0], 0, PORTALE[1], PORTALE[2]))
    s.copia('torre_guardia', (torre[0], 0, torre[1], 0))
    s.copia('massi', (torre[0] - 6, 0, torre[1] + 1.5, 30), (torre[0] + 5.5, 0, torre[1] + 2.5, 200), (torre[0] + 6.2, 0, torre[1] - 4, 110))
    s.copia('frana_media', (torre[0] - 5.5, 0, torre[1] - 6, 90))
    x0, z0, x1, z1 = campo
    for x in range(x0, x1):
        if ('n', x) not in porte:
            s.copia('palizzata', (x + 0.5, 0, z0, 0))
        s.copia('palizzata', (x + 0.5, 0, z1, 0))
    for z in range(z0, z1):
        if ('o', z) not in porte:
            s.copia('palizzata', (x0, 0, z + 0.5, 90))
        s.copia('palizzata', (x1, 0, z + 0.5, 90))
    s.copia('torre_guardia', (74, 0, 124, 180))              # la torre dei goblin, che guarda il fuoco
    s.copia('fuoco_campo', (64, 0, 123, 0))
    s.copia('tenda', (58.5, 0, 117, 90), (58.5, 0, 130, 90), (64, 0, 132.5, 0), (68.5, 0, 116.5, 180))
    s.copia('torcia_palo', (65.2, 0, 112.8, 0), (70.8, 0, 112.8, 0), (55.5, 0, 121, 0))
    s.copia('panca', (61.3, 0, 122.6, 90), (64.6, 0, 120.1, 0))
    s.copia('legna', (68, 0, 129.5, 0))
    s.copia('rastrelliera', (56, 0, 125, 90))

    # ---- gli alberi: al piede della roccia, in cima alla prima fascia e a boschetti, lontano da strada e marcatori ----------
    tenuti = []

    def libero(x, z, largo):
        if not (2.5 < x < L - 2.5 and 2.5 < z < L - 2.5) or da_strada(x, z) < 3.2:
            return False
        if any(za - 2.5 < z < zb + 2.5 and xa - 2.5 < x < xb + 2.5 for za, zb, xa, xb in (CRESTA_1, CRESTA_2)):
            return False
        vietati = [(campo[0] - 3, campo[1] - 3, campo[2] + 3, campo[3] + 3), (sperone[0] - 3, sperone[1] - 3, sperone[0] + 11, sperone[1] + 11),
                   (torre[0] - 8, torre[1] - 12, torre[0] + 8, torre[1] + 5), (24, -1, 46, 15), (6, -1, 18, 8), (0, 16, 14, 30)]
        if any(a < x < c and b < z < d for a, b, c, d in vietati):
            return False
        return all(math.hypot(x - a, z - b) > largo + l for a, b, l in tenuti)

    def pianta(pezzo, quanti, largo, zona):
        messi, prove = 0, 0
        while messi < quanti and prove < 4000:
            prove += 1
            x, z = zona()
            if libero(x, z, largo):
                tenuti.append((x, z, largo))
                s.copia(pezzo, (round(x, 1), 0, round(z, 1), r.randrange(0, 360, 10)))
                messi += 1

    def piede():  # vicino a una parete del bordo
        lato, u = r.randrange(4), r.uniform(4, L - 4)
        d = r.uniform(3, 6)
        return [(u, d), (L - d, u), (u, L - d), (d, u)][lato]

    for x, z in MARCATORI_POSTI:
        tenuti.append((x + 0.5, z + 0.5, 2.0))
    pianta('pino_alto', 26, 2.5, piede)
    pianta('pino_medio', 30, 2.0, piede)
    boschetti = [(56, 30), (88, 14), (122, 20), (36, 64), (104, 82), (130, 72), (8, 132), (96, 128), (40, 138)]
    for n_, (bx, bz) in enumerate(boschetti):
        zona = lambda bx=bx, bz=bz: (bx + r.gauss(0, 4), bz + r.gauss(0, 4))
        pianta(('albero_arancio', 'albero_rosso', 'albero_ocra')[n_ % 3], 3, 2.2, zona)
        pianta('pino', 3, 1.6, zona)
        pianta('cespuglio', 3, 1.2, zona)
    pianta('roccia', 18, 1.8, lambda: (r.uniform(4, L - 4), r.uniform(4, L - 4)))
    pianta('cespuglio', 20, 1.2, lambda: (r.uniform(4, L - 4), r.uniform(4, L - 4)))
    # davanti all'ingresso, fra lo sperone e la parete: pini fitti che fanno da quinta
    s.copia('pino_alto', (121.2, 0, 131.5, 40), (121.6, 0, 135.4, 160), (134.6, 0, 130.2, 250))
    for n_, (x, z) in enumerate(((-3.2, 12), (-3, 34), (-3.4, 64), (-3, 90), (-3.2, 118), (40, -3.2), (76, -3), (112, -3.4), (147.2, 14), (147, 52), (147, 80),
                                 (147.2, 120), (20, 147.2), (60, 147), (96, 147.4))):
        s.copia('pino_alto' if n_ % 3 else 'pino_medio', (x, 7, z, 47 * n_))  # in cima alla prima fascia
    for za, zb, xa, xb in (CRESTA_1, CRESTA_2):                                  # e in cima alle creste
        for n_, x in enumerate(range(xa + 10, xb - 6, 14)):
            s.copia('pino_medio' if n_ % 2 else 'pino_alto', (x + r.uniform(-2, 2), 7, (za + zb) / 2 + r.uniform(-1.5, 1.5), 53 * n_))

    s.semine = ['erba_alta 0.2 su terreno_erba', 'foglie_a_terra 0.08 su terreno_erba terreno_terra sentiero', 'ciottoli 0.06 su terreno_terra sentiero',
                'fiore_viola 0.015 su terreno_erba', 'fiore_bianco 0.015 su terreno_erba', 'fiore_rosso 0.01 su terreno_erba']

    # ---- i marcatori ------------------------------------------------------------------------------------------------------
    for voce, i, k, nota in MARCATORI:
        s.marca(voce, i, 0, k, f'  // {nota}' if nota else '')
    s.scrivi()
    return s, pezzi


# I marcatori: (voce, x, z, nota). I nodi di minerale stanno al piede della roccia, quelli d'erba nei prati.
MARCATORI = [
    ('portale', 8, 22, "davanti al portale: si arriva dalla città e ci si torna (il viaggio è di SNZ-35)"),
    ('inizio', 9, 22, "accanto al portale, per --luogo=regione"),
    ('ingresso_dungeon', 127, 145, "nel passaggio della montagna, dietro lo sperone: dal portale non si vede"),
    ('nemico', 61, 118, "l'accampamento dei goblin"), ('nemico', 67, 119, ''), ('nemico', 60, 127, ''), ('nemico', 68, 127, ''), ('nemico', 62, 131, ''),
    ('nodo_minerale', 20, 41, ''), ('nodo_minerale', 52, 40, ''), ('nodo_minerale', 86, 41, ''), ('nodo_minerale', 104, 3, ''), ('nodo_minerale', 140, 26, ''),
    ('nodo_minerale', 44, 55, ''), ('nodo_minerale', 92, 55, ''), ('nodo_minerale', 3, 70, ''), ('nodo_minerale', 140, 60, ''),
    ('nodo_minerale', 48, 103, ''), ('nodo_minerale', 100, 103, ''), ('nodo_minerale', 140, 112, ''),
    ('nodo_erba', 44, 30, ''), ('nodo_erba', 72, 14, ''), ('nodo_erba', 108, 22, ''), ('nodo_erba', 22, 34, ''),
    ('nodo_erba', 26, 64, ''), ('nodo_erba', 54, 74, ''), ('nodo_erba', 98, 80, ''), ('nodo_erba', 118, 70, ''),
    ('nodo_erba', 10, 120, ''), ('nodo_erba', 30, 130, ''), ('nodo_erba', 100, 122, ''), ('nodo_erba', 88, 140, ''),
    ('distruttibile', 12, 17, ''), ('distruttibile', 13, 27, ''), ('distruttibile', 64, 80, "fra i resti della torre"), ('distruttibile', 80, 79, ''),
    ('distruttibile', 57, 133, "nell'accampamento"), ('distruttibile', 78, 115, ''), ('distruttibile', 112, 128, ''),
]
MARCATORI_POSTI = [(x, z) for _, x, z, _ in MARCATORI]


def controlla(s, pezzi):
    """La strada più corta a piedi dal portale all'ingresso, e se dal portale l'ingresso si vede: su una griglia di mezzo metro."""
    PASSO_G, R = 0.5, 0.4  # il lato della griglia, e il raggio del corpo
    n_ = int((L + 8) / PASSO_G)
    ferma = bytearray(n_ * n_)
    alta = bytearray(n_ * n_)

    def segna(x0, z0, x1, z1, cima, camera):
        for gi in range(max(0, int((x0 + 4 - R) / PASSO_G)), min(n_, int(math.ceil((x1 + 4 + R) / PASSO_G)))):
            for gk in range(max(0, int((z0 + 4 - R) / PASSO_G)), min(n_, int(math.ceil((z1 + 4 + R) / PASSO_G)))):
                ferma[gk * n_ + gi] = 1
                if camera and cima > 1.6:
                    alta[gk * n_ + gi] = 1

    for (i, y, k), (pezzo, _) in s.celle.items():
        if pezzo == 'laghetto':  # il largo ferma chi cammina; rive, angoli e terreno sono pavimento
            segna(i, k, i + 1, k + 1, 0.5, False)
    for pezzo, x, y, z, g, _ in s.copie:
        if y > 1:
            continue
        for x0, z0, x1, z1, cima, camera in scatole(pezzi, pezzo, x, z, g):
            segna(x0, z0, x1, z1, cima + y, camera)

    def nodo(x, z):
        return int((z + 4) / PASSO_G) * n_ + int((x + 4) / PASSO_G)

    da, a = nodo(8.5, 22.5), nodo(127.5, 145.5)
    dist = {da: 0.0}
    coda = [(0.0, da)]
    passi = [(1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.4142), (1, -1, 1.4142), (-1, 1, 1.4142), (-1, -1, 1.4142),
             (2, 1, 2.2361), (1, 2, 2.2361), (-2, 1, 2.2361), (-1, 2, 2.2361), (2, -1, 2.2361), (1, -2, 2.2361), (-2, -1, 2.2361), (-1, -2, 2.2361)]
    while coda:
        d, c = heapq.heappop(coda)
        if c == a:
            break
        if d > dist.get(c, 1e9):
            continue
        ci, ck = c % n_, c // n_
        for di, dk, lungo in passi:
            ni, nk = ci + di, ck + dk
            if not (0 <= ni < n_ and 0 <= nk < n_) or ferma[nk * n_ + ni]:
                continue
            mezzi = {(ci + math.floor(di / 2) + a, ck + math.floor(dk / 2) + b) for a in (0, di % 2) for b in (0, dk % 2)}
            if not any(ferma[mk * n_ + mi] for mi, mk in mezzi):
                nd = d + lungo * PASSO_G
                if nd < dist.get(nk * n_ + ni, 1e9):
                    dist[nk * n_ + ni] = nd
                    heapq.heappush(coda, (nd, nk * n_ + ni))
    metri = dist.get(a)
    assert metri is not None, "l'ingresso del dungeon non si raggiunge dal portale"

    def si_vede(ax, az, bx, bz):
        lungo = math.hypot(bx - ax, bz - az)
        for j in range(1, int(lungo / 0.25)):
            t = j * 0.25 / lungo
            c = nodo(ax + t * (bx - ax), az + t * (bz - az))
            if alta[c]:
                return False
        return True

    vista = [(8.5 + dx, 22.5 + dz) for dx in (-1, 0, 2, 5) for dz in (-3, 0, 3)]
    visto = [p for p in vista if si_vede(*p, 127.5, 145.5)]
    print(f'regione: dal portale all\'ingresso del dungeon {metri:.0f} m a piedi, {metri / PASSO:.0f} s camminando a {PASSO:g} m/s '
          f'({metri / 8:.0f} s di corsa); dal portale si vede: {"sì, da " + str(visto) if visto else "no"}')
    assert metri / PASSO >= 60 and not visto
    conta = {}
    for voce, *_ in MARCATORI:
        conta[voce] = conta.get(voce, 0) + 1
    print('marcatori:', conta)


if __name__ == '__main__':
    controlla(*regione())
