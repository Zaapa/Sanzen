"""Scrive il tema «Forgia» del gioco (SNZ-75, dalla direzione A di SNZ-194): gioco/scenes/ui/forgia/tema.tres.

È il tema del progetto (project.godot, gui/theme/custom): un Theme di Godot fatto di StyleBoxFlat, dei caratteri di
gioco/asset/font/ e di poche GradientTexture2D per le icone (spunte, interruttori, cursori). Ferro battuto con bordi smussati
e luce di brace; titoli in Cinzel, testo in Alegreya Sans, il codice d'invito in JetBrains Mono. Nessun testo sotto 24 px a
1080p. Le scene non ritoccano colori né misure dei caratteri: scelgono un tipo di qui con theme_type_variation (TitleLabel,
HeaderLabel, HudFrame, SlotButton…). Chi ritocca a mano il tema riporta il ritocco qui, o la prossima volta si perde.

    python prova/genera_tema_forgia.py
"""
import os

USCITA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco', 'scenes', 'ui', 'forgia', 'tema.tres')

FONT = {
    'cinzel': 'res://asset/font/cinzel/Cinzel.ttf',
    'alegreya': 'res://asset/font/alegreya_sans/AlegreyaSans-Regular.ttf',
    'alegreya_bold': 'res://asset/font/alegreya_sans/AlegreyaSans-Bold.ttf',
    'mono': 'res://asset/font/jetbrains_mono/JetBrainsMono.ttf',
}
WGHT = 2003265652  # il tag OpenType «wght»

# La misura più piccola di un testo, a 1080p (SNZ-75).
MINIMO = 24


