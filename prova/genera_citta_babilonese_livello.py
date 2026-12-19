"""La città babilonese nel gioco (SNZ-363): scrive gioco/livelli/citta/citta.livello, la città in cui si arriva dal campo base.

È la sagoma sulla montagna approvata dalla persona il 18/12 (prova/sagoma_citta_montagna.py, commit a3268d1f: «si la nuova
forma mi piace particolarmente»): la parete del monte a conca chiude la città a nord, a ovest e a est, irregolare, e si ritira
salendo; ai lati due speroni scendono al fiume. Niente muri dritti: il bordo è la montagna.

- Mezza dentro: gilda e biblioteca sono scavate nei fianchi del monte (la roccia sopra il tetto), la taverna e le botteghe
  nella nicchia al centro, l'altare in fondo a una grotta sotto la cima, col portale del dungeon contro la roccia.
- Mezza fuori: le piazze stanno a sbalzo nel vuoto, attaccate alla parete: il mercato a +16 su archi e pilastri, le piazze della
  gilda (ovest) e della biblioteca (est) a +20 su mensole, la piazza della taverna a +23, l'altare a +27, aperto sotto il cielo. Sotto il mercato il
  vuoto fino al fondo valle, dove si cammina fra i pilastri.
- Il ruscello nasce nella grotta dell'altare e scende in mezzo alla città: corre in ogni piazza (coi ponti), cade dal bordo di
  ognuna sulla piazza di sotto e, dal mercato, giù fino al fondo valle e al fiume largo, che non si attraversa, col molo.
- Le scale sono appoggiate: sotto ogni gradino il pieno di conci (bab_pieno) fino a ciò che lo regge.
- I giardini pensili sono giardini veri: prato, siepi, piante alte (palme, alberelli, cipressi), fiori mescolati, e il verde
  che ricade dai bordi delle piazze e dai tetti.
- Niente pezzi vecchi: la roccia è bab_roccia, il pieno bab_pieno, il prato bab_prato.

I pezzi della montagna e dei giardini sono quelli di SNZ-382 (gioco/asset/ELENCO.md, «La montagna e i giardini pensili»):
bab_roccia, bab_pieno, bab_soletta, bab_gradini_pieno, bab_muretto e bab_muretto_angolo, bab_prato, bab_aiuola, bab_siepe,
bab_cipresso, bab_alberello e bab_alberello_fiorito, i cespugli fioriti, bab_ricadente, bab_ricadente_fiori, bab_cascata_verde.

Il nome del luogo resta `citta` (il salvataggio, le uscite e le prove lo cercano così). Si rilancia uguale:

    python prova/genera_citta_babilonese_livello.py
"""
import math
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'gioco', 'livelli', 'citta', 'citta.livello')

LARGO, STRATI, PROFONDO = 96, 32, 128
CIELO = STRATI - 1                 # la cella più alta: i livelli hanno al più 32 strati
FIUME = (110, 123)                 # le righe del fiume: largo 14 m, chiude la valle e non si attraversa
RIVA = (124, 127)                  # l'altra riva, bassa, con le palme
GALLERIA = (104, 105)              # la galleria verso il campo base, scavata nello sperone ovest, al fondo valle
GALLERIA_ALTA = 4
MOLO = (82, 110, 84, 113)          # le tavole del molo sull'acqua bassa: x0, z0, x1, z1

# Le piazze: nome, i rettangoli (x0, z0, x1, z1, compresi), la quota (dove si cammina, in metri), fin dove si scava la roccia
# sopra (None: fino al cielo; la roccia che resta sopra è la volta), come stanno su dove sono a sbalzo ('archi' o 'mensole').
MERCATO = (30, 62, 75, 90)
# Le quote (SNZ-363, dopo le catture del 19/12): la città alta sul fondo valle, sotto i 31 m del luogo (32 strati al più).
Q_MERCATO, Q_LATI, Q_TAVERNA, Q_ALTARE = 16, 20, 23, 27
PIAZZE = [
    ('mercato', [(30, 62, 75, 90)], Q_MERCATO, Q_MERCATO + 6, 'archi'),
    ('ovest', [(2, 56, 24, 86), (2, 87, 24, 89)], Q_LATI, Q_LATI + 8, 'mensole'),
    ('est', [(76, 52, 93, 86), (82, 87, 93, 89)], Q_LATI, Q_LATI + 8, 'mensole'),
    ('taverna', [(26, 44, 74, 68)], Q_TAVERNA, None, 'archi'),
    ('altare', [(40, 28, 64, 43)], Q_ALTARE, None, 'mensole'),
]

# Gli edifici: nome, x, z, giro, quota. Botteghe e taverna 14 (21) × 16 col portico; gilda 29 × 14 e biblioteca 14 × 14 con la
# porta nel muro a sud. A 180 il portico guarda a sud; la gilda a 90 ha la porta a est.
EDIFICI = [
    ('citta_fabbro', 31, 62, 180, Q_MERCATO), ('citta_bottega', 61, 62, 180, Q_MERCATO),
    # Taverna e alchimista con l'entrata verso il ruscello, una davanti all'altra, col ponte in mezzo (z 54-57).
    ('citta_taverna', 31, 46, 270, Q_TAVERNA), ('citta_alchimista', 58, 49, 90, Q_TAVERNA),
    ('citta_gilda', 3, 56, 90, Q_LATI),
    ('citta_biblioteca', 80, 52, 0, Q_LATI), ('citta_erborista', 80, 69, 180, Q_LATI),
]
MISURE = {'citta_taverna': (21, 16), 'citta_gilda': (29, 14), 'citta_biblioteca': (14, 14)}

RUSCELLO = (52, 53)                # le colonne del ruscello
PONTE_X = 51                       # i ponti ad arco larghi 4 m (bab_ponte_largo) dalla colonna 51 alla 55: i piloni sulle strade
PONTE_LARGO = 4
PONTI = [(36, Q_ALTARE), (54, Q_TAVERNA), (78, Q_MERCATO), (85, Q_MERCATO)]   # prima riga del ponte, quota
SORGENTE = 30                      # la riga in cui nasce il ruscello, nella grotta dell'altare
CADUTE = [(44, Q_ALTARE, Q_TAVERNA), (69, Q_TAVERNA, Q_MERCATO), (91, Q_MERCATO, 0)]  # la riga in cui il ruscello cade, da che quota a che quota
PASSAGGIO = (100, 101)             # le righe in cui il ruscello al fondo valle si passa sulle pietre (bab_passaggio)

