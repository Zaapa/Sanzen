"""Le stanze vere del primo dungeon (SNZ-38): i gruppi `roccia_viva` (piani 1-5) e `cera` (piani 6-10), in gioco/livelli/stanze/<gruppo>/,
coi loro gruppo.json (ARCHITETTURA §7.5, «La composizione di un piano»).

Sono gallerie di caverna, non stanze squadrate (la persona, 16/12/2026): una pianta di celle, unione di rettangoli, con le anse e un lobo
verso ogni uscita; pareti, angoli, archi e soffitto li mette `scava` di genera_gallerie.py, coi pezzi alti di SNZ-187 (7 m, 11 nell'arena),
che arrivano a filo della cima delle lastre: fra parete e soffitto non resta nessuna fessura (`prova/controlla_soffitti.py`). Le misure sono quelle della tipologia
(gioco/dati/tipologie_stanze.json), controllate prima di scrivere.

Ogni gruppo: un ingresso, un passaggio al piano dopo (il pozzo `grotta_discesa`, col marcatore `portale` in cima ai gradini), un vicolo col premio, nove stanze normali di
tre tipologie (una senza combattimento, per il ritmo) e un'arena del boss. Nel tema Cera l'arena è quella del Re dei Lumi; quella di Roccia
viva serve solo perché un gruppo senza boss non si compone (RoomGroup.Problems): il primo dungeon finisce al piano 10.

La luce è rada (la persona: «magari anche punti più bui»): poche luci per stanza, nessuna con l'ombra, e in ogni stanza un quarto senza
luci, dove si vede solo con la luce d'ambiente della scena del tema. Al più 8 luci entro 20 m da ogni punto (§7.6).

Le zone di bottino e le zone segrete (SNZ-226): il bottino in fondo ai vicoli ciechi e dietro i nemici, col baule o su un mucchio; due pezzi
`secret` per gruppo, con la camera del premio dietro una fenditura nascosta (qui sotto, «Le zone segrete»).

Le varianti d'arredo: per ogni stanza normale una seconda, con la stessa pianta e gli stessi punti, in varianti/<nome>_v1.livello. Il
formato non ha ancora un modo di dirle dentro un .livello: è una proposta per chi costruisce il piano (DG-02).

    python prova/genera_stanze_dungeon.py
"""
import json
import math
import os
import random

from genera_campioni import GIOCO, Livello
from genera_gallerie import INTORNO, LATI, piu_grande, posto, quadrati, rettangoli, scava

TIPOLOGIE = {t['id']: t for t in json.load(open(os.path.join(GIOCO, 'dati', 'tipologie_stanze.json'), encoding='utf-8'))['entries']}
RAGGIO_LUCI, LUCI_MAX = 20, 8         # ARCHITETTURA §7.6
# Il pozzo della discesa (grotta_discesa, SNZ-187) al posto del pavimento: il controllo dei luoghi (LevelCheck) oggi lo legge come un buco
# (open_edge, gap, narrow, small_room), perché non conosce un pavimento che scende sotto lo strato 0. Finché non lo conosce (proposta di card
# per il Developer) resta spento, e la stanza del passaggio ha il solo marcatore `portale`, nel posto in cui andrà il pozzo.
DISCESA = True
VICINI = ['entrance', 'room', 'passage', 'boss', 'reward']


def controlla(nome, celle, tipo, porte=frozenset()):
    t = TIPOLOGIE[tipo]
    lato = piu_grande(celle)
    strette = celle - quadrati(celle, t['corridorMin']) - porte
    corridoi = celle - quadrati(celle, t['sideMin'])
    assert t['sideMin'] <= lato <= t['sideMax'], f'{nome}: lato {lato}, {tipo} vuole {t["sideMin"]}-{t["sideMax"]}'
    assert not strette, f'{nome}: celle strette {sorted(strette)[:8]}'
    assert piu_grande(corridoi) <= t['corridorMax'], f'{nome}: corridoio {piu_grande(corridoi)}'
    return lato


