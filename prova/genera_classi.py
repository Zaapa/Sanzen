"""Disegna l'equipaggiamento delle due classi (SNZ-5): guerriero e arciere, da montare sul corpo base.

Ogni pezzo è un modulo, `mod_<pezzo>_<classe>.bbmodel`, con l'origine sul suo socket; i pezzi di una classe dividono una texture sola,
`classe_<nome>.png`. Qui si scrivono nelle unità del corpo, addosso, sopra ogni vestito di SNZ-120: capelli, vestiti e tinte restano quelli scelti.
Dopo: strumenti/verifica_modelli --correggi. `--misure` controlla senza scrivere: in ogni animazione del corpo base le spalle fuori dal
busto, niente dietro al bacino né sui fianchi, niente sotto il pavimento, e quanto resta in vista di vestiti e capelli.

    python prova/genera_classi.py [--misure [--abiti CARTELLA]]
"""
import argparse
import json
import math
import os
import sys

from creature import CARTELLA, FPS, PADRI, Creatura, dentro, gira, matrice, meno, piu, triangoli
import compenetrati
from compenetrati import OGNI, cerca, monconi
from foglio_vestiti import MODELLI, PARTI, VESTITI, Animazioni, Modello, attorno, di, disegna, figura, per
from genera_ambienti import T, Toppa, scrivi_png
from genera_vestiti import BASE, CUOIO, FIANCHI, cuoio, insieme, orlo_cucito, stoffa, toni

ACCIAIO = toni('ferro chiaro', 3, 2, 1, 0)
ROSSO = [*reversed(T['tenda rossa']), T['fiori rossi'][0]]
VERDE = [*reversed(T['tenda verde']), T['tegole verdi'][0]]
PELLAME = toni('cuoio', 2, 1, 0, 0)
CUOIO_CHIARO = [T['lino'][2], T['lino'][1], T['lino'][0], T['lino'][0]]
LEGNO = toni('legno', 3, 2, 1, 0)
CORNO = toni('legno scuro', 2, 1, 0, 0)
OTTONE = T['oro']
PIUME = [T['fiori bianchi'][2], T['fiori bianchi'][1], T['fiori bianchi'][0], T['roccia'][2]]
CORDA = [T['lino'][2], T['lino'][1], T['lino'][0], T['lino'][0]]

