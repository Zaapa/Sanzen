"""Monta coi pezzi amb_* le due scene campione di SNZ-6 e gli edifici di SNZ-109: gioco/scenes/world/sample_camp.tscn e sample_dungeon.tscn.

Serve solo a giudicare lo stile: i luoghi veri li disegnano le card dei .livello. Le celle sono di 1 m, il centro della
cella (i, k) è a (i + 0,5, k + 0,5), si cammina a y = 0 e il terreno occupa la cella sotto.

    python prova/genera_campioni.py [--elenco]

Con --elenco stampa anche ogni cella e arredo della bottega: pezzo, x, y, z in metri dall'angolo, e il giro in gradi.
"""
import math
import os
import random
import re
import sys

from genera_arredi import ALZATA, CATENA, PEDATA

SCENE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco', 'scenes', 'world')


def n(v):
    return f'{round(v, 4):g}'


# Gli scatti al secondo del fuoco stanno in un posto solo, nello shader della fiamma.
with open(os.path.join(SCENE, '..', '..', 'asset', 'materiali', 'fiamma.tres'), encoding='utf-8') as f:
    SCATTI = float(re.search(r'const float SCATTI = ([0-9.]+);', f.read())[1])


# Una luce d'interno si spegne da lontano: oltre 16 m non costa niente.
DA_VICINO = ['distance_fade_enabled = true', 'distance_fade_begin = 12.0', 'distance_fade_shadow = 12.0', 'distance_fade_length = 4.0']
# All'aperto una luce resta accesa, ma da lontano smette di ridisegnare le ombre attorno a sé: oltre 25 m non si distinguono.
OMBRA_DA_VICINO = ['distance_fade_enabled = true', 'distance_fade_begin = 60.0', 'distance_fade_shadow = 22.0', 'distance_fade_length = 10.0']
SENZA_OMBRA = 'cast_shadow = 0'


