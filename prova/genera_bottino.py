"""Disegna i modelli degli oggetti di bottino di SNZ-390 (SNZ-391): il ciarpame, la merce di scambio, i preziosi e le
armi e armature comuni, piccoli e posati a terra come quelli di genera_oggetti.py (SNZ-200). Da loro `strumenti/icone`
fa le icone dell'inventario (ARCHITETTURA 7.4, «Le icone degli oggetti»): si guarda lungo l'asse più sottile, quindi
un oggetto piatto si vede dall'alto e uno ritto di fronte, da −Z, che è il suo davanti.

Sono amb_* come gli altri oggetti da posare: una texture ciascuno, coi colori della tavolozza comune.

    python prova/genera_bottino.py
"""
from genera_ambienti import T, piastrelle
from genera_arredi import Arredo, legno, stoffa
from genera_oggetti import CUOIO, ORO, PELLE, RIFLESSO, VETRO, macchie

ARGENTO = T['ferro chiaro']
BRONZO = T['rame']
OSSO = T['fiori bianchi'][:3] + T['cera'][:1]


def tinta(toni, seme, quante=20):
    """Una superficie a piastrelle fini di toni vicini, 16 × 16."""
    return piastrelle(16, 16, toni, seme, quante, (1, 3))


def disco(m, nome, cx, cy, cz, d, spessore, mat, piano='xy', facce=None):
    """Un disco ottagonale largo `d` (pari, almeno 4), fatto di file come la moneta: d × (d − 4) al centro e due file per
    lato larghe d − 2 e d − 4. `piano` 'xy' lo tiene ritto col davanti a −Z (da cz a cz + spessore), 'xz' lo stende a
    terra (da cy a cy + spessore). `facce` dà la toppa della faccia grande del centro, quella che si guarda."""
    if d <= 2:
        file = [(d, d, -d / 2)]
    elif d == 4:
        file = [(4, 2, -1), (2, 1, 1), (2, 1, -2)]
    else:
        file = [(d, d - 4, -(d - 4) / 2)]
        for i, w in enumerate((d - 2, d - 4)):
            file += [(w, 1, (d - 4) / 2 + i), (w, 1, -(d - 4) / 2 - 1 - i)]
    for i, (w, h, o) in enumerate(file):
        quali = facce if (facce and i == 0) else mat
        if piano == 'xy':
            m.sc(f'{nome}_{i}', cx - w / 2, cy + o, cz, w, h, spessore, quali)
        else:
            m.sc(f'{nome}_{i}', cx - w / 2, cy, cz + o, w, spessore, h, quali)


# ---- ciarpame -------------------------------------------------------------------------------------------------

def chiodo():
    """Chiodo arrugginito (`rusty_nail`): un chiodo storto steso a terra, la capocchia larga e il gambo mangiato dalla
    ruggine."""
    m = Arredo('amb_chiodo_arrugginito', {
        'ferro': macchie(tinta(T['ferro'], 3001), 14, BRONZO[:2], 3002),
        'ruggine': macchie(tinta(BRONZO[:3], 3003), 10, T['ferro'][1:], 3004)})
    m.sc('capocchia', -5, 0, -1.5, 1, 3, 3, 'ferro')
    m.sc('gambo', -4, 1, -0.5, 6, 1, 1, 'ruggine')
    m.sc('punta', 2, 0.5, -0.5, 3, 1, 1, 'ruggine', (0, 0, -20), [2, 1, 0])
    return m


def osso():
    """Frammento d'osso (`bone_fragment`): un osso lungo spezzato, con un capo intero e l'altro scheggiato."""
    m = Arredo('amb_frammento_osso', {'osso': tinta(OSSO, 3011), 'midollo': tinta(T['terracotta'][1:], 3012)})
    m.sc('capo_1', -5, 0, -2, 2, 3, 2, 'osso')
    m.sc('capo_2', -5, 0, 0, 2, 2, 2, 'osso')
    m.sc('gambo', -3, 0.5, -1, 7, 2, 2, 'osso')
    m.sc('scheggia', 4, 0.5, -1, 2, 1, 1, 'osso')
    m.sc('midollo', 4, 1.5, -0.5, 1, 1, 1, 'midollo')
    return m