# Dove si impugna un'arma, dal corpo a riposo: il punto, e i gradi del suo marcatore. L'arma è disegnata dritta, con la punta verso −Z.
PUGNO_R, PUGNO_L = (6.5, 14.5, 0), (-6.5, 14.5, 0)
FODERO, LAMA_GIU = (-5.25, 18.5, -2.5), (0, -0.5, 1)       # la bocca del fodero, al fianco sinistro, e verso dove scende la lama
SPADA, ARCO = (0, -9.5, 0), (-28, 20, 60)
# Lo scudo del guerriero nell'avambraccio sinistro (SNZ-191): da dove a dove lungo il braccio, quanto è spostato avanti, quanto è largo, e di
# quanto sono più strette le due assi di cima e di fondo. La cima resta a 24 come quella dello scudo piccolo: più su, a riposo e camminando,
# entra nello spallaccio; così passa oltre la mano di 3 unità. L'avambraccio passa per il mezzo (la persona, 16/12): spostato avanti di una sola
# unità; nella scivolata, con la mano a terra, la metà di dietro va sotto il pavimento (vedi --misure).
SCUDO_Y, SCUDO_Z, SCUDO_LARGO, SCUDO_SMUSSO = (10.0, 24.0), -1.0, 17.0, 3.0
# Di quanti gradi è girato verso dietro, attorno all'avambraccio. A riposo lo scudo sta dritto e parallelo al fianco, staccato di 3,5 unità
# dall'avambraccio (la persona, 16/12): più vicino, camminando, lo spallaccio ci entra.
SCUDO_GIRO = 0
# Riposto, sulla schiena: dove sta il centro della tavola, nelle unità del corpo. Largo quasi il doppio del busto, non trova un posto dove
# braccia, gambe e capelli non lo attraversino mai (SNZ-191): sta appoggiato alla corazza come quello piccolo, perché più fuori i capelli che ci
# cadono sopra si alzano troppo. Alto fra le scapole, con la cima sotto la nuca (la persona, 16/12): più su la testa, chinandosi indietro da
# accovacciati, ci entra. È capovolto, come prima.
SCUDO_RIPOSTO = (0.0, 19.5, 3.5)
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
        super().__init__(nome, {**perni, 'fodero': (0, 0, 0), **{o: a[1] for o, a in armi.items()}}, lato=64, padri={**padri, 'fodero': 'pelvis'})
        self.giro_arma = {o: a[2] for o, a in armi.items()}
        self.moduli, self.aperto = {}, None    # file -> (osso, punto del socket, socket, cubi)
        self.fili = {}                         # file -> (osso, dove dal pugno, gradi attorno a x, quanto è spesso)
        self.esterne = {}                      # cubo -> le facce da cui niente deve spuntare
        self.riposte = {}                      # file -> (osso, matrice): dove sta riposto, nelle unità del corpo
        self.parti = {}                        # file -> [(gruppo, padre, perno, cubi)]: le parti che il gioco muove, sotto `pezzo`

    def modulo(self, file, osso, socket):
        punto = self.perni[osso] if socket is None else next(e['position'] for e in BASE['elements'] if e['name'] == socket)
        self.moduli[file], self.aperto = (osso, tuple(punto), socket, []), file

    def cubo(self, osso, nome, da, a, *resto, fuori=None, **altro):
        """`fuori`: le facce da cui niente deve spuntare; se non si dice, quella sottile, dalla parte lontana dall'osso."""
        super().cubo(osso, nome, da, a, *resto, **altro)
        self.moduli[self.aperto][3].append(self.cubi[-1][1])
        if fuori is None:
            mezzo = [(u + v) / 2 - p for u, v, p in zip(da, a, (self.perni[osso][0], 0, 0))]
            asse = min((0, 2), key=lambda i: (a[i] - da[i], -abs(mezzo[i])))
            fuori = ({0: ('west', 'east'), 2: ('north', 'south')}[asse][mezzo[asse] > 0],)
        self.esterne['equip ' + nome] = fuori

    def filo(self, osso, nome, centro, lungo, gradi, spesso, materia, colori):
        """Un filo più sottile di un texel. Nel file è largo un'unità, dritto e centrato sull'origine, perché i lati sono interi: a
        stringerlo, girarlo e metterlo a posto è la scena, coi numeri di `fili`."""
        self.cubo(osso, nome, (-0.5, -0.5, -lungo / 2), (0.5, 0.5, lungo / 2), materia, colori, fuori=('west', 'east', 'up', 'down'))
        self.moduli[self.aperto] = (osso, (0, 0, 0), None, self.moduli[self.aperto][3])
        x, y, z = centro
        self.cubi[-1] = osso, {**self.cubi[-1][1], 'from': [x - spesso / 2, y - spesso / 2, z - lungo / 2], 'to': [x + spesso / 2, y + spesso / 2, z + lungo / 2],
                               'origin': list(centro), 'rotation': [gradi, 0, 0]}
        self.fili[self.aperto] = osso, tuple(u - v for u, v in zip(centro, self.perni[osso])), gradi, spesso

    def riponi(self, file, osso, dove, avanti, alto, scala=(1, 1, 1), perno=(0, 0, 0), raddrizza=0):
        """Fuori dal combattimento il pezzo sta su `osso`: il suo punto `perno` in `dove`, il suo −Z verso `avanti` e il suo Y verso `alto`.
        `raddrizza` disfa i gradi attorno a Y con cui è disegnato."""
        z = unitario([-v for v in avanti])
        y = unitario([a - sum(p * q for p, q in zip(alto, z)) * b for a, b in zip(alto, z)])
        x = (y[1] * z[2] - y[2] * z[1], y[2] * z[0] - y[0] * z[2], y[0] * z[1] - y[1] * z[0])
        giro = per([[*(c[i] * s for c, s in zip((x, y, z), scala)), 0] for i in range(3)], attorno((0, raddrizza, 0), (0, 0, 0)))
        self.riposte[file] = osso, [[*giro[i][:3], dove[i] - sum(a * b for a, b in zip(giro[i], perno))] for i in range(3)]

    def scena(self):
        """Le righe per la scena della classe: dove sta ogni pezzo riposto, sul suo osso e in metri."""
        for file, (osso, m) in self.riposte.items():
            base = [round(v, 6) + 0.0 for riga in m for v in riga[:3]]
            posto = [round((riga[3] - p) / 16, 6) + 0.0 for riga, p in zip(m, self.perni[osso])]
            print(f'{file} su {osso}: transform = Transform3D({", ".join(f"{v:g}" for v in base + posto)})')

    def scrivi(self, cartella=CARTELLA):
        scrivi_png(os.path.join(cartella, self.nome + '.png'), self.stendi())
        for file, (osso, punto, _, cubi) in self.moduli.items():
            def qui(v):
                return [round(a - b, 3) + 0.0 for a, b in zip(v, punto)]
            gruppo, immagine = self.uuid('gruppo ' + file), self.nome + '.png'
            gruppi, nodi = [('pezzo', gruppo, [0, 0, 0])], {'pezzo': {'children': [], 'uuid': gruppo}}
            parte_di = {c: nome for nome, _, _, suoi in self.parti.get(file, []) for c in suoi}
            for nome, padre, perno, _ in self.parti.get(file, []):
                uuid = self.uuid(f'gruppo {file} {nome}')
                gruppi.append((nome, uuid, qui(perno)))
                nodi[nome] = {'children': [], 'uuid': uuid}
            for c in cubi:
                nodi[parte_di.get(c['name'], 'pezzo')]['children'].append(c['uuid'])
            for nome, padre, _, _ in self.parti.get(file, []):    # dopo i cubi: ogni gruppo coi suoi, poi i figli
                nodi[padre]['children'].append(nodi[nome])
            modello = {
                'ai_agents': 'claude-code', 'ai_used': True, 'animations': [],
                'elements': [{**c, 'from': qui(c['from']), 'to': qui(c['to']), 'origin': qui(c['origin'])} for c in cubi],
                'groups': [{'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'name': nome, 'origin': origine, 'rotation': [0, 0, 0],
                            'uuid': uuid, 'visibility': True} for nome, uuid, origine in gruppi],
                'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': file,
                'outliner': [nodi['pezzo']], 'resolution': {'height': self.lato, 'width': self.lato},
                'textures': [{'folder': '', 'height': self.lato, 'id': '0', 'internal': True, 'name': immagine, 'relative_path': immagine,
                              'render_mode': 'default', 'saved': True, 'uuid': self.uuid(immagine), 'uv_height': self.lato, 'uv_width': self.lato,
                              'visible': True, 'width': self.lato, 'wrap_mode': 'limited'}]}
            with open(os.path.join(cartella, file + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
                f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))

    def posa(self, animazioni, nome, tempo):
        tracce = animazioni.tutte[nome][1]
        posa = {o: {c: tuple(animazioni.valore(tracce.get((o, c)), tempo)) for c in ('rotation', 'position')} for o in PADRI}
        return {**posa, **{o: {'rotation': g} for o, g in self.giro_arma.items()}}


