"""Disegna l'equipaggiamento delle due classi (SNZ-5): guerriero e arciere, da montare sul corpo base.

Ogni pezzo è un modulo, `mod_<pezzo>_<classe>.bbmodel`, con l'origine sul suo socket; i pezzi di una classe dividono una texture sola,
`classe_<nome>.png`. Qui si scrivono nelle unità del corpo, addosso, sopra ogni vestito di SNZ-120: capelli, vestiti e tinte restano quelli scelti.
Dopo: strumenti/verifica_modelli --correggi. `--misure` controlla senza scrivere: in ogni animazione del corpo base le spalle fuori dal
busto, niente dietro al bacino né sui fianchi, niente sotto il pavimento, e quanto resta in vista di vestiti e capelli.

    python prova/genera_classi.py [--misure]
"""
import argparse
import json
import math
import os
import sys

from creature import CARTELLA, FPS, PADRI, Creatura, dentro, triangoli
from foglio_vestiti import MODELLI, PARTI, VESTITI, Animazioni, Modello, di, disegna, figura
from genera_ambienti import T, Toppa, scrivi_png
from genera_vestiti import BASE, CUOIO, FIANCHI, cuoio, insieme, orlo_cucito, stoffa, toni

ACCIAIO = toni('ferro chiaro', 3, 2, 1, 0)
ROSSO = [*reversed(T['tenda rossa']), T['fiori rossi'][0]]
VERDE = [*reversed(T['tenda verde']), T['tegole verdi'][0]]
PELLAME = toni('cuoio', 2, 1, 0, 0)
LEGNO = toni('legno', 3, 2, 1, 0)
CORNO = toni('legno scuro', 2, 1, 0, 0)
OTTONE = T['oro']
PIUME = [T['fiori bianchi'][2], T['fiori bianchi'][1], T['fiori bianchi'][0], T['roccia'][2]]
CORDA = [T['lino'][2], T['lino'][1], T['lino'][0], T['lino'][0]]

# Dove si impugna un'arma, dal corpo a riposo: il punto, e i gradi del suo marcatore. L'arma è disegnata dritta, con la punta verso −Z.
PUGNO_R, PUGNO_L = (6.5, 14.5, 0), (-6.5, 14.5, 0)
SPADA, ARCO = (0, -8, 0), (-22, 0, 50)
ARMATE = ('idle', 'walk', 'run', 'slide', 'crouch_idle', 'crouch_walk', 'walk_left', 'walk_right', 'attack')   # guard e jab sono a mani nude


# ---- superfici ---------------------------------------------------------------------------------------------------

