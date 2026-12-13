"""Disegna i vestiti e i capelli (SNZ-120) in gioco/asset/modelli: abito_*.bbmodel e PNG, senza librerie.

Ogni file ripete le ossa di base.bbmodel, coi suoi cubi (ARCHITETTURA 7.4, «I vestiti e l'aspetto»). Le parti da tingere
sono dipinte coi quattro toni chiave 'tinta'; lino, cuoio, lana, fibbie e suole coi loro colori.
Dopo: strumenti/verifica_modelli --correggi, e prova/foglio_vestiti.py per guardarli addosso e cercare la pelle che spunta.
Riscrive i file da capo: chi ne ritocca uno in Blockbench lo toglie prima da VESTITI.

    python prova/genera_vestiti.py
"""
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
PENDENZA = round(math.degrees(math.atan(0.5 / 4)), 3)   # mezza unità in quattro
LATO = {'north': 'davanti', 'south': 'dietro', 'east': 'dentro', 'west': 'fuori'}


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

    def uuid(self, nome):
        return str(uuid.uuid5(uuid.NAMESPACE_URL, f'sanzen/{self.nome}/{nome}'))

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

    def rastremato(self, osso, nome, da, a, *resto, verso='su', lati=FIANCHI, dritti=(), **altro):
        """Una scatola che si stringe di mezza unità per lato verso l'alto (o `verso` 'giu'), fatta di fogli girati: entra
        nel pezzo vicino senza gradino, e nessuna sua faccia è mai sul piano di un'altra. `dritti` sono i lati che restano in piedi."""
        stringe = math.degrees(math.atan(0.5 / (a[1] - da[1]))) * (1 if verso == 'su' else -1)
        y = da[1] if verso == 'su' else a[1]
        fai = self.due if osso not in ('head', 'torso', 'pelvis') else self.cubo
        for lato in lati:
            asse, lontano = {'east': (0, True), 'west': (0, False), 'south': (2, True), 'north': (2, False)}[lato]
            qui, la, perno, gira = list(da), list(a), [da[0], y, 0], [0, 0, 0]
            piano = a[asse] if lontano else da[asse]
            qui[asse], la[asse] = (piano - 1, piano) if lontano else (piano, piano + 1)
            perno[asse] = piano
            if lato not in dritti:
                # Positivo porta la cima verso +z attorno a x, e verso -x attorno a z.
                gira[2 - asse] = round(stringe * (1 if (asse == 0) == lontano else -1), 3)
            fai(osso, f'{nome}_{LATO[lato]}', tuple(qui), tuple(la), *resto, solo=(lato,), gira=tuple(gira), perno=tuple(perno), **altro)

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
        nomi = {g['uuid']: g['name'] for g in BASE['groups']}

        def ramo(nodo):
            osso = nomi[nodo['uuid']]
            figli = [ramo(c) for c in nodo['children'] if isinstance(c, dict)]
            return {'children': figli + [c['uuid'] for o, c in self.cubi if o == osso], 'uuid': self.uuid('osso ' + osso)}
        lato = self.lato
        modello = {
            'ai_agents': 'claude-code', 'ai_used': True, 'elements': [c for _, c in self.cubi],
            'groups': [{**g, 'uuid': self.uuid('osso ' + g['name'])} for g in BASE['groups']],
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
    if lato in FIANCHI:
        y = t.h - 2
        t.rett(0, y, t.w, 1, CUOIO[1])
        t.rett(0, y + 1, t.w, 1, CUOIO[3])
        if lato == 'north':
            t.rett(t.w // 2 - 1, y, 3, 2, ORO[1])
            t.punto(t.w // 2, y + 1, CUOIO[3])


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
# sono a filo, come nel corpo. Dove un pezzo entra nel vicino (la vita e le cosce nel bacino, la manica accanto al petto) si
# stringe, con `Vestito.rastremato`: due scatole a filo che girano una nell'altra sfarfallerebbero sui fianchi.
# I giunti sono alti quanto quelli del corpo, così si piegano insieme. Fra le due gambe c'è posto per uno strato solo: chi
# ne copre un altro lì (lo stivale, il telo del gonnellino) passa da `Vestito.fuori`.

def coscia(v, materia, colori, decora):
    """Dal ginocchio a dentro il bacino. Fino a 14 è dritta: più su, a coscia alzata, entrerebbe nel bacino."""
    v.due('thigh', 'coscia', (-5, 12, -2.5), (0, 14, 2.5), materia, colori, decora=decora, senza=('up',))
    v.rastremato('thigh', 'anca', (-5, 14, -2.5), (0, 18, 2.5), materia, colori, dritti=('east',), decora=decora)
    v.due('thigh', 'anca_cima', (-4.5, 17, -2), (-0.5, 18, 2), materia, colori, solo=('up',))


def gambe(v, materia, colori, con_coscia=True, decora=None, ginocchio=None, fine=orlo):
    decora, fine = insieme(*filter(None, (decora, spacco))), insieme(fine, spacco)
    if con_coscia:
        coscia(v, materia, colori, decora)
    v.due('shin', 'giunto_ginocchio', (-5, 8, -2.5), (0, 12, 2.5), materia, colori, decora=insieme(decora, ginocchio) if ginocchio else decora)
    v.due('shin', 'stinco', (-5, 3, -2.5), (0, 8, 2.5), materia, colori, decora=fine)


def vita(v, decora=cintura_di_cuoio):
    v.cubo('pelvis', 'bacino', (-5, 16, -2.5), (5, 20, 2.5), decora=decora, senza=('up',))
    v.cubo('pelvis', 'bacino_cima', (-4.5, 19, -2.5), (4.5, 20, 2.5), decora=decora, solo=('up',))   # non arriva agli avambracci


def fianchi_del_petto(v, materia, colori, decora):
    """I due lati del petto, che si stringono di tre gradi verso la spalla: il braccio gira più libero, e i capelli lunghi, larghi
    quanto il petto, non sfarfallano."""
    v.due('torso', 'petto_fianco', (-5, 21.5, -3.5), (-4, 27.5, 2.5), materia, colori, solo=('west',), gira=(0, 0, -3), perno=(-5, 21.5, 0), decora=decora)


def busto(v, materia=stoffa, colori=TONI, davanti=None):
    """Il petto, e la vita che si stringe ed entra nel bacino."""
    v.cubo('torso', 'petto', (-5, 21.5, -3.5), (5, 27.5, 2.5), materia, colori, davanti, senza=('east', 'west'))
    fianchi_del_petto(v, materia, colori, davanti)
    v.rastremato('torso', 'addome', (-5, 18.5, -2.5), (5, 21.5, 2.5), materia, colori, verso='giu', decora=testa_in_ombra)


def spalla(v, colori=TONI):
    """La manica fin sopra la spalla. In cima è larga quanto il braccio: alzandolo, lo spigolo non entra nel petto."""
    v.rastremato('upper_arm', 'manica', (-8.5, 23.5, -2), (-4.5, 27.5, 2), stoffa, colori, lati=('north', 'south', 'west'))
    # Dalla parte del petto il foglio è in due, e quello di sopra è stretto: i suoi angoli, correndo, uscirebbero dalla spalla.
    inclina = {'solo': ('east',), 'gira': (0, 0, PENDENZA), 'perno': (-4.5, 23.5, 0)}
    v.due('upper_arm', 'manica_dentro', (-5.5, 23.5, -2), (-4.5, 25.5, 2), stoffa, colori, **inclina)
    v.due('upper_arm', 'manica_dentro_alta', (-5.5, 25.5, -1.5), (-4.5, 27.5, 1.5), stoffa, colori, **inclina)
    v.due('upper_arm', 'manica_cima', (-8, 26.5, -1.5), (-5, 27.5, 1.5), stoffa, colori, solo=('up',))
    # Attorno al pezzo che lega il braccio al petto; il foglio in testa è girato, per stare appena oltre la pelle.
    v.due('upper_arm', 'attaccatura', (-5, 23.5, -1.5), (-4, 26.5, 1.5), stoffa, colori, senza=('east', 'west'))
    v.due('upper_arm', 'attaccatura_testa', (-5, 23.5, -1.5), (-4, 26.5, 1.5), stoffa, colori, solo=('east',), gira=(0, 0, 3), perno=(-4, 26.5, 0))


def orlo_della_manica(v, colori, decora):
    """Il risvolto a mezzo braccio: dalla parte del petto si ferma al braccio, così non ci entra."""
    v.fuori('upper_arm', 'orlo_manica', (-9, 23, -2.5), (-5, 25, 2.5), stoffa, colori, decora=decora)


# ---- sopra -------------------------------------------------------------------------------------------------------

def camicia():
    """Da contadino: il colletto aperto, i lacci, le maniche gonfie sopra il polsino."""
    v = Vestito('abito_sopra_camicia')
    busto(v, davanti=scollo_a_lacci)
    v.due('torso', 'colletto', (-4.5, 25.5, -4.5), (-0.5, 27.5, -3.5), decora=orlo, gira=(0, 0, 14))
    spalla(v)
    v.due('forearm', 'giunto_gomito', (-8.5, 20, -2), (-4.5, 24, 2))
    v.fuori('forearm', 'sbuffo', (-9, 18, -2.5), (-5, 20, 2.5), decora=testa_in_ombra)
    v.due('forearm', 'polsino', (-8.5, 17, -2), (-4.5, 18, 2), colori=TONI[2:] + TONI[3:] + TONI[3:], senza=('up',))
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
    """La cintura in cima alla falda."""
    if lato in FIANCHI:
        t.rett(0, 0, t.w, 1, CUOIO[1])
        t.rett(0, 1, t.w, 1, CUOIO[3])
        t.rett(0, 2, t.w, 1, c[2])
        if lato == 'north':
            t.rett(t.w // 2 - 1, 0, 3, 2, ORO[1])
            t.punto(t.w // 2, 1, CUOIO[3])
    elif lato == 'up':
        t.rett(0, 0, t.w, t.h, CUOIO[2])
    else:
        t.rett(0, 0, t.w, t.h, c[3])


def tunica():
    """La falda della vita sta ferma, a mezza unità dal bacino; i teli davanti e dietro seguono le cosce e si aprono appena
    verso l'orlo. Il sinistro e il destro si toccano fuori dal mezzo, se no si coprirebbero."""
    v = Vestito('abito_sopra_tunica')
    busto(v, davanti=scollo_ricamato)
    spalla(v)
    orlo_della_manica(v, TONI, fascia_ricamata)
    v.due('forearm', 'giunto_gomito', (-8.5, 20, -2), (-4.5, 24, 2), colori=LINO)
    v.due('forearm', 'avambraccio', (-8.5, 17, -2), (-4.5, 20, 2), colori=LINO, decora=orlo)
    v.cubo('pelvis', 'falda', (-5.5, 15, -3), (5.5, 21, 3), decora=cintura_alta, senza=('east', 'west'))
    # I lati rientrano di due gradi: a coscia alzata il gonnellino e le brache, larghi uguale, ci passano accanto.
    v.due('pelvis', 'falda_fianco', (-5.5, 15, -3), (-4.5, 21, 3), decora=cintura_alta, solo=('west',), gira=(0, 0, 2), perno=(-5.5, 21, 0))
    for osso, da, a, gira in (('thigh_l', -5.5, -0.5, -1.5), ('thigh_r', -0.5, 5.5, 1.5)):
        fuori = da if gira < 0 else a
        for nome, z, apre in (('telo_davanti', -3, 7), ('telo_dietro', 2, -7)):
            v.cubo(osso, nome + osso[-2:], (da, 12, z), (a, 15, z + 1), decora=fascia_ricamata, senza=('up',),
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
    v.cubo('torso', 'petto', (-5, 21.5, -3.5), (5, 27.5, 2.5), stoffa, LINO, camicia_sotto, solo=('north',))
    v.cubo('torso', 'gilet', (-5, 21.5, -3.5), (5, 27.5, 2.5), cuoio, decora=schienale, senza=('north', 'east', 'west'))
    fianchi_del_petto(v, cuoio, TONI, schienale)
    v.rastremato('torso', 'addome', (-5, 18.5, -2.5), (5, 21.5, 2.5), stoffa, LINO, verso='giu', lati=('north',), decora=testa_in_ombra)
    v.rastremato('torso', 'fondo_gilet', (-5, 18.5, -2.5), (5, 21.5, 2.5), cuoio, verso='giu', lati=('south', 'east', 'west'))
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
    v.fuori('thigh', 'sbuffo', (-5.5, 11, -3), (-0.5, 14, 3), decora=insieme(orlo, lambda lato, t, c: lato == 'down' and buio_sotto(lato, t, c)))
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
    v.cubo('pelvis', 'fondo', (-2, 13, -1.5), (2, 16, 1.5), pieghe, decora=buio_sotto)
    v.cubo('thigh_l', 'telo_l', (-5.5, 11, -3), (-0.5, 14, 3), pieghe, decora=quadri, senza=('east',))
    v.cubo('thigh_l', 'telo_interno_l', (-1.5, 11, -3), (-0.5, 14, 3), pieghe, decora=quadri, solo=('east',), gira=(0, 0, -2), perno=(-0.5, 8.5, 0))
    v.cubo('thigh_r', 'telo_r', (-0.5, 11, -3), (5.5, 14, 3), pieghe, decora=quadri)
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
            ('ciuffo_tempia', (0.5, 33, -5.5), (4.5, 36, -3.5), (0, 0, -14)),
            ('ciuffo_alto', (-2.5, 35.5, -3), (2.5, 38.5, 1), (-16, 0, 14)),
            ('ciuffo_dietro', (-1, 34.5, 1), (4, 37.5, 5), (22, 12, -10)),
            ('ciuffo_lato', (-5.5, 33.5, -1), (-2.5, 36.5, 4), (8, 0, 18)),
            ('ciuffo_nuca', (-3, 31.5, 3.5), (2, 34.5, 5.5), (-14, 0, 8))):
        v.cubo('head', nome, da, a, ciocche, gira=gira)
    return v


def capelli_lunghi():
    """Sciolti. Fino alle spalle seguono la testa; quelli sulla schiena stanno sul busto, così non lo bucano mai."""
    v = Vestito('abito_capelli_lunghi')
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche)
    v.cubo('head', 'scriminatura', (-3.5, 35, -3.5), (3.5, 37, 3.5), ciocche)
    v.due('head', 'frangia', (-5, 33, -5.5), (0, 36, -3.5), ciocche, gira=(0, 0, 14))
    v.due('head', 'ciocca', (-5.5, 28, -5), (-3.5, 35, 0), ciocche, decora=orlo)
    v.cubo('head', 'chioma', (-5, 27, 0), (5, 34, 5), ciocche, decora=orlo)
    v.cubo('torso', 'capelli_sulla_schiena', (-4.5, 21.5, 3.5), (4.5, 28.5, 5.5), ciocche)
    v.cubo('torso', 'punte', (-3, 19.5, 3.5), (2, 21.5, 5.5), ciocche, decora=orlo)
    return v


def treccia():
    """Tirati indietro, con la treccia che parte alta e pende staccata dalla schiena."""
    v = Vestito('abito_capelli_treccia')

    def tirati(lato, t, c):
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
    v.cubo('head', 'calotta', (-4.5, 32.5, -4.5), (4.5, 36.5, 4.5), ciocche, decora=tirati)
    v.cubo('head', 'nuca', (-4.5, 29.5, 1.5), (4.5, 32.5, 4.5), ciocche, decora=insieme(tirati, orlo))
    v.due('head', 'ciocca', (-5, 29.5, -4), (-4, 33.5, -2), ciocche, decora=orlo)
    v.cubo('head', 'nodo', (-2.5, 32, 4), (2.5, 35, 6), ciocche, decora=nastro)
    v.cubo('head', 'treccia_1', (-2, 30.5, 5.5), (2, 34.5, 8.5), ciocche, decora=intreccio)
    v.cubo('head', 'treccia_2', (-1.5, 28.5, 6), (1.5, 30.5, 8), ciocche, decora=intreccio)
    v.cubo('head', 'treccia_3', (-2, 25.5, 5.5), (2, 28.5, 8.5), ciocche, decora=intreccio)
    v.cubo('head', 'treccia_4', (-1.5, 23.5, 6), (1.5, 25.5, 8), ciocche, decora=intreccio)
    v.cubo('head', 'nastro', (-1, 22.5, 6), (1, 23.5, 8), ciocche, decora=nastro)
    v.cubo('head', 'pennello', (-1.5, 20.5, 5.5), (1.5, 22.5, 8.5), ciocche, decora=orlo)
    return v


VESTITI = (capelli_corti, capelli_lunghi, treccia, camicia, tunica, gilet, pantaloni, brache, gonnellino, scarpe_basse, stivali)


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