def bottiglia():
    """Bottiglia incrinata (`cracked_bottle`): una bottiglia di vetro verde scuro col collo spezzato e una crepa chiara."""
    vetro = tinta(T['tegole verdi'][:4], 3021)
    for y in range(6):
        vetro.punto(2 + (y % 3 == 0), y, VETRO[1])
    m = Arredo('amb_bottiglia_incrinata', {'vetro': vetro, 'chiaro': tinta(VETRO, 3022)})
    m.sc('pancia', -2.5, 0, -2.5, 5, 6, 5, {'lati': ('vetro', 0, 0), 'up': 'vetro', 'down': 'vetro'})
    m.sc('spalla', -1.5, 6, -1.5, 3, 1, 3, 'vetro')
    m.sc('collo', -1, 7, -1, 2, 2, 2, 'chiaro')
    m.sc('scheggia', -1, 9, -1, 1, 1, 1, 'chiaro')
    return m


def corda():
    """Corda sfilacciata (`frayed_rope`): un rotolo di corda di canapa steso a terra, col capo libero aperto in fili."""
    m = Arredo('amb_corda_sfilacciata', {'corda': tinta(T['tela'], 3031, 30), 'fili': tinta(T['lino'], 3032)})
    for i, (x, z, w, d) in enumerate(((-4, -4, 8, 2), (-4, 2, 8, 2), (-4, -2, 2, 4), (2, -2, 2, 4))):
        m.sc(f'giro_{i + 1}', x, 0, z, w, 2, d, 'corda')
    for i, (x, z, w, d) in enumerate(((-2, -2, 4, 1), (-2, 1, 4, 1), (-2, -1, 1, 2), (1, -1, 1, 2))):
        m.sc(f'giro_alto_{i + 1}', x, 1, z, w, 2, d, 'corda')
    m.sc('capo', 4, 0, -1, 3, 1, 2, 'corda')
    for i, z in enumerate((-1.5, -0.5, 0.5)):
        m.sc(f'filo_{i + 1}', 7, 0, z, 2, 1, 1, 'fili', (0, (i - 1) * 25, 0), [7, 0.5, z + 0.5])
    return m


def pane():
    """Pane ammuffito (`moldy_bread`): una pagnotta con la crosta scura e le macchie verdi della muffa."""
    m = Arredo('amb_pane_ammuffito', {
        'crosta': macchie(tinta(T['pane'], 3041), 10, T['muschio'] + T['erba fresca'][:2], 3042),
        'sopra': macchie(tinta(T['pane'][:2], 3043), 16, T['muschio'] + T['erba fresca'][1:3], 3044)})
    m.sc('pagnotta', -4, 0, -2.5, 8, 3, 5, {'lati': 'crosta', 'up': 'sopra', 'down': 'crosta'})
    m.sc('cupola', -3, 3, -1.5, 6, 1, 3, 'sopra')
    return m


def coccio():
    """Coccio sbeccato (`chipped_pottery`): mezza ciotola di terracotta, con un bordo rotto e un pezzo caduto accanto."""
    m = Arredo('amb_coccio', {'terracotta': tinta(T['terracotta'], 3051), 'dentro': tinta(T['terracotta'][:2], 3052)})
    m.sc('fondo', -3, 0, -3, 6, 1, 6, {'lati': 'terracotta', 'up': 'dentro', 'down': 'terracotta'})
    m.sc('parete_dietro', -4, 0, 3, 8, 4, 1, 'terracotta')
    m.sc('parete_l', -4, 0, -3, 1, 4, 6, 'terracotta')
    m.sc('parete_r', 3, 0, -1, 1, 3, 4, 'terracotta')
    m.sc('parete_davanti', -3, 0, -4, 3, 2, 1, 'terracotta')
    m.sc('scheggia', 3, 0, -5, 3, 1, 2, 'terracotta', (0, 30, 0), [4.5, 0, -4])
    return m


def straccio():
    """Straccio (`tattered_cloth`): un pezzo di tela sporca steso a terra, coi buchi e l'orlo sfilato."""
    m = Arredo('amb_straccio', {'tela': macchie(stoffa(16, 16, T['tela'], 3061), 10, T['terra'][1:], 3062)})
    for i, (x, z, w, d) in enumerate(((-5, -4, 4, 3), (0, -4, 5, 4), (-5, -1, 3, 5), (-1, 0, 3, 4), (3, 0, 2, 4),
                                      (-2, -1, 2, 1), (-4, 4, 6, 1))):
        m.sc(f'lembo_{i + 1}', x, 0, z, w, 1, d, 'tela')
    return m


