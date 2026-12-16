"""Disegna i modelli degli oggetti che non hanno un'arma da cui nascere (SNZ-200): minerale, pozione, armatura di cuoio e
moneta, posati a terra. Da loro `strumenti/icone` fa le icone dell'inventario (ARCHITETTURA 7.4, «Le icone degli oggetti»),
di tre quarti dal davanti (−Z) e dal fianco destro (+X): il davanti di ognuno guarda −Z.

Sono amb_* come gli altri oggetti da posare (amb_lingotti, amb_elmo): una texture ciascuno. Gli attrezzi sono di
genera_ambienti.py e genera_arredi.py.

    python prova/genera_oggetti.py
"""
import random

from genera_ambienti import T, Toppa, piastrelle
from genera_arredi import Arredo, legno, stoffa


def colore(esadecimale):
    return tuple(int(esadecimale[i:i + 2], 16) for i in (1, 3, 5))


# Dalla tavolozza comune, fuori dai gruppi di genera_ambienti.py.
VETRO = [colore(c) for c in ('#a3cbc4', '#e2f0ea', '#f5f8f6')]   # montagna, acqua 5 e 6; grotta, vapore 3
RIFLESSO = colore('#f2c7cd')                                     # montagna, ninfea 5
CUOIO, PELLE = T['cuoio'], T['legno'][1:4]                       # il cuoio scuro di cinghie e cintura, quello conciato chiaro
ORO = T['oro']


def macchie(t, quante, toni, seme):
    """Qualche texel sparso di un altro colore: la ruggine del sasso, i riflessi del vetro."""
    r = random.Random(seme)
    for _ in range(quante):
        t.punto(r.randint(0, t.w - 1), r.randint(0, t.h - 1), r.choice(toni))
    return t


def minerale():
    """Minerale di ferro (`iron_ore`): un sasso di roccia scura con le vene azzurre del nodo da cui si cava
    (amb_nodo_minerale) e la ruggine sulla pietra."""
    s = T['roccia scura']
    m = Arredo('amb_minerale_ferro', {
        'lato': macchie(piastrelle(16, 16, s[:3], 2001, 26, (2, 4)), 6, T['rame'][:2], 2004),
        'sopra': macchie(piastrelle(16, 16, s[1:], 2002, 26, (2, 4)), 6, T['rame'][1:3], 2005),
        'vena': piastrelle(16, 16, T['minerale'], 2003, 24, (1, 3))})
    sasso = {'lati': 'lato', 'up': 'sopra', 'down': 'lato'}
    m.sc('sasso', -4, 0, -3.5, 8, 5, 7, sasso)
    m.sc('sasso_alto', -2.5, 3, -2, 5, 4, 5, sasso)
    m.sc('sasso_lato', 2.5, 0.5, -1, 3, 3, 4, sasso)
    for i, (x, y, z, w, h, d, g) in enumerate(((-1, 6, -1, 2, 4, 2, (12, 0, -18)), (1.5, 1.5, -4.5, 3, 2, 2, (0, 0, 0)),
                                               (-5, 1, -0.5, 2, 3, 2, (0, 0, 22)), (3.5, 3, 0, 2, 2, 2, (0, 30, -20)))):
        m.sc(f'vena_{i + 1}', x, y, z, w, h, d, 'vena', g, [x + w / 2, y, z + d / 2])
    return m


def pozione():
    """Pozione di cura (`healing_potion`): una boccetta panciuta col liquido rosso, il collo di vetro chiaro legato da un
    laccio e il tappo di sughero."""
    liquido = piastrelle(16, 16, T['fiori rossi'][1:] + T['tenda rossa'][2:], 2011, 24, (2, 4))
    m = Arredo('amb_pozione_cura', {
        'liquido': macchie(liquido, 5, [RIFLESSO], 2012),
        'vetro': piastrelle(16, 16, VETRO, 2013, 20, (1, 3)),
        'sughero': stoffa(16, 16, T['legno'][2:], 2014),
        'laccio': stoffa(16, 16, CUOIO, 2015)})
    m.sc('pancia', -3, 0, -3, 6, 5, 6, 'liquido')
    m.sc('vetro', -3, 5, -3, 6, 1, 6, 'vetro')
    m.sc('spalla', -2, 6, -2, 4, 1, 4, 'vetro')
    m.sc('collo', -1, 7, -1, 2, 2, 2, 'vetro')
    m.sc('laccio', -1.5, 7.5, -1.5, 3, 1, 3, 'laccio')
    m.sc('tappo', -1.5, 9, -1.5, 3, 2, 3, 'sughero')
    return m


