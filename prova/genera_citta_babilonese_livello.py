"""La città babilonese nel gioco (SNZ-363): scrive gioco/livelli/citta/citta.livello, la città in cui si arriva dal campo base.

È la pianta approvata dalla persona (proposta snz-355-citta-babilonese, revisione 2; SNZ-355, commenti 2719, 2722 e 2724),
costruita coi pezzi babilonesi di SNZ-357 (`bab_*`): sei terrazze a quote di 3 m, dal fondo (0) alla terrazza dell'altare
(+15), collegate da scalinate larghe 10 m che si alternano ai due lati del ruscello; il ruscello scende in mezzo alla città con
le cascatelle fra una terrazza e l'altra e un ponte ad arco a ogni terrazza; in fondo il fiume largo, che non si attraversa, col
molo del pescatore, e dall'altra parte la riva bassa con le palme. Nel fianco ovest, accanto alla taverna, la galleria verso il
campo base (l'uscita del luogo). In cima l'altare col portale del dungeon.

Le botteghe e la taverna sono gli edifici di SNZ-158 (`edifici/citta_*`), in quota sulle terrazze. Gli edifici senza interno
(gilda, biblioteca, case, torre) sono per ora volumi di muro babilonese coi loro portali: i segnaposto, scritti nelle righe
`// segnaposto` del file, si sostituiscono quando arrivano gli interni.

Il nome del luogo resta `citta` (il salvataggio, le uscite e le prove lo cercano così). Si rilancia uguale:

    python prova/genera_citta_babilonese_livello.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'gioco', 'livelli', 'citta', 'citta.livello')

# SNZ-363, dopo la prova della persona: la città sta sospesa sul fianco della montagna, ALZO metri sopra la valle vera; sotto la
# terrazza più bassa la parete di roccia scende al fondo valle, col fiume largo e il molo, a cui porta la scalinata lungo la parete.
ALZO = 10
LARGO, PROFONDO, STRATI = 96, 150, 32
CIELO = STRATI - 1               # la cella più alta: i livelli hanno al più 32 strati
FIANCO = 2                       # la roccia sui fianchi est e ovest, in celle (in alto e attorno alla galleria FIANCO_ALTO)
FIANCO_ALTO = 4
MONTE = 6                        # la parete della montagna a nord, in celle
MONTE_ALTO = CIELO               # fin dove sale la parete della montagna, dietro l'altare, in strati
VALLE = (122, 131)               # le righe del fondo valle, ai piedi della parete: la riva erbosa
FIUME = (132, 145)               # le righe del fiume: largo 14 m, chiude la valle e non si attraversa
RIVA = (146, 149)                # l'altra riva, bassa, con le palme
# La galleria verso il campo base: nel fianco ovest, ai piedi della parete sotto la taverna, al fondo valle (il passaggio del
# luogo; LevelCheck vuole le uscite di un luogo aperto alla quota 0). Dalla piazza ci si scende con la scalinata a ovest.
GALLERIA = range(126, 128)
GALLERIA_ALTA = 4                # la galleria scavata nella roccia del fianco: alta 4 m
# Le terrazze: prima riga, ultima riga, quota del piano (in metri, dal fondo valle).
TERRAZZE = [(6, 21, ALZO + 15), (22, 39, ALZO + 12), (40, 59, ALZO + 9), (60, 77, ALZO + 6), (78, 97, ALZO + 3), (98, 121, ALZO)]
RUSCELLO = (47, 48)              # le colonne del ruscello: due celle, un bab_ruscello
# Le scalinate: (prima colonna, prima riga a nord, quota da cui partono). Due scalinata_larga affiancate: 10 m per 6.
SCALINATE = [(34, 98, ALZO), (52, 78, ALZO + 3), (34, 60, ALZO + 6), (52, 40, ALZO + 9), (34, 22, ALZO + 12)]
# I ponti sul ruscello: (prima riga, quota). Due bab_ponte affiancati, dalla colonna 46 alla 50, larghi 4 righe in tutto.
# Al fondo il ruscello scorre al piano della piazza: lì il passaggio è lastricato.
PONTI = [(106, ALZO), (114, ALZO), (88, ALZO + 3), (68, ALZO + 6), (50, ALZO + 9), (30, ALZO + 12), (12, ALZO + 15)]
PONTE_X = 46
OROLOGIO = (52, 108, 56, 112)    # lo spazio dell'orologio della città (SNZ-135): x0, z0, x1, z1 esclusi; qui non va niente

# Le botteghe in quota: (edificio, x, z, giro, quota). Il file è largo 14 e profondo 16; a 180 la porta guarda a sud.
BOTTEGHE = [
    ('citta_fabbro', 4, 78, 180, ALZO + 3), ('citta_erborista', 18, 78, 180, ALZO + 3),
    ('citta_bottega', 64, 78, 180, ALZO + 3), ('citta_alchimista', 78, 78, 180, ALZO + 3),
    ('citta_taverna', 8, 98, 270, ALZO),   # 16 × 21 girata: la porta guarda a est, sulla piazza
    ('citta_gilda', 14, 40, 0, ALZO + 9),      # 29 × 14, la porta a sud sulla piazza della gilda (prova/genera_citta_babilonese_interni.py)
    ('citta_biblioteca', 18, 22, 0, ALZO + 12),  # 14 × 14, la porta a sud
]
# I tetti piani di gilda e biblioteca, coi merli sul fronte: x0, x1, ultima riga, quota del tetto.
TETTI = [(14, 42, 53, ALZO + 9 + 6), (18, 31, 35, ALZO + 12 + 6)]

# I volumi segnaposto: x0, z0, x1, z1 (comprese), altezza in strati, nome. Muro babilonese, i merli in cima.
VOLUMI = [
    (68, 98, 90, 106, 5, 'Case del fondo'),
    (20, 60, 31, 68, 6, 'Case delle corti'),
    (4, 22, 16, 30, 6, 'Case alte'),
    (80, 22, 89, 29, 8, 'Torre'),
]
ROCCE = [(80, 40, 91, 55, 10), (4, 6, 23, 21, 16), (80, 6, 91, 21, 16)]   # gli speroni: x0, z0, x1, z1, altezza
# La roccia sopra: x0, z0, x1, z1 (comprese), primo e ultimo strato. Sopra la terrazza dell'altare la montagna sporge (l'altare
# sta sotto la roccia, nella montagna); gilda e biblioteca hanno la roccia sul retro del tetto, incassate nel fianco.
MASSI = [
    (24, 6, 44, 9, CIELO, CIELO), (52, 6, 79, 9, CIELO, CIELO),
    (14, 40, 42, 45, ALZO + 9 + 7, ALZO + 9 + 11),
    (18, 22, 31, 27, ALZO + 12 + 7, CIELO),
]
# La scalinata lungo la parete, dalla piazza al fondo valle: il pianerottolo in cima (x0, x1) e i bab_gradini (2 m l'uno, 1 m
# di salto) che scendono verso est nelle righe SCESA, fino alla riva.
SCESA = (122, 124)
# Le due scalinate: verso est, al molo, e verso ovest, alla galleria. Il pianerottolo in cima, la colonna del primo gradino,
# il verso in cui scendono.
SCESE = [((50, 52), 53, 1), ((40, 42), 39, -1)]
# I prati (terreno_erba, con le felci e i cespugli seminati): x0, z0, x1, z1, comprese. Su ogni terrazza, e il fondo valle è tutto prato.
VERDE = [(4, 60, 18, 70), (52, 66, 70, 76), (76, 60, 92, 77), (64, 48, 76, 58),
         (24, 10, 31, 20), (35, 10, 44, 17), (76, 12, 79, 20),
         (54, 24, 66, 32), (70, 32, 88, 38),
         (64, 40, 78, 45), (4, 55, 12, 59),
         (20, 71, 32, 76),
         (33, 79, 43, 86), (57, 87, 63, 92),
         (68, 109, 74, 120), (76, 110, 92, 120), (27, 114, 33, 120)]
DOJO = (4, 40, 13, 53)


def quota_di(z):
    for z0, z1, q in TERRAZZE:
        if z0 <= z <= z1:
            return q
    return None


def dentro(x, z, r):
    return r[0] <= x <= r[2] and r[1] <= z <= r[3]


def fianco(z):
    """Le celle di roccia del fianco: più larghe in alto, dove la città entra nella montagna."""
    return FIANCO_ALTO if z < 60 else FIANCO


def bordo(x, z):
    """L'altezza della roccia in quella colonna (la cima, in strati), o None."""
    if z >= RIVA[0]:
        return None
    if x < fianco(z) and z in GALLERIA:
        return None
    if z < MONTE:
        return MONTE_ALTO
    if x < fianco(z) or x >= LARGO - fianco(z):
        # La parete dei fianchi sale ben sopra la terrazza: dalla terrazza più alta si guarda ancora dentro la montagna.
        return CIELO
    for r in ROCCE:
        if dentro(x, z, r):
            return min(quota_di(z) + r[4], CIELO)
    return None


