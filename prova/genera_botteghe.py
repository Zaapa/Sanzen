"""Disegna le botteghe dei mestieri nello stile della città grande (SNZ-158) e la bocca dell'androne, con le misure della pianta
approvata (SNZ-141, revisione 2, docs/proposte/CITTA-GRANDE-PIANTA.md §3 e §11-§13).

I pezzi: il corpo della bottega piccola (14 × 14 m) e della grande (21 × 14 m), coi muri, il fronte con la porta senza ante e la
tendina corta, i vani delle finestre, il soffitto a 4,5 m e il tetto; la bottega chiusa dei lotti liberi (corpo pieno); la finestra
della bottega col suo vetro; la vetrina e l'insegna di ogni mestiere (fabbro, erborista, alchimista, taverna, la bottega generica e
l'insegna vuota); il bancone a moduli da 1,5 m; tavolo, panca e tettoia della taverna; i pavimenti (cotto e lastrico dello sporto) e
`arco_androne`. Lo stile è quello di genera_citta.py (SNZ-157), di cui usa gli attrezzi: intonaci ocra e rosa, travi, zoccolo di
pietra, coppi e ardesia.

Scrive i modelli e i PNG in gioco/asset/modelli, le righe dei suoi pezzi in gioco/dati/pezzi.json (dopo `lanterna_strada`), la scena
del vetro in gioco/scenes/visual/ e il luogo di prova gioco/livelli/prova/botteghe_campione.livello, che le mostra montate nei loro
lotti: si copiano da lì. Non tocca tavolozza.json: i colori sono tutti già in tavolozza. Si rilancia uguale. Dopo:
strumenti/verifica_modelli --correggi.

Una cella è 16 unità, 1 m. Il corpo della bottega, l'insegna, le finestre e le vetrine hanno il fronte a +Z (a sud, a 0 gradi); il
corpo e l'insegna hanno l'origine a metà del fronte, a terra. Un arredo contro un muro ha il muro a +Z, come in genera_arredi.py.

    python prova/genera_botteghe.py
"""
import hashlib
import json
import os

import genera_citta
from genera_citta import GIOCO, NIENTE, intonaco, n, vuote
from genera_ambienti import CARTELLA, T, Toppa, assi, blocco, piastrelle, venature
from genera_edifici import INTONACO, LEGNO, PIETRA, SCURO, mattoni, tegole, tronchi
from genera_arredi import Arredo, legno, stoffa

assert genera_citta  # i suoi colori in T e il suo caso per i ritagli

# ---- le misure della pianta (§12), in unità ------------------------------------------------------------------
FONDO = 224          # il corpo, profondo 14 m
MURO = 16            # muri di 1 m
GRONDA = 88          # 5,5 m
SOFFITTO = 72        # 4,5 m: sotto, 4,5 m liberi
PORTA_ALTA = 64      # 4 m: la pianta dice 3,5, ma una porta larga 4 sta in un quadrato di 4 × 4 con la stanza, e LevelCheck vuole 4 m
DAVANZALE, ARCHITRAVE = 16, 34   # finestre: davanzale a 1 m, bordo alto a 2,125 (la pianta dice 2,1: il sedicesimo più vicino)
SPORTO = 16          # la gronda sporge di 1 m sullo sporto
RIPIDO = 4           # i corsi del tetto sono alti 4 voxel
PEZZO = 112          # un cubo lungo si spezza a 7 m: ogni faccia sta nella sua toppa

PICCOLA = {'largo': 14, 'colmo': 8, 'porta': 4, 'finestre': (-4, 4), 'banco': 4}
GRANDE = {'largo': 21, 'colmo': 9, 'porta': 5, 'finestre': (-7.5, -4.5, 4.5, 7.5), 'banco': 6}


def tondo(v):
    return int(v) if float(v).is_integer() else v


