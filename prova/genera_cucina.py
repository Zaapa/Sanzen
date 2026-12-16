"""Disegna i pezzi della cucina (SNZ-138): la stufa in muratura, il paiolo, il lavello, la mensola delle stoviglie e il tagliere.

Le regole sono quelle di genera_arredi.py: il muro dalla parte di +Z, il davanti a −Z, un pezzo di più celle va verso +X.
Per non somigliare alla Fucina e al Laboratorio la cucina è di cotto, intonaco e maiolica bianca e blu, col rame e il
legno chiaro; il ferro scuro solo dove si cuoce.

    python prova/genera_cucina.py
"""
from genera_ambienti import T, Toppa, assi, piastrelle
from genera_arredi import Arredo, ferro, legno, stoffa
from genera_edifici import CHIARO, FERRO, LEGNO, PIETRA, SCURO, mattoni, tronchi

RAME, COTTO, BIANCO, BLU = T['rame'], T['terracotta'], T['fiori bianchi'], T['tappeto blu']
CAROTA, VERDE = T['foglie arancio'][2:5], T['erba fresca']


def maiolica(w, h):
    """Piastrelle bianche di 4 texel con la fuga chiara, una sì e una no col rombo blu."""
    t = Toppa(w, h, BIANCO[2])
    for y in range(0, h, 4):
        for x in range(0, w, 4):
            t.rett(x, y, 4, 1, T['lino'][1])
            t.rett(x, y, 1, 4, T['lino'][1])
            if (x // 4 + y // 4) % 2:
                t.rett(x + 2, y + 1, 1, 3, BLU[2])
                t.rett(x + 1, y + 2, 3, 1, BLU[2])
            else:
                t.punto(x + 2, y + 2, BIANCO[3])
    return t


def quadretti(w, h, toni, seme):
    """Lo scozzese della tendina, come la tovaglia della tavola."""
    t = stoffa(w, h, T['lino'], seme)
    for x in range(0, w, 4):
        t.rett(x, 0, 2, h, toni[2])
    for y in range(0, h, 4):
        t.rett(0, y, w, 2, toni[1])
    return t


def piatti():
    """In (0, 0) il piatto visto di fronte, 6 × 6: l'orlo blu, il cavo bianco, un fiore blu nel mezzo."""
    t = stoffa(16, 16, BIANCO[1:], 1701)
    t.rett(0, 0, 6, 6, BLU[1])
    t.rett(1, 1, 4, 4, BIANCO[3])
    t.rett(2, 2, 2, 2, BLU[2])
    return t


def fumo():
    """L'intonaco della cappa, annerito sull'orlo di sotto: le facce la prendono da (0, 0), alte 7."""
    t = piastrelle(32, 16, T['intonaco'][2:], 1702, 60, (2, 4))
    for y, tono in ((4, T['intonaco'][0]), (5, T['pietra chiara'][1]), (6, T['pietra chiara'][0])):
        t.rett(0, y, 32, 1, tono)
        for x in range(0, 32, 5):
            t.punto(x + y % 3, y - 1, tono)
    return t


def piastra():
    """La piastra di ghisa vista da sopra, 14 × 10, coi due cerchi dei fuochi."""
    t = ferro(16, 16, 1703)
    for x0, lato in ((1, 6), (8, 5)):
        y0 = 2
        t.rett(x0, y0, lato, lato, FERRO[0])
        t.rett(x0 + 1, y0 + 1, lato - 2, lato - 2, CHIARO[1])
        t.rett(x0 + 2, y0 + 2, lato - 4, lato - 4, FERRO[1])
    return t


def aglio(seme):
    t = piastrelle(16, 16, BIANCO, seme, 30, (1, 2))
    for x in range(0, 16, 3):
        t.rett(x, 0, 1, 16, T['lino'][0])
    return t


# ---- i pezzi ----------------------------------------------------------------------------------------------------

def stufa():
    """La stufa in muratura, due celle: il fuoco dietro la grata a sinistra, il forno a destra, il piano a 0,94 m con la
    piastra, la nicchia di maiolica e la cappa d'intonaco che sale fino a 4 m. La luce è in pezzi.json, sul fuoco."""
    m = Arredo('amb_stufa', {'cotto': mattoni(32, 16, COTTO, 1711, 4, (5, 8)), 'pietra': stoffa(32, 16, PIETRA, 1712), 'maiolica': maiolica(32, 32), 'ghisa': ferro(16, 16, 1713),
                             'piastra': piastra(), 'ottone': stoffa(32, 16, T['oro'], 1714), 'fumo': fumo(), 'intonaco': piastrelle(32, 32, T['intonaco'][2:], 1715, 90, (2, 4)),
                             'trave': legno(32, 16, 1716, SCURO), 'panno': quadretti(16, 16, T['tenda rossa'], 1717), 'aglio': aglio(1718), 'vasetti': stoffa(16, 16, COTTO, 1719),
                             'lino': stoffa(16, 16, T['lino'], 1720), 'rame': ferro(16, 16, 1721, RAME)},
               {'fuoco': piastrelle(16, 16, T['fiamma'] + [FERRO[1]], 1722, 40, (1, 3))})
    m.sc('zoccolo', -8, 0, -6, 32, 1, 14, 'pietra')
    m.sc('corpo', -7, 1, -5, 30, 13, 13, 'cotto')
    m.sc('fascia', -7, 10, -6, 30, 3, 1, 'maiolica')
    for i, (x, y, w, h) in enumerate(((-5, 2, 10, 1), (-5, 8, 10, 1), (-5, 3, 2, 5), (3, 3, 2, 5))):
        m.sc(f'bocca_{i + 1}', x, y, -6, w, h, 1, 'ghisa')
    m.sc('fuoco', -3, 3, -6, 6, 5, 1, 'fuoco')
    for i, x in enumerate((-2.5, -0.5, 1.5)):
        m.sc(f'grata_{i + 1}', x, 3, -7, 1, 5, 1, 'ghisa')
    m.sc('forno', 9, 3, -6, 10, 6, 1, 'ghisa')
    m.sc('maniglia', 16, 5.5, -7, 2, 1, 1, 'ottone')
    m.sc('sbarra', -7, 12, -7.5, 30, 1, 1, 'ottone')
    for i, x in enumerate((-6.5, 21.5)):
        m.sc(f'reggisbarra_{i + 1}', x, 11.5, -7, 1, 1, 1, 'ottone')
    m.sc('panno', 12, 5.5, -8, 5, 8, 1, 'panno')
    m.sc('piano', -8, 14, -6, 32, 1, 14, 'pietra')
    m.sc('piastra', -6, 15, -4, 14, 1, 10, {'lati': 'ghisa', 'up': ('piastra', 0, 0), 'down': 'ghisa'})
    m.sc('nicchia', -6, 15, 7, 28, 18, 1, 'maiolica')
    for i, x in enumerate((-8, 22)):
        m.sc(f'spalla_{i + 1}', x, 15, 3, 2, 18, 5, 'intonaco')
    m.sc('mensola', -8, 33, -4, 32, 2, 12, 'trave')
    m.sc('cappa_1', -7, 35, -1, 30, 7, 9, {'lati': ('fumo', 0, 0), 'up': 'intonaco', 'down': 'intonaco'})
    m.sc('cappa_2', -4, 42, 1, 24, 8, 7, 'intonaco')
    m.sc('canna', 2, 50, 3, 12, 14, 5, 'intonaco')
    m.sc('vasetto_1', -6, 35, -3.5, 2, 3, 2, 'vasetti')
    m.sc('vasetto_2', -3, 35, -3.5, 2, 2, 2, 'lino')
    m.sc('bricco', 17, 35, -3.5, 3, 4, 2, 'rame')
    m.sc('aglio', -5, 24, -3, 2, 9, 2, 'aglio')
    m.sc('mestolo', 19, 26, -2.5, 1, 7, 1, 'rame')
    m.sc('cucchiaio', 18, 25, -3, 3, 1, 2, 'rame')
    m.senza_fondo('zoccolo')
    m.socket('socket_luce', (0, 5.5, -7))
    return m


def paiolo():
    """Il paiolo di rame col manico ad arco e la minestra coi pezzi di carota, da posare sulla piastra della stufa: tre
    piedini, il fondo a y = 0. Il coperchio è appoggiato di sbieco sull'orlo."""
    m = Arredo('amb_paiolo', {'rame': ferro(16, 16, 1731, RAME), 'ferro': ferro(16, 16, 1732), 'minestra': stoffa(16, 16, T['foglie ocra'][3:], 1733),
                              'carota': stoffa(16, 16, CAROTA, 1734), 'erbe': stoffa(16, 16, VERDE[1:], 1735), 'legno': legno(16, 16, 1736)})
    for i, (x, z) in enumerate(((-3, -3), (2, -3), (-0.5, 2))):
        m.sc(f'piede_{i + 1}', x, 0, z, 1, 1, 1, 'ferro')
    m.sc('corpo', -4, 1, -4, 8, 6, 8, 'rame')
    for i, (x, z, w, d) in enumerate(((-4.5, -4.5, 9, 1), (-4.5, 3.5, 9, 1), (-4.5, -3.5, 1, 7), (3.5, -3.5, 1, 7))):
        m.sc(f'orlo_{i + 1}', x, 7, z, w, 2, d, 'rame')
    m.sc('minestra', -3.5, 7, -3.5, 7, 1, 7, 'minestra')
    for i, (x, z) in enumerate(((-2, -1), (1, -2.5), (0.5, 1.5))):
        m.sc(f'carota_{i + 1}', x, 7.5, z, 1, 1, 1, 'carota')
    m.sc('erbe', -2.5, 7.5, 1, 1, 1, 1, 'erbe')
    m.sc('ansa_1', -5.5, 6, -0.5, 1, 7, 1, 'ferro')
    m.sc('ansa_2', 4.5, 6, -0.5, 1, 7, 1, 'ferro')
    m.sc('ansa_3', -5.5, 13, -0.5, 11, 1, 1, 'ferro')
    m.sc('mestolo', 1, 8, 1, 1, 8, 1, 'legno', (20, 0, -15))
    m.sc('coperchio', -4.5, 9, 3.5, 9, 1, 5, 'rame', (-35, 0, 0), [0, 9, 4.5])
    m.sc('pomolo', -0.5, 10, 5.5, 1, 1, 1, 'ferro', (-35, 0, 0), [0, 9, 4.5])
    return m


def lavello():
    """Il lavello, due celle: la conca di pietra a sinistra con la pompa verde, la tendina a quadretti sotto; a destra il
    piano di legno con lo scolapiatti, sopra un'anta. La conca ha l'orlo a 1,125 m."""
    m = Arredo('amb_lavello', {'legno': legno(32, 16, 1741), 'tendina': quadretti(16, 16, T['tenda rossa'], 1742), 'ante': tronchi(16, 16, LEGNO[:4], 1743), 'oro': stoffa(16, 16, T['oro'], 1744),
                               'ferro': ferro(16, 16, 1745), 'assi': assi(32, 16, LEGNO, 1746), 'pietra': stoffa(16, 16, PIETRA[1:], 1747), 'acqua': stoffa(16, 16, T['coperta'], 1748),
                               'maiolica': maiolica(32, 16), 'pompa': stoffa(16, 32, T['tenda verde'], 1749), 'scuro': legno(16, 16, 1750, SCURO), 'piatto': piatti(),
                               'bordo': stoffa(16, 16, BIANCO[1:3], 1751), 'coccio': stoffa(16, 16, COTTO, 1752)})
    m.sc('mobile', -7, 0, -4, 30, 13, 12, 'legno')
    m.sc('tendina', -6, 1, -5, 15, 10, 1, 'tendina')
    m.sc('bastone', -6.5, 10.5, -5.5, 16, 1, 1, 'ferro')
    m.sc('anta', 10, 1, -5, 12, 11, 1, 'ante')
    m.sc('pomo', 11, 6, -6, 1, 2, 1, 'oro')
    m.sc('piano', 7, 13, -6, 17, 2, 14, {'lati': 'legno', 'up': 'assi', 'down': 'legno'})
    m.sc('conca', -8, 11, -6, 15, 4, 12, 'pietra')
    for i, (x, z, w, d) in enumerate(((-8, -6, 15, 1), (-8, 5, 15, 1), (-8, -5, 1, 10), (6, -5, 1, 10))):
        m.sc(f'sponda_{i + 1}', x, 15, z, w, 3, d, 'pietra')
    m.sc('acqua', -7, 15, -5, 13, 1, 10, 'acqua')
    m.sc('alzata', -8, 15, 7, 32, 11, 1, 'maiolica')
    m.sc('pompa', -1.5, 18, 5, 3, 10, 2, 'pompa')
    m.sc('testa_pompa', -2.5, 28, 4, 5, 3, 3, 'pompa')
    m.sc('becco', -0.5, 24, 1, 1, 1, 4, 'pompa')
    m.sc('leva', -0.5, 30.5, -3, 1, 1, 8, 'ferro', (-20, 0, 0), [0, 31, 4.5])
    m.sc('rastrelliera', 10, 15, -3, 10, 1, 8, 'scuro')
    for i, x in enumerate((10, 19)):
        m.sc(f'paletto_{i + 1}', x, 16, -3, 1, 5, 1, 'scuro')
    m.sc('traversa', 10.5, 19, -2.5, 9, 1, 1, 'scuro')
    for i, x in enumerate((11.5, 13.5, 15.5, 17.5)):
        m.sc(f'piatto_{i + 1}', x, 16, -2, 1, 6, 6, {'lati': ('piatto', 0, 0), 'north': 'bordo', 'south': 'bordo', 'up': 'bordo', 'down': 'bordo'})
    m.sc('scodella', 20, 15, 0, 3, 2, 3, 'coccio')
    return m


def mensola_stoviglie():
    """Da appendere, due celle: due assi fra due fianchi, i piatti in piedi sopra, scodelle, brocca e barattoli sotto, e tre
    tazze ai ganci. Il fondo dei fianchi è a y = 0, la cima a 1,31 m."""
    m = Arredo('amb_mensola_stoviglie', {'legno': legno(32, 32, 1761), 'scuro': legno(48, 16, 1762, SCURO), 'piatto': piatti(), 'bordo': stoffa(16, 16, BIANCO[1:3], 1763),
                                         'coccio': stoffa(16, 16, COTTO, 1764), 'smalto': stoffa(16, 16, T['tenda verde'], 1765), 'lino': stoffa(16, 16, T['lino'], 1766),
                                         'cuoio': stoffa(16, 16, T['cuoio'], 1767), 'blu': stoffa(16, 16, BLU, 1768), 'rame': ferro(16, 16, 1769, RAME), 'ferro': ferro(16, 16, 1770)})

    def sc(nome, x, y, z, w, h, d, materiali, gradi=(0, 0, 0)):
        m.sc(nome, x, y - 2, z, w, h, d, materiali, gradi)
    for i, x in enumerate((-8, 23)):
        sc(f'fianco_{i + 1}', x, 2, 2, 1, 20, 6, 'legno')
    sc('fondo', -7, 7, 7, 30, 15, 1, 'legno')
    sc('asse_1', -7, 6, 2, 30, 1, 5, 'legno')
    sc('asse_2', -7, 15, 2, 30, 1, 5, 'legno')
    sc('cima', -8, 22, 1, 32, 1, 7, 'scuro')
    sc('listello', -7, 17, 2, 30, 1, 1, 'scuro')
    for i, (x, quale) in enumerate(((-6, 'piatto'), (1, 'piatto'), (8, 'coccio'), (15, 'piatto'))):
        lati = {'lati': 'bordo', 'north': ('piatto', 0, 0), 'up': 'bordo', 'down': 'bordo'} if quale == 'piatto' else 'coccio'
        sc(f'piatto_{i + 1}', x, 16, 6, 6, 6, 1, lati)
    sc('scodella_1', -6, 7, 2.5, 5, 2, 4, 'coccio')
    sc('scodella_2', -5.5, 9, 3, 4, 2, 3, 'blu')
    sc('brocca', 1, 7, 3, 4, 6, 4, 'smalto')
    sc('becco', 0, 11, 4.5, 1, 1, 1, 'smalto')
    sc('barattolo_1', 7, 7, 3, 3, 4, 3, 'lino')
    sc('tappo', 7.5, 11, 3.5, 2, 1, 2, 'cuoio')
    sc('barattolo_2', 11, 7, 3, 3, 5, 3, 'coccio')
    sc('vaso', 16, 7, 3, 3, 4, 3, 'blu')
    sc('cucchiaio_1', 16.5, 11, 4, 1, 4, 1, 'legno', (0, 0, 10))
    sc('cucchiaio_2', 17.5, 11, 4.5, 1, 4, 1, 'legno', (0, 0, -12))
    for i, (x, quale) in enumerate(((2, 'blu'), (9, 'coccio'), (19, 'rame'))):
        sc(f'gancio_{i + 1}', x, 4, 3, 1, 2, 1, 'ferro')
        sc(f'tazza_{i + 1}', x - 0.5, 2, 2.5, 2, 2, 2, quale)
    return m


def tagliere():
    """Da posare sul banco, senza collisione: il tagliere col manico, il coltello, due carote, mezzo cavolo, una cipolla e
    le rondelle tagliate. Il fondo a y = 0."""
    m = Arredo('amb_tagliere', {'tagliere': legno(16, 16, 1781, LEGNO[2:]), 'lama': ferro(16, 16, 1782, CHIARO[1:]), 'manico': legno(16, 16, 1783, SCURO), 'carota': stoffa(16, 16, CAROTA, 1784),
                                'ciuffo': stoffa(16, 16, VERDE, 1785), 'cavolo': stoffa(16, 16, T['germogli'] + VERDE[1:], 1786), 'cipolla': stoffa(16, 16, T['foglie ocra'][2:5], 1787)})
    m.sc('tagliere', -6, 0, -4, 12, 1, 8, 'tagliere')
    m.sc('manico', 6, 0, -1, 3, 1, 2, 'tagliere')
    m.sc('lama', -1, 1, 2, 6, 1, 1, 'lama', (0, -12, 0), [2, 1.5, 2.5])
    m.sc('impugnatura', 5, 1, 2, 3, 1, 1, 'manico', (0, -12, 0), [2, 1.5, 2.5])
    m.sc('carota_1', -5, 1, -3, 6, 1, 1, 'carota', (0, 8, 0))
    m.sc('ciuffo_1', -7, 1, -3.5, 2, 1, 2, 'ciuffo', (0, 8, 0), [-2, 1.5, -2.5])
    m.sc('carota_2', -4, 1, -1.5, 5, 1, 1, 'carota', (0, -15, 0))
    m.sc('ciuffo_2', -6, 1, -2, 2, 1, 2, 'ciuffo', (0, -15, 0), [-1.5, 1.5, -1])
    m.sc('cavolo', 1, 1, -3.5, 4, 3, 4, 'cavolo')
    m.sc('cipolla', -5, 1, 0.5, 3, 3, 3, 'cipolla')
    m.sc('germoglio', -4, 4, 1.5, 1, 1, 1, 'ciuffo')
    for i, x in enumerate((0, 1.5, 3)):
        m.sc(f'rondella_{i + 1}', x, 1, 1, 1, 1, 1, 'carota')
    return m


PEZZI = (stufa, paiolo, lavello, mensola_stoviglie, tagliere)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