class Pianta:
    """La pianta di una stanza: il nucleo, le anse e un lobo largo 7 verso ogni uscita, fino alla linea del bordo."""

    def __init__(self, larga, lunga, nucleo, uscite, anse=(), tagli=(), smusso=1):
        self.larga, self.lunga, self.uscite = larga, lunga, dict(uscite)
        x0, z0, x1, z1 = nucleo
        celle = rettangoli(nucleo, *anse)
        if smusso:
            celle -= rettangoli((x0, z0, x0 + smusso, z0 + smusso), (x1 - smusso, z0, x1, z0 + smusso),
                                (x0, z1 - smusso, x0 + smusso, z1), (x1 - smusso, z1 - smusso, x1, z1))
        for lato, m in self.uscite.items():
            celle |= rettangoli({'nord': (m - 4, 1, m + 3, z0 + 1), 'sud': (m - 4, z1 - 1, m + 3, lunga - 1),
                                 'ovest': (1, m - 4, x0 + 1, m + 3), 'est': (x1 - 1, m - 4, larga - 1, m + 3)}[lato])
        self.celle = celle - rettangoli(*tagli)
        self.nucleo = nucleo
        self.anse = list(anse)

    def specchio(self):
        """La stessa pianta girata da est a ovest: le stanze di Cera nascono da quelle di Roccia viva, specchiate e arredate in un altro modo."""
        p = Pianta.__new__(Pianta)
        p.larga, p.lunga = self.larga, self.lunga
        p.celle = {(self.larga - 1 - i, k) for i, k in self.celle}
        p.uscite = {{'est': 'ovest', 'ovest': 'est'}.get(l, l): (self.larga - m if l in ('nord', 'sud') else m) for l, m in self.uscite.items()}
        x0, z0, x1, z1 = self.nucleo
        p.nucleo = (self.larga - x1, z0, self.larga - x0, z1)
        p.anse = [(self.larga - a1, b0, self.larga - a0, b1) for a0, b0, a1, b1 in self.anse]
        for campo in ('porta', 'tasca', 'tenda'):
            if hasattr(self, campo):
                setattr(p, campo, specchia_campo(campo, getattr(self, campo), self.larga))
        return p


def specchia_campo(campo, valore, larga):
    """Il passaggio, la tasca e la tenda di una zona segreta, specchiati da est a ovest come la pianta."""
    if valore is None:
        return None
    if campo == 'porta':
        return {(larga - 1 - i, k) for i, k in valore}
    if campo == 'tasca':
        x0, z0, x1, z1 = valore
        return (larga - x1, z0, larga - x0, z1)
    lato, linea, u = valore
    if lato in ('nord', 'sud'):
        return lato, linea, larga - u
    return {'est': 'ovest', 'ovest': 'est'}[lato], larga - linea, u


def vani(p):
    """Il mezzo di ogni vano, in metri, appena dentro la stanza."""
    return [{'nord': (m, 2), 'sud': (m, p.lunga - 2), 'ovest': (2, m), 'est': (p.larga - 2, m)}[l] for l, m in p.uscite.items()]


def interne(celle, r):
    return {(i, k) for i, k in celle if all((i + a, k + b) in celle for a in range(-r, r + 1) for b in range(-r, r + 1))}


def sparsi(rng, candidate, quanti, lontani, presi, distanza):
    """`quanti` celle fra le candidate, lontane fra loro e dai punti già presi, a caso col seme."""
    fuori, candidate = [], sorted(candidate)
    rng.shuffle(candidate)
    for c in candidate:
        if len(fuori) == quanti:
            break
        if all(math.dist(c, q) >= distanza for q in fuori + presi) and all(math.dist((c[0] + 0.5, c[1] + 0.5), v) >= lontani for v in VANI_CORRENTI):
            fuori.append(c)
    assert len(fuori) == quanti, f'trovate {len(fuori)} celle su {quanti}'
    return fuori


VANI_CORRENTI = []


def centro(c):
    return c[0] + 0.5, c[1] + 0.5


def bottino_con_senso(p, rng, quanti, nemici, dentro, vietate):
    """I punti bottino con un senso (SNZ-226): prima in fondo ai vicoli ciechi (le anse, dalla parte più lontana dai vani; senza anse,
    l'angolo più lontano), poi dietro un nemico (dalla parte opposta al vano più vicino a lui), il resto sparso. Restituisce i punti
    e, per ognuno, il tipo: 'fondo', 'guardia' o 'sparso'."""
    vicine = interne(p.celle, 1) - vietate
    b, tipi = [], []
    lontano_vani = lambda c, d: all(math.dist(centro(c), v) >= d for v in VANI_CORRENTI)
    libero = lambda c: c in vicine and lontano_vani(c, 4) and all(math.dist(c, q) >= 3 for q in b) and all(math.dist(c, q) >= 2.5 for q in nemici)
    # In fondo: una cella per ansa, la più lontana dai vani; al più tutti meno uno, se ci sono nemici da cui farsi guardare.
    fondi = max(1, quanti - (1 if nemici else 0))
    anse = list(getattr(p, 'anse', []))
    rng.shuffle(anse)
    zone = [sorted(rettangoli(a)) for a in anse] or [sorted(vicine)]
    for celle in zone:
        if len(b) >= min(fondi, quanti):
            break
        buone = [c for c in celle if libero(c)]
        if buone:
            b.append(max(buone, key=lambda c: (min(math.dist(centro(c), v) for v in VANI_CORRENTI), c)))
            tipi.append('fondo')
    # Dietro un nemico: dal vano più vicino a lui, oltre di lui di 2,5-4 m.
    ordine = list(nemici)
    rng.shuffle(ordine)
    for e in ordine:
        if len(b) >= quanti:
            break
        vx, vz = min(VANI_CORRENTI, key=lambda v: math.dist(v, centro(e)))
        dx, dz = centro(e)[0] - vx, centro(e)[1] - vz
        lungo = math.hypot(dx, dz) or 1
        for r in (3, 3.5, 2.5, 4):
            c = (math.floor(centro(e)[0] + dx / lungo * r), math.floor(centro(e)[1] + dz / lungo * r))
            if libero(c):
                b.append(c)
                tipi.append('guardia')
                break
        else:
            continue
        break
    resto = quanti - len(b)
    if resto:
        b += sparsi(rng, dentro, resto, 3, nemici + b, 3)
        tipi += ['sparso'] * resto
    return b, tipi


