"""Monta coi pezzi amb_* le due scene campione di SNZ-6: gioco/scenes/world/sample_camp.tscn e sample_dungeon.tscn.

Serve solo a giudicare lo stile: i luoghi veri li disegnano le card dei .livello. Le celle sono di 1 m, il centro della
cella (i, k) è a (i + 0,5, k + 0,5), si cammina a y = 0 e il terreno occupa la cella sotto.

    python prova/genera_campioni.py
"""
import math
import os
import random
import re

SCENE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco', 'scenes', 'world')


def n(v):
    return f'{round(v, 4):g}'


# Gli scatti al secondo del fuoco stanno in un posto solo, nello shader della fiamma.
with open(os.path.join(SCENE, '..', '..', 'asset', 'materiali', 'fiamma.tres'), encoding='utf-8') as f:
    SCATTI = float(re.search(r'const float SCATTI = ([0-9.]+);', f.read())[1])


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

    def pezzo(self, nome, pezzo, x, y, z, gradi=0.0, scala=1.0):
        """Un pezzo: la sua scena d'aspetto se ce l'ha (ciò che si muove), se no il modello."""
        aspetto = f'scenes/visual/{pezzo}.tscn'
        percorso = aspetto if os.path.exists(os.path.join(SCENE, '..', 'visual', f'{pezzo}.tscn')) else f'asset/modelli/{pezzo}.bbmodel'
        self.nodo(nome, None, [self.posa(x, y, z, gradi, scala)], istanza=self.ext('PackedScene', f'res://{percorso}'))

    def corpo(self, nome, strati, scatole):
        """Un corpo fermo con una scatola per voce: (x0, y0, z0, x1, y1, z1)."""
        self.nodo(nome, 'StaticBody3D', [f'collision_layer = {strati}'])
        for i, (x0, y0, z0, x1, y1, z1) in enumerate(scatole):
            forma = self.sub('BoxShape3D', f'{nome}_{i + 1}', [f'size = Vector3({n(x1 - x0)}, {n(y1 - y0)}, {n(z1 - z0)})'])
            self.nodo(f'Box{i + 1}', 'CollisionShape3D', [self.posa((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), f'shape = {forma}'], padre=nome)

    def fiammella(self, torcia, x, y, z, energia, raggio, ombra):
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
                                        *(['shadow_enabled = true', 'shadow_bias = 0.05'] if ombra else []), f'omni_range = {n(raggio)}', 'omni_attenuation = 1.2'])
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


def nel_passaggio(x, z):
    """Dove il sentiero esce dal campo verso la piazza: lì niente alberi né massi."""
    return z > 8 and abs(x) < 3.4