def bottone():
    """Bottone opaco (`dull_button`): un bottone d'osso ingrigito, ritto, coi quattro buchi."""
    faccia = tinta(T['pietra chiara'][2:], 3071)
    for x, y in ((2, 0), (5, 0), (2, 3), (5, 3)):
        faccia.punto(x, y, T['ferro'][0])
    m = Arredo('amb_bottone', {'faccia': faccia, 'bordo': tinta(T['pietra chiara'][1:3], 3072)})
    disco(m, 'bottone', 0, 4, -1, 8, 1, 'bordo', facce={'lati': 'bordo', 'north': ('faccia', 0, 0)})
    return m


def coda():
    """Coda di ratto (`rat_tail`): una coda rosa e sottile, a zigzag, col ciuffo di pelo grigio dove si è staccata."""
    m = Arredo('amb_coda_ratto', {'pelle': tinta(T['terracotta'][2:] + [RIFLESSO], 3081), 'pelo': tinta(T['pelliccia'], 3082)})
    m.sc('pelo', -6, 0, -1.5, 3, 3, 3, 'pelo')
    for i, (x, z, w) in enumerate(((-3, -1, 3), (0, 0, 3), (3, -1, 2), (5, -2, 2))):
        m.sc(f'tratto_{i + 1}', x, 0, z, w, 1 if i > 1 else 2, 2 if i < 2 else 1, 'pelle')
    m.sc('punta', 7, 0, -3, 2, 1, 1, 'pelle')
    return m


def mozzicone():
    """Mozzicone di candela (`stub_candle`): una candela consumata con le colate di cera, sul piattino di ferro."""
    m = Arredo('amb_mozzicone', {'cera': tinta(T['cera'] + T['fiori bianchi'][1:2], 3091), 'ferro': tinta(T['ferro'], 3092),
                                 'stoppino': tinta(T['legno scuro'][:2], 3093)})
    disco(m, 'piattino', 0, 0, 0, 6, 1, 'ferro', 'xz')
    m.sc('manico', 3, 0, -0.5, 2, 1, 1, 'ferro')
    m.sc('candela', -1.5, 1, -1.5, 3, 5, 3, 'cera')
    m.sc('colata_1', -2.5, 1, -1, 1, 3, 1, 'cera')
    m.sc('colata_2', 0, 1, -2.5, 1, 2, 1, 'cera')
    m.sc('stoppino', -0.5, 6, -0.5, 1, 1, 1, 'stoppino')
    return m


# ---- merce di scambio -----------------------------------------------------------------------------------------

def rotolo_cuoio():
    """Rotolo di cuoio (`leather_roll`): una pelle conciata arrotolata e legata da due lacci scuri."""
    m = Arredo('amb_rotolo_cuoio', {'pelle': stoffa(16, 16, PELLE, 3101), 'laccio': tinta(CUOIO, 3102),
                                    'giro': tinta(PELLE[:2], 3103)})
    m.sc('rotolo', -5, 1, -1.5, 10, 3, 3, {'lati': 'pelle', 'east': 'giro', 'west': 'giro'})
    m.sc('rotolo_alto', -4.5, 0.5, -1, 9, 4, 2, {'lati': 'pelle', 'east': 'giro', 'west': 'giro'})
    for i, x in enumerate((-3, 2)):
        m.sc(f'laccio_{i + 1}', x, 0, -2, 1, 5, 4, 'laccio')
    m.sc('lembo', -5, 0, -3, 8, 1, 1, 'pelle')
    return m


def sigillo():
    """Sigillo di ceralacca (`wax_seal`): un disco di cera rossa, ritto, con lo stemma impresso e il nastro sotto."""
    faccia = tinta(T['fiori rossi'][1:], 3111)
    faccia.rett(2, 1, 4, 2, T['fiori rossi'][0])
    faccia.rett(3, 0, 2, 4, T['fiori rossi'][0])
    m = Arredo('amb_sigillo_cera', {'faccia': faccia, 'cera': tinta(T['tenda rossa'], 3112),
                                    'nastro': tinta(T['ricamo'], 3113)})
    m.sc('nastro_l', -3, 0, -0.5, 2, 3, 1, 'nastro', (0, 0, 15), [-2, 3, 0])
    m.sc('nastro_r', 1, 0, -0.5, 2, 3, 1, 'nastro', (0, 0, -15), [2, 3, 0])
    disco(m, 'sigillo', 0, 5, -1, 8, 2, 'cera', facce={'lati': 'cera', 'north': ('faccia', 0, 0)})
    return m