class Scena:
    def __init__(self, nome, modello=None):
        self.modello = modello  # la radice è questo pezzo, e non un Node3D vuoto
        self.nome, self.risorse, self.sotto, self.nodi = nome, {}, [], []

    def ext(self, tipo, percorso):
        if percorso not in self.risorse:
            self.risorse[percorso] = (tipo, f'{len(self.risorse) + 1}_{os.path.splitext(os.path.basename(percorso))[0]}')
        return f'ExtResource("{self.risorse[percorso][1]}")'

    def sub(self, tipo, nome, righe):
        self.sotto.append(f'[sub_resource type="{tipo}" id="{nome}"]\n' + '\n'.join(righe))
        return f'SubResource("{nome}")'

    def nodo(self, nome, tipo, righe=(), padre='.', istanza=None):
        testa = f'[node name="{nome}"' + (f' type="{tipo}"' if tipo else '') + (f' parent="{padre}"' if padre else '') + (f' instance={istanza}' if istanza else '') + ']'
        self.nodi.append('\n'.join([testa, *righe]))

    def posa(self, x, y, z, gradi=0.0, scala=1.0):
        c, s = math.cos(math.radians(gradi)) * scala, math.sin(math.radians(gradi)) * scala
        return 'transform = Transform3D(' + ', '.join(n(v) for v in (c, 0, s, 0, scala, 0, -s, 0, c, x, y, z)) + ')'

    def distesa(self, nome, pezzo, posti, *righe):
        """Tante copie di un pezzo in un nodo solo (PieceField)."""
        valori = ', '.join(f'{n(x)}, {n(y)}, {n(z)}, {n(g)}' for x, y, z, g in posti)
        self.nodo(nome, 'MultiMeshInstance3D', [*righe, f'script = {self.ext("Script", "res://src/World/PieceField.cs")}',
                                                f'Model = {self.ext("PackedScene", f"res://asset/modelli/{pezzo}.bbmodel")}',
                                                f'Places = PackedVector4Array({valori})'])

    def distesa_a_pezzi(self, nome, pezzo, posti, *righe, coda=''):
        """Come `distesa`, ma un nodo ogni 15 m di lato: Godot scarta un nodo intero, non le sue copie, quindi così ciò che
        sta dietro la camera o lontano dalle ombre non si disegna. Il primo nodo si chiama `nome`, gli altri nome2, nome3…"""
        pezzi = {}
        for posto in posti:
            pezzi.setdefault((posto[0] // 15, posto[2] // 15), []).append(posto)
        for i, quali in enumerate(pezzi.values()):
            self.distesa(nome + (str(i + 1) if i else ''), pezzo, quali, *righe)
            self.nodi[-1] += coda

    def pezzo(self, nome, pezzo, x, y, z, gradi=0.0, scala=1.0):
        """Un pezzo: la sua scena d'aspetto se ce l'ha (ciò che si muove), se no il modello."""
        aspetto = f'scenes/visual/{pezzo}.tscn'
        percorso = aspetto if os.path.exists(os.path.join(SCENE, '..', 'visual', f'{pezzo}.tscn')) else f'asset/modelli/{pezzo}.bbmodel'
        self.nodo(nome, None, [self.posa(x, y, z, gradi, scala)], istanza=self.ext('PackedScene', f'res://{percorso}'))

    def corpo(self, nome, strati, scatole):
        """Un corpo fermo con una forma per voce: una scatola (x0, y0, z0, x1, y1, z1), o i vertici di un solido convesso."""
        self.nodo(nome, 'StaticBody3D', [f'collision_layer = {strati}'])
        for i, voce in enumerate(scatole):
            if isinstance(voce, list):
                forma = self.sub('ConvexPolygonShape3D', f'{nome}_{i + 1}', ['points = PackedVector3Array(' + ', '.join(n(v) for punto in voce for v in punto) + ')'])
                self.nodo(f'Solid{i + 1}', 'CollisionShape3D', [f'shape = {forma}'], padre=nome)
                continue
            x0, y0, z0, x1, y1, z1 = voce
            forma = self.sub('BoxShape3D', f'{nome}_{i + 1}', [f'size = Vector3({n(x1 - x0)}, {n(y1 - y0)}, {n(z1 - z0)})'])
            self.nodo(f'Box{i + 1}', 'CollisionShape3D', [self.posa((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), f'shape = {forma}'], padre=nome)

    def fiammella(self, torcia, x, y, z, energia, raggio, ombra, interno=False):
        """La luce calda di una torcia, che trema: la muove un'animazione della scena, ogni torcia a modo suo. La stessa
        animazione dà il vigore alla fiamma, così si alzano insieme."""
        nome = torcia + 'Light'
        # Il passo è quello della fiamma; ogni torcia ha la sua sequenza, e torna al valore da cui parte.
        r = random.Random(torcia)
        tempi = [i / SCATTI for i in range(17)]
        valori = [1.0] + [round(r.uniform(0.94, 1.05), 3) for _ in tempi[2:]] + [1.0]
        anima = self.sub('Animation', f'Animation_{nome}', [
            'resource_name = "flicker"', f'length = {n(tempi[-1])}', 'loop_mode = 1', 'tracks/0/type = "value"', 'tracks/0/imported = false', 'tracks/0/enabled = true',
            'tracks/0/path = NodePath(".:light_energy")', 'tracks/0/interp = 1', 'tracks/0/loop_wrap = true',
            'tracks/0/keys = {\n"times": PackedFloat32Array(' + ', '.join(map(n, tempi)) + '),\n"transitions": PackedFloat32Array(' + ', '.join('1' for _ in tempi)
            + '),\n"update": 0,\n"values": [' + ', '.join(str(round(v * energia, 3)) for v in valori) + ']\n}',
            'tracks/1/type = "value"', 'tracks/1/imported = false', 'tracks/1/enabled = true',
            f'tracks/1/path = NodePath("../{torcia}/Mesh:instance_shader_parameters/vigore")', 'tracks/1/interp = 1', 'tracks/1/loop_wrap = true',
            'tracks/1/keys = {\n"times": PackedFloat32Array(' + ', '.join(map(n, tempi)) + '),\n"transitions": PackedFloat32Array(' + ', '.join('1' for _ in tempi)
            + '),\n"update": 0,\n"values": [' + ', '.join(str(float(v)) for v in valori) + ']\n}'])
        raccolta = self.sub('AnimationLibrary', f'AnimationLibrary_{nome}', [f'_data = {{\n&"flicker": {anima}\n}}'])
        self.nodo(nome, 'OmniLight3D', [self.posa(x, y, z), 'light_color = Color(1, 0.66, 0.36, 1)', f'light_energy = {n(energia)}',
                                        *(['shadow_enabled = true', 'shadow_bias = 0.05'] if ombra else []), f'omni_range = {n(raggio)}', 'omni_attenuation = 1.2', *(DA_VICINO if interno else OMBRA_DA_VICINO if ombra else [])])
        self.nodo('Flicker', 'AnimationPlayer', [f'libraries = {{\n&"": {raccolta}\n}}', 'autoplay = "flicker"'], padre=nome)

    def scrivi(self):
        radice = f'instance={self.ext("PackedScene", f"res://asset/modelli/{self.modello}.bbmodel")}' if self.modello else 'type="Node3D"'
        testa = f'[gd_scene load_steps={len(self.risorse) + len(self.sotto) + 1} format=3]\n\n'
        risorse = ''.join(f'[ext_resource type="{t}" path="{p}" id="{i}"]\n' for p, (t, i) in self.risorse.items())
        testo = testa + risorse + '\n' + '\n\n'.join(self.sotto) + f'\n\n[node name="{self.nome}" {radice}]\n\n' + '\n\n'.join(self.nodi) + '\n'
        file = {'SampleCamp': 'sample_camp.tscn', 'SampleDungeon': 'sample_dungeon.tscn'}.get(self.nome, f'../visual/{self.modello}.tscn')
        with open(os.path.join(SCENE, file), 'w', encoding='utf-8', newline='\n') as f:
            f.write(testo)



FINE = 47  # dove finisce la piazza, verso +Z
LOTTO = (-30, 13, 35)  # quanto si allarga a ovest: da x, da z, a z


def nel_passaggio(x, z):
    """Dove il sentiero esce dal campo verso la piazza: lì niente alberi né massi."""
    return z > 8 and abs(x) < 3.4


def posto_finestra(lato_muro, lato, primo):
    """Dove sta una finestra di due celle in un edificio quadrato di `lato_muro` celle: x, z e giro del pezzo, che guarda fuori a
    −Z, e le due celle di muro di cui prende il posto, da `primo` in su."""
    ultima = lato_muro - 1
    x, z, gradi = {'davanti': (primo, 0, 0), 'dietro': (primo + 1, ultima, 180), 'sinistra': (0, primo + 1, 90), 'destra': (ultima, primo, -90)}[lato]
    occupa = [(primo + i, 0 if lato == 'davanti' else ultima) if lato in ('davanti', 'dietro') else (0 if lato == 'sinistra' else ultima, primo + i) for i in (0, 1)]
    return x + 0.5, z + 0.5, gradi, occupa


def vetro(s):
    return f'material_override = {s.ext("Material", "res://asset/materiali/vetro.tres")}', SENZA_OMBRA


def casa(s, x0, z0, scatole, ante):
    """Dieci celle per dieci, l'interno di otto per otto alto 4 m, la porta di 2 × 3 m verso −Z. Ogni cella sta in una distesa."""
    celle = {'amb_muro_pietra_chiara': [], 'amb_muro_intonaco': [], 'amb_muro_legno': [], 'amb_finestra': [], 'amb_finestra_vetro': [], 'amb_solaio_legno': [], 'amb_tetto': [], 'amb_tetto_colmo': []}
    r = random.Random(61)

    def metti(pezzo, i, y, k, gradi=0):
        celle[pezzo].append((x0 + i + 0.5, y, z0 + k + 0.5, gradi))
    vani = set()
    for lato, primo in (('davanti', 1), ('davanti', 7), ('sinistra', 2), ('sinistra', 6), ('destra', 2), ('destra', 6), ('dietro', 2), ('dietro', 6)):
        x, z, gradi, occupa = posto_finestra(10, lato, primo)
        vani |= {(i, y, k) for i, k in occupa for y in (1, 2)}
        for pezzo in ('amb_finestra', 'amb_finestra_vetro'):
            celle[pezzo].append((x0 + x, 1, z0 + z, gradi))
    for i in range(10):
        for k in range(10):
            if 0 < i < 9 and 0 < k < 9:
                metti('amb_solaio_legno', i, 4, k)
                metti('amb_solaio_legno', i, -1, k)
                continue
            angolo = i in (0, 9) and k in (0, 9)
            vano = k == 0 and i in (4, 5)
            metti('amb_solaio_legno' if vano else 'amb_muro_pietra_chiara', i, -1, k)
            for y in range(5):
                if vano and y < 3 or (i, y, k) in vani:
                    continue
                if angolo or y == 4 or k == 0 and i in (3, 6) and y < 4 or vano:
                    metti('amb_muro_legno', i, y, k, 90 * r.randint(0, 3))
                elif y == 0:
                    metti('amb_muro_pietra_chiara', i, y, k, 90 * r.randint(0, 3))
                else:
                    metti('amb_muro_intonaco', i, y, k, 90 * r.randint(0, 3))
    for i in range(10):
        for j in range(6):
            metti('amb_tetto', i, 4 + j, j - 1)
            metti('amb_tetto', i, 4 + j, 10 - j, 180)
        celle['amb_tetto_colmo'].append((x0 + i + 0.5, 10, z0 + 5, 0))
        # Il timpano: sui due fianchi intonaco fin sotto la falda.
        if i in (0, 9):
            for j in range(1, 5):
                for k in range(j, 10 - j):
                    if 0 < j < 5:
                        metti('amb_muro_intonaco', i, 4 + j, k, 90 * r.randint(0, 3))
    # Nessuna fessura: ogni cella dell'interno e del vano confina con un'altra cella libera o con una piena.
    piene = {(math.floor(x - x0), y, math.floor(z - z0)) for posti in celle.values() for x, y, z, _ in posti} | vani
    libere = {(i, y, k) for i in range(1, 9) for y in range(4) for k in range(1, 9)} | {(i, y, 0) for i in (4, 5) for y in range(3)}
    for i, y, k in libere:
        for a, b, c in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
            assert (i + a, y + b, k + c) in piene | libere or k + c < 0, f'fessura nella casa in {(i + a, y + b, k + c)}'
    for pezzo, posti in celle.items():
        s.distesa('House' + pezzo.removeprefix('amb_').title().replace('_', ''), pezzo, posti, *(vetro(s) if pezzo == 'amb_finestra_vetro' else []))
    a, b = x0, z0
    # La porta: il telaio nel vano e le due ante aperte in fuori.
    s.pezzo('HouseDoor', 'amb_porta_telaio', a + 4.5, 0, b + 0.5)
    for nome, cardine in (('HouseDoorLeft', -5), ('HouseDoorRight', 21)):
        s.pezzo(nome, 'amb_porta_anta', a + 4.5 + cardine / 16, 0, b + 0.5, 90)
        ante.append(anta_aperta(a + 4.5 + cardine / 16, b + 0.5))
    scatole += [(a, 0, b, a + 4, 5, b + 1), (a + 6, 0, b, a + 10, 5, b + 1), (a + 4, 3, b, a + 6, 5, b + 1), (a, 0, b + 9, a + 10, 5, b + 10),
                (a, 0, b + 1, a + 1, 5, b + 9), (a + 9, 0, b + 1, a + 10, 5, b + 9), (a + 1, 4, b + 1, a + 9, 5, b + 9)]


class Edificio:
    """Un edificio chiuso, in metri suoi: il davanti con la porta a −Z, l'angolo in (0, 0). `gradi` è il giro sul posto."""

    def __init__(self, s, nome, x, z, gradi, scatole, ante):
        self.s, self.nome, self.x, self.z, self.gradi, self.scatole = s, nome, x, z, gradi, scatole
        self.ante, self.ingombri, self.conto = ante, [], {}
        self.piano = 0  # l'altezza a cui si posa ciò che segue
        self.elenco = []  # tutto ciò che c'è, (pezzo, x, y, z, gradi) in metri suoi: è ciò che serve a riscriverlo in un file

    def dove(self, x, z):
        c, d = round(math.cos(math.radians(self.gradi))), round(math.sin(math.radians(self.gradi)))
        return self.x + c * x + d * z, self.z - d * x + c * z

    def corpo(self, x0, y0, z0, x1, y1, z1, dove=None):
        (a, b), (c, d) = self.dove(x0, z0), self.dove(x1, z1)
        (self.scatole if dove is None else dove).append((min(a, c), y0, min(b, d), max(a, c), y1, max(b, d)))

    def solido(self, faccia, da, a, asse='x', dove=None):
        """Un prisma convesso: `faccia` è il suo profilo, (x, y) se va lungo Z e (z, y) se va lungo X."""
        punti = [(u, y, v) if asse == 'z' else (v, y, u) for v in (da, a) for u, y in faccia]
        voce = [(p, y, q) for x, y, z in punti for p, q in [self.dove(x, z)]]
        (self.scatole if dove is None else dove).append(voce)

    def celle(self, pezzo, posti, *righe):
        """Posti in metri suoi: x, y, z, gradi; y dal piano."""
        posti = [(x, y + self.piano, z, g) for x, y, z, g in posti]
        self.elenco += [(pezzo, *posto) for posto in posti]
        fatti = [(*self.dove(x, z), y, g) for x, y, z, g in posti]
        parte = self.nome + pezzo.removeprefix('amb_').title().replace('_', '')
        self.conto[parte] = self.conto.get(parte, 0) + 1
        self.s.distesa(parte + (str(self.conto[parte]) if self.conto[parte] > 1 else ''), pezzo, [(x, y, z, (g + self.gradi) % 360) for x, z, y, g in fatti], *righe)

    def arredo(self, pezzo, *posti, ingombro=None, fino=30, di_altri=False):
        """Arredi uguali in un nodo solo, che da lontano non si disegna. `ingombro` è la collisione vista dal modello, in metri:
        (x0, z0, x1, z1, alto). `di_altri`: fa parte di un altro arredo, come la panca di una tavola: non serve arrivarci."""
        self.celle(pezzo, posti, f'visibility_range_end = {n(fino)}')
        for x, y, z, g in posti if ingombro else ():
            c, d = math.cos(math.radians(g)), math.sin(math.radians(g))
            angoli = [(x + c * a + d * b, z - d * a + c * b) for a in (ingombro[0], ingombro[2]) for b in (ingombro[1], ingombro[3])]
            scatola = (min(a for a, _ in angoli), min(b for _, b in angoli), max(a for a, _ in angoli), max(b for _, b in angoli))
            self.ingombri.append((None if di_altri else pezzo, *scatola))
            self.corpo(scatola[0], y + self.piano, scatola[1], scatola[2], y + self.piano + ingombro[4], scatola[3])

    def oggetti(self, pezzo, *posti):
        """Le cose piccole: senza collisione, senza ombra, e spariscono prima."""
        self.celle(pezzo, posti, 'visibility_range_end = 22', SENZA_OMBRA)

    def lampada(self, nome, x, y, z, energia, raggio):
        a, b = self.dove(x, z)
        self.s.nodo(self.nome + nome, 'OmniLight3D', [self.s.posa(a, y, b), 'light_color = Color(1, 0.74, 0.46, 1)', f'light_energy = {n(energia)}', f'omni_range = {n(raggio)}', 'omni_attenuation = 1.2', *DA_VICINO])

    def si_passa(self, dentro, da):
        """Da `da`, la porta o la cima della scala, si arriva accanto a ogni arredo restando a 1 m da tutti gli altri: fra gli arredi ci sono 2 m."""
        x0, z0, x1, z1 = dentro
        passo = 0.1
        lontano = lambda x, z, b: math.hypot(max(b[1] - x, 0, x - b[3]), max(b[2] - z, 0, z - b[4]))
        liberi = {(i, k) for i in range(int((x1 - x0) / passo) + 1) for k in range(int((z1 - z0) / passo) + 1)
                  for x, z in [(x0 + i * passo, z0 + k * passo)] if min(x - x0, x1 - x, z1 - z) >= 0.99 and all(lontano(x, z, b) >= 0.99 for b in self.ingombri)}
        visti = {min(liberi, key=lambda c: math.hypot(x0 + c[0] * passo - da[0], z0 + c[1] * passo - da[1]))}
        coda = list(visti)
        while coda:
            i, k = coda.pop()
            nuovi = {(i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1)} & liberi - visti
            visti |= nuovi
            coda += nuovi
        for b in (b for b in self.ingombri if b[0]):
            assert min(lontano(x0 + i * passo, z0 + k * passo, b) for i, k in visti) < 1.6, f'{self.nome}: a {b} non si arriva con 2 m di passaggio'
        self.ingombri = []


def anta_aperta(cardine, z):
    """La scatola di un'anta aperta verso −Z: ferma solo la camera, così il vano resta largo 2 m per chi passa."""
    return cardine - 0.125, 0, z - 13 / 16, cardine + 0.125, 2.75, z


# Il soppalco e la sua scala, in metri: chi sale e scende (SNZ-110) legge da qui.
SOPPALCO = 4.5  # dove si cammina; sotto restano 4,1 m
GRADINO, AVANTI = ALZATA / 16, PEDATA / 16  # 25 cm ogni 31: 38,7°
RINGHIERA = 1.0


def bottega_fabbro(s, x, z, gradi, scatole, ante, muretti):
    """14 × 14 celle, l'interno di 12 × 12 aperto fino al tetto, con la camera su un soppalco sopra l'ingresso: si entra
    sotto, poi la stanza si apre fino alle capriate. Portico, canna fumaria di pietra sul retro, tetto d'ardesia con le capriate a vista."""
    e, r = Edificio(s, 'Smith', x, z, gradi, scatole, ante), random.Random(109)
    lato, alto, colmo = 14, 7, 11
    celle, vani = {}, set()

    def metti(pezzo, i, y, k, giro=None):
        celle.setdefault(pezzo, []).append((i + 0.5, y, k + 0.5, 90 * r.randint(0, 3) if giro is None else giro))

    def apri(quale, primo, y, pezzo, basso=0):
        a, b, giro, occupa = posto_finestra(lato, quale, primo)
        vani.update((i, y + d, k) for i, k in occupa for d in (0, 1))
        celle.setdefault(pezzo, []).append((a, y, b, giro))
        celle.setdefault('amb_finestra_vetro', []).append((a, y + basso, b, giro))
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 2), ('sinistra', 10), ('destra', 9), ('dietro', 2), ('dietro', 11)):
        apri(quale, primo, 1, 'amb_finestra')
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 2), ('sinistra', 6), ('sinistra', 10), ('destra', 6), ('dietro', 2), ('dietro', 8)):
        apri(quale, primo, 5, 'amb_finestra_alta', 0.5)  # il davanzale a 1 m dal soppalco
    for i in range(lato):
        for k in range(lato):
            if 0 < i < lato - 1 and 0 < k < lato - 1:
                # Assi dove si vive e si vende, pietra dove si batte il ferro.
                pietra = i >= 7 and k >= 6
                metti('amb_muro_pietra_chiara' if pietra else 'amb_solaio_legno', i, -1, k, None if pietra else 0)
                continue
            angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
            metti('amb_solaio_legno' if vano else 'amb_muro_pietra_chiara', i, -1, k)
            for y in range(alto):
                if vano and y < 3 or (i, y, k) in vani:
                    continue
                palo = angolo or y == 4 or y == 3 and 5 <= i <= 8 and k == 0 or k == 0 and i in (5, 8) or k == 13 and i in (5, 8) or i in (0, 13) and k in (5, 8)
                if y < 2 or angolo and y < 3:
                    metti('amb_muro_pietra_chiara', i, y, k)
                else:
                    metti('amb_muro_legno' if palo else 'amb_muro_intonaco', i, y, k)
    piene = {(math.floor(a), y, math.floor(b)) for posti in celle.values() for a, y, b, _ in posti} | vani
    libere = {(i, y, k) for i in range(1, 13) for y in range(alto) for k in range(1, 13)} | {(i, y, 0) for i in (6, 7) for y in range(3)}
    for i, y, k in libere:
        for a, b, c in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
            assert (i + a, y + b, k + c) in piene | libere or k + c < 0 or y + b == alto, f'fessura nella bottega in {(i + a, y + b, k + c)}'
    # Il tetto: quattro falde di 2 m per parte, coi timpani che chiudono fra muro e falda; una falda in più sopra il portico.
    for i in range(-1, lato + 1):
        for j in range(4):
            for k, giro in ((2 * j - 1, 0), (lato - 2 * j, 180)):
                metti('amb_tetto_ardesia', i, alto + j, k, giro)
                if i in (0, lato - 1) or j == 0 and 0 <= i < lato:
                    metti('amb_timpano_legno', i, alto + j, k, giro)
        metti('amb_tetto_ardesia_colmo', i, colmo, 6.5, 0)
    for i in (0, lato - 1):
        for j in range(4):
            for k in range(2 * j + 1, lato - 1 - 2 * j):
                metti('amb_muro_legno', i, alto + j, k)
    for i in range(3, 11):
        metti('amb_tetto_ardesia', i, 4, -3, 0)
        metti('amb_trave', i, 3, -3, 0)
        for k in (-3, -2, -1):
            metti('amb_sentiero', i, -1, k)
    for i in (3, 10):
        for y in range(4):
            metti('amb_pilastro_legno', i, y, -3, 0)
    # La canna fumaria fuori, sul retro: tre celle larga in basso, una in alto.
    for y in range(colmo):
        for i in (4, 5, 6) if y < 4 else (5,):
            metti('amb_muro_pietra_chiara', i, y, lato)
    metti('amb_comignolo', 5, colmo, lato, 0)
    # Il soppalco: tutto il muro della porta per cinque celle, meno l'arrivo della scala, che sale lungo il muro sinistro dal
    # fondo verso l'ingresso.
    orlo, cima_scala = 6, 4
    for i in range(1, 13):
        for k in range(1, orlo):
            if i > 2 or k < cima_scala:
                metti('amb_soppalco', i, SOPPALCO - 1, k, 90)
    celle['amb_ringhiera'] = [(i + 0.5, SOPPALCO, orlo - 0.1, 0) for i in range(3, 13)] + [(3.1, SOPPALCO, k + 0.5, 90) for k in range(cima_scala, orlo)]
    moduli = round(SOPPALCO / (2 * GRADINO))
    piede = cima_scala + moduli * 2 * AVANTI
    celle['amb_scala'] = [(2.5, i * 2 * GRADINO, piede - i * 2 * AVANTI, 180) for i in range(moduli)]
    for pezzo, posti in celle.items():
        e.celle(pezzo, posti, *(vetro(s) if pezzo == 'amb_finestra_vetro' else [SENZA_OMBRA] if pezzo == 'amb_sentiero' else []))
    assert alto + CATENA / 16 >= SOPPALCO + 3, 'la catena della capriata passa davanti alla camera di chi è sul soppalco'
    e.celle('amb_capriata', [(i, alto, 7, 90) for i in (3.5, 7, 10.5)])

    e.celle('amb_porta_telaio', [(6.5, 0, 0.5, 0)])
    cardini = (6.5 - 5 / 16, 6.5 + 21 / 16)
    e.celle('amb_porta_anta', [(c, 0, 0.5, 90) for c in cardini])
    for c in cardini:
        e.corpo(*anta_aperta(c, 0.5), dove=e.ante)
    e.celle('amb_insegna_fabbro', [(9.8, 1.8, -2.5, 90)])
    cima = alto + 0.75
    for c in ((0, 0, 0, 6, cima, 1), (8, 0, 0, 14, cima, 1), (6, 3, 0, 8, cima, 1), (0, 0, 13, 14, cima, 14), (0, 0, 1, 1, alto, 13), (13, 0, 1, 14, alto, 13), (4, 0, lato, 7, 8, lato + 1), (3, 4, -3, 11, 4.5, 0)):
        e.corpo(*c)
    for i in (0, 13):
        e.solido([(0, alto), (lato, alto), (lato / 2, colmo)], i, i + 1)
    for gronda in (-1, lato + 1):
        e.solido([(gronda, alto - 0.25), (lato / 2, colmo - 0.25), (lato / 2, colmo + 0.5), (gronda, alto + 0.5)], -1, lato + 1)
    for i in (3.5, 10.5):
        e.corpo(i - 0.2, 0, -2.7, i + 0.2, 4, -2.3)
    # Il soppalco regge chi ci cammina; la scala è una rampa, i gradini sono solo disegnati. La ringhiera ferma chi cammina, non
    # la camera.
    sotto = SOPPALCO - 6 / 16
    e.corpo(1, sotto, 1, 13, SOPPALCO, cima_scala)
    e.corpo(3, sotto, cima_scala, 13, SOPPALCO, orlo)
    e.solido([(piede, 0), (cima_scala, SOPPALCO), (cima_scala, SOPPALCO - 0.5), (piede - 0.5 * AVANTI / GRADINO, 0)], 1, 3)
    e.corpo(3, SOPPALCO, orlo - 0.2, 13, SOPPALCO + RINGHIERA, orlo, dove=muretti)
    e.corpo(3, SOPPALCO, cima_scala, 3.2, SOPPALCO + RINGHIERA, orlo, dove=muretti)
    e.solido([(piede, 0), (cima_scala, SOPPALCO), (cima_scala, SOPPALCO + RINGHIERA), (piede, RINGHIERA)], 2.85, 3, dove=muretti)
    e.arredo('amb_colonna', (5.3, 0, orlo - 0.75, 0), (9.7, 0, orlo - 0.75, 0), ingombro=(-0.28, -0.28, 0.28, 0.28, sotto), di_altri=True, fino=60)

    # A sinistra di chi guarda la pianta: la tavola sotto il soppalco, fra due finestre; il deposito nel sottoscala; la cucina in
    # fondo, col banco sotto la finestra e il camino accanto.
    e.ingombri.append(('scala', 1, cima_scala, 3, piede))
    a, b = e.dove(4.5, 12.5)
    s.pezzo('SmithHearth', 'amb_camino', a, 0, b, gradi)
    e.elenco.append(('amb_camino', 4.5, 0, 12.5, 0))
    e.celle('amb_camino_canna', [(4.5, 5 + 1.375 * i, 12.5, 0) for i in range(2)])
    e.ingombri.append(('amb_camino', 4, 11.85, 7, 13))
    e.corpo(4, 0, 11.85, 7, 3, 13)
    e.corpo(4.5, 3, 12.25, 6.5, alto + 0.75, 13)
    e.arredo('amb_tavolo', (2.6, 0, 2.5, 0), ingombro=(-0.45, -0.4, 1.45, 0.45, 0.75))
    e.arredo('amb_panca', (2.6, 0, 1.65, 2), ingombro=(-0.45, -0.25, 1.45, 0.25, 0.5), di_altri=True)
    e.arredo('amb_sedia', (2.5, 0, 3.35, 8), (3.7, 0, 3.4, -14), ingombro=(-0.3, -0.3, 0.3, 0.3, 1.0), di_altri=True)
    e.arredo('amb_sgabello', (1.6, 0, 2.5, 12), ingombro=(-0.25, -0.25, 0.25, 0.25, 0.5), di_altri=True)
    e.arredo('amb_scaffale', (5.4, 0, 1.5, 180), ingombro=(-0.5, -0.15, 1.5, 0.5, 2.2))
    e.arredo('amb_bancone', *((i + 0.5, 0, 12.5, 0) for i in (1, 2, 3)), ingombro=(-0.5, -0.4, 0.5, 0.45, 0.95))
    e.arredo('amb_sgabello', (5.7, 0, 9.3, 35), ingombro=(-0.25, -0.25, 0.25, 0.25, 0.5))
    e.arredo('amb_barile', (2.45, 0, 4.75, 25), (2.5, 0, 5.75, 70), (1.5, 0, 5.2, 5), (1.5, 0, 6.2, 40), ingombro=(-0.4, -0.4, 0.4, 0.4, 1), di_altri=True)
    e.arredo('amb_sacchi', (1.55, 0, 7.1, 15), ingombro=(-0.5, -0.5, 0.5, 0.5, 0.7), di_altri=True)
    e.arredo('amb_legna', (2.5, 0, 7.0, -90), ingombro=(-0.5, -0.25, 0.5, 0.45, 0.8), di_altri=True)
    e.oggetti('amb_pelle', (5.5, 0, 10.6, 0))
    e.oggetti('amb_pane', (3.0, 0.75, 2.45, 10), (3.4, 0.9375, 12.4, 160))
    e.oggetti('amb_tazza', (2.45, 0.75, 2.7, 30), (3.75, 0.75, 2.65, 160), (3.5, 0.75, 2.2, 250), (9.95, 0.9375, 3.35, 80), (2.2, 0.9375, 12.3, 200))
    e.oggetti('amb_candela', (2.4, 0.75, 2.35, 0), (1.6, 0.9375, 12.5, 0))
    e.oggetti('amb_secchio', (3.5, 0, 11.6, 60), (7.9, 0, 8.7, 25))
    e.oggetti('amb_tappeto_rosso', (7.5, 0, 2.3, -90))
    # Davanti a destra vende: il bancone, le armi in mostra sui muri, l'armatura.
    e.arredo('amb_bancone', *((9.7, 0, 1.5 + i, 90) for i in range(4)), ingombro=(-0.5, -0.4, 0.5, 0.45, 0.95))
    e.arredo('amb_rastrelliera', (12.5, 0, 4.4, 90), ingombro=(-0.5, -0.1, 1.5, 0.5, 2.0))
    e.arredo('amb_manichino', (12.4, 0, 7.05, 82), (12.35, 0, 1.75, 130), ingombro=(-0.45, -0.4, 0.45, 0.4, 2.1))
    e.oggetti('amb_scudo', (12.5, 2.6, 4.0, 90), (12.5, 2.5, 5.9, 90), (9.2, 2.5, 1.5, 180))
    e.oggetti('amb_spada', (9.65, 0.9375, 2.5, 84))
    e.oggetti('amb_elmo', (9.75, 0.9375, 4.4, 110))
    e.oggetti('amb_lampada_tavolo', (9.65, 0.9375, 1.4, 10))
    e.oggetti('amb_arazzo', (12.5, 2.6, 8.1, 90), (11.5, 4.6, 12.5, 0), (7.25, 4.6, 12.5, 0))
    # Dietro a destra lavora, sul pavimento di pietra.
    e.arredo('amb_incudine', (8.6, 0, 8.2, -160), ingombro=(-0.4, -0.35, 0.4, 0.35, 0.95))
    e.arredo('amb_vasca', (12.45, 0, 10.5, 90), ingombro=(-0.45, -0.4, 1.45, 0.4, 0.65))
    e.arredo('amb_mola', (9.35, 0, 10.3, 4), ingombro=(-0.5, -0.6, 0.65, 0.6, 1.1))
    e.arredo('amb_botte_lance', (12.5, 0, 8.1, 0), ingombro=(-0.35, -0.35, 0.35, 0.35, 1.2))
    e.oggetti('amb_attrezzi', (12.5, 1.4, 12.5, 90))
    e.oggetti('amb_lingotti', (9.5, 0, 7.5, 35), (9.75, 0.9375, 3.8, 95))
    e.si_passa((1, 1, 13, 13), (7, 1))

    # Sul soppalco dorme: si arriva a sinistra, accanto alla finestra; il letto in mezzo, sopra la porta, fra guardaroba e comodino.
    e.piano = SOPPALCO
    e.ingombri.append((None, 1, cima_scala, 3.2, orlo))
    e.arredo('amb_letto_grande', (7.6, 0, 1.5, 0), ingombro=(-0.9, -0.5, 0.9, 1.65, 0.7))
    e.arredo('amb_comodino', (9.1, 0, 1.55, 180), ingombro=(-0.4, -0.3, 0.4, 0.5, 0.7))
    e.arredo('amb_armadio', (5.6, 0, 1.6, 180), ingombro=(-0.5, -0.25, 1.5, 0.5, 2.4))
    e.arredo('amb_baule', (11.1, 0, 1.6, 180), ingombro=(-0.5, -0.4, 0.5, 0.4, 0.75))
    e.arredo('amb_specchio', (12.5, 0, 3.2, 75), ingombro=(-0.45, -0.25, 0.45, 0.35, 1.8))
    e.arredo('amb_sgabello', (1.6, 0, 1.7, 20), ingombro=(-0.25, -0.25, 0.25, 0.25, 0.5))
    e.oggetti('amb_tappeto_blu', (7.6, 0, 4.2, 4))
    e.oggetti('amb_lampada_tavolo', (9.2, 0.6875, 1.45, 20))
    e.oggetti('amb_libri', (11.1, 0.75, 1.65, 170))
    e.oggetti('amb_quadro', (7.6, 1.5, 1.5, 180), (9.2, 1.5, 1.5, 180))
    e.oggetti('amb_candela', (1.6, 0.5, 1.7, 0))
    e.si_passa((1, 1, 13, orlo), (2, 3))
    e.piano = 0
    # Fuori, sotto il portico: legna e barili.
    e.arredo('amb_legna', (3.6, 0, -0.55, 0), (4.6, 0, -0.5, 0), ingombro=(-0.5, -0.3, 0.5, 0.5, 0.9), fino=60)
    e.arredo('amb_barile', (9.2, 0, -0.6, 12), (10.1, 0, -0.65, 40), ingombro=(-0.4, -0.4, 0.4, 0.4, 1), fino=60)
    # Le luci: il fuoco del camino fa ombra, le altre no. Due lampade pendono dalle capriate dove la stanza è alta e fanno una luce
    # sola; una terza sta sotto il soppalco, sull'ingresso: nessuna passa per dove c'è la testa di chi è di sopra.
    e.oggetti('amb_lampada_soffitto', (10.5, 3.6, 8.8, 12), (7, 3.6, 8.8, 40), (7, sotto - 1.75, 3.2, 20))
    e.oggetti('amb_catena', *((i, 5.5 + 1.125 * j, 8.8, 0) for i in (7, 10.5) for j in range(3)))
    e.lampada('ShopLamp', 8.75, 3.6, 8.8, 2.0, 8)
    e.lampada('EntranceLamp', 7.5, 2.7, 3.2, 1.5, 6.5)
    e.lampada('LoftLamp', 7.5, SOPPALCO + 2, 3.2, 1.3, 6.5)
    return e