def unitario(v):
    lungo = math.sqrt(sum(a * a for a in v))
    return [a / lungo for a in v]


# ---- il guerriero ------------------------------------------------------------------------------------------------

def guerriero():
    """Largo di spalle: spallacci d'acciaio a due lame, la seconda smaltata di rosso; mezza corazza, scudo tondo rosso e spada."""
    m = Classe('classe_guerriero')

    m.modulo('mod_corazza_guerriero', 'torso', 'socket_busto')
    # Davanti l'acciaio finisce sotto il mento (y 24), e il collare c'è solo dietro: più su si vedeva in mezzo alle barbe (SNZ-153).
    m.cubo('torso', 'piastra_davanti', (-4, 21, -5), (4, 24, -2), lastra, ACCIAIO, insieme(spina, borchie), senza=('south',))
    m.cubo('torso', 'piastra_dietro', (-3.5, 21.5, 0), (3.5, 25.5, 3), lastra, ACCIAIO, insieme(borchie, stemma), senza=('north',))
    collare(m, 'gorgiera', lastra, ACCIAIO, borchie, davanti=False)

    for lato, segno in (('l', 1), ('r', -1)):
        def x(a, b):
            return (a, b) if segno > 0 else (-b, -a)
        fuori = 'west' if segno > 0 else 'east'
        m.modulo('mod_spallaccio_guerriero_' + lato, 'upper_arm_' + lato, 'socket_braccio_' + lato)
        for nome, da, a, alto, basso, fondo, colori, gradi in (
                ('lama_alta', -11.5, -7.5, 28.5, 25.5, 4, ACCIAIO, 17), ('lama_bassa', -11, -8, 26.5, 24.5, 3.5, ROSSO, 17)):
            x0, x1 = x(da, a)
            m.cubo('upper_arm_' + lato, f'{nome}_{lato}', (x0, basso, -fondo), (x1, alto, fondo), lastra, colori, filo_d_acciaio if colori is ROSSO else borchie,
                   gira=(0, 0, gradi * segno), perno=(-7.5 * segno, 27, 0), fuori=(fuori, 'north', 'south', 'up'))

    # Lo scudo sta fuori dall'avambraccio, girato un poco verso dietro: la faccia si vede anche da chi segue. È grande (SNZ-191): alto 14
    # unità lungo l'avambraccio e largo 17 (66 per 80 cm), con l'avambraccio in mezzo.
    m.modulo('mod_scudo_guerriero', 'forearm_l', 'socket_avambraccio_l')
    giro = {'gira': (0, SCUDO_GIRO, 0), 'perno': (-12, 19, 0)}
    (basso, alto), z, largo, smusso = SCUDO_Y, SCUDO_Z, SCUDO_LARGO, SCUDO_SMUSSO
    for nome, cima, fondo, w in (('scudo_alto', alto, alto - 2, largo - 2 * smusso), ('scudo', alto - 2, basso + 2, largo), ('scudo_basso', basso + 2, basso, largo - 2 * smusso)):
        m.cubo('forearm_l', nome, (-12.5, fondo, z - w / 2), (-11.5, cima, z + w / 2), venato, ROSSO, campo, **giro)
    mezzo = (basso + alto) / 2
    m.cubo('forearm_l', 'umbone', (-13.5, mezzo - 1.5, z - 1.5), (-12.5, mezzo + 1.5, z + 1.5), lastra, ACCIAIO, senza=('east',), **giro)
    # Il centro della tavola, girata come nel modello e nelle coordinate del modulo: è il punto che si mette sulla schiena.
    perno, punto = giro['perno'], m.moduli['mod_scudo_guerriero'][1]
    tavola = meno(piu(perno, gira(matrice(giro['gira']), meno((-12.0, mezzo, z), perno))), punto)
    # La cinghia, sopra la campana della manica larga (wrap_coat), che finisce a 20.
    m.cubo('forearm_l', 'imbracciatura', (-11.5, 20.5, -1), (-8.5, 22.5, 1), cuoio, PELLAME, senza=('west', 'east'), **giro)

    m.modulo('mod_bracciale_guerriero', 'forearm_r', 'socket_avambraccio_r')
    m.cubo('forearm_r', 'bracciale', (7, 17.5, -3), (10, 19.5, 3), lastra, ACCIAIO, borchie)

    m.modulo('mod_schiniere_guerriero', 'shin_l', 'socket_stinco_l')
    m.cubo('shin_l', 'schiniere', (-5, 6.5, -4), (0, 8.5, -2), lastra, ACCIAIO, spina, gira=(0, 2, 0), perno=(-2.5, 8.5, -3.5))
    m.cubo('shin_l', 'ginocchiera', (-4.5, 8.5, -5), (-0.5, 11.5, -2), lastra, ROSSO, filo_d_acciaio, gira=(0, 2, 0), perno=(-2.5, 8.5, -3.5))

    m.modulo('mod_spada_ferro', 'arma_r', None)
    a, b, _ = PUGNO_R
    m.cubo('arma_r', 'impugnatura', (a - 0.5, b - 0.5, -2.5), (a + 0.5, b + 0.5, 1.5), cuoio, PELLAME, senza=('north', 'south'))
    m.cubo('arma_r', 'pomo', (a - 0.5, b - 1, 1.5), (a + 0.5, b + 1, 2.5), lastra, OTTONE + OTTONE[:1])
    m.cubo('arma_r', 'guardia', (a - 1, b - 2, -3), (a + 1, b + 2, -2), lastra, OTTONE + OTTONE[:1])
    m.cubo('arma_r', 'lama', (a - 0.5, b - 1, -16), (a + 0.5, b + 1, -3), liscio, ACCIAIO, filo_della_lama, senza=('south',))
    m.cubo('arma_r', 'punta', (a - 0.5, b - 0.5, -18), (a + 0.5, b + 0.5, -16), liscio, ACCIAIO, filo_della_lama, senza=('south',))

    # Il fodero è largo due unità, e la scena lo stringe: la lama, larga una, ci sta dentro, e fra il fianco e il braccio c'è poco posto.
    m.modulo('mod_fodero_guerriero', 'fodero', None)
    m.cubo('fodero', 'fodero', (-1, -1.5, -13), (1, 1.5, -1), cuoio, PELLAME, None, fuori=('west', 'up', 'down'))
    m.cubo('fodero', 'fodero_bocca', (-1, -2, -1), (1, 2, 1), lastra, OTTONE + OTTONE[:1], fuori=('west', 'up', 'down'))
    m.cubo('fodero', 'fodero_puntale', (-1, -1, -14), (1, 1, -13), lastra, OTTONE + OTTONE[:1], fuori=('west', 'up', 'down'))
    m.riponi('mod_fodero_guerriero', 'pelvis', FODERO, LAMA_GIU, (0, 1, 0), (0.75, 1, 1))
    m.riponi('mod_spada_ferro', 'pelvis', FODERO, LAMA_GIU, (0, 1, 0), perno=(0, 0, -3))
    m.riponi('mod_scudo_guerriero', 'torso', SCUDO_RIPOSTO, (1, 0, 0), (0, -1, 0), perno=tavola, raddrizza=-SCUDO_GIRO)
    return m