def valle(z):
    return VALLE[0] <= z <= VALLE[1]


def scesa(x, z):
    """La colonna della scalinata lungo la parete: il pianerottolo in cima o un gradino, con la sua quota in cima."""
    if not SCESA[0] <= z <= SCESA[1]:
        return None
    for (c0, c1), primo, verso in SCESE:
        if c0 <= x <= c1:
            return ALZO
        passi = (x - primo) * verso
        if 0 <= passi < 2 * ALZO:
            return ALZO - 1 - passi // 2
    return None


def ponte_di(z):
    for z0, q in PONTI:
        if z0 <= z < z0 + 4:
            return q
    return None


def in_ponte(x, z):
    """Se la colonna è di un ponte ad arco (al fondo il passaggio è lastricato, non è un ponte)."""
    return bool(ponte_di(z)) and PONTE_X <= x <= PONTE_X + 4


def fiume(x, z):
    return FIUME[0] <= z <= FIUME[1] and bordo(x, z) is None


def ruscello(x, z):
    """Se lì scorre il ruscello (non dove c'è un passaggio lastricato al fondo)."""
    if x not in RUSCELLO:
        return False
    return quota_di(z) is not None and ponte_di(z) is None or valle(z)


def volume(x, z):
    for v in VOLUMI:
        if dentro(x, z, v):
            return v
    return None


def cima(x, z):
    """Dove si cammina in quella colonna, in metri, o None (roccia, acqua, sotto un arco)."""
    if bordo(x, z) is not None or fiume(x, z) or ruscello(x, z) or z >= RIVA[0]:
        return None
    if in_ponte(x, z) and PONTE_X < x < PONTE_X + 4:
        return None
    if valle(z):
        q = scesa(x, z)
        return 0 if q is None else (q if q == ALZO else None)
    return quota_di(z)


