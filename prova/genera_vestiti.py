"""Disegna i vestiti e i capelli (SNZ-120) in gioco/asset/modelli: abito_*.bbmodel e PNG, senza librerie.

Ogni file ripete le ossa di base.bbmodel, coi suoi cubi; i capelli lunghi hanno in più le loro, che cadono (ARCHITETTURA 7.4,
«I vestiti e l'aspetto»). Le parti da tingere sono dipinte coi quattro toni chiave 'tinta'; lino, cuoio, lana, fibbie e suole coi loro colori.
Dopo: strumenti/verifica_modelli --correggi, e prova/foglio_vestiti.py per guardarli addosso e cercare la pelle che spunta.
Riscrive i file da capo: chi ne ritocca uno in Blockbench lo toglie prima da VESTITI.

    python prova/genera_vestiti.py
"""
import copy
import json
import math
import os
import random
import uuid

from genera_ambienti import CARTELLA, LATI, T, Toppa, scrivi_png

# Chiaro, principale, scuro, più scuro: l'ordine dei toni di gioco/dati/tinte.json.
TINTA = ['#e8e8ec', '#d2d2d8', '#babac2', '#a0a0aa']
# La pelle chiara di tinte.json: rosata, se no con la camicia di lino il personaggio sembra nudo.
PELLE_CHIARA = ['#cb9f82', '#dab193', '#e8c3a6', '#f2d3b8']
TONI = [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in TINTA]
FIANCHI = ('north', 'south', 'east', 'west')


def toni(nome, *quali):
    """Quattro toni dal più chiaro al più scuro, di un colore della tavolozza che non si tinge."""
    return [T[nome][i] for i in quali]


FASCE = [*reversed(T['lino']), T['roccia'][2]]
LINO = [*reversed(T['lino']), T['intonaco'][0]]
CUOIO = toni('corteccia', 3, 2, 1, 0)
SUOLA = toni('legno scuro', 2, 1, 0, 0)
LANA = toni('pietra chiara', 2, 1, 0, 0)
ORO = T['oro']
NASTRO = toni('tenda rossa', 2, 1, 0, 0)

with open(os.path.join(CARTELLA, 'base.bbmodel'), encoding='utf-8') as f:
    BASE = json.load(f)


# ---- superfici ---------------------------------------------------------------------------------------------------