def lastra(w, h, r, c):
    """Acciaio tenuto bene: il filo chiaro in alto, l'ombra in basso, una botta ogni tanto."""
    t = Toppa(w, h, c[1])
    for _ in range(w * h // 12):
        t.rett(r.randrange(w), r.randrange(h), r.randint(1, 3), 1, c[2])
    for _ in range(w * h // 16):
        t.punto(r.randrange(w), r.randrange(h), c[0])
    if h > 2:
        t.rett(0, 0, w, 1, c[0])
        t.rett(0, h - 1, w, 1, c[3])
    return t


def venato(w, h, r, c):
    """Legno: vene lungo il lato più lungo."""
    t = Toppa(w, h, c[1])
    for i in range(min(w, h)):
        tono = c[r.choice((0, 1, 2))]
        t.rett(*((i, 0, 1, h) if h >= w else (0, i, w, 1)), tono)
    return t


def liscio(w, h, r, c):
    return Toppa(w, h, c[1])


def borchie(lato, t, c):
    if lato in FIANCHI and t.h > 2:
        for x in range(1, t.w, 3):
            t.punto(x, t.h - 2, OTTONE[1])


def spina(lato, t, c):
    """Il filo rialzato in mezzo alla piastra, davanti e dietro."""
    if lato in ('north', 'south'):
        t.rett(t.w // 2, 0, 1, t.h, c[0])
        t.rett(t.w // 2 + 1, 1, 1, t.h - 1, c[2])


# ---- un equipaggiamento ------------------------------------------------------------------------------------------

class Classe(Creatura):
    """I pezzi di una classe nelle unità del corpo. `modulo` apre un file: i cubi dopo sono suoi."""

    def __init__(self, nome):
        perni = {g['name']: g['origin'] for g in BASE['groups']}
        armi = {'arma_r': ('hand_r', PUGNO_R, SPADA), 'arma_l': ('hand_l', PUGNO_L, ARCO)}
        padri = {**PADRI, **{o: a[0] for o, a in armi.items()}}
        super().__init__(nome, {**perni, **{o: a[1] for o, a in armi.items()}}, lato=64, padri=padri)
        self.giro_arma = {o: a[2] for o, a in armi.items()}
        self.moduli, self.aperto = {}, None    # file -> (osso, punto del socket, socket)

    def modulo(self, file, osso, socket):
        punto = self.perni[osso] if socket is None else next(e['position'] for e in BASE['elements'] if e['name'] == socket)
        self.moduli[file], self.aperto = (osso, tuple(punto), socket, []), file

    def cubo(self, osso, nome, *resto, **altro):
        super().cubo(osso, nome, *resto, **altro)
        self.moduli[self.aperto][3].append(self.cubi[-1][1])

    def scrivi(self, cartella=CARTELLA):
        scrivi_png(os.path.join(cartella, self.nome + '.png'), self.stendi())
        for file, (osso, punto, _, cubi) in self.moduli.items():
            def qui(v):
                return [round(a - b, 3) + 0.0 for a, b in zip(v, punto)]
            gruppo, immagine = self.uuid('gruppo ' + file), self.nome + '.png'
            modello = {
                'ai_agents': 'claude-code', 'ai_used': True, 'animations': [],
                'elements': [{**c, 'from': qui(c['from']), 'to': qui(c['to']), 'origin': qui(c['origin'])} for c in cubi],
                'groups': [{'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'name': 'pezzo', 'origin': [0, 0, 0], 'rotation': [0, 0, 0],
                            'uuid': gruppo, 'visibility': True}],
                'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': file,
                'outliner': [{'children': [c['uuid'] for c in cubi], 'uuid': gruppo}], 'resolution': {'height': self.lato, 'width': self.lato},
                'textures': [{'folder': '', 'height': self.lato, 'id': '0', 'internal': True, 'name': immagine, 'relative_path': immagine,
                              'render_mode': 'default', 'saved': True, 'uuid': self.uuid(immagine), 'uv_height': self.lato, 'uv_width': self.lato,
                              'visible': True, 'width': self.lato, 'wrap_mode': 'limited'}]}
            with open(os.path.join(cartella, file + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
                f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))

    def posa(self, animazioni, nome, tempo):
        tracce = animazioni.tutte[nome][1]
        posa = {o: {c: tuple(animazioni.valore(tracce.get((o, c)), tempo)) for c in ('rotation', 'position')} for o in PADRI}
        return {**posa, **{o: {'rotation': g} for o, g in self.giro_arma.items()}}


# ---- il guerriero ------------------------------------------------------------------------------------------------

def guerriero():
    """Largo di spalle: spallacci d'acciaio a due lame, la seconda smaltata di rosso; mezza corazza, scudo tondo rosso e spada."""
    m = Classe('classe_guerriero')

    m.modulo('mod_corazza_guerriero', 'torso', 'socket_busto')
    m.cubo('torso', 'piastra_davanti', (-4, 21, -5), (4, 26, -2), lastra, ACCIAIO, insieme(spina, borchie), senza=('south',))
    m.cubo('torso', 'piastra_dietro', (-4, 21, 1), (4, 26, 4), lastra, ACCIAIO, insieme(spina, borchie), senza=('north',))
    m.cubo('torso', 'fascia_rossa', (-1.5, 22, 4), (1.5, 25, 5), stoffa, ROSSO, stemma, senza=('north',))
    m.due('torso', 'bretella', (-6, 27.5, -4.5), (-4, 28.5, 3.5), cuoio, PELLAME, senza=('down',))
    m.due('torso', 'bretella_davanti', (-5.5, 24, -5.5), (-3.5, 28, -4.5), cuoio, PELLAME, fibbia)
    m.due('torso', 'bretella_dietro', (-5.5, 24, 3.5), (-3.5, 28, 4.5), cuoio, PELLAME, senza=('north',))

    for lato, segno in (('l', 1), ('r', -1)):
        def x(a, b):
            return (a, b) if segno > 0 else (-b, -a)
        fuori, dentro_ = ('west', 'east') if segno > 0 else ('east', 'west')
        m.modulo('mod_spallaccio_guerriero_' + lato, 'upper_arm_' + lato, 'socket_braccio_' + lato)
        for nome, da, a, alto, basso, fondo, colori, gradi in (
                ('lama_alta', -11.5, -7.5, 29, 26, 4, ACCIAIO, 12), ('lama_bassa', -11.5, -8.5, 27, 24, 3.5, ROSSO, 8)):
            x0, x1 = x(da, a)
            m.cubo('upper_arm_' + lato, nome, (x0, basso, -fondo), (x1, alto, fondo), lastra, colori, filo_d_acciaio if colori is ROSSO else borchie,
                   gira=(0, 0, gradi * segno), perno=(-7 * segno, 27, 0))

    # Lo scudo sta fuori dall'avambraccio, girato un poco verso dietro: la faccia si vede anche da chi segue.
    m.modulo('mod_scudo_guerriero', 'forearm_l', 'socket_avambraccio_l')
    giro = {'gira': (0, 25, 0), 'perno': (-11, 19, 0)}
    for nome, alto, basso, largo in (('scudo_alto', 24, 22, 5), ('scudo', 22, 16, 9), ('scudo_basso', 16, 14, 5)):
        m.cubo('forearm_l', nome, (-11.5, basso, -largo / 2), (-10.5, alto, largo / 2), venato, ROSSO, campo, **giro)
    m.cubo('forearm_l', 'umbone', (-12.5, 17.5, -1.5), (-11.5, 20.5, 1.5), lastra, ACCIAIO, senza=('east',), **giro)
    m.cubo('forearm_l', 'imbracciatura', (-10.5, 18, -1), (-8.5, 20, 1), cuoio, PELLAME, senza=('west', 'east'), **giro)

    m.modulo('mod_bracciale_guerriero', 'forearm_r', 'socket_avambraccio_r')
    m.cubo('forearm_r', 'bracciale', (7, 17.5, -3), (10, 21.5, 3), lastra, ACCIAIO, borchie)

    m.modulo('mod_schiniere_guerriero', 'shin_l', 'socket_stinco_l')
    m.cubo('shin_l', 'schiniere', (-5, 4.5, -4.5), (0, 9.5, -2.5), lastra, ACCIAIO, spina, gira=(-3, 2, 0))
    m.cubo('shin_l', 'ginocchiera', (-4.5, 8, -5.5), (-0.5, 11, -3.5), lastra, ROSSO, filo_d_acciaio)

    m.modulo('mod_spada_ferro', 'arma_r', None)
    a, b, _ = PUGNO_R
    m.cubo('arma_r', 'impugnatura', (a - 0.5, b - 0.5, -2), (a + 0.5, b + 0.5, 3), cuoio, PELLAME, senza=('north', 'south'))
    m.cubo('arma_r', 'pomo', (a - 1, b - 1, 3), (a + 1, b + 1, 5), lastra, OTTONE + OTTONE[:1])
    m.cubo('arma_r', 'guardia', (a - 1, b - 2, -3), (a + 1, b + 2, -2), lastra, OTTONE + OTTONE[:1])
    m.cubo('arma_r', 'lama', (a - 0.5, b - 1, -16), (a + 0.5, b + 1, -3), liscio, ACCIAIO, filo_della_lama, senza=('south',))
    m.cubo('arma_r', 'punta', (a - 0.5, b - 0.5, -18), (a + 0.5, b + 0.5, -16), liscio, ACCIAIO, filo_della_lama, senza=('south',))
    return m


def stemma(lato, t, c):
    """Una banda rossa con l'orlo d'ottone."""
    if lato == 'south':
        t.rett(0, 0, t.w, 1, OTTONE[1])
        t.rett(0, t.h - 1, t.w, 1, OTTONE[0])


def fibbia(lato, t, c):
    if lato == 'north':
        t.punto(0, 1, OTTONE[1])
        t.punto(1, 1, OTTONE[1])


def filo_d_acciaio(lato, t, c):
    """Smalto rosso, e in basso il bordo d'acciaio."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, ACCIAIO[1])


def campo(lato, t, c):
    """La faccia dello scudo: il bordo di ferro, e una fascia chiara da cima a fondo."""
    if lato == 'west':
        m = t.w // 2
        t.rett(m - 1, 0, 3, t.h, PIUME[1])
        t.rett(m + 1, 0, 1, t.h, PIUME[2])
        t.rett(0, 0, 1, t.h, ACCIAIO[2])
        t.rett(t.w - 1, 0, 1, t.h, ACCIAIO[2])
    elif lato == 'east':
        for y in range(t.h):
            t.rett(0, y, t.w, 1, LEGNO[1 + y % 2])
    else:
        t.rett(0, 0, t.w, t.h, ACCIAIO[2])


def filo_della_lama(lato, t, c):
    """Sui due piatti lo sguscio in ombra e il filo chiaro."""
    if lato in ('east', 'west'):
        t.rett(0, 0, t.w, 1, c[1])
        t.rett(0, t.h - 1, t.w, 1, c[0])
    elif lato in ('up', 'down'):
        t.rett(0, 0, t.w, t.h, c[0])


# ---- l'arciere ---------------------------------------------------------------------------------------------------

def arciere():
    """Snello, di cuoio e verde: la faretra piena dietro la spalla destra, la sciarpa coi due capi sulla schiena, l'arco corto in mano."""
    m = Classe('classe_arciere')

    m.modulo('mod_faretra_arciere', 'torso', 'socket_busto')
    giro = {'gira': (0, 0, -14), 'perno': (4, 25, 6)}
    m.cubo('torso', 'faretra', (2.5, 21, 4.5), (5.5, 29, 7.5), cuoio, PELLAME, faretra, **giro)
    m.cubo('torso', 'faretra_bocca', (2, 28, 4), (6, 30, 8), cuoio, VERDE, orlo_cucito, **giro)
    for i, (x, z, alta) in enumerate(((2.5, 4.5, 4), (4.5, 5, 5), (3, 6.5, 5), (4.5, 6.5, 3))):
        m.cubo('torso', f'piuma_{i + 1}', (x, 30, z), (x + 1, 30 + alta, z + 1), liscio, PIUME, penna, senza=('down',), **giro)
    m.cubo('torso', 'tracolla_davanti', (-1, 18.5, -5), (1, 29.5, -4), cuoio, PELLAME, fibbia_lunga, senza=('south',), gira=(0, 0, -38), perno=(0, 24, -4.5))
    m.cubo('torso', 'tracolla_dietro', (-1, 21, 3), (1, 29, 4), cuoio, PELLAME, senza=('north',), gira=(0, 0, -38), perno=(0, 24, 3.5))
    m.cubo('torso', 'tracolla_spalla', (4, 27.5, -4.5), (6, 28.5, 3.5), cuoio, PELLAME, senza=('down',))
    m.cubo('torso', 'sciarpa', (-3.5, 25.5, -5), (3.5, 28.5, 4), stoffa, VERDE, orlo_cucito, gira=(-3, 0, 0))
    m.cubo('torso', 'sciarpa_capo_1', (-4, 21, 4), (-2, 28, 5), stoffa, VERDE, orlo_cucito, gira=(0, 0, -6), perno=(-3, 28, 4.5))
    m.cubo('torso', 'sciarpa_capo_2', (-2.5, 23, 4), (-0.5, 28, 5), stoffa, VERDE, orlo_cucito, gira=(0, 0, 8), perno=(-1.5, 28, 4.5))

    m.modulo('mod_spallaccio_arciere', 'upper_arm_l', 'socket_braccio_l')
    m.cubo('upper_arm_l', 'spallaccio', (-10.5, 25.5, -3), (-7.5, 28.5, 3), cuoio, PELLAME, orlo_cucito, gira=(0, 0, 10), perno=(-7, 27, 0))

    m.modulo('mod_bracciale_arciere', 'forearm_l', 'socket_avambraccio_l')
    m.cubo('forearm_l', 'parabraccio', (-10, 17.5, -3), (-7, 21.5, 3), cuoio, PELLAME, lacci)

    # Le due metà non sono uguali: quella di sotto è più corta, perché a terra, in scivolata, non entri nel pavimento.
    m.modulo('mod_arco_corto', 'arma_l', None)
    a, b, _ = PUGNO_L
    m.cubo('arma_l', 'impugnatura', (a - 0.5, b - 0.5, -2), (a + 0.5, b + 0.5, 2), cuoio, PELLAME, senza=('north', 'south'))
    arco(m, a, b)
    return m


def arco(m, a, b):
    """I flettenti sono spezzate nel piano y-z dell'arma; la corda va da una punta all'altra, dalla parte del braccio."""
    capi = []
    for verso, tratti in ((-1, ((5, 12), (5, 38), (2, 5))), (1, ((4, 14), (3, 42), (1, 5)))):
        y, z = b, 2.0 * verso
        for i, (lungo, g) in enumerate(tratti):
            nome = f'flettente_{"alto" if verso < 0 else "basso"}_{i + 1}'
            # Si scrive dritto e si gira attorno al suo inizio, che sta sulla griglia di mezza unità.
            y, z = round(y * 2) / 2, round(z * 2) / 2
            z0, z1 = sorted((z, z + lungo * verso))
            m.cubo('arma_l', nome, (a - 0.5, y - 0.5, z0), (a + 0.5, y + 0.5, z1), venato, CORNO if i == 2 else LEGNO, gira=(g * (1 if verso < 0 else -1), 0, 0), perno=(a, y, z))
            y, z = y + lungo * math.sin(math.radians(g)), z + verso * lungo * math.cos(math.radians(g))
        capi.append((y, z))
    (ya, za), (yb, zb) = capi
    lunga, g = round(math.hypot(ya - yb, za - zb)), math.degrees(math.atan2(ya - yb, zb - za))
    yc, zc = round(ya + yb) / 2, round(za + zb) / 2
    z0 = zc - lunga / 2
    z0 = round(z0 * 2) / 2
    m.cubo('arma_l', 'corda', (a - 0.5, yc, z0), (a + 0.5, yc + 1, z0 + lunga), liscio, CORDA, gira=(g, 0, 0), perno=(a, yc, zc))


def faretra(lato, t, c):
    orlo_cucito(lato, t, c)
    if lato in FIANCHI:
        t.rett(0, 3, t.w, 1, VERDE[1])


def penna(lato, t, c):
    """L'asta, e in cima l'impennatura: una su due verde."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, 1, 1, LEGNO[1])
        t.punto(0, 1, VERDE[0])


def fibbia_lunga(lato, t, c):
    if lato == 'north':
        t.rett(0, 4, 2, 2, OTTONE[1])
        t.punto(0, 5, OTTONE[0])


def lacci(lato, t, c):
    orlo_cucito(lato, t, c)
    if lato == 'west':
        for y in range(t.h):
            t.punto(2 + y % 2, y, CORDA[1])


CLASSI = (guerriero, arciere)


# ---- le misure ---------------------------------------------------------------------------------------------------

BASTA = 0.30        # di un vestito o dei capelli, quanto resta in vista al meno, da davanti o da dietro


def pezzi(modello):
    """(osso, cubo) di un modello sulle ossa del corpo."""
    nomi, cubi, fuori = {g['uuid']: g['name'] for g in modello['groups']}, {e['uuid']: e for e in modello['elements']}, []

    def scendi(nodo):
        for figlio in nodo['children']:
            if isinstance(figlio, dict):
                scendi(figlio)
            elif cubi[figlio]['type'] == 'cube':
                fuori.append((nomi[nodo['uuid']], {'rotation': [0, 0, 0], **cubi[figlio]}))
    for nodo in modello['outliner']:
        scendi(nodo)
    return fuori


def leggi(nome):
    with open(os.path.join(CARTELLA, nome + '.bbmodel'), encoding='utf-8') as f:
        return pezzi(json.load(f))


def disegnabile(m):
    """L'equipaggiamento per `disegna`: solo i nomi dei cubi, senza la texture."""
    d = Modello.__new__(Modello)
    d.quadri, d.texture = [], None
    for osso, c in m.cubi:
        d.aggiungi({**c, 'name': 'equip ' + c['name']}, osso, m.padri[osso])
    return d


def controlla(m, base, abiti):
    guai, film = [], {}
    # Lo schiniere è uno, montato su tutti e due gli stinchi: qui c'è anche il destro.
    m.cubi += [('shin_r', {**c, 'from': [c['from'][0] + 5, *c['from'][1:]], 'to': [c['to'][0] + 5, *c['to'][1:]], 'origin': [c['origin'][0] + 5, *c['origin'][1:]]})
               for o, c in m.cubi if o == 'shin_l']
    animazioni = Animazioni(os.path.join(CARTELLA, 'base_animazioni.bbmodel'))
    for nome, (lunga, _) in animazioni.tutte.items():
        n = round(lunga * FPS)
        film[nome] = [m.posa(animazioni, nome, i / FPS) for i in range(0, n + 1, 1 if n < 40 else 2)]
    suoi, busto = m.cubi, ('torso', 'pelvis')
    print(f'\n{m.nome}: {len(suoi)} cubi, {triangoli(m)} triangoli:', ', '.join(f'{f} {2 * sum(v["texture"] is not None for c in d[3] for v in c["faces"].values())}' for f, d in m.moduli.items()))

    fermo = [v for o, _, otto in m.vertici({o: {'rotation': g} for o, g in m.giro_arma.items()}) if not o.startswith('arma') for v in otto]
    print('     a riposo, senza le armi: largo {:.2f} m, dal petto alla schiena {:.2f} m'.format(*((max(v[i] for v in fermo) - min(v[i] for v in fermo)) * 0.75 / 16 for i in (0, 2))))

    def entra(ossa, dove, altri, clip, margine=0.35):
        """In quali clip un cubo dell'equipaggiamento sulle ossa `ossa` entra nei cubi `altri` delle ossa `dove`."""
        fuori = {}
        for osso in ossa:
            m.cubi = [(o, c) for o, c in suoi if o == osso] + [(o, c) for o, c in altri if o in dove]
            for nome in clip:
                for i, posa in enumerate(film[nome]):
                    quanti, chi = dentro(m, posa, osso, dove, 1, margine)
                    if quanti > fuori.get((osso, nome), (0,))[0]:
                        fuori[osso, nome] = quanti, i, chi
        m.cubi = suoi
        return fuori

    spalle = [o for o in ('upper_arm_l', 'upper_arm_r') if any(o == q for q, _ in suoi)]
    vestito = [v for nome in abiti for v in leggi(nome) if v[0] in busto]
    for (osso, nome), (quanti, i, chi) in entra(spalle, busto, base, film).items():
        guai.append(f'{nome}: lo spallaccio di {osso} entra nel busto al campione {i}, {quanti} punti in {", ".join(chi)}')
    for che, ossa, dove, altri, clip in (('spallacci nei vestiti del busto', spalle, busto, vestito, film), ('spallacci nella testa', spalle, ('head',), base, film),
                                         ('avambracci nel corpo', ('forearm_l', 'forearm_r'), (*busto, 'head', 'thigh_l', 'thigh_r'), base, ARMATE),
                                         ('armi nel corpo', ('arma_l', 'arma_r'), (*busto, 'head', 'thigh_l', 'thigh_r', 'shin_l', 'shin_r', 'upper_arm_l', 'upper_arm_r', 'forearm_l', 'forearm_r'), base, ARMATE),
                                         ('schiena nelle braccia', ('torso',), ('upper_arm_l', 'upper_arm_r', 'forearm_l', 'forearm_r', 'hand_l', 'hand_r'), base, ARMATE)):
        trovati = entra(ossa, dove, altri, clip)
        print(f'     {che}:', '; '.join(f'{n} {o} {q} punti al {i} ({", ".join(c)})' for (o, n), (q, i, c) in trovati.items()) or 'mai')

    # Dietro al bacino e sui fianchi non deve sporgere niente: lì la persona ha già visto un gradino di troppo.
    for osso, nome, otto in m.vertici({o: {'rotation': g} for o, g in m.giro_arma.items()}, lambda o: o in (*busto, 'thigh_l', 'thigh_r')):
        for x, y, z in otto:
            if y < 20.5 and (z > 3 or abs(x) > 5.5):
                guai.append(f'{nome} sporge dal bacino in ({x:.1f}, {y:.1f}, {z:.1f})')
    for nome, pose in film.items():
        bassi = [(min(v[1] for v in otto), i, c) for i, p in enumerate(pose) for _, c, otto in m.vertici(p, lambda o: nome in ARMATE or not o.startswith('arma'))]
        basso, i, chi = min(bassi)
        print(f'     {nome}: il punto più basso {basso:.1f} ({chi}, campione {i})')
        if basso < -0.5 and nome != 'death':
            guai.append(f'{nome}: {chi} sotto il pavimento di {-basso:.1f} unità al campione {i}')

    # Quanto resta in vista di ciò che la persona ha scelto, fermo, da davanti e da dietro.
    ossa = {**MODELLI['base'].ossa, **{o: (m.padri[o], m.perni[o]) for o in m.giro_arma}}
    matrici, addosso = animazioni.posa('idle', 0, ossa), disegnabile(m)
    for parte in PARTI:
        for scelta in di(parte):
            if not VESTITI[scelta]['model']:
                continue
            capi = figura(**{parte: scelta})
            segnato = Modello.__new__(Modello)
            segnato.quadri, segnato.texture = [('suo', *q[1:]) for q in capi[1][0].quadri], capi[1][0].texture
            resta = []
            for giro in (0, 180):
                prima, dopo = (disegna([capi[0], (segnato, {}), *altro], matrici, giro, 8, 200, 200, 5.0, colori=False)[0].count('suo') for altro in ([], [(addosso, {})]))
                resta.append(dopo / max(1, prima))
            print(f'     {scelta}: in vista il {resta[0]:.0%} davanti e il {resta[1]:.0%} dietro')
            if min(resta) < BASTA:
                guai.append(f'{scelta}: ne resta in vista solo il {min(resta):.0%}')
    return guai + sfarfallio(m, base)


def sfarfallio(m, base):
    """Facce dello stesso lato sullo stesso piano, fra l'equipaggiamento e il corpo, i vestiti o un altro suo pezzo; i cubi girati no."""
    guai, altri = [], [('base', c) for _, c in base] + [(v['model'], c) for v in VESTITI.values() if v['model'] for _, c in leggi(v['model'])]
    dritti = [(o, c) for o, c in m.cubi if not any(c['rotation']) and not o.startswith('arma')]
    for i, (_, c) in enumerate(dritti):
        for nome, d in altri + [(m.nome, e) for _, e in dritti[:i]]:
            if any(d['rotation']):
                continue
            for lato, asse, capo in (('west', 0, 'from'), ('east', 0, 'to'), ('down', 1, 'from'), ('up', 1, 'to'), ('north', 2, 'from'), ('south', 2, 'to')):
                if (c[capo][asse] == d[capo][asse] and c['faces'][lato]['texture'] is not None and d['faces'][lato]['texture'] is not None
                        and all(min(c['to'][k], d['to'][k]) > max(c['from'][k], d['from'][k]) for k in range(3) if k != asse)):
                    guai.append(f'{c["name"]} sfarfalla con {d["name"]} di {nome} ({lato})')
    return guai


if __name__ == '__main__':
    leggi_argomenti = argparse.ArgumentParser(description='Disegna l’equipaggiamento di guerriero e arciere.')
    leggi_argomenti.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    solo_misure, tutti = leggi_argomenti.parse_args().misure, []
    for fai in CLASSI:
        classe = fai()
        if solo_misure:
            tutti += [f'{classe.nome}, {g}' for g in controlla(classe, pezzi(BASE), [VESTITI[v]['model'] for v in di('top')])]
        else:
            classe.scrivi()
            print(classe.nome, 'scritto:', *classe.moduli)
    print(*tutti, sep='\n')
    sys.exit(bool(tutti))