def olio():
    """Olio per lanterne (`lantern_oil`): un orcio di terracotta col manico, il tappo e la colatura d'olio sul fianco."""
    pancia = tinta(T['terracotta'], 3121)
    pancia.rett(2, 0, 2, 9, T['vetro acceso'][0])
    m = Arredo('amb_olio_lanterna', {'pancia': pancia, 'scuro': tinta(T['terracotta'][:2], 3122),
                                     'sughero': stoffa(16, 16, T['legno'][2:], 3123)})
    m.sc('pancia', -3, 0, -3, 6, 5, 6, {'lati': ('pancia', 0, 0), 'up': 'scuro', 'down': 'scuro'})
    m.sc('spalla', -2, 5, -2, 4, 1, 4, 'pancia')
    m.sc('collo', -1, 6, -1, 2, 2, 2, 'scuro')
    m.sc('tappo', -1, 8, -1, 2, 1, 2, 'sughero')
    m.sc('manico', 3, 2, -0.5, 1, 3, 1, 'scuro')
    m.sc('manico_alto', 2, 5, -0.5, 2, 1, 1, 'scuro')
    return m


def rocchetto():
    """Rocchetto di seta (`silk_spool`): un rocchetto di legno con la seta viola avvolta e un capo che pende."""
    m = Arredo('amb_rocchetto_seta', {'seta': tinta(T['fiori viola'], 3131, 30), 'legno': legno(16, 16, 3132)})
    disco(m, 'sotto', 0, 0, 0, 6, 1, 'legno', 'xz')
    m.sc('seta', -2, 1, -2, 4, 5, 4, 'seta')
    disco(m, 'sopra', 0, 6, 0, 6, 1, 'legno', 'xz')
    m.sc('capo', -0.5, 1, -3, 1, 4, 1, 'seta')
    return m


def lingotto(nome, toni, seme, conio):
    """Un lingotto a tronco di piramide, col marchio impresso sopra."""
    sopra = tinta(toni[1:], seme)
    sopra.rett(2, 1, 2, 1, conio)
    m = Arredo(nome, {'lati': tinta(toni[:-1], seme + 1), 'sopra': sopra})
    m.sc('base', -4, 0, -2, 8, 2, 4, 'lati')
    m.sc('cima', -3, 2, -1.5, 6, 1, 3, {'lati': 'lati', 'up': ('sopra', 0, 0), 'down': 'lati'})
    return m


def lingotto_ferro():
    """Lingotto di ferro (`iron_ingot`): un lingotto grigio a tronco di piramide, col marchio della fucina."""
    return lingotto('amb_lingotto_ferro', ARGENTO, 3141, T['ferro'][0])


def statuetta():
    """Statuetta di bronzo (`bronze_figurine`): un guerriero in piedi su un piedistallo, la lancia nella destra."""
    m = Arredo('amb_statuetta_bronzo', {'bronzo': macchie(tinta(BRONZO, 3151), 6, T['tegole verdi'][3:], 3152),
                                        'base': tinta(BRONZO[:2], 3153)})
    m.sc('piedistallo', -3, 0, -2, 6, 1, 4, 'base')
    m.sc('gamba_l', -1.5, 1, -0.5, 1, 3, 1, 'bronzo')
    m.sc('gamba_r', 0.5, 1, -0.5, 1, 3, 1, 'bronzo')
    m.sc('busto', -2, 4, -1, 4, 3, 2, 'bronzo')
    m.sc('braccio_l', -3, 4, -0.5, 1, 3, 1, 'bronzo')
    m.sc('braccio_r', 2, 5, -0.5, 1, 2, 1, 'bronzo')
    m.sc('testa', -1, 7, -1, 2, 2, 2, 'bronzo')
    m.sc('lancia', 3, 1, -0.5, 1, 10, 1, 'base')
    return m


def sacchetto():
    """Sacchetto di spezie (`spice_pouch`): un sacchetto di tela legato, aperto in cima sulle spezie arancioni."""
    m = Arredo('amb_sacchetto_spezie', {'tela': stoffa(16, 16, T['tela'], 3161), 'spezie': tinta(T['foglie arancio'][1:5], 3162),
                                        'laccio': tinta(T['tenda rossa'], 3163)})
    m.sc('fondo', -3, 0, -3, 6, 4, 6, 'tela')
    m.sc('collo', -2, 4, -2, 4, 1, 4, 'tela')
    m.sc('laccio', -2.5, 4.5, -2.5, 5, 1, 5, 'laccio')
    m.sc('bocca', -2.5, 5.5, -2.5, 5, 1, 5, {'lati': 'tela', 'up': 'spezie', 'down': 'tela'})
    m.sc('mucchio', -1.5, 6.5, -1.5, 3, 1, 3, 'spezie')
    return m