def colore(esadecimale, a=1.0):
    h = esadecimale.lstrip('#')
    r, g, b = (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return f'Color({r:.4g}, {g:.4g}, {b:.4g}, {a:.4g})'


def quattro(valore):
    return valore if isinstance(valore, (tuple, list)) else (valore,) * 4


def scatola(fondo=None, alfa=1.0, bordo=0, colore_bordo=None, alfa_bordo=1.0, raggio=0, margini=(16, 8), ombra=None, espandi=0):
    """Una StyleBoxFlat: bordo e raggio per lato (sinistra, alto, destra, basso) e per angolo (alto-sx, alto-dx, basso-dx, basso-sx)."""
    ml, mt = margini[0], margini[1]
    mr, mb = (margini[2], margini[3]) if len(margini) == 4 else (ml, mt)
    righe = [f'content_margin_left = {ml}.0', f'content_margin_top = {mt}.0', f'content_margin_right = {mr}.0',
             f'content_margin_bottom = {mb}.0']
    righe.append('draw_center = false' if fondo is None else f'bg_color = {colore(fondo, alfa)}')
    for lato, valore in zip(('left', 'top', 'right', 'bottom'), quattro(bordo)):
        if valore:
            righe.append(f'border_width_{lato} = {valore}')
    if colore_bordo:
        righe.append(f'border_color = {colore(colore_bordo, alfa_bordo)}')
    for angolo, valore in zip(('top_left', 'top_right', 'bottom_right', 'bottom_left'), quattro(raggio)):
        if valore:
            righe.append(f'corner_radius_{angolo} = {valore}')
    for lato, valore in zip(('left', 'top', 'right', 'bottom'), quattro(espandi)):
        if valore:
            righe.append(f'expand_margin_{lato} = {valore}.0')
    if ombra:
        tinta, alfa_ombra, misura, (dx, dy) = ombra
        righe += [f'shadow_color = {colore(tinta, alfa_ombra)}', f'shadow_size = {misura}', f'shadow_offset = Vector2({dx}, {dy})']
    return ('StyleBoxFlat', righe)


def vuota():
    return ('StyleBoxEmpty', [])


def variazione(font, peso=None, spaziatura=0):
    righe = [f'base_font = ExtResource("{font}")']
    if peso:
        righe.append(f'variation_opentype = {{{WGHT}: {peso}}}')
    if spaziatura:
        righe.append(f'spacing_glyph = {spaziatura}')
    return ('FontVariation', righe)


class Tema:
    def __init__(self):
        self.esterni = []
        self.interni = []
        # Le risorse col loro nome (SNZ-220): dopo le numerate, così un nome nuovo non sposta i numeri delle altre.
        self.nominate = []
        self.voci = []

    def risorsa(self, risorsa, nome=None):
        tipo, righe = risorsa
        if nome:
            ident = f'{tipo}_{nome}'
            self.nominate.append((ident, tipo, righe))
        else:
            ident = f'{tipo}_{len(self.interni) + 1}'
            self.interni.append((ident, tipo, righe))
        return f'SubResource("{ident}")'

    def carattere(self, chiave, peso=None, spaziatura=0):
        if chiave not in self.esterni:
            self.esterni.append(chiave)
        if peso is None and not spaziatura:
            return f'ExtResource("{chiave}")'
        return self.risorsa(variazione(chiave, peso, spaziatura))

    def icona(self, larghezza, altezza, riempimento, da, a, tappe):
        """Una GradientTexture2D a fasce nette: tappe è [(posizione, colore)]; riempimento 0 lineare, 1 radiale, 2 quadrato."""
        sfumatura = self.risorsa(('Gradient', [
            'interpolation_mode = 1',
            'offsets = PackedFloat32Array(' + ', '.join(f'{p:g}' for p, _ in tappe) + ')',
            'colors = PackedColorArray(' + ', '.join(c[len('Color('):-1] for _, c in tappe) + ')',
        ]))
        return self.risorsa(('GradientTexture2D', [
            f'gradient = {sfumatura}', f'width = {larghezza}', f'height = {altezza}', f'fill = {riempimento}',
            f'fill_from = Vector2({da[0]}, {da[1]})', f'fill_to = Vector2({a[0]}, {a[1]})',
        ]))

    def v(self, chiave, valore):
        self.voci.append((chiave, valore))

    def tipo(self, nome, base=None, colori=None, costanti=None, carattere=None, misura=None, stili=None, icone=None):
        if base:
            self.v(f'{nome}/base_type', f'&"{base}"')
        for chiave, valore in (colori or {}).items():
            self.v(f'{nome}/colors/{chiave}', valore)
        for chiave, valore in (costanti or {}).items():
            self.v(f'{nome}/constants/{chiave}', valore)
        if carattere:
            self.v(f'{nome}/fonts/font', carattere)
        if misura:
            assert misura >= MINIMO, f'{nome}: {misura} px, sotto i {MINIMO}'
            self.v(f'{nome}/font_sizes/font_size', misura)
        for chiave, valore in (icone or {}).items():
            self.v(f'{nome}/icons/{chiave}', valore)
        for chiave, valore in (stili or {}).items():
            self.v(f'{nome}/styles/{chiave}', self.risorsa(valore) if isinstance(valore, tuple) else valore)

    def scrivi(self, percorso):
        righe = [f'[gd_resource type="Theme" load_steps={len(self.esterni) + len(self.interni) + len(self.nominate) + 1} format=3]', '']
        for chiave in self.esterni:
            righe.append(f'[ext_resource type="FontFile" path="{FONT[chiave]}" id="{chiave}"]')
        righe.append('')
        for ident, tipo, contenuto in self.interni + self.nominate:
            righe.append(f'[sub_resource type="{tipo}" id="{ident}"]')
            righe += contenuto
            righe.append('')
        righe.append('[resource]')
        for chiave, valore in self.voci:
            righe.append(f'{chiave} = {valore}')
        os.makedirs(os.path.dirname(percorso), exist_ok=True)
        with open(percorso, 'w', encoding='utf-8', newline='\n') as file:
            file.write('\n'.join(righe) + '\n')
        print(os.path.normpath(percorso))


# La tavolozza della Forgia.
FERRO, FERRO_SOPRA, FERRO_CHIARO, FERRO_BORDO = '#2e2420', '#3a2c25', '#5e4b40', '#4a3a32'
BRACE, BRACE_CHIARA = '#f08a3c', '#ffc27a'
FONDO, FONDO_SCURO = '#1d1613', '#120d0b'
BISELLO = (3, 2, 3, 5)

TESTO, TESTO_HUD, SCURO = colore('#e9dcc8'), colore('#fbeedb'), colore('#140c09')
ACCENTO, TITOLO, VALORE = colore('#f0a35a'), colore('#f6c47e'), colore('#f8d9a6')
ERRORE, AVVISO, SPENTO, SPENTO_CHIARO = colore('#ff7b5a'), colore('#ffc75a'), colore('#7a6a5f'), colore('#b8a593')
TASTO_TESTO, TASTO_FUOCO = colore('#ead9c0'), colore('#ffe2b0')

# La cella dell'inventario e il margine delle icone dentro (SNZ-81).
CELLA = 64
MARGINE_ICONA = 7

MISURA = {'testo': 26, 'tasto': 28, 'titolo': 104, 'intestazione': 40, 'sotto': 30, 'piccola': 24, 'hud': 26, 'posto': 24,
          'segno': 24, 'codice': 28, 'annuncio': 56, 'invito': 30,
          'invito_piccolo': 24, 'danno': 34, 'danno_piccolo': 26}


def tasti(normale, fuoco, premuto, spento, sopra=None, premuto_sopra=None):
    return {'normal': normale, 'hover': sopra or normale, 'pressed': premuto, 'hover_pressed': premuto_sopra or premuto,
            'disabled': spento, 'focus': fuoco}


def fuoco(espandi=0):
    """Il focus: un bordo color brace sulla voce, che si vede col controller e con la tastiera; dentro il suo rettangolo, così
    una lista che scorre (e taglia ciò che esce) non lo taglia."""
    return scatola(None, bordo=3, colore_bordo=BRACE, raggio=4, espandi=espandi, margini=(0, 0))


def tasto_ferro(margini=(30, 10, 30, 12)):
    a, b, c, d = margini
    return tasti(
        normale=scatola(FERRO, bordo=BISELLO, colore_bordo=FERRO_BORDO, raggio=3, margini=margini, ombra=('#000000', 0.55, 6, (0, 4))),
        sopra=scatola(FERRO_SOPRA, bordo=BISELLO, colore_bordo='#6a5244', raggio=3, margini=margini),
        fuoco=fuoco(),
        # Premuto (e acceso, per le voci da scegliere): il ferro si abbassa e il bordo prende la brace.
        premuto=scatola('#3b2418', bordo=(3, 5, 3, 2), colore_bordo='#b8612a', raggio=3, margini=(a, d, c, b)),
        premuto_sopra=scatola('#47291b', bordo=(3, 5, 3, 2), colore_bordo=BRACE, raggio=3, margini=(a, d, c, b)),
        spento=scatola('#1e1916', bordo=2, colore_bordo='#2e2622', raggio=3, margini=margini))


def colori_tasto():
    return {'font_color': TASTO_TESTO, 'font_hover_color': TASTO_FUOCO, 'font_focus_color': TASTO_FUOCO,
            'font_pressed_color': colore(BRACE_CHIARA), 'font_hover_pressed_color': colore(BRACE_CHIARA),
            'font_disabled_color': SPENTO, 'font_outline_color': SCURO,
            'icon_normal_color': TASTO_TESTO, 'icon_hover_color': TASTO_FUOCO, 'icon_focus_color': TASTO_FUOCO,
            'icon_pressed_color': colore(BRACE_CHIARA), 'icon_disabled_color': SPENTO}


def forgia():
    t = Tema()
    testo = t.carattere('alegreya')
    grassetto = t.carattere('alegreya_bold')
    f_tasto = t.carattere('alegreya_bold', spaziatura=1)
    f_titolo = t.carattere('cinzel', 800, 6)
    f_intestazione = t.carattere('cinzel', 700, 2)
    f_codice = t.carattere('mono', 600)

    t.v('default_font', testo)
    t.v('default_font_size', MISURA['testo'])

    # Le icone, a fasce nette: la spunta di una casella, il tondo di una scelta, l'interruttore, il cursore.
    trasparente = colore('#000000', 0)

    def casella(dentro, bordo=FERRO_CHIARO):
        return t.icona(32, 32, 2, (0.5, 0.5), (1, 0.5), [(0, dentro), (0.5, colore(FONDO_SCURO)), (0.74, colore(bordo)), (0.94, trasparente)])

    def tondo(dentro, bordo=FERRO_CHIARO):
        return t.icona(32, 32, 1, (0.5, 0.5), (1, 0.5), [(0, dentro), (0.42, colore(FONDO_SCURO)), (0.72, colore(bordo)), (0.92, trasparente)])

    def leva(sinistra, destra):
        return t.icona(64, 32, 0, (0, 0.5), (1, 0.5), [(0, colore(sinistra)), (0.5, colore(destra)), (0.97, trasparente)])

    def cursore(dentro):
        return t.icona(28, 28, 1, (0.5, 0.5), (1, 0.5), [(0, colore(dentro)), (0.55, colore(BRACE)), (0.8, colore('#3b2418')), (0.95, trasparente)])

    spunta_si, spunta_no, spunta_spenta = casella(colore(BRACE)), casella(colore(FONDO_SCURO)), casella(colore('#1a1512'), '#2e2622')
    tondo_si, tondo_no, tondo_spento = tondo(colore(BRACE)), tondo(colore(FONDO_SCURO)), tondo(colore('#1a1512'), '#2e2622')
    leva_si, leva_no, leva_spenta = leva('#3b2418', BRACE), leva(FERRO_CHIARO, FONDO_SCURO), leva('#2e2622', '#1a1512')
    cursore_fermo, cursore_acceso = cursore('#f8b06a'), cursore('#fff0d4')

    t.tipo('Label', colori={'font_color': TESTO, 'font_shadow_color': colore('#000000', 0.6), 'font_outline_color': SCURO},
           costanti={'shadow_offset_x': 0, 'shadow_offset_y': 2, 'outline_size': 0})
    t.tipo('Button', carattere=f_tasto, misura=MISURA['tasto'], stili=tasto_ferro(), colori=colori_tasto(),
           costanti={'outline_size': 0, 'h_separation': 12})
    t.tipo('OptionButton', carattere=f_tasto, misura=MISURA['tasto'], stili=tasto_ferro((24, 10, 48, 12)), colori=colori_tasto(),
           costanti={'h_separation': 12, 'arrow_margin': 16, 'modulate_arrow': 1})
    voce = {'font_color': TESTO, 'font_hover_color': TASTO_FUOCO, 'font_focus_color': TASTO_FUOCO, 'font_pressed_color': colore(BRACE_CHIARA),
            'font_hover_pressed_color': colore(BRACE_CHIARA), 'font_disabled_color': SPENTO}

    def stili_casella():
        stili = tasti(normale=vuota(), sopra=scatola('#2a201b', 0.6, raggio=3, margini=(6, 6)), fuoco=fuoco(), premuto=vuota(), spento=vuota())
        stili['hover_pressed'] = stili['hover']
        return stili

    t.tipo('CheckBox', carattere=testo, misura=MISURA['testo'], stili=stili_casella(), colori=voce, costanti={'h_separation': 12, 'check_v_offset': 0},
           icone={'checked': spunta_si, 'unchecked': spunta_no, 'checked_disabled': spunta_spenta, 'unchecked_disabled': spunta_spenta,
                  'radio_checked': tondo_si, 'radio_unchecked': tondo_no, 'radio_checked_disabled': tondo_spento,
                  'radio_unchecked_disabled': tondo_spento})
    t.tipo('CheckButton', carattere=testo, misura=MISURA['testo'], stili=stili_casella(), colori=voce, costanti={'h_separation': 12},
           icone={'checked': leva_si, 'unchecked': leva_no, 'checked_disabled': leva_spenta, 'unchecked_disabled': leva_spenta,
                  'checked_mirrored': leva_si, 'unchecked_mirrored': leva_no, 'checked_disabled_mirrored': leva_spenta,
                  'unchecked_disabled_mirrored': leva_spenta})

    pannello = scatola(FONDO, 0.96, bordo=BISELLO, colore_bordo=FERRO_CHIARO, raggio=4, margini=(28, 22), ombra=('#000000', 0.6, 14, (0, 8)))
    t.tipo('PanelContainer', stili={'panel': pannello})
    t.tipo('Panel', stili={'panel': pannello})
    campo = scatola(FONDO_SCURO, bordo=(2, 3, 2, 2), colore_bordo='#3e312b', raggio=2, margini=(14, 8))
    campo_fuoco = scatola(None, bordo=3, colore_bordo=BRACE, raggio=3, espandi=1, margini=(14, 8))
    campo_spento = scatola('#16110f', bordo=2, colore_bordo='#2a221e', raggio=2, margini=(14, 8))
    colori_campo = {'font_color': TESTO, 'caret_color': colore(BRACE), 'font_placeholder_color': SPENTO, 'font_uneditable_color': SPENTO_CHIARO,
                    'selection_color': colore(BRACE, 0.35), 'font_selected_color': TASTO_FUOCO, 'clear_button_color': SPENTO_CHIARO,
                    'clear_button_color_pressed': colore(BRACE)}
    t.tipo('LineEdit', carattere=testo, misura=MISURA['testo'], colori=colori_campo, costanti={'caret_width': 2},
           stili={'normal': campo, 'focus': campo_fuoco, 'read_only': campo_spento})
    t.tipo('TextEdit', carattere=testo, misura=MISURA['testo'], colori=colori_campo, stili={'normal': campo, 'focus': campo_fuoco, 'read_only': campo_spento})

    # Le schede: quella scelta è ferro acceso con la brace in alto, le altre ferro spento; il focus è la brace.
    def scheda(fondo, bordo, scelta):
        return scatola(fondo, bordo=(2, 4 if scelta else 2, 2, 0), colore_bordo=bordo, raggio=(4, 4, 0, 0), margini=(26, 10, 26, 10))

    stili_schede = {'tab_selected': scheda(FONDO, BRACE, True), 'tab_unselected': scheda('#17110e', FERRO_BORDO, False),
                    'tab_hovered': scheda(FERRO_SOPRA, '#6a5244', False), 'tab_disabled': scheda('#141010', '#2a221e', False),
                    'tab_focus': fuoco()}
    colori_schede = {'font_selected_color': colore(BRACE_CHIARA), 'font_unselected_color': SPENTO_CHIARO, 'font_hovered_color': TASTO_FUOCO,
                     'font_disabled_color': SPENTO, 'font_outline_color': SCURO}
    t.tipo('TabBar', carattere=f_tasto, misura=MISURA['tasto'], stili=stili_schede, colori=colori_schede, costanti={'h_separation': 6})
    t.tipo('TabContainer', carattere=f_tasto, misura=MISURA['tasto'], colori=colori_schede, costanti={'side_margin': 0},
           stili=dict(stili_schede, panel=scatola(FONDO, 0.96, bordo=(3, 2, 3, 5), colore_bordo=FERRO_CHIARO, raggio=(0, 4, 4, 4), margini=(24, 20)),
                      tabbar_background=vuota()))

    # La tendina di un OptionButton e i menu che si aprono.
    t.tipo('PopupMenu', carattere=testo, misura=MISURA['testo'],
           colori={'font_color': TESTO, 'font_hover_color': TASTO_FUOCO, 'font_disabled_color': SPENTO, 'font_accelerator_color': SPENTO_CHIARO,
                   'font_separator_color': SPENTO_CHIARO},
           costanti={'v_separation': 10, 'h_separation': 12, 'item_start_padding': 14, 'item_end_padding': 14},
           stili={'panel': scatola('#18120f', 0.98, bordo=(3, 2, 3, 5), colore_bordo=FERRO_CHIARO, raggio=4, margini=(6, 8), ombra=('#000000', 0.6, 12, (0, 6))),
                  'hover': scatola('#3b2418', bordo=(3, 0, 0, 0), colore_bordo=BRACE, raggio=2, margini=(6, 4)),
                  'separator': scatola('#4a3a32', margini=(0, 1))},
           icone={'checked': spunta_si, 'unchecked': spunta_no, 'radio_checked': tondo_si, 'radio_unchecked': tondo_no})
    t.tipo('TooltipPanel', stili={'panel': scatola('#18120f', 0.97, bordo=(2, 2, 2, 3), colore_bordo=BRACE, raggio=3, margini=(14, 8))})
    t.tipo('TooltipLabel', carattere=testo, misura=MISURA['piccola'], colori={'font_color': TESTO})

    # Cursori e barre di scorrimento: la guida è una scanalatura nel ferro, la parte piena e il cursore sono brace.
    guida = scatola(FONDO_SCURO, bordo=(1, 2, 1, 1), colore_bordo='#3e312b', raggio=3, margini=(0, 5))
    t.tipo('HSlider', stili={'slider': guida, 'grabber_area': scatola('#b8612a', raggio=3, margini=(0, 5)),
                             'grabber_area_highlight': scatola(BRACE, raggio=3, margini=(0, 5)), 'focus': fuoco(6)},
           icone={'grabber': cursore_fermo, 'grabber_highlight': cursore_acceso, 'grabber_disabled': cursore_fermo})
    t.tipo('VSlider', stili={'slider': guida, 'grabber_area': scatola('#b8612a', raggio=3, margini=(5, 0)),
                             'grabber_area_highlight': scatola(BRACE, raggio=3, margini=(5, 0)), 'focus': fuoco(6)},
           icone={'grabber': cursore_fermo, 'grabber_highlight': cursore_acceso, 'grabber_disabled': cursore_fermo})
    for barra, margini in (('VScrollBar', (6, 0)), ('HScrollBar', (0, 6))):
        t.tipo(barra, stili={'scroll': scatola(FONDO_SCURO, 0.8, raggio=3, margini=margini),
                             'scroll_focus': scatola(FONDO_SCURO, 0.8, bordo=2, colore_bordo=BRACE, raggio=3, margini=margini),
                             'grabber': scatola(FERRO_CHIARO, raggio=3, margini=margini), 'grabber_highlight': scatola('#8a6a55', raggio=3, margini=margini),
                             'grabber_pressed': scatola(BRACE, raggio=3, margini=margini)})
    t.tipo('ScrollContainer', stili={'panel': vuota(), 'focus': fuoco()})
    t.tipo('HSeparator', stili={'separator': scatola('#4a3a32', margini=(0, 1))}, costanti={'separation': 12})
    t.tipo('ProgressBar', carattere=grassetto, misura=MISURA['piccola'], colori={'font_color': TESTO_HUD, 'font_outline_color': SCURO},
           stili={'background': scatola('#0f0a08', bordo=2, colore_bordo=FERRO_BORDO, raggio=2, margini=(0, 0)),
                  'fill': scatola('#c86a2a', bordo=(0, 2, 0, 0), colore_bordo='#f8a65a', raggio=2, margini=(0, 0))})

    # I testi delle schermate.
    t.tipo('TitleLabel', base='Label', carattere=f_titolo, misura=MISURA['titolo'],
           colori={'font_color': TITOLO, 'font_shadow_color': colore('#ff6a1a', 0.55), 'font_outline_color': SCURO},
           costanti={'shadow_offset_x': 0, 'shadow_offset_y': 0, 'shadow_outline_size': 14, 'outline_size': 3})
    t.tipo('HeaderLabel', base='Label', carattere=f_intestazione, misura=MISURA['intestazione'], colori={'font_color': TITOLO})
    t.tipo('SubheaderLabel', base='Label', carattere=f_intestazione, misura=MISURA['sotto'], colori={'font_color': ACCENTO})
    t.tipo('ValueLabel', base='Label', carattere=grassetto, colori={'font_color': VALORE})
    t.tipo('ErrorLabel', base='Label', colori={'font_color': ERRORE})
    t.tipo('WarningLabel', base='Label', colori={'font_color': AVVISO})
    t.tipo('SmallLabel', base='Label', misura=MISURA['piccola'], colori={'font_color': SPENTO_CHIARO})
    t.tipo('CodeLabel', base='Label', carattere=f_codice, misura=MISURA['codice'], colori={'font_color': VALORE})
    t.tipo('HudLabel', base='Label', carattere=grassetto, misura=MISURA['hud'],
           colori={'font_color': TESTO_HUD, 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 6})
    t.tipo('BannerLabel', base='Label', carattere=f_titolo, misura=MISURA['annuncio'],
           colori={'font_color': TITOLO, 'font_outline_color': SCURO, 'font_shadow_color': colore('#ff6a1a', 0.5)},
           costanti={'outline_size': 8, 'shadow_offset_x': 0, 'shadow_offset_y': 0, 'shadow_outline_size': 12})
    t.tipo('InviteLabel', base='Label', carattere=grassetto, misura=MISURA['invito'],
           colori={'font_color': TASTO_FUOCO, 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 6},
           stili={'normal': scatola('#17110e', 0.82, bordo=(2, 2, 2, 4), colore_bordo=BRACE, alfa_bordo=0.8, raggio=4, margini=(22, 6))})
    t.tipo('LoadingLabel', base='Label', carattere=f_intestazione, misura=MISURA['intestazione'], colori={'font_color': TITOLO})

    # I pannelli.
    t.tipo('MenuFrame', base='Panel', stili={'panel': scatola('#160f0d', 0.9, bordo=(4, 3, 4, 7), colore_bordo='#4b3b33', raggio=6, margini=(0, 0),
                                                              ombra=('#ff5a14', 0.18, 40, (0, 10)))}, costanti={'margin': 40})
    # L'inventario si apre giocando (SNZ-81: ci si muove con lui aperto): il fondo lascia vedere il gioco dietro, il ferro del bordo resta pieno.
    t.tipo('InventoryPanel', base='PanelContainer', stili={'panel': scatola('#1b1411', 0.7, bordo=(4, 3, 4, 7), colore_bordo=FERRO_CHIARO, raggio=5,
                                                                              margini=(30, 24), ombra=('#000000', 0.3, 18, (0, 10)))})
    t.tipo('HudFrame', base='PanelContainer', stili={'panel': scatola('#17110e', 0.88, bordo=(3, 2, 3, 5), colore_bordo='#5a473d', raggio=4,
                                                                        margini=(18, 14), ombra=('#000000', 0.5, 10, (0, 4)))})
    # Gli avvisi piccoli (SNZ-269, `ToastStack`): una riga col posto dell'icona (`icon`, px) e il testo `HudLabel`; il bordo ha il colore della brace.
    t.tipo('ToastPanel', base='PanelContainer', stili={'panel': scatola('#17110e', 0.88, bordo=(3, 2, 3, 5), colore_bordo=BRACE, alfa_bordo=0.8, raggio=4,
                                                                          margini=(12, 8), ombra=('#000000', 0.5, 10, (0, 4)))}, costanti={'icon': 40})
    t.tipo('ForgeBand', base='Panel', stili={'panel': scatola('#211714', bordo=(0, 3, 0, 5), colore_bordo='#4d3b33', margini=(0, 0))})
    t.tipo('HealthBar', base='ProgressBar', stili={'background': scatola('#0f0a08', bordo=2, colore_bordo=FERRO_BORDO, raggio=2, margini=(0, 0)),
                                                   'fill': scatola('#c23b24', bordo=(0, 3, 0, 0), colore_bordo='#f0703f', raggio=2, margini=(0, 0))})
    # L'HUD (SNZ-220): la vita sottile e la fatica sotto, al centro in basso, e il rombo delle quattro scorciatoie nell'angolo.
    t.tipo('HudHealthBar', base='ProgressBar', stili={
        'background': t.risorsa(scatola('#0f0a08', 0.85, bordo=1, colore_bordo=FERRO_BORDO, raggio=2, margini=(0, 3)), 'hud_track'),
        'fill': t.risorsa(scatola('#c23b24', bordo=(0, 1, 0, 0), colore_bordo='#f0703f', raggio=2, margini=(0, 0)), 'hud_health')})
    t.tipo('HudStaminaBar', base='ProgressBar', stili={
        'background': t.risorsa(scatola('#0f0a08', 0.85, bordo=1, colore_bordo=FERRO_BORDO, raggio=2, margini=(0, 2)), 'hud_stamina_track'),
        'fill': t.risorsa(scatola('#e0ac4b', raggio=2, margini=(0, 0)), 'hud_stamina')})
    t.tipo('HudBars', costanti={'width': 480, 'separation': 4, 'margin_bottom': 36, 'label_gap': 10})
    t.tipo('QuickRombo', costanti={'slot_size': 72, 'gap': 6, 'margin': 32})

    # I posti dell'inventario e il tasto della pozione: ferro più piccolo, stessi stati.
    posto = tasti(
        normale=scatola('#261e1a', bordo=(2, 2, 2, 4), colore_bordo='#4e3e35', raggio=3, margini=(16, 8, 16, 10)),
        sopra=scatola('#33271f', bordo=(2, 2, 2, 4), colore_bordo='#6a5244', raggio=3, margini=(16, 8, 16, 10)),
        fuoco=fuoco(),
        premuto=scatola('#3b2418', bordo=(2, 4, 2, 2), colore_bordo='#b8612a', raggio=3, margini=(16, 10, 16, 8)),
        premuto_sopra=scatola('#47291b', bordo=(2, 4, 2, 2), colore_bordo=BRACE, raggio=3, margini=(16, 10, 16, 8)),
        spento=scatola('#1a1512', bordo=2, colore_bordo='#2a221e', raggio=3, margini=(16, 8, 16, 10)))
    t.tipo('SlotButton', base='Button', stili=posto, carattere=grassetto, misura=MISURA['posto'])
    t.tipo('QuickSlot', base='Button', stili=posto, carattere=grassetto, misura=MISURA['posto'])

    # La griglia dell'inventario (SNZ-81): la misura di una cella, quanto si vede (in centesimi) l'icona di un oggetto preso, il fondo incassato di ogni cella, il riquadro di un oggetto alla
    # sua misura (e preso, più spento), il numero della pila e dove andrebbe l'oggetto preso, verde se entra e rosso se no. Le celle
    # sono tasti trasparenti sopra gli oggetti: si vede solo il focus color brace (col controller) e la luce sotto il mouse.
    # Il margine delle icone (SNZ-81): l'icona di un oggetto sta a icon_margin px dal bordo della cella, uguale sui quattro lati e per
    # ogni misura (al più l'80% del lato di una cella); lo stesso negli slot dell'avatar e nei pulsanti della pila a terra.
    # Il suggerimento (SNZ-251): col mouse fermo su un oggetto, i suoi dettagli compaiono dopo tip_delay_ms millisecondi.
    t.tipo('InventoryGrid', costanti={'cell_size': CELLA, 'tile_inset': 3, 'held_icon_alpha': 45, 'icon_margin': MARGINE_ICONA, 'tip_delay_ms': 400})
    # Il pannello di un contenitore aperto (SNZ-240, il corpo): la sua griglia ha almeno min_rows righe.
    t.tipo('ContainerPanel', costanti={'min_rows': 4})
    # Gli slot dell'equipaggiamento intorno all'avatar e quelli della cintura: ferro dei posti, margini stretti per l'icona.
    slot = tasti(
        normale=scatola('#261e1a', bordo=(2, 2, 2, 4), colore_bordo='#4e3e35', raggio=3, margini=(MARGINE_ICONA, MARGINE_ICONA)),
        sopra=scatola('#33271f', bordo=(2, 2, 2, 4), colore_bordo='#6a5244', raggio=3, margini=(MARGINE_ICONA, MARGINE_ICONA)),
        fuoco=fuoco(),
        premuto=scatola('#3b2418', bordo=(2, 4, 2, 2), colore_bordo='#b8612a', raggio=3, margini=(MARGINE_ICONA, MARGINE_ICONA)),
        premuto_sopra=scatola('#47291b', bordo=(2, 4, 2, 2), colore_bordo=BRACE, raggio=3, margini=(MARGINE_ICONA, MARGINE_ICONA)),
        spento=scatola('#17120f', 0.85, bordo=2, colore_bordo='#2a221e', raggio=3, margini=(MARGINE_ICONA, MARGINE_ICONA)))
    t.tipo('EquipSlot', base='Button', stili=slot, carattere=grassetto, misura=MISURA['posto'])
    # Una pila a terra: alta una cella, l'icona col suo margine e larga al più quanto in una cella.
    t.tipo('GroundItem', base='Button', stili=tasto_ferro((16, MARGINE_ICONA, 16, MARGINE_ICONA)),
           costanti={'icon_max_width': CELLA - (2 * MARGINE_ICONA)})
    t.tipo('GridCell', base='Button', stili=tasti(
        normale=scatola(None, margini=(0, 0)),
        sopra=scatola('#ffd9a0', 0.07, raggio=2, margini=(0, 0)),
        # Il focus della cella da sola non si vede: lo disegna GridCursor, alla misura della pila sotto il cursore.
        fuoco=scatola(None, margini=(0, 0)),
        premuto=scatola('#ffd9a0', 0.12, raggio=2, margini=(0, 0)),
        spento=scatola(None, margini=(0, 0))))
    t.tipo('GridCursor', base='Panel', stili={'panel': fuoco()})
    t.tipo('GridSlot', base='Panel', stili={'panel': scatola('#100b09', 0.75, bordo=(2, 3, 2, 1), colore_bordo='#2b211c', raggio=2, margini=(0, 0))})
    t.tipo('ItemTile', base='Panel', stili={'panel': scatola('#30241d', 0.96, bordo=(2, 2, 2, 4), colore_bordo='#6a5244', raggio=4, margini=(0, 0),
                                                            ombra=('#000000', 0.45, 4, (0, 2)))})
    t.tipo('ItemTileHeld', base='Panel', stili={'panel': scatola('#30241d', 0.35, bordo=2, colore_bordo='#b8612a', alfa_bordo=0.7, raggio=4, margini=(0, 0))})
    # La cornice del grado (SNZ-272, UI/ItemGradeFrame), sopra la pila e sul posto dell'equipaggiamento: il Comune è quella di oggi (niente), poi verde,
    # blu e oro, un filo dentro il bordo della pila.
    t.tipo('ItemGradeCommon', base='Panel', stili={'panel': t.risorsa(vuota(), 'item_grade_common')})
    for nome, tinta in (('Good', '#5fb84c'), ('Fine', '#4d8fe0'), ('Masterwork', '#f0bf3c')):
        t.tipo(f'ItemGrade{nome}', base='Panel', stili={'panel': t.risorsa(scatola(None, bordo=3, colore_bordo=tinta, raggio=4, margini=(0, 0)), f'item_grade_{nome.lower()}')})
    t.tipo('DropFits', base='Panel', stili={'panel': scatola('#3e8a36', 0.32, bordo=3, colore_bordo='#86d86e', raggio=4, margini=(0, 0))})
    t.tipo('DropBlocked', base='Panel', stili={'panel': scatola('#a3302a', 0.32, bordo=3, colore_bordo='#ff6d4f', raggio=4, margini=(0, 0))})
    t.tipo('StackLabel', base='Label', carattere=grassetto, misura=MISURA['posto'],
           colori={'font_color': VALORE, 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 6})

    # I numeri del danno sopra nemici e alleati (SNZ-225), sul gioco senza fondo: il bordo scuro li stacca. Il danno ai nemici è brace, quello agli
    # alleati e a sé rosso, le cure verdi; la parata perfetta e la schivata sono una parola in Cinzel, d'oro e chiara.
    for nome, tinta, font in (('DamageEnemyLabel', '#ffb35c', grassetto), ('DamageAllyLabel', '#ff5b47', grassetto), ('DamageHealLabel', '#86e07a', grassetto),
                              ('DamageParryLabel', '#ffe08a', f_titolo), ('DamageDodgeLabel', '#dfe9f2', f_titolo)):
        t.tipo(nome, base='Label', carattere=font, misura=MISURA['danno'],
               colori={'font_color': colore(tinta), 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 8})

    # Gli stati (SNZ-298): la bruciatura è un numero più piccolo, arancione; il colpo preso da chi protegge la parola «Protetto», d'oro, in Cinzel.
    assert MISURA['danno_piccolo'] >= MINIMO
    t.tipo('DamageBurnLabel', base='Label', carattere=grassetto, misura=MISURA['danno_piccolo'],
           colori={'font_color': colore('#ff8a2a'), 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 6})
    t.tipo('DamageCoveredLabel', base='Label', carattere=f_titolo, misura=MISURA['danno'],
           colori={'font_color': colore('#f2b84b'), 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 8})

    # I segni dei compagni (MarkPainter li legge da qui).
    assert MISURA['segno'] >= MINIMO
    t.tipo('MarkPainter', colori={'light': colore('#f6e8d2'), 'dark': colore('#160d09'), 'danger': colore('#e2503a'), 'warning': colore('#f2a640')},
           costanti={'font_size': MISURA['segno'], 'outline_size': 6})

    # L'anello del KO (SNZ-210, KnockoutPainter): si svuota col tempo (danger) e si riempie rianimando (rescue); l'icona è chiara su fondo scuro.
    t.tipo('KnockoutPainter', colori={'light': colore('#f6e8d2'), 'dark': colore('#160d09', 0.78), 'danger': colore('#e2503a'), 'rescue': colore('#f2a640'),
                                       'track': colore('#3a2118')},
           costanti={'ring_size': 76, 'ring_width': 9})

    # L'attenzione dei nemici (SNZ-222, AwarenessPainter): il segno sopra chi ha notato (notice), è in allarme (alarm) o cerca (search).
    t.tipo('AwarenessPainter', colori={'light': colore('#f6e8d2'), 'dark': colore('#160d09', 0.82), 'track': colore('#3a2118'), 'notice': colore('#f2a640'),
                                        'alarm': colore('#e2503a'), 'search': colore('#a99d8f')},
           costanti={'mark_size': 34, 'ring_width': 5})

    # L'aggancio del guerriero (SNZ-267, LockOnPainter): un rombo piccolo e vuoto sul nemico agganciato, color brace sul suo bordo scuro (dark), discreto.
    t.tipo('LockOnPainter', colori={'mark': colore('#f2a640'), 'dark': colore('#160d09', 0.82)}, costanti={'mark_size': 18, 'line_width': 3})

    # Il balzo del protettore (SNZ-300, ShelterPainter): il filo dorato fra chi protegge e il compagno (thread), lo scudo sopra il compagno protetto
    # (shield, sul bordo scuro dark) e, solo per il guerriero, lo scudo vuoto sul compagno che il balzo sceglierebbe (preview).
    t.tipo('ShelterPainter', colori={'thread': colore('#f2c14b', 0.8), 'shield': colore('#f2c14b'), 'dark': colore('#160d09', 0.82),
                                      'preview': colore('#f6e8d2', 0.9)},
           costanti={'mark_size': 22, 'line_width': 3})

    # Le abilità e gli stati (SNZ-302, docs/ABILITA_CLASSE.md §7). HudAbilities: le due icone a sinistra della vita (bars_gap px), quadrate di size px
    # (big_size col dorsale tenuto), separation fra loro, l'immagine a icon_margin dal bordo, il tasto sotto a key_gap; HudAbilityShade è l'ombra della
    # ricarica, una barra che cala dall'alto; blocked il grigio di un'abilità che non partirebbe, fire, frost e plain i colori del ripiego senza icona. HudAbility è il riquadro di ferro;
    # acceso (Lit, Fire, Frost) quando la freccia è incoccata. StatusPainter: le icone degli stati sopra i nemici e sotto la vita di chi gioca, un disco
    # scuro con l'arco del colore dello stato che si svuota; gap fra un'icona e l'altra.
    t.tipo('HudAbilities', colori={'blocked': colore('#7a706a'), 'fire': colore('#ff8a2a'), 'frost': colore('#7cc8f0'),
                                    'plain': colore(BRACE)},
           costanti={'size': 52, 'big_size': 68, 'separation': 8, 'bars_gap': 18, 'icon_margin': 4, 'key_gap': 2})
    t.tipo('HudAbility', base='Panel', stili={'panel': t.risorsa(scatola('#17110e', 0.85, bordo=2, colore_bordo=FERRO_BORDO, raggio=4, margini=(0, 0)),
                                                                 'hud_ability')})
    for nome, tinta in (('Lit', BRACE), ('Fire', '#ff8a2a'), ('Frost', '#7cc8f0')):
        t.tipo(f'HudAbility{nome}', base='HudAbility', stili={'panel': t.risorsa(scatola('#17110e', 0.85, bordo=3, colore_bordo=tinta, raggio=4,
                                                                                         margini=(0, 0)), f'hud_ability_{nome.lower()}')})
    t.tipo('HudAbilityShade', base='ProgressBar', stili={'background': t.risorsa(vuota(), 'hud_ability_shade_track'),
                                                                   'fill': t.risorsa(scatola('#0f0a08', 0.72, margini=(0, 0)), 'hud_ability_shade')})
    t.tipo('StatusPainter', colori={'dark': colore('#160d09', 0.82), 'track': colore('#3a2118'), 'taunt': colore('#e2503a'), 'burn': colore('#ff8a2a'),
                                     'freeze': colore('#7cc8f0'), 'tempered': colore('#a99d8f'), 'shelter': colore('#f2c14b'), 'light': colore('#f6e8d2')},
           costanti={'mark_size': 30, 'ring_width': 4, 'gap': 4})

    # L'invito d'interazione (SNZ-217): piccolo, a destra del mirino (offset_x, offset_y dal centro dello schermo), una riga per ogni cosa a
    # portata e al più rows righe; la scelta col ferro acceso a sinistra e il simbolo del tasto, le altre più spente e senza tasto.
    t.tipo('InviteList', base='VBoxContainer', costanti={'separation': 4, 'rows': 4, 'offset_x': 44, 'offset_y': -19, 'key_gap': 10})
    t.tipo('InviteRow', base='PanelContainer', stili={'panel': scatola('#17110e', 0.55, raggio=3, margini=(8, 2, 12, 2))})
    t.tipo('InviteRowChosen', base='PanelContainer', stili={'panel': scatola('#17110e', 0.85, bordo=(3, 0, 0, 0), colore_bordo=BRACE, raggio=3,
                                                                             margini=(8, 2, 12, 2))})
    t.tipo('InviteText', base='Label', carattere=grassetto, misura=MISURA['invito_piccolo'],
           colori={'font_color': SPENTO_CHIARO, 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 4})
    t.tipo('InviteTextChosen', base='Label', carattere=grassetto, misura=MISURA['invito_piccolo'],
           colori={'font_color': TASTO_FUOCO, 'font_outline_color': SCURO, 'font_shadow_color': trasparente}, costanti={'outline_size': 4})
    t.tipo('InviteKey', base='Label', carattere=grassetto, misura=MISURA['invito_piccolo'], colori={'font_color': SCURO},
           stili={'normal': scatola('#f6c47e', bordo=(1, 1, 1, 3), colore_bordo='#b8612a', raggio=4, margini=(8, 0, 8, 0))})

    # La schermata della lavorazione (SNZ-253, CraftingScreen): ogni ricetta è un riquadro alto recipe_height, con l'icona del prodotto in un
    # posto quadrato di recipe_icon px (più icon_margin per lato, sul fondo di GridSlot), quale che sia la misura dell'oggetto nello zaino: una
    # spada occupa quanto un elmo. Gli ingredienti hanno tutti un posto quadrato di ingredient_icon px; recipe_padding è il margine del riquadro.
    t.tipo('CraftingScreen', costanti={'recipe_icon': CELLA, 'recipe_height': CELLA + (2 * MARGINE_ICONA) + 24, 'recipe_padding': 12,
                                       'ingredient_icon': 44, 'icon_margin': MARGINE_ICONA})
    # Il lavoro a mano (SNZ-276, HandworkGauge): gli indicatori piccoli delle quattro fasi. Il termometro col suo track e la fascia giusta
    # (band), la tacca della colata (mark), l'anello che si stringe sul segno, il pezzo che si raffredda dal rosso al grigio passando per il
    # giallo paglia, la barra del segno; perfect, good e miss sono i colori dell'esito. gauge_width e gauge_height sono la misura di ognuno,
    # line la grossezza dei tratti.
    t.tipo('HandworkGauge', colori={'light': colore('#f6e8d2'), 'dark': colore('#160d09', 0.82), 'track': colore('#3a2118'), 'fill': colore('#f2a640'),
                                     'band': colore('#7fae5a'), 'mark': colore('#f6e8d2'), 'perfect': colore('#f6c47e'), 'good': colore('#f2a640'),
                                     'miss': colore('#e2503a'), 'cold': colore('#6f8fb0'), 'hot': colore('#e2503a'), 'red': colore('#b8261a'),
                                     'orange': colore('#e8762a'), 'straw': colore('#e8c860'), 'grey': colore('#8c8a86'), 'steam': colore('#e6e2dc', 0.85)},
           costanti={'gauge_width': 220, 'gauge_height': 150, 'line': 6})
    t.scrivi(USCITA)


if __name__ == '__main__':
    forgia()
