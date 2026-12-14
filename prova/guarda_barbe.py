"""Guarda le barbe e i baffi (SNZ-151) addosso, senza il gioco e senza librerie. I modelli li scrive prova/genera_vestiti.py.

    python prova/guarda_barbe.py

Controlla coi numeri, con ogni forma degli occhi, espressione e capigliatura: la bocca in vista e le sue aperture diverse fra loro, gli
occhi scoperti, niente facce sullo stesso piano, la basetta che arriva ai capelli, e quanto la barba entra nel busto vestito in ogni
animazione. Poi monta in build/da-guardare/ un .bbmodel per barba: tre persone vestite, ognuna con la sua capigliatura.
"""
import os
import sys

from foglio_vestiti import MODELLI, RADICE, VESTITI, Animazioni, applica, attorno, di, inversa
from genera_facce import ESPRESSIONI, FITTO, FORME, PARLA, PERSONE, TINTE, ARGILLA, Montaggio, controlla_pezzi, coperti, cubi_del_modello, cubi_di, di_fronte, faccia, stendi, tinta, tinta_faccia
from genera_ambienti import CARTELLA
from genera_vestiti import BARBE

NOMI = [b().nome for b in BARBE]
TAGLI = [VESTITI[i]['model'] for i in di('hair') if VESTITI[i]['model']]
# Quanto di un pezzo può stare sotto: i baffi passano fra naso e bocca, e le guance rosse del sorriso stanno sotto la barba.
BOCCA, OCCHI = 35, 25
NEL_BUSTO = 1    # le barbe che pendono sono spesse 2: metà resta sempre in vista


def angoli(c):
    r, da, a = attorno(c['rotation'], c['origin']), c['from'], c['to']
    return [applica(r, (x, y, z)) for x in (da[0], a[0]) for y in (da[1], a[1]) for z in (da[2], a[2])]


def bocca_e_occhi(nome):
    problemi, peggio = [], {}
    testa, t_testa = cubi_del_modello(CARTELLA, 'base', ('head',))
    barba, t_barba = cubi_del_modello(CARTELLA, nome)
    for forma in FORME:
        stile = faccia(forma)
        tela, facce = stendi(stile)
        prove = {**ESPRESSIONI, **{f'parla, {b}': ('neutral', 'open', b) for b in PARLA}}
        bocche = {}
        for quale, pose in prove.items():
            cubi = cubi_di(stile, facce, stile.espressione(*pose))
            problemi += controlla_pezzi(f'{nome}, {forma}, {quale}', [c for c in cubi if c['name'] != 'nose'], barba)
            senza = [(c, tela.p) for c in cubi] + [(c, t_testa) for c in testa]
            visti, soli = di_fronte(senza + [(c, t_barba) for c in barba]), di_fronte(senza)
            for osso, parte in coperti(visti, soli, [c['name'] for c in cubi if c['name'] != 'nose']).items():
                limite = BOCCA if osso.startswith('mouth') else OCCHI
                gruppo = osso if osso.startswith('mouth') else osso.split('_')[0]
                peggio[gruppo] = max(peggio.get(gruppo, 0), parte)
                if parte > limite and osso != 'mouth_smile':
                    problemi.append(f'{nome}, {forma}, {quale}: copre il {parte} % di {osso}')
            bocche[pose[2]] = [[v[2] if v[1] and v[1].startswith('mouth') else None for v in riga] for riga in visti]
        for a in PARLA:
            for b in PARLA:
                diverse = sum(p != q for x, y in zip(bocche[a], bocche[b]) for p, q in zip(x, y)) / FITTO ** 2
                if a < b and diverse < 1.5:
                    problemi.append(f'{nome}, {forma}: {a} e {b} si distinguono per sole {diverse:.1f} unità quadre')
    return sorted(set(problemi)), peggio


def coi_capelli(nome):
    """Le facce sullo stesso piano dei capelli, e un buco fra la basetta e i capelli, di fianco."""
    problemi, (barba, _) = [], cubi_del_modello(CARTELLA, nome)
    for taglio in TAGLI:
        chioma, _ = cubi_del_modello(CARTELLA, taglio)
        for b in barba:
            for c in chioma:
                if any(b['rotation']) or any(c['rotation']):
                    continue
                for lato, asse, capo in (('west', 0, 'from'), ('east', 0, 'to'), ('north', 2, 'from'), ('south', 2, 'to'), ('down', 1, 'from'), ('up', 1, 'to')):
                    if (b[capo][asse] == c[capo][asse] and all(m['faces'][lato]['texture'] is not None for m in (b, c))
                            and all(max(b['from'][k], c['from'][k]) < min(b['to'][k], c['to'][k]) for k in range(3) if k != asse)):
                        problemi.append(f"{nome}, {taglio}: {b['name']} e {c['name']} sullo stesso piano ({lato})")
        for basetta in [b for b in barba if b['name'].startswith('basetta')]:
            # Subito fuori dalla pelle, lungo la basetta: dentro la sua cima, o appena sopra, ci sono capelli? Chi è calvo in cima li ha solo di lato.
            x = -4.2 if basetta['name'].endswith('_l') else 4.2
            for z in (-1.1,) if taglio.endswith('corona') else (-2.9, -2, -1.1):
                if not any(dentro(c, (x, y, z)) for c in chioma for y in (33.2, 33.4, 33.6)):
                    problemi.append(f"{nome}, {taglio}: sopra la {basetta['name']} a z {z} si vede la pelle")
    return problemi


