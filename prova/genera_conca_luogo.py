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
extra_cull_margin = 0.2
surface_material_override/0 = SubResource("ShaderMaterial_fall")
surface_material_override/1 = SubResource("ShaderMaterial_foam")
''')
    for nome, radice in (('cascata', 'Waterfall'), ('cascata_stretta', 'NarrowWaterfall')):
        scrivi('amb_' + nome, f'''[gd_scene load_steps=4 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_{nome}.bbmodel" id="1_model"]
[ext_resource type="PackedScene" path="res://scenes/visual/amb_cascata_acqua.tscn" id="2_water"]
[ext_resource type="PackedScene" path="res://scenes/visual/spruzzi.tscn" id="3_spray"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Water" parent="." instance=ExtResource("2_water")]

[node name="Spray" parent="." instance=ExtResource("3_spray")]
transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0.05, 0, -0.35)
''')
    scrivi('spruzzi', '''[gd_scene load_steps=8 format=3]

[sub_resource type="Gradient" id="Gradient_spray"]
offsets = PackedFloat32Array(0, 0.5)
colors = PackedColorArray(0.886, 0.941, 0.918, 1, 0.639, 0.796, 0.769, 1)
interpolation_mode = 1

[sub_resource type="GradientTexture1D" id="GradientTexture1D_spray"]
gradient = SubResource("Gradient_spray")
width = 32

[sub_resource type="Curve" id="Curve_shrink"]
_data = [Vector2(0, 1), 0.0, 0.0, 0, 0, Vector2(1, 0.2), 0.0, 0.0, 0, 0]
point_count = 2

[sub_resource type="CurveTexture" id="CurveTexture_shrink"]
width = 32
curve = SubResource("Curve_shrink")

[sub_resource type="ParticleProcessMaterial" id="ParticleProcessMaterial_spray"]
lifetime_randomness = 0.5
emission_shape = 3
emission_box_extents = Vector3(1.5, 0.05, 0.4)
direction = Vector3(0, 1, -0.25)
spread = 28.0
initial_velocity_min = 0.9
initial_velocity_max = 2.4
gravity = Vector3(0, -2.6, 0)
scale_min = 0.45
scale_max = 1.3
scale_curve = SubResource("CurveTexture_shrink")
color_ramp = SubResource("GradientTexture1D_spray")

[sub_resource type="StandardMaterial3D" id="StandardMaterial3D_spray"]
shading_mode = 0
vertex_color_use_as_albedo = true
vertex_color_is_srgb = true

[sub_resource type="BoxMesh" id="BoxMesh_spray"]
material = SubResource("StandardMaterial3D_spray")
size = Vector3(0.0625, 0.0625, 0.0625)

[node name="Spray" type="GPUParticles3D"]
cast_shadow = 0
amount = 40
lifetime = 1.5
preprocess = 1.5
fixed_fps = 15
interpolate = false
visibility_aabb = AABB(-3, -0.6, -2, 6, 2.6, 4)
process_material = SubResource("ParticleProcessMaterial_spray")
draw_pass_1 = SubResource("BoxMesh_spray")
''')
    s = Scena('Campfire', 'amb_fuoco_campo')
    s.fuoco('Fire', 0, 0.16, 0, 0, 2.4)
    s.fuoco('FireSmall', 0.2, 0.14, -0.14, 90, 1.5)
    s.fuoco('FireLow', -0.2, 0.14, 0.12, 200, 1.3)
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


def luogo(triangoli):
    """Una conca di 40 × 40 m coi pezzi montati tutti: pareti, angoli in dentro e in fuori, passaggio, cascata, laghetto e fuoco."""
    s = Livello('prova', 'conca_campione', 'campo_base', (-4, -4, 44, 44), [
        'La conca di prova (SNZ-136): tutti i pezzi di montagna, cascata e laghetto montati, per girarci. Non è il campo base.',
        'Le pareti stanno sulla linea della conca e la roccia è fuori, nelle 4 celle del bordo: 0 gradi a sud, 90 a est, 180 a nord, 270 a ovest.',
        'La scrive prova/genera_conca.py.'], ('ambiente aperto autunno', 'seme 136'))
    s.strati = 10
    r = random.Random(136)

    # Lo specchio d'acqua: davanti alla cascata, con un'ansa verso il fuoco.
    acqua = {(i, k) for k in range(0, 7) for i in range(13, 28)} | {(i, k) for k in range(7, 10) for i in range(13, 21)} | {(i, k) for k in range(2, 5) for i in range(11, 13)}
    metti_laghetto(s, acqua, lambda i, k: k < 0, {(i, k) for i in range(22, 25) for k in range(3, 7)})
    s.copia('pontile', (23.5, 0, 7, 180))
    for k in range(-4, 44):
        for i in range(-4, 44):
            if (i, k) in acqua:
                continue
            x, z = i + 0.5, k + 0.5
            via = min(abs(x - 12 - max(0, 34 - z) * 0.35) - 1.9 if z > 22 else 9, ((x - 17) ** 2 + (z - 21) ** 2) ** 0.5 - 4.2) + r.uniform(-0.4, 0.4)
            s.cella('sentiero' if via < 0 and z > 25 else 'terreno_terra' if via < 0.6 else 'terreno_erba', i, -1, k)

    # Le pareti, in giro dal nord: la cascata e il passaggio valgono due moduli.
    s.copia('cascata', (20, 0, 0, 180))
    s.copia('montagna_a', (8, 0, 0, 180), (40, 0, 8, 90), (0, 0, 24, 270))
    s.copia('montagna_b', (32, 0, 0, 180), (0, 0, 8, 270), (32, 0, 28, 90))
    s.copia('montagna_c', (0, 0, 16, 270), (24, 0, 40, 0))
    s.copia('montagna_b', (0, 0, 32, 270))
    s.copia('montagna_corta', (40, 0, 14, 90), (32, 0, 34, 90))
    s.copia('montagna_angolo_dentro', (0, 0, 0, 180), (40, 0, 0, 90), (40, 0, 20, 0), (32, 0, 40, 0), (0, 0, 40, 270))
    s.copia('montagna_angolo_fuori', (32, 0, 20, 0))
    s.copia('montagna_passaggio', (12, 0, 40, 0))
    s.copia('montagna_porta', (12, 0, 40, 0))
    s.copia('vetta_alta', (24, 0, 0, 180), (0, 0, 30, 270), (40, 0, 12, 90))
    s.copia('vetta_larga', (0, 0, 8, 270), (18, 0, 40, 0), (32, 0, 34, 90))

    s.copia('sassi_laghetto', (15.2, 0, 2.2, 20), (25.4, 0, 1.6, 200), (19.4, 0, 10.6, 100))
    s.copia('canne', *((x, 0, z, g) for x, z, g in ((11.9, 2.6, 0), (12.6, 1.9, 130), (13.6, 9.2, 60), (14.5, 9.6, 200), (27.2, 4.8, 300), (26.6, 5.9, 20), (27.3, 0.9, 90))))
    s.copia('ninfee', (14.6, 0, 7.4, 0), (17.4, 0, 8.2, 110), (20.6, 0, 3.6, 215))
    s.copia('fuoco_campo', (17, 0, 21, 0))
    s.copia('panca', (14.3, 0, 20.6, 90), (17.6, 0, 18.1, 0))
    s.copia('pino', (4.2, 0, 12.4, 0), (35.2, 0, 14.6, 90), (28.6, 0, 33.4, 200), (3.6, 0, 33.8, 45))
    s.copia('albero_arancio', (6.4, 0, 20.5, 20), (34.4, 0, 6.8, 130))
    s.copia('albero_rosso', (26.8, 0, 24.6, 75))
    s.copia('albero_ocra', (5.6, 0, 5.6, 200))
    s.copia('cespuglio', (3.1, 0, 14.6, 0), (30.2, 0, 9.4, 100), (28.4, 0, 31.2, 220), (6.2, 0, 36.6, 60), (36.4, 0, 12.4, 10), (20.9, 0, 37.4, 150), (10.1, 0, 7.4, 280))
    s.copia('roccia', (29.9, 0, 11.2, 60), (5.2, 0, 30.4, 200))
    s.semine = ['erba_alta 0.35 su terreno_erba', 'foglie_a_terra 0.14 su terreno_erba terreno_terra sentiero', 'ciottoli 0.1 su terreno_terra',
                'fiore_viola 0.02 su terreno_erba', 'fiore_bianco 0.02 su terreno_erba', 'fiore_rosso 0.015 su terreno_erba']
    s.marca('inizio', 14, 0, 32)
    s.marca('uscita sud', 9, 0, 43, ' larga 6  // il passaggio verso la città, col portone chiuso')
    s.scrivi()

    somma = {}
    for pezzo, *_ in s.copie:
        if pezzo.startswith(('montagna', 'vetta', 'cascata', 'pontile', 'sassi', 'canne', 'ninfee', 'pino', 'cespuglio', 'fuoco')):
            somma[pezzo] = somma.get(pezzo, 0) + triangoli[pezzo] + (triangoli['cascata_acqua'] if pezzo == 'cascata' else 0)
    for (pezzo, _) in s.celle.values():
        if pezzo.startswith('laghetto'):
            somma['laghetto'] = somma.get('laghetto', 0) + triangoli[pezzo.replace('_basso', '')]
    print('conca di prova, triangoli dei pezzi nuovi:', sum(somma.values()), somma)
    # Una conca di 72 × 72 m: 288 m di bordo, meno 8 per angolo e 16 per cascata e passaggio, in moduli da 8.
    moduli = (288 - 4 * 8 - 32) // 8
    parete = moduli * (triangoli['montagna_a'] + triangoli['montagna_b'] + triangoli['montagna_c']) // 3
    conca = {'moduli dritti': parete, 'angoli': 4 * triangoli['montagna_angolo_dentro'], 'passaggio e porta': triangoli['montagna_passaggio'] + triangoli['montagna_porta'],
             'cascata': triangoli['cascata'] + triangoli['cascata_acqua'], '10 vette': 5 * (triangoli['vetta_alta'] + triangoli['vetta_larga']), 'laghetto 14 × 10': 100 * 4 + 44 * triangoli['laghetto_riva'],
             'verde e sassi': 12 * triangoli['pino'] + 12 * triangoli['cespuglio'] + 10 * triangoli['canne'] + 4 * triangoli['ninfee'] + 4 * triangoli['sassi_laghetto']}
    print(f'stima di una conca di 72 × 72 m: {sum(conca.values())} triangoli,', ', '.join(f'{k} {n(v)}' for k, v in conca.items()), f'({moduli} moduli)')