def casa(s, x0, z0, scatole):
    """Dieci celle per dieci, l'interno di otto per otto alto 4 m, la porta di 2 × 3 m verso −Z. Ogni cella sta in una distesa."""
    celle = {'amb_muro_pietra_chiara': [], 'amb_muro_intonaco': [], 'amb_muro_legno': [], 'amb_finestra': [], 'amb_solaio_legno': [], 'amb_tetto': [], 'amb_tetto_colmo': []}
    r = random.Random(61)

    def metti(pezzo, i, y, k, gradi=0):
        celle[pezzo].append((x0 + i + 0.5, y, z0 + k + 0.5, gradi))
    finestre = {(2, 0): 0, (7, 0): 0, (0, 3): 90, (0, 6): 90, (9, 3): 90, (9, 6): 90, (3, 9): 0, (6, 9): 0}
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
                if vano and y < 3:
                    continue
                if angolo or y == 4 or k == 0 and i in (3, 6) and y < 4 or vano:
                    metti('amb_muro_legno', i, y, k, 90 * r.randint(0, 3))
                elif y == 0:
                    metti('amb_muro_pietra_chiara', i, y, k, 90 * r.randint(0, 3))
                elif y == 2 and (i, k) in finestre:
                    metti('amb_finestra', i, y, k, finestre[i, k])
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
    piene = {(math.floor(x - x0), y, math.floor(z - z0)) for posti in celle.values() for x, y, z, _ in posti}
    libere = {(i, y, k) for i in range(1, 9) for y in range(4) for k in range(1, 9)} | {(i, y, 0) for i in (4, 5) for y in range(3)}
    for i, y, k in libere:
        for a, b, c in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)):
            assert (i + a, y + b, k + c) in piene | libere or k + c < 0, f'fessura nella casa in {(i + a, y + b, k + c)}'
    for pezzo, posti in celle.items():
        s.distesa('House' + pezzo.removeprefix('amb_').title().replace('_', ''), pezzo, posti)
    a, b = x0, z0
    # La porta: il telaio nel vano e le due ante aperte in fuori.
    s.pezzo('HouseDoor', 'amb_porta_telaio', a + 4.5, 0, b + 0.5)
    for nome, cardine in (('HouseDoorLeft', -5), ('HouseDoorRight', 21)):
        s.pezzo(nome, 'amb_porta_anta', a + 4.5 + cardine / 16, 0, b + 0.5, 90)
    scatole += [(a, 0, b, a + 4, 5, b + 1), (a + 6, 0, b, a + 10, 5, b + 1), (a + 4, 3, b, a + 6, 5, b + 1), (a, 0, b + 9, a + 10, 5, b + 10),
                (a, 0, b + 1, a + 1, 5, b + 9), (a + 9, 0, b + 1, a + 10, 5, b + 9), (a + 1, 4, b + 1, a + 9, 5, b + 9)]