# Le scale: (x0, z0, verso, quota di partenza, gradini). bab_gradini: 3 celle di largo, 2 di passo, 1 m di salita. Il verso è
# dove sale: 'n' (giro 0), 'o' (giro 90), 'e' (giro 270). (x0, z0) è la cella più a nord-ovest del gradino più basso.
SCALE = [
    # Dal fondo valle al mercato, la scala a zigzag sul contrafforte di roccia sotto il mercato: quattro rampe di 4 m che
    # cambiano verso sui pianerottoli, ognuna 3 m più dentro della precedente, col vuoto davanti (ZIGZAG).
    (60, 100, 'e', 0, 4), (66, 97, 'o', 4, 4), (60, 94, 'e', 8, 4), (66, 91, 'o', 12, 4),
    # Le scale dal mercato alle piazze dei lati partono dentro il mercato: il primo gradino sul suo pieno, non su un pilastro a sé
    # (sopra un pilastro alto il gioco mette la guardia che non lascia salire: la scala della gilda di windows-citta-4).
    (31, 87, 'o', Q_MERCATO, 4),   # dal mercato alla piazza della gilda, a ovest
    (74, 87, 'e', Q_MERCATO, 4),   # dal mercato alla piazza della biblioteca, a est
    (45, 81, 'n', Q_MERCATO, 7),   # dal mercato alla piazza della taverna
    (47, 50, 'n', Q_TAVERNA, 4),   # dalla piazza della taverna all'altare
]
# La scala a zigzag: i pianerottoli (x0, z0, x1, z1, quota), sulla roccia del contrafforte; sotto le rampe la roccia piena.
ZIGZAG = [(68, 97, 71, 103, 4), (56, 94, 59, 99, 8), (68, 91, 71, 96, 12), (56, 91, 59, 93, 16)]
OROLOGIO = (34, 80, 38, 84)        # lo spazio dell'orologio (SNZ-135): x0, z0, x1, z1 esclusi; qui non va niente

# I giardini: x0, z0, x1, z1 (compresi), quota. Prato, siepe sul bordo, piante alte agli angoli e dentro, fiori mescolati.
GIARDINI = [
    (64, 80, 72, 84, Q_MERCATO), (66, 86, 71, 90, Q_MERCATO), (35, 86, 41, 90, Q_MERCATO),
    (2, 85, 13, 89, Q_LATI),
    (76, 52, 79, 63, Q_LATI), (89, 87, 93, 89, Q_LATI),
    (26, 46, 29, 66, Q_TAVERNA), (58, 64, 70, 68, Q_TAVERNA),
    (40, 38, 46, 42, Q_ALTARE), (58, 38, 64, 42, Q_ALTARE),
]


def rumore(x, z, passo, seme):
    """Rumore di valore liscio, da 0 a 1, deterministico."""
    def h(i, j):
        n = (i * 374761393 + j * 668265263 + seme * 1442695041) & 0xffffffff
        n = (n ^ (n >> 13)) * 1274126177 & 0xffffffff
        return ((n ^ (n >> 16)) & 0xffff) / 0xffff
    gx, gz = x / passo, z / passo
    i, j = int(math.floor(gx)), int(math.floor(gz))
    fx, fz = gx - i, gz - j
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    a, b, c, d = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return (a * (1 - fx) + b * fx) * (1 - fz) + (c * (1 - fx) + d * fx) * fz


def parete(x, s=0):
    """La riga della parete del monte a quella quota (come nella sagoma): a conca, più avanti ai lati, irregolare; salendo si
    ritira, a balze."""
    d = (x + 0.5 - 48) / 48
    return int(74 + 50 * d ** 4 + 6 * (rumore(x, 0, 5, 21) - 0.5) - 0.7 * s - 4 * rumore(x, s, 4, 28))


def caso(*v):
    """Un intero a caso, deterministico, dai numeri dati."""
    n = 0
    for a in v:
        n = (n * 1000003 + int(a * 7) + 0x9e37) & 0xffffffff
    n = (n ^ (n >> 15)) * 2246822519 & 0xffffffff
    return (n ^ (n >> 13)) & 0xffff


def dentro(x, z, r):
    return r[0] <= x <= r[2] and r[1] <= z <= r[3]


def piazza_di(x, z, q=None):
    """Le piazze che hanno la colonna (x, z), alla quota q se è data."""
    return [p for p in PIAZZE if (q is None or p[2] == q) and any(dentro(x, z, r) for r in p[1])]


def edificio_in(x, z, q=None):
    for nome, x0, z0, giro, quota in EDIFICI:
        w, d = MISURE.get(nome, (14, 16))
        if giro in (90, 270):
            w, d = d, w
        if x0 <= x < x0 + w and z0 <= z < z0 + d and (q is None or q == quota):
            return nome
    return None


VERSI = {'n': (0, -1, 0), 'o': (-1, 0, 90), 'e': (1, 0, 270)}


def gradini():
    """Le scale gradino per gradino: (x0, z0, base, giro, celle, verso), con (x0, z0) la cella a nord-ovest del gradino."""
    tutti = []
    for x0, z0, verso, base, quanti in SCALE:
        dx, dz, giro = VERSI[verso]
        for i in range(quanti):
            if dz:
                gx, gz = x0, z0 + dz * 2 * i
                celle = [(gx + a, gz + b) for a in range(3) for b in range(2)]
            else:
                gx, gz = x0 + dx * 2 * i, z0
                celle = [(gx + a, gz + b) for a in range(2) for b in range(3)]
            tutti.append((gx, gz, base + i, giro, celle, verso))
    return tutti


GRADINI = gradini()
SU_SCALA = {c: g for g in GRADINI for c in g[4]}


def ruscello_in(x, z, q):
    """Se a quella quota la colonna è del ruscello (non dove passa un ponte)."""
    if x not in RUSCELLO:
        return False
    if q == 0:
        return CADUTE[-1][0] <= z < FIUME[0] and not PASSAGGIO[0] <= z <= PASSAGGIO[1]
    if not piazza_di(x, z, q):
        return False
    if q == Q_ALTARE and z < SORGENTE:
        return False
    if q == Q_MERCATO and z <= 68:
        return False               # sotto la piazza della taverna l'acqua non passa: cade dal suo bordo, nella riga 69
    return not in_ponte(x, z, q)


