"""Disegna il bottino unico del Re dei Lumi (SNZ-393): la spada, l'arco e la corazza di cera, da tenere in mano e da indossare.

Seguono le armi e le armature delle classi (`genera_classi.py`): stesse unità del corpo, stesso punto d'attacco e stessa scala. La spada è
`mod_spada_cera`, con l'origine nel pugno destro e la punta verso −Z come `mod_spada_ferro`, lunga quanto lei, così entra nello stesso fodero.
L'arco è `mod_arco_cera`, coi tratti e le ossa di `mod_arco_corto` (gli stessi `TRATTI_ARCO` e `PARTI_ARCO`): si piega allo stesso modo, e la
corda resta `mod_corda_arco`, con la stessa trasformazione di `scenes/visual/short_bow.tscn`. La corazza è `mod_corazza_cera`, su `socket_busto`
con l'involucro della corazza di cuoio di SNZ-236, così copre gli stessi vestiti e la corazza del guerriero.

Cera colata, colori caldi: l'ambra e la cera rossa, le colature chiare, gli stoppini scuri del tema Cera, e le fiammelle accese, che stanno in una
texture a parte, `_emissivo`. I tre pezzi dividono `bottino_cera.png` e `bottino_cera_emissivo.png`. Scrive anche i colori «cera del re, …»
in tavolozza.json, in fondo, e tocca solo le sue righe. Si rilancia uguale. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_cera.py
"""
import json
import os

import genera_classi as classi
from creature import CARTELLA
from genera_ambienti import T, Toppa, scrivi_png
from genera_classi import PARTI_ARCO, PIEGA_ARCO, PUGNO_L, PUGNO_R, TOLLERANZA_PIEGA, TRATTI_ARCO, Classe
from genera_classi import capi_di_cuoio, flettenti, liscio, piega_arco, spazi_arco, toni_diversi

# I colori nuovi, dal più scuro al più chiaro, come in tavolozza.json.
COLORI = {
    'cera del re, ambra': ['#7a3f12', '#a65a1c', '#cf7f2c', '#eba84a', '#f8cf7a'],
    'cera del re, rossa': ['#5e1512', '#8a2219', '#b53826', '#d95a3a'],
    'cera del re, colatura': ['#e8c99a', '#f5e2bd', '#fff4dc'],
    'cera del re, stoppino': ['#33241a', '#4f3a28'],
}