def nascosta(x, z):
    """Una colonna di roccia del bordo che nessuno vede: tutte le vicine, anche in diagonale, sono roccia del bordo o fuori dal
    luogo. Resta vuota: la roccia che nasconde il bordo è quella dello strato di dentro (meno pezzi da disegnare)."""
    for dx in (-1, 0, 1):
        for dz in (-1, 0, 1):
            vx, vz = x + dx, z + dz
            if 0 <= vx < LARGO and 0 <= vz < PROFONDO and bordo(vx, vz) is None:
                return False
    return True


def celle():
    pieno = {}
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = bordo(x, z)
            if alto is not None and nascosta(x, z):
                continue
            if alto is not None:
                for s in range(0, alto + 1):
                    pieno[(x, s, z)] = 'B'
                continue
            if z >= RIVA[0]:
                pieno[(x, 0, z)] = 'e'
                continue
            if fiume(x, z):
                pieno[(x, 0, z)] = 'q' if dentro(x, z, MOLO_BASSO) else 'w'
                continue
            if valle(z):
                q = scesa(x, z)
                if q is not None:
                    # La scalinata lungo la parete: il pieno di roccia sotto il gradino (il gradino lo mettono le copie).
                    for s in range(0, q + 1):
                        pieno[(x, s, z)] = 'C'
                    if q == ALZO:
                        pieno[(x, q, z)] = 'K'
                elif not ruscello(x, z):
                    pieno[(x, 0, z)] = 'e'
                    if x < fianco(z) and z in GALLERIA:
                        # La galleria scavata nel fianco: la roccia sopra, alta GALLERIA_ALTA, fino alla cima della parete.
                        pieno[(x, 0, z)] = 'K'
                        for s in range(1 + GALLERIA_ALTA, CIELO + 1):
                            pieno[(x, s, z)] = 'B'
                continue
            q = quota_di(z)
            if ruscello(x, z):
                # Il letto del ruscello sta 1 m sotto la strada: il pezzo lo mettono le copie, sotto c'è la terrazza.
                for s in range(0, q - 1):
                    pieno[(x, s, z)] = 'C'
                continue
            if in_ponte(x, z):
                # Il ponte ad arco scavalca il ruscello dalla colonna 46 alla 50: lo regge da sé, sotto la terrazza.
                for s in range(0, q - 2):
                    pieno[(x, s, z)] = 'C'
                continue
            for s in range(0, q):
                pieno[(x, s, z)] = 'C'
            verde = any(dentro(x, z, r) for r in VERDE)
            pieno[(x, q, z)] = 'e' if verde else 'K'
            v = volume(x, z)
            if v:
                for s in range(q + 1, q + 1 + v[4]):
                    pieno[(x, s, z)] = 'M'

    for x0, z0, x1, z1, s0, s1 in MASSI:
        for x in range(x0, x1 + 1):
            for z in range(z0, z1 + 1):
                for s in range(s0, s1 + 1):
                    pieno[(x, s, z)] = 'B'
    return pieno


A = ALZO
MOLO_BASSO = (82, 132, 84, 135)  # sotto il pontile l'acqua bassa, come nel campo base


PIENI = {'B', 'C', 'M'}
SOLIDI = PIENI | {'K', 'e'}


def scolpisci(pieno):
    """Veste di muro babilonese le celle piene che si vedono (una delle sei vicine non è piena); le altre restano contenimento."""
    fuori = {}
    cime = {}
    for (x, s, z), c in pieno.items():
        if c in ('C', 'K', 'e'):
            cime[(x, z)] = max(cime.get((x, z), -1), s)
    for (x, s, z), c in pieno.items():
        if c not in PIENI or c == 'B':
            # La roccia del bordo resta piena: è lei che nasconde ciò che c'è oltre, da ogni quota.
            fuori[(x, s, z)] = c
            continue
        vista = False
        for dx, ds, dz in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
            vx, vs, vz = x + dx, s + ds, z + dz
            if vs < 0 or not (0 <= vx < LARGO and 0 <= vz < PROFONDO):
                continue
            if pieno.get((vx, vs, vz)) not in SOLIDI:
                vista = True
                break
        # Sotto la città la roccia della parete (contenimento); sopra il muro babilonese. Le celle nascoste vicino alla cima
        # restano, dello stesso pezzo (un vuoto subito sotto una terrazza sarebbe un posto in cui finire, per la fisica); quelle più
        # giù, che nessuno vede né tocca, non si scrivono: sotto la città il pieno è vuoto, e senza pavimento.
        # Sul bordo del luogo la colonna resta piena: è il bordo che si guarda da fuori.
        if c == 'C' and not vista and s < cime[(x, z)] - 2 and 0 < x < LARGO - 1 and 0 < z < PROFONDO - 1:
            continue
        fuori[(x, s, z)] = 'C' if s < ALZO else 'F'
    # Il bordo delle terrazze verso il vuoto: la lastra col bordo blu, girata verso il salto.
    for (x, s, z), c in list(fuori.items()):
        if c != 'K' or s == 0:
            continue
        for dx, dz, segno in ((0, 1, '3'), (1, 0, '4'), (-1, 0, '2'), (0, -1, '1')):
            vx, vz = x + dx, z + dz
            if not (0 <= vx < LARGO and 0 <= vz < PROFONDO):
                continue
            vicino = cima(vx, vz)
            if bordo(vx, vz) is None and (vicino is None or vicino < s) and not ruscello(vx, vz) and not in_ponte(vx, vz):
                fuori[(x, s, z)] = segno
                break
    return fuori