def mappa():
    """Mappa antica (`old_map`): una pergamena stesa a terra, coi sentieri tracciati e la croce rossa, arrotolata da un
    lato."""
    carta = tinta(T['lino'] + T['intonaco'][3:4], 3171)
    for x, z in ((1, 6), (2, 6), (3, 5), (4, 5), (5, 4), (6, 4), (6, 3), (7, 2), (8, 2), (2, 1), (2, 2), (3, 3)):
        carta.punto(x, z, T['terra'][0])
    for x, z in ((7, 6), (9, 6), (8, 7), (7, 8), (9, 8)):
        carta.punto(x, z, T['fiori rossi'][2])
    m = Arredo('amb_mappa_antica', {'carta': carta, 'rotolo': tinta(T['intonaco'][2:], 3172)})
    m.sc('foglio', -5, 0, -4, 10, 1, 9, {'lati': 'rotolo', 'up': ('carta', 0, 0), 'down': 'rotolo'})
    m.sc('rotolo', -5, 0, 5, 10, 2, 2, 'rotolo')
    return m


def cucchiaio():
    """Cucchiaio d'argento (`silver_spoon`): un cucchiaio steso a terra, la coppa ovale e il manico lungo."""
    m = Arredo('amb_cucchiaio_argento', {'argento': tinta(ARGENTO[1:], 3181), 'coppa': tinta(ARGENTO[2:] + VETRO[2:], 3182)})
    disco(m, 'coppa', 0, 0, -3, 4, 1, 'argento', 'xz', {'lati': 'argento', 'up': 'coppa', 'down': 'argento'})
    m.sc('coppa_lunga', -1, 0, -6, 2, 1, 1, 'argento')
    m.sc('manico', -0.5, 0, -1, 1, 1, 6, 'argento')
    m.sc('capo', -1, 0, 5, 2, 1, 2, 'coppa')
    return m


def cristallo():
    """Scheggia di cristallo (`crystal_shard`): tre punte di cristallo azzurro, la più alta ritta, su una scaglia di roccia."""
    m = Arredo('amb_scheggia_cristallo', {'cristallo': tinta(T['minerale'][1:], 3191), 'luce': tinta(T['vortice'][3:], 3192),
                                          'roccia': tinta(T['roccia scura'], 3193)})
    m.sc('roccia', -3, 0, -2, 6, 1, 4, 'roccia')
    m.sc('punta_alta', -1, 1, -1, 2, 7, 2, {'lati': 'cristallo', 'up': 'luce', 'down': 'cristallo'})
    m.sc('cima', -0.5, 8, -0.5, 1, 1, 1, 'luce')
    m.sc('punta_l', -3, 1, -0.5, 2, 4, 1, 'cristallo', (0, 0, 25), [-2, 1, 0])
    m.sc('punta_r', 1, 1, -0.5, 2, 5, 1, 'cristallo', (0, 0, -22.5), [2, 1, 0])
    return m


# ---- preziosi -------------------------------------------------------------------------------------------------

def anello():
    """Anello d'argento (`silver_ring`): un anello ritto con la pietra azzurra incastonata in cima."""
    m = Arredo('amb_anello_argento', {'argento': tinta(ARGENTO[1:], 3201), 'pietra': tinta(T['minerale'][1:], 3202)})
    m.sc('sotto', -2, 0, -0.5, 4, 1, 1, 'argento')
    m.sc('lato_l', -3, 1, -0.5, 1, 4, 1, 'argento')
    m.sc('lato_r', 2, 1, -0.5, 1, 4, 1, 'argento')
    m.sc('sopra', -2, 5, -0.5, 4, 1, 1, 'argento')
    m.sc('castone', -1.5, 6, -1, 3, 1, 2, 'argento')
    m.sc('pietra', -1, 6.5, -1.5, 2, 2, 2, 'pietra')
    return m


def ciondolo():
    """Ciondolo d'ambra (`amber_pendant`): una goccia d'ambra montata in oro, appesa a una catenella."""
    m = Arredo('amb_ciondolo_ambra', {'ambra': tinta(T['vetro acceso'] + T['foglie arancio'][2:4], 3211), 'oro': tinta(ORO, 3212)})
    for i, (x, y) in enumerate(((-3, 6), (-3.5, 8), (-2.5, 10), (-1, 11), (1, 11), (2.5, 10), (3.5, 8), (3, 6))):
        m.sc(f'maglia_{i + 1}', x - 0.5, y, -0.5, 1, 2 if i in (1, 6) else 1, 1, 'oro')
    m.sc('gancio', -1, 6, -0.5, 2, 1, 1, 'oro')
    m.sc('montatura', -2, 1, -1, 4, 5, 2, 'oro')
    m.sc('goccia', -1.5, 1.5, -1.5, 3, 4, 1, 'ambra')
    m.sc('punta', -0.5, 0, -1, 1, 1, 1, 'oro')
    return m