def collare(m, nome, *come, davanti=True):
    """Un giro attorno al collo: copre i colletti e chiude in cima ciò che sta sul petto e sulla schiena. Dietro è più stretto e
    più basso: lì cadono i capelli, e muovendosi la testa ce li porta (SNZ-153). È girato di poco: così nessun suo piano è quello di un vestito."""
    giro = {'gira': (3, 0, 1.5), 'perno': (0, 26.5, -0.5)}
    if davanti:
        m.cubo('torso', nome, (-4.5, 24.5, -5.5), (4.5, 27.5, -0.5), *come, fuori=('north',), **giro)
    m.cubo('torso', nome + '_dietro', (-4, 24.5, -1), (4, 26.5, 3), *come, senza=('north',), fuori=('south',), **giro)


def stemma(lato, t, c):
    """In mezzo alla schiena una banda di smalto rosso, orlata d'ottone."""
    if lato == 'south':
        t.rett(1, 0, t.w - 2, t.h, OTTONE[0])
        t.rett(2, 0, t.w - 4, t.h, ROSSO[1])
        t.rett(2, t.h - 1, t.w - 4, 1, ROSSO[2])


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
    # Appoggiata alla schiena, dove arrivano i vestiti (z 2,5), e sottile (SNZ-153): i capelli lunghi le cadono sopra. Inclinata quanto serve
    # perché le penne escano oltre i capelli fermi sulla testa, la bocca stia sotto di loro e il gomito, correndo, quasi non la tocchi.
    giro = {'gira': (0, 0, -37), 'perno': (3, 25.5, 1.5)}
    m.cubo('torso', 'faretra_bocca', (3, 24.5, 1.5), (6, 25.5, 4.5), cuoio, CUOIO_CHIARO, fuori=('south',), **giro)
    m.cubo('torso', 'faretra', (3, 21.5, 1.5), (6, 24.5, 4.5), cuoio, PELLAME, faretra, fuori=('south',), **giro)
    m.cubo('torso', 'faretra_fondo', (3.5, 20.5, 2), (5.5, 21.5, 4), cuoio, PELLAME, fuori=('south',), **giro)
    for i, (x, z, alta) in enumerate(((4, 2.5, 3), (4, 3.5, 1), (5, 3.5, 5))):
        m.cubo('torso', f'piuma_{i + 1}', (x, 25.5, z), (x + 1, 25.5 + alta, z + 1), liscio, PIUME, penna, senza=('down',), fuori=('south',), **giro)
    # La tracolla scende a gradini dalla spalla destra al fianco sinistro, davanti e dietro, e sul fianco gira tutt'intorno.
    storto = {'gira': (0, 1.5, 0), 'perno': (0, 22, -0.5)}     # di poco, come il collare
    for i, x in enumerate((1.5, -0.5, -2.5, -4.5)):
        m.cubo('torso', f'tracolla_davanti_{i + 1}', (x, 25 - i, -5), (x + 2, 27 - i, -3), cuoio, PELLAME, fibbia_lunga if i == 2 else None, senza=('south',), fuori=('north',), **storto)
        m.cubo('torso', f'tracolla_dietro_{i + 1}', (x, 24.5 - i, 1), (x + 2, 26.5 - i, 3), cuoio, PELLAME, senza=('north',), fuori=('south',), **storto)
    # Inclinata di un soffio: accovacciati non sta sul piano della falda della tunica.
    m.cubo('torso', 'tracolla_fianco', (-5.5, 21, -4.5), (-4.5, 23, 3.5), cuoio, PELLAME, fuori=('west', 'north', 'south'), gira=(0, 1.5, 2), perno=(0, 22, -0.5))
    collare(m, 'sciarpa', stoffa, VERDE, orlo_cucito)

    m.modulo('mod_spallaccio_arciere', 'upper_arm_l', 'socket_braccio_l')
    m.cubo('upper_arm_l', 'spallaccio', (-10.5, 25.5, -3), (-7.5, 28.5, 3), cuoio, PELLAME, orlo_cucito, gira=(0, 0, 10), perno=(-7.5, 27, 0),
           fuori=('west', 'north', 'south', 'up'))

    m.modulo('mod_bracciale_arciere', 'forearm_l', 'socket_avambraccio_l')
    m.cubo('forearm_l', 'parabraccio', (-10, 17.5, -3), (-7, 20.5, 3), cuoio, PELLAME, lacci)

    # Le due metà non sono uguali: quella di sotto è più corta, perché a terra, in scivolata, non entri nel pavimento.
    m.modulo('mod_arco_corto', 'arma_l', None)
    a, b, _ = PUGNO_L
    m.cubo('arma_l', 'impugnatura', (a - 0.5, b - 0.5, -2), (a + 0.5, b + 0.5, 2), cuoio, PELLAME, capi_di_cuoio, senza=('north', 'south'))
    (ya, za), (yb, zb) = flettenti(m, a, b)
    m.parti['mod_arco_corto'] = [(nome, padre, (a, b + y, z), cubi) for nome, padre, y, z, cubi in PARTI_ARCO]
    m.riponi('mod_arco_corto', 'torso', (-2, 19.5, 3.5), (-1, 1, 0), (1, 1, 0))
    guai = spazi_arco(m.moduli['mod_arco_corto'][3]) + toni_diversi(m.moduli['mod_arco_corto'][3], m.toppe)
    assert not guai, 'l’arco ha degli spazi fra un tratto e l’altro:\n' + '\n'.join(guai)
    for primo, secondo in ((PIEGA_ARCO, 0), (0, PIEGA_ARCO), (PIEGA_ARCO, PIEGA_ARCO)):
        piegato = piega_arco(m.moduli['mod_arco_corto'][3], m.parti['mod_arco_corto'], primo, secondo)
        guai = spazi_arco(piegato, TOLLERANZA_PIEGA) + toni_diversi(piegato, m.toppe)
        assert not guai, f'l’arco piegato di {primo}° e {secondo}° si apre alle giunte:\n' + '\n'.join(guai)
    m.modulo('mod_corda_arco', 'arma_l', None)
    m.filo('arma_l', 'corda', (a, (ya + yb) / 2, (za + zb) / 2), round(math.hypot(ya - yb, za - zb)), math.degrees(math.atan2(ya - yb, zb - za)), 0.25, liscio, CORDA)
    return m


