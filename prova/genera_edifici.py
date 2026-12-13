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
    m.senza_fondo('palo', 'punta')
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


def ampolla(m, nome, x, y, z, w, alto, quale):
    """Una boccia di liquido acceso col collo di vetro e il tappo."""
    m.sc(f'{nome}_a', x, y, z, w, alto, w, quale)
    c = w / 2 - 1
    m.sc(f'{nome}_b', x + c, y + alto, z + c, 2, 2, 2, 'vetro')
    m.sc(f'{nome}_c', x + c + 0.5, y + alto + 2, z + c + 0.5, 1, 1, 1, 'travi')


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


PEZZI = (muro_intonaco, muro_legno, muro_pietra_chiara, solaio_legno, porta_telaio, porta_anta, tetto, tetto_colmo, palizzata,
         baule, lotto_vuoto, fuoco, portale,
         nodo_minerale, nodo_erba, barile, barile_rotto, vaso, vaso_rotto)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