def idolo():
    """Idolo di giada (`jade_idol`): una figura tozza seduta, la testa grande e gli occhi d'oro."""
    faccia = tinta(T['erba fresca'][1:], 3221)
    faccia.rett(1, 1, 1, 1, ORO[2])
    faccia.rett(4, 1, 1, 1, ORO[2])
    faccia.rett(2, 3, 2, 1, T['tegole verdi'][0])
    m = Arredo('amb_idolo_giada', {'giada': tinta(T['erba fresca'], 3222), 'faccia': faccia, 'base': tinta(T['tegole verdi'], 3223)})
    m.sc('base', -3, 0, -2.5, 6, 1, 5, 'base')
    m.sc('gambe', -3, 1, -2.5, 6, 2, 4, 'giada')
    m.sc('busto', -2, 3, -1.5, 4, 3, 3, 'giada')
    m.sc('mani', -1, 3.5, -2, 2, 1, 1, 'base')
    m.sc('testa', -3, 6, -2, 6, 5, 4, {'lati': 'giada', 'north': ('faccia', 0, 0)})
    m.sc('cresta', -1, 11, -1, 2, 1, 2, 'base')
    return m


def calice():
    """Calice d'oro (`golden_goblet`): un calice col piede tondo, il nodo sul gambo e due rubini sulla coppa."""
    m = Arredo('amb_calice_oro', {'oro': tinta(ORO, 3231), 'chiaro': tinta(ORO[1:], 3232), 'rubino': tinta(T['fiori rossi'][1:], 3233)})
    disco(m, 'piede', 0, 0, 0, 6, 1, 'oro', 'xz')
    m.sc('gambo', -0.5, 1, -0.5, 1, 3, 1, 'oro')
    m.sc('nodo', -1, 2, -1, 2, 1, 2, 'chiaro')
    disco(m, 'coppa_fondo', 0, 4, 0, 4, 1, 'oro', 'xz')
    disco(m, 'coppa', 0, 5, 0, 6, 4, 'chiaro', 'xz')
    m.sc('rubino_1', -0.5, 6, -3.5, 1, 1, 1, 'rubino')
    m.sc('rubino_2', 2.5, 6, -0.5, 1, 1, 1, 'rubino')
    return m


def gemma(nome, toni, luce, seme, larga):
    """Una gemma tagliata: il padiglione a punta sotto, la cintura e la corona con la tavola chiara sopra."""
    m = Arredo(nome, {'pietra': tinta(toni, seme), 'luce': tinta(luce, seme + 1)})
    disco(m, 'punta', 0, 0, 0, larga - 4, 1, 'pietra', 'xz')
    disco(m, 'padiglione', 0, 1, 0, larga - 2, 1, 'pietra', 'xz')
    disco(m, 'cintura', 0, 2, 0, larga, 2, 'pietra', 'xz')
    disco(m, 'corona', 0, 4, 0, larga - 2, 1, 'pietra', 'xz', {'lati': 'pietra', 'up': 'luce', 'down': 'pietra'})
    m.sc('tavola', -1, 5, -1, 2, 1, 2, 'luce')
    return m


def zaffiro():
    """Zaffiro (`sapphire`): una gemma blu tagliata, ottagonale, con la tavola chiara."""
    return gemma('amb_zaffiro', T['tappeto blu'] + T['minerale'][:1], T['minerale'][2:], 3241, 6)


def rubino():
    """Rubino (`ruby`): una gemma rossa tagliata, più larga dello zaffiro, coi riflessi rosa."""
    return gemma('amb_rubino', T['fiori rossi'][1:] + T['tenda rossa'][2:], [RIFLESSO] + T['tenda rossa'][2:], 3251, 8)


def lingotto_oro():
    """Lingotto d'oro (`gold_bar`): un lingotto d'oro a tronco di piramide, col marchio impresso."""
    return lingotto('amb_lingotto_oro', ORO, 3261, T['foglie ocra'][0])