def armatura():
    """Armatura di cuoio (`leather_armor`): un corpetto di cuoio conciato con gli spallacci, la cintura con la fibbia e
    la falda a listelli, sul palo di un manichino basso."""
    falda = stoffa(16, 16, CUOIO[1:], 2021)
    for x in range(2, 16, 3):
        falda.rett(x, 0, 1, 16, CUOIO[0])
    m = Arredo('amb_armatura_cuoio', {
        'pelle': stoffa(16, 16, PELLE, 2022),
        'petto': stoffa(16, 16, T['legno'][2:], 2023),
        'cuoio': stoffa(16, 16, CUOIO, 2024),
        'falda': falda,
        'oro': stoffa(16, 16, ORO, 2025),
        'laccio': stoffa(16, 16, T['lino'], 2026),
        'legno': legno(16, 16, 2027, T['legno scuro'])})
    m.sc('base', -4, 0, -3, 8, 1, 6, 'legno')
    m.sc('palo', -1, 1, -1, 2, 2, 2, 'legno')
    m.sc('falda', -4.5, 3, -2.5, 9, 3, 5, {'lati': ('falda', 0, 0), 'up': 'cuoio', 'down': 'cuoio'})
    m.sc('cintura', -5, 6, -3, 10, 2, 6, 'cuoio')
    m.sc('fibbia', -1, 5.5, -3.5, 2, 3, 1, 'oro')
    m.sc('corpetto', -4.5, 8, -2.5, 9, 7, 5, 'pelle')
    m.sc('petto', -4, 10, -3, 8, 4, 1, 'petto')
    m.sc('laccio', -0.5, 9, -3.5, 1, 4, 1, 'laccio')
    m.sc('scollo', -2, 14.5, -2, 4, 1, 3, 'cuoio')
    m.sc('spallaccio_l', -6.5, 13, -3.5, 3, 3, 7, 'cuoio')
    m.sc('spallaccio_r', 3.5, 13, -3.5, 3, 3, 7, 'cuoio')
    return m


def moneta():
    """Monete (`coin`): una pila di tre e una ritta accanto, a destra nell'icona e girata verso chi la guarda, d'oro
    col conio scuro al centro. Un disco largo 8 è un ottagono di tre file (8 × 4, 6 × 1 e 4 × 1 per lato): le facce
    sullo stesso piano si toccano ma non si sovrappongono."""
    faccia = piastrelle(16, 16, ORO[1:], 2031, 20, (1, 3))
    faccia.rett(3, 1, 2, 2, ORO[0])
    m = Arredo('amb_moneta', {'faccia': faccia, 'bordo': stoffa(16, 16, ORO[:2], 2032)})

    def stesa(nome, x, y, z):
        m.sc(nome, x - 4, y, z - 2, 8, 1, 4, {'lati': 'bordo', 'up': ('faccia', 0, 0), 'down': 'bordo'})
        for coda, w, z0 in (('_dietro', 6, z + 2), ('_davanti', 6, z - 3), ('_dietro_2', 4, z + 3), ('_davanti_2', 4, z - 4)):
            m.sc(nome + coda, x - w / 2, y, z0, w, 1, 1, 'bordo')

    for i, (x, z) in enumerate(((3, 3), (3.5, 2.5), (2.5, 3.5))):
        stesa(f'moneta_{i + 1}', x, i, z)
    # La ritta: girata di 45° attorno al piede e appoggiata indietro di 20°, con la faccia verso il davanti e il fianco
    # destro, da dove guarda l'icona.
    piede, giro = [-3, 0, -3], (20, -45, 0)
    x = piede[0]
    m.sc('ritta', x - 4, 2, -3.5, 8, 4, 1, {'lati': 'bordo', 'north': ('faccia', 0, 0)}, giro, piede)
    for coda, w, y in (('_sotto', 6, 1), ('_sopra', 6, 6), ('_sotto_2', 4, 0), ('_sopra_2', 4, 7)):
        m.sc('ritta' + coda, x - w / 2, y, -3.5, w, 1, 1, 'bordo', giro, piede)
    return m


PEZZI = (minerale, pozione, armatura, moneta)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