def tono(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


# Quattro toni dal più chiaro al più scuro, come nei pezzi delle classi.
AMBRA = [tono(c) for c in ('#f8cf7a', '#eba84a', '#cf7f2c', '#a65a1c')]
AMBRA_SCURA = [tono(c) for c in ('#cf7f2c', '#a65a1c', '#7a3f12', '#7a3f12')]
ROSSA = [tono(c) for c in ('#d95a3a', '#b53826', '#8a2219', '#5e1512')]
COLA = [tono(c) for c in ('#fff4dc', '#f5e2bd', '#e8c99a', '#e8c99a')]
STOPPINO = [tono(c) for c in ('#4f3a28', '#33241a', '#1a1613', '#1a1613')]   # l'ultimo è «tema cera, stoppino 1»
FIAMMA = [tono(c) for c in ('#fff0b4', '#ffcf62', '#ffa53a')]                # «dungeon, fiamma»: la punta, il corpo e la base
ORO = T['oro']


# ---- superfici ---------------------------------------------------------------------------------------------------

def cera(w, h, r, c):
    """Cera liscia: il bordo in alto più chiaro, il fondo in ombra, e qualche colata chiara che scende dall'alto."""
    t = Toppa(w, h, c[1])
    t.rett(0, 0, w, 1, c[0])
    if h > 2:
        t.rett(0, h - 1, w, 1, c[2])
        for x in range(r.randrange(3), w, 3):
            t.rett(x, 0, 1, r.randint(1, max(1, h - 2)), c[0])
    return t


def avvolto(w, h, r, c):
    """Lo stoppino avvolto attorno all'impugnatura: un giro chiaro e uno scuro, lungo il lato più lungo."""
    t = Toppa(w, h, c[1])
    for i in range(0, max(w, h), 2):
        t.rett(*((i, 0, 1, h) if w >= h else (0, i, w, 1)), c[0])
    return t


def gocce(lato, t, c):
    """Qua e là una goccia di cera rossa rimasta nell'ambra."""
    if t.w * t.h >= 6:
        for i in range(1, t.w, 4):
            t.punto(i, (i // 4) % t.h, ROSSA[1])


def sigillo(lato, t, c):
    """Il sigillo di ceralacca: il bordo scuro e in mezzo un punto d'oro, sulle facce davanti e dietro."""
    if lato in ('north', 'south') and t.w >= 2 and t.h >= 2:
        t.rett(0, 0, t.w, t.h, c[2])
        t.rett(1 if t.w > 2 else 0, 1 if t.h > 2 else 0, max(1, t.w - 2), max(1, t.h - 2), c[0])
        t.punto(t.w // 2, t.h // 2, ORO[2])


def emblema(lato, t, c):
    """Davanti al petto una fiamma di cera rossa orlata d'oro."""
    if lato == 'north':
        m = t.w // 2
        t.rett(m - 1, 1, 2, t.h - 1, ROSSA[1])
        t.rett(m - 1, 0, 1, 1, ROSSA[0])
        t.rett(m, 2, 1, t.h - 2, ORO[2])
        t.rett(m - 2, t.h - 1, 4, 1, ROSSA[2])


def treccia(lato, t, c):
    """La cintura è uno stoppino intrecciato: un texel chiaro ogni due, sfalsato a ogni riga."""
    for y in range(t.h):
        for x in range(y % 2, t.w, 2):
            t.punto(x, y, c[0])


# ---- la classe dei tre pezzi ---------------------------------------------------------------------------------------

class Bottino(Classe):
    """I pezzi di `Classe`, con in più le fiammelle: le loro facce stanno nella texture `_emissivo`."""

    def fiamma(self, osso, nome, da, a, **altro):
        self.acceso(osso, nome, da, a, FIAMMA, **altro)

    def scrivi(self, cartella=CARTELLA):
        accese = {id(f) for _, f in self.accese}
        toppe, lato = self.toppe, self.lato
        self.toppe, self.lato = self.accese, self.lato_acceso
        for _, faccia in self.accese:
            faccia['texture'] = 1
        scrivi_png(os.path.join(cartella, self.nome + '_emissivo.png'), self.stendi())
        self.toppe, self.lato = toppe, lato
        super().scrivi(cartella)
        # `Classe.scrivi` dà a ogni modulo la sola texture comune: chi ha una fiammella ha anche la seconda.
        immagine = self.nome + '_emissivo.png'
        for file, (_, _, _, cubi) in self.moduli.items():
            if not any(id(f) in accese for c in cubi for f in c['faces'].values()):
                continue
            percorso = os.path.join(cartella, file + '.bbmodel')
            with open(percorso, encoding='utf-8') as f:
                modello = json.load(f)
            modello['textures'].append({
                **modello['textures'][0], 'height': self.lato_acceso, 'id': '1', 'name': immagine, 'relative_path': immagine,
                'render_mode': 'emissive', 'uuid': self.uuid(immagine), 'uv_height': self.lato_acceso, 'uv_width': self.lato_acceso,
                'width': self.lato_acceso})
            with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
                f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))


def tratto(lato, i, a, b):
    """Il tratto `i` di un flettente, come lo fa `flettenti`: il cubo nel suo verso, prima di girarlo, e come gira."""
    verso = -1 if lato == 'alto' else 1
    gradi, avanti, su, da, fino = TRATTI_ARCO[lato][i]
    z = verso * (2 + avanti)
    z0, z1 = (z - fino, z - da) if verso < 0 else (z + da, z + fino)
    return b + su, z0, z1, {'gira': (-gradi * verso, 0, 0), 'perno': (a, b + su, z)}


def bottino():
    m = Bottino('bottino_cera')

    # ---- la spada: una candela fatta lama ----
    # Lunga quanto la spada di ferro (la punta a −17, nel pugno l'origine), larga due nella lama: entra nello stesso fodero. La guardia è un
    # candeliere di cera rossa con una candela accesa a ogni capo, e la lama d'ambra cola dai due fili.
    m.modulo('mod_spada_cera', 'arma_r', None)
    a, b, _ = PUGNO_R
    m.cubo('arma_r', 'impugnatura', (a - 0.5, b - 0.5, -2.5), (a + 0.5, b + 0.5, 1.5), avvolto, STOPPINO, senza=('north', 'south'))
    m.cubo('arma_r', 'pomo', (a - 1, b - 1, 1.5), (a + 1, b + 1, 2.5), cera, ROSSA, sigillo)
    m.cubo('arma_r', 'guardia', (a - 1, b - 3, -4), (a + 1, b + 3, -2), cera, ROSSA)
    for nome, y in (('candela_bassa', b - 3), ('candela_alta', b + 2)):
        m.cubo('arma_r', nome, (a - 0.5, y, -6), (a + 0.5, y + 1, -4), cera, COLA, senza=('south',))
        m.fiamma('arma_r', 'fiamma' + nome[7:], (a - 0.5, y, -8), (a + 0.5, y + 1, -6), gira=(0, 0, 45), perno=(a, y + 0.5, -7))
    m.cubo('arma_r', 'lama', (a - 0.5, b - 1, -15), (a + 0.5, b + 1, -3), cera, AMBRA, gocce, senza=('south',))
    m.cubo('arma_r', 'punta', (a - 0.5, b - 0.5, -17), (a + 0.5, b + 0.5, -15), cera, AMBRA, senza=('south',))
    # Le colature sui due fili, e una goccia che pende sotto la più lunga.
    for nome, y, z0, z1 in (('colatura_1', b + 1, -8, -5), ('colatura_2', b + 1, -12, -11), ('colatura_3', b - 2, -10, -6),
                            ('colatura_4', b - 2, -14, -13), ('goccia', b - 3, -9, -8)):
        m.cubo('arma_r', nome, (a - 0.5, y, z0), (a + 0.5, y + 1, z1), cera, COLA)

    # ---- l'arco: il legno dell'arco corto fatto d'ambra, i corni di cera rossa, l'impugnatura di stoppino ----
    m.modulo('mod_arco_cera', 'arma_l', None)
    a, b, _ = PUGNO_L
    m.cubo('arma_l', 'impugnatura', (a - 0.5, b - 0.5, -2), (a + 0.5, b + 0.5, 2), avvolto, STOPPINO, capi_di_cuoio, senza=('north', 'south'))
    prima = classi.LEGNO, classi.CORNO, classi.PELLAME
    classi.LEGNO, classi.CORNO, classi.PELLAME = AMBRA, ROSSA, STOPPINO
    try:
        flettenti(m, a, b)
    finally:
        classi.LEGNO, classi.CORNO, classi.PELLAME = prima
    # Sul dorso dei flettenti (−Y, verso il bersaglio) le colature, girate col loro tratto; in cima, oltre il corno, la fiammella. Sotto niente:
    # la metà di sotto resta corta per la scivolata.
    in_piu = {'flesso_alto_1': [], 'flesso_alto_2': [], 'flesso_basso_1': [], 'flesso_basso_2': []}
    for nome, lato, i, dove, lungo in (('colatura_alta_1', 'alto', 0, 0.35, 2), ('colatura_alta_2', 'alto', 1, 0.5, 2),
                                       ('colatura_bassa_1', 'basso', 1, 0.45, 1)):
        y, z0, z1, giro = tratto(lato, i, a, b)
        z = round((z0 + (z1 - z0) * dove) * 2) / 2
        m.cubo('arma_l', nome, (a - 0.5, y - 0.5 - lungo, z), (a + 0.5, y - 0.5, z + 1), cera, COLA, senza=('up',), **giro)
        in_piu[f'flesso_{lato}_{i + 1 if i < 1 else 2}'].append(nome)
    y, z0, _, giro = tratto('alto', 2, a, b)
    m.cubo('arma_l', 'candela', (a - 0.5, y - 0.5, z0 - 1), (a + 0.5, y + 0.5, z0), cera, COLA, senza=('south',), **giro)
    m.fiamma('arma_l', 'fiamma', (a - 0.5, y - 0.5, z0 - 3), (a + 0.5, y + 0.5, z0 - 1), **giro)
    in_piu['flesso_alto_2'] += ['candela', 'fiamma']
    m.parti['mod_arco_cera'] = [(nome, padre, (a, b + y, z), cubi + tuple(in_piu[nome])) for nome, padre, y, z, cubi in PARTI_ARCO]
    cubi = m.moduli['mod_arco_cera'][3]
    guai = spazi_arco(cubi) + toni_diversi(cubi, m.toppe)
    assert not guai, 'l’arco ha degli spazi fra un tratto e l’altro:\n' + '\n'.join(guai)
    for primo, secondo in ((PIEGA_ARCO, 0), (0, PIEGA_ARCO), (PIEGA_ARCO, PIEGA_ARCO)):
        piegato = piega_arco(cubi, m.parti['mod_arco_cera'], primo, secondo)
        guai = spazi_arco(piegato, TOLLERANZA_PIEGA) + toni_diversi(piegato, m.toppe)
        assert not guai, f'l’arco piegato di {primo}° e {secondo}° si apre alle giunte:\n' + '\n'.join(guai)

    # ---- la corazza: l'involucro di quella di cuoio (SNZ-236), di cera ----
    m.modulo('mod_corazza_cera', 'torso', 'socket_busto')
    m.cubo('torso', 'busto', (-6, 20.5, -5.5), (6, 24.5, 3.5), cera, AMBRA, emblema)
    m.cubo('torso', 'petto', (-5, 24, -6), (5, 26, 4), cera, ROSSA)
    m.cubo('torso', 'vita', (-5, 18.5, -5.5), (5, 20.5, 3.5), cera, AMBRA_SCURA)
    m.cubo('torso', 'cintura', (-6, 17.5, -6), (6, 18.5, 4), liscio, STOPPINO, treccia)
    m.cubo('torso', 'sigillo', (-1.5, 17, -6.5), (1.5, 19, -5.5), cera, ROSSA, sigillo)
    # Le colature scendono dal petto rosso, davanti e dietro, di lunghezze diverse.
    for i, (x, giu) in enumerate(((-4.5, 21), (-3, 19), (2, 22), (3.5, 20))):
        m.cubo('torso', f'colatura_davanti_{i + 1}', (x, giu, -6.5), (x + 1, 25, -5.5), cera, ROSSA, senza=('south',))
    for i, (x, giu) in enumerate(((-3, 22), (1.5, 23))):
        m.cubo('torso', f'colatura_dietro_{i + 1}', (x, giu, 3.5), (x + 1, 25, 4.5), cera, ROSSA, senza=('north',))
    # Due mozziconi di candela accesi sulle spalle, dietro la nuca e fuori dalla testa.
    for lato, x0 in (('l', -6), ('r', 4)):
        m.cubo('torso', f'candela_{lato}', (x0, 26, 1.5), (x0 + 2, 28, 3.5), cera, COLA, senza=('down',))
        m.fiamma('torso', f'fiamma_{lato}', (x0 + 0.5, 28, 2), (x0 + 1.5, 30, 3), gira=(0, 45, 0), perno=(x0 + 1, 29, 2.5))
    return m


def tavolozza():
    """I colori «cera del re, …» stanno in fondo."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('cera del re, ')]
    presi = {v['color'] for v in voci}
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            voci.append({'color': c, 'name': f'{nome} {i + 1}'})
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


if __name__ == '__main__':
    pezzi = bottino()
    pezzi.scrivi()
    tavolozza()
    print(pezzi.nome, 'scritto:', *pezzi.moduli)