def punti(p, rng, nemici, bottino, distruttibili):
    """I punti del seme e l'inizio: nemici e distruttibili nelle celle con 2 m liberi attorno, lontano dai vani; il bottino con un senso."""
    VANI_CORRENTI[:] = vani(p)
    vietate = getattr(p, 'vietate', set())
    dentro = interne(p.celle, 2) - vietate
    n = sparsi(rng, dentro, nemici, 4, [], 4.5)
    b, tipi = bottino_con_senso(p, rng, bottino, n, dentro, vietate)
    p.tipi_bottino = tipi
    d = sparsi(rng, dentro, distruttibili, 3, n + b, 2.5)
    # L'inizio: tre celle dentro il primo vano, per chi apre la stanza da sola.
    vx, vz = VANI_CORRENTI[0]
    lato = next(iter(p.uscite))
    dx, dz = {'nord': (0, 3), 'sud': (0, -3), 'ovest': (3, 0), 'est': (-3, 0)}[lato]
    inizio = (math.floor(vx + dx), math.floor(vz + dz))
    if lato in ('nord', 'sud'):
        inizio = (inizio[0] - 1, inizio[1])
    else:
        inizio = (inizio[0], inizio[1] - 1)
    return n, b, d, inizio


# Il fronte del baule (la serratura) guarda a nord a 0 gradi, a ovest a 90, a sud a 180, a est a 270: lo si gira con le spalle alla roccia.
FRONTE = {(1, 0): 90, (-1, 0): 270, (0, 1): 0, (0, -1): 180}


def forziere(p, c):
    """Dove va il baule di un bottino 'fondo': nella cella fra il punto e la roccia, se la roccia è a 2 celle. None se non c'è posto."""
    i, k = c
    for (dx, dz), g in sorted(FRONTE.items()):
        if (i + dx, k + dz) in p.celle and (i + 2 * dx, k + 2 * dz) not in p.celle:
            return (i + dx + 0.5, 0, k + dz + 0.5, g), (i + dx, k + dz)
    return None, None


def riservate_bottino(p, b, tipi):
    """Le celle attorno al bottino in cui gli arredi non vanno, e quella del baule."""
    fuori = set()
    for c, tipo in zip(b, tipi):
        fuori |= {(c[0] + a, c[1] + d) for a in (-1, 0, 1) for d in (-1, 0, 1)}
        if tipo == 'fondo' and forziere(p, c)[1]:
            fuori.add(forziere(p, c)[1])
    return fuori


def vesti_bottino(s, p, b, tipi, tema):
    """Le zone di bottino (SNZ-226): in fondo a un vicolo cieco un baule contro la roccia, col punto davanti; altrove un mucchio di sassi
    sotto il punto (e in Cera un mucchio di cera accanto). Sono arredi: il bottino lo mette il piano nel punto, se è pieno."""
    for (i, k), tipo in zip(b, tipi):
        posto_baule = forziere(p, (i, k))[0] if tipo == 'fondo' else None
        if posto_baule:
            s.copia('baule', posto_baule)
        s.copia('grotta_sassi', (i + 0.5, 0, k + 0.5, 90 * ((i + k) % 4)))
        if tema == 'cera' and not posto_baule:
            s.copia('cera_mucchio', (i + 0.5 + (0.9 if (i + k) % 2 else -0.9), 0, k + 0.5, 90 * (k % 4)))


def quarto_buio(p, rng):
    """Il quarto della stanza che resta senza luci: un lato del nucleo (nord-est, sud-ovest, …), scelto col seme."""
    x0, z0, x1, z1 = p.nucleo
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    sx, sz = rng.choice((-1, 1)), rng.choice((-1, 1))
    return lambda x, z: (x - cx) * sx > 0 and (z - cz) * sz > 0


