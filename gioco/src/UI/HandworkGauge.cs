using Godot;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.UI;

/// <summary>Quale indicatore mostra <see cref="HandworkGauge"/> (SNZ-276, MINIGIOCO_FABBRO §3).</summary>
public enum HandworkGaugeKind
{
    /// <summary>Nessuno.</summary>
    None,

    /// <summary>La fusione: il termometro con la fascia giusta, e lo stampo con la tacca.</summary>
    Heat,

    /// <summary>La martellatura: l'anello che si stringe sul segno.</summary>
    Ring,

    /// <summary>La tempra: il colore del pezzo che si raffredda, con la finestra paglia, e il vapore.</summary>
    Quench,

    /// <summary>La sequenza: la barra del segno (il segno è un testo sopra, col simbolo del dispositivo).</summary>
    Sign,

    /// <summary>Il calderone (SNZ-284): il termometro con la fascia dello stadio, e il quadrante della mescolata con la sua.</summary>
    Brew,

    /// <summary>L'alambicco (SNZ-284): le gocce, torbide o limpide, e la boccetta con la sua linea.</summary>
    Distill,
}

/// <summary>
/// Un indicatore piccolo del lavoro a mano (SNZ-276), nel tema «Forgia» (tipo <c>HandworkGauge</c>: colori e misure). È fatto di pannelli
/// semplici (rettangoli, e cerchi coi bordi tondi) che cambiano misura e colore: così le catture headless lo ridipingono come il resto
/// dell'interfaccia. I testi li mettono le etichette accanto. Lo aggiorna <see cref="HandworkScreen"/> a ogni fotogramma con <see cref="Show"/>,
/// che tocca i pannelli solo se qualcosa si vede cambiato, senza allocare. Nessuna regola qui: i numeri arrivano da <see cref="HandworkPlay"/> e
/// dai parametri del lavoro.
/// </summary>
public partial class HandworkGauge : Control
{
    private static readonly StringName Type = "HandworkGauge";
    private static readonly StringName PanelName = "panel";

    // Sotto questo scarto un valore non si vede cambiato: niente da toccare.
    private const float Seen = 0.004f;

    private readonly Control[] _groups = new Control[7];
    private HandworkParameters? _numbers;
    private float _a;
    private float _b;
    private float _c;
    private int _state = -1;
    private int _line;
    private bool _isBuilt;

    // I colori del tema, letti una volta.
    private Color _light;
    private Color _track;
    private Color _fill;
    private Color _band;
    private Color _perfect;
    private Color _good;
    private Color _miss;
    private Color _cold;
    private Color _hot;
    private Color _grey;

    // La fusione.
    private Rect2 _tubeRect;
    private Rect2 _mouldRect;
    private Panel _heat = null!;
    private StyleBoxFlat _heatBox = null!;
    private Panel _pour = null!;
    private StyleBoxFlat _pourBox = null!;

    // La martellatura.
    private Panel _ring = null!;
    private StyleBoxFlat _ringBox = null!;
    private StyleBoxFlat _markBox = null!;

    // La tempra.
    private Rect2 _stripRect;
    private Panel _cursor = null!;
    private Rect2 _steamRect;
    private Panel _steam = null!;

    // La sequenza.
    private Rect2 _barRect;
    private Panel _bar = null!;
    private StyleBoxFlat _barBox = null!;
    private StyleBoxFlat _frameBox = null!;

    // Il calderone (SNZ-284): il termometro con la fascia che si sposta, il quadrante con la sua.
    private Rect2 _brewTubeRect;
    private Rect2 _dialRect;
    private Panel _brewHeat = null!;
    private StyleBoxFlat _brewHeatBox = null!;
    private Panel _brewBand = null!;
    private Panel _dialBand = null!;
    private Panel _dialNeedle = null!;
    private StyleBoxFlat _dialNeedleBox = null!;
    private float _dialMost;
    private int _brewStage = -1;

    // L'alambicco (SNZ-284): le gocce e la boccetta.
    private Rect2 _bottleRect;
    private StyleBoxFlat _dropBox = null!;
    private Panel _bottleFill = null!;
    private StyleBoxFlat _fillBox = null!;
    private StyleBoxFlat _bottleBox = null!;
    private float _fillMost;

    /// <summary>L'indicatore che si vede.</summary>
    public HandworkGaugeKind Kind { get; private set; }

