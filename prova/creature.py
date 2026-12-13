"""Gli attrezzi per disegnare una creatura (SNZ-5): corpo, texture, animazioni e misure. Li usa genera_goblin.py.

Una creatura ripete le 15 ossa di base.bbmodel, coi suoi pivot, e può averne in più (orecchie, arma). Le animazioni si scrivono
per pose: dove stanno bacino e piedi, quanto girano busto, testa e braccia. Coscia, ginocchio e caviglia si ricavano dai
piedi, così a terra non scivolano. Una chiave resta solo dove serve (SCARTO_*). Solo libreria standard.
"""
import itertools
import json
import math
import os
import uuid

from genera_ambienti import CARTELLA, LATI, T, Toppa, scrivi_png
from genera_vestiti import Vestito

FPS = 30
PADRI = {'pelvis': None, 'torso': 'pelvis', 'head': 'torso', 'upper_arm_l': 'torso', 'forearm_l': 'upper_arm_l', 'hand_l': 'forearm_l',
         'upper_arm_r': 'torso', 'forearm_r': 'upper_arm_r', 'hand_r': 'forearm_r', 'thigh_l': 'pelvis', 'shin_l': 'thigh_l', 'foot_l': 'shin_l',
         'thigh_r': 'pelvis', 'shin_r': 'thigh_r', 'foot_r': 'shin_r'}
LIMITI = {'torso': 15, 'head': 30, 'hand_l': 60, 'hand_r': 60}   # BendLimits; gli altri 90
SCARTO_GRADI, SCARTO_UNITA = 0.25, 0.02
ZERO = (0.0, 0.0, 0.0)
GINOCCHIO = 89.0    # quanto si chiude al più, un filo sotto il limite
SUOLA = -7.0, 2.0   # la punta e il tallone, in z dalla caviglia


# ---- matrici ------------------------------------------------------------------------------------------------------

def matrice(g):
    """Rz · Ry · Rx, come Blockbench e il gioco."""
    (cx, sx), (cy, sy), (cz, sz) = ((math.cos(math.radians(v)), math.sin(math.radians(v))) for v in g)
    return ((cz * cy, cz * sy * sx - sz * cx, cz * sy * cx + sz * sx), (sz * cy, sz * sy * sx + cz * cx, sz * sy * cx - cz * sx), (-sy, cy * sx, cy * cx))


def per(a, b):
    return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def gira(m, v):
    return tuple(sum(m[i][k] * v[k] for k in range(3)) for i in range(3))


def inversa(m):
    return tuple(zip(*m))


def gradi(m):
    y = math.asin(max(-1.0, min(1.0, -m[2][0])))
    return math.degrees(math.atan2(m[2][1], m[2][2])), math.degrees(y), math.degrees(math.atan2(m[1][0], m[0][0]))


def vicini(g, prima):
    """Gli stessi gradi scritti nel modo più vicino a quelli di prima: fra due chiavi s'interpolano i gradi, e un salto farebbe girare l'osso."""
    modi = (g, (g[0] + 180, 180 - g[1], g[2] + 180))
    modi = [tuple(v + 360 * round((p - v) / 360) for v, p in zip(m, prima)) for m in modi]
    return min(modi, key=lambda m: math.dist(m, prima))


def angolo(g):
    """Quanto gira in tutto, in gradi: è ciò che guarda BendLimits."""
    m = matrice(g)
    return math.degrees(math.acos(max(-1.0, min(1.0, (m[0][0] + m[1][1] + m[2][2] - 1) / 2))))


def parte(m, t):
    """Una frazione `t` di un giro, attorno allo stesso asse."""
    intero = math.radians(angolo(gradi(m)))
    if intero < 1e-6:
        return m
    assert intero < math.pi - 1e-3, 'mezzo giro esatto: l’asse non si sa'
    x, y, z = (v / (2 * math.sin(intero)) for v in (m[2][1] - m[1][2], m[0][2] - m[2][0], m[1][0] - m[0][1]))
    s, c = math.sin(intero * t), math.cos(intero * t)
    u = 1 - c
    return ((c + x * x * u, x * y * u - z * s, x * z * u + y * s), (y * x * u + z * s, c + y * y * u, y * z * u - x * s), (z * x * u - y * s, z * y * u + x * s, c + z * z * u))