# I pavimenti di SNZ-376: le piazze di mosaico blu, con la fascia di rosette sul bordo; le strade di lastricato, col cordolo
# dove incontrano un prato, la variante consumata mescolata e uno scolo qua e là. Il bordo delle terrazze sul vuoto resta
# bab_terrazza_bordo, la fascia blu che corre lungo tutta la città.
PIAZZE = [(24, 6, 79, 21), (51, 107, 66, 121)]   # la terrazza dell'altare e la piazza del mercato, attorno all'orologio
FASCIA = {(0, -1): '5', (-1, 0): '6', (0, 1): '7', (1, 0): '8'}     # bab_mosaico_fascia girata verso il lato fuori dalla piazza
CORDOLO = {(0, -1): 'a', (-1, 0): 'b', (0, 1): 'c', (1, 0): 'd'}    # bab_lastricato_bordo girato verso il prato


def pavimenta(fuori):
    """Riveste le celle calpestabili (bab_terrazza) coi pavimenti di SNZ-376."""
    for (x, s, z), c in list(fuori.items()):
        if c != 'K':
            continue
        piazza = s > 0 and any(dentro(x, z, r) for r in PIAZZE)
        if piazza:
            fuori[(x, s, z)] = 'Y'
            for (dx, dz), segno in FASCIA.items():
                if fuori.get((x + dx, s, z + dz)) == 'K' and not any(dentro(x + dx, z + dz, r) for r in PIAZZE):
                    fuori[(x, s, z)] = segno
                    break
            continue
        segno = None
        for (dx, dz), cordolo in CORDOLO.items():
            if fuori.get((x + dx, s, z + dz)) == 'e':
                segno = cordolo
                break
        if segno is None:
            h = (x * 73856093 ^ z * 19349663 ^ s * 83492791) % 97
            segno = 'G' if h < 2 else 'U' if h < 30 else 'L'
        fuori[(x, s, z)] = segno
    return fuori


def arrivi():
    """I lati da cui si arriva in cima a una scalinata: lì niente parapetto."""
    lati = set()
    for x0, z0, _ in SCALINATE:
        for x in range(x0, x0 + 10):
            lati.add(((x, z0 - 1), (x, z0)))
    for (c0, c1), primo, verso in SCESE:
        for x in range(c0, c1 + 1):
            lati.add(((x, SCESA[0] - 1), (x, SCESA[0])))
            lati.add(((x, SCESA[0]), (x, SCESA[0] - 1)))
        for z in range(SCESA[0], SCESA[1] + 1):
            lati.add(((primo - verso, z), (primo, z)))
    return lati


# Il muretto basso, che si salta (SNZ-363): due bab_muro_basso ridotti a 0,6 m per lato di cella, dentro la cella alta. È alto
# meno di quanto si sale (LevelMeasures.Climb), e ferma la camera: sopra non c'è la scatola che impedisce il salto (LevelGuards).
MURETTO = 0.6
# Dove il salto è più alto di così (la parete sulla valle, la scalinata lungo la parete) il parapetto alto, che non si salta.
SALTO_LIBERO = 6


def parapetti():
    """Su ogni lato da cui si cadrebbe, fra una colonna e la vicina più bassa (anche il ruscello): il muretto basso, o il
    parapetto alto sopra la parete della valle."""
    righe = []
    liberi = arrivi()
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = cima(x, z)
            if not alto or volume(x, z):
                continue
            for dx, dz in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                vx, vz = x + dx, z + dz
                if bordo(vx, vz) is not None or ((x, z), (vx, vz)) in liberi or volume(vx, vz):
                    continue
                if in_ponte(x, z) or in_ponte(vx, vz):
                    continue   # il ponte ha i suoi parapetti
                vicino = cima(vx, vz)
                if vicino is None:
                    vicino = alto - 1 if ruscello(vx, vz) and not valle(vz) else -1
                if vicino >= alto:
                    continue
                if alto - vicino > SALTO_LIBERO:
                    if dz:
                        righe.append(f'bab_parapetto {x + 0.5:g} {alto} {z + max(dz, 0)} 0')
                    else:
                        righe.append(f'bab_parapetto {x + max(dx, 0)} {alto} {z + 0.5:g} 90')
                    continue
                for lungo in (0.25, 0.75):
                    if dz:
                        dentro_z = z + max(dz, 0) - dz * MURETTO / 2
                        righe.append(f'bab_muro_basso {x + lungo:g} {alto} {dentro_z:g} 0 scala {MURETTO:g}')
                    else:
                        dentro_x = x + max(dx, 0) - dx * MURETTO / 2
                        righe.append(f'bab_muro_basso {dentro_x:g} {alto} {z + lungo:g} 90 scala {MURETTO:g}')
    return righe