def in_ponte(x, z, q):
    return PONTE_X <= x <= PONTE_X + 4 and any(z0 <= z < z0 + PONTE_LARGO and qq == q for z0, qq in PONTI)


def roccia():
    """La montagna come nella sagoma: piena fino alla parete, la cima irregolare; gli speroni ai lati scendono al fiume.
    Le piazze, la grotta dell'altare e la galleria sono scavate."""
    pieno = set()
    for x in range(LARGO):
        zp = parete(x)
        for z in range(PROFONDO):
            if z < zp:
                for s in range(0, CIELO + 1):
                    if z < parete(x, s):
                        pieno.add((x, s, z))
                continue
            lato = min(x, LARGO - 1 - x)
            fino = 10 - lato + 6 * (rumore(x, z, 5, 24) - 0.5)
            if z >= RIVA[0] or lato > 0 and (fino <= 0 or z >= FIUME[0] - 1 + int(3 * rumore(x, z, 4, 25))):
                continue
            # Lo sperone scende verso il fiume e, verso la città, a balze: non è un muro dritto.
            alto = min(CIELO, int(6 + (CIELO - 6) * max(0.0, 1 - (z - zp) / (FIUME[0] - zp)) * (0.6 + 0.4 * rumore(x, z, 3, 26))
                                  * (1 - 0.55 * min(lato, 11) / 11)))
            for s in range(0, alto + 1):
                pieno.add((x, s, z))
    # Negli speroni niente buche larghe una cella fra due balze più alte: ci si resta incastrati. La buca sale alla più bassa delle due.
    for _ in range(3):
        cime = {}
        for (x, s, z) in pieno:
            cime[(x, z)] = max(cime.get((x, z), -1), s)
        for x in range(LARGO):
            for z in range(1, FIUME[0]):
                h = cime.get((x, z), -1)
                for (ax, az), (bx, bz) in (((x - 1, z), (x + 1, z)), ((x, z - 1), (x, z + 1))):
                    fondo = min(cime.get((ax, az), -1), cime.get((bx, bz), -1))
                    if fondo > h and not dentro_qualcosa(x, z):
                        for s in range(max(h, 0), fondo + 1):
                            pieno.add((x, s, z))
                        h = cime[(x, z)] = fondo
    for _, rett, q, fino, _ in PIAZZE:
        for r in rett:
            for x in range(r[0], r[2] + 1):
                for z in range(r[1], r[3] + 1):
                    cima = fino if fino is not None else CIELO
                    for s in range(q + 1, cima + 1):
                        pieno.discard((x, s, z))
    # Il contrafforte della scala a zigzag: la roccia piena sotto i pianerottoli e sotto le rampe.
    for x0, z0, x1, z1, q in ZIGZAG:
        for x in range(x0, x1 + 1):
            for z in range(z0, z1 + 1):
                for s in range(0, q + 1):
                    pieno.add((x, s, z))
    for _, _, base, _, cel, _ in GRADINI:
        if base < Q_MERCATO and cel[0][1] > MERCATO[3]:
            for x, z in cel:
                for s in range(0, base + 1):
                    pieno.add((x, s, z))
    for x, z in galleria():
        for s in range(1, GALLERIA_ALTA + 1):
            pieno.discard((x, s, z))
    # Sopra le scale la roccia si scava, per 4 m sopra ogni gradino.
    for _, _, base, _, cel, _ in GRADINI:
        for x, z in cel:
            for s in range(base + 1, base + 6):
                pieno.discard((x, s, z))
    return pieno


def dentro_qualcosa(x, z):
    """Le colonne che le buche degli speroni non riempiono: le piazze, le scale, la galleria, il ruscello, il contrafforte."""
    return any(dentro(x, z, r) for p in PIAZZE for r in p[1]) or (x, z) in SU_SCALA or (x, z) in galleria() \
        or x in RUSCELLO or any(dentro(x, z, (a, b, c, d)) for a, b, c, d, _ in ZIGZAG)


def galleria():
    """Le celle della galleria: la bocca larga 2 m sul bordo, poi una sala larga 6 m fino al fondo valle."""
    celle = [(x, z) for x in range(0, 2) for z in range(GALLERIA[0], GALLERIA[1] + 1)]
    return celle + [(x, z) for x in range(2, 20) for z in range(GALLERIA[0] - 2, GALLERIA[1] + 3)]