def stoffa(w, h, r, c):
    """Panno: bande larghe appena diverse e pieghe in piedi, una riga in ombra con la luce accanto."""
    t = Toppa(w, h, c[1])
    for y in range(r.randint(1, 3), h, 4):
        t.rett(r.randint(-1, max(0, w - 3)), y, r.randint(2, 4), r.randint(1, 2), c[2])
    x = r.randint(0, 2)
    while x < w:
        y, alta = r.randint(0, max(0, h // 2)), r.randint(max(1, h // 3), max(2, h - 1))
        t.rett(x, y, 1, alta, c[2])
        t.rett(x + 1, y, 1, max(1, alta - 1), c[0])
        x += r.randint(3, 5)
    return t


def cuoio(w, h, r, c):
    """Cuoio: chiazze larghe, qualche graffio chiaro, il bordo in alto consumato."""
    t = Toppa(w, h, c[1])
    for _ in range(max(1, w * h // 9)):
        t.rett(r.randint(-1, w - 1), r.randint(-1, h - 1), r.randint(2, 3), r.randint(1, 3), r.choice((c[2], c[2], c[0], c[1])))
    for _ in range(w * h // 20):
        t.rett(r.randrange(w), r.randrange(h), 2, 1, c[0])
    return t


def maglia(w, h, r, c):
    """Lana a coste: righe in piedi, con punti in ombra."""
    t = Toppa(w, h, c[1])
    for x in range(0, w, 2):
        t.rett(x, 0, 1, h, c[2])
    for _ in range(w * h // 10):
        t.punto(r.randrange(w), r.randrange(h), r.choice((c[0], c[3])))
    return t


def fasce(w, h, r, c):
    """Strisce di lino avvolte attorno alla gamba, l'orlo di ognuna in ombra; a metà faccia salgono di un texel.
    Lo stinco, alto 5, continua la fila del ginocchio."""
    t = Toppa(w, h, c[1])
    for y in range(h):
        for x in range(w):
            t.punto(x, y, (c[3], c[0], c[1])[(y + (x > w // 2) + (h == 5)) % 3])
    return t


def pieghe(w, h, r, c):
    """Un telo a pieghe: luce, piano, ombra, che si ripetono ogni tre texel."""
    t = Toppa(w, h, c[1])
    for x in range(w):
        t.rett(x, 0, 1, h, (c[0], c[1], c[2])[x % 3])
    return t


def ciocche(w, h, r, c):
    """I capelli cadono: ciocche in piedi, larghe uno o due, con la punta in ombra."""
    t = Toppa(w, h, c[1])
    x = 0
    while x < w:
        largo = r.choice((1, 1, 2))
        t.rett(x, 0, largo, h, r.choice((c[1], c[1], c[2], c[0])))
        if r.random() < 0.6:
            y = r.randrange(h)
            t.rett(x, y, 1, max(1, h // 3), r.choice((c[2], c[3], c[0])))
        x += largo
    return t


class Vestito:
    def __init__(self, nome, lato=64):
        self.nome, self.r, self.lato = nome, random.Random(nome), lato
        self.cubi = []    # (osso, cubo)
        self.toppe = []   # (toppa, faccia che la usa)
        self.tagli = []   # (cubo, righe, prefisso) da togliere in fondo, a texture stesa: vedi `accorcia`
        self.catene = {}  # nome -> i perni delle sue ossa: vedi `catena`

    def uuid(self, nome):
        return str(uuid.uuid5(uuid.NAMESPACE_URL, f'sanzen/{self.nome}/{nome}'))

    def catena(self, nome, *perni):
        """Capelli che cadono: le ossa `hair_<nome>_1`, `_2`… una figlia dell'altra, la prima della testa, coi perni dall'attacco in
        giù. L'ultima non porta cubi: è la punta. Nel gioco le muove `HairMotion` (ARCHITETTURA §7.4)."""
        self.catene[nome] = perni

    def cubo(self, osso, nome, da, a, materia=stoffa, colori=TONI, decora=None, solo=None, senza=(), gira=None, perno=None):
        """Un pezzo sull'osso. `decora(lato, toppa, colori)` ci dipinge sopra; `senza` sono le facce che non si disegnano
        (`solo`: le altre); `gira` i gradi x, y, z attorno a `perno` (il centro, se manca)."""
        dx, dy, dz = (int(a[i] - da[i]) for i in range(3))
        misure = {'north': (dx, dy), 'south': (dx, dy), 'east': (dz, dy), 'west': (dz, dy), 'up': (dx, dz), 'down': (dx, dz)}
        facce = {}
        for lato in LATI:
            w, h = misure[lato]
            facce[lato] = {'texture': None, 'uv': [0, 0, w, h]}
            if lato in senza or (solo and lato not in solo):
                continue
            t = materia(w, h, self.r, colori)
            t.sinistra = a[0] <= 0
            # La colonna dalla parte dell'altra gamba, davanti e dietro.
            t.dentro = {'north': 0, 'south': w - 1}.get(lato) if t.sinistra else {'north': w - 1, 'south': 0}.get(lato)
            if decora:
                decora(lato, t, colori)
            facce[lato]['texture'] = 0
            self.toppe.append((t, facce[lato]))
        centro = [round((da[i] + a[i])) / 2 for i in range(3)]
        self.cubi.append((osso, {
            'autouv': 0, 'box_uv': False, 'color': 0, 'export': True, 'faces': facce, 'from': list(da), 'locked': False,
            'name': nome, 'origin': list(perno or centro), 'rotation': list(gira or (0, 0, 0)), 'to': list(a),
            'type': 'cube', 'uuid': self.uuid(nome)}))

    def due(self, osso, nome, da, a, *resto, senza=(), solo=None, gira=None, perno=None, **altro):
        """Lo stesso pezzo a sinistra (x < 0) e, a specchio, a destra."""
        altri = {'east': 'west', 'west': 'east'}
        sinistra, destra = (osso, osso) if osso in ('head', 'torso', 'pelvis') else (osso + '_l', osso + '_r')
        if osso.startswith('hair_'):
            sinistra, destra = osso.replace('hair_', 'hair_left_'), osso.replace('hair_', 'hair_right_')

        def specchio(lati):
            return lati and [altri.get(s, s) for s in lati]
        self.cubo(sinistra, nome + '_l', da, a, *resto, senza=senza, solo=solo, gira=gira, perno=perno, **altro)
        self.cubo(destra, nome + '_r', (-a[0], da[1], da[2]), (-da[0], a[1], a[2]), *resto, senza=specchio(senza) or (),
                  solo=specchio(solo), gira=gira and (gira[0], -gira[1], -gira[2]), perno=perno and (-perno[0], *perno[1:]), **altro)

    def fuori(self, osso, nome, da, a, *resto, senza=(), **altro):
        """Uno strato sopra un altro della gamba. Dalla parte interna sarebbero sullo stesso piano (fra le gambe c'è mezza
        unità): lì al posto della faccia c'è un foglio girato di due gradi, che sta appena più in fuori."""
        self.due(osso, nome, da, a, *resto, senza=('east', *senza), **altro)
        self.due(osso, nome + '_interno', (a[0] - 1, *da[1:]), a, *resto, solo=('east',), gira=(0, 0, -2), perno=(a[0], da[1] - 2.5, 0), **altro)

    def accorcia(self, *nomi, dietro=None):
        """Toglie ai cubi le righe più basse, fino a y = 34,5, senza ridipingerli: davanti alla faccia i capelli finiscono lì. Con
        `dietro` quelle righe restano, da z = -3,5 in poi, nel cubo di quel nome."""
        for _, c in [v for v in self.cubi if v[1]['name'] in nomi]:
            n = math.ceil(34.5 - c['from'][1])
            if dietro:
                resto = copy.deepcopy(c)
                resto.update(name=dietro, uuid=self.uuid(dietro))
                resto['from'][2], resto['to'][1] = c['from'][2] + 1, c['from'][1] + n
                self.cubi.append(('head', resto))
            self.tagli.append((c, resto if dietro else None, n))

    def taglia(self):
        for c, resto, n in self.tagli:
            for lato in FIANCHI:
                uv = c['faces'][lato]['uv']
                if resto:
                    # La colonna davanti è di chi sta davanti: a sinistra nella faccia a ovest, a destra in quella a est.
                    resto['faces'][lato]['uv'] = [uv[0] + (lato == 'west'), uv[3] - n, uv[2] - (lato == 'east'), uv[3]]
                uv[3] -= n
            if resto:
                u0, v0, u1, v1 = c['faces']['down']['uv']
                resto['faces']['down']['uv'] = [u0, v0, u1, v1 - 1]
                resto['faces']['up'] = {'texture': None, 'uv': [0, 0, u1 - u0, v1 - v0]}
            c['from'][1] += n

    def stendi(self):
        """Mette le toppe sulla texture, a file, dalle più alte."""
        tela, x, y, alta = Toppa(self.lato, self.lato, None), 0, 0, 0
        for t, faccia in sorted(self.toppe, key=lambda v: (-v[0].h, -v[0].w)):
            if x + t.w > tela.w:
                x, y, alta = 0, y + alta, 0
            assert y + t.h <= tela.h, f'{self.nome}: la texture è piena'
            for j in range(t.h):
                tela.p[y + j][x:x + t.w] = t.p[j]
            faccia['uv'] = [x, y, x + t.w, y + t.h]
            x, alta = x + t.w, max(alta, t.h)
        return tela

    def scrivi(self):
        scrivi_png(os.path.join(CARTELLA, self.nome + '.png'), self.stendi())
        self.taglia()
        nomi = {g['uuid']: g['name'] for g in BASE['groups']}

        def ramo(nodo):
            osso = nomi[nodo['uuid']]
            figli = [ramo(c) for c in nodo['children'] if isinstance(c, dict)]
            if osso == 'head':
                figli += [ciocca(nome, 1) for nome in self.catene]
            return {'children': figli + [c['uuid'] for o, c in self.cubi if o == osso], 'uuid': self.uuid('osso ' + osso)}

        def ciocca(nome, n):
            osso = f'hair_{nome}_{n}'
            figli = [ciocca(nome, n + 1)] if n < len(self.catene[nome]) else []
            return {'children': figli + [c['uuid'] for o, c in self.cubi if o == osso], 'uuid': self.uuid('osso ' + osso)}
        testa = next(g for g in BASE['groups'] if g['name'] == 'head')
        ossa = BASE['groups'] + [{**testa, 'name': f'hair_{nome}_{n}', 'origin': list(perno)}
                                 for nome, perni in self.catene.items() for n, perno in enumerate(perni, 1)]
        assert {o for o, _ in self.cubi} <= {g['name'] for g in ossa}, self.nome
        lato = self.lato
        modello = {
            'ai_agents': 'claude-code', 'ai_used': True, 'elements': [c for _, c in self.cubi],
            'groups': [{**g, 'uuid': self.uuid('osso ' + g['name'])} for g in ossa],
            'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': self.nome,
            'outliner': [ramo(n) for n in BASE['outliner']], 'resolution': {'height': lato, 'width': lato},
            'textures': [{'folder': '', 'height': lato, 'id': '0', 'internal': True, 'name': self.nome + '.png',
                          'relative_path': self.nome + '.png', 'render_mode': 'default', 'saved': True,
                          'uuid': self.uuid('texture'), 'uv_height': lato, 'uv_width': lato, 'visible': True, 'width': lato,
                          'wrap_mode': 'limited'}]}
        with open(os.path.join(CARTELLA, self.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))


# ---- decorazioni ------------------------------------------------------------------------------------------------

def insieme(*quali):
    def decora(lato, t, c):
        for q in quali:
            q(lato, t, c)
    return decora


def orlo(lato, t, c):
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, c[3])


def spacco(lato, t, c):
    """Le gambe accostate si toccano: una riga in ombra le tiene distinte (su una sola: larga un texel)."""
    if t.dentro is not None and not t.sinistra:
        t.rett(t.dentro, 0, 1, t.h, c[3])


def orlo_cucito(lato, t, c):
    """L'orlo in ombra, e sopra i punti della cucitura."""
    orlo(lato, t, c)
    if lato in FIANCHI and t.h > 2:
        for x in range(0, t.w, 2):
            t.punto(x, t.h - 2, c[0])


def testa_in_ombra(lato, t, c):
    if lato in FIANCHI:
        t.rett(0, 0, t.w, 1, c[2])


def scollo_a_lacci(lato, t, c):
    """Lo spacco sul petto, in ombra, coi lacci che si incrociano."""
    if lato == 'north':
        m = t.w // 2
        t.rett(m - 1, 0, 2, 5, c[3])
        for y in (1, 3):
            t.rett(m - 2, y, 4, 1, CUOIO[2])
        t.punto(m - 2, 5, CUOIO[2])
        t.punto(m + 1, 5, CUOIO[2])
    if lato == 'south':
        t.rett(0, 2, t.w, 1, c[3])


def cintura_di_cuoio(lato, t, c):
    """Nelle due righe più alte: sopra la cintura non si vede il panno di sotto."""
    if lato in FIANCHI:
        t.rett(0, 0, t.w, 1, CUOIO[1])
        t.rett(0, 1, t.w, 1, CUOIO[3])
        if lato == 'north':
            t.rett(t.w // 2 - 1, 0, 3, 2, ORO[1])
            t.punto(t.w // 2, 1, CUOIO[3])
    elif lato == 'up':
        t.rett(0, 0, t.w, t.h, CUOIO[2])


def suola(lato, t, c):
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, SUOLA[2])
    if lato == 'down':
        t.rett(0, 0, t.w, t.h, SUOLA[2])


def buio_sotto(lato, t, c):
    """Dentro una gonna o un gambale non arriva luce."""
    if lato in ('down', 'up'):
        t.rett(0, 0, t.w, t.h, c[3])


# ---- le parti comuni ---------------------------------------------------------------------------------------------
#
# Ogni guscio contiene il suo pezzo del corpo con mezza unità di margine per lato, e ne ha il nome: petto, bacino e cosce
# sono a filo, come nel corpo. I pezzi in vista sono blocchi chiusi, mai fogli: di un foglio girato si vede il bordo. Dove un pezzo
# entra nel vicino (la vita nella cintura, l'anca nel bacino) due blocchi girati si stringono verso l'interno, e un grado o due
# bastano a togliere dallo stesso piano due scatole a filo che girano una nell'altra.
# I giunti sono alti quanto quelli del corpo, così si piegano insieme. Fra le due gambe c'è posto per uno strato solo: chi
# ne copre un altro lì (lo stivale, il telo del gonnellino) passa da `Vestito.fuori`.

def coscia(v, materia, colori, decora):
    """Dal ginocchio al bacino. L'anca sta dentro il bacino e si vede solo a coscia alzata: due blocchi chiusi che si stringono salendo."""
    v.due('thigh', 'coscia', (-5, 12, -2.5), (0, 16, 2.5), materia, colori, decora=decora)
    v.due('thigh', 'anca_dietro', (-5, 16, -0.5), (0, 18, 2.5), materia, colori, decora=decora, gira=(-10, 0, -3), perno=(-5, 15.5, 2.5))
    v.due('thigh', 'anca_davanti', (-5, 16, -2.5), (0, 18, 0.5), materia, colori, decora=decora, gira=(10, 0, -5), perno=(-5, 15.5, -2.5))


def gambe(v, materia, colori, con_coscia=True, decora=None, ginocchio=None, fine=orlo):
    decora, fine = insieme(*filter(None, (decora, spacco))), insieme(fine, spacco)
    if con_coscia:
        coscia(v, materia, colori, decora)
    v.due('shin', 'giunto_ginocchio', (-5, 8, -2.5), (0, 12, 2.5), materia, colori, decora=insieme(decora, ginocchio) if ginocchio else decora)
    v.due('shin', 'stinco', (-5, 3, -2.5), (0, 8, 2.5), materia, colori, decora=fine)


def vita(v):
    """Il bacino, con la cintura in cima: lì comincia la parte sopra. Girato di un grado, se no a coscia alzata i fianchi dell'uno e
    dell'altra sarebbero sullo stesso piano."""
    v.cubo('pelvis', 'bacino', (-5, 16, -2.5), (5, 20, 2.5), decora=cintura_di_cuoio, gira=(0, 1, 0), perno=(0, 16, 2.5))


# Il petto è largo quanto i capelli lunghi: un grado li toglie dallo stesso piano.
PETTO = {'gira': (0, 1, 0), 'perno': (0, 21.5, -3.5)}


def addome(v, materia, colori, dietro=None, tinta_dietro=None):
    """La vita: due blocchi chiusi, uno di dietro e uno davanti, che si avvicinano scendendo e spariscono nella cintura."""
    v.cubo('torso', 'addome_dietro', (-4.5, 18.5, -1.5), (4.5, 21.5, 2.5), dietro or materia, tinta_dietro or colori, testa_in_ombra, gira=(7, 0, 0), perno=(0, 21.5, 2.5))
    v.cubo('torso', 'addome_davanti', (-4, 18.5, -2.5), (4, 21.5, -0.5), materia, colori, testa_in_ombra, gira=(-7, 0, 0), perno=(0, 21.5, -2.5))


def busto(v, materia=stoffa, colori=TONI, davanti=None):
    v.cubo('torso', 'petto', (-5, 21.5, -3.5), (5, 27.5, 2.5), materia, colori, davanti, **PETTO)
    addome(v, materia, colori)


def spalla(v, colori=TONI):
    """La manica fin sopra la spalla: un blocco pieno con la cima più stretta, come un cubetto smussato. La cima resta fuori dal petto;
    ciò che lo lega al petto, sotto l'ascella, ci sta dentro."""
    v.due('upper_arm', 'braccio', (-8.5, 24, -2), (-4.5, 27, 2), stoffa, colori)
    v.due('upper_arm', 'spalla_cima', (-8, 27, -1.5), (-5, 28, 1.5), stoffa, colori)
    v.due('upper_arm', 'attaccatura', (-5, 23.5, -1.5), (-3, 26.5, 1.5), stoffa, colori, senza=('west',))


def orlo_della_manica(v, colori, decora):
    """Il risvolto a mezzo braccio: dalla parte del petto si ferma al braccio. Due gradi lo tolgono dal piano della pelle."""
    v.due('upper_arm', 'orlo_manica', (-9, 23, -2.5), (-5, 25, 2.5), stoffa, colori, decora=decora, gira=(0, 0, 2), perno=(-5, 25, 0))


# ---- sopra -------------------------------------------------------------------------------------------------------

def camicia():
    """Da contadino: il colletto aperto, i lacci, le maniche gonfie sopra il polsino."""
    v = Vestito('abito_sopra_camicia')
    busto(v, davanti=scollo_a_lacci)
    v.due('torso', 'colletto', (-4.5, 25.5, -4.5), (-0.5, 27.5, -3.5), decora=orlo, gira=(0, 0, 14))
    spalla(v)
    v.due('forearm', 'giunto_gomito', (-8.5, 20, -2), (-4.5, 24, 2))
    v.due('forearm', 'avambraccio', (-8.5, 18, -2), (-4.5, 20, 2))
    v.due('forearm', 'sbuffo', (-9, 18, -2.5), (-5, 20, 2.5), decora=testa_in_ombra, gira=(0, 0, -2), perno=(-5, 20, 0))
    v.due('forearm', 'polsino', (-8.5, 17, -2), (-4.5, 18, 2), colori=TONI[2:] + TONI[3:] + TONI[3:])
    return v


def fascia_ricamata(lato, t, c):
    """Il bordo della tunica: un nastro chiaro coi punti d'oro."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, c[3])
        t.rett(0, t.h - 2, t.w, 1, c[0])
        for x in range(0, t.w, 3):
            t.punto(x, t.h - 2, ORO[0])


def scollo_ricamato(lato, t, c):
    """Lo spacco a punta, bordato d'oro, da cui si vede il lino di sotto."""
    if lato == 'north':
        m = t.w // 2
        for y, largo in enumerate((3, 3, 2, 1)):
            t.rett(m - largo, y, 2 * largo + 1, 1, ORO[0])
            t.rett(m - largo + 1, y, 2 * largo - 1, 1, LINO[1 if y else 3])
        t.punto(m, 4, ORO[0])
    if lato in ('north', 'south'):
        t.rett(0, t.h - 1, t.w, 1, c[2])


def cintura_alta(lato, t, c):
    """La cintura in cima alla falda, con la sua ombra sul panno."""
    cintura_di_cuoio(lato, t, c)
    if lato in FIANCHI:
        t.rett(0, 2, t.w, 1, c[2])
    elif lato == 'down':
        buio_sotto(lato, t, c)


def tunica():
    """La falda della vita sta ferma, a mezza unità dal bacino; i teli davanti e dietro seguono le cosce e si aprono appena
    verso l'orlo. Il sinistro e il destro si toccano fuori dal mezzo, se no si coprirebbero."""
    v = Vestito('abito_sopra_tunica')
    busto(v, davanti=scollo_ricamato)
    spalla(v)
    orlo_della_manica(v, TONI, fascia_ricamata)
    v.due('forearm', 'giunto_gomito', (-8.5, 20, -2), (-4.5, 24, 2), colori=LINO)
    v.due('forearm', 'avambraccio', (-8.5, 17, -2), (-4.5, 20, 2), colori=LINO, decora=orlo)
    v.cubo('pelvis', 'falda', (-5.5, 15, -3), (5.5, 21, 3), decora=cintura_alta)
    for osso, da, a, gira in (('thigh_l', -5.5, -0.5, -1.5), ('thigh_r', -0.5, 5.5, 1.5)):
        fuori = da if gira < 0 else a
        for nome, z, apre in (('telo_davanti', -3, 7), ('telo_dietro', 2, -7)):
            v.cubo(osso, nome + osso[-2:], (da, 12, z), (a, 15, z + 1), decora=fascia_ricamata,
                   gira=(apre, 0, gira), perno=(fuori, 15, z if z < 0 else z + 1))
    v.cubo('pelvis', 'scarsella', (1.5, 15.5, -4), (4.5, 18.5, -3), cuoio, CUOIO,
           lambda lato, t, c: (lato in FIANCHI and t.rett(0, 0, t.w, 1, c[3]), lato == 'north' and t.punto(1, 1, ORO[1])), senza=('south',))
    return v


def cuciture(lato, t, c):
    """Il bordo scuro del cuoio e, dentro, i punti chiari."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, c[3])
        for x in range(0, t.w, 2):
            t.punto(x, t.h - 2, c[0])


def schienale(lato, t, c):
    """Di dietro il gilet ha una cucitura in mezzo e lo sprone sulle spalle."""
    cuciture(lato, t, c)
    if lato == 'south':
        t.rett(0, 2, t.w, 1, c[3])
        t.rett(t.w // 2, 3, 1, t.h - 4, c[3])
        for y in range(3, t.h - 1, 2):
            t.punto(t.w // 2 - 1, y, c[0])


def gilet():
    """Di cuoio, senza maniche e aperto davanti, sulla camicia di lino con le maniche rimboccate; i bracciali di cuoio."""
    v = Vestito('abito_sopra_gilet')
    def camicia_sotto(lato, t, c):
        """Il lino; ai bordi, il cuoio del gilet che gira sul davanti."""
        scollo_a_lacci(lato, t, c)
        for x in (0, t.w - 1):
            t.rett(x, 0, 1, t.h, TONI[2])
    v.cubo('torso', 'petto', (-5, 21.5, -3.5), (5, 27.5, 2.5), stoffa, LINO, camicia_sotto, solo=('north',), **PETTO)
    v.cubo('torso', 'gilet', (-5, 21.5, -3.5), (5, 27.5, 2.5), cuoio, decora=schienale, senza=('north',), **PETTO)
    addome(v, stoffa, LINO, dietro=cuoio, tinta_dietro=TONI)
    v.due('torso', 'petto_del_gilet', (-4.5, 20, -4), (-1.5, 27, -3), cuoio, decora=cuciture)
    v.cubo('torso', 'fazzoletto', (-2.5, 26, -4.5), (2.5, 28, -2.5), stoffa, LINO, orlo)
    v.cubo('torso', 'laccio', (-2.5, 21.5, -4.5), (2.5, 22.5, -3.5), cuoio, CUOIO,
           lambda lato, t, c: lato == 'north' and t.rett(1, 0, 2, 1, ORO[1]))
    spalla(v, LINO)
    orlo_della_manica(v, LINO, orlo)
    v.due('forearm', 'bracciale', (-8.5, 17, -2), (-4.5, 20, 2), cuoio, CUOIO,
          lambda lato, t, c: lato in FIANCHI and (t.rett(0, 0, t.w, 1, c[3]), t.rett(0, 2, t.w, 1, c[3])))
    return v


# ---- sotto -------------------------------------------------------------------------------------------------------

def toppa_sul_ginocchio(lato, t, c):
    """Una pezza di cuoio, sul ginocchio sinistro soltanto."""
    if lato == 'north' and t.h == 4 and t.sinistra:
        t.rett(1, 0, 3, 3, CUOIO[1])
        t.rett(1, 2, 3, 1, CUOIO[2])
        for x, y in ((0, 0), (4, 1), (1, 3), (3, 3)):
            t.punto(x, y, c[0])


def cucitura_di_fianco(lato, t, c):
    if lato in ('east', 'west'):
        t.rett(t.w // 2, 0, 1, t.h, c[3])


def pantaloni():
    """Lunghi e dritti, con la cucitura sul fianco e le toppe sulle ginocchia."""
    v = Vestito('abito_sotto_pantaloni')
    vita(v)
    gambe(v, stoffa, TONI, decora=cucitura_di_fianco, ginocchio=toppa_sul_ginocchio, fine=insieme(cucitura_di_fianco, orlo_cucito))
    return v


def brache():
    """Corte e gonfie fino al ginocchio, e sotto le gambe fasciate di lino."""
    v = Vestito('abito_sotto_corti')
    vita(v)
    v.due('thigh', 'sbuffo', (-5.5, 11, -3), (-0.5, 14, 3), gira=(0, 0, -1), perno=(-5.5, 14, 0), decora=insieme(orlo, lambda lato, t, c: lato == 'down' and buio_sotto(lato, t, c)))
    coscia(v, stoffa, TONI, spacco)
    gambe(v, fasce, FASCE, con_coscia=False)
    return v


def quadri(lato, t, c):
    """Le pieghe, e due righe che girano attorno all'orlo."""
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, c[3])
        t.rett(0, t.h - 3, t.w, 1, c[3])
        for x in range(1, t.w, 3):
            t.punto(x, t.h - 3, ORO[0])
    buio_sotto(lato, t, c)


def gonnellino():
    """A pieghe, sulle calzebraghe di lana. Ogni coscia porta la sua metà, che si toccano fuori dal mezzo; dentro, un fondo
    fermo chiude fra le gambe."""
    v = Vestito('abito_sotto_gonnellino')
    vita(v)
    v.cubo('pelvis', 'fondo', (-2, 13, -1.5), (2, 15, 1.5), pieghe, decora=buio_sotto)
    v.cubo('thigh_l', 'telo_l', (-5.5, 11, -3), (-0.5, 14, 3), pieghe, decora=quadri, gira=(0, 0, -1), perno=(-5.5, 14, 0))
    v.cubo('thigh_r', 'telo_r', (-0.5, 11, -3), (5.5, 14, 3), pieghe, decora=quadri, gira=(0, 0, 1), perno=(5.5, 14, 0))
    coscia(v, pieghe, TONI, None)
    gambe(v, maglia, LANA, con_coscia=False)
    return v


# ---- scarpe ------------------------------------------------------------------------------------------------------

def scarpe_basse():
    """Di pelle morbida, con la punta, la fibbia e il calzino di lino."""
    v = Vestito('abito_scarpe_basse')

    def tomaia(lato, t, c):
        suola(lato, t, c)
        if lato == 'up':
            t.rett(1, 2, t.w - 2, 1, c[3])
            t.rett(t.w // 2 - 1, 2, 2, 1, ORO[1])
        elif lato in ('east', 'west', 'south'):
            t.rett(0, 0, t.w, 1, c[0])
    v.due('foot', 'piede', (-6, -0.5, -5.5), (0, 2.5, 3.5), cuoio, decora=insieme(tomaia, spacco))
    v.due('foot', 'punta', (-5, -0.5, -7.5), (-1, 1.5, -5.5), cuoio, decora=suola, senza=('south',))
    v.fuori('shin', 'calza', (-5, 1, -2.5), (0, 3, 2.5), maglia, LINO)
    return v


def stivali():
    """Alti fino sotto il ginocchio, col risvolto largo e la cinghia sul collo del piede."""
    v = Vestito('abito_scarpe_stivali')

    def cinghia(lato, t, c):
        if lato in FIANCHI:
            t.rett(0, t.h - 2, t.w, 1, CUOIO[3])
            if lato == 'north':
                t.rett(t.w // 2 - 1, t.h - 2, 2, 1, ORO[1])
    v.due('foot', 'piede', (-6, -0.5, -5.5), (0, 2.5, 3.5), cuoio, decora=insieme(suola, spacco))
    v.fuori('shin', 'calza', (-5, 1, -2.5), (0, 3, 2.5), cuoio)
    v.fuori('shin', 'gambale', (-6, 2.5, -3), (0, 8.5, 3), cuoio, decora=insieme(cinghia, buio_sotto, spacco))
    v.due('shin', 'risvolto_davanti', (-6.5, 7, -3.5), (-0.5, 9, -2.5), cuoio, decora=orlo_cucito)
    v.due('shin', 'risvolto_dietro', (-6.5, 7, 2.5), (-0.5, 9, 3.5), cuoio, decora=orlo_cucito)
    v.due('shin', 'risvolto_fuori', (-6.5, 7, -2.5), (-5.5, 9, 2.5), cuoio, decora=orlo_cucito)
    return v


# ---- capelli -----------------------------------------------------------------------------------------------------

def capelli_corti():
    """Spettinati: una calotta e ciuffi ognuno per conto suo."""
    v = Vestito('abito_capelli_corti')
    v.cubo('head', 'calotta', (-4.5, 33.5, -4.5), (4.5, 36.5, 4.5), ciocche)
    v.cubo('head', 'nuca', (-4.5, 29.5, 0.5), (4.5, 33.5, 4.5), ciocche, decora=orlo)
    v.due('head', 'basetta', (-4.5, 31.5, -2.5), (-3.5, 33.5, 0.5), ciocche)
    for nome, da, a, gira in (
            ('ciuffo_fronte', (-4, 33.5, -6), (1, 36.5, -4), (0, 0, 12)),
            ('ciuffo_tempia', (0.5, 33.5, -5.5), (4.5, 36.5, -3.5), (0, 0, -14)),
            ('ciuffo_alto', (-2.5, 35.5, -3), (2.5, 38.5, 1), (-16, 0, 14)),
            ('ciuffo_dietro', (-1, 34.5, 1), (4, 37.5, 5), (22, 12, -10)),
            ('ciuffo_lato', (-5.5, 33.5, -1), (-2.5, 36.5, 4), (8, 0, 18)),
            ('ciuffo_nuca', (-3, 31.5, 3.5), (2, 34.5, 5.5), (-14, 0, 8))):
        v.cubo('head', nome, da, a, ciocche, gira=gira)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.accorcia('ciuffo_fronte', 'ciuffo_tempia')
    return v


def punta(p, gradi, perno):
    """Dove va il punto `p` di un cubo girato di `gradi` (x, z) attorno a `perno`, come in Blockbench, alla mezza unità: l'osso sta in fila col pezzo."""
    (cx, sx), _, (cz, sz) = ((math.cos(math.radians(g)), math.sin(math.radians(g))) for g in gradi)
    x, y, z = (p[i] - perno[i] for i in range(3))
    y, z = y * cx - z * sx, y * sx + z * cx
    return [round(2 * (v + c)) / 2 for v, c in zip((x * cz - y * sz, x * sz + y * cz, z), perno)]


def capelli_lunghi():
    """Sciolti. Fino alle spalle seguono la testa; quelli sulla schiena cadono, appoggiati."""
    v = Vestito('abito_capelli_lunghi')
    v.catena('back', (0, 28.5, 4.5), (0, 21.5, 4.5), (0, 19.5, 4.5))
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche)
    v.cubo('head', 'scriminatura', (-3.5, 35, -3.5), (3.5, 37, 3.5), ciocche)
    v.due('head', 'frangia', (-5, 33.5, -5.5), (0, 36.5, -3.5), ciocche, gira=(0, 0, 14))
    v.due('head', 'ciocca', (-5.5, 28, -5), (-3.5, 35, 0), ciocche, decora=orlo)
    v.cubo('head', 'chioma', (-5, 27, 0), (5, 34, 5), ciocche, decora=orlo)
    v.cubo('hair_back_1', 'capelli_sulla_schiena', (-4.5, 21.5, 3.5), (4.5, 28.5, 5.5), ciocche)
    v.cubo('hair_back_2', 'punte', (-3, 19.5, 3.5), (2, 21.5, 5.5), ciocche, decora=orlo)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.accorcia('frangia_l', 'frangia_r')
    return v


def tirati(lato, t, c):
    """Pettinati all'indietro: righe in ombra lungo i fianchi."""
    if lato in ('east', 'west'):
        for y in range(1, t.h, 2):
            t.rett(0, y, t.w, 1, c[2])


def intreccio(lato, t, c):
    if lato in FIANCHI:
        for y in range(t.h):
            for x in range(t.w):
                t.punto(x, y, c[0] if (x + y) % 3 == 0 else c[2] if (x + y) % 3 == 2 else c[1])
        t.rett(0, t.h - 1, t.w, 1, c[3])


def nastro(lato, t, c):
    t.rett(0, 0, t.w, t.h, NASTRO[1])
    t.rett(0, 0, t.w, 1, NASTRO[0])


def capo_tirato(v):
    """La testa di chi li lega: la calotta, la nuca scoperta in basso."""
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche, decora=tirati)
    v.cubo('head', 'nuca', (-4.5, 29.5, 1.5), (4.5, 32.5, 4.5), ciocche, decora=insieme(tirati, orlo))
    v.accorcia('calotta', dietro='calotta_dietro')


def treccia():
    """Tirati indietro, con la treccia che parte alta e pende staccata dalla schiena."""
    v = Vestito('abito_capelli_treccia')
    v.catena('back', (0, 33, 7), (0, 28.5, 7), (0, 23.5, 7), (0, 20.5, 7))
    capo_tirato(v)
    v.due('head', 'ciocca', (-5, 29.5, -4), (-4, 33.5, -2), ciocche, decora=orlo)
    v.cubo('head', 'nodo', (-2.5, 32, 4), (2.5, 35, 6), ciocche, decora=nastro)
    v.cubo('hair_back_1', 'treccia_1', (-2, 30.5, 5.5), (2, 34.5, 8.5), ciocche, decora=intreccio)
    v.cubo('hair_back_1', 'treccia_2', (-1.5, 28.5, 6), (1.5, 30.5, 8), ciocche, decora=intreccio)
    v.cubo('hair_back_2', 'treccia_3', (-2, 25.5, 5.5), (2, 28.5, 8.5), ciocche, decora=intreccio)
    v.cubo('hair_back_2', 'treccia_4', (-1.5, 23.5, 6), (1.5, 25.5, 8), ciocche, decora=intreccio)
    v.cubo('hair_back_3', 'nastro', (-1, 22.5, 6), (1, 23.5, 8), ciocche, decora=nastro)
    v.cubo('hair_back_3', 'pennello', (-1.5, 20.5, 5.5), (1.5, 22.5, 8.5), ciocche, decora=orlo)
    return v


# Le capigliature di SNZ-145 si distinguono da dietro, a 5-6 metri: ognuna cambia il contorno della testa in un posto suo.

def rasati(w, h, r, c):
    """Un velo di capelli corti: scuri e quasi piatti."""
    t = Toppa(w, h, c[3])
    for _ in range(w * h // 5):
        t.punto(r.randrange(w), r.randrange(h), c[2])
    return t


def riccioli(w, h, r, c):
    """Ricci stretti: bozzoli di due texel, la luce in alto a sinistra e il solco in basso a destra, sfalsati a file."""
    t = Toppa(w, h, c[1])
    for y in range(-1, h, 3):
        for x in range(-((y // 3) % 2) * 2, w, 4):
            j = y + r.randint(0, 1)
            t.rett(x, j, 2, 1, c[0])
            t.rett(x + 1, j + 2, 2, 1, c[2])
            t.punto(x + 2, j + 1, c[3] if r.random() < 0.6 else c[2])
    return t


def corde(w, h, r, c):
    """Dreadlock: cordoni in piedi larghi due, il solco in ombra fra uno e l'altro e i nodi di traverso."""
    t = Toppa(w, h, c[1])
    for x in range(0, w, 2):
        t.rett(x, 0, 1, h, r.choice((c[0], c[1])))
        t.rett(x + 1, 0, 1, h, c[2])
        for y in range(r.randint(0, 2), h, 3):
            t.rett(x, y, 2, 1, c[2])
            t.punto(x + 1, y, c[3])
    return t


def cresta():
    """Le tempie rasate e una cresta a ventaglio, dalla fronte alla nuca. I pezzi vicini non sono mai larghi uguale: girati uno
    nell'altro, avrebbero i fianchi sullo stesso piano."""
    v = Vestito('abito_capelli_cresta')
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), rasati)
    v.cubo('head', 'nuca', (-4.5, 29.5, 0.5), (4.5, 32.5, 4.5), rasati)
    v.accorcia('calotta', dietro='calotta_dietro')
    for nome, da, a, gira in (
            ('cresta_1', (-1, 35.5, -5), (1, 39.5, -2), -14),
            ('cresta_2', (-1.5, 35.5, -3), (1.5, 41.5, 0), 4),
            ('cresta_3', (-1, 35.5, -0.5), (1, 41.5, 2.5), 18),
            ('cresta_4', (-1.5, 34.5, 2), (1.5, 40.5, 5), 40),
            ('cresta_5', (-1, 31.5, 3.5), (1, 35.5, 7.5), 20),
            ('cresta_6', (-1.5, 28.5, 3.5), (1.5, 32.5, 6.5), 12)):
        v.cubo('head', nome, da, a, ciocche, gira=(gira, 0, 0))
    return v


def coda_alta():
    """Legati in cima alla testa: la coda sale, fa l'arco e cade larga, staccata dalla schiena."""
    v = Vestito('abito_capelli_coda')
    v.catena('back', (0, 37, 8.5), (0, 30.5, 9), (0, 25.5, 9), (0, 22.5, 9))
    capo_tirato(v)
    v.due('head', 'ciocca', (-5, 30.5, -4), (-4, 34.5, -2), ciocche, decora=orlo)
    v.cubo('head', 'laccio', (-2, 35, 2.5), (2, 38, 5.5), ciocche, decora=nastro, gira=(40, 0, 0))
    v.cubo('head', 'coda_1', (-2.5, 36, 4.5), (2.5, 40, 8.5), ciocche, gira=(14, 0, 0))
    v.cubo('hair_back_1', 'coda_2', (-3, 30, 7), (3, 37, 11), ciocche, gira=(-4, 0, 0))
    v.cubo('hair_back_2', 'coda_3', (-2.5, 25.5, 7.5), (2.5, 30.5, 10.5), ciocche, gira=(-4, 0, 3))
    v.cubo('hair_back_3', 'coda_punta', (-1.5, 22.5, 8), (1.5, 25.5, 10), ciocche, decora=orlo, gira=(-4, 0, 6))
    return v


def chignon():
    """Raccolti in una crocchia tonda in cima alla testa, col nastro alla base."""
    v = Vestito('abito_capelli_chignon')
    capo_tirato(v)
    v.due('head', 'ciocca', (-5, 29.5, -4), (-4, 34.5, -2), ciocche, decora=orlo)
    v.cubo('head', 'laccio', (-2.5, 35.5, 0.5), (2.5, 37.5, 5.5), ciocche, decora=nastro)
    v.cubo('head', 'crocchia', (-3, 37.5, 0), (3, 41.5, 6), ciocche, decora=tirati)
    v.cubo('head', 'crocchia_larga', (-4, 38.5, 1), (4, 40.5, 5), ciocche, decora=tirati)
    v.cubo('head', 'crocchia_lunga', (-2, 38, -1), (2, 41, 7), ciocche, decora=tirati)
    v.cubo('head', 'crocchia_cima', (-2, 41.5, 1), (2, 42.5, 5), ciocche)
    return v


def due_trecce():
    """La riga in mezzo e due trecce dietro le orecchie, che si aprono in fuori e restano dietro le spalle."""
    v = Vestito('abito_capelli_trecce')

    def riga(lato, t, c):
        if lato == 'up':
            t.rett(t.w // 2, 0, 1, t.h, c[3])
        elif lato == 'south':
            t.rett(t.w // 2, 0, 1, t.h, c[3])
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche, decora=riga)
    v.cubo('head', 'nuca', (-4.5, 29.5, 1.5), (4.5, 32.5, 4.5), ciocche, decora=insieme(riga, orlo))
    v.accorcia('calotta', dietro='calotta_dietro')
    v.due('head', 'bando', (-5, 34.5, -5.5), (0, 36.5, -3.5), ciocche, gira=(0, 0, 10))
    v.due('head', 'ciocca', (-5, 30.5, -4.5), (-4, 34.5, -1.5), ciocche, decora=orlo)
    apre = {'gira': (-20, 0, -3), 'perno': (-5, 33, 4)}
    perni = [punta((-5, y, 4), apre['gira'], apre['perno']) for y in (33, 27.5, 22.5, 19.5)]
    v.catena('left', *perni)
    v.catena('right', *([-x, y, z] for x, y, z in perni))
    v.due('hair_1', 'laccio', (-6, 30.5, 2.5), (-4, 33.5, 5.5), ciocche, decora=nastro, **apre)
    v.due('hair_1', 'treccia_1', (-6.5, 27.5, 2.5), (-3.5, 30.5, 5.5), ciocche, decora=intreccio, **apre)
    v.due('hair_2', 'treccia_2', (-6, 25.5, 3), (-4, 27.5, 5), ciocche, decora=intreccio, **apre)
    v.due('hair_2', 'treccia_3', (-6.5, 22.5, 2.5), (-3.5, 25.5, 5.5), ciocche, decora=intreccio, **apre)
    v.due('hair_3', 'nastro', (-6, 21.5, 3), (-4, 22.5, 5), ciocche, decora=nastro, **apre)
    v.due('hair_3', 'pennello', (-6.5, 19.5, 2.5), (-3.5, 21.5, 5.5), ciocche, decora=orlo, **apre)
    return v


def ricci():
    """Una nuvola di ricci larga quasi quanto le spalle, che ci sta sopra senza toccarle."""
    v = Vestito('abito_capelli_ricci')
    v.cubo('head', 'chioma', (-6.5, 30.5, -2.5), (6.5, 39.5, 6.5), riccioli)
    v.cubo('head', 'chioma_larga', (-7.5, 32.5, -1.5), (7.5, 37.5, 5.5), riccioli)
    v.cubo('head', 'chioma_dietro', (-5, 31.5, 6.5), (5, 37.5, 7.5), riccioli)
    v.cubo('head', 'cima', (-5, 39.5, -2), (5, 41.5, 5), riccioli)
    v.cubo('head', 'fronte', (-5.5, 34.5, -5.5), (5.5, 38.5, -2.5), riccioli)
    v.due('head', 'tempia', (-6, 30.5, -4.5), (-4, 34.5, -2.5), riccioli)
    for nome, da, a, gira in (
            ('riccio_1', (-4.5, 36.5, -6), (-1.5, 39.5, -3), (0, 14, 20)),
            ('riccio_2', (0.5, 37.5, -5.5), (3.5, 40.5, -2.5), (18, 0, -24)),
            ('riccio_3', (-8, 35.5, 0), (-5, 38.5, 3), (0, 10, 28)),
            ('riccio_4', (5, 36, 1.5), (8, 39, 4.5), (12, 0, -30)),
            ('riccio_5', (-3.5, 38.5, 3.5), (-0.5, 41.5, 6.5), (30, 0, 12)),
            ('riccio_6', (-6.5, 31, 4.5), (-3.5, 34, 7.5), (0, 24, 16)),
            ('riccio_7', (3, 32, 5), (6, 35, 8), (14, -20, 0)),
            ('riccio_8', (0, 35, 6), (3, 38, 9), (20, 0, 24))):
        v.cubo('head', nome, da, a, riccioli, gira=gira)
    return v


def caschetto():
    """Dritti, tagliati pari sopra le spalle: la frangia piena, e si allargano verso il fondo."""
    v = Vestito('abito_capelli_caschetto')

    def lucidi(lato, t, c):
        """La riga di luce che gira attorno alla testa."""
        if lato in FIANCHI:
            t.rett(0, 1, t.w, 1, c[0])
    v.cubo('head', 'cima', (-4, 37.5, -4), (4, 38.5, 4), ciocche)
    v.cubo('head', 'frangia', (-5, 34.5, -5.5), (5, 37.5, 5.5), ciocche, decora=insieme(lucidi, orlo))
    v.cubo('head', 'caschetto', (-5.5, 31.5, -2.5), (5.5, 36.5, 6.5), ciocche)
    v.cubo('head', 'fondo', (-6, 28.5, -2), (6, 31.5, 7), ciocche, decora=orlo)
    v.due('head', 'ciocca', (-5.5, 29.5, -4.5), (-3.5, 34.5, -2.5), ciocche, decora=orlo)
    return v


def dreadlock():
    """Cordoni di lunghezze diverse, con qualche anello d'oro. Quelli sulla schiena cadono, ognuno per conto suo."""
    v = Vestito('abito_capelli_dreadlock')

    def anello(lato, t, c):
        orlo(lato, t, c)
        if lato in FIANCHI:
            t.rett(0, t.h - 3, t.w, 1, ORO[1])
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), corde)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.cubo('head', 'chioma', (-5.5, 28.5, 0.5), (5.5, 35.5, 5.5), corde)
    for nome, da, a, gira in (
            ('cordone_1', (-4, 35.5, -5.5), (-2, 37.5, 4.5), (4, 8, 0)),
            ('cordone_2', (-1.5, 36, -5), (0.5, 38, 5), (2, -5, 0)),
            ('cordone_3', (1.5, 35.5, -5.5), (3.5, 37.5, 4.5), (4, 4, 0))):
        v.cubo('head', nome, da, a, corde, gira=gira)
    v.cubo('head', 'fronte_l', (-6, 29.5, -4.5), (-4, 35.5, -2.5), corde, decora=orlo, gira=(0, 0, -4))
    v.cubo('head', 'fronte_r', (4, 30.5, -4.5), (6, 35.5, -2.5), corde, decora=anello, gira=(0, 0, 5))
    v.cubo('head', 'lato_l', (-6.5, 28.5, -2), (-4.5, 35.5, 0), corde, decora=anello, gira=(0, 0, -6))
    v.cubo('head', 'lato_r', (4.5, 28.5, -2), (6.5, 35.5, 0), corde, decora=orlo, gira=(0, 0, 7))
    for i, (x, giu, gira, decora) in enumerate(((-5, 21.5, -3, orlo), (-2.5, 18.5, -1, anello), (0.5, 20.5, 2, orlo), (3, 19.5, 3, anello)), 1):
        perno = (x + 1, 29.5, 4.5)
        v.catena(f'back{i}', perno, punta((x + 1, giu, 4.5), (0, 0, gira), perno))
        v.cubo(f'hair_back{i}_1', f'schiena_{i}', (x, giu, 3.5), (x + 2, 29.5, 5.5), corde, decora=decora, gira=(0, 0, gira), perno=(x + 1, 29.5, 4.5))
    return v


def onde(w, h, r, c):
    """Ciocche mosse: in piedi, spostate di un texel ogni due righe."""
    t, fila = Toppa(w, h, c[1]), [r.choice((0, 1, 1, 2)) for _ in range(w + 2)]
    for y in range(h):
        for x in range(w):
            t.punto(x, y, c[fila[x + (y // 2) % 2]])
    return t


def capo_rasato(v, decora=None):
    """Un velo squadrato: l'attaccatura dritta sulla fronte, gli angoli alle tempie, le basette."""
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), rasati, decora=decora)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.cubo('head', 'nuca', (-4.5, 30.5, -0.5), (4.5, 32.5, 4.5), rasati)
    v.due('head', 'tempia', (-4.5, 32.5, -4.5), (-3.5, 34.5, -3.5), rasati)
    v.due('head', 'basetta', (-4.5, 30.5, -2.5), (-3.5, 32.5, -0.5), rasati)


def taglio_rasato():
    """Rasati corti, a filo della testa."""
    v = Vestito('abito_capelli_rasati')

    def lucido(lato, t, c):
        """Un riflesso in cima: un vestito usa tutti e quattro i toni chiave, se no test-game non lo crede tinto."""
        if lato == 'up':
            t.rett(2, 3, 4, 2, c[1])
            t.rett(3, 3, 2, 1, c[0])
    capo_rasato(v, lucido)
    return v


def ciuffo():
    """I lati rasati e, sopra, un ciuffo pieno buttato tutto da una parte."""
    v = Vestito('abito_capelli_ciuffo')
    capo_rasato(v)
    for nome, da, a, gira in (
            ('pieno', (-4.5, 35.5, -4.5), (4.5, 38.5, 3.5), (0, 0, 7)),
            ('onda', (-6, 35.5, -6), (1, 39.5, -3), (0, -8, 16)),
            ('caduta', (-7, 33.5, -3.5), (-4, 37.5, 2.5), (0, 0, -12)),
            ('dietro', (-5, 34.5, 2), (2, 37.5, 5), (16, 0, 10))):
        v.cubo('head', nome, da, a, ciocche, gira=gira)
    return v


def all_indietro():
    """Lisci e pettinati all'indietro: alti sulla fronte, si stringono a punta sulla nuca."""
    v = Vestito('abito_capelli_indietro')
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche, decora=tirati)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.cubo('head', 'onda', (-4, 35.5, -5), (4, 38.5, 0), ciocche, decora=tirati, gira=(6, 0, 0))
    v.cubo('head', 'cima', (-3.5, 34.5, -0.5), (3.5, 37.5, 5.5), ciocche, decora=tirati, gira=(-14, 0, 0))
    v.cubo('head', 'massa', (-5, 30.5, -0.5), (5, 35.5, 5.5), ciocche, decora=tirati)
    v.due('head', 'tempia', (-5, 31.5, -4.5), (-4, 34.5, -0.5), ciocche, decora=tirati)
    v.cubo('head', 'nuca', (-4, 28, 3), (4, 31, 6), ciocche, gira=(-12, 0, 0))
    v.cubo('head', 'punta', (-2.5, 26, 4), (2.5, 28, 6), ciocche, decora=orlo, gira=(-16, 0, 0))
    return v


def mossi():
    """Di media lunghezza e spettinati: coprono le orecchie e le punte si voltano in fuori."""
    v = Vestito('abito_capelli_mossi')
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), onde)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.cubo('head', 'chioma', (-5, 29.5, -1), (5, 35.5, 5), onde, decora=orlo)
    for nome, da, a, gira in (
            ('fronte_l', (-5, 34.5, -6), (0, 37.5, -3), (0, 0, 8)),
            ('fronte_r', (-0.5, 34.5, -5.5), (4.5, 37.5, -2.5), (0, 0, -10)),
            ('orecchio_l', (-6.5, 31.5, -3.5), (-3.5, 35.5, -0.5), (0, 0, -10)),
            ('orecchio_r', (3.5, 31, -3), (6.5, 35, 0), (0, 0, 14)),
            ('punta_l', (-7, 29, -1.5), (-4, 33, 2.5), (0, 0, -20)),
            ('punta_r', (4, 29.5, -1), (7, 33.5, 3), (0, 0, 24)),
            ('nuca_l', (-5.5, 28.5, 3), (-1.5, 32.5, 6), (-18, 0, -14)),
            ('nuca_r', (-0.5, 28, 3), (4.5, 32, 6), (-22, 0, 12)),
            ('cima', (-3, 35.5, -2), (3, 38.5, 3), (8, 10, -8)),
            ('cima_dietro', (-4.5, 33.5, 2.5), (1.5, 37.5, 6.5), (18, 0, 10))):
        v.cubo('head', nome, da, a, onde, gira=gira)
    return v


def mezza_coda():
    """Da guerriero: sopra un codino corto legato col cuoio, sotto sciolti fino alle spalle, a ciocche disuguali."""
    v = Vestito('abito_capelli_mezza_coda')
    for nome, (x, y, z), fondo, gira in (('left', (-4, 32, 3.5), 27, (-6, 0, -8)), ('back', (-0.5, 32, 4.5), 26, (-6, 0, 2)), ('right', (3.5, 32.5, 3.5), 27.5, (-6, 0, 9))):
        centro = (x, (y + fondo) / 2, z)
        v.catena(nome, punta((x, y, z), gira, centro), punta((x, fondo, z), gira, centro))

    def legaccio(lato, t, c):
        t.rett(0, 0, t.w, t.h, CUOIO[2])
        t.rett(0, 0, t.w, 1, CUOIO[0])
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche, decora=tirati)
    v.accorcia('calotta', dietro='calotta_dietro')
    v.due('head', 'ciocca', (-5, 29.5, -4), (-4, 34.5, -1), ciocche, decora=orlo)
    v.cubo('head', 'chioma', (-5, 29.5, -1), (5, 33.5, 5), ciocche)
    v.cubo('hair_left_1', 'sciolti_1', (-5.5, 27, 2), (-2.5, 32, 5), ciocche, decora=orlo, gira=(-6, 0, -8))
    v.cubo('hair_back_1', 'sciolti_2', (-2.5, 26, 3.5), (1.5, 32, 5.5), ciocche, decora=orlo, gira=(-6, 0, 2))
    v.cubo('hair_right_1', 'sciolti_3', (2, 27.5, 2), (5, 32.5, 5), ciocche, decora=orlo, gira=(-6, 0, 9))
    v.cubo('head', 'legaccio', (-1.5, 35.5, 2), (1.5, 37.5, 4), ciocche, decora=legaccio, gira=(30, 0, 0))
    v.cubo('head', 'codino', (-2, 36.5, 3), (2, 39.5, 6), ciocche, gira=(30, 0, 0))
    v.cubo('head', 'codino_punta', (-1.5, 34, 5.5), (1.5, 38, 7.5), ciocche, decora=orlo, gira=(-10, 0, 4))
    return v


def a_corona():
    """Niente in cima: i capelli restano ai lati e sulla nuca, folti sopra le orecchie."""
    v = Vestito('abito_capelli_corona')
    v.cubo('head', 'nuca', (-5, 29.5, 2.5), (5, 33.5, 5.5), ciocche, decora=orlo)
    v.due('head', 'lato', (-5.5, 30.5, -1.5), (-3.5, 33.5, 2.5), ciocche, decora=orlo)
    v.due('head', 'sbuffo', (-6, 31, -0.5), (-4, 34, 3.5), ciocche, gira=(0, 6, 6))
    v.due('head', 'basetta', (-4.5, 29.5, -3.5), (-3.5, 32.5, -1.5), ciocche, decora=orlo)
    return v


VESTITI = (capelli_corti, capelli_lunghi, treccia, cresta, coda_alta, chignon, due_trecce, ricci, caschetto, dreadlock, taglio_rasato, ciuffo,
           all_indietro, mossi, mezza_coda, a_corona, camicia, tunica, gilet, pantaloni, brache, gonnellino, scarpe_basse, stivali)


def tavolozza():
    """I toni della pelle chiara e i quattro toni chiave in tavolozza.json; i colori degli altri restano com'erano."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('tinta, ')]
    voci = [v for v in voci if not v['name'].startswith('pelle chiara ')]
    voci += [{'color': c, 'name': f'pelle chiara {i}'} for i, c in enumerate(PELLE_CHIARA, 1)]
    voci += [{'color': c, 'name': f'tinta, {n}'} for c, n in zip(TINTA, ('chiaro', 'principale', 'scuro', 'più scuro'))]
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


if __name__ == '__main__':
    tavolozza()
    for vestito in VESTITI:
        modello = vestito()
        modello.scrivi()
        giunti = sum(c['name'].startswith('giunto_') for _, c in modello.cubi)
        facce = sum(f['texture'] is not None for _, c in modello.cubi for f in c['faces'].values())
        print(modello.nome, 2 * facce + 24 * giunti, 'triangoli', sum(t.w * t.h for t, _ in modello.toppe), 'texel')
