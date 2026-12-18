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

LARGO, PROFONDO, STRATI = 96, 138, 26
FIANCO = 2                       # la roccia sui fianchi est e ovest, in celle
MONTE = 6                        # la parete della montagna a nord, in celle
MONTE_ALTO = 25                  # quanto sale la roccia dei fianchi e della montagna, in strati
FIUME = (122, 135)               # le righe del fiume a valle: largo 14 m, chiude la città e non si attraversa
RIVA = (136, 137)                # l'altra riva, bassa, con le palme
GALLERIA = range(105, 107)       # le righe della galleria nel fianco ovest, accanto alla taverna: il passaggio verso il campo base
TERRAZZE = [(6, 21, 15), (22, 39, 12), (40, 59, 9), (60, 77, 6), (78, 97, 3), (98, 121, 0)]
RUSCELLO = (47, 48)              # le colonne del ruscello: due celle, un bab_ruscello
# Le scalinate: (prima colonna, prima riga a nord, quota da cui partono). Due scalinata_larga affiancate: 10 m per 6.
SCALINATE = [(34, 98, 0), (52, 78, 3), (34, 60, 6), (52, 40, 9), (34, 22, 12)]
# I ponti sul ruscello: (prima riga, quota). Due bab_ponte affiancati, dalla colonna 46 alla 50, larghi 4 righe in tutto.
# Al fondo il ruscello scorre al piano della piazza: lì il passaggio è lastricato.
PONTI = [(106, 0), (114, 0), (88, 3), (68, 6), (50, 9), (30, 12), (12, 15)]
PONTE_X = 46
OROLOGIO = (52, 108, 56, 112)    # lo spazio dell'orologio della città (SNZ-135): x0, z0, x1, z1 esclusi; qui non va niente

# Le botteghe in quota: (edificio, x, z, giro, quota). Il file è largo 14 e profondo 16; a 180 la porta guarda a sud.
BOTTEGHE = [
    ('citta_fabbro', 4, 78, 180, 3), ('citta_erborista', 18, 78, 180, 3),
    ('citta_bottega', 64, 78, 180, 3), ('citta_alchimista', 78, 78, 180, 3),
    ('citta_taverna', 8, 98, 270, 0),   # 16 × 21 girata: la porta guarda a est, sulla piazza
    ('citta_gilda', 14, 40, 0, 9),      # 29 × 14, la porta a sud sulla piazza della gilda (prova/genera_citta_babilonese_interni.py)
    ('citta_biblioteca', 18, 22, 0, 12),  # 14 × 14, la porta a sud
]
# I tetti piani di gilda e biblioteca, coi merli sul fronte: x0, x1, ultima riga, quota del tetto.
TETTI = [(14, 42, 53, 9 + 6), (18, 31, 35, 12 + 6)]

# I volumi segnaposto: x0, z0, x1, z1 (comprese), altezza in strati, nome. Muro babilonese, i merli in cima.
VOLUMI = [
    (68, 98, 90, 106, 5, 'Case del fondo'),
    (20, 60, 31, 68, 6, 'Case delle corti'),
    (4, 22, 16, 30, 6, 'Case alte'),
    (80, 22, 89, 29, 12, 'Torre'),
]
ROCCE = [(80, 40, 91, 55, 10), (4, 6, 23, 17, 10), (80, 6, 91, 19, 10)]   # gli speroni: x0, z0, x1, z1, altezza
VERDE = [(4, 60, 18, 70), (52, 66, 70, 76), (76, 60, 92, 77), (64, 48, 76, 58)]
DOJO = (4, 40, 13, 53)


def quota_di(z):
    for z0, z1, q in TERRAZZE:
        if z0 <= z <= z1:
            return q
    return None


def dentro(x, z, r):
    return r[0] <= x <= r[2] and r[1] <= z <= r[3]


def bordo(x, z):
    """L'altezza della roccia in quella colonna, o None."""
    if z >= RIVA[0]:
        return None
    if x < FIANCO and z in GALLERIA:
        return None
    if x < FIANCO or x >= LARGO - FIANCO or z < MONTE:
        return MONTE_ALTO
    for r in ROCCE:
        if dentro(x, z, r):
            return quota_di(z) + r[4]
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
    if x not in RUSCELLO or quota_di(z) is None:
        return False
    q = ponte_di(z)
    return q is None or q > 0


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
            q = quota_di(z)
            if ruscello(x, z):
                # Il letto del ruscello sta 1 m sotto la strada: il pezzo lo mettono le copie, sotto c'è la terrazza.
                for s in range(0, max(q - 1, 0)):
                    pieno[(x, s, z)] = 'C'
                continue
            if in_ponte(x, z) and q > 0:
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
    return pieno


MOLO_BASSO = (75, 122, 77, 125)  # sotto il pontile l'acqua bassa, come nel campo base


PIENI = {'B', 'C', 'M'}
SOLIDI = PIENI | {'K', 'e'}