def celle():
    """Tutte le celle piene (la roccia R, il pieno di conci O) e i pavimenti; e dove si cammina, colonna per colonna."""
    c = {k: 'R' for k in roccia()}
    cime = {}

    def cammina_qui(x, z, q):
        cime.setdefault((x, z), set()).add(q)

    # Il fondo valle e il fiume, dove la colonna non ha roccia a terra.
    for x in range(LARGO):
        for z in range(PROFONDO):
            if (x, 0, z) in c:
                continue
            if FIUME[0] <= z <= FIUME[1]:
                c[(x, 0, z)] = 'q' if dentro(x, z, MOLO) else 'w'
            elif z >= RIVA[0]:
                c[(x, 0, z)] = 'e'
            elif ruscello_in(x, z, 0):
                continue           # il letto lo mettono le copie, 1 m sotto
            else:
                c[(x, 0, z)] = 'p' if x in RUSCELLO else 'e'
                cammina_qui(x, z, 0)
    # Il pavimento della galleria, nello sperone.
    for x, z in galleria():
            if c.get((x, 0, z)) == 'R':
                c[(x, 0, z)] = 'K'
                cammina_qui(x, z, 0)
    # I pianerottoli della scala a zigzag, in cima alla roccia del contrafforte.
    for x0, z0, x1, z1, q in ZIGZAG:
        for x in range(x0, x1 + 1):
            for z in range(z0, z1 + 1):
                cammina_qui(x, z, q)
    # Le piazze: il pavimento alla quota, e sotto il pieno (dove sotto c'è il vuoto diventa la soletta).
    for _, rett, q, _, _ in PIAZZE:
        for r in rett:
            for x in range(r[0], r[2] + 1):
                for z in range(r[1], r[3] + 1):
                    if ruscello_in(x, z, q):
                        # Il letto del ruscello sta sotto la strada (le copie a q - 2): vuoti gli strati q - 1 e q.
                        for s in (q - 1, q):
                            c.pop((x, s, z), None)
                        c[(x, q - 2, z)] = c.get((x, q - 2, z)) or 'O'
                        continue
                    if in_ponte(x, z, q):
                        # Il ponte (alto 3 m) poggia sulla cella dello strato q - 3.
                        for s in range(q - 2, q + 1):
                            c.pop((x, s, z), None)
                        c[(x, q - 3, z)] = c.get((x, q - 3, z)) or 'O'
                        if x in (PONTE_X, PONTE_X + 4):
                            cammina_qui(x, z, q)
                        continue
                    c[(x, q, z)] = 'K'
                    if (x, q - 1, z) not in c:
                        c[(x, q - 1, z)] = 'O'
                    cammina_qui(x, z, q)
    # Attorno alle piazze, dove la roccia resta più bassa di chi cammina (una cengia, un gradino nella parete), la roccia
    # sale a fare da sponda: oltre non si va.
    for _, rett, q, _, _ in PIAZZE:
        for r in rett:
            for x in range(r[0] - 1, r[2] + 2):
                for z in range(r[1] - 1, r[3] + 2):
                    if dentro(x, z, r) or not (0 <= x < LARGO and 0 <= z < PROFONDO) or any(w <= q + 3 for w in cime.get((x, z), ())) or (x, z) in SU_SCALA \
                            or x in RUSCELLO:
                        continue
                    pieni = [s for s in range(STRATI) if c.get((x, s, z)) in PIENI]
                    if not pieni or min(pieni) > q or c.get((x, q + 1, z)) in PIENI and c.get((x, q + 2, z)) in PIENI:
                        continue
                    for s in range(max(s for s in pieni if s <= q) + 1, q + 4):
                        if (x, s, z) not in c:
                            c[(x, s, z)] = 'R'
    for _, rett, q, _, regge in PIAZZE:
        for r in rett:
            sostegni(c, r, q, regge)
    # Le scale: sotto ogni gradino il pieno fino alla prima cella che c'è sotto.
    for gx, gz, base, giro, cel, _ in GRADINI:
        for (x, z) in cel:
            s = base
            while s >= 0 and (x, s, z) not in c:
                c[(x, s, z)] = 'O'
                s -= 1
    # I giardini: il prato al posto del lastricato.
    for x0, z0, x1, z1, q in GIARDINI:
        for x in range(x0, x1 + 1):
            for z in range(z0, z1 + 1):
                if c.get((x, q, z)) == 'K' and not edificio_in(x, z, q) and (x, z) not in SU_SCALA:
                    interno = x0 < x < x1 and z0 < z < z1
                    c[(x, q, z)] = 'A' if interno and caso(x, z, q, 5) % 4 == 0 else 'e'
    return c, cime


def sostegni(c, r, q, regge):
    """Archi su pilastri, o mensole a costola, sotto una piazza a sbalzo: solo dove sotto c'è il vuoto, non dentro gli
    edifici, le scale o il ruscello; i pilastri scendono fino a ciò che trovano sotto (il fondo valle o un'altra piazza)."""
    x0, z0, x1, z1 = r

    def libero(x, s, z):
        return s >= 0 and (x, s, z) not in c and not edificio_in(x, z) and (x, z) not in SU_SCALA and x not in RUSCELLO \
            and not any(dentro(x, z, (o[0], o[1], o[2] - 1, o[3] - 1)) for o in [OROLOGIO])

    if regge == 'archi':
        for zz in (z1, z1 - 9):
            for x in range(x0, x1 + 1):
                if c.get((x, q - 1, zz)) != 'O':
                    continue
                passo = (x - x0) % 6
                if passo == 0:
                    s = q - 2
                    while libero(x, s, zz):
                        s -= 1
                    if s >= 0 and (x, s, zz) in c:
                        for t in range(s + 1, q - 1):
                            c[(x, t, zz)] = 'O'
                else:
                    cala = {1: 3, 2: 1, 3: 1, 4: 1, 5: 3}[passo]
                    for s in range(q - 1 - cala, q - 1):
                        if libero(x, s, zz):
                            c[(x, s, zz)] = 'O'
    else:
        for x in range(x0, x1 + 1):
            if (x - x0) % 4 or c.get((x, q - 1, z1)) != 'O':
                continue
            for d in range(6):
                zz = z1 - d
                if zz < z0:
                    break
                for s in range(q - 1 - (6 - d), q - 1):
                    if libero(x, s, zz):
                        c[(x, s, zz)] = 'O'


PIENI = {'R', 'O'}


def vesti(c):
    """Solo la pelle: delle celle piene restano quelle con almeno una vicina che non è piena, e quelle sul bordo del luogo."""
    fuori = {}
    for (x, s, z), v in c.items():
        if v in PIENI:
            vista = x in (0, LARGO - 1) or z in (0, PROFONDO - 1)
            for dx, ds, dz in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
                k = (x + dx, s + ds, z + dz)
                if vista:
                    break
                if k[1] < 0 or k[1] > CIELO or not (0 <= k[0] < LARGO and 0 <= k[2] < PROFONDO):
                    continue
                vista = c.get(k) not in PIENI
            if not vista:
                continue
        fuori[(x, s, z)] = v
    # La soletta: la cella di pieno subito sotto il pavimento di una piazza, quando sotto c'è il vuoto.
    for (x, s, z), v in list(fuori.items()):
        if v == 'O' and c.get((x, s + 1, z)) in ('K', 'e', 'A') and s > 0 and (x, s - 1, z) not in c:
            fuori[(x, s, z)] = 'S'
    return fuori


FASCIA = {(0, -1): '5', (-1, 0): '6', (0, 1): '7', (1, 0): '8'}
CORDOLO = {(0, -1): 'a', (-1, 0): 'b', (0, 1): 'c', (1, 0): 'd'}
MOSAICI = []                       # niente mosaici blu a terra (la persona, 19/12): restano sulle facciate e sui fregi