def dentro(c, p):
    q = applica(inversa(attorno(c['rotation'], c['origin'])), p)
    return all(a <= v <= b for a, v, b in zip(c['from'], q, c['to']))


def nel_busto(nome):
    """Di quanto la parte rigida entra, in ogni istante, nel davanti del petto di ogni vestito. Le catene le muove il gioco."""
    corpo = MODELLI['base']
    moto = Animazioni(os.path.join(CARTELLA, 'base_animazioni.bbmodel'))
    rigida, _ = cubi_del_modello(CARTELLA, nome, ('head',))
    catena = {c['name'] for c in cubi_del_modello(CARTELLA, nome, ('hair_beard_1',))[0]}
    # Il mento, sopra il colletto, ci sta sempre: conta ciò che pende davanti al petto.
    punti = [p for c in rigida if c['name'] not in catena for p in angoli(c) if p[1] < 27 and p[2] < -3.5]
    peggio = (-9, None)
    for animazione, (durata, _) in moto.tutte.items():
        for n in range(13):
            m = moto.posa(animazione, durata * n / 12, corpo.ossa)
            torna = inversa(m['torso'])
            for p in punti:
                q = applica(torna, applica(m['head'], p))
                if abs(q[0]) < 5 and 19 < q[1] < 27.5:
                    peggio = max(peggio, (q[2] + 3.5, f'{animazione} {n}/12'))
    return peggio


def monta(nome):
    """Da sinistra, per chi guarda di fronte: neutra, che sorride, che parla a bocca aperta."""
    m = Montaggio('barba_' + nome.removeprefix('abito_capelli_').removeprefix('barba_'))
    stile = faccia('grandi')
    tela, facce = stendi(stile)
    persone = (('chiara', 'abito_capelli_corti', 'hair_red', 'neutral'), ('bruna', 'abito_capelli_indietro', 'hair_black', 'happy'),
               ('scura', 'abito_capelli_mezza_coda', 'hair_blond', None))
    for n, (chi, taglio, colore, espressione) in enumerate(persone):
        p = {**PERSONE[chi], 'capelli': colore}
        pose = ESPRESSIONI[espressione] if espressione else ('neutral', 'open', 'open')
        pezzi = [('base', tinta(p['pelle'], ARGILLA)), ('abito_sopra_camicia', tinta('cloth_linen' if 'cloth_linen' in TINTE else VESTITI['shirt']['dye'])),
                 ('abito_sotto_pantaloni', tinta(VESTITI['trousers']['dye'])), ('abito_scarpe_stivali', tinta(VESTITI['boots']['dye'])), (taglio, tinta(colore)), (nome, tinta(colore))]
        tutti = []
        for modello, cambia in pezzi:
            cubi, texture = cubi_del_modello(CARTELLA, modello)
            posto = m.texture(f'{chi} {modello}', texture, cambia)
            tutti += [(c, posto) for c in cubi]
        posto = m.texture(f'{chi} faccia', tela.p, tinta_faccia(p))
        tutti += [(c, posto) for c in cubi_di(stile, facce, stile.espressione(*pose))]
        m.gruppo(chi, tutti, ((1 - n) * 22, 0, 0))
    return m


if __name__ == '__main__':
    cartella = os.path.join(RADICE, 'build', 'da-guardare')
    os.makedirs(cartella, exist_ok=True)
    problemi = []
    for nome in NOMI:
        trovati, peggio = bocca_e_occhi(nome)
        quanto, dove = nel_busto(nome)
        trovati += coi_capelli(nome)
        if quanto > NEL_BUSTO:
            trovati.append(f'{nome}: entra nel petto di {quanto:.2f} in {dove}')
        problemi += trovati
        print(nome, 'copre al più', {k: f'{v} %' for k, v in sorted(peggio.items())}, 'petto', round(quanto, 2), dove)
        m = monta(nome)
        m.scrivi(cartella)
        print('  ', os.path.abspath(os.path.join(cartella, m.nome + '.bbmodel')))
    print('\n'.join(problemi) or 'nessun problema')
    sys.exit(bool(problemi))
