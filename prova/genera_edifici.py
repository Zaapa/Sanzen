"""Disegna i pezzi amb_* di città, campo base e regione (SNZ-6): case, strutture, botteghe, nodi, barile e vaso.

Gli attrezzi e i colori sono di genera_ambienti.py, che si lancia prima perché scrive la tavolozza.

    python prova/genera_edifici.py
"""
import math
import random

from genera_ambienti import Modello, T, Toppa, assi, blocco, corteccia, piastrelle, venature


class Pezzo(Modello):
    def sc(self, nome, x, y, z, w, h, d, materiali, gradi=(0, 0, 0), perno=None):
        """Una scatola dall'angolo e dalle misure."""
        self.cubo(nome, (x, y, z), (x + w, y + h, z + d), materiali, gradi, perno)

    def luce(self, w, h):
        """La seconda texture, quella che fa luce da sé."""
        self.immagini.append((self.nome + '_emissivo', Toppa(w, h, None), []))


# ---- toppe ----------------------------------------------------------------------------------------------------

def mattoni(w, h, toni, seme, alti=8, lunghi=(10, 16)):
    """Corsi di pietre sfalsate: le fughe scure, ogni pietra col suo tono, luce sopra."""
    r = random.Random(seme)
    t = Toppa(w, h, toni[0])
    for y in range(0, h, alti):
        x = -r.randint(0, 6)
        while x < w:
            largo, tono = r.randint(*lunghi), r.choice((1, 2, 2, min(3, len(toni) - 1)))
            t.rett(x, y, largo - 1, alti - 1, toni[tono])
            for _ in range(largo * alti // 40):
                t.rett(r.randint(x, x + largo - 4), r.randint(y + 1, y + alti - 4), r.randint(2, 3), 2, toni[max(1, tono - 1)])
            t.rett(x, y, largo - 1, 1, toni[min(len(toni) - 1, tono + 1)])
            x += largo
    return t


def muro_cella(toni, seme):
    """Due corsi che combaciano con la cella accanto: la pietra sul bordo ha sempre lo stesso tono."""
    r = random.Random(seme)
    t = Toppa(16, 16, toni[0])
    for x, y, w, tono in ((0, 0, 5, 2), (6, 0, 7, r.choice((1, 3))), (14, 0, 2, 2), (0, 8, 9, 2), (10, 8, 6, 2)):
        t.rett(x, y, w, 7, toni[tono])
        t.rett(x, y, w, 1, toni[tono + 1])
        if w > 4:
            t.rett(x + r.randint(1, w - 4), y + r.randint(2, 4), 3, 2, toni[tono + r.choice((-1, 1))])
    return t


def tegole(w, h, toni, seme):
    r = random.Random(seme)
    t = Toppa(w, h, toni[2])
    for y in range(0, h, 4):
        for x in range(-2 if (y // 4) % 2 else 0, w, 4):
            tono = r.choice((1, 2, 2, 3))
            t.rett(x, y, 4, 4, toni[tono])
            t.rett(x, y, 4, 1, toni[tono + 1])
            t.rett(x, y, 1, 4, toni[0])
    return t


def strisce(w, h, uno, due, seme):
    r = random.Random(seme)
    t = Toppa(w, h, uno[1])
    for x in range(0, w, 8):
        toni = uno if (x // 8) % 2 == 0 else due
        t.rett(x, 0, 8, h, toni[1])
        for _ in range(h // 3):
            t.rett(x + r.randint(0, 5), r.randint(0, h - 1), 3, 2, toni[r.choice((0, 1, 2))])
    return t


def tronchi(w, h, toni, seme):
    """Pali in piedi larghi 4."""
    r = random.Random(seme)
    t = Toppa(w, h, toni[1])
    for x in range(0, w, 4):
        t.rett(x, 0, 4, h, toni[r.choice((1, 2))])
        t.rett(x, 0, 1, h, toni[0])
        for _ in range(h // 6):
            t.rett(x + r.randint(1, 2), r.randint(0, h - 1), 1, r.randint(2, 6), toni[r.choice((0, 2, len(toni) - 1))])
    return t


LEGNO, SCURO = T['legno'], T['legno scuro']
FERRO, CHIARO = T['ferro'], T['ferro chiaro']
PIETRA, INTONACO = T['pietra chiara'], T['intonaco']


# ---- case e bordi ---------------------------------------------------------------------------------------------

def muro_intonaco():
    return blocco('amb_muro_intonaco', [piastrelle(16, 16, INTONACO[1:], 301 + i, 22, (2, 5)) for i in range(4)],
                  venature(16, 16, SCURO, 305), venature(16, 16, SCURO, 306))


def muro_legno():
    """Travi in piedi: gli spigoli delle case e il giro sotto il tetto."""
    return blocco('amb_muro_legno', [tronchi(16, 16, SCURO, 311 + i) for i in range(4)], venature(16, 16, SCURO, 315), venature(16, 16, SCURO, 316))


def muro_pietra_chiara():
    """La base delle case e le mura: impilato quattro volte chiude un bordo."""
    return blocco('amb_muro_pietra_chiara', [muro_cella(PIETRA, 321 + i) for i in range(4)], muro_cella(PIETRA, 325), muro_cella(PIETRA, 326))


def solaio_legno():
    """Assi: il pavimento e il soffitto di chi ha un interno."""
    return blocco('amb_solaio_legno', [venature(16, 16, SCURO, 331 + i) for i in range(4)], assi(16, 16, LEGNO, 335), assi(16, 16, LEGNO[:4], 336))


def finestra():
    """Una cella di muro con la finestra accesa davanti e dietro (−Z e +Z)."""
    m = Pezzo('amb_finestra', 64, 32)
    m.luce(16, 16)
    m.toppa('muro', piastrelle(32, 32, INTONACO[1:], 341, 90, (2, 5)))
    m.toppa('legno', venature(32, 32, SCURO, 342))
    m.toppa('vetro', piastrelle(16, 16, T['vetro acceso'], 343, 30, (2, 4)), 1)
    m.sc('muro', -8, 0, -8, 16, 16, 16, {'lati': 'muro', 'up': 'legno', 'down': 'legno'})
    legno = ('legno', 0, 0)
    m.sc('vetro', -5, 3, -8.5, 10, 10, 17, {'lati': 'vetro', 'up': legno, 'down': legno, 'east': legno, 'west': legno})
    for nome, x, y, w, h in (('davanzale', -7, 1, 14, 2), ('sopra', -6, 13, 12, 2), ('lato_1', -6, 3, 1, 10), ('lato_2', 5, 3, 1, 10)):
        m.sc(nome, x, y, -9, w, h, 18, 'legno')
    m.sc('croce_1', -4.5, 7.5, -9, 9, 1, 18, 'legno')
    m.sc('croce_2', -0.5, 3.5, -9.5, 1, 9, 19, 'legno')
    return m


def porta_telaio():
    """Il telaio di un vano di 2 × 3 m: l'origine è nella prima delle due celle."""
    m = Pezzo('amb_porta_telaio', 48, 48)
    m.toppa('telaio', venature(32, 48, SCURO, 351))
    m.sc('telaio_1', -8, 0, -4, 3, 48, 8, 'telaio')
    m.sc('telaio_2', 21, 0, -4, 3, 48, 8, 'telaio')
    m.sc('telaio_3', -5, 44, -4, 26, 4, 8, 'telaio')
    return m


def porta_anta():
    """Un'anta: l'origine è sul cardine, l'anta va verso +X. Nel telaio i cardini sono a x = −5/16 e 21/16 m; l'altra è girata
    di 180°. Aperta: 90° in più."""
    m = Pezzo('amb_porta_anta', 48, 48)
    m.toppa('assi', tronchi(16, 48, LEGNO[:4], 352))
    m.toppa('ferro', piastrelle(16, 16, FERRO, 353, 24, (2, 4)))
    m.toppa('oro', piastrelle(16, 16, T['oro'], 354, 24, (1, 2)))
    m.sc('anta', 0, 0, -2, 13, 44, 4, 'assi')
    for j, y in enumerate((6, 34)):
        m.sc(f'bandella_{j + 1}', 0.5, y, -2.5, 11, 3, 5, 'ferro')
    m.sc('pomo', 10, 20, -3, 2, 3, 6, 'oro')
    return m


def tetto():
    """Una cella di falda, piena: sale di 1 m verso +Z. I fianchi sono intonaco, e fanno da timpano."""
    m = Pezzo('amb_tetto', 64, 48)
    m.toppa('tegole', tegole(32, 32, T['tegole'], 361))
    m.toppa('muro', piastrelle(32, 16, INTONACO[1:], 362, 40, (2, 5)))
    m.toppa('sotto', venature(32, 32, SCURO, 363))
    # Quattro file di tegole; ogni fila sporge di un voxel su quella sotto.
    for i in range(4):
        z = -9 + 4 * i
        m.sc(f'fila_{i + 1}', -8, 4 * i, z, 16, 4, 8 - z, {'lati': 'muro', 'north': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    return m


def tetto_colmo():
    """La fila in cima, a cavallo fra due falde."""
    m = Pezzo('amb_tetto_colmo', 32, 32)
    m.toppa('tegole', tegole(16, 32, T['tegole'], 364))
    m.toppa('sotto', venature(16, 16, SCURO, 365))
    m.sc('colmo_1', -8, 0, -5, 16, 2, 10, {'lati': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    m.sc('colmo_2', -8, 2, -3, 16, 2, 6, {'lati': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    return m


def palizzata():
    """Una cella di bordo all'aperto, alta 4,3 m: pali appuntiti e due traverse."""
    m = Pezzo('amb_palizzata', 64, 80)
    m.toppa('palo', corteccia(32, 64, 371))
    m.toppa('punta', venature(16, 16, LEGNO, 372))
    m.toppa('traversa', venature(32, 16, SCURO, 373))
    for i, (z, alto) in enumerate(((-2, 64), (-1, 61), (-2.5, 63), (-1.5, 60))):
        x = -8 + 4 * i
        m.sc(f'palo_{i + 1}', x, 0, z, 4, alto, 4, {'lati': 'palo', 'up': 'punta', 'down': 'punta'})
        m.sc(f'punta_{i + 1}', x + 1, alto, z + 1, 2, 5 - i % 2, 2, 'punta')
    for i, y in enumerate((14, 44)):
        m.sc(f'traversa_{i + 1}', -7.5, y, -3.5, 15, 3, 7, 'traversa')
    return m


# ---- campo base -----------------------------------------------------------------------------------------------

def baule():
    """Il davanti a −Z."""
    m = Pezzo('amb_baule', 64, 32)
    m.toppa('assi', assi(16, 16, LEGNO[:4], 381))
    m.toppa('coperchio', venature(16, 16, LEGNO[1:], 382))
    m.toppa('ferro', piastrelle(16, 16, FERRO, 383, 26, (2, 4)))
    m.toppa('oro', piastrelle(16, 16, T['oro'], 384, 26, (1, 2)))
    m.sc('cassa', -7, 0, -5, 14, 7, 10, 'assi')
    m.sc('coperchio_1', -7, 7, -5, 14, 3, 10, 'coperchio')
    m.sc('coperchio_2', -7, 10, -3.5, 14, 2, 7, 'coperchio')
    for i, x in enumerate((-7.5, 5.5)):
        m.sc(f'fascia_{i + 1}a', x, 0.5, -5.5, 2, 10, 11, 'ferro')
        m.sc(f'fascia_{i + 1}b', x, 10.5, -4, 2, 2, 8, 'ferro')
    m.sc('bordo', -5.5, 6, -5.5, 11, 2, 11, 'ferro')
    m.sc('serratura', -1.5, 5, -6.5, 3, 4, 2, 'oro')
    return m


def lotto_vuoto():
    """Cinque celle per cinque, da costruire: paletti, corda e il materiale che aspetta. Non copre il terreno."""
    m = Pezzo('amb_lotto_vuoto', 112, 96)
    m.toppa('corda', piastrelle(80, 16, T['lino'], 391, 170, (1, 3)))
    m.toppa('corda_lunga', piastrelle(16, 80, T['lino'], 396, 170, (1, 3)))
    m.toppa('palo', corteccia(16, 16, 392))
    m.toppa('assi', venature(32, 32, LEGNO[1:], 393))
    m.toppa('pietra', mattoni(16, 16, PIETRA, 394, 8, (8, 12)))
    m.toppa('panno', piastrelle(16, 16, T['tenda rossa'], 395, 24, (2, 4)))
    for i, (x, z) in enumerate(((-39, -39), (36, -39), (-39, 36), (36, 36))):
        m.sc(f'palo_{i + 1}', x, 0, z, 3, 16, 3, 'palo')
        m.sc(f'nodo_{i + 1}', x - 0.5, 9, z - 0.5, 4, 2, 4, 'corda')
        m.sc(f'panno_{i + 1}', x + 1, 12, z + 3 if z < 0 else z - 5, 1, 3, 5, 'panno')
    for i, k in enumerate((-38, 37)):
        m.sc(f'corda_{i + 1}a', -36, 9.5, k, 72, 1, 1, 'corda')
        m.sc(f'corda_{i + 1}b', k, 9.5, -36, 1, 1, 72, {'lati': 'corda', 'up': 'corda_lunga', 'down': 'corda_lunga'})
    # In un angolo, perché in mezzo si vede che è vuoto.
    for i, (x, y, z, g) in enumerate(((10, 0, 16, 0), (13, 0, 20, 0), (11, 2, 17, 4), (12, 4, 19, -3))):
        m.sc(f'asse_{i + 1}', x, y, z, 20, 2, 3, 'assi', (0, g, 0))
    for i, (x, y, z) in enumerate(((-30, 0, 18), (-21, 0, 20), (-26, 5, 19))):
        m.sc(f'pietra_{i + 1}', x, y, z, 8, 5, 6, 'pietra', (0, (0, 12, -9)[i], 0))
    return m


def fuoco():
    """Solo la fiamma a blocchi delle torce, senza cesto: sta su braci e bracieri. La muove materiali/fiamma.tres."""
    m = Pezzo('amb_fuoco', 16, 16)
    m.immagini = [('amb_fuoco_emissivo', Toppa(16, 16, None), [])]
    toni = T['fiamma']
    t = Toppa(16, 16, toni[1])
    for a in range(16):
        for b in range(16):
            t.punto(a, b, toni[(0, 1, 1, 2, 2, 3, 2, 3, 1, 1, 2, 2, 1, 0, 1, 0)[(b + (a * 5 % 3)) % 16]])
    m.toppa('fiamma', t)
    for i, (x, b, k, w, alto, u) in enumerate(((-2, 0, -2, 4, 4, 0), (-1, 3, -1, 2, 4, 5), (-0.5, 6, -0.5, 1, 3, 8), (-2.5, 1, -0.5, 2, 5, 10), (0.5, 1, -2.5, 2, 4, 13))):
        m.cubo(f'fiamma_{i + 1}', (x, b, k), (x + w, b + alto, k + w), ('fiamma', u, 0))
    return m


def fucina():
    """Cinque celle per quattro, il davanti a −Z. Il fuoco e la luce li mette scenes/visual/fucina.tscn sulle braci."""
    m = Pezzo('amb_fucina', 256, 160)
    m.toppa('base', mattoni(80, 64, PIETRA, 401, 8, (10, 18)))
    m.toppa('muro', mattoni(80, 48, PIETRA, 402))
    m.toppa('tegole', tegole(48, 32, T['tegole'], 403))
    m.toppa('travi', venature(48, 48, SCURO, 404))
    m.toppa('legno', venature(32, 32, LEGNO, 405))
    m.toppa('ferro', piastrelle(32, 32, FERRO, 406, 90, (2, 5)))
    m.toppa('lama', piastrelle(16, 32, CHIARO, 407, 60, (1, 3)))
    m.toppa('scura', mattoni(32, 48, T['roccia scura'], 408))
    m.toppa('braci', piastrelle(32, 32, [FERRO[0], FERRO[1], T['fiamma'][0], FERRO[0]], 409, 190, (1, 3)))
    m.toppa('acqua', piastrelle(16, 16, T['coperta'], 410, 26, (2, 4)))
    m.sc('base', -38, 0, -28, 76, 2, 56, 'base')
    m.sc('muro_dietro', -36, 2, 20, 72, 44, 6, 'muro')
    m.sc('muro_lato', -36.5, 2, -4, 6, 18, 24, 'muro')
    # Il focolare a destra, con la cappa e il camino alto 5,5 m.
    m.sc('focolare', 6, 2, -8, 29, 13, 28, 'scura')
    m.sc('orlo', 5, 15, -9, 31, 3, 29, 'muro')
    m.sc('braci', 8, 16, -6, 25, 3, 16, {'lati': 'scura', 'up': 'braci', 'down': 'scura'})
    m.sc('schiena', 9, 18, 10, 23, 20, 11, 'scura')
    m.sc('cappa_1', 5.5, 36, -5, 30, 7, 27, {'lati': 'muro', 'up': 'muro', 'down': 'scura'})
    m.sc('cappa_2', 9.5, 43, -1, 22, 6, 21, 'muro')
    m.sc('camino', 13, 49, 4, 15, 36, 14, 'muro')
    m.sc('camino_orlo', 12, 85, 3, 17, 4, 16, 'scura')
    for i, x in enumerate((6.5, 31)):
        m.sc(f'colonna_{i + 1}', x, 18, -5.5, 3, 18, 3, 'ferro')
    # La tettoia a sinistra, sopra l'incudine.
    for i, x in enumerate((-35, 0)):
        m.sc(f'pilastro_{i + 1}', x, 2, -25, 4, 46, 4, 'travi')
    m.sc('trave', -37, 46, -26, 43, 3, 6, 'travi')
    for i in range(7):
        m.sc(f'falda_{i + 1}', -40 + i % 2 / 2, 49 + 2 * i, -32 + 8 * i, 44 - i % 2, 3, 10, {'lati': 'tegole', 'up': 'tegole', 'down': 'travi'})
    m.sc('ceppo', -16, 2, -14, 9, 8, 9, 'travi')
    m.sc('incudine_1', -15, 10, -13, 7, 2, 7, 'ferro')
    m.sc('incudine_2', -14, 12, -12, 5, 2, 5, 'ferro')
    m.sc('incudine_3', -17, 14, -12.5, 12, 4, 6, 'lama')
    m.sc('incudine_4', -21, 15, -11.5, 4, 2, 4, 'lama')
    m.sc('martello_1', -12, 18, -11, 5, 1, 1, 'legno', (0, 25, 0))
    m.sc('martello_2', -8, 18, -11.5, 2, 2, 4, 'ferro', (0, 25, 0))
    m.sc('tinozza', -33, 2, -20, 10, 9, 10, 'legno')
    m.sc('acqua', -32, 11, -19, 8, 1, 8, 'acqua')
    m.sc('banco', -29, 2, 8, 30, 12, 11, 'legno')
    m.sc('piano', -30, 14, 7, 32, 2, 13, 'travi')
    for i, (x, z) in enumerate(((-27, 9), (-20, 10), (-24, 12.5))):
        m.sc(f'lingotto_{i + 1}', x, 16 - i / 2, z, 6, 2 + i, 3, 'lama')
    # Le lame appese alla parete.
    m.sc('rastrelliera', -28, 34, 18, 28, 2, 3, 'legno')
    for i, (x, alto) in enumerate(((-26, 13), (-19, 11), (-12, 14), (-5, 10))):
        m.sc(f'lama_{i + 1}', x, 33 - alto, 18.5, 2, alto, 1, 'lama')
        m.sc(f'guardia_{i + 1}', x - 1, 33, 17.5, 4, 1, 3, 'ferro')
        m.sc(f'manico_{i + 1}', x, 36, 18.5, 2, 4, 1, 'travi')
    m.socket('socket_luce', (20, 26, -2))
    return m


def ampolla(m, nome, x, y, z, w, alto, quale):
    """Una boccia di liquido acceso col collo di vetro e il tappo."""
    m.sc(f'{nome}_a', x, y, z, w, alto, w, quale)
    c = w / 2 - 1
    m.sc(f'{nome}_b', x + c, y + alto, z + c, 2, 2, 2, 'vetro')
    m.sc(f'{nome}_c', x + c + 0.5, y + alto + 2, z + c + 0.5, 1, 1, 1, 'travi')


def liquidi(m):
    m.luce(48, 16)
    m.toppa('viola', piastrelle(16, 16, T['pozione viola'], 441, 34, (2, 4)), 1)
    m.toppa('verde', piastrelle(16, 16, T['pozione verde'], 442, 34, (2, 4)), 1)
    m.toppa('azzurra', piastrelle(16, 16, T['vortice'][2:], 443, 34, (2, 4)), 1)


def laboratorio():
    """Cinque celle per quattro, il davanti a −Z: tetto verde, alambicco di rame, bocce accese."""
    m = Pezzo('amb_laboratorio', 256, 176)
    liquidi(m)
    m.toppa('base', assi(80, 64, LEGNO, 421, 8))
    m.toppa('muro', piastrelle(80, 48, INTONACO[1:], 422, 420, (2, 6)))
    m.toppa('tegole', tegole(96, 32, T['tegole verdi'], 423))
    m.toppa('travi', venature(96, 16, SCURO, 424))
    m.toppa('pilastri', tronchi(32, 48, SCURO, 425))
    m.toppa('legno', venature(32, 32, LEGNO, 426))
    m.toppa('rame', piastrelle(32, 32, T['rame'], 427, 80, (2, 5)))
    m.toppa('pietra', mattoni(32, 32, PIETRA, 428))
    m.toppa('vetro', piastrelle(16, 16, CHIARO[2:] + T['lino'][2:], 429, 24, (1, 3)))
    m.toppa('foglie', piastrelle(16, 16, T['erba fresca'], 430, 34, (1, 3)))
    m.sc('base', -38, 0, -28, 76, 2, 56, 'base')
    m.sc('parete', -35, 2, 20, 70, 46, 5, 'muro')
    m.sc('fianco', -35.5, 2, -6, 5, 46, 26, 'muro')
    for i, (x, z) in enumerate(((-36.5, -25), (32.5, -25), (-36.5, 19.5), (32.5, 19.5))):
        m.sc(f'pilastro_{i + 1}', x, 1.5, z, 4, 46, 6, 'pilastri')
    m.sc('trave_1', -39, 45, -26, 78, 4, 5, 'travi')
    m.sc('trave_2', -32.5, 24, 19, 65, 3, 7, 'travi')
    for i in range(7):
        m.sc(f'falda_{i + 1}', -42 + i % 2 / 2, 49 + 3 * i, -33 + 9 * i, 84 - i % 2, 4, 11, {'lati': 'tegole', 'up': 'tegole', 'down': 'travi'})
    # Il timpano riempie lo spazio fra le pareti e la falda che sale.
    for i, (x, w, z, p) in enumerate(((-34, 68, -13, 37), (-33, 66, 4, 19), (-34.5, 69, 13, 10))):
        m.sc(f'timpano_{i + 1}', x, 49 + 5 * i, z, w, 5, p, {'lati': 'travi', 'up': 'base', 'down': 'base'})
    # L'alambicco: fornello, caldaia di rame, collo, e la boccia grande che si riempie.
    m.sc('fornello', 8, 2, -8, 18, 9, 18, 'pietra')
    m.sc('caldaia_1', 9, 11, -7, 16, 10, 16, 'rame')
    m.sc('caldaia_2', 11, 21, -5, 12, 4, 12, 'rame')
    m.sc('collo_1', 14, 25, -2, 6, 9, 6, 'rame')
    m.sc('collo_2', -6, 30, -0.5, 20, 3, 3, 'rame')
    m.sc('collo_3', -7, 20, -1, 4, 14, 4, 'rame')
    m.sc('sgabello', -11, 2, -5, 12, 6, 11, 'legno')
    ampolla(m, 'boccia', -10, 8, -4, 10, 9, 'azzurra')
    m.sc('tavolo', -29, 12, 4, 26, 2, 13, 'legno')
    for i, (x, z) in enumerate(((-28, 5), (-6, 5), (-28, 14), (-6, 14))):
        m.sc(f'gamba_{i + 1}', x, 1.5, z, 2, 10, 2, 'travi')
    ampolla(m, 'boccia_2', -27, 14, 6, 6, 6, 'viola')
    ampolla(m, 'boccia_3', -18, 14, 9, 4, 5, 'verde')
    ampolla(m, 'boccia_4', -11, 14, 6, 5, 7, 'viola')
    for i, (x, w, alto, quale) in enumerate(((-26, 4, 5, 'verde'), (-17, 3, 6, 'azzurra'), (-9, 4, 4, 'viola'), (1, 3, 5, 'verde'), (9, 4, 6, 'viola'), (19, 4, 5, 'azzurra'))):
        ampolla(m, f'alta_{i + 1}', x, 34, 14, w, alto, quale)
    m.sc('scaffale', -29, 32, 13, 58, 2, 7, 'base')
    for i, x in enumerate((-24, -13, -2, 9, 21)):
        m.sc(f'spago_{i + 1}', x + 1, 42, -24.5, 1, 3, 1, 'legno')
        m.sc(f'mazzo_{i + 1}', x - 0.5, 34 - i % 2, -26.5, 4, 8, 4, 'foglie')
    return m


def bottega(nome, tinta, seme):
    """Quattro celle per tre, col banco sulla strada (−Z): tenda a strisce, parete di fondo, insegna senza scritte."""
    m = Pezzo(nome, 256, 160)
    m.toppa('tenda', strisce(64, 32, T[tinta], T['lino'], seme))
    m.toppa('assi', assi(64, 48, LEGNO, seme + 1))
    m.toppa('travi', venature(64, 64, SCURO, seme + 2))
    m.toppa('chiaro', venature(64, 32, LEGNO[2:], seme + 3))
    m.sc('banco', -28, 0, -18, 56, 13, 9, 'assi')
    m.sc('piano', -30, 13, -20, 60, 2, 13, 'chiaro')
    m.sc('fondo', -28, 0, 16, 56, 48, 3, 'assi')
    for i, (x, z, alto) in enumerate(((-31, -17, 47), (28, -17, 47), (-31, 15, 55), (28, 15, 55))):
        m.sc(f'palo_{i + 1}', x, 0, z, 3, alto, 3, 'travi')
    m.sc('ripiano_1', -26, 20, 10, 52, 2, 6, 'chiaro')
    m.sc('ripiano_2', -26, 32, 11, 52, 2, 5, 'chiaro')
    for i in range(6):
        m.sc(f'tenda_{i + 1}', -32, 46 + 2 * i, -26 + 8 * i, 64, 2, 9, 'tenda')
    m.sc('balza', -32, 41, -26.5, 64, 5, 1, 'tenda')
    m.sc('insegna', -9, 47, -29, 18, 17, 2, 'travi')
    m.sc('insegna_fondo', -7.5, 48.5, -29.5, 15, 14, 3, 'chiaro')
    m.sc('braccio', -1.5, 49.5, -27, 3, 3, 5, 'travi')
    return m


def bottega_fabbro():
    m = bottega('amb_bottega_fabbro', 'tenda rossa', 451)
    m.toppa('ferro', piastrelle(32, 16, FERRO, 455, 50, (2, 4)))
    m.toppa('lama', piastrelle(32, 32, CHIARO, 456, 90, (1, 3)))
    m.toppa('oro', piastrelle(16, 16, T['oro'], 457, 24, (1, 3)))
    # L'insegna: un'incudine.
    for i, (x, y, w, h) in enumerate(((-4, 50, 8, 2), (-2, 52, 4, 3), (-6, 55, 11, 4))):
        m.sc(f'segno_{i + 1}', x, y, -30.5, w, h, 5, 'ferro')
    for i, x in enumerate((-24, -14)):
        m.sc(f'spada_{i + 1}', x, 15, -18, 2, 1, 9, 'lama', (0, 18, 0), [x + 1, 15.5, -13])
        m.sc(f'elsa_{i + 1}', x - 2, 15, -9, 6, 2, 1, 'oro', (0, 18, 0), [x + 1, 15.5, -13])
    m.sc('elmo_1', 2, 15, -17, 8, 6, 8, 'lama')
    m.sc('elmo_2', 3, 21, -16, 6, 2, 6, 'lama')
    m.sc('elmo_3', 5.5, 16, -18, 1, 4, 2, 'oro')
    for i, (x, y) in enumerate(((16, 15), (20.5, 15), (18, 17))):
        m.sc(f'lingotto_{i + 1}', x, y, -16 + i / 2, 4, 2, 7, 'oro' if i == 2 else 'lama')
    for i, x in enumerate((-22, -8, 8)):
        m.sc(f'scudo_{i + 1}', x, 22, 12 - i / 2, 9, 9, 1, 'lama')
        m.sc(f'borchia_{i + 1}', x + 3, 25, 10.5 - i / 2, 3, 3, 2, 'oro')
    for i, x in enumerate((-23, -17, -11, 0, 6, 17)):
        m.sc(f'lama_{i + 1}', x, 35, 13, 2, 8 - i % 3, 1, 'lama')
        m.sc(f'guardia_{i + 1}', x - 1, 34, 12, 4, 1, 3, 'ferro')
    return m


def bottega_erborista():
    m = bottega('amb_bottega_erborista', 'tenda verde', 461)
    liquidi(m)
    m.toppa('foglie', piastrelle(32, 16, T['erba fresca'], 465, 60, (1, 3)))
    m.toppa('coccio', piastrelle(32, 16, T['terracotta'], 466, 50, (2, 4)))
    m.toppa('vetro', piastrelle(16, 16, CHIARO[2:] + T['lino'][2:], 467, 24, (1, 3)))
    m.toppa('petali', piastrelle(16, 16, T['fiori viola'][1:], 468, 30, (1, 2)))
    # L'insegna: una foglia larga col gambo.
    for i, (x, y, w, h) in enumerate(((-0.5, 49, 1, 13), (-4, 53, 8, 5), (-3, 51.5, 6, 8), (-2, 58, 4, 3))):
        m.sc(f'segno_{i + 1}', x, y, -31 - i / 2, w, h, 2 + i, 'foglie')
    for i, x in enumerate((-25, -15, 14)):
        m.sc(f'coccio_{i + 1}', x, 15, -17, 6, 5, 6, 'coccio')
        m.sc(f'orlo_{i + 1}', x - 0.5, 19, -17.5, 7, 2, 7, 'coccio')
        m.sc(f'cespo_{i + 1}a', x + 0.5, 21, -16.5, 5, 4 + i, 5, 'foglie')
        m.sc(f'cespo_{i + 1}b', x - 1, 22, -15, 8, 2, 2, 'foglie', (0, 20 * i + 10, 0))
    ampolla(m, 'boccia_1', -4, 15, -16, 5, 5, 'verde')
    ampolla(m, 'boccia_2', 4, 15, -15, 4, 6, 'viola')
    ampolla(m, 'boccia_3', 23, 15, -16, 4, 5, 'azzurra')
    for i, (x, w, alto, quale) in enumerate(((-23, 4, 6, 'viola'), (-15, 3, 5, 'verde'), (-7, 4, 5, 'azzurra'), (3, 3, 6, 'viola'), (11, 4, 5, 'verde'), (20, 3, 6, 'azzurra'))):
        ampolla(m, f'alta_{i + 1}', x, 34, 11.5, w, alto, quale)
        m.sc(f'vasetto_{i + 1}', x, 22, 11, 4, 4 + i % 2, 4, 'coccio')
    for i, x in enumerate((-24, -13, 12, 23)):
        m.sc(f'mazzo_{i + 1}', x, 33, -24 + i % 2, 4, 8, 4, 'foglie')
        m.sc(f'fiori_{i + 1}', x - 0.5, 31, -24.5 + i % 2, 5, 2, 5, 'petali')
    return m


def portale():
    """Un arco di pietra col passaggio di 2 × 3 m, alto 4,3 m, uguale davanti e dietro. Il velo e le rune li anima
    materiali/vortice.tres, in scenes/visual/portale.tscn."""
    m = Pezzo('amb_portale', 128, 112)
    m.luce(48, 48)
    v = T['vortice']
    velo = Toppa(32, 48, v[0])
    for a in range(0, 32, 2):
        for b in range(0, 48, 2):
            x, y = a - 15, (b - 23) * 0.72
            velo.rett(a, b, 2, 2, v[int(((math.hypot(x, y) * 0.055 + math.atan2(y, x) / math.pi) % 1) * 4)])
    m.toppa('velo', velo, 1)
    toni = Toppa(16, 16, v[4])
    for i in range(5):
        toni.rett(3 * i, 0, 3, 16, v[i])  # vortice.tres prende da qui i suoi toni, per colonna
    m.toppa('toni', toni, 1)
    m.toppa('pietra', mattoni(64, 48, T['stipite'], 471))
    m.toppa('scura', mattoni(64, 32, T['muro'][1:], 472))
    m.toppa('piana', piastrelle(48, 32, T['stipite'][1:4], 473, 140, (3, 6)))
    chiara = {'lati': 'pietra', 'up': 'piana', 'down': 'piana'}
    scura = {'lati': 'scura', 'up': 'piana', 'down': 'piana'}
    for i, verso in enumerate((-1, 1)):
        def lato(x, w):
            return x if verso < 0 else -x - w
        m.sc(f'zoccolo_{i + 1}', lato(-32, 16), 0, -10, 16, 6, 20, scura)
        m.sc(f'pila_{i + 1}', lato(-29, 13), 6, -7, 13, 38, 14, chiara)
        m.sc(f'capitello_{i + 1}', lato(-31, 15), 44, -9, 15, 5, 18, scura)
        m.sc(f'spalla_{i + 1}', lato(-28, 14), 49, -7, 14, 8, 14, chiara)
        for j in range(3):
            m.sc(f'runa_{i + 1}{j + 1}', lato(-24, 3), 13 + 10 * j, -7.5, 3, 5, 15, {'lati': ('toni', 9, 0), 'east': ('toni', 0, 0), 'west': ('toni', 0, 0), 'up': ('toni', 9, 0), 'down': ('toni', 9, 0)})
    m.sc('arco', -22, 48, -6, 44, 13, 12, chiara)
    m.sc('chiave', -5, 47.5, -8, 10, 16, 16, scura)
    m.sc('cima', -13, 61, -5, 26, 5, 10, chiara)
    m.sc('guglia', -3, 64, -3, 6, 5, 6, scura)
    m.sc('velo', -16, 0, -1, 32, 48, 2, {'lati': ('velo', 0, 0), 'up': ('velo', 0, 0), 'down': ('velo', 0, 0)})
    m.socket('socket_luce', (0, 26, -10))
    return m


# ---- regione e distruttibili ----------------------------------------------------------------------------------

def nodo_minerale():
    """Roccia scura coi cristalli azzurri accesi: non si confonde con i massi grigi e tondi del campo."""
    m = Pezzo('amb_nodo_minerale', 64, 32)
    m.luce(32, 16)
    s = T['roccia scura']
    m.toppa('lato', piastrelle(32, 32, s[:3], 481, 90, (2, 6)))
    m.toppa('sopra', piastrelle(32, 32, s[1:], 482, 90, (2, 6)))
    m.toppa('cristallo', piastrelle(32, 16, T['minerale'], 483, 70, (1, 4)), 1)
    masso = {'lati': 'lato', 'up': 'sopra', 'down': 'lato'}
    for i, v in enumerate(((-9, 0, -7, 17, 9, 14), (-6, 2, -9, 11, 11, 15), (-11, 0.5, -3, 5, 6, 9), (6, 0.5, -5, 6, 7, 8), (-4, 0, 7, 10, 5, 4))):
        m.sc(f'masso_{i + 1}', *v, masso)
    for i, (x, y, z, w, h, g) in enumerate(((-2, 9, -4, 4, 13, (8, 10, -10)), (2, 8, -2, 3, 11, (-6, 25, -24)), (-6, 8, -2, 3, 10, (10, -15, 22)), (0, 8, 2, 3, 9, (24, 0, -6)),
                                           (7, 4, -5, 2, 7, (-18, 0, -28)), (-9, 4, -4, 2, 7, (-14, 0, 26)), (-2, 3, -10, 3, 7, (-28, 12, 0)))):
        m.sc(f'cristallo_{i + 1}', x, y, z, w, h, w, 'cristallo', g, [x + w / 2, y, z + w / 2])
    return m


def nodo_erba():
    """Un cespo verde vivo, largo e basso, coi germogli accesi: nel giallo dell'autunno è l'unica cosa di quel verde."""
    m = Pezzo('amb_nodo_erba', 32, 32)
    m.luce(16, 16)
    m.toppa('foglia', piastrelle(16, 32, T['erba fresca'][1:], 491, 60, (1, 4)))
    m.toppa('cuore', piastrelle(16, 16, T['erba fresca'][:3], 492, 30, (2, 4)))
    m.toppa('germoglio', piastrelle(16, 16, T['germogli'], 493, 40, (1, 2)), 1)
    m.sc('cuore_1', -3, 0, -3, 6, 5, 6, 'cuore')
    m.sc('cuore_2', -4, 1, -2, 8, 3, 4, 'cuore')
    for i in range(8):
        giro, alto = 45 * i + (0 if i % 2 else 12), 11 if i % 2 else 8
        a = math.radians(giro)
        # La foglia si piega in fuori, poi si gira attorno al centro.
        x, z = round(6 * math.sin(a)) / 2, round(6 * math.cos(a)) / 2
        m.sc(f'foglia_{i + 1}', x - 1.5, 1, z - 0.5, 3, alto, 1, 'foglia', (42 if i % 2 == 0 else 24, giro, 0), [x, 1, z])
    for i, (x, z, alto, g) in enumerate(((-1, -1, 13, (6, 0, 5)), (1, 0, 11, (-8, 0, -12)), (-2, 1, 10, (14, 0, 14)), (0, 2, 12, (16, 0, -4)))):
        perno = [x + 0.5, 3, z + 0.5]
        m.sc(f'stelo_{i + 1}', x, 3, z, 1, alto - 3, 1, 'foglia', g, perno)
        m.sc(f'germoglio_{i + 1}', x - 0.5, alto, z - 0.5, 2, 3, 2, 'germoglio', g, perno)
    return m


def barile_toppe(m):
    t = tronchi(16, 16, LEGNO[:4], 501)
    for y in (2, 11):
        t.rett(0, y, 16, 2, FERRO[1])
        t.rett(0, y, 16, 1, FERRO[2])
    m.toppa('doghe', t)
    m.toppa('fondo', assi(16, 16, LEGNO, 502))
    m.toppa('dentro', venature(16, 16, LEGNO[:2], 503))
    m.toppa('ferro', piastrelle(16, 16, FERRO, 504, 24, (2, 4)))


def barile():
    m = Pezzo('amb_barile', 32, 32)
    barile_toppe(m)
    m.sc('doghe_1', -5, 0, -5, 10, 15, 10, {'lati': ('doghe', 2, 0), 'up': 'fondo', 'down': 'fondo'})
    m.sc('doghe_2', -6, 1, -4, 12, 13, 8, {'lati': ('doghe', 2, 1), 'up': 'fondo', 'down': 'fondo'})
    m.sc('doghe_3', -4, 0.5, -6, 8, 14, 12, {'lati': ('doghe', 2, 1), 'up': 'fondo', 'down': 'fondo'})
    m.sc('tappo', -1, 15, 1, 2, 1, 2, 'ferro')
    return m


def barile_rotto():
    m = Pezzo('amb_barile_rotto', 32, 32)
    barile_toppe(m)
    m.sc('fondo', -5, 0, -5, 10, 1, 10, {'lati': ('doghe', 0, 4), 'up': 'fondo', 'down': 'fondo'})
    for i, (x, z, w, p, alto) in enumerate(((-5, 5, 3, 1, 11), (-2, 5.5, 3, 1, 8), (1, 5, 4, 1, 5), (-6, -2, 1, 3, 9), (-6, 1.5, 1, 3, 6), (5, -4, 1, 4, 4), (-4, -6, 3, 1, 3))):
        m.sc(f'doga_{i + 1}', x, 0, z, w, alto, p, {'lati': ('doghe', 2, 16 - alto), 'up': 'dentro', 'down': 'fondo'})
    for i, (x, z, lungo, g) in enumerate(((2, -10, 11, 24), (-12, -8, 10, -35), (7, 2, 10, 70))):
        m.sc(f'caduta_{i + 1}', x, 0, z, lungo, 1, 3, {'lati': 'dentro', 'up': 'fondo', 'down': 'dentro'}, (0, g, 0))
    m.sc('cerchio', -3, 1, -3, 9, 1, 2, 'ferro', (0, 30, 12))
    return m


def vaso_toppe(m):
    t = piastrelle(16, 16, T['terracotta'][1:], 511, 26, (2, 4))
    t.rett(0, 4, 16, 1, T['terracotta'][0])
    for x in range(0, 16, 4):
        t.rett(x, 6, 2, 2, INTONACO[3])
    t.rett(0, 9, 16, 1, T['terracotta'][0])
    m.toppa('pancia', t)
    m.toppa('coccio', piastrelle(16, 16, T['terracotta'], 512, 26, (2, 4)))
    m.toppa('dentro', piastrelle(16, 16, [T['terracotta'][0], SCURO[1], SCURO[0]], 513, 26, (2, 4)))


def vaso():
    m = Pezzo('amb_vaso', 48, 16)
    vaso_toppe(m)
    m.sc('piede', -3, 0, -3, 6, 2, 6, 'coccio')
    m.sc('pancia_1', -5, 2, -5, 10, 9, 10, {'lati': ('pancia', 0, 1), 'up': 'coccio', 'down': 'coccio'})
    m.sc('pancia_2', -6, 4, -4, 12, 5, 8, {'lati': ('pancia', 0, 3), 'up': 'coccio', 'down': 'coccio'})
    m.sc('pancia_3', -4, 3.5, -6, 8, 6, 12, {'lati': ('pancia', 0, 3), 'up': 'coccio', 'down': 'coccio'})
    m.sc('collo', -2, 11, -2, 4, 3, 4, 'coccio')
    m.sc('orlo', -3, 14, -3, 6, 2, 6, {'lati': 'coccio', 'up': 'dentro', 'down': 'coccio'})
    return m


def vaso_rotto():
    m = Pezzo('amb_vaso_rotto', 48, 16)
    vaso_toppe(m)
    m.sc('piede', -3, 0, -3, 6, 2, 6, {'lati': 'coccio', 'up': 'dentro', 'down': 'coccio'})
    for i, (x, z, w, p, alto) in enumerate(((-5, 4, 6, 1, 6), (-5.5, -2, 1, 6, 4), (1, 4.5, 3, 1, 3), (4, 0, 1, 4, 2))):
        m.sc(f'coccio_{i + 1}', x, 1, z, w, alto, p, {'lati': ('pancia', 0, 11 - alto), 'up': 'dentro', 'down': 'coccio'})
    for i, (x, z, w, h, p, g) in enumerate(((5, -7, 5, 1, 4, 25), (-10, -5, 4, 1, 3, -40), (7, 4, 3, 1, 4, 60), (-3, -9, 3, 2, 1, 15), (-9, 3, 2, 1, 2, 10), (1, 8, 4, 1, 2, -20))):
        m.sc(f'scheggia_{i + 1}', x, 0, z, w, h, p, {'lati': 'coccio', 'up': 'dentro' if i % 2 else 'coccio', 'down': 'coccio'}, (0, g, 0))
    return m


PEZZI = (muro_intonaco, muro_legno, muro_pietra_chiara, solaio_legno, finestra, porta_telaio, porta_anta, tetto, tetto_colmo, palizzata,
         baule, lotto_vuoto, fuoco, fucina, laboratorio, bottega_fabbro, bottega_erborista, portale,
         nodo_minerale, nodo_erba, barile, barile_rotto, vaso, vaso_rotto)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