def pavimenta(fuori):
    for (x, s, z), v in list(fuori.items()):
        if v != 'K':
            continue
        mos = [m for m in MOSAICI if m[4] == s and dentro(x, z, m)]
        if mos:
            fuori[(x, s, z)] = 'Y'
            for (dx, dz), segno in FASCIA.items():
                if not dentro(x + dx, z + dz, mos[0]):
                    fuori[(x, s, z)] = segno
                    break
            continue
        segno = None             # niente cordolo verso il prato: un pezzo in meno da disegnare in ogni blocco
        if segno is None:
            # Il lastricato consumato solo sul mercato: altrove un pezzo solo, per le chiamate di disegno.
            k = caso(x, z, s) % 97 if s == Q_MERCATO and dentro(x, z, MERCATO) else 50
            segno = 'U' if k < 30 else 'L'
        fuori[(x, s, z)] = segno
    return fuori


def cammina(cime, x, z, q):
    return q in cime.get((x, z), ())


SALTO_LIBERO = 6                   # fin qui il bordo è un muretto basso, che si salta; più giù il parapetto alto
MURETTO = 0.6


def parapetti(cime, c):
    """Su ogni lato da cui si cadrebbe dal bordo di una piazza: il parapetto (bab_parapetto) sopra il vuoto, il muretto basso
    (che si salta) dove il salto è al più SALTO_LIBERO; dove due parapetti si incontrano ad angolo, il pezzo d'angolo chiude
    lo spigolo. Niente contro la roccia, sul ruscello (lì c'è il limite), verso le scale e davanti agli edifici."""
    muri = {}                      # (x, z, q) -> i versi del vuoto corto: il muretto passa nel mezzo della cella
    lati = {}                      # (a, b, asse, q) -> se è basso: il lato x (da (a, b) a (a + 1, b)) o z (da (a, b) a (a, b + 1))
    pianerottoli = [('zigzag', [(x0, z0, x1, z1)], q, None, None) for x0, z0, x1, z1, q in ZIGZAG]
    for _, rett, q, _, _ in PIAZZE + pianerottoli:
        for r in rett:
            for x in range(r[0], r[2] + 1):
                for z in range(r[1], r[3] + 1):
                    if not cammina(cime, x, z, q) or edificio_in(x, z, q) or in_ponte(x, z, q):
                        continue
                    for dx, dz in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                        vx, vz = x + dx, z + dz
                        if cammina(cime, vx, vz, q) or c.get((vx, q + 1, vz)) in PIENI and c.get((vx, q + 2, vz)) in PIENI:
                            continue
                        if edificio_in(vx, vz, q) or ruscello_in(vx, vz, q) or in_ponte(vx, vz, q):
                            continue
                        sotto = max([qq for qq in cime.get((vx, vz), ()) if qq < q] + [s + 1 for s in range(q + 1) if c.get((vx, s, vz)) in PIENI] + [-99])
                        if (vx, vz) in SU_SCALA:
                            g = SU_SCALA[(vx, vz)]
                            su = VERSI[g[5]]
                            if g[2] + 1 == q and (x, z) == (vx + su[0], vz + su[1]) or g[2] == q and (x, z) == (vx - su[0], vz - su[1]):
                                continue
                            sotto = max(sotto, g[2])
                        if q - sotto <= SALTO_LIBERO:
                            muri.setdefault((x, z, q), set()).add((dx, dz))
                            continue
                        basso = False
                        if dz:
                            lati[(x, z + max(dz, 0), 'x', q)] = basso
                        else:
                            lati[(x + max(dx, 0), z, 'z', q)] = basso
    righe = ['// I parapetti sopra il vuoto, i muretti bassi sopra i salti corti; gli angoli dei parapetti.']
    for (a, b, asse, q), basso in sorted(lati.items()):
        if asse == 'x':
            righe.append(f'bab_parapetto {a + 0.5:g} {q} {b} 0')
        else:
            righe.append(f'bab_parapetto {a} {q} {b + 0.5:g} 90')
    # I muretti (bab_muretto, alti 0,625 m) passano nel mezzo della cella del bordo: dritti, e nella cella d'angolo il pezzo
    # d'angolo, coi bracci verso i dritti vicini; così non si sovrappongono.
    angoli_muro = {frozenset({(0, 1), (1, 0)}): 0, frozenset({(0, -1), (1, 0)}): 90,
                   frozenset({(0, -1), (-1, 0)}): 180, frozenset({(0, 1), (-1, 0)}): 270}
    for (x, z, q), versi in sorted(muri.items()):
        giro = angoli_muro.get(frozenset(versi))
        if giro is not None:
            righe.append(f'bab_muretto_angolo {x + 0.5:g} {q} {z + 0.5:g} {giro}')
            continue
        if any(dz for _, dz in versi):
            righe.append(f'bab_muretto {x + 0.5:g} {q} {z + 0.5:g} 0')
        if any(dx for dx, _ in versi):
            righe.append(f'bab_muretto {x + 0.5:g} {q} {z + 0.5:g} 90')
    for px, pz, q in sorted({(a, b, q) for (a, b, _, q), basso in lati.items() if not basso}
                            | {(a + 1, b, q) for (a, b, s, q), basso in lati.items() if not basso and s == 'x'}
                            | {(a, b + 1, q) for (a, b, s, q), basso in lati.items() if not basso and s == 'z'}):
        ovest = lati.get((px - 1, pz, 'x', q)) is False
        est = lati.get((px, pz, 'x', q)) is False
        nord = lati.get((px, pz - 1, 'z', q)) is False
        sud = lati.get((px, pz, 'z', q)) is False
        giro = {(True, False, False, True): 0, (False, True, False, True): 90,
                (False, True, True, False): 180, (True, False, True, False): 270}.get((ovest, est, nord, sud))
        if giro is not None:
            righe.append(f'bab_parapetto_angolo {px} {q} {pz} {giro}')
    return righe