def acqua():
    righe = ['// Il ruscello: un bab_ruscello per riga, che scorre verso sud (giro 180), 1 m sotto la strada; fra una terrazza e',
             '// l\'altra la cascatella (bab_cascata) nella prima riga di sotto. In cima la cascata scende dalla parete; in fondo il',
             '// ruscello cade dalla parete della valle (quattro cascatelle una sull\'altra) e corre nel prato fino al fiume.']
    x = RUSCELLO[1] + 0.5
    for z0, z1, q in TERRAZZE:
        letto = q - 2
        for z in range(z0, z1 + 1):
            if not ruscello(RUSCELLO[0], z):
                continue
            if z == z0 and z0 > TERRAZZE[0][0]:
                righe.append(f'bab_cascata {x:g} {letto} {z + 0.5:g} 180')
            else:
                righe.append(f'bab_ruscello {x:g} {letto} {z + 0.5:g} 180')
    for base in range(ALZO - 5, -2, -3):
        righe.append(f'bab_cascata {x:g} {base} {VALLE[0] + 0.5:g} 180')
    for z in range(VALLE[0] + 1, VALLE[1] + 1):
        righe.append(f'bab_ruscello {x:g} -1 {z + 0.5:g} 180')
    righe.append(f'cascata_stretta 48 {ALZO + 15} {MONTE - 4} 0  // segnaposto: la cascata alta della parete')
    righe.append('// Nel ruscello non si scende: un limite su ogni sua cella (fuori dai ponti), che non si vede e non ferma la camera.')
    for z in range(PROFONDO):
        if not ruscello(RUSCELLO[0], z) or ponte_di(z):
            continue
        q = 0 if valle(z) else quota_di(z)
        for xr in RUSCELLO:
            # Sopra le sponde del ruscello, mezzo metro sotto la strada: fra il limite e la sponda non entra nessuno.
            righe.append(f'limite {xr + 0.5:g} {q - 0.5 if q else 0:g} {z + 0.5:g} 0')
    righe.append('// I ponti ad arco: due bab_ponte affiancati, il piano alla quota della terrazza.')
    for z0, q in PONTI:
        for dz in (0, 2):
            righe.append(f'bab_ponte {PONTE_X + 0.5:g} {q - 3} {z0 + dz + 0.5:g} 0')
    return righe


def fiume_righe():
    righe = ['// Il fiume non si attraversa: un limite lungo la riva, attorno al molo.']
    for x in range(FIANCO, LARGO - FIANCO):
        if MOLO_BASSO[0] <= x <= MOLO_BASSO[2]:
            continue
        righe.append(f'limite {x + 0.5:g} 0 {FIUME[0] + 0.5:g} 0')
    for z in range(FIUME[0], MOLO_BASSO[3] + 2):
        righe.append(f'limite {MOLO_BASSO[0] - 0.5:g} 0 {z + 0.5:g} 0')
        righe.append(f'limite {MOLO_BASSO[2] + 1.5:g} 0 {z + 0.5:g} 0')
    for x in range(MOLO_BASSO[0], MOLO_BASSO[2] + 1):
        righe.append(f'limite {x + 0.5:g} 0 {MOLO_BASSO[3] + 1.5:g} 0')
    righe.append('// Il molo del pescatore, in fondo alla valle: le tavole del molo (bab_molo, nelle celle); sulla riva il suo banco di legno sotto la tenda, le reti, le casse.')
    # Le tavole (bab_molo) sopra l'acqua bassa, come il pontile di prima: la copia sta 1 m sotto, il piano a quota 0.
    for x in range(MOLO_BASSO[0], MOLO_BASSO[2] + 1):
        for z in range(MOLO_BASSO[1], MOLO_BASSO[3] + 1):
            righe.append(f'bab_molo {x + 0.5:g} -1 {z + 0.5:g} {(x + z) % 2 * 180}')
    righe.append('bab_bancone_legno 88.5 0 130.5 90')
    righe.append('bab_tenda 88.5 0 130.5 90')
    righe.append('bab_casse_pesce 88.5 0.875 129.5 80')
    righe.append('bab_casse_pesce 90.4 0 128.6 0')
    righe.append('bab_cassa 90.4 0 130.4 15')
    righe.append('bab_botte 90.5 0 127.3 0')
    righe.append('bab_rete_mucchio 81.4 0 130.8 0')
    righe.append('bab_rete_mucchio 85.6 0 130.6 200')
    righe.append('// Oltre il fiume le montagne lontane: i crinali e le vette del campo base, solo da vedere, sul bordo a sud.')
    for i, x in enumerate(range(0, LARGO + 1, 19)):
        righe.append(f'crinale_{"ab"[i % 2]} {x} 0 {PROFONDO - 1} 0')
    righe.append(f'vetta_alta 30 0 {PROFONDO - 1} 0')
    righe.append(f'vetta_larga 76 0 {PROFONDO - 1} 0')
    righe.append('// L\'altra riva, bassa: le palme alte chiudono la vista.')
    for i, x in enumerate(range(2, LARGO - 1, 3)):
        righe.append(f'bab_palma_alta {x + 0.5:g} 0 {RIVA[0] + 0.5:g} {i * 47 % 360}')
    return righe


def scesa_righe():
    """Le scalinate lungo la parete, dalla piazza del mercato al fondo valle: bab_gradini larghi 3 m (girati di 90 scendono
    verso est, di 270 verso ovest); sul lato della valle il loro fianco (bab_gradini_fianco), dall'altro la parete."""
    righe = ['// Le scalinate lungo la parete della valle: dai pianerottoli in cima, ai lati della cascata, scendono alla riva;',
             '// verso est al molo del pescatore, verso ovest alla galleria del campo base.']
    for (c0, c1), primo, verso in SCESE:
        for i in range(ALZO):
            alto = primo + verso * 2 * i          # la colonna del lato alto del gradino
            x = alto + 0.5 if verso > 0 else alto + 0.5
            base = ALZO - 1 - i
            giro = 90 if verso > 0 else 270
            z = SCESA[1] + 0.5 if verso > 0 else SCESA[0] + 0.5
            righe.append(f'bab_gradini {x:g} {base} {z:g} {giro}')
            righe.append(f'bab_gradini_fianco {x:g} {base} {SCESA[1] + 1} {giro}')
        righe.append(f'bab_braciere {(c0 if verso > 0 else c1) + 0.5:g} {ALZO} {SCESA[1] + 0.5:g} 0')
        righe.append(f'bab_braciere {primo + verso * (2 * ALZO + 1) + 0.5:g} 0 {SCESA[1] + 1.5:g} 0')
    return righe