# I tratti dei due flettenti (SNZ-160), da fuori in giù dall'impugnatura: ognuno sta su una retta che passa per un punto (avanti, su) della griglia
# di mezza unità, misurato dal capo dell'impugnatura e dalla sua linea di mezzo, e gira di `gradi` attorno a quel punto; il tratto sta fra `da` e `a`,
# lungo la retta, e il suo lato è intero. Ogni tratto sporge oltre il vicino di metà tangente della metà della piega, così alla piega il legno
# è continuo e non resta un cuneo vuoto dal lato di fuori. Le rette sono state cercate, con gli angoli al decimo di grado, perché i capi cadessero
# sulla griglia e la sagoma restasse entro mezza unità da quella di prima (6 + 6 + 3 sopra, 5 + 4 + 2 sotto, a 12°, 36°, 0° e 14°, 42°, 0°).
# `spazi_arco` ricontrolla la tabella a ogni scrittura.
TRATTI_ARCO = {'alto': ((9.4, 9.0, 1.5, -9.5, -2.5), (38.6, 5.0, 0.0, 1.5, 7.5), (-0.3, 15.5, 4.5, -5.0, -2.0)),
               'basso': ((12.0, 16.5, 3.5, -17.0, -12.0), (39.2, 1.0, -2.0, 4.5, 9.5), (0.7, 21.0, 4.0, -13.0, -11.0))}
# Le parti che il gioco piega quando si carica la freccia (SNZ-163): l'impugnatura sta ferma in `pezzo`, e ogni flettente è due gruppi, il
# secondo figlio del primo, così la curva cresce verso la punta. Il perno di ognuno (su, avanti dal pugno, sulla griglia di mezza unità) è
# sul dorso della giunta, il lato verso il bersaglio (−Y): piegando verso chi tira (+Y) lì la giunta resta chiusa, e dal lato della corda i
# tratti entrano l'uno nell'altro. A riposo i gruppi non girano, e l'arco è quello di prima vertice per vertice. Piegati di `PIEGA_ARCO`
# gradi ciascuno (`piega_arco`), `spazi_arco` ricontrolla le giunte con `TOLLERANZA_PIEGA`.
PARTI_ARCO = (('flesso_alto_1', 'pezzo', -0.5, -2, ('flettente_alto_1',)),
              ('flesso_alto_2', 'flesso_alto_1', 0.5, -8.5, ('flettente_alto_2', 'flettente_alto_3')),
              ('flesso_basso_1', 'pezzo', -0.5, 2, ('flettente_basso_1',)),
              ('flesso_basso_2', 'flesso_basso_1', 0.5, 7, ('flettente_basso_2', 'flettente_basso_3')))
VENE = (1, 1, 2, 1, 0, 1, 2, 1, 1, 0, 1, 1, 2, 1)     # i toni del legno lungo il flettente: ogni texel ha il suo, dall'impugnatura in fuori