def acqua():
    x = RUSCELLO[1] + 0.5
    righe = ['// Il ruscello: un bab_ruscello per riga, che scorre verso sud (giro 180), sotto la strada; dal bordo di ogni piazza',
             '// cade sulla piazza di sotto (bab_cascata, una sull\'altra), dal mercato fino al fondo valle e al fiume.',
             f'cascata_stretta 52.5 {Q_ALTARE} {SORGENTE - 1} 180  // segnaposto: la sorgente che scende dalla roccia in fondo all\'altare']
    cadute = {riga for riga, _, _ in CADUTE}
    for z in range(SORGENTE, FIUME[0]):
        for q in (Q_ALTARE, Q_TAVERNA, Q_MERCATO, 0):
            if ruscello_in(RUSCELLO[0], z, q) and z not in cadute:
                righe.append(f'bab_ruscello {x:g} {q - 2 if q else -1} {z + 0.5:g} 180')
    for riga, alto, basso in CADUTE:
        base = basso - 2 if basso else -1
        while base < alto - 2:
            righe.append(f'bab_cascata {x:g} {base} {riga + 0.5:g} 180')
            base += 3
    righe.append('// Nel ruscello non si scende: un limite su ogni sua cella, che non si vede e non ferma la camera.')
    for z in range(SORGENTE, FIUME[0]):
        for q in (Q_ALTARE, Q_TAVERNA, Q_MERCATO, 0):
            for xr in RUSCELLO:
                if ruscello_in(xr, z, q):
                    righe.append(f'limite {xr + 0.5:g} {q - 0.5 if q else 0:g} {z + 0.5:g} 0')
    righe.append('// I ponti ad arco: un bab_ponte_largo, largo 4 m, coi parapetti solo ai lati, il piano alla quota della piazza.')
    for z0, q in PONTI:
        righe.append(f'bab_ponte_largo {PONTE_X + 0.5:g} {q - 3} {z0 + 0.5:g} 0')
    return righe


def scale_righe():
    righe = ['// Le scale: bab_gradini_pieno sul pieno di conci (bab_pieno, nelle celle), coi fianchi (bab_gradini_fianco) ai due lati.']
    for gx, gz, base, giro, cel, verso in GRADINI:
        if verso == 'n':
            righe.append(f'bab_gradini_pieno {gx + 0.5:g} {base} {gz + 0.5:g} {giro}')
            for fx in (gx, gx + 3):
                righe.append(f'bab_gradini_fianco {fx} {base} {gz + 0.5:g} {giro}')
        elif verso == 'o':
            righe.append(f'bab_gradini_pieno {gx + 0.5:g} {base} {gz + 2.5:g} {giro}')
            for fz in (gz, gz + 3):
                righe.append(f'bab_gradini_fianco {gx + 0.5:g} {base} {fz} {giro}')
        else:
            righe.append(f'bab_gradini_pieno {gx + 1.5:g} {base} {gz + 0.5:g} {giro}')
            for fz in (gz, gz + 3):
                righe.append(f'bab_gradini_fianco {gx + 1.5:g} {base} {fz} {giro}')
    return righe


def imbocco(c):
    """La prima colonna, da ovest, in cui la galleria sbuca al fondo valle."""
    for x in range(LARGO):
        if c.get((x, GALLERIA_ALTA + 1, GALLERIA[0])) != 'R':
            return x
    return 10


def strutture(c):
    r = ['// La gilda, scavata nello sperone ovest: il portale blu davanti alla porta, a est; il dojo sulla piazza.',
         'bab_portale 17.5 20 72.5 90',
         '// Il dojo: i manichini, le rastrelliere contro il parapetto, il tappeto per i duelli.']
    for z in (61.5, 64.5, 67.5):
        r.append(f'manichino_allenamento 20.5 20 {z:g} 270')
    for z in (57.5, 59.5):                # in fondo al dojo: la via dalla scala alla porta della gilda resta libera
        r.append(f'bab_rastrelliera 24.25 20 {z:g} 90')
    r.append('bab_tappeto 19 20 74 0')
    r.append('// La biblioteca, scavata nello sperone est: il portale blu davanti alla porta, a sud.')
    r.append('bab_portale 85.5 20 66.5 0')
    r.append('// L\'altare in fondo alla grotta: il portale del dungeon contro la roccia, i bracieri grandi, le colonne, le steli,')
    r.append('// i cristalli, l\'altare coi cuscini e i candelabri.')
    r.append('portale 60 27 28.7 180')
    for x, z in ((57.5, 40.5), (62.5, 40.5)):
        r.append(f'bab_braciere_grande {x:g} 27 {z:g} 0')
    for x in (41.5, 63.5):
        for z in (30.5, 34.5, 38.5):
            r.append(f'bab_colonna {x:g} 27 {z:g} 0')
    for x in (57.5, 62.5):
        r.append(f'bab_stele {x:g} 27 28.6 180')
    for x, z in ((57, 33.5), (63, 33.5)):
        r.append(f'bab_cristalli {x:g} 27 {z:g} 0')
    r += ['bab_altare 44.5 27 31.5 0', 'bab_cuscini 45 27 33 0', 'bab_candelabro 43 27 30 0', 'bab_candelabro 48 27 30 0']
    r.append('// La galleria verso il campo base: il portale blu all\'imbocco, nello sperone ovest.')
    r.append(f'bab_portale {imbocco(c) + 0.5:g} 0 {GALLERIA[0] - 0.5:g} 270')
    r.append('// I bracieri ai capi delle scale.')
    for x, y, z in ((59.5, 0, 103.5), (44.5, 23, 67.5), (48.5, 23, 67.5), (46.5, 27, 42.5), (50.5, 27, 42.5)):
        r.append(f'bab_braciere {x:g} {y:g} {z:g} 0')
    r.append('// Il mercato: le tende, i barili, le anfore, la fontana grande, le panchine.')
    for x, z in ((41.5, 79.6), (62.5, 88.5)):     # lontane dai ponti: i pali (SNZ-396) non chiudono la corsia
        r.append(f'bab_tenda_righe {x:g} 16 {z:g} 0')
    r.append('bab_tenda 39.5 16 84.5 0')
    for x, z in ((42, 86.3), (56, 88.3), (38.5, 85.5)):
        r.append(f'barile {x:g} 16 {z:g} 0')
    for x, z in ((49.6, 88.4), (63.4, 85.4), (43.5, 80.5)):
        r.append(f'bab_anfora {x:g} 16 {z:g} 0')
    r.append('bab_fontana 58.5 16 86.5 0')
    for pezzo, x, y, z, giro in (('bab_panchina_schienale', 44.5, 16, 88.5, 0), ('bab_panchina', 61.5, 16, 83.5, 0),
                                 ('bab_panchina', 36.5, 23, 67.5, 0), ('bab_panchina', 89.5, 20, 85.5, 0),
                                 ('bab_panchina', 74.5, 0, 108.5, 0)):
        r.append(f'{pezzo} {x:g} {y:g} {z:g} {giro}')
    return r


