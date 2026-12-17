"""Disegna la grande cassa del gruppo (SNZ-258): amb_grande_cassa.bbmodel e il suo PNG in gioco/asset/modelli.

Una cassa da magazzino del campo base, larga 1,5 m, profonda 1 m e alta 1,125 m col coperchio: il telaio e le assi della cassa
normale (amb_cassa), gli angolari, le due fasce e le maniglie di ferro e il lucchetto d'ottone del baule (amb_baule); nessun colore
nuovo. Il davanti, col lucchetto, è a −Z. Gli attrezzi e i colori sono di genera_ambienti.py e genera_edifici.py.
Dopo: strumenti/verifica_modelli --correggi, che porta il file alla forma canonica.

    python prova/genera_grande_cassa.py
"""
from genera_ambienti import T, Toppa, assi, piastrelle, venature
from genera_edifici import CHIARO, FERRO, LEGNO, Pezzo


def ferro():
    """Il ferro delle fasce, coi chiodi: le due colonne a sinistra hanno un chiodo ogni 5 texel, a zig-zag."""
    t = piastrelle(32, 32, FERRO, 2581, 100, (2, 4))
    for y in range(2, 32, 5):
        t.punto((y // 5) % 2, y, CHIARO[1])
    for x, y in ((5, 3), (11, 9), (7, 17), (13, 24), (4, 28), (21, 6), (27, 14), (19, 22), (25, 29)):
        t.punto(x, y, CHIARO[0])
    return t


def ottone():
    """L'ottone del lucchetto: il corpo 4 × 4 in alto a sinistra, con la toppa della chiave."""
    oro = T['oro']
    t = piastrelle(16, 16, oro, 2582, 26, (1, 2))
    t.rett(0, 0, 4, 1, oro[2])
    t.rett(1, 1, 2, 1, FERRO[0])
    t.rett(1, 2, 1, 1, FERRO[0])
    return t


def grande_cassa():
    """Il davanti a −Z."""
    m = Pezzo('amb_grande_cassa', 64, 64)
    m.toppa('assi', assi(32, 16, LEGNO[:4], 2583))
    m.toppa('telaio', venature(32, 16, LEGNO[2:], 2584))
    m.toppa('coperchio', assi(32, 32, LEGNO[1:], 2585, alte=4))
    m.toppa('ferro', ferro())
    m.toppa('ottone', ottone())

    # il corpo d'assi, dentro il telaio
    m.sc('corpo', -11, 1, -7, 22, 12, 14, {'lati': 'assi', 'up': 'assi', 'down': 'assi'})
    for i, (x, z) in enumerate((x, z) for x in (-12, 10) for z in (-8, 6)):
        m.sc(f'montante_{i + 1}', x, 0, z, 2, 14, 2, 'telaio')
    for i, (y, k) in enumerate((y, k) for y in (0, 12) for k in (-8, 6)):
        m.sc(f'traversa_{i + 1}', -10, y, k, 20, 2, 2, 'telaio')
    for i, (y, k) in enumerate((y, k) for y in (0, 12) for k in (-12, 10)):
        m.sc(f'fianco_{i + 1}', k, y, -6, 2, 2, 12, 'telaio')

    # il coperchio a due gradini
    m.sc('coperchio_1', -12.5, 14, -8.5, 25, 2, 17, 'coperchio')
    m.sc('coperchio_2', -12, 16, -8, 24, 1, 16, 'coperchio')

    # le due fasce di ferro, tese sul telaio: davanti, dietro e sopra il coperchio, coi chiodi
    for i, x in enumerate((-7, 5)):
        m.sc(f'fascia_{i + 1}_davanti', x, 0, -9, 2, 17, 1, {'lati': ('ferro', 0, 0), 'up': 'ferro', 'down': 'ferro'})
        m.sc(f'fascia_{i + 1}_dietro', x, 0, 8, 2, 17, 1, {'lati': ('ferro', 0, 7), 'up': 'ferro', 'down': 'ferro'})
        m.sc(f'fascia_{i + 1}_sopra', x, 17, -9, 2, 1, 18, {'lati': 'ferro', 'up': ('ferro', 0, 3), 'down': 'ferro'})

    # gli angolari di ferro, in basso e sotto il coperchio
    for i, (x, y, z) in enumerate((x, y, z) for y in (0, 10.5) for x in (-12.5, 9.5) for z in (-8.5, 5.5)):
        m.sc(f'angolare_{i + 1}', x, y, z, 3, 3, 3, 'ferro')

    # le maniglie sui fianchi: due staffe e la barra che pende
    for i, (x, staffa) in enumerate(((-13, -13), (12, 11))):
        m.sc(f'staffa_{i + 1}a', staffa, 8, -3, 2, 2, 1, 'ferro')
        m.sc(f'staffa_{i + 1}b', staffa, 8, 2, 2, 2, 1, 'ferro')
        m.sc(f'maniglia_{i + 1}', x, 7, -3, 1, 1, 6, 'ferro')

    # il lucchetto: la piastra sul coperchio, il corpo d'ottone con la toppa della chiave e l'arco
    m.sc('piastra', -1.5, 11, -9.5, 3, 4, 1, 'ferro')
    m.sc('lucchetto', -2, 7, -11, 4, 4, 2, {'lati': 'ottone', 'north': ('ottone', 0, 0), 'up': 'ottone', 'down': 'ottone'})
    m.sc('arco_1', -1.5, 11, -10.5, 1, 2, 1, 'ferro')
    m.sc('arco_2', 0.5, 11, -10.5, 1, 2, 1, 'ferro')
    m.sc('arco_3', -1.5, 13, -10.5, 3, 1, 1, 'ferro')

    m.senza_fondo('montante', 'traversa_1', 'traversa_2', 'fianco_1', 'fianco_2', 'fascia_1_d', 'fascia_2_d', 'angolare_1',
                  'angolare_2', 'angolare_3', 'angolare_4', 'corpo')
    return m


if __name__ == '__main__':
    modello = grande_cassa()
    modello.scrivi()
    print(modello.nome, 12 * len(modello.cubi), 'triangoli')