def corona():
    """Corona antica (`ancient_crown`): un cerchio d'oro con cinque punte, un rubino davanti e due zaffiri ai lati."""
    m = Arredo('amb_corona_antica', {'oro': tinta(ORO, 3271), 'chiaro': tinta(ORO[1:], 3272),
                                     'rubino': tinta(T['fiori rossi'][1:], 3273), 'zaffiro': tinta(T['tappeto blu'], 3274)})
    m.sc('davanti', -4, 0, -3, 8, 4, 1, 'oro')
    m.sc('dietro', -4, 0, 2, 8, 4, 1, 'oro')
    m.sc('lato_l', -4, 0, -2, 1, 4, 4, 'oro')
    m.sc('lato_r', 3, 0, -2, 1, 4, 4, 'oro')
    for i, (x, z, alta) in enumerate(((-0.5, -3, 3), (-4, -3, 2), (3, -3, 2), (-4, 2, 2), (3, 2, 2))):
        m.sc(f'punta_{i + 1}', x, 4, z, 1, alta, 1, 'chiaro')
    m.sc('rubino', -1, 1, -3.5, 2, 2, 1, 'rubino')
    m.sc('zaffiro_l', -4.5, 1, -0.5, 1, 1, 1, 'zaffiro')
    m.sc('zaffiro_r', 3.5, 1, -0.5, 1, 1, 1, 'zaffiro')
    return m


# ---- armi e armature comuni -----------------------------------------------------------------------------------

def pugnale():
    """Pugnale di ferro (`iron_dagger`): un pugnale ritto, la lama corta di ferro, la guardia, il manico di cuoio e il
    pomo."""
    m = Arredo('amb_pugnale_ferro', {'lama': tinta(ARGENTO[1:], 3281), 'ferro': tinta(T['ferro'], 3282),
                                     'cuoio': tinta(CUOIO, 3283)})
    m.sc('pomo', -1, 0, -1, 2, 1, 2, 'ferro')
    m.sc('manico', -0.5, 1, -0.5, 1, 3, 1, 'cuoio')
    m.sc('guardia', -2.5, 4, -1, 5, 1, 2, 'ferro')
    m.sc('lama', -1, 5, -0.5, 2, 6, 1, 'lama')
    m.sc('punta', -0.5, 11, -0.5, 1, 1, 1, 'lama')
    return m


def mazza():
    """Mazza di legno (`wooden_club`): un randello ritto, il manico fasciato e la testa grossa con le borchie di ferro."""
    m = Arredo('amb_mazza_legno', {'legno': legno(16, 16, 3291), 'scuro': legno(16, 16, 3292, T['legno scuro']),
                                   'ferro': tinta(T['ferro'], 3293), 'fascia': tinta(CUOIO, 3294)})
    m.sc('pomo', -1, 0, -1, 2, 1, 2, 'scuro')
    m.sc('manico', -0.5, 1, -0.5, 1, 6, 1, 'legno')
    m.sc('fascia', -1, 2, -1, 2, 3, 2, 'fascia')
    m.sc('collo', -1, 7, -1, 2, 2, 2, 'legno')
    m.sc('testa', -2, 9, -2, 4, 6, 4, 'legno')
    m.sc('cima', -1.5, 15, -1.5, 3, 1, 3, 'scuro')
    for i, (x, y, z) in enumerate(((-0.5, 12, -2.5), (-2.5, 10, -0.5), (1.5, 13, -0.5), (-0.5, 10, 1.5))):
        m.sc(f'borchia_{i + 1}', x, y, z, 1, 1, 1, 'ferro')
    return m


def cuffia():
    """Cuffia imbottita (`padded_cap`): una cuffia di lino trapuntata, con i paraorecchie e il laccio sotto il mento."""
    trapunta = stoffa(16, 16, T['lino'], 3301)
    for i in range(0, 16, 3):
        trapunta.rett(i, 0, 1, 16, T['tela'][2])
    m = Arredo('amb_cuffia_imbottita', {'trapunta': trapunta, 'orlo': stoffa(16, 16, T['tela'], 3302),
                                        'laccio': tinta(CUOIO, 3303)})
    m.sc('calotta', -4, 2, -4, 8, 4, 8, {'lati': 'trapunta', 'up': 'trapunta', 'down': 'orlo'})
    m.sc('cupola', -3, 6, -3, 6, 2, 6, 'trapunta')
    m.sc('cima', -1, 8, -1, 2, 1, 2, 'orlo')
    m.sc('orlo', -4.5, 1, -4.5, 9, 1, 9, 'orlo')
    m.sc('paraorecchie_l', -5, 0, -1.5, 1, 3, 3, 'orlo')
    m.sc('paraorecchie_r', 4, 0, -1.5, 1, 3, 3, 'orlo')
    return m