_ROCCIA = None


def roccia_cache():
    global _ROCCIA
    if _ROCCIA is None:
        _ROCCIA = roccia()
    return _ROCCIA


def fiume_righe():
    r = ['// Il fiume non si attraversa: un limite lungo la riva, attorno al molo.']
    for x in range(1, LARGO - 1):
        if not MOLO[0] <= x <= MOLO[2]:
            r.append(f'limite {x + 0.5:g} 0 {FIUME[0] + 0.5:g} 0')
    for z in range(FIUME[0], MOLO[3] + 2):
        r.append(f'limite {MOLO[0] - 0.5:g} 0 {z + 0.5:g} 0')
        r.append(f'limite {MOLO[2] + 1.5:g} 0 {z + 0.5:g} 0')
    for x in range(MOLO[0], MOLO[2] + 1):
        r.append(f'limite {x + 0.5:g} 0 {MOLO[3] + 1.5:g} 0')
    r.append('// Il molo del pescatore: le tavole (bab_molo) sull\'acqua bassa; sulla riva il banco sotto la tenda, le reti, le casse.')
    for x in range(MOLO[0], MOLO[2] + 1):
        for z in range(MOLO[1], MOLO[3] + 1):
            r.append(f'bab_molo {x + 0.5:g} -1 {z + 0.5:g} {(x + z) % 2 * 180}')
    r += ['bab_bancone_legno 88.5 0 108.5 90', 'bab_tenda 88.5 0 108.5 90', 'bab_casse_pesce 88.5 0.875 107.5 80',
          'bab_casse_pesce 90.4 0 106.6 0', 'bab_cassa 90.4 0 108.4 15', 'bab_botte 90.5 0 105.3 0',
          'bab_rete_mucchio 81.4 0 108.8 0', 'bab_rete_mucchio 85.6 0 108.6 200']
    r.append('// Oltre il fiume le montagne lontane e la riva bassa con le palme.')
    for i, x in enumerate(range(0, LARGO + 1, 19)):
        r.append(f'crinale_{"ab"[i % 2]} {x} 0 {PROFONDO - 1} 0')
    for i, x in enumerate(range(2, LARGO - 1, 3)):
        r.append(f'bab_palma_alta {x + 0.5:g} 0 {RIVA[0] + 0.5:g} {i * 47 % 360}')
    r.append('// Sopra i 31 m il monte continua con le cime (solo da vedere): la vetta alta dietro l\'altare.')
    for x, z, giro, scala in ((12, 50, 180, 1.2), (30, 26, 180, 1.3), (72, 26, 180, 1.3), (86, 50, 180, 1.2),
                              (4, 86, 270, 1.1), (92, 86, 90, 1.1)):
        r.append(f'vetta_larga {x} 0 {z} {giro} scala {scala:g}')
    r.append('vetta_alta 52 0 14 180 scala 2.2')
    r.append('// Le palme sulle creste degli speroni, ai due lati, fino al fiume: chiudono la vista oltre il bordo.')
    roc = roccia_cache()
    for xc in (1, LARGO - 2):
        for z in range(0, PROFONDO, 2):
            cima = max([s for s in range(STRATI) if (xc, s, z) in roc] + [-1])
            if cima < CIELO - 2:
                r.append(f'bab_palma_alta {xc + 0.5:g} {cima + 1 if cima >= 0 else 0} {z + 0.5:g} {(xc + z) * 47 % 360}')
    return r


# Pochi pezzi diversi, mescolati: ogni pezzo in più è una chiamata di disegno in più in ogni blocco di 16 m in cui compare.
ALTE = ['bab_cipresso', 'bab_alberello_fiorito', 'bab_cipresso', 'bab_alberello_fiorito']
FIORI = ['bab_cespuglio_giallo', 'bab_cespuglio_lilla', 'bab_cespuglio_giallo', 'bab_cespuglio_lilla', 'bab_cespuglio_giallo',
         'bab_cespuglio_lilla', 'bab_cespuglio_lilla']


def vicino_passaggio(x, z, q):
    for dx in (-1, 0, 1):
        for dz in (-1, 0, 1):
            if (x + dx, z + dz) in SU_SCALA or edificio_in(x + dx, z + dz, q) or in_ponte(x + dx, z + dz, q):
                return True
    return False


def giardini(fuori):
    """I giardini pensili: il prato su tutto il giardino (nelle celle), la siepe a tratti sul bordo, gli alberi alti agli
    angoli e qua e là, i fiori mescolati a caso (non in fila)."""
    r = ['// I giardini: le siepi a tratti sul bordo, le piante alte, i fiori mescolati.']
    for i, (x0, z0, x1, z1, q) in enumerate(GIARDINI):
        for x in range(x0, x1 + 1):
            for z in range(z0, z1 + 1):
                if fuori.get((x, q, z)) == 'A':
                    # L'aiuola: la terra a zolle col suo cespuglio fiorito.
                    r.append(f'{FIORI[k % 7]} {x + 0.5:g} {q} {z + 0.5:g} {k % 360}')
                    continue
                if fuori.get((x, q, z)) != 'e':
                    continue
                k = caso(x, z, q, i)
                angolo = x in (x0, x1) and z in (z0, z1)
                bordo = x in (x0, x1) or z in (z0, z1)
                if vicino_passaggio(x, z, q):
                    if k % 3 == 0:
                        r.append(f'{FIORI[k % 7]} {x + 0.3 + (k >> 4) % 5 / 10:g} {q} {z + 0.3 + (k >> 8) % 5 / 10:g} {k % 360}')
                elif angolo:
                    r.append(f'{ALTE[(k >> 3) % 3]} {x + 0.5:g} {q} {z + 0.5:g} {k % 360}')
                elif bordo and k % 3 == 0:
                    r.append(f'bab_siepe {x + 0.5:g} {q} {z + 0.5:g} 0')
                elif k % 9 == 0:
                    r.append(f'{ALTE[k % 4]} {x + 0.5:g} {q} {z + 0.5:g} {k % 360}')
                elif k % 2 == 0:
                    r.append(f'{FIORI[k % 7]} {x + 0.3 + (k >> 4) % 5 / 10:g} {q} {z + 0.3 + (k >> 8) % 5 / 10:g} {k % 360}')
    return r


