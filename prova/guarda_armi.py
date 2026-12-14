"""Monta in build/da-guardare/ il guerriero e l'arciere con le armi riposte, coi capelli corti e lunghi: quattro .bbmodel da aprire in Blockbench.

    python prova/guarda_armi.py

I posti sono quelli di genera_classi (`riposte`). I capelli lunghi sono alzati di quanto li alzano nel gioco le forme delle armi riposte.
"""
import math
import os

from foglio_vestiti import RADICE, VESTITI, applica, attorno, per, ruota, sposta
from genera_ambienti import CARTELLA
from genera_classi import arciere, guerriero
from genera_facce import ESPRESSIONI, PERSONE, ARGILLA, Montaggio, cubi_del_modello, cubi_di, faccia, stendi, tinta, tinta_faccia

ALZATI = 12  # gradi
CHIOME = ('hair_back_1', 'hair_back_2', 'hair_back_3')


def portato(c, m):
    """Il cubo `c` dopo la matrice `m`, che può anche stringerlo lungo un suo asse."""
    stretto = [math.sqrt(sum(m[i][k] ** 2 for i in range(3))) for k in range(3)]
    giro = per([[*(m[i][k] / stretto[k] for k in range(3)), 0] for i in range(3)], attorno(c['rotation'], (0, 0, 0)))
    mezzo = [(a + b) / 2 for a, b in zip(c['from'], c['to'])]
    centro = applica(m, applica(attorno(c['rotation'], c['origin']), mezzo))
    lati = [(b - a) / 2 * s for a, b, s in zip(c['from'], c['to'], stretto)]
    su = max(-1, min(1, -giro[2][0]))
    if abs(su) > 0.999999:  # di traverso: il giro attorno a X e quello attorno a Z sono lo stesso
        gradi = [math.degrees(math.atan2(math.copysign(giro[0][1], giro[0][1] * su), giro[1][1])), math.copysign(90, su), 0]
    else:
        gradi = [math.degrees(v) for v in (math.atan2(giro[2][1], giro[2][2]), math.asin(su), math.atan2(giro[1][0], giro[0][0]))]
    assert all(abs(a - b) < 1e-5 for r, q in zip(ruota(gradi), giro) for a, b in zip(r[:3], q[:3])), c['name']
    return {**c, 'from': [a - b for a, b in zip(centro, lati)], 'to': [a + b for a, b in zip(centro, lati)], 'origin': list(centro), 'rotation': gradi}


def della_classe(classe):
    for file, (osso, punto, _, cubi) in classe.moduli.items():
        if file == 'mod_corda_arco':  # è nel nodo dell'arco, e lo segue
            cubi, (_, punto, _, _), m = [c for _, c in classe.cubi if c['name'] == 'corda'], classe.moduli['mod_arco_corto'], classe.riposte['mod_arco_corto'][1]
        else:
            m = classe.riposte.get(file, (None, None))[1]
        for c in cubi:
            yield portato(c, per(m, sposta([-v for v in punto]))) if m else c
            if file.startswith('mod_schiniere'):
                yield {**c, **{k: [c[k][0] + 5, *c[k][1:]] for k in ('from', 'to', 'origin')}}


def monta(classe, persona, taglio, quali, sopra):
    m = Montaggio(f'{classe.nome.removeprefix("classe_")}_armi_riposte_capelli_{quali}')
    p = PERSONE[persona]
    pezzi = [('base', tinta(p['pelle'], ARGILLA)), (VESTITI[sopra]['model'], tinta(VESTITI[sopra]['dye'])), ('abito_sotto_pantaloni', tinta(VESTITI['trousers']['dye'])),
             ('abito_scarpe_stivali', tinta(VESTITI['boots']['dye'])), (taglio, tinta(p['capelli']))]
    tutti = []
    for modello, cambia in pezzi:
        cubi, texture = cubi_del_modello(CARTELLA, modello)
        posto = m.texture(modello, texture, cambia)
        cadono = {c['name'] for c in cubi_del_modello(CARTELLA, modello, CHIOME)[0]} if modello == taglio else ()
        alza = attorno((-ALZATI, 0, 0), (0, 28.5, 4.5))
        tutti += [(portato(c, alza) if c['name'] in cadono else c, posto) for c in cubi]
    stile = faccia('grandi')
    tela, facce = stendi(stile)
    posto = m.texture('faccia', tela.p, tinta_faccia(p))
    tutti += [(c, posto) for c in cubi_di(stile, facce, stile.espressione(*ESPRESSIONI['neutral']))]
    m.gruppo('persona', tutti)
    posto = m.texture(classe.nome, classe.stendi().p, {})
    m.gruppo('classe', [(c, posto) for c in della_classe(classe)])
    return m


if __name__ == '__main__':
    cartella = os.path.join(RADICE, 'build', 'da-guardare')
    os.makedirs(cartella, exist_ok=True)
    for classe, persona, sopra in ((guerriero, 'bruna', 'tunic'), (arciere, 'chiara', 'shirt')):
        for quali, taglio in (('corti', 'abito_capelli_corti'), ('lunghi', 'abito_capelli_lunghi')):
            m = monta(classe(), persona, taglio, quali, sopra)
            m.scrivi(cartella)
            print(os.path.abspath(os.path.join(cartella, m.nome + '.bbmodel')))