def scalinate():
    righe = ['// Le scalinate: due scalinata_larga affiancate (10 m), coi muri d\'ala; salgono verso nord. Segnaposto finché',
             '// i bab_gradini (larghi 3 m) non hanno una scalinata larga: il fianco coi bracieri ai due capi.']
    for x0, z0, base in SCALINATE:
        for dx in (0, 5):
            righe.append(f'scalinata_larga {x0 + dx + 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 - 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 + 10.5:g} {base} {z0 + 0.5:g} 0')
    return righe


def edifici():
    righe = []
    for nome, x, z, giro, quota in BOTTEGHE:
        righe.append(f'{nome} {x} {z} {giro}' + (f' quota {quota}' if quota else ''))
    return righe


def strutture():
    righe = []
    righe.append('// La gilda: il portale blu davanti alla porta; dentro la sala, il bancone, la bacheca e il deposito (edifici/citta_gilda).')
    righe.append(f'bab_portale 26.5 {A + 9} 54.5 0')
    righe.append(f'stendardo_gilda 22 {A + 9} 54.4 0')
    righe.append(f'stendardo_gilda 34 {A + 9} 54.4 0')
    righe.append('// Il dojo della gilda: i manichini e lo spazio per i duelli.')
    for x, z in ((6.5, 42.5), (9.5, 42.5), (12.5, 42.5)):
        righe.append(f'manichino_allenamento {x:g} {A + 9} {z:g} 180')
    righe.append('// Le rastrelliere delle armi contro il muro a nord del cortile; il tappeto per i duelli.')
    for x in (6.5, 11.5):
        righe.append(f'bab_rastrelliera {x:g} {A + 9} 40.5 180')
    righe.append(f'bab_tappeto 7 {A + 9} 48 0')
    righe.append('// La biblioteca: il portale blu davanti alla porta (edifici/citta_biblioteca).')
    righe.append(f'bab_portale 23.5 {A + 12} 36.5 0')
    righe.append('// L\'altare: il portale del dungeon contro la parete a est della cascata, i bracieri grandi in cerchio, le colonne.')
    righe.append(f'portale 64 {A + 15} 7.7 180')
    for x, z in ((58, 9), (70, 9), (58, 16), (70, 16), (61, 18.5), (67, 18.5)):
        righe.append(f'bab_braciere_grande {x:g} {A + 15} {z:g} 0')
    for x in (55.5, 72.5):
        for z in (7.5, 11.5, 15.5):
            righe.append(f'bab_colonna {x:g} {A + 15} {z:g} 0')
    righe.append('// L\'altare mistico ai lati del portale: le steli con la stella, i cristalli d\'ametista, l\'altare coi cuscini, i candelabri.')
    for x in (60.5, 67.5):
        righe.append(f'bab_stele {x:g} {A + 15} 6.6 180')
        righe.append(f'bab_candelabro {x - 1 if x < 64 else x + 1:g} {A + 15} 8.5 0')
    for x, z in ((59.5, 12.5), (68.5, 12.5), (61, 16), (67, 16)):
        righe.append(f'bab_cristalli {x:g} {A + 15} {z:g} 0')
    righe.append(f'bab_altare 58.5 {A + 15} 14.5 90')
    righe.append(f'bab_cuscini 57 {A + 15} 13.5 0')
    righe.append('// I bracieri lungo la salita, ai capi delle scalinate.')
    for x, y, z in ((33.5, 12, 28.5), (44.5, 12, 28.5), (51.5, 9, 46.5), (62.5, 9, 46.5), (33.5, 6, 66.5), (44.5, 6, 66.5),
                    (51.5, 3, 84.5), (62.5, 3, 84.5), (33.5, 0, 104.5), (44.5, 0, 104.5)):
        righe.append(f'bab_braciere {x:g} {y + A} {z:g} 0')
    righe.append('// La galleria verso il campo base: il portale blu all\'imbocco, nel fianco ovest.')
    righe.append(f'bab_portale {FIANCO + 0.5:g} 0 {GALLERIA[0] - 0.5:g} 270')
    righe.append('// La piazza della fontana.')
    righe.append(f'fontana 38 {A} 113 0')
    righe.append('// Il mercato: barili, anfore e vasi.')
    for x, z in ((33, 95), (62.5, 95.3), (19, 95.3)):
        righe.append(f'barile {x:g} {A + 3} {z:g} 0')
    for x, y, z in ((44.6, 3, 95.4), (50.4, 3, 95.4), (31.5, 0, 119), (66, 0, 119), (45, 6, 76.5), (51, 9, 58.5)):
        righe.append(f'bab_anfora {x:g} {y + A} {z:g} 0')
    return righe


# Gli edifici in pianta: x0, z0, x1, z1 (comprese), dalle loro misure.
MISURE = {'citta_taverna': (21, 16), 'citta_gilda': (29, 14), 'citta_biblioteca': (14, 14)}


def edificio_in(x, z):
    for nome, x0, z0, giro, _ in BOTTEGHE:
        w, d = MISURE.get(nome, (14, 16))
        if giro in (90, 270):
            w, d = d, w
        if x0 <= x < x0 + w and z0 <= z < z0 + d:
            return nome
    return None