def vena(inizio, lungo, verso, primo=None):
    """Le vene di un tratto: il tono di ogni texel dipende da dov'è sul flettente intero, così le vene passano da un tratto all'altro. Il primo texel
    è quello che il tratto condivide col precedente: lì i due si sovrappongono sugli stessi piani dei fianchi, e per non sfarfallare devono avere lo
    stesso tono. Se il precedente è di un altro materiale, i fianchi di quel texel prendono i colori `primo`."""
    def dipingi(lato, t, c):
        if lato not in ('west', 'east', 'up', 'down'):
            return
        for p in range(lungo):
            k = lungo - 1 - p if lato in ('east', 'down') else p           # il texel sulla z del cubo, dalla più bassa
            i = k if verso > 0 else lungo - 1 - k                           # e sul flettente, dall'impugnatura in fuori
            colori = primo if primo and i == 0 and lato in ('west', 'east') else c
            tono = colori[VENE[(inizio + i) % len(VENE)]]
            t.punto(p, 0, tono) if lato in ('west', 'east') else t.punto(0, p, tono)
    return dipingi


def capi_di_cuoio(lato, t, c):
    """I due texel di capo dei fianchi dell'impugnatura hanno un tono solo: lì i flettenti la coprono sugli stessi piani, e il loro primo texel ha lo stesso."""
    if lato in ('west', 'east'):
        t.punto(0, 0, c[1])
        t.punto(t.w - 1, 0, c[1])


def flettenti(m, a, b):
    """Spezzate nel piano y-z dell'arma, coi tratti raccordati. Dà le due punte, dove si lega la corda."""
    capi = []
    for lato, verso in (('alto', -1), ('basso', 1)):
        inizio = 0
        for i, (gradi, avanti, su, da, fino) in enumerate(TRATTI_ARCO[lato]):
            z, lungo = verso * (2 + avanti), int(fino - da)
            # il perno è sulla retta del tratto; il cubo, largo uno, ci sta centrato e va da `da` a `fino` lungo la retta
            z0, z1 = (z - fino, z - da) if verso < 0 else (z + da, z + fino)
            m.cubo('arma_l', f'flettente_{lato}_{i + 1}', (a - 0.5, b + su - 0.5, z0), (a + 0.5, b + su + 0.5, z1), liscio, CORNO if i == 2 else LEGNO,
                   vena(inizio, lungo, verso, (PELLAME[1],) * 3 if i == 0 else LEGNO if i == 2 else None), gira=(-gradi * verso, 0, 0), perno=(a, b + su, z), fuori=('west', 'east', 'up', 'down'))
            inizio += lungo - 1
        # la punta vera è il capo del corno, sulla sua retta: la corda parte da un'unità prima
        dentro = fino - 1
        capi.append((b + su + dentro * math.sin(math.radians(gradi)), z + verso * dentro * math.cos(math.radians(gradi))))
    return capi


TOLLERANZA_ARCO = 0.0625    # quanto un angolo di un tratto può stare fuori dal tratto accanto: un sedicesimo di unità, tre millimetri
PIEGA_ARCO = 15             # i gradi di ogni parte a corda tutta tesa, al più: il gioco non va oltre
TOLLERANZA_PIEGA = 0.125    # piegato così, quanto un angolo può stare fuori dal tratto accanto: due sedicesimi, otto millimetri


def piega_arco(cubi, parti, primo, secondo):
    """I cubi dell'arco con le parti piegate verso chi tira: le `_1` di `primo` gradi, le `_2` di `secondo` in più. Sopra si gira attorno a +X,
    sotto attorno a −X. Tutto gira attorno a x, e un cubo girato due volte resta un cubo girato una volta attorno a un altro punto."""
    padre_di = {nome: (padre, perno) for nome, padre, perno, _ in parti}
    parte_di = {c: nome for nome, _, _, suoi in parti for c in suoi}
    fuori = []
    for c in cubi:
        (y, z), giro, nome = c['origin'][1:], c['rotation'][0], parte_di.get(c['name'], 'pezzo')
        while nome != 'pezzo':
            gradi = (primo if nome.endswith('_1') else secondo) * (1 if '_alto_' in nome else -1)
            padre, (_, py, pz) = padre_di[nome]
            r = math.radians(gradi)
            y, z = py + (y - py) * math.cos(r) - (z - pz) * math.sin(r), pz + (y - py) * math.sin(r) + (z - pz) * math.cos(r)
            giro, nome = giro + gradi, padre
        dy, dz = y - c['origin'][1], z - c['origin'][2]
        fuori.append({**c, 'from': [c['from'][0], c['from'][1] + dy, c['from'][2] + dz], 'to': [c['to'][0], c['to'][1] + dy, c['to'][2] + dz],
                      'origin': [c['origin'][0], y, z], 'rotation': [giro, 0, 0]})
    return fuori


def _fuori(c, p):
    """Quanto il punto (y, z) sta fuori dal cubo `c`, che sta girato attorno a x: nel piano y-z, dove sta tutto l'arco."""
    (_, y0, z0), (_, y1, z1), (_, oy, oz) = c['from'], c['to'], c['origin']
    r = math.radians(-(c.get('rotation') or (0, 0, 0))[0])
    y, z = p[0] - oy, p[1] - oz
    y, z = y * math.cos(r) - z * math.sin(r) + oy, y * math.sin(r) + z * math.cos(r) + oz
    return math.hypot(max(y0 - y, 0, y - y1), max(z0 - z, 0, z - z1))