def scolpisci(pieno):
    """Veste di muro babilonese le celle piene che si vedono (una delle sei vicine non è piena); le altre restano contenimento."""
    fuori = {}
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
        # Le celle nascoste restano, dello stesso pezzo (un vuoto dentro una terrazza sarebbe un posto in cui finire, per la
        # fisica): un pezzo solo per blocco, una chiamata di disegno in meno.
        fuori[(x, s, z)] = 'F'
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


def arrivi():
    """I lati da cui si arriva in cima a una scalinata: lì niente parapetto."""
    lati = set()
    for x0, z0, _ in SCALINATE:
        for x in range(x0, x0 + 10):
            lati.add(((x, z0 - 1), (x, z0)))
    return lati


def parapetti():
    """Un parapetto su ogni lato da cui si cadrebbe: fra una colonna e la vicina più bassa (anche il ruscello)."""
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
                    vicino = alto - 1 if ruscello(vx, vz) else -1
                if vicino >= alto:
                    continue
                if dz:
                    righe.append(f'bab_parapetto {x + 0.5:g} {alto} {z + max(dz, 0)} 0')
                else:
                    righe.append(f'bab_parapetto {x + max(dx, 0)} {alto} {z + 0.5:g} 90')
    return righe


def acqua():
    righe = ['// Il ruscello: un bab_ruscello per riga, che scorre verso sud (giro 180), 1 m sotto la strada; fra una terrazza e',
             '// l\'altra la cascatella (bab_cascata) nella prima riga di sotto. In cima la cascata scende dalla parete.']
    x = RUSCELLO[1] + 0.5
    for z0, z1, q in TERRAZZE:
        letto = max(q - 1, 0) - 1
        for z in range(z0, z1 + 1):
            if not ruscello(RUSCELLO[0], z):
                continue
            if z == z0 and q < 15:
                righe.append(f'bab_cascata {x:g} {letto} {z + 0.5:g} 180')
            else:
                righe.append(f'bab_ruscello {x:g} {letto} {z + 0.5:g} 180')
    righe.append(f'cascata_stretta 48 15 {MONTE - 4} 0  // segnaposto: la cascata alta della parete')
    righe.append('// Nel ruscello non si scende: un limite su ogni sua cella (fuori dai ponti), che non si vede e non ferma la camera.')
    for z in range(PROFONDO):
        if not ruscello(RUSCELLO[0], z) or ponte_di(z):
            continue
        q = quota_di(z)
        for xr in RUSCELLO:
            # Sopra le sponde del ruscello, mezzo metro sotto la strada: fra il limite e la sponda non entra nessuno.
            righe.append(f'limite {xr + 0.5:g} {q - 0.5 if q else 0:g} {z + 0.5:g} 0')
    righe.append('// I ponti ad arco: due bab_ponte affiancati, il piano alla quota della terrazza.')
    for z0, q in PONTI:
        if q == 0:
            continue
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
    righe.append('// Il molo del pescatore: il pontile; sulla riva il suo banco di legno sotto la tenda, le reti, le casse del pescato.')
    righe.append(f'pontile 76.5 0 {FIUME[0]} 0')
    righe.append('bab_bancone_legno 72.5 0 117.5 90')
    righe.append('bab_tenda 72.5 0 117.5 90')
    righe.append('bab_casse_pesce 72.5 0.875 116.5 80')
    righe.append('bab_casse_pesce 71.4 0 116 0')
    righe.append('bab_cassa 71.4 0 120.6 15')
    righe.append('bab_botte 70.5 0 116.2 0')
    righe.append('bab_rete_mucchio 74.6 0 121.2 0')
    righe.append('bab_rete_mucchio 77.4 0 121 200')
    righe.append('// Oltre il fiume le montagne lontane: i crinali e le vette del campo base, solo da vedere, sul bordo a sud.')
    for i, x in enumerate(range(0, LARGO + 1, 19)):
        righe.append(f'crinale_{"ab"[i % 2]} {x} 0 {PROFONDO - 1} 0')
    righe.append(f'vetta_alta 30 0 {PROFONDO - 1} 0')
    righe.append(f'vetta_larga 76 0 {PROFONDO - 1} 0')
    righe.append('// L\'altra riva, bassa: le palme alte chiudono la vista.')
    for i, x in enumerate(range(2, LARGO - 1, 3)):
        righe.append(f'bab_palma_alta {x + 0.5:g} 0 {RIVA[0] + 0.5:g} {i * 47 % 360}')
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
    righe.append('bab_portale 26.5 9 54.5 0')
    righe.append('stendardo_gilda 22 9 54.4 0')
    righe.append('stendardo_gilda 34 9 54.4 0')
    righe.append('// Il dojo della gilda: i manichini e lo spazio per i duelli.')
    for x, z in ((6.5, 42.5), (9.5, 42.5), (12.5, 42.5)):
        righe.append(f'manichino_allenamento {x:g} 9 {z:g} 180')
    righe.append('// Le rastrelliere delle armi contro il muro a nord del cortile; il tappeto per i duelli.')
    for x in (6.5, 11.5):
        righe.append(f'bab_rastrelliera {x:g} 9 40.5 180')
    righe.append('bab_tappeto 7 9 48 0')
    righe.append('// La biblioteca: il portale blu davanti alla porta (edifici/citta_biblioteca).')
    righe.append('bab_portale 23.5 12 36.5 0')
    righe.append('// L\'altare: il portale del dungeon contro la parete a est della cascata, i bracieri grandi in cerchio, le colonne.')
    righe.append('portale 64 15 7.7 180')
    for x, z in ((58, 9), (70, 9), (58, 16), (70, 16), (61, 18.5), (67, 18.5)):
        righe.append(f'bab_braciere_grande {x:g} 15 {z:g} 0')
    for x in (55.5, 72.5):
        for z in (7.5, 11.5, 15.5):
            righe.append(f'bab_colonna {x:g} 15 {z:g} 0')
    righe.append('// L\'altare mistico ai lati del portale: le steli con la stella, i cristalli d\'ametista, l\'altare coi cuscini, i candelabri.')
    for x in (60.5, 67.5):
        righe.append(f'bab_stele {x:g} 15 6.6 180')
        righe.append(f'bab_candelabro {x - 1 if x < 64 else x + 1:g} 15 8.5 0')
    for x, z in ((59.5, 12.5), (68.5, 12.5), (61, 16), (67, 16)):
        righe.append(f'bab_cristalli {x:g} 15 {z:g} 0')
    righe.append('bab_altare 58.5 15 14.5 90')
    righe.append('bab_cuscini 57 15 13.5 0')
    righe.append('// I bracieri lungo la salita, ai capi delle scalinate.')
    for x, y, z in ((33.5, 12, 28.5), (44.5, 12, 28.5), (51.5, 9, 46.5), (62.5, 9, 46.5), (33.5, 6, 66.5), (44.5, 6, 66.5),
                    (51.5, 3, 84.5), (62.5, 3, 84.5), (33.5, 0, 104.5), (44.5, 0, 104.5), (4.5, 0, 103.2)):
        righe.append(f'bab_braciere {x:g} {y} {z:g} 0')
    righe.append('// La galleria verso il campo base: il portale blu all\'imbocco, nel fianco ovest.')
    righe.append(f'bab_portale 2.5 0 {GALLERIA[0] - 0.5:g} 270')
    righe.append('// La piazza della fontana.')
    righe.append('fontana 38 0 113 0')
    righe.append('// Il mercato: barili, anfore e vasi.')
    for x, z in ((33, 95), (62.5, 95.3), (19, 95.3)):
        righe.append(f'barile {x:g} 3 {z:g} 0')
    for x, y, z in ((44.6, 3, 95.4), (50.4, 3, 95.4), (31.5, 0, 119), (66, 0, 119), (45, 6, 76.5), (51, 9, 58.5)):
        righe.append(f'bab_anfora {x:g} {y} {z:g} 0')
    return righe