def scala_in(x, z):
    return any(x0 - 1 <= x <= x0 + 10 and z0 - 2 <= z <= z0 + 7 for x0, z0, _ in SCALINATE)


def arredo_urbano():
    """Le panchine e le fontane di SNZ-376: la fontana grande al centro della piazza del mercato, quelle a muro contro le pareti
    delle terrazze, le panchine nelle piazze, lungo le strade e in riva al fiume."""
    righe = ['// La fontana grande, nella piazza del mercato accanto all\'orologio (3 x 3 celle, dalla prima verso +X e +Z).',
             f'bab_fontana 60.5 {A} 113.5 0',
             '// Le panchine: lo schienale verso il fuori, la seduta di 2 celle verso +X (giro 0) o -X (giro 180).']
    for pezzo, x, y, z, giro in (('bab_panchina_schienale', 60.5, A, 118.5, 0), ('bab_panchina_schienale', 62.5, A, 110.5, 180),
                                 ('bab_panchina_schienale', 56.5, A + 15, 6.5, 180), ('bab_panchina_schienale', 71.5, A + 15, 6.5, 180),
                                 ('bab_panchina', 36.5, A + 12, 37.5, 0), ('bab_panchina_schienale', 54.5, A + 9, 58.5, 0),
                                 ('bab_panchina', 56.5, A + 3, 95.5, 0), ('bab_panchina', 77.5, 0, 129.5, 0)):
        righe.append(f'{pezzo} {x:g} {y:g} {z:g} {giro}')
    righe.append('// Le fontane a muro, ai piedi delle pareti fra le terrazze (il muro del pezzo contro la parete, a nord).')
    for (z0, z1, q), (zb, _, qb) in zip(TERRAZZE, TERRAZZE[1:]):
        for x in (13, 28, 58, 85):
            if cima(x, zb - 1) != q or cima(x, zb) != qb or edificio_in(x, zb) or edificio_in(x, zb + 1) or scala_in(x, zb) or volume(x, zb):
                continue
            if any(dentro(x, zb, r) for r in VERDE):
                continue
            righe.append(f'bab_fontana_muro {x + 0.5:g} {qb:g} {zb + 0.5:g} 180')
    return righe


RAMPICANTI = ['bab_rampicante', 'bab_rampicante_corto', 'bab_rampicante', 'bab_rampicante_fiori']


def verde():
    righe = ['// Le palme dei giardini.']
    for x, y, z in ((56, 6, 70), (62, 6, 74), (68, 6, 68), (82, 6, 66), (88, 6, 72), (34, 0, 109),
                    (70, 0, 117), (30, 15, 12), (74, 15, 18), (68, 12, 36), (88, 12, 34), (68, 9, 52), (74, 9, 56), (8, 6, 64), (14, 6, 68),
                    (40, 15, 12), (60, 12, 28), (84, 12, 36), (72, 9, 42), (8, 9, 57), (26, 6, 74), (38, 3, 82), (60, 3, 90),
                    (72, 0, 112), (88, 0, 116), (30, 0, 117)):
        righe.append(f'bab_palma {x + 0.5:g} {y + A} {z + 0.5:g} {x * 37 % 360}')
    righe.append('// Le aiuole: cespugli fioriti e felci grandi ai margini dei prati.')
    for i, (x0, z0, x1, z1) in enumerate(VERDE):
        for j, (x, z) in enumerate(((x0, z0), (x1, z1), (x0, z1), (x1, z0))):
            pezzo = ('bab_cespuglio_fiori', 'bab_felce_grande', 'bab_cespuglio_verde', 'bab_cespuglio_fiori')[(i + j) % 4]
            righe.append(f'{pezzo} {x + 0.5:g} {quota_di(z):g} {z + 0.5:g} {(i * 53 + j * 90) % 360}')
    righe.append('// I giardini pensili: i rampicanti che ricadono dal bordo di ogni terrazza sulla strada di sotto, uno ogni tre celle')
    righe.append('// (non dietro le rastrelliere del dojo).')
    k = 0
    for (z0, z1, q), (zb, _, qb) in zip(TERRAZZE, TERRAZZE[1:]):
        for x in range(LARGO):
            if x % 3 or cima(x, zb - 1) != q or cima(x, zb) != qb or cima(x - 1, zb) != qb:
                continue
            if (zb == 40 and x < 16) or edificio_in(x, zb) or edificio_in(x, zb - 1) or edificio_in(x - 1, zb) or scala_in(x, zb) or volume(x, zb) or volume(x - 1, zb):
                continue
            righe.append(f'{RAMPICANTI[k % 4]} {x + 0.5:g} {qb:g} {zb + 0.5:g} 180')
            k += 1
    righe.append('// E dalla parete sulla valle, in due file, dove non ci sono le scalinate: si vedono dal fondo valle.')
    for x in range(FIANCO, LARGO - FIANCO):
        if x % 3 or scesa(x, VALLE[0]) is not None or scesa(x - 1, VALLE[0]) is not None or ruscello(x, VALLE[0]) or ruscello(x - 1, VALLE[0]):
            continue
        for y in (ALZO - 3, ALZO - 6):
            righe.append(f'{RAMPICANTI[k % 4]} {x + 0.5:g} {y} {VALLE[0] + 0.5:g} 180')
            k += 1
    righe.append('// Dai tetti: i rampicanti sul fronte delle case, della gilda e della biblioteca, e i giardini sui tetti piani.')
    for x0, z0, x1, z1, alto, _ in VOLUMI:
        cima_v = quota_di(z0) + alto
        for x in range(x0 + 1, x1 + 1, 3):
            righe.append(f'{RAMPICANTI[k % 4]} {x + 0.5:g} {cima_v - 3} {z1 + 1.5:g} 180')
            k += 1
        for x in range(x0 + 1, x1, 4):
            for z in range(z0 + 1, z1, 3):
                pezzo = ('bab_palma_bassa', 'bab_vaso_fiori', 'bab_felce', 'bab_cespuglio_fiori')[(x + z) % 4]
                righe.append(f'{pezzo} {x + 0.5:g} {cima_v} {z + 0.5:g} {(x * 29) % 360}')
    for xs, fronte, q in (((15, 17, 19, 37, 39, 41), 54, A + 9), ((19, 29, 31), 36, A + 12)):
        for x in xs:
            righe.append(f'{RAMPICANTI[k % 4]} {x + 0.5:g} {q + 3} {fronte + 0.5:g} 180')
            k += 1
    for x, z, q in ((17, 49, A + 9), (23, 51, A + 9), (31, 49, A + 9), (37, 51, A + 9), (20, 31, A + 12), (28, 33, A + 12)):
        righe.append(f'bab_palma_bassa {x + 0.5:g} {q + 6} {z + 0.5:g} {x * 41 % 360}')
        righe.append(f'bab_vaso_fiori {x + 2.5:g} {q + 6} {z + 0.5:g} 0')
    for nome, x0, z0, giro, q in BOTTEGHE:
        if nome in MISURE:
            continue
        righe.append(f'bab_palma_bassa {x0 + 4.5:g} {q + 6} {z0 + 6.5:g} {x0 * 31 % 360}')
        righe.append(f'bab_vaso_fiori {x0 + 9.5:g} {q + 6} {z0 + 9.5:g} 0')
        righe.append(f'bab_felce {x0 + 6.5:g} {q + 6} {z0 + 11.5:g} 0')
    return righe


