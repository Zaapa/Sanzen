"""Cerca dove l'equipaggiamento di una classe si infila, in vista, in un altro suo pezzo, nei vestiti o nei capelli (SNZ-5).

Due scatole che si toccano si incontrano sempre lungo una piega. Va bene se un pezzo *poggia* sull'altro: la piega sta tutta su una
faccia sola di uno dei due. È un difetto se uno *spunta* dall'altro:
  - pelle o vestito su una faccia esterna dell'equipaggiamento (la manica nello spallaccio entra dalle bocche, che non lo sono);
  - due pezzi dell'equipaggiamento, o uno e i capelli, con pieghe su due o più facce di tutti e due, o esterna contro esterna;
  - due facce girate dallo stesso lato sullo stesso piano, che sfarfallano.
Conta solo ciò che si vede da una delle VISTE. Lo chiama `genera_classi.py --misure`.
"""
import math
import multiprocessing
import os

import foglio_vestiti
from foglio_vestiti import CARTELLA, MODELLI, VESTITI, applica, di, disegna, figura, per, ruota

VISTE = [(giro, 10) for giro in range(0, 360, 45)] + [(150, 50), (330, 45), (20, -20)]
LARGA, SCALA = 170, 3.6
LUNGA, FONDA = 0.6, 0.3       # sotto queste unità di piega in vista, o di profondità, non si nota
BRACCIA = ('upper_arm', 'forearm', 'hand')
OGNI = 3                      # un campione su tre: dieci al secondo


ABITI = 'SANZEN_ABITI'        # la cartella degli abito_*, se non è quella dei modelli: i processi figli la leggono da qui


def abiti():
    return os.environ.get(ABITI) or CARTELLA


def cambia_abiti():
    if abiti() != CARTELLA:
        foglio_vestiti.CARTELLA = abiti()
        MODELLI.update({n: foglio_vestiti.Modello(n) for n in MODELLI if n.startswith('abito_')})
        foglio_vestiti.CARTELLA = CARTELLA


cambia_abiti()


def meno(a, b):
    return a[0] - b[0], a[1] - b[1], a[2] - b[2]


