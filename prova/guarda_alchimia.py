"""Monta in build/da-guardare/laboratorio/ le pose del lavoro a mano del Laboratorio (SNZ-285) come modelli fermi, da far disegnare a Blockbench.

    python prova/guarda_alchimia.py

Come prova/guarda_fucina.py: per ogni posa scelta `<nome>_occhi` (braccia, attrezzi, postazione ed effetti, girati perché la camera ferma della
prima persona guardi lungo −Z: la vista `back` di Blockbench guarda da dietro, come gli occhi) e `<nome>_fuori` (il corpo base intero, come lo
vede chi guarda). E tre fogli: `erbe` (i tre stadi nel mortaio), `calderone` (il liquido in tre colori, le bolle, il vapore), `attrezzi`.
Le postazioni sono i pezzi d'ambiente del Laboratorio, alla scala del corpo (16/12), coi piedi a terra; il brodo, le bolle e il mestolo di
amb_calderone, il pestello di amb_mortaio e la boccia sotto il becco di amb_alambicco restano fuori: ci sono i modelli nuovi.
Ciò che è dipinto coi toni «tinta» qui si colora come lo colorerebbe il gioco con una pozione: verde, rossa, gialla.
"""
from __future__ import annotations

import base64
import os
import struct
import uuid
import zlib

import genera_alchimia as ga
import genera_fucina as gf
import guarda_fucina as gfu
from creature import gira, matrice, meno, per, piu
from genera_ambienti import CARTELLA

gfu.USCITA = USCITA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'build', 'da-guardare', 'laboratorio')
UNO, AMB, BRACCIA = gfu.UNO, ga.AMBIENTE, gfu.BRACCIA

TINTA = ['#a0a0aa', '#babac2', '#d2d2d8', '#e8e8ec']
COLORI = {'verde': ['#2c5b34', '#3b7a41', '#4f9a4e', '#79c765'], 'rossa': ['#651c2c', '#832839', '#a33b48', '#c56746'],
          'gialla': ['#aa8737', '#c19d45', '#dcab48', '#f3cd74'], None: TINTA}


def leggi_png(percorso):
    with open(percorso, 'rb') as f:
        dati = f.read()
    w, h = struct.unpack('>II', dati[16:24])
    i, idat = 8, b''
    while i < len(dati):
        n, tipo = struct.unpack('>I', dati[i:i + 4])[0], dati[i + 4:i + 8]
        if tipo == b'IDAT':
            idat += dati[i + 8:i + 8 + n]
        i += 12 + n
    grezzi = zlib.decompress(idat)
    assert all(grezzi[r * (1 + 3 * w)] == 0 for r in range(h)), percorso
    return w, h, grezzi


def png_tinto(percorso, colore):
    """Il PNG coi toni «tinta» cambiati coi quattro toni del colore, in base64."""
    w, h, grezzi = leggi_png(percorso)
    mappa = {bytes(gf.hex_(a)): bytes(gf.hex_(b)) for a, b in zip(TINTA, COLORI[colore])}
    righe = []
    for r in range(h):
        riga = grezzi[r * (1 + 3 * w) + 1:(r + 1) * (1 + 3 * w)]
        righe.append(b'\x00' + b''.join(mappa.get(riga[k:k + 3], riga[k:k + 3]) for k in range(0, 3 * w, 3)))

    def pezzo(tipo, d):
        return struct.pack('>I', len(d)) + tipo + d + struct.pack('>I', zlib.crc32(tipo + d))
    png = (b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0)) + pezzo(b'IDAT', zlib.compress(b''.join(righe), 9))
           + pezzo(b'IEND', b''))
    return 'data:image/png;base64,' + base64.b64encode(png).decode()


class Montaggio(gfu.Montaggio):
    """Quello della Fucina, con le texture «tinta» colorate: `colore` vale per i modelli montati finché non cambia."""
    colore = None

    def tex(self, modello, t):
        chiave = (t['relative_path'], self.colore)
        if chiave not in self.indici:
            self.indici[chiave] = len(self.texture)
            self.texture.append({'id': str(len(self.texture)), 'name': t['relative_path'], 'folder': '', 'relative_path': '',
                                 'source': png_tinto(os.path.join(CARTELLA, t['relative_path']), self.colore),
                                 'render_mode': t.get('render_mode', 'default'), 'uuid': str(uuid.uuid4()), 'width': t['width'], 'height': t['height'],
                                 'uv_width': t['uv_width'], 'uv_height': t['uv_height'], 'internal': True, 'saved': True, 'visible': True,
                                 'wrap_mode': 'limited'})
        return self.indici[chiave]