def piazza(s, scatole, muretti):
    """I pezzi di città, regione e distruttibili visti dal vero, in fondo al sentiero. Non è il campo base: quello è SNZ-24."""
    r, mezzo, inizio = random.Random(62), 15, 15
    celle = [(i, k) for i in range(-mezzo, mezzo) for k in range(inizio, FINE)]
    via = {(i, k) for i, k in celle if abs(i + 0.5) < 2.2 and k < 19 or math.hypot((i + 0.5) / 1.1, k + 0.5 - 25.5) < 7.2 + r.uniform(-0.5, 0.5)
           or abs(i + 0.5) < 1.2 and 25 < k < 36 or abs(k + 0.5 - 33) < 1.2 and -11 < i < 11}
    terra = {(i, k) for i, k in celle if (i, k) not in via and any((i + a, k + b) in via for a in (-1, 0, 1) for b in (-1, 0, 1)) and r.random() < 0.75}
    terra |= {(i, k) for i in range(7, 14) for k in range(37, 44)} - via  # sotto il lotto vuoto
    casa_x, casa_z = -5, 36
    coperte = {(casa_x + i, casa_z + k) for i in range(10) for k in range(10)}
    erba = [c for c in celle if c not in via | terra | coperte]
    for nome, pezzo, quali in (('SquareGrass', 'amb_terreno_erba', erba), ('SquareEarth', 'amb_terreno_terra', sorted(terra - coperte)), ('SquarePath', 'amb_sentiero', sorted(via - coperte))):
        s.distesa(nome, pezzo, [(i + 0.5, -1, k + 0.5, 90 * r.randint(0, 3)) for i, k in quali])
    # Il bordo all'aperto: palizzata attorno a campo e piazza, niente vuoto in vista.
    s.distesa('Palisade', 'amb_palizzata', [(i + 0.5, 0, z, g) for z, g in ((-mezzo + 0.4, 180), (FINE - 0.4, 0)) for i in range(-mezzo, mezzo)]
              + [(x, 0, k + 0.5, g) for x, g in ((-mezzo + 0.4, -90), (mezzo - 0.4, 90)) for k in range(-mezzo, FINE)])

    casa(s, casa_x, casa_z, scatole)

    def struttura(nome, pezzo, x, z, gradi, mezzi, alto):
        s.pezzo(nome, pezzo, x, 0, z, gradi)
        lx, lz = mezzi if gradi % 180 == 0 else mezzi[::-1]
        scatole.append((x - lx, 0, z - lz, x + lx, alto, z + lz))
    struttura('Forge', 'amb_fucina', -10.5, 20.5, -90, (2.4, 1.7), 3)
    struttura('Laboratory', 'amb_laboratorio', 10.5, 20.5, 90, (2.4, 1.7), 3)
    struttura('ShopSmith', 'amb_bottega_fabbro', -10.5, 27.5, -90, (2.0, 1.2), 3)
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
    s.fiammella('TorchHouse', 0, 2.75, casa_z + 8.35, 2.2, 8, False)

    # Dentro casa e attorno: (nome, pezzo, x, z, gradi, mezzo lato, altezza).
    for nome, pezzo, x, z, gradi, meta, alto in (
            ('Chest', 'amb_baule', -2.6, casa_z + 8.4, 0, 0.45, 0.8), ('BarrelHouse', 'amb_barile', 3.4, casa_z + 8.4, 10, 0.4, 1), ('VaseHouse', 'amb_vaso', 2.4, casa_z + 8.5, 0, 0.35, 1),
            ('BarrelA', 'amb_barile', -8.0, 24.0, 12, 0.4, 1), ('BarrelB', 'amb_barile', -8.1, 24.95, -8, 0.4, 1), ('BarrelBroken', 'amb_barile_rotto', -6.6, 24.4, 25, 0.4, 0.4),
            ('VaseA', 'amb_vaso', 8.1, 24.0, 5, 0.35, 1), ('VaseB', 'amb_vaso', 7.9, 24.9, 40, 0.35, 1), ('VaseBroken', 'amb_vaso_rotto', 6.7, 24.2, 15, 0.35, 0.4),
            ('OreA', 'amb_nodo_minerale', -5.6, 16.6, 20, 0.55, 1), ('OreB', 'amb_nodo_minerale', -12.4, 16.6, 130, 0.55, 1), ('OreC', 'amb_nodo_minerale', 12.2, 36.0, 250, 0.55, 1),
            ('RockByOre', 'amb_roccia', -8.3, 16.8, 60, 0.75, 1.3), ('HerbA', 'amb_nodo_erba', 4.6, 16.5, 0, 0, 0), ('HerbB', 'amb_nodo_erba', 7.2, 17.0, 50, 0, 0), ('HerbC', 'amb_nodo_erba', -7.6, 37.4, 20, 0, 0)):
        s.pezzo(nome, pezzo, x, 0, z, gradi)
        if meta:
            scatole.append((x - meta, 0, z - meta, x + meta, alto, z + meta))

    occupati = [(-10.5, 20.5, 3.6), (10.5, 20.5, 3.6), (-10.5, 27.5, 3), (10.5, 27.5, 3), (-10.5, 33, 2.6), (10.5, 40.5, 3.6)]
    occupati += [(x, z, 1.1) for x, z in ((-5.6, 16.6), (-12.4, 16.6), (12.2, 36), (-8.3, 16.8), (4.6, 16.5), (7.2, 17), (-7.6, 37.4))]
    alberi = [(-12.8, 37.5), (-9.8, 41.5), (-12.6, 45), (-7.6, 45.2), (7.2, 45.2), (12.8, 45.2), (12.8, 32), (12.6, 16.4)]
    for i, (x, z) in enumerate(alberi):
        s.pezzo(f'SquareTree{i + 1}', ('amb_albero_arancio', 'amb_albero_ocra', 'amb_albero_rosso')[i % 3], x, 0, z, 90 * r.randint(0, 3) + r.randint(-12, 12), round(r.uniform(0.85, 1.05), 3))
        scatole.append((x - 0.3, 0, z - 0.3, x + 0.3, 1.6, z + 0.3))
    ciuffi = [(i + r.random(), 0, k + r.random(), r.randint(0, 359)) for i, k in erba if -14 <= i <= 13 and k < FINE - 1 for _ in range(r.choice((0, 1, 1, 2)))]
    ciuffi = [c for c in ciuffi if all(math.hypot(c[0] - x, c[2] - z) > d for x, z, d in occupati) and not (casa_x - 0.5 < c[0] < casa_x + 10.5 and casa_z - 0.5 < c[2] < casa_z + 10.5)]
    r.shuffle(ciuffi)
    s.distesa('SquareTallGrass', 'amb_erba_alta', ciuffi, f'material_override = {s.ext("Material", "res://asset/materiali/erba_vento.tres")}', 'cast_shadow = 0', 'extra_cull_margin = 0.5')
    s.nodi[-1] += '\nThinWithGraphics = true'
    s.distesa('SquareLeaves', 'amb_foglie_a_terra', [(i + r.random(), r.uniform(0, 0.012), k + r.random(), r.randint(0, 359)) for i, k in celle if (i, k) not in coperte and r.random() < 0.12])
    print(f'piazza: {len(celle)} celle, {len(ciuffi)} ciuffi, {len(alberi)} alberi')
    return 5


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
        s.distesa(nome, pezzo, [(i + 0.5, -1, k + 0.5, 90 * r.randint(0, 3)) for i, k in quali])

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
    s.distesa('EdgeRocks', 'amb_roccia', sassi)

    # Sparsi: foglie soprattutto sotto gli alberi, ciottoli su terra e sentiero. Ognuno a una quota un po' diversa, entro
    # 12 mm: dove due si sovrappongono le facce non sfarfallano.
    s.distesa('Pebbles', 'amb_ciottoli', [(i + r.uniform(0.2, 0.8), r.uniform(0, 0.012), k + r.uniform(0.2, 0.8), r.randint(0, 359)) for i, k in sorted(via | terra) if r.random() < 0.28])
    s.distesa('Leaves', 'amb_foglie_a_terra', [(i + r.uniform(0.2, 0.8), r.uniform(0, 0.012), k + r.uniform(0.2, 0.8), r.randint(0, 359)) for i, k in celle
                                               if r.random() < (0.12 if (i, k) in via else 0.35 if min(math.hypot(i + 0.5 - x, k + 0.5 - z) for x, z in alberi) < 2.2 else 0.18)])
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
    s.distesa('TallGrass', 'amb_erba_alta', ciuffi, f'material_override = {s.ext("Material", "res://asset/materiali/erba_vento.tres")}',
              'cast_shadow = 0', 'extra_cull_margin = 0.5')
    s.nodi[-1] += '\nThinWithGraphics = true'

    luci = piazza(s, scatole, muretti)
    s.corpo('Floor', 2, [(-mezzo, -1, -mezzo, mezzo, 0, FINE)])
    s.corpo('Things', 3, scatole)
    # Pali e bordo fermano chi cammina, non la camera.
    b = 10.4
    s.corpo('Limits', 1, muretti + [(-b - 1, 0, -b - 1, b + 1, 4, -b), (-b - 1, 0, b, -3, 4, b + 1), (3, 0, b, b + 1, 4, b + 1), (-b - 1, 0, -b, -b, 4, b), (b, 0, -b, b + 1, 4, b),
                                 # Il passaggio fra gli alberi e il bordo della piazza.
                                 (-4, 0, b, -3, 4, mezzo), (3, 0, b, 4, 4, mezzo), (-mezzo, 0, mezzo - 1, -3, 4, mezzo), (3, 0, mezzo - 1, mezzo, 4, mezzo),
                                 (-mezzo, 0, mezzo, -mezzo + 0.8, 4, FINE), (mezzo - 0.8, 0, mezzo, mezzo, 4, FINE), (-mezzo, 0, FINE - 0.8, mezzo, 4, FINE)])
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
    fucina()  # prima del campo, che la usa
    campo()
    dungeon()