def scalare(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def normale(q):
    (a, b, c), (d, e, f) = meno(q[1], q[0]), meno(q[3], q[0])
    n = (e * c - b * f, a * f - d * c, d * b - a * e)
    lungo = math.sqrt(scalare(n, n)) or 1
    return n[0] / lungo, n[1] / lungo, n[2] / lungo


class Faccia:
    __slots__ = ('lato', 'punti', 'n', 'd', 'bordi')

    def __init__(self, lato, punti):
        self.lato, self.punti, self.n = lato, punti, normale(punti)
        self.d = scalare(self.n, punti[0])
        self.bordi = []
        centro = [sum(p[i] for p in punti) / 4 for i in range(3)]
        for p, q in zip(punti, punti[1:] + punti[:1]):
            (a, b, c), (d, e, f) = meno(q, p), self.n
            m = (b * f - c * e, c * d - a * f, a * e - b * d)
            lungo = math.sqrt(scalare(m, m)) or 1
            m = (m[0] / lungo, m[1] / lungo, m[2] / lungo)
            k = scalare(m, p)
            self.bordi.append((m, k) if scalare(m, centro) <= k else ((-m[0], -m[1], -m[2]), -k))


def piega(a, b):
    """Il segmento dove due facce si attraversano."""
    quote = [scalare(a.n, p) - a.d for p in b.punti]
    if min(quote) > -1e-6 or max(quote) < 1e-6:
        return None
    capi = []
    for p, q, u, v in zip(b.punti, b.punti[1:] + b.punti[:1], quote, quote[1:] + quote[:1]):
        if (u < 0) != (v < 0):
            t = u / (u - v)
            capi.append(tuple(x + (y - x) * t for x, y in zip(p, q)))
    if len(capi) != 2:
        return None
    (p, q), da, al = capi, 0.0, 1.0
    for m, k in a.bordi:
        u, v = scalare(m, p) - k, scalare(m, q) - k
        if u > 0 and v > 0:
            return None
        if u > 0:
            da = max(da, u / (u - v))
        elif v > 0:
            al = min(al, u / (u - v))
    if al - da < 1e-6:
        return None
    return tuple(tuple(x + (y - x) * t for x, y in zip(p, q)) for t in (da, al))


def sovrapposte(a, b):
    """L'area comune di due facce sullo stesso piano, e il suo centro."""
    if scalare(a.n, b.n) < 0.9998 or max(abs(scalare(a.n, p) - a.d) for p in b.punti) > 0.03:
        return 0, None
    resta = list(b.punti)
    for m, k in a.bordi:
        nuovi = []
        for p, q in zip(resta, resta[1:] + resta[:1]):
            u, v = scalare(m, p) - k, scalare(m, q) - k
            if u <= 0:
                nuovi.append(p)
            if (u < 0) != (v < 0) and u != v:
                nuovi.append(tuple(x + (y - x) * u / (u - v) for x, y in zip(p, q)))
        resta = nuovi
        if len(resta) < 3:
            return 0, None
    area = 0
    for p, q in zip(resta[1:], resta[2:]):
        (x, y, z), (u, v, w) = meno(p, resta[0]), meno(q, resta[0])
        area += math.sqrt((y * w - z * v) ** 2 + (z * u - x * w) ** 2 + (x * v - y * u) ** 2) / 2
    return area, tuple(sum(p[i] for p in resta) / len(resta) for i in range(3))


class Pezzo:
    def __init__(self, gruppo, nome, osso):
        self.gruppo, self.nome, self.osso, self.facce = gruppo, nome, osso, []

    def chiudi(self):
        punti = [p for f in self.facce for p in f.punti]
        self.punti = punti
        self.da, self.a = ([g(p[i] for p in punti) for i in range(3)] for g in (min, max))

    def lontano(self, altro):
        return any(self.a[i] <= altro.da[i] or altro.a[i] <= self.da[i] for i in range(3))

    def fondo(self, altro):
        """Di quanto al più sono uno nell'altro, lungo la direzione che costa meno."""
        meglio = 1e9
        for f in self.facce + altro.facce:
            u, v = [scalare(f.n, p) for p in self.punti], [scalare(f.n, p) for p in altro.punti]
            meglio = min(meglio, max(u) - min(v), max(v) - min(u))
        return meglio


def pezzi_in_posa(modello, gruppo, matrici):
    fuori = {}
    for nome, lato, punti, _ in modello.quadri:
        mondo = []
        for p, pesi in punti:
            q = [0.0, 0.0, 0.0]
            for osso, peso in pesi:
                if peso:
                    for i, c in enumerate(applica(matrici[osso], p)):
                        q[i] += c * peso
            mondo.append(tuple(q))
        fuori.setdefault(nome, Pezzo(gruppo, nome, punti[0][1][0][0])).facce.append(Faccia(lato, mondo))
    for p in fuori.values():
        p.chiudi()
    return list(fuori.values())


class Occhio:
    """Ciò che si vede della posa, da ogni vista: un punto è in vista se niente gli sta davanti."""

    def __init__(self, capi, matrici):
        self.viste = [(per(ruota((alto, 0, 0)), ruota((0, 180 - giro, 0))), disegna(capi, matrici, giro, alto, LARGA, LARGA, SCALA, colori=False)[1]) for giro, alto in VISTE]

    def vede(self, p, normali):
        for vista, fondo in self.viste:
            if any(scalare(vista[2][:3], n) < 0.12 for n in normali):
                continue
            x, y, z = applica(vista, (p[0], p[1] - 18.0, p[2]))
            i, j = int(LARGA / 2 + x * SCALA), int(LARGA / 2 - y * SCALA)
            if 0 <= i < LARGA and 0 <= j < LARGA and fondo[j * LARGA + i] <= z + 0.45:
                return True
        return False


def pieghe_in_vista(a, b, occhio):
    """(faccia di a, faccia di b) -> quante unità di piega si vedono."""
    fuori = {}
    for f in a.facce:
        for g in b.facce:
            capi = piega(f, g)
            if capi:
                lungo = math.dist(*capi)
                n = max(1, math.ceil(lungo / 0.5))
                quante = sum(occhio.vede([x + (y - x) * (i + 0.5) / n for x, y in zip(*capi)], (f.n, g.n)) for i in range(n))
                if quante:
                    fuori[f.lato, g.lato] = fuori.get((f.lato, g.lato), 0) + lungo * quante / n
    return fuori


def lati_lunghi(pieghe, quale):
    somma = {}
    for lati, lungo in pieghe.items():
        somma[lati[quale]] = somma.get(lati[quale], 0) + lungo
    return {lato for lato, lungo in somma.items() if lungo >= LUNGA}


def giudica(a, b, occhio, esterne):
    """Perché il pezzo `a` dell'equipaggiamento e `b` non vanno bene insieme, e di quanto; None se vanno."""
    for f in a.facce:
        for g in b.facce:
            area, dove = sovrapposte(f, g)
            if area > 0.3 and occhio.vede(dove, (f.n,)):
                return 'sfarfalla', area
    if a.lontano(b):
        return None
    fondo = a.fondo(b)
    if fondo < FONDA:
        return None
    pieghe = pieghe_in_vista(a, b, occhio)
    if not pieghe:
        return None
    if b.gruppo in ('corpo', 'abito'):
        fuori = set(esterne[a.nome])
        if b.osso.startswith(BRACCIA) and not a.osso.startswith((*BRACCIA, 'arma')):
            fuori -= {'east', 'west'}       # il braccio appeso tocca il fianco, come nel corpo nudo
        lungo = sum(v for (f, _), v in pieghe.items() if f in fuori)
        return ('spunta', fondo) if lungo >= LUNGA else None
    if len(lati_lunghi(pieghe, 0)) > 1 and len(lati_lunghi(pieghe, 1)) > 1:
        return 'si attraversano', fondo
    if b.gruppo == 'equip' and sum(v for (f, g), v in pieghe.items() if f in esterne[a.nome] and g in esterne[b.nome]) >= LUNGA:
        return 'si attraversano', fondo
    return None


def lavora(lavoro):
    scelte, nome, i, matrici, addosso, esterne, armato = lavoro
    capi = figura(**scelte)
    gruppi = ['corpo'] + ['capelli' if scelte.get('hair') and m.nome == VESTITI[scelte['hair']]['model'] else 'abito' for m, _ in capi[1:]]
    if not armato:
        addosso.quadri = [q for q in addosso.quadri if not q[2][0][1][0][0].startswith('arma')]
    occhio = Occhio([*capi, (addosso, {})], matrici)
    equip, altri = pezzi_in_posa(addosso, 'equip', matrici), [p for (m, _), g in zip(capi, gruppi) for p in pezzi_in_posa(m, g, matrici)]
    trovati = []
    for k, a in enumerate(equip):
        for b in equip[:k] + altri:
            # Un'arma è un pezzo solo, e la mano la stringe.
            if a.osso.startswith('arma') and (b.osso == a.osso or b.osso.startswith('hand') or 'polso' in b.nome):
                continue
            male = giudica(a, b, occhio, esterne)
            if male:
                # La treccia, a testa indietro, entra già nel busto nudo: lì entra anche in ciò che il busto porta.
                di_suo = b.gruppo == 'capelli' and any(not b.lontano(c) and b.fondo(c) >= FONDA for c in altri if c.gruppo != 'capelli' and c.osso in ('torso', 'pelvis'))
                trovati.append((a.nome[6:], b.nome.removeprefix('equip '), b.gruppo, male[0], male[1], nome, i, di_suo))
    return trovati


def cerca(addosso, esterne, film, armate):
    """`film`: animazione -> [(campione, matrici)]. Dà (pezzo, altro, di che gruppo, che cosa, se è dei capelli) -> animazione -> [quanto al peggio, dove, in quanti istanti]."""
    lavori, sotto, scarpe = [], di('bottom'), di('shoes')
    for i, sopra in enumerate(di('top')):
        for j, capelli in enumerate(v for v in di('hair') if VESTITI[v]['model']):
            scelte = {'top': sopra, 'hair': capelli, 'bottom': sotto[(i + j) % len(sotto)], 'shoes': scarpe[(i + j) % len(scarpe)]}
            lavori += [(scelte, nome, n, matrici, addosso, esterne, nome in armate) for nome, pose in film.items() for n, matrici in pose]
    fuori = {}
    with multiprocessing.Pool(max(1, (os.cpu_count() or 4) - 4)) as gruppo:
        for (scelte, *_), trovati in zip(lavori, gruppo.imap(lavora, lavori, chunksize=4)):
            for a, b, g, che, quanto, nome, n, di_suo in trovati:
                voce = fuori.setdefault((a, b, g, che, di_suo), {}).setdefault(nome, [0, None, 0])
                voce[2] += 1
                if quanto > voce[0]:
                    voce[:2] = quanto, f'{nome} {n} ({scelte["top"]}, {scelte["hair"]})'
    return fuori


def monconi(addosso, matrici):
    """I pezzi piccoli di un vestito che l'equipaggiamento copre a metà: si vedono interi, o niente."""
    guai = []
    for scelta in di('top'):
        capi = figura(top=scelta)
        for giro in (0, 180):
            prima, dopo = (disegna([*capi, *altro], matrici, giro, 10, 220, 220, 5.5, colori=False)[0] for altro in ([], [(addosso, {})]))
            for nome in {q[0] for q in capi[1][0].quadri}:
                intero, resta = prima.count(nome), dopo.count(nome)
                if 60 <= intero <= 900 and nome.startswith(('colletto', 'fazzoletto', 'laccio')) and 0.08 < resta / intero < 0.6:
                    guai.append(f'{scelta}: di {nome} resta un moncone, il {resta / intero:.0%}')
    return guai