def _testa(c, verso):
    """La faccia di un tratto da una parte (`verso` −1: la z più bassa): i due angoli e il mezzo, nel piano y-z del mondo."""
    (_, y0, z0), (_, y1, z1), (_, oy, oz) = c['from'], c['to'], c['origin']
    r = math.radians((c.get('rotation') or (0, 0, 0))[0])
    z = z0 if verso < 0 else z1
    return [(oy + (y - oy) * math.cos(r) - (z - oz) * math.sin(r), oz + (y - oy) * math.sin(r) + (z - oz) * math.cos(r)) for y in (y0, (y0 + y1) / 2, y1)]


def _tono_fianco(c, lato, p, toppe):
    """Il colore del fianco `lato` (west o east) del cubo `c` nel punto (y, z) del mondo, o None se il punto è fuori dal cubo."""
    (_, y0, z0), (_, y1, z1), (_, oy, oz) = c['from'], c['to'], c['origin']
    r = math.radians(-(c.get('rotation') or (0, 0, 0))[0])
    y, z = p[0] - oy, p[1] - oz
    y, z = y * math.cos(r) - z * math.sin(r) + oy, y * math.sin(r) + z * math.cos(r) + oz
    if not (y0 <= y <= y1 and z0 <= z <= z1):
        return None
    t = toppe[id(c['faces'][lato])]
    k = min(int(z - z0), t.w - 1)
    return t.p[0][k if lato == 'west' else t.w - 1 - k]


def toni_diversi(cubi, toppe):
    """Dove due tratti vicini si coprono, i loro fianchi (west, east) sono sullo stesso piano: lì i texel devono avere lo stesso colore, se no
    sfarfallano. Dà le righe dei guai."""
    toppe = {id(f): t for t, f in toppe}
    per_nome = {c['name']: c for c in cubi}
    guai = []
    for lato in ('alto', 'basso'):
        fila = [per_nome['impugnatura']] + [c for c in cubi if c['name'].startswith(f'flettente_{lato}_')]
        for a, b in zip(fila, fila[1:]):
            vicini = set()
            for passo_y in range(-40, 41):
                for passo_z in range(-60, 61):
                    p = ((a['from'][1] + a['to'][1]) / 2 + passo_y / 8, (a['from'][2] + a['to'][2]) / 2 + passo_z / 8)
                    for fianco in ('west', 'east'):
                        uno, due = _tono_fianco(a, fianco, p, toppe), _tono_fianco(b, fianco, p, toppe)
                        if uno is not None and due is not None and uno != due:
                            vicini.add(fianco)
            guai += [f'{a["name"]} / {b["name"]}: dove si coprono, il fianco {f} ha colori diversi (sfarfalla)' for f in sorted(vicini)]
    return guai


def spazi_arco(cubi, tolleranza=TOLLERANZA_ARCO):
    """Fra due tratti vicini dell'arco (l'impugnatura e i flettenti, in fila) niente spazi né gradini: le due facce che si guardano, angoli e
    mezzo, stanno dentro il tratto accanto, o fuori di non più di `tolleranza`. Dà le righe dei guai."""
    per_nome = {c['name']: c for c in cubi}
    guai = []
    for lato in ('alto', 'basso'):
        fila = [per_nome['impugnatura']] + [c for c in cubi if c['name'].startswith(f'flettente_{lato}_')]
        for a, b in zip(fila, fila[1:]):
            for uno, altro in ((a, b), (b, a)):
                teste = [_testa(uno, verso) for verso in (-1, 1)]
                # la faccia che guarda l'altro tratto: quella più vicina al suo mezzo
                mezzo = _testa(altro, -1)[1], _testa(altro, 1)[1]
                faccia = min((t for t in teste), key=lambda t: min(math.dist(t[1], q) for q in mezzo))
                for punto, dove in zip(faccia, ('sotto', 'in mezzo', 'sopra')):
                    fuori = _fuori(altro, punto)
                    if fuori > tolleranza:
                        guai.append(f'{uno["name"]} -> {altro["name"]}: la faccia {dove} sta a {fuori:.2f} unità dal tratto accanto')
    return guai


def faretra(lato, t, c):
    orlo_cucito(lato, t, c)
    if lato in FIANCHI:
        t.rett(0, 1, t.w, 1, OTTONE[1])


def penna(lato, t, c):
    """L'asta, e in cima l'impennatura: una su due verde."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, 1, 1, LEGNO[1])
        t.punto(0, 1, VERDE[0])


def fibbia_lunga(lato, t, c):
    if lato == 'north':
        t.rett(0, 0, 2, 2, OTTONE[1])
        t.punto(0, 1, OTTONE[0])


def lacci(lato, t, c):
    orlo_cucito(lato, t, c)
    if lato == 'west':
        for y in range(t.h):
            t.punto(2 + y % 2, y, CORDA[1])


CLASSI = (guerriero, arciere)


# ---- le misure ---------------------------------------------------------------------------------------------------

PASSAGGIO = 1.0     # quanto un pezzo può entrare in un altro per un istante, mentre ci si muove con l'arma in mano: 4,7 cm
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
    with open(os.path.join(compenetrati.abiti(), nome + '.bbmodel'), encoding='utf-8') as f:
        return pezzi(json.load(f))


def disegnabile(m):
    """L'equipaggiamento per `disegna`: solo i nomi dei cubi, senza la texture."""
    d = Modello.__new__(Modello)
    d.quadri, d.bordi, d.texture = [], [], None
    for osso, c in m.cubi:
        d.aggiungi({**c, 'name': 'equip ' + c['name']}, osso, m.padri[osso])
    return d


# I cubi delle ciocche con le ossa loro: nel gioco cadono sopra la faretra (ARCHITETTURA §7.4), e qui le molle non ci sono.
CADONO = {c['name'] for v in di('hair') if VESTITI[v]['model'] for osso, c in leggi(VESTITI[v]['model']) if osso.startswith('hair_')}