def arreda(s, p, tratti, tema, rng, alto, luci_max, riservate=frozenset()):
    """Gli arredi del tema e le luci. Restituisce le luci (x, z) per il conto di §7.6. `riservate`: le celle in cui non va niente a terra
    (attorno al bottino e al passaggio della stanza segreta)."""
    vietate = getattr(p, 'vietate', set()) | set(riservate)
    buio = quarto_buio(p, rng)
    luci = []
    lontano_vani = lambda x, z, d: all(math.dist((x, z), v) >= d for v in vani(p))
    da_parete = [t for t in tratti if t[4] >= 2]
    rng.shuffle(da_parete)

    def davanti(lato, linea, u, quanto):
        dentro = -quanto if lato in ('sud', 'est') else quanto
        return posto(lato, linea + dentro, u)

    usati, a_terra = set(), []

    def libero_a_terra(x, z, d=2.5):
        return all(math.dist((x, z), q) >= d for q in a_terra) and lontano_vani(x, z, 3.5) and (math.floor(x), math.floor(z)) in p.celle - vietate

    # Le nicchie con le candele (Cera) sono pareti di scava: la loro luce conta.
    for pezzo, lato, linea, u, largo in tratti:
        if pezzo.startswith('grotta_parete_nicchie'):
            luci.append(davanti(lato, linea, u, 0.15)[::2][:2])

    # Le luci: prima quelle del tema lungo le pareti, fuori dal quarto buio, finché non bastano.
    for pezzo, lato, linea, u, largo in da_parete:
        if len(luci) >= luci_max:
            break
        x, y, z, g = davanti(lato, linea, u, 0.9)
        if buio(x, z) or not libero_a_terra(x, z, 6) or any(math.dist((x, z), q) < 6 for q in luci):
            continue
        r = rng.random()
        if tema == 'roccia_viva' and len(luci) < 2 and r < 0.5:
            s.copia('grotta_puntello', posto(lato, linea, u))
            tx, _, tz, tg = davanti(lato, linea, u, 0.625)
            s.copia('torcia', (tx, 1.6, tz, tg))
        elif tema == 'roccia_viva':
            s.copia('funghi_grappolo', (x, 0, z, g))
        else:
            s.copia('candele_gruppo' if r < 0.45 else 'candela_grande' if r < 0.75 else 'candelabro_cera', (x, 0, z, g))
        luci.append((x, z))
        a_terra.append((x, z))
        usati.add((lato, linea, u))

    # Gli arredi da parete, senza luce: muschio e radici, colate di cera.
    for pezzo, lato, linea, u, largo in da_parete:
        if (lato, linea, u) in usati or pezzo.startswith('grotta_parete_nicchie') or rng.random() < 0.4:
            continue
        r = rng.random()
        if tema == 'roccia_viva':
            s.copia(*(('radici_pendenti', posto(lato, linea, u, alto - 4)) if r < 0.3 else ('radici_roccia', posto(lato, linea, u)) if r < 0.5
                      else ('muschio_parete', posto(lato, linea, u))))
        else:
            s.copia('cera_colata_parete_alta', posto(lato, linea, u))
        usati.add((lato, linea, u))

    # A terra, contro la roccia: stalagmiti, massi e sassi, o mucchi di cera; i pezzi che fermano lasciano 2 m liberi fra loro e dai vani.
    for pezzo, lato, linea, u, largo in sorted(da_parete, key=lambda t: rng.random()):
        x, y, z, g = davanti(lato, linea, u + rng.choice((-0.5, 0.5)) * (largo > 2), 0.7)
        if not libero_a_terra(x, z):
            continue
        r = rng.random()
        if tema == 'roccia_viva':
            scelto = 'stalagmiti' if r < 0.3 else 'massi' if r < 0.5 else 'grotta_sassi' if r < 0.65 else 'funghi_piccoli' if r < 0.8 else None
        else:
            scelto = 'cera_mucchio' if r < 0.5 else 'grotta_sassi' if r < 0.65 else None
        if scelto:
            s.copia(scelto, (x, 0, z, (g + 90 * rng.randrange(4)) % 360 if scelto in ('stalagmiti', 'massi') else g))
            a_terra.append((x, z))

    # In mezzo, dove si cammina, solo ciò che non ferma: muschio e pozze a terra, stalattiti dal soffitto; colate di cera.
    lontani = sorted(interne(p.celle, 2))
    rng.shuffle(lontani)
    messi = []
    quanti = max(2, len(p.celle) // 90)
    for i, k in lontani:
        if len(messi) >= quanti:
            break
        x, z = i + 0.5, k + 0.5
        if any(math.dist((x, z), q) < 5 for q in messi) or not lontano_vani(x, z, 3.5) or (i, k) in vietate:
            continue
        g = 90 * rng.randrange(4)
        if tema == 'roccia_viva':
            r = rng.random()
            if r < 0.4:
                s.copia('stalattiti_lunghe', (x, alto - 4, z, g))
            elif r < 0.75:
                s.copia('muschio_terra', (x, 0, z, g))
            else:
                s.copia('pozza', (x, 0, z, g))
        else:
            s.copia('cera_colata_terra', (x, 0, z, g))
        messi.append((x, z))
    return luci


def conta_luci(nome, celle, luci):
    peggio = max(sum(1 for l in luci if math.dist((i + 0.5, k + 0.5), l) <= RAGGIO_LUCI) for i, k in celle)
    assert peggio <= LUCI_MAX, f'{nome}: {peggio} luci entro {RAGGIO_LUCI} m'
    return peggio


def stanza(gruppo, nome, ruolo, tipo, p, tema, seme, nemici=0, bottino=1, distruttibili=2, portale=False, variante=None):
    t = TIPOLOGIE[tipo]
    alto = t['ceiling']
    cartella = f'stanze/{gruppo}' + ('/varianti' if variante else '')
    nome_file = nome + (f'_v{variante}' if variante else '')
    descr = {'entrance': "l'ingresso del piano", 'passage': 'il passaggio al piano dopo (si scende dal marcatore portale)', 'reward': 'il vicolo col premio',
             'room': 'una stanza normale', 'boss': "l'arena del boss"}[ruolo]
    note = [f'SNZ-38: {descr}, tema «{"Roccia viva" if tema == "roccia_viva" else "Cera"}», tipologia {tipo}. La scrive prova/genera_stanze_dungeon.py.',
            f'Si apre coi comandi di prova: --luogo={nome_file}.']
    if variante:
        note.append(f'Variante d\'arredo {variante} di {nome}: la stessa pianta e gli stessi punti, altri arredi e altre luci.')
    s = Livello(cartella, nome_file, f'{"stanza_ingresso" if ruolo == "entrance" else "stanza_boss" if ruolo == "boss" else "stanza"} {tipo}',
                (0, 0, p.larga, p.lunga), note, testa=(f'ambiente chiuso {tema}', f'seme {seme}'))
    s.strati = alto + 2
    lato = controlla(nome_file, p.celle, tipo)
    nicchie = [2 if tipo in ('grande', 'arena') else 1]

    def parete4(n):
        if tema != 'cera':
            return 'grotta_parete_a' if n % 2 else 'grotta_parete_b'
        if n % 5 == 3 and nicchie[0] > 0:
            nicchie[0] -= 1
            return 'grotta_parete_nicchie'
        return 'grotta_parete_cera' if n % 2 else 'grotta_parete_a'
    tratti = scava(s, p.celle, {l: m for l, m in p.uscite.items()}, alto=alto, parete4=parete4)

    # I punti dipendono solo dalla stanza; gli arredi anche dalla variante.
    # La discesa (passaggio): il pozzo di 4 × 4 m al posto del pavimento, con 3 m liberi a nord, da dove si scende, e 2 attorno.
    pozzo = None
    if portale:
        dentro = interne(p.celle, 2)
        candidati = [(i, k) for i, k in sorted(p.celle) if all((i + a, k + c) in dentro for a in range(4) for c in range(-1, 4))
                     and all(math.dist((i + 2, k + 2), v) >= 7 for v in vani(p))]
        i, k = random.Random(seme + 1).choice(candidati)
        pozzo = (i, k)
        p.vietate = {(i + a, k + c) for a in range(-1, 5) for c in range(-3, 5)}
    n, b, d, inizio = punti(p, random.Random(seme), nemici, bottino, distruttibili)
    tipi = p.tipi_bottino
    rng = random.Random(seme * 7 + (variante or 0) * 1009)
    luci_max = 7 if tipo == 'arena' else 3 if tipo == 'piccola' else 4 if tipo == 'media' else 5
    luci = arreda(s, p, tratti, tema, rng, alto, luci_max, riservate_bottino(p, b, tipi))
    vesti_bottino(s, p, b, tipi, tema)
    # Il marcatore luce: un chiarore debole accanto al primo vano, dove si entra; il resto resta alla luce d'ambiente.
    vx, vz = vani(p)[0]
    cx, cz = (vx + inizio[0] + 0.5) / 2, (vz + inizio[1] + 0.5) / 2
    s.marca('luce', math.floor(cx), 0, math.floor(cz), ' 0.4 8' if tema == 'roccia_viva' else ' 0.45 8')
    luci.append((cx, cz))
    peggio = conta_luci(nome_file, p.celle, luci)

    s.marca('inizio', inizio[0], 0, inizio[1])
    if portale:
        i, k = pozzo
        if DISCESA:
            for a in range(4):
                for c in range(4):
                    del s.celle[i + a, -1, k + c]
            s.copia('grotta_discesa', (i + 2, 0, k + 2, 0))
        # Il marcatore sulla cima dei gradini, dove si comincia a scendere.
        s.marca('portale', i + 1, 0, k)
    for voce, celle in (('nemico', n), ('bottino', b), ('distruttibile', d)):
        for i, k in celle:
            s.marca(voce, i, 0, k)
    s.scrivi()
    print(f'   lato {lato} m, {len(luci)} luci (al più {peggio} entro 20 m), {len(n)} nemici, {len(b)} bottino ({", ".join(tipi)}), {len(d)} distruttibili')
    return {'exits': len(p.uscite)}


# ---- Le zone segrete (SNZ-226) ------------------------------------------------------------------------------------------------------------
# Una zona segreta (role `secret`) ha una sola uscita, verso una stanza normale. Dall'arco si entra in una tasca cieca di 8 × 8 m, un vicolo
# come tanti; la camera col premio sta dietro la roccia, e ci si arriva solo da una fenditura larga 2 m e profonda 1, che si trova senza
# magie in due modi:
#  - 'tenda': la fenditura sta in fondo alla tasca, di fronte all'arco, ma è coperta da una tenda di radici (Roccia viva) o da una cascata di
#    cera (Cera), pezzi che non fermano: da lontano è una parete con le radici, da vicino ci si passa attraverso;
#  - 'spigolo': la fenditura sta nella parete di fianco, subito accanto al muro dell'arco: dall'arco e dalla stanza di là non si vede (lo
#    controlla prova/controlla_segreti.py), la si scopre solo entrando nella tasca e voltandosi.
# Il passaggio basso da fare accovacciati e il muro che si rompe con un colpo vogliono codice (LevelCheck non conosce il corpo accovacciato, e i
# pezzi `breakable` in gioco non si rompono ancora): sono proposte di card per il Developer.
SEGRETE = {
    'roccia_viva': {'tana': 'rv_tana_radici', 'fenditura': 'rv_fenditura'},
    'cera': {'tana': 'cr_cappella_colata', 'fenditura': 'cr_cripta_nascosta'},
}


def pianta_segreta(modo):
    p = Pianta.__new__(Pianta)
    if modo == 'tenda':
        p.larga, p.lunga = 22, 28
        p.nucleo = (4, 4, 18, 18)
        camera = rettangoli(p.nucleo) - rettangoli((4, 4, 5, 5), (17, 4, 18, 5), (4, 17, 5, 18), (17, 17, 18, 18))
        p.anse = [(18, 6, 20, 12), (2, 8, 4, 14)]
        p.porta = {(10, 18), (11, 18)}
        p.tasca = (7, 19, 15, 27)
        p.tenda = ('nord', 19, 11)          # sulla linea della parete nord della tasca, nel mezzo della fenditura
        p.uscite = {'sud': 11}
    else:
        p.larga, p.lunga = 28, 24
        p.nucleo = (2, 9, 14, 23)
        camera = rettangoli(p.nucleo) - rettangoli((2, 9, 3, 10), (13, 9, 14, 10), (2, 22, 3, 23))
        p.anse = [(5, 7, 11, 9)]
        p.porta = {(14, 21), (14, 22)}
        p.tasca = (15, 15, 23, 23)
        p.tenda = None
        p.uscite = {'sud': 20}
    p.celle = camera | rettangoli(*p.anse) | p.porta | rettangoli(p.tasca)
    return p


def segreta(gruppo, nome, tema, modo, seme):
    """Una zona segreta: la tasca, la fenditura nascosta e la camera col premio (4 punti bottino, nessun nemico)."""
    p = pianta_segreta(modo)
    if tema == 'cera':
        p = p.specchio()
    tipo = 'piccola'
    alto = TIPOLOGIE[tipo]['ceiling']
    come = {'tenda': 'dietro una tenda di radici' if tema == 'roccia_viva' else 'dietro una cascata di cera',
            'spigolo': "nella parete accanto all'arco, che si vede solo entrando e voltandosi"}[modo]
    (pi, pk) = min(p.porta)
    note = [f'SNZ-226: una zona segreta, tema «{"Roccia viva" if tema == "roccia_viva" else "Cera"}», tipologia {tipo}. La scrive prova/genera_stanze_dungeon.py.',
            f'Dall\'uscita si entra in una tasca cieca; la camera col premio sta dietro la roccia, e ci si arriva solo dalla fenditura {come}.',
            f'La fenditura: le celle {", ".join(f"{i} {k}" for i, k in sorted(p.porta))} (x z, strato 1). La controlla prova/controlla_segreti.py.',
            f'Si apre coi comandi di prova: --luogo={nome}.']
    s = Livello(f'stanze/{gruppo}', nome, f'stanza {tipo}', (0, 0, p.larga, p.lunga), note, testa=(f'ambiente chiuso {tema}', f'seme {seme}'))
    s.strati = alto + 2
    lato = controlla(nome, p.celle, tipo, porte=p.porta)
    nicchie = [2]

    def parete4(n):
        if tema != 'cera':
            return 'grotta_parete_a' if n % 2 else 'grotta_parete_b'
        if n % 3 == 1 and nicchie[0] > 0:
            nicchie[0] -= 1
            return 'grotta_parete_nicchie'
        return 'grotta_parete_cera' if n % 2 else 'grotta_parete_a'
    tratti = scava(s, p.celle, dict(p.uscite), alto=alto, parete4=parete4)

    # I punti: nella camera soltanto, con 2 m liberi dalla fenditura; nella tasca un distruttibile, l'esca del vicolo cieco.
    tasca = rettangoli(p.tasca)
    camera = p.celle - tasca - p.porta
    attorno = {(i + a, k + d) for i, k in p.porta for a in range(-3, 4) for d in range(-3, 4)}
    VANI_CORRENTI[:] = [centro(c) for c in p.porta]
    rng = random.Random(seme)
    p.celle, celle_vere = camera, p.celle            # i punti li cerca nella camera; i vani sono la fenditura
    dentro = interne(camera, 1) - attorno
    b, tipi = bottino_con_senso(p, rng, 4, [], dentro, attorno)
    p.celle = celle_vere
    VANI_CORRENTI[:] = vani(p)
    esca = sparsi(rng, interne(tasca, 2) - attorno, 1, 3, [], 2.5)
    d = sparsi(rng, interne(camera, 2) - attorno, 1, 3, b, 2.5)

    rng_a = random.Random(seme * 7)
    riservate = riservate_bottino(p, b, tipi) | attorno
    luci = arreda(s, p, tratti, tema, rng_a, alto, 3, riservate)
    vesti_bottino(s, p, b, tipi, tema)

    # Il passaggio nascosto.
    if p.tenda:
        lato_t, linea, u = p.tenda
        dentro_t = -1 if lato_t in ('sud', 'est') else 1    # verso la camera, dall'altra faccia della fenditura
        if tema == 'roccia_viva':
            for y in (-1, 0.75, 2):                          # tre file di radici, da 0,5 a 6 m
                s.copia('radici_pendenti', posto(lato_t, linea, u, y))
            s.copia('radici_roccia', posto(lato_t, linea, u - 1.6))
            s.copia('radici_roccia', posto(lato_t, linea, u + 1.6))
            s.copia('radici_pendenti', posto({'nord': 'sud', 'sud': 'nord', 'est': 'ovest', 'ovest': 'est'}[lato_t], linea - dentro_t, u, 0.5))
        else:
            s.copia('cera_colata_parete_alta', posto(lato_t, linea, u))
            s.copia('cera_colata_parete_alta', posto({'nord': 'sud', 'sud': 'nord', 'est': 'ovest', 'ovest': 'est'}[lato_t], linea - dentro_t, u))
            x, _, z, g = posto(lato_t, linea, u)
            s.copia('cera_colata_terra', (x, 0, z + (0.9 if lato_t == 'nord' else -0.9 if lato_t == 'sud' else 0), g))
    # La camera ha la sua luce: funghi o candele attorno al premio, deboli.
    cx, cz = (p.nucleo[0] + p.nucleo[2]) / 2, (p.nucleo[1] + p.nucleo[3]) / 2
    s.marca('luce', math.floor(cx), 0, math.floor(cz), ' 0.35 9' if tema == 'roccia_viva' else ' 0.45 9')
    luci.append((cx, cz))
    peggio = conta_luci(nome, p.celle, luci)

    vx, vz = vani(p)[0]
    s.marca('inizio', math.floor(vx) - 1, 0, math.floor(vz) - 3)
    for voce, celle in (('bottino', b), ('distruttibile', esca + d)):
        for i, k in celle:
            s.marca(voce, i, 0, k)
    s.scrivi()
    print(f'   lato {lato} m, {len(luci)} luci (al più {peggio} entro 20 m), {len(b)} bottino ({", ".join(tipi)}), fenditura {sorted(p.porta)}')


# Le piante di Roccia viva; Cera le specchia.
PIANTE = {
    'ingresso': ('entrance', 'piccola', Pianta(22, 22, (4, 4, 18, 18), {'nord': 11, 'est': 11}, anse=[(6, 18, 12, 20)])),
    'passaggio': ('passage', 'media', Pianta(26, 26, (4, 4, 22, 22), {'sud': 13, 'ovest': 13}, anse=[(8, 2, 15, 4), (22, 6, 24, 12)])),
    'premio': ('reward', 'piccola', Pianta(21, 22, (4, 4, 17, 18), {'sud': 10}, anse=[(2, 6, 4, 12), (17, 9, 19, 15)], smusso=0)),
    'anse': ('room', 'piccola', Pianta(22, 22, (4, 4, 18, 18), {'nord': 11, 'sud': 11, 'ovest': 11}, anse=[(18, 7, 20, 14)])),
    'cunicolo': ('room', 'piccola', Pianta(21, 30, (4, 4, 17, 26), {'nord': 10, 'sud': 10, 'est': 15}, anse=[(2, 7, 4, 13), (2, 18, 4, 24)], smusso=0)),
    'budello': ('room', 'piccola', Pianta(24, 22, (4, 4, 20, 18), {'ovest': 11, 'est': 11, 'nord': 12}, anse=[(7, 18, 14, 20)])),
    'croce': ('room', 'media', Pianta(28, 28, (4, 4, 24, 24), {'nord': 14, 'sud': 14, 'ovest': 14, 'est': 14})),
    'galleria_lunga': ('room', 'media', Pianta(27, 34, (4, 4, 23, 30), {'nord': 13, 'sud': 13, 'est': 17}, anse=[(2, 9, 4, 16), (2, 20, 4, 27)])),
    'storta': ('room', 'media', Pianta(32, 28, (4, 4, 22, 24), {'ovest': 14, 'sud': 13, 'est': 15}, anse=[(21, 10, 28, 20)])),
    'pozza': ('room', 'media', Pianta(26, 24, (4, 4, 22, 20), {'ovest': 12, 'est': 12}, anse=[(9, 2, 16, 4), (8, 20, 14, 22)])),
    'caverna': ('room', 'grande', Pianta(34, 34, (4, 4, 30, 30), {'nord': 17, 'sud': 17, 'ovest': 17, 'est': 17}, anse=[(10, 2, 17, 4), (30, 18, 32, 25)])),
    'caverna_doppia': ('room', 'grande', Pianta(36, 34, (4, 4, 32, 30), {'nord': 18, 'sud': 18, 'ovest': 16}, anse=[(32, 8, 34, 15), (32, 19, 34, 26)])),
    'arena': ('boss', 'arena', Pianta(44, 44, (4, 4, 40, 40), {'sud': 22, 'nord': 22}, anse=[(2, 12, 4, 19), (40, 25, 42, 32)], smusso=2)),
}
# I nomi delle stanze nei due temi, e chi è senza combattimento (per il ritmo e per la stanza prima del boss).
NOMI = {
    'roccia_viva': {'ingresso': 'rv_ingresso', 'passaggio': 'rv_discesa', 'premio': 'rv_vicolo_premio', 'anse': 'rv_anse', 'cunicolo': 'rv_cunicolo',
                    'budello': 'rv_budello', 'croce': 'rv_crocevia', 'galleria_lunga': 'rv_galleria_lunga', 'storta': 'rv_galleria_storta',
                    'pozza': 'rv_grotta_quieta', 'caverna': 'rv_caverna', 'caverna_doppia': 'rv_caverna_doppia', 'arena': 'rv_arena'},
    'cera': {'ingresso': 'cr_ingresso', 'passaggio': 'cr_discesa', 'premio': 'cr_reliquiario', 'anse': 'cr_ceri', 'cunicolo': 'cr_colatoio',
             'budello': 'cr_budello', 'croce': 'cr_crocevia', 'galleria_lunga': 'cr_navata', 'storta': 'cr_galleria_storta',
             'pozza': 'cr_veglia', 'caverna': 'cr_sala_dei_ceri', 'caverna_doppia': 'cr_cattedrale', 'arena': 'cr_trono_dei_lumi'},
}
QUIETE = {'pozza'}
# Nemici, bottino e distruttibili per tipologia. Il bottino (SNZ-226): uno in fondo a un vicolo cieco, uno dietro un nemico, il resto sparso;
# in una stanza normale ogni punto è pieno con `lootChance`, nel vicolo col premio e nella zona segreta tutti.
PUNTI = {'piccola': (3, 2, 3), 'media': (5, 3, 4), 'grande': (7, 3, 5), 'arena': (1, 0, 4)}


def gruppo(tema, base_seme):
    os.makedirs(os.path.join(GIOCO, 'livelli', 'stanze', tema, 'varianti'), exist_ok=True)
    voci = []
    for n_stanza, (chiave, (ruolo, tipo, pianta)) in enumerate(PIANTE.items()):
        p = pianta if tema == 'roccia_viva' else pianta.specchio()
        nome, seme = NOMI[tema][chiave], base_seme + n_stanza
        nemici, bottino, distruttibili = PUNTI[tipo]
        if ruolo == 'reward':
            nemici, bottino = 0, 3
        if ruolo in ('entrance', 'passage'):
            nemici = 2
        if ruolo == 'passage':
            bottino = 2                 # come prima di SNZ-226: la discesa la contano le prove (RealRoomGroupsTests)
        print(nome)
        stanza(tema, nome, ruolo, tipo, p, tema, seme, nemici, bottino, distruttibili, portale=ruolo == 'passage')
        voce = {'id': nome, 'role': ruolo, 'neighbors': VICINI}
        if ruolo == 'room':
            voce['fight'] = chiave not in QUIETE
            voce['variants'] = 2
            print(nome + '_v1')
            stanza(tema, nome, ruolo, tipo, p, tema, seme, nemici, bottino, distruttibili, variante=1)
        if ruolo == 'passage':
            voce['apart'] = ['entrance']
            voce['neighbors'] = [v for v in VICINI if v != 'entrance']
        if ruolo == 'room':
            voce['neighbors'] = VICINI + ['secret']
        voci.append(voce)
    for n_segreta, (chiave, modo) in enumerate((('tana', 'tenda'), ('fenditura', 'spigolo'))):
        nome = SEGRETE[tema][chiave]
        print(nome)
        segreta(tema, nome, tema, modo, base_seme + 50 + n_segreta)
        voci.append({'id': nome, 'role': 'secret', 'neighbors': ['room']})
    righe = ',\n'.join('    ' + json.dumps(v, ensure_ascii=False) for v in voci)
    with open(os.path.join(GIOCO, 'livelli', 'stanze', tema, 'gruppo.json'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "entries": [\n' + righe + '\n  ]\n}\n')


if __name__ == '__main__':
    gruppo('roccia_viva', 3800)
    gruppo('cera', 3900)