def piu(a, b):
    return tuple(x + y for x, y in zip(a, b))


def meno(a, b):
    return tuple(x - y for x, y in zip(a, b))


# ---- andature fra due pose ----------------------------------------------------------------------------------------

ANDATURE = {'dolce': lambda t: t * t * (3 - 2 * t), 'parte': lambda t: t * t, 'arriva': lambda t: 1 - (1 - t) ** 2, 'dritta': lambda t: t}


def mischia(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


# ---- la creatura ----------------------------------------------------------------------------------------------------

class GambaImpossibile(ValueError):
    """Il piede è troppo vicino all'anca (`corta`), o troppo lontano."""

    def __init__(self, corta, testo):
        super().__init__(testo)
        self.corta = corta


class Creatura(Vestito):
    """Un modello intero. `perni`: osso -> pivot, quelli di destra si ricavano a specchio; `extra`: osso in più -> padre."""

    def __init__(self, nome, perni, extra=None, lato=128):
        super().__init__(nome, lato)
        self.padri = {**PADRI, **(extra or {})}
        self.perni = {}
        for osso, p in perni.items():
            if osso in self.padri:
                self.perni[osso] = tuple(map(float, p))
            else:
                self.perni[osso + '_l'], self.perni[osso + '_r'] = (tuple(map(float, p)), (-float(p[0]), float(p[1]), float(p[2])))
        assert set(self.perni) == set(self.padri), set(self.perni) ^ set(self.padri)
        self.accese, self.animazioni, self.tagli = [], [], {}

    def acceso(self, osso, nome, da, a, toni, gira=None):
        """Un pezzo che fa luce da sé: le sue facce stanno nella texture _emissivo."""
        prima = len(self.toppe)
        self.cubo(osso, nome, da, a, lambda w, h, r, c: brace(w, h, c), toni, gira=gira)
        self.accese += self.toppe[prima:]
        del self.toppe[prima:]

    # ---- il file ----

    def scrivi(self, cartella=CARTELLA):
        tele = [(self.nome, self.stendi())]
        if self.accese:
            toppe, lato = self.toppe, self.lato
            self.toppe, self.lato = self.accese, 16
            tele.append((self.nome + '_emissivo', self.stendi()))
            self.toppe, self.lato = toppe, lato
            for _, faccia in self.accese:
                faccia['texture'] = 1
        for nome, tela in tele:
            scrivi_png(os.path.join(cartella, nome + '.png'), tela)

        def ramo(osso):
            figli = [ramo(o) for o, padre in self.padri.items() if padre == osso]
            return {'children': figli + [c['uuid'] for o, c in self.cubi if o == osso], 'uuid': self.uuid('osso ' + osso)}
        comuni = {'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'rotation': [0, 0, 0], 'visibility': True}
        modello = {
            'ai_agents': 'claude-code', 'ai_used': True, 'animations': [self.animazione(*a) for a in self.animazioni],
            'elements': [c for _, c in self.cubi],
            'groups': [{**comuni, 'name': o, 'origin': [tondo(v) for v in self.perni[o]], 'uuid': self.uuid('osso ' + o)} for o in self.padri],
            'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': self.nome, 'outliner': [ramo('pelvis')],
            'resolution': {'height': self.lato, 'width': self.lato},
            'textures': [{'folder': '', 'height': t.h, 'id': str(i), 'internal': True, 'name': n + '.png', 'relative_path': n + '.png',
                          'render_mode': 'emissive' if i else 'default', 'saved': True, 'uuid': self.uuid(n + '.png'), 'uv_height': t.h,
                          'uv_width': t.w, 'visible': True, 'width': t.w, 'wrap_mode': 'limited'} for i, (n, t) in enumerate(tele)]}
        with open(os.path.join(cartella, self.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))

    def animazione(self, nome, pose, ciclo):
        """`pose`: una per campione, la prima e l'ultima comprese."""
        animatori = {}
        for osso in self.padri:
            chiavi = []
            for canale, scarto in (('rotation', SCARTO_GRADI), ('position', SCARTO_UNITA)):
                valori = [p.get(osso, {}).get(canale, ZERO) for p in pose]
                if max(abs(v) for tre in valori for v in tre) < 0.005:
                    continue
                for i in essenziali(valori, scarto):
                    x, y, z = (round(v, 2) + 0.0 for v in valori[i])
                    chiavi.append({'channel': canale, 'color': -1, 'data_points': [{'x': x, 'y': y, 'z': z}], 'interpolation': 'linear',
                                   'time': round(i / FPS, 4), 'uuid': self.uuid(f'{nome}/{osso}/{canale}/{i}')})
            if chiavi:
                animatori[self.uuid('osso ' + osso)] = {'keyframes': chiavi, 'name': osso, 'type': 'bone'}
        return {'anim_time_update': '', 'animators': animatori, 'blend_weight': '', 'length': round((len(pose) - 1) / FPS, 4), 'loop': ciclo,
                'loop_delay': '', 'name': nome, 'override': False, 'snapping': FPS, 'start_delay': '', 'uuid': self.uuid('animazione ' + nome)}

    # ---- dove sta ogni cosa ----

    def mondo(self, posa):
        """Osso -> (rotazione, dove sta il suo pivot)."""
        fuori = {}
        for osso, padre in self.padri.items():
            chi = posa.get(osso, {})
            r, scarto = matrice(chi.get('rotation', ZERO)), chi.get('position', ZERO)
            if padre is None:
                fuori[osso] = r, piu(self.perni[osso], scarto)
            else:
                rp, pp = fuori[padre]
                fuori[osso] = per(rp, r), piu(pp, gira(rp, piu(meno(self.perni[osso], self.perni[padre]), scarto)))
        return fuori

    def vertici(self, posa, quali=lambda osso: True):
        """(osso, cubo, gli otto vertici). I giunti si contano rigidi, col figlio."""
        mondo = self.mondo(posa)
        for osso, c in self.cubi:
            if quali(osso):
                r, p = mondo[osso]
                perno = self.perni[osso]
                yield osso, c['name'], [piu(p, gira(r, meno(v, perno))) for v in spigoli(c)]

    def basso(self, posa, quali=lambda osso: True):
        return min(v[1] for _, _, otto in self.vertici(posa, quali) for v in otto)

    # ---- dalle pose alle ossa ----

    def gamba(self, posa, lato, piede):
        """Coscia, ginocchio e caviglia perché il piede stia lì. `piede`: x e z della caviglia dal riposo, in mezzo quanto è alta da terra la
        suola nel suo punto più basso, e quanto gira in x e in y."""
        anca, ginocchio, caviglia = (self.perni[f'{o}_{lato}'] for o in ('thigh', 'shin', 'foot'))
        coscia, stinco = anca[1] - ginocchio[1], ginocchio[1] - caviglia[1]
        r, p = matrice(posa['pelvis']['rotation']), piu(self.perni['pelvis'], posa['pelvis']['position'])
        d = gira(inversa(r), meno(piu(caviglia, (piede[0], piede[1] + self.rialzo(piede[3]), piede[2])), piu(p, gira(r, meno(anca, self.perni['pelvis'])))))
        lungo = math.sqrt(sum(v * v for v in d))
        corto = math.sqrt(coscia ** 2 + stinco ** 2 + 2 * coscia * stinco * math.cos(math.radians(GINOCCHIO)))
        if not corto - 1e-6 <= lungo <= coscia + stinco + 1e-6:
            raise GambaImpossibile(lungo < corto, f'{self.nome}, gamba {lato}: dovrebbe essere lunga {lungo:.2f} unità, e va da {corto:.2f} a {coscia + stinco:.2f} (piede {piede})')
        k = -math.acos(max(-1.0, min(1.0, (lungo ** 2 - coscia ** 2 - stinco ** 2) / (2 * coscia * stinco))))
        vy, vz = -coscia - stinco * math.cos(k), -stinco * math.sin(k)
        a = math.atan2(d[2], -math.hypot(d[0], d[1])) - math.atan2(vz, vy)
        g_coscia = (math.degrees((a + math.pi) % math.tau - math.pi), 0.0, math.degrees(math.atan2(d[0], -d[1])))
        g_stinco = (math.degrees(k), 0.0, 0.0)
        prima = per(per(r, matrice(g_coscia)), matrice(g_stinco))
        return g_coscia, g_stinco, gradi(per(inversa(prima), matrice((piede[3], piede[4], 0.0))))

    def rialzo(self, g):
        """Di quanto sale la caviglia se il piede gira di `g` gradi e la suola resta a terra, sulla punta o sul tallone."""
        s, c = math.sin(math.radians(g)), math.cos(math.radians(g))
        return max(self.perni['foot_l'][1] * c + z * s for z in SUOLA) - self.perni['foot_l'][1]

    def ossa(self, c):
        """Dai comandi di una posa alle rotazioni. I piedi dicono dove stanno (`piede_l`), o le gambe quanto girano (`gamba_l`: i nove gradi)."""
        posa = {'pelvis': {'rotation': c['bacino'][3:], 'position': c['bacino'][:3]}, 'torso': {'rotation': c['busto']}, 'head': {'rotation': c['testa'], 'position': c.get('collo', ZERO)}}
        for lato in 'lr':
            for pezzo, voce in (('upper_arm', 'braccio'), ('forearm', 'gomito'), ('hand', 'mano')):
                posa[f'{pezzo}_{lato}'] = {'rotation': c[f'{voce}_{lato}']}
            posa[f'upper_arm_{lato}']['position'] = c.get(f'spalla_{lato}', ZERO)     # la spalla che rientra nel petto, o ne esce
            if f'gamba_{lato}' in c:
                nove = c[f'gamba_{lato}']
                tre = nove[:3], nove[3:6], nove[6:]
            else:
                tre = self.gamba(posa, lato, c[f'piede_{lato}'])
            for pezzo, g in zip(('thigh', 'shin', 'foot'), tre):
                posa[f'{pezzo}_{lato}'] = {'rotation': g}
            if f'ear_{lato}' in self.padri:
                posa[f'ear_{lato}'] = {'rotation': c.get(f'orecchio_{lato}', ZERO)}
        if 'weapon' in self.padri:
            posa['weapon'] = {'rotation': c.get('arma', ZERO)}
        if 'a_terra' in c:
            # Il corpo poggia sul pavimento col suo punto più basso, o ci sta sopra di tanto. Braccia e orecchie no: si piegano loro.
            x, y, z = posa['pelvis']['position']
            posa['pelvis']['position'] = x, y + c['a_terra'][0] - self.basso(posa, lambda o: not o.startswith(('weapon', 'ear', 'forearm', 'hand'))), z
        return posa

    def film(self, chiavi):
        """Una posa per campione, dalle chiavi (campione, andatura per arrivarci, comandi). Dove una delle due pose ha le gambe in gradi, anche l'altra."""
        fuori = []
        for (da, _, prima), (a, andatura, dopo) in zip(chiavi, chiavi[1:]):
            prima, dopo = dict(prima), dict(dopo)
            for lato in 'lr':
                if f'gamba_{lato}' in prima or f'gamba_{lato}' in dopo:
                    for c in (prima, dopo):
                        if f'gamba_{lato}' not in c:
                            o = self.ossa({k: v for k, v in c.items() if k != 'a_terra'})
                            c[f'gamba_{lato}'] = sum((o[f'{p}_{lato}']['rotation'] for p in ('thigh', 'shin', 'foot')), ())
            if 'a_terra' in dopo and 'a_terra' not in prima:
                prima['a_terra'] = (0.0,)
            for i in range(da, a + (a == chiavi[-1][0])):
                t = ANDATURE[andatura]((i - da) / (a - da))
                c = {k: mischia(prima.get(k, ZERO), v, t) for k, v in dopo.items() if not (k.startswith('piede') and f'gamba_{k[-1]}' in dopo)}
                # Un piede che cambia posto si alza, quanto il ginocchio permette.
                passi = {k: (v, min(1.6, 0.3 * math.dist(prima[k][:3], dopo[k][:3])) * math.sin(math.pi * t)) for k, v in c.items() if k.startswith('piede')}
                # Se non basta il corpo si rialza di un soffio.
                for quanto, su in [(1, 0), (0.75, 0), (0.5, 0), (0.25, 0)] + [(0, 0.04 * k) for k in range(16)]:
                    c.update({k: (v[0], v[1] + quanto * alto, *v[2:]) for k, (v, alto) in passi.items()})
                    try:
                        fuori.append(self.ossa({**c, 'bacino': (c['bacino'][0], c['bacino'][1] + su, *c['bacino'][2:])}))
                        break
                    except GambaImpossibile as e:
                        if not e.corta or su > 0.59:
                            raise
        return fuori


def tondo(v):
    return int(v) if v == int(v) else v


def spigoli(c):
    r = matrice(c['rotation'])
    return [piu(c['origin'], gira(r, meno((x, y, z), c['origin']))) for x in (c['from'][0], c['to'][0]) for y in (c['from'][1], c['to'][1]) for z in (c['from'][2], c['to'][2])]


def essenziali(valori, scarto):
    """I campioni da tenere perché in mezzo, andando dritti, non si sbagli più di `scarto`."""
    tenuti, da = [0], 0
    if all(max(abs(a - b) for a, b in zip(v, valori[0])) <= scarto / 4 for v in valori):
        return tenuti
    while da < len(valori) - 1:
        a = da + 1
        while a + 1 < len(valori) and all(abs(x - y) <= scarto for i in range(da + 1, a + 1)
                                          for x, y in zip(valori[i], mischia(valori[da], valori[a + 1], (i - da) / (a + 1 - da)))):
            a += 1
        tenuti.append(a)
        da = a
    return tenuti


# ---- il passo -----------------------------------------------------------------------------------------------------

class Passo:
    """La strada di un piede in un ciclo di camminata: quanto è alta la suola, la z della caviglia, i gradi. A terra scorre sempre alla stessa
    velocità, e alla fine dell'appoggio gira sulla punta."""

    def __init__(self, strada, appoggio, arrivo, tallone, alzata, caviglia=2.0):
        self.strada, self.appoggio, self.arrivo, self.tallone, self.alzata, self.caviglia = strada, appoggio, arrivo, tallone, alzata, caviglia

    def a_terra(self, t):
        """`t` da 0 a 1 nell'appoggio."""
        g = self.tallone * ANDATURE['dolce'](min(1, max(0, (t - 0.5) / 0.5)))
        s, c = math.sin(math.radians(g)), math.cos(math.radians(g))
        return 0.0, self.arrivo + SUOLA[0] + self.strada * self.appoggio * t + self.caviglia * s - SUOLA[0] * c, g

    def piede(self, fase):
        """`fase`: da quanti cicli è arrivato a terra."""
        fase %= 1.0
        if fase <= self.appoggio:
            return self.a_terra(fase / self.appoggio)
        t = (fase - self.appoggio) / (1 - self.appoggio)
        (_, z0, g0), (_, z1, g1) = self.a_terra(1), self.a_terra(0)
        v, dolce = self.strada * (1 - self.appoggio), ANDATURE['dolce']
        z = (2 * t ** 3 - 3 * t ** 2 + 1) * z0 + (t ** 3 - 2 * t ** 2 + t) * v + (3 * t ** 2 - 2 * t ** 3) * z1 + (t ** 3 - t ** 2) * v
        return self.alzata * math.sin(math.pi * t) ** 1.3, z, g0 + (g1 - g0) * dolce(min(1, t / 0.6)) + 12 * math.sin(math.pi * dolce(max(0, (t - 0.4) / 0.6)))


# ---- superfici ------------------------------------------------------------------------------------------------------

def brace(w, h, c):
    t = Toppa(w, h, c[1])
    t.rett(0, h - 1, w, 1, c[2])
    t.punto(0, 0, c[0])
    return t


def pelle(w, h, r, c):
    """Macchie di due texel, una su quattro più chiara e una su quattro più scura (STILE-VOXEL 4.2), e l'orlo in basso in ombra."""
    t = Toppa(w, h, c[1])
    for y in range(-r.randint(0, 1), h, 2):
        for x in range(-r.randint(0, 1), w, 2):
            t.rett(x, y, 2, 2, c[r.choice((0, 1, 1, 2))])
    return t


def metallo(w, h, r, c):
    """Ferro raccolto: lastre appena diverse, graffi chiari, ruggine negli angoli."""
    ruggine = T['rame'][0], T['terracotta'][0]
    t = Toppa(w, h, c[1])
    for _ in range(max(1, w * h // 10)):
        t.rett(r.randint(-1, w - 1), r.randint(-1, h - 1), r.randint(2, 4), r.randint(1, 2), c[r.choice((0, 2, 2, 1))])
    for _ in range(w * h // 14):
        t.punto(r.choice((0, w - 1, r.randrange(w))), r.randrange(h // 2, h), r.choice(ruggine))
    return t


def corda(w, h, r, c):
    t = Toppa(w, h, c[1])
    for y in range(h):
        for x in range(w):
            t.punto(x, y, c[(0, 2, 1)[(x + y) % 3]])
    return t


# ---- le misure ------------------------------------------------------------------------------------------------------

def dentro(m, posa, chi, dove, passo=0.5, margine=0.35):
    """Quanti punti dei cubi dell'osso `chi` stanno dentro un cubo delle ossa `dove`, più sotto di `margine`, e in quali cubi."""
    mondo, colpiti, nomi = m.mondo(posa), 0, set()
    r, p = mondo[chi]
    # Di ogni scatola: il giro che porta un punto del mondo nei suoi assi, dove ci finisce il suo centro, e mezzo lato.
    scatole = []
    for o, c in m.cubi:
        if o in dove:
            rs = per(mondo[o][0], matrice(c['rotation']))
            mezzo = [(b - a) / 2 for a, b in zip(c['from'], c['to'])]
            centro = piu(c['origin'], gira(matrice(c['rotation']), meno([(a + b) / 2 for a, b in zip(c['from'], c['to'])], c['origin'])))
            scatole.append((c['name'], inversa(rs), piu(mondo[o][1], gira(mondo[o][0], meno(centro, m.perni[o]))), mezzo, sum(v * v for v in mezzo)))
    for osso, c in m.cubi:
        if osso != chi:
            continue
        rc, n = matrice(c['rotation']), [max(1, round((b - a) / passo)) for a, b in zip(c['from'], c['to'])]
        for i, j, k in itertools.product(*(range(v + 1) for v in n)):
            v = tuple(a + (b - a) * q / s for a, b, q, s in zip(c['from'], c['to'], (i, j, k), n))
            v = piu(p, gira(r, meno(piu(c['origin'], gira(rc, meno(v, c['origin']))), m.perni[chi])))
            for nome, ri, centro, mezzo, raggio in scatole:
                d = meno(v, centro)
                if d[0] * d[0] + d[1] * d[1] + d[2] * d[2] < raggio and all(abs(w) < h - margine for w, h in zip(gira(ri, d), mezzo)):
                    colpiti += 1
                    nomi.add(nome)
    return colpiti, sorted(nomi)


def triangoli(m):
    return 2 * sum(f['texture'] is not None for _, c in m.cubi for f in c['faces'].values()) + 24 * sum(c['name'].startswith('giunto_') for _, c in m.cubi)


# Ciò che deve appoggiare in chi è morto: ogni pezzo con almeno un punto. Il bacino sta fra due che appoggiano.
A_TERRA = {'busto': ('torso',), 'testa': ('head',), 'braccio sinistro': ('upper_arm_l', 'forearm_l', 'hand_l'), 'braccio destro': ('upper_arm_r', 'forearm_r', 'hand_r'),
           'gamba sinistra': ('thigh_l', 'shin_l', 'foot_l'), 'gamba destra': ('thigh_r', 'shin_r', 'foot_r'), 'arma': ('weapon',)}
UN_CENTIMETRO = 1.0


def steso(m, pose, scala=0.75):
    """La tabella delle quote a fine morte, in centimetri, e che cosa non appoggia. Durante la caduta niente va sotto terra."""
    cm, guai = scala / 16 * 100, []
    quote = {o: m.basso(pose[-1], lambda q: q == o) * cm for o in m.padri}
    print('     quota minima a fine morte, cm:')
    for nome, ossa in A_TERRA.items():
        quota = min(quote[o] for o in ossa)
        tocca = abs(quota) <= UN_CENTIMETRO
        print(f'       {nome:<17}{quota:6.1f}  {"appoggia" if tocca else "NON APPOGGIA"}   ' + ', '.join(f'{o} {quote[o]:.1f}' for o in ossa))
        if not tocca:
            guai.append(f'death: a fine morte {nome} sta a {quota:.1f} cm da terra')
    print('       altre ossa       ' + ', '.join(f'{o} {v:.1f}' for o, v in quote.items() if not any(o in ossa for ossa in A_TERRA.values())))
    sotto = {}
    for i, p in enumerate(pose):
        for o in m.padri:
            quota = m.basso(p, lambda q: q == o) * cm
            if quota < -UN_CENTIMETRO and quota < sotto.get(o, (0, 0))[0]:
                sotto[o] = quota, i
    return guai + [f'death: {o} va sotto terra di {-q:.1f} cm al campione {i}' for o, (q, i) in sotto.items()]


# Da dove si può guardare una faccia: verso ogni parte, in giù solo di poco, perché la camera sta sopra il pavimento.
SGUARDI = [(math.cos(g) * math.cos(e), math.sin(e), math.sin(g) * math.cos(e)) for e in (-0.1, 0.25, 0.6, 0.95, 1.3) for g in (math.tau * i / 16 for i in range(16))]


def scoperto(m, posa, nome, lato, zona=None):
    """Quanti punti di una faccia si vedono da fuori: non stanno dentro un altro cubo, e in qualche direzione niente li copre.
    `zona` è la parte di una faccia laterale che interessa: da z a z, da y a y, in frazioni del cubo."""
    osso, c = next((o, c) for o, c in m.cubi if c['name'] == nome)
    asse, alto = {'east': (0, 1), 'west': (0, 0), 'up': (1, 1), 'down': (1, 0), 'south': (2, 1), 'north': (2, 0)}[lato]
    mondo, fuori, scatole = m.mondo(posa), 0, []
    for altro, s in m.cubi:
        # La scatola coi suoi assi: il giro che ci porta, e il suo perno nel mondo.
        gs = matrice(s['rotation'])
        scatole.append((s is c, inversa(per(mondo[altro][0], gs)), piu(mondo[altro][1], gira(mondo[altro][0], meno(s['origin'], m.perni[altro]))),
                        meno(s['from'], s['origin']), meno(s['to'], s['origin'])))
    normale = gira(mondo[osso][0], [(1 if alto else -1) if i == asse else 0 for i in range(3)])
    sguardi = [d for d in SGUARDI if sum(x * y for x, y in zip(d, normale)) > 0.15]
    for a, b in itertools.product((0.1, 0.5, 0.9), repeat=2):
        q = [a, b]
        if zona:     # su un lato `east` o `west` le due misure sono y e z
            q = [zona[2] + (zona[3] - zona[2]) * a, zona[0] + (zona[1] - zona[0]) * b]
        q.insert(asse, alto)
        v = [x + (y - x) * t for x, y, t in zip(c['from'], c['to'], q)]
        v = piu(mondo[osso][1], gira(mondo[osso][0], meno(v, m.perni[osso])))
        punti = [(r, gira(r, meno(v, perno)), da, al) for suo, r, perno, da, al in scatole if not suo]
        if any(all(x - 0.02 <= w <= y + 0.02 for x, y, w in zip(da, al, p)) for _, p, da, al in punti):
            continue
        fuori += any(not any(colpisce(p, gira(r, d), da, al) for r, p, da, al in punti) for d in sguardi)
    return fuori


def colpisce(p, d, da, al):
    """Se la semiretta da `p` verso `d` entra nella scatola."""
    vicino, lontano = 0.0, math.inf
    for x, v, a, b in zip(p, d, da, al):
        if abs(v) < 1e-9:
            if not a <= x <= b:
                return False
        else:
            t, u = sorted(((a - x) / v, (b - x) / v))
            vicino, lontano = max(vicino, t), min(lontano, u)
    return vicino < lontano


def tagli(m):
    """Ogni taglio di `m.tagli` (osso che si stacca -> cubo e lato sul corpo, cubo e lato sull'arto): le due facce ci sono, sono dalla parte giusta
    e, finché l'arto è attaccato, il rosso non si vede in nessun campione."""
    guai, ossa = [], {c['name']: o for o, c in m.cubi}
    facce = {c['name']: c['faces'] for _, c in m.cubi}
    for osso, (corpo, arto) in m.tagli.items():
        stacca = {osso}
        while True:
            altri = {o for o, p in m.padri.items() if p in stacca} | stacca
            if altri == stacca:
                break
            stacca = altri
        for (cubo, lato, *zona), sua in ((corpo, False), (arto, True)):
            if facce[cubo][lato]['texture'] is None or (ossa[cubo] in stacca) != sua:
                guai.append(f'taglio di {osso}: la faccia {lato} di {cubo} manca, o sta sull’osso sbagliato ({ossa[cubo]})')
            if cubo.startswith('moncone') or zona:     # le altre due facce sono una sull'altra: la cima di un giunto segue l'osso padre
                visti = {n: [i for i, p in enumerate(pose) if scoperto(m, p, cubo, lato, *zona)] for n, pose, _ in m.animazioni}
                if any(visti.values()):
                    guai.append(f'taglio di {osso}: {cubo} si vede con l’arto attaccato, campioni {visti}')
        print(f'     si stacca {osso}: corpo {corpo[0]} ({corpo[1]}), arto {arto[0]} ({arto[1]}); con lui {", ".join(sorted(stacca - {osso})) or "niente altro"}')
    return guai


def misure(m, scala=0.75):
    """Stampa e controlla: i limiti di piega, il pavimento, i passi, l'arma che entra nel corpo."""
    metri, guai = scala / 16, []
    tutti = [v for _, _, otto in m.vertici({}) for v in otto]
    print(f'\n{m.nome}: {len(m.cubi)} cubi, {triangoli(m)} triangoli; a riposo', *(f'{a} {min(v[i] for v in tutti) * metri:.2f}…{max(v[i] for v in tutti) * metri:.2f} m' for i, a in enumerate('xyz')))
    for nome, pose, ciclo in m.animazioni:
        n = len(pose) - 1
        corpo = lambda o: o != 'weapon'
        cime = [max(v[1] for o, _, otto in m.vertici(p, lambda o: o in ('head', 'torso')) for v in otto) for p in pose]
        bassi, arma = [m.basso(p, corpo) for p in pose], [m.basso(p, lambda o: o == 'weapon') for p in pose]
        print(f'  {nome}: {n / FPS:.2f} s ({ciclo}); cima {min(cime) * metri:.2f}…{max(cime) * metri:.2f} m, alla fine {cime[-1] * metri:.2f}; corpo da terra {min(bassi):.2f}…{max(bassi):.2f}, arma {min(arma):.2f} unità')
        for osso in m.padri:
            if osso != 'pelvis':
                al_piu = max(range(n + 1), key=lambda i: angolo(pose[i][osso]['rotation']))
                quanto = angolo(pose[al_piu][osso]['rotation'])
                if quanto > LIMITI.get(osso, 90) - 0.2:
                    guai.append(f'{nome}: {osso} gira di {quanto:.1f}° al campione {al_piu}')
        if min(bassi) < -0.25 or min(arma) < -0.5:
            i = bassi.index(min(bassi))
            chi = min(m.vertici(pose[i], corpo), key=lambda v: min(p[1] for p in v[2]))[1]
            guai.append(f'{nome}: sotto il pavimento, corpo {min(bassi):.2f} al campione {i} ({chi}), arma {min(arma):.2f} al {arma.index(min(arma))}')
        salti = [(max(math.dist(pose[i][o].get('rotation', ZERO), pose[i + 1][o].get('rotation', ZERO)) for o in m.padri), i) for i in range(n)]
        print(f'     il salto più grande fra due campioni: {max(salti)[0]:.0f}° al {max(salti)[1]}')
        if ciclo == 'loop' and max(math.dist(pose[0][o]['rotation'], pose[-1][o]['rotation']) for o in m.padri) > 0.01:
            guai.append(f'{nome}: il ciclo non si chiude')
        for chi, dove in (('weapon', ('head', 'torso', 'pelvis', 'thigh_l', 'thigh_r', 'shin_l', 'shin_r', 'upper_arm_r', 'upper_arm_l', 'ear_l', 'ear_r')),
                          ('hand_r', ('head', 'torso', 'pelvis', 'thigh_r', 'thigh_l')), ('hand_l', ('head', 'torso', 'pelvis', 'thigh_l', 'thigh_r')),
                          ('forearm_l', ('head', 'torso')), ('forearm_r', ('head', 'torso')), ('head', ('foot_l', 'foot_r', 'shin_l', 'shin_r'))):
            trovati = [(i, *dentro(m, pose[i], chi, dove, 1)) for i in range(0, n + 1, 2)]
            trovati = [(i, q, d) for i, q, d in trovati if q]
            if trovati:
                peggio = max(trovati, key=lambda v: v[1])
                print(f'     {chi} entra nel corpo in {len(trovati)} campioni su {n // 2 + 1} ({trovati[0][0]}…{trovati[-1][0]}); al {peggio[0]}: {peggio[1]} punti in', *peggio[2])
        if nome == 'death':
            guai += steso(m, pose, scala)
    guai += tagli(m)
    return guai