def verde_che_ricade(cime, fuori):
    """Il verde che ricade dal fronte delle piazze a sbalzo (sotto il parapetto) e dai tetti sotto il cielo, coi giardini
    sui tetti di taverna e alchimista."""
    r = ['// Il verde che ricade dal fronte delle piazze, sotto il parapetto.']
    k = 0
    for _, rett, q, _, _ in PIAZZE:
        for x0, z0, x1, z1 in rett:
            for x in range(x0, x1 + 1):
                z = z1 + 1
                if edificio_in(x, z):
                    continue               # sotto c'è il tetto di una bottega (il fabbro): il verde passerebbe dentro
                if x % 2 or fuori.get((x, q - 1, z1)) not in ('O', 'S') or (x, z) in SU_SCALA or cammina(cime, x, z, q):
                    continue
                if (x, q - 1, z) in fuori or (x, q, z) in fuori:
                    continue
                pezzo = ('bab_cascata_verde', 'bab_ricadente_fiori', 'bab_ricadente', 'bab_cascata_verde')[k % 4]
                r.append(f'{pezzo} {x + 0.5:g} {q} {z1 + 0.5:g} 180')
                k += 1
    r.append('// I giardini sui tetti di taverna e alchimista: le piante alte e i fiori sul tetto (senza prato: niente gradino di 1/16); il verde che ricade dal fronte.')
    for nome, x0, z0, giro, q in EDIFICI:
        if q != Q_TAVERNA:
            continue
        w, d = MISURE.get(nome, (14, 16))
        if giro in (90, 270):
            w, d = d, w
        tetto = q + 6
        for x in range(x0 + 1, x0 + w - 1):
            for z in range(z0 + 1, z0 + d - 2):
                kk = caso(x, z, 7)
                if kk % 11 == 0:
                    r.append(f'{ALTE[kk % 4]} {x + 0.5:g} {tetto:g} {z + 0.5:g} {kk % 360}')
                elif kk % 3 == 0:
                    r.append(f'{FIORI[kk % 7]} {x + 0.5:g} {tetto:g} {z + 0.5:g} {kk % 360}')
    return r


def edifici():
    return [f'{nome} {x} {z} {giro}' + (f' quota {q}' if q else '') for nome, x, z, giro, q in EDIFICI]


def testo():
    c, cime = celle()
    fuori = pavimenta(vesti(c))
    righe = [
        'sanzen-livello 1',
        '// La città babilonese sulla montagna (SNZ-363), dalla sagoma approvata il 18/12 (a3268d1f): mezza scavata nel monte e mezza',
        '// fuori, su piazze sospese nel vuoto attaccate alla parete (+16, +20, +23, +27), col ruscello che scende in mezzo fino al',
        '// fiume largo, che non si attraversa. Lo scrive prova/genera_citta_babilonese_livello.py: non si ritocca a mano.',
        '// I pezzi della montagna e dei giardini sono di SNZ-382. segnaposto: cascata_stretta per la sorgente nella grotta dell\'altare.',
        'nome citta',
        'tipo citta',
        'ambiente aperto autunno',
        'seme 363',
        f'dimensioni {LARGO} {STRATI} {PROFONDO}',
        '',
        'legenda',
        'R bab_roccia',
        'O bab_pieno',
        'S bab_soletta',
        'K bab_lastricato',
        'L bab_lastricato',
        'U bab_lastricato_consumato',
        'G bab_lastricato_scolo',
        'a bab_lastricato_bordo 0',
        'b bab_lastricato_bordo 90',
        'c bab_lastricato_bordo 180',
        'd bab_lastricato_bordo 270',
        'Y bab_mosaico',
        '5 bab_mosaico_fascia 0',
        '6 bab_mosaico_fascia 90',
        '7 bab_mosaico_fascia 180',
        '8 bab_mosaico_fascia 270',
        'e bab_prato',
        'A bab_aiuola',
        'p bab_passaggio',
        'w laghetto',
        'q laghetto_basso',
        '',
    ]
    usati = set(fuori.values())
    righe = [r for r in righe if not (len(r) > 2 and r[1] == ' ' and r[0] not in usati and r[2:].startswith(('bab_', 'laghetto')))]
    for s in range(STRATI):
        if not any(k[1] == s for k in fuori):
            continue
        righe.append(f'strato {s}')
        for z in range(PROFONDO):
            righe.append(''.join(fuori.get((x, s, z), '.') for x in range(LARGO)))
        righe.append('')
    righe += ['semina', 'bab_felce 0.05 su bab_prato', '']
    righe.append('edifici')
    righe.extend(edifici())
    righe.append('')
    righe.append('copie')
    for parte in (acqua(), fiume_righe(), scale_righe(), strutture(c), giardini(fuori), verde_che_ricade(cime, fuori),
                  parapetti(cime, c)):
        righe.extend(parte)
    righe.append('// La galleria verso il campo base è chiusa sul bordo da un limite, oltre le celle dell\'uscita.')
    for z in range(GALLERIA[0], GALLERIA[1] + 1):
        righe.append(f'limite 0 0 {z + 0.5:g} 0')
    righe.append('')
    righe.append('marcatori')
    righe.append(f'uscita ovest 0 1 {GALLERIA[0]}  // la galleria nello sperone ovest, in fondo valle: il passaggio verso il campo base')
    righe.append('inizio 79 1 107  // in fondo valle, verso il molo')
    righe.append(f'portale 60 {Q_ALTARE + 1} 31  // davanti al portale del dungeon, in fondo all\'altare')
    # SNZ-416: la persona va all'altare coi cuscini, a 16 m dall'arco: anche lì il portale invita (il primo marcatore resta l'arrivo).
    righe.append(f'portale 44 {Q_ALTARE + 1} 34  // davanti all\'altare coi cuscini: anche da qui si sceglie la classe e si entra (SNZ-416)')
    righe.append(f'// lo spazio dell\'orologio (SNZ-135): x {OROLOGIO[0]}-{OROLOGIO[2]}, z {OROLOGIO[1]}-{OROLOGIO[3]}, sul mercato; qui non va niente')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
    print(os.path.relpath(USCITA, os.path.join(QUI, '..')).replace(os.sep, '/'))