    /// <summary>I numeri del lavoro: la fascia, la tacca, la finestra paglia.</summary>
    public void Setup(HandworkParameters numbers)
    {
        _numbers = numbers;
        if (IsNodeReady())
        {
            Build();
        }
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(GetThemeConstant("gauge_width", Type), GetThemeConstant("gauge_height", Type));
        MouseFilter = MouseFilterEnum.Ignore;
        Build();
    }

    /// <summary>
    /// Mostra l'indicatore <paramref name="kind"/> coi valori dati: per la fusione il termometro (0-1), lo stampo e lo stato del termometro
    /// (<see cref="BellowsHeat"/>); per la martellatura quanto manca all'anello (1 → 0, poi sotto zero) e l'esito dell'ultimo colpo; per la
    /// tempra i secondi di raffreddamento, la parte del vapore tenuta e 1 se è immerso; per la sequenza la barra (1 → 0) e l'esito dell'ultimo
    /// segno. L'esito: 0 nessuno, 1 fuori, 2 buono, 3 perfetto.
    /// </summary>
    public void Show(HandworkGaugeKind kind, float a, float b, float c, int state)
    {
        if (!_isBuilt || (kind == Kind && Mathf.Abs(a - _a) < Seen && Mathf.Abs(b - _b) < Seen && Mathf.Abs(c - _c) < Seen && state == _state))
        {
            return;
        }

        var stateChanged = state != _state || kind != Kind;
        if (kind != Kind)
        {
            for (var group = 1; group < _groups.Length; group++)
            {
                _groups[group].Visible = group == (int)kind;
            }
        }

        (Kind, _a, _b, _c, _state) = (kind, a, b, c, state);
        switch (kind)
        {
            case HandworkGaugeKind.Heat:
                ShowHeat(stateChanged);
                break;
            case HandworkGaugeKind.Ring:
                ShowRing(stateChanged);
                break;
            case HandworkGaugeKind.Quench:
                ShowQuench();
                break;
            case HandworkGaugeKind.Sign:
                ShowSign(stateChanged);
                break;
            case HandworkGaugeKind.Brew:
                ShowBrew(stateChanged);
                break;
            case HandworkGaugeKind.Distill:
                ShowDistill();
                break;
        }
    }

    // a: il calore (0-1); b: i giri al secondo; c: la fascia dello stadio (BrewHeat); lo stato: calore × 3 + mescolata (BellowsHeat, BrewStir).
    private void ShowBrew(bool stateChanged)
    {
        Fit(_brewHeat, Up(_brewTubeRect, 0f, _a));
        var stage = (int)_c;
        if (stage != _brewStage)
        {
            _brewStage = stage;
            var band = _numbers!.Brew.Bands.Of((BrewHeat)stage);
            Fit(_brewBand, Up(_brewTubeRect, (float)band[0], (float)band[1]));

            // SNZ-377: la mescolata giusta segue il fuoco dello stadio.
            var stir = BrewCauldron.StirBandOf(_numbers.Brew, (BrewHeat)stage);
            Fit(_dialBand, Up(_dialRect, (float)stir[0] / _dialMost, (float)stir[1] / _dialMost));
        }

        var at = Up(_dialRect, 0f, Mathf.Clamp(_b / _dialMost, 0f, 1f));
        Fit(_dialNeedle, new Rect2(_dialRect.Position.X - _line, at.Position.Y - (_line / 2f), _dialRect.Size.X + (_line * 2f), _line));
        if (stateChanged)
        {
            _brewHeatBox.BgColor = (BellowsHeat)(_state / 3) switch
            {
                BellowsHeat.Right => _band,
                BellowsHeat.Hot => _hot,
                _ => _cold,
            };
            _dialNeedleBox.BgColor = (BrewStir)(_state % 3) switch
            {
                BrewStir.Right => _perfect,
                BrewStir.Fast => _hot,
                _ => _cold,
            };
        }
    }

    // a: la boccetta (1 è la linea); b: le gocce (DistillDrops); c: 1 se la boccetta è sotto il becco; lo stato: l'esito dell'ultimo taglio.
    private void ShowDistill()
    {
        Fit(_bottleFill, Up(_bottleRect, 0f, Mathf.Clamp(_a, 0f, _fillMost) / _fillMost));
        _fillBox.BgColor = _a > (float)_numbers!.Distill.FillGood[1] ? _miss : _band;
        _dropBox.BgColor = (DistillDrops)(int)_b switch
        {
            DistillDrops.Heart => _band,
            DistillDrops.None => _track,
            _ => _grey,
        };
        _bottleBox.BorderColor = _c > 0f ? _perfect : HitColor(_light);
    }