def ossa_ferme(nome, r, o, mosse=None):
    """Per ogni osso di `nome` (rotazione, origine) nel mondo: l'osso fermo segue il modello; `mosse`: osso -> {'rotation', 'position'}."""
    import json
    with open(os.path.join(CARTELLA, nome + '.bbmodel'), encoding='utf-8') as f:
        gruppi = {g['name']: g['origin'] for g in json.load(f)['groups']}
    fuori = {}
    for osso, perno in gruppi.items():
        m = (mosse or {}).get(osso, {})
        rb = matrice(m.get('rotation', (0, 0, 0)))
        d = m.get('position', (0, 0, 0))
        # Il cubo x va in o + r(p + d + Rb(x − p)) = (o + r(p + d − Rb p)) + (r Rb) x.
        fuori[osso] = per(r, rb), piu(o, gira(r, piu(meno(piu(perno, d), gira(rb, perno)), (0, 0, 0))))
    return fuori


def con_ossa(m, nome, r, o, mosse=None, senza=()):
    m.modello(nome, per_osso=ossa_ferme(nome, r, o, mosse), senza=senza)


def posa_clip(nome, clip, k):
    _, _, c = dict(((x[0].nome, x) for x in ga.con_le_ossa()))[nome]
    pose = c[clip][0]
    return pose[min(k, len(pose) - 1)]


# ---- le postazioni -------------------------------------------------------------------------------------------------------------------

def mortaio(m, stadio, banco=True):
    m.modello('amb_mortaio', UNO, meno(ga.MORTAIO, (0, 5 * AMB, 0)), AMB, senza=('pestello',))
    if banco:
        m.modello('amb_banco_alchimia', UNO, meno(ga.MORTAIO, (16 * AMB, 20 * AMB, -1.6 * AMB)), AMB)
    m.modello(f'mod_erbe_mortaio_{stadio}', UNO, ga.MORTAIO)


def calderone(m, colore, k=0, forte=False, dove=ga.CALDERONE):
    m.modello('amb_calderone', UNO, meno(dove, (0, 15.5 * AMB, 0)), AMB, senza=('brodo', 'bolla_1', 'bolla_2', 'mestolo'))
    m.colore = colore
    con_ossa(m, 'mod_liquido_calderone', UNO, dove, posa_clip('mod_liquido_calderone', 'swirl', k))
    con_ossa(m, 'mod_bolle_calderone', UNO, dove, posa_clip('mod_bolle_calderone', 'boil_strong' if forte else 'boil', k))
    m.colore = None
    con_ossa(m, 'mod_vapore_calderone', UNO, dove, posa_clip('mod_vapore_calderone', 'steam', 3 * k + 20))


def alambicco(m, limpide, colore, k=0):
    giro = matrice((0, 180, 0))      # il davanti verso chi lavora
    m.modello('amb_alambicco', giro, meno(ga.TUBO, gira(giro, (14.5 * AMB, 15.5 * AMB, 0))), AMB, senza=('boccia_a', 'boccia_b', 'boccia_c'))
    m.modello('mod_becco_alambicco', giro, ga.TUBO)
    nome = 'mod_gocce_limpide' if limpide else 'mod_gocce_torbide'
    m.colore = colore
    con_ossa(m, nome, UNO, ga.BECCO, posa_clip(nome, 'drip', k))
    m.colore = None


def attrezzi(m, p, nome, boccetta='vuota', colore=None, chiuso=False, tappo=None):
    for modello, (r, o) in ga.attrezzi(p, nome).items():
        if modello == 'mod_soffietto_alchimista':
            con_ossa(m, modello, r, o, posa_clip(modello, 'puff', 3) if chiuso else None)
        elif modello == 'mod_boccetta_vuota':
            m.colore = colore
            if boccetta == 'piena':
                con_ossa(m, 'mod_boccetta_piena', r, o, posa_clip('mod_boccetta_piena', 'cork', tappo))
            else:
                m.modello(f'mod_boccetta_{boccetta}', r, o)
            m.colore = None
        else:
            m.modello(modello, r, o)


