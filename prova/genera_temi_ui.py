"""Scrive i tre temi delle direzioni dell'interfaccia di SNZ-194: gioco/scenes/ui/direzioni/<nome>/tema.tres.

Un tema è un Theme di Godot (StyleBoxFlat e caratteri di gioco/asset/font/); i tipi che le scene delle direzioni usano sono gli
stessi in tutti e tre (TitleLabel, HudFrame, HealthBar, AbilitySlot, SlotButton, MarkPainter…), cambiano i materiali. Chi ritocca a
mano un tema riporta il ritocco qui, o la prossima volta si perde.

    python prova/genera_temi_ui.py
"""
import os

DIREZIONI = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco', 'scenes', 'ui', 'direzioni')

FONT = {
    'cinzel': 'res://asset/font/cinzel/Cinzel.ttf',
    'alegreya': 'res://asset/font/alegreya_sans/AlegreyaSans-Regular.ttf',
    'alegreya_bold': 'res://asset/font/alegreya_sans/AlegreyaSans-Bold.ttf',
    'mono': 'res://asset/font/jetbrains_mono/JetBrainsMono.ttf',
    'pixel': 'res://asset/font/pixelify_sans/PixelifySans.ttf',
}
WGHT = 2003265652  # il tag OpenType «wght»


def colore(esadecimale, a=1.0):
    h = esadecimale.lstrip('#')
    r, g, b = (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return f'Color({r:.4g}, {g:.4g}, {b:.4g}, {a:.4g})'


def quattro(valore):
    return valore if isinstance(valore, (tuple, list)) else (valore,) * 4


def scatola(fondo=None, alfa=1.0, bordo=0, colore_bordo=None, alfa_bordo=1.0, raggio=0, margini=(16, 8), ombra=None, inclina=None,
            espandi=0, dettaglio=None):
    """Una StyleBoxFlat: bordo e raggio per lato (sinistra, alto, destra, basso) e per angolo (alto-sx, alto-dx, basso-dx, basso-sx)."""
    righe = []
    if fondo is None:
        righe.append('draw_center = false')
    else:
        righe.append(f'bg_color = {colore(fondo, alfa)}')
    ml, mt = margini[0], margini[1]
    mr, mb = (margini[2], margini[3]) if len(margini) == 4 else (ml, mt)
    righe = [f'content_margin_left = {ml}.0', f'content_margin_top = {mt}.0', f'content_margin_right = {mr}.0',
             f'content_margin_bottom = {mb}.0'] + righe
    if inclina:
        righe.append(f'skew = Vector2({inclina[0]}, {inclina[1]})')
    for lato, valore in zip(('left', 'top', 'right', 'bottom'), quattro(bordo)):
        if valore:
            righe.append(f'border_width_{lato} = {valore}')
    if colore_bordo:
        righe.append(f'border_color = {colore(colore_bordo, alfa_bordo)}')
    for angolo, valore in zip(('top_left', 'top_right', 'bottom_right', 'bottom_left'), quattro(raggio)):
        if valore:
            righe.append(f'corner_radius_{angolo} = {valore}')
    if dettaglio:
        righe.append(f'corner_detail = {dettaglio}')
    for lato, valore in zip(('left', 'top', 'right', 'bottom'), quattro(espandi)):
        if valore:
            righe.append(f'expand_margin_{lato} = {valore}.0')
    if ombra:
        tinta, alfa_ombra, misura, (dx, dy) = ombra
        righe += [f'shadow_color = {colore(tinta, alfa_ombra)}', f'shadow_size = {misura}', f'shadow_offset = Vector2({dx}, {dy})']
    return ('StyleBoxFlat', righe)


LIGA = 1818847073  # il tag OpenType «liga»


def variazione(font, peso=None, spaziatura=0):
    righe = [f'base_font = ExtResource("{font}")']
    if font == 'pixel':
        # Le legature di Pixelify Sans («fi») a quella misura si leggono male.
        righe.append(f'opentype_features = {{{LIGA}: 0}}')
    if peso:
        righe.append(f'variation_opentype = {{{WGHT}: {peso}}}')
    if spaziatura:
        righe.append(f'spacing_glyph = {spaziatura}')
    return ('FontVariation', righe)


class Tema:
    def __init__(self, nome):
        self.nome = nome
        self.esterni = []
        self.interni = []
        self.voci = []

    def font(self, chiave):
        if chiave not in self.esterni:
            self.esterni.append(chiave)
        return chiave

    def risorsa(self, risorsa):
        tipo, righe = risorsa
        ident = f'{tipo}_{len(self.interni) + 1}'
        self.interni.append((ident, tipo, righe))
        return f'SubResource("{ident}")'

    def carattere(self, chiave, peso=None, spaziatura=0):
        self.font(chiave)
        if peso is None and not spaziatura:
            return f'ExtResource("{chiave}")'
        return self.risorsa(variazione(chiave, peso, spaziatura))

    def v(self, chiave, valore):
        self.voci.append((chiave, valore))

    def tipo(self, nome, base=None, colori=None, costanti=None, carattere=None, misura=None, stili=None):
        if base:
            self.v(f'{nome}/base_type', f'&"{base}"')
        for chiave, valore in (colori or {}).items():
            self.v(f'{nome}/colors/{chiave}', valore)
        for chiave, valore in (costanti or {}).items():
            self.v(f'{nome}/constants/{chiave}', valore)
        if carattere:
            self.v(f'{nome}/fonts/font', carattere)
        if misura:
            self.v(f'{nome}/font_sizes/font_size', misura)
        for chiave, valore in (stili or {}).items():
            self.v(f'{nome}/styles/{chiave}', self.risorsa(valore) if isinstance(valore, tuple) else valore)

    def scrivi(self):
        righe = [f'[gd_resource type="Theme" load_steps={len(self.esterni) + len(self.interni) + 1} format=3]', '']
        for chiave in self.esterni:
            righe.append(f'[ext_resource type="FontFile" path="{FONT[chiave]}" id="{chiave}"]')
        righe.append('')
        for ident, tipo, contenuto in self.interni:
            righe.append(f'[sub_resource type="{tipo}" id="{ident}"]')
            righe += contenuto
            righe.append('')
        righe.append('[resource]')
        for chiave, valore in self.voci:
            righe.append(f'{chiave} = {valore}')
        percorso = os.path.join(DIREZIONI, self.nome, 'tema.tres')
        os.makedirs(os.path.dirname(percorso), exist_ok=True)
        with open(percorso, 'w', encoding='utf-8', newline='\n') as file:
            file.write('\n'.join(righe) + '\n')
        print(percorso)


def comuni(t, p, f):
    """I tipi che ogni tema ha, coi colori p e i caratteri f della direzione."""
    t.v('default_font', f['testo'])
    t.v('default_font_size', p['misura'])
    t.tipo('Label', colori={'font_color': p['testo'], 'font_shadow_color': p.get('ombra_testo', colore('#000000', 0)),
                            'font_outline_color': p['scuro']},
           costanti={'shadow_offset_x': p.get('ombra_dx', 0), 'shadow_offset_y': p.get('ombra_dy', 0), 'outline_size': 0})
    t.tipo('Button', carattere=f['tasto'], misura=p['misura_tasto'], stili=p['tasto'],
           colori={'font_color': p['tasto_testo'], 'font_hover_color': p['tasto_fuoco'], 'font_focus_color': p['tasto_fuoco'],
                   'font_pressed_color': p['tasto_fuoco'], 'font_hover_pressed_color': p['tasto_fuoco'],
                   'font_disabled_color': p['spento'], 'font_outline_color': p['scuro']},
           costanti={'outline_size': p.get('contorno_tasto', 0), 'h_separation': 8})
    t.tipo('PanelContainer', stili={'panel': p['pannello']})
    t.tipo('Panel', stili={'panel': p['pannello']})
    t.tipo('LineEdit', colori={'font_color': p['testo'], 'caret_color': p['accento'], 'font_placeholder_color': p['spento']},
           stili={'normal': p['campo'], 'focus': p['tasto']['focus'], 'read_only': p['campo']})
    t.tipo('ProgressBar', stili={'background': p['barra_fondo'], 'fill': p['barra_vita']}, colori={'font_color': p['testo']})
    t.tipo('TitleLabel', base='Label', carattere=f['titolo'], misura=p['misura_titolo'],
           colori={'font_color': p['titolo'], 'font_shadow_color': p['ombra_titolo'], 'font_outline_color': p['scuro']},
           costanti={'shadow_offset_x': p['ombra_titolo_dx'], 'shadow_offset_y': p['ombra_titolo_dy'],
                     'shadow_outline_size': p.get('alone_titolo', 0), 'outline_size': p.get('contorno_titolo', 0)})
    t.tipo('HeaderLabel', base='Label', carattere=f['intestazione'], misura=p['misura_intestazione'], colori={'font_color': p['titolo']})
    t.tipo('SubheaderLabel', base='Label', carattere=f['intestazione'], misura=p['misura_sotto'], colori={'font_color': p['accento']})
    t.tipo('ValueLabel', base='Label', carattere=f['numeri'], colori={'font_color': p['valore']})
    t.tipo('ErrorLabel', base='Label', colori={'font_color': p['errore']})
    t.tipo('SmallLabel', base='Label', misura=p['misura_piccola'], colori={'font_color': p['spento_chiaro']})
    t.tipo('HudLabel', base='Label', carattere=f['numeri'], misura=p['misura_hud'],
           colori={'font_color': p['testo_hud'], 'font_outline_color': p['scuro']}, costanti={'outline_size': p['contorno_hud']})
    t.tipo('MenuBacking', base='Panel', stili={'panel': p['retro_menu']}, costanti={'margin': p['margine_menu']})
    t.tipo('InventoryPanel', base='PanelContainer', stili={'panel': p['inventario']})
    t.tipo('HudFrame', base='PanelContainer', stili={'panel': p['cornice_hud']})
    t.tipo('HealthBar', base='ProgressBar', stili={'background': p['barra_fondo'], 'fill': p['barra_vita']})
    t.tipo('StaminaBar', base='ProgressBar', stili={'background': p['barra_fondo_sottile'], 'fill': p['barra_resistenza']})
    t.tipo('CooldownBar', base='ProgressBar', stili={'background': scatola(margini=(0, 0)), 'fill': p['attesa']})
    t.tipo('AbilitySlot', base='PanelContainer', stili={'panel': p['casella']})
    t.tipo('SlotButton', base='Button', stili=p['posto'], misura=p['misura_posto'])
    t.tipo('PotionSlot', base='Button', stili=p['posto'], misura=p['misura_posto'], carattere=f['numeri'])
    t.tipo('CorpsePanel', base='PanelContainer', stili={'panel': p['corpo']})
    t.tipo('ToastPanel', base='PanelContainer', stili={'panel': p['avviso']})
    t.tipo('MarkPainter', colori={'light': p['segno_chiaro'], 'dark': p['segno_scuro'], 'danger': p['segno_pericolo'],
                                  'warning': p['segno_avviso']},
           costanti={'font_size': p['misura_segno'], 'outline_size': p['contorno_segno']})


def tasti(normale, fuoco, premuto, spento, sopra=None):
    return {'normal': normale, 'hover': sopra or normale, 'pressed': premuto, 'disabled': spento, 'focus': fuoco}


def forgia():
    """A: ferro battuto ribattuto e luce di brace. Pesante, caldo, smussi a bisello."""
    t = Tema('forgia')
    f = {'testo': t.carattere('alegreya'), 'tasto': t.carattere('alegreya_bold', spaziatura=1), 'titolo': t.carattere('cinzel', 800, 6),
         'intestazione': t.carattere('cinzel', 700, 2), 'numeri': t.carattere('alegreya_bold')}
    ferro, ferro_chiaro, ferro_scuro, brace = '#2e2420', '#5e4b40', '#120c0a', '#f08a3c'
    bisello = (3, 2, 3, 5)
    p = {
        'misura': 19, 'misura_tasto': 22, 'misura_titolo': 92, 'misura_intestazione': 28, 'misura_sotto': 20, 'misura_piccola': 16,
        'misura_hud': 20, 'misura_posto': 17, 'misura_segno': 20, 'contorno_segno': 6, 'contorno_hud': 6, 'margine_menu': 36,
        'testo': colore('#e9dcc8'), 'testo_hud': colore('#fbeedb'), 'scuro': colore('#140c09'), 'accento': colore('#f0a35a'),
        'titolo': colore('#f6c47e'), 'valore': colore('#f8d9a6'), 'errore': colore('#ff7b5a'), 'spento': colore('#7a6a5f'),
        'spento_chiaro': colore('#b8a593'), 'tasto_testo': colore('#ead9c0'), 'tasto_fuoco': colore('#ffe2b0'),
        'ombra_titolo': colore('#ff6a1a', 0.55), 'ombra_titolo_dx': 0, 'ombra_titolo_dy': 0, 'alone_titolo': 14, 'contorno_titolo': 3,
        'ombra_testo': colore('#000000', 0.6), 'ombra_dy': 2,
        'tasto': tasti(
            normale=scatola(ferro, bordo=bisello, colore_bordo='#4a3a32', raggio=3, margini=(30, 10, 30, 12), ombra=('#000000', 0.55, 6, (0, 4))),
            sopra=scatola('#3a2c25', bordo=bisello, colore_bordo='#6a5244', raggio=3, margini=(30, 10, 30, 12)),
            fuoco=scatola(None, bordo=3, colore_bordo=brace, raggio=4, espandi=3),
            premuto=scatola('#1c1512', bordo=(3, 5, 3, 2), colore_bordo='#0e0907', raggio=3, margini=(30, 12, 30, 10)),
            spento=scatola('#1e1916', bordo=2, colore_bordo='#2e2622', raggio=3, margini=(30, 10, 30, 12))),
        'pannello': scatola('#1d1613', 0.96, bordo=bisello, colore_bordo=ferro_chiaro, raggio=4, margini=(22, 18),
                            ombra=('#000000', 0.6, 14, (0, 8))),
        'campo': scatola('#120d0b', bordo=(2, 3, 2, 2), colore_bordo='#3e312b', raggio=2, margini=(12, 8)),
        'retro_menu': scatola('#160f0d', 0.9, bordo=(4, 3, 4, 7), colore_bordo='#4b3b33', raggio=6, margini=(0, 0),
                              ombra=('#ff5a14', 0.18, 40, (0, 10))),
        'inventario': scatola('#1b1411', 0.97, bordo=(4, 3, 4, 7), colore_bordo=ferro_chiaro, raggio=5, margini=(26, 20),
                              ombra=('#000000', 0.65, 18, (0, 10))),
        'cornice_hud': scatola('#17110e', 0.88, bordo=(3, 2, 3, 5), colore_bordo='#5a473d', raggio=4, margini=(16, 12),
                               ombra=('#000000', 0.5, 10, (0, 4))),
        'barra_fondo': scatola('#0f0a08', bordo=2, colore_bordo='#4a3a32', raggio=2, margini=(0, 0)),
        'barra_fondo_sottile': scatola('#0f0a08', bordo=1, colore_bordo='#3a2e28', raggio=1, margini=(0, 0)),
        'barra_vita': scatola('#c23b24', bordo=(0, 3, 0, 0), colore_bordo='#f0703f', raggio=2, margini=(0, 0)),
        'barra_resistenza': scatola('#d99a33', bordo=(0, 2, 0, 0), colore_bordo='#f8cd70', raggio=1, margini=(0, 0)),
        'attesa': scatola('#000000', 0.62, margini=(0, 0)),
        'casella': scatola('#231b17', bordo=(3, 2, 3, 5), colore_bordo='#6b5649', raggio=3, margini=(6, 6),
                           ombra=('#ff6a1a', 0.12, 8, (0, 0))),
        'posto': tasti(
            normale=scatola('#261e1a', bordo=(2, 2, 2, 4), colore_bordo='#4e3e35', raggio=3, margini=(14, 8, 14, 10)),
            sopra=scatola('#33271f', bordo=(2, 2, 2, 4), colore_bordo='#6a5244', raggio=3, margini=(14, 8, 14, 10)),
            fuoco=scatola(None, bordo=3, colore_bordo=brace, raggio=4, espandi=2),
            premuto=scatola('#17110e', bordo=(2, 4, 2, 2), colore_bordo='#0e0907', raggio=3, margini=(14, 10, 14, 8)),
            spento=scatola('#1a1512', bordo=2, colore_bordo='#2a221e', raggio=3, margini=(14, 8, 14, 10))),
        'corpo': scatola('#140f0d', bordo=(2, 2, 2, 4), colore_bordo='#7a3a26', raggio=4, margini=(14, 10)),
        'avviso': scatola('#1b1411', 0.96, bordo=(3, 2, 3, 5), colore_bordo=brace, raggio=4, margini=(24, 14),
                          ombra=('#ff6a1a', 0.35, 20, (0, 0))),
        'segno_chiaro': colore('#f6e8d2'), 'segno_scuro': colore('#160d09'), 'segno_pericolo': colore('#e2503a'),
        'segno_avviso': colore('#f2a640'),
    }
    comuni(t, p, f)
    t.scrivi()


def runa():
    """B: lastre di ossidiana inclinate, incise di luce fredda. Taglienti, leggere, scivolano di lato."""
    t = Tema('runa')
    f = {'testo': t.carattere('alegreya', spaziatura=1), 'tasto': t.carattere('alegreya_bold', spaziatura=2),
         'titolo': t.carattere('mono', 200, 22), 'intestazione': t.carattere('mono', 500, 4), 'numeri': t.carattere('mono', 500)}
    ghiaccio, inciso, vetro = '#8ff0ff', '#3fa9c4', '#0f1528'
    pendenza = (0.22, 0)
    p = {
        'misura': 18, 'misura_tasto': 20, 'misura_titolo': 88, 'misura_intestazione': 24, 'misura_sotto': 17, 'misura_piccola': 15,
        'misura_hud': 17, 'misura_posto': 16, 'misura_segno': 17, 'contorno_segno': 5, 'contorno_hud': 4, 'margine_menu': 28,
        'testo': colore('#cfe3ee'), 'testo_hud': colore('#e8fbff'), 'scuro': colore('#060913'), 'accento': colore(ghiaccio),
        'titolo': colore('#e6fbff'), 'valore': colore('#a8f3ff'), 'errore': colore('#ff6f9a'), 'spento': colore('#56627c'),
        'spento_chiaro': colore('#8a9ab8'), 'tasto_testo': colore('#bfd8e6'), 'tasto_fuoco': colore('#f2feff'),
        'ombra_titolo': colore('#40e0ff', 0.55), 'ombra_titolo_dx': 0, 'ombra_titolo_dy': 0, 'alone_titolo': 10,
        'tasto': tasti(
            normale=scatola(vetro, 0.82, bordo=(4, 1, 1, 1), colore_bordo=inciso, alfa_bordo=0.8, margini=(34, 10, 30, 10), inclina=pendenza),
            sopra=scatola('#16203a', 0.9, bordo=(4, 1, 1, 1), colore_bordo=ghiaccio, margini=(34, 10, 30, 10), inclina=pendenza),
            fuoco=scatola('#2a6f8a', 0.35, bordo=(6, 2, 2, 2), colore_bordo=ghiaccio, espandi=(2, 2, 2, 2), inclina=pendenza),
            premuto=scatola('#08243a', 0.95, bordo=(4, 1, 1, 1), colore_bordo=ghiaccio, margini=(34, 10, 30, 10), inclina=pendenza),
            spento=scatola('#0c1020', 0.6, bordo=(4, 1, 1, 1), colore_bordo='#26304a', margini=(34, 10, 30, 10), inclina=pendenza)),
        'pannello': scatola(vetro, 0.86, bordo=(1, 1, 1, 1), colore_bordo=inciso, alfa_bordo=0.6, margini=(22, 16),
                            ombra=('#000000', 0.5, 18, (0, 0))),
        'campo': scatola('#070b18', 0.9, bordo=(0, 0, 0, 2), colore_bordo=inciso, margini=(10, 6)),
        'retro_menu': scatola('#0a0f20', 0.55, bordo=(0, 0, 0, 0), margini=(0, 0), inclina=(0.08, 0),
                              ombra=('#000000', 0.35, 30, (0, 0))),
        'inventario': scatola('#0c1224', 0.9, bordo=(6, 1, 1, 1), colore_bordo=inciso, alfa_bordo=0.85, margini=(28, 18, 22, 18),
                              ombra=('#40e0ff', 0.12, 26, (0, 0))),
        'cornice_hud': scatola('#0a1020', 0.55, bordo=(0, 1, 0, 1), colore_bordo=inciso, alfa_bordo=0.5, margini=(18, 8), inclina=pendenza),
        'barra_fondo': scatola('#05070f', 0.85, bordo=1, colore_bordo='#24304d', margini=(0, 0), inclina=(0.6, 0)),
        'barra_fondo_sottile': scatola('#05070f', 0.85, margini=(0, 0), inclina=(0.6, 0)),
        'barra_vita': scatola('#ff4f86', bordo=(0, 0, 2, 0), colore_bordo='#ffd0e0', margini=(0, 0), inclina=(0.6, 0),
                              ombra=('#ff4f86', 0.45, 8, (0, 0))),
        'barra_resistenza': scatola('#40d8f5', margini=(0, 0), inclina=(0.6, 0), ombra=('#40d8f5', 0.4, 6, (0, 0))),
        'attesa': scatola('#02040a', 0.7, margini=(0, 0), inclina=pendenza),
        'casella': scatola('#0f1730', 0.8, bordo=(4, 1, 1, 1), colore_bordo=inciso, margini=(18, 6), inclina=pendenza),
        'posto': tasti(
            normale=scatola('#111a33', 0.85, bordo=(3, 1, 1, 1), colore_bordo='#2c5d78', margini=(18, 8), inclina=(0.12, 0)),
            sopra=scatola('#17233f', 0.9, bordo=(3, 1, 1, 1), colore_bordo=ghiaccio, margini=(18, 8), inclina=(0.12, 0)),
            fuoco=scatola('#2a6f8a', 0.3, bordo=(5, 2, 2, 2), colore_bordo=ghiaccio, espandi=2, inclina=(0.12, 0)),
            premuto=scatola('#08243a', bordo=(3, 1, 1, 1), colore_bordo=ghiaccio, margini=(18, 8), inclina=(0.12, 0)),
            spento=scatola('#0b0f1d', 0.6, bordo=(3, 1, 1, 1), colore_bordo='#232b40', margini=(18, 8), inclina=(0.12, 0))),
        'corpo': scatola('#160f26', 0.85, bordo=(4, 0, 0, 0), colore_bordo='#b07cff', margini=(16, 10)),
        'avviso': scatola('#0b1226', 0.94, bordo=(6, 1, 1, 1), colore_bordo=ghiaccio, margini=(26, 12), inclina=(0.1, 0),
                          ombra=('#40e0ff', 0.3, 18, (0, 0))),
        'segno_chiaro': colore('#eafcff'), 'segno_scuro': colore('#050812'), 'segno_pericolo': colore('#ff4f86'),
        'segno_avviso': colore('#ffd166'),
    }
    comuni(t, p, f)
    t.scrivi()


def blocco():
    """C: blocchi pieni della tavolozza voxel, ombre dure e bordi a gradino. Giocoso, da arcade, leggibile da lontano."""
    t = Tema('blocco')
    f = {'testo': t.carattere('pixel', 450), 'tasto': t.carattere('pixel', 700, 1), 'titolo': t.carattere('pixel', 700, 4),
         'intestazione': t.carattere('pixel', 700, 1), 'numeri': t.carattere('pixel', 600)}
    ocra, ocra_chiaro, ocra_scuro, notte, giallo = '#ce925d', '#e8b47f', '#8c5a33', '#3d303c', '#f1c669'
    blocco3d = (4, 4, 8, 10)
    p = {
        'misura': 18, 'misura_tasto': 24, 'misura_titolo': 112, 'misura_intestazione': 28, 'misura_sotto': 19, 'misura_piccola': 15,
        'misura_hud': 22, 'misura_posto': 16, 'misura_segno': 20, 'contorno_segno': 6, 'contorno_hud': 8, 'margine_menu': 30,
        'testo': colore('#f6ecdf'), 'testo_hud': colore('#fff6e6'), 'scuro': colore('#271c22'), 'accento': colore(giallo),
        'titolo': colore(giallo), 'valore': colore('#bfe38a'), 'errore': colore('#ff7b6b'), 'spento': colore('#9a8c84'),
        'spento_chiaro': colore('#c9b8ae'), 'tasto_testo': colore('#2b1d16'), 'tasto_fuoco': colore('#1e140f'),
        'ombra_titolo': colore('#271c22'), 'ombra_titolo_dx': 8, 'ombra_titolo_dy': 8, 'contorno_titolo': 10,
        'tasto': tasti(
            normale=scatola(ocra, bordo=blocco3d, colore_bordo=ocra_scuro, margini=(30, 10, 34, 16)),
            sopra=scatola(ocra_chiaro, bordo=blocco3d, colore_bordo=ocra_scuro, margini=(30, 10, 34, 16)),
            fuoco=scatola(None, bordo=6, colore_bordo='#fff1b8', espandi=6),
            premuto=scatola(giallo, bordo=(4, 10, 4, 4), colore_bordo=ocra_scuro, margini=(30, 16, 34, 10)),
            spento=scatola('#6e6259', bordo=blocco3d, colore_bordo='#4c423d', margini=(30, 10, 34, 16))),
        'pannello': scatola(notte, bordo=(6, 6, 10, 12), colore_bordo='#231a22', margini=(22, 18)),
        'campo': scatola('#271c22', bordo=4, colore_bordo='#5c4a58', margini=(12, 8)),
        'retro_menu': scatola(notte, 0.92, bordo=(6, 6, 12, 14), colore_bordo='#231a22', margini=(0, 0)),
        'inventario': scatola(notte, 0.97, bordo=(6, 6, 12, 14), colore_bordo='#231a22', margini=(24, 18)),
        'cornice_hud': scatola(notte, 0.92, bordo=(4, 4, 8, 10), colore_bordo='#231a22', margini=(14, 10)),
        'barra_fondo': scatola('#271c22', bordo=4, colore_bordo='#1a1218', margini=(0, 0)),
        'barra_fondo_sottile': scatola('#271c22', bordo=4, colore_bordo='#1a1218', margini=(0, 0)),
        'barra_vita': scatola('#d9473c', bordo=(0, 4, 0, 6), colore_bordo='#9c2c25', margini=(0, 0)),
        'barra_resistenza': scatola('#8fbf57', bordo=(0, 4, 0, 6), colore_bordo='#5f8a35', margini=(0, 0)),
        'attesa': scatola('#1a1218', 0.7, margini=(0, 0)),
        'casella': scatola('#5c4a58', bordo=(4, 4, 8, 10), colore_bordo='#231a22', margini=(6, 6)),
        'posto': tasti(
            normale=scatola('#5c4a58', bordo=(3, 3, 6, 8), colore_bordo='#231a22', margini=(14, 8, 17, 13)),
            sopra=scatola('#6e5b6a', bordo=(3, 3, 6, 8), colore_bordo='#231a22', margini=(14, 8, 17, 13)),
            fuoco=scatola(None, bordo=5, colore_bordo=giallo, espandi=4),
            premuto=scatola('#473a45', bordo=(3, 8, 3, 3), colore_bordo='#231a22', margini=(14, 13, 17, 8)),
            spento=scatola('#4a3f48', bordo=(3, 3, 6, 8), colore_bordo='#2e252c', margini=(14, 8, 17, 13))),
        'corpo': scatola('#4a2e2e', bordo=(4, 4, 8, 10), colore_bordo='#231a22', margini=(14, 10)),
        'avviso': scatola(notte, bordo=(6, 6, 10, 12), colore_bordo='#231a22', margini=(24, 14)),
        'segno_chiaro': colore('#fff4de'), 'segno_scuro': colore('#271c22'), 'segno_pericolo': colore('#e5483c'),
        'segno_avviso': colore(giallo),
    }
    comuni(t, p, f)
    t.scrivi()


if __name__ == '__main__':
    forgia()
    runa()
    blocco()
