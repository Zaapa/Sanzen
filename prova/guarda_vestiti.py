"""Monta in build/da-guardare/vestiti_nuovi.bbmodel i vestiti di SNZ-164 addosso, da aprire in Blockbench (o da far guardare al render).

    python prova/guarda_vestiti.py

Sei persone in fila, senza classe, col guerriero e con l'arciere (armi riposte, come in guarda_armi.py), coi colori di partenza dei
vestiti; a destra le stesse sei girate, per guardarle di dietro. I modelli li scrive prova/genera_vestiti.py.
"""
import os

from foglio_vestiti import RADICE, VESTITI, ruota
from genera_ambienti import CARTELLA
from genera_classi import arciere, guerriero
from genera_facce import ESPRESSIONI, PERSONE, ARGILLA, Montaggio, cubi_del_modello, cubi_di, faccia, stendi, tinta, tinta_faccia
from guarda_armi import della_classe, portato

PASSO = 24       # unità fra una persona e l'altra
DIETRO = ruota((0, 180, 0))
# (persona, capigliatura, classe, sopra, sotto, scarpe)
FILA = (
    ('bruna', 'abito_capelli_corti', None, 'doublet', 'puffed_breeches', 'ankle_boots'),
    ('chiara', 'abito_capelli_coda', None, 'wrap_coat', 'apron', 'sandals'),
    ('scura', 'abito_capelli_ricci', guerriero, 'doublet', 'apron', 'ankle_boots'),
    ('chiara', 'abito_capelli_chignon', arciere, 'wrap_coat', 'puffed_breeches', 'sandals'),
    ('bruna', 'abito_capelli_ciuffo', guerriero, 'wrap_coat', 'puffed_breeches', 'sandals'),
    ('scura', 'abito_capelli_corti', arciere, 'doublet', 'apron', 'ankle_boots'))


def persona(m, n, chi, taglio, classe, *capi):
    p = PERSONE[chi]
    pezzi = [('base', tinta(p['pelle'], ARGILLA)), (taglio, tinta(p['capelli']))]
    pezzi += [(VESTITI[c]['model'], tinta(VESTITI[c]['dye'])) for c in capi]
    tutti = []
    for modello, cambia in pezzi:
        cubi, texture = cubi_del_modello(CARTELLA, modello)
        posto = m.texture(f'{n} {modello}', texture, cambia)
        tutti += [(c, posto) for c in cubi]
    stile = faccia('grandi')
    tela, facce = stendi(stile)
    posto = m.texture(f'{n} faccia', tela.p, tinta_faccia(p))
    tutti += [(c, posto) for c in cubi_di(stile, facce, stile.espressione(*ESPRESSIONI['neutral']))]
    if classe:
        c = classe()
        posto = m.texture(c.nome, c.stendi().p, {})
        tutti += [(cubo, posto) for cubo in della_classe(c)]
    return tutti


def monta():
    m = Montaggio('vestiti_nuovi')
    for n, (chi, taglio, classe, *capi) in enumerate(FILA):
        tutti = persona(m, n, chi, taglio, classe, *capi)
        nome = f"{n + 1}_{classe.__name__ if classe else 'senza_classe'}_{'_'.join(capi)}"
        m.gruppo(nome + '_davanti', tutti, (-n * PASSO, 0, 0))
        m.gruppo(nome + '_dietro', [(portato(c, DIETRO), posto) for c, posto in tutti], (-(n + len(FILA) + 1) * PASSO, 0, 0))
    return m


if __name__ == '__main__':
    cartella = os.path.join(RADICE, 'build', 'da-guardare')
    os.makedirs(cartella, exist_ok=True)
    m = monta()
    m.scrivi(cartella)
    print(os.path.abspath(os.path.join(cartella, m.nome + '.bbmodel')))