def piazza(s, scatole, muretti, ante):
    """I pezzi di città, regione e distruttibili visti dal vero, in fondo al sentiero. Non è il campo base: quello è SNZ-24."""
    r, mezzo, inizio = random.Random(62), 15, 15
    celle = [(i, k) for i in range(-mezzo, mezzo) for k in range(inizio, FINE)]
    # A ovest il lotto della bottega del fabbro; gli altri tre arrivano coi loro edifici.
    lotto = [(i, k) for i in range(LOTTO[0], -mezzo) for k in range(LOTTO[1], LOTTO[2])]
    via = {(i, k) for i, k in celle if abs(i + 0.5) < 2.2 and k < 19 or math.hypot((i + 0.5) / 1.1, k + 0.5 - 25.5) < 7.2 + r.uniform(-0.5, 0.5)
           or abs(i + 0.5) < 1.2 and 25 < k < 36 or abs(k + 0.5 - 33) < 1.2 and -11 < i < 11}
    terra = {(i, k) for i, k in celle if (i, k) not in via and any((i + a, k + b) in via for a in (-1, 0, 1) for b in (-1, 0, 1)) and r.random() < 0.75}
    terra |= {(i, k) for i in range(7, 14) for k in range(37, 44)} - via  # sotto il lotto vuoto
    via |= {(i, k) for i in range(-10, -6) for k in range(22, 26)}  # fino alla porta del fabbro
    terra -= via
    casa_x, casa_z, fabbro_z = -5, 36, 17
    coperte = {(casa_x + i, casa_z + k) for i in range(10) for k in range(10)}
    coperte |= {(i, k) for i in range(-27, -13) for k in range(fabbro_z, fabbro_z + 14)} | {(i, k) for i in (-13, -12, -11) for k in range(fabbro_z + 3, fabbro_z + 11)}
    celle += lotto
    erba = [c for c in celle if c not in via | terra | coperte]
    for nome, pezzo, quali in (('SquareGrass', 'amb_terreno_erba', erba), ('SquareEarth', 'amb_terreno_terra', sorted(terra - coperte)), ('SquarePath', 'amb_sentiero', sorted(via - coperte))):
        s.distesa_a_pezzi(nome, pezzo, [(i + 0.5, -1, k + 0.5, 90 * r.randint(0, 3)) for i, k in quali], SENZA_OMBRA)
    # Il bordo all'aperto: palizzata attorno a campo e piazza, niente vuoto in vista.
    s.distesa_a_pezzi('Palisade', 'amb_palizzata', [(i + 0.5, 0, z, g) for z, g in ((-mezzo + 0.4, 180), (FINE - 0.4, 0)) for i in range(-mezzo, mezzo)]
                      + [(x, 0, k + 0.5, g) for x, g in ((-mezzo + 0.4, -90), (mezzo - 0.4, 90)) for k in range(-mezzo, FINE) if x > 0 or not LOTTO[1] <= k < LOTTO[2]]
                      + [(i + 0.5, 0, z, g) for z, g in ((LOTTO[1] + 0.4, 180), (LOTTO[2] - 0.4, 0)) for i in range(LOTTO[0], -mezzo)]
                      + [(LOTTO[0] + 0.4, 0, k + 0.5, -90) for k in range(LOTTO[1], LOTTO[2])], SENZA_OMBRA)

    casa(s, casa_x, casa_z, scatole, ante)
    fabbro = bottega_fabbro(s, -13, fabbro_z, -90, scatole, ante, muretti)
    if '--elenco' in sys.argv:
        for pezzo, *posto in fabbro.elenco:
            print('bottega_fabbro', pezzo, *map(n, posto))

    def struttura(nome, pezzo, x, z, gradi, mezzi, alto):
        s.pezzo(nome, pezzo, x, 0, z, gradi)
        lx, lz = mezzi if gradi % 180 == 0 else mezzi[::-1]
        scatole.append((x - lx, 0, z - lz, x + lx, alto, z + lz))
    struttura('Forge', 'amb_fucina', -11, 39.5, -90, (2.4, 1.7), 3)
    struttura('Laboratory', 'amb_laboratorio', 10.5, 20.5, 90, (2.4, 1.7), 3)
    struttura('ShopHerbalist', 'amb_bottega_erborista', 10.5, 27.5, 90, (2.0, 1.2), 3)
    s.pezzo('EmptyLot', 'amb_lotto_vuoto', 10.5, 0, 40.5, 90)
    s.pezzo('Portal', 'amb_portale', -10.5, 0, 33, -90)
    scatole += [(-11.2, 0, 31, -9.8, 4, 32), (-11.2, 0, 34, -9.8, 4, 35), (-11.2, 3, 32, -9.8, 4, 34), (-10.6, 0, 32, -10.4, 3, 34)]
    s.nodo('PortalLight', 'OmniLight3D', [s.posa(-9.4, 1.7, 33), 'light_color = Color(0.45, 0.85, 0.85, 1)', 'light_energy = 1.4', 'omni_range = 6.0', 'omni_attenuation = 1.2'])
    for nome, x, z in (('TorchSquareWest', -4.4, 31), ('TorchSquareEast', 4.4, 31)):
        s.pezzo(nome, 'amb_torcia_palo', x, 0, z)
        s.fiammella(nome, x, 2.35, z, 2.0, 7.5, False)
        muretti.append((x - 0.15, 0, z - 0.15, x + 0.15, 2.2, z + 0.15))
    s.pezzo('TorchHouse', 'amb_torcia', 0, 1.5, casa_z + 8.5)
    s.fiammella('TorchHouse', 0, 2.75, casa_z + 8.35, 2.2, 8, False, interno=True)

    # Dentro casa e attorno: (nome, pezzo, x, z, gradi, mezzo lato, altezza).
    for nome, pezzo, x, z, gradi, meta, alto in (
            ('Chest', 'amb_baule', -2.6, casa_z + 8.4, 0, 0.45, 0.8), ('BarrelHouse', 'amb_barile', 3.4, casa_z + 8.4, 10, 0.4, 1), ('VaseHouse', 'amb_vaso', 2.4, casa_z + 8.5, 0, 0.35, 1),
            ('BarrelA', 'amb_barile', -9.0, 29.4, 12, 0.4, 1), ('BarrelB', 'amb_barile', -9.1, 30.35, -8, 0.4, 1), ('BarrelBroken', 'amb_barile_rotto', -7.6, 29.8, 25, 0.4, 0.4),
            ('VaseA', 'amb_vaso', 8.1, 24.0, 5, 0.35, 1), ('VaseB', 'amb_vaso', 7.9, 24.9, 40, 0.35, 1), ('VaseBroken', 'amb_vaso_rotto', 6.7, 24.2, 15, 0.35, 0.4),
            ('OreA', 'amb_nodo_minerale', -5.6, 16.6, 20, 0.55, 1), ('OreB', 'amb_nodo_minerale', -7.4, 44.6, 130, 0.55, 1), ('OreC', 'amb_nodo_minerale', 12.2, 36.0, 250, 0.55, 1),
            ('RockByOre', 'amb_roccia', -8.3, 16.8, 60, 0.75, 1.3), ('HerbA', 'amb_nodo_erba', 4.6, 16.5, 0, 0, 0), ('HerbB', 'amb_nodo_erba', 7.2, 17.0, 50, 0, 0), ('HerbC', 'amb_nodo_erba', -7.6, 37.4, 20, 0, 0)):
        s.pezzo(nome, pezzo, x, 0, z, gradi)
        if meta:
            scatole.append((x - meta, 0, z - meta, x + meta, alto, z + meta))

    occupati = [(-11, 39.5, 3.6), (10.5, 20.5, 3.6), (10.5, 27.5, 3), (-10.5, 33, 2.6), (10.5, 40.5, 3.6)]
    occupati += [(x, z, 1.1) for x, z in ((-5.6, 16.6), (-7.4, 44.6), (12.2, 36), (-8.3, 16.8), (4.6, 16.5), (7.2, 17), (-7.6, 37.4))]
    alberi = [(-12.8, 35.9), (-9.6, 45), (-13, 44.2), (-6.4, 35), (7.2, 45.2), (12.8, 45.2), (12.8, 32), (12.6, 16.4)]
    for i, (x, z) in enumerate(alberi):
        s.pezzo(f'SquareTree{i + 1}', ('amb_albero_arancio', 'amb_albero_ocra', 'amb_albero_rosso')[i % 3], x, 0, z, 90 * r.randint(0, 3) + r.randint(-12, 12), round(r.uniform(0.85, 1.05), 3))
        scatole.append((x - 0.3, 0, z - 0.3, x + 0.3, 1.6, z + 0.3))
    ciuffi = [(i + r.random(), 0, k + r.random(), r.randint(0, 359)) for i, k in erba if (LOTTO[0] < i <= 13 and LOTTO[1] < k < FINE - 1) and (i, k) not in coperte for _ in range(r.choice((0, 1, 1, 2)))]
    ciuffi = [c for c in ciuffi if all(math.hypot(c[0] - x, c[2] - z) > d for x, z, d in occupati) and not (casa_x - 0.5 < c[0] < casa_x + 10.5 and casa_z - 0.5 < c[2] < casa_z + 10.5)]
    r.shuffle(ciuffi)
    s.distesa_a_pezzi('SquareTallGrass', 'amb_erba_alta', ciuffi, f'material_override = {s.ext("Material", "res://asset/materiali/erba_vento.tres")}', SENZA_OMBRA, 'extra_cull_margin = 0.5',
                      coda='\nThinWithGraphics = true')
    s.distesa_a_pezzi('SquareLeaves', 'amb_foglie_a_terra', [(i + r.random(), r.uniform(0, 0.012), k + r.random(), r.randint(0, 359)) for i, k in celle if (i, k) not in coperte and r.random() < 0.12], SENZA_OMBRA)
    print(f'piazza: {len(celle)} celle, {len(ciuffi)} ciuffi, {len(alberi)} alberi')
    return 9