def merli():
    righe = ['// I merli in cima ai volumi.']
    for x0, z0, x1, z1, alto, _ in VOLUMI:
        q = quota_di(z0) + alto
        for x in range(x0, x1 + 1):
            righe.append(f'bab_merli {x + 0.5:g} {q} {z1 + 0.7:g} 180')
    for x0, x1, z1, q in TETTI:
        for x in range(x0, x1 + 1):
            righe.append(f'bab_merli {x + 0.5:g} {q} {z1 + 0.7:g} 180')
    return righe


def testo():
    pieno = pavimenta(scolpisci(celle()))
    righe = [
        'sanzen-livello 1',
        '// La città babilonese sulla parete della montagna (SNZ-363), dalla pianta approvata (SNZ-355, snz-355-citta-babilonese rev2).',
        '// Sei terrazze a quote di 3 m, dal fondo (0) all\'altare (+15); scalinate larghe 10 m ai due lati del ruscello, che scende in mezzo',
        '// alla città fino al fiume largo, che non si attraversa. Lo scrive prova/genera_citta_babilonese_livello.py: non si ritocca a mano.',
        '// segnaposto: la scalinata larga babilonese, la cascata alta, i volumi delle case.',
        'nome citta',
        'tipo citta',
        'ambiente aperto autunno',
        'seme 363',
        f'dimensioni {LARGO} {STRATI} {PROFONDO}',
        '',
        'legenda',
        'B contenimento',
        'C contenimento',
        'F bab_muro_basso',
        'K bab_terrazza',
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
        '1 bab_terrazza_bordo 0',
        '2 bab_terrazza_bordo 90',
        '3 bab_terrazza_bordo 180',
        '4 bab_terrazza_bordo 270',
        'e terreno_erba',
        'w laghetto',
        'q laghetto_basso',
        '',
    ]
    for s in range(STRATI):
        if not any(chiave[1] == s for chiave in pieno):
            continue
        righe.append(f'strato {s}')
        for z in range(PROFONDO):
            righe.append(''.join(pieno.get((x, s, z), '.') for x in range(LARGO)))
        righe.append('')
    righe += ['semina', 'bab_felce 0.05 su terreno_erba', 'bab_cespuglio_fiori_basso 0.03 su terreno_erba', '']
    righe.append('edifici')
    righe.extend(edifici())
    righe.append('')
    righe.append('copie')
    for parte in (scalinate(), acqua(), fiume_righe(), scesa_righe(), strutture(), verde(), arredo_urbano(), merli(), parapetti()):
        righe.extend(parte)
    righe.append('// La galleria verso il campo base è chiusa sul bordo da un limite, oltre le celle dell\'uscita.')
    for z in GALLERIA:
        righe.append(f'limite 0 0 {z + 0.5:g} 0')
    righe.append('')
    righe.append('marcatori')
    righe.append(f'uscita ovest 0 1 {GALLERIA[0]}  // la galleria nel fianco ovest, in fondo valle: il passaggio verso il campo base')
    righe.append('inizio 79 1 127  // in fondo valle, ai piedi della scalinata, verso il molo (il punto è sul pavimento più basso)')
    righe.append(f'portale 64 {ALZO + 16} 10  // davanti al portale del dungeon, sulla terrazza dell\'altare')
    righe.append(f'// lo spazio dell\'orologio (SNZ-135): x {OROLOGIO[0]}-{OROLOGIO[2]}, z {OROLOGIO[1]}-{OROLOGIO[3]}, sulla piazza; qui non va niente')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
    print(os.path.relpath(USCITA, os.path.join(QUI, '..')).replace(os.sep, '/'))