# I render: nome -> (clip, campione, la postazione e gli effetti).
POSE = {
    'mortaio': ('alch_grind', 12, lambda m, vista: mortaio(m, 'foglie', vista == 'fuori')),
    'mortaio_su': ('alch_grind', 0, lambda m, vista: mortaio(m, 'poltiglia', vista == 'fuori')),
    'calderone': ('alch_stir', 6, lambda m, vista: calderone(m, 'verde', 6)),
    'calderone_rosso': ('alch_stir', 18, lambda m, vista: calderone(m, 'rossa', 18, True)),
    'alambicco': ('alch_distill_place', 12, lambda m, vista: alambicco(m, True, 'verde', 4)),
    'alambicco_torbide': ('alch_distill_place', 12, lambda m, vista: alambicco(m, False, None, 10)),
    'tappo': ('alch_cork', 18, lambda m, vista: None),
}
IN_MANO = {'alambicco': dict(boccetta='mezza', colore='verde'), 'alambicco_torbide': dict(), 'tappo': dict(boccetta='piena', colore='verde', tappo=6),
           'calderone_rosso': dict(chiuso=True)}


# Da fuori si guarda chi lavora di fianco, un po' da dietro (la vista `three-quarter` di Blockbench guarda il davanti del modello): tutto gira.
# Dalla parte della mano che si vede meglio: la destra al mortaio, la sinistra col soffietto al calderone.
GIRO_FUORI = {'alch_stir': 205.0}
# All'alambicco, per il render, la camera guarda la bocca della boccetta sotto il becco.
CAMERE = {'alch_distill_place': ga.unitario(meno(piu(ga.BECCO, (0.0, -1.5, 0.0)), gf.OCCHI))}


def main():
    nuove = ga.tutte()
    for chiave, (nome, i, stazione) in POSE.items():
        pose = nuove[nome][0]
        avanti = ga.camera(pose, nome)
        for vista in ('fuori', 'occhi'):
            m = Montaggio(f'{chiave}_{vista}')
            gfu.corpo(m, pose[i], None if vista == 'fuori' else BRACCIA)
            if nome == 'alch_stir' and chiave == 'calderone_rosso':
                p = {**pose[i], **{o: v for o, v in nuove['alch_blow'][0][3].items() if o.endswith('_l')}}
                m.cubi.clear()
                gfu.corpo(m, p, None if vista == 'fuori' else BRACCIA)
                attrezzi(m, p, nome, **IN_MANO.get(chiave, {}))
            else:
                attrezzi(m, pose[i], nome, **IN_MANO.get(chiave, {}))
            stazione(m, vista)
            if vista == 'occhi':
                gfu.occhi(m, CAMERE.get(nome, avanti))
            else:
                m.girato(matrice((0, GIRO_FUORI.get(nome, 75.0), 0)), (0.0, 0.0, 0.0))
            m.scrivi()
    # I fogli.
    m = Montaggio('erbe')
    for k, stadio in enumerate(ga.STADI_ERBE):
        m.modello('amb_mortaio', UNO, ((2 - k) * 14.0, 0, 0), AMB, senza=('pestello', 'foglia_1', 'foglia_2'))
        m.modello(f'mod_erbe_mortaio_{stadio}', UNO, ((2 - k) * 14.0, 5 * AMB, 0))
    m.scrivi()
    m = Montaggio('calderone')
    for k, colore in enumerate(('verde', 'rossa', 'gialla')):
        calderone(m, colore, 8 * k, k == 2, (k * 26.0, 15.5 * AMB, 0))
    m.scrivi()
    m = Montaggio('attrezzi')
    giu, su = matrice((-90, 0, 0)), matrice((90, 0, 0))
    m.modello('mod_pestello_alchimista', giu, (0, 6, 0))
    m.modello('mod_mestolo_alchimista', giu, (5, 14, 0))
    con_ossa(m, 'mod_soffietto_alchimista', matrice((-90, 90, 0)), (12, 9, 0))
    con_ossa(m, 'mod_soffietto_alchimista', matrice((-90, 90, 0)), (19, 9, 0), posa_clip('mod_soffietto_alchimista', 'puff', 3))
    m.modello('mod_boccetta_vuota', su, (25, 5, 0))
    m.colore = 'rossa'
    m.modello('mod_boccetta_mezza', su, (30, 5, 0))
    m.colore = 'gialla'
    con_ossa(m, 'mod_boccetta_piena', su, (35, 5, 0), posa_clip('mod_boccetta_piena', 'cork', 6))
    m.colore = None
    con_ossa(m, 'mod_gocce_torbide', UNO, (41, 6, 0), posa_clip('mod_gocce_torbide', 'drip', 4))
    m.colore = 'verde'
    con_ossa(m, 'mod_gocce_limpide', UNO, (45, 6, 0), posa_clip('mod_gocce_limpide', 'drip', 4))
    m.scrivi()


if __name__ == '__main__':
    main()