def campo():
    s, r = Scena('SampleCamp'), random.Random(6)
    cielo = s.sub('ProceduralSkyMaterial', 'SkyMaterial_autumn', [
        'sky_top_color = Color(0.36, 0.43, 0.56, 1)', 'sky_horizon_color = Color(0.93, 0.7, 0.47, 1)', 'sky_curve = 0.2',
        'ground_bottom_color = Color(0.33, 0.25, 0.19, 1)', 'ground_horizon_color = Color(0.86, 0.63, 0.42, 1)', 'sun_angle_max = 12.0'])
    volta = s.sub('Sky', 'Sky_autumn', [f'sky_material = {cielo}'])
    ambiente = s.sub('Environment', 'Environment_autumn', [
        'background_mode = 2', f'sky = {volta}', 'ambient_light_energy = 0.75', 'fog_enabled = true', 'fog_mode = 1', 'fog_density = 1.0',
        'fog_aerial_perspective = 1.0', 'fog_sky_affect = 0.0', 'fog_depth_begin = 50.0', 'fog_depth_end = 90.0'])
    s.nodo('WorldEnvironment', 'WorldEnvironment', [f'environment = {ambiente}'])
    # Il sole basso (28°) davanti a sinistra di chi comincia: ombre lunghe e chiome in controluce.
    a, g = math.radians(28), math.radians(-145)
    asse = (math.sin(g) * math.cos(a), math.sin(a), math.cos(g) * math.cos(a))  # verso il sole: è la +Z del nodo
    lato = (math.cos(g), 0.0, -math.sin(g))
    su = (asse[1] * lato[2] - asse[2] * lato[1], asse[2] * lato[0] - asse[0] * lato[2], asse[0] * lato[1] - asse[1] * lato[0])
    s.nodo('Sun', 'DirectionalLight3D', ['transform = Transform3D(' + ', '.join(n(v) for i in range(3) for v in (lato[i], su[i], asse[i])) + ', 0, 10, 0)',
                                         'light_color = Color(1, 0.79, 0.55, 1)', 'light_energy = 1.25', 'shadow_enabled = true', 'directional_shadow_max_distance = 60.0'])
    s.nodo('Start', 'Marker3D', [s.posa(0.5, 0, 6.5)])

    mezzo = 15  # celle da −15 a 14
    via = set()
    for k in range(-2, mezzo):
        centro = round(0.5 + 1.4 * math.sin(k * 0.33))
        via |= {(centro + i, k) for i in (-1, 0, 1)}
    via |= {(i, k) for i in range(-4, 5) for k in range(-5, -1) if abs(i - 0.2) + abs(k + 3.5) < 5.2}
    terra = {(i, k) for i in range(-mezzo, mezzo) for k in range(-mezzo, mezzo) if (i, k) not in via
             and (math.hypot(i + 0.5, (k + 3) * 1.1) < 5.6 + r.uniform(-0.8, 0.8) or any((i + d, k) in via for d in (-1, 1)) and r.random() < 0.6)}
    celle = [(i, k) for i in range(-mezzo, mezzo) for k in range(-mezzo, mezzo)]
    erba = [c for c in celle if c not in via and c not in terra]
    for nome, pezzo, quali in (('Grass', 'amb_terreno_erba', erba), ('Earth', 'amb_terreno_terra', sorted(terra)), ('Path', 'amb_sentiero', sorted(via))):
        s.distesa_a_pezzi(nome, pezzo, [(i + 0.5, -1, k + 0.5, 90 * r.randint(0, 3)) for i, k in quali], SENZA_OMBRA)

    # Cose con un posto loro: (nome, pezzo, x, z, gradi, mezzi lati della collisione, altezza).
    cose = [('Bed', 'amb_letto', -5.5, -5.5, 90, None, 0), ('CrateA', 'amb_cassa', 3.6, -6.4, 8, (0.45, 0.45), 0.88), ('CrateB', 'amb_cassa', 4.7, -6.1, -14, (0.45, 0.45), 0.88),
            ('CrateBroken', 'amb_cassa_rotto', 5.0, -4.4, 30, (0.45, 0.45), 0.6), ('RockA', 'amb_roccia', -6.4, 1.2, 20, (0.8, 0.7), 1.3), ('RockB', 'amb_roccia', 6.6, 1.6, 200, (0.8, 0.7), 1.3),
            ('RockC', 'amb_roccia', 1.2, -8.2, 100, (0.75, 0.8), 1.3)]
    torce = [('TorchBed', -2.6, -6.4, 2.6, 9, True), ('TorchPath', 3.2, 2.4, 2.0, 7.5, False), ('TorchCrates', 5.6, -2.6, 1.8, 7, False)]
    ingombri = [(x, z) for _, _, x, z, *_ in cose] + [(x, z) for _, x, z, *_ in torce]
    scatole, muretti = [(-7.0, 0, -6, -5.0, 0.6, -5)], []
    for nome, pezzo, x, z, gradi, mezzi, alto in cose:
        if pezzo == 'amb_letto':
            s.pezzo(nome, pezzo, x, 0, z, -90)  # i piedi verso −X: va da x = −7 a x = −5
            continue
        s.pezzo(nome, pezzo, x, 0, z, gradi)
        scatole.append((x - mezzi[0], 0, z - mezzi[1], x + mezzi[0], alto, z + mezzi[1]))
    for nome, x, z, energia, raggio, ombra in torce:
        s.pezzo(nome, 'amb_torcia_palo', x, 0, z, r.randint(0, 3) * 90)
        s.fiammella(nome, x, 2.35, z, energia, raggio, ombra)
        muretti.append((x - 0.15, 0, z - 0.15, x + 0.15, 2.2, z + 0.15))

    # Due giri d'alberi e, fra un tronco e l'altro, rocce: da dentro non si vede dove finisce il terreno.
    alberi, colori = [], []
    for giro, (distanza, quanti) in enumerate(((9.6, 22), (12.6, 28))):
        for i in range(quanti):
            angolo = 2 * math.pi * (i + 0.5 * giro) / quanti
            # Un cerchio un po' quadrato, che segue il bordo del terreno.
            d = distanza * min(1.12, 1 / max(abs(math.cos(angolo)), abs(math.sin(angolo)))) + r.uniform(-0.3, 0.3)
            x, z = math.sin(angolo) * d, math.cos(angolo) * d
            if any(abs(x - c - 0.5) < 1.6 and abs(z - k - 0.5) < 0.6 for c, k in via) and giro == 0:
                continue
            if not colori:
                colori = r.sample(['amb_albero_arancio', 'amb_albero_arancio', 'amb_albero_rosso', 'amb_albero_ocra'], 4)
            colore, gradi, scala = colori.pop(), r.randint(0, 3) * 90 + r.randint(-12, 12), round(r.uniform(0.9, 1.2), 3)
            if nel_passaggio(x, z):
                continue
            alberi.append((x, z))
            s.pezzo(f'Tree{len(alberi)}', colore, x, 0, z, gradi, scala)
            scatole.append((x - 0.3, 0, z - 0.3, x + 0.3, 1.6, z + 0.3))
    sassi = []
    for i in range(26):
        angolo = 2 * math.pi * (i + 0.5) / 26
        d = 11.2 * min(1.12, 1 / max(abs(math.cos(angolo)), abs(math.sin(angolo))))
        x, z, gradi = math.sin(angolo) * d, math.cos(angolo) * d, r.randint(0, 359)
        if not nel_passaggio(x, z):
            sassi.append((x, 0, z, gradi))
    s.distesa_a_pezzi('EdgeRocks', 'amb_roccia', sassi)

    # Sparsi: foglie soprattutto sotto gli alberi, ciottoli su terra e sentiero. Ognuno a una quota un po' diversa, entro
    # 12 mm: dove due si sovrappongono le facce non sfarfallano.
    s.distesa_a_pezzi('Pebbles', 'amb_ciottoli', [(i + r.uniform(0.2, 0.8), r.uniform(0, 0.012), k + r.uniform(0.2, 0.8), r.randint(0, 359)) for i, k in sorted(via | terra) if r.random() < 0.28])
    s.distesa_a_pezzi('Leaves', 'amb_foglie_a_terra', [(i + r.uniform(0.2, 0.8), r.uniform(0, 0.012), k + r.uniform(0.2, 0.8), r.randint(0, 359)) for i, k in celle
                                               if r.random() < (0.12 if (i, k) in via else 0.35 if min(math.hypot(i + 0.5 - x, k + 0.5 - z) for x, z in alberi) < 2.2 else 0.18)], SENZA_OMBRA)
    ciuffi = []
    for i, k in erba:
        # Fitta fino al primo giro d'alberi, rada dietro, dove quasi non si vede.
        lontano = max(abs(i + 0.5), abs(k + 0.5))
        for _ in range(1 if lontano > 12 else 3 if lontano > 8 else r.choice((1, 2, 3))):
            x, z = i + r.random(), k + r.random()
            if all(math.hypot(x - a, z - b) > 1.1 for a, b in ingombri):
                ciuffi.append((x, 0, z, r.randint(0, 359)))
    # Qualche fiore, da solo o a due o tre: quasi sempre ai bordi del sentiero, dove l'erba è rada. Attorno l'erba si apre.
    f = random.Random(16)
    vicine = [(i, k) for i, k in erba if max(abs(i + 0.5), abs(k + 0.5)) < 8.5]
    bordo = [(i, k) for i, k in vicine if any((i + a, k + b) in via or (i + a, k + b) in terra for a in (-1, 0, 1) for b in (-1, 0, 1))]
    fiori = {'viola': [], 'bianco': [], 'rosso': []}
    macchie = []
    for prato in [bordo] * 11 + [vicine] * 6:
        while True:
            i, k = f.choice(prato)
            x, z = i + 0.5, k + 0.5
            if all(math.hypot(x - a, z - b) > 2.2 for a, b in macchie) and all(math.hypot(x - a, z - b) > 1.1 for a, b in ingombri):
                break
        macchie.append((x, z))
        colore, giro = list(fiori)[len(macchie) % 3], f.uniform(0, 2 * math.pi)
        for j in range(f.choice((1, 1, 2, 2, 3))):
            d = 0 if j == 0 else f.uniform(0.35, 0.5)
            fiori[colore].append((x + d * math.cos(giro + j * 2.2), 0, z + d * math.sin(giro + j * 2.2), f.randint(0, 359)))
    tutti = [(x, z) for posti in fiori.values() for x, _, z, _ in posti]
    ciuffi = [c for c in ciuffi if all(math.hypot(c[0] - a, c[2] - b) > 0.6 for a, b in tutti)]
    stelo = s.ext('Shader', 'res://asset/materiali/stelo_vento.tres')
    for nome, colore in (('FlowersViolet', 'viola'), ('FlowersWhite', 'bianco'), ('FlowersRed', 'rosso')):
        f.shuffle(fiori[colore])
        materiale = s.sub('ShaderMaterial', f'ShaderMaterial_{nome}', [f'shader = {stelo}', f'shader_parameter/colori = {s.ext("Texture2D", f"res://asset/modelli/amb_fiore_{colore}.png")}',
                                                                      'shader_parameter/altezza = 0.6', 'shader_parameter/ampiezza = 0.12'])
        s.distesa(nome, f'amb_fiore_{colore}', fiori[colore], f'material_override = {materiale}', 'cast_shadow = 0', 'extra_cull_margin = 0.3')
        s.nodi[-1] += '\nThinWithGraphics = true'
    # Le foglie che cadono dalle chiome più vicine: ogni copia è il punto dove la sua foglia tocca terra, il resto lo fa lo shader.
    vicini = [a for a in alberi if max(abs(a[0]), abs(a[1])) < 11]
    cadute = []
    for _ in range(48):
        (x, z), giro, d = f.choice(vicini), f.uniform(0, 2 * math.pi), f.uniform(0.4, 2.2)
        cadute.append((x + d * math.cos(giro), 0.02, z + d * math.sin(giro), f.randint(0, 359)))
    s.distesa('FallingLeaves', 'amb_foglia', cadute, f'material_override = {s.ext("Material", "res://asset/materiali/foglia_cade.tres")}', 'cast_shadow = 0', 'extra_cull_margin = 5.0')
    s.nodi[-1] += '\nThinWithGraphics = true\nLowShare = 0.0'

    r.shuffle(ciuffi)  # PieceField ne toglie dalla coda
    s.distesa_a_pezzi('TallGrass', 'amb_erba_alta', ciuffi, f'material_override = {s.ext("Material", "res://asset/materiali/erba_vento.tres")}',
                      SENZA_OMBRA, 'extra_cull_margin = 0.5', coda='\nThinWithGraphics = true')

    ante = []
    luci = piazza(s, scatole, muretti, ante)
    s.corpo('Floor', 2, [(-mezzo, -1, -mezzo, mezzo, 0, FINE), (LOTTO[0], -1, LOTTO[1], -mezzo, 0, LOTTO[2])])
    s.corpo('Things', 3, scatole)
    s.corpo('DoorLeaves', 2, ante)
    # Pali e bordo fermano chi cammina, non la camera.
    b = 10.4
    s.corpo('Limits', 1, muretti + [(-b - 1, 0, -b - 1, b + 1, 4, -b), (-b - 1, 0, b, -3, 4, b + 1), (3, 0, b, b + 1, 4, b + 1), (-b - 1, 0, -b, -b, 4, b), (b, 0, -b, b + 1, 4, b),
                                 # Il passaggio fra gli alberi e il bordo della piazza.
                                 (-4, 0, b, -3, 4, mezzo), (3, 0, b, 4, 4, mezzo), (-mezzo, 0, mezzo - 1, -3, 4, mezzo), (3, 0, mezzo - 1, mezzo, 4, mezzo),
                                 (-mezzo, 0, LOTTO[2], -mezzo + 0.8, 4, FINE), (mezzo - 0.8, 0, mezzo, mezzo, 4, FINE), (-mezzo, 0, FINE - 0.8, mezzo, 4, FINE),
                                 # Il bordo del lotto a ovest.
                                 (LOTTO[0], 0, LOTTO[1], -mezzo, 4, LOTTO[1] + 0.8), (LOTTO[0], 0, LOTTO[1], LOTTO[0] + 0.8, 4, LOTTO[2]), (LOTTO[0], 0, LOTTO[2] - 0.8, -mezzo, 4, LOTTO[2]),
                                 (-mezzo, 0, LOTTO[1], -mezzo + 0.8, 4, mezzo)])
    s.scrivi()
    print(f'campo base: {len(celle)} celle, {len(alberi)} alberi, {len(ciuffi)} ciuffi, {len(tutti)} fiori, {3 + luci} luci')
    return {'amb_terreno_erba': len(erba), 'ciuffi': len(ciuffi), 'alberi': len(alberi)}



