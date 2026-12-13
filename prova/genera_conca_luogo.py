"""Le scene d'aspetto di ciò che si muove nella conca e il luogo di prova conca_campione (SNZ-136). Lo chiama genera_conca.py."""
import os
import random

from genera_campioni import GIOCO, SIMBOLI, Livello, Scena, n

SIMBOLI.update({'laghetto': 'w', 'laghetto_basso': 'q', 'laghetto_riva': 'R', 'laghetto_riva_sassi': 'S', 'laghetto_angolo': 'A', 'laghetto_punta': 'P'})


# ---- le scene -------------------------------------------------------------------------------------------------

def scrivi(nome, testo):
    with open(os.path.join(GIOCO, 'scenes', 'visual', nome + '.tscn'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo)


def scene():
    for nome, radice in (('laghetto', 'Pond'), ('laghetto_riva', 'PondShore'), ('laghetto_riva_sassi', 'PondStonyShore'), ('laghetto_angolo', 'PondCorner'), ('laghetto_punta', 'PondPoint')):
        scrivi('amb_' + nome, f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_{nome}.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/acqua_laghetto.tres" id="2_water"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/1 = ExtResource("2_water")
''')
    for nome, radice in (('crinale_a', 'RidgeA'), ('crinale_b', 'RidgeB'), ('vetta_alta', 'HighPeak'), ('vetta_larga', 'WidePeak')):
        scrivi('amb_' + nome, f'''[gd_scene load_steps=5 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_{nome}.bbmodel" id="1_model"]
[ext_resource type="Shader" path="res://asset/materiali/vetta.tres" id="2_far"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_{nome.split('_')[0]}.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_far"]
shader = ExtResource("2_far")
shader_parameter/colori = ExtResource("3_colors")

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
material_override = SubResource("ShaderMaterial_far")
cast_shadow = 0
extra_cull_margin = 100.0
''')
    scrivi('amb_canne', '''[gd_scene load_steps=4 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_canne.bbmodel" id="1_model"]
[ext_resource type="Shader" path="res://asset/materiali/stelo_vento.tres" id="2_wind"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_canne.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_reeds"]
shader = ExtResource("2_wind")
shader_parameter/colori = ExtResource("3_colors")
shader_parameter/altezza = 1.6
shader_parameter/ampiezza = 0.16

[node name="Reeds" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
material_override = SubResource("ShaderMaterial_reeds")
extra_cull_margin = 0.5
''')
    scrivi('amb_cascata_acqua', '''[gd_scene load_steps=8 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_cascata_acqua.bbmodel" id="1_model"]
[ext_resource type="Shader" path="res://asset/materiali/cascata.tres" id="2_fall"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_cascata_acqua.png" id="3_colors"]
[ext_resource type="Shader" path="res://asset/materiali/schiuma.tres" id="4_foam"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_cascata_acqua_schiuma.png" id="5_foam_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_fall"]
shader = ExtResource("2_fall")
shader_parameter/colori = ExtResource("3_colors")

[sub_resource type="ShaderMaterial" id="ShaderMaterial_foam"]
shader = ExtResource("4_foam")
shader_parameter/colori = ExtResource("5_foam_colors")

[node name="FallingWater" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
cast_shadow = 0
extra_cull_margin = 1.8
surface_material_override/0 = SubResource("ShaderMaterial_fall")
surface_material_override/1 = SubResource("ShaderMaterial_foam")
''')
    for nome, radice in (('cascata', 'Waterfall'), ('cascata_stretta', 'NarrowWaterfall')):
        scrivi('amb_' + nome, f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_{nome}.bbmodel" id="1_model"]
[ext_resource type="PackedScene" path="res://scenes/visual/amb_cascata_acqua.tscn" id="2_water"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Water" parent="." instance=ExtResource("2_water")]
''')
    fuoco_campo()


def fuoco_campo():
    """Tre fiamme senza le particelle delle torce, e le scintille a cubetti (genera_grotta.py)."""
    scrivi('amb_fiamma', '''[gd_scene load_steps=5 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_fuoco.bbmodel" id="1_model"]
[ext_resource type="Shader" path="res://asset/materiali/fiamma.tres" id="2_flame"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_fuoco_emissivo.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_flame"]
shader = ExtResource("2_flame")
shader_parameter/colori = ExtResource("3_colors")

[node name="Flame" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
extra_cull_margin = 0.2
surface_material_override/0 = SubResource("ShaderMaterial_flame")
''')
    s = Scena('Campfire', 'amb_fuoco_campo')
    fiamma = s.ext('PackedScene', 'res://scenes/visual/amb_fiamma.tscn')
    for nome, x, y, z, gradi, scala in (('Fire', 0, 0.16, 0, 0, 2.4), ('FireSmall', 0.2, 0.14, -0.14, 90, 1.5), ('FireLow', -0.2, 0.14, 0.12, 200, 1.3)):
        s.nodo(nome, None, [s.posa(x, y, z, gradi, scala)], istanza=fiamma)
    s.nodo('SparkCubes', None, [s.posa(0, 0.45, 0)], istanza=s.ext('PackedScene', 'res://scenes/visual/amb_scintille.tscn'))
    s.fiammella('Fire', 0, 1.15, 0, 3.2, 11)
    s.scrivi()


# ---- il luogo di prova ----------------------------------------------------------------------------------------

def metti_laghetto(s, acqua, roccia, sotto=()):
    """Per ogni cella d'acqua il pezzo e il giro che servono, guardando quali vicine sono terra. `roccia`: dove l'acqua tocca la parete,
    e non c'è riva. `sotto`: le celle sotto un pontile, che non fermano."""
    def terra(i, k):
        return (i, k) not in acqua and not roccia(i, k)
    for i, k in sorted(acqua):
        nord, est, sud, ovest = terra(i, k - 1), terra(i + 1, k), terra(i, k + 1), terra(i - 1, k)
        lati = [g for g, c in ((0, nord), (90, ovest), (180, sud), (270, est)) if c]
        if len(lati) == 1:
            s.cella('laghetto_riva_sassi' if (i * 7 + k * 5) % 3 == 0 else 'laghetto_riva', i, -1, k, lati[0])
        elif len(lati) == 2:
            giro = next(g for g in lati if (g + 90) % 360 in lati)  # angolo 0: terra a nord e a ovest
            s.cella('laghetto_angolo', i, -1, k, giro)
        elif not lati:
            punte = [g for g, c in ((0, terra(i - 1, k - 1)), (90, terra(i - 1, k + 1)), (180, terra(i + 1, k + 1)), (270, terra(i + 1, k - 1))) if c]
            assert len(punte) < 2, f'laghetto: due punte in {(i, k)}'
            s.cella(*(('laghetto_punta', i, -1, k, punte[0]) if punte else ('laghetto_basso' if (i, k) in sotto else 'laghetto', i, -1, k)))
        else:
            raise ValueError(f'laghetto: la cella {(i, k)} è un dito largo uno')


def pareti(s, parti, dove, gradi, inizio):
    """Una fila di moduli lungo un lato, da `inizio`: ogni parte è (pezzo, quanto è largo, e che cosa c'è dietro). `dove(u, fuori)` dà il
    posto a `u` metri lungo il lato e `fuori` metri oltre la linea."""
    u = inizio
    for pezzo, largo in parti:
        x, z = dove(u + largo / 2, 0)
        s.copia(pezzo, (x, 0, z, gradi))
        if pezzo == 'montagna_passaggio':
            s.copia('montagna_porta', (x, 0, z, gradi))
        u += largo


def luogo(triangoli):
    """Una conca di 64 × 64 m, quanto il campo base, coi pezzi montati tutti: due fasce di montagna e le vette, angoli in dentro e
    in fuori, passaggio, le due cascate, laghetto, pontile e fuoco."""
    L = 64
    s = Livello('prova', 'conca_campione', 'campo_base', (-4, -4, L + 4, L + 4), [
        'La conca di prova (SNZ-136): tutti i pezzi di montagna, cascata e laghetto montati, per girarci. Non è il campo base.',
        'Le pareti stanno sulla linea della conca e la roccia è fuori, nelle 4 celle del bordo: 0 gradi a sud, 90 a est, 180 a nord, 270 a ovest.',
        'La scrive prova/genera_conca.py.'], ('ambiente aperto autunno', 'seme 136'))
    s.strati = 10
    r = random.Random(136)

    # Lo specchio d'acqua, 14 × 12: davanti alla cascata, con un'ansa; e una pozza sotto quella stretta.
    acqua = {(i, k) for k in range(0, 8) for i in range(29, 43)} | {(i, k) for k in range(8, 12) for i in range(29, 38)} | {(i, k) for k in range(2, 5) for i in range(27, 29)}
    acqua |= {(i, k) for k in range(0, 5) for i in range(9, 16)}
    metti_laghetto(s, acqua, lambda i, k: k < 0, {(i, k) for i in range(38, 41) for k in range(4, 8)})
    s.copia('pontile', (39.5, 0, 8, 180))
    fuoco = (32, 34)
    for k in range(-4, L + 4):
        for i in range(-4, L + 4):
            if (i, k) in acqua:
                continue
            x, z = i + 0.5, k + 0.5
            via = min(abs(x - 20 - max(0, 58 - z) * 0.5) - 1.9 if z > 35 else 9, abs(z - 30) - 1.5 if 12 < x < 32 else 9,
                      ((x - fuoco[0]) ** 2 + (z - fuoco[1]) ** 2) ** 0.5 - 4.8) + r.uniform(-0.4, 0.4)
            s.cella('sentiero' if via < 0 and z > 39 else 'terreno_terra' if via < 0.6 else 'terreno_erba', i, -1, k)

    # La prima fascia, in giro dal nord. Gli angoli prendono 4 m per lato.
    a, b, c, corta = ('montagna_a', 8), ('montagna_b', 8), ('montagna_c', 8), ('montagna_corta', 4)
    pareti(s, (c, ('cascata_stretta', 8), a, ('cascata', 16), b, c), lambda u, f: (u, -f), 180, 4)
    pareti(s, (a, c, b, a), lambda u, f: (L + f, u), 90, 4)
    pareti(s, (c, b), lambda u, f: (L - 8 + f, u), 90, 44)
    pareti(s, (b, ('montagna_passaggio', 16), a, c, b), lambda u, f: (u, L + f), 0, 4)
    pareti(s, (b, a, c, corta, corta, b, a, c), lambda u, f: (-f, u), 270, 4)
    s.copia('montagna_angolo_dentro', (0, 0, 0, 180), (L, 0, 0, 90), (L, 0, 40, 0), (L - 8, 0, L, 0), (0, 0, L, 270))
    s.copia('montagna_angolo_fuori', (L - 8, 0, 40, 0))

    # La seconda fascia e le vette: fuori dalla pianta, dietro ogni cosa.
    for n_, u in enumerate((-4, 20, 44, 68)):
        s.copia('crinale_a' if n_ % 2 else 'crinale_b', (u, 0, 0, 180), (L - u, 0, L, 0))
        s.copia('crinale_b' if n_ % 2 else 'crinale_a', (0, 0, L - u, 270), (L, 0, u, 90))
    s.copia('vetta_alta', (24, 0, 0, 180), (L, 0, 18, 90), (0, 0, 50, 270), (46, 0, L, 0))
    s.copia('vetta_larga', (68, 0, 0, 180), (-4, 0, 0, 180), (0, 0, 8, 270), (L, 0, 62, 90), (6, 0, L, 0))

    s.copia('sassi_laghetto', (31.2, 0, 2.2, 20), (41.4, 0, 1.6, 200), (34.4, 0, 12.6, 100), (10.3, 0, 1.4, 70))
    s.copia('canne', *((x, 0, z, g) for x, z, g in (
        (27.9, 2.6, 0), (28.6, 1.9, 130), (29.6, 11.2, 60), (30.5, 11.6, 200), (42.2, 5.8, 300), (41.6, 6.9, 20), (42.3, 0.9, 90), (9.5, 3.9, 0), (15.2, 3.6, 70), (14.6, 4.4, 160))))
    s.copia('ninfee', (30.6, 0, 8.4, 0), (33.4, 0, 9.2, 110), (36.6, 0, 4.6, 215))
    s.copia('fuoco_campo', (fuoco[0], 0, fuoco[1], 0))
    s.copia('panca', (fuoco[0] - 2.7, 0, fuoco[1] - 0.4, 90), (fuoco[0] + 0.6, 0, fuoco[1] - 2.9, 0))

    # I pini: gli alti al piede della roccia e dietro la prima fascia, i piccoli vicino al campo.
    s.copia('pino_alto', (3.4, 0, 22.5, 0), (6.2, 0, 57.4, 130), (60.4, 0, 8.6, 60), (49.6, 0, 3.4, 200), (52.4, 0, 47.2, 20), (21.8, 0, 3.0, 300))
    s.copia('pino_medio', (4.6, 0, 26.4, 90), (9.4, 0, 60.2, 10), (57.2, 0, 11.6, 250), (53.2, 0, 4.8, 80), (60.8, 0, 30.4, 30), (49.4, 0, 58.2, 160), (3.8, 0, 9.6, 220), (24.4, 0, 4.6, 70))
    s.copia('pino', (7.4, 0, 28.8, 40), (12.6, 0, 56.2, 200), (54.6, 0, 14.8, 300), (46.8, 0, 52.6, 100), (57.6, 0, 33.2, 0), (6.8, 0, 12.8, 150), (18.2, 0, 8.4, 250))
    for n_, (x, z) in enumerate(((-3.2, 12), (-3, 34), (-3.4, 45), (15.4, -3.2), (49, -3), (58, -3.4), (67.2, 14), (67, 29), (36, 67.2), (48, 67), (-2, 66))):
        s.copia('pino_alto' if n_ % 3 else 'pino_medio', (x, 7, z, 47 * n_))  # in cima alla prima fascia: il piede sta nella roccia
    s.copia('albero_arancio', (8.4, 0, 34.5, 20), (56.4, 0, 20.8, 130), (26, 0, 51, 70))
    s.copia('albero_rosso', (44.8, 0, 40.6, 75), (9, 0, 46, 10))
    s.copia('albero_ocra', (20.6, 0, 16.6, 200), (50.4, 0, 28.6, 300))
    s.copia('cespuglio', (3.1, 0, 17.6, 0), (46.2, 0, 10.4, 100), (48.4, 0, 49.2, 220), (6.2, 0, 52.6, 60), (60.4, 0, 18.4, 10), (33.9, 0, 60.4, 150), (19.1, 0, 12.4, 280), (44.2, 0, 60.9, 40))
    s.copia('roccia', (47.9, 0, 17.2, 60), (7.2, 0, 41.4, 200), (40.2, 0, 56.4, 120))
    s.semine = ['erba_alta 0.35 su terreno_erba', 'foglie_a_terra 0.14 su terreno_erba terreno_terra sentiero', 'ciottoli 0.1 su terreno_terra',
                'fiore_viola 0.02 su terreno_erba', 'fiore_bianco 0.02 su terreno_erba', 'fiore_rosso 0.015 su terreno_erba']
    s.marca('inizio', 24, 0, 52)
    s.marca('uscita sud', 17, 0, L + 3, ' larga 6  // il passaggio verso la città, col portone chiuso')
    s.scrivi()

    somma = {}
    for pezzo, *_ in s.copie:
        if pezzo in triangoli:
            gruppo = next((g for g in ('montagna', 'crinale', 'vetta', 'cascata', 'pino') if pezzo.startswith(g)), 'acqua, verde e fuoco')
            somma[gruppo] = somma.get(gruppo, 0) + triangoli[pezzo] + (triangoli['cascata_acqua'] if gruppo == 'cascata' else 0)
    for (pezzo, _) in s.celle.values():
        if pezzo.startswith('laghetto'):
            somma['laghetto'] = somma.get('laghetto', 0) + triangoli[pezzo.replace('_basso', '')]
    print('conca di prova, 64 × 64 m, triangoli dei pezzi nuovi:', sum(somma.values()), somma)