def verde():
    righe = ['// Le palme dei giardini.']
    for x, y, z in ((56, 6, 70), (62, 6, 74), (68, 6, 68), (82, 6, 66), (88, 6, 72), (34, 0, 109),
                    (62, 0, 117), (30, 15, 12), (74, 15, 18), (68, 12, 36), (88, 12, 34), (68, 9, 52), (74, 9, 56), (8, 6, 64), (14, 6, 68)):
        righe.append(f'bab_palma {x + 0.5:g} {y} {z + 0.5:g} {x * 37 % 360}')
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
    pieno = scolpisci(celle())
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
    for parte in (scalinate(), acqua(), fiume_righe(), strutture(), verde(), merli(), parapetti()):
        righe.extend(parte)
    righe.append('// La galleria verso il campo base è chiusa sul bordo da un limite, oltre le celle dell\'uscita.')
    for z in GALLERIA:
        righe.append(f'limite 0 0 {z + 0.5:g} 0')
    righe.append('')
    righe.append('marcatori')
    righe.append(f'uscita ovest 0 1 {GALLERIA[0]}  // la galleria nel fianco ovest: il passaggio verso il campo base')
    righe.append('inizio 27 1 116  // sulla piazza, davanti alla taverna')
    righe.append('portale 64 16 10  // davanti al portale del dungeon, sulla terrazza dell\'altare')
    righe.append(f'// lo spazio dell\'orologio (SNZ-135): x {OROLOGIO[0]}-{OROLOGIO[2]}, z {OROLOGIO[1]}-{OROLOGIO[3]}, sulla piazza; qui non va niente')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
    print(os.path.relpath(USCITA, os.path.join(QUI, '..')).replace(os.sep, '/'))