def fucina():
    """La scena d'aspetto della Fucina: il modello, il fuoco delle torce sulle braci e la sua luce."""
    s = Scena('Forge', 'amb_fucina')
    s.pezzo('Fire', 'amb_fuoco', 1.28, 1.17, 0.12, 0, 1.7)
    s.pezzo('FireSmall', 'amb_fuoco', 1.7, 1.17, 0.2, 90, 1.0)
    s.fiammella('Fire', 1.28, 1.9, -0.45, 2.4, 8, False)
    s.scrivi()


def camino():
    """Il camino col fuoco delle torce e la sua luce, la sola dell'interno che fa ombra."""
    s = Scena('Hearth', 'amb_camino')
    s.pezzo('Fire', 'amb_fuoco', 1.0, 0.36, -0.1, 0, 1.6)
    s.pezzo('FireSmall', 'amb_fuoco', 1.4, 0.3, 0.05, 90, 1.0)
    s.fiammella('Fire', 1.0, 1.0, -0.75, 2.6, 9, True, interno=True)
    s.scrivi()


def dungeon():
    s, r = Scena('SampleDungeon'), random.Random(7)
    ambiente = s.sub('Environment', 'Environment_dungeon', [
        'background_mode = 1', 'background_color = Color(0.02, 0.02, 0.03, 1)', 'ambient_light_source = 2', 'ambient_light_color = Color(0.55, 0.6, 0.8, 1)',
        'ambient_light_energy = 0.45'])
    s.nodo('WorldEnvironment', 'WorldEnvironment', [f'environment = {ambiente}'])
    s.nodo('Start', 'Marker3D', [s.posa(5, 0, 15.5)])

    # Stanza 10 × 8, porta 2 × 3 al centro del lato sud, corridoio largo 4 e lungo 8.
    stanza = {(i, k) for i in range(10) for k in range(8)}
    corridoio = {(i, k) for i in range(3, 7) for k in range(9, 17)}
    soglia = {(4, 8), (5, 8)}
    calpestabili = stanza | corridoio | soglia
    bordo = {(i + a, k + b) for i, k in calpestabili for a in (-1, 0, 1) for b in (-1, 0, 1)} - calpestabili
    stipiti, sopra = {(3, 8), (6, 8)}, {(i, 8) for i in range(3, 7)}
    muri = {(i, y, k) for i, k in bordo for y in range(4) if not ((i, k) in stipiti and y < 3 or (i, k) in sopra and y == 3)}
    pieno = muri | {(i, y, k) for i, k in stipiti for y in range(3)} | {(i, 3, k) for i, k in sopra} | {(i, y, k) for i, k in calpestabili for y in (-1, 4)}
    # Nessuna fessura: ogni cella libera confina solo con celle libere o piene.
    for i, k in calpestabili:
        for y in range(3 if (i, k) in soglia else 4):
            for a, b, c in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
                vicina = (i + a, y + b, k + c)
                assert vicina in pieno or (vicina[0], vicina[2]) in calpestabili and 0 <= vicina[1] < 4, f'fessura in {vicina}'
    gira = lambda: 90 * r.randint(0, 3)
    s.distesa('Floor', 'amb_pavimento_pietra_scura', [(i + 0.5, -1, k + 0.5, gira()) for i, k in sorted(calpestabili)])
    s.distesa('Ceiling', 'amb_soffitto_pietra_scura', [(i + 0.5, 4, k + 0.5, gira()) for i, k in sorted(stanza | corridoio)])
    s.distesa('Walls', 'amb_muro_pietra_scura', [(i + 0.5, y, k + 0.5, gira()) for i, y, k in sorted(muri)])
    s.pezzo('JambWest', 'amb_stipite_pietra_scura', 3.5, 0, 8.5)
    s.pezzo('JambEast', 'amb_stipite_pietra_scura', 6.5, 0, 8.5, 180)
    s.pezzo('Lintel', 'amb_architrave_pietra_scura', 3.5, 3, 8.5)
    # Il giro porta il dietro della torcia (+Z) sul muro.
    for nome, x, z, gradi, energia, raggio, ombra in (
            ('TorchNorthWest', 2.5, 0.5, 180, 2.2, 8, True), ('TorchNorthEast', 7.5, 0.5, 180, 2.2, 8, False),
            ('TorchCorridor', 3.5, 12.5, -90, 1.7, 7, False)):
        s.pezzo(nome, 'amb_torcia', x, 1.5, z, gradi)
        davanti = math.radians(gradi)
        s.fiammella(nome, x - 0.15 * math.sin(davanti), 2.75, z - 0.15 * math.cos(davanti), energia, raggio, ombra)
    s.pezzo('CrateA', 'amb_cassa', 8.9, 0, 6.6, 6)
    s.pezzo('CrateB', 'amb_cassa', 8.8, 0, 5.5, -10)
    s.pezzo('CrateBroken', 'amb_cassa_rotto', 1.3, 0, 5.9, 40)
    s.corpo('Solid', 3, [(-1, -1, -1, 11, 0, 18), (-1, 4, -1, 11, 5, 18), (-1, 0, -1, 11, 4, 0), (-1, 0, 0, 0, 4, 8), (10, 0, 0, 11, 4, 8),
                         (-1, 0, 8, 4, 4, 9), (6, 0, 8, 11, 4, 9), (4, 3, 8, 6, 4, 9), (2, 0, 9, 3, 4, 17), (7, 0, 9, 8, 4, 17), (2, 0, 17, 8, 4, 18),
                         (8.45, 0, 6.15, 9.35, 0.88, 7.05), (8.35, 0, 5.05, 9.25, 0.88, 5.95), (0.85, 0, 5.45, 1.75, 0.6, 6.35)])
    s.scrivi()
    print(f'dungeon: {len(calpestabili)} pavimenti, {len(stanza | corridoio)} soffitti, {len(muri)} muri')


if __name__ == '__main__':
    fucina()  # prima del campo, che le usa
    camino()
    campo()
    dungeon()