def striscia(m, nome, da, a, mat, asse):
    """Un cubo lungo lungo `asse` (0 = x, 2 = z) spezzato a pezzi di 7 m, senza le facce fra un pezzo e l'altro."""
    x0, x1 = da[asse], a[asse]
    tagli = [x0 + PEZZO * k for k in range(int((x1 - x0 - 1e-9) // PEZZO) + 1)] + [x1]
    for i, (p, q) in enumerate(zip(tagli, tagli[1:])):
        d, b = list(da), list(a)
        d[asse], b[asse] = p, q
        m.cubo(f'{nome}_{i + 1}' if len(tagli) > 2 else nome, tuple(d), tuple(b), mat)
        lati = (('west',) if i else ()) + (('east',) if i < len(tagli) - 2 else ()) if asse == 0 else \
               (('north',) if i else ()) + (('south',) if i < len(tagli) - 2 else ())
        vuote(m, *lati)


def lungo_x(toppa):
    return {'lati': toppa, 'up': toppa, 'down': toppa}


def lungo_z(toppa):
    return {'lati': toppa, 'up': toppa + '_lato', 'down': toppa + '_lato'}


def pannelli(m, nome, x0, x1, y0, y1, z0, z1, dentro):
    """Un tratto di muro pieno a pannelli larghi al più 2 m: la faccia `dentro` è l'intonaco chiaro dell'interno."""
    asse = 0 if x1 - x0 >= z1 - z0 else 2
    a, b = (x0, x1) if asse == 0 else (z0, z1)
    tagli = [a]
    while b - tagli[-1] > 32:
        tagli.append(tagli[-1] + 32)
    tagli.append(b)
    for i, (p, q) in enumerate(zip(tagli, tagli[1:])):
        da, al = [x0, y0, z0], [x1, y1, z1]
        da[asse], al[asse] = p, q
        mat = {'lati': 'intonaco', 'up': 'intonaco', 'down': 'intonaco'}
        if dentro:
            mat[dentro] = 'interno'
        m.cubo(f'{nome}_{i + 1}', tuple(da), tuple(al), mat)


def a_terra(m):
    """Toglie le facce di sotto dei cubi posati a terra: nessuno le vede, e sarebbero sullo stesso piano."""
    for cubo in m.cubi:
        if cubo['from'][1] == 0:
            cubo['faces']['down'] = dict(NIENTE)


# ---- toppe ----------------------------------------------------------------------------------------------------

def stecche(w, h, toni, seme):
    """Le stecche di una persiana, a righe di 2."""
    t = Toppa(w, h, toni[1])
    for y in range(0, h, 2):
        t.rett(0, y, w, 1, toni[2 if (y // 2 + seme) % 3 else 1])
        t.rett(0, y + 1, w, 1, toni[0])
    return t


def uscio(seme):
    """La porta chiusa della bottega chiusa: assi in piedi, tre bandelle e una sbarra di traverso."""
    t = tronchi(64, 64, LEGNO[:4], seme)
    for y in (6, 28, 50):
        t.rett(0, y, 64, 2, T['ferro'][1])
        t.rett(0, y, 64, 1, T['ferro'][2])
    t.rett(0, 38, 64, 4, SCURO[0])
    t.rett(0, 38, 64, 1, SCURO[2])
    return t


def cotto(seme):
    """Mattonelle di cotto da 8 × 8, sfalsate, le fughe chiare: le celle accostate e girate combaciano."""
    toni = T['terracotta']
    t = piastrelle(16, 16, toni[1:], seme, 30, (1, 3))
    for k in range(0, 16, 8):
        t.rett(0, k, 16, 1, T['pietra chiara'][1])
        t.rett(k, 0, 1, 16, T['pietra chiara'][1])
    return t


def lastre(seme):
    """Lastre di pietra chiara, due per cella, le fughe scure."""
    t = piastrelle(16, 16, PIETRA[1:4], seme, 24, (2, 4))
    t.rett(0, 0, 16, 1, PIETRA[0])
    t.rett(0, 8, 16, 1, PIETRA[0])
    t.rett(0, 0, 1, 8, PIETRA[0])
    t.rett(8, 8, 1, 8, PIETRA[0])
    return t


# ---- il corpo della bottega -----------------------------------------------------------------------------------

def bottega(nome, misura, toni, falde, tenda, seme, chiusa=False):
    """Il corpo di una bottega, col fronte a +Z e l'origine a metà del fronte, a terra. Muri di 1 m a pannelli d'intonaco fra le
    travi, lo zoccolo di pietra, la trave a 4,25 m; la porta senza ante con la tendina corta sopra i 2,4 m; i vani delle finestre
    (il telaio è amb_finestra_bottega); dentro l'intonaco chiaro, il soffitto d'assi a 4,5 m sulle travi; il tetto a due falde col
    colmo parallelo al fronte, che sporge di 1 m sullo sporto. La chiusa ha la porta sbarrata e le imposte chiuse, e niente dentro."""
    H = misura['largo'] * 8
    P = misura['porta'] * 8
    finestre = [int(c * 16) for c in misura['finestre']]
    colmo = misura['colmo'] * 16
    corsi = (colmo - GRONDA - RIPIDO) // RIPIDO
    meta = (FONDO + SPORTO + 4) // 2                     # da ciascuna gronda al colmo
    passo = meta // corsi
    cresta = SPORTO - meta
    toppe = {'intonaco': intonaco(64, 96, toni, seme), 'interno': intonaco(64, 96, INTONACO, seme + 1),
             'pietra': mattoni(112, 16, PIETRA, seme + 2, 8, (8, 14)), 'pietra_lato': mattoni(16, 112, PIETRA, seme + 3, 8, (8, 14)),
             'travi': venature(16, 96, SCURO, seme + 4), 'trave': venature(112, 16, SCURO, seme + 5),
             'trave_lato': venature(16, 112, SCURO, seme + 6), 'tegole': tegole(112, 64, falde, seme + 7),
             'sotto': venature(112, 32, SCURO, seme + 8)}
    if chiusa:
        toppe |= {'uscio': uscio(seme + 9), 'imposte': stecche(32, 32, T['tenda verde'], seme)}
    else:
        toppe |= {'soffitto': assi(64, 64, LEGNO, seme + 10), 'tenda': stoffa(64, 32, tenda, seme + 11)}
    m = Arredo(nome, toppe)
    # I muri: i fianchi interi, il retro e il fronte fra i fianchi; sul fronte i vani.
    pannelli(m, 'fianco_ovest', -H, -H + MURO, 0, GRONDA, -FONDO, 0, 'east')
    pannelli(m, 'fianco_est', H - MURO, H, 0, GRONDA, -FONDO, 0, 'west')
    pannelli(m, 'retro', -H + MURO, H - MURO, 0, GRONDA, -FONDO, -FONDO + MURO, 'south')
    pieni, vani = [], [(-P, P, PORTA_ALTA, GRONDA)] + [(c - 16, c + 16, 0, DAVANZALE) for c in finestre] + \
        [(c - 16, c + 16, ARCHITRAVE, GRONDA) for c in finestre]
    bordi = sorted({-H + MURO, H - MURO, -P, P, *(c + d for c in finestre for d in (-16, 16))})
    for a, b in zip(bordi, bordi[1:]):
        sopra = [(y0, y1) for x0, x1, y0, y1 in vani if x0 <= a and b <= x1]
        if a >= -P and b <= P:
            pieni += [(a, b, PORTA_ALTA, GRONDA)]
        elif sopra:
            pieni += [(a, b, y0, y1) for y0, y1 in sopra]
        else:
            pieni += [(a, b, 0, GRONDA)]
    for i, (a, b, y0, y1) in enumerate(pieni):
        pannelli(m, f'fronte_{i + 1}', a, b, y0, y1, -MURO, 0, 'north')
    m.ferma = [(-H, 0, -FONDO, -H + MURO, GRONDA, 0), (H - MURO, 0, -FONDO, H, GRONDA, 0), (-H + MURO, 0, -FONDO, H - MURO, GRONDA, -FONDO + MURO)]
    m.ferma += [(a, y0, -MURO, b, y1, 0) for a, b, y0, y1 in pieni]
    if not chiusa:
        m.ferma.append((-H + MURO, SOFFITTO, -FONDO + MURO, H - MURO, GRONDA, -MURO))
    else:
        m.ferma = [(-H, 0, -FONDO, H, colmo, 0)]
    pietra = lungo_x('pietra')
    # Lo zoccolo, che sporge di un voxel, interrotto dalla porta.
    for i, (a, b) in enumerate(((-H - 1, -P), (P, H + 1))):
        striscia(m, f'zoccolo_fronte_{i + 1}', (a, 0, 0), (b, 8, 1), pietra, 0)
    striscia(m, 'zoccolo_retro', (-H - 1, 0, -FONDO - 1), (H + 1, 8, -FONDO), pietra, 0)
    for i, x in enumerate((-H - 1, H)):
        striscia(m, f'zoccolo_fianco_{i + 1}', (x, 0, -FONDO), (x + 1, 8, 0), lungo_z('pietra'), 2)
    # Le travi a vista: in piedi agli spigoli, ai lati della porta e ogni 2 m su retro e fianchi; di traverso a 4,25 m.
    travi = lungo_x('travi')
    montanti = [(-H, -H + 4, 8, GRONDA), (H - 4, H, 8, GRONDA), (-P - 4, -P, 8, PORTA_ALTA), (P, P + 4, 8, PORTA_ALTA),
                (-P - 4, -P, 72, GRONDA), (P, P + 4, 72, GRONDA)]
    for i, (a, b, y0, y1) in enumerate(montanti):
        m.cubo(f'montante_fronte_{i + 1}', (a, y0, 0), (b, y1, 1), travi)
        vuote(m, 'north')
    for i, x in enumerate(range(-H, H + 1, 32 if H % 16 == 0 else 28)):
        a = min(max(x - 2, -H), H - 4)
        m.cubo(f'montante_retro_{i + 1}', (a, 8, -FONDO - 1), (a + 4, GRONDA, -FONDO), travi)
        vuote(m, 'south')
    for i, z in enumerate(range(-FONDO + 32, 0, 32)):
        m.cubo(f'montante_ovest_{i + 1}', (-H - 1, 8, z - 2), (-H, GRONDA, z + 2), travi)
        vuote(m, 'east')
        m.cubo(f'montante_est_{i + 1}', (H, 8, z - 2), (H + 1, GRONDA, z + 2), travi)
        vuote(m, 'west')
    trave = lungo_x('trave')
    for nome_t, da, a, mat, asse, muro in (('trave_fronte', (-H - 2, 68, 0), (H + 2, 72, 2), trave, 0, 'north'),
                                            ('trave_retro', (-H - 2, 68, -FONDO - 2), (H + 2, 72, -FONDO), trave, 0, 'south'),
                                            ('trave_ovest', (-H - 2, 68, -FONDO), (-H, 72, 0), lungo_z('trave'), 2, 'east'),
                                            ('trave_est', (H, 68, -FONDO), (H + 2, 72, 0), lungo_z('trave'), 2, 'west')):
        primo = len(m.cubi)
        striscia(m, nome_t, da, a, mat, asse)
        for cubo in m.cubi[primo:]:
            cubo['faces'][muro] = dict(NIENTE)
    m.cubo('architrave', (-P - 4, PORTA_ALTA, 0), (P + 4, PORTA_ALTA + 4, 2), trave)
    vuote(m, 'north')
    if chiusa:
        m.cubo('uscio', (-P, 0, -6), (P, PORTA_ALTA, -2), {'lati': 'travi', 'north': ('uscio', 0, 0), 'south': ('uscio', 0, 0), 'up': 'trave', 'down': 'trave'})
        for i, c in enumerate(finestre):
            m.cubo(f'imposte_{i + 1}', (c - 16, DAVANZALE, -4), (c + 16, ARCHITRAVE, 0), {'lati': 'travi', 'north': ('imposte', 0, 0), 'south': ('imposte', 0, 0), 'up': 'trave', 'down': 'trave'})
            m.cubo(f'davanzale_{i + 1}', (c - 18, DAVANZALE - 1, 0), (c + 18, DAVANZALE + 1, 3), pietra)
    else:
        # La tendina corta: strisce di stoffa da 2,375 m in su, una più lunga e una più corta.
        for i, x in enumerate(range(-P, P, 4)):
            m.cubo(f'tenda_{i + 1}', (x, 38 if i % 2 else 39, -9), (x + 4, PORTA_ALTA, -8), 'tenda')
        # Il soffitto d'assi a 4,5 m, a riquadri, e sotto le travi da fronte a retro.
        xs = list(range(-H + MURO, H - MURO, 64)) + [H - MURO]
        zs = list(range(-FONDO + MURO, -MURO, 64)) + [-MURO]
        for i, (a, b) in enumerate(zip(xs, xs[1:])):
            for k, (p, q) in enumerate(zip(zs, zs[1:])):
                m.cubo(f'soffitto_{i + 1}{k + 1}', (a, SOFFITTO, p), (b, SOFFITTO + 4, q), 'soffitto')
        for i, x in enumerate(xs[1:-1]):
            striscia(m, f'trave_soffitto_{i + 1}', (x - 3, SOFFITTO - 6, -FONDO + MURO), (x + 3, SOFFITTO, -MURO), lungo_z('trave'), 2)
    # Il tetto: corsi alti 4, larghi `passo`, che scendono dal colmo alle due gronde; i fianchi dei corsi fanno da timpano.
    for falda in (0, 1):
        for i in range(corsi):
            y1 = GRONDA + RIPIDO * (i + 1)
            if falda == 0:
                z1 = SPORTO - i * passo
                z0 = cresta if i == corsi - 1 else z1 - passo
                lati = {'lati': 'intonaco', 'south': 'tegole', 'north': 'tegole', 'up': 'tegole', 'down': 'sotto'}
                nascoste = ('north',) + (() if z1 > 0 else ('down',))
            else:
                z0 = -FONDO - 4 + i * passo
                z1 = cresta if i == corsi - 1 else z0 + passo
                lati = {'lati': 'intonaco', 'south': 'tegole', 'north': 'tegole', 'up': 'tegole', 'down': 'sotto'}
                nascoste = ('south',) + (() if z0 < -FONDO else ('down',))
            tagli = list(range(-H, H, PEZZO)) + [H]
            for j, (a, b) in enumerate(zip(tagli, tagli[1:])):
                m.cubo(f'falda_{falda + 1}_{i + 1}_{j + 1}', (a, GRONDA, z0), (b, y1, z1), lati)
                vuote(m, *nascoste, *(('west',) if j else ()), *(('east',) if j < len(tagli) - 2 else ()))
    striscia(m, 'colmo', (-H, GRONDA + RIPIDO * corsi, cresta - 4), (H, colmo, cresta + 4), lungo_x('tegole'), 0)
    a_terra(m)
    m.misura = misura
    m.colmo = colmo
    return m


def bottega_piccola():
    return bottega('amb_bottega_piccola', PICCOLA, T['intonaco ocra'], T['tegole'], T['tenda verde'], 1581)


def bottega_grande():
    return bottega('amb_bottega_grande', GRANDE, T['intonaco rosa'], T['ardesia'], T['tenda rossa'], 1591)


def bottega_chiusa():
    return bottega('amb_bottega_chiusa', PICCOLA, T['intonaco rosa'], T['tegole'], T['tenda verde'], 1601, chiusa=True)


# ---- la finestra, il vetro, le vetrine ------------------------------------------------------------------------

def finestra_bottega():
    """La finestra della bottega, nel suo vano di 2 × 1,125 m: l'origine nel mezzo del vano, sul davanzale, a metà del muro; fuori a
    +Z. Telaio a croce, le persiane aperte sul muro, il davanzale di pietra fuori e l'asse dentro, dove sta la vetrina."""
    m = Arredo('amb_finestra_bottega', {'scuro': legno(32, 32, 1611, SCURO), 'persiana': stecche(16, 32, T['tenda verde'], 1),
                                         'pietra': mattoni(48, 16, PIETRA, 1612, 8, (8, 14)), 'asse': legno(32, 16, 1613, LEGNO[1:])})
    m.sc('montante_1', -16, 0, -2, 2, 18, 4, 'scuro')
    m.sc('montante_2', 14, 0, -2, 2, 18, 4, 'scuro')
    m.sc('traverso_basso', -14, 0, -2, 28, 2, 4, 'scuro')
    m.sc('traverso_alto', -14, 16, -2, 28, 2, 4, 'scuro')
    m.sc('croce_ritta', -1, 2, -1.5, 2, 14, 3, 'scuro')
    m.sc('croce_1', -14, 8, -1.5, 13, 2, 3, 'scuro')
    m.sc('croce_2', 1, 8, -1.5, 13, 2, 3, 'scuro')
    for i, x in enumerate((-24, 16)):
        m.sc(f'persiana_{i + 1}', x, 0, 8, 8, 20, 1, 'persiana')
    m.sc('davanzale', -18, -1, 4, 36, 2, 7, 'pietra')
    m.sc('asse', -16, 0, -8, 32, 1, 6, 'asse')
    m.ferma = [(-16, 0, -8, 16, ARCHITRAVE - DAVANZALE, 8)]
    return m


def finestra_bottega_vetro():
    """Il vetro di amb_finestra_bottega, nello stesso posto: due facce sole. Lo disegna materiali/vetro.tres."""
    m = Arredo('amb_finestra_bottega_vetro', {'vetro': piastrelle(32, 16, T['vetro acceso'], 1621, 30, (2, 5))})
    m.sc('vetro', -14, 2, -0.5, 28, 14, 1, {'lati': ('vetro', 0, 0), 'up': ('vetro', 0, 0), 'down': ('vetro', 0, 0)})
    vuote(m, 'east', 'west', 'up', 'down')
    return m


COLORI_SEGNI = {'H': 'ferro chiaro', 'A': 'ferro', 'L': 'legno', 'G': 'erba', 'S': 'steli', 'C': 'terracotta', 'V': 'ferro chiaro',
                'P': 'pozione verde', 'W': 'cera', 'F': 'lino', 'R': 'rame', 'D': 'legno scuro', 'O': 'oro', 'Q': 'pozione viola',
                'B': 'tappeto blu', 'T': 'tenda rossa', 'E': 'tenda verde', 'N': 'pane', 'X': 'fiamma'}


def tinte(*chiavi, seme=0):
    return {f'tinta_{k}': stoffa(16, 16, T[COLORI_SEGNI[k]], seme + i) for i, k in enumerate(chiavi)}


def vetrina(nome, cosa, seme):
    """La merce dietro il vetro, sull'asse della finestra: x da −14 a 14, z da −7 a −2, dal piano a 1 m. Nessuna scatola: sta nel
    vano del muro. `cosa`: (chiave del colore, da, a)."""
    m = Arredo(nome, tinte(*sorted({c for c, _, _ in cosa}), seme=seme))
    for i, (c, da, a) in enumerate(cosa):
        m.cubo(f'merce_{i + 1}', da, a, f'tinta_{c}')
    return m


def vetrina_fabbro():
    """Due spade in piedi con l'elsa d'oro, un elmo e un ferro di cavallo."""
    cosa = []
    for x in (-11, -7):
        cosa += [('H', (x, 2, -5), (x + 1, 11, -4)), ('O', (x - 1.5, 11, -5.5), (x + 2.5, 12, -3.5)), ('D', (x, 12, -5), (x + 1, 15, -4)),
                 ('A', (x - 0.5, 1, -5.5), (x + 1.5, 2, -3.5))]
    cosa += [('A', (-2, 1, -7), (4, 5, -2)), ('A', (-1, 5, -6), (3, 6, -3)), ('H', (-1.5, 3, -7.5), (3.5, 4, -6.5)),
             ('A', (7, 1, -6), (13, 2, -3)), ('A', (7, 2, -6), (8, 6, -5)), ('A', (12, 2, -6), (13, 6, -5))]
    return vetrina('amb_vetrina_fabbro', cosa, 1631)


def vetrina_erborista():
    """Tre vasi di cotto con le erbe e un mazzo legato."""
    cosa = []
    for i, x in enumerate((-12, -3, 6)):
        cosa += [('C', (x, 1, -7), (x + 5, 5, -2)), ('G', (x - 0.5, 5, -7.5), (x + 5.5, 8 + i % 2, -1.5)), ('S', (x + 2, 8, -5), (x + 3, 11, -4))]
    cosa += [('S', (12, 1, -5), (13, 7, -4)), ('E', (11, 6, -6), (14, 10, -3))]
    return vetrina('amb_vetrina_erborista', cosa, 1641)


def vetrina_alchimista():
    """Quattro ampolle di colori diversi col collo di vetro e una candela."""
    cosa = []
    for i, (x, c) in enumerate(((-13, 'Q'), (-7, 'P'), (-1, 'X'), (5, 'Q'))):
        alto = 4 + i % 2 * 2
        cosa += [(c, (x, 1, -6), (x + 4, 1 + alto, -2)), ('V', (x + 1, 1 + alto, -5), (x + 3, 4 + alto, -3)), ('D', (x + 1, 4 + alto, -5), (x + 3, 5 + alto, -3))]
    cosa += [('W', (11, 1, -5), (13, 6, -3)), ('X', (11.5, 6, -4.5), (12.5, 7, -3.5))]
    return vetrina('amb_vetrina_alchimista', cosa, 1651)


def vetrina_taverna():
    """Tre boccali di rame con la schiuma, una bottiglia e una pagnotta."""
    cosa = []
    for x in (-13, -8, -3):
        cosa += [('R', (x, 1, -6), (x + 4, 6, -2)), ('F', (x, 6, -6), (x + 4, 7, -2)), ('R', (x + 4, 2, -5), (x + 5, 5, -4))]
    cosa += [('E', (3, 1, -5), (6, 8, -2)), ('E', (4, 8, -4), (5, 11, -3)), ('D', (4, 11, -4), (5, 12, -3)), ('N', (8, 1, -7), (14, 4, -3))]
    return vetrina('amb_vetrina_taverna', cosa, 1661)


def vetrina_bottega():
    """La bottega generica: tre rotoli di stoffa coricati e un cesto. Si cambia con la vetrina di un mestiere."""
    cosa = []
    for i, (c, y) in enumerate((('T', 1), ('B', 4), ('E', 7))):
        cosa.append((c, (-13 + i, y, -6), (-3 + i, y + 3, -3)))
    cosa += [('D', (2, 1, -7), (10, 5, -2)), ('L', (2, 5, -7), (10, 6, -6)), ('L', (2, 5, -3), (10, 6, -2)), ('N', (3, 5, -6), (9, 7, -3))]
    return vetrina('amb_vetrina_bottega', cosa, 1671)


# ---- le insegne -----------------------------------------------------------------------------------------------

SEGNI = {
    'fabbro': ['.HHHH....', '.HHHH....', '...L.....', '...L.....', '...L.....', 'AAAAAAAA.', '.AAAAAA..', '...AA....', '..AAAA...'],
    'erborista': ['....G....', '...GGG...', '.G..S..G.', 'GGG.S.GGG', '.G.GSG.G.', '...GSG...', '....S....', '...CCC...', '..CCCCC..'],
    'alchimista': ['...WWW...', '....V....', '....V....', '...VVV...', '..VVVVV..', '.VPPPPPV.', '.VPPPPPV.', '.VPPPPPV.', '..VVVVV..'],
    'taverna': ['.FFFFF...', '.FFFFFF..', '.RRRRR...', '.RDRDR.RR', '.RDRDR..R', '.RDRDR..R', '.RDRDR.RR', '.RRRRRRR.', '..RRRRR..'],
    'bottega': ['....O....', '.OOOOOOO.', '.O..O..O.', 'O.O.O.O.O', 'OOO.O.OOO', '....O....', '....O....', '..OOOOO..', '.OOOOOOO.'],
    'vuota': [],
}
BANDIERA = 37        # il bordo verso la porta della bandiera, in unità dal mezzo del fronte: sta sul pilastro fra porta e finestra


def insegna(mestiere, seme):
    """L'insegna di un mestiere, da posare con lo stesso posto e gli stessi gradi del corpo della bottega: la tavola di 3 × 0,8 m
    sopra la porta, col bordo basso a 4 m, e la bandiera di 0,8 × 0,8 m da 3 m in su, che sporge 1 m sullo sporto. Il segno è lo
    stesso nei due posti, dai due lati della bandiera; senza scritte. La vuota è quella della bottega chiusa."""
    segno = SEGNI[mestiere]
    chiavi = sorted({c for riga in segno for c in riga if c != '.'})
    m = Arredo(f'amb_insegna_bottega_{mestiere}', {'scuro': legno(64, 32, seme, SCURO), 'chiaro': legno(48, 16, seme + 1, LEGNO[1:]),
                                                     'ferro': stoffa(16, 16, T['ferro'], seme + 2), **tinte(*chiavi, seme=seme + 3)})
    m.sc('cornice', -24, 64, 2, 48, 13, 2, 'scuro')
    m.sc('fondo', -22.5, 65.5, 4, 45, 10, 1, 'chiaro')
    for i, x in enumerate((-20, 18)):
        m.sc(f'staffa_{i + 1}', x, 77, 0, 2, 2, 4, 'ferro')
    b = BANDIERA + 6.5                                  # il mezzo della bandiera
    m.sc('braccio', b - 1, 62, 0, 2, 2, 17, 'scuro')
    for i, z in enumerate((3, 13)):
        m.sc(f'catena_{i + 1}', b - 0.5, 61, z, 1, 1, 1, 'ferro')
    m.sc('bandiera', b - 1, 48, 2, 2, 13, 13, 'scuro')
    m.sc('bandiera_fondo', b - 1.5, 49, 3, 3, 11, 11, 'chiaro')

    def disegna(nome, cella):
        for j, riga in enumerate(segno):
            i = 0
            while i < len(riga):
                c = riga[i]
                k = i
                while k < len(riga) and riga[k] == c:
                    k += 1
                if c != '.':
                    cella(f'{nome}_{j + 1}_{i + 1}', i, k, 8 - j, c)
                i = k
    disegna('segno', lambda nome, i, k, y, c: m.sc(nome, -4.5 + i, 66 + y, 5, k - i, 1, 1, f'tinta_{c}'))
    for lato, x in (('ovest', b - 2.5), ('est', b + 1.5)):
        disegna(f'segno_{lato}', lambda nome, i, k, y, c, x=x, lato=lato: m.sc(nome, x, 50 + y, 4 + (i if lato == 'est' else 9 - k), 1, 1, k - i, f'tinta_{c}'))
    return m


def insegna_bottega_fabbro():
    return insegna('fabbro', 1681)


def insegna_bottega_erborista():
    return insegna('erborista', 1691)


def insegna_bottega_alchimista():
    return insegna('alchimista', 1701)


def insegna_bottega_taverna():
    return insegna('taverna', 1711)


def insegna_bottega_bottega():
    return insegna('bottega', 1721)


def insegna_bottega_vuota():
    return insegna('vuota', 1731)


# ---- banco e taverna ------------------------------------------------------------------------------------------

def bancone_bottega():
    """Un modulo di bancone di 1,5 × 1 m, alto 1: chi compra sta a −Z. Quattro fanno il banco della piccola (6 m), sei quello
    della grande (9 m). L'origine è nel mezzo del modulo."""
    m = Arredo('amb_bancone_bottega', {'assi': tronchi(32, 16, LEGNO[:4], 1741), 'piano': legno(32, 16, 1742, LEGNO[1:]), 'scuro': legno(32, 16, 1743, SCURO)})
    m.sc('corpo', -12, 0, -6, 24, 14, 13, 'assi')
    m.sc('piano', -12, 14, -8, 24, 2, 16, 'piano')
    m.sc('zoccolo', -12, 0.5, -7, 24, 2, 1, 'scuro')
    m.sc('listello', -12, 10.5, -7, 24, 1, 1, 'scuro')
    m.sc('mensola', -11, 6, 7, 22, 1, 1, 'scuro')
    m.ferma = [(-12, 0, -7.2, 12, 16, 7.2)]   # meno di una cella in z: il piano del banco non è un pavimento (LevelCheck)
    return m


def tavolo_taverna():
    """Il tavolo della taverna, 2 × 1 m, alto 0,75: due cavalletti e il piano d'assi. L'origine è nel mezzo."""
    m = Arredo('amb_tavolo_taverna', {'piano': legno(32, 16, 1751, LEGNO[1:]), 'scuro': legno(32, 16, 1752, SCURO)})
    m.sc('piano', -16, 10, -8, 32, 2, 16, 'piano')
    for i, x in enumerate((-13, 11)):
        m.sc(f'gamba_{i + 1}', x, 2, -5, 2, 8, 10, 'scuro')
        m.sc(f'piede_{i + 1}', x - 1, 0, -7, 4, 2, 14, 'scuro')
    m.sc('traversa', -11, 4, -1, 22, 2, 2, 'scuro')
    m.ferma = [(-16, 0, -7.2, 16, 12, 7.2)]   # come il banco: il piano del tavolo non è un pavimento
    return m


def panca_taverna():
    """La panca della taverna, 2 × 0,375 m, alta 0,4375: va lungo il tavolo, a 0,85 m dal suo mezzo."""
    m = Arredo('amb_panca_taverna', {'piano': legno(32, 16, 1761, LEGNO[1:]), 'scuro': legno(16, 16, 1762, SCURO)})
    m.sc('seduta', -16, 6, -3, 32, 1, 6, 'piano')
    for i, x in enumerate((-14, 12)):
        m.sc(f'gamba_{i + 1}', x, 0, -2, 2, 6, 4, 'scuro')
    m.ferma = [(-16, 0, -3, 16, 7, 3)]
    return m


def tettoia_dehors():
    """La tettoia dei tavoli fuori della taverna, 5 × 6 m: quattro pali, due correnti e la falda di coppi, bassa a −X (3,25 m) e
    alta a +X, dove sta la taverna. Libera sotto fino a 3,25 m. L'origine è nel mezzo, a terra; fermano solo i pali."""
    m = Arredo('amb_tettoia_dehors', {'pali': venature(16, 64, SCURO, 1771), 'trave': venature(96, 16, SCURO, 1772), 'trave_lato': venature(16, 96, SCURO, 1773),
                                       'tegole': tegole(32, 96, T['tegole'], 1774), 'fianco': tegole(96, 16, T['tegole'], 1775), 'sotto': assi(32, 96, LEGNO, 1776)})
    for i, (x, z) in enumerate(((-38, -46), (34, -46), (-38, 42), (34, 42))):
        m.sc(f'palo_{i + 1}', x, 0, z, 4, 52 if x < 0 else 60, 4, 'pali')
    for i, (x, y) in enumerate(((-38, 52), (34, 60))):
        m.sc(f'corrente_{i + 1}', x, y, -47, 4, 4, 94, lungo_z('trave'))
    for k in range(4):
        m.cubo(f'falda_{k + 1}', (-40 + 20 * k, 56, -48), (-20 + 20 * k, 60 + 4 * k, 48),
               {'lati': 'tegole', 'east': 'fianco', 'west': 'fianco', 'up': 'tegole', 'down': 'sotto'})
        if k < 3:
            vuote(m, 'east')
    m.ferma = [(x, 0, z, x + 4, 52 if x < 0 else 60, z + 4) for x, z in ((-38, -46), (34, -46), (-38, 42), (34, 42))]
    return m


# ---- i pavimenti e l'androne ----------------------------------------------------------------------------------

def pavimento_bottega():
    return blocco('amb_pavimento_bottega', [mattoni(16, 16, T['terracotta'], 1781 + i, 8, (8, 14)) for i in range(4)], cotto(1785), cotto(1786))


def lastrico():
    return blocco('amb_lastrico', [mattoni(16, 16, PIETRA, 1791 + i, 8, (8, 14)) for i in range(4)], lastre(1795), lastre(1796))


def arco_androne():
    """Una bocca dell'androne (§3): il vano di 5 × 4 m in un muro di pietre grosse spesso 1 m e largo 7, alto 6 (dal piano
    dell'androne, +6, al Belvedere, +12), con l'arco ribassato di conci e la chiave. La faccia a vista è a −Z, come amb_contenimento;
    l'origine è nel mezzo del vano, a terra, a metà del muro. Fermano i due piedritti e il muro sopra l'arco, da 4 m in su."""
    m = Arredo('amb_arco_androne', {'pietra': mattoni(64, 96, T['roccia'], 1801, 8, (10, 18)), 'conci': mattoni(48, 32, PIETRA, 1802, 8, (6, 10)),
                                     'stipite': mattoni(32, 64, PIETRA, 1803, 8, (6, 10)), 'chiave': piastrelle(32, 32, PIETRA[2:], 1804, 30, (2, 4))})
    for i, x in enumerate((-56, 40)):
        m.sc(f'piedritto_{i + 1}', x, 0, -8, 16, 96, 16, 'pietra')
        vuote(m, 'east' if i == 0 else 'west')
    for i, x in enumerate((-40, -8, 24)):
        m.sc(f'sopra_{i + 1}', x, 64, -8, min(32, 40 - x), 32, 16, 'pietra')
        vuote(m, 'down')
    # Gli stipiti e l'arco di conci, che sporgono di un voxel dalle due facce senza stringere il vano; la chiave nel mezzo.
    for i, x in enumerate((-44, 40)):
        m.sc(f'stipite_{i + 1}', x, 0, -9, 4, 64, 18, 'stipite')
    for i, (x0, x1) in enumerate(((-44, -6), (6, 44))):
        m.sc(f'arco_{i + 1}', x0, 64, -9, x1 - x0, 8, 18, 'conci')
    m.sc('chiave', -6, 64, -10, 12, 12, 20, 'chiave')
    a_terra(m)
    m.ferma = [(-56, 0, -8, -40, 96, 8), (40, 0, -8, 56, 96, 8), (-40, 64, -8, 40, 96, 8)]
    return m


PEZZI = (bottega_piccola, bottega_grande, bottega_chiusa, finestra_bottega, finestra_bottega_vetro,
         vetrina_fabbro, vetrina_erborista, vetrina_alchimista, vetrina_taverna, vetrina_bottega,
         insegna_bottega_fabbro, insegna_bottega_erborista, insegna_bottega_alchimista, insegna_bottega_taverna, insegna_bottega_bottega,
         insegna_bottega_vuota, bancone_bottega, tavolo_taverna, panca_taverna, tettoia_dehors, pavimento_bottega, lastrico, arco_androne)


# ---- pezzi.json e la scena ------------------------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {
    'amb_bottega_piccola': '', 'amb_bottega_grande': '', 'amb_bottega_chiusa': '',
    'amb_finestra_bottega': '"seeThrough": true',
    'amb_finestra_bottega_vetro': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bancone_bottega': '"visibleTo": 30', 'amb_tavolo_taverna': '"visibleTo": 30', 'amb_panca_taverna': '"visibleTo": 30',
    'amb_tettoia_dehors': '',
    'amb_pavimento_bottega': '"blocksWalk": false, "castsShadow": false, "turns": true',
    'amb_lastrico': '"blocksWalk": false, "castsShadow": false, "turns": true',
    'amb_arco_androne': '',
}
for _m in SEGNI:
    RIGHE[f'amb_insegna_bottega_{_m}'] = SOLO_VISTA
for _m in ('fabbro', 'erborista', 'alchimista', 'taverna', 'bottega'):
    RIGHE[f'amb_vetrina_{_m}'] = f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30'
IN_SCENA = {'amb_finestra_bottega_vetro'}
CELLE = {'amb_pavimento_bottega', 'amb_lastrico'}


def riga_pezzo(m):
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in IN_SCENA else "model"}": "{m.nome}"']
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe dei pezzi stanno dopo `lanterna_strada`, l'ultima di genera_citta.py, ognuna con la virgola."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nomi = {m.nome[4:] for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nomi)]
    dopo = next(i for i, r in enumerate(righe) if r.startswith('    { "id": "lanterna_strada",')) + 1
    righe[dopo:dopo] = [riga_pezzo(m) + ',' for m in modelli]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def scena_vetro():
    testo = '''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_finestra_bottega_vetro.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/vetro.tres" id="2_glass"]

[node name="Pane" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
material_override = ExtResource("2_glass")
'''
    with open(os.path.join(GIOCO, 'scenes', 'visual', 'amb_finestra_bottega_vetro.tscn'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo)


# ---- il luogo di prova: le botteghe nei loro lotti ------------------------------------------------------------

def gira(x, z, gradi):
    g = round(gradi / 90) * 90 % 360   # come LevelPlanner: la scatola si gira al quarto più vicino
    return {0: (x, z), 90: (z, -x), 180: (-x, -z), 270: (-z, x)}[g]


def nel_luogo(box, x, y, z, gradi):
    a, b = gira(box[0], box[2], gradi), gira(box[3], box[5], gradi)
    return (x + min(a[0], b[0]), y + box[1], z + min(a[1], b[1]), x + max(a[0], b[0]), y + box[4], z + max(a[1], b[1]))


# Gli arredi di ogni mestiere nella piccola, nelle coordinate del lotto (x da 0 a 14 verso est, z da 0 a 15 verso sud; il fronte a
# sud): due contro il muro di fondo, uno per fianco, a 2 m e più dal banco e fuori dallo spazio davanti a lui.
ARREDI = {
    'fabbro': [('rastrelliera', 3, 1.5, 180), ('scaffale_lingotti', 12, 1.5, 180), ('incudine', 2, 9.5, 90), ('manichino', 12, 9.5, 270)],
    'alchimista': [('scaffale_pozioni', 3, 1.5, 180), ('libreria', 12, 1.5, 180), ('alambicco', 1.5, 9.5, 270), ('calderone', 12, 9.5, 0)],
    'erborista': [('speziale', 3, 1.5, 180), ('scaffale_pozioni', 12, 1.5, 180), ('pianta_alta', 2, 9.5, 0), ('semenzaio', 12.5, 10, 90)],
    'bottega': [('scaffale', 3, 1.5, 180), ('credenza', 12, 1.5, 180), ('sacchi', 2, 9.5, 20), ('cassa', 12, 9.5, 15)],
}
LOTTI = (('fabbro', PICCOLA, 'blacksmith'), ('alchimista', PICCOLA, 'alchemist'), ('erborista', PICCOLA, 'herbalist'),
         ('bottega', PICCOLA, None), ('chiusa', PICCOLA, None), ('taverna', GRANDE, 'innkeeper'))


def lotto(nome, misura, x0):
    """Le copie, le celle del pavimento e l'uscita di una bottega col lato ovest in x0. Restituisce anche il posto del mercante e lo
    spazio davanti al banco, per le prove."""
    W = misura['largo']
    cx, porta = x0 + W / 2, misura['porta']
    chiusa = nome == 'chiusa'
    corpo = 'bottega_chiusa' if chiusa else 'bottega_grande' if misura is GRANDE else 'bottega_piccola'
    copie = [(corpo, cx, 0, 14, 0), (f'insegna_bottega_{"vuota" if chiusa else nome}', cx, 0, 14, 0)]
    celle = [('pavimento_bottega', x0 + i, k) for i in range(W) for k in range(14)] + [('lastrico', x0 + i, 14) for i in range(W)]
    if chiusa:
        return copie, celle, [], None
    for c in misura['finestre']:
        copie += [('finestra_bottega', cx + c, 1, 13.5, 0), ('finestra_bottega_vetro', cx + c, 1, 13.5, 0), (f'vetrina_{nome}', cx + c, 1, 13.5, 0)]
    moduli = misura['banco']
    copie += [('bancone_bottega', cx + 1.5 * (i - (moduli - 1) / 2), 0, 5.5, 180) for i in range(moduli)]
    lampade = (cx,) if misura is PICCOLA else (cx - 2.5, cx + 2.5)
    for x in lampade:
        copie += [('lampada_soffitto', x, 2.5, 5.5, 20), ('luce_lampada', x, 3.5, 5.5, 0)]
    if misura is GRANDE:
        for x in (x0 + 3, x0 + W - 3):
            for z in (7.5, 11.6):
                copie += [('tavolo_taverna', x, 0, z, 0), ('panca_taverna', x, 0, z - 0.85, 0), ('panca_taverna', x, 0, z + 0.85, 180)]
        copie += [('camino', x0 + 1.5, 0, 1.5, 270), ('barile', x0 + 16.5, 0, 1.6, 10), ('barile', x0 + 17.4, 0, 1.55, 55), ('barile', x0 + 18.3, 0, 1.6, 30),
                  ('scaffale', x0 + 8, 0, 1.5, 180)]
    else:
        copie += [(p, x0 + x, 0, z, g) for p, x, z, g in ARREDI[nome]]
    uscita = f'uscita sud {int(cx - porta / 2)} 1 13 larga {porta}'
    mercante = (int(cx), 4)
    davanti = (cx - (4 if misura is PICCOLA else 5), 6, cx + (4 if misura is PICCOLA else 5), 10)
    return copie, celle, [uscita], (mercante, davanti, (x0 + 1, x0 + W - 1))


def controlla_lotti(posati, librerie):
    """Le misure del §12 sulle copie: il mercante libero, lo spazio davanti al banco libero, 3 (5) m liberi ai lati del banco, 2 m
    fra un arredo e l'altro e dal banco, ciò che ferma dentro l'interno; e, nel corpo, la porta e il soffitto."""
    righe = []
    for nome, (copie, info) in posati.items():
        if info is None:
            continue
        (mx, mz), (d0, dz0, d1, dz1), (i0, i1) = info
        arredi = [(p, nel_luogo(b, x, y, z, g)) for p, x, y, z, g in copie for b in librerie.get(p, [])
                  if p not in ('bottega_piccola', 'bottega_grande', 'finestra_bottega') and y < 1]
        for p, (x0, _, z0, x1, _, z1) in arredi:
            assert i0 - 1e-6 <= x0 and x1 <= i1 + 1e-6 and 1 - 1e-6 <= z0 and z1 <= 13 + 1e-6, f'{nome}: {p} fuori dall\'interno'
            assert not (x0 < mx + 1 and x1 > mx and z0 < mz + 1 and z1 > mz), f'{nome}: {p} nella cella del mercante'
            assert not (x0 < d1 and x1 > d0 and z0 < dz1 and z1 > dz0), f'{nome}: {p} davanti al banco'
        banco = [a for p, a in arredi if p == 'bancone_bottega']
        bx0, bx1 = min(a[0] for a in banco), max(a[3] for a in banco)
        altri = [(p, a) for p, a in arredi if p != 'bancone_bottega']
        gruppi = []
        for p, a in altri:
            vicini = [g for g in gruppi if any(distanza(a, b) < 0.6 for _, b in g)]
            for g in vicini:
                gruppi.remove(g)
            gruppi.append([(p, a)] + [v for g in vicini for v in g])
        for i, g in enumerate(gruppi):
            for _, a in g:
                assert all(distanza(a, b) >= 2 - 1e-6 for _, b in [(None, (bx0, 0, 5, bx1, 1, 6))]), f'{nome}: {g[0][0]} a meno di 2 m dal banco'
                for h in gruppi[i + 1:]:
                    assert all(distanza(a, b) >= 2 - 1e-6 for _, b in h), f'{nome}: {g[0][0]} e {h[0][0]} a meno di 2 m'
        lati = min(bx0 - i0, i1 - bx1)
        righe.append(f'{nome}: banco {bx1 - bx0:g} × 1 m, faccia a 7 m dalla porta; ai lati {lati:g} m; mercante nella cella {mx} {mz}; '
                     f'davanti {d1 - d0:g} × {dz1 - dz0:g} m liberi; {len(gruppi)} arredi')
    return righe


def distanza(a, b):
    dx = max(0, a[0] - b[3], b[0] - a[3])
    dz = max(0, a[2] - b[5], b[2] - a[5])
    return (dx * dx + dz * dz) ** 0.5


def campione():
    x, posati, celle, copie, uscite, mercanti = 0, {}, [], [], [], []
    for nome, misura, chi in LOTTI:
        c, k, u, info = lotto(nome, misura, x)
        posati[nome] = (c, info)
        copie += c
        celle += k
        uscite += u
        if info and chi:
            mercanti.append(f'// mercante {info[0][0]} 1 {info[0][1]} {chi}   (nel lotto, quando chi fa la città ce lo mette)')
        x += misura['largo']
    larghezza = x
    simboli = {'pavimento_bottega': 'p', 'lastrico': 'l'}
    griglia = [['.'] * larghezza for _ in range(15)]
    for p, i, k in celle:
        griglia[k][i] = simboli[p]
    righe = ['sanzen-livello 1',
             '// Le botteghe dei mestieri nello stile della città grande (SNZ-158), nei lotti della pianta di SNZ-141 (§11-§13), coi fronti a sud:',
             '// fabbro, alchimista, erborista, la bottega generica e la chiusa (piccole, 14 × 15 m con lo sporto), la taverna (grande, 21 × 15).',
             '// Ogni lotto è un blocco: le sue celle e le sue copie si ricopiano spostandole; i mercanti li mette chi fa la città (qui sotto, in',
             '// commento, i loro posti). La scrive prova/genera_botteghe.py.',
             'nome botteghe_campione', 'tipo edificio', f'dimensioni {larghezza} 10 15', '', 'legenda', 'p pavimento_bottega', 'l lastrico',
             '', 'strato 0', *(''.join(r) for r in griglia), '', 'copie']
    righe += [f'{p} {n(16 * x)} {n(16 * y)} {n(16 * z)} {g}' for p, x, y, z, g in copie]
    righe += ['', 'marcatori', *uscite, *mercanti]
    with open(os.path.join(GIOCO, 'livelli', 'prova', 'botteghe_campione.livello'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')
    return posati


# ---- le misure della pianta -----------------------------------------------------------------------------------

def controlla(m):
    nome = m.nome[4:]
    righe = []

    def vicino(a, b, cosa, quanto=0.0):
        assert abs(a - b) <= quanto + 1e-9, f'{nome}: {cosa} {a:g} invece di {b:g}'
        righe.append(f'{cosa} {a:g} m')
    if nome.startswith('bottega_'):
        mis = m.misura
        corpo = m.ferma[0] if nome == 'bottega_chiusa' else None
        vicino(mis['largo'] * 16 / 16, 21 if mis is GRANDE else 14, 'fronte')
        vicino(FONDO / 16, 14, 'corpo')
        vicino(GRONDA / 16, 5.5, 'gronda')
        vicino(m.colmo / 16, mis['colmo'], 'colmo')
        if corpo:
            righe.append('corpo pieno')
        else:
            vicino(SOFFITTO / 16, 4.5, 'soffitto')
            vicino((2 * mis['largo'] * 8 - 2 * MURO) / 16, mis['largo'] - 2, 'interno largo')
            vicino((FONDO - 2 * MURO) / 16, 12, 'interno profondo')
            vicino(mis['porta'], 5 if mis is GRANDE else 4, 'porta larga')
            vicino(PORTA_ALTA / 16, 4, 'porta alta')
            vicino(ARCHITRAVE / 16, 2.1, 'finestre fino a', 0.03)
    elif nome == 'finestra_bottega':
        vicino(32 / 16, 2, 'vano')
    elif nome == 'bancone_bottega':
        vicino(24 / 16, 1.5, 'modulo')
        vicino(16 / 16, 1, 'alto')
    elif nome == 'tavolo_taverna':
        vicino(2, 2, 'tavolo')
    elif nome.startswith('insegna_bottega_'):
        vicino(48 / 16, 3, 'tavola')
        vicino(64 / 16, 4, 'bordo basso')
        vicino(13 / 16, 0.8, 'bandiera', 0.02)
        vicino(48 / 16, 3, 'bandiera da')
        vicino(17 / 16, 1, 'sporge', 0.07)
    elif nome == 'arco_androne':
        vicino(80 / 16, 5, 'vano largo')
        vicino(64 / 16, 4, 'vano alto')
        vicino(16 / 16, 1, 'spesso')
    return righe



# ---- i .import (Godot li riscrive uguali con strumenti/import: qui ci sono quelli che mancano) -------------------

UID = 'abcdefghijklmnopqrstuvwxy012345678'


def uid(percorso):
    """Un uid di Godot (base 34, come ResourceUID::id_to_text) dal percorso: lo stesso a ogni giro."""
    v = int(hashlib.md5(('sanzen/' + percorso).encode()).hexdigest()[:15], 16) & ((1 << 62) - 1)
    testo = ''
    while True:
        testo = UID[v % 34] + testo
        v //= 34
        if not v:
            return 'uid://' + testo


def importazioni(modelli):
    with open(os.path.join(CARTELLA, 'amb_lanterna_strada.png.import'), encoding='utf-8') as f:
        png = f.read()
    with open(os.path.join(CARTELLA, 'amb_lanterna_strada.bbmodel.import'), encoding='utf-8') as f:
        bb = f.read()
    for m in modelli:
        for nome, modello in [(m.nome + '.bbmodel', bb)] + [(i[0] + '.png', png) for i in m.immagini]:
            dove = os.path.join(CARTELLA, nome + '.import')
            if os.path.exists(dove):
                continue
            vecchio = 'amb_lanterna_strada' + nome[nome.index('.'):]
            res = 'res://asset/modelli/'
            testo = modello.replace(hashlib.md5((res + vecchio).encode()).hexdigest(), hashlib.md5((res + nome).encode()).hexdigest())
            testo = testo.replace(vecchio, nome)
            testo = '\n'.join(f'uid="{uid(res + nome)}"' if r.startswith('uid=') else r for r in testo.split('\n'))
            with open(dove, 'w', encoding='utf-8', newline='\n') as f:
                f.write(testo)

if __name__ == '__main__':
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        misure = controlla(modello)
        modello.scrivi()
        print(f"{modello.nome}: {12 * len(modello.cubi)} triangoli, {len(modello.cubi)} cubi, texture {modello.immagini[0][1].w}×{modello.immagini[0][1].h};",
              '; '.join(misure))
    scrivi_pezzi([m for m in modelli])
    scena_vetro()
    importazioni(modelli)
    posati = campione()
    with open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8') as f:
        voci = json.load(f)['entries']
    librerie = {v['id']: (v.get('boxes') or [[-0.5, 0, -0.5, 0.5, 1, 0.5]]) for v in voci if v.get('blocksWalk', True)}
    for riga in controlla_lotti(posati, librerie):
        print(riga)