def guanti():
    """Guanti di stoffa (`cloth_gloves`): un guanto di tela ritto, la mano aperta col pollice di lato e il polsino
    risvoltato."""
    m = Arredo('amb_guanti_stoffa', {'tela': stoffa(16, 16, T['tela'], 3311), 'polsino': stoffa(16, 16, T['lino'], 3312)})
    m.sc('polsino', -3.5, 0, -1.5, 7, 3, 3, 'polsino')
    m.sc('palmo', -3, 3, -1, 6, 5, 2, 'tela')
    for i, (x, alto) in enumerate(((-3, 3), (-1.5, 4), (0.5, 4), (2, 3))):
        m.sc(f'dito_{i + 1}', x, 8, -0.5, 1, alto, 1, 'tela')
    m.sc('pollice', 3, 4, -0.5, 1, 3, 1, 'tela', (0, 0, -30), [3, 4, 0])
    return m


def brocchiero():
    """Brocchiero di legno (`wooden_buckler`): un piccolo scudo tondo di assi, ritto, col bordo e l'umbone di ferro."""
    m = Arredo('amb_brocchiero_legno', {'legno': legno(16, 16, 3321), 'ferro': tinta(T['ferro'], 3322),
                                        'chiaro': tinta(ARGENTO[:2], 3323)})
    disco(m, 'bordo', 0, 5, 0, 10, 1, 'ferro')
    disco(m, 'assi', 0, 5, -1, 8, 1, 'legno')
    disco(m, 'umbone', 0, 5, -2, 4, 1, 'chiaro')
    m.sc('borchia', -0.5, 4.5, -3, 1, 1, 1, 'chiaro')
    return m


def amuleto():
    """Amuleto d'osso (`bone_charm`): un laccio di cuoio con un disco d'osso inciso e due denti appesi ai lati."""
    faccia = tinta(OSSO, 3331)
    for x, y in ((2, 0), (5, 0), (3, 1), (4, 1), (3, 2), (4, 2), (2, 3), (5, 3)):
        faccia.punto(x, y, T['legno scuro'][0])
    m = Arredo('amb_amuleto_osso', {'osso': tinta(OSSO, 3332), 'faccia': faccia, 'cuoio': tinta(CUOIO, 3333)})
    for i, (x, y) in enumerate(((-3.5, 8), (-4, 10), (-3, 12), (-1, 13), (1, 13), (2, 12), (3, 10), (2.5, 8))):
        m.sc(f'laccio_{i + 1}', x, y, -0.5, 1, 2 if i in (1, 6) else 1, 1, 'cuoio')
    disco(m, 'disco', 0, 4, -1, 8, 1, 'osso', facce={'lati': 'osso', 'north': ('faccia', 0, 0)})
    m.sc('dente_l', -5.5, 4, -0.5, 1, 3, 1, 'osso', (0, 0, -15), [-5, 7, 0])
    m.sc('dente_r', 4.5, 4, -0.5, 1, 3, 1, 'osso', (0, 0, 15), [5, 7, 0])
    return m


# L'oggetto di oggetti.json e il suo modello.
PEZZI = {
    'rusty_nail': chiodo, 'bone_fragment': osso, 'cracked_bottle': bottiglia, 'frayed_rope': corda, 'moldy_bread': pane,
    'chipped_pottery': coccio, 'tattered_cloth': straccio, 'dull_button': bottone, 'rat_tail': coda,
    'stub_candle': mozzicone,
    'leather_roll': rotolo_cuoio, 'wax_seal': sigillo, 'lantern_oil': olio, 'silk_spool': rocchetto,
    'iron_ingot': lingotto_ferro, 'bronze_figurine': statuetta, 'spice_pouch': sacchetto, 'old_map': mappa,
    'silver_spoon': cucchiaio, 'crystal_shard': cristallo,
    'silver_ring': anello, 'amber_pendant': ciondolo, 'jade_idol': idolo, 'golden_goblet': calice, 'sapphire': zaffiro,
    'ruby': rubino, 'gold_bar': lingotto_oro, 'ancient_crown': corona,
    'iron_dagger': pugnale, 'wooden_club': mazza, 'padded_cap': cuffia, 'cloth_gloves': guanti,
    'wooden_buckler': brocchiero, 'bone_charm': amuleto,
}


if __name__ == '__main__':
    for oggetto, pezzo in PEZZI.items():
        modello = pezzo()
        modello.scrivi()
        print(oggetto, modello.nome, 12 * len(modello.cubi), 'triangoli')