def controlla(m, base, abiti):
    guai, film = [], {}
    # Lo schiniere è uno, montato su tutti e due gli stinchi: qui c'è anche il destro.
    m.esterne.update({n + '_r': v for n, v in m.esterne.items() if n in ('equip schiniere', 'equip ginocchiera')})
    m.cubi += [('shin_r', {**c, 'name': c['name'] + '_r', 'from': [c['from'][0] + 5, *c['from'][1:]], 'to': [c['to'][0] + 5, *c['to'][1:]], 'origin': [c['origin'][0] + 5, *c['origin'][1:]]})
               for o, c in m.cubi if o == 'shin_l']
    animazioni = Animazioni(os.path.join(CARTELLA, 'base_animazioni.bbmodel'))
    for nome, (lunga, _) in animazioni.tutte.items():
        n = round(lunga * FPS)
        film[nome] = [m.posa(animazioni, nome, i / FPS) for i in range(0, n + 1, 1 if n < 40 else 2)]
    suoi, busto = m.cubi, ('torso', 'pelvis')
    print(f'\n{m.nome}: {len(suoi)} cubi, {triangoli(m)} triangoli:', ', '.join(f'{f} {2 * sum(v["texture"] is not None for c in d[3] for v in c["faces"].values())}' for f, d in m.moduli.items()))
    # Il fodero pende, e nel gioco gira per non entrare a terra (HangingPiece): qui si guardano le armi in mano, e le riposte le guarda HairCheck.
    suoi = m.cubi = [(o, c) for o, c in m.cubi if o != 'fodero']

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
            if y < 20 and (z > 3 or abs(x) > 5.5):
                guai.append(f'{nome} sporge dal bacino in ({x:.1f}, {y:.1f}, {z:.1f})')
    for nome, pose in film.items():
        bassi = [(min(v[1] for v in otto), i, c) for i, p in enumerate(pose) for _, c, otto in m.vertici(p, lambda o: nome in ARMATE or not o.startswith('arma'))]
        basso, i, chi = min(bassi)
        print(f'     {nome}: il punto più basso {basso:.1f} ({chi}, campione {i})')
        # A terra (la morte e il KO, SNZ-205) armi e scudo si ripongono: il resto lo misura genera_ko.py --misure.
        if basso < -0.5 and nome not in ('death', 'ko_fall', 'ko_idle', 'ko_crawl', 'ko_rise'):
            guai.append(f'{nome}: {chi} sotto il pavimento di {-basso:.1f} unità al campione {i}')

    # Quanto resta in vista di ciò che la persona ha scelto, fermo, da davanti e da dietro.
    ossa = {**MODELLI['base'].ossa, **{o: (m.padri[o], m.perni[o]) for o in m.giro_arma}}
    matrici, addosso = per_le_armi(m, animazioni.posa('idle', 0, ossa)), disegnabile(m)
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
    pose = {}
    for nome, tutte in film.items():
        passo = 1 if round(animazioni.tutte[nome][0] * FPS) < 40 else 2
        pose[nome] = [(i * passo, per_le_armi(m, animazioni.posa(nome, i * passo / FPS, ossa))) for i in range(0, len(tutte), max(1, OGNI // passo))]
    trovati = cerca(addosso, m.esterne, pose, ARMATE)
    for (a, b, gruppo, che, di_suo), clip in sorted(trovati.items(), key=lambda v: -max(c[0] for c in v[1].values())):
        riga = f'{a} e {b} ({gruppo}): {che}, unità ' + '; '.join(f'{v[0]:.1f} in {v[1]}, {v[2]} istanti' for v in clip.values())
        if gruppo == 'capelli' and b in CADONO and a.startswith(('faretra', 'piuma')):
            print('     le ciocche che cadono le misura il gioco (HairCheck): qui stanno ferme con la testa,', riga)
        elif di_suo:
            print('     capelli già dentro il busto,', riga)
        elif 'idle' in clip or che == 'sfarfalla' or any(clip[n][0] > PASSAGGIO for n in ARMATE if n in clip):
            guai.append(riga)
        else:
            print('     di passaggio,', riga)
    return guai + monconi(addosso, per_le_armi(m, animazioni.posa('idle', 0, ossa)))


def per_le_armi(m, matrici):
    """Le matrici di una posa, con le armi girate come i loro marcatori."""
    return {**matrici, **{o: per(matrici[o], attorno(g, m.perni[o])) for o, g in m.giro_arma.items()}}


if __name__ == '__main__':
    leggi_argomenti = argparse.ArgumentParser(description='Disegna l’equipaggiamento di guerriero e arciere.')
    leggi_argomenti.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    leggi_argomenti.add_argument('--abiti', help='con --misure, una cartella da cui prendere gli abito_*: per provare quelli di un altro ramo')
    scelti = leggi_argomenti.parse_args()
    solo_misure, tutti = scelti.misure, []
    if scelti.abiti:
        os.environ[compenetrati.ABITI] = os.path.abspath(scelti.abiti)
        compenetrati.cambia_abiti()
    for fai in CLASSI:
        classe = fai()
        if solo_misure:
            tutti += [f'{classe.nome}, {g}' for g in controlla(classe, pezzi(BASE), [VESTITI[v]['model'] for v in di('top')])]
        else:
            classe.scrivi()
            print(classe.nome, 'scritto:', *classe.moduli)
            classe.scena()
    print(*tutti, sep='\n')
    sys.exit(bool(tutti))