    private void ShowHeat(bool stateChanged)
    {
        Fit(_heat, Up(_tubeRect, 0f, _a));
        var most = (float)(_numbers!.Smelt.PourSeconds * _numbers.Smelt.PourPerSecond);
        Fit(_pour, Up(_mouldRect, 0f, Mathf.Clamp(_b, 0f, most) / most));
        _pourBox.BgColor = _b > 1f ? _miss : _fill;
        if (stateChanged)
        {
            _heatBox.BgColor = (BellowsHeat)_state switch
            {
                BellowsHeat.Right => _band,
                BellowsHeat.Hot => _hot,
                _ => _cold,
            };
        }
    }

    private void ShowRing(bool stateChanged)
    {
        var side = Mathf.Min(Size.X, Size.Y);
        var mark = side * 0.32f;
        var radius = Mathf.Max(_line * 2f, (mark / 2f) + (((side / 2f) - _line - (mark / 2f)) * Mathf.Clamp(_a, -0.5f, 1f)));
        Fit(_ring, new Rect2((Size / 2f) - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)));
        _ringBox.SetCornerRadiusAll((int)radius);
        _ringBox.BorderColor = Mathf.Abs(_a) < 0.1f ? _perfect : _fill;
        if (stateChanged)
        {
            _markBox.BgColor = HitColor(_light);
        }
    }

    private void ShowQuench()
    {
        var at = _stripRect.Position.X + (_stripRect.Size.X * Mathf.Clamp(_a / (float)_numbers!.Quench.CoolSeconds, 0f, 1f));
        _cursor.Position = new Vector2(at - (_line / 2f), _stripRect.Position.Y - _line);
        _steam.Visible = _c > 0f;
        _steam.Size = new Vector2(_steamRect.Size.X * Mathf.Clamp(_b, 0f, 1f), _steamRect.Size.Y);
    }

    private void ShowSign(bool stateChanged)
    {
        var left = Mathf.Clamp(_a, 0f, 1f);
        _bar.Size = new Vector2(_barRect.Size.X * left, _barRect.Size.Y);
        _barBox.BgColor = left >= 1f - (float)_numbers!.Sequence.PerfectShare ? _perfect : _good;
        if (stateChanged)
        {
            _frameBox.BorderColor = HitColor(_track);
        }
    }

    // I pannelli, una volta: il fondo e un gruppo per indicatore, con le parti ferme già al loro posto.
    private void Build()
    {
        if (_isBuilt || _numbers is null)
        {
            return;
        }

        _isBuilt = true;
        (_light, _track, _fill, _band) = (Tint("light"), Tint("track"), Tint("fill"), Tint("band"));
        (_perfect, _good, _miss, _cold, _hot) = (Tint("perfect"), Tint("good"), Tint("miss"), Tint("cold"), Tint("hot"));
        _grey = Tint("grey");
        _line = GetThemeConstant("line", Type);
        var pad = _line * 2f;
        var size = CustomMinimumSize;
        Make(this, new Rect2(Vector2.Zero, size), Tint("dark"));
        for (var group = 1; group < _groups.Length; group++)
        {
            _groups[group] = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = size, Visible = false };
            AddChild(_groups[group]);
        }

        // La fusione: a sinistra il termometro con la fascia giusta, a destra lo stampo con la tacca buona, la perfetta e il pieno.
        var smelt = _numbers.Smelt;
        var heat = _groups[(int)HandworkGaugeKind.Heat];
        var width = (size.X / 2f) - (pad * 2f);
        _tubeRect = new Rect2(pad * 1.5f, pad, width, size.Y - (pad * 2f));
        _mouldRect = new Rect2((size.X / 2f) + (pad / 2f), pad, width, size.Y - (pad * 2f));
        Make(heat, _tubeRect, _track, _light);
        Make(heat, Up(_tubeRect, (float)smelt.Band[0], (float)smelt.Band[1]), _band with { A = 0.45f });
        (_heat, _heatBox) = Make(heat, Up(_tubeRect, 0f, 0f), _cold);
        Make(heat, _mouldRect, _track, _light);
        (_pour, _pourBox) = Make(heat, Up(_mouldRect, 0f, 0f), _fill);
        var most = (float)(smelt.PourSeconds * smelt.PourPerSecond);
        Notch(heat, _mouldRect, (float)smelt.PourGood[0] / most, _good);
        Notch(heat, _mouldRect, (float)smelt.PourPerfect[0] / most, _perfect);
        Notch(heat, _mouldRect, 1f / most, Tint("mark"));

        // La martellatura: il segno al centro e l'anello, un cerchio di solo bordo che si stringe.
        var ring = _groups[(int)HandworkGaugeKind.Ring];
        var mark = Mathf.Min(size.X, size.Y) * 0.32f;
        (_, _markBox) = Make(ring, new Rect2((size / 2f) - new Vector2(mark / 2f, mark / 2f), new Vector2(mark, mark)), _light);
        _markBox.SetCornerRadiusAll((int)(mark / 2f));
        (_ring, _ringBox) = Make(ring, new Rect2(Vector2.Zero, size), null, _fill);
        _ringBox.SetBorderWidthAll(_line);

        // La tempra: i colori del raffreddamento (rosso, arancio, paglia, paglia scura, grigio), la finestra paglia, il cursore; sotto, il vapore.
        var quench = _numbers.Quench;
        var cool = (float)quench.CoolSeconds;
        var tempering = _groups[(int)HandworkGaugeKind.Quench];
        _stripRect = new Rect2(pad, pad, size.X - (pad * 2f), (size.Y * 0.45f) - pad);
        var straw = (float)quench.StrawSeconds / cool;
        var perfect = (float)quench.PerfectSeconds / 2f / cool;
        var good = (float)quench.GoodSeconds / cool;
        float[] edges = [0f, straw - perfect - good, straw - perfect, straw + perfect, straw + perfect + good, 1f];
        Color[] colors = [Tint("red"), Tint("orange"), Tint("straw"), Tint("straw").Darkened(0.25f), Tint("grey")];
        for (var span = 0; span < colors.Length; span++)
        {
            Make(tempering, Across(_stripRect, edges[span], edges[span + 1]), colors[span]);
        }

        var (_, windowBox) = Make(tempering, Across(_stripRect, straw - perfect, straw + perfect).Grow(_line), null, _perfect);
        windowBox.SetBorderWidthAll(System.Math.Max(2, _line / 2));
        (_cursor, _) = Make(tempering, new Rect2(_stripRect.Position, new Vector2(_line, _stripRect.Size.Y + (_line * 2f))), _light);
        _steamRect = new Rect2(pad, size.Y * 0.6f, size.X - (pad * 2f), (size.Y * 0.4f) - pad);
        Make(tempering, _steamRect, _track, _light);
        (_steam, _) = Make(tempering, new Rect2(_steamRect.Position, new Vector2(0f, _steamRect.Size.Y)), Tint("steam"));

        // La sequenza: la cornice del segno (colorata dall'esito) e la barra che si vuota.
        var sign = _groups[(int)HandworkGaugeKind.Sign];
        (_, _frameBox) = Make(sign, new Rect2(pad, pad, size.X - (pad * 2f), (size.Y * 0.62f) - (pad * 2f)), null, _track);
        _frameBox.SetBorderWidthAll(_line);
        _barRect = new Rect2(pad, size.Y * 0.62f, size.X - (pad * 2f), (size.Y * 0.38f) - pad);
        Make(sign, _barRect, _track, _light);
        (_bar, _barBox) = Make(sign, _barRect, _perfect);

        // Il calderone: a sinistra il termometro con la fascia dello stadio, a destra il quadrante della mescolata, con la sua fascia e la lancetta.
        var brew = _numbers.Brew;
        var cauldron = _groups[(int)HandworkGaugeKind.Brew];
        _brewTubeRect = _tubeRect;
        _dialRect = _mouldRect;
        _dialMost = (float)BrewCauldron.StirBandOf(brew, BrewHeat.High)[1] * 1.2f;
        Make(cauldron, _brewTubeRect, _track, _light);
        (_brewHeat, _brewHeatBox) = Make(cauldron, Up(_brewTubeRect, 0f, 0f), _cold);
        (_brewBand, _) = Make(cauldron, Up(_brewTubeRect, 0f, 0f), null, _perfect);
        Make(cauldron, _dialRect, _track, _light);
        (_dialBand, _) = Make(cauldron, Up(_dialRect, 0f, 0f), _perfect with { A = 0.45f });
        (_dialNeedle, _dialNeedleBox) = Make(cauldron, new Rect2(_dialRect.Position, new Vector2(_dialRect.Size.X, _line)), _cold);
        _brewStage = -1;

        // L'alambicco: in alto a sinistra le gocce (torbide o limpide), a destra la boccetta con la linea buona, la perfetta e il pieno.
        var distill = _numbers.Distill;
        var alembic = _groups[(int)HandworkGaugeKind.Distill];
        var drop = Mathf.Min(width, size.Y * 0.4f);
        (_, _dropBox) = Make(alembic, new Rect2(pad * 1.5f + ((width - drop) / 2f), pad, drop, drop), Tint("grey"));
        _dropBox.SetCornerRadiusAll((int)(drop / 2f));
        _bottleRect = _mouldRect;
        _fillMost = (float)distill.FillGood[1] * 1.15f;
        (_, _bottleBox) = Make(alembic, _bottleRect, _track, _light);
        _bottleBox.SetBorderWidthAll(System.Math.Max(2, _line / 2));
        (_bottleFill, _fillBox) = Make(alembic, Up(_bottleRect, 0f, 0f), _band);
        Notch(alembic, _bottleRect, (float)distill.FillGood[0] / _fillMost, _good);
        Notch(alembic, _bottleRect, (float)distill.FillPerfect[0] / _fillMost, _perfect);
        Notch(alembic, _bottleRect, (float)distill.FillGood[1] / _fillMost, Tint("mark"));

        // Il segno da premere, un'etichetta della scena, sta sopra i pannelli.
        if (GetNodeOrNull("Sign") is { } label)
        {
            MoveChild(label, -1);
        }
    }

    // Un pannello col suo fondo e, se dato, un bordo sottile.
    private (Panel Panel, StyleBoxFlat Box) Make(Control parent, Rect2 rect, Color? fill, Color? border = null)
    {
        var box = new StyleBoxFlat { BgColor = fill ?? Colors.Transparent, DrawCenter = fill is not null };
        if (border is { } edge)
        {
            box.BorderColor = edge;
            box.SetBorderWidthAll(System.Math.Max(2, _line / 2));
        }

        var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore, Position = rect.Position, Size = rect.Size };
        panel.AddThemeStyleboxOverride(PanelName, box);
        parent.AddChild(panel);
        return (panel, box);
    }

    private void Notch(Control parent, Rect2 tube, float share, Color color)
    {
        var y = tube.End.Y - (tube.Size.Y * Mathf.Clamp(share, 0f, 1f));
        Make(parent, new Rect2(tube.Position.X - _line, y - 1f, tube.Size.X + (_line * 2f), Mathf.Max(3f, _line / 2f)), color);
    }

    // Il colore dell'esito dell'ultimo gesto, o quello dato.
    private Color HitColor(Color otherwise) => _state switch
    {
        1 => _miss,
        2 => _good,
        3 => _perfect,
        _ => otherwise,
    };

    private Color Tint(string name) => GetThemeColor(name, Type);

    private static void Fit(Control panel, Rect2 rect)
    {
        panel.Position = rect.Position;
        panel.Size = rect.Size;
    }

    // Il pezzo di un tubo verticale fra due parti, dal basso.
    private static Rect2 Up(Rect2 tube, float from, float to)
    {
        var (low, high) = (Mathf.Clamp(from, 0f, 1f), Mathf.Clamp(to, 0f, 1f));
        return new Rect2(tube.Position.X, tube.End.Y - (tube.Size.Y * high), tube.Size.X, tube.Size.Y * Mathf.Max(0f, high - low));
    }

    // Il pezzo di una striscia orizzontale fra due parti, da sinistra.
    private static Rect2 Across(Rect2 strip, float from, float to)
    {
        var (a, b) = (Mathf.Clamp(from, 0f, 1f), Mathf.Clamp(to, 0f, 1f));
        return new Rect2(strip.Position.X + (strip.Size.X * a), strip.Position.Y, strip.Size.X * Mathf.Max(0f, b - a), strip.Size.Y);
    }
}
